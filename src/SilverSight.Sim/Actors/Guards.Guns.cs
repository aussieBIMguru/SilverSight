using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>A gun lying on the floor: shot out of a guard's hand, or let go as he fell.</summary>
/// <param name="GunId">Which gun.</param>
/// <param name="Position">Where it lies.</param>
/// <param name="Yaw">Which way it points.</param>
/// <param name="Owner">The guard who dropped it.</param>
/// <param name="There">False once someone has picked it up.</param>
public readonly record struct LooseGun(string GunId, Vector3 Position, float Yaw, int Owner, bool There);

// Guns on the floor: dropped, picked back up by their owner, or taken by the player.
public sealed partial class Guards
{
    /// <summary>How far from him a gun lands when he lets it go as he falls or puts his hands up, in metres.</summary>
    private const float DropAtFeetMetres = 0.55f;

    /// <summary>How far either side of the shot's line a dropped gun may land, in radians: so it isn't always straight behind him.</summary>
    private const float DropScatterRadians = 0.9f;

    /// <summary>How far from a wall a dropped gun is kept, in metres.</summary>
    private const float DropClearOfWall = 0.15f;

    /// <summary>How far above or below the player's feet a gun may lie and still be picked up, in metres.</summary>
    private const float PickUpHeightMetres = 1f;

    private LooseGun[] _looseGuns = [];
    private int _looseCount;

    /// <summary>Guns on the floor, including ones already picked up (see <see cref="LooseGun.There"/>).</summary>
    public ReadOnlySpan<LooseGun> LooseGuns => _looseGuns.AsSpan(0, _looseCount);

    /// <summary>
    /// Takes the nearest gun on the floor within the player's reach. Returns false if there is none.
    /// </summary>
    public bool TakeGunNear(Vector3 feet, out string gunId)
    {
        gunId = string.Empty;
        int nearest = -1;
        float best = Tuning.PlayerPickUpMetres * Tuning.PlayerPickUpMetres;
        for (int i = 0; i < _looseCount; i++)
        {
            Vector3 to = _looseGuns[i].Position - feet;
            float distance = to.X * to.X + to.Z * to.Z;
            if (_looseGuns[i].There && MathF.Abs(to.Y) < PickUpHeightMetres && distance < best)
            {
                best = distance;
                nearest = i;
            }
        }

        if (nearest < 0)
        {
            return false;
        }

        gunId = _looseGuns[nearest].GunId;
        _looseGuns[nearest] = _looseGuns[nearest] with { There = false };

        // Its owner has no gun on the floor any more. Left pointing at the slot, he would go on deciding
        // about a gun that isn't there, or go to fetch the next man's when the slot is used again.
        int owner = _looseGuns[nearest].Owner;
        if (owner >= 0 && owner < _guards.Length && _guards[owner].DroppedGun == nearest)
        {
            _guards[owner].DroppedGun = -1;
        }

        return true;
    }

    /// <summary>
    /// His gun leaves his hand and lands on the floor: a metre or two off when shot out of it, at his feet
    /// when he falls. It stays where it lands.
    /// </summary>
    private void DropGun(int index, Vector2 push, bool nearby, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!guard.Armed || body.Gun is null)
        {
            return;
        }

        // Off to one side of the shot's line, so it doesn't always land straight behind him.
        float turn = (_random.NextFloat() - 0.5f) * 2f * DropScatterRadians;
        Vector2 way = push == Vector2.Zero ? new Vector2(MathF.Sin(body.Yaw), MathF.Cos(body.Yaw)) : push;
        way = new Vector2(way.X * MathF.Cos(turn) - way.Y * MathF.Sin(turn), way.X * MathF.Sin(turn) + way.Y * MathF.Cos(turn));
        float distance = nearby
            ? DropAtFeetMetres
            : Tuning.DropGunMinMetres + (Tuning.DropGunMaxMetres - Tuning.DropGunMinMetres) * _random.NextFloat();

        // Keep it in his room, clear of the wall: come nearer until it is.
        Room room = _level.Rooms[body.Room];
        Vector2 feet = new(body.Position.X, body.Position.Z);
        Vector2 lands = feet + way * distance;
        for (int tries = 0; tries < 4 && !room.ContainsPlan(lands, -DropClearOfWall); tries++)
        {
            distance *= 0.5f;
            lands = feet + way * distance;
        }

        if (!room.ContainsPlan(lands))
        {
            lands = feet;
        }

        // A slot whose gun has been picked up is used again, so the list never grows past what it was given.
        int slot = -1;
        for (int i = 0; i < _looseCount && slot < 0; i++)
        {
            if (!_looseGuns[i].There)
            {
                slot = i;
            }
        }

        if (slot < 0)
        {
            if (_looseCount >= _looseGuns.Length)
            {
                return;
            }

            slot = _looseCount++;
        }

        Vector3 position = new(lands.X, room.FloorAt(lands), lands.Y);
        guard.DroppedGun = slot;
        guard.Armed = false;
        _looseGuns[slot] = new LooseGun(body.Gun, position, _random.NextFloat() * MathF.Tau, index, There: true);
        _figures.SetGun(guard.Figure, null);
        _figures.SetArms(guard.Figure, null);
        events.Add(new SimEvent(SimEventKind.GunDropped, guard.Figure, position));
    }

    /// <summary>Lays a gun on the floor that nobody dropped, for a picture of it (<c>--drop</c>).</summary>
    public void LayGunForPicture(string gunId, Vector3 position, float yaw)
    {
        if (_looseCount >= _looseGuns.Length)
        {
            Array.Resize(ref _looseGuns, _looseCount + 1);
        }

        _looseGuns[_looseCount++] = new LooseGun(gunId, position, yaw, Owner: -1, There: true);
    }

    /// <summary>He picks his gun back up, if it is still where it fell.</summary>
    private bool RetrieveGun(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        if (guard.DroppedGun < 0 || !_looseGuns[guard.DroppedGun].There)
        {
            return false;
        }

        LooseGun gun = _looseGuns[guard.DroppedGun];
        _looseGuns[guard.DroppedGun] = gun with { There = false };
        guard.DroppedGun = -1;
        guard.Armed = true;
        _figures.SetGun(guard.Figure, gun.GunId);
        events.Add(new SimEvent(SimEventKind.GunRetrieved, guard.Figure, gun.Position));
        return true;
    }
}
