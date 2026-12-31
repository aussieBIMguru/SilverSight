using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What the hostile review of RAID found (R43, P5), each held to its fix.</summary>
public sealed class RaidReviewTests(ITestOutputHelper output)
{
    private static readonly PlayerCommand Press = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static GameSim At(string clearance, float x, float y, float z, float yaw = 0f) => Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.Find(clearance), new Vector3(x, y, z), yaw);

    private static int DoorOf(GameSim sim, int stop) => Devices.DoorNear(sim.Level, Raid.LiftDoor, Raid.CarHeights[stop] + Devices.WallThingHeight);

    /// <summary>In front of the lift with the worm in, and nobody below.</summary>
    private static GameSim Called(string clearance)
    {
        GameSim sim = At(clearance, 15f, Raid.DeckTwoY, 4f);
        foreach (GuardState guard in sim.Guards.All.Where(guard => sim.Figures.States[guard.Figure].Position.Y < 1f))
        {
            sim.Figures.States[guard.Figure].Absent = true;
            sim.Figures.States[guard.Figure].Health = 0f;
        }

        RaidLiftTests.Worm(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        return sim;
    }

    private static void HealedRun(GameSim sim, float seconds, PlayerCommand command, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(command, RaidRun.Step);
        }
    }

    [Fact]
    public void PressingUseOnTheOpenLiftDoors_DoesNotShutThem_FromEitherSide()
    {
        GameSim sim = Called("agent");
        TowerTests.Player player = new(sim);
        player.Walk((20.4f, 4f), (20.2f, 1f));
        for (int i = 0; i < 300; i++)
        {
            float off = MathF.IEEERemainder(-sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, i % 30 == 0 ? CommandButtons.Use : CommandButtons.None), RaidRun.Step);
        }

        Assert.Contains("THE LIFT WORKS ITS OWN DOORS", sim.Messages);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(DoorOf(sim, 0)));
        player.Walk((20f, -1.5f));
        TowerTests.Run(sim, 10f, () => sim.Lift == LiftStage.Moving);
        Assert.Equal(LiftStage.Moving, sim.Lift);
    }

    [Fact]
    public void PressingUseAtACagedStop_DoesNotShutTheFightOut()
    {
        GameSim sim = Called("covert");
        new TowerTests.Player(sim).Walk(RaidRun.ControlToCar);
        HealedRun(sim, 60f, PlayerCommand.Idle, () => sim.Lift == LiftStage.Stopped);
        float shut = 0f;
        for (int i = 0; sim.Lift == LiftStage.Stopped && i < 60 * 40; i++)
        {
            float off = MathF.IEEERemainder(MathF.PI - sim.Player.Yaw, MathF.Tau);
            HealedRun(sim, 0.01f, new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, i % 20 == 0 ? CommandButtons.Use : CommandButtons.None));
            shut += sim.Lift == LiftStage.Stopped && sim.Doors.Phase(DoorOf(sim, 1)) is DoorPhase.Closed or DoorPhase.Closing ? RaidRun.Step : 0f;
        }

        Assert.True(shut < 0.5f, $"Shut for {shut:0.0} s of the stop.");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void KeepingDownBehindTheTrolley_IsNoWayThroughTheStops(string clearance)
    {
        GameSim sim = Called(clearance);
        new TowerTests.Player(sim).Walk((20.4f, 4f), (20.4f, -1.45f), (19.1f, -1.45f));
        PlayerCommand down = PlayerCommand.Idle with { Buttons = CommandButtons.Crouch };
        float[] lost = new float[Raid.Cars.Length];
        for (int i = 0; i < 60 * 150 && sim.Lift != LiftStage.Arrived; i++)
        {
            sim.Vitals.Heal(100f);
            float before = sim.Vitals.Health + sim.Vitals.Armour;
            sim.Step(down, RaidRun.Step);
            lost[sim.LiftStop] += MathF.Max(0f, before - sim.Vitals.Health - sim.Vitals.Armour);
        }

        bool Gone(int stop, int box) => sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).First(i => sim.Level.Props[i].Def.Id == $"{Raid.Cars[stop]}.case.{box}")];
        output.WriteLine($"Cases gone, first car {Gone(1, 1)} {Gone(1, 2)}, last car {Gone(3, 1)} {Gone(3, 2)}.");
        Assert.True((!Gone(1, 1) || Gone(3, 1)) && (!Gone(1, 2) || Gone(3, 2)), "A case shot away at the first stop was whole again further up.");
        output.WriteLine($"{clearance}: lost {lost[1]:0} at the first stop and {lost[2]:0} at the second, keeping down all the way.");
        Assert.True(lost[1] > 0f && lost[2] > 0f, $"Lost {lost[1]:0} and {lost[2]:0}: a place where nothing can happen.");
    }

    [Fact]
    public void TheLiftWaits_WhileSomebodyElseIsInTheCar()
    {
        GameSim sim = Called("agent");
        TowerTests.Player player = new(sim);
        player.Walk((20.4f, 4f), (20.4f, 1f));
        GuardState one = sim.Guards.All.First(guard => guard.Id == "dock.1");
        FigureState him = sim.Figures.States[one.Figure];
        him.Absent = false;
        him.Health = 100f;
        him.Position = new Vector3(20.8f, Raid.DeckTwoY, -2.2f);
        him.Room = sim.Level.RoomIndex(Raid.Cars[0]);
        one.Asleep = true;
        player.Walk((19.8f, -0.9f));
        HealedRun(sim, 8f, PlayerCommand.Idle);
        Assert.Equal(LiftStage.Boarding, sim.Lift);
        Assert.Contains("NOT WITH SOMEBODY ELSE ABOARD", sim.Messages);
        him.Health = 0f;
        HealedRun(sim, 8f, PlayerCommand.Idle, () => sim.Lift == LiftStage.Moving);
        Assert.Equal(LiftStage.Moving, sim.Lift);

        // And lying there he goes up with the player, as smoke does.
        sim.State.Smoke[sim.Level.RoomIndex(Raid.Cars[0])] = 20f;
        HealedRun(sim, 8f, PlayerCommand.Idle, () => sim.Player.Position.Y > Raid.CarHeights[1] - 1f);
        Assert.Equal(Raid.CarHeights[1], him.Position.Y, 0.6f);
        Assert.True(sim.State.Smoke[sim.Level.RoomIndex(Raid.Cars[1])] > 5f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.LiftCarried);
    }

    [Fact]
    public void AwayFromTheBeams_NobodyTalksAboutThem()
    {
        GameSim sim = At("secret", 20f, Raid.FloorY(Raid.VaultFloor), 16.25f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Run(sim, 1f);
        sim.Player.Place(sim.Level, new Vector3(20f, Raid.FloorY(Raid.Offices), 11f), 0f);
        sim.Messages.Clear();
        TowerTests.Run(sim, 80f);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("OFF AGAIN", StringComparison.Ordinal) || message.Contains("HOLD THEM", StringComparison.Ordinal) || message.Contains("BEAMS", StringComparison.Ordinal));
        Assert.False(sim.BeamsHeldOff);

        // Back in front of them, they are worked again; and however long that takes, it is not talked about for ever.
        sim.Player.Place(sim.Level, new Vector3(20f, Raid.FloorY(Raid.VaultFloor), 16.25f), 0f);
        TowerTests.Run(sim, 10f, () => sim.BeamsHeldOff);
        Assert.True(sim.BeamsHeldOff);
        sim.Messages.Clear();
        TowerTests.Run(sim, 120f);
        Assert.InRange(sim.Messages.Count(message => message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)), 1, 4);
    }

    [Fact]
    public void TheRadio_SaysOneThingAtATime()
    {
        // The safe opened at the worst moment: just as the beams are lost behind the player.
        GameSim sim = At("agent", 20f, Raid.FloorY(Raid.VaultFloor), 16.25f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Run(sim, 10f, () => sim.BeamsHeldOff);
        sim.Player.Place(sim.Level, new Vector3(33f, Raid.FloorY(Raid.VaultFloor), 16.25f), 0f);
        List<(double At, string Line)> said = [];
        int heard = sim.Messages.Count;
        bool opened = false;
        for (int i = 0; i < 60 * 40; i++)
        {
            if (!opened && sim.BeamsLost)
            {
                opened = sim.WorkForPicture(Raid.Safe);
            }

            sim.Step(PlayerCommand.Idle, RaidRun.Step);
            for (; heard < sim.Messages.Count; heard++)
            {
                if (sim.Messages[heard].StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))
                {
                    said.Add((sim.Seconds, sim.Messages[heard][Mission.RadioPrefix.Length..]));
                }
            }
        }

        Assert.Contains(said, line => line.Line.StartsWith("I'VE LOST THE BEAMS", StringComparison.Ordinal));
        Assert.Contains(said, line => line.Line.StartsWith("EAGLET, THESE ARE FOR TONIGHT", StringComparison.Ordinal));
        for (int i = 1; i < said.Count; i++)
        {
            Assert.True(said[i].At - said[i - 1].At >= GameSim.AirSeconds(said[i - 1].Line.Length) - 0.05, $"'{said[i].Line}' came {said[i].At - said[i - 1].At:0.0} s after '{said[i - 1].Line}'.");
        }
    }

    [Fact]
    public void OnceQuillIsTaken_NothingIsSaidInTheirVoice()
    {
        GameSim sim = At("secret", 27.5f, Raid.FloorY(Raid.Directors), 6f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Run(sim, 12f);
        Assert.Contains(sim.Messages, message => message.Contains("PEMBERTON", StringComparison.OrdinalIgnoreCase));
        sim.Messages.Clear();
        foreach (string rack in Raid.Racks)
        {
            Assert.True(sim.WorkForPicture(rack));
        }

        TowerTests.Run(sim, 10f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("servers"));
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));

        // The handler there has always been is another matter.
        sim.Player.Place(sim.Level, new Vector3(24f, Raid.FloorY(Raid.Roof), 12f), 0f);
        TowerTests.Run(sim, 12f);
        Assert.Contains(sim.Messages, message => message.Contains("A WEEK", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TakingThePlans_SaysTheStairIsOpen_AndNothingAboutTheRoof()
    {
        GameSim sim = At("agent", 33f, Raid.FloorY(Raid.VaultFloor), 16.25f);
        TowerTests.SendGuardsAway(sim);
        Assert.True(sim.WorkForPicture(Raid.Controller));
        TowerTests.Run(sim, 1f);
        sim.Messages.Clear();
        Assert.True(sim.WorkForPicture(Raid.Safe));
        TowerTests.Run(sim, 0.5f);
        Assert.Equal("THE EAST STAIR IS OPEN", sim.Messages.Last(message => !message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)));
    }

    [Fact]
    public void WhenTheCallGetsOut_TheLastWordOnTheScreen_SaysSo()
    {
        GameSim sim = At("covert", 20f, Raid.DeckTwoY, 1.5f, MathF.PI);
        sim.Figures.States[sim.Guards.All.Single(guard => guard.Id == "control.1").Figure].Yaw = 0f;
        HealedRun(sim, 20f, PlayerCommand.Idle, () => sim.CallIsOut);
        Assert.True(sim.CallIsOut);
        HealedRun(sim, 0.05f, PlayerCommand.Idle);
        Assert.Contains("FAILED: THE CALL GOT OUT", sim.Messages);
        Assert.Contains("THE CALL GOT OUT", sim.Mission.FailedBecause, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAlarmNobodyCanStop_StopsByItself()
    {
        GameSim sim = At("agent", 20f, Raid.FloorY(Raid.Offices), 11f);
        TowerTests.SendGuardsAway(sim);
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        TowerTests.Run(sim, sim.Level.Def.Mission!.AlarmSeconds - 2f);
        Assert.True(sim.Guards.AlarmOn);
        TowerTests.Run(sim, 4f);
        Assert.False(sim.Guards.AlarmOn);
    }
}