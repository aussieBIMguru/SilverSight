using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class DoorsTests
{
    private const float Step = 1f / 60f;
    private const float East = -MathF.PI / 2f;

    private static readonly DoorDef Door = new(DoorKind.Slide, "door", OpenSeconds: 0.5f, HoldSeconds: 2f);
    private static readonly PlayerCommand Use = new(Vector2.Zero, 0f, 0f, CommandButtons.Use);
    private static readonly PlayerCommand Forward = new(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);

    private static void Run(GameSim sim, PlayerCommand command, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command, Step);
        }
    }

    [Fact]
    public void Use_OpensTheDoorAhead_ThenItHoldsAndCloses()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door), new Vector3(-1f, 0f, 3f), East);

        sim.Step(Use, Step);
        Assert.Equal(DoorPhase.Opening, sim.Doors.Phase(0));

        Run(sim, PlayerCommand.Idle, 0.6f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));
        Assert.Equal(1f, sim.State.DoorOpen[0]);

        Run(sim, PlayerCommand.Idle, 1.5f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));

        Run(sim, PlayerCommand.Idle, 1.2f);
        Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(0));
        Assert.Equal(0f, sim.State.DoorOpen[0]);

        SimEventKind[] kinds = [.. sim.Events.Select(e => e.Kind)];
        Assert.Equal([SimEventKind.DoorOpening, SimEventKind.DoorOpened, SimEventKind.DoorClosing, SimEventKind.DoorClosed], kinds);
    }

    [Fact]
    public void Use_DoesNothing_OutOfReachOrFacingAway()
    {
        GameSim far = new(TestLevels.TwoRooms(Door), new Vector3(-4f, 0f, 3f), East);
        far.Step(Use, Step);
        Assert.Equal(DoorPhase.Closed, far.Doors.Phase(0));

        GameSim away = new(TestLevels.TwoRooms(Door), new Vector3(-1f, 0f, 3f), -East);
        away.Step(Use, Step);
        Assert.Equal(DoorPhase.Closed, away.Doors.Phase(0));
    }

    [Fact]
    public void HoldingUse_CountsAsOnePress()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door), new Vector3(-1f, 0f, 3f), East);

        Run(sim, Use, 0.2f);

        Assert.Equal(DoorPhase.Opening, sim.Doors.Phase(0));
    }

    [Fact]
    public void ShutDoor_BlocksTheBody_AndAnOpenOneLetsItThrough()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door), new Vector3(-2f, 0f, 3f), East);

        Run(sim, Forward, 1f);
        Assert.True(sim.Player.Position.X <= 0.15f - sim.Player.Tuning.Radius + 0.001f);

        sim.Step(Use, Step);
        Run(sim, Forward, 1.5f);
        Assert.Equal("east", sim.Level.Rooms[sim.Player.Room].Def.Id);
    }

    [Fact]
    public void Door_WillNotShutOnSomeoneStandingInIt()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door), new Vector3(-1f, 0f, 3f), East);
        sim.Step(Use, Step);
        Run(sim, PlayerCommand.Idle, 0.6f);

        // Walk into the doorway and stand there well past the hold time.
        Run(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk), 0.5f);
        Run(sim, PlayerCommand.Idle, 4f);
        Assert.InRange(sim.Player.Position.X, -0.2f, 0.5f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));

        // Step clear and it closes.
        Run(sim, Forward, 1f);
        Run(sim, PlayerCommand.Idle, 1f);
        Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(0));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ALockedOrOneWayDoor_ThatSomeoneElseOpened_ShutsInYourFace_HoweverHardYouPush(bool locked, bool oneWay)
    {
        // Play-test, R7: "if i push up against it i seem to be able to open it from behind". A guard had
        // been through; as the door closed, a body touching it counted as standing in it, and it opened again.
        Level level = TestLevels.TwoRooms(Door with { Locked = locked, OneWay = oneWay });
        Portal portal = level.Portals[level.Doors[0]];
        bool handleIsWest = level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal.X < 0f;

        // Stand on the side with no way to open it: either side if locked, the blind side if one-way.
        bool west = locked || !handleIsWest;
        GameSim sim = new(level, new Vector3(west ? -1f : 1.3f, 0f, 3f), west ? East : -East);

        // Someone with the means opens it (as a guard does). It opens, holds, and is most of the way shut.
        sim.Doors.Use(0, sim.Events);
        Run(sim, PlayerCommand.Idle, 0.5f + 2f + 0.4f);
        Assert.Equal(DoorPhase.Closing, sim.Doors.Phase(0));

        // Push against it, and try the handle too.
        sim.Step(Use, Step);
        Run(sim, Forward, 1.5f);
        Run(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Use), 0.5f);

        Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(0));

        // The door stands in the middle of the wall, at x = 0.15. You are still on your own side of it.
        Assert.True(west ? sim.Player.Position.X < 0.15f : sim.Player.Position.X > 0.15f, $"the player is at x = {sim.Player.Position.X:0.00}");
    }

    [Fact]
    public void ALockedDoor_StillWillNotShutOnSomeoneStandingRightInIt()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door with { Locked = true }), new Vector3(-1f, 0f, 3f), East);
        sim.Doors.Use(0, sim.Events);
        Run(sim, PlayerCommand.Idle, 0.6f);

        Run(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk), 0.5f);
        Run(sim, PlayerCommand.Idle, 4f);

        Assert.InRange(sim.Player.Position.X, -0.2f, 0.5f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));
    }

    [Fact]
    public void Door_WithNoHoldTime_StaysOpenUntilUsedAgain()
    {
        GameSim sim = new(TestLevels.TwoRooms(Door with { HoldSeconds = 0f }), new Vector3(-1f, 0f, 3f), East);

        sim.Step(Use, Step);
        Run(sim, PlayerCommand.Idle, 10f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(0));

        sim.Step(Use, Step);
        Run(sim, PlayerCommand.Idle, 1f);
        Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(0));
    }
}
