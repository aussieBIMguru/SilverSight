using System.Numerics;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What the two hostile reviews of TRIAL found (R47, 28 Dec 2026), each held so that it stays fixed.</summary>
public sealed class TrialReviewTests
{
    private const float Step = TrialRun.Step;

    [Fact]
    public void WhoeverIsThroughTheDoorAsTheyFail_CanComeBack()
    {
        GameSim sim = TrialRun.NewSimAt("agent", 41.4f, -30f);
        ChambersRun.Run(sim, 0.2f);
        FailTheParlour(sim);
        int gate = Devices.DoorNear(sim.Level, Trial.ParlourGate);
        Assert.True(sim.State.DoorLocked[gate]);

        // The door had stayed open for them, and shut behind them: locked, with nothing the far side of it but a wall.
        sim.Player.Place(sim.Level, new Vector3(36f, 0f, -7.4f), 0f);
        ChambersRun.Run(sim, 0.2f);
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.Equal(StationStage.Failed, sim.StationOf(Trial.ParlourTest));
        sim.Player.Place(sim.Level, new Vector3(36f, 0f, -12f), 0f);
        ChambersRun.Run(sim, 0.2f);
        Assert.True(sim.State.DoorLocked[gate]);
    }

    [Theory]
    [InlineData(Trial.QuillHeld)]
    [InlineData(Trial.PembertonHeld)]
    public void AGuardsStrayRound_CostsNobodyTheMission(string who)
    {
        GameSim sim = TrialRun.AtTheRescue("agent", 12.4f, 3f, id => id == "office.1");
        int guard = Enumerable.Range(0, sim.Guards.All.Count).First(i => sim.Guards.All[i].Id == "office.1");
        FigureState body = sim.Figures.States[ChambersRun.Figure(sim, who)];
        for (int i = 0; i < 5; i++)
        {
            ShotBy(sim, guard, body, 10f);
        }

        Assert.Equal(Figures.FullHealth, body.Health);
        Assert.False(sim.CourseLost);
    }

    [Theory]
    [InlineData(Trial.QuillHeld, "save", "pemberton")]
    [InlineData(Trial.PembertonHeld, "pemberton", null)]
    [InlineData(Trial.Pemberton, "pemberton", null)]
    public void ABlow_IsHarm_AndFailsTheRightObjective(string who, string failed, string? kept)
    {
        GameSim sim = who == Trial.Pemberton ? TrialRun.NewSimAt("agent", 41.4f, -30f) : TrialRun.AtTheRescue("agent", 19f, 3f);
        ChambersRun.Run(sim, 0.3f);
        FigureState body = sim.Figures.States[ChambersRun.Figure(sim, who)];
        for (int i = 0; i < 4 && !sim.CourseLost; i++)
        {
            sim.Player.Place(sim.Level, body.Position + new Vector3(-1f, 0f, 0f), -MathF.PI / 2f);
            ChambersRun.Run(sim, 0.1f, held: CommandButtons.Melee);
            ChambersRun.Run(sim, 0.7f);
        }

        Assert.True(sim.CourseLost);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf(failed));
        Assert.NotNull(sim.Mission.FailedBecause);
        if (kept is not null)
        {
            Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf(kept));
        }
    }

    [Fact]
    public void OnceTheyAreSaved_NothingCanTakeItBack_AndItIsWon()
    {
        GameSim sim = TrialRun.AtTheRescue("agent", 19.7f, 3.1f, id => id == "hall.1");
        TowerTests.Player player = new(sim);
        FreeBoth(sim, player);
        FigureState pemberton = sim.Figures.States[ChambersRun.Figure(sim, Trial.PembertonHeld)];
        ChambersRun.Run(sim, 1.5f);
        Assert.Same(EndingClips.Wave, pemberton.Clip);
        float took = sim.Mission.Stats.Seconds;

        int guard = Enumerable.Range(0, sim.Guards.All.Count).First(i => sim.Guards.All[i].Id == "hall.1");
        for (int i = 0; i < 20; i++)
        {
            sim.Guards.Shots.Add(new GuardShot(guard, sim.Player.Position + new Vector3(-1.5f, 1f, 0f), Vector3.UnitX, 60f, "krieg"));
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(sim.PlayerDead);
        List<string> said = Heard(sim, 25f);
        Assert.Contains(said, line => line.Contains("BRING THE FIGHT", StringComparison.Ordinal));
        Assert.Contains(said, line => line.Contains("DUST A DIFFERENT NAME", StringComparison.Ordinal));
        Assert.DoesNotContain(said, line => line.Contains("SPARROW WAS QUICKER", StringComparison.Ordinal));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);

        // Being thanked is not part of the time.
        Assert.Equal(took, sim.Mission.Stats.Seconds, 0.05f);
    }

    [Theory]
    [InlineData(Trial.RangeTest, "TOO FEW TARGETS HIT", "BUTTERFINGERS. SPARROW")]
    [InlineData(Trial.GridTest, "A BEAM WAS BROKEN", "BROKEN. A REAL ONE")]
    [InlineData(Trial.ParlourTest, "YOU WERE SEEN", "THAT WAS THE CAMERA. IT")]
    public void OnCovert_OneMistakeEndsIt_AfterQuillHasHadHisSay(string test, string why, string word)
    {
        GameSim sim = test == Trial.RangeTest ? TrialRun.NewSimAt("covert", 8f, -3f) : test == Trial.GridTest ? TrialRun.NewSimAt("covert", 13f, -31.4f, -MathF.PI / 2f) : TrialRun.NewSimAt("covert", 41.4f, -30f);
        ChambersRun.Run(sim, 0.2f);
        if (test == Trial.ParlourTest)
        {
            // The camera's doing, with Pemberton nowhere near.
            sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)].Position = new Vector3(0f, -100f, 0f);
            sim.Player.Place(sim.Level, new Vector3(35f, 0f, -15.5f), 0f);
        }

        double said = -1.0;
        for (int i = 0; i < 90 * 60 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            Vector2 move = test == Trial.GridTest && !sim.CourseLost ? Vector2.UnitY : Vector2.Zero;
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle with { Move = move }, Step);
            said = sim.Messages.Any(line => line.Contains(word, StringComparison.Ordinal)) ? sim.Seconds : said;
        }

        Assert.Equal((MissionOutcome.Failed, why), (sim.Mission.Outcome, sim.Mission.EndedBy));
        Assert.True(said > 0.0, "Never said.");
        Assert.True(sim.Seconds - said > 7.5, $"Cut off {sim.Seconds - said:0.0} s in.");
    }

    [Fact]
    public void TheBeams_AreNoKinderTheSecondTime()
    {
        GameSim sim = TrialRun.NewSimAt("agent", 13f, -31.4f, -MathF.PI / 2f);
        ChambersRun.Run(sim, 0.1f);
        for (int i = 0; i < 180 && sim.StationFailures == 0; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = Vector2.UnitY }, Step);
        }

        sim.Player.Place(sim.Level, new Vector3(13.4f, 0f, -31.4f), -MathF.PI / 2f);
        ChambersRun.Run(sim, 0.05f);
        for (int i = 0; i < 90 && sim.StationFailures == 1; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = Vector2.UnitY }, Step);
        }

        Assert.Equal(2, sim.StationFailures);
        Assert.True(sim.Player.Position.X < 18.6f, $"Ran through as far as {sim.Player.Position.X:0.0}.");
    }

    [Fact]
    public void TheLastBoard_LiesDownWithTheRest()
    {
        GameSim sim = TrialRun.NewSimAt("agent", 8f, -3f);
        TrialRun.Shoot(sim, _ => false, () => sim.StationOf(Trial.RangeTest) == StationStage.Passed);
        ChambersRun.Run(sim, 1.5f);
        Assert.All(sim.BoardsUp, up => Assert.Equal(0f, up));
    }

    [Fact]
    public void TheCamera_CannotBeShotOut_AndPembertonWavesAtWhoeverHeSees()
    {
        GameSim sim = TrialRun.NewSimAt("agent", 41.4f, -30f);
        ChambersRun.Run(sim, 0.2f);
        int camera = TowerTests.Device(sim.Level, Trial.Camera);
        Vector3 at = sim.Level.Def.Devices[camera].Position;
        Assert.False(sim.Devices.OnBlast(camera, sim.Events, sim.Messages));
        Assert.True(sim.Level.Def.Devices[camera].Armoured, $"{at}");

        FailTheParlour(sim);
        ChambersRun.Run(sim, 0.3f);
        FigureState pemberton = sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)];
        Assert.Same(EndingClips.Wave, pemberton.Clip);
        ChambersRun.Run(sim, 6f);
        Assert.NotSame(EndingClips.Wave, pemberton.Clip);
    }

    [Fact]
    public void TheButtonsSayWhatTheyDo_WhenTheyWouldDoIt_AndQuillHasAName()
    {
        GameSim sim = TrialRun.AtTheRescue("agent", 14.2f, 5.86f, id => id.StartsWith("office", StringComparison.Ordinal));
        sim.Player.Place(sim.Level, new Vector3(14.2f, 0f, 5.86f), -MathF.PI / 2f);
        ChambersRun.Run(sim, 0.1f);
        Assert.Equal("WAKE THE GUNS", sim.ButtonPrompt.Text);
        ChambersRun.Run(sim, 0.1f, held: CommandButtons.Use);
        Assert.True(sim.GunsOn);
        Assert.Equal(string.Empty, sim.ButtonPrompt.Text);
        Assert.Equal("QUILL: HELLO", HudDirector.Captioned(sim.Level.Def.Mission, Mission.RadioPrefix + "HELLO"));
        Assert.Equal(string.Empty, TrialRun.NewSimAt("agent", 39.4f, -33f, MathF.PI / 2f).ButtonPrompt.Text);
    }

    [Fact]
    public void ComingBackQuickly_TheRedButtonIsStillExplained()
    {
        GameSim sim = TrialRun.AtTheRescue("agent", 36f, 6f);
        ChambersRun.Run(sim, 9f);
        sim.Player.Place(sim.Level, new Vector3(41.4f, 0f, -30f), 0f);
        Assert.Contains(Heard(sim, 13f), line => line.Contains("THE RED BUTTON", StringComparison.Ordinal));
    }

    private static void FailTheParlour(GameSim sim)
    {
        FigureState pemberton = sim.Figures.States[ChambersRun.Figure(sim, Trial.Pemberton)];
        for (int i = 0; i < 600 && sim.StationFailures == 0; i++)
        {
            Vector3 ahead = pemberton.Position + new Vector3(-MathF.Sin(pemberton.Yaw), 0f, -MathF.Cos(pemberton.Yaw)) * 1.6f;
            sim.Player.Place(sim.Level, ahead, 0f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(1, sim.StationFailures);
    }

    private static void ShotBy(GameSim sim, int guard, FigureState body, float damage)
    {
        Vector3 at = body.Position + Vector3.UnitY * 1.1f, from = at + new Vector3(-1.5f, 0.1f, 0f);
        sim.Guards.Shots.Add(new GuardShot(guard, from, Vector3.Normalize(at - from), damage, "krieg"));
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    private static void FreeBoth(GameSim sim, TowerTests.Player player)
    {
        foreach (string id in (string[])[Trial.QuillHeld, Trial.PembertonHeld])
        {
            int figure = ChambersRun.Figure(sim, id);
            Vector3 there = sim.Figures.States[figure].Position;
            player.UseAt(there.X, there.Z, 4f, () => sim.People.IsOut(figure));
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("save"));
    }

    private static List<string> Heard(GameSim sim, float seconds)
    {
        List<string> said = [];
        for (int i = 0; i < seconds * 60f && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Messages);
        }

        return said;
    }
}