using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do in the quarry, and who says what about it. Hask has the mission and Quill the things in it.
// Pemberton guides the hack without a word: he taps, and Quill says what he means (Gavin, 28 Dec 2026; D-371).
public static partial class Quarry
{
    private static readonly HackDef Hack = new(
        [
            new HackStep("That tapping is Pemberton. He says: the green one.", Green),
            new HackStep("All that tapping, and he means blue.", Blue),
            new HackStep("One tap. Red. Fairly sure.", Red),
        ],
        Unlocked)
    {
        Wrong = ["Pemberton has his head in his hands. Give it a moment, then the colour I said.", "Not that one. He's tapping rather hard now."],
        Finished = "It's open! He's taking a bow. Copy the bearings.",
        AlarmAfter = "bearings",
    };

    private static readonly RadioCueDef[] Cues =
    [
        new("The relay is at the bottom. Keep your distance, and the dust will hide you.") { Rooms = ["rim.s"], NotBefore = 2.5f },
        new("The road goes right round the pit. So do they. Keep to the rock.") { Rooms = ["high.s.west", "high.w"], UnlessDone = "bearings" },
        new("Half way. There's a blasting store on the west side, if you want something with a bang in it.") { Rooms = ["middle.n.east", "middle.e"], UnlessDone = "bearings" },
        Quill("Oh, an Anvil! Two rockets, and they're slow. Aim where it's going to be.") with { WhenDone = "launcher" },
        new("That's the relay. Quill has somebody with him who knows it.") { Rooms = ["floor", "floor.n"], UnlessDone = "bearings" },
        new("Helicopters. Two of them. There are ladders on the east side. Get up to the rim.") { WhenDone = "bearings", AfterSeconds = 6f, CutsIn = true },
        Quill("If you happen to have an Anvil about you, now would be the time.") with { WhenDone = "bearings", AfterSeconds = 14f },
        new("The truck is on the west rim. It isn't waiting for anybody else.") { Rooms = ["high.s.west", "high.s.east", "high.w", "high.n", "high.e"], OnlyAfter = "bearings" },

        // Never said from here: the hack says them when they are due. Listed for Quill's voice and name.
        .. Hack.Lines.Select(Quill),
    ];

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
            "Copy the bearings it is pointed on. Two of them we have already. A third will tell us where they cross.",
            "Going down, you have the evening sun and their backs. Coming up, I expect you will have neither.",
        ],
        Notes =
        [
            new DossierNote("quill", "Pemberton will talk you through the relay. He won't talk, so I shall. Do exactly as he taps."),
            new DossierNote("marsh", "The new owners kept the blasting store stocked. I can't think what for. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("flashbang", 2)],
        TargetSeconds = 540f,
        RadioTakesTurns = true,
        FullMusicFrom = "bearings",
        Hack = Hack,
        Drops = Drops(b),
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef("bearings", ObjectiveKind.Use, "Copy the relay's bearings") { Targets = [Copy], Radio = "That's the third line. All three cross on one house. Now get out of there." },
            new ObjectiveDef("launcher", ObjectiveKind.Collect, "Find something heavy") { Targets = ["store.anvil"], From = FromCovert },
            new ObjectiveDef("relay", ObjectiveKind.Destroy, "Destroy the relay") { Targets = [Power], From = FromSecret, Radio = "That's the relay off the air." },
            new ObjectiveDef("helicopter", ObjectiveKind.Destroy, "Bring down a helicopter") { Targets = [FirstHeli, SecondHeli], From = FromCovert, Radio = "I felt that from here. Up you come." },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get to the truck on the west rim") { Targets = ["rim.w"], After = "bearings" },
        ],
    };
}
