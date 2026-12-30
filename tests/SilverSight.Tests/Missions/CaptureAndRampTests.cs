using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Held at gunpoint and freed, the man who runs, the last stand on a ramp, and a clock's last words (R57).</summary>
public sealed class CaptureAndRampTests
{
    private static readonly PlayerCommand Ahead = PlayerCommand.Idle with { Move = new Vector2(0f, 1f) };
    private static readonly ObjectiveDef Begun = new("begun", ObjectiveKind.Reach, "Begin") { Targets = ["hall"] };

    private static int Who(GameSim sim, string id) => sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == id);

    private static FigureState Body(GameSim sim, string id) => sim.Figures.States[Who(sim, id)];

    private static readonly CaptureDef Scene = new("hall", "begun", "freed")
    {
        Stand = new Vector2(10f, 5f),
        Door = new Vector2(-50f, -50f),
        Cast = [new TakenCast("holds", new Vector2(13f, 5f)) { Gun = "kolt_varga_74" }, new TakenCast("saves", new Vector2(20f, 5f)) { At = 1f, Gun = "kolt_varga_74" }, new TakenCast("him", new Vector2(14f, 7f))],
        Lines = [new TakenLine(1f, "Good evening.") { Who = "him" }],
        Looks = [new CaptureLook(0f, "holds"), new CaptureLook(2f, "him")],
        Shots = [new CaptureShot(4f, "saves", "holds"), new CaptureShot(4.5f, "saves", "him") { Kills = false }],
        EndSeconds = 6f,
    };

    private static GameSim Held(GuardTuning? tuning = null) => new(Hall(b =>
    {
        b.Figure("holds", "hall", new Vector3(16f, 0f, 5f), 90f, "idle", "guard");
        b.Figure("saves", "hall", new Vector3(24f, 0f, 5f), 90f, "idle", "guard");
        b.Figure("him", "hall", new Vector3(16f, 0f, 7f), 90f, "idle", "guard");
        b.Guard("man", "hall", new Vector3(30f, 0f, 5f), 90f, new GuardDef());
        b.Mission = new MissionDef("Held")
        {
            Objectives = [Begun, new("freed", ObjectiveKind.Hold, "Reach it") { After = "begun" }, new("got", ObjectiveKind.Eliminate, "Stop him") { Targets = ["him"], After = "freed" }],
            Capture = Scene,
            Fugitive = new FugitiveDef("him")
            {
                HurtAfter = "freed",
                Runs = [new FugitiveRun([new Vector2(30f, 7f), new Vector2(30f, 2f)]) { AfterSeconds = 5f, Lines = [new TakenLine(0.5f, "Persistent.") { Who = "him" }] }],
            },
        };
    }), new Vector3(8f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: tuning ?? GuardTuning.Default, difficulty: Difficulty.CovertAgent);

    [Fact]
    public void Held_ThePlayerCanDoNothing_AndNothingIsDoneToThem()
    {
        GameSim sim = Held();
        Run(sim, 0.5f);
        Assert.True(sim.Captive);
        Run(sim, 3f, Ahead with { Buttons = CommandButtons.Fire });
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.InRange(Vector2.Distance(new Vector2(sim.Player.Position.X, sim.Player.Position.Z), Scene.Stand), 0f, 0.6f);
        Assert.Equal(0, sim.Events.Count(one => one.Kind == SimEventKind.ShotFired));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Good evening.");
        Assert.True(Body(sim, "man").Absent);
        Assert.False(Body(sim, "holds").IsDown);
        Assert.Equal(PlayerVitals.MaxHealth, sim.Vitals.Health);
    }

    [Fact]
    public void TheShotsFreeThem_AndTheGunComesBack()
    {
        GameSim sim = Held();
        Run(sim, 4.6f);
        Assert.True(Body(sim, "holds").IsDown);
        Assert.False(Body(sim, "him").IsDown);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("freed"));
        Run(sim, 2.8f);
        Assert.Equal((true, false, ObjectiveState.Done), (sim.CaptureOver, sim.Captive, sim.Mission.StateOf("freed")));
        Assert.NotEqual(WeaponPhase.Holstered, sim.Weapons.Phase);
    }

    [Fact]
    public void TheManWhoRuns_GetsThere_AndCanBeHurtOnlyWhenItIsTime()
    {
        GameSim sim = Held();
        Run(sim, 5.5f);
        Assert.Equal((1, true), (sim.FugitiveRuns, Body(sim, "him").Unhurt));
        Run(sim, 7f);
        Assert.InRange(Vector2.Distance(new Vector2(Body(sim, "him").Position.X, Body(sim, "him").Position.Z), new Vector2(30f, 2f)), 0f, 0.3f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Persistent.");
        Assert.False(Body(sim, "him").Unhurt);
    }

    private static readonly RampDef Ramp = new("hall", "begun", "out", "count")
    {
        Way = [new Vector3(14f, 0f, 5f)], LooksAt = new Vector3(0f, 1.5f, 5f), Hold = [12f, 2f, 16f, 8f], Hull = "plane-", BuiltAbove = 0f, StandLine = "Hold them.", RollLine = "Going.",
        LeastSeconds = 24f, MostSeconds = 25f, LeastHealth = 70f, Lands = new Vector3(-300f, 0f, 5f), EndSeconds = 5f, LiftSeconds = 100f, TopSpeed = 1f, Waves = [new RampWave(1f, 4)],
    };

    private static GameSim OnTheRamp(float clock = 60f) => new(Hall(b =>
    {
        b.Scenery("plane-side", "hall", new Vector3(12f, 0f, 9f), new Vector3(16f, 2f, 9.2f), "metal_panel");
        b.Guard("late", "hall", new Vector3(1f, 0f, 1f), -90f, new GuardDef(Wave: 4, Hidden: true));
        b.Mission = new MissionDef("Ramp")
        {
            Objectives = [Begun, new("out", ObjectiveKind.Hold, "Get out") { After = "begun" }, new("go", ObjectiveKind.Board, "Hold the ramp") { After = "out" }],
            Clocks = [new ClockDef("count", "IMPACT") { StartSeconds = [clock], Fails = "go", Why = "GONE", Kills = true }],
            Ramp = Ramp,
        };
    }), new Vector3(4f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: Quiet);

    [Fact]
    public void ThePlayerIsRunThere_TurnedRound_AndGivenTheClockAndTheGunBack()
    {
        GameSim sim = OnTheRamp();
        Run(sim, 0.2f);
        Assert.Equal((RampStage.Running, ObjectiveState.Done), (sim.RampStage, sim.Mission.StateOf("out")));
        float there = RunUntil(sim, () => sim.RampStage == RampStage.Held, 6f);
        Assert.InRange(there, 1.5f, 4f);
        Assert.InRange(Vector3.Distance(sim.Player.Position, Ramp.Way[^1]), 0f, 0.3f);
        Assert.True(sim.Player.Forward.X < -0.9f, $"faces {sim.Player.Forward}");
        Assert.InRange(sim.ClockLeft("count"), 24.8f, 25.1f);
        Run(sim, 1.5f);
        Assert.False(Body(sim, "late").Absent);
        Assert.NotEqual(WeaponPhase.Holstered, sim.Weapons.Phase);
        Run(sim, 2f, Ahead);
        Assert.InRange(sim.Player.Position.X, 11.9f, 12.5f);
    }

    /// <summary>With next to nothing on the clock they are still given time to hold it.</summary>
    [Fact]
    public void ReachedWithSecondsLeft_ItIsStillAStand()
    {
        GameSim sim = OnTheRamp(clock: 1f);
        RunUntil(sim, () => sim.RampStage == RampStage.Held, 6f);
        Assert.Equal((RampStage.Held, false, true), (sim.RampStage, sim.PlayerDead, sim.Mission.CanBeCompleted));
        Assert.DoesNotContain(sim.Events, one => one.Kind == SimEventKind.ClockRanOut);
        Assert.InRange(sim.ClockLeft("count"), 23.8f, 24.1f);
    }

    /// <summary>Whoever gets there on their last legs is given enough of them to stand on, and nobody is given more than that.</summary>
    [Theory]
    [InlineData(90f, 70f)]
    [InlineData(10f, 90f)]
    public void TheStandIsBegun_WithHealthEnoughForOne(float hurt, float has)
    {
        GameSim sim = OnTheRamp();
        sim.Vitals.Hurt(hurt, Vector3.UnitX, sim.Player.Position);
        RunUntil(sim, () => sim.RampStage == RampStage.Held, 6f);
        Assert.Equal(has, sim.Vitals.Health);
    }

    [Fact]
    public void ItRolls_ItLands_TheWaveComes_AndTheMissionIsWon()
    {
        GameSim sim = OnTheRamp();
        RunUntil(sim, () => sim.RampStage == RampStage.Held, 6f);
        float rolls = RunUntil(sim, () => sim.RampStage == RampStage.Rolling, 8f);
        Assert.InRange(rolls, 4.8f, 5.2f);
        Vector3 stood = sim.Player.Position;
        Run(sim, 5f);
        Assert.True(sim.Player.Position.X > stood.X + 2f);
        Assert.InRange(sim.State.PropShift[0].X, sim.Player.Position.X - stood.X - 0.1f, sim.Player.Position.X - stood.X + 0.1f);
        float lands = RunUntil(sim, () => sim.RampStage == RampStage.Landed, 20f);
        Assert.InRange(lands, 14.5f, 15.3f);
        Assert.False(sim.PlayerDead);
        Assert.Equal(1, sim.Events.Count(one => one.Kind == SimEventKind.MissileLanded));
        RunUntil(sim, () => sim.RampShake > 0f, 4f);
        Assert.Equal(1, sim.Events.Count(one => one.Kind == SimEventKind.BlastWave));
        RunUntil(sim, () => sim.Mission.Outcome != MissionOutcome.Playing, 8f);
        Assert.Equal((MissionOutcome.Complete, RampStage.Over), (sim.Mission.Outcome, sim.RampStage));
    }

    /// <summary>Finished on the very step the clock reaches nothing, it is in time.</summary>
    [Fact]
    public void DoneOnTheLastStepOfTheClock_IsInTime()
    {
        GameSim sim = new(Hall(b =>
        {
            b.Figure("him", "hall", new Vector3(20f, 0f, 3f), 0f, "idle", "guard");
            b.Mission = new MissionDef("Clock")
            {
                Objectives = [Begun, new("stop", ObjectiveKind.Eliminate, "Stop him") { Targets = ["him"] }],
                Clocks = [new ClockDef("count", "LAUNCH") { StartSeconds = [2f], Stops = "stop", Fails = "stop", Why = "GONE" }],
            };
        }), new Vector3(8f, 0f, 5f), 0f, guardTuning: Quiet);
        sim.Step(PlayerCommand.Idle, Step);
        while (sim.ClockLeft("count") > Step * 1.01f)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Figures.Hurt(Who(sim, "him"), 10000f, sim.Seconds, sim.Events);
        Run(sim, 0.5f);

        // It was the last thing to do, so the mission is over on that step and the clock is not looked at again.
        Assert.Equal((ObjectiveState.Done, MissionOutcome.Complete), (sim.Mission.StateOf("stop"), sim.Mission.Outcome));
        Assert.DoesNotContain(sim.Events, one => one.Kind == SimEventKind.ClockRanOut);
    }

    /// <summary>Out of time, the last words are heard to the end, by somebody nothing can hurt, and then it is lost.</summary>
    [Fact]
    public void AClocksLastWords_AreHeard_BeforeItIsLost()
    {
        GameSim sim = new(Hall(b => b.Mission = new MissionDef("Clock")
        {
            Objectives = [Begun, new("stop", ObjectiveKind.Collect, "Stop it") { Targets = ["key"] }],
            Clocks = [new ClockDef("count", "LAUNCH") { StartSeconds = [3f], Fails = "stop", Why = "GONE", EndsAfterSeconds = 8f }],
            Cues = [new RadioCueDef("First.") { WhenClockOut = "count" }, new RadioCueDef("Second.") { WhenClockOut = "count", AfterSeconds = 2f }],
        }), new Vector3(8f, 0f, 5f), 0f, guardTuning: Quiet);
        int Heard(string line) => sim.Messages.Count(one => one.EndsWith(line, StringComparison.OrdinalIgnoreCase));
        Run(sim, 2.9f);
        Assert.Equal(0, Heard("First."));
        Run(sim, 1f);
        Assert.Equal((1, 0), (Heard("First."), Heard("Second.")));
        sim.Explode(sim.Player.Position + Vector3.UnitY, 5f, 1000f);
        Run(sim, 6f);
        Assert.Equal((1, 1, false, MissionOutcome.Playing), (Heard("First."), Heard("Second."), sim.PlayerDead, sim.Mission.Outcome));
        Run(sim, 1.5f);
        Assert.Equal((MissionOutcome.Failed, "STOP IT: GONE"), (sim.Mission.Outcome, sim.Mission.FailedBecause));
    }
}
