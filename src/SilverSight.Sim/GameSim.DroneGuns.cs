using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What one of the level's drone guns is doing (<see cref="DroneGunDef"/>).</summary>
public enum DroneGunStage
{
    /// <summary>Behind its panel: nothing sees it, hears it or hurts it.</summary>
    Hidden,
    /// <summary>The panel is sliding and it is on its way out.</summary>
    Emerging,
    /// <summary>Out, with nobody to fire at.</summary>
    Watching,
    /// <summary>It has somebody, and its barrels are spinning up.</summary>
    Spinning,
    /// <summary>Firing.</summary>
    Firing,
    /// <summary>Reloading: the time to shoot back.</summary>
    Reloading,
    /// <summary>Shot to pieces.</summary>
    Broken,
}

/// <summary>One of the level's drone guns as it is just now.</summary>
public sealed class DroneGunState
{
    /// <summary>What it is doing.</summary>
    public DroneGunStage Stage { get; internal set; }

    /// <summary>Seconds it has been doing it.</summary>
    public float StageSeconds { get; internal set; }

    /// <summary>Its heading and tilt, in radians, as <see cref="DroneGunDef.Direction"/> reads them.</summary>
    public float Yaw { get; internal set; }

    /// <inheritdoc cref="Yaw"/>
    public float Pitch { get; internal set; }

    /// <summary>What it can still take.</summary>
    public float Health { get; internal set; }

    /// <summary>True once it is the player's friend.</summary>
    public bool Friend { get; internal set; }

    /// <summary>Rounds it has fired so far.</summary>
    public int Shots { get; internal set; }

    /// <summary>How fast its barrels turn, 0 to 1: for the eye and the ear.</summary>
    public float Spin { get; internal set; }

    /// <summary>The figure it is firing at while it is a friend, or −1.</summary>
    public int Target { get; internal set; } = -1;

    /// <summary>Seconds left of a pulse disc's work: until then it does nothing at all (R62).</summary>
    public float PulsedLeft { get; internal set; }

    /// <summary>The way it is set, in radians: where it rests, and the middle of what it can see. A tank's hull turns; nothing else's does.</summary>
    public float Heading { get; internal set; }

    /// <summary>How far its tracks have taken it from where it was built, and whether they are taking it now (R63).</summary>
    public Vector3 Moved { get; internal set; }

    /// <inheritdoc cref="Moved"/>
    public bool Rolling { get; internal set; }

    /// <summary>Which point of its round it is on its way to.</summary>
    internal int RoundAt { get; set; }

    /// <summary>Seconds until its next round, and since it last saw whoever it is firing at.</summary>
    internal float ShotIn, Unseen;
}

// Guns that work themselves (DroneGunDef; FORTRESS, R55). Everything about how one is met is in the order of its stages: a panel is
// heard, then the barrels are, then it fires, and then there is always a second when it cannot.
public sealed partial class GameSim
{
    /// <summary>How near its target's line one must be before it spins up, in radians (about seven degrees).</summary>
    public const float DroneGunOnTarget = 0.12f;

    /// <summary>One breaking: how far the blast reaches, in metres, and what it does at its middle. Small: it is a motor and a box of rounds.</summary>
    public const float DroneGunBlastMetres = 1.5f, DroneGunBlastDamage = 30f;

    /// <summary>How far one is heard breaking by guards, in metres.</summary>
    public const float DroneGunBreaksMetres = 25f;

    private DroneGunState[]? _droneGuns;
    private int[] _droneRooms = [], _dronePanels = [];
    private readonly SimRandom _droneRandom = new(0x2F6E2B1u);

    /// <summary>The level's drone guns, in the order the mission lists them. Empty where there are none.</summary>
    public IReadOnlyList<DroneGunState> DroneGuns => _droneGuns ??= MakeDroneGuns();

    private DroneGunDef[] DroneGunDefs => Level.Def.Mission?.DroneGuns ?? [];

    private DroneGunState[] MakeDroneGuns()
    {
        DroneGunDef[] defs = DroneGunDefs;
        _droneRooms = [.. defs.Select(def => Level.RoomIndex(def.Room))];
        _dronePanels = [.. defs.Select(def => def.Panel is string panel ? PropIndex(panel) : -1)];
        return [.. defs.Select(def => new DroneGunState { Yaw = def.RestYawDegrees * MathF.PI / 180f, Heading = def.RestYawDegrees * MathF.PI / 180f, Health = def.Health })];
    }

    /// <summary>Where the middle of one is just now: on its way out of the wall, or out.</summary>
    public Vector3 DroneGunAt(int gun)
    {
        DroneGunDef def = DroneGunDefs[gun];
        return DroneGunPivot(gun) + def.HiddenBy * (1f - DroneGunOut(gun));
    }

    /// <summary>How far out one is, 0 to 1.</summary>
    public float DroneGunOut(int gun) => DroneGuns[gun].Stage switch
    {
        DroneGunStage.Hidden => 0f,

        // The panel has the first half of the time, and the gun the second.
        DroneGunStage.Emerging => Math.Clamp(DroneGuns[gun].StageSeconds / DroneGunDefs[gun].EmergeSeconds * 2f - 1f, 0f, 1f),
        _ => 1f,
    };

    /// <summary>The end of one's barrels at this step.</summary>
    public Vector3 DroneGunMuzzle(int gun) => DroneGunAt(gun) + DroneGunDef.Direction(DroneGuns[gun].Yaw, DroneGuns[gun].Pitch) * DroneGunDefs[gun].BarrelMetres;

    private void StepDroneGuns(float stepSeconds)
    {
        DroneGunDef[] defs = DroneGunDefs;
        if (defs.Length == 0)
        {
            return;
        }

        IReadOnlyList<DroneGunState> guns = DroneGuns;
        for (int i = 0; i < defs.Length; i++)
        {
            DroneGunDef def = defs[i];
            DroneGunState gun = guns[i];
            if (gun.Stage == DroneGunStage.Broken || _droneRooms[i] < 0)
            {
                // Scrap, and still in the way.
                KeepPlayerOffGun(i, def, gun);
                continue;
            }

            if (!gun.Friend && def.JoinsAfter is string joins && ObjectiveDoneFor(joins, def.JoinsAfterSeconds))
            {
                // Whatever it was about, it is about it no longer.
                gun.Friend = true;
                gun.Target = -1;
                if (gun.Stage is not (DroneGunStage.Hidden or DroneGunStage.Emerging))
                {
                    SetDroneGun(gun, DroneGunStage.Watching);
                }

                Events.Add(new SimEvent(SimEventKind.DroneGunJoined, i, def.Pivot));
            }

            gun.StageSeconds += stepSeconds;
            StepDroneGun(i, def, gun, stepSeconds);
            KeepPlayerOffGun(i, def, gun);
        }
    }

    /// <summary>Whether a gun is one of those there at this clearance.</summary>
    private bool DroneGunIsThere(DroneGunDef def) => Mission.RankOf(Difficulty.Name) >= Mission.RankOf(def.From);

    private void StepDroneGun(int index, DroneGunDef def, DroneGunState gun, float stepSeconds)
    {
        if (gun.Stage == DroneGunStage.Hidden)
        {
            // It comes out for the player, whichever side it is on: a friend that comes out for nobody is a friend nobody sees.
            bool awake = DroneGunIsThere(def) && (gun.Friend || !def.OnlyAsFriend) && (def.WakesAfter is not string wakes || Mission.StateOf(wakes) == ObjectiveState.Done);
            if (def.IsTank)
            {
                // Nothing to come out of: it is there, or this clearance has none.
                if (awake)
                {
                    SetDroneGun(gun, DroneGunStage.Watching);
                }

                return;
            }

            if (awake && !PlayerDead && DroneGunSees(index, def, def.Pivot, ViewEye))
            {
                SetDroneGun(gun, DroneGunStage.Emerging);
                Events.Add(new SimEvent(SimEventKind.DroneGunComesOut, index, def.Pivot, def.EmergeSeconds));
            }

            return;
        }

        if (gun.Stage == DroneGunStage.Emerging)
        {
            float slid = Math.Clamp(gun.StageSeconds / def.EmergeSeconds * 2f, 0f, 1f);
            if (_dronePanels[index] >= 0)
            {
                State.PropShift[_dronePanels[index]] = def.PanelTravel * slid;
            }

            if (gun.StageSeconds >= def.EmergeSeconds)
            {
                // Rays know a prop where it was built, however far it is drawn from there: once it is out of the way it is gone.
                if (_dronePanels[index] >= 0)
                {
                    State.PropGone[_dronePanels[index]] = true;
                }

                SetDroneGun(gun, DroneGunStage.Watching);
            }

            return;
        }

        if (gun.PulsedLeft > 0f)
        {
            // Dead where it points. It starts again from looking, so there is the whole of its warning once more.
            gun.PulsedLeft -= stepSeconds;
            gun.Spin = MathF.Max(0f, gun.Spin - stepSeconds / def.SpinSeconds);
            gun.Target = -1;
            gun.Rolling = false;
            SetDroneGun(gun, DroneGunStage.Watching);
            return;
        }

        bool sees = FindDroneTarget(index, def, gun, out Vector3 at);
        gun.Unseen = sees ? 0f : gun.Unseen + stepSeconds;
        StepTracks(index, def, gun, sees, at, stepSeconds);
        Vector3 pivot = DroneGunPivot(index);
        (float wantYaw, float wantPitch) = sees ? HeadingTo(pivot, at) : gun.Stage == DroneGunStage.Watching ? (gun.Heading, 0f) : (gun.Yaw, gun.Pitch);
        float most = def.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds;
        gun.Yaw = TurnTowards(gun.Yaw, wantYaw, most);
        gun.Pitch = TurnTowards(gun.Pitch, wantPitch, most);
        float turning = gun.Stage is DroneGunStage.Spinning or DroneGunStage.Firing ? 1f : -1f;
        gun.Spin = Math.Clamp(gun.Spin + turning * stepSeconds / def.SpinSeconds, 0f, 1f);

        bool onIt = sees && MathF.Abs(MathF.IEEERemainder(wantYaw - gun.Yaw, MathF.Tau)) < DroneGunOnTarget && MathF.Abs(wantPitch - gun.Pitch) < DroneGunOnTarget;
        switch (gun.Stage)
        {
            case DroneGunStage.Watching when onIt:
                SetDroneGun(gun, DroneGunStage.Spinning);
                Events.Add(new SimEvent(SimEventKind.DroneGunSpins, index, pivot, def.SpinSeconds));
                break;

            case DroneGunStage.Spinning when gun.Unseen >= def.LosesSeconds:
                // Gone before the first round: nothing has been fired, so there is nothing to reload.
                SetDroneGun(gun, DroneGunStage.Watching);
                break;

            case DroneGunStage.Spinning when gun.StageSeconds >= def.SpinSeconds:
                SetDroneGun(gun, DroneGunStage.Firing);
                gun.ShotIn = 0f;
                if (def.IsTank && !gun.Friend)
                {
                    // It can't shout, but everybody knows what it means when it fires.
                    Guards.OnNoise(pivot, _droneRooms[index], TankCallsMetres, gunshot: true);
                }

                break;

            case DroneGunStage.Firing when gun.StageSeconds >= def.BurstSeconds || gun.Unseen >= def.LosesSeconds:
                SetDroneGun(gun, DroneGunStage.Reloading);
                Events.Add(new SimEvent(SimEventKind.DroneGunReloads, index, pivot, def.ReloadSeconds));
                break;

            case DroneGunStage.Firing:
                gun.ShotIn -= stepSeconds;
                if (gun.ShotIn <= 0f)
                {
                    gun.ShotIn += def.ShotSeconds;
                    DroneGunFires(index, def, gun);
                }

                break;

            case DroneGunStage.Reloading when gun.StageSeconds >= def.ReloadSeconds:
                SetDroneGun(gun, DroneGunStage.Watching);
                break;
        }
    }

    private static void SetDroneGun(DroneGunState gun, DroneGunStage stage)
    {
        gun.Stage = stage;
        gun.StageSeconds = 0f;
    }

    /// <summary>Whether an objective has been done for so many seconds: counted from when it was first asked about after being done.</summary>
    private bool ObjectiveDoneFor(string id, float seconds)
    {
        if (Mission.StateOf(id) != ObjectiveState.Done)
        {
            return false;
        }

        if (!_doneSince.TryGetValue(id, out double since))
        {
            _doneSince[id] = since = Seconds;
        }

        return Seconds - since >= seconds;
    }

    private readonly Dictionary<string, double> _doneSince = new(StringComparer.Ordinal);

    /// <summary>Whether a point is near enough, within the gun's arc, and in plain sight of it. Smoke hides it; the dark does not.</summary>
    private bool DroneGunSees(int index, DroneGunDef def, Vector3 from, Vector3 point)
    {
        Vector3 to = point - from;
        if (to.LengthSquared() > def.RangeMetres * def.RangeMetres)
        {
            return false;
        }

        (float yaw, _) = HeadingTo(from, point);
        return MathF.Abs(MathF.IEEERemainder(yaw - DroneGuns[index].Heading, MathF.Tau)) <= def.ArcDegrees * MathF.PI / 180f
            && Level.HasClearSight(State, from, point, _droneRooms[index]);
    }

    /// <summary>Whom it has in its sight, and where to aim: the player's chest, or their head if that is all that shows; or, for a friend, the nearest guard.</summary>
    private bool FindDroneTarget(int index, DroneGunDef def, DroneGunState gun, out Vector3 at)
    {
        at = default;
        if (Guards.Frozen || FinaleBegun)
        {
            return false;
        }

        Vector3 pivot = DroneGunPivot(index);
        if (!gun.Friend)
        {
            Vector3 chest = Player.Position + Vector3.UnitY * (Player.Height * 0.62f);
            at = !PlayerDead && DroneGunSees(index, def, pivot, chest) ? chest : ViewEye;
            return !PlayerDead && !Submerged && (at == chest || DroneGunSees(index, def, pivot, at));
        }

        // One at a time: whoever it has it keeps, until he is down or out of sight.
        if (gun.Target < 0 || !Guards.CanFight(gun.Target) || !DroneGunSees(index, def, pivot, ChestOf(gun.Target)))
        {
            gun.Target = -1;
            float nearest = float.MaxValue;
            for (int g = 0; g < Guards.All.Count && (Tick + index) % AllyLookEverySteps == 0; g++)
            {
                float away = Vector3.DistanceSquared(Guards.BodyOf(g).Position, pivot);
                if (away < nearest && Guards.CanFight(g) && DroneGunSees(index, def, pivot, ChestOf(g)))
                {
                    (gun.Target, nearest) = (g, away);
                }
            }
        }

        at = gun.Target >= 0 ? ChestOf(gun.Target) : default;
        return gun.Target >= 0;
    }

    private Vector3 ChestOf(int guard) => Guards.BodyOf(guard).Position + Vector3.UnitY * AllyChestHeight;

    /// <summary>One round, along the barrels and a little off them. It stops at the first thing in its way, as anybody's does.</summary>
    private void DroneGunFires(int index, DroneGunDef def, DroneGunState gun)
    {
        Vector3 forward = DroneGunDef.Direction(gun.Yaw, gun.Pitch), muzzle = DroneGunMuzzle(index);
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY)), up = Vector3.Cross(right, forward);
        Vector2 off = _droneRandom.NextInDisc() * MathF.Tan(def.SpreadDegrees * MathF.PI / 180f);
        Vector3 along = Vector3.Normalize(forward + right * off.X + up * off.Y);
        int room = Level.FindRoom(muzzle, _droneRooms[index]);
        bool hitWorld = Level.RayCast(State, muzzle, along, GuardShotRange, room, out RayHit worldHit);
        float reach = hitWorld ? worldHit.Distance : GuardShotRange;
        bool hitFigure = Figures.RayCast(muzzle, along, reach, Seconds, out int figure, out BodyHit bodyHit);
        reach = hitFigure ? bodyHit.Distance : reach;
        float at = 0f;
        bool hitPlayer = !PlayerDead && RayHitsPlayer(muzzle, along, reach, out at);
        if (gun.Friend && (hitPlayer || (hitFigure && Guards.GuardOf(figure) < 0)))
        {
            // A friend holds its fire with the player, or anyone who is not one of theirs, in the way.
            return;
        }

        gun.Shots++;
        Events.Add(new SimEvent(SimEventKind.GuardFired, -1, muzzle, 1f, along, 1));
        Events.Add(new SimEvent(SimEventKind.Tracer, -1, muzzle, hitPlayer ? at : reach, along, Detail: 1));
        People.OnGunshot(muzzle);
        if (hitPlayer)
        {
            HurtPlayer(def.Damage * Difficulty.DamageToYou, -along, muzzle + along * at, cause: DeathCauses.DroneGun);
        }
        else if (hitFigure && !(StandoffSpares(figure) || CourseSpares(figure) || JailbreakSpares(figure) || SnatchSpares(figure) || PartnerSpares(figure)))
        {
            // Nobody's kill but the gun's.
            Vector3 point = muzzle + along * bodyHit.Distance;
            Mission.NoteGuardHit(figure, Tick);
            Achievements.Harm before = Blame(gun.Friend ? new Achievements.Harm(Achievements.HarmKind.DroneGun) : default);
            FigureHit result = Figures.ApplyHit(figure, bodyHit, def.DamageToGuards, along, point, Seconds, Events, headKills: false);
            Figures.Doing = before;
            Guards.OnShot(figure, result, bodyHit.Part, bodyHit.LocalPoint, along, muzzle, def.DamageToGuards, Events, byGuard: true);
            Events.Add(new SimEvent(SimEventKind.BulletHit, figure, point, bodyHit.Distance, -along, (int)SurfaceKind.Flesh));
        }
        else if (!hitFigure && hitWorld)
        {
            StrikeWorld(worldHit, byGuard: true);
        }
    }

    /// <summary>What a round of the player's does to a drone gun in its way. True if it stopped there.</summary>
    /// <param name="gun">What fired it: what it does is counted at the gun it strikes, and not at the wall behind.</param>
    /// <param name="travelled">How far it had come before <paramref name="from"/>.</param>
    /// <param name="keeps">The share of its force it still has.</param>
    private bool StrikeDroneGun(Vector3 from, Vector3 direction, WeaponDefinition gun, float travelled, float keeps, ref float reach)
    {
        int struck = -1;
        for (int i = 0; i < DroneGunDefs.Length; i++)
        {
            if (DroneGuns[i].Stage is DroneGunStage.Hidden or DroneGunStage.Broken || DroneGunOut(i) < 0.5f)
            {
                continue;
            }

            Vector3 to = DroneGunAt(i) - from;
            float along = Vector3.Dot(to, direction), radius = DroneGunDefs[i].RadiusMetres;
            float missBySquared = (to - direction * along).LengthSquared();
            float met = along - MathF.Sqrt(MathF.Max(0f, radius * radius - missBySquared));
            if (along > 0f && missBySquared <= radius * radius && met < reach)
            {
                (struck, reach) = (i, MathF.Max(0f, met));
            }
        }

        if (struck < 0)
        {
            return false;
        }

        Events.Add(new SimEvent(SimEventKind.BulletHit, -1, from + direction * reach, reach, -direction, (int)SurfaceKind.Metal, Prop: SimEvent.OnTheMove));
        HurtDroneGun(struck, gun.DamageAt(travelled + reach) * keeps);
        return true;
    }

    /// <summary>One takes harm of the player's doing. A friend takes none.</summary>
    private void HurtDroneGun(int index, float damage)
    {
        DroneGunState gun = DroneGuns[index];
        if (gun.Friend || gun.Stage is DroneGunStage.Hidden or DroneGunStage.Broken || PlateStops(DroneGunDefs[index], damage))
        {
            return;
        }

        gun.Health -= damage;
        if (gun.Health > 0f)
        {
            return;
        }

        if (gun.Stage == DroneGunStage.Emerging && _dronePanels[index] >= 0)
        {
            // Broken on its way out: its panel had not finished going, and nothing else would take it away.
            State.PropGone[_dronePanels[index]] = true;
        }

        SetDroneGun(gun, DroneGunStage.Broken);
        gun.Spin = 0f;
        gun.Rolling = false;
        DroneGunsBroken++;
        Vector3 at = DroneGunAt(index);
        Events.Add(new SimEvent(SimEventKind.DroneGunBroken, index, at));
        Explode(new Blast(at, _droneRooms[index], DroneGunBlastMetres, DroneGunBlastDamage) { ByGuard = true }, DroneGunBreaksMetres);
    }

    /// <summary>How many drone guns the player has broken.</summary>
    public int DroneGunsBroken { get; private set; }

    /// <summary>A blast of the player's reaches whatever drone guns are out near it.</summary>
    private void BlastDroneGuns(in Blast blast)
    {
        for (int i = 0; i < DroneGunDefs.Length && !blast.ByGuard; i++)
        {
            if (DroneGuns[i].Stage is not (DroneGunStage.Hidden or DroneGunStage.Broken) && ReachesThing(blast, DroneGunAt(i)))
            {
                HurtDroneGun(i, blast.Damage * (1f - Vector3.Distance(DroneGunAt(i), blast.Position) / blast.Radius));
            }
        }
    }

    /// <summary>One is as solid as a man, out or broken: down to the ground if it came up out of it.</summary>
    private void KeepPlayerOffGun(int index, DroneGunDef def, DroneGunState gun)
    {
        if (gun.Stage is DroneGunStage.Hidden)
        {
            return;
        }

        Vector3 at = DroneGunAt(index);
        float apart = Player.Tuning.Radius + def.RadiusMetres * 0.8f, low = def.HiddenBy.Y < 0f ? def.Pivot.Y + def.HiddenBy.Y : at.Y - def.RadiusMetres;
        Vector2 offset = new(Player.Position.X - at.X, Player.Position.Z - at.Z);
        if (Player.Position.Y > at.Y + def.RadiusMetres || Player.Position.Y + Player.Height < low || offset.LengthSquared() >= apart * apart)
        {
            return;
        }

        float metres = offset.Length();
        Vector2 away = metres > 1e-4f ? offset / metres : new Vector2(MathF.Sin(Player.Yaw), MathF.Cos(Player.Yaw));
        Player.Nudge(Level, State, away * (apart - metres));
    }
}
