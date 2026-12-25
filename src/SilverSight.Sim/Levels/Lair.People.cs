using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is here, and what you are here to do. Varrick's own people hold the place (Gavin, 25 Dec 2026):
// works staff in grey boiler suits and hard hats in the tubes and the works, stewards and a house guard
// in the quarters. Whoever has each stretch carries its door's card. Four technicians are locked in side
// rooms. Corvane talks from his car on the way across the crater, and fights in the dining room.
public static partial class Lair
{
    /// <summary>Lukas Corvane: as he fights, and as he rides alongside. One man since R36 (they were two figures, and he vanished from the one place to be in the other).</summary>
    public const string Corvane = "corvane", CorvaneRiding = Corvane;

    /// <summary>
    /// The waves his house guard come in by. A pair for each of the duel's three rounds, at every
    /// clearance; one more in the last from Secret Agent up; and on Covert Agent one more in the second
    /// and one more again in the last. Above the parties' waves. First guesses, set with the bots (R36).
    /// </summary>
    public static IReadOnlyList<int> RoundWaves { get; } = [10, 11, 12];

    /// <inheritdoc cref="RoundWaves"/>
    public const int SecondRoundWaveCovert = 13, LastRoundWaveSecret = 14, LastRoundWaveCovert = 15;

    /// <summary>What the screen says as each round begins, as he comes out, as he goes back, and as he goes back having lost the round (R36; for Gavin to check).</summary>
    public static IReadOnlyList<string> RoundCalls { get; } =
    [
        "ROUND 1 OF 3: HIS HOUSE GUARD, BY THE SERVANTS' DOORS",
        "ROUND 2 OF 3: MORE OF THEM, OFF HIS CAR BEHIND YOU",
        "LAST ROUND: THE HOUSE GUARD, FROM BOTH ENDS",
    ];

    /// <inheritdoc cref="RoundCalls"/>
    public const string CorvaneOut = "CORVANE IS OUT: HE CAN BE HURT NOW", CorvaneBack = "CORVANE HAS GONE BACK BEHIND THE BAIZE DOOR",
        CorvaneRoundLost = "THAT ROUND IS YOURS: CORVANE HAS GONE BACK";

    /// <summary>
    /// Where he walks to from his car as the cars come in: up the south stair, whose foot is just inside
    /// his own door, to the back of the first box of that gallery. (Not the north one: he would cross
    /// the main doorway under the nose of a player who ran for it.)
    /// </summary>
    public const string CorvaneEntersBy = "duel.gallery.s.w.back";

    /// <summary>How long before the cars stop he turns from his glass, in seconds: he is at his door as they come to rest. A first guess.</summary>
    public const float CorvaneLeadSeconds = 2.6f;

    /// <summary>
    /// How much longer he stands at each place for every second a guard at this clearance takes to react,
    /// and how long he keeps away between one spell out and the next, in seconds. Set with the bots (R36);
    /// first guesses until played.
    /// </summary>
    public const float CorvaneStandPerReaction = 1.2f, CorvaneAwaySeconds = 5f;

    /// <summary>Who carries each door's card: the tubes' foreman, the works' chief, the house guard's captain.</summary>
    public static IReadOnlyList<string> CardHolders { get; } = ["tubes.foreman", "works.chief", "house.captain"];

    /// <summary>The four technicians, in the order of <see cref="Cells"/>.</summary>
    public static IReadOnlyList<string> Technicians { get; } = ["technician.1", "technician.2", "technician.3", "technician.4"];

    /// <summary>Where you start, in plan: the south-west corner of the room behind the back door.</summary>
    public static readonly Vector2 StartAt = new(1.4f, 8.45f);

    /// <summary>The story's hidden evidence for this mission: Corvane's letter from Hask, unopened (STORY, mission 15).</summary>
    public const string Letter = "lair.letter";

    /// <summary>The waves of the parties who come along the line at you: one in the tubes, two in the works, one in the quarters.</summary>
    public const int PartyTubes = 3, PartyWorks = 4, PartyControl = 5, PartyQuarters = 6;

    /// <summary>The wave Corvane waits in, out of the level, until the car has crossed. (No alarm rings here to call it.)</summary>
    public const int CorvaneWave = 2;

    /// <summary>How many charges are issued: one for each reactor pump.</summary>
    public const int ChargesIssued = 4;

    /// <summary>How many times an ordinary guard's health Corvane has. Gavin: "about three times a guard's health".</summary>
    public const float CorvaneHealthScale = 3f;

    /// <summary>
    /// What Corvane says from his car, and when, in seconds into the ride: the offer (STORY: "he offers
    /// you his fee to walk away, for Hask's sake"). He is never rude.
    /// </summary>
    public static IReadOnlyList<RideLine> Offer { get; } =
    [
        new(5f, "Good evening, Sparrow. Forgive the glass. I did not want this to be a short conversation."),
        new(13f, "Mr Varrick pays me a great deal to stand in his dining room tonight. Take it. All of it. Go home."),
        new(21f, "Not for your sake. For Edmund's. He taught us both, and he ought to keep one of us."),
        new(29f, "No? Then I shall see you at table. It is laid for twelve, and we shall not be disturbed."),
    ];

    /// <summary>What he says if you fire on the ride, when the fight begins, when he is beaten, and when you let him go.</summary>
    public const string OfferShot = "Ah. That is an answer as well. At table, then.",
        DuelBegins = "Do mind the plates. They are his, and he counts them.",
        DuelBeaten = "Enough. You were always the better pupil. He never told me so either.",
        DuelSpared = "Thank you. His letter is on the sideboard. I never opened it. I knew what it would ask.";

    /// <summary>What the screen says as the car leaves and arrives, and when the lift lets go.</summary>
    public const string RideStarts = "THE CAR IS AWAY: ACROSS THE CRATER", RideEnds = "THE FAR SIDE: VARRICK'S DINING ROOM", LiftOpens = "THE LIFT IS UNLOCKED";

    /// <summary>The Tie Clip's words on screen.</summary>
    public const string ClipHint = "NO CARD FOR THIS DOOR: THE TIE CLIP WOULD BLOW IT (GADGET)", ClipSet = "TIE CLIP SET: STAND WELL BACK",
        ClipDone = "THE LOCK IS BLOWN", ClipRefused = "THE TIE CLIP WILL NOT MOVE THIS DOOR: IT WANTS ITS RED CARD";

    /// <summary>
    /// The pads Corvane fires from: the three boxes of each gallery, at the balustrade, and the two
    /// arches of each aisle, inside the jamb. None is out on the floor (R34: six of fourteen were).
    /// </summary>
    public static IReadOnlyList<string> CorvaneCovers { get; } =
    [
        "duel.gallery.n.w", "duel.gallery.n.m", "duel.gallery.n.e", "duel.gallery.s.w", "duel.gallery.s.m", "duel.gallery.s.e",
        "duel.arch.n.w", "duel.arch.n.e", "duel.arch.s.w", "duel.arch.s.e",
    ];

    /// <summary>Where he waits out of sight at each of <see cref="CorvaneCovers"/>, in the same order: back against the gallery's wall, or along the aisle behind the wall between its arches.</summary>
    public static IReadOnlyList<string> CorvaneBacks { get; } = [.. CorvaneCovers.Select(cover => cover + ".back")];

    /// <summary>Pads in the servants' passage he goes round by, to change side or floor without crossing the room.</summary>
    public static IReadOnlyList<string> CorvaneWays { get; } = ["duel.way.n", "duel.way.back", "duel.way.s"];

    /// <summary>The pad he leaves by, if he is let: round behind the lift, out of sight of the room.</summary>
    public const string CorvaneLeavesBy = "duel.leaves";

    /// <summary>
    /// How far back from the room's wall he stands to fire and to wait: in a gallery's box, and in an
    /// aisle. First guesses; the waiting places are what keep him out of sight from the floor.
    /// </summary>
    public const float BoxStandsBack = 0.6f, BoxWaitsBack = 3f, ArchStandsBack = 0.9f, ArchWaitsBack = 2.4f;

    /// <summary>
    /// The brightness under which the garrison count someone as in the dark, and over which as lit
    /// (the usual are 0.2 and 0.45): raised by as much as the tubes' own light was. First guesses.
    /// </summary>
    public const float SeenDarkBelow = 0.3f, SeenLitAbove = 0.58f;

    private static void BuildPeople(LevelBuilder b)
    {
        string Post(string room, float x, float z, float yaw, float y = FloorY)
        {
            string id = FormattableString.Invariant($"post.{room}.{x:0.#}.{z:0.#}");
            b.Pad(id, room, new Vector3(x, y, z), yaw);
            return id;
        }

        void Stood(string id, string room, float x, float z, float yaw, GuardDef guard, string outfit, float y = FloorY) =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, guard, outfit);

        void Sentry(string id, string room, float x, float z, float yaw, string outfit, string? chats = null, float y = FloorY) =>
            Stood(id, room, x, z, yaw, new GuardDef(GuardKind.Soldier, [Post(room, x, z, yaw, y)], ChatsWith: chats), outfit, y);

        void Walker(string id, string room, string outfit, params (float X, float Z, float Yaw)[] round) =>
            Stood(id, room, round[0].X, round[0].Z, round[0].Yaw, new GuardDef(GuardKind.Soldier, [.. round.Select(at => Post(room, at.X, at.Z, at.Yaw))]), outfit);

        void Party(int wave, string room, string outfit, params (float X, float Z)[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Stood($"party.{wave}.{i + 1}", room, at[i].X, at[i].Z, FaceWest, new GuardDef(Wave: wave, Hidden: true), outfit);
            }
        }

        const string worker = "lair_worker", foreman = "lair_foreman", steward = "steward", house = "house_guard", houseWoman = "house_guard_woman";

        // The tubes (8; R34: they were 10, all of whom come to the first shot, before any armour). Two on
        // the first ledge with their backs to the back door, two in the side cave with the foreman, one
        // in the passage, two at the platform and the door.
        Sentry("tube.a.1", TubeWest, 23f, 6.4f, FaceEast, worker, "tube.a.2");
        Sentry("tube.a.2", TubeWest, 25.4f, 5.2f, FaceWest, worker, "tube.a.1");
        Walker("side.a.2", SideCave, worker, (19f, 19.6f, FaceEast), (34f, 19.6f, FaceWest));
        Sentry("side.a.3", SideCave, 35f, 14.6f, FaceWest, worker);
        Stood(CardHolders[0], SideCave, 30.4f, 16.4f, FaceWest, new GuardDef(GuardKind.Officer, [Post(SideCave, 30.4f, 16.4f, FaceWest)], Carries: CardLevel.Blue), foreman);
        Sentry("side.b.1", SidePassage, 43.4f, 15.6f, FaceWest, worker);
        Sentry("tube.b.1", FarPlatforms[0], CarStops[0] + 2.6f, RailZ0 - 2.1f, FaceSouth, worker);
        Sentry("tube.b.3", TubeEast, 72.6f, 5.4f, FaceWest, worker);

        // The works (11; R34: they were 13, and with the two parties that is where the average bot died):
        // three in the pump hall and one on its far platform, one walking the pipe gallery, the chief and
        // two in the control room, one in the corridor to the amber door, two down in the pit.
        Sentry("hall.1", PumpHall, 93f, 8.4f, FaceWest, worker);
        Walker("hall.3", PumpHall, worker, (105f, 12f, FaceEast), (116f, 20.4f, FaceWest));
        Sentry("hall.4", FarPlatforms[1], CarStops[1] + 2.6f, RailZ0 - 2.1f, FaceSouth, worker);
        Sentry("hall.5", PumpHall, 117f, 11f, FaceWest, worker);
        Walker("gallery.1", PipeGallery, worker, (101f, 25.8f, FaceEast), (137f, 25.8f, FaceWest));
        Sentry("control.1", Control, 126.4f, 11.6f, FaceWest, worker);
        Sentry("control.2", Control, 134.6f, 19f, FaceWest, worker);
        Stood(CardHolders[1], Control, 136.4f, 9.6f, FaceWest, new GuardDef(GuardKind.Officer, [Post(Control, 136.4f, 9.6f, FaceWest)], Carries: CardLevel.Amber), foreman);
        Sentry("east.1", WorksEast, 149.4f, 10.4f, FaceWest, worker);
        Sentry("pit.1", Pit, 103f, 39f, FaceNorth, worker, y: PitY);
        Sentry("pit.2", Pit, 103f, 46.4f, FaceWest, worker, y: PitY);

        // The quarters (13): the house guard in Varrick's teal and open helmets, men and women (LOOKS.md);
        // the stewards in white with pistols.
        Sentry("q.lobby.1", QuartersLobby, 160.6f, 13f, FaceWest, house);
        Walker("q.corridor.1", QuartersCorridor, house, (167f, 11.5f, FaceEast), (183.6f, 11.5f, FaceWest));
        Stood("q.bunks.1", BunksWest, 165.3f, 5.15f, FaceEast, new GuardDef(GuardKind.Soldier, Asleep: true), house, 0.45f);
        Sentry("q.bunks.2", BunksEast, 181f, 6f, FaceSouth, houseWoman);
        Sentry("q.armoury.1", Armoury, 180.4f, 16.4f, FaceNorth, houseWoman);
        Stood("steward.1", Mess, 191.4f, 8.8f, FaceWest, new GuardDef(GuardKind.Officer, [Post(Mess, 191.4f, 8.8f, FaceWest)]), steward);
        Stood("steward.2", Mess, 199f, 16.4f, FaceWest, new GuardDef(GuardKind.Officer, [Post(Mess, 199f, 16.4f, FaceWest), Post(Mess, 203.4f, 7f, FaceWest)]), steward);
        Stood("steward.3", Mess, 203.6f, 12.6f, FaceWest, new GuardDef(GuardKind.Officer, [Post(Mess, 203.6f, 12.6f, FaceWest)]), steward);
        Sentry("q.mess.1", FarPlatforms[2], CarStops[2] + 2.6f, RailZ0 - 2.1f, FaceSouth, house);
        Stood(CardHolders[2], Cinema, 214.6f, 14f, FaceSouth, new GuardDef(GuardKind.Officer, [Post(Cinema, 214.6f, 14f, FaceSouth)], Carries: CardLevel.Red), house);
        Sentry("q.cinema.1", Cinema, 212f, 16.2f, FaceSouth, house);
        Sentry("q.cinema.2", Cinema, 218.4f, 10.8f, FaceSouth, houseWoman);
        Sentry("q.landing.1", Landing, 227.4f, 7f, FaceWest, house);

        // The parties, in pairs (Gavin, 25 Dec 2026: "maybe pairs would make more sense"): nowhere until
        // they set out (BuildMission), then they appear a room or two ahead and come for you.
        Party(PartyTubes, TubeEast, worker, (68.6f, 4.6f), (69.4f, 6.9f));
        Party(PartyWorks, Control, worker, (123.4f, 20.6f), (125.6f, 22f));
        Party(PartyControl, WorksEast, worker, (145f, 10.2f), (146.6f, 12.8f));
        Party(PartyQuarters, Landing, house, (225.4f, 5.6f), (228.2f, 12.4f));

        // Each stretch's key to its technicians' padlock, on one of its people: it lies where he falls.
        for (int stretch = 0; stretch < KeyHolders.Count; stretch++)
        {
            b.Carried(CellKeys[stretch == 0 ? 0 : stretch == 1 ? 1 : 3], KeyHolders[stretch], ItemKind.Key);
        }

        // The technicians: each locked into a side room, on their knees, until somebody lets them up.
        (float X, float Z, float Yaw, string Outfit)[] held = [(15.75f, 24.8f, FaceNorth, "technician"), (127f, 30.2f, FaceNorth, "technician_woman"), (131.6f, 4.4f, FaceWest, "technician"), (167f, 16.2f, FaceNorth, "technician_woman")];
        for (int i = 0; i < Technicians.Count; i++)
        {
            b.Person(Technicians[i], Cells[i], new Vector3(held[i].X, FloorY, held[i].Z), held[i].Yaw, held[i].Outfit, FigureRole.Hostage, follows: false);
        }

        // Corvane. In his car he only talks, and is nobody's target: his glass stops a round. In the
        // dining room he is held out of the level until the car has stopped (GameSim.Duel.cs).
        // (R36: one man, not two. He rides at his glass, gets out at his own platform as the cars come
        // in, and walks into the dining room ahead of you. There used to be a figure in the car who was
        // gone when it stopped and a guard on a gallery who was there when it had.)
        b.Guard(Corvane, RideOther, new Vector3(CorvaneRidesAt.X, FloorY, CorvaneRidesAt.Y), FaceNorth, new GuardDef(GuardKind.Officer, Wave: CorvaneWave, Hidden: true), "corvane");

        // His house guard, for the fight in rounds: nowhere until their round begins, then out of the
        // servants' passages by the baize doors, or off his car and in by his own door behind you.
        // A pair a round on Agent; more as the clearance rises (BuildMission).
        const float northWay = DiningZ0 - 1.35f, southWay = DiningZ1 + 1.35f;
        Helpers(RoundWaves[0], ServiceWay("n"), house, (285.6f, northWay));
        Helpers(RoundWaves[0], ServiceWay("s"), houseWoman, (285.6f, southWay));
        Helpers(RoundWaves[1], RideOther, house, (243f, OtherZ0 + 2.2f), (246.6f, OtherZ0 + 2.2f));
        Helpers(RoundWaves[2], ServiceWay("n"), houseWoman, (286.8f, northWay));
        Helpers(RoundWaves[2], ServiceWay("s"), house, (286.8f, southWay));
        Helpers(SecondRoundWaveCovert, ServiceWay("n"), house, (288f, northWay));
        Helpers(LastRoundWaveSecret, RideOther, houseWoman, (244.8f, OtherZ0 + 2.6f));
        Helpers(LastRoundWaveCovert, ServiceBack, house, (290.7f, 11f));

        void Helpers(int wave, string room, string outfit, params (float X, float Z)[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Stood($"round.{wave}.{room}.{i + 1}", room, at[i].X, at[i].Z, FaceWest, new GuardDef(Wave: wave, Hidden: true), outfit);
            }
        }

        // Where he fights from. A gallery's box: at the balustrade to fire, back against the wall to
        // wait and to move. An aisle's arch: inside the jamb to fire, along behind the wall to wait.
        (string Box, int Part, float X)[] boxes = [("w", 0, 265.1f), ("m", 2, 272.1f), ("e", 4, 280.5f)];
        (string Arch, float FireX, float BackX)[] arches = [("w", 269.4f, 271.4f), ("e", 274.8f, 272.8f)];
        foreach ((string side, string gallery, string aisle, float edge, float away) in new[] { ("n", GalleryNorth, AisleNorth, DiningZ0, -1f), ("s", GallerySouth, AisleSouth, DiningZ1, 1f) })
        {
            float yaw = away < 0f ? FaceSouth : FaceNorth;
            foreach ((string box, int part, float x) in boxes)
            {
                b.Pad($"duel.gallery.{side}.{box}", GalleryPart(gallery, part), new Vector3(x, GalleryY, edge + away * BoxStandsBack), yaw);
                b.Pad($"duel.gallery.{side}.{box}.back", GalleryPart(gallery, part), new Vector3(x, GalleryY, edge + away * BoxWaitsBack), yaw);
            }

            foreach ((string arch, float fireX, float backX) in arches)
            {
                b.Pad($"duel.arch.{side}.{arch}", aisle, new Vector3(fireX, FloorY, edge + away * ArchStandsBack), yaw);
                b.Pad($"duel.arch.{side}.{arch}.back", aisle, new Vector3(backX, FloorY, edge + away * ArchWaitsBack), yaw);
            }

            b.Pad($"duel.way.{side}", ServiceWay(side), new Vector3(287.4f, FloorY, edge + away * 1.35f), FaceWest);
        }

        // Round the back of the lift: the way from one side to the other, and the way out if he is let go.
        b.Pad("duel.way.back", ServiceBack, new Vector3(290.4f, FloorY, 8f), FaceNorth);
        b.Pad(CorvaneLeavesBy, ServiceBack, new Vector3(290.4f, FloorY, 9.6f), FaceSouth);

        // You start in the corner of the room behind the back door, out of the line of its doorway: the
        // two on the first ledge look straight down it now and then, and should not have you for nothing.
        b.Pad(StartPad, BackDoor, new Vector3(StartAt.X, FloorY, StartAt.Y), FaceEast + 28f);
        b.Pad(HalcyonRig.StartPad, BackDoor, new Vector3(StartAt.X, FloorY, StartAt.Y), FaceEast + 28f);

        // The bays that start part-way along.
        b.Pad("bay." + StageBays[0], WorksLobby, new Vector3(79f, FloorY, 6.4f), FaceEast);
        b.Pad("bay." + StageBays[1], QuartersLobby, new Vector3(158.6f, FloorY, 11.5f), FaceEast);
        b.Pad("bay." + StageBays[2], RideCar, new Vector3(242.4f, FloorY, 9f), FaceEast);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Lair")
    {
        Place = "Under the volcano",
        When = "0340 hours. The back door is down",
        Briefing =
        [
            "You are inside the mountain. From the back door there is one way through it, beside their monorail: the lava tubes, the works, and where they live. Beyond those a car crosses the crater to Varrick's dining room.",
            "Corvane is his dinner guest. He will want to talk first. He always did. Go through him to the lift, and the lift goes down to the missile.",
        ],
        Notes =
        [
            new DossierNote("hask", "Each stretch ends at a blast door, and the men on it open it for each other. The works car runs the line whether you are on it or not, and there is lava where the floor stops. As for Lukas: I taught him the same things I taught you. I am sorry for that now. H."),
            new DossierNote("marsh", "Edmund wrote to him once. I posted it myself, to a hotel in Vienna, and I have always wondered whether it was read. If you find it, do not open it either. O."),
            new DossierNote("quill", "A Krieg, a Halden, a Harrow, four grenades, and four charges on a long clock, for pumps if you are asked. And the tie clip. It opens one blast door you have no card for, blue or amber, once: face the reader and use it. It will not shift the red one. Pemberton wore the prototype to a wedding. I'd stand further back than you're thinking."),
        ],
        NoOrder = true,
        Loadout = [new LoadoutItem("krieg"), new LoadoutItem("halden_s"), new LoadoutItem("harrow12"), new LoadoutItem("grenade", 4)],
        Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesIssued)],

        // The tubes are drawn lighter than they were so that they can be seen (R34); to the garrison's
        // eyes they are as dark as before. Without this the light alone cost the average bot the walk.
        Senses = new SensesDef { DarkBelow = SeenDarkBelow, LitAbove = SeenLitAbove },
        SafeRooms = [.. WaysOut],
        NearestSafeRoom = true,
        Bypass = new BypassDef("TIE CLIP") { Uses = 1, Upto = CardLevel.Amber, Hint = ClipHint, SetMessage = ClipSet, DoneMessage = ClipDone, RefusedMessage = ClipRefused },
        Ride = new RideDef(RideCar, CarDoorIn, CarDoorOut)
        {
            Y = FloorY, Seconds = RideSeconds, RampSeconds = RideRampSeconds, Speaker = CorvaneRiding, Lines = [.. Offer], ShotLine = OfferShot,
            StartMessage = RideStarts, ArriveMessage = RideEnds,

            // R36: you are turned to him while he speaks; and he is not gone when the car stops (the duel has him).
            FacesSpeaker = true, SpeakerStays = true,
        },
        Duel = new DuelDef(Corvane)
        {
            Rooms = [Dining, AisleNorth, AisleSouth, "stair.n.foot", "stair.s.foot"],
            Covers = [.. CorvaneCovers], Backs = [.. CorvaneBacks], Ways = [.. CorvaneWays], Open = [Dining, "stair.n.foot", "stair.s.foot"],
            HealthScale = CorvaneHealthScale, BeginLine = DuelBegins, BeatenLine = DuelBeaten, SparedLine = DuelSpared, LeavesBy = CorvaneLeavesBy,

            // R36: he walks in ahead of you, and the fight is in three rounds.
            EntersBy = CorvaneEntersBy, EnterLeadSeconds = CorvaneLeadSeconds,
            StandPerReaction = CorvaneStandPerReaction, AwaySeconds = CorvaneAwaySeconds,
            Rounds =
            [
                new DuelRoundDef(RoundCalls[0]) { Waves = [new DuelWaveDef(RoundWaves[0])] },
                new DuelRoundDef(RoundCalls[1]) { Waves = [new DuelWaveDef(RoundWaves[1]), new DuelWaveDef(SecondRoundWaveCovert, "covert")] },
                new DuelRoundDef(RoundCalls[2]) { Waves = [new DuelWaveDef(RoundWaves[2]), new DuelWaveDef(LastRoundWaveSecret, "secret"), new DuelWaveDef(LastRoundWaveCovert, "covert")] },
            ],
            OutMessage = CorvaneOut, AwayMessage = CorvaneBack, RoundLostMessage = CorvaneRoundLost,
        },

        // The lift is on his word: it does not answer until he is beaten.
        Unlocks = [new UnlockDef("corvane", LiftDoor, FloorY + 1f) { Message = LiftOpens }],

        // A first guess: fourteen minutes for someone who fights the whole way.
        TargetSeconds = 840f,
        Parties =
        [
            new PartyDef(PartyTubes) { Box = [12f, 12f, 38f, 22f], Call = "MORE OF THEM, FROM THE PLATFORM" },
            new PartyDef(PartyWorks) { Box = [86f, 4f, 106f, 24f], Call = "MORE OF THEM, OUT OF THE CONTROL ROOM" },
            new PartyDef(PartyControl) { Box = [121f, 6f, 140f, 24f], Call = "MORE OF THEM, DOWN THE CORRIDOR" },
            new PartyDef(PartyQuarters) { Box = [187f, 4.3f, 206f, 21f], Call = "THE HOUSE GUARD ARE COMING THROUGH THE CINEMA" },
        ],
        Cues =
        [
            new RadioCueDef("You are in. The monorail runs beside you. Be off the rail when the car comes.") { Rooms = [TubeWest] },
            new RadioCueDef("Lava under those slabs. One step off the side and that is that.") { Rooms = [SlabWest] },
            new RadioCueDef("A blast door. It wants a blue card, and somebody on this stretch has one.") { Box = [66f, RailZ1, BlueX, 8f] },
            new RadioCueDef("The works. Their reactor pumps are in a pit under this floor.") { Rooms = [PumpHall] },
            new RadioCueDef("Living quarters. The stewards carry pistols. The red card is the one you want.") { Rooms = [QuartersLobby] },
            new RadioCueDef("That car crosses the crater to his dining room. Corvane will be at the far end of it.") { Rooms = [RidePlatform] },
        ],
        Objectives =
        [
            new ObjectiveDef("red", ObjectiveKind.Open, "Find a red card and open the way to the monorail") { Targets = [RedReader], Radio = "That is the platform. Get into the car." },
            new ObjectiveDef("technicians", ObjectiveKind.Rescue, "Free the four launch technicians") { From = "secret", Radio = "All four are out. Nobody is left who can launch it for him." },
            new ObjectiveDef("pumps", ObjectiveKind.Use, "Plant a charge on each of the four reactor pumps") { Targets = [.. PumpCharges], From = "covert", Radio = "Four charges on four pumps. When this place goes, it will go properly." },
            new ObjectiveDef("corvane", ObjectiveKind.Duel, "Beat Corvane") { Targets = [Corvane], Radio = "It is done. What you do with him now is yours. The lift is behind him." },
            new ObjectiveDef("lift", ObjectiveKind.Escape, "Take the lift down to the silo") { Targets = [Lift] },
        ],

        // Nobody walks through a mountain full of them unseen or without a shot. (No alarm rings here at all.)
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
    };
}
