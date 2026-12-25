using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// FREIGHTER walked end to end by a scripted player sending plain commands: up from the anchor chain,
/// the bosun's card, down the companion, both holds, the hatch's gear, up among the deck cargo, the
/// gangway's winch, the master's key, the bridge, the telegraph, the boat's falls, and down her side.
/// The crew are not there: this is the place and the mission's working, not the fight, which nobody
/// has played.
/// </summary>
public sealed class FreighterPlayTests(ITestOutputHelper output)
{
    // Out of her bows, round the windlass and the winch, to where the bosun fell.
    internal static readonly (float X, float Z)[] ToTheBosun = [(3.6f, 4.8f), (7.4f, 4.2f), (9.6f, 4.6f), (13.2f, 4.6f), (16.2f, 6.8f), (17.6f, 7.3f)];

    // In at the companion's door, down its stair, and through the door at its foot into the first hold.
    internal static readonly (float X, float Z)[] DownTheCompanion = [(18.3f, 6.3f), (19.9f, 6.3f), (27.3f, 6.3f), (28.2f, 6.3f), (30.3f, 6.3f)];

    // Through the first hold: round the first tier by its starboard end, round the second by its port
    // end, and the bulkhead door into the second hold.
    internal static readonly (float X, float Z)[] ThroughTheFirstHold =
    [
        (31.6f, 7.2f), (34f, 10.4f), (35.5f, 11f), (37.3f, 10.6f), (37.3f, 4.6f), (41.5f, 4.6f), (42.8f, 6.2f), (45f, 7.2f), (46.4f, 9f), (46.7f, 11.5f), (48.9f, 11.5f), (51.4f, 11.2f),
    ];

    // Up the second hold's west side, along the cases on its port side, and through the tier's gap to the hatch's gear.
    internal static readonly (float X, float Z)[] ToTheGear = [(51.4f, 6f), (51.2f, 4.2f), (56f, 4.2f), (61.5f, 4.2f), (64.7f, 4f)];

    // From the gear to the stair's foot, up under the hood, and out by the hatch.
    internal static readonly (float X, float Z)[] UpTheHatch = [(64.9f, 9.2f), (65.3f, 10.3f), (66.9f, 10.3f), (75f, 10.3f), (77.4f, 10.3f)];

    // Forward along the deck beside the hood to the stair of crates in the port corner, up it, aft
    // along the row of containers, and across the top of the stack to the winch.
    internal static readonly (float X, float Z)[] OverTheCargo =
    [
        (77.5f, 8.3f), (74.8f, 8.3f), (72.5f, 5.9f), (68.4f, 5.6f), (66.6f, 4.4f), (66.6f, 1.6f), (67.6f, 1.6f), (71.8f, 1.6f), (74f, 1.2f), (78f, 1.2f), (79.6f, 2.2f), (82.4f, 2.2f), (86.6f, 1.8f),
        (88f, 2.6f), (90.6f, 2.8f), (91f, 5.4f), (93.7f, 5f),
    ];

    // Over the gangway onto the gallery.
    internal static readonly (float X, float Z)[] OverTheGangway = [(93.7f, 6.6f), (95f, 8f), (97.2f, 8f), (100.7f, 8f)];

    // In at the house's door, along the alleyway to the port casing, down it, forward along the port
    // catwalk, and onto the platform to where the master fell.
    internal static readonly (float X, float Z)[] ToTheMaster =
    [
        (101.6f, 8f), (104.6f, 8f), (117.6f, 8f), (117.6f, 6.4f), (117.6f, 3.3f), (118.9f, 3.3f), (124f, 3.3f), (125f, 3.3f), (125f, 5.9f), (124f, 6.1f), (119f, 6.1f), (112f, 6f), (106.6f, 5.6f),
        (105.3f, 6.2f), (105.3f, 8f),
    ];

    // Aft along the starboard catwalk, up the starboard casing, out into the alleyway, up the stair,
    // and along the bridge deck's passage to the lock.
    internal static readonly (float X, float Z)[] ToTheBridgeDoor =
    [
        (105.4f, 11.6f), (106.8f, 12.1f), (109.5f, 11.9f), (113.6f, 11.9f), (118f, 10.1f), (119f, 9.9f), (124f, 9.9f), (125f, 10f), (125f, 12.7f), (124f, 12.7f), (119f, 12.7f), (117.6f, 12.7f),
        (117.6f, 9.8f), (117.6f, 8f), (119.2f, 8f), (124.3f, 8f), (124.7f, 9.2f), (124.7f, 10.5f), (111.3f, 10.5f),
    ];

    // Out by the lee door, down the wing's stair, and along the boat deck to the falls.
    internal static readonly (float X, float Z)[] ToTheFalls = [(107f, 12.6f), (107f, 14.9f), (109.7f, 15f), (114.6f, 15.5f), (118.6f, 15.5f), (119.4f, 15.4f)];

    // Through the gate, down the ladder along her side, and into the boat.
    internal static readonly (float X, float Z)[] DownToTheBoat = [(125.3f, 15.5f), (125.3f, 16.6f), (124.2f, 16.6f), (114.4f, 16.6f), (114.3f, 18.2f)];

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheWholeMission_IsDone_FromTheAnchorChainToTheBoat_ByAScriptedPlayer(string clearance)
    {
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Find(clearance));
        FreighterRun run = new(sim);
        run.SendCrewAway(Freighter.Bosun, Freighter.Master);
        run.PutDown(Freighter.Bosun);
        run.PutDown(Freighter.Master);
        bool secret = clearance != "agent", covert = clearance == "covert";
        Assert.Equal(CardLevel.None, sim.Devices.Card);
        Assert.Equal(1f, sim.State.Speed);

        // The foredeck: the bosun's card, the companion's reader, and down.
        run.Walk(ToTheBosun);
        run.Wait(0.5f);
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        run.Walk((18.3f, 7.4f));
        run.UseAt(19f, 7.4f, 4f, () => sim.Devices.Status[FreighterRun.Device(level, Freighter.CompanionReader)].Opened, height: 1.3f);
        run.Walk(DownTheCompanion);
        Assert.Equal(Freighter.HoldOne, run.Room);
        Assert.Equal(Freighter.HoldY, sim.Player.Position.Y, 0.1f);

        // The holds. On Secret, the cases in the second on the way to the gear.
        run.Walk(ThroughTheFirstHold);
        Assert.Equal(Freighter.HoldTwo, run.Room);
        run.Walk(ToTheGear[..3]);
        if (secret)
        {
            run.UseAt(56f, 5.16f, 6f, () => sim.Devices.Quest.Contains(Freighter.CargoPhoto), height: 0.9f);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("cargo"));
        }

        // The hatch is shut until its gear is worked from the hold.
        int hatch = FreighterRun.Door(level, Freighter.HatchAt, Freighter.MainY + 1f);
        Assert.True(sim.State.DoorLocked[hatch]);
        run.Walk(ToTheGear[3..]);
        run.UseAt(Freighter.CargoX - 0.34f, 4f, Freighter.HatchSeconds + 2f, () => sim.Mission.StateOf("hatch") == ObjectiveState.Done);
        run.Wait(0.2f);
        Assert.False(sim.State.DoorLocked[hatch]);
        Assert.Contains(Freighter.HatchOpens, sim.Messages);
        run.Walk(UpTheHatch);
        Assert.Equal(Freighter.MainY, sim.Player.Position.Y, 0.1f);

        // The deck cargo: forward to the stair of crates, along the row, onto the stack, the winch,
        // and the gangway, which comes down on its fall before its gate lets go.
        run.Walk(OverTheCargo[..10]);
        Assert.Equal(Freighter.CargoRow, run.Room);
        Assert.Equal(Freighter.UpperY, sim.Player.Position.Y, 0.1f);
        run.Walk(OverTheCargo[10..]);
        Assert.Equal(Freighter.CargoTop, run.Room);
        int span = FreighterRun.Prop(level, Freighter.GangwaySpan[0]), gangwayGate = FreighterRun.Door(level, Freighter.GangwayGate, Freighter.UpperY + 1f);
        Assert.All(sim.State.PropShift, shift => Assert.Equal(System.Numerics.Vector3.Zero, shift));
        run.UseAt(94.56f, 5f, Freighter.WinchSeconds + 2f, () => sim.Mission.StateOf("gangway") == ObjectiveState.Done, height: 0.9f);
        run.Wait(Freighter.GangwaySeconds / 2f);
        Assert.True(sim.State.DoorLocked[gangwayGate], "The gangway's gate let go while the gangway was still coming down.");
        Assert.InRange(sim.State.PropShift![span].Y, -Freighter.GangwayHoist + 0.3f, -0.3f);
        run.Wait(Freighter.GangwaySeconds, () => !sim.State.DoorLocked[gangwayGate]);
        run.Wait(0.2f);
        Assert.False(sim.State.DoorLocked[gangwayGate]);
        Assert.Equal(-Freighter.GangwayHoist, sim.State.PropShift[span].Y, 0.001f);
        run.Walk(OverTheGangway);
        Assert.Equal(Freighter.Gallery, run.Room);

        if (covert)
        {
            // The mast first: its charge, the length of the gallery away while the fuse burns, and it is down.
            run.Walk((100.8f, 10f), (100.9f, 12.5f), (101.4f, 12.5f));
            int charge = FreighterRun.Device(level, Freighter.MastCharge);
            run.UseAt(101.4f, 13.22f, 5f, () => sim.Devices.Status[charge].Planted, height: 0.9f);
            run.Walk((100.8f, 12f), (100.8f, 3f));
            float before = sim.Vitals.Health;
            run.Wait(Freighter.MastFuseSeconds + 2f, () => sim.Mission.StateOf("mast") == ObjectiveState.Done);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("mast"));
            Assert.Equal(before, sim.Vitals.Health);
            run.Wait(0.2f);
            Assert.All(Freighter.MastStanding, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)]));
            Assert.All(Freighter.MastFallen, id => Assert.False(sim.State.PropGone[FreighterRun.Prop(level, id)]));
            run.Walk((100.8f, 8f));
        }

        // The house: down the port casing into the engine room, the master's key on the platform at the
        // engine's fore end, up the starboard casing, the stair, the bridge's door.
        run.Walk(ToTheMaster[..9]);
        Assert.Equal(Freighter.LandingPort, run.Room);
        Assert.Equal(Freighter.EngineY, sim.Player.Position.Y, 0.1f);
        run.Walk(ToTheMaster[9..]);
        Assert.Equal(Freighter.Platform, run.Room);
        run.Wait(0.5f);
        Assert.Contains(Freighter.BridgeKey, sim.Devices.Keys);
        run.Walk(ToTheBridgeDoor[..12]);
        Assert.Equal(Freighter.EngineOut, run.Room);
        Assert.Equal(Freighter.UpperY, sim.Player.Position.Y, 0.1f);
        run.Walk(ToTheBridgeDoor[12..]);
        Assert.Equal(Freighter.Passage, run.Room);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("bridge"));
        run.UseAt(110.33f, 9.5f, 4f, () => sim.Devices.Status[FreighterRun.Device(level, Freighter.BridgeLock)].Opened, height: 1.3f);
        run.Walk((111.3f, 10.3f), (109.2f, 10.3f));
        run.Wait(0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bridge"));

        // The bridge: ring her to stop, and the sea slows; the lee door lets go.
        int lee = FreighterRun.Door(level, Freighter.LeeDoor, Freighter.BridgeY + 1f);
        Assert.True(sim.State.DoorLocked[lee]);
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("boat"));
        run.Walk((106.2f, 10f), (105.5f, 9.5f));
        double travelled = sim.State.LandTravelled;
        Assert.True(travelled > 100.0, "The sea has not been going by.");
        run.UseAt(104.63f, 9.5f, Freighter.TelegraphSeconds + 2f, () => sim.Mission.StateOf("engines") == ObjectiveState.Done, height: 1f);
        run.Wait(0.2f);
        Assert.False(sim.State.DoorLocked[lee]);
        Assert.Contains(Freighter.LeeDoorOpens, sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("boat"));

        // The boat deck: the falls, and the boat goes from its davits to the water.
        run.Walk(ToTheFalls);
        Assert.Equal(Freighter.BoatDeck, run.Room);
        int gate = FreighterRun.Door(level, Freighter.BoatGate, Freighter.UpperY + 1f);
        Assert.True(sim.State.DoorLocked[gate]);
        Assert.All(Freighter.BoatDown, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        run.UseAt(119.4f, 14.53f, Freighter.FallsSeconds + 2f, () => sim.Mission.StateOf("boat") == ObjectiveState.Done);

        // It goes down its falls, and until it is on the water the gate is shut and nothing is there to stand in.
        int hung = FreighterRun.Prop(level, Freighter.BoatHung[0]);
        run.Wait(Freighter.BoatSeconds / 2f);
        Assert.True(sim.State.DoorLocked[gate], "The gate to the ladder let go while the boat was still in the air.");
        Assert.False(sim.State.PropGone[hung]);
        Assert.InRange(sim.State.PropShift![hung].Y, -Freighter.BoatHangs + 1f, -1f);
        Assert.Equal(1, sim.ChangesUnderWay);
        run.Wait(Freighter.BoatSeconds, () => !sim.State.DoorLocked[gate]);
        run.Wait(0.2f);
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.Contains(Freighter.BoatIsDown, sim.Messages);
        Assert.Equal(0, sim.ChangesUnderWay);
        Assert.All(Freighter.BoatHung, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        Assert.All(Freighter.BoatDown, id => Assert.False(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        Assert.Equal(0f, sim.State.Speed, 2);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        // And down her side to it.
        run.Walk(DownToTheBoat);
        run.Wait(0.5f);
        output.WriteLine($"{clearance}: done in {sim.Mission.Stats.Seconds:0} s at a run, the crew absent; health {sim.Vitals.Health:0}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(Freighter.Boat, run.Room);
        Assert.Equal(Freighter.BoatY, sim.Player.Position.Y, 0.15f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(100f, sim.Vitals.Health);
    }
}
