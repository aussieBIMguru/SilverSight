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

        // The roof: west along it, round the stair head, and down the west stair.
        player.Walk((15f, 7f), (5f, 7.4f), (2.6f, 9f), (2.6f, 12.7f), (0.85f, 12.7f), (0.85f, 5f));
        Assert.Equal(Y(Tower.Penthouse), sim.Player.Position.Y, 0.15f);

        // The penthouse, west to east: the lounge, round the boardroom table, the chairman's office.
        player.Walk((2f, 3f), (5f, 3f), (12f, 2.6f), (14f, 2.4f), (20.2f, 2.2f), (20.2f, 7.4f), (22.2f, 7.4f), (23.1f, 8.7f));
        TowerTests.Run(sim, 0.5f);
        Assert.Contains(Tower.Cheque, sim.Devices.Quest);
        player.Walk((28.6f, 7.4f), (28.6f, 3f), (31.3f, 3f));
        player.Down(west: false);
        Assert.Equal(Y(Tower.Executive), sim.Player.Position.Y, 0.15f);

        // The executive floor, east to west: the slip from one partner's desk, the ledger from the other's.
        player.Walk((31.5f, 3f), (29f, 3f), (27.6f, 4.3f));
        TowerTests.Run(sim, 0.5f);
        if (secret)
        {
            int spot = TowerTests.Device(level, Tower.LedgerSpot);
            player.Walk((24.2f, 4.2f));
            player.UseAt(24.2f, 5.5f, 4f, () => sim.Devices.Status[spot].Planted);
            TowerTests.Run(sim, Devices.CopierSeconds + 1f, () => sim.Devices.Status[spot].Ready);
            player.UseAt(24.2f, 5.5f, 4f, () => sim.Devices.Quest.Contains(Tower.Ledger));
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("ledger"));
        }

        player.Walk((22.4f, 2.6f), (20f, 2.6f), (13.8f, 2.6f), (13.8f, 7.4f), (11.8f, 7.4f), (5f, 7.4f), (5f, 3f), (2.6f, 3f));
        player.Down(west: true);
        Assert.Equal(Y(Tower.Records), sim.Player.Position.Y, 0.15f);

        // The records floor, west to east: the reading room, the stacks, the strongroom and its safe.
        player.Walk((2f, 3f), (5f, 3f), (12f, 2.6f), (14f, 2.6f), (20f, 2.6f), (20f, 7.4f), (22.2f, 7.4f), (25.6f, 8.3f));
        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(0, sim.PartiesOut);
        int safe = TowerTests.Device(level, Tower.Safe);
        player.UseAt(25.6f, 9.6f, 6f, () => sim.Devices.Quest.Contains(Tower.MoneyTrail));
        Assert.True(sim.Devices.Status[safe].Opened);
        TowerTests.Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("money"));

        // Taking it trips the building.
        Assert.True(sim.Guards.AlarmOn);
        Assert.Contains(Tower.TripCall, sim.Messages);
        Assert.True(sim.PartiesOut >= 1);
        if (covert)
        {
            // The rule about the alarm lifted as the safe gave it up, and the alarm that followed does not break it.
            Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("quiet"));
            Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("cleaners"));
        }

        player.Walk((28.6f, 7.4f), (28.6f, 3f), (31.3f, 3f));
        player.Down(west: false);
        Assert.Equal(Y(Tower.Trading), sim.Player.Position.Y, 0.15f);

        // The trading floor, east to west, between the desks.
        player.Walk((31.5f, 3f), (29f, 3f), (22.4f, 2.6f), (20f, 2.6f), (13.8f, 2.6f), (13.8f, 7.4f), (11.8f, 7.4f), (4.6f, 7.4f), (4.6f, 3f), (2.6f, 3f));
        player.Down(west: true);
        Assert.Equal(0f, sim.Player.Position.Y, 0.15f);

        // The lobby, west to east, and out by the street door.
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        player.Walk((2f, 3f), (5f, 3f), (12f, 2.6f), (14f, 2.6f), (20f, 2.6f), (20f, 7.4f), (22.2f, 7.4f), (25.6f, 6f), (25.6f, 1f), (25.6f, -2f));
        TowerTests.Run(sim, 0.5f);
        output.WriteLine($"{clearance}: {sim.Mission.Stats.Seconds:0} s at a run, the guards absent, outcome {sim.Mission.Outcome}, in {player.Room}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(4, sim.PartiesOut);
        Assert.True(sim.Vitals.Health > 99f);
    }

    /// <summary>A live sim with the player stood at the strongroom's safe, the combination in hand.</summary>
    private static GameSim AtTheSafe(Level level, string clearance)
    {
        GameSim sim = Bays.NewSimAt(level, Tower.Bay, Difficulty.Find(clearance), new Vector3(25.6f, Tower.FloorY(Tower.Records), 8.3f), MathF.PI);
        sim.Devices.Give(ItemKind.Code, key: Tower.Combination);
        return sim;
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
    public void ThePartiesBelow_WaitForThePlayerToReachTheirFloor_AndAFloorAboveDoesNotCount()
    {
        Level level = TowerTests.Build();

        // Stood in the middle of the executive floor, straight above the trading floor's box: nobody stirs.
        GameSim above = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(17f, Tower.FloorY(Tower.Executive), 2f), 0f);
        TowerTests.SendGuardsAway(above);
        TowerTests.Run(above, 1f);
        Assert.Equal(0, above.PartiesOut);

        GameSim onIt = Bays.NewSimAt(level, Tower.Bay, Difficulty.Agent, new Vector3(17f, Tower.FloorY(Tower.Trading), 2f), 0f);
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
