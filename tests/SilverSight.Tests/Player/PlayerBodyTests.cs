using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Player;

public sealed class PlayerBodyTests
{
    private const float Step = 1f / 60f;
    private const float North = 0f;
    private const float East = -MathF.PI / 2f;
    private const float West = MathF.PI / 2f;

    private static readonly PlayerTuning Tuning = PlayerTuning.Default;
    private static readonly PlayerCommand Forward = new(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);
    private static readonly PlayerCommand Back = new(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None);

    private static void Run(GameSim sim, PlayerCommand command, float seconds)
    {
        int steps = (int)MathF.Round(seconds / Step);
        for (int i = 0; i < steps; i++)
        {
            sim.Step(command, Step);
        }
    }

    private static PlayerCommand With(PlayerCommand command, CommandButtons buttons) => command with { Buttons = buttons };

    [Fact]
    public void Starts_OnTheFloor_AndStaysPutWhenIdle()
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0.5f, 5f), North);

        Run(sim, PlayerCommand.Idle, 1f);

        Assert.Equal(new Vector3(5f, 0f, 5f), sim.Player.Position);
        Assert.True(sim.Player.Grounded);
        Assert.Equal(Tuning.StandHeight - Tuning.EyeBelowTop, sim.Player.Eye.Y, 3);
    }

    [Fact]
    public void Runs_Walks_AndCrouches_AtTheirOwnSpeeds()
    {
        float Speed(CommandButtons buttons)
        {
            GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0f, 9f), North);
            Run(sim, With(Forward, buttons), 1f);
            return new Vector2(sim.Player.Velocity.X, sim.Player.Velocity.Z).Length();
        }

        Assert.Equal(Tuning.RunSpeed, Speed(CommandButtons.None), 2);
        Assert.Equal(Tuning.WalkSpeed, Speed(CommandButtons.Walk), 2);
        Assert.Equal(Tuning.CrouchSpeed, Speed(CommandButtons.Crouch), 2);
    }

    [Fact]
    public void Stops_ARadiusFromAWall()
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0f, 5f), North);

        Run(sim, Forward, 3f);

        Assert.Equal(Tuning.Radius, sim.Player.Position.Z, 3);
        Assert.Equal(5f, sim.Player.Position.X, 3);
    }

    [Fact]
    public void Slides_AlongAWall_WhenPushedIntoItAtAnAngle()
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(8f, 0f, 1f), MathF.PI / 4f);

        Run(sim, Forward, 1f);

        Assert.Equal(Tuning.Radius, sim.Player.Position.Z, 3);
        Assert.True(sim.Player.Position.X < 6f, $"x was {sim.Player.Position.X}");
    }

    [Fact]
    public void Rail_BlocksLikeAWall()
    {
        Level level = TestLevels.OneRoom(change: r => r with { OpenSky = true, RailEdges = [LevelBuilder.North] });
        GameSim sim = new(level, new Vector3(5f, 0f, 2f), North);

        Run(sim, Forward, 2f);

        Assert.Equal(Tuning.Radius, sim.Player.Position.Z, 3);
    }

    [Fact]
    public void Jump_ReachesItsHeight_Once_AndLandsWithEvents()
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0f, 5f), North);
        PlayerCommand jump = With(PlayerCommand.Idle, CommandButtons.Jump);

        float highest = 0f;
        for (int i = 0; i < 120; i++)
        {
            sim.Step(jump, Step);
            highest = MathF.Max(highest, sim.Player.Position.Y);
        }

        Assert.InRange(highest, Tuning.JumpHeight - 0.06f, Tuning.JumpHeight + 0.01f);
        Assert.True(sim.Player.Grounded);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.Jumped);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.Landed);
    }

    [Fact]
    public void Jump_IsStoppedByALowCeiling()
    {
        Level level = TestLevels.OneRoom(change: r => r with { CeilingY = 2f });
        GameSim sim = new(level, new Vector3(5f, 0f, 5f), North);

        float highestHead = 0f;
        for (int i = 0; i < 60; i++)
        {
            sim.Step(With(PlayerCommand.Idle, CommandButtons.Jump), Step);
            highestHead = MathF.Max(highestHead, sim.Player.Position.Y + sim.Player.Height);
        }

        Assert.InRange(highestHead, 1.95f, 2.0001f);
    }

    [Theory]
    [InlineData(0.2f, false, true)]
    [InlineData(0.4f, false, true)]
    [InlineData(0.6f, false, false)]
    [InlineData(0.6f, true, true)]
    [InlineData(0.9f, true, false)]
    public void Ledge_IsClimbedOnlyIfLowEnough(float ledge, bool jumping, bool expectUp)
    {
        LevelBuilder b = new("ledge");
        b.Box("low", 0f, 4f, 4f, 10f, 0f, 4f, TestLevels.Look);
        b.Box("high", 0f, 0f, 4f, 4f, ledge, 4f, TestLevels.Look);
        b.Link("low", "high");
        GameSim sim = new(TestLevels.Built(b), new Vector3(2f, 0f, 5.5f), North);

        // Run at it, pressing jump just before the edge when asked to.
        for (int i = 0; i < 120; i++)
        {
            bool press = jumping && i is >= 10 and < 14;
            sim.Step(press ? With(Forward, CommandButtons.Jump) : Forward, Step);
        }

        if (expectUp)
        {
            Assert.Equal(ledge, sim.Player.Position.Y, 3);
            Assert.True(sim.Player.Position.Z < 3.5f);
        }
        else
        {
            Assert.Equal(0f, sim.Player.Position.Y, 3);
            Assert.Equal(4f + Tuning.Radius, sim.Player.Position.Z, 2);
        }
    }

    [Fact]
    public void WalkingOffALedge_Falls_AndLands()
    {
        LevelBuilder b = new("drop");
        b.Box("high", 0f, 4f, 4f, 10f, 1.5f, 5f, TestLevels.Look);
        b.Box("low", 0f, 0f, 4f, 4f, 0f, 5f, TestLevels.Look);
        b.Link("low", "high");
        GameSim sim = new(TestLevels.Built(b), new Vector3(2f, 1.5f, 6f), North);

        Run(sim, Forward, 2f);

        Assert.Equal(0f, sim.Player.Position.Y, 3);
        SimEvent landed = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Landed);
        Assert.True(landed.Amount > 5f);
    }

    [Fact]
    public void Stairs_AreClimbedAndDescended_WithoutLeavingTheGround()
    {
        LevelBuilder b = new("stairs");
        b.Box("bottom", 0f, 4f, 2f, 8f, 0f, 6f, TestLevels.Look);
        IReadOnlyList<string> steps = b.Steps(
            "s", new Vector2(0f, 4f), -Vector2.UnitY, Vector2.UnitX, 2f, count: 10, tread: 0.25f, baseY: 0f, rise: 0.2f, 6f, TestLevels.Look);
        b.Box("top", 0f, -2.5f, 2f, 1.5f, 2.2f, 6f, TestLevels.Look);
        b.Link("bottom", steps[0]);
        b.Link(steps[^1], "top");
        GameSim sim = new(TestLevels.Built(b), new Vector3(1f, 0f, 6f), North);

        Run(sim, Forward, 2.5f);
        Assert.Equal(2.2f, sim.Player.Position.Y, 3);
        Assert.Equal("top", sim.Level.Rooms[sim.Player.Room].Def.Id);

        Run(sim, Back, 2.5f);
        Assert.Equal(0f, sim.Player.Position.Y, 3);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Landed);
    }

    [Fact]
    public void Ramp_CarriesTheFeetUpItsSlope()
    {
        LevelBuilder b = new("ramp");
        b.Box("flat", 0f, 5f, 3f, 9f, 0f, 6f, TestLevels.Look);
        b.Box("ramp", 0f, 0f, 3f, 5f, 0f, 6f, TestLevels.Look,
            r => r with { FloorAnchor = new Vector2(0f, 5f), FloorGradient = new Vector2(0f, -0.3f) });
        b.Link("flat", "ramp");
        GameSim sim = new(TestLevels.Built(b), new Vector3(1.5f, 0f, 7f), North);

        Run(sim, With(Forward, CommandButtons.Walk), 2f);

        float z = sim.Player.Position.Z;
        Assert.True(z < 4f);
        Assert.Equal((5f - z) * 0.3f, sim.Player.Position.Y, 3);
        Assert.True(sim.Player.Grounded);
    }

    [Fact]
    public void Doorway_LetsTheBodyThrough_ButNotTheWallBesideIt()
    {
        GameSim through = new(TestLevels.TwoRooms(), new Vector3(-3f, 0f, 3f), East);
        Run(through, Forward, 2f);
        Assert.Equal("east", through.Level.Rooms[through.Player.Room].Def.Id);

        GameSim beside = new(TestLevels.TwoRooms(), new Vector3(-3f, 0f, 1.5f), East);
        Run(beside, Forward, 2f);
        Assert.Equal(-Tuning.Radius, beside.Player.Position.X, 3);
    }

    [Fact]
    public void Doorway_Jamb_DoesNotSnagABodyWalkingThroughOffCentre()
    {
        // 0.25 m from the jamb with a 0.3 m radius: it must slide in, not stop.
        GameSim sim = new(TestLevels.TwoRooms(), new Vector3(-3f, 0f, 3.35f), East);

        Run(sim, Forward, 2f);

        Assert.Equal("east", sim.Level.Rooms[sim.Player.Room].Def.Id);
    }

    [Fact]
    public void LowOpening_NeedsACrouch_AndTheBodyCannotStandInside()
    {
        LevelBuilder b = new("vent");
        b.Box("a", 0f, 4f, 4f, 8f, 0f, 3f, TestLevels.Look);
        b.Box("vent", 1.5f, 1f, 2.5f, 4f, 0f, 1.2f, TestLevels.Look);
        b.Box("b", 0f, -3f, 4f, 1f, 0f, 3f, TestLevels.Look);
        b.Link("a", "vent");
        b.Link("vent", "b");

        GameSim standing = new(TestLevels.Built(b), new Vector3(2f, 0f, 6f), North);
        Run(standing, Forward, 2f);
        Assert.Equal(4f + Tuning.Radius, standing.Player.Position.Z, 2);

        GameSim crouching = new(TestLevels.Built(b), new Vector3(2f, 0f, 6f), North);
        Run(crouching, With(Forward, CommandButtons.Crouch), 1.6f);
        Assert.Equal("vent", crouching.Level.Rooms[crouching.Player.Room].Def.Id);

        // Letting go of crouch inside changes nothing until there is headroom.
        Run(crouching, PlayerCommand.Idle, 0.5f);
        Assert.True(crouching.Player.Height <= 1.2f);
        Run(crouching, Forward, 3f);
        Assert.Equal("b", crouching.Level.Rooms[crouching.Player.Room].Def.Id);
        Assert.Equal(Tuning.StandHeight, crouching.Player.Height, 3);
    }

    [Fact]
    public void Props_Block_OrAreSteppedOn_ByHeight()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Prop("tall", "room", new Vector3(1f, 0f, 3f), new Vector3(2f, 1f, 4f), "crate");
            b.Prop("low", "room", new Vector3(4.5f, 0f, 3f), new Vector3(5.5f, 0.3f, 4f), "crate");
            b.Prop("knee", "room", new Vector3(8f, 0f, 3f), new Vector3(9f, 0.6f, 4f), "crate");
        });

        GameSim blocked = new(level, new Vector3(1.5f, 0f, 6f), North);
        Run(blocked, Forward, 1.5f);
        Assert.Equal(4f + Tuning.Radius, blocked.Player.Position.Z, 3);

        GameSim stepped = new(level, new Vector3(5f, 0f, 6f), North);
        Run(stepped, With(Forward, CommandButtons.Walk), 1.1f);
        Assert.Equal(0.3f, stepped.Player.Position.Y, 3);
        Run(stepped, With(Forward, CommandButtons.Walk), 1f);
        Assert.Equal(0f, stepped.Player.Position.Y, 3);

        GameSim knee = new(level, new Vector3(8.5f, 0f, 5f), North);
        Run(knee, Forward, 1f);
        Assert.Equal(0f, knee.Player.Position.Y, 3);
        Assert.Equal(4f + Tuning.Radius, knee.Player.Position.Z, 3);

        // Back off, stop, then run and jump onto it.
        Run(knee, Back, 0.2f);
        Run(knee, PlayerCommand.Idle, 0.2f);
        Run(knee, Forward, 0.1f);
        Run(knee, With(Forward, CommandButtons.Jump), 0.05f);
        Run(knee, Forward, 0.2f);
        Assert.Equal(0.6f, knee.Player.Position.Y, 3);
        Assert.True(knee.Player.Grounded);
    }

    [Fact]
    public void Ladder_IsClimbedToTheRoomAbove_AndBackDownWithoutAFall()
    {
        LevelBuilder b = new("ladder");
        b.Box("shaft", 0f, 2f, 2f, 4f, 0f, 6f, TestLevels.Look);
        b.Box("upper", 0f, -2f, 2f, 2f, 3f, 6f, TestLevels.Look);
        b.Link("shaft", "upper");
        b.Ladder("rungs", "shaft", new Vector2(0.6f, 2f), new Vector2(1.4f, 2f), 0f, 3f, "ladder");
        GameSim sim = new(TestLevels.Built(b), new Vector3(1f, 0f, 3.5f), North);

        Run(sim, Forward, 0.5f);
        Assert.True(sim.Player.OnLadder);
        Run(sim, Forward, 2.5f);
        Assert.Equal("upper", sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(3f, sim.Player.Position.Y, 3);
        Assert.True(sim.Player.Grounded);

        // Turn round and walk back over the edge: the ladder catches the body and it climbs down.
        sim.Events.Clear();
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.PI, 0f, CommandButtons.None), Step);
        Run(sim, Forward, 3f);
        Assert.Equal("shaft", sim.Level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(0f, sim.Player.Position.Y, 3);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Landed && e.Amount > Tuning.LadderSpeed + 0.5f);
    }

    /// <summary>CARRIER's chain: a step to the side or a jump half-way up was a fall of ten metres on to the boat.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALadderThatIsHeldOnTo_IsNotJumpedOrSteppedOff(bool holds)
    {
        LevelBuilder b = new("chain");
        b.Box("shaft", -4f, 2f, 6f, 6f, 0f, 12f, TestLevels.Look);
        b.Box("upper", 0f, -2f, 2f, 2f, 9f, 12f, TestLevels.Look);
        b.Link("shaft", "upper");
        b.Ladder(new LadderDef("chain", "shaft", new Vector2(0.6f, 2f), new Vector2(1.4f, 2f), 0f, 9f, "ladder") { Speed = 0.5f, Holds = holds });
        GameSim sim = new(TestLevels.Built(b), new Vector3(1f, 0f, 2.5f), North);
        Run(sim, Forward, 3f);
        float up = sim.Player.Position.Y;
        Assert.InRange(up, 2.4f, 3.4f);

        Run(sim, PlayerCommand.Idle with { Move = Vector2.UnitX }, 1f);
        Run(sim, With(PlayerCommand.Idle, CommandButtons.Jump), 1f);
        Assert.Equal(holds, sim.Player.OnLadder);
        Assert.Equal(holds, MathF.Abs(sim.Player.Position.Y - up) < 0.1f);
    }

    [Fact]
    public void RandomWandering_NeverLeavesTheLevel_OrEntersAWall()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door", HoldSeconds: 1f));
        GameSim sim = new(level, new Vector3(-3f, 0f, 3f), East);
        Random random = new(12345);

        PlayerCommand command = PlayerCommand.Idle;
        for (int i = 0; i < 6000; i++)
        {
            if (i % 20 == 0)
            {
                CommandButtons buttons = (CommandButtons)random.Next(0, 128) & (CommandButtons.Jump | CommandButtons.Crouch | CommandButtons.Use | CommandButtons.Walk);
                command = new PlayerCommand(
                    new Vector2(random.NextSingle() * 2f - 1f, random.NextSingle() * 2f - 1f),
                    (random.NextSingle() - 0.5f) * 0.2f, 0f, buttons);
            }

            sim.Step(command, Step);

            Vector3 p = sim.Player.Position;
            Assert.True(sim.Player.Room >= 0, $"left the level at step {i}: {p}");
            Assert.InRange(p.Y, -0.001f, 1.3f);
            Assert.InRange(p.X, -6f + Tuning.Radius - 0.01f, 6.3f - Tuning.Radius + 0.01f);
            Assert.InRange(p.Z, Tuning.Radius - 0.01f, 6f - Tuning.Radius + 0.01f);
            bool inWall = p.X > -Tuning.Radius + 0.01f && p.X < 0.3f + Tuning.Radius - 0.01f && (p.Z < 2.4f + Tuning.Radius - 0.02f || p.Z > 3.6f - Tuning.Radius + 0.02f);
            Assert.False(inWall, $"inside the wall at step {i}: {p}");
        }
    }
}
