using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>SUBWAY (R46): the stations are sound, the lines can be walked between trains, and the mission can be done on every clearance.</summary>
public sealed class SubwayTests(ITestOutputHelper output)
{
    [Fact]
    public void TheLevel_IsSound()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(Subway.Bay, RigTime.Night, -1, problems);
        output.WriteLine(string.Join(Environment.NewLine, problems));
        Assert.Empty(problems);
        List<CheckProblem> found = [.. LevelCheck.Problems(level.Def)];
        output.WriteLine(string.Join(Environment.NewLine, found.Select(problem => $"{problem.Severity}: {problem.Text}")));
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error && !problem.Text.Contains("'start'", StringComparison.Ordinal));
        GameSim sim = SubwayRun.NewSim("covert");
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{level.Rooms.Count} rooms, {level.Props.Count} props, {level.Figures.Count} figures");
    }

    [Fact]
    public void NoRoom_HasAPluggedWay()
    {
        List<string> plugs = WalkFlood.Plugs(SubwayRun.Build());
        output.WriteLine(string.Join(Environment.NewLine, plugs));
        Assert.Empty(plugs);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheMission_CanBeDone_FromTheStreetToQuill(string clearance)
    {
        GameSim sim = SubwayRun.NewSim(clearance);
        ChambersRun.Clear(sim, _ => false);
        TowerTests.Player player = new(sim);
        bool Done(string id) => sim.Mission.StateOf(id) == ObjectiveState.Done;
        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(sim.Level, id)].Opened;

        player.Walk(SubwayRun.StreetToPlatform);
        player.Walk(SubwayRun.PlatformToRamp);
        SubwayRun.WaitForGap(sim, 0, 38f, 84f, 9f);
        player.Walk(SubwayRun.NorthRun);
        player.Walk(SubwayRun.JunctionToMap);
        Assert.True(Done("map"));
        if (clearance != "agent")
        {
            player.Walk(SubwayRun.MapToSwitch);
            SubwayRun.ClimbToCabin(sim, player);
            player.UseAt(98.06f, 10f, Subway.SwitchSeconds + 1f, () => Opened(Subway.Signals));
            Assert.True(sim.SignalsWork(0) && sim.SignalsWork(1));
            player.Walk((107f, 10.8f), (109.8f, 10.8f), (109.4f, 9.2f), (106.6f, 9.2f), (105.4f, 10.4f));
        }

        player.Walk(SubwayRun.MapToSouthRamp);
        SubwayRun.WaitForGap(sim, 1, 125f, 161f, 9f);
        player.Walk(SubwayRun.SouthRun);
        player.Walk(SubwayRun.LostToTiles);
        player.UseAt(206.2f, 32.95f, Subway.TilesSeconds + 1f, () => Opened(Subway.Tiles));
        ChambersRun.Run(sim, 1.5f);
        player.Walk(SubwayRun.TilesToBell);
        player.UseAt(180.06f, 48.4f, 2f, () => Opened(Subway.Bell));
        ChambersRun.Clear(sim, _ => false);
        ChambersRun.Run(sim, 2f);
        Assert.InRange(sim.Waiting?.Whole ?? 0, 42, 45);
        Assert.Equal("LOCKS", sim.Waiting?.Label);
        ChambersRun.Run(sim, Subway.LocksSeconds);
        player.Walk(SubwayRun.BellToQuill[..2]);
        ChambersRun.Run(sim, Subway.InnerSeconds);
        player.Walk(SubwayRun.BellToQuill[2..]);
        ChambersRun.Run(sim, 1f);
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            output.WriteLine($"{sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(0, sim.Shocks);
        output.WriteLine($"{sim.Seconds:0} s, nobody in the way");
    }
}
