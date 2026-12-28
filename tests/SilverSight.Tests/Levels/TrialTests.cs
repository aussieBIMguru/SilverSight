using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>TRIAL (R47): the place is sound, each test does as Gavin's brief says, and what one mistake costs at each clearance.</summary>
public sealed class TrialTests(ITestOutputHelper output)
{
    private static bool Done(GameSim sim, string id) => sim.Mission.StateOf(id) == ObjectiveState.Done;

    [Fact]
    public void TheLevel_IsSound()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(Trial.Bay, RigTime.Night, -1, problems);
        output.WriteLine(string.Join(Environment.NewLine, problems));
        Assert.Empty(problems);
        List<CheckProblem> found = [.. LevelCheck.Problems(level.Def)];
        output.WriteLine(string.Join(Environment.NewLine, found.Select(problem => $"{problem.Severity}: {problem.Text}")));
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error && !problem.Text.Contains("'start'", StringComparison.Ordinal));
        Assert.Empty(TrialRun.NewSim("covert").Mission.Problems);
        output.WriteLine($"{level.Rooms.Count} rooms, {level.Props.Count} props, {level.Figures.Count} figures");
    }

    [Fact]
    public void NoRoom_HasAPluggedWay()
    {
        List<string> plugs = WalkFlood.Plugs(TrialRun.Build());
        output.WriteLine(string.Join(Environment.NewLine, plugs));
        Assert.Empty(plugs);
    }

    [Theory]
    [InlineData("agent", 10)]
    [InlineData("secret", 11)]
    [InlineData("covert", 12)]
    public void TheRange_WantsEnoughHeads_AndOpensItsGate(string clearance, int needed)
    {
        GameSim sim = TrialRun.NewSimAt(clearance, 8f, -3f);
        ChambersRun.Run(sim, 0.1f);
        Assert.Equal(StationStage.Running, sim.StationOf(Trial.RangeTest));
        Assert.Equal(needed, sim.BoardsNeeded);

        // As many as may be let go by are let go by, and it is still passed.
        TrialRun.Shoot(sim, board => board < 14 - needed, () => sim.StationOf(Trial.RangeTest) != StationStage.Running);
        output.WriteLine($"{sim.BoardsDown} of {sim.BoardsNeeded} at {sim.Seconds:0} s, {sim.Mission.Stats.Shots} shots");
        Assert.Equal(StationStage.Passed, sim.StationOf(Trial.RangeTest));
        Assert.True(Done(sim, Trial.RangeTest));
        ChambersRun.Run(sim, 1f);
        Assert.Equal(DoorPhase.Open, sim.Doors.Phase(SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Trial.RangeGate)));
    }

    [Fact]
    public void TheRange_StartsAgain_WhenTooManyGoBy_AndAChestIsNotAHead()
    {
        GameSim sim = TrialRun.NewSimAt("secret", 8f, -3f);
        ChambersRun.Run(sim, 0.1f);
        TrialRun.Shoot(sim, _ => false, () => sim.StationFailures == 1, low: true);
        Assert.Equal((1, 0), (sim.StationFailures, sim.BoardsDown));
        Assert.True(sim.Mission.Stats.Shots >= 4);
        ChambersRun.Run(sim, 0.1f);
        Assert.Equal(StationStage.Running, sim.StationOf(Trial.RangeTest));
        Assert.Equal(14, sim.BoardsToCome);
        TrialRun.Shoot(sim, _ => false, () => Done(sim, Trial.RangeTest));
        Assert.True(Done(sim, Trial.RangeTest));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void TheBeams_CanBeCrossed_WithoutBreakingOne(string clearance)
    {
        GameSim sim = TrialRun.NewSimAt(clearance, 9f, -31.4f, -MathF.PI / 2f);
        ThroughTheBeams(sim);
        Assert.Equal((0, StationStage.Passed), (sim.StationFailures, sim.StationOf(Trial.GridTest)));
        output.WriteLine($"Crossed in {sim.Seconds:0} s.");
    }

    private static void ThroughTheBeams(GameSim sim)
    {
        TrialRun.Thread(sim, 15.6f, -31.4f);
        TrialRun.Thread(sim, 17f, -31.4f, crouch: true);
        TrialRun.Thread(sim, 19.3f, -31.4f, crouch: true);
        TrialRun.Thread(sim, 23.2f, -31.4f);
        TrialRun.Thread(sim, 25.6f, -31.4f);
        TrialRun.Thread(sim, 25.7f, -34.4f);
        TrialRun.Thread(sim, 28.2f, -34.4f);
        TrialRun.Thread(sim, 28.2f, -29.4f);
        TrialRun.Thread(sim, 30.8f, -29.4f);
        TrialRun.Thread(sim, 33.4f, -29.8f);
        TrialRun.Thread(sim, 36.4f, -29.8f);
        TrialRun.Thread(sim, 37f, -31.4f);
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(39.4f, -31.4f), $"{sim.Player.Position}");
    }

    [Fact]
    public void ABrokenBeam_ShutsTheGateAndPutsThemOut_UntilTheyAreBackOnTheMat()
    {
        GameSim sim = TrialRun.NewSimAt("secret", 13f, -31.4f, -MathF.PI / 2f);
        WalkerBot bot = new(sim);
        bot.WalkTo(20f, -31.4f);
        ChambersRun.Run(sim, 0.2f);
        Assert.Equal((1, StationStage.Failed), (sim.StationFailures, sim.StationOf(Trial.GridTest)));
        Assert.True(Enumerable.Range(0, sim.Level.Def.Lasers.Count).All(sim.Devices.LaserIsOff));
        int gate = SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Trial.GridGate);
        Assert.True(sim.State.DoorLocked[gate]);
        Assert.False(sim.Guards.AlarmOn);

        // Walking on with the beams off gets them nowhere; going back begins it again.
        bot.WalkTo(37f, -31.4f);
        Assert.Equal(StationStage.Failed, sim.StationOf(Trial.GridTest));
        Assert.True(bot.WalkTo(12f, -31.4f));
        Assert.Equal(StationStage.Running, sim.StationOf(Trial.GridTest));
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.Contains(Enumerable.Range(0, sim.Level.Def.Lasers.Count), beam => !sim.Devices.LaserIsOff(beam));
    }

    [Fact]
    public void NoBeam_IsAtTheFeet()
    {
        Assert.All(TrialRun.Build().Def.Lasers, beam => Assert.True(MathF.Max(beam.From.Y, beam.To.Y) > 0.7f, beam.Id));
    }

    [Theory]
    [InlineData("secret", false)]
    [InlineData("covert", true)]
    public void PembertonSeeingThem_StartsItAgain_OrEndsItOnCovert(string clearance, bool ends)
    {
        GameSim sim = TrialRun.NewSimAt(clearance, 41.4f, -30f, MathF.PI);
        ChambersRun.Run(sim, 0.1f);
        WalkerBot bot = new(sim);
        bot.WalkTo(41.4f, -26.6f);
        bot.WalkTo(37f, -26.4f);
        for (int i = 0; i < 40 && sim.StationFailures == 0; i++)
        {
            bot.WalkTo(37.6f, -24f, seconds: 1f);
        }

        Assert.Equal(1, sim.StationFailures);
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(ends, sim.CourseLost);
        ChambersRun.Run(sim, 16f);
        Assert.Equal(ends ? MissionOutcome.Failed : MissionOutcome.Playing, sim.Mission.Outcome);
        if (!ends)
        {
            bot.WalkTo(37f, -26.4f);
            bot.WalkTo(41.4f, -26.6f);
            Assert.True(bot.WalkTo(41.4f, -30f));
            Assert.Equal(StationStage.Running, sim.StationOf(Trial.ParlourTest));
        }
    }

    /// <summary>The third test as it is meant to be done: the Cricket one way, the player the other, and the Blinker at the camera.</summary>
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void PembertonCanBePassed_WithTheTwoThingsOnTheTray(string clearance)
    {
        GameSim sim = TrialRun.NewSimAt(clearance, 41.4f, -30f);
        TowerTests.Player player = new(sim);
        player.Walk((40.6f, -33.4f), (41.4f, -33.4f));
        Assert.True(sim.Weapons.SlotOf("cricket") >= 0 && sim.Weapons.SlotOf("blinker") >= 0, string.Join(' ', sim.Weapons.Slots.Select(slot => slot.Definition.Id)));
        player.Walk((41.4f, -30f), (41.4f, -26.4f));
        TrialRun.Draw(sim, "cricket");
        WalkerBot bot = new(sim);
        foreach ((float x, float z) in ((float, float)[])[(45.6f, -26.4f), (46.3f, -24.2f), (46.3f, -19.6f)])
        {
            Assert.True(bot.WalkTo(x, z, CommandButtons.Crouch, seconds: 14f), $"{sim.Player.Position}");
        }

        // Through the gap between the bookcases, thrown up the room; and once he has gone to see, across.
        output.WriteLine($"at the gap after {sim.Seconds:0.0} s, failures {sim.StationFailures}");
        TrialRun.PointLow(sim, new Vector3(37f, 3.2f, -20.2f), () => sim.Weapons.Slots[sim.Weapons.SlotOf("cricket")].Magazine == 0, 6f);
        bot.WalkTo(46.3f, -15.4f, CommandButtons.Crouch);
        TrialRun.Draw(sim, "blinker");
        for (int i = 0; i < 2; i++)
        {
            ChambersRun.Run(sim, 1f);
            output.WriteLine($"{sim.Seconds:0.0} s, Pemberton at {sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)].Position:0.0}, failures {sim.StationFailures}, lure {sim.LureAt:0.0} chirping {sim.LureChirping}");
        }

        bot.WalkTo(45.4f, -12.4f, CommandButtons.Crouch);
        bot.WalkTo(42f, -12.4f, CommandButtons.Crouch);
        int camera = TowerTests.Device(sim.Level, Trial.Camera);
        TrialRun.PointLow(sim, new Vector3(36f, 2.85f, -10.25f), () => sim.Devices.Status[camera].JamLeft > 0f, 4f);
        output.WriteLine($"{sim.Seconds:0.0} s, jammed {sim.Devices.Status[camera].JamLeft:0}, Pemberton at {sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)].Position}, failures {sim.StationFailures}");

        // Not while he is looking this way.
        FigureState him = sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)];
        bool Looking()
        {
            Vector3 to = new Vector3(40.4f, 0f, -12f) - him.Position;
            return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - him.Yaw, MathF.Tau)) < 1.4f;
        }

        bot.WalkTo(41.4f, -12.2f, CommandButtons.Crouch);
        ChambersRun.Run(sim, 8f, () => !Looking(), CommandButtons.Crouch);
        output.WriteLine($"crossing at {sim.Seconds:0.0} s, failures {sim.StationFailures}, looking {Looking()}");
        bot.WalkTo(38f, -11.4f, CommandButtons.Crouch);
        bot.WalkTo(36f, -11f, CommandButtons.Crouch);
        output.WriteLine($"at the door after {sim.Seconds:0.0} s, failures {sim.StationFailures}, chirping {sim.LureChirping}");
        player.Walk((36f, -8.4f));
        Assert.Equal((0, StationStage.Passed), (sim.StationFailures, sim.StationOf(Trial.ParlourTest)));
    }
    [Theory]
    [InlineData("agent", Trial.Pemberton)]
    [InlineData("secret", Trial.Pemberton)]
    [InlineData("covert", Trial.Pemberton)]
    [InlineData("agent", Trial.PembertonHeld)]
    [InlineData("agent", Trial.QuillHeld)]
    public void HarmingEither_IsTheEnd_AtAnyClearance_ButNotBeforeItIsSaid(string clearance, string who)
    {
        GameSim sim = who == Trial.Pemberton ? TrialRun.NewSimAt(clearance, 41.4f, -30f) : TrialRun.AtTheRescue(clearance, 12.4f, 5f);
        ChambersRun.Run(sim, 0.2f);
        sim.Figures.Hurt(ChambersRun.Figure(sim, who), 5f, sim.Seconds, null);
        ChambersRun.Run(sim, 1f);
        Assert.True(sim.CourseLost);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        ChambersRun.Run(sim, 17f);
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
        output.WriteLine(sim.Mission.FailedBecause ?? "no reason given");
    }

    [Fact]
    public void AtTheLastDoor_QuillIsTaken_AndTheMenAndTheHostagesAreThere_AndTheClockRuns()
    {
        GameSim sim = TrialRun.AtTheRescue("secret", 36f, 6f, _ => true);
        Assert.True(sim.CourseRescueOn);
        Assert.True(sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)].Absent);
        Assert.False(sim.Figures.States[ChambersRun.Figure(sim, Trial.PembertonHeld)].Absent);
        Assert.False(sim.Figures.States[ChambersRun.Figure(sim, Trial.QuillHeld)].Absent);
        Assert.True(sim.Guards.All.Count(guard => !sim.Figures.States[guard.Figure].Absent) >= 15);
        ChambersRun.Run(sim, 5f);
        Assert.Equal("QUILL", sim.Waiting?.Label);
        for (int i = 0; i < 130 * 60 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Step(PlayerCommand.Idle, TrialRun.Step);
        }

        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
        output.WriteLine(sim.Mission.FailedBecause ?? "no reason given");
    }

    [Fact]
    public void TheRedButton_TurnsTheBeamsOnTheMen_AndNotOnThePlayer()
    {
        GameSim sim = TrialRun.AtTheRescue("secret", 39.4f, -33f, id => id.StartsWith("grid", StringComparison.Ordinal));
        TowerTests.Player player = new(sim);
        player.UseAt(38.46f, -33f, 1f, () => sim.BeamsLeft > 0f);
        float health = sim.Vitals.Health;
        ChambersRun.Run(sim, 9f, () => sim.BeamedMen >= 2);
        Assert.True(sim.BeamedMen >= 2, $"{sim.BeamedMen} men met a beam.");
        Assert.Equal(0, sim.StationFailures);
        output.WriteLine($"{sim.BeamedMen} men down, health {health:0} to {sim.Vitals.Health:0}");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void TheGuns_FireOnWhoeverIsLookedAt_NeverOnQuill_AndTheDoorOpens(string clearance)
    {
        GameSim sim = TrialRun.AtTheRescue(clearance, 13.6f, 5.4f, id => id.StartsWith("office", StringComparison.Ordinal));
        ChambersRun.Run(sim, 3f);
        GuardState[] captors = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("office", StringComparison.Ordinal) && !sim.Figures.States[guard.Figure].Absent)];
        Assert.DoesNotContain(captors, guard => guard.SeesPlayer || guard.Alert);

        TowerTests.Player player = new(sim);
        player.UseAt(14.94f, 5.86f, 1f, () => sim.GunsOn);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, Trial.OfficeDoor);
        Assert.True(sim.State.DoorBarred[door]);

        // Looked at, Quill comes to no harm, and nor does Pemberton.
        foreach (string id in (string[])[Trial.QuillHeld, Trial.PembertonHeld])
        {
            Vector3 there = sim.Figures.States[ChambersRun.Figure(sim, id)].Position + Vector3.UnitY * 1.1f;
            double until = sim.Seconds + 3.0;
            ChambersRun.ShootAt(sim, there, () => false, () => sim.Seconds > until, 4f);
            Assert.Equal(-1, sim.GunsTarget);
        }

        foreach (GuardState guard in captors)
        {
            ChambersRun.ShootAt(sim, sim.Figures.States[guard.Figure].Position + Vector3.UnitY * 1.1f, () => false, () => sim.Figures.States[guard.Figure].IsDown, 12f);
            Assert.True(sim.Figures.States[guard.Figure].IsDown, $"{guard.Id} still stands.");
        }

        ChambersRun.Run(sim, 0.1f);
        Assert.True(sim.GunsClear);

        // Nobody who is only there at a harder clearance has been woken (he was, and stood there unseen).
        Assert.DoesNotContain(sim.Guards.All, guard => sim.Figures.States[guard.Figure].Absent && guard.Mind is not (GuardMind.Down or GuardMind.Reserve));
        Assert.False(sim.CourseLost);
        ChambersRun.Run(sim, 1f);
        player.Walk((12.8f, 6.8f), (16.4f, 6.8f), (16.8f, 3.2f), (19.6f, 3.1f));
        output.WriteLine($"Prompt '{sim.Devices.Prompt.Text}', save {sim.Mission.StateOf("save")}");
        Vector3 quill = sim.Figures.States[ChambersRun.Figure(sim, Trial.QuillHeld)].Position, pemberton = sim.Figures.States[ChambersRun.Figure(sim, Trial.PembertonHeld)].Position;
        player.UseAt(quill.X, quill.Z, 3f, () => sim.People.IsOut(ChambersRun.Figure(sim, Trial.QuillHeld)));
        player.UseAt(pemberton.X, pemberton.Z, 3f, () => Done(sim, "save"));
        ChambersRun.Run(sim, 10f);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        ChambersRun.Run(sim, 8f);
        output.WriteLine(string.Join(", ", sim.Mission.Objectives.Select(objective => $"{objective.Id} {sim.Mission.StateOf(objective.Id)}")));
    }

    [Fact]
    public void APictureCanBeginAtTheRescue_AndPembertonMindsHisOwnBusinessUntilHisTest()
    {
        GameSim sim = TrialRun.NewSimAt("secret", 11.4f, 3f);
        ChambersRun.Run(sim, 0.1f);
        Assert.True(sim.Guards.All.Single(guard => guard.Id == Trial.Pemberton).Performing);
        foreach (string id in (string[])[Trial.RangeTest, Trial.GridTest, Trial.ParlourTest, "last"])
        {
            Assert.True(sim.WorkForPicture(id), id);
        }

        Assert.False(sim.WorkForPicture("nothing.of.the.name"));
        ChambersRun.Run(sim, 0.2f);
        Assert.True(sim.CourseRescueOn);
        Assert.Equal(StationStage.Passed, sim.StationOf(Trial.GridTest));
    }
}
