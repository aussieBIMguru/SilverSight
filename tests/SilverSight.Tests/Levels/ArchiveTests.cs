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
/// ARCHIVE (R21): the level is sound and is what was settled with Gavin: the Registry's house on five
/// floors with the stacks under it, the file in a cage behind a grid, cover as staff on the ground and
/// first floors only, no gun, and guards who are colleagues.
/// </summary>
public sealed class ArchiveTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Archive.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks, and nothing watches: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Archive.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Archive.Bay, Difficulty.Find(difficulty));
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

    internal static void Hold(GameSim sim, CommandButtons buttons, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    /// <summary>The lane a scripted player takes through the grid: near the cage's east side.</summary>
    internal const float GridLaneX = 16.6f;

    /// <summary>Whether no beam of the curtain at a depth comes near a lane for the next while: how a player judges it by eye.</summary>
    internal static bool LaneClear(GameSim sim, float laneX, float curtainZ, float seconds)
    {
        for (float ahead = 0f; ahead <= seconds; ahead += 0.05f)
        {
            foreach (LaserDef beam in sim.Level.Def.Lasers)
            {
                if (MathF.Abs(beam.From.Z - curtainZ) < 0.01f && MathF.Abs(SilverSight.Sim.Gear.Devices.BeamAt(beam, sim.Seconds + ahead).From.X - laneX) < 0.75f)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Waits before a curtain until the lane will stay clear, then walks through it to a depth beyond.</summary>
    internal static void PassCurtain(GameSim sim, float curtainZ, float toZ)
    {
        for (int i = 0; i < 20 * 60 && !LaneClear(sim, GridLaneX, curtainZ, 1.5f); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(LaneClear(sim, GridLaneX, curtainZ, 1.5f), "The curtain never left the lane clear.");
        Assert.True(new WalkerBot(sim).WalkTo(GridLaneX, toZ, seconds: 3f), $"Did not get through the curtain at {curtainZ}: stopped at {sim.Player.Position}.");
    }

    /// <summary>In through both curtains from just inside the cage's door to the clear ground by the cabinet, or back out again, by timing alone.</summary>
    internal static void CrossGrid(GameSim sim, bool inward)
    {
        WalkerBot bot = new(sim);
        float between = (Archive.CurtainAZ + Archive.CurtainBZ) / 2f, door = Archive.CurtainAZ - 0.75f, clear = Archive.CurtainBZ + 0.85f;
        if (inward)
        {
            Assert.True(bot.WalkTo(15f, door, seconds: 6f) && bot.WalkTo(GridLaneX, door, seconds: 6f), $"Did not reach the first curtain: {sim.Player.Position}.");
            PassCurtain(sim, Archive.CurtainAZ, between);
            PassCurtain(sim, Archive.CurtainBZ, clear);
        }
        else
        {
            Assert.True(bot.WalkTo(GridLaneX, clear, seconds: 6f), $"Did not reach the second curtain: {sim.Player.Position}.");
            PassCurtain(sim, Archive.CurtainBZ, between);
            PassCurtain(sim, Archive.CurtainAZ, door);
            Assert.True(bot.WalkTo(15f, door, seconds: 6f));
        }
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Archive.Build(out IReadOnlyList<string> builderProblems);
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
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Archive.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }
}
