using System.Numerics;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Favours asked of the player (COMMAND, R69): the call, the panel that wakes, the clock, the work, and what a miss costs.</summary>
public class AskedTests
{
    private const float Seconds = 8f, WorkSeconds = 1f;

    private static readonly float[] Everywhere = [-100f, -100f, 100f, 100f], Nowhere = [500f, 500f, 501f, 501f];

    private static AskDef Ask(string panel, float[] box) => new(panel, Favour.Line, box) { Call = $"Do {panel}.", Thanks = $"Thanks for {panel}.", Missed = $"Too late for {panel}.", Wants = "STOP THE LINE" };

    private static GameSim Hall(AskDef[] asks, int[]? mayMiss = null, string? until = null) => Start(TwoHalls(null, b =>
    {
        foreach ((string id, float x) in ((string, float)[])[("one", 2f), ("two", 4.5f), ("three", 7f)])
        {
            b.Device(new DeviceDef { Id = id, Room = "west", Position = new Vector3(x, 1.2f, 0.06f), Kind = DeviceKind.Recorder, UseSeconds = WorkSeconds, Armoured = true, Says = new DeviceWords("HACK THE PANEL", "DONE", "") });
        }

        b.Mission = new MissionDef("TEST")
        {
            RadioTakesTurns = true,
            Asked = new AskedDef("favours", asks) { Seconds = [Seconds], MayMiss = mayMiss ?? [1], Until = until },
            Objectives = [new ObjectiveDef("favours", ObjectiveKind.Hold, "Do the favours"), new ObjectiveDef("east", ObjectiveKind.Reach, "Go east") { Targets = ["east"] }],
        };
    }), new Vector3(2f, 0f, 0.9f), yawDegrees: 0f);

    private static PlayerCommand Using => PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    [Fact]
    public void UntilItIsAskedFor_ThePanelDoesNothing_AndSaysNothing()
    {
        GameSim sim = Hall([Ask("one", Nowhere)]);
        Run(sim, WorkSeconds * 2f, Using);
        Assert.Null(sim.Ask);
        Assert.Empty(sim.Devices.Prompt.Text);
        Assert.Equal(PanelCall.Asleep, sim.Devices.Status[0].Call);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("favours"));
    }

    [Fact]
    public void Asked_ThePanelWakes_TheClockRuns_AndWorkingItIsTheFavour()
    {
        // Called for by coming past: nobody has asked until then.
        GameSim sim = Hall([Ask("one", [3f, -100f, 100f, 100f])]);
        Assert.Null(sim.Ask);
        sim.Player.Place(sim.Level, new Vector3(4f, 0f, 0.9f), 0f);
        Run(sim, 0.1f);
        AskOut ask = Assert.NotNull(sim.Ask);
        Assert.InRange(ask.SecondsLeft, Seconds - 0.5f, Seconds);
        sim.Player.Place(sim.Level, new Vector3(2f, 0f, 0.9f), 0f);
        Run(sim, 1f);
        Assert.Equal(ask.SecondsLeft - 1f, sim.Ask!.Value.SecondsLeft, 0.05f);
        Assert.Contains(sim.Messages, line => line.EndsWith("DO ONE.", StringComparison.Ordinal));
        Assert.Equal("HACK THE PANEL", sim.Devices.Prompt.Text);
        Run(sim, WorkSeconds + 0.2f, Using);
        Assert.Null(sim.Ask);
        Assert.Equal((1, 0), (sim.AsksDone, sim.AsksMissed));
        Assert.Equal(PanelCall.Answered, sim.Devices.Status[0].Call);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("favours"));
    }

    /// <summary>The hall's favour was called seven seconds after the drop, in the thick of it.</summary>
    [Fact]
    public void AFavourThatWaitsAWhile_IsNotCalledBefore()
    {
        GameSim sim = Hall([Ask("one", Everywhere) with { AfterSeconds = 5f }]);
        Run(sim, 3f);
        Assert.Null(sim.Ask);
        Assert.InRange(RunUntil(sim, () => sim.Ask is not null, 5f), 0.1f, 2.5f);
    }

    /// <summary>Letting go to shoot somebody costs nothing but the time.</summary>
    [Fact]
    public void LettingGoAtThePanel_LosesNoneOfTheWork()
    {
        GameSim sim = Hall([Ask("one", Everywhere)]);
        Run(sim, WorkSeconds * 0.7f, Using);
        Run(sim, 0.5f);
        Run(sim, WorkSeconds * 0.5f, Using);
        Assert.Equal(1, sim.AsksDone);
    }

    /// <summary>Panels are on walls, and whoever is shooting is behind. Turning round to answer them lost the lot (R69's review).</summary>
    [Fact]
    public void TurningRoundToShoot_LosesNoneOfTheWorkEither()
    {
        GameSim sim = Hall([Ask("one", Everywhere)]);
        Run(sim, WorkSeconds * 0.7f, Using);
        Run(sim, 1f / 60f, PlayerCommand.Idle with { LookYaw = MathF.PI });
        Run(sim, 0.5f);
        Assert.Empty(sim.Devices.Prompt.Text);
        Run(sim, 1f / 60f, PlayerCommand.Idle with { LookYaw = MathF.PI });
        Run(sim, WorkSeconds * 0.5f, Using);
        Assert.Equal(1, sim.AsksDone);
    }

    /// <summary>The vents' favour was held up by somebody else's talk, and called once its panel was up a wall behind the player (R69's review).</summary>
    [Fact]
    public void WhoeverHasLeftTheGroundBeforeItIsCalled_IsNotAsked_UntilTheyAreBack()
    {
        GameSim sim = Hall([Ask("one", Everywhere), Ask("two", [-100f, -100f, 8f, 100f])]);
        Run(sim, WorkSeconds + 0.3f, Using);
        Assert.Equal(1, sim.AsksDone);
        sim.Player.Place(sim.Level, new Vector3(9f, 0f, 5f), 0f);
        Run(sim, 10f);
        Assert.Null(sim.Ask);
        Assert.Equal(AskState.Waiting, sim.Asks[1]);
        sim.Player.Place(sim.Level, new Vector3(5f, 0f, 5f), 0f);
        Run(sim, 0.2f);
        Assert.NotNull(sim.Ask);
    }

    /// <summary>Nobody goes on asking favours of somebody who has failed at them.</summary>
    [Fact]
    public void OnceOneTooManyIsMissed_NothingMoreIsAsked_AndItStaysFailed()
    {
        GameSim sim = Hall([Ask("one", Everywhere), Ask("two", Everywhere)], mayMiss: [0]);
        Run(sim, Seconds + 15f);
        Assert.Null(sim.Ask);
        Assert.Equal((AskState.Missed, AskState.Off), (sim.Asks[0], sim.Asks[1]));
        Assert.Equal(1, sim.AsksMissed);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("favours"));
    }

    [Fact]
    public void TooLate_ItIsMissed_ThePanelIsDeadAgain_AndWhatIsAllowedIsAllowed()
    {
        GameSim sim = Hall([Ask("one", Everywhere)], mayMiss: [1]);
        Run(sim, Seconds + 0.5f);
        Assert.Equal((0, 1), (sim.AsksDone, sim.AsksMissed));
        Assert.Equal(AskState.Missed, sim.Asks[0]);
        Assert.Equal(PanelCall.Asleep, sim.Devices.Status[0].Call);
        Run(sim, WorkSeconds * 2f, Using);
        Assert.Equal(0, sim.AsksDone);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("favours"));
    }

    [Fact]
    public void OneMissTooMany_FailsTheObjective()
    {
        GameSim sim = Hall([Ask("one", Everywhere)], mayMiss: [0]);
        Run(sim, Seconds + 0.5f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("favours"));
        Assert.Contains("TOO MANY MISSED", sim.Mission.FailedBecause);
        Assert.False(sim.Mission.CanBeCompleted);
    }

    /// <summary>Both are called for at once, and the second waits for the first to be over and for what is said of it.</summary>
    [Fact]
    public void OneAtATime_AndNeverAcrossSomebodySpeaking()
    {
        GameSim sim = Hall([Ask("one", Everywhere), Ask("two", Everywhere)]);
        Run(sim, WorkSeconds + 0.3f, Using);
        Assert.Equal(1, sim.AsksDone);
        Assert.Null(sim.Ask);
        Assert.Equal(AskState.Waiting, sim.Asks[1]);
        float quiet = RunUntil(sim, () => sim.Ask is not null, 10f);
        Assert.InRange(quiet, 1f, 6f);
        Assert.Equal(PanelCall.Wanted, sim.Devices.Status[1].Call);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("favours"));
    }

    [Fact]
    public void AHarderClearancesFavour_IsNotAskedOnAnEasierOne()
    {
        GameSim sim = Hall([Ask("one", Everywhere), Ask("two", Everywhere) with { From = "covert" }]);
        Run(sim, WorkSeconds + 0.3f, Using);
        Assert.Equal(AskState.Off, sim.Asks[1]);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("favours"));
    }

    /// <summary>Once the thing she needed them for has begun, what is out is called off, and nobody is failed for it.</summary>
    [Fact]
    public void OnceItIsOver_WhatIsOutIsCalledOff_AndCostsNothing()
    {
        GameSim sim = Hall([Ask("one", Everywhere), Ask("two", Nowhere)], mayMiss: [0], until: "east");
        Run(sim, 0.2f);
        Assert.NotNull(sim.Ask);
        sim.Player.Place(sim.Level, new Vector3(18f, 0f, 5f), 0f);
        Run(sim, 0.3f);
        Assert.Null(sim.Ask);
        Assert.All(sim.Asks, ask => Assert.Equal(AskState.Off, ask));
        Assert.Equal((0, 1), (sim.AsksMissed, sim.AsksLeftUndone));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("favours"));
    }

    /// <summary>Looking along the wall, the panel behind the left shoulder has its arrow on the left.</summary>
    [Theory]
    [InlineData(0f, false, false)]
    [InlineData(90f, false, true)]
    [InlineData(-90f, true, false)]
    public void TheArrowPointsToThePanel(float yaw, bool left, bool right)
    {
        GameSim sim = Hall([Ask("one", Everywhere)]);
        Run(sim, 0.1f);
        Run(sim, 1f / 60f, PlayerCommand.Idle with { LookYaw = yaw * MathF.PI / 180f });
        HudState state = new HudDirector().Build(sim, Vector2.Zero, scoped: false);
        Assert.Equal("SPARROW", state.Asker);
        Assert.Equal((left, right), HudRenderer.AskArrows(state.AskTurn));
    }
}
