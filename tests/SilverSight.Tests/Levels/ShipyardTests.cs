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

/// <summary>
/// SHIPYARD (R23): the level is sound and is what was settled with Gavin: one long quay, start on the
/// warehouse roof, nests of both kinds with patrols on the ground, three ways east, the freighter at
/// the far end and a boat under the quay at each.
/// </summary>
public sealed class ShipyardTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Shipyard.Bay, RigTime.Night, -1, []);

    /// <summary>
    /// The level with the men in the nests and nobody on the ground: for trying the nests alone. (A guard
    /// who is only marked as away still hears, and comes.)
    /// </summary>
    internal static Level BuildNestsOnly()
    {
        LevelDef def = Shipyard.Build();
        return Level.Build(def with { Figures = [.. def.Figures.Where(figure => figure.Guard is null || figure.Guard.Nest is not null)] });
    }

    /// <summary>A sim in which nobody senses or walks, and nothing watches: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Shipyard.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    internal static void SendGuardsAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    internal static void Idle(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    internal static int FigureOf(Level level, string id)
    {
        for (int i = 0; i < level.Figures.Count; i++)
        {
            if (level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"No figure '{id}'.");
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Shipyard.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures, {def.Props.Count} props, {def.Lamps.Count} lamps, {def.Devices.Count} devices.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        // A kerb stands across a roof's edge on purpose: that is what stops a walk off it.
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal) && !problem.Text.Contains(".kerb.", StringComparison.Ordinal));
        // The far jetty is across the water on purpose: a man is glimpsed on it, and nothing reaches it.
        Assert.DoesNotContain(SilverSight.Sim.Gear.LockCheck.Problems(level, Shipyard.StartPad), problem => !problem.Contains(Shipyard.FarJetty, StringComparison.Ordinal));
        foreach (Difficulty difficulty in Difficulty.All)
        {
            Assert.Empty(new Mission(level, difficulty).Problems);
        }
    }
}
