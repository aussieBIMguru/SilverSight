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

        for (int gap = 0; gap < Summit.Ramps.Count; gap++)
        {
            (float x0, float z0, float x1, float z1) = Summit.Ramps[gap];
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
        Assert.Equal(2, Summit.StageOf(new Vector2(40f, 33f)));
        Assert.Equal(2, Summit.StageOf(new Vector2(40f, 60f)));
        Assert.Equal(3, Summit.StageOf(new Vector2(Summit.DishAt.X, Summit.DishAt.Y)));
        Assert.Equal(4, Summit.StageOf(Summit.DomeAt));
    }

    [Fact]
    public void EachStageEndsAtAGate_ShutUntilItsCardIsUsed_AndTheCardIsOnSomeoneInThatStage()
    {
        // A whiteout hides a runner from everyone, so what stops the road being run is a shut gate at
        // the end of each stage, and the card for it on one of the people who must be fought for it.
        Level level = Build();
        (Vector2 Gate, string Reader, CardLevel Card, string Holder, int Stage)[] gates =
        [
            (Summit.GateStation, Summit.StationReader, CardLevel.Blue, Summit.CardHolders[0], 1),
            (Summit.GateRoad, Summit.RoadReader, CardLevel.Amber, Summit.CardHolders[1], 2),
            (Summit.GateTerrace, Summit.TerraceReader, CardLevel.Red, Summit.CardHolders[2], 3),
        ];
        GameSim sim = Quiet(level);
        foreach ((Vector2 gate, string reader, CardLevel card, string holder, int stage) in gates)
        {
            int door = SilverSight.Sim.Gear.Devices.DoorNear(level, gate);
            Assert.True(door >= 0, $"No door at the gate at {gate}.");
            Assert.True(level.Portals[level.Doors[door]].Def.Door!.Locked);
            Assert.True(sim.State.DoorLocked[door]);
            DeviceDef device = level.Def.Devices[Device(level, reader)];
            Assert.Equal(DeviceKind.CardReader, device.Kind);
            Assert.Equal(card, device.Card);
            Assert.Equal(stage, Summit.StageOf(new Vector2(device.Position.X, device.Position.Z)));
            FigureDef who = level.Def.Figures[Figure(level, holder)];
            Assert.Equal(card, who.Guard!.Carries);
            Assert.Equal(stage, Summit.StageOf(new Vector2(who.Position.X, who.Position.Z)));
        }

        // Without the first card the first gate does not open to Use, at its reader or at its door.
        GameSim shut = Quiet(level, at: new Vector3(63.2f, Summit.StationY, 20.3f), yaw: -MathF.PI / 2f);
        shut.Devices.Paused = false;
        int first = SilverSight.Sim.Gear.Devices.DoorNear(level, Summit.GateStation);
        Run(shut, 3f, buttons: CommandButtons.Use);
        Assert.True(shut.State.DoorLocked[first]);
        Assert.False(shut.Devices.Status[Device(level, Summit.StationReader)].Opened);
    }

    [Fact]
    public void TheDomesDoor_IsShutToEveryone_AndHerLastMenHeld_UntilTheDishIsDown()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Summit.Bay, Difficulty.Agent, new Vector3(34f, Summit.SummitY, 121.6f), MathF.PI);
        SummitPlayTests.SendContractorsAway(sim, [.. Summit.Bodyguards]);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, Summit.DomeDoor, Summit.SummitY + 1f);
        Assert.True(door >= 0);
        int[] guards = [.. Summit.Bodyguards.Select(id => Enumerable.Range(0, sim.Guards.All.Count).First(g => sim.Guards.All[g].Id == id))];

        // Stood at it, holding Use, with a fight's worth of noise outside: it stays shut and nobody comes out.
        sim.Explode(new Vector3(40f, Summit.SummitY + 0.5f, 112f), 3f, 10f);
        Run(sim, 6f, buttons: CommandButtons.Use);
        Assert.True(sim.State.DoorLocked[door]);
        Assert.Equal(SilverSight.Sim.World.DoorPhase.Closed, sim.Doors.Phase(door));
        Assert.Equal(Summit.SummitY, sim.Player.Position.Y, 0.2f);
        Assert.NotEqual(Summit.Dome, level.Rooms[sim.Player.Room].Def.Id);
        Assert.All(guards, guard => Assert.Equal(GuardMind.Reserve, sim.Guards.All[guard].Mind));
        Assert.Equal(0, sim.DoorsLetGo);

        // The dish goes: the door lets go, the screen says so, and her men are at their posts.
        sim.Explode(new Vector3(Summit.DishAt.X - 1.14f, Summit.TerraceY + 0.9f, Summit.DishAt.Y), 6f, 220f);
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uplink"));
        Assert.False(sim.State.DoorLocked[door]);
        Assert.Equal(1, sim.DoorsLetGo);
        Assert.Contains(Summit.DomeOpens, sim.Messages);
        Assert.All(guards, guard => Assert.NotEqual(GuardMind.Reserve, sim.Guards.All[guard].Mind));
    }

    [Fact]
    public void TheMountainFallsAway_ARailAlongEveryDrop_AndEachLegLooksDownOnTheLast()
    {
        Level level = Build();

        // West of every band, north of the station and south of the summit: a rail, not a wall.
        foreach (Room room in level.Rooms.Where(room => room.Def.Id.StartsWith("ground.", StringComparison.Ordinal)))
        {
            float west = room.Def.Outline.Min(point => point.X);
            if (west < 0.01f)
            {
                Assert.Contains(LevelBuilder.West, room.Def.RailEdges);
            }
        }

        // Between two bands: seen and shot across from above, never walked, but at the hairpin.
        GameSim sim = Quiet(level, at: new Vector3(30f, Summit.LegBY, 41.4f), yaw: 0f);
        Vector3 below = new(30f, Summit.LegAY + 1.2f, 30f);
        Assert.True(level.HasLineOfSight(sim.State, sim.ViewEye, below, sim.Player.Room), "The second leg does not look down on the first.");
        for (int i = 0; i < 90; i++)
        {
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
        }

        Assert.Equal(Summit.LegBY, sim.Player.Position.Y, 0.2f);
        Assert.True(sim.Player.Position.Z >= Summit.Z2, $"Walked off the second leg onto the first: at {sim.Player.Position}.");

        // And the mission's light: snow at dusk is bright, and is still the dark as its guards count it.
        float dusk = (Summit.Dusk.X + Summit.Dusk.Y + Summit.Dusk.Z) / 3f;
        Assert.True(dusk > 0.45f, "The snow is dim.");
        Assert.Equal(Summit.SnowDarkBelow, sim.Guards.Tuning.DarkBelow);
        Assert.True(dusk < sim.Guards.Tuning.DarkBelow);
        Assert.Equal(0.2f, GuardTuning.Default.DarkBelow);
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
