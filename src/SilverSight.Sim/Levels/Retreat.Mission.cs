using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do, and every word that is said about it.
public static partial class Retreat
{
    /// <summary>
    /// How well they shoot, against the usual: a pistol, one vest, and a great many of them. The hardest clearance has no vest to
    /// miss and its own number. By bots, not yet played.
    /// </summary>
    public const float GuardsAimScale = 0.3f, HardestAimScale = 0.26f;

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    private static RadioCueDef Seen(string line) => new(line) { Seen = true };

    /// <summary>The voice of the wireless itself, and what it reads: weather, for places that are not on any chart.</summary>
    public const string ForecastVoice = "wireless";

    /// <summary>The call: Gavin's words, a little turned. What to do comes second and not last: they are on the beach by the third.</summary>
    public const string CallOne = "Sparrow... can you hear me? I am so sorry.",
        CallTwo = "The Meridian is inbound. Get back to the cabin, and arm yourself.",
        CallThree = "Be ready to defend it. I did promise you a fortnight.";

    /// <summary>What Hask says in your ear, with six guns on you: Gavin's idea of the whole of Act Two, a breath at a time.</summary>
    public static IReadOnlyList<string> InYourEar { get; } =
        ["Say yes, Sparrow. We trained for this one.", "Operation Shadow Sparrow begins now. I shall be the only one who knows.", "See you on the other side."];

    private static RadioCueDef[] Cues =>
    [
        Seen("A few years ago") with { Rooms = [Living], NotBefore = 1f },
        Seen("LOCKED. QUILL SAID A FORTNIGHT, AND HE MEANT IT") with { Box = [71f, 45f, 72.2f, 48f], UnlessDone = "sit" },
        new RadioCueDef("Lighthouse Bank, Mercy, North Mercy. South-west, four or five. Fair. Good.") { WhenDone = "wireless", AfterSeconds = 3f, UnlessDone = "sit", Voice = ForecastVoice, Caption = "WIRELESS" },
        Hask(CallOne) with { WhenDone = "sit", CutsIn = true },
        Hask(CallTwo) with { OnlyAfter = "sit", Box = [-10f, -10f, LandX, LandZ + 10f], AfterSeconds = 1f },
        Hask(CallThree) with { OnlyAfter = "sit", Box = [-10f, -10f, LandX, LandZ + 10f], AfterSeconds = 2f, UnlessDone = "armed" },
        Quill("I've let the cupboard go. And the back gate. Do run.") with { OnlyAfter = "sit", Box = [30f, 0f, 84f, LandZ], UnlessDone = "armed" },
        Quill("There's a parcel. Two coconuts. Please don't open them.") with { Rooms = [GunRoom] },
        Quill("You throw them, and look the other way. Pemberton would like a postcard.") with { Rooms = [GunRoom], AfterSeconds = 1f },
        Hask("We keep a house behind the big waterfall. Get to it, and I can get you off.") with { WhenDone = "armed", AfterSeconds = 2f },
        Hask("That's another helicopter. In front of you, this time.") with { WhenHelicopter = OverTrack },
        Quill("Those parcels on their table are charges. I should take them. Somebody will only leave them lying about.") with { Box = [102f, 14f, 114f, 30f], UnlessTaken = Charges[0], UnlessDone = "boats" },
        Hask("That cove is how they came in. I'd be happier if it weren't how they left.") with { Box = [146f, 28f, 176f, 60f], UnlessDone = "boats" },
        Quill("It's a perfectly good bridge. I wouldn't jump on it.") with { Box = [186f, 26f, RavineX0, 60f] },
        Hask("You're... faint. Up the path on your left. Something there is sitting on us.") with { Box = [264f, 44f, 282f, 62f], UnlessDone = "mast" },
        Hask("And there's the third. They do like you.") with { WhenHelicopter = OverStream },
        Hask("Behind the water. There's a steel door. They'll be glad to see you.") with { Box = [332f, 22f, BehindX, 62f] },
        Hask("Nobody answered that door. Go gently.") with { Rooms = [Lobby] },
        Hask("They have made themselves at home. Do see them out.") with { Rooms = [Mess] },
        Seen("THE HOUSE LOG. THE LAST ENTRY IS NOT IN THE KEEPER'S HAND") with { WhenTaken = HouseLog },
        Seen("AN ORDER TO LAND. IT WAS WRITTEN BEFORE YOU PACKED") with { WhenTaken = LandingOrder },

        // Said by the objectives as they are done. Listed for whose voice and name they have.
        Hask(BoatsDone), Hask(MastDone), Hask(StaffDone), .. InYourEar.Select(Hask),
    ];

    private const string BoatsDone = "Both of them. That will be a long swim.", MastDone = "Oh, that's better. I can hear myself think.", StaffDone = "All three? Thank you, Sparrow. Tell them to bolt the door.";

    /// <summary>
    /// What is said in the long room. Gavin's scene and his words, tightened; times from your coming in, from how long the clips are.
    /// </summary>
    private static TakenLine[] Proposition =>
    [
        // The first thing said, out of the dark, by the one who says nothing else.
        new(2.2f, "Good evening.") { Who = Behind },
        new(4f, "The infamous Sparrow. Do put that down."),
        new(8.3f, "You have been a considerable nuisance to us, and we have enjoyed watching it."),
        new(14.1f, "ON THE OTHER MAN'S CUFFLINK: A CIRCLE, CUT BY ONE LINE") { Seen = true },
        // Two seconds with nothing said, to read that in: it would stay up under his next words, but nobody would look down.
        new(16.3f, "I have a proposition. Work for us."),
        new(20.1f, "Your agency's days are numbered. We reach deeper, and wider, than it could ever fathom."),
        new(28.2f, "I appreciate that there is a certain... pressure... upon your decision."),
        new(33.8f, InYourEar[0]) { InEar = true },
        new(38.8f, InYourEar[1]) { InEar = true },
        new(46.2f, InYourEar[2]) { InEar = true },
        new(49.1f, "Do we have a deal?"),
    ];

    private static TakenDef Offered => new(Hall, Talker, Proposition)
    {
        Door = HallDoor,
        Stand = Stand,
        LooksAt = new Vector3(Stand.X + 1.6f, HouseY + 1.34f, Stand.Y),
        HoldsSeconds = 2.6f,
        Cast = Cast,
        Offer = new OfferDef(Talker, 50.9f)
        {
            Prompt = "HOLD TO SHAKE HIS HAND",
            Waiting = "I can wait. I am not sure that they can.",
            Arm = OwnArm,
            ArmFrom = new Vector3(-0.25f, -0.55f, 0.1f),
            Then =
            [
                new(1.4f, "Excellent. Welcome to the Meridian, Sparrow."),
                new(7f, "We have so much to show you."),
            ],
            EndSeconds = 10.4f,
        },
    };

    private static MissionDef Mission() => new("Retreat")
    {
        Place = "An island, on leave",
        When = "A few years ago. 1640 hours",
        Agent = "SPARROW",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "This is not an order. It is a fortnight's leave, and it is overdue. There is a cabin, a beach, and a wireless that picks up a dance band if the wind is right.",
            "Sit down, Sparrow. Look at the sea. Nobody knows where you are but us.",
        ],
        Notes =
        [
            new DossierNote("quill", "The gun cupboard is locked and I have the key. So is the back gate. You are on holiday. There is a parcel in the cupboard for when you aren't."),
            new DossierNote("marsh", "I have told the switchboard you are at the dentist. Do bring me a shell. O."),
        ],
        StartsUnarmed = true,
        TargetSeconds = 900f,
        RadioTakesTurns = true,
        FreedTakeTurns = true,
        FullMusicFrom = "sit",
        EndStamp = "SHADOW SPARROW",
        Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },

        // Three helicopters come to look for you, and nobody crosses an island of them with a pistol and kills nobody.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
        Drops = Drops,
        Taken = Offered,
        Wireless = new WirelessDef("wireless", "sit", WirelessAt),
        Cues = Cues,
        Unlocks =
        [
            new UnlockDef("sit", GunDoor, ShelfY),
            new UnlockDef("armed", BackGate, ShelfY) { Message = "THE BACK GATE IS OPEN" },
            new UnlockDef("house", MessDoor, HouseY) { WhenOnlyLeavingIsLeft = true },
        ],
        Objectives =
        [
            new ObjectiveDef("wireless", ObjectiveKind.Use, "Go down to the beach and switch on the wireless") { Targets = [Wireless] },
            new ObjectiveDef("sit", ObjectiveKind.Collect, "Sit down. You are on holiday") { Targets = [TheCall], After = "wireless" },
            new ObjectiveDef("armed", ObjectiveKind.Collect, "Get back to the cabin and arm yourself") { Targets = [OwnPistol], After = "sit" },
            new ObjectiveDef("boats", ObjectiveKind.Destroy, "Blow up their two landing boats") { Targets = [.. Boats], From = FromSecret, After = "armed", Radio = BoatsDone },
            new ObjectiveDef("mast", ObjectiveKind.Destroy, "Bring down the mast that is jamming the radio") { Targets = [Mast], From = FromCovert, After = "armed", Radio = MastDone },
            new ObjectiveDef("house", ObjectiveKind.Reach, "Get to the safe house behind the great waterfall") { Targets = [Lobby], After = "armed" },
            new ObjectiveDef("staff", ObjectiveKind.Rescue, "Free the people who keep the house") { After = "house", Radio = StaffDone },
            new ObjectiveDef("hall", ObjectiveKind.Taken, "Find out who is in the long room") { Targets = [Hall], After = "house" },
        ],
    };
}
