using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>STREETS' ground (R42): it builds clean, it can be walked from the Registry's door to the helipad, and no stage can be got round.</summary>
public sealed class StreetsTests(ITestOutputHelper output)
{
    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Streets.Build(out IReadOnlyList<string> problems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in (string[])[.. problems, .. level.Problems, .. found.Select(problem => $"{problem.Severity}: {problem.Text}")])
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Lamps.Count} lamps, {def.Figures.Count} figures.");
        Assert.Empty(problems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWholeWay_CanBeWalked_ByEitherWayRoundTheCrossroadsAndTheLanes(bool throughTheShops)
    {
        GameSim sim = StreetsRun.NewSim();
        TowerTests.SendGuardsAway(sim);
        sim.PursuitOff = true;
        TowerTests.Player player = new(sim);
        player.Walk(StreetsRun.Street);
        player.Walk(StreetsRun.Market);
        player.Walk(throughTheShops ? StreetsRun.SquareByShop : StreetsRun.SquareByStreet);
        player.Walk(StreetsRun.Park);
        Assert.Contains(Streets.GateKey, sim.Devices.Keys);
        player.Walk((57f, 157.9f));
        player.UseAt(56.06f, 157.7f, 4f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Streets.GateLock)].Opened);
        player.Walk(throughTheShops ? StreetsRun.LanesByCafe : StreetsRun.Lanes);
        player.Walk(StreetsRun.Building);
        Assert.Equal(Streets.Helipad, player.Room);
        output.WriteLine($"{sim.Seconds:0} s on foot.");
    }

    /// <summary>A stage, by the start of its rooms' ids, and what cannot be got to without it.</summary>
    public static TheoryData<string, string, string[]> Gates => new()
    {
        { "the arcade", Streets.Arcade, [Streets.Market, Streets.Helipad] },
        { "the market", Streets.Market, [Streets.Hardware, Streets.Helipad] },
        { "the delivery yard", "delivery", [Streets.Hardware, Streets.Helipad] },
        { "the crossroads", "square", [Streets.Cafe, Streets.Helipad] },
        { "the park", "park", [Streets.Cafe, Streets.Helipad] },
        { "the lanes", "lane", [Streets.Hall, Streets.Helipad] },
        { "the office", Streets.Office, [Streets.RoofNear, Streets.Helipad] },
    };

    [Theory]
    [MemberData(nameof(Gates))]
    public void ThereIsOneWayThrough_AndNothingGetsRoundAStage(string name, string gate, string[] beyond)
    {
        Level level = StreetsRun.Build();
        string start = level.Rooms[StreetsRun.NewSim().Player.Room].Def.Id;
        HashSet<string> all = SiegeTests.WalkedFrom(level, start, _ => false);
        HashSet<string> without = SiegeTests.WalkedFrom(level, start, id => id.StartsWith(gate, StringComparison.Ordinal));
        foreach (string room in beyond)
        {
            Assert.Contains(room, all);
            Assert.False(without.Contains(room), $"'{room}' can be got to without {name}.");
        }
    }

    [Fact]
    public void EveryDeadEnd_HasADoorOnItsWall_AndSoHasEverywhereAnAgentComesFrom()
    {
        Level level = StreetsRun.Build();
        LevelState state = new(level);
        bool Inside(Vector2 at, float y) => level.FindRoom(new Vector3(at.X, y, at.Y), -1) >= 0;
        foreach (Streets.DeadEnd end in Streets.DeadEnds)
        {
            Assert.Contains(level.Def.Props, piece => piece.Id == $"end.{end.Id}.1");
            Assert.True(Inside(end.Before(0.5f), 1f), $"{end.Id} faces no open ground.");
            Assert.False(Inside(end.Before(-0.15f), 1f), $"{end.Id} is not on a wall.");
        }

        // The places men arrive which are on the way through and not at the end of anything.
        string[] onTheWay = ["in.street.mid", "in.arcade", "in.exit", "in.park.west", "in.lane.bend", "in.lane.end"];
        foreach (string id in Streets.WaysInIds.Except(onTheWay))
        {
            PadDef pad = level.FindPad(id)!;
            Vector3 eye = pad.Position + Vector3.UnitY * 1.5f;
            Assert.True(Streets.DeadEnds.Any(end => end.Before(0.2f) is Vector2 at && Vector3.Distance(eye, new Vector3(at.X, 1.5f, at.Y)) < 9f
                && level.HasLineOfSight(state, eye, new Vector3(at.X, 1.5f, at.Y), level.RoomIndex(pad.Room))), $"No door in sight of {id}.");
        }
    }

    [Fact]
    public void NobodyInTheOpen_SeesMuchFurtherThanSeventyMetres()
    {
        // The round's own limit, for the frame rate and for fair shooting: measured eye to eye across every open place.
        Level level = StreetsRun.Build();
        LevelState state = new(level);
        (Vector3 At, int Room)[] places = [.. level.Rooms.Select((room, i) => (Room: room, Index: i)).Where(entry => entry.Room.Def.OpenSky && entry.Room.Def.FloorY < 1f)
            .Select(entry => (new Vector3(entry.Room.Centre.X, 1.7f, entry.Room.Centre.Y), entry.Index))];
        float longest = 0f;
        string between = string.Empty;
        foreach ((Vector3 a, int room) in places)
        {
            foreach ((Vector3 b, int other) in places)
            {
                float metres = Vector3.Distance(a, b);
                if (metres > longest && level.HasLineOfSight(state, a, b, room))
                {
                    longest = metres;
                    between = $"{level.Rooms[room].Def.Id} {a:0} and {level.Rooms[other].Def.Id} {b:0}";
                }
            }
        }

        output.WriteLine($"{longest:0.0} m, between {between}.");
        Assert.True(longest < 72f, $"{longest:0.0} m can be seen, between {between}.");
    }
}
