using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do and to find, and what is said.
public static partial class Factory
{
    /// <summary>What there is to bring back: the prototype, the sheet of measurements and the order.</summary>
    public const string Prototype = "part.prototype", MeasureSheet = "intel.measure", OrderSheet = "intel.order";

    /// <summary>The hidden evidence: next week's shifts, with nobody's name on them.</summary>
    public const string Rota = "factory.rota";

    /// <summary>The objectives other things wait for. Once <see cref="Loud"/> is done nothing is quiet any more; at <see cref="Back"/> the player has got to the loading doors.</summary>
    public const string FirstTalk = "talk", Part = "part", Loud = "call", Back = "back";

    /// <summary>The voices overheard: the manager, the engineer, and the woman on the telephone. The game's voices know them by these names.</summary>
    public const string ManagerVoice = "mgr", EngineerVoice = "eng", VossVoice = "vos";

    /// <summary>How well those there shoot, against the usual, where there is armour to find and where there isn't. First guesses.</summary>
    public const float AimScale = 0.28f, HardAimScale = 0.38f;

    /// <summary>How many darts are carried besides the one in the pistol, and how many lie with each spare pistol: as in CARRIER.</summary>
    public const int DartsCarried = 4, SpareDarts = 3;

    private static RadioCueDef EagleSays(string line) => new(line) { Voice = Carrier.EagleRadio, Caption = "EAGLE" };

    private static RadioCueDef EagleBeside(string line) => new(line) { Voice = Carrier.EagleInRoom, Caption = "EAGLE" };

    private static RadioCueDef SparrowSays(string line) => new(line) { Voice = Underworks.SparrowRadio, Caption = "SPARROW" };

    private static RadioCueDef QuillSays(string line) => new(line);

    private static HeardLine Manager(string line) => new("MANAGER", ManagerVoice, line);

    private static HeardLine Asked(string line) => new("ENGINEER", EngineerVoice, line);

    /// <summary>She is not named until somebody is careless with her name, and not by herself.</summary>
    private static HeardLine Voss(string line) => new("WOMAN ON THE TELEPHONE", VossVoice, line);

    private static ListenDef[] Talks =>
    [
        new ListenDef(ManagerOnTheFloor)
        {
            Said =
            [
                Manager("How flat is it?"), Asked("To a few atoms, sir. From one side to the other."), Manager("And the frame? It will be hot on one side and cold on the other."),
                Asked("We've tried it, sir. It doesn't bend."), Manager("Good. Every one of them must point at the same place."), Asked("What place, sir?"), Manager("I only ask how flat it is. I advise you to do the same."),
            ],
        },
        new ListenDef(ManagerAtTheWindow)
        {
            After = Part, Metres = 48f,
            Said =
            [
                Voss("You are late with my figures."), Manager("The last ring is finished, Miss Voss. It goes out tonight."), Voss("We do not use names on this line."), Manager("No. Of course. Where do I send the papers?"),
                Voss("To me. The Jewel of the Mandarin, in Shanghai."), Voss("I meet our suppliers there on Friday, at nine in the evening."), Manager("Shall I bring them myself?"), Voss("No. That will not be necessary."),
                Manager("And the works?"), Voss("It has done what it was for. Close it."), Manager("There are people on shift."), Voss("Close it. All of it."),
            ],
        },
    ];

    /// <summary>How long after one of the rifles left lying about is taken there is another there, in seconds. A first guess.</summary>
    private const float SpareGunSeconds = 30f;

    private static void BuildThings(LevelBuilder b)
    {
        b.Item(Prototype, Clean, new Vector3(12.6f, 1.02f, -70.2f), ItemKind.Quest);
        b.Item(MeasureSheet, Inspection, new Vector3(31.75f, 0.81f, -36.4f), ItemKind.Quest);
        b.Item(OrderSheet, Stores, new Vector3(-30.95f, 0.98f, -73.6f), ItemKind.Quest);
        b.Item(Rota, Lockers, new Vector3(-30.9f, 0.92f, -13.3f), ItemKind.Quest);

        // More darts, a few at a time, off the way: on a bench in the lockers, among the tools, in the stores and where the drawings are.
        foreach ((string id, string room, Vector3 at) in ((string, string, Vector3)[])
            [("darts.lockers", Lockers, new Vector3(-28.95f, 0.47f, -22.6f)), ("darts.tools", Tools, new Vector3(-23.9f, 1.12f, -47.7f)), ("darts.stores", Stores, new Vector3(-17.2f, 1.22f, -71.7f)), ("darts.drawing", Drawing, new Vector3(-29.3f, 1.05f, -85.3f))])
        {
            b.Add(new ItemDef(id, room, at, ItemKind.Weapon, Weapon: "lullaby") { Count = SpareDarts });
        }

        // A vest half-way back across the machining hall, and one on the way out to the jet; rounds by the loading doors and by the jet.
        b.Item("machining.vest", Machining, new Vector3(-3.1f, 1.17f, -48.8f), ItemKind.Armour);
        b.Item("apron.vest", Apron, new Vector3(5.7f, 1.17f, 15f), ItemKind.Armour);
        // Those two come back: nobody gets to the apron and has nothing left to clear it with.
        b.Add(new ItemDef("dispatch.krieg", Dispatch, new Vector3(3.6f, 0.05f, -9.7f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("apron.krieg.door", Apron, new Vector3(-2.3f, 0.05f, 6.6f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Weapon("apron.krieg", Apron, new Vector3(9.2f, 0.05f, 25.6f), "krieg");

        b.Pad(StartPad, Intake, new Vector3(CrateX - CrateRide, BeltTop, CrateZ), FaceEast);
        b.Pad("crate.out", Goods, new Vector3(-9.6f, 0f, -9.8f), FaceNorth);
        b.Pad("bay." + StageBays[0], Goods, new Vector3(-12f, 0f, -15f), FaceNorth);
        b.Pad("bay." + StageBays[1], Machining, new Vector3(-9.4f, 0f, -45f), FaceWest);
        b.Pad("bay." + StageBays[2], Assembly, new Vector3(-9f, 0f, -79.8f), FaceNorth);
        b.Pad("bay." + StageBays[3], Machining, new Vector3(10f, 0f, -18f), FaceSouth);
        b.Pad("bay." + StageBays[4], Apron, new Vector3(4f, 0f, 2f), FaceSouth);
    }

    private static RadioCueDef[] TheCues =>
    [
        // Each waits for the last: the radio takes turns. The crate has come out into goods in by the second of them, and may have been got out of by the fourth.
        EagleSays("Comfortable?") with { Rooms = [Intake, Goods], NotBefore = 1f },
        SparrowSays("I'm in a box, on a belt, in a desert.") with { Rooms = [Intake, Goods], NotBefore = 1.5f },
        EagleSays("I'm round the front, after the mainframe. Call, and I'll stop a belt, or kill their alarms, or the lights.") with { Rooms = [Intake, Goods, Lockers, Dispatch], NotBefore = 2f },
        SparrowSays("They only work here. Nobody gets hurt.") with { Rooms = [Goods, Lockers, Dispatch], NotBefore = 2.5f },
        QuillSays("The manager is out on the floor. Point the Long Ear at him, and hold the trigger down!") with { Rooms = [Lockers, Dispatch, Machining], UnlessDone = FirstTalk },
        QuillSays("Look at those machines! They cut to a thousandth of a hair. Nobody needs that.") with { Rooms = [Machining], UnlessDone = Loud, OrNotYetGiven = true },

        QuillSays("A few atoms? That's beyond military grade. I don't know anything that has to be as good as that.") with { WhenDone = FirstTalk, AfterSeconds = 1.5f },
        QuillSays("There's a prototype in the clean room, past the passage. The doors have just been opened for him. Bring me one. Please!") with { WhenDone = FirstTalk, AfterSeconds = 9f, UnlessTaken = Prototype },
        SparrowSays("The belt goes the same way. Duck under the bar, wait for the press, and mind the arm.") with { Box = [-16f, -48f, -9f, -42f], OnlyAfter = FirstTalk, UnlessDone = Loud, OrNotYetGiven = true },
        // The line is the one way into the assembly hall (Gavin, 2 Jan 2027: "maybe quill notes it and says that if you hit a locked door, you could try being a box again").
        QuillSays("It locks from the inside. If you ever meet a locked door, you could always try being a box again.") with { WhenRefusedAt = [.. InnerDoors], UnlessDone = Loud, OrNotYetGiven = true },

        QuillSays("It weighs nothing! And it's made for cold, and for heat, both at once.") with { WhenTaken = Prototype },
        EagleSays("The manager has a call booked, in the glass office at the far end. The Long Ear hears through glass.") with { WhenDone = Part, AfterSeconds = 6f, UnlessDone = Loud },
        QuillSays("What is that? It's a ring, with mirrors all the way round. Why would anybody... No. I'll tell you when I'm sure.") with { Rooms = [Assembly], UnlessDone = Loud, OrNotYetGiven = true },

        QuillSays("They measure them in the inspection room, by the loading doors. I'd love to see the sheet!") with { Rooms = [Goods, Dispatch], From = FromSecret, UnlessTaken = MeasureSheet },
        QuillSays("And there'll be an order, in the stores. How many of these do they want?") with { WhenDone = FirstTalk, AfterSeconds = 16f, From = FromCovert, UnlessTaken = OrderSheet },
        SparrowSays("Measurements. Every mirror has a number, and an angle to three decimal places.") with { WhenTaken = MeasureSheet },
        QuillSays("Three? I don't measure my own shoes as well as that.") with { Follows = true },
        SparrowSays("An order for four hundred of them. Paid in full, by a company with no address.") with { WhenTaken = OrderSheet },
        new RadioCueDef("NEXT WEEK'S SHIFTS. SOMEBODY HAS CROSSED OUT EVERY NAME") { WhenTaken = Rota, Seen = true },

        // How it turns (Gavin, 1 Jan 2027). COMMAND opens on the same words, from the other end of them.
        EagleSays("Voss. As in Calder and Voss. And that last part sounded very final.") with { WhenDone = Loud, AfterSeconds = 0.5f },
        SparrowSays("Heads up. Something's going down here.") with { WhenDone = Loud, AfterSeconds = 9f },
        EagleSays("Good, because if it wasn't them, it would have been me tripping the alarm with what I'm about to do.") with { WhenDone = Loud, AfterSeconds = 12f },
        SparrowSays("They're shooting at the workers as well.") with { WhenDone = Loud, AfterSeconds = 23f },
        EagleSays("We can only save so many people. Do what we can. The mission remains.") with { WhenDone = Loud, AfterSeconds = 26f },
        QuillSays("Are those... helmets? They've got helmets! Aim lower, or aim twice.") with { WhenDone = Loud, AfterSeconds = 36f },

        EagleSays("I've got it all, and they know it. I'm coming out by the front. Where are you?") with { WhenDone = Back },
        SparrowSays("At the loading doors. Run.") with { Follows = true },
        EagleBeside("There's a great many of them round our jet. And there's a helicopter coming.") with { WhenDone = Back, AfterSeconds = 9f },
        QuillSays("It has fuel tanks, on its sides! Hit one of those.") with { WhenHelicopterFights = Heli },
        QuillSays("That explosion was more expensive than my calculator supports, I suspect...") with { WhenHelicopterDown = Heli },

        // The same words, when it is true: on Agent the helicopter is Eagle's business, and above that it has to come down first.
        EagleBeside(AllClear) with { WhenDone = "clear", AfterSeconds = 1f, Upto = "agent" },
        EagleBeside(AllClear) with { WhenDone = "clear", AfterSeconds = 1f, OnlyAfter = "helicopter", From = FromSecret },
    ];

    private const string AllClear = "That's the last of them. Get us off the ground. And mind the lorries.";

    private static MissionDef TheMission() => new("Factory")
    {
        Agent = "SPARROW",
        OrdersFrom = "eagle",
        SignedBy = "Eagle",
        SignedAs = string.Empty,
        Place = "Chile",
        When = "1310 hours",
        Briefing =
        [
            "The mirrors went to a works in the desert. The Meridian own it, through somebody who owns somebody. Find out what it makes, and for whom.",
            "You go in with the goods, in a crate. Listen to the manager, take one of whatever they're proudest of, and listen to him again. I'll be at the other end of the building, in their mainframe.",
            "It's a day's work to the people there. Leave them as you find them. I've left the jet outside the loading doors, which seemed clever at the time.",
        ],
        Notes =
        [
            new DossierNote("sparrow", "Read. You get the computer, and I get the box. Next time we toss a coin."),
            new DossierNote("hask", "I am told there is no such works, and that it employs two hundred people. I should like to know which. H."),
            new DossierNote("quill", "The Long Ear hears a whisper through a window, if you hold it still. Bring me a part! Any part. Wrap it in something soft."),
            new DossierNote("marsh", "There is a Voss on a lease I signed out of the files last year. It is probably nothing. O."),
        ],
        TargetSeconds = 900f,
        AlarmSeconds = Carrier.AlarmRings,
        PartiesPressFrom = RopesAssembly,
        Loadout = [new LoadoutItem("lullaby") { Spare = DartsCarried }, new LoadoutItem("mockingbird"), new LoadoutItem("long_ear"), new LoadoutItem("wren9_s")],
        RadioVoice = Raid.QuillVoice,
        RadioTakesTurns = true,

        // It is as bright as day all through and there is no dark to wait in, so they see less far and less wide than usual: these are people with work to mind.
        Senses = new SensesDef { Vigilant = true, AimScale = AimScale, HardestAimScale = HardAimScale, SightMetres = 22f, EdgeDegrees = 60f, NoticeTimeScale = 1.5f },
        Stowed = new StowDef(Crate, new Vector3(-CrateRide, 0f, 0f), "crate.out") { Seconds = 18f, Leaves = [OpenCrate] },
        Favours = new FavoursDef(Favour.Line, Favour.DeadAlarms, Favour.Lights) { Counts = [5, 4, 3], WaitSeconds = 20f, Until = Loud, From = Eagle },
        Listening = Talks,
        WalkOffs =
        [
            new WalkOffDef(ManagerOnTheFloor, FirstTalk, "away.laboratory") { AfterSeconds = 4f, Becomes = ManagerAtTheWindow, BecomesSeconds = 14f, Found = "THE MANAGER HAS BEEN FOUND, AND WOKEN" },
            new WalkOffDef(ManagerAtTheWindow, Loud, "manager.leaves") { AfterSeconds = 2f },
        ],
        Truce = new TruceDef(Loud, Meridian) { AfterSeconds = 18f, Hunted = true, CountedAt = "clear" },
        FleeTo = [.. WaysOut.Select(way => way.Id)],
        Partner = new PartnerDef(Eagle, Back) { Name = "EAGLE", Gun = "krieg", FollowMetres = 3.4f, CatchUpMetres = 16f, HitChance = 0.45f, ShotSeconds = 0.7f, GuardHitChance = 0.2f },
        Jet = new JetDef(JetHull, RunMetres) { YawDegrees = 180f, SteersMetres = JetSteers, AsideSpeed = 8f, Accelerates = 3.2f, FliesAt = [52f, 56f, 60f], OpenGround = true, InTheWay = OnTheStrip },
        Drops = Drops,
        Parties = Parties,
        FullMusicFrom = Loud,
        Unlocks =
        [
            new UnlockDef(FirstTalk, CleanWestDoor, 0f) { AfterSeconds = 4f, Message = "THE CLEAN ROOM IS OPEN" }, new UnlockDef(FirstTalk, CleanNorthDoor, 0f) { AfterSeconds = 4f },
        ],
        Changes = [new SceneChangeDef(Back) { Moves = [ShutterLeaf], Travel = new Vector3(0f, ShutterHigh, 0f), TravelSeconds = 5f, Hides = [ShutterBar, ShutterLeaf], Rumble = 0.2f }],
        Cues = TheCues,
        Objectives =
        [
            new ObjectiveDef(FirstTalk, ObjectiveKind.Listen, "Hear what the manager says about the mirrors") { Targets = [ManagerOnTheFloor] },
            new ObjectiveDef(Part, ObjectiveKind.Collect, "Take a prototype for Quill") { Targets = [Prototype], After = FirstTalk },
            new ObjectiveDef("measure", ObjectiveKind.Collect, "Find the measurements in the inspection room") { Targets = [MeasureSheet], From = FromSecret },
            new ObjectiveDef("order", ObjectiveKind.Collect, "Find the order in the stores") { Targets = [OrderSheet], From = FromCovert },
            new ObjectiveDef(Loud, ObjectiveKind.Listen, "Hear who the manager answers to") { Targets = [ManagerAtTheWindow], After = Part },
            new ObjectiveDef(Back, ObjectiveKind.Reach, "Get back to the loading doors") { Targets = [Dispatch], After = Loud },
            new ObjectiveDef("helicopter", ObjectiveKind.Destroy, "Bring down the helicopter they send") { Targets = [Heli], From = FromSecret, After = Back },
            new ObjectiveDef("clear", ObjectiveKind.Eliminate, "Clear the Meridian from round the jet") { Targets = [.. AtTheJet], DownWillDo = true, After = Back },
            new ObjectiveDef("jet", ObjectiveKind.Board, "Take off"),
            new ObjectiveDef("workers", ObjectiveKind.Avoid, "Spare the people who work there") { Rule = AvoidRule.GuardDeaths, Except = Meridian, Until = Loud },
            new ObjectiveDef("alarm", ObjectiveKind.Avoid, "Raise no alarm until you've heard the call") { Rule = AvoidRule.Alarm, From = FromSecret, Until = Loud },
        ],
    };
}
