using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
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

/// <summary>
/// RAID's mission (R43, P2): it can be done on every clearance by hand, the radio call goes out or is
/// stopped, the vault's beams can be crossed both ways, and nothing wanted is left behind without a word.
/// </summary>
public sealed class RaidMissionTests(ITestOutputHelper output)
{
    private static int Index(Level level, string figure) => Enumerable.Range(0, level.Def.Figures.Count).First(i => level.Def.Figures[i].Id == figure);

    private static GameSim At(string clearance, float x, float y, float z, float yaw = 0f) => Bays.NewSimAt(RaidRun.Build(), Raid.Bay, Difficulty.Find(clearance), new Vector3(x, y, z), yaw);

    /// <summary>Turns the safe's dial to a mark and rests there.</summary>
    private static void TurnTo(GameSim sim, int mark)
    {
        const float perStep = 8f / Devices.DialMarksPerRadian * RaidRun.Step;
        for (int i = 0; i < 900 && MathF.Abs(MathF.IEEERemainder(sim.Devices.Dial - mark, Devices.DialMarks)) > 0.12f; i++)
        {
            float off = MathF.IEEERemainder(mark - sim.Devices.Dial, Devices.DialMarks);
            sim.Step(new PlayerCommand(Vector2.Zero, -MathF.Sign(off) * MathF.Min(perStep, MathF.Abs(off) / Devices.DialMarksPerRadian), 0f, CommandButtons.None), RaidRun.Step);
        }

        TowerTests.Run(sim, 0.5f);
    }

    /// <summary>Kneels at the safe, sets its three numbers by ear and takes what is in it.</summary>
    internal static void CrackTheSafe(GameSim sim, TowerTests.Player player)
    {
        int safe = TowerTests.Device(sim.Level, Raid.Safe);
        player.UseAt(35.4f, 16.25f, Devices.SitSeconds + 2f, () => sim.Devices.Mode == ScreenMode.Safe);
        foreach (int mark in sim.Level.Def.Devices[safe].Combination!)
        {
            TurnTo(sim, mark);
        }

        Assert.True(sim.Devices.Status[safe].Opened, "The safe did not open to its own numbers.");
        TowerTests.Run(sim, 0.5f);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_CanBeDoneByHand(string clearance)
    {
        bool secret = clearance != "agent", covert = clearance == "covert";
        GameSim sim = RaidRun.NewSim(Difficulty.Find(clearance));
        TowerTests.SendGuardsAway(sim);
        TowerTests.Player player = new(sim);
        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(sim.Level, id)].Opened;
        if (covert)
        {
            player.Walk(RaidRun.YardToControl[..6]);
            player.Walk((4f, 11f), (3.5f, 7f), (3f, 4.4f), (3.5f, 7f), (3.5f, 11f));
            player.Walk(RaidRun.YardToControl[6..]);
        }
        else
        {
            player.Walk(RaidRun.YardToControl);
        }

        RaidLiftTests.Worm(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        player.Walk(RaidRun.ControlToCar);

        // The theme lets go in the lift, holds back again on the tenth floor, and lets go for good at the safe.
        Assert.False(SoundDirector.WideOpen(sim));
        TowerTests.Run(sim, 60f, () => sim.Lift == LiftStage.Moving);
        Assert.True(SoundDirector.WideOpen(sim));
        TowerTests.Run(sim, 60f, () => sim.Lift == LiftStage.Stopped);
        Assert.True(SoundDirector.WideOpen(sim));
        TowerTests.Run(sim, 180f, () => sim.Lift == LiftStage.Arrived);
        TowerTests.Run(sim, 2f);
        Assert.False(SoundDirector.WideOpen(sim));
        if (secret)
        {
            player.Walk((20f, 4f), (20f, 11f), (11f, 11f), (11f, 4.5f), (6f, 4.5f), (6f, 5.9f), (2f, 5.9f));
            int spot = TowerTests.Device(sim.Level, Raid.CopySpot);
            player.UseAt(2f, 4.93f, 4f, () => sim.Devices.Status[spot].Planted);
            TowerTests.Run(sim, 60f, () => sim.Devices.Status[spot].Ready);
            player.UseAt(2f, 4.93f, 4f, () => sim.Devices.Quest.Contains(Raid.Intel));
            player.Walk((6f, 5.9f), (6f, 4.5f), (11f, 4.5f), (11f, 11f), (33f, 11f));
            player.Walk(RaidRun.CarToTenStair[3..]);
        }
        else
        {
            player.Walk(RaidRun.CarToTenStair);
        }

        player.Walk(RaidRun.UpEast);
        player.Walk((37.3f, 3f), (34f, 3f), (31f, 7f), (31f, 11f));
        if (covert)
        {
            player.Walk((34f, 12f), (34f, 18f), (37.4f, 18f), (37.4f, 23.2f), (38f, 23.2f), (37.4f, 18f), (34f, 18f), (34f, 12f), (31f, 11f));
        }

        if (secret)
        {
            player.Walk((20f, 11f), (20f, 7.6f));
            foreach ((string rack, float x) in Raid.Racks.Zip(Raid.RackXs))
            {
                player.Walk((x, 7.6f));
                player.UseAt(x, 6.64f, Raid.RackSeconds + 2f, () => Opened(rack));
            }

            player.Walk((20f, 7.6f), (20f, 11f));
        }

        player.Walk((17f, 11.6f), (14f, 12f), (14f, 20.5f), (10.9f, 20.5f));
        if (covert)
        {
            player.Walk((10.9f, 18f), (1.8f, 18f), (1.8f, 23f), (1.8f, 18f), (10.9f, 18f));
        }

        player.Walk((10.9f, 12f), (7f, 11f), (7f, 7f), (5f, 3f), (1.5f, 3f));
        player.Walk(RaidRun.UpWest);
        if (covert)
        {
            player.Walk((5f, 3f), (9f, 7f), (9f, 11f), (9.4f, 22.5f), (1.8f, 22.5f), (3f, 22f), (3.1f, 18f), (3.1f, 15.4f), (2f, 15.05f), (3.1f, 15.4f), (3.1f, 21f), (3f, 22.5f), (9.4f, 22.5f));
            player.Walk(RaidRun.ToTheSafe[3..]);
        }
        else
        {
            player.Walk(RaidRun.ToTheSafe);
        }

        CrackTheSafe(sim, player);
        Assert.Contains(Raid.Plans, sim.Devices.Quest);
        player.Walk(RaidRun.FromTheSafe);
        Assert.True(SoundDirector.WideOpen(sim));
        player.Walk((39.1f, 4f));
        player.Walk(RaidRun.UpEast);
        player.Walk(RaidRun.Thirteen);
        player.Walk(RaidRun.UpWest[..2]);
        player.Walk(RaidRun.RoofToGate);
        TowerTests.Run(sim, 2f);
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(43f, 12f, seconds: 6f);
        TowerTests.Run(sim, 10f, () => sim.Mission.Outcome != MissionOutcome.Playing);
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            output.WriteLine($"{sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        output.WriteLine($"{sim.Seconds:0} s, {sim.Mission.Outcome} {sim.Mission.FailedBecause}");
        output.WriteLine(string.Join(Environment.NewLine, sim.Messages));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    /// <summary>In front of the man in the control room, who has only to look up: how many seconds until something is so.</summary>
    private static GameSim Seen(string clearance)
    {
        GameSim sim = At(clearance, 20f, Raid.DeckTwoY, 1.5f, MathF.PI);
        int him = Index(sim.Level, "control.1");
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Figure != him && sim.Figures.States[guard.Figure].Position.Y < 1f))
        {
            sim.Figures.States[guard.Figure].Absent = true;
            sim.Figures.States[guard.Figure].Health = 0f;
        }

        sim.Figures.States[him].Yaw = 0f;
        TowerTests.Run(sim, 6f, () => sim.Caller >= 0);
        Assert.True(sim.Caller >= 0, "He never picked up his radio.");
        return sim;
    }

    [Fact]
    public void AManWhoSeesYouBelow_CallsItIn_AndInThreeSecondsItIsOut()
    {
        GameSim sim = Seen("covert");
        double began = sim.Seconds;
        Assert.Contains(sim.Level.Def.Mission!.Call!.BegunMessage, sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("undetected"));
        for (int i = 0; i < 300 && !sim.CallIsOut; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, RaidRun.Step);
        }

        Assert.True(sim.CallIsOut);
        Assert.InRange(sim.Seconds - began, 2.8, 3.2);
        sim.Step(PlayerCommand.Idle, RaidRun.Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("undetected"));
    }

    [Fact]
    public void DroppedBeforeItIsOut_NobodyUpstairsKnows_AndTheCovertObjectiveStands()
    {
        GameSim sim = Seen("covert");
        TowerTests.Run(sim, 1f);
        sim.Figures.Hurt(Index(sim.Level, "control.1"), 1000f, sim.Seconds, null);
        TowerTests.Run(sim, 5f);
        Assert.False(sim.CallIsOut);
        Assert.Contains(sim.Level.Def.Mission!.Call!.StoppedMessage, sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("undetected"));
        RaidLiftTests.Worm(AtTheLeverFrame(sim));
        TowerTests.Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("undetected"));
    }

    private static GameSim AtTheLeverFrame(GameSim sim)
    {
        new TowerTests.Player(sim).Walk((20f, 4f), (15f, 4f));
        return sim;
    }

    /// <summary>Rides to the first stop and says who is standing there three seconds after the doors open, and who of them has his mind on the player at the moment they do.</summary>
    [Theory]
    [InlineData("agent", false, 2)]
    [InlineData("agent", true, 3)]
    [InlineData("covert", false, 2)]
    [InlineData("covert", true, 3)]
    public void AtTheStops_ThereAreMoreMen_IfTheCallGotOut(string clearance, bool called, int expected)
    {
        GameSim sim = called ? Seen(clearance) : At(clearance, 15f, Raid.DeckTwoY, 4f);
        if (called)
        {
            for (int i = 0; i < 300 && !sim.CallIsOut; i++)
            {
                sim.Vitals.Heal(100f);
                sim.Step(PlayerCommand.Idle, RaidRun.Step);
            }

            Assert.True(sim.CallIsOut);
        }

        foreach (GuardState guard in sim.Guards.All.Where(guard => sim.Figures.States[guard.Figure].Position.Y < 1f))
        {
            sim.Figures.States[guard.Figure].Absent = true;
            sim.Figures.States[guard.Figure].Health = 0f;
        }

        if (called)
        {
            AtTheLeverFrame(sim);
        }

        RaidLiftTests.Worm(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        new TowerTests.Player(sim).Walk(RaidRun.ControlToCar);
        TowerTests.Run(sim, 60f, () => sim.Lift == LiftStage.Stopped);
        TowerTests.Run(sim, 4f, () =>
        {
            sim.Vitals.Heal(100f);
            return sim.LiftSeconds >= 3.5f;
        });
        int there = sim.Guards.All.Count(guard => guard.Mind != GuardMind.Reserve && !sim.Figures.States[guard.Figure].Absent
            && MathF.Abs(sim.Figures.States[guard.Figure].Position.Y - Raid.CarHeights[1]) < 1f);
        Assert.Equal(expected, there);
    }

    [Fact]
    public void TheVaultsBeams_AreHeldOffLongEnoughToWalkThrough_ThenLostForGood()
    {
        GameSim sim = At("secret", 20f, Raid.FloorY(Raid.VaultFloor), 16.25f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Player player = new(sim);
        BeamsDef beams = sim.Level.Def.Mission!.Beams!;
        Assert.False(sim.BeamsHeldOff);
        TowerTests.Run(sim, 10f, () => sim.BeamsHeldOff);
        double off = sim.Seconds;
        Assert.InRange(off, beams.FirstSeconds - 0.1, beams.FirstSeconds + 0.1);
        player.Walk((22.4f, 16.25f), (32.4f, 16.25f));
        output.WriteLine($"Through in {sim.Seconds - off:0.0} s of the {beams.OffSeconds:0} they are off for.");
        Assert.True(sim.Seconds - off < beams.OffSeconds * 0.7f, "Too near a thing at a walk.");
        TowerTests.Run(sim, 60f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.True(sim.BeamsLost);
        Assert.False(sim.BeamsHeldOff);
    }

    [Fact]
    public void MissedTheFirstTime_TheyGoOffAgain()
    {
        GameSim sim = At("secret", 20f, Raid.FloorY(Raid.VaultFloor), 16.25f);
        TowerTests.SendGuardsAway(sim);
        int times = 0;
        bool was = false;
        TowerTests.Run(sim, 60f, () =>
        {
            times += sim.BeamsHeldOff && !was ? 1 : 0;
            was = sim.BeamsHeldOff;
            return false;
        });
        Assert.InRange(times, 3, 4);
        Assert.False(sim.BeamsLost);
    }

    /// <summary>
    /// Back out with nobody holding them: a wait at each of the two that take turns, then down and under the last two
    /// (<see cref="RaidRun.CrossBack"/>): a person who takes their time touches nothing.
    /// </summary>
    [Fact]
    public void WithTheBeamsOnForGood_TheWayBack_CanBeCrossedWithoutTouchingOne()
    {
        const float z = 16.25f;
        GameSim sim = At("secret", 32f, Raid.FloorY(Raid.VaultFloor), z, MathF.PI / 2f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Run(sim, 1f);
        Assert.All(Enumerable.Range(0, Raid.BeamXs.Length), n => Assert.False(sim.Devices.LaserIsOff(n)));
        Assert.True(RaidRun.CrossBack(sim), $"Stopped at {sim.Player.Position}.");
        output.WriteLine($"Back across in {sim.Seconds:0} s.");
        Assert.Equal(0, sim.Devices.LaserTrips);
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>The held gate made its "not yet" line anew every step; so would any other rule that builds a string to look at it.</summary>
    [Fact]
    public void WaitingAtTheLiftControls_CostsTheHeapNothing()
    {
        GameSim sim = At("covert", 18f, Raid.DeckTwoY, 4f);
        TowerTests.SendGuardsAway(sim);
        TowerTests.Run(sim, 20f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 600; i++)
        {
            sim.Step(PlayerCommand.Idle, RaidRun.Step);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void GettingInTheLiftWithoutTheFileBelow_IsSaid_AndGoingAnywayLosesIt()
    {
        GameSim sim = At("covert", 15f, Raid.DeckTwoY, 4f);
        TowerTests.SendGuardsAway(sim);
        RaidLiftTests.Worm(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        new TowerTests.Player(sim).Walk(RaidRun.ControlToCar);
        TowerTests.Run(sim, 2f);
        Assert.Contains("SOMETHING YOU WERE SENT FOR IS STILL DOWN HERE", sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("files"));
        TowerTests.Run(sim, 20f, () => sim.Lift == LiftStage.Moving);
        TowerTests.Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("files"));
    }

    [Fact]
    public void TheGateToTheEdge_StaysShut_UntilOnlyLeavingIsLeft_AndSaysWhatIs()
    {
        GameSim sim = At("agent", 36f, Raid.FloorY(Raid.Roof), 12f, -MathF.PI / 2f);
        TowerTests.SendGuardsAway(sim);
        sim.Messages.Clear();
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(43f, 12f, seconds: 6f);
        Assert.True(sim.Player.Position.X < Raid.Width, "Through a gate that should be shut.");
        Assert.NotEmpty(sim.Messages);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    /// <summary>On the stage with everything done but leaving, and over the edge.</summary>
    private static GameSim OverTheEdge()
    {
        GameSim sim = At("agent", 40.7f, Raid.FloorY(Raid.Roof), 12f, -MathF.PI / 2f);
        TowerTests.SendGuardsAway(sim);
        Assert.True(sim.WorkForPicture(Raid.Controller) && sim.WorkForPicture(Raid.Safe));
        TowerTests.Run(sim, 0.2f);
        sim.Player.Place(sim.Level, new Vector3(40.7f, Raid.FloorY(Raid.Roof), 12f), -MathF.PI / 2f);
        for (int i = 0; i < 300 && !sim.Jumping; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, RaidRun.Step);
        }

        Assert.True(sim.Jumping, $"Still at {sim.Player.Position}.");
        return sim;
    }

    [Fact]
    public void TheJump_OpensTheCanopy_TurnsDownTheAvenue_AndOnlyThenIsItOver()
    {
        GameSim sim = OverTheEdge();
        JumpDef jump = sim.Level.Def.Mission!.Jump!;
        int canopy = Enumerable.Range(0, sim.Level.Props.Count).First(i => sim.Level.Props[i].Def.Id.StartsWith(jump.Canopy, StringComparison.Ordinal));
        float start = sim.Player.Position.Y, lowest = start, health = sim.Vitals.Health;
        Assert.True(sim.State.PropGone[canopy]);
        while (sim.Mission.Outcome == MissionOutcome.Playing && sim.JumpSeconds < 20f)
        {
            Assert.Equal(sim.CanopyOpen, !sim.State.PropGone[canopy]);
            sim.Step(PlayerCommand.Idle, RaidRun.Step);
            lowest = MathF.Min(lowest, sim.Player.Position.Y);
        }

        output.WriteLine($"From {start:0} m to {sim.Player.Position} in {sim.JumpSeconds:0.0} s.");
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.InRange(sim.JumpSeconds, jump.Seconds - 0.1f, jump.Seconds + 0.1f);
        Assert.InRange(lowest, 3f, 15f);
        Assert.InRange(sim.Player.Position.X, 52f, 68f);
        Assert.True(sim.Player.Position.Z < -20f);
        Assert.Equal(health, sim.Vitals.Health);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.CanopyOpened);

        // What is still drawn behind the report must not drop out of the sky.
        Vector3 hung = sim.Player.Position;
        TowerTests.Run(sim, 1f);
        Assert.Equal(hung, sim.Player.Position);
    }

    [Fact]
    public void TheJump_CanBeCutShort_ButNotByWhatWasHeldGoingOver()
    {
        GameSim sim = OverTheEdge();
        PlayerCommand fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
        sim.Step(fire, RaidRun.Step);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(fire, RaidRun.Step);
        }

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        sim.Step(PlayerCommand.Idle, RaidRun.Step);
        sim.Step(fire, RaidRun.Step);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }
}
