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
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SUMMIT (R26): the level is sound and is what was settled with Gavin: one road up a mountain in four
/// stages with no way round any of them, an uplink dish a charge takes away, marksmen on the dome, and
/// Ellery in it.
/// </summary>
public sealed class SummitTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Summit.Bay, RigTime.Night, -1, []);

    /// <summary>A sim in which nobody senses or walks: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Summit.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Summit.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    internal static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    internal static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Summit.Build(out IReadOnlyList<string> problems);
        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Level level = Level.Build(def);
        foreach (string problem in level.Problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(level.Problems);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (CheckProblem problem in found)
        {
            output.WriteLine($"{problem.Severity}: {problem.Text}");
        }

        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Summit.StartPad));
        GameSim sim = Bays.NewSim(level, Summit.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures.");
    }

    [Fact]
    public void TheRoadIsTheOnlyWay_WithoutAnyOneRamp_TheDomeCannotBeReached()
    {
        // Rooms joined by an opening a body can pass (not a fence, not a ladderless drop to a gallery).
        Level level = Build();
        int start = level.RoomIndex(level.FindPad(Summit.StartPad)!.Room), dome = level.RoomIndex(Summit.Dome);
        Assert.True(Reaches(level, start, dome, _ => false), "The dome cannot be reached at all.");

        for (int gap = 0; gap < Summit.Gaps.Count; gap++)
        {
            (float x0, float z0, float x1, float z1) = Summit.Gaps[gap];
            bool InGap(int room)
            {
                Vector2 centre = level.Rooms[room].Centre;
                return centre.X > x0 && centre.X < x1 && centre.Y > z0 && centre.Y < z1;
            }

            Assert.Contains(Enumerable.Range(0, level.Rooms.Count), InGap);
            Assert.False(Reaches(level, start, dome, InGap), $"With ramp {gap + 1} shut the dome is still reached: there is a way round it.");
        }

        // And the stages come in order: the station, the road, the terrace, the summit.
        Assert.Equal(1, Summit.StageOf(new Vector2(15f, 11f)));
        Assert.Equal(2, Summit.StageOf(new Vector2(40f, 36f)));
        Assert.Equal(2, Summit.StageOf(new Vector2(40f, 54f)));
        Assert.Equal(3, Summit.StageOf(new Vector2(Summit.DishAt.X, Summit.DishAt.Y)));
        Assert.Equal(4, Summit.StageOf(new Vector2(37f, 140f)));
    }

    /// <summary>Whether one room is reached from another on foot, with some rooms taken away.</summary>
    private static bool Reaches(Level level, int from, int to, Func<int, bool> shut)
    {
        HashSet<int> seen = [from];
        Queue<int> queue = new([from]);
        while (queue.Count > 0)
        {
            int room = queue.Dequeue();
            if (room == to)
            {
                return true;
            }

            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int next = portal.RoomA == room ? portal.RoomB : portal.RoomA;

                // On foot: not through a fence, and not up or down a wall taller than a step.
                if (next < 0)
                {
                    continue;
                }

                Vector2 middle = (portal.A + portal.B) / 2f;
                bool step = MathF.Abs(level.Rooms[next].FloorAt(middle) - level.Rooms[room].FloorAt(middle)) < 0.6f;
                if (!portal.Def.Fence && step && !shut(next) && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return false;
    }
}
