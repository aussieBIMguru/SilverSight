using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Who is in a helicopter, and how it hangs in the air.</summary>
public sealed class HelicopterCrew
{
    /// <summary>Its heading, how far its nose is up and how far it leans to its left, in radians. Heading 0 faces north, as a figure's does.</summary>
    public float Yaw { get; internal set; }

    /// <inheritdoc cref="Yaw"/>
    public float Pitch { get; internal set; }

    /// <inheritdoc cref="Yaw"/>
    public float Roll { get; internal set; }

    /// <summary>Whether there is a man at the gun in its door now.</summary>
    public bool GunnerUp { get; internal set; } = true;

    /// <summary>How many men there still are for the gun, the one at it included.</summary>
    public int GunnersLeft { get; internal set; }

    /// <summary>Whether its pilot is alive.</summary>
    public bool PilotUp => PilotHealth > 0f;

    /// <summary>Rounds fired from its door so far, for tests.</summary>
    public int Shots { get; internal set; }

    /// <summary>What its two fuel tanks can still take between them (<see cref="HelicopterDef.TankHealth"/>).</summary>
    public float TankHealth { get; internal set; }

    /// <summary>Which tank was last hit: −1 the left, 1 the right, 0 neither.</summary>
    public int TankHit { get; internal set; }

    internal IceSiteDef? Ice;
    internal Vector3 CrashAt;
    internal float PilotHealth = GameSim.PilotHealth, GunnerHealth = GameSim.GunnerHealth;
    internal float ReliefIn, NextShotIn = GameSim.DoorGunFirstSeconds, Orbit;
    internal int BurstLeft;
    internal Vector3 Velocity, AimAt, Away = -Vector3.UnitZ;
}

// A helicopter that stays to fight (QUARRY; Gavin: "come over our way after dropping people and side face us with crew
// firing on us until we drop them. We can take out the pilot alternatively"): where it hangs, how it leans, the gun in
// its door, and what the player's rounds do to the two men in it. Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>What it takes to kill the pilot, and a man at the door.</summary>
    public const float PilotHealth = 110f, GunnerHealth = 70f;

    /// <summary>Seconds before another man takes the gun in the door.</summary>
    public const float GunnerReliefSeconds = 9f;

    /// <summary>How far off it hangs in plan, how far above the player's feet, and the least it clears the ground by, in metres.</summary>
    public const float AttackMetres = 19f, AttackAbove = 8f, AttackClearance = 6f;

    /// <summary>Its best speed as it follows, in metres a second, and how quickly it gets there.</summary>
    private const float AttackSpeed = 13f, AttackPull = 9f;

    /// <summary>The door gun: seconds before its first burst, rounds in one, seconds between rounds and between bursts.</summary>
    public const float DoorGunFirstSeconds = 2f, DoorGunRoundSeconds = 0.1f, DoorGunRestSeconds = 3.6f;

    /// <inheritdoc cref="DoorGunFirstSeconds"/>
    public const int DoorGunBurst = 9;

    /// <summary>What one of its rounds does before the clearance's share, how wide they scatter as a tangent, and how far behind a moving player its aim trails, in seconds.</summary>
    public const float DoorGunDamage = 3f, DoorGunSpread = 0.045f, DoorGunLagSeconds = 0.35f;

    /// <summary>What a shot's event says in its Detail when it came from a helicopter's door.</summary>
    public const int DoorGunShot = 2;

    /// <summary>What door guns have taken off the player so far, before armour: for tuning.</summary>
    public float DoorGunHurt { get; private set; }

    /// <summary>How far the door gun is used, in metres.</summary>
    public const float DoorGunMetres = 60f;

    /// <summary>How fast one comes down across the ground at most, in metres a second.</summary>
    private const float FallMetresPerSecond = 20f;

    /// <summary>Where the pilot's head and shoulders, the gunner's chest and his muzzle are from the middle of the body, nose to −Z and the door on the left.</summary>
    public static readonly Vector3 PilotSeat = new(-0.42f, 0.2f, -2.55f), GunnerPlace = new(-1.05f, 0.05f, 0.1f), DoorMuzzle = new(-2.05f, 0.05f, 0.1f);

    /// <summary>How big a mark each makes, in metres.</summary>
    public const float PilotRadius = 0.4f, GunnerRadius = 0.5f;

    /// <summary>A helicopter's crew and how it leans, by its place in the level's list; null before the first step.</summary>
    public HelicopterCrew? CrewOf(int index) => _heliCrew?[index];

    /// <summary>Where a point of a helicopter, given from the middle of its body, is in the level now.</summary>
    public Vector3 HelicopterPoint(int index, Vector3 local) =>
        _heliCrew is null ? HelicopterAt(index) : HelicopterAt(index) + Vector3.Transform(local, TurnOf(_heliCrew[index]));

    private static Quaternion TurnOf(HelicopterCrew crew) => Quaternion.CreateFromYawPitchRoll(crew.Yaw, crew.Pitch, crew.Roll);

    /// <summary>A line in the level as a helicopter has it: from the middle of its body, nose to −Z.</summary>
    private void ToHelicopter(int index, Vector3 from, Vector3 direction, out Vector3 near, out Vector3 along)
    {
        Quaternion back = Quaternion.Inverse(TurnOf(_heliCrew![index]));
        near = Vector3.Transform(from - HelicopterAt(index), back);
        along = Vector3.Transform(direction, back);
    }

    /// <summary>Brings one round to where it can see the player, side on, and works the gun in its door.</summary>
    private void StepAttack(int index, HelicopterDef def, float stepSeconds)
    {
        HelicopterCrew crew = _heliCrew![index];
        crew.Orbit += stepSeconds;

        // It hangs between the player and the middle of the open ground, swinging slowly from side to side.
        Vector3 feet = Player.Position, middle = def.Round - feet;
        middle.Y = 0f;
        crew.Away = middle.Length() > 12f ? Vector3.Normalize(middle) : crew.Away;
        Vector3 off = Vector3.Transform(crew.Away, Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.6f * MathF.Sin(crew.Orbit * 0.28f)));
        Vector3 want = feet + off * AttackMetres;
        want = Beside(def, want, 1f);
        want.Y = MathF.Max(feet.Y + AttackAbove, GroundUnder(want) + AttackClearance);
        Vector3 pull = (want - HelicopterAt(index)) * 0.8f;
        pull = pull.Length() > AttackSpeed ? Vector3.Normalize(pull) * AttackSpeed : pull;
        Vector3 change = pull - crew.Velocity;
        float most = AttackPull * stepSeconds;
        crew.Velocity += change.Length() > most ? Vector3.Normalize(change) * most : change;
        _heliShift![index] += crew.Velocity * stepSeconds;
        Vector3 now = HelicopterAt(index);
        _heliShift[index] += Beside(def, now, 0f) - now;

        if (!crew.GunnerUp)
        {
            crew.ReliefIn -= stepSeconds;
            if (crew.GunnersLeft <= 0 && LastChance(def))
            {
                // Somebody else picks the gun up: a mission that wants one brought down is never left without one.
                crew.GunnersLeft = 1;
            }

            if (crew.GunnersLeft <= 0)
            {
                // Nobody left to fire: it has no business here.
                _heliHitAt![index] = _heliShift[index];
                Turn(index, HelicopterStage.Leaving);
            }
            else if (crew.ReliefIn <= 0f)
            {
                (crew.GunnerUp, crew.GunnerHealth, crew.NextShotIn) = (true, GunnerHealth, DoorGunFirstSeconds);
            }

            return;
        }

        StepDoorGun(index, crew, stepSeconds);
    }

    /// <summary>Whether an objective still open wants one brought down, and every other it could be has gone.</summary>
    private bool LastChance(HelicopterDef def)
    {
        foreach (ObjectiveDef objective in Level.Def.Mission?.Objectives ?? [])
        {
            if (objective.Kind != ObjectiveKind.Destroy || !objective.Targets.Contains(def.Id) || Missions.Mission.RankOf(objective.From) > Missions.Mission.RankOf(Difficulty.Name) || Mission.StateOf(objective.Id) != Missions.ObjectiveState.Open)
            {
                continue;
            }

            bool another = false;
            for (int h = 0; h < Level.Def.Helicopters.Count; h++)
            {
                another |= Level.Def.Helicopters[h].Id != def.Id && objective.Targets.Contains(Level.Def.Helicopters[h].Id) && HelicopterDoing(h) != HelicopterStage.Left;
            }

            return !another;
        }

        return false;
    }

    /// <summary>A place, or the nearest to it that is clear of what stands up in the open (<see cref="HelicopterDef.Clear"/>).</summary>
    private static Vector3 Beside(HelicopterDef def, Vector3 at, float more)
    {
        if (def.Clear is not Vector3 mast)
        {
            return at;
        }

        Vector2 off = new(at.X - mast.X, at.Z - mast.Z);
        float metres = off.Length(), least = mast.Y + more;
        if (metres >= least)
        {
            return at;
        }

        off = metres > 0.01f ? off / metres * least : new Vector2(least, 0f);
        return new Vector3(mast.X + off.X, at.Y, mast.Z + off.Y);
    }

    private void StepDoorGun(int index, HelicopterCrew crew, float stepSeconds)
    {
        Vector3 chest = Player.Position + Vector3.UnitY * (Player.Height * 0.62f);
        crew.AimAt = crew.AimAt == Vector3.Zero ? chest : crew.AimAt + (chest - crew.AimAt) * (1f - MathF.Exp(-stepSeconds / DoorGunLagSeconds));
        crew.NextShotIn -= stepSeconds;
        Vector3 muzzle = HelicopterPoint(index, DoorMuzzle), to = crew.AimAt - muzzle;
        float metres = to.Length();
        if (PlayerDead || crew.NextShotIn > 0f || metres > DoorGunMetres || metres < 1f)
        {
            return;
        }

        if (crew.BurstLeft == 0)
        {
            // Looked at from the player's end: a line up into the open sky leaves the level, and has met nothing.
            Vector3 up = Vector3.Normalize(muzzle - chest);
            if (Level.RayCast(State, chest, up, Vector3.Distance(muzzle, chest), Player.Room, out _))
            {
                crew.NextShotIn = 0.6f;
                return;
            }

            crew.BurstLeft = DoorGunBurst;
        }

        // The first few of a burst go wide: they are the warning.
        crew.BurstLeft--;
        crew.Shots++;
        crew.NextShotIn = crew.BurstLeft > 0 ? DoorGunRoundSeconds : DoorGunRestSeconds;
        float wide = DoorGunSpread * (crew.BurstLeft > DoorGunBurst - 4 ? 2.5f : 1f);
        Vector3 along = to / metres, right = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)), above = Vector3.Cross(right, along);
        Vector2 miss = _random.NextInDisc() * wide;
        Vector3 aim = Vector3.Normalize(along + right * miss.X + above * miss.Y);
        Events.Add(new SimEvent(SimEventKind.GuardFired, -1, muzzle, 1f, aim, DoorGunShot));
        // The same at every clearance: the men on the ground already hit harder on the higher ones.
        FireFromTheSky(muzzle, aim, DoorGunDamage * Level.Def.Helicopters[index].GunScale);
    }

    /// <summary>A round from somewhere that may be over the top of the level: it comes in where it first is in a room.</summary>
    private void FireFromTheSky(Vector3 from, Vector3 aim, float damage)
    {
        const float stride = 0.5f;
        float gone = 0f;
        int room = Level.FindRoom(from);
        while (room < 0 && gone < DoorGunMetres)
        {
            gone += stride;
            room = Level.FindRoom(from + aim * gone);
        }

        RayHit hit = default;
        bool world = room >= 0 && Level.RayCast(State, from + aim * gone, aim, GuardShotRange, room, out hit);
        float reach = world ? gone + hit.Distance : GuardShotRange;
        bool struck = !PlayerDead && RayHitsPlayer(from, aim, reach, out float at) && at <= reach;
        at = struck ? DistanceToPlayer(from, aim, reach) : reach;
        Events.Add(new SimEvent(SimEventKind.Tracer, -1, from, at, aim, Detail: 1));
        if (struck)
        {
            DoorGunHurt += damage;
            HurtPlayer(damage, -aim, from + aim * at);
        }
        else if (world)
        {
            StrikeWorld(hit, byGuard: true);
        }
    }

    private float DistanceToPlayer(Vector3 from, Vector3 aim, float reach) => RayHitsPlayer(from, aim, reach, out float at) ? at : reach;

    /// <summary>The highest ground under the open sky at a point in plan.</summary>
    private float GroundUnder(Vector3 at)
    {
        float highest = 0f;
        Vector2 plan = new(at.X, at.Z);
        for (int i = 0; i < Level.Rooms.Count; i++)
        {
            if (Level.Rooms[i].Def.OpenSky && Level.Rooms[i].ContainsPlan(plan, 0f))
            {
                highest = MathF.Max(highest, Level.Rooms[i].FloorAt(plan));
            }
        }

        return highest;
    }

    /// <summary>How one leans and which way it points: into the way it is going, side on to the player when it fights, and round and round as it falls.</summary>
    private void LeanHelicopter(int index, float stepSeconds)
    {
        HelicopterCrew crew = _heliCrew![index];
        HelicopterDef def = Level.Def.Helicopters[index];
        HelicopterStage stage = _heliStage![index];
        float clock = _heliClock![index], fly = MathF.Max(0.1f, def.FlySeconds);
        if (stage == HelicopterStage.Falling)
        {
            // Nobody has hold of it: it spins faster and faster, rolling as it goes.
            crew.Yaw += MathF.Min(7f, 1.5f + clock * 3.5f) * stepSeconds;
            crew.Roll += (0.55f * MathF.Sin(clock * 5f) + 0.25f - crew.Roll) * MathF.Min(1f, 5f * stepSeconds);
            crew.Pitch += (-0.35f - crew.Pitch) * MathF.Min(1f, 1.5f * stepSeconds);
            return;
        }

        if (stage == HelicopterStage.Sinking)
        {
            // Nose first, with the tail coming up out of the water after it.
            crew.Pitch += (-1.05f - crew.Pitch) * MathF.Min(1f, 0.9f * stepSeconds);
            crew.Roll += (0.22f - crew.Roll) * MathF.Min(1f, 1.2f * stepSeconds);
            return;
        }

        float hangs = def.HoverYaw * MathF.PI / 180f, yaw = hangs, pitch = 0f, roll = 0f;
        if (stage == HelicopterStage.Attacking)
        {
            // Its left side, where the door is, to the player; leaning that way so the gun looks down at them.
            Vector3 to = Player.Position - HelicopterAt(index);
            yaw = MathF.Atan2(to.Z, -to.X);
            Vector3 local = Vector3.Transform(crew.Velocity, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -crew.Yaw));
            pitch = Math.Clamp(local.Z * 0.022f, -0.3f, 0.25f);
            roll = 0.14f + Math.Clamp(-local.X * 0.02f, -0.25f, 0.25f);
        }
        else if (stage == HelicopterStage.Coming)
        {
            // Nose down and coming on, then up as it slows, and round to the way its ropes hang.
            float left = 1f - MathF.Min(1f, clock / fly);
            float heading = MathF.Atan2(def.From.X, def.From.Z);
            yaw = hangs + MathF.IEEERemainder(heading - hangs, MathF.Tau) * MathF.Min(1f, left * 3f);
            pitch = left > 0.4f ? -0.22f : 0.2f * MathF.Min(1f, left * 4f);
            crew.Yaw = clock < 0.1f ? yaw : crew.Yaw;
        }
        else if (stage == HelicopterStage.Leaving)
        {
            yaw = MathF.Atan2(-def.Away.X, -def.Away.Z);
            pitch = -0.25f;
        }

        crew.Yaw = TurnTowards(crew.Yaw, yaw, 1.5f * stepSeconds);
        float ease = MathF.Min(1f, 2.5f * stepSeconds);
        crew.Pitch += (pitch - crew.Pitch) * ease;
        crew.Roll += (roll - crew.Roll) * ease;
    }

    /// <summary>What a round of the player's does to a helicopter in its way: it rings off the hull, or finds the pilot or the man at the door. True if it stopped there.</summary>
    internal bool StrikeHelicopter(Vector3 from, Vector3 direction, float damage, ref float reach)
    {
        for (int h = 0; _heliCrew is not null && h < _heliCrew.Length; h++)
        {
            if (_heliBody![h] < 0 || _heliStage![h] is not (HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking or HelicopterStage.Leaving))
            {
                continue;
            }

            HelicopterCrew crew = _heliCrew[h];
            PropDef body = Level.Props[_heliBody[h]].Def;
            Vector3 half = (body.Max - body.Min) / 2f;
            ToHelicopter(h, from, direction, out Vector3 near, out Vector3 along);

            // The two men first, from the side they can be seen from: the open door and window on the left, or the glass ahead.
            // From below, behind or the far side there is a hull in the way.
            bool manned = GunnersOf(h) > 0;
            bool side = along.X > SeenFrom, ahead = along.Z > SeenFrom && near.Z < PilotSeat.Z;
            float mark = Level.Def.Helicopters[h].PilotMark > 0f ? Level.Def.Helicopters[h].PilotMark : PilotRadius;
            bool pilot = manned && (side || ahead) && Meets(near, along, PilotSeat, mark, reach, out float toPilot);
            bool gunner = manned && side && crew.GunnerUp && Meets(near, along, GunnerPlace, GunnerRadius, reach, out float toGunner);
            toPilot = pilot ? Vector3.Dot(PilotSeat - near, along) : reach;
            toGunner = gunner ? Vector3.Dot(GunnerPlace - near, along) : reach;
            if (pilot || gunner)
            {
                bool isPilot = pilot && (!gunner || toPilot < toGunner);
                reach = isPilot ? toPilot : toGunner;
                _boardHit = true;
                Events.Add(new SimEvent(SimEventKind.BulletHit, -1, from + direction * reach, reach, -direction, (int)SurfaceKind.Flesh));
                if (isPilot)
                {
                    crew.PilotHealth -= damage;
                    if (!crew.PilotUp)
                    {
                        Messages.Add(PilotDownMessage);
                        NoteHelicopterEnd(h, Achievements.HelicopterEnd.Pilot);
                        BringDown(h);
                    }
                }
                else if ((crew.GunnerHealth -= damage) <= 0f)
                {
                    (crew.GunnerUp, crew.ReliefIn, crew.BurstLeft) = (false, GunnerReliefSeconds, 0);
                    crew.GunnersLeft--;
                }

                return true;
            }

            bool met = HullMet(near, along, half, manned, 0f, reach, out float hull);
            if (TankMet(h, near, along, met ? hull : reach, out int which, out float tank))
            {
                reach = tank;
                _boardHit = true;
                Events.Add(new SimEvent(SimEventKind.BulletHit, -1, from + direction * tank, tank, -direction, (int)SurfaceKind.Metal, Prop: SimEvent.OnTheMove));
                HurtTank(h, which, damage);
                return true;
            }

            if (met)
            {
                reach = hull;
                Events.Add(new SimEvent(SimEventKind.BulletHit, -1, from + direction * hull, hull, -direction, (int)SurfaceKind.Metal, Prop: SimEvent.OnTheMove));
                return true;
            }
        }

        return false;
    }

    /// <summary>How squarely a line must come at the door, or the nose, to find the man there: about 27 degrees off the hull.</summary>
    private const float SeenFrom = 0.45f;

    /// <summary>The nose and the tail of the one HelicopterView draws, from the middle of its body: its box is only the part between.</summary>
    private static readonly (Vector3 Min, Vector3 Max)[] Ends = [(new(-0.8f, -1f, -4.9f), new(0.8f, 0.7f, -2.4f)), (new(-0.6f, -0.5f, 2.4f), new(0.6f, 1.1f, 5.6f)), (new(-0.3f, 0.2f, 5.6f), new(0.3f, 2.4f, 8.1f))];

    /// <summary>Whether a line, in the helicopter's own terms, meets any of its hull, and how far along.</summary>
    private static bool HullMet(Vector3 near, Vector3 along, Vector3 half, bool drawn, float margin, float within, out float at)
    {
        Vector3 more = new(margin);
        bool met = Crosses(near, along, -half - more, half + more, within, out at);
        at = met ? at : within;
        for (int i = 0; drawn && i < Ends.Length; i++)
        {
            if (Crosses(near, along, Ends[i].Min - more, Ends[i].Max + more, at, out float end))
            {
                (met, at) = (true, end);
            }
        }

        return met;
    }

    /// <summary>What the screen says when the pilot is shot.</summary>
    public const string PilotDownMessage = "THE PILOT IS DOWN";

    /// <summary>Whether a line passes within a distance of a point ahead of it.</summary>
    private static bool Meets(Vector3 from, Vector3 direction, Vector3 middle, float radius, float reach, out float at)
    {
        at = Vector3.Dot(middle - from, direction);
        return at > 0f && at <= reach && (middle - from - direction * at).LengthSquared() <= radius * radius;
    }
}