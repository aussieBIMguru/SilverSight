using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Actors;

/// <summary>Guards as bodies (R5 P1 and P3): they walk, find their way, open doors, and are solid.</summary>
public sealed class GuardBodyTests
{
    private const float Step = 1f / 60f;
    private static readonly RoomLook Look = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly GuardDef Dummy = new(GuardKind.Soldier, Dummy: true);

    /// <summary>Two 6 × 6 m rooms joined by a 1.2 m doorway at x = 0, with whatever else a test adds.</summary>
    private static Level TwoRooms(DoorDef? door, Action<LevelBuilder> extras)
    {
        LevelBuilder b = new("guards-two-rooms");
        b.Box("west", -6f, 0f, 0f, 6f, 0f, 3f, Look);
        b.Box("east", 0.3f, 0f, 6.3f, 6f, 0f, 3f, Look);
        b.Doorway("west", "east", new Vector2(0f, 3f), 1.2f, 2.1f, Look, door);
        extras(b);
        return TestLevels.Built(b);
    }

    private static GameSim Sim(Level level, Vector3? player = null) => new(level, player ?? new Vector3(-5.5f, 0f, 0.5f), 0f);

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            sim.Events.Clear();
        }
    }

    private static float PlanDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    [Fact]
    public void AGuard_WalksToWhereHeIsSent_FacingTheWayHeGoes_ThenStands()
    {
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(2f, 0f, 2f), 0f, Dummy));
        GameSim sim = Sim(level, new Vector3(9f, 0f, 9f));
        Vector3 goal = new(8f, 0f, 2f);

        Assert.True(sim.Guards.GoTo(0, goal, sim.Guards.Tuning.WalkSpeed));
        Run(sim, 1.5f);

        FigureState body = sim.Figures.States[0];
        Assert.Equal("guard_walk", body.ClipName);
        Assert.InRange(sim.Guards.All[0].Speed, 1.2f, 1.4f);

        // Going east: yaw −90° faces +X.
        Assert.Equal(-MathF.PI / 2f, MathF.IEEERemainder(body.Yaw, MathF.Tau), 1);

        Run(sim, 5f);
        Assert.True(PlanDistance(body.Position, goal) < 0.25f, $"he stopped at {body.Position}");
        Assert.Equal("idle", body.ClipName);
        Assert.Equal(0f, sim.Guards.All[0].Speed);
    }

    [Fact]
    public void AGuard_RunsWhenSentFast()
    {
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(1f, 0f, 5f), 0f, Dummy));
        GameSim sim = Sim(level, new Vector3(9f, 0f, 9f));

        sim.Guards.GoTo(0, new Vector3(9f, 0f, 5f), sim.Guards.Tuning.RunSpeed);
        Run(sim, 1f);

        Assert.Equal("guard_run", sim.Figures.States[0].ClipName);
        Assert.True(sim.Guards.All[0].Speed > 4f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InAWalkOrALimp_ThePlantedFootStaysWhereItWasPut(bool limp)
    {
        Gait gait = limp ? GuardClips.Limp : GuardClips.Walk;
        Pose pose = new();
        Span<Matrix4x4> parts = stackalloc Matrix4x4[Skeleton.PartCount];

        // The left foot comes down in front at the start of the loop and stays down for the first half,
        // while the body travels half a stride forward (−Z) over it.
        float least = float.MaxValue, most = float.MinValue;
        for (int i = 0; i <= 20; i++)
        {
            float share = i / 20f * 0.5f;
            gait.Clip.Sample(share * gait.Clip.Length, pose);
            pose.PlaceParts(Skeleton.Human, Matrix4x4.CreateTranslation(0f, 0f, -share * gait.StrideMetres), parts);
            float footZ = parts[(int)BodyPart.FootLeft].Translation.Z;
            least = MathF.Min(least, footZ);
            most = MathF.Max(most, footZ);
        }

        Assert.True(most - least < 0.09f, $"the planted foot slid {most - least:0.000} m");
    }

    [Fact]
    public void AWalkingGuard_CoversAStrideEachLoopOfHisClip()
    {
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(1f, 0f, 5f), -90f, Dummy));
        GameSim sim = Sim(level, new Vector3(9f, 0f, 9f));
        sim.Guards.GoTo(0, new Vector3(9f, 0f, 5f), sim.Guards.Tuning.WalkSpeed);
        Run(sim, 1f);

        // At a steady walk the clip runs at speed ÷ stride loops a second, whatever the speed is.
        Vector3 from = sim.Figures.States[0].Position;
        Run(sim, GuardClips.Walk.StrideMetres / sim.Guards.All[0].Speed);
        Assert.Equal(GuardClips.Walk.StrideMetres, PlanDistance(from, sim.Figures.States[0].Position), 1);
    }

    [Fact]
    public void AGuard_GoesRoundACrate_NotThroughIt()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Prop("crate", "room", new Vector3(4f, 0f, 3f), new Vector3(6f, 1.2f, 7f), "crate_wood");
            b.Guard("g", "room", new Vector3(2f, 0f, 5f), 0f, Dummy);
        });
        GameSim sim = Sim(level, new Vector3(9f, 0f, 0.6f));
        Vector3 goal = new(8f, 0f, 5f);

        Assert.True(sim.Guards.GoTo(0, goal, sim.Guards.Tuning.WalkSpeed));
        Assert.True(sim.Guards.All[0].Path.Count >= 3, "the path should turn at the crate's corners");

        FigureState body = sim.Figures.States[0];
        for (int i = 0; i < 60 * 12; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            bool inside = body.Position.X > 4.05f && body.Position.X < 5.95f && body.Position.Z > 3.05f && body.Position.Z < 6.95f;
            Assert.False(inside, $"he walked into the crate at {body.Position}");
        }

        Assert.True(PlanDistance(body.Position, goal) < 0.25f, $"he stopped at {body.Position}");
        Assert.Equal(0, sim.Guards.All[0].Replans);
    }

    [Theory]
    [InlineData(DoorKind.Slide)]
    [InlineData(DoorKind.Swing)]
    public void AGuard_OpensADoorOnHisWay_WaitsForIt_AndGoesThrough(DoorKind kind)
    {
        Level level = TwoRooms(new DoorDef(kind, "door_metal"), b => b.Guard("g", "west", new Vector3(-3f, 0f, 3f), 0f, Dummy));
        GameSim sim = Sim(level);
        Vector3 goal = new(4f, 0f, 3f);

        Assert.True(sim.Guards.GoTo(0, goal, sim.Guards.Tuning.WalkSpeed));
        bool opened = false;
        for (int i = 0; i < 60 * 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            opened |= sim.Events.Any(e => e.Kind == SimEventKind.DoorOpening);
            sim.Events.Clear();
        }

        Assert.True(opened, "nobody else was there to open it");
        Assert.Equal(level.RoomIndex("east"), sim.Figures.States[0].Room);
        Assert.True(PlanDistance(sim.Figures.States[0].Position, goal) < 0.25f);
    }

    [Fact]
    public void TwoGuards_MeetingInADoorway_BothGetThrough()
    {
        Level level = TwoRooms(null, b =>
        {
            b.Guard("a", "west", new Vector3(-3f, 0f, 3f), 0f, Dummy);
            b.Guard("b", "east", new Vector3(3.3f, 0f, 3f), 0f, Dummy);
        });
        GameSim sim = Sim(level);
        Vector3 eastGoal = new(4.5f, 0f, 3f), westGoal = new(-4.5f, 0f, 3f);
        sim.Guards.GoTo(0, eastGoal, sim.Guards.Tuning.WalkSpeed);
        sim.Guards.GoTo(1, westGoal, sim.Guards.Tuning.WalkSpeed);

        Run(sim, 14f);

        Assert.True(PlanDistance(sim.Figures.States[0].Position, eastGoal) < 0.3f, $"a is at {sim.Figures.States[0].Position}");
        Assert.True(PlanDistance(sim.Figures.States[1].Position, westGoal) < 0.3f, $"b is at {sim.Figures.States[1].Position}");
    }

    [Fact]
    public void ThereIsNoWay_UpALedge_OrThroughAnOpeningTooLowToStandIn()
    {
        LevelBuilder b = new("no-way");
        b.Box("low", 0f, 0f, 6f, 6f, 0f, 3f, Look);
        b.Box("high", 6f, 0f, 12f, 6f, 1.5f, 4.5f, Look);
        b.Box("duct", 0f, 6f, 6f, 7f, 0f, 1.1f, Look);
        b.Box("beyond", 0f, 7f, 6f, 13f, 0f, 3f, Look);
        b.Link("low", "high");
        b.Link("low", "duct");
        b.Link("duct", "beyond");
        b.Guard("g", "low", new Vector3(3f, 0f, 3f), 0f, Dummy);
        GameSim sim = Sim(TestLevels.Built(b), new Vector3(1f, 0f, 1f));

        Assert.False(sim.Guards.GoTo(0, new Vector3(9f, 1.5f, 3f), 1.4f));
        Assert.False(sim.Guards.GoTo(0, new Vector3(3f, 0f, 10f), 1.4f));
        Assert.True(sim.Guards.GoTo(0, new Vector3(5f, 0f, 5f), 1.4f));
    }

    [Fact]
    public void ThePlayer_CannotWalkThroughAGuard_ButCanOnceHeIsDown()
    {
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(5f, 0f, 5f), 0f, Dummy));
        GameSim sim = Sim(level, new Vector3(5f, 0f, 8f));
        PlayerCommand forward = new(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);

        Run(sim, 3f, forward);
        float reach = sim.Player.Tuning.Radius + Figures.BodyRadius;
        Assert.True(sim.Player.Position.Z > 5f + reach - 0.05f, $"the player got to z = {sim.Player.Position.Z:0.00}");
        Assert.Equal(new Vector3(5f, 0f, 5f), sim.Figures.States[0].Position);

        sim.Figures.KnockOut(0, sim.Seconds, null);
        Run(sim, 3f, forward);
        Assert.True(sim.Player.Position.Z < 4f, "a man on the floor is not in the way");
    }

    [Fact]
    public void AShot_HitsAGuardWhereHeIsNow_NotWhereHeStarted()
    {
        // He starts out of the line of fire, behind a point the shot would pass, and walks into it.
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(5f, 0f, 0.6f), 0f, Dummy));
        GameSim sim = Sim(level, new Vector3(5f, 0f, 8f));
        sim.Guards.GoTo(0, new Vector3(5f, 0f, 4f), 1.4f);
        Run(sim, 5f);
        Assert.True(PlanDistance(sim.Figures.States[0].Position, new Vector3(5f, 0f, 4f)) < 0.25f);

        // Aim a little down, at the chest, and fire. The bullet stops about four metres out, not seven.
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, -0.12f, CommandButtons.None), Step);
        sim.Events.Clear();
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);

        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.InRange(hit.Amount, 3.5f, 4.5f);

        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.BulletHit && e.Subject == 0);
    }

    [Fact]
    public void ADeadGuard_SettlesAndIsNeverPosedAgain()
    {
        Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(5f, 0f, 5f), 0f, Dummy));
        GameSim sim = Sim(level, new Vector3(1f, 0f, 1f));
        Run(sim, 0.5f);

        sim.Figures.Hurt(0, 500f, sim.Seconds, null);
        Run(sim, 4f);

        FigureState body = sim.Figures.States[0];
        Assert.True(body.Settled);
        Assert.Equal(GuardMind.Down, sim.Guards.All[0].Mind);
        Assert.False(body.Solid);

        Quaternion before = body.Pose[BodyPart.Pelvis];
        double clipTime = body.ClipFinished ? 1.0 : 0.0;
        Run(sim, 2f);
        Assert.Equal(before, body.Pose[BodyPart.Pelvis]);
        Assert.Equal(1.0, clipTime);
    }

    [Fact]
    public void SteppingGuards_AllocatesNothing()
    {
        Level level = TwoRooms(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            for (int i = 0; i < 6; i++)
            {
                b.Pad($"w{i}", "west", new Vector3(-5f + i * 0.8f, 0f, 1f + i * 0.8f), 0f);
                b.Pad($"e{i}", "east", new Vector3(1.2f + i * 0.8f, 0f, 5f - i * 0.8f), 0f);
                b.Guard($"a{i}", "west", new Vector3(-5f + i * 0.8f, 0f, 1f + i * 0.8f), 0f, new GuardDef(GuardKind.Soldier, [$"w{i}", $"e{i}"], Dummy: true));
                b.Guard($"b{i}", "east", new Vector3(1.2f + i * 0.8f, 0f, 5f - i * 0.8f), 0f, new GuardDef(GuardKind.Officer, [$"e{i}", $"w{i}"], Dummy: true));
            }
        });
        GameSim sim = Sim(level);
        Run(sim, 20f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 600; i++)
        {
            sim.Guards.Step(new PlayerSeen(sim.Player.Position, sim.Player.Eye, 1.8f, sim.Player.Room, 0f, false, 0f, -Vector3.UnitZ, true), Step, sim.Seconds, sim.Events);
            sim.Figures.Step(Step);
            sim.Events.Clear();
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated < 2048, $"600 steps of 12 guards allocated {allocated} bytes");
    }
}
