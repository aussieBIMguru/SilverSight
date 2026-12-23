using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SAFEHOUSE (R18): the level is sound and is what was agreed with Gavin: a tenement whose two stairs
/// take turns so that changing floor means crossing the flats, doors that can be barred and are forced,
/// charges that wait for someone to walk into them, papers to burn, three waves on a clock, floors that
/// can be lost, and a way out through the cellar once the last wave has come.
/// </summary>
public sealed class SafehouseTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build() => Bays.BuildRig(Safehouse.Bay, RigTime.Night, -1, []);

    /// <summary>A sim with the player stood somewhere, the attackers held still so nothing but the test moves them.</summary>
    private static GameSim At(Level level, Vector3 where, float yaw, string difficulty = "agent")
    {
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Find(difficulty), where, yaw);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static void Run(GameSim sim, float seconds, CommandButtons hold = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = hold }, Step);
        }
    }

    /// <summary>The yaw that faces a point from where the player stands.</summary>
    private static void Face(GameSim sim, Vector3 point)
    {
        Vector3 to = point - sim.Player.Position;
        float yaw = MathF.Atan2(-to.X, -to.Z);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);
    }

    private static DeviceDef Device(Level level, string id) => level.Def.Devices.First(device => device.Id == id);

    private static int IndexOf(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    /// <summary>Brings one attacker of a wave into the level and stands him somewhere.</summary>
    private static GuardState Put(GameSim sim, int wave, Vector3 where, string room)
    {
        sim.Guards.SendWave(SiegeDef.FirstWave + wave, where, sim.Level.RoomIndex(room), sim.Events);
        GuardState man = sim.Guards.All.First(guard => guard.Wave == SiegeDef.FirstWave + wave);
        sim.Figures.Place(man.Figure, where, 0f, sim.Level.RoomIndex(room));
        return man;
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Safehouse.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures, {def.Devices.Count} devices.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Empty(LockCheck.Problems(level, Safehouse.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
        Assert.Equal("Safehouse", def.Mission!.Title);
    }

    [Fact]
    public void TheStairsTakeTurns_SoChangingFloorMeansCrossingTheFlats()
    {
        Level level = Build();
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();

        // Neither stair goes all the way: a landing has a flight up from it in one well or the other, never both.
        for (int floor = Safehouse.Cellar; floor <= Safehouse.Top; floor++)
        {
            bool west = Safehouse.WestGoesUpFrom(floor);
            Assert.True(level.RoomIndex($"stair.{(west ? "w" : "e")}{floor}.1") >= 0);
            Assert.True(level.RoomIndex($"stair.{(west ? "e" : "w")}{floor}.1") < 0);
            if (floor > Safehouse.Cellar)
            {
                Assert.NotEqual(west, Safehouse.WestGoesUpFrom(floor - 1));
            }
        }

        // From the street door to the stove on the top floor: the way goes through both flats of every floor between.
        Vector3 start = level.FindPad(Safehouse.StartPad)!.Position;
        DeviceDef stove = Device(level, Safehouse.Stove);
        Vector3 atStove = new(stove.Position.X, Safehouse.FloorY(Safehouse.Top), stove.Position.Z + 0.9f);
        Assert.True(planner.Plan(start, level.RoomIndex(Safehouse.Room(0, "a.front")), atStove, level.RoomIndex(stove.Room), path));
        HashSet<string> through = [];
        float metres = 0f;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 point = path.Point(i);
            through.Add(level.Rooms[level.FindRoom(point + Vector3.UnitY * 0.5f, -1)].Def.Id);
            metres += i > 0 ? Vector3.Distance(path.Point(i - 1), point) : 0f;
        }

        output.WriteLine($"Street door to the stove: {metres:0} m through {through.Count} rooms.");
        for (int floor = 0; floor <= Safehouse.Top; floor++)
        {
            Assert.Contains(Safehouse.Room(floor, "a.back"), through);
            Assert.Contains(Safehouse.Room(floor, "b.back"), through);
        }

        Assert.True(metres > 110f);

        // And from the stove all the way down to the culvert, and from the roof to the stove.
        Assert.True(planner.Plan(atStove, level.RoomIndex(stove.Room), new Vector3(Safehouse.Width + 1.5f, Safehouse.FloorY(Safehouse.Cellar), 6f), level.RoomIndex(Safehouse.Culvert), path));
        Assert.True(planner.Plan(new Vector3(18f, Safehouse.FloorY(Safehouse.Roof), 9f), level.RoomIndex(Safehouse.RoofMain), atStove, level.RoomIndex(stove.Room), path));
    }

    [Fact]
    public void ABarredDoor_HoldsAgainstAShoulder_ForAboutTwentySeconds_ThenBreaks()
    {
        Level level = Build();
        DeviceDef bar = Device(level, Safehouse.Bar("street"));
        GameSim sim = At(level, new Vector3(bar.Position.X - 0.5f, 0f, 1.1f), 0f);
        int door = Devices.DoorNear(level, Safehouse.StreetDoor);
        Assert.True(door >= 0);
        Face(sim, bar.Position);
        Run(sim, 0.1f);
        Assert.Equal("BAR THE DOOR", sim.Devices.Prompt.Text);
        Run(sim, Devices.BarSeconds + 0.2f, CommandButtons.Use);
        Assert.True(sim.State.DoorBarred[door]);
        Assert.Contains("DOOR BARRED", sim.Messages);
        Assert.False(sim.Devices.MayOpen(door, sim.Player.Room, new Vector2(8f, 1f), out string why));
        Assert.Equal("BARRED", why);

        // The first wave comes for you and stops at the door. It holds, with the thump of it to hear.
        sim.Guards.Frozen = false;
        Run(sim, Safehouse.FirstWaveSeconds + 10f);
        Assert.Equal(1, sim.SiegeWavesOut);
        Assert.True(sim.State.DoorBarred[door], "The bar gave way at once.");
        Assert.True(sim.State.BarForced[door] > 1f, "Nobody has put a shoulder to the door.");
        Assert.True(sim.State.DoorOpen[door] < 0.01f);
        int street = level.RoomIndex(Safehouse.Street);
        Assert.All(sim.Guards.All.Where(guard => guard.Wave == SiegeDef.FirstWave), guard => Assert.Equal(street, sim.Figures.States[guard.Figure].Room));

        // And then it does not.
        for (int i = 0; i < 60 * 30 && sim.State.DoorBarred[door]; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(sim.State.DoorBarred[door]);
        Assert.Equal(1, sim.Devices.BarsBroken);
        Assert.Contains("A BAR HAS GIVEN WAY", sim.Messages);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[IndexOf(level, bar.Id)].State);
        Assert.InRange(sim.SiegeSeconds, Safehouse.FirstWaveSeconds + GameSim.BarHoldSeconds, Safehouse.FirstWaveSeconds + GameSim.BarHoldSeconds + 14f);
    }

    [Fact]
    public void ABarCanBeLiftedAgain_AndTheDoorOpens()
    {
        Level level = Build();
        DeviceDef bar = Device(level, Safehouse.Bar("west", 2));
        GameSim sim = At(level, new Vector3(bar.Position.X + 0.9f, Safehouse.FloorY(2), bar.Position.Z + 0.3f), 0f);
        int door = sim.Devices.Status[IndexOf(level, bar.Id)].Door;
        Face(sim, bar.Position);
        Run(sim, Devices.BarSeconds + 0.2f, CommandButtons.Use);
        Assert.True(sim.State.DoorBarred[door]);
        Run(sim, 0.2f);
        Assert.Equal("LIFT THE BAR", sim.Devices.Prompt.Text);
        Run(sim, Devices.BarSeconds + 0.2f, CommandButtons.Use);
        Assert.False(sim.State.DoorBarred[door]);
        Assert.True(sim.Devices.MayOpen(door, sim.Player.Room, new Vector2(4.5f, 3f), out _));
    }

    [Fact]
    public void AChargeSetByALandingDoor_WaitsForSomeoneToComeThrough_AndTakesHimWithIt()
    {
        Level level = Build();
        DeviceDef spot = Device(level, Safehouse.ChargeSpot(1, west: true));
        float y = Safehouse.FloorY(1);
        GameSim sim = At(level, new Vector3(spot.Position.X - 0.9f, y, spot.Position.Z), 0f);
        Assert.Equal(Safehouse.ChargesCarried, sim.Devices.Charges);
        Face(sim, spot.Position);
        Run(sim, Devices.PlantSeconds + 0.3f, CommandButtons.Use);
        int index = IndexOf(level, spot.Id);
        Assert.True(sim.Devices.Status[index].Planted);
        Assert.Contains("TRIP CHARGE SET", sim.Messages);
        Assert.Equal(Safehouse.ChargesCarried - 1, sim.Devices.Charges);

        // It waits. Nobody near it but you: nothing.
        Run(sim, 5f);
        Assert.NotEqual(DeviceState.Broken, sim.Devices.Status[index].State);

        // One of them comes up the stair and onto the landing.
        GuardState man = Put(sim, 0, new Vector3(1.8f, y, 6f), Safehouse.Landing(1, true));
        Run(sim, 0.2f);
        Assert.NotEqual(DeviceState.Broken, sim.Devices.Status[index].State);
        sim.Figures.Place(man.Figure, new Vector3(spot.Position.X - 1.2f, y, spot.Position.Z - 0.6f), 0f, level.RoomIndex(Safehouse.Landing(1, true)));
        Run(sim, 0.3f);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[index].State);
        Assert.True(sim.Figures.States[man.Figure].IsDown);
    }

    [Fact]
    public void ThePapersBurn_IfYouStandAtTheStoveLongEnough()
    {
        Level level = Build();
        DeviceDef stove = Device(level, Safehouse.Stove);
        GameSim sim = At(level, new Vector3(stove.Position.X, Safehouse.FloorY(Safehouse.Top), stove.Position.Z + 0.9f), 0f);
        Face(sim, stove.Position);
        Run(sim, 0.1f);
        Assert.Equal("BURN THE PAPERS", sim.Devices.Prompt.Text);
        Run(sim, Safehouse.BurnSeconds - 1f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("burn"));
        Run(sim, 1.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("burn"));
        Assert.Contains("THE PAPERS ARE BURNT", sim.Messages);
    }

    [Fact]
    public void ThreeWaves_ComeOnTheClock_FromTheStreet_TheYardAndCellar_ThenTheRoof()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        int Present() => sim.Guards.All.Count(guard => !sim.Figures.States[guard.Figure].Absent);
        Assert.Equal(Safehouse.StreetMen + Safehouse.YardMen + Safehouse.CellarMen + Safehouse.RoofMen, sim.Guards.All.Count);
        Assert.Equal(0, Present());
        Assert.InRange(sim.NextWaveIn, Safehouse.FirstWaveSeconds - 1f, Safehouse.FirstWaveSeconds);

        Run(sim, Safehouse.FirstWaveSeconds - 1f);
        Assert.Equal(0, sim.SiegeWavesOut);
        Run(sim, 2f);
        Assert.Equal(1, sim.SiegeWavesOut);
        Assert.Equal(Safehouse.StreetMen, Present());
        Assert.Contains("THEY ARE AT THE STREET DOOR", sim.Messages);

        Run(sim, Safehouse.WaveGapSeconds);
        Assert.Equal(2, sim.SiegeWavesOut);
        Assert.Equal(Safehouse.StreetMen + Safehouse.YardMen + Safehouse.CellarMen, Present());

        Run(sim, Safehouse.WaveGapSeconds);
        Assert.Equal(3, sim.SiegeWavesOut);
        Assert.Equal(sim.Guards.All.Count, Present());
        Assert.False(sim.SiegeOver);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("hold"));

        // The last wave has come; a minute on they call it off.
        Run(sim, Safehouse.OverSeconds + 1f);
        Assert.True(sim.SiegeOver);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hold"));
    }

    [Fact]
    public void LeftAlone_TheyClimbTheHouse_AndFindYouOnTheTopFloor()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        float highest = 0f;
        bool hunted = false;
        for (int i = 0; i < 60 * (Safehouse.FirstWaveSeconds + 60f) && !sim.PlayerDead && !hunted; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            foreach (GuardState guard in sim.Guards.All)
            {
                highest = MathF.Max(highest, sim.Figures.States[guard.Figure].Absent ? 0f : sim.Figures.States[guard.Figure].Position.Y);
                hunted |= guard.HasSpotted;
            }
        }

        output.WriteLine($"Highest an attacker got: {highest:0.0} m; found you: {hunted}; at {sim.SiegeSeconds:0} s.");
        Assert.True(highest >= Safehouse.FloorY(Safehouse.Top) - 0.1f, $"They only got as high as {highest:0.0} m.");
        Assert.True(hunted || sim.PlayerDead);
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("secret", false)]
    [InlineData("covert", true)]
    public void AnAttackerLeftStandingAtTheHeartOfAFloor_LosesIt_WhichOnlyCovertMinds(string difficulty, bool fails)
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f, difficulty);
        Put(sim, 0, new Vector3(8f, Safehouse.FloorY(2), 9f), Safehouse.Room(2, "a.back"));
        Run(sim, GameSim.FloorLostSeconds - 1f);
        Assert.Equal(0, sim.FloorsLost);
        Run(sim, 2f);
        Assert.Equal(1, sim.FloorsLost);
        Assert.True(sim.IsFloorLost(1));
        Assert.False(sim.IsFloorLost(0));
        Assert.Contains("THE SECOND FLOOR IS LOST", sim.Messages);
        Assert.Equal(fails, sim.Mission.StateOf("floors") == ObjectiveState.Failed);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void TheWayOut_IsNoWayOut_UntilThePapersAreBurntAndTheLastWaveHasCome()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(Safehouse.Width + 1.5f, Safehouse.FloorY(Safehouse.Cellar), 6f), 0f);
        Assert.Equal(Safehouse.Culvert, level.Rooms[sim.Player.Room].Def.Id);
        Run(sim, 1f);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("out"));

        // The papers burnt (said so here, not walked to), and still it waits for the siege.
        sim.Devices.Status[IndexOf(level, Safehouse.Stove)].Opened = true;
        Run(sim, Safehouse.FirstWaveSeconds + Safehouse.WaveGapSeconds * 2f + 5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("burn"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Run(sim, Safehouse.OverSeconds);
        Assert.True(sim.SiegeOver);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void ABotWalksTheWholeHouse_UpToTheStove_BurnsThePapers_AndDownToTheCulvert()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Safehouse.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            // This is about the house, not the fight: nobody comes.
            guard.Wave = 99;
        }

        Assert.Equal(["halden_s"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        WalkerBot bot = new(sim);
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();

        void Go(Vector3 to, string room)
        {
            Assert.True(planner.Plan(sim.Player.Position, sim.Player.Room, to, level.RoomIndex(room), path), $"No way from {bot.Room} to {room}.");
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 point = path.Point(i);
                Assert.True(bot.WalkTo(point.X, point.Z, seconds: 12f), $"Stopped short of {point} (point {i} of {path.Count}) at {sim.Player.Position} in {bot.Room}.");
            }
        }

        // By the back room for the house guns, then up through every floor.
        Go(new Vector3(19f, 0f, 10.7f), Safehouse.Room(0, "b.back"));
        Assert.Contains("kolt_varga_74", sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Contains("harrow12", sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        DeviceDef stove = Device(level, Safehouse.Stove);
        Go(new Vector3(stove.Position.X, Safehouse.FloorY(Safehouse.Top), stove.Position.Z + 0.9f), stove.Room);
        float climbed = (float)sim.Seconds;
        Face(sim, stove.Position);
        Run(sim, Safehouse.BurnSeconds + 0.5f, CommandButtons.Use);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("burn"));

        // Out onto the roof and back, then all the way down.
        Go(new Vector3(10f, Safehouse.FloorY(Safehouse.Roof), 9f), Safehouse.RoofMain);
        Go(new Vector3(Safehouse.Width + 1.5f, Safehouse.FloorY(Safehouse.Cellar), 6f), Safehouse.Culvert);
        output.WriteLine($"Street door to the stove by way of the guns: {climbed:0} s. The whole walk: {sim.Seconds:0} s.");
        Assert.True(climbed < Safehouse.FirstWaveSeconds + 15f, $"The climb takes {climbed:0} s: the first wave is in the house before you can be ready.");

        // With nobody left to come the siege is soon over, and that is the way out.
        for (int i = 0; i < 60 * 400 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }
}
