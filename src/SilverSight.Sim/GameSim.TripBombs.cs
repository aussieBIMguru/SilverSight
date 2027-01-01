using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>A trip bomb on a wall.</summary>
/// <param name="Position">Where it is fixed: also where its beam starts.</param>
/// <param name="Normal">The way its beam goes: straight out from the wall, level.</param>
/// <param name="Room">The room it is in.</param>
/// <param name="End">Where the beam ends now. An open door lets it run on, to <see cref="GameSim.TripBeamMetres"/> at most.</param>
/// <param name="ArmLeft">Seconds until it is live.</param>
public readonly record struct TripBombState(Vector3 Position, Vector3 Normal, int Room, Vector3 End, float ArmLeft)
{
    /// <summary>Whether it is live.</summary>
    public bool Armed => ArmLeft <= 0f;
}

// Trip bombs (R40): fixed to a wall with the trigger, with a beam across at shin height. Anyone set against
// the player who breaks the beam sets it off, and so does the player unless their feet are over it; people
// the player is there to help do not. One that hasn't gone off can be taken back. Numbers are first guesses.
public sealed partial class GameSim
{
    /// <summary>How near the wall must be to fix one to it, in metres from the eye.</summary>
    public const float TripPlaceMetres = 1.6f;

    /// <summary>How far its beam reaches at most, in metres. When it is laid there must be something within that to meet it.</summary>
    public const float TripBeamMetres = 4f;

    /// <summary>How high the beam runs above the floor, in metres. A jump clears 0.62.</summary>
    public const float TripBeamHeight = 0.35f;

    /// <summary>Seconds after laying before it is live.</summary>
    public const float TripArmSeconds = 2f;

    /// <summary>How far its blast reaches, in metres. What it does at the centre is the weapon's damage.</summary>
    public const float TripBlastMetres = 4f;

    /// <summary>Seconds of holding Use to take one back, and from how near, in metres across the floor.</summary>
    public const float TripTakeSeconds = 0.7f;

    /// <inheritdoc cref="TripTakeSeconds"/>
    public const float TripTakeMetres = 1.2f;

    /// <summary>How squarely one must be faced to be taken back (cosine).</summary>
    private const float TripTakeCosine = 0.6f;

    /// <summary>How far off the wall the bomb's middle is, in metres.</summary>
    private const float TripStandOff = 0.05f;

    /// <summary>The refusal when there is no wall in front, or nothing for the beam to meet.</summary>
    public const string TripRefusal = "NO WALL TO REACH";

    private readonly List<TripBombState> _tripBombs = new(8);
    private float _tripTaking;
    private bool _tripTaken;

    /// <summary>Every trip bomb on a wall.</summary>
    public IReadOnlyList<TripBombState> TripBombs => _tripBombs;

    /// <summary>What Use would do to the trip bomb in reach, if there is one.</summary>
    public UsePrompt TripPrompt { get; private set; } = UsePrompt.None;

    /// <summary>
    /// Where a trip bomb would go if the trigger were pulled now, for the view to show the beam before it is
    /// laid. False when none is in hand, or there is nowhere for it.
    /// </summary>
    public bool TripPreview(out TripBombState place)
    {
        place = default;
        return !PlayerDead && Weapons.Phase == WeaponPhase.Ready && Weapons.Current is { Magazine: > 0 } slot
            && slot.Definition.Id == Arsenal.TripBomb.Id && TripPlace(out place);
    }

    /// <summary>The trigger with a trip bomb in hand. One that can't be laid stays in the hand.</summary>
    private void LayTripBomb()
    {
        if (!TripPlace(out TripBombState place))
        {
            Weapons.SetUses(Arsenal.TripBomb.Id, Weapons.Current!.Magazine + 1);
            Messages.Add(TripRefusal);
            Events.Add(new SimEvent(SimEventKind.Refused, -1, Player.Eye));
            return;
        }

        _tripBombs.Add(place);
        Events.Add(new SimEvent(SimEventKind.TripBombLaid, _tripBombs.Count - 1, place.Position, TripArmSeconds, place.Normal));
    }

    private bool TripPlace(out TripBombState place)
    {
        place = default;
        Vector3 eye = ViewEye;
        if (!Level.RayCast(State, eye, Aim.Direction(Player.Yaw, Player.Pitch), TripPlaceMetres, Level.FindRoom(eye, Player.Room), out RayHit hit)
            || !HoldsABomb(hit))
        {
            return false;
        }

        // Down (or up) the same wall to shin height, and make sure there is wall there: not the gap under a
        // window or a table.
        Vector3 normal = Vector3.Normalize(new Vector3(hit.Normal.X, 0f, hit.Normal.Z));
        Vector2 foot = new(hit.Point.X + normal.X * 0.1f, hit.Point.Z + normal.Z * 0.1f);
        Vector3 at = new(hit.Point.X, Level.Rooms[hit.Room].FloorAt(foot) + TripBeamHeight, hit.Point.Z);
        Vector3 before = at + normal * 0.2f;
        int room = Level.FindRoom(before, hit.Room);
        if (room < 0 || !Level.RayCast(State, before, -normal, 0.3f, room, out RayHit wall) || !HoldsABomb(wall))
        {
            return false;
        }

        Vector3 position = wall.Point + normal * TripStandOff;
        if (!Level.RayCast(State, position, normal, TripBeamMetres, room, out RayHit far))
        {
            return false;
        }

        place = new TripBombState(position, normal, room, far.Point, TripArmSeconds);
        return true;
    }

    /// <summary>Whether something is a wall as far as a trip bomb goes: upright, and going nowhere.</summary>
    private bool HoldsABomb(in RayHit hit) =>
        MathF.Abs(hit.Normal.Y) < 0.3f && hit.Room >= 0
        && (hit.Kind == RayHitKind.Wall || (hit.Kind == RayHitKind.Prop && Level.Props[hit.Index].Def is { Glass: false, Explosive: false, Breaks: 0 }));

    /// <summary>One step of every trip bomb: arming, following the beam, and going off.</summary>
    private void StepTripBombs(float stepSeconds)
    {
        for (int i = _tripBombs.Count - 1; i >= 0; i--)
        {
            // One going off may have taken others with it.
            if (i >= _tripBombs.Count)
            {
                continue;
            }

            TripBombState bomb = _tripBombs[i];
            Vector3 end = Level.RayCast(State, bomb.Position, bomb.Normal, TripBeamMetres, bomb.Room, out RayHit far)
                ? far.Point
                : bomb.Position + bomb.Normal * TripBeamMetres;
            bool wasArmed = bomb.Armed;
            bomb = bomb with { End = end, ArmLeft = MathF.Max(0f, bomb.ArmLeft - stepSeconds) };
            _tripBombs[i] = bomb;
            if (!bomb.Armed)
            {
                continue;
            }

            if (!wasArmed)
            {
                Events.Add(new SimEvent(SimEventKind.TripBombArmed, i, bomb.Position));
            }

            if (BrokenAt(bomb, out Vector3 at))
            {
                // It goes off where the beam was broken, not at the wall: whoever broke it is what it is for.
                _tripBombs.RemoveAt(i);
                Explode(new Blast(at, Level.FindRoom(at, bomb.Room), TripBlastMetres, Arsenal.TripBomb.Damage) { By = Arsenal.TripBomb.Id });
            }
        }
    }

    private bool BrokenAt(in TripBombState bomb, out Vector3 at)
    {
        if (!PlayerDead && Breaks(bomb, Player.Position, Player.Height, Player.Tuning.Radius, out at))
        {
            return true;
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (IsUp(g) && Breaks(bomb, Figures.States[Guards.All[g].Figure].Position, Guards.Tuning.Height, Figures.BodyRadius, out at))
            {
                return true;
            }
        }

        at = default;
        return false;
    }

    /// <summary>Whether a body stands in a beam: across the floor, and with the beam between its feet and its head.</summary>
    private static bool Breaks(in TripBombState bomb, Vector3 feet, float height, float radius, out Vector3 at)
    {
        at = default;
        if (feet.Y >= bomb.Position.Y || feet.Y + height <= bomb.Position.Y)
        {
            return false;
        }

        Vector3 along = bomb.End - bomb.Position;
        float length = along.Length();
        Vector3 to = feet - bomb.Position;
        float share = Math.Clamp(to.X * bomb.Normal.X + to.Z * bomb.Normal.Z, 0f, length);
        at = bomb.Position + bomb.Normal * share;
        float dx = feet.X - at.X, dz = feet.Z - at.Z;
        return dx * dx + dz * dz < radius * radius;
    }

    /// <summary>Trip bombs that a blast reaches go up a moment later, as fuel drums do.</summary>
    private void SetOffTripBombs(in Blast blast)
    {
        for (int i = _tripBombs.Count - 1; i >= 0; i--)
        {
            Vector3 middle = _tripBombs[i].Position + _tripBombs[i].Normal * TripStandOff;
            if (ReachesThing(blast, middle))
            {
                _chain.Add((new Blast(middle, _tripBombs[i].Room, TripBlastMetres, Arsenal.TripBomb.Damage) { By = Arsenal.TripBomb.Id }, ChainSeconds));
                _tripBombs.RemoveAt(i);
            }
        }
    }

    /// <summary>Holding Use on a trip bomb in front takes it back, live or not. Returns true while Use belongs to it.</summary>
    private bool StepTakeTripBomb(bool useHeld, bool free, float stepSeconds)
    {
        TripPrompt = UsePrompt.None;
        _tripTaken &= useHeld;
        int near = free && !PlayerDead ? TripBombInReach() : -1;
        if (near < 0 || _tripTaken)
        {
            _tripTaking = 0f;

            // The hold that took one must not go on to open the door beside it.
            return _tripTaken;
        }

        _tripTaking = useHeld ? _tripTaking + stepSeconds : 0f;
        TripPrompt = new UsePrompt("TAKE BOMB BACK", MathF.Min(1f, _tripTaking / TripTakeSeconds), true);
        if (_tripTaking >= TripTakeSeconds)
        {
            Vector3 at = _tripBombs[near].Position;
            _tripBombs.RemoveAt(near);
            _tripTaking = 0f;
            _tripTaken = true;
            Weapons.Give(Arsenal.TripBomb, out _);
            Events.Add(new SimEvent(SimEventKind.TripBombTaken, -1, at));
        }

        return useHeld;
    }

    private int TripBombInReach()
    {
        int nearest = -1;
        float best = TripTakeMetres;
        Vector2 facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        for (int i = 0; i < _tripBombs.Count; i++)
        {
            Vector2 to = new(_tripBombs[i].Position.X - Player.Position.X, _tripBombs[i].Position.Z - Player.Position.Z);
            float distance = to.Length();
            bool level = MathF.Abs(_tripBombs[i].Position.Y - TripBeamHeight - Player.Position.Y) < 1f;
            if (distance < best && level && (distance < 0.3f || Vector2.Dot(to / distance, facing) > TripTakeCosine)
                && Level.HasLineOfSight(State, Player.Eye, _tripBombs[i].Position + _tripBombs[i].Normal * 0.1f, Player.Room))
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }
}
