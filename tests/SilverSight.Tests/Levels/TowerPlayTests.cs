using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// TOWER played and its rules (R27): the whole mission by a scripted player at each clearance, with the
/// guards sent away (it proves the way down and every objective, not the fight); and, with everyone
/// there, the trip, the parties, and the rules of the hardest clearance.
/// </summary>
public sealed class TowerPlayTests(ITestOutputHelper output)
{
    private const float Step = TowerTests.Step;

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheRoofToTheStreet_ByAScriptedPlayer(string clearance)
    {
        Level level = TowerTests.Build();
        GameSim sim = Bays.NewSim(level, Tower.Bay, Difficulty.Find(clearance));
        TowerTests.SendGuardsAway(sim);
        TowerTests.Player player = new(sim);
        bool secret = clearance != "agent", covert = clearance == "covert";
        float Y(int floor) => Tower.FloorY(floor);

        // The roof: off the pad, west between the plant, round the stair head, and down the west stair.
        player.Walk((34f, 8f), (23f, 7f), (16f, 5f), (11f, 5f), (5f, 7.4f), (2.6f, 9f), (2.6f, 12.7f), (0.85f, 12.7f), (0.85f, 5f));
        Assert.Equal(Y(Tower.Penthouse), sim.Player.Position.Y, 0.15f);

        // The chairman's flat, west to east: the living room, the dining room, his study and what is under his picture.
        player.Walk((2f, 3f), (5f, 3.4f), (17f, 3.4f), (19f, 3.4f), (27.4f, 3.4f), (27.4f, 10.6f), (30f, 10.6f), (31.5f, 12.7f));
        TowerTests.Run(sim, 0.5f);
        Assert.Contains(Tower.Cheque, sim.Devices.Quest);
        player.Walk((33f, 9f), (33f, 3f), (41f, 3f), (43.6f, 3f));
        player.Down(west: false, Tower.Penthouse);
        Assert.Equal(Y(Tower.Executive), sim.Player.Position.Y, 0.15f);

        // The executive floor, east to west: the slip from one partner's desk, the ledger from the other's.
        player.Walk((43.6f, 3f), (41f, 3f), (38f, 5.45f));
        TowerTests.Run(sim, 0.5f);
        if (secret)
        {
            int spot = TowerTests.Device(level, Tower.LedgerSpot);
            player.Walk((32f, 5.2f));
            player.UseAt(32f, 6.5f, 4f, () => sim.Devices.Status[spot].Planted);
            TowerTests.Run(sim, Devices.CopierSeconds + 1f, () => sim.Devices.Status[spot].Ready);
            player.UseAt(32f, 6.5f, 4f, () => sim.Devices.Quest.Contains(Tower.Ledger));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ledger"));
        }

        player.Walk((29.6f, 3.4f), (27f, 3.4f), (15f, 3.4f), (15f, 10.6f), (13f, 10.6f), (12.4f, 9.4f), (7.9f, 9.2f), (7.9f, 4.2f), (5f, 3f), (2.6f, 3f));
        player.Down(west: true, Tower.Executive);
        Assert.Equal(Y(Tower.Records), sim.Player.Position.Y, 0.15f);

        // The records floor, west to east: the reading room, round the stacks to the guard room and its
        // terminal, which switches the strongroom's beams and camera off; then the strongroom and its safe.
        player.Walk((2f, 3f), (5f, 3.4f), (13f, 3.4f), (15.3f, 3.4f), (15.3f, 13.1f), (19.4f, 13.1f), (19.4f, 15.6f), (20.5f, 20.2f));
        player.Terminal(20.5f, 21.3f, entry: 1);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[TowerTests.Device(level, Tower.VaultCamera)].State);
        Assert.All(Enumerable.Range(0, level.Def.Lasers.Count), beam => Assert.True(sim.Devices.LaserIsOff(beam)));
        player.Walk((19.4f, 15.6f), (19.4f, 13.1f), (29.8f, 13.1f), (29.8f, 10.6f), (32.5f, 10.6f), (36.7f, 12.2f));
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(0, sim.PartiesOut);
        Assert.False(sim.LockedDown);
        int safe = TowerTests.Device(level, Tower.Safe);
        player.UseAt(36.7f, 13.5f, 6f, () => sim.Devices.Quest.Contains(Tower.MoneyTrail));
        Assert.True(sim.Devices.Status[safe].Opened);
        TowerTests.Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("money"));

        // Taking it trips the building: the alarm, the call, the first party, and the lifts.
        Assert.True(sim.Guards.AlarmOn);
        Assert.Contains(Tower.TripCall, sim.Messages);
        Assert.True(sim.PartiesOut >= 1);
        Assert.True(sim.LockedDown);
        if (covert)
        {
            // The rule about the alarm lifted as the safe gave it up, and the alarm that followed does not break it.
            Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("quiet"));
            Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("cleaners"));
        }

        player.Walk((40.4f, 11f), (40.4f, 3f), (43.6f, 3f));
        player.Down(west: false, Tower.Records);
        Assert.Equal(Y(Tower.Trading), sim.Player.Position.Y, 0.15f);

        // The trading floor, east to west, down the lane between the pillars and the desks.
        player.Walk((43.6f, 3f), (40f, 3.4f), (36.4f, 3.4f), (36.4f, 6.4f), (11.4f, 6.4f), (11.4f, 10.6f), (9f, 10.6f), (6f, 10.6f), (5f, 3f), (2.6f, 3f));
        player.Down(west: true, Tower.Trading);
        Assert.Equal(0f, sim.Player.Position.Y, 0.15f);

        // The lobby: out of the lift hall, across the great hall, and out by the street door.
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        player.Walk((2f, 3f), (5f, 3.4f), (10f, 7f), (14.6f, 7f), (19f, 7.6f), (24.6f, 7.6f), (24.6f, 2f), (24.6f, -2f));
        TowerTests.Run(sim, 0.5f);
        output.WriteLine($"{clearance}: {sim.Mission.Stats.Seconds:0} s at a run, the guards absent, outcome {sim.Mission.Outcome}, in {player.Room}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);

        // Five parties now: the last comes in from the street's east end as you cross the front hall.
        Assert.Equal(5, sim.PartiesOut);
        Assert.True(sim.Vitals.Health > 99f);
    }

    /// <summary>A live sim with the player stood at the strongroom's safe, the combination in hand.</summary>
    private static GameSim AtTheSafe(Level level, string clearance)
    {
        GameSim sim = Bays.NewSimAt(level, Tower.Bay, Difficulty.Find(clearance), new Vector3(36.7f, Tower.FloorY(Tower.Records), 12.2f), MathF.PI);
        sim.Devices.Give(ItemKind.Code, key: Tower.Combination);

        // They got here past the beams, and the camera over the safe has been dealt with.
        Assert.True(sim.Devices.OnBlast(TowerTests.Device(level, Tower.VaultCamera), sim.Events, sim.Messages));
        return sim;
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void TheStrongroom_HasThreeBeamsAndACamera_EitherIsTheAlarm_AndTheGuardRoomsTerminalSwitchesBothOff(string clearance)
    {
        // Gavin, 25 Dec 2026: "Maybe implement a device as we hadnt had any for a while"; he chose
        // "security on the strongroom".
        Level level = TowerTests.Build();
        string vault = Tower.Room(Tower.Records, "c");
        Assert.Equal(3, level.Def.Lasers.Count);
        Assert.All(level.Def.Lasers, beam => Assert.Equal(vault, beam.Room));
        DeviceDef camera = level.Def.Devices[TowerTests.Device(level, Tower.VaultCamera)], terminal = level.Def.Devices[TowerTests.Device(level, Tower.VaultTerminal)];
        Assert.Equal(vault, camera.Room);
        Assert.Equal(Tower.Room(Tower.Records, "b.guardroom"), terminal.Room);
        Assert.Equal([.. Tower.VaultBeams, Tower.VaultCamera], terminal.Links);
        // Said on the records floor itself, as a line on the screen, since the briefing stopped saying how (R35).
        Assert.Contains(level.Def.Mission!.Cues, cue => cue.Seen && cue.Line.Contains("the switch for the strongroom", StringComparison.Ordinal) && cue.Rooms.Contains(Tower.Room(Tower.Records, "a")));

        // Every beam lies between the door and the safe, and from the front of the room to the back: there is no way round.
        Assert.All(level.Def.Lasers, beam => Assert.True(beam.From.X > 32f && beam.From.X < 35f && beam.From.Z < 1.2f && beam.To.Z > 13.5f));

        // Walked straight in from the door with nothing switched off: the alarm, and the armed response comes up.
        float y = Tower.FloorY(Tower.Records);
        GameSim walked = Bays.NewSimAt(level, Tower.Bay, Difficulty.Find(clearance), new Vector3(32f, y, 10.6f), -MathF.PI / 2f);
        TowerTests.SendGuardsAway(walked);
        Assert.False(walked.Guards.AlarmOn);
        TowerTests.Player straight = new(walked);
        straight.Walk((36.5f, 10.6f));
        TowerTests.Run(walked, 4f, () => walked.Guards.AlarmOn);
        Assert.True(walked.Guards.AlarmOn, "Nothing in the strongroom rang the alarm.");
        Assert.True(walked.LockedDown);
        Assert.Equal(clearance == "covert" ? ObjectiveState.Failed : ObjectiveState.Waiting, walked.Mission.StateOf("quiet"));

        // The camera alone, the beams being behind you: stood at the safe, it has you in a few seconds.
        GameSim watched = Bays.NewSimAt(level, Tower.Bay, Difficulty.Find(clearance), new Vector3(36.7f, y, 12.2f), MathF.PI);
        TowerTests.SendGuardsAway(watched);
        TowerTests.Run(watched, 12f, () => watched.Guards.AlarmOn);
        Assert.True(watched.Guards.AlarmOn, "The camera over the safe never saw who was stood at it.");

        // Switched off at the guard room's terminal: the same walk rings nothing.
        GameSim quiet = Bays.NewSimAt(level, Tower.Bay, Difficulty.Find(clearance), new Vector3(20.5f, y, 20.2f), MathF.PI);
        TowerTests.SendGuardsAway(quiet);
        TowerTests.Player careful = new(quiet);
        careful.Terminal(20.5f, 21.3f, entry: 1);
        careful.Walk((19.4f, 15.6f), (19.4f, 13.1f), (29.8f, 13.1f), (29.8f, 10.6f), (32.5f, 10.6f), (36.5f, 10.6f), (36.7f, 12.2f));
        TowerTests.Run(quiet, 8f);
        Assert.False(quiet.Guards.AlarmOn);
    }

    [Fact]
    public void ThereAreMoreOfThem_OnEveryFloor_AndInTheLastShootout()
    {
        // Gavin, 25 Dec 2026, on Agent: "maybe a few more contractors needed, a few extra in the final
        // shootout would help a bit as well, was slightly too easy".
        Level level = TowerTests.Build();
        List<GuardDef> guards = [.. level.Def.Figures.Where(figure => figure.Guard is not null).Select(figure => figure.Guard!)];
        // Nineteen on duty before; seven more.
        Assert.Equal(26, guards.Count(guard => !guard.Hidden));
        Assert.Equal(6, guards.Count(guard => guard.Wave == Tower.PartyStreet));
        Assert.Equal(5, guards.Count(guard => guard.Wave == Tower.PartyDoor));
        Assert.Equal(4, guards.Count(guard => guard.Wave == Tower.PartyHall));

        // Nobody is posted in the strongroom: it is the beams' and the camera's.
        Assert.DoesNotContain(level.Def.Figures, figure => figure.Guard is not null && figure.Room == Tower.Room(Tower.Records, "c"));

        // The last party waits for the middle of the front hall, and a floor above it does not count.
        GameSim above = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(30f, Tower.FloorY(Tower.Records), 6.8f), 0f);
        TowerTests.SendGuardsAway(above);
        TowerTests.Run(above, 1f);
        Assert.Equal(0, above.PartiesOut);
        GameSim hall = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(24.6f, 0f, 7.6f), 0f);
        TowerTests.Run(hall, 0.3f);
        Assert.Contains("A SECOND VAN: MORE OF THEM, FROM THE EAST", hall.Messages);
    }

    private static void OpenTheSafe(GameSim sim)
    {
        for (int i = 0; i < 6 * 60 && !sim.Devices.Quest.Contains(Tower.MoneyTrail); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.Contains(Tower.MoneyTrail, sim.Devices.Quest);
    }

    [Fact]
    public void OpeningTheSafe_TripsTheBuilding_AndThePartiesComeUpTheStairsForThePlayer()
    {
        Level level = TowerTests.Build();
        int[] first = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Tower.PartyTrading)];
        int[] second = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Tower.PartyLobby)];
        Assert.Equal(4, first.Length);
        Assert.Equal(4, second.Length);

        // Everyone live, but the men on this floor, so that the fight below is what is watched.
        GameSim sim = AtTheSafe(level, "agent");
        foreach (GuardState guard in sim.Guards.All)
        {
            if (guard.Id.StartsWith("rec.", StringComparison.Ordinal))
            {
                sim.Figures.States[guard.Figure].Health = 0f;
                sim.Figures.States[guard.Figure].Absent = true;
            }
        }

        TowerTests.Run(sim, 1f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.All(first, figure => Assert.True(sim.Figures.States[figure].Absent));
        OpenTheSafe(sim);
        TowerTests.Run(sim, 0.2f);
        Assert.True(sim.Guards.AlarmOn);
        Assert.Contains(Tower.TripCall, sim.Messages);
        Assert.Equal(1, sim.PartiesOut);
        Assert.All(first, figure => Assert.False(sim.Figures.States[figure].Absent));
        Assert.All(second, figure => Assert.True(sim.Figures.States[figure].Absent));
        Assert.All(first, figure => Assert.Equal(Tower.FloorY(Tower.Trading), sim.Figures.States[figure].Position.Y, 0.2f));

        // They come up: within half a minute one of them is on the records floor, and the lobby's have set out.
        TowerTests.Run(sim, Tower.LobbyPartySeconds + 6f, () => sim.PlayerDead);
        Assert.True(sim.PartiesOut >= 2 || sim.PlayerDead);
        float highest = first.Max(figure => sim.Figures.States[figure].Position.Y);
        Assert.True(highest > Tower.FloorY(Tower.Trading) + 1.5f, $"Nobody of the first party has climbed: the highest is at {highest:0.0} m.");
    }

    [Fact]
    public void OnCovert_AnAlarmBeforeTheSafeBreaksTheRule_TheOneItRingsItselfDoesNot_AndACleanerHurtBreaksTheOther()
    {
        Level level = TowerTests.Build();

        // The alarm rung first: the rule is broken.
        GameSim early = AtTheSafe(level, "covert");
        early.Guards.RaiseAlarmAt(early.Player.Position, early.Player.Room, early.Events);
        TowerTests.Run(early, 0.2f);
        Assert.Equal(ObjectiveState.Failed, early.Mission.StateOf("quiet"));

        // The safe first: the rule lifts, and the building's own alarm is not held against you.
        GameSim clean = AtTheSafe(level, "covert");
        TowerTests.SendGuardsAway(clean);
        OpenTheSafe(clean);
        TowerTests.Run(clean, 0.5f);
        Assert.True(clean.Guards.AlarmOn);
        Assert.NotEqual(ObjectiveState.Failed, clean.Mission.StateOf("quiet"));

        // A cleaner hurt by the player.
        GameSim rough = AtTheSafe(level, "covert");
        int cleaner = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Tower.Cleaners[2]);
        Assert.Equal(FigureRole.Civilian, level.Figures[cleaner].Def.Role);
        rough.Figures.Hurt(cleaner, 30f, rough.Seconds, rough.Events);
        TowerTests.Run(rough, 0.2f);
        Assert.Equal(ObjectiveState.Failed, rough.Mission.StateOf("cleaners"));

        // Neither rule is on the lower clearances.
        Assert.Equal(ObjectiveState.Waiting, new Mission(level, Difficulty.SecretAgent).StateOf("quiet"));
        Assert.Equal(ObjectiveState.Waiting, new Mission(level, Difficulty.SecretAgent).StateOf("cleaners"));
    }

    [Fact]
    public void AnAlarmAtTheTop_BringsTheArmedResponseUp_SoGoingLoudEarlyCosts()
    {
        Level level = TowerTests.Build();
        int[] first = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == 1)];
        int[] second = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == 2)];
        Assert.Equal(Tower.AlarmMen, first.Length);
        Assert.Equal(Tower.AlarmMen, second.Length);

        // In the chairman's living room, with nothing rung: they are nowhere.
        GameSim sim = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(7f, Tower.FloorY(Tower.Penthouse), 9f), 0f);
        TowerTests.Run(sim, 1f);
        Assert.All(first.Concat(second), figure => Assert.True(sim.Figures.States[figure].Absent));

        // Rung: within a minute both waves are out, and none of the safe's parties has been spent on it.
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        TowerTests.Run(sim, 60f, () => first.Concat(second).All(figure => !sim.Figures.States[figure].Absent) || sim.PlayerDead);
        Assert.True(sim.PlayerDead || first.Concat(second).All(figure => !sim.Figures.States[figure].Absent), "The alarm's two waves did not both come out in a minute.");
        Assert.Equal(0, sim.PartiesOut);
        Assert.True(sim.LockedDown);
    }

    [Fact]
    public void ThePartiesBelow_WaitForThePlayerToReachTheirFloor_AndAFloorAboveDoesNotCount()
    {
        Level level = TowerTests.Build();

        // Stood in the middle of the executive floor, straight above the trading floor's box: nobody stirs.
        GameSim above = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(19.5f, Tower.FloorY(Tower.Executive), 3.4f), 0f);
        TowerTests.SendGuardsAway(above);
        TowerTests.Run(above, 1f);
        Assert.Equal(0, above.PartiesOut);

        GameSim onIt = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(19.5f, Tower.FloorY(Tower.Trading), 3.4f), 0f);
        TowerTests.Run(onIt, 0.2f);
        Assert.Equal(1, onIt.PartiesOut);
        Assert.Contains("VANS IN THE STREET: THEY ARE COMING IN", onIt.Messages);
    }

    [Fact]
    public void TheGuardRoom_KeepsARifleAndAShotgun_AndTheGlassOnTheTradingFloorBreaks()
    {
        Level level = TowerTests.Build();
        Assert.Contains(level.Def.Items, item => item.Weapon == "kolt_varga_74" && item.Room == Tower.Room(Tower.Records, "b.guardroom"));
        Assert.Contains(level.Def.Items, item => item.Weapon == "harrow12" && item.Room == Tower.Room(Tower.Records, "b.guardroom"));
        Assert.Equal(3, level.Def.Props.Count(prop => prop.Glass && prop.Room.StartsWith($"f{Tower.Trading}.", StringComparison.Ordinal)));
    }
}
