using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// PRISON's rules (R25), each as Gavin settled it: you start with nothing and take a gun from whoever
/// brings the meal; seen unarmed, they open fire; your gear and your file are on the middle floor;
/// parties come for you; the shutter takes a minute and the bay is held while it rises; the other
/// prisoner waits until it is started.
/// </summary>
public sealed class PrisonRuleTests(ITestOutputHelper output)
{
    private const float Step = PrisonTests.Step;

    [Fact]
    public void YouStartWithNothing_ABlowFromBehindPutsTheMealGuardDown_AndTheirGunAndCardAreYours()
    {
        Level level = PrisonTests.Build();
        Assert.True(level.Def.Mission!.StartsUnarmed);
        Assert.Empty(Bays.LoadoutOf(level, Difficulty.Agent));
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Agent);
        PrisonRun.SendAway(sim, Prison.MealGuard);
        Assert.Empty(sim.Weapons.Slots);
        Assert.Null(sim.Weapons.Current);
        Assert.Equal(CardLevel.None, sim.Devices.Card);
        Assert.Equal(Prison.Cell, level.Rooms[sim.Player.Room].Def.Id);

        // The trigger with nothing in the hand is a blow with the hand.
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.Equal(WeaponPhase.Striking, sim.Weapons.Phase);
        Assert.True(sim.Weapons.BareHanded);
        PrisonTests.Run(sim, 0.8f);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);

        PrisonRun run = new(sim);
        run.TakeTheMealGuard();
        Assert.Single(sim.Weapons.Slots);
        Assert.Equal(WeaponKind.Gun, sim.Weapons.Current!.Definition.Kind);
        PrisonTests.Run(sim, 1f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
        Assert.Equal(CardLevel.Blue, sim.Devices.Card);
        output.WriteLine($"Taken: {sim.Weapons.Current.Definition.Name}, {sim.Weapons.Current.Magazine} in it, at {sim.Seconds:0.0} s.");

        // And behind the third brick from the drain, what Marsh's scrap was about.
        run.Walk((1.2f, 3.8f), (0.9f, 3.7f));
        Assert.True(sim.Weapons.SlotOf("knife") >= 0, "Nothing behind the brick.");
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("covert")]
    public void TheMealGuard_OpensTheCellDoor_ComesIn_AndTurnsTheirBack_WithoutSeeingWhoIsInTheCorner(string clearance)
    {
        // R29: they used to be stood in the cell already, the door open behind them.
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Find(clearance));
        PrisonRun.SendAway(sim, Prison.MealGuard);
        int guard = PrisonTests.Figure(level, Prison.MealGuard);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(2.35f, 5.85f), Prison.CellsY + 1f);
        Assert.True(sim.State.DoorOpen[door] < 0.05f, "Your cell door stands open at the start.");
        Assert.Equal(Prison.Block, level.Rooms[sim.Figures.States[guard].Room].Def.Id);

        float widest = 0f;
        bool fired = false;
        Vector3 shelf = new(Prison.MealShelf.X, Prison.CellsY, Prison.MealShelf.Y);
        for (int i = 0; i < 12 * 60 && Vector3.Distance(sim.Figures.States[guard].Position, shelf) > 0.5f; i++)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            widest = MathF.Max(widest, sim.State.DoorOpen[door]);
            fired |= sim.Events.Any(happened => happened.Kind == SimEventKind.GuardFired);
        }

        PrisonTests.Run(sim, 1.5f);
        FigureState body = sim.Figures.States[guard];
        Assert.True(widest > 0.9f, $"The door never opened: {widest:0.00}.");
        Assert.True(Vector3.Distance(body.Position, shelf) < 0.6f, $"They did not come in to the shelf: at {body.Position}.");
        Assert.Equal(Prison.Cell, level.Rooms[body.Room].Def.Id);
        Assert.False(fired, "They fired on a prisoner stood in the corner of their own cell.");
        Assert.False(sim.Mission.Stats.Seen, "They saw you before you had moved.");
        Assert.Equal(100f, sim.Vitals.Health);

        // Their back is to the room: you are behind them.
        Vector2 facing = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        Vector2 toYou = Vector2.Normalize(new Vector2(sim.Player.Position.X - body.Position.X, sim.Player.Position.Z - body.Position.Z));
        Assert.True(Vector2.Dot(facing, toYou) < 0f, "They are facing you.");
    }

    [Fact]
    public void EachFloorIsItsOwnPlace_TheBayHasWallsToHoldFrom_AndOutsideIsAYardAGateAndARoadInFallingSnow()
    {
        // R29's general pass: "three floors of the same corridor", and an end that was a blank wall.
        LevelDef def = Prison.Build();
        RoomDef Room(string id) => def.Rooms.First(room => room.Id == id);
        string[] walls = [Room(Prison.Block).Look.Wall, Room(Prison.Corridor).Look.Wall, Room(Prison.TopCorridor).Look.Wall, Room(Prison.LoadingBay).Look.Wall, Room(Prison.Yard).Look.Wall, Room(Prison.Road).Look.Wall];
        Assert.Equal(walls.Length, walls.Distinct().Count());
        string[] floors = [Room(Prison.Block).Look.Floor, Room(Prison.Corridor).Look.Floor, Room(Prison.TopCorridor).Look.Floor, Room(Prison.LoadingBay).Look.Floor];
        Assert.Equal(floors.Length, floors.Distinct().Count());
        Assert.DoesNotContain("concrete_wall", walls);

        // The light of each floor is its own colour: green below, cold in the middle, warm on top.
        Vector3 cells = Room(Prison.Block).Ambient, middle = Room(Prison.Corridor).Ambient, top = Room(Prison.TopCorridor).Ambient;
        Assert.True(cells.Y > cells.X && cells.Y > cells.Z, "The cells are not green.");
        Assert.True(middle.Z > middle.X, "The middle floor is not cold.");
        Assert.True(top.X > top.Z * 1.3f, "The top floor is not warm.");

        // Cover for the hold, near the shutter and facing the way they come.
        Assert.True(def.Props.Count(prop => prop.Room == Prison.LoadingBay && prop.Texture == "concrete_wall" && prop.Min.X > 50f) >= 3, "Nothing to hold the bay from.");
        Assert.True(def.Props.Count(prop => prop.Room == Prison.LoadingBay) >= 12);

        // Outside: both rooms under the sky, the road beyond a gate that stands open, and it is snowing.
        Assert.True(Room(Prison.Yard).OpenSky && Room(Prison.Road).OpenSky);
        Assert.True(Room(Prison.Road).Outline.Max(point => point.X) - Prison.GateAt.X > 20f, "The road goes nowhere.");
        Assert.Equal("treeline", Room(Prison.Road).Look.Wall);
        Assert.True(def.Blizzard is { Snow: true });
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.Agent);
        sim.Guards.Frozen = true;
        PrisonTests.Run(sim, 40f);
        Assert.Equal(0f, sim.WhiteoutStrength);
        Assert.False(def.Blizzard!.WhiteAt(3600.0), "A whiteout, an hour in.");
    }

    [Fact]
    public void TheOtherPrisoner_SpeaksWhenYouComeIn_AndSaysWhereYourThingsAre()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(12.35f, Prison.CellsY, 7.5f), 0f);
        PrisonRun.SendAway(sim);
        PrisonRun run = new(sim);
        Assert.False(sim.HandedOver(1));
        run.Walk((12.35f, 4.6f), (12.5f, 3.9f));
        run.Wait(0.5f);
        Assert.True(sim.HandedOver(1), "The other prisoner said nothing.");
        Assert.Contains(SilverSight.Game.Audio.Voices.AllLines(), line => line.Text == Prison.PrisonerLine);
        Assert.Contains(SilverSight.Game.Audio.Voices.AllLines(), line => line.Text == Prison.PrisonerThen);
        Assert.Contains("property store", Prison.PrisonerLine);
    }

    [Fact]
    public void SeenUnarmed_TheyOpenFire_AndNobodyWalksYouBack()
    {
        // Out in the block with nothing, in the way of the man who walks it.
        Level level = PrisonTests.Build();
        Assert.Null(level.Def.Mission!.Escort);
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(22f, Prison.CellsY, 7.5f), -MathF.PI / 2f);
        PrisonRun.SendAway(sim, "c.walk");
        Assert.Empty(sim.Weapons.Slots);
        bool fired = false;
        for (int i = 0; i < 12 * 60 && !fired; i++)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            fired = sim.Events.Any(happened => happened.Kind == SimEventKind.GuardFired);
        }

        Assert.True(fired, "A contractor looked at an escaped prisoner for twelve seconds and did nothing.");
        Assert.Equal(Prison.Block, level.Rooms[sim.Player.Room].Def.Id);
    }

    [Fact]
    public void YourGearIsInThePropertyStore_TakingItIsSaidOnTheLoudspeaker_AndBringsAPartyDown()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(21f, Prison.MiddleY, 7.8f), 0f);
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Prison.PartyGear)];
        PrisonRun.SendAway(sim, [.. party.Select(i => level.Figures[i].Def.Id)]);
        Assert.Equal(3, party.Length);
        Assert.All(party, figure => Assert.True(sim.Figures.States[figure].Absent));
        PrisonRun run = new(sim);
        run.Walk((20.6f, 5.75f), (19.6f, 5.75f), (21.6f, 5.75f), (22.5f, 5.75f));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("gear"));
        Assert.True(sim.Weapons.SlotOf("wren9") >= 0 && sim.Weapons.SlotOf("halden_s") >= 0 && sim.Weapons.SlotOf("grenade") >= 0);
        Assert.True(sim.Vitals.Armour > 0f, "The vest was not put on.");

        // No radio here: the Chief is heard in the building, in her own voice.
        Assert.True(level.Def.Mission!.Loudspeaker);
        Assert.Contains(Mission.SpeakerPrefix + Prison.ChiefLine.ToUpperInvariant(), sim.Messages);
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
        Assert.Equal(SilverSight.Game.Audio.Voices.ChiefVoice, SilverSight.Game.Audio.Voices.RadioOf(level.Def.Mission));
        Assert.Contains(SilverSight.Game.Audio.Voices.AllLines(), line => line.Voice == SilverSight.Game.Audio.Voices.ChiefVoice && line.Text == Prison.ChiefLine);

        // Three seconds on, the men from the floor above.
        Assert.Equal(0, sim.PartiesOut);
        run.Wait(3.5f);
        Assert.Equal(1, sim.PartiesOut);
        Assert.All(party, figure => Assert.False(sim.Figures.States[figure].Absent));
        Assert.Contains("MORE OF THEM, FROM THE FLOOR ABOVE", sim.Messages);
    }

    [Fact]
    public void AParty_SetsOutForItsOwnFloorOnly_NotForSomeoneStoodOverOrUnderItsGround()
    {
        // The stair party's ground is the east end of the cell block. The intake room lies over it.
        Level level = PrisonTests.Build();
        GameSim above = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(28f, Prison.MiddleY, 7f), 0f);
        PrisonRun.SendAway(above);
        PrisonTests.Run(above, 0.5f);
        Assert.Equal(0, above.PartiesOut);

        GameSim below = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(26f, Prison.CellsY, 7.5f), 0f);
        int[] party = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave == Prison.PartyStair)];
        PrisonRun.SendAway(below, [.. party.Select(i => level.Figures[i].Def.Id)]);
        PrisonTests.Run(below, 0.5f);

        // Nobody has noticed anyone: nobody comes (Gavin, 25 Dec 2026: "sneak to gear, then loud").
        Assert.Equal(0, below.PartiesOut);
        below.Guards.RaiseAlarmAt(below.Player.Position, below.Player.Room, below.Events);
        PrisonTests.Run(below, 0.5f);
        Assert.Equal(1, below.PartiesOut);
        Assert.Contains("THEY ARE COMING DOWN THE STAIR", below.Messages);

        // They come through the gate, which is no bar to them, and down to where you are.
        float before = party.Min(figure => Vector3.Distance(below.Figures.States[figure].Position, below.Player.Position));
        PrisonTests.Run(below, 10f, () => below.PlayerDead);
        float after = party.Min(figure => Vector3.Distance(below.Figures.States[figure].Position, below.Player.Position));
        Assert.True(after < before - 5f, $"The stair party has not come on: {before:0} m, then {after:0} m.");
    }

    [Fact]
    public void TheShutter_TakesAMinute_IsNotStoppedByHand_BringsThreeWaves_AndHaskIsOutside()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(56.6f, Prison.TopY, 1.6f), -MathF.PI / 2f);
        PrisonRun.SendAway(sim);
        PrisonRun run = new(sim);
        int reader = PrisonTests.Device(level, Prison.ShutterReader);

        // Without the red card it does not answer.
        run.Face(57.97f, 2.2f);
        PrisonTests.Run(sim, 2f, buttons: CommandButtons.Use);
        Assert.False(sim.Devices.Status[reader].Opened);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Devices.Give(ItemKind.Card, CardLevel.Red);
        run.UseAt(57.97f, 2.2f, 4f, () => sim.Devices.Status[reader].Opened);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("shutter"));
        double started = sim.Seconds;
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, Prison.ShutterAt, Prison.TopY + 1f);
        Assert.Equal(DoorPhase.Opening, sim.Doors.Phase(door));

        // A hand on it does not send it back down.
        run.Walk((56.8f, -1f));
        run.Face(58.2f, -1f);
        run.Press(CommandButtons.Use);
        run.Press(CommandButtons.Use);
        Assert.Equal(DoorPhase.Opening, sim.Doors.Phase(door));
        Assert.Contains("IT IS RISING", sim.Messages);

        // Three waves' worth of parties while it rises (their men are away here; the clock is what is tried).
        run.Wait(60f, () => sim.Seconds - started >= 30.0);
        Assert.Equal(2, sim.PartiesOut);
        Assert.True(sim.State.DoorOpen[door] < DoorRules.BlocksBodiesBelow, "There is room under the shutter at half a minute.");
        Assert.Equal(Prison.LoadingBay, run.Room);
        run.Wait(60f, () => sim.Seconds - started >= 50.0);
        Assert.Equal(3, sim.PartiesOut);
        Assert.True(sim.State.DoorOpen[door] < DoorRules.BlocksBodiesBelow, "There is room under the shutter ten seconds early.");

        // At the minute there is room, and Hask is in the yard.
        run.Wait(60f, () => sim.Seconds - started >= Prison.ShutterSeconds + 1.0);
        Assert.True(sim.State.DoorOpen[door] >= DoorRules.BlocksBodiesBelow, $"No room under the shutter after a minute: {sim.State.DoorOpen[door]:0.00} open.");
        Assert.False(sim.HandedOver(0));
        run.Walk((59.4f, -1f), (61f, 0.4f));
        Assert.Equal(Prison.Yard, run.Room);
        run.Wait(0.5f);
        Assert.True(sim.HandedOver(0), "Hask said nothing.");
        Assert.Contains(SilverSight.Game.Audio.Voices.AllLines(), line => line.Text == Prison.HaskLine);
    }

    [Fact]
    public void TheWavesIntoTheBay_AreTwelveMen_WhoComeToWhereYouAre()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.Agent, new Vector3(56.6f, Prison.TopY, 1.6f), -MathF.PI / 2f);
        int[] waves = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Guard?.Wave is >= Prison.PartyBayFirst and <= Prison.PartyBayThird)];
        Assert.Equal(12, waves.Length);
        PrisonRun.SendAway(sim, [.. waves.Select(i => level.Figures[i].Def.Id)]);
        sim.Devices.Give(ItemKind.Card, CardLevel.Red);
        PrisonRun run = new(sim);
        int reader = PrisonTests.Device(level, Prison.ShutterReader);
        run.UseAt(57.97f, 2.2f, 4f, () => sim.Devices.Status[reader].Opened);
        Assert.All(waves, figure => Assert.True(sim.Figures.States[figure].Absent));
        run.Wait(14f, () => sim.PlayerDead);
        int[] first = [.. waves.Where(i => level.Figures[i].Def.Guard!.Wave == Prison.PartyBayFirst)];
        Assert.All(first, figure => Assert.False(sim.Figures.States[figure].Absent));
        Assert.Contains("THE SHUTTER IS RISING: HOLD THE BAY", sim.Messages);
        Assert.Contains(first, figure => level.Rooms[sim.Figures.States[figure].Room].Def.Id is Prison.LoadingBay or Prison.Duty || sim.Figures.States[figure].IsDown);
    }

    [Fact]
    public void YourFile_IsWipedAtTheRecordsTerminal_InItsOwnWords_AndTheFileItselfIsTheStorysEvidence()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.SecretAgent, new Vector3(13.5f, Prison.MiddleY, 4.7f), 0f);
        PrisonRun.SendAway(sim);
        PrisonRun run = new(sim);
        int terminal = PrisonTests.Device(level, Prison.FileTerminal);
        run.Face(13.5f, 3.6f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("WIPE YOUR FILE", sim.Devices.Prompt.Text);
        run.UseAt(13.5f, 3.6f, Prison.WipeFileSeconds + 2f, () => sim.Devices.Status[terminal].Opened);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("file"));
        Assert.Contains("YOUR FILE IS WIPED: THERE IS NO WARDEN ON THIS MACHINE", sim.Messages);

        // On the easiest clearance nobody asks for it.
        Assert.DoesNotContain(new Mission(level, Difficulty.Agent).Objectives, objective => objective.Id == "file");

        // The file on the desk is mission 9's hidden evidence.
        Assert.Equal(Prison.Evidence, StoryBook.EvidenceItem(9));
        Assert.Contains(level.Def.Items, item => item.Id == Prison.Evidence && item.Kind == ItemKind.Quest);
        run.Walk((12f, 7.4f), (9.2f, 7.3f));
        Assert.Contains(Prison.Evidence, sim.Devices.Quest);
    }

    [Fact]
    public void TheDossier_IsNotAnOrder_NobodyHasSignedIt_AndNothingWasIssued()
    {
        // STORY, mission 9: no weapons, no gadgets, no folder. What there is, is a page and Marsh's scrap.
        MissionDef mission = Prison.Build().Mission!;
        Assert.True(mission.NoOrder);
        List<(string Count, string Thing)> issued = SilverSight.Game.Screens.DossierLayout.Issued(mission);
        Assert.Equal([("0", SilverSight.Game.Screens.DossierLayout.NothingIssued)], issued);
        SilverSight.Game.Screens.DossierLayout layout = new(mission, 2, SilverSight.Game.Screens.DossierLayout.PageWidthFor(426), issued);
        Assert.Equal(SilverSight.Game.Screens.DossierLayout.NoOrderHeading, layout.Spreads[0].Left.Heading);
        Assert.All(layout.Spreads, spread =>
        {
            Assert.True(spread.Left.SignatureY < 0, "The Chief has signed an order she never gave.");
            Assert.True(spread.Right.SignatureY < 0, "The Chief has signed an order she never gave.");
        });

        // Every other mission is still an order, signed.
        MissionDef jungle = Jungle.Build().Mission!;
        SilverSight.Game.Screens.DossierLayout other = new(jungle, 2, SilverSight.Game.Screens.DossierLayout.PageWidthFor(426), SilverSight.Game.Screens.DossierLayout.Issued(jungle));
        Assert.Equal("FIELD ORDER", other.Spreads[0].Left.Heading);
        Assert.Contains(other.Spreads, spread => spread.Left.SignatureY >= 0 || spread.Right.SignatureY >= 0);
    }

    [Fact]
    public void TheOtherPrisoner_FreedEarly_WaitsInTheCell_UntilTheShutterIsStarted()
    {
        Level level = PrisonTests.Build();
        GameSim sim = Bays.NewSimAt(level, Prison.Bay, Difficulty.CovertAgent, new Vector3(12.4f, Prison.CellsY, 4.4f), 0f);
        PrisonRun.SendAway(sim);
        PrisonRun run = new(sim);
        int figure = PrisonTests.Figure(level, Prison.Prisoner);
        Person prisoner = sim.People.PersonOf(figure)!;
        Vector3 held = sim.Figures.States[figure].Position;
        run.Walk((12.5f, 3.6f));
        run.UseAt(12.6f, 2.6f, 5f, () => prisoner.State != PersonState.Held);
        Assert.Contains("HOSTAGE FREED: THEY WILL WAIT UNTIL THE WAY OUT IS OPEN", sim.Messages);
        run.Wait(6f);
        Assert.True(Vector3.Distance(held, sim.Figures.States[figure].Position) < 1.5f, "The prisoner set off for a shutter that is still down.");
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("prisoner"));
        Assert.Equal("shutter", level.Def.Mission!.SafeAfter);
    }
}
