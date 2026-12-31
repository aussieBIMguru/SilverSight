using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>SUBWAY's lines and the men beside them (R46): somewhere to go from everywhere, nobody struck on their rounds, and each lot of ropes when it should come.</summary>
public sealed class SubwayLinesTests(ITestOutputHelper output)
{
    /// <summary>Seconds a person is allowed between being told of a train and setting off.</summary>
    private const float Reaction = 1f;

    private static readonly Level Built = SubwayRun.Build();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void FromAnywhereOnALine_WhoeverMovesAtTheWarning_IsClearInTime(int line)
    {
        TrainDef train = Built.Def.Trains[line];
        PadDef[] refuges = [.. train.Refuges.Select(id => Built.Def.Pads.Single(pad => pad.Id == id))];
        float west = MathF.Min(train.FromX, train.ToX), worst = 0f;
        for (float x = line == 0 ? -1f : 79f; x <= (line == 0 ? 127f : 213f); x += 2f)
        {
            GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(x, Subway.BedY, (train.Z0 + train.Z1) / 2f));
            ChambersRun.Clear(sim, _ => false);
            ChambersRun.Run(sim, 60f, () => sim.PlayerDead || sim.Messages.Contains(train.WarnMessage));
            Assert.False(sim.PlayerDead, $"No warning at {x}.");
            ChambersRun.Run(sim, Reaction);
            double told = sim.Seconds;
            Vector3 at = sim.Player.Position;
            PadDef nearest = refuges.OrderBy(pad => MathF.Abs(pad.Position.X - at.X)).First();
            WalkerBot bot = new(sim);
            bool there = bot.WalkTo(nearest.Position.X, (train.Z0 + train.Z1) / 2f, seconds: 6f) && bot.WalkTo(nearest.Position.X, nearest.Position.Z, seconds: 6f);
            worst = MathF.Max(worst, (float)(sim.Seconds - told));
            Assert.True(there && !sim.PlayerDead, $"From {x}: {(sim.PlayerDead ? "struck" : "stuck")} on the way to {nearest.Id}, at {sim.Player.Position}.");
        }

        output.WriteLine($"{train.Id}: the furthest took {worst:0.0} s; the warning is {train.DueSeconds} s and comes from {west}.");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void NobodyIsStruck_OnTheirRounds(string clearance)
    {
        // The player is shut in with Quill, where nobody can find them.
        GameSim sim = SubwayRun.NewSimAt(clearance, new Vector3(168f, 0f, 52f));
        Dictionary<string, HashSet<string>> rooms = [];
        for (int i = 0; i < 240 * 60; i++)
        {
            sim.Step(PlayerCommand.Idle, SubwayRun.Step);
            if (i % 30 == 0)
            {
                foreach (GuardState guard in sim.Guards.All.Where(guard => !sim.Figures.States[guard.Figure].Absent && guard.Def.Route is { Length: > 1 }))
                {
                    if (!rooms.TryGetValue(guard.Id, out HashSet<string>? seen))
                    {
                        rooms[guard.Id] = seen = [];
                    }

                    seen.Add(FormattableString.Invariant($"{sim.Figures.States[guard.Figure].Position.X:0}"));
                }
            }
        }

        foreach ((string id, HashSet<string> seen) in rooms)
        {
            output.WriteLine($"{id}: {seen.Count} places");
        }

        Assert.Equal(0, sim.TrainStruck);
        Assert.All(rooms, pair => Assert.True(pair.Value.Count > 3, $"{pair.Key} stood still."));
    }

    [Fact]
    public void ThePatrol_ComesDownTheVent_AsThePlatformIsReached_AndTheShaftsOnlyIfItIsLoud()
    {
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(19f, 0f, 9.6f));
        ChambersRun.Clear(sim, id => id.StartsWith("vent", StringComparison.Ordinal));
        ChambersRun.Run(sim, 3f);
        Assert.Equal(0, sim.DropsBegun);
        Assert.True(new WalkerBot(sim).WalkTo(20f, 6.8f));
        ChambersRun.Run(sim, 9f);
        Assert.Equal(1, sim.DropsBegun);
        Assert.All((string[])["vent.1", "vent.2"], id => Assert.False(sim.Figures.States[ChambersRun.Figure(sim, id)].Absent));

        GameSim quiet = SubwayRun.NewSimAt("agent", new Vector3(200f, 0f, 9f));
        ChambersRun.Clear(quiet, id => id.StartsWith("shaft", StringComparison.Ordinal));
        ChambersRun.Run(quiet, 5f);
        Assert.Equal(0, quiet.DropsBegun);
        quiet.Guards.RaiseAlarmAt(quiet.Player.Position, quiet.Player.Room, quiet.Events);
        ChambersRun.Run(quiet, 2f);
        Assert.Equal(1, quiet.DropsBegun);
    }

    [Fact]
    public void ATrackWorkerHurt_EndsTheMission_AndBeingSeenEndsOnlyThat()
    {
        GameSim sim = SubwayRun.NewSim("covert");
        ChambersRun.Run(sim, 0.5f);
        sim.Figures.Hurt(ChambersRun.Figure(sim, Subway.Workers[0]), 1000f, sim.Seconds, null);
        ChambersRun.Run(sim, 0.5f);
        output.WriteLine($"{sim.Mission.StateOf("workers")} {sim.Mission.Outcome} harmed {sim.Mission.Stats.CiviliansHarmed}");
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("workers"));

        GameSim seen = SubwayRun.NewSimAt("covert", new Vector3(24.8f, Subway.HallY, 20.6f), 180f * MathF.PI / 180f);
        ChambersRun.Run(seen, 6f, () => seen.Mission.StateOf("unseen") == ObjectiveState.Failed || seen.PlayerDead);
        Assert.Equal(ObjectiveState.Failed, seen.Mission.StateOf("unseen"));
        Assert.Equal(ObjectiveState.Open, seen.Mission.StateOf("map"));
    }

    [Fact]
    public void AtTheDoor_TheyComeFromBehindAndAbove_AndQuillTalksAllTheWay()
    {
        GameSim sim = SubwayRun.NewSimAt("agent", new Vector3(205.9f, 0f, 32.1f));
        ChambersRun.Clear(sim, id => id.StartsWith("behind", StringComparison.Ordinal) || id.StartsWith("above", StringComparison.Ordinal));
        sim.Devices.HandOver(Subway.SearchMap, sim.Player.Position, sim.Events, sim.Messages);
        new TowerTests.Player(sim).UseAt(206.2f, 32.95f, 4f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Subway.Tiles)].Opened);
        sim.Player.Place(sim.Level, new Vector3(181.1f, 0f, 49.2f), 90f * MathF.PI / 180f);
        new TowerTests.Player(sim).UseAt(180.06f, 48.4f, 2f, () => sim.Devices.Status[TowerTests.Device(sim.Level, Subway.Bell)].Opened);
        for (float t = 0f; t < Subway.LocksSeconds + 0.4f; t += SubwayRun.Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, SubwayRun.Step);
        }

        Assert.False(sim.PlayerDead);
        Assert.Equal(2, sim.DropsBegun);
        Assert.Equal(2, sim.PartiesOut);
        Assert.Equal(2, sim.DoorsLetGo);

        // In: the outer door is shut on whoever is after them, and beaten on, and only then does the inner one open.
        int outer = Devices.DoorNear(sim.Level, Subway.QuillDoor, Subway.PlatformY);
        sim.Player.Place(sim.Level, new Vector3(176f, 0f, 50f), 90f * MathF.PI / 180f);
        bool pounded = false;
        for (float t = 0f; t < Subway.InnerSeconds + 1.5f; t += SubwayRun.Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, SubwayRun.Step);
            pounded |= sim.Events.Any(happened => happened.Kind == SimEventKind.DoorPounded);
        }

        output.WriteLine(string.Join(Environment.NewLine, sim.Messages));
        Assert.True(sim.State.DoorLocked[outer], "The outer door wasn't locked.");
        Assert.True(pounded, "Nobody beat on it.");
        Assert.Equal(3, sim.DoorsLetGo);
        Assert.All((string[])["ELEVEN LOCKS", "THAT'S THREE", "MIND THE VENTS", "PEMBERTON", "WIPE YOUR FEET", "PLANS OF THE HOUSE"], words => Assert.Contains(sim.Messages, line => line.Contains(words, StringComparison.Ordinal)));
    }
}