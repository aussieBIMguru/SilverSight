using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a snowmobile with men on it is doing.</summary>
public enum SledStage
{
    /// <summary>Not called yet.</summary>
    Waiting,
    /// <summary>Coming in, or on its round.</summary>
    Running,
    /// <summary>Nobody has the bars: straight on until it hits something.</summary>
    Riderless,
    /// <summary>The man on the back is gone, and the driver is making off the way they came.</summary>
    Leaving,
    /// <summary>Away.</summary>
    Gone,
    /// <summary>In pieces.</summary>
    Wrecked,
}

/// <summary>Where a snowmobile with men on it is, for the view, the sound and tests.</summary>
/// <param name="Stage">What it is doing.</param>
/// <param name="At">Under its middle, on the ground.</param>
/// <param name="Yaw">Which way its nose points, in radians.</param>
/// <param name="Pitch">How far its nose is up, in radians.</param>
/// <param name="Speed">Metres a second.</param>
/// <param name="Health">What the machine can still take.</param>
public readonly record struct SledSeen(SledStage Stage, Vector3 At, float Yaw, float Pitch, float Speed, float Health);

// Snowmobiles with men on them who fight (SledDef; SURFACE, R56): the machine and where it goes. What the men do on it is
// Actors/Guards.Ride.cs. The player's own way out on one is GameSim.RideOut.cs. Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>Half the size of what a round strikes of the machine itself, in metres, and how high its middle is.</summary>
    public static readonly Vector3 SledHalf = new(0.45f, 0.4f, 1.35f);

    /// <inheritdoc cref="SledHalf"/>
    public const float SledMiddle = 0.45f;

    /// <summary>What being run into does, how near its line it does it in metres, how hard it throws in metres a second, and seconds before it can again.</summary>
    public const float SledRamDamage = 28f, SledRamMetres = 1f, SledRamShove = 7f, SledRamAgain = 1.5f;

    /// <summary>The blast as one crashes or gives out: its reach in metres, and what it does at the middle.</summary>
    public const float SledBlastRadius = 4.5f, SledBlastDamage = 90f;

    /// <summary>How high over the ground that is, in metres; and how much harder than a man a machine takes somebody else's blast.</summary>
    private const float SledBlastHigh = 0.6f, SledBlastFelt = 2f;

    /// <summary>How far ahead of one men on foot get out of its way, in metres.</summary>
    private const float SledClearsMetres = 6f;

    /// <summary>The slowest that hurts to be run into, in metres a second; and how near a wreck's middle anybody can stand, in metres.</summary>
    private const float SledRamSlowest = 3f, SledWreckMetres = 1f;

    /// <summary>With nobody at the bars: how much faster than usual it gets, and how much of its usual quickening it has.</summary>
    private const float RiderlessFaster = 1.25f, RiderlessQuickens = 0.5f;

    /// <summary>How much of the way to the slope of the ground it tips in a step.</summary>
    private const float SledTips = 0.25f;

    /// <summary>The longest one goes on with nobody at the bars, in seconds.</summary>
    private const float RiderlessMostSeconds = 14f;

    /// <summary>How quickly it gathers speed, in metres a second squared; how fast it turns, in radians a second; how far ahead along the way it steers, in metres.</summary>
    private const float SledQuickens = 9f, SledTurns = 3f, SledSteersAhead = 3f;

    /// <summary>How much of what one is off the line out goes in a second.</summary>
    private const float SledOffGoes = 2f;

    /// <summary>Where the two sit, from its middle, in metres: how high, and how far back.</summary>
    private const float SledSeatHeight = 0.24f, SledDriverBack = 0.22f, SledPassengerBack = 0.74f;

    /// <summary>What a man whose machine goes from under him takes: more than anyone has.</summary>
    private const float SledCrashHurt = 1000f;

    /// <summary>How long a piece of its way is, in metres, once that is measured.</summary>
    private const float SledPieceMetres = 0.5f;

    private Sled[]? _sledRuns;

    /// <summary>Where one of the level's snowmobiles with men on them is, and what it is doing.</summary>
    public SledSeen SledAt(int index)
    {
        if (_sledRuns is null)
        {
            return default;
        }

        Sled sled = _sledRuns[index];
        return new SledSeen(sled.Stage, sled.At, sled.Yaw, sled.Pitch, sled.Speed, sled.Health);
    }

    private void StepSleds(float stepSeconds)
    {
        IReadOnlyList<SledDef> all = Level.Def.Sleds;
        if (all.Count == 0)
        {
            return;
        }

        _sledRuns ??= [.. all.Select(def => new Sled(def, GuardNamed(def.Driver), def.Passenger is string passenger ? GuardNamed(passenger) : -1))];
        for (int i = 0; i < _sledRuns.Length; i++)
        {
            Sled sled = _sledRuns[i];
            sled.Clock += stepSeconds;
            sled.RamIn = MathF.Max(0f, sled.RamIn - stepSeconds);
            switch (sled.Stage)
            {
                case SledStage.Waiting:
                    if (SledCalled(sled))
                    {
                        SetOff(i, sled);
                    }

                    break;

                case SledStage.Running or SledStage.Leaving:
                    if (!OnIt(sled.Driver))
                    {
                        TurnSled(i, sled, SledStage.Riderless);
                        break;
                    }

                    FollowTheWay(i, sled, stepSeconds);
                    break;

                case SledStage.Riderless:
                    GoStraightOn(i, sled, stepSeconds);
                    break;
            }

            if (sled.Stage is SledStage.Running or SledStage.Leaving or SledStage.Riderless)
            {
                SeatThem(sled);
                RamThePlayer(sled);
                Guards.StandAside(sled.At, sled.Forward * sled.Speed, SledClearsMetres);
            }
            else if (sled.Stage == SledStage.Wrecked)
            {
                KeepOffTheWreck(sled, stepSeconds);
            }
        }
    }

    private int GuardNamed(string id)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (Guards.All[g].Id == id)
            {
                return g;
            }
        }

        return -1;
    }

    /// <summary>Whether a man is alive and in his seat.</summary>
    private bool OnIt(int guard) => guard >= 0 && Guards.All[guard].Ride != RideSeat.None && !Figures.States[Guards.All[guard].Figure].IsDown;

    private bool SledCalled(Sled sled)
    {
        SledDef def = sled.Def;
        if (PlayerDead || Guards.Frozen || FinaleBegun || sled.Driver < 0 || Mission.RankOf(def.From) > Mission.RankOf(Difficulty.Name) || !HasReached(def.After, def.AfterCount))
        {
            return false;
        }

        sled.Due = sled.Due > 0.0 ? sled.Due : Seconds + def.AfterSeconds + 1e-3;
        sled.Boxed |= def.Boxes.Length == 0;
        foreach (float[] box in def.Boxes)
        {
            sled.Boxed |= PlayerWithin(box, []);
        }

        return sled.Boxed && Seconds >= sled.Due;
    }

    private void SetOff(int index, Sled sled)
    {
        if (sled.Def.Way.Length < SledDef.FewestPlaces)
        {
            sled.Stage = SledStage.Gone;
            return;
        }

        sled.Measure();
        Vector2 first = sled.Point(0f), next = sled.Point(1f);
        sled.Room = RoomInPlan(first);
        if (sled.Room < 0)
        {
            // Its way starts nowhere: the level's own check says so, and nobody is left waiting for it.
            sled.Stage = SledStage.Gone;
            return;
        }

        sled.At = new Vector3(first.X, Level.Rooms[sled.Room].FloorAt(first), first.Y);
        sled.Yaw = MathF.Atan2(-(next.X - first.X), -(next.Y - first.Y));
        sled.Speed = sled.Def.Speed;
        sled.Health = sled.Def.Health;
        Guards.BeginRide(sled.Driver, RideSeat.Driver);
        if (sled.Passenger >= 0)
        {
            Guards.BeginRide(sled.Passenger, RideSeat.Passenger);
        }

        TurnSled(index, sled, SledStage.Running);
        if (sled.Def.Message.Length > 0)
        {
            Messages.Add(sled.Def.Message);
        }
    }

    private int RoomInPlan(Vector2 at)
    {
        for (int r = 0; r < Level.Rooms.Count; r++)
        {
            if (Level.Rooms[r].ContainsPlan(at))
            {
                return r;
            }
        }

        return -1;
    }

    private void FollowTheWay(int index, Sled sled, float stepSeconds)
    {
        sled.Speed = MathF.Min(sled.Def.Speed, sled.Speed + SledQuickens * stepSeconds);
        if (sled.Stage == SledStage.Running && sled.Passenger >= 0 && !OnIt(sled.Passenger))
        {
            TurnSled(index, sled, SledStage.Leaving);
        }

        if (!sled.GoingOut && sled.Def.Hunts.Length == 4 && (sled.Hunting || (sled.HasWayIn && sled.Along >= sled.LoopStart)))
        {
            DriveAtWill(index, sled, stepSeconds);
            return;
        }

        float to = sled.Along + sled.Speed * stepSeconds;
        if (sled.Stage == SledStage.Leaving && sled.HasWayIn)
        {
            // Round to where it joined, and back out along that. Still on the way in, it goes once round first: to turn there it would have to jump.
            if (!sled.GoingOut && to >= sled.WholeMetres)
            {
                (sled.GoingOut, sled.Along, to) = (true, sled.LoopStart, sled.LoopStart);
            }

            if (sled.GoingOut)
            {
                to = sled.Along - sled.Speed * stepSeconds;
                if (to <= 0f)
                {
                    RideOff(index, sled);
                    return;
                }
            }
        }

        sled.Along = sled.GoingOut ? to : sled.Wrap(to);
        Vector2 at = sled.Point(sled.Along), ahead = sled.Point(sled.GoingOut ? MathF.Max(0f, sled.Along - SledSteersAhead) : sled.Wrap(sled.Along + SledSteersAhead));
        Vector2 way = ahead - at;
        if (way.LengthSquared() > 1e-4f)
        {
            float turn = MathF.IEEERemainder(MathF.Atan2(-way.X, -way.Y) - sled.Yaw, MathF.Tau);
            sled.Yaw += Math.Clamp(turn, -SledTurns * stepSeconds, SledTurns * stepSeconds);
        }

        sled.Off *= MathF.Max(0f, 1f - SledOffGoes * stepSeconds);
        if (!Settle(sled, at + sled.Off))
        {
            Crash(index, sled);
        }
    }

    /// <summary>Puts it on the ground at a place in plan, tipped as the ground is. False if there is no ground there.</summary>
    private bool Settle(Sled sled, Vector2 at)
    {
        int room = Level.FindRoom(new Vector3(at.X, sled.At.Y + 0.6f, at.Y), sled.Room, 1.2f);
        if (room < 0)
        {
            return false;
        }

        sled.Room = room;
        sled.At = new Vector3(at.X, Level.Rooms[room].FloorAt(at), at.Y);
        Vector3 forward = sled.Forward;
        Vector2 nose = at + new Vector2(forward.X, forward.Z) * 1.1f, tail = at - new Vector2(forward.X, forward.Z) * 1.1f;
        float rise = MathF.Atan2(FloorNear(sled, nose) - FloorNear(sled, tail), 2.2f);
        sled.Pitch += (rise - sled.Pitch) * SledTips;
        return true;
    }

    private float FloorNear(Sled sled, Vector2 at)
    {
        int room = Level.FindRoom(new Vector3(at.X, sled.At.Y + 0.6f, at.Y), sled.Room, 1.2f);
        return room >= 0 ? Level.Rooms[room].FloorAt(at) : sled.At.Y;
    }

    private void GoStraightOn(int index, Sled sled, float stepSeconds)
    {
        // Whoever fell off it had his hand on the throttle.
        sled.Speed = MathF.Min(sled.Def.Speed * RiderlessFaster, sled.Speed + SledQuickens * RiderlessQuickens * stepSeconds);
        Vector3 forward = sled.Forward;
        Vector2 plan = new(forward.X, forward.Z), to = new Vector2(sled.At.X, sled.At.Z) + plan * (sled.Speed * stepSeconds);
        bool stopped = sled.Clock >= RiderlessMostSeconds;
        foreach (Vector3 obstacle in sled.Def.Obstacles)
        {
            stopped |= Vector2.Distance(to + plan, new Vector2(obstacle.X, obstacle.Y)) < obstacle.Z;
        }

        Vector3 along = Vector3.Normalize(forward + Vector3.UnitY * MathF.Tan(sled.Pitch));
        stopped |= Level.RayCast(State, sled.At + Vector3.UnitY * 0.55f, along, SledHalf.Z + 0.3f, sled.Room, out RayHit hit) && hit.Kind != RayHitKind.Floor;
        if (stopped || !Settle(sled, to))
        {
            Crash(index, sled);
        }
    }

    private void RideOff(int index, Sled sled)
    {
        Guards.RideAway(sled.Driver);
        sled.Speed = 0f;
        TurnSled(index, sled, SledStage.Gone);
    }

    /// <summary>It has hit something, or given out: it goes up, and whoever is still on it with it.</summary>
    /// <param name="index">Which.</param>
    /// <param name="sled">The same one.</param>
    /// <param name="byPlayer">Whether the player shot or blew it to pieces: then all it kills is theirs, and otherwise none of it.</param>
    private void Crash(int index, Sled sled, bool byPlayer = false)
    {
        sled.Speed = 0f;
        sled.InADoorway = LiesInADoorway(sled.At);
        sled.ByPlayer = byPlayer;
        TurnSled(index, sled, SledStage.Wrecked);
        Achievements.Harm before = Blame(byPlayer ? new Achievements.Harm(Achievements.HarmKind.Blast, Achievements.Harm.Sled) : default);
        foreach (int guard in (ReadOnlySpan<int>)[sled.Driver, sled.Passenger])
        {
            if (OnIt(guard))
            {
                int figure = Guards.All[guard].Figure;
                if (!byPlayer)
                {
                    Mission.NoteGuardHit(figure, Tick);
                }

                bool died = Figures.Hurt(figure, SledCrashHurt, Seconds, Events);
                Guards.OnBlast(figure, sled.At, died, Events);
            }
        }

        Explode(new Blast(sled.At + Vector3.UnitY * SledBlastHigh, sled.Room, SledBlastRadius, SledBlastDamage) { ByGuard = !byPlayer, By = Achievements.Harm.Sled });
        Figures.Doing = before;
    }

    private void SeatThem(Sled sled)
    {
        Vector3 forward = sled.Forward;
        float slope = MathF.Tan(sled.Pitch);
        Seat(sled.Driver, SledDriverBack);
        Seat(sled.Passenger, SledPassengerBack);

        void Seat(int guard, float back)
        {
            if (OnIt(guard))
            {
                Guards.SetRide(guard, sled.At - forward * back + Vector3.UnitY * (SledSeatHeight - back * slope), sled.Yaw, sled.Room, forward * sled.Speed);
            }
        }
    }

    private void RamThePlayer(Sled sled)
    {
        Vector3 off = Player.Position - sled.At;
        if (PlayerDead || sled.RamIn > 0f || sled.Speed < SledRamSlowest || MathF.Abs(off.Y) > 1f)
        {
            return;
        }

        Vector3 forward = sled.Forward;
        Vector2 way = new(forward.X, forward.Z), to = new(off.X, off.Z), across = new(-way.Y, way.X);
        float ahead = Vector2.Dot(to, way), side = Vector2.Dot(to, across);
        if (MathF.Abs(ahead) > SledHalf.Z + Player.Tuning.Radius || MathF.Abs(side) > SledRamMetres)
        {
            return;
        }

        sled.RamIn = SledRamAgain;
        HurtPlayer(SledRamDamage, -forward, Player.Position + Vector3.UnitY * 0.6f, cause: DeathCauses.RunDown);
        Player.Shove((across * (side < 0f ? -1f : 1f) + way * 0.5f) * SledRamShove);
    }

    /// <summary>A round against the machines: the nearest it meets, if that is nearer than what it would otherwise strike.</summary>
    private bool StrikeSled(Vector3 from, Vector3 direction, float damage, ref float reach)
    {
        int struck = -1;
        for (int i = 0; _sledRuns is not null && i < _sledRuns.Length; i++)
        {
            Sled sled = _sledRuns[i];
            if (sled.Stage is not (SledStage.Running or SledStage.Leaving or SledStage.Riderless))
            {
                continue;
            }

            Matrix4x4 into = Matrix4x4.CreateRotationY(-sled.Yaw) * Matrix4x4.CreateRotationX(-sled.Pitch);
            Vector3 near = Vector3.Transform(from - sled.At, into) - Vector3.UnitY * SledMiddle, along = Vector3.TransformNormal(direction, into);
            if (Crosses(near, along, -SledHalf, SledHalf, reach, out float at))
            {
                (struck, reach) = (i, at);
            }
        }

        if (struck < 0)
        {
            return false;
        }

        _boardHit = true;
        Events.Add(new SimEvent(SimEventKind.BulletHit, -1, from + direction * reach, reach, -direction, (int)SurfaceKind.Metal, Prop: SimEvent.OnTheMove));
        HurtSled(struck, damage, byPlayer: true);
        return true;
    }

    private void HurtSled(int index, float damage, bool byPlayer)
    {
        Sled sled = _sledRuns![index];
        sled.Health -= damage;
        if (sled.Health <= 0f)
        {
            Crash(index, sled, byPlayer);
        }
    }

    private void BlastSleds(in Blast blast)
    {
        for (int i = 0; _sledRuns is not null && i < _sledRuns.Length; i++)
        {
            Sled sled = _sledRuns[i];
            if (sled.Stage is SledStage.Running or SledStage.Leaving or SledStage.Riderless && Felt(blast, sled.At + Vector3.UnitY * 0.8f, out float share))
            {
                HurtSled(i, blast.Damage * share * SledBlastFelt, byPlayer: !blast.ByGuard);
            }
        }
    }

    private void TurnSled(int index, Sled sled, SledStage stage)
    {
        (sled.Stage, sled.Clock) = (stage, 0f);
        Events.Add(new SimEvent(SimEventKind.Sled, index, sled.At, sled.Speed, Detail: (int)stage));
    }
}
