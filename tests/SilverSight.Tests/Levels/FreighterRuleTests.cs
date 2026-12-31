using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// FREIGHTER's own rules, one test each: the storm that covers a shot, the sea that goes by until the
/// telegraph is rung, the things that change when an objective is done, the mast that must come down
/// before the bridge, the pairs who come forward, and each stage's way on.
/// </summary>
public sealed class FreighterRuleTests(ITestOutputHelper output)
{
    private const float Step = FreighterTests.Step;

    /// <summary>Gavin: "The enemies after the gantry drops just materialize, have them come through the door maybe".</summary>
    [Fact]
    public void ThePairAfterTheGangway_ComeOutOfTheHouse_AndNotOutOfThinAir()
    {
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSimAt(level, Freighter.Bay, Difficulty.Agent, new Vector3(93.7f, Freighter.UpperY, 5f), 0f);
        FreighterRun run = new(sim);
        bool SeesAny()
        {
            sim.Vitals.Heal(100f);
            return sim.Guards.All.Where(one => one.Wave == Freighter.PartyGangway).Any(one =>
                level.HasLineOfSight(sim.State, sim.Player.Eye, sim.Figures.States[one.Figure].Position + Vector3.UnitY * 1.2f, sim.Player.Room));
        }

        run.UseAt(94.56f, 5f, Freighter.WinchSeconds + 1f, () => sim.Mission.StateOf("gangway") == ObjectiveState.Done, height: 0.9f);

        // Looking straight at the house the whole time, which is what the winch leaves the player doing.
        run.Face(new Vector3(103f, Freighter.UpperY + 1.4f, 8f));
        GuardState[] pair = [.. sim.Guards.All.Where(one => one.Wave == Freighter.PartyGangway)];
        Assert.Equal(2, pair.Length);
        bool seenBefore = false;
        run.Wait(Freighter.GangwaySeconds + 12f, () => { seenBefore |= pair[0].Mind == GuardMind.Reserve && SeesAny(); return pair[0].Mind != GuardMind.Reserve; });
        Assert.All(pair, one => Assert.NotEqual(GuardMind.Reserve, one.Mind));
        Assert.False(seenBefore || SeesAny(), "They were in plain view as they came.");
        Assert.All(pair, one => Assert.True(sim.Figures.States[one.Figure].Position.X > 103.3f));

        // And out they come.
        run.Wait(20f, () => { SeesAny(); return pair.Any(one => sim.Figures.States[one.Figure].Position.X < 102.8f); });
        Assert.Contains(pair, one => sim.Figures.States[one.Figure].Position.X < 102.8f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARifleShot_IsHeardOnTheForedeck_UnlessItIsFiredUnderTheThunder(bool underThunder)
    {
        // Everybody live, and you in her bows in the dark with five of them within thirty metres.
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        FreighterRun run = new(sim);
        Assert.Equal(Arsenal.KriegQuiet.Id, sim.Weapons.Current?.Definition.Id);

        // What is issued is silenced (R35). This is about a loud gun: a rifle off one of her crew.
        sim.TakeWeapon(Arsenal.KoltVarga74);
        run.Take(Arsenal.KoltVarga74.Id);

        // Up at the sky over her stem, so that nothing is hit: this is about the noise.
        run.Face(sim.ViewEye + new Vector3(-30f, 40f, 0f));
        if (underThunder)
        {
            run.Wait(60f, () => sim.Thunder);
            Assert.True(sim.Thunder, "No thunder in a minute.");
        }
        else
        {
            run.Wait(1f);
            Assert.False(sim.Thunder);
        }

        Assert.False(sim.Guards.All.Any(guard => guard.Alert), "Somebody was alert before a shot was fired.");
        run.Fire();
        run.Wait(0.5f);
        bool anyoneAlert = sim.Guards.All.Any(guard => guard.Alert);
        if (underThunder)
        {
            Assert.Equal(0, sim.ShotsHeard);
            Assert.False(anyoneAlert, "Somebody heard a shot fired under the thunder.");
        }
        else
        {
            Assert.Equal(1, sim.ShotsHeard);
            Assert.True(anyoneAlert, "Nobody heard a rifle fired in her bows.");
        }
    }

    [Fact]
    public void TheStorm_KeepsItsRhythm_AndTheThunderIsAlwaysThreeSecondsBehindTheFlash()
    {
        Level level = FreighterTests.Build();
        GameSim sim = FreighterTests.Quiet(level);
        StormDef storm = level.Def.Storm!;
        List<double> flashes = [], rolls = [];
        for (int step = 0; step < 90 * 60; step++)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            foreach (SimEvent happened in sim.Events)
            {
                (happened.Kind == SimEventKind.Lightning ? flashes : happened.Kind == SimEventKind.Thunder ? rolls : []).Add(sim.Seconds);
            }
        }

        Assert.True(flashes.Count >= 4 && rolls.Count >= 4, $"{flashes.Count} flashes and {rolls.Count} rolls in a minute and a half.");
        for (int i = 0; i < Math.Min(flashes.Count, rolls.Count); i++)
        {
            Assert.InRange(rolls[i] - flashes[i], storm.ThunderDelaySeconds - 0.03, storm.ThunderDelaySeconds + 0.03);
        }
    }

    [Fact]
    public void TheSeaGoesBy_UntilTheTelegraphIsRung_AndThenSlowsToAStop()
    {
        // TRAIN's rule, with the engine telegraph for a brake: the device's own words, and no door of its own.
        Level level = FreighterTests.Build();
        GameSim sim = FreighterTests.Quiet(level, at: new Vector3(105.5f, Freighter.BridgeY, 9.5f));
        FreighterRun run = new(sim);
        run.Wait(2f);
        Assert.Equal(1f, sim.State.Speed);
        Assert.Equal(Freighter.SeaSpeed * 2f, sim.State.LandTravelled, 0.2);

        run.Face(new Vector3(104.63f, Freighter.BridgeY + 1f, 9.5f));
        run.Wait(0.1f);
        Assert.Equal("RING STOP ENGINES", sim.Devices.Prompt.Text);
        run.UseAt(104.63f, 9.5f, Freighter.TelegraphSeconds + 1f, () => sim.Devices.BrakePulled, height: 1f);
        Assert.Contains("STOP ENGINES: SHE IS LOSING WAY", sim.Messages);
        Assert.DoesNotContain("BRAKE ON", sim.Messages);
        Assert.Equal(-1, sim.Devices.BrakeDoor);

        // She loses her way evenly, and then the sea lies still alongside.
        run.Wait(GameSim.BrakeSeconds / 2f);
        Assert.InRange(sim.State.Speed, 0.3f, 0.7f);
        run.Wait(GameSim.BrakeSeconds);
        Assert.Equal(0f, sim.State.Speed);
        double stopped = sim.State.LandTravelled;
        run.Wait(3f);
        Assert.Equal(stopped, sim.State.LandTravelled);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("engines"));
        Assert.DoesNotContain(sim.Messages, message => message.Contains("SIDE DOOR", StringComparison.Ordinal) || message.Contains("STILL TO DO", StringComparison.Ordinal));
    }

    [Fact]
    public void WhatAnObjectiveChanges_IsNotThereBefore_AndIsThereAfter()
    {
        // MissionDef.Changes: the boat hangs in its davits until the falls are worked, and is then on the water.
        Level level = FreighterTests.Build();
        GameSim sim = FreighterTests.Quiet(level, at: new Vector3(119.4f, Freighter.UpperY, 15.4f));
        FreighterRun run = new(sim);
        run.Wait(0.1f);
        Assert.Equal(0, sim.ChangesMade);
        Assert.All(Freighter.BoatHung, id => Assert.False(sim.State.PropGone[FreighterRun.Prop(level, id)], $"'{id}' is gone before the boat is lowered."));
        Assert.All(Freighter.BoatDown, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)], $"'{id}' is there before the boat is lowered."));
        Assert.All(Freighter.MastFallen, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)]));

        // The boat's place on the water is only water until then: nothing to stand on at the boards' height.
        int boards = FreighterRun.Prop(level, Freighter.BoatDown[0]);
        Assert.Equal(Freighter.BoatY, level.Props[boards].Def.Max.Y, 0.001f);

        // The falls wait for the engines: "lower her boat" is not given until she has stopped, but the
        // boat deck cannot be reached before then either. Stood there by the test, the falls work.
        run.UseAt(119.4f, 14.53f, Freighter.FallsSeconds + 1f, () => sim.Devices.Status[FreighterRun.Device(level, Freighter.Falls)].Opened);
        run.Wait(0.1f);
        Assert.Equal(0, sim.ChangesMade);
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("boat"));

        // Each prop a change names is one the level has, and one drawn by itself so that it can go.
        MissionDef mission = level.Def.Mission!;
        Assert.Equal(3, mission.Changes.Length);
        foreach (SceneChangeDef change in mission.Changes)
        {
            Assert.Contains(mission.Objectives, objective => objective.Id == change.After);
            foreach (string id in change.Hides.Concat(change.Shows).Concat(change.Moves))
            {
                PropDef prop = level.Def.Props.Single(prop => prop.Id == id);
                Assert.True(prop.Breaks > 0, $"'{id}' is part of its room's mesh and could not be taken away.");
            }

            // What travels is only looked at: a thing that stops bodies may not move through them.
            Assert.All(change.Moves, id => Assert.True(level.Def.Props.Single(prop => prop.Id == id).Scenery, $"'{id}' travels and is solid."));
            Assert.True(change.Moves.Length == 0 || change.TravelSeconds > 0f);
        }
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("covert", true)]
    public void OnCovert_TheMastMustComeDown_BeforeTheBridgeIsReached(string clearance, bool ruled)
    {
        // ObjectiveDef.Before: step onto the bridge with the mast standing and the objective has failed,
        // and the reason says why. On Agent nobody asked.
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSimAt(level, Freighter.Bay, Difficulty.Find(clearance), new Vector3(112f, Freighter.BridgeY, 10.4f), MathF.PI / 2f);
        sim.Guards.Frozen = true;
        FreighterRun run = new(sim);
        run.Wait(0.2f);
        Assert.Equal(ruled ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("mast"));
        Assert.Null(sim.Mission.FailedBecause);

        // Let through the bridge's door by the test, and in.
        int door = FreighterRun.Door(level, Freighter.BridgeDoor, Freighter.BridgeY + 1f);
        sim.State.DoorLocked[door] = false;
        run.Walk((111.2f, 10.3f), (108.8f, 10.3f));
        run.Wait(0.2f);
        Assert.Equal(Freighter.Wheelhouse, run.Room);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bridge"));
        if (ruled)
        {
            Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("mast"));
            Assert.False(sim.Mission.CanBeCompleted);
            Assert.EndsWith(Mission.TooLateReason, sim.Mission.FailedBecause);
            Assert.StartsWith("BRING DOWN THE WIRELESS MAST", sim.Mission.FailedBecause);
        }
        else
        {
            Assert.True(sim.Mission.CanBeCompleted);
            Assert.Null(sim.Mission.FailedBecause);
        }

        // The mast is not on the way to anywhere but the bridge: it stands on the gallery the gangway lands on.
        DeviceDef charge = level.Def.Devices.Single(device => device.Id == Freighter.MastCharge);
        Assert.Equal(Freighter.GalleryStarboard, charge.Room);
        Assert.True(charge.FuseSeconds >= 6f);
        output.WriteLine($"{clearance}: {sim.Mission.FailedBecause ?? "nothing failed"}");
    }

    [Fact]
    public void OnAgent_TheMastCanStillBeBroughtDown_AndAllOfItGoes()
    {
        // SceneChangeDef.WhenGone: nobody asked for it on Agent, and a charge on its foot still takes the
        // whole mast, not the foot from under it.
        Level level = FreighterTests.Build();
        GameSim sim = FreighterTests.Quiet(level, at: new Vector3(101.4f, Freighter.UpperY, 12.5f));
        FreighterRun run = new(sim);
        run.Wait(0.1f);
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("mast"));
        Assert.All(Freighter.MastStanding, id => Assert.False(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        run.UseAt(101.4f, 13.22f, 5f, () => sim.Devices.Status[FreighterRun.Device(level, Freighter.MastCharge)].Planted, height: 0.9f);
        run.Walk((100.8f, 12f), (100.8f, 3f));
        run.Wait(Freighter.MastFuseSeconds + 2f, () => sim.ChangesMade > 0);
        Assert.Equal(1, sim.ChangesMade);
        Assert.Contains(Freighter.MastDown, sim.Messages);
        Assert.True(sim.State.PropGone[FreighterRun.Prop(level, Freighter.MastFoot)]);
        Assert.All(Freighter.MastStanding, id => Assert.True(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        Assert.All(Freighter.MastFallen, id => Assert.False(sim.State.PropGone[FreighterRun.Prop(level, id)]));
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.True(sim.Mission.CanBeCompleted);
    }

    [Fact]
    public void TheFirstPair_ComesUpTheCompanion_WhenThePlayerIsWellOntoTheForedeck()
    {
        // Live. Nobody sets out while the player is in her bows; past the winch, two come up from the hold.
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        FreighterRun run = new(sim);
        run.Wait(2f);
        Assert.Equal(0, sim.PartiesOut);
        GuardState[] pair = [.. sim.Guards.All.Where(guard => guard.Wave == Freighter.PartyFore)];
        Assert.Equal(2, pair.Length);
        Assert.All(pair, man => Assert.True(sim.Figures.States[man.Figure].Absent));

        run.Try(9.6f, 4.6f, 6f);
        run.Try(13.6f, 4.6f, 6f);
        run.Wait(GameSim.PartyHoldSeconds + 1f, () => sim.PartiesOut > 0);
        Assert.Equal(1, sim.PartiesOut);
        Assert.Contains("TWO MORE, UP THE COMPANION", sim.Messages);
        Assert.All(pair, man => Assert.False(sim.Figures.States[man.Figure].Absent));
        Assert.All(pair, man => Assert.Equal(Freighter.HoldY, sim.Figures.States[man.Figure].Position.Y, 0.3f));
    }

    [Fact]
    public void OnceTheyKnow_TheForedeckComesForward_AndThePairGetsUpThroughTheCompanionsLockedDoor()
    {
        // Live, and loud: walk onto the foredeck and fire. The crew there fight, and the two sent up from
        // the hold come up the stair and out through the door the player has no card for yet.
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        FreighterRun run = new(sim);
        run.Try(9.6f, 4.6f, 6f);
        run.Try(13.6f, 4.6f, 6f);
        run.Face(sim.ViewEye + new Vector3(-30f, 40f, 0f));
        run.Fire();
        GuardState[] pair = [.. sim.Guards.All.Where(guard => guard.Wave == Freighter.PartyFore)];
        bool pairOnDeck = false, hurt = false;
        for (int step = 0; step < 60 * 60 && !(pairOnDeck && hurt) && !sim.PlayerDead; step++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            hurt |= sim.Vitals.Health < 100f || sim.Vitals.Armour < sim.Difficulty.StartArmour;
            pairOnDeck |= pair.Any(man => sim.Figures.States[man.Figure] is { Absent: false } body && body.Position.Y > Freighter.MainY - 0.2f && body.Position.X < 19f);
        }

        output.WriteLine($"After {sim.Seconds:0} s: health {sim.Vitals.Health:0}, parties out {sim.PartiesOut}, the pair at "
            + string.Join(" and ", pair.Select(man => sim.Figures.States[man.Figure].Position.ToString("0.0"))));
        Assert.True(sim.Guards.All.Count(guard => guard.HasSpotted) >= 2, "Fewer than two of the foredeck's crew found the player.");
        Assert.True(hurt, "A minute of standing in the open on her foredeck with the crew alerted, and not a scratch.");
        Assert.True(pairOnDeck, "The pair from the hold never came out onto the foredeck.");
    }

    [Fact]
    public void TheBoatDecksMen_AreHeldUntilSheHasStopped_AndTheLeeDoorOpensWithThem()
    {
        // UnlockDef.Wave: three wait on the boat deck, sensing nothing, until the telegraph is rung.
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSimAt(level, Freighter.Bay, Difficulty.Agent, new Vector3(105.5f, Freighter.BridgeY, 9.5f), MathF.PI / 2f);
        FreighterRun run = new(sim);
        run.SendCrewAway([.. sim.Guards.All.Where(guard => guard.Wave == Freighter.BoatDeckWave).Select(guard => guard.Id)]);
        GuardState[] held = [.. sim.Guards.All.Where(guard => guard.Wave == Freighter.BoatDeckWave)];
        Assert.Equal(3, held.Length);
        run.Wait(1f);
        Assert.All(held, man => Assert.Equal(GuardMind.Reserve, man.Mind));
        int lee = FreighterRun.Door(level, Freighter.LeeDoor, Freighter.BridgeY + 1f);
        Assert.True(sim.State.DoorLocked[lee]);

        run.UseAt(104.63f, 9.5f, Freighter.TelegraphSeconds + 1f, () => sim.Devices.BrakePulled, height: 1f);
        run.Wait(0.5f);
        Assert.False(sim.State.DoorLocked[lee]);
        Assert.All(held, man => Assert.NotEqual(GuardMind.Reserve, man.Mind));
        Assert.Contains(Freighter.LeeDoorOpens, sim.Messages);
    }

    [Fact]
    public void TheGangway_HangsHoistedOverItsPlace_AndComesDownOnItsFallWhenTheWinchIsWorked()
    {
        // SceneChangeDef.Moves and UnlockDef.AfterSeconds (R34): what a change moves travels first; what
        // it shows, what it says, and the gate that waits on it, come when the travel is over.
        Level level = FreighterTests.Build();
        GameSim sim = FreighterTests.Quiet(level, at: new Vector3(93.7f, Freighter.UpperY, 5f));
        FreighterRun run = new(sim);
        run.Wait(0.1f);
        int gate = FreighterRun.Door(level, Freighter.GangwayGate, Freighter.UpperY + 1f);
        int span = FreighterRun.Prop(level, Freighter.GangwaySpan[0]), fall = FreighterRun.Prop(level, Freighter.GangwayFall);
        Assert.True(sim.State.DoorLocked[gate]);
        Assert.All(sim.State.PropShift, shift => Assert.Equal(System.Numerics.Vector3.Zero, shift));
        Assert.True(sim.State.PropGone[fall]);

        // It hangs clear over the heads of anyone on the stack: its grating is a man's height above the gate's sill.
        Assert.True(level.Props[span].Def.Min.Y > Freighter.UpperY + 2.4f);
        Assert.All(Freighter.GangwaySpan, id => Assert.True(level.Def.Props.Single(prop => prop.Id == id).Scenery, $"'{id}' would stop a body."));

        // Stood at the gate, it does not open and nobody walks through it.
        Assert.False(run.Try(97.4f, 8f, 4f), "Walked through the gangway's gate before the winch was worked.");
        Assert.Equal(Freighter.CargoTop, run.Room);
        run.Walk((93.7f, 6.4f), (93.7f, 5f));
        run.UseAt(94.56f, 5f, Freighter.WinchSeconds + 1f, () => sim.Mission.StateOf("gangway") == ObjectiveState.Done, height: 0.9f);
        run.Wait(0.1f);
        Assert.Contains(Freighter.GangwayComing, sim.Messages);
        Assert.DoesNotContain(Freighter.GangwayDown, sim.Messages);
        Assert.Equal(1, sim.ChangesUnderWay);
        Assert.Equal(0, sim.ChangesMade);

        // On its way: every part of it the same distance down, the gate still shut.
        float last = 0f;
        for (int i = 0; i < 6; i++)
        {
            run.Wait(Freighter.GangwaySeconds / 8f);
            float down = sim.State.PropShift![span].Y;
            Assert.True(down < last, "The gangway is not coming down.");
            Assert.All(Freighter.GangwaySpan, id => Assert.Equal(down, sim.State.PropShift[FreighterRun.Prop(level, id)].Y));
            Assert.True(sim.State.DoorLocked[gate]);
            last = down;
        }

        Assert.False(run.Try(97.4f, 8f, 0.6f), "Walked out onto the gangway's place while it was still in the air.");
        run.Wait(Freighter.GangwaySeconds, () => sim.ChangesMade > 0);
        run.Wait(0.1f);
        Assert.Equal(-Freighter.GangwayHoist, sim.State.PropShift![span].Y, 0.001f);
        Assert.Equal(Freighter.UpperY, level.Props[span].Def.Max.Y + sim.State.PropShift[span].Y, 0.02f);
        Assert.False(sim.State.PropGone[fall]);
        Assert.Contains(Freighter.GangwayDown, sim.Messages);
        Assert.False(sim.State.DoorLocked[gate]);
        Assert.Equal(0, sim.ChangesUnderWay);
        Assert.True(run.Try(95f, 8f) && run.Try(97.4f, 8f) && run.Try(100.8f, 8f), $"Stopped on the gangway at {sim.Player.Position}.");
        Assert.Equal(Freighter.Gallery, run.Room);
    }

    [Fact]
    public void TheSea_LeansAndLifts_OneSideUpAsTheOtherGoesDown_AndNeverComesOverTheBoat()
    {
        // SeaSwayDef (R34): she cannot roll, so the sea does. Pure of the clock.
        Level level = FreighterTests.Build();
        SeaSwayDef sway = level.Def.Sky.SeaSway!;
        Assert.Equal(Freighter.Beam / 2f, sway.AxisZ);
        float most = 0f, sum = 0f;
        for (int i = 0; i < 900; i++)
        {
            double seconds = i * 0.1;
            float port = sway.LiftAt(-30f, seconds), starboard = sway.LiftAt(Freighter.Beam + 30f, seconds), heave = sway.HeaveAt(seconds);
            Assert.Equal(port - heave, -(starboard - heave), 0.0005f);
            Assert.Equal(sway.LiftAt(sway.AxisZ, seconds), heave, 0.0005f);
            most = MathF.Max(most, MathF.Abs(port));
            sum += sway.RollAt(seconds);
        }

        // It is seen: most of a metre, thirty metres off. And it comes back to level: no drift.
        Assert.InRange(most, 0.6f, 2f);
        Assert.InRange(sum / 900f, -0.002f, 0.002f);
        Assert.Equal(sway.RollAt(3.0), sway.RollAt(3.0 + sway.RollSeconds * 7), 0.0005f);

        // The boat on the water stands still, so the sea must never come over its boards; and its place
        // has its floor under the lowest the sea ever drops there, so that no patch of level water shows.
        Room boat = level.Rooms[level.RoomIndex(Freighter.Boat)];
        float reach = sway.MostLiftAt(boat.BoundsMax.Y);
        Assert.True(Freighter.SeaY + reach < Freighter.BoatY, $"The sea comes {reach:0.00} m up at the boat, over its boards.");
        Assert.True(boat.FloorMin < Freighter.SeaY - reach, "The boat's place shows above the sea when the sea drops.");

        // What goes by rides the same water: every crest reaches below the lowest the sea drops under it.
        foreach (PropDef crest in level.Def.Props.Where(prop => prop.Passing && prop.Id.StartsWith("sea.crest", StringComparison.Ordinal)))
        {
            (Vector2 low, Vector2 high) = PropShape.Bounds(crest);
            float far = MathF.Max(MathF.Abs(low.Y - sway.AxisZ), MathF.Abs(high.Y - sway.AxisZ));
            Assert.True(crest.Min.Y < Freighter.SeaY - 0.3f, $"'{crest.Id}' would be left standing on nothing.");
            Assert.True(far < 70f);
        }

        // A level with no sway is as it was.
        Assert.Null(Shipyard.Build().Sky.SeaSway);
    }

    [Fact]
    public void TheWellDeck_IsAwash_ItsFloorIsWaterAndRuns()
    {
        Level level = FreighterTests.Build();
        RoomDef well = level.Rooms[level.RoomIndex(Freighter.Well)].Def;
        Assert.Equal("deck_awash", well.Look.Floor);
        Assert.Equal(Freighter.Awash, well.FloorFlow);
        Assert.True(well.FloorFlow.Length() > 1f);

        // Nothing else aboard is: only the deck nobody can walk.
        Assert.Single(level.Rooms, room => room.Def.FloorFlow != Vector2.Zero);
        Assert.Equal(Freighter.CrestsASide * 4 + Freighter.WashASide * 2 + Freighter.SeasAtTheRail, level.Def.Props.Count(prop => prop.Passing));
    }

    [Fact]
    public void TheBridge_LooksOutOverTheWholeLengthOfHer()
    {
        // R34: the wheelhouse's panes were drawn as a solid sheet with nothing joined on beyond them.
        // What is drawn is what can be reached through openings, fenced or not: from the wheelhouse that
        // must be the gallery, the gap, the deck cargo, the well deck, the foredeck and her bows.
        Level level = FreighterTests.Build();
        HashSet<int> seen = [level.RoomIndex(Freighter.Wheelhouse)];
        Queue<int> next = new(seen);
        while (next.Count > 0)
        {
            int room = next.Dequeue();
            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.Other(room);

                // Through glass and over rails, but not through a door: doors are shut.
                if (other >= 0 && portal.Door < 0 && level.Rooms[other].Def.OpenSky && seen.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }

        foreach (string id in (string[])[Freighter.Gallery, Freighter.GalleryPort, Freighter.GalleryStarboard, Freighter.GapPort, Freighter.GapStarboard, Freighter.CargoTop, Freighter.CargoRow, Freighter.Well, Freighter.Bow])
        {
            Assert.True(seen.Contains(level.RoomIndex(id)), $"'{id}' is not seen from the wheelhouse.");
        }

        // Each forward window is glass that is seen through, and tall enough to see the deck from where the helmsman stands.
        RoomDef[] panes = [.. level.Def.Rooms.Where(room => room.Id.StartsWith("wheelhouse.win.", StringComparison.Ordinal))];
        Assert.Equal(4, panes.Length);
        Assert.All(panes, pane => Assert.Equal("glass_wall", pane.RailTexture));

        // And there is light out there to see her by between the flashes: a lamp over each hatch and on the stack.
        Assert.True(level.Def.Lamps.Count(lamp => lamp.Room == Freighter.Well) >= 3);
    }
}
