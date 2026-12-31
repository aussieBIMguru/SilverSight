using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>RAID's building (R43, P1): it builds clean, there is one way up it, and nothing gets round a stage.</summary>
public sealed class RaidTests(ITestOutputHelper output)
{
    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Raid.Build(out IReadOnlyList<string> problems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        IReadOnlyList<string> locked = LockCheck.Problems(level, Raid.StartPad);
        List<string> plugs = WalkFlood.Plugs(level);
        foreach (string problem in (string[])[.. problems, .. level.Problems, .. found.Select(problem => $"{problem.Severity}: {problem.Text}"), .. locked, .. plugs])
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Lamps.Count} lamps, {def.Figures.Count} figures.");
        Assert.Empty(problems);
        Assert.Empty(level.Problems);
        Assert.Empty(locked);
        Assert.Empty(plugs);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.Empty(Bays.NewSim(level, Raid.Bay, Difficulty.CovertAgent).Mission.Problems);
    }

    /// <summary>A stage, by the rooms that are it, and what cannot be got to on foot without it.</summary>
    public static TheoryData<string, string, string[]> Gates => new()
    {
        { Raid.Yard, "dock", [Raid.Control] },
        { Raid.Yard, "ramp1", [Raid.Deck(1, "n"), Raid.Control] },
        { Raid.Yard, "ramp2", [Raid.Deck(2, "n"), Raid.Control] },
        { Raid.Yard, Raid.Plant, [Raid.Control, Raid.Cars[0]] },
        { Raid.Cars[3], Raid.OpenPlan, [Raid.TenEast, Raid.Ops] },
        { Raid.Cars[3], "stair.10", [Raid.Ops, Raid.Vault] },
        { Raid.Cars[3], Raid.Ops, [Raid.Landing(Raid.Operations, west: true), Raid.Vault] },
        { Raid.Cars[3], "stair.11", [Raid.Armoury, Raid.Vault] },
        { Raid.Cars[3], Raid.Armoury, [Raid.VaultLobby, Raid.Vault, Raid.TwelveEast] },
        { Raid.Cars[3], Raid.Beams, [Raid.Vault] },
        { Raid.Cars[3], "stair.12", [Raid.Ante, Raid.RoofMain] },
        { Raid.Cars[3], Raid.Board, [Raid.ThirteenWest, Raid.RoofMain] },
        { Raid.Cars[3], "stair.13", [Raid.RoofMain, Raid.Air] },
        { Raid.Cars[3], Raid.Stage, [Raid.Air] },
    };

    [Theory]
    [MemberData(nameof(Gates))]
    public void ThereIsOneWayUp_AndNothingGetsRoundAStage(string start, string gate, string[] beyond)
    {
        Level level = RaidRun.Build();
        HashSet<string> all = SiegeTests.WalkedFrom(level, start, _ => false);
        HashSet<string> without = SiegeTests.WalkedFrom(level, start, id => id.StartsWith(gate, StringComparison.Ordinal));
        foreach (string room in beyond)
        {
            Assert.Contains(room, all);
            Assert.False(without.Contains(room), $"'{room}' can be got to without '{gate}'.");
        }
    }

    [Fact]
    public void TheTopOfTheBuilding_IsReachedOnlyByTheLift_AndTheStopsNotAtAll()
    {
        Level level = RaidRun.Build();
        HashSet<string> below = SiegeTests.WalkedFrom(level, Raid.Yard, _ => false);
        Assert.DoesNotContain(below, id => id.StartsWith('f') || id.StartsWith('s') || id == Raid.RoofMain);
        HashSet<string> above = SiegeTests.WalkedFrom(level, Raid.Cars[3], _ => false);
        Assert.DoesNotContain(above, id => id.StartsWith("s1.", StringComparison.Ordinal) || id.StartsWith("s2.", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryFileAndTheComputer_IsInADeadEnd()
    {
        Level level = RaidRun.Build();
        foreach (string room in (string[])[Raid.Dispatch, Raid.Records, Raid.Cables, Raid.Booth, Raid.Range])
        {
            Assert.Equal(1, level.Rooms[level.RoomIndex(room)].Portals.Count(index => !level.Portals[index].Def.Fence));
        }
    }

    [Fact]
    public void TheWholeWay_CanBeWalked_FromTheYardToTheAir()
    {
        GameSim sim = RaidRun.NewSim();
        TowerTests.SendGuardsAway(sim);
        TowerTests.Player player = new(sim);
        player.Walk(RaidRun.YardToControl);
        RaidLiftTests.Worm(sim);
        TowerTests.Run(sim, 8f, () => sim.Lift == LiftStage.Boarding);
        player.Walk(RaidRun.ControlToCar);
        TowerTests.Run(sim, 180f, () => sim.Lift == LiftStage.Arrived);
        TowerTests.Run(sim, 2f);
        player.Walk(RaidRun.CarToTenStair);
        player.Walk(RaidRun.UpEast);
        player.Walk(RaidRun.Eleven);
        player.Walk(RaidRun.UpWest);
        Assert.Equal(Raid.Landing(Raid.VaultFloor, west: true), player.Room);

        // The rest waits for the plans, which the safe's own tests cover: here the beams are nobody's business.
        player.Walk(RaidRun.ToTheSafe);
        output.WriteLine($"{sim.Seconds:0} s to the safe, on foot, with nobody in the way.");
        Assert.Equal(Raid.Vault, player.Room);
    }
}
