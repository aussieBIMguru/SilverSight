using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do and to find, and what is said.
public static partial class Carrier
{
    /// <summary>The three things worth reading: who paid for the jet, where the mirrors went, and the contract on the two of them.</summary>
    public const string JetPapers = "intel.jet", ShippingList = "intel.list", Contract = "intel.contract";

    /// <summary>The hidden evidence: what was in the pocket of a jacket sent to the laundry.</summary>
    public const string Receipt = "carrier.receipt";

    /// <summary>The objectives that other things wait for.</summary>
    private const string Aboard = "aboard", Hack = "hack", Deck = "deck", Aft = "aft", Doors = "doors";

    /// <summary>The voices of those on the air: Eagle over the radio and in a room, and Sparrow answering. The game's voices know them by these names.</summary>
    public const string EagleRadio = "egr", EagleInRoom = "eg";

    /// <summary>How well those aboard shoot, against the usual, where there is armour to find and where there isn't. First guesses.</summary>
    public const float AimScale = 0.34f, HardAimScale = 0.45f;

    /// <summary>Seconds before an alarm nobody has shut off gives up. A first guess.</summary>
    public const float AlarmRings = 50f;

    /// <summary>How many darts are carried aboard besides the one in the pistol, and how many lie with each spare pistol: few enough to be chosen with care, and looked for (Gavin, 1 Jan 2027).</summary>
    public const int DartsCarried = 4, SpareDarts = 3;

    private static RadioCueDef EagleSays(string line) => new(line) { Voice = EagleRadio, Caption = "EAGLE" };

    private static RadioCueDef EagleBeside(string line) => new(line) { Voice = EagleInRoom, Caption = "EAGLE" };

    private static RadioCueDef SparrowSays(string line) => new(line) { Voice = Underworks.SparrowRadio, Caption = "SPARROW" };

    private static RadioCueDef ShipSays(string line) => new(line) { Voice = "x", Loudspeaker = true };

    private static void BuildThings(LevelBuilder b)
    {
        b.Item(ShippingList, Stores, new Vector3(18f, EngineY + 0.81f, -225.5f), ItemKind.Quest);
        b.Item(Contract, Cabin, new Vector3(7.9f, LowY + 0.81f, -163.9f), ItemKind.Quest);
        b.Item(JetPapers, FlagOffice, new Vector3(7.8f, LowY + 0.83f, -131.9f), ItemKind.Quest);

        b.Item(Receipt, Laundry, new Vector3(-4.7f, LowY + 0.88f, -161.5f), ItemKind.Quest);

        // More darts, a few at a time: among the engine room's stores, in a shower, in the galley, and where the pilots wait. One is on the
        // quiet way through; the others are for whoever looks.
        foreach ((string id, string room, Vector3 at) in ((string, string, Vector3)[])
            [("darts.stores", Stores, new Vector3(15.5f, EngineY + 0.62f, -225.4f)), ("darts.berths", Washroom, new Vector3(-5f, LowY + 0.05f, -182.6f)),
             ("darts.galley", Galley, new Vector3(4.9f, LowY + 0.97f, -174.9f)), ("darts.ready", ReadyRoom, new Vector3(-7.4f, LowY + 0.82f, -128.3f))])
        {
            b.Add(new ItemDef(id, room, at, ItemKind.Weapon, Weapon: "lullaby") { Count = SpareDarts });
        }

        // Rounds for Eagle's rifle, by something to stand behind: half-way down the deck, and where the doors are held from.
        b.Weapon("deck.krieg", DeckAt(-62f), new Vector3(-9.4f, 0.05f, -62f), "krieg");
        b.Weapon("doors.krieg", DeckAt(-11.4f), new Vector3(6.7f, 0.05f, -11.4f), "krieg");
        b.Item("island.vest", Island, new Vector3(15.2f, 1.12f, -111.55f), ItemKind.Armour);

        // A second, where the last stand is made: there are three lots of them there.
        b.Item("doors.vest", DeckAt(-10f), new Vector3(13.8f, 1.22f, -10.3f), ItemKind.Armour);

        b.Pad(StartPad, Boat, new Vector3(0f, BoatY, -252.5f), FaceSouth);
        b.Pad("bay." + StageBays[0], EnginesFore, new Vector3(-6f, LowY, -230.6f), FaceSouth);
        b.Pad("bay." + StageBays[1], EnginesAft, new Vector3(0f, LowY, -204.6f), FaceSouth);
        b.Pad("bay." + StageBays[2], Cross, new Vector3(0f, LowY, -158.2f), FaceSouth);
        b.Pad("bay." + StageBays[3], IslandHead, new Vector3(21.6f, 0f, -118.7f), FaceSouth);
        b.Pad("bay." + StageBays[4], Decks[^1], new Vector3(0f, 0f, -16f), FaceSouth);
    }

    private static RadioCueDef[] TheCues =>
    [
        // Each waits for the last: the radio takes turns.
        SparrowSays("I'm at the chain. There's a light on it.") with { Rooms = [Boat], NotBefore = 1.5f },
        EagleSays("It swings. Stop when it's near you, climb when it isn't.") with { Rooms = [Boat], NotBefore = 4f },

        // Before the climb: the light is the first thing worth a call.
        EagleSays("I'm aboard. After the hangar codes. If you want something broken, call.") with { Rooms = [Boat], NotBefore = 8f },
        SparrowSays("Lights, radios, cameras. Nothing that explodes.") with { WhenDone = Aboard, AfterSeconds = 1.5f },
        EagleSays("You take the fun out of this.") with { WhenDone = Aboard, AfterSeconds = 5f },
        SparrowSays("Engine room. Across the floor, or the catwalk over it.") with { Rooms = [EnginesFore] },
        SparrowSays("Crew quarters. The left-hand door is quick. The right-hand one goes by the bunks, and it's quiet.") with { Rooms = [EnginesAft] },
        EagleSays("There's a cable duct opposite the laundry. It comes out in the computer room.") with { Rooms = [Cross] },

        // What each of the three says, when it is picked up: it may be found on a clearance that doesn't ask for it. Nothing is explained that the two of them don't yet know.
        SparrowSays("Mirrors. Hundreds of them, shipped to a factory. Nobody is that vain.") with { WhenTaken = ShippingList },
        SparrowSays("This is a contract. On both of us. Three names, half paid in advance.") with { WhenTaken = Contract },
        EagleSays("Three? I'm flattered.") with { Follows = true },
        SparrowSays("The jet was paid for with a government cheque. Not the one that owns this ship.") with { WhenDone = "papers", AfterSeconds = 0.8f },

        new RadioCueDef("A RECEIPT: ONE AIRCRAFT, THREE MONTHS, CASH, NO QUESTIONS") { WhenTaken = Receipt, Seen = true },

        new RadioCueDef("Got it! There was a tracker in that jet. It's dead now. Oh. They'll notice that, won't they?") { WhenDone = Hack, AfterSeconds = 0.8f },
        EagleSays("I've got the codes. I'm in the foot of the tower. Come up.") with { WhenDone = Hack, AfterSeconds = 9f },

        // What the dossier will say was found, for whoever walked past it.
        new RadioCueDef("There's a contract in this computer, too. On both of you! Three names. I thought you would want to know.") { WhenDone = Hack, AfterSeconds = 16f, UnlessTaken = Contract },
        new RadioCueDef("And mirrors. Somebody has sent hundreds of them to a factory. I can't think why.") { WhenDone = Hack, AfterSeconds = 24f, UnlessTaken = ShippingList },

        // The ship has found out. Over her own loudspeakers, and then again.
        ShipSays("General quarters. Boarders on the flight deck. This is not a drill.") with { WhenDone = Deck, AfterSeconds = 11f },
        ShipSays("All hands. Armed party to the flight deck. Everybody else, get down.") with { WhenDone = Deck, AfterSeconds = 42f },
        ShipSays("Boarders at the hangar doors. Hold them off.") with { WhenDone = Aft, AfterSeconds = 9f },

        // From the deck on the two of them are side by side, and not on the radio.
        EagleBeside("That's a lot of rope. Stay behind something, and work your way aft.") with { WhenDone = Deck, AfterSeconds = 16f },
        SparrowSays("The crew are on our side for once. Mind who you hit.") with { WhenDone = Deck, AfterSeconds = 23f },
        EagleBeside("Doors are open. After you. No, really, I can't fly.") with { WhenDone = Doors, AfterSeconds = 1f },
    ];

    private static MissionDef TheMission() => new("Carrier")
    {
        Agent = "SPARROW",
        OrdersFrom = "eagle",
        SignedBy = "Eagle",
        SignedAs = string.Empty,
        Place = "At sea",
        When = "0215 hours",
        Briefing =
        [
            "There's a stealth jet on this carrier that isn't the Navy's. The Meridian hid it among theirs. It seats two. So do we.",
            "You go up the anchor chain and through the decks. I'm after the codes to the hangar, so you won't see me. Call, and I'll break something.",
            "The crew are only doing their jobs. Darts, please. Meet me up top.",
        ],
        Notes =
        [
            new DossierNote("sparrow", "Read. I notice that \"I'll break something\" is the whole of your half of the plan. Don't be late."),
            new DossierNote("hask", "I have not seen this. Had I seen it, I should say that every sailor aboard is to wake up in the morning. H."),
            new DossierNote("quill", "The Lullaby puts people to sleep, and the Mockingbird tells them to go and look somewhere else. It needs a rest between calls. Plug me in when you find a computer. I have never done a ship!"),
            new DossierNote("marsh", "Neither of you exists this month, so nobody has signed for any of it. O."),
        ],
        TargetSeconds = 900f,
        AlarmSeconds = AlarmRings,
        PartiesPressFrom = FirstLot,
        Loadout = [new LoadoutItem("lullaby") { Spare = DartsCarried }, new LoadoutItem("mockingbird")],
        RadioVoice = Raid.QuillVoice,
        RadioTakesTurns = true,
        Senses = new SensesDef { Vigilant = true, DarkBelow = Dark, LitAbove = Lit, AimScale = AimScale, HardestAimScale = HardAimScale },
        Favours = new FavoursDef(Favour.Lights, Favour.Comms, Favour.Distraction, Favour.Alarm, Favour.Camera) { Counts = [5, 4, 3], WaitSeconds = 20f, Until = Deck, From = Eagle },
        Plug = new PlugDef(Port, Hack)
        {
            Patrol = PatrolWave, Metres = 17f, Room = Computers,
            Begins = "I'm in! Forty seconds, or so. Hide near it, and don't let anybody pull me out.",
            PatrolComes = "Somebody is coming through. Keep down.",
            Pulled = ["They've pulled me out! Lose them, and put me back. I've kept my place.", "Out again! I'm still where I was."],
            TooFar = "You're too far off. I lose you when you go too far.",
        },
        Truce = new TruceDef(Deck, Meridian),
        Handovers = [new HandoverDef(Eagle, "You're late. Here. Bullets for them, darts for the crew.") { Weapon = "krieg", Metres = 3.4f, Then = "The codes are for the hangar, at the far end. I open it, you stop them stopping me." }],
        Partner = new PartnerDef(Eagle, Deck)
        {
            Name = "EAGLE", Gun = "krieg", FollowMetres = 3.4f, CatchUpMetres = 16f, HitChance = 0.45f, ShotSeconds = 0.7f, GuardHitChance = 0.2f,
            Jobs =
            [
                new PartnerJobDef(Doors, "eagle.panel")
                {
                    After = Aft, Seconds = [30f, 38f, 44f], Call = "Cover me. It's a long code.", Stopped = ["They're shooting at me! Do something!", "I've lost count. Seven? Seven.", "Get them off me!"],
                    Waves = [new PartnerWaveDef(0f, FirstRush) { Flown = true }, new PartnerWaveDef(0.36f, SecondRush), new PartnerWaveDef(0.7f, ThirdRush)],
                },
            ],
        },
        Jet = new JetDef(JetHull, JetZ - BowZ) { SteersMetres = JetSteers },
        Drops = Drops,
        Parties =
        [
            new PartyDef(SideLot) { Box = [-HalfWide, SidesFrom, HalfWide, HangarZ], Heights = [-0.5f, 2f], Call = "MORE, UP BOTH SIDES" },
            new PartyDef(ThirdLot) { Box = [-HalfWide, ThirdFrom, HalfWide, HangarZ], Heights = [-0.5f, 2f], Call = "MORE, BEHIND THE DECK HOUSES" },
        ],
        FullMusicFrom = Deck,
        Unlocks = [new UnlockDef(Hack, TrunkDoor, LowY) { Message = "THE WAY UP IS OPEN" }, new UnlockDef(Deck, DeckDoor, 0f) { AfterSeconds = 6f }],
        Changes =
        [
            new SceneChangeDef(Doors) { Moves = ["hangar.leaf.w"], Travel = new Vector3(-DoorHalf, 0f, 0f), TravelSeconds = 4f, Hides = [HangarBar, "hangar.leaf.w"], Shows = ["hangar.open.w"], Rumble = 0.2f },
            new SceneChangeDef(Doors) { Moves = ["hangar.leaf.e"], Travel = new Vector3(DoorHalf, 0f, 0f), TravelSeconds = 4f, Hides = ["hangar.leaf.e"], Shows = ["hangar.open.e"] },
        ],
        Cues = TheCues,
        Objectives =
        [
            new ObjectiveDef(Aboard, ObjectiveKind.Reach, "Get aboard by the anchor chain") { Targets = [Hawse] },
            new ObjectiveDef("papers", ObjectiveKind.Collect, "Find out who paid for the jet") { Targets = [JetPapers] },
            new ObjectiveDef("list", ObjectiveKind.Collect, "Find what the Meridian shipped") { Targets = [ShippingList], From = FromSecret },
            new ObjectiveDef("contract", ObjectiveKind.Collect, "Find what they have on the two of you") { Targets = [Contract], From = FromCovert },
            new ObjectiveDef(Hack, ObjectiveKind.Hold, "Give Quill a way in to the ship's computer"),
            new ObjectiveDef(Deck, ObjectiveKind.Reach, "Meet Eagle under the flight deck's tower") { Targets = [Island], After = Hack },
            new ObjectiveDef(Aft, ObjectiveKind.Reach, "Fight your way to the hangar") { Targets = [Decks[^1]], After = Deck },
            new ObjectiveDef(Doors, ObjectiveKind.Hold, "Cover Eagle at the hangar doors") { After = Aft },
            new ObjectiveDef("jet", ObjectiveKind.Board, "Take the jet"),
            new ObjectiveDef("crew", ObjectiveKind.Avoid, "Spare the crew") { Rule = AvoidRule.GuardDeaths, Except = Meridian },
            new ObjectiveDef("alarm", ObjectiveKind.Avoid, "Raise no alarm before the deck") { Rule = AvoidRule.Alarm, From = FromSecret, Until = Deck },
        ],
    };
}
