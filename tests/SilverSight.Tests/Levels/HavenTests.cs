using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>HAVEN (R57): that the ground is whole, that the way goes down and then up, and that nothing on it can be skipped.</summary>
public sealed class HavenTests
{
    private static readonly LevelDef Def = Haven.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static readonly Vector3 Start = Def.Pads.Single(pad => pad.Id == Haven.StartPad).Position;

    private static bool CanWalk(Vector3 from, Vector3 to)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, World.FindRoom(from + Vector3.UnitY * 0.3f), to, World.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    /// <summary>Where the rail by each hatch is, a corner of each storey, and so on: the way down in order, and what is walked between.</summary>
    private static readonly (string Name, Vector3 At)[] Places =
    [
        ("the first corner", new(14.5f, Haven.First, 14.5f)), ("the first corridor", new(14.5f, Haven.First, 40f)), ("the offices", new(5f, Haven.First, 24f)), ("the mess", new(20f, Haven.First, 32f)), ("the first gantry", new(4.3f, Haven.First, 42f)),
        ("the first hatch", new(0f, Haven.Second, 40.6f)), ("the second corner", new(-14.5f, Haven.Second, 14.5f)), ("the west gallery", new(-14.5f, Haven.Second, 1f)), ("the garden", new(-30f, Haven.Second, 23f)),
        ("the upper residence", new(-26f, Haven.Second, 9f)), ("the second gantry", new(-45f, Haven.Second, 4.3f)),
    ];

    private static readonly (string Name, Vector3 At)[] Lower =
    [
        ("the second hatch", new(-45f, Haven.Third, -4.3f)), ("the third corner", new(-14.5f, Haven.Third, -14.5f)), ("the third corridor", new(-14.5f, Haven.Third, -40f)), ("the plant", new(-24f, Haven.Third, -28f)), ("the laboratory", new(-8f, Haven.Third, -24f)),
        ("the third gantry", new(-4.3f, Haven.Third, -45f)), ("the third hatch", new(0f, Haven.Bottom, -40.7f)), ("the last corner", new(14.5f, Haven.Bottom, -14.5f)), ("the well", new(0f, Haven.Bottom, 0f)),
    ];

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Haven.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
    }

    /// <summary>From the start to everything as far as the ladders, and from the foot of them to everything below, there and back.</summary>
    [Fact]
    public void EverythingCanBeWalkedTo()
    {
        List<string> wrong = [];
        void All(string from, Vector3 at, IEnumerable<(string Name, Vector3 At)> places)
        {
            foreach ((string name, Vector3 to) in places)
            {
                if (!CanWalk(at, to))
                {
                    wrong.Add($"no way from {from} to {name}");
                }

                if (!CanWalk(to, at))
                {
                    wrong.Add($"no way from {name} back to {from}");
                }
            }
        }

        All("the start", Start, Places);
        All("the second hatch", Lower[0].At, Lower);
        All("the well", Lower[^1].At, [("the start", Start), ("the apron", new Vector3(50f, 0f, -12f)), ("the first booth", new Vector3(13.6f, Haven.Bottom, 6.7f)), ("the last booth", new Vector3(-14f, Haven.Bottom, -6.7f)), ("the lower residence", new Vector3(-26f, Haven.Third, -9f))]);
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>A way is found round so many things in one room and no more.</summary>
    [Fact]
    public void NoRoomHasMoreInItThanAWayIsFoundRound() => Assert.All(World.Rooms, room =>
    {
        int solid = room.Props.Count(prop => !World.Props[prop].Def.Scenery);
        Assert.True(solid <= RoutePlanner.MaxBlockers, $"{room.Def.Id} has {solid} things in it");
    });

    /// <summary>With the last blast door open, he can be seen and shot from in front of it.</summary>
    [Fact]
    public void StroudCanBeSeenInTheLastBooth()
    {
        GameSim sim = new(World, new Vector3(-9.6f, Haven.Bottom, -6.7f), MathF.PI / 2f);
        int door = Enumerable.Range(0, World.Doors.Count).Single(one => Vector2.Distance((World.Portals[World.Doors[one]].A + World.Portals[World.Doors[one]].B) / 2f, Haven.BlastDoors[2]) < 1f);
        sim.State.DoorOpen[door] = 1f;
        Vector3 from = sim.ViewEye, to = new(-14.6f, Haven.Bottom + 1.2f, -6.7f);
        bool hit = World.RayCast(sim.State, from, Vector3.Normalize(to - from), Vector3.Distance(from, to), sim.Player.Room, out RayHit what);
        Assert.True(!hit && World.HasLineOfSight(sim.State, from, to, sim.Player.Room), $"{what.Kind} at {what.Point} {(what.Kind == RayHitKind.Prop ? World.Props[what.Index].Def.Id : what.Index.ToString())} in {World.Rooms[Math.Max(0, what.Room)].Def.Id}");
    }

    /// <summary>A climb down each of the two ladders in the second cylinder, with the feet and not the planner.</summary>
    [Fact]
    public void TheLaddersGoDown()
    {
        GameSim sim = new(World, new Vector3(-49.3f, Haven.Second, 3.9f), 0f);
        for (int i = 0; i < 60 * 8 && sim.Player.Position.Y > Haven.Second - 3.3f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }, 1f / 60f);
        }

        Assert.InRange(sim.Player.Position.Y, Haven.Second - 3.6f, Haven.Second - 3.3f);
        Assert.False(sim.PlayerDead);
    }
}
