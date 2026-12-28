using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Sim.Design;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>CHAMBERS (R44): the building is sound, and the mission can be done on every clearance by hand.</summary>
public sealed class ChambersTests(ITestOutputHelper output)
{
    [Fact]
    public void TheLevel_IsSound()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(Chambers.Bay, RigTime.Night, -1, problems);
        output.WriteLine(string.Join(Environment.NewLine, problems));
        Assert.Empty(problems);
        List<CheckProblem> found = [.. LevelCheck.Problems(level.Def)];
        output.WriteLine(string.Join(Environment.NewLine, found.Select(problem => $"{problem.Severity}: {problem.Text}")));
        // The checker is for levels made in the designer, which begin at a pad called 'start'; the rig's have the bay's.
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error && !problem.Text.Contains("'start'", StringComparison.Ordinal));
        GameSim sim = ChambersRun.NewSim("covert");
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{level.Rooms.Count} rooms, {level.Props.Count} props, {level.Def.Panels.Count} panels, {level.Figures.Count} figures");
    }

    [Fact]
    public void EveryPanel_LiesInsideItsRoom()
    {
        Level level = ChambersRun.Build();
        foreach (PanelDef panel in level.Def.Panels)
        {
            Room room = level.Rooms[level.RoomIndex(panel.Room)];
            foreach (Vector3 corner in panel.Corners)
            {
                Assert.True(room.ContainsPlan(new Vector2(corner.X, corner.Z), 0.02f) && corner.Y >= room.Def.FloorY - 0.01f && corner.Y <= room.Def.CeilingY + 0.01f, $"Panel '{panel.Id}' has a corner at {corner}, outside '{panel.Room}'.");
            }
        }
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheMission_CanBeDone_FromTheYardToTheGreatDoors(string clearance)
    {
        GameSim sim = ChambersRun.NewSim(clearance);
        ChambersRun.Clear(sim, ChambersRun.OfTheHall);
        TowerTests.Player player = new(sim);
        bool Done(string id) => sim.Mission.StateOf(id) == ObjectiveState.Done;
        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(sim.Level, id)].Opened;
        void Free(string id) => player.UseAt(Of(id).X, Of(id).Z, 3f, () => sim.People.PersonOf(ChambersRun.Figure(sim, id))!.State == PersonState.Safe);
        Vector3 Of(string id) => sim.Figures.States[ChambersRun.Figure(sim, id)].Position;

        player.Walk(ChambersRun.YardToPassage);
        player.Walk(ChambersRun.PassageToPanel[..6]);
        if (clearance != "agent")
        {
            player.Walk((-22f, 28.4f), (-22f, 24.6f), (-23.2f, 22f));
            Free(Chambers.Staff[1]);
            player.Walk((-23.2f, 20f));
            Free(Chambers.Staff[0]);
            player.Walk((-22f, 24.6f), (-22f, 28.4f), (-12f, 28.4f), (-3f, 28.4f), (-3f, 32.4f), (-4.8f, 33f));
            Free(Chambers.Staff[2]);
            player.Walk((-3f, 32.4f), (-3f, 28.4f));
            Assert.True(Done("staff"));
        }

        player.Walk(ChambersRun.PassageToPanel[6..]);
        player.UseAt(1.6f, 26.4f, Chambers.PanelSeconds + 1f, () => Opened(Chambers.Panel));
        ChambersRun.Run(sim, 1f);
        player.Walk(ChambersRun.PanelToSupplies);
        Assert.True(Done("supplies"));
        Assert.True(sim.HasGoggles);
        player.Walk(ChambersRun.SuppliesToBreaker);
        player.UseAt(17.94f, 14f, Chambers.BreakerSeconds + 1f, () => Opened(Chambers.Breaker));
        ChambersRun.Run(sim, 0.2f);
        Assert.True(sim.PowerIsOff("building"));
        ChambersRun.Clear(sim, ChambersRun.OfTheHall);
        player.Walk(ChambersRun.BreakerToStairTop);
        player.Walk(ChambersRun.StairTopToEastWing);
        ChambersRun.Drop(sim, [.. Chambers.Snipers.Where((_, i) => i % 2 == 1 && (i < 2 || clearance != "agent"))]);
        player.Walk((23f, 40f));
        if (clearance == "covert")
        {
            player.Walk((6f, 40f), (6f, 36.4f), (8.4f, 35.6f), (6f, 36.4f), (6f, 40f));
            Assert.True(Done("tape"));
        }

        if (clearance != "agent")
        {
            player.Walk((-2f, 40f), (-2f, 48f));
            player.UseAt(-2f, 49.2f, Chambers.CopierSeconds + 1f, () => Opened(Chambers.Copier));
            player.Walk((-2f, 44f), (-2f, 40f));
            Assert.True(Done("records"));
        }

        player.Walk((-23f, 40f), (-23f, 36f));
        ChambersRun.Drop(sim, [.. Chambers.Snipers.Where((_, i) => i % 2 == 0 && (i < 2 || clearance != "agent"))]);
        ChambersRun.Run(sim, 0.2f);
        Assert.True(Done("snipers"));
        ChambersRun.Drop(sim, [.. sim.Guards.All.Select(guard => guard.Id).Where(id => Chambers.RowMen.Contains(id))]);
        player.Walk(ChambersRun.WestWingToHall);
        player.Walk((-9f, 32f), (-9f, 16f), (-9f, 14.6f));
        ChambersRun.Run(sim, 12f, () => sim.Standoff == StandoffStage.Stopped);
        Assert.Equal(StandoffStage.Stopped, sim.Standoff);
        Vector3 screen = ChambersRun.ScreenMiddle(sim, Chambers.LeftScreen);
        ChambersRun.ShootAt(sim, screen, () => sim.UntilTheWord <= 0f, () => sim.Standoff is StandoffStage.Broken or StandoffStage.Lost);
        Assert.True(sim.Standoff == StandoffStage.Broken, $"{sim.Standoff} {sim.StandoffLostBy}");
        ChambersRun.Drop(sim, [.. Chambers.StageMen]);
        for (int i = 0; i < 40 * 60 && !Done("hostages"); i++)
        {
            sim.Vitals.Heal(100f);
            ChambersRun.Run(sim, ChambersRun.Step);
        }

        output.WriteLine(string.Join(Environment.NewLine, sim.Messages));
        Assert.True(Done("hostages"));
        ChambersRun.Drop(sim, Chambers.Leader);
        player.Walk((-9f, 16f), (-9f, 32f), (0f, 32.4f), (0f, 36f));
        ChambersRun.Run(sim, 1f);
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            output.WriteLine($"{sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }
}