using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do under the house, what is worked to do it, and what is said about it.
public static partial class Underworks
{
    /// <summary>The server the copier goes on, and what comes off it.</summary>
    public const string Server = "server.spot", Plans = "underworks.airport_plans";

    /// <summary>The hidden evidence: the list of who has a bed down here.</summary>
    public const string BedList = "underworks.bed_list";

    /// <summary>The two relays, one in each half.</summary>
    public static IReadOnlyList<string> Relays { get; } = ["relay.upper", "relay.lower"];

    /// <summary>Where along the rows of racks the copier goes.</summary>
    public static readonly Vector3 ServerAt = new(262f, LowerY + 1.1f, 66f);

    /// <summary>
    /// How long people talk before the fight begins, in seconds, which is as long as what is said takes; and how far into the
    /// handler's line it is cut off, which is as its last word ends.
    /// </summary>
    public const float SceneSeconds = 18.6f, CutOffSeconds = 3.7f;

    /// <summary>How far into each of Stroud's first two lines of the scene the next is begun: as its last word ends.</summary>
    private const float JeerSeconds = 5.8f, BoastSeconds = 4.8f;

    /// <summary>
    /// Seconds from Sparrow's going: to the door in the rock starting to move, to Quill on it, to Hask, and to the soonest Sparrow
    /// is heard again. Each comes on the heels of the one before, and the door is wide enough to go through as Hask gets going, so that the
    /// last of them is heard in the corridor (the second review: it used to be the ladder, and Hask was lost altogether).
    /// </summary>
    public const float DoorSeconds = 1.6f, DoorTalkSeconds = 2.6f, RecallSeconds = 9.6f, ShoulderSeconds = 17.7f;

    /// <summary>How long the rock takes to slide all the way: slowly, as a thing its size would. A first guess.</summary>
    public const float SecretSlideSeconds = 13f;

    /// <summary>Seconds from the plans being taken to the ready room opening, and to the arena: long enough for what they are, and for the voice in the ready room, to be heard. First guesses.</summary>
    public const float ReadyDoorSeconds = 8f, ArenaDoorSeconds = 17.5f;

    /// <summary>How long the plans take to copy, and how far into it men come from the planning room, and then from the room behind the racks, in seconds (Gavin, 29 Dec 2026).</summary>
    public const float CopySeconds = 30f, CopyFirstSeconds = 10f, CopySecondSeconds = 20f;

    /// <summary>Seconds until there is another gun where one was taken from in the arena. A first guess.</summary>
    public const float SpareGunSeconds = 25f;

    /// <summary>The light under which somebody down here is hidden, and over which they are plain to see: both under what the darkest cave has.</summary>
    public const float SeenDarkBelow = 0.02f, SeenLitAbove = 0.09f;

    /// <summary>How well they shoot here, against the usual: it makes up for the four vests that were taken out, so that Secret Agent stays as hard as Gavin found it. By bots, not yet played.</summary>
    public const float GuardsAimScale = 0.43f;

    /// <summary>What the fight is made of: how many guards Sparrow is worth, and how seldom one of Sparrow's shots is meant to land. First guesses.</summary>
    public const float SparrowHealthScale = 1.3f, SparrowHitScale = 0.05f, SparrowOutAfterSeconds = 9f;

    private const string PlansFound = "Eaglet, this is bad. Very bad. Their next target is an airport.";

    private static void BuildDevices(LevelBuilder b)
    {
        b.Device(new DeviceDef { Id = CellLock, Room = CellBlock, Position = new Vector3(125.5f, UpperY + 1.2f, 23.03f), Kind = DeviceKind.KeyLock, Key = CellKey, Door = CellDoor, ShotOpens = true });
        b.Device(new DeviceDef { Id = Relays[0], Room = RelayRoom, Position = new Vector3(49.98f, UpperY + 1.3f, 26f), Kind = DeviceKind.BreakerBox, Bare = true, Needed = false });
        b.Device(new DeviceDef { Id = Relays[1], Room = RelayTwoRoom, Position = new Vector3(230f, LowerY + 1.3f, 48.98f), Kind = DeviceKind.BreakerBox, Bare = true, Needed = false });
        b.Device(new DeviceDef { Id = "server.reader", Room = GreatFar, Position = new Vector3(223.97f, LowerY + 1.3f, 67.5f), Kind = DeviceKind.CardReader, Card = CardLevel.Amber, Door = ServerBlockDoor, Needed = true, Armoured = true });
        b.Device(new DeviceDef { Id = Server, Room = Servers, Position = ServerAt, Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Plans, CopySeconds = CopySeconds, Needed = true, Armoured = true });

        b.Item(BedList, Bunks, new Vector3(73.4f, UpperY + 0.84f, 3.7f), ItemKind.Quest);

        // The only vest there is, about half way: there were five, and that was too many (Gavin, 29 Dec 2026).
        b.Item("guardroom.vest", GuardRoom, new Vector3(131f, UpperY, 34.2f), ItemKind.Armour);
        b.Weapon("guardroom.rifle", GuardRoom, new Vector3(122.4f, UpperY + 0.8f, 34.4f), "kolt_varga_74");
        b.Weapon("lobby.krieg", Lobby, new Vector3(225.4f, LowerY, 73.2f), "krieg");

        // Before Sparrow, as there is no going back to anything: more than enough to shoot (Gavin, 29 Dec 2026).
        b.Weapon("ready.rifle", Ready, new Vector3(274.4f, LowerY + 0.95f, 60.9f), "kolt_varga_74");
        b.Weapon("ready.krieg", Ready, new Vector3(276f, LowerY + 0.95f, 60.9f), "krieg");

        // And one at either end of our side of the arena, with another after it: a poor shot ran dry in the third round, and could then neither win nor lose.
        b.Add(new ItemDef("arena.rifle", ArenaNear, new Vector3(281f, LowerY, 54.4f), ItemKind.Weapon, Weapon: "kolt_varga_74") { BackAfterSeconds = SpareGunSeconds });
        b.Add(new ItemDef("arena.krieg", ArenaNear, new Vector3(281.4f, LowerY, 84f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });
    }

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    private static RadioCueDef Voice(string line) => new(line) { Voice = Chambers.StroudVoice, Caption = "VOICE" };

    /// <summary>Whoever it is, on our own channel, through something that makes it nobody's voice.</summary>
    private static RadioCueDef Warped(string line, string caption) => new(line) { Voice = SparrowRadio, Caption = caption };

    /// <summary>The name of the voice Sparrow has over the radio.</summary>
    public const string SparrowRadio = "spr";

    private static RadioCueDef[] Cues =>
    [
        Hask("That stair is a good deal newer than the house. Go carefully.") with { Rooms = [Landing], NotBefore = 0.5f },
        Voice("Attention, everyone. Our little bird has come down the stairs.") with { Rooms = [Entry], CutsIn = true },
        Voice("Do give our special guest the reception they deserve.") with { Rooms = [Entry, FirstWest, FirstEast, HallNorth] },
        Quill("Beds, all made, and lockers numbered up to four hundred. One doesn't do that for a weekend.") with { Rooms = [Bunks] },
        Quill("That is one of their relays. Switch it off, or shoot it. It won't mind which.") with { Rooms = [RelayRoom, RelayTwoRoom] },
        Hask("A kitchen garden, under a hill. They aren't hiding down here. They are moving in.") with { Rooms = [Growing] },
        Quill("Well, that was rather dramatic. Surely they could just rappel over solid ground.") with { WhenFallen = true, AfterSeconds = 3f },
        Hask("Cells. The people who built this place never went home from it.") with { Rooms = [CellBlock] },
        Quill("Air, water and light for ten years. Somebody has paid for this, and for more than one.") with { Rooms = [Generators] },
        Hask("That's the Meridian's money. Shelters for them. I should like to know what from.") with { Rooms = [Tunnel, GreatNear, GreatWest] },
        Voice("Still with us? How very tiring for everybody.") with { Rooms = [GreatIsland] },
        Quill("The one with all the lights on. Put the copier on it, and stay by it as if it were toast.") with { Rooms = [Servers], UnlessTaken = Plans },
        Quill("An airliner, stolen in the air, with everybody still in it. I shall never be rude about the food again.") with { WhenDone = "plans", AfterSeconds = 1f },
        Warped("That is far enough. You go no further than this.", "UNKNOWN") with { Rooms = [Ready], CutsIn = true },

        // The scene, a line on the heels of a line. Hask is cut off half way through a sentence, by somebody who finishes it for him.
        Hask("Wait... that's... Sparrow! Why would Sparrow be") with { Rooms = [ArenaNear], CutsIn = true },
        Voice("... working for Meridian? You really should pay your agents better these days.") with { Rooms = [ArenaNear], CutsIn = true, IntoLineBefore = CutOffSeconds },
        Voice("It wasn't even a challenge to show your best the light.") with { Rooms = [ArenaNear], CutsIn = true, IntoLineBefore = JeerSeconds },
        Voice("Sparrow, dispatch this nuisance.") with { Rooms = [ArenaNear], CutsIn = true, IntoLineBefore = BoastSeconds },

        Quill("Erm... I didn't do that. Nor did Pemberton, he assures me. Something odd is going on here...") with { WhenDone = "sparrow", AfterSeconds = DoorTalkSeconds },
        Hask("Eaglet, get out of there. We need you in the field now more than ever, if Sparrow's one of them.") with { WhenDone = "sparrow", AfterSeconds = RecallSeconds, CutsIn = true },
        Warped("You drop your left shoulder when you shoot.", "SPARROW") with { Rooms = [$"{Hidden}.up.2", $"{Hidden}.up.3", $"{Hidden}.up.4", Shaft], OnlyAfter = "sparrow", AfterSeconds = ShoulderSeconds, CutsIn = true },

        new RadioCueDef("FOUR HUNDRED NAMES, AND NOBODY YOU WOULD MISS") { Rooms = [Bunks], WhenTaken = BedList, Seen = true },

        // Said by the objectives when they are done. Listed for whose voice and name they have.
        Quill(PlansFound),
        .. ((string[])[RelaysOff, PrisonersOut]).Select(Hask),
    ];

    private const string RelaysOff = "Both relays. They will be shouting down corridors for a week.", PrisonersOut = "All three are up the stair and out. Well done.";

    private static MissionDef Mission() => new("Underworks")
    {
        Place = "Under the house",
        When = "0430 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "There is a stair beyond the long table, and it was not built for wine. The Meridian has spent a great deal of money beneath that house. I want to know on what.",
            "They will know you are there. Don't trouble to be quiet about it. Go through, find whatever they plan their work on, copy it, and get out at the other end.",
            "The voice from the table promised you one of their very best. I should take him at his word.",
        ],
        Notes =
        [
            new DossierNote("quill", "A Krieg, two grenades and two stuns. The copier wants thirty seconds on a machine and somebody to stand by it. If you meet a long drop, Mr Pemberton's advice is not to."),
            new DossierNote("marsh", "Three of the men who built it have been missed by their wives. If anybody down there is not in uniform, send them back the way you came. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("grenade", 2), new LoadoutItem("stun_grenade", 2), new LoadoutItem("knife")],
        Kit = [ItemKind.Copier],
        TargetSeconds = 1080f,
        SafeRooms = [Landing],

        // The gloom is for the eye: down here they know you are coming, and the dark between two lamps hides nobody from them.
        Senses = new SensesDef { DarkBelow = SeenDarkBelow, LitAbove = SeenLitAbove, AimScale = GuardsAimScale },
        RadioTakesTurns = true,

        // They were told you were coming before you were through the first door.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Parties =
        [
            new PartyDef(Welcome) { Box = [15f, -3f, 40f, 14f], Heights = [UpperY - 1f, UpperY + 1f] },
            new PartyDef(PumpParty) { Box = [158f, 57f, 174f, 78f], Call = "MORE OF THEM, FROM BEHIND" },
            new PartyDef(CopyFirst) { AfterPlanting = Server, AfterSeconds = CopyFirstSeconds, Call = "TWO OF THEM, FROM THE PLANNING ROOM" },
            new PartyDef(CopySecond) { AfterPlanting = Server, AfterSeconds = CopySecondSeconds, Call = "THE DOOR BEHIND THE RACKS" },
        ],
        Drops =
        [
            new DropDef(FirstRopes, [new DropLine("land.first.1", UpperY + 10.9f), new DropLine("land.first.2", UpperY + 10.9f)]) { Box = [41f, -5f, 56f, 18f], Message = "ROPES!" },
            new DropDef(RavineRopes, [Hangs("ravine.rope.1", UpperY + 13.9f, UpperY + 0.8f), Hangs("ravine.rope.2", UpperY + 13.9f, UpperY + 1.6f)]) { Box = [94.6f, 22f, 101f, 32f], Message = "THEY ARE HANGING OVER THE DROP" },
            new DropDef(RavineLate, [Hangs("ravine.rope.3", UpperY + 13.9f, UpperY + 1.8f), Hangs("ravine.rope.4", UpperY + 13.9f, UpperY + 0.6f)]) { Box = [111.6f, 18f, 118f, 36f] },
            new DropDef(GreatRopes, [Hangs("great.rope.1", LowerY + 19.9f, LowerY + 1.4f), Hangs("great.rope.2", LowerY + 19.9f, LowerY + 0.8f), Hangs("great.rope.3", LowerY + 19.9f, LowerY + 2.4f), Hangs("great.rope.4", LowerY + 19.9f, LowerY + 1.4f)])
            {
                Box = [200.6f, 57f, 208f, 75f], Message = "THEY ARE HANGING OVER THE DROP",
            },
            new DropDef(FarRopes, [new DropLine("land.far.1", LowerY + 13.9f), new DropLine("land.far.2", LowerY + 13.9f)]) { Box = [216.6f, 50f, 224f, 84f], Message = "ROPES, ON THE FAR SIDE" },
            ArenaRopes(SecondRound), ArenaRopes(ThirdRound),
        ],
        Duel = new DuelDef(Sparrow)
        {
            Rooms = [ArenaNear], Covers = SparrowCovers, Backs = SparrowBacks, Ways = SparrowWays, EntersBy = "sparrow.enters", EnterSpeed = 1.7f, SceneSeconds = SceneSeconds,
            PullsShots = true, Withdraws = true, HealthScale = SparrowHealthScale, HitScale = SparrowHitScale, OutAfterSeconds = SparrowOutAfterSeconds,
            BeginLine = "Sorry, kid. It's just business.", BeatenLine = "Stop him! He's getting away!",
            Rounds =
            [
                new DuelRoundDef("KEEP SHOOTING"),
                new DuelRoundDef("ROPES, ACROSS THE DROP") { Waves = [new DuelWaveDef(SecondRound)] },
                new DuelRoundDef("MORE ROPES") { Waves = [new DuelWaveDef(ThirdRound)] },
            ],
            RoundLostMessage = "SPARROW IS HIT",
        },
        Unlocks =
        [
            new UnlockDef("plans", ReadyDoor, LowerY) { AfterSeconds = ReadyDoorSeconds, Opens = true, Message = "THE FAR DOOR IS OPEN" },
            new UnlockDef("plans", ArenaDoor, LowerY) { AfterSeconds = ArenaDoorSeconds, Opens = true, Message = "THE LAST DOOR IS OPEN" },
            new UnlockDef("sparrow", SecretDoor, LowerY) { AfterSeconds = DoorSeconds, Opens = true, Message = "THE ROCK ON YOUR RIGHT IS OPENING" },
        ],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("plans", ObjectiveKind.Collect, "Copy the plans from their server") { Targets = [Plans], Radio = PlansFound },
            new ObjectiveDef("relays", ObjectiveKind.Disable, "Disable both communication relays") { Targets = [.. Relays], From = FromSecret, Radio = RelaysOff },
            new ObjectiveDef("prisoners", ObjectiveKind.Rescue, "Free all three prisoners") { Targets = [.. Prisoners], From = FromCovert, Radio = PrisonersOut },
            new ObjectiveDef("sparrow", ObjectiveKind.Duel, "Get past the best they have") { Targets = [Sparrow] },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get out") { Targets = [Light], After = "sparrow" },
        ],
    };

    /// <summary>A rope over a chasm, and the height whoever is on it stops at.</summary>
    private static DropLine Hangs(string over, float top, float at) => new(over, top) { HangsAtY = at };

    private static DropDef ArenaRopes(int wave) => new(wave, [new DropLine("arena.land.1", LowerY + 14.9f), new DropLine("arena.land.2", LowerY + 14.9f), new DropLine("arena.land.3", LowerY + 14.9f)]);
}
