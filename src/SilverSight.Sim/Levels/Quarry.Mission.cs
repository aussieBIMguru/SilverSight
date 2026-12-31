using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do in the quarry, and who says what about it. Hask has the mission and Quill the things in it.
// Pemberton guides the hack without a word: he taps, and Quill says what he means (Gavin, 28 Dec 2026; D-371).
public static partial class Quarry
{
    private static readonly HackDef Hack = new(
        [
            new HackStep("Four taps. That's the green one. Or he'd like his tea. No: green.", Green) { Taps = 4 },
            new HackStep("Red! No. He's shaking his head. Blue. He was very clear, apparently.", Blue) { Taps = 9 },
            new HackStep("One tap, and he's pointing at my tie. It's red.", Red) { Taps = 1 },
            new HackStep("He says: green again.", Green) { Taps = 26 },
        ],
        Unlocked)
    {
        Wrong = ["Pemberton has his head in his hands. Give it a moment, then the colour I said.", "Not that one. He's tapping rather hard now."],
        Finished = "It's open! He's taking a bow. He's knocked the lamp over. Copy the bearings.",
        AlarmAfter = "bearings",
        AlarmWhenSpottedFor = 12f,
        AlarmSends = 3,
    };

    private static readonly RadioCueDef[] Cues =
    [
        Hask("The relay is at the bottom. Keep your distance, and the dust will hide you.") with { Rooms = ["rim.s"], NotBefore = 2.5f },
        Hask("The relay has to come down. They keep their charges in the old workings, under the west side.") with { Rooms = ["rim.s", "rim.w.south", "high.s.west", "high.w"], NotBefore = 5f, UnlessTaken = Charges },
        Hask("The road goes right round the pit. So do they. Keep to the rock.") with { Rooms = ["high.s.west"], UnlessDone = "bearings" },
        Hask("There's a blasting store below you. Down the ladder, if you want something with a bang in it.") with { Rooms = ["high.w"], UnlessDone = "bearings", UnlessTaken = Launcher },
        Quill("Oh, an Anvil! Five rockets. Hold the sight on something until it sings, and it will do the rest.") with { WhenTaken = Launcher },
        Hask("The old workings, by the danger board. That's where the charges are.") with { Rooms = ["middle.w"], UnlessTaken = Charges },
        Quill("Charges. Splendid. One on the side of the cabin, then be somewhere else.") with { WhenTaken = Charges },
        Hask("That's the relay. Quill has somebody with him who knows it.") with { Rooms = ["floor", "floor.n"], UnlessDone = "bearings" },
        Hask("That woke everybody. Now bring that relay down.") with { WhenDone = "bearings", AfterSeconds = 4f, UnlessDone = "relay", CutsIn = true },
        Hask("I can hear something. Tell me that's you.") with { WhenHelicopter = FirstHeli, CutsIn = true },
        Quill("If you happen to have an Anvil about you, now would be the time.") with { WhileHelicopter = true },
        Hask("It's staying. Shoot the man at the gun, or the one flying it.") with { WhenHelicopterFights = FirstHeli, CutsIn = true },
        Hask("There's another one. Of course there is.") with { WhenHelicopter = SecondHeli, CutsIn = true },
        Hask("And a third. Somebody is very cross with you.") with { WhenHelicopter = ThirdHeli, CutsIn = true },
        Hask("The truck is above you, on the west rim. Ladder on the west side.") with { Rooms = ["high.w", "high.n", "high.s.west"], OnlyAfter = "bearings" },
        Hask("Headlamps. That's your lift. Run.") with { Rooms = ["rim.w.north", "rim.w.south"], OnlyAfter = "bearings", CutsIn = true },

        Hask("The relay is still standing. I can't have you out until it isn't.") with { Rooms = [Yard], OnlyAfter = "bearings", UnlessDone = "relay" },

        // Never said from here: the hack and the objectives say them when they are due. Listed for whose voice and name they have.
        .. Hack.Lines.Select(Quill),
        .. ((string[])[ThirdLine, RelayOff, FeltThat]).Select(Hask),
    ];

    private const string Launcher = "store.anvil";

    private const string ThirdLine = "That's the third line. All three cross on one house.", RelayOff = "That's the relay off the air.", FeltThat = "I felt that from here. Up you come.";

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    private static MissionDef Mission(LevelBuilder b) => new("Quarry")
    {
        Place = "An open quarry",
        When = "1840 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "The Meridian's traffic all goes through one relay, and it is at the bottom of a hole. A quarry that was sold last spring, and has not sold a stone since.",
            "Copy the bearings it is pointed on. Two of them we have already. A third will tell us where they cross. Then bring it down: their own charges are in the old workings, under the west side.",
            "Going down, you have the evening sun and their backs. Coming up, I expect you will have neither.",
        ],
        Notes =
        [
            new DossierNote("quill", "Pemberton will talk you through the relay. He won't talk, so I shall. Do exactly as he taps."),
            new DossierNote("marsh", "The new owners kept the blasting store stocked. I can't think what for. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("flashbang", 2)],
        TargetSeconds = 375f,

        // Copying the bearings rings the alarm, whoever does it; and the way back up is through men sent to stop it.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        RadioTakesTurns = true,
        FullMusicFrom = "bearings",
        Hack = Hack,
        Drops = Drops(b),
        Mouths = Mouths,
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("bearings", ObjectiveKind.Use, "Copy the relay's bearings") { Targets = [Copy], Radio = ThirdLine },
            new ObjectiveDef("launcher", ObjectiveKind.Collect, "Find something heavy") { Targets = ["store.anvil"], From = FromCovert },
            new ObjectiveDef("relay", ObjectiveKind.Destroy, "Destroy the relay") { Targets = [Power], Radio = RelayOff },
            new ObjectiveDef("helicopter", ObjectiveKind.Destroy, "Bring down a helicopter") { Targets = [FirstHeli, SecondHeli, ThirdHeli], From = FromCovert, Radio = FeltThat },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get to the truck on the west rim") { Targets = [Yard], After = "bearings" },
        ],
    };
}
