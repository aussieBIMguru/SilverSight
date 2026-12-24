using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TRAIN's rule for Secret Agent and Covert Agent (Gavin, 24 Dec 2026: "secret and upward should fail if
/// you get 'made' before decoupling the guard car I think, unless by someone on the roof"): seen for
/// what you are by anyone inside the train while the troop coach is still coupled on, the mission can
/// no longer be completed. A man on a roof can tell nobody. Once the rear is dropped the rule lifts.
/// </summary>
public sealed class TrainMadeTests
{
    private const float Step = 1f / 60f;

    private static readonly Level Level = Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);

    private static GameSim Quiet(string difficulty)
    {
        GameSim sim = Bays.NewSim(Level, Train.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static void IsMadeBy(GameSim sim, string guard)
    {
        sim.Guards.All.First(man => man.Id == guard).HasSpotted = true;
        sim.Step(PlayerCommand.Idle, Step);
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("covert")]
    public void MadeInsideTheTrainBeforeTheRearIsDropped_TheMissionCannotBeCompleted(string difficulty)
    {
        GameSim sim = Quiet(difficulty);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf(Train.Unmade));
        Assert.True(sim.Mission.CanBeCompleted);

        IsMadeBy(sim, "search.rear.2");
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf(Train.Unmade));
        Assert.False(sim.Mission.CanBeCompleted);
        Assert.Contains(sim.Messages, message => message.StartsWith("FAILED: DON'T BE MADE", StringComparison.Ordinal));
    }

    [Fact]
    public void OnTheEasiestClearance_ThereIsNoSuchRule()
    {
        GameSim sim = Quiet("agent");
        Assert.DoesNotContain(sim.Mission.Objectives, objective => objective.Id == Train.Unmade);
        IsMadeBy(sim, "search.rear.2");
        Assert.True(sim.Mission.CanBeCompleted);
    }

    [Fact]
    public void MadeByAManOnARoof_BreaksNothing_UntilSomeoneInsideSeesYouToo()
    {
        GameSim sim = Quiet("secret");
        GuardState roof = sim.Guards.All.First(man => man.Id == "roof.sleepers");
        Assert.StartsWith("roof.", Level.Rooms[sim.Figures.States[roof.Figure].Room].Def.Id);
        IsMadeBy(sim, roof.Id);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf(Train.Unmade));

        // He stays sure of you for as long as he likes, and comes down: it is still only him.
        for (int i = 0; i < 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf(Train.Unmade));
        IsMadeBy(sim, "search.front.1");
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf(Train.Unmade));
    }

    [Fact]
    public void OnceTheRearIsDropped_BeingMadeFailsNothing()
    {
        // In the second day coach by the release, the telegram left behind (the second pull drops it anyway).
        (float x0, _) = Train.Span(Train.DayTwo);
        GameSim sim = Bays.NewSimAt(Level, Train.Bay, Difficulty.SecretAgent, new Vector3(x0 + 18.9f, 0f, -Train.In + 0.7f), 0f);
        sim.Guards.Frozen = true;
        int release = Enumerable.Range(0, Level.Def.Devices.Count).First(i => Level.Def.Devices[i].Id == Train.Coupling);
        for (int i = 0; i < 900 && sim.Mission.StateOf("uncouple") != ObjectiveState.Done; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i % 150 < 130 ? CommandButtons.Use : CommandButtons.None }, Step);
        }

        Assert.True(sim.Devices.Status[release].Opened || sim.Devices.Status[release].Planted, "The release was not worked.");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(Train.Unmade));

        IsMadeBy(sim, "search.front.1");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(Train.Unmade));
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith("FAILED: DON'T BE MADE", StringComparison.Ordinal));
    }

    [Fact]
    public void TheRule_ExcusesEveryRoofAndPlank_AndNothingElse()
    {
        ObjectiveDef rule = Level.Def.Mission!.Objectives.Single(objective => objective.Id == Train.Unmade);
        Assert.Equal("secret", rule.From);
        Assert.Equal("uncouple", rule.Until);
        Assert.Equal(11, rule.ExceptRooms.Count(id => id.StartsWith("roof.", StringComparison.Ordinal)));
        Assert.All(rule.ExceptRooms, id => Assert.True(id.StartsWith("roof.", StringComparison.Ordinal) || id.StartsWith("plank.", StringComparison.Ordinal)));
        Assert.Empty(new Mission(Level, Difficulty.CovertAgent).Problems);
    }
}