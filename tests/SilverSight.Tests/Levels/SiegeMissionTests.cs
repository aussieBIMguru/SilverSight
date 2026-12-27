using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>SIEGE's people and its mission (R41): who is held and how they get out, who is there on which clearance, and the whole thing done from the roof to the street.</summary>
public sealed class SiegeMissionTests(ITestOutputHelper output)
{
    private const float Step = WalkerBot.Step;

    private static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == id);

    private static Person Who(GameSim sim, string id) => sim.People.All.Single(person => person.Def.Id == id);

    private static void Wait(GameSim sim, float seconds, Func<bool> until)
    {
        for (int i = 0; i < seconds * 60f && !until(); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    /// <summary>Walks up to somebody held and frees them.</summary>
    private static void Free(GameSim sim, TowerTests.Player player, string id, float x, float z)
    {
        player.Walk((x, z));
        Vector3 at = sim.Figures.States[Who(sim, id).Figure].Position;
        player.UseAt(at.X, at.Z, People.FreeSeconds + 1f, () => Who(sim, id).State != PersonState.Held);
    }

    /// <summary>The whole mission with nobody in the way: every hostage freed, everything done, out by the front door.</summary>
    /// <param name="sim">The sim, with its guards already sent away.</param>
    /// <param name="watch">Whether to restart the surveillance.</param>
    /// <param name="floorDone">Called as each floor is finished with, before leaving it.</param>
    private static void PlayThrough(GameSim sim, bool watch, Action<string>? floorDone = null)
    {
        TowerTests.Player player = new(sim);
        player.Walk(SiegeRun.RoofToSecond);
        player.Walk((5f, 12.5f), (5f, 10.3f), (6.6f, 9.2f), (6.6f, 5.5f));
        Free(sim, player, Siege.Others[0], 6.6f, 2.4f);
        Free(sim, player, Siege.Others[1], 5.6f, 2.2f);
        player.Walk((6.6f, 5.5f));
        player.Walk(SiegeRun.SecondToChief[4..]);
        Free(sim, player, Siege.Hask, 27.6f, 5.4f);
        floorDone?.Invoke("second");
        player.Walk((25f, 9.5f));
        player.Walk([.. SiegeRun.SecondToChief.Reverse().Skip(1), (1f, 12.5f)]);
        player.Walk(SiegeRun.SecondToFirst);
        player.Walk(SiegeRun.FirstToBack[..6]);
        Free(sim, player, Siege.Marsh, 16.4f, 2.8f);
        player.Walk((17f, 5.5f), (17.4f, 8.1f));
        player.UseAt(18.66f, 8.1f, Siege.FilesSeconds + 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Siege.Files)].Opened);
        player.Walk((17f, 5.5f), (21f, 5.5f), (23.6f, 5.5f));
        Free(sim, player, Siege.Others[2], 27.2f, 6.6f);
        Free(sim, player, Siege.Others[3], 27.2f, 8.2f);
        floorDone?.Invoke("first");
        player.Walk((23.6f, 9.4f), (25f, 10f), (25f, 12.5f), (20.85f, 12.5f));
        player.Walk(SiegeRun.BackToBelow);
        player.Walk((25f, 12.5f), (25f, 10f), (27.4f, 7f));
        Free(sim, player, Siege.Others[4], 27.4f, 3.8f);
        Free(sim, player, Siege.Quill, 28.4f, 3.7f);
        floorDone?.Invoke("below");
        player.Walk((27.4f, 7f), (25f, 10f), (25f, 12.5f), (21f, 12.5f));
        if (watch)
        {
            player.Walk((7.6f, 12.5f), (7.6f, 16.2f));
            player.UseAt(7.6f, 17.28f, Siege.SurveillanceSeconds + 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Siege.Surveillance)].Opened);
            player.Walk((7.6f, 12.5f));
        }

        player.Walk(SiegeRun.BelowToCage);
        player.UseAt(13.25f, 7.32f, Siege.BrakeSeconds + 2f, () => sim.Mission.StateOf("brake") == ObjectiveState.Done);
        player.Walk((15f, 9f), (16.4f, 10.1f));
        player.UseAt(16.8f, 10.95f, 2f, () => sim.Mission.StateOf("file") == ObjectiveState.Done);
        player.Walk((15f, 7.8f));
        player.Walk(SiegeRun.CageToHatch);
        SiegeRun.UpTheLift(sim);
        player.Walk(SiegeRun.PostToStreet);
        Wait(sim, 2f, () => sim.Mission.Outcome != MissionOutcome.Playing);
    }

    [Theory]
    [InlineData("agent", 9 - 3)]
    [InlineData("secret", 9 - 1)]
    [InlineData("covert", 9)]
    public void TheWholeMission_CanBeDone_OnEachClearance(string clearance, int objectives)
    {
        GameSim sim = SiegeRun.NewSim(Difficulty.Find(clearance));
        Assert.Equal(objectives, sim.Mission.Objectives.Count);
        TowerTests.SendGuardsAway(sim);
        PlayThrough(sim, watch: clearance != "agent");
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            output.WriteLine($"{sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        Assert.Equal(8, sim.People.HostagesSafe);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        output.WriteLine($"{sim.Seconds:0} s with nobody in the way.");
    }

    [Fact]
    public void EachGroup_OnceFreed_GetsToTheRoofOnTheirOwnFeet_AndIsGone()
    {
        // With the rule that counts someone safe once you have left them to it turned off: they have to walk it.
        LevelDef def = Siege.Build();
        def = def with { Figures = [.. def.Figures.Select(figure => figure.Held is null ? figure : figure with { Held = figure.Held with { AwayMetres = 0f } })] };
        GameSim sim = SilverSight.Game.Bays.NewSim(Level.Build(def), Siege.Bay, Difficulty.SecretAgent);
        TowerTests.SendGuardsAway(sim);
        Dictionary<string, string[]> groups = new()
        {
            ["second"] = [Siege.Others[0], Siege.Others[1], Siege.Hask],
            ["first"] = [Siege.Marsh, Siege.Others[2], Siege.Others[3]],
            ["below"] = [Siege.Quill, Siege.Others[4]],
        };
        PlayThrough(sim, watch: true, floor =>
        {
            double from = sim.Seconds;
            Wait(sim, 120f, () => groups[floor].All(id => Who(sim, id).State == PersonState.Safe));
            Assert.All(groups[floor], id => Assert.Equal(PersonState.Safe, Who(sim, id).State));
            Assert.All(groups[floor], id => Assert.Contains(sim.Level.Rooms[sim.Figures.States[Who(sim, id).Figure].Room].Def.Id, Siege.RoofRooms));
            Wait(sim, People.GoneAfterSeconds + 1f, () => false);
            Assert.All(groups[floor], id => Assert.True(sim.Figures.States[Who(sim, id).Figure].Absent));
            output.WriteLine($"{floor}: up on the roof {sim.Seconds - from - People.GoneAfterSeconds - 1f:0} s after the last was freed.");
        });
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void Hask_IsNotOnTheRadio_UntilHeIsOnTheRoof()
    {
        GameSim sim = SiegeRun.NewSim();
        TowerTests.SendGuardsAway(sim);
        Assert.False(sim.Mission.RadioUp);
        bool upFirst = false, saidBefore = false;
        PlayThrough(sim, watch: true, floor =>
        {
            if (floor == "second")
            {
                saidBefore = sim.Messages.Any(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
                Wait(sim, 60f, () => sim.Mission.StateOf("hask") == ObjectiveState.Done);
                upFirst = sim.Mission.RadioUp;
            }
        });
        Assert.False(saidBefore);
        Assert.True(upFirst);
        Assert.Contains(sim.Messages, line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("captor.chief", Siege.Hask, 25f, 9.6f)]
    [InlineData("captor.marsh", Siege.Marsh, 13f, 6f)]
    public void ACaptorWhoSeesYou_TurnsOnTheHostage_AndCountsAsActOneDoes(string captor, string held, float x, float z)
    {
        Level level = SiegeRun.Build();
        FigureDef hostage = level.Figures[Figure(level, held)].Def;
        GameSim sim = new(level, new Vector3(x, hostage.Position.Y, z), 0f, difficulty: Difficulty.SecretAgent);
        foreach (GuardState other in sim.Guards.All.Where(guard => guard.Id != captor))
        {
            sim.Figures.States[other.Figure].Health = 0f;
            sim.Figures.States[other.Figure].Absent = true;
        }

        GuardState his = sim.Guards.All.Single(guard => guard.Id == captor);
        his.HasSpotted = true;
        Wait(sim, 1f, () => his.TurnedOnHostage);
        Assert.True(his.TurnedOnHostage);
        Assert.InRange(Who(sim, held).WarningLeft, People.WarningSeconds - 0.1f, People.WarningSeconds);
        double from = sim.Seconds;
        Wait(sim, 10f, () => Who(sim, held).State == PersonState.Dead);
        Assert.InRange(sim.Seconds - from, People.WarningSeconds - 0.1f, People.WarningSeconds + 0.1f);

        // Hask, Marsh or Quill lost is the mission lost, at every clearance, and the screen says who.
        Wait(sim, 0.1f, () => false);
        Assert.False(sim.Mission.CanBeCompleted);
        Assert.EndsWith("IS DEAD", sim.Mission.FailedBecause);
    }

    [Theory]
    [InlineData("agent", 15, 3)]
    [InlineData("secret", 23, 5)]
    [InlineData("covert", 23, 5)]
    public void ThereAreFewerOfThem_OnAgent(string clearance, int onDuty, int elite)
    {
        GameSim sim = SiegeRun.NewSim(Difficulty.Find(clearance));
        GuardState[] here = [.. sim.Guards.All.Where(guard => !sim.Figures.States[guard.Figure].Absent)];
        Assert.Equal(onDuty, here.Length);
        Assert.Equal(elite, here.Count(guard => Siege.Elite.Contains(guard.Id)));
        GuardState leader = sim.Guards.All.Single(guard => guard.Id == Siege.Elite[0]), plain = sim.Guards.All.Single(guard => guard.Id == "roof.1");
        Assert.Equal(Siege.EliteHealth, sim.Figures.States[leader.Figure].Health / sim.Figures.States[plain.Figure].Health, 0.001f);

        // Everyone starts on the floor of the room he is said to be in.
        Assert.All(sim.Guards.All, guard => Assert.Equal(sim.Level.RoomIndex(sim.Level.Figures[guard.Figure].Def.Room), sim.Figures.States[guard.Figure].Room));
    }
}
