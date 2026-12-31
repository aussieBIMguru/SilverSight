using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Where one of the mission's guns on a mount (<see cref="TurretDef"/>) is pointing, and what it is doing.</summary>
public sealed class TurretState
{
    /// <summary>Its heading and tilt, in radians, as <see cref="TurretDef.Direction"/> reads them.</summary>
    public float Yaw { get; internal set; }

    /// <inheritdoc cref="Yaw"/>
    public float Pitch { get; internal set; }

    /// <summary>The figure it has been turned on, or −1 while it has no order.</summary>
    public int Target { get; internal set; } = -1;

    /// <summary>True once it has been told it may fire on its target.</summary>
    public bool Firing { get; internal set; }

    /// <summary>Rounds it has fired so far.</summary>
    public int Shots { get; internal set; }

    /// <summary>Seconds until its next round.</summary>
    internal float ShotIn;
}

// Guns on mounts that turn to a target and fire (TurretDef, R36). With no order one stays as the level
// set it, or follows the player about without firing; given a figure, it swings to them and, once it is
// told it may and is on them, shoots them. What they kill is nobody's kill.
public sealed partial class GameSim
{
    /// <summary>How near its target's line a gun must be before it fires, in radians (about three degrees).</summary>
    public const float TurretOnTarget = 0.05f;

    /// <summary>How far off a round that goes wide is thrown, as a share of the distance. A first guess.</summary>
    public const float TurretWideSpread = 0.14f;

    private TurretState[]? _turrets;

    /// <summary>The mission's guns on mounts, in the order the mission lists them. Empty where there are none.</summary>
    public IReadOnlyList<TurretState> Turrets => _turrets ??= MakeTurrets();

    private TurretState[] MakeTurrets()
    {
        TurretDef[] defs = Level.Def.Mission?.Turrets ?? [];
        TurretState[] made = new TurretState[defs.Length];
        for (int i = 0; i < defs.Length; i++)
        {
            made[i] = new TurretState { Yaw = defs[i].RestYawDegrees * MathF.PI / 180f, Pitch = defs[i].RestPitchDegrees * MathF.PI / 180f };
        }

        return made;
    }

    /// <summary>The place of a gun on a mount in the mission's list by its id, or −1.</summary>
    public int TurretIndex(string id)
    {
        TurretDef[] defs = Level.Def.Mission?.Turrets ?? [];
        for (int i = 0; i < defs.Length; i++)
        {
            if (defs[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Where a gun's muzzle is at this step.</summary>
    public Vector3 TurretMuzzle(int turret)
    {
        TurretDef def = Level.Def.Mission!.Turrets[turret];
        return def.Pivot + TurretDef.Direction(Turrets[turret].Yaw, Turrets[turret].Pitch) * def.BarrelMetres;
    }

    /// <summary>
    /// Turns a gun on a figure, or (with −1) lets it go back to what it was doing.
    /// </summary>
    /// <param name="turret">Its place in the mission's list.</param>
    /// <param name="figure">Who, or −1 for nobody.</param>
    /// <param name="fire">True if it may fire once it is on them; false to bring it to bear and hold.</param>
    public void OrderTurret(int turret, int figure, bool fire)
    {
        if (turret < 0 || turret >= Turrets.Count)
        {
            return;
        }

        Turrets[turret].Target = figure;
        Turrets[turret].Firing = fire && figure >= 0;
    }

    private static float TurnTowards(float from, float to, float most)
    {
        float off = MathF.IEEERemainder(to - from, MathF.Tau);
        return from + Math.Clamp(off, -most, most);
    }

    private void StepTurrets(float stepSeconds)
    {
        TurretDef[] defs = Level.Def.Mission?.Turrets ?? [];
        if (defs.Length == 0)
        {
            return;
        }

        IReadOnlyList<TurretState> turrets = Turrets;
        for (int i = 0; i < defs.Length; i++)
        {
            TurretDef def = defs[i];
            TurretState gun = turrets[i];
            float restYaw = def.RestYawDegrees * MathF.PI / 180f, wantYaw = restYaw, wantPitch = def.RestPitchDegrees * MathF.PI / 180f;
            FigureState? target = gun.Target >= 0 && gun.Target < Figures.States.Count ? Figures.States[gun.Target] : null;
            Vector3 aimAt = default;
            if (target is not null)
            {
                // The chest of someone standing; where they lie once they are down.
                aimAt = target.Position + Vector3.UnitY * (target.IsDown ? 0.3f : 1.25f);
                (wantYaw, wantPitch) = HeadingTo(def.Pivot, aimAt);
            }
            else if (def.WatchesPlayer && !PlayerDead && Vector3.Distance(Player.Eye, def.Pivot) < def.WatchMetres)
            {
                // Only watching: as far round as its slot lets it, and never a shot.
                (wantYaw, wantPitch) = HeadingTo(def.Pivot, Player.Position + Vector3.UnitY * (Player.Height * 0.6f));
                float arc = def.WatchArcDegrees * MathF.PI / 180f;
                wantYaw = restYaw + Math.Clamp(MathF.IEEERemainder(wantYaw - restYaw, MathF.Tau), -arc, arc);
                wantPitch = Math.Clamp(wantPitch, -0.6f, 0.3f);
            }

            float most = def.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds;
            gun.Yaw = TurnTowards(gun.Yaw, wantYaw, most);
            gun.Pitch = TurnTowards(gun.Pitch, wantPitch, most);
            gun.ShotIn = MathF.Max(0f, gun.ShotIn - stepSeconds);
            if (target is null || !gun.Firing || target.IsDown || target.Absent || gun.ShotIn > 0f
                || MathF.Abs(MathF.IEEERemainder(wantYaw - gun.Yaw, MathF.Tau)) > TurretOnTarget || MathF.Abs(wantPitch - gun.Pitch) > TurretOnTarget)
            {
                continue;
            }

            gun.ShotIn = def.ShotSeconds;
            gun.Shots++;
            Vector3 muzzle = TurretMuzzle(i), flight = aimAt - muzzle;
            float metres = flight.Length();
            Vector3 along = metres > 1e-3f ? flight / metres : TurretDef.Direction(gun.Yaw, gun.Pitch);
            Events.Add(new SimEvent(SimEventKind.GuardFired, -1, muzzle, 1f, along, 1));
            if (def.WideEvery > 0 && gun.Shots % def.WideEvery == 0)
            {
                // One that goes past him: it marks whatever is behind, and says a gun was fired in here.
                // Thrown off by an amount that goes round with the count of its shots: no dice are
                // rolled, so the player's own shots land where they would have.
                float round = gun.Shots * 2.399f + i * 1.3f;
                Vector3 wide = Vector3.Normalize(along + new Vector3(MathF.Sin(round), 0.2f + 0.6f * MathF.Cos(round * 1.7f), MathF.Cos(round)) * TurretWideSpread);
                int room = Level.FindRoom(muzzle, Level.RoomIndex(def.Room));
                RayHit hit = default;
                bool struck = room >= 0 && Level.RayCast(State, muzzle, wide, 60f, room, out hit);
                Events.Add(new SimEvent(SimEventKind.Tracer, -1, muzzle, struck ? hit.Distance : 60f, wide, Detail: 1));
                if (struck)
                {
                    StrikeWorld(hit, byGuard: true);
                }

                continue;
            }

            // On him. Nobody's kill: the mission is told a gun that is not the player's did it.
            Events.Add(new SimEvent(SimEventKind.Tracer, -1, muzzle, metres, along, Detail: 1));
            Events.Add(new SimEvent(SimEventKind.BulletHit, gun.Target, aimAt, metres, -along, (int)SurfaceKind.Flesh));
            Mission.NoteGuardHit(gun.Target, Tick);
            Figures.Hurt(gun.Target, def.Damage, Seconds, Events);
        }
    }

    /// <summary>The heading and tilt, in radians, from one point to another.</summary>
    private static (float Yaw, float Pitch) HeadingTo(Vector3 from, Vector3 to)
    {
        Vector3 offset = to - from;
        float flat = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
        return (MathF.Atan2(-offset.X, -offset.Z), MathF.Atan2(offset.Y, MathF.Max(flat, 1e-4f)));
    }
}
