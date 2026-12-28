using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 section 2), what is worked to do it, and what is said.
public static partial class Subway
{
    /// <summary>The loose panel of tiles in the lost station, and the bell by a wall with no door in it.</summary>
    public const string Tiles = "lost.tiles", Bell = "quill.bell";

    /// <summary>The search party's map of where they have looked.</summary>
    public const string SearchMap = "subway.search_map";

    /// <summary>The hidden evidence: a drawing of Quill's own bench, made from inside the Registry.</summary>
    public const string BenchDrawing = "subway.drawing_of_a_bench";

    /// <summary>Seconds of holding Use on the signal switch and the tiles. First guesses.</summary>
    public const float SwitchSeconds = 3f, TilesSeconds = 2f;

    /// <summary>
    /// How long Quill's eleven locks take, from the bell to the door opening, in seconds (Gavin: "a short fight,
    /// about 45 s"); and how long the inner door takes after
    /// the player is in, which is as long as what is said through it.
    /// </summary>
    public const float LocksSeconds = 45f, InnerSeconds = 7f;

    private static void BuildDevices(LevelBuilder b)
    {
        Works(Signals, SignalCabin, new Vector3(98.06f, CabinY + 1.3f, 10f), SwitchSeconds, "RESTORE THE SIGNALS", "ON", "THE SIGNALS ARE WORKING");
        Works(Tiles, LostSouth, new Vector3(206.2f, PlatformY + 1.3f, 32.95f), TilesSeconds, "PRISE THE TILES", "OPEN", "THERE IS A WAY BEHIND THE TILES", SearchMap, "HOLLOW TILES. THEIR MAP MAY SAY WHY");
        Works(Bell, DoorHall, new Vector3(180.06f, PlatformY + 1.4f, 48.4f), 0.5f, "RING THE BELL", "RUNG", string.Empty);
        b.Item(SearchMap, MapRoom, new Vector3(103f, PlatformY + 0.92f, 9.4f), ItemKind.Quest);
        b.Item(BenchDrawing, LostSouth, new Vector3(186.8f, PlatformY + 0.88f, 31f), ItemKind.Quest);
        b.Item("first.vest", Landing, new Vector3(16.2f, PlatformY, 9.6f), ItemKind.Armour);
        b.Item("maps.vest", MapRoom, new Vector3(98.7f, PlatformY, 11.8f), ItemKind.Armour);
        b.Item("cabin.vest", SignalCabin, new Vector3(99.4f, CabinY, 7.4f), ItemKind.Armour);
        b.Item("shelter.vest", Bunks, new Vector3(209.8f, PlatformY, 55.8f), ItemKind.Armour);
        b.Weapon("lost.krieg", LostSouth, new Vector3(179.6f, PlatformY + 1.02f, 31.6f), "krieg");
        b.Weapon("shelter.harrow", Bunks, new Vector3(199.2f, PlatformY + 0.88f, 55.4f), "harrow12");

        void Works(string id, string room, Vector3 at, float seconds, string prompt, string state, string done, string? wants = null, string lacking = "") => b.Device(new DeviceDef
        {
            Id = id, Room = room, Position = at, Kind = DeviceKind.Recorder, UseSeconds = seconds, Needed = true, Armoured = true, Bare = true, Says = new DeviceWords(prompt, state, done), Wants = wants, WantsPrompt = lacking,
        });
    }

    private static readonly RadioCueDef[] Cues =
    [
        new("Quill has gone to ground under you. The Meridian think so too. Get there first.") { Rooms = [Street, TicketHall], NotBefore = 2.5f },
        new("Trains still run through. Let one go by, then off the far end of the platform.") { Rooms = [First] },
        new("White paint means a nook. When you feel the wind, be in one.") { Rooms = [NorthRun] },
        new("They have the staff rooms. Somebody in there is marking a map.") { Rooms = [JunctionNorth], UnlessTaken = SearchMap },
        new("The signals are still dark. The cabin is up the ladder, by the map.") { Rooms = [JunctionSouth], UnlessDone = "signals" },
        new("Live rail on this line, down the far side. Jump it, or go round.") { Rooms = [JunctionSouth] },
        new("They run faster here. There's a siding halfway. They can't reach you there.") { Rooms = [SouthRun] },
        new("Shut for fifty years, and on no map. Look for hollow tiles, at the far end.") { Rooms = [LostNorth, LostSouth], UnlessDone = "tiles" },
        new("Is that kettle warm? Then we have the right tunnel.") { Rooms = [Bunks], UnlessDone = "bell" },
        new("A wall with a doorbell. That's Quill. Ring it, and get behind something.") { Rooms = [DoorHall], UnlessDone = "bell" },
        Door("One moment! There are eleven locks.", 0.5f),
        Door("That's three. Mind the vents, they come straight down.", 11f),
        Door("Six. Is somebody shooting? Do tell them I'm out.", 21f),
        Door("Nine. Pemberton, hold the lamp still.", 32f),
        Door("In, in, in! Wipe your feet.", LocksSeconds + 0.2f),
        new("I wasn't hiding from them, you know. I was hiding from whoever gave them the plans of the house.") { Rooms = [Lobby], Voice = Raid.QuillVoice, Caption = "QUILL", CutsIn = true },
    ];

    /// <summary>Quill, through a wall: so long after the bell.</summary>
    private static RadioCueDef Door(string line, float seconds) => new(line) { WhenDone = "bell", AfterSeconds = seconds, Voice = Raid.QuillVoice, Caption = "QUILL", CutsIn = true };

    private static MissionDef Mission() => new("Subway")
    {
        Place = "Under the city",
        When = "0115 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "Nobody has heard from Quill since the night of the vault. We know which station the last parcel was posted from. It has been shut for years. The trains still go through it.",
            "The Meridian have had men down there for two days, dressed as track workers. They are looking for the same door as you are.",
            "There are real track workers down there as well. They wear yellow hats and carry nothing. I should like every one of them to go home.",
        ],
        Notes =
        [
            new DossierNote("quill", "Gone away. Please do not forward. The goggles are yours to keep: G, and never look at a train through them. If it is urgent, ring the bell and stand clear of the vents."),
            new DossierNote("marsh", "They have a drawing of somebody's workbench with them. I should look where their officer sits. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("knife"), new LoadoutItem("stun_grenade", 2)],
        TargetSeconds = 600f,
        Goggles = new GogglesDef(),
        RadioTakesTurns = true,
        FullMusicFrom = "bell",
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        PartiesPressFrom = BehindFirst,
        Parties =
        [
            new PartyDef(BehindFirst) { After = "bell", AfterSeconds = 4f, Call = "THEY HAVE FOLLOWED YOU IN" },
            new PartyDef(BehindSecond) { After = "bell", AfterSeconds = 25f, Call = "MORE OF THEM, FROM THE SHELTER" },
        ],
        Drops =
        [
            new DropDef(VentPatrol, [new DropLine("vent.land", FirstTop)]) { Box = [2f, 0f, 24f, 8f], Heights = [-1f, 2f], Hunts = false, WarnSeconds = 2f, GapSeconds = 2.2f, Message = "SOMEBODY IS COMING DOWN THE VENT" },
            new DropDef(NorthShaft, [new DropLine("shaft.land.n", LostTop)]) { Box = [166f, 8f, 210f, 20f], NeedsNotice = true, Message = "MORE OF THEM, DOWN THE AIR SHAFT" },
            new DropDef(SouthShaft, [new DropLine("shaft.land.s", LostTop)]) { Box = [178f, 23.6f, 210f, 33f], NeedsNotice = true, Message = "MORE OF THEM, DOWN THE AIR SHAFT" },
            new DropDef(VentsFirst, [new DropLine("door.land.1", DoorHallTop), new DropLine("door.land.2", DoorHallTop)]) { After = "bell", AfterSeconds = 14f, Message = "THE VENTS!" },
            new DropDef(VentsSecond, [new DropLine("door.land.2", DoorHallTop), new DropLine("door.land.1", DoorHallTop)]) { After = "bell", AfterSeconds = 33f, Message = "THE VENTS AGAIN!" },
        ],
        Unlocks =
        [
            new UnlockDef("tiles", TileDoor, PlatformY) { Opens = true },
            new UnlockDef("bell", QuillDoor, PlatformY) { AfterSeconds = LocksSeconds, Opens = true, Label = "LOCKS", Message = "THE DOOR IS OPEN", ShutsBehind = Lobby },
            new UnlockDef("bell", InnerDoor, PlatformY) { AfterSeconds = InnerSeconds, WhenIn = Lobby, Opens = true },
        ],
        Cues = Cues,
        Changes = [new SceneChangeDef("signals") { Hides = ["cabin.board.dark"], Shows = [.. BoardLit, "cabin.switch.lit"], WhenWorked = Signals }],
        Objectives =
        [
            new ObjectiveDef("map", ObjectiveKind.Collect, "Find out where they have searched") { Targets = [SearchMap], Radio = "All crossed off but one, and it isn't on the map. South line. Go east." },
            new ObjectiveDef("signals", ObjectiveKind.Use, "Restore power to the signals") { Targets = [Signals], From = FromSecret, Radio = "The lamps are lit. Red means one is coming." },
            new ObjectiveDef("tiles", ObjectiveKind.Use, "Find the way out of the lost station") { Targets = [Tiles], Radio = "Fifty years of dust, and one clean handprint. Go on." },
            new ObjectiveDef("bell", ObjectiveKind.Use, "Find Quill's door") { Targets = [Bell] },
            new ObjectiveDef("unseen", ObjectiveKind.Avoid, "Never be seen by a patrol") { Rule = AvoidRule.Seen, Until = "bell", From = FromCovert },
            new ObjectiveDef("workers", ObjectiveKind.Avoid, "Harm none of the track workers") { Rule = AvoidRule.HarmCivilian, Except = [Quill] },
            new ObjectiveDef("in", ObjectiveKind.Escape, "Get in to Quill") { Targets = [Den], After = "bell" },
        ],
    };
}
