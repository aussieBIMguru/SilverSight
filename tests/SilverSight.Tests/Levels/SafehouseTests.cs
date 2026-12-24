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
        string[] outside = [Safehouse.Street, Safehouse.StreetArch];
        Assert.All(sim.Guards.All.Where(guard => guard.Wave == SiegeDef.FirstWave), guard =>
            Assert.Contains(level.Rooms[sim.Figures.States[guard.Figure].Room].Def.Id.Split('|')[0], outside.Concat(level.Def.Rooms.Where(room => room.Id.StartsWith("door.", StringComparison.Ordinal) && room.Id.Contains(Safehouse.Street, StringComparison.Ordinal)).Select(room => room.Id))));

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
        GuardState man = Put(sim, 0, new Vector3(0.9f, y, 5.6f), Safehouse.Landing(1, true));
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
        int Present() => sim.Guards.All.Count(guard => guard.Wave is >= SiegeDef.FirstWave and < SiegeDef.LateWave && !sim.Figures.States[guard.Figure].Absent);
        int waveMen = Safehouse.StreetMen + Safehouse.YardMen + Safehouse.CellarMen + Safehouse.RoofMen;
        Assert.Equal(waveMen + Safehouse.Insiders.Length + Safehouse.LateMen.Length, sim.Guards.All.Count);

        // Two of them are in the street from the start, as the briefing says; the rest are nowhere to be seen.
        Assert.Equal(Safehouse.StreetWatchers, Present());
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
        Assert.Equal(waveMen, Present());
        Assert.False(sim.SiegeOver);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("hold"));

        // The last wave has come; a minute on they call it off.
        Run(sim, Safehouse.OverSeconds + 1f);
        Assert.True(sim.SiegeOver);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hold"));
    }

    [Fact]
    public void LeftAlone_EveryManOfEveryWave_ClimbsTheHouseToTheTopFloor_AndNoTwoStandInOneSpot()
    {
        // Fails without the deeper stair heads: with 0.6 m to turn in at the top of a flight a quarter
        // of each wave stood on the last step for good, five of them in one another (first review).
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Safehouse.Bay, Difficulty.Agent, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        float top = Safehouse.FloorY(Safehouse.Top) - 0.1f;
        GuardState[] men = [.. sim.Guards.All.Where(guard => guard.Wave is >= SiegeDef.FirstWave and < SiegeDef.LateWave)];
        float[] arrived = [.. men.Select(_ => -1f)];
        int together = 0, longestTogether = 0;
        const float Allowed = 150f;
        for (int i = 0; i < 60 * (Safehouse.FirstWaveSeconds + Safehouse.WaveGapSeconds * 2f + Allowed) && arrived.Any(at => at < 0f); i++)
        {
            // Nothing stops them and nothing stops you being shot: you are kept alive to be found.
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            for (int m = 0; m < men.Length; m++)
            {
                FigureState body = sim.Figures.States[men[m].Figure];
                if (arrived[m] < 0f && !body.Absent && body.Position.Y >= top && men[m].Mind != GuardMind.Reserve)
                {
                    arrived[m] = sim.SiegeSeconds;
                }
            }

            // Two men may squeeze past each other in a doorway. Standing in one another is something else:
            // it is counted by how long any two stay within a hand of each other.
            if (i % 30 == 0 && sim.SiegeWavesOut > 0)
            {
                together = sim.Guards.ClosestPair(SiegeDef.FirstWave) < 0.2f ? together + 1 : 0;
                longestTogether = Math.Max(longestTogether, together);
            }
        }

        for (int m = 0; m < men.Length; m++)
        {
            FigureState body = sim.Figures.States[men[m].Figure];
            int wave = men[m].Wave - SiegeDef.FirstWave;
            float sent = Safehouse.FirstWaveSeconds + wave * Safehouse.WaveGapSeconds;
            output.WriteLine($"{men[m].Id}: top floor at {arrived[m]:0} s (sent at about {sent:0}).");
            Assert.True(arrived[m] >= 0f, $"'{men[m].Id}' never reached the top floor: {men[m].Mind} at {body.Position} in {level.Rooms[body.Room].Def.Id}.");
            Assert.True(arrived[m] <= sent + Allowed, $"'{men[m].Id}' took {arrived[m] - sent:0} s to climb.");
        }

        output.WriteLine($"The longest any two stayed within 0.2 m of each other: {longestTogether * 0.5f:0.0} s.");
        Assert.True(longestTogether <= 6, $"Two of them stood in one another for {longestTogether * 0.5f:0.0} s.");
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
        Run(sim, GameSim.FloorLostSeconds * GameSim.FloorWarnShare + 0.5f);
        Assert.Contains("THEY HOLD THE SECOND FLOOR: DRIVE THEM OUT", sim.Messages);
        Run(sim, GameSim.FloorLostSeconds * (1f - GameSim.FloorWarnShare) - 1.5f);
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
    public void AFloorIsNotLost_WhileYouAreOnItFightingForIt()
    {
        // Fails without the rule: stood at the stove, the third floor was lost because men shot at
        // you from its back room's doorway for ten seconds (first review).
        Level level = Build();
        GameSim sim = At(level, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f, "covert");
        Put(sim, 0, new Vector3(8f, Safehouse.FloorY(Safehouse.Top), 9f), Safehouse.Room(Safehouse.Top, "a.back"));
        Run(sim, GameSim.FloorLostSeconds * 3f);
        Assert.Equal(0, sim.FloorsLost);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("floors"));
    }

    [Fact]
    public void TheHouseCannotBeHeldFromTheCulvertOrTheStreet_TheClockWaitsForYouToComeBackIn()
    {
        // Fails without the rule: stood in the culvert from the first second, the hold was done when
        // the clock ran out and the mission ended there (first review).
        Level level = Build();
        foreach ((Vector3 where, string room) in new[]
        {
            (new Vector3(Safehouse.Width + 1.5f, Safehouse.FloorY(Safehouse.Cellar), 5.2f), Safehouse.Culvert),
            (new Vector3(2f, 0f, -4f), Safehouse.Street),
        })
        {
            GameSim sim = At(level, where, 0f);
            Assert.Equal(room, level.Rooms[sim.Player.Room].Def.Id);
            sim.Devices.Status[IndexOf(level, Safehouse.Stove)].Opened = true;
            Run(sim, Safehouse.FirstWaveSeconds + Safehouse.WaveGapSeconds * 2f + Safehouse.OverSeconds + 30f);
            Assert.True(sim.AwayFromThePlace);
            Assert.Contains("THE HOUSE IS NOT HELD FROM OUT HERE", sim.Messages);

            // In the culvert nothing starts. In the street the two men watching the door see you, and
            // that brings the first lot (second review): but the clock still waits, and no more come.
            Assert.Equal(room == Safehouse.Street ? 1 : 0, sim.SiegeWavesOut);
            Assert.True(sim.SiegeSeconds < 1f);
            Assert.False(sim.SiegeOver);
            Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
            Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("hold"));
        }
    }

    [Fact]
    public void WhenAWaveIsAllButDown_TheNextDoesNotWaitForTheClock_AndTheSiegeEndsWithTheLastMan()
    {
        Level level = Build();
        GameSim sim = At(level, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        Run(sim, Safehouse.FirstWaveSeconds + 1f);
        Assert.Equal(1, sim.SiegeWavesOut);
        Assert.Contains("MEN IN THE STREET: THEY ARE COMING FOR THE FRONT DOOR", sim.Messages);

        void Drop(int wave)
        {
            foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Wave == SiegeDef.FirstWave + wave))
            {
                sim.Figures.Hurt(guard.Figure, 1000f, sim.Seconds, sim.Events);
            }
        }

        // All of the first wave down. The second was due a minute later: it comes in under twenty seconds.
        Drop(0);
        Run(sim, GameSim.EarlyAfterSeconds + GameSim.WaveWarningSeconds + 2f);
        Assert.Equal(2, sim.SiegeWavesOut);
        Assert.True(sim.SiegeSeconds < Safehouse.FirstWaveSeconds + Safehouse.WaveGapSeconds - 20f, $"The second wave waited until {sim.SiegeSeconds:0} s.");
        Assert.Contains("MORE OF THEM: THE YARD AND THE CELLAR", sim.Messages);
        Drop(1);
        Run(sim, GameSim.EarlyAfterSeconds + GameSim.WaveWarningSeconds + 2f);
        Assert.Equal(3, sim.SiegeWavesOut);
        Assert.Contains("BOOTS ON THE NEXT ROOF", sim.Messages);
        Assert.False(sim.SiegeOver);
        Drop(2);
        Run(sim, 2f);
        Assert.True(sim.SiegeOver);
        Assert.Contains("THAT WAS THE LAST OF THEM", sim.Messages);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hold"));
        Assert.True(sim.SiegeSeconds < level.Def.Mission!.TargetSeconds - 100f);
    }

    [Fact]
    public void EveryBar_BarsTheDoorBesideIt_OnItsOwnFloor_AndIsForcedOnlyFromTheOtherSide()
    {
        // Fails without height in the door lookup: the nine bars upstairs barred doors on the ground
        // floor and in the cellar, one of them on the only way out (first review).
        Level level = Build();
        GameSim sim = At(level, new Vector3(7.8f, Safehouse.FloorY(Safehouse.Top), 3f), 0f);
        DeviceDef[] bars = [.. level.Def.Devices.Where(device => device.Kind == DeviceKind.DoorBar)];
        Assert.Equal(11, bars.Length);
        HashSet<int> doors = [];
        foreach (DeviceDef bar in bars)
        {
            int door = sim.Devices.Status[IndexOf(level, bar.Id)].Door;
            Assert.True(door >= 0, $"'{bar.Id}' has no door.");
            Assert.True(doors.Add(door), $"'{bar.Id}' shares its door with another bar.");
            Portal portal = level.Portals[level.Doors[door]];
            int room = level.RoomIndex(bar.Room);
            Assert.True(TouchesOrIsBeside(level, portal, room), $"'{bar.Id}' in {bar.Room} bars a door between {level.Rooms[portal.RoomA].Def.Id} and {level.Rooms[portal.RoomB].Def.Id}.");
            Assert.Equal(level.Rooms[room].Def.FloorY, portal.Def.SillY, 2);
        }

        // The second floor's west landing door, barred from inside the flat. A man in the flat with
        // you is on the bar's side: he forces nothing. A man on the landing does.
        DeviceDef west = Device(level, Safehouse.Bar("west", 2));
        int barred = sim.Devices.Status[IndexOf(level, west.Id)].Door;
        sim.State.DoorBarred[barred] = true;
        float y = Safehouse.FloorY(2);
        GuardState man = Put(sim, 0, new Vector3(4.9f, y, 3f), Safehouse.Room(2, "a.front"));
        Run(sim, 3f);
        Assert.Equal(0f, sim.State.BarForced[barred]);

        // What he does do, being on the bar's side, is lift it (second review); it is dropped again here.
        Assert.False(sim.State.DoorBarred[barred]);
        Assert.Contains("THEY HAVE LIFTED A BAR", sim.Messages);
        sim.Figures.Place(man.Figure, new Vector3(2.8f, y, 3f), 0f, level.RoomIndex(Safehouse.Landing(2, true)));
        sim.State.DoorBarred[barred] = true;
        Run(sim, 3f);
        Assert.InRange(sim.State.BarForced[barred], 2.5f, 3.1f);

        // And the doors of the floors above and below are as they were.
        Assert.Equal(1, sim.State.DoorBarred.Count(barredNow => barredNow));
    }

    /// <summary>Whether a room is one of a door's two, or is joined to one of them by a single opening.</summary>
    private static bool TouchesOrIsBeside(Level level, Portal door, int room)
    {
        if (door.RoomA == room || door.RoomB == room)
        {
            return true;
        }

        foreach (int side in (int[])[door.RoomA, door.RoomB])
        {
            foreach (int index in level.Rooms[side].Portals)
            {
                if (level.Portals[index].Other(side) == room)
                {
                    return true;
                }
            }
        }

        return false;
    }

    [Fact]
    public void InEveryLevel_AThingThatNamesADoor_GetsADoorBesideIt_AndOnlyTheHousesOfSeveralFloorsChangedWhichOne()
    {
        (string Name, LevelDef Def)[] levels =
        [
            ("old rig", HalcyonRig.Build(RigTime.Night, out _)), ("platform", PlatformRig.Build()), ("barracks", Barracks.Build()), ("train", Train.Build()),
            ("vienna", Vienna.Build()), ("safehouse", Safehouse.Build()), ("embassy", Embassy.Build()),
        ];
        foreach ((string name, LevelDef def) in levels)
        {
            Level level = Level.Build(def);
            int changed = 0;
            foreach (DeviceDef device in def.Devices.Where(device => device.Door is not null))
            {
                Vector2 at = device.Door!.Value;
                int door = Devices.DoorNear(level, at, device.Position.Y);
                Assert.True(door >= 0, $"{name}: '{device.Id}' names a door that is not there.");
                Portal portal = level.Portals[level.Doors[door]];
                int room = level.RoomIndex(device.Room);
                Assert.True(TouchesOrIsBeside(level, portal, room),
                    $"{name}: '{device.Id}' in {device.Room} gets the door between {level.Rooms[portal.RoomA].Def.Id} and {level.Rooms[portal.RoomB].Def.Id}.");
                if (door != Devices.DoorNear(level, at))
                {
                    changed++;
                    output.WriteLine($"{name}: '{device.Id}' now gets a different door than plan alone gave it.");
                }
            }

            // Only SAFEHOUSE had things naming doors that stand one above another.
            output.WriteLine($"{name}: {def.Devices.Count(device => device.Door is not null)} things name a door; {changed} changed.");
            Assert.True(name == "safehouse" ? changed == 9 : changed == 0, $"{name}: {changed} things changed their door.");
        }
    }

    [Fact]
    public void ATripCharge_TakesTwoSecondsToArm_SoItDoesNotGoOffInYourHands()
    {
        Level level = Build();
        DeviceDef spot = Device(level, Safehouse.ChargeSpot(1, west: true));
        float y = Safehouse.FloorY(1);
        GameSim sim = At(level, new Vector3(spot.Position.X - 0.9f, y, spot.Position.Z), 0f);
        Put(sim, 0, new Vector3(spot.Position.X - 1.4f, y, spot.Position.Z - 0.9f), Safehouse.Landing(1, true));
        Face(sim, spot.Position);
        Run(sim, Devices.PlantSeconds + 0.3f, CommandButtons.Use);
        int index = IndexOf(level, spot.Id);
        Assert.True(sim.Devices.Status[index].Planted);
        Run(sim, Devices.TripArmSeconds - 0.6f);
        Assert.NotEqual(DeviceState.Broken, sim.Devices.Status[index].State);
        Run(sim, 1f);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[index].State);
    }

    [Fact]
    public void EachWaveWaitsWhereYouCannotSeeIt_AndTheGunRackIsNotInABed()
    {
        Level level = Build();
        string[] waiting = [Safehouse.StreetArch, Safehouse.YardPassage, Safehouse.CulvertTunnel, Safehouse.NextRoof];
        FigureDef[] hidden = [.. level.Def.Figures.Where(figure => figure.Guard is { Hidden: true, Wave: < SiegeDef.LateWave })];
        Assert.Equal(Safehouse.StreetMen + Safehouse.YardMen + Safehouse.CellarMen + Safehouse.RoofMen - Safehouse.StreetWatchers, hidden.Length);
        Assert.All(hidden, figure => Assert.Contains(figure.Room, waiting));

        // Nothing but the floor under the two guns, and nothing standing in anything else, anywhere in the house.
        PropDef[] solid = [.. level.Def.Props.Where(prop => !prop.Scenery && prop.Max.Y - prop.Min.Y > 0.05f)];
        foreach (ItemDef gun in level.Def.Items.Where(item => item.Kind == ItemKind.Weapon))
        {
            Assert.DoesNotContain(solid, prop => prop.Room == gun.Room && gun.Position.X > prop.Min.X && gun.Position.X < prop.Max.X && gun.Position.Z > prop.Min.Z && gun.Position.Z < prop.Max.Z);
        }

        for (int i = 0; i < solid.Length; i++)
        {
            for (int j = i + 1; j < solid.Length; j++)
            {
                PropDef a = solid[i], c = solid[j];
                bool overlap = a.Room == c.Room && a.YawDegrees == 0f && c.YawDegrees == 0f
                    && a.Min.X < c.Max.X - 0.02f && c.Min.X < a.Max.X - 0.02f && a.Min.Y < c.Max.Y - 0.02f && c.Min.Y < a.Max.Y - 0.02f && a.Min.Z < c.Max.Z - 0.02f && c.Min.Z < a.Max.Z - 0.02f;
                Assert.False(overlap, $"'{a.Id}' and '{c.Id}' stand in one another.");
            }
        }
    }

    [Fact]
    public void ABotWalksTheWholeHouse_UpToTheStove_BurnsThePapers_AndDownToTheCulvert()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Safehouse.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        foreach (GuardState guard in sim.Guards.All)
        {
            // This is about the house, not the fight: nobody comes. (The men inside are held still.)
            guard.Wave = guard.Wave >= SiegeDef.FirstWave ? 99 : guard.Wave;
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
