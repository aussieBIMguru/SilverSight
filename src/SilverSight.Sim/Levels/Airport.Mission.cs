using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do in the airport, what is lying about in it, and what is said.
public static partial class Airport
{
    /// <summary>The hidden evidence: a day's tickets, every one of them for a flight that is not on the board.</summary>
    public const string Tickets = "airport.tickets";

    /// <summary>The pistol in lost property, and the grenade in the case with it.</summary>
    public const string LostPistol = "lost.crimson", LostGrenade = "lost.grenade";

    /// <summary>Where the tray goes on the belt, and comes off it.</summary>
    public static readonly Vector3 TrayAt = new(37.2f, BeltHigh, 27.8f), TrayEnd = new(44.8f, BeltHigh, 27.8f);

    /// <summary>How high the belt at customs is.</summary>
    private const float BeltHigh = 0.86f;

    /// <summary>How well they shoot here, against the usual. A first guess, by bots.</summary>
    public const float GuardsAimScale = 0.45f, HardestAimScale = 0.52f;

    /// <summary>Seconds until there is another gun where one was taken from.</summary>
    private const float SpareGunSeconds = 30f;

    /// <summary>Seconds the door to the loading bay stays barred where there are no bags to tag. A first guess.</summary>
    public const float BayDoorSeconds = 14f;

    private const string BagsTagged = "That's all three. Whoever was waiting for those is going to have a long wait.";

    private static void BuildThings(LevelBuilder b)
    {
        // The tray, and what is in it: shown only while it is on the belt.
        b.Staged("tray.bed", CustomsNear, new Vector3(36.85f, BeltHigh, 27.45f), new Vector3(37.55f, BeltHigh + 0.05f, 28.15f), "metal_panel");
        b.Staged("tray.case", CustomsNear, new Vector3(36.93f, BeltHigh + 0.05f, 27.6f), new Vector3(37.47f, BeltHigh + 0.2f, 28f), "cargo_case", 0.6f);
        b.Staged("tray.scanner", CustomsNear, new Vector3(37.12f, BeltHigh + 0.2f, 27.75f), new Vector3(37.2f, BeltHigh + 0.23f, 27.9f), "gun_black", 0.3f);

        b.Weapon(LostPistol, LostProperty, new Vector3(118.6f, 0.98f, 51.5f), "crimson8");

        // And one grenade in the same case (Gavin, 29 Dec 2026). Whoever still has it at the end has it in PLANE.
        b.Add(new ItemDef(LostGrenade, LostProperty, new Vector3(118.3f, 0.98f, 51.62f), ItemKind.Weapon, Weapon: "grenade") { Count = 1 });

        // Theirs, left outside the canteen and by the belts: a case holds eighty rounds, and somebody who wastes them has to be able to go on.
        b.Add(new ItemDef("back.krieg", BackWest, new Vector3(100.2f, 0f, 48f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("bags.krieg", BagsWest, new Vector3(155f, FieldY, 46.6f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("far.krieg", BagsEast, new Vector3(182.4f, FieldY, 46.4f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
        b.Item("hold.vest",Hold, new Vector3(174.6f, FieldY, 33.6f), ItemKind.Armour);
        b.Item(Tickets, Office, new Vector3(127.5f, 0.8f, 37.4f), ItemKind.Quest);

        BuildMarkedBags(b);
    }

    /// <summary>Half the width of the tag on a bag, in metres.</summary>
    private const float TagHalf = 0.075f;

    /// <summary>
    /// The bags one of which is theirs, a set to each room: ordinary colours, each with an airline's white tag. On the one that is
    /// picked the tag has a small ring on it with a line through (Gavin, 29 Dec 2026: "maybe a subtle logo on them or a tag").
    /// </summary>
    private static readonly (string Room, (float X, float From, float Z, int Kind)[] At)[] BagPlaces =
    [
        (BagsWest, [(152f, BeltsHigh, 41.6f, 0), (143.6f, BeltsHigh, 41.5f, 1), (149.4f, BeltsHigh, 41.6f, 3), (155f, BeltsHigh, 41.6f, 1), (145.2f, BeltsHigh, 54.5f, 0), (157.2f, BeltsHigh, 54.6f, 2)]),
        (Sorting, [(147.6f, 0f, 74.6f, 0), (146.4f, 0f, 74.6f, 3), (149f, 0f, 74.4f, 1), (155.6f, 0f, 68f, 2), (155.8f, 0f, 69.2f, 1), (150.6f, 0.8f, 72.7f, 3)]),
        (BagsEast, [(176.6f, BeltsHigh, 54f, 0), (167.6f, BeltsHigh, 42.1f, 0), (171.8f, BeltsHigh, 41.9f, 3), (175.4f, BeltsHigh, 42f, 1), (165.8f, BeltsHigh, 54f, 1), (172.8f, BeltsHigh, 54.1f, 2)]),
    ];

    /// <summary>The id of one of the bags that may be a marked one: the first goes by the mission's own name for it.</summary>
    private static string BagId(int bag, int place) => place == 0 ? Bags[bag] : $"{Bags[bag]}.{place + 1}";

    private static WantedBagDef[] MarkedBags() =>
        [.. BagPlaces.Select((places, bag) => new WantedBagDef(Bags[bag], [.. places.At.Select((_, place) => BagId(bag, place))]))];

    private static void BuildMarkedBags(LevelBuilder b)
    {
        for (int bag = 0; bag < BagPlaces.Length; bag++)
        {
            (string room, (float X, float From, float Z, int Kind)[] at) = BagPlaces[bag];
            for (int place = 0; place < at.Length; place++)
            {
                (float x, float from, float z, int kind) = at[place];
                (float w, float d, float h, string texture) = Fitter.BagOf(kind);
                string id = BagId(bag, place);
                float bottom = FieldY + from, top = bottom + h, west = x + 0.08f, east = west + TagHalf * 2f;
                b.Prop(id, room, new Vector3(x - w, bottom, z - d), new Vector3(x + w, top, z + d), texture, w * 2f);
                foreach ((string which, string tag) in ((string, string)[])[(WantedBagDef.Plain, "luggage_tag"), (WantedBagDef.Mark, "luggage_tag_marked")])
                {
                    // Lying by the handle, and hanging down both sides.
                    b.Staged(id + which + ".top", room, new Vector3(west, top, z - TagHalf), new Vector3(east, top + 0.008f, z + TagHalf), tag, TagHalf * 2f);
                    b.Staged(id + which + ".sides", room, new Vector3(west, top - 0.04f - TagHalf * 2f, z - d - 0.008f), new Vector3(east, top - 0.04f, z + d + 0.008f), tag, TagHalf * 2f);
                }
            }
        }
    }

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    /// <summary>The public rooms past customs.</summary>
    private static readonly string[] Waiting = [HallWest, HallEast, ShopBooks, ShopHats, Cafe, LoungeNorth, LoungeSouth];

    private static RadioCueDef[] Cues =>
    [
        Hask("You are a passenger this morning, Eaglet, and a dull one. Nothing comes out of that case.") with { Rooms = [Forecourt], NotBefore = 1f },
        Quill("It has to go through their machine, which knows a gun when it sees one. I can blind the thing, but only for a few seconds at a time.") with { Rooms = [CheckIn, CustomsNear], UnlessDone = "case" },
        Quill("There is the belt. Watch my count, and put the case in the tray when it says now.") with { Rooms = [CustomsNear], UnlessDone = "case" },
        Quill("As far as that machine knows, you are carrying four shirts and a book about otters.") with { WhenDone = "case", AfterSeconds = 3f },
        // Said wherever the player has got to by the time there is room for them: without the second nobody knows what the beeps mean.
        Hask("Two of the three are in that crowd, and armed. Find them. Customs will do the rest.") with { Rooms = Waiting, OnlyAfter = "case", UnlessDone = "couriers" },
        Quill("The scanner hears metal. Quicker is nearer, higher is straight ahead. Security sets it off too, so mind whose face you scan.") with { Rooms = Waiting, OnlyAfter = "case", UnlessDone = "couriers" },
        // Gavin's own idea for a line. Said once they are past the first hall, with the two above it out of the way.
        Quill("That case opens into a gun, if need be. In civilian mode that would be rather stupid. You'd be grounded for life.") with { Rooms = [HallEast, ShopBooks, ShopHats, Cafe, LoungeNorth, LoungeSouth], OnlyAfter = "case", UnlessDone = "couriers" },
        Hask("That's the last of them. Security will have a word. Stay near him.") with { WhenDone = "couriers" },
        new RadioCueDef("V OPENS THE CASE, AND SHUTS IT") { Rooms = [.. Waiting, Lobby], OnlyAfter = "public", Seen = true, CutsIn = true },
        Hask("So much for quietly. After him, through the staff door! You may open that case now.") with { WhenDone = "public", CutsIn = true },
        Quill("Somebody appears to have handed in a pistol of yours. I can't imagine who.") with { Rooms = [LostProperty], UnlessTaken = LostPistol },
        Hask("They aren't all baggage handlers. Watch for the ones who aren't frightened.") with { Rooms = [BagsWest] },
        // Gavin's own line, in two: a clip over eight seconds is one nobody hears the end of. Said when it has been seen.
        Hask("That doesn't appear to be a commercial airline, Eaglet.") with { WhenPlaneRolls = true, CutsIn = true },
        Hask("I guess we foiled their plans for now... board that plane!") with { WhenPlaneRolls = true },
        new RadioCueDef("FORTY TICKETS, FOR A FLIGHT THAT ISN'T ON THE BOARD") { Rooms = [Office], WhenTaken = Tickets, Seen = true },

        // Said by the objectives when they are done, by the runner's coat and by the door he slams. Listed for whose voice and name they have.
        Hask(BagsTagged), Hask(ThirdLine), Hask(PlatesLine), Quill(BarredLine), Quill(BarredForBagsLine),
    ];

    private const string ThirdLine = "There's the third, late as ever. Try the halls, or the lounge by the staff door.";

    private const string BarredLine = "He has barred the door behind him. Give me a moment and I shall have it open.",
        BarredForBagsLine = "He has barred the door behind him. I can shift it once their three bags are tagged. Your scanner will find them.";

    private const string PlatesLine = "He has plates under that coat. Save your rounds, and keep up with him.";

    private static HuntDef Hunting() => new("scanner",
        [
            new WantedDef(Couriers[0], ["security.1", "security.2"], "Sir, can you come with us please...", "I guess...") { Among = FirstAmong, LeaveBy = "taken.away" },
            new WantedDef(Couriers[1], ["customs.3", "customs.4"], "We're going to need to check your bags out the back, madam.", "If you insist...") { Among = SecondAmong, LeaveBy = "taken.away" },
            new WantedDef(Couriers[2], ["security.5", "security.6"], "Excuse me, sir. A word about your ticket.", string.Empty) { Among = ThirdAmong },
        ])
    {
        Metal = SecurityStaff,
        Security = SecurityStaff,
        Bags = MarkedBags(),
        LastComesLast = true,
        LastRadio = ThirdLine,
        After = "case",
        NotYet = "NOT YET: CUSTOMS FIRST",
        CaughtLine = "You there. Put that down, and come with me.",
        Runner = new RunnerDef("wren9",
            [
                new RunnerStopDef("run.lobby", Lobby) { Opens = StaffDoor },
                new RunnerStopDef("run.canteen", Canteen),
                new RunnerStopDef("run.lost", LostProperty),
                new RunnerStopDef("run.back", BackEast),
                new RunnerStopDef("run.bags", BagsWest),
                new RunnerStopDef("run.far", BagsEast),
                new RunnerStopDef("run.bay", Loading) { Opens = BayDoor, DoorY = FieldY, Shuts = true, ShutSeconds = BayDoorSeconds, ShutUntil = "bags", ShutRadio = BarredLine, ShutUntilRadio = BarredForBagsLine, OpenMessage = "THE DOOR TO THE BAY IS OPEN" },
                new RunnerStopDef("run.apron", Apron),
            ])
        {
            Shout = "Get back! All of you!", HitRadio = PlatesLine,
        },
    };

    private static ScreeningDef Customs() => new([CustomsNear], TrayAt, TrayEnd)
    {
        Arch = ArchDoor, Officer = TrayOfficer, ThroughLine = "Thank you. Straight through the arch, please.",
        StopLines = ["Just a moment. There's something in here I can't make out.", "No, it's stopped again. Would you take it back, please?", "I'm so sorry. This machine has been odd all morning."],
        Greeter = Greeter, GreetLine = "Thank you for waiting. Have a pleasant flight.",
    };

    private static MissionDef Mission() => new("Airport")
    {
        Place = "The airport",
        When = "0540 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "The plans you brought out are for an airliner, to be taken in the air with everybody in it. Three of their couriers fly this morning. Two are in departures already, waiting like anybody else, and the third is always late.",
            "It is full of people who only want to go on holiday. No weapon is to be seen, and nobody is to be frightened. Find the three, and customs will take them somewhere quiet.",
            "I don't know which flight they are waiting for. I should like to, before it leaves.",
        ],
        Notes =
        [
            new DossierNote("quill", "One suitcase, which is not entirely a suitcase, and one scanner, which finds metal and knows faces. Point the scanner at somebody and hold the trigger. Kindly don't point the other one at anybody."),
            new DossierNote("marsh", "Your ticket is in the pocket, for somewhere warm. You won't be using it. Three bags are checked in under names that don't exist. O."),
        ],
        Loadout = [new LoadoutItem("suitcase"), new LoadoutItem("scanner")],
        PassengerCover = true,
        CoverName = "PASSENGER",
        TargetSeconds = 780f,
        RadioTakesTurns = true,
        FullMusicFrom = "public",
        Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },
        Crowd = new CrowdDef { FrightMetres = 40f, CrouchOneIn = 6, KeepsToItsFloor = true },
        FleeTo = ["out.road", "out.sorting", "out.hold"],

        // It ends in a gunfight whatever you do.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Screening = Customs(),
        Hunt = Hunting(),
        Boarding = Boarding(),
        Parties =
        [
            new PartyDef(CanteenParty) { Box = [98f, 44f, 111f, 53f] },
            new PartyDef(BagsParty) { Box = [135f, 36f, 143f, 66f], Heights = [FieldY - 1f, FieldY + 1.5f], Call = "SOME OF THEM AREN'T HANDLERS" },
            new PartyDef(FarBagsParty) { Box = [160.4f, 36f, 184f, 66f], Heights = [FieldY - 1f, FieldY + 1.5f] },
            new PartyDef(FarBagsLater) { Box = [171f, 36f, 184f, 66f], Heights = [FieldY - 1f, FieldY + 1.5f] },
            new PartyDef(BayParty) { Box = [184.4f, 38f, 204f, 62f], Heights = [FieldY - 1f, FieldY + 1.5f] },
            new PartyDef(ApronParty) { Box = [204.3f, 24f, 250f, 80f], Heights = [FieldY - 1f, FieldY + 1.5f] },
        ],
        Unlocks = [new UnlockDef("case", HallDoor, 0f) { Opens = true, AfterSeconds = 1.5f }],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("case", ObjectiveKind.Screened, "Get your case through customs"),
            new ObjectiveDef("couriers", ObjectiveKind.Tag, "Find and scan the three couriers") { Targets = [.. Couriers], After = "case" },
            new ObjectiveDef("bags", ObjectiveKind.Tag, "Tag their three marked bags in baggage") { Targets = [.. Bags], From = FromSecret, After = "public", Radio = BagsTagged },
            new ObjectiveDef("chase", ObjectiveKind.Reach, "Go after the one who ran") { Targets = [Apron], After = "public" },
            new ObjectiveDef("plane", ObjectiveKind.Board, "Get aboard that plane") { After = "chase" },
            new ObjectiveDef("public", ObjectiveKind.Avoid, "Keep your weapon hidden in public") { Rule = AvoidRule.Public },
            new ObjectiveDef("harm", ObjectiveKind.Avoid, "Harm no civilians or staff") { Rule = AvoidRule.HarmCivilian },
            new ObjectiveDef("clean", ObjectiveKind.Avoid, "Scan nobody by mistake") { Rule = AvoidRule.WrongFace, From = FromCovert },
        ],
    };
}
