using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is aboard, and what you are there to do. Varrick's people in oilskins on deck and in overalls
// below, her officers in the house: thirty-four on duty from bow to bridge (Gavin, 25 Dec 2026: "about
// forty is plenty"), three of them held on the boat deck until she stops, and six pairs who come forward
// at you as you get on ("parties in pairs"). The bosun has the companion's card and the master the
// bridge's key.
public static partial class Freighter
{
    /// <summary>Who carries what opens a stage: the bosun, on the foredeck, and the master, in his cabin.</summary>
    public const string Bosun = "fore.bosun", Master = "house.master";

    /// <summary>What her officers wear: dark blue and a cap.</summary>
    public const string OfficerOutfit = "registry";

    /// <summary>The waves of the pairs who come forward: up the companion, through the bulkhead, down the hatch, over the gangway, down from the bridge, and up from below once she has stopped.</summary>
    public const int PartyFore = 3, PartyHold = 4, PartyHatch = 5, PartyGangway = 6, PartyHouse = 7, PartyEngines = 8;

    /// <summary>How far her crew see in the rain, in metres, and how much of a footstep carries in a gale. First guesses.</summary>
    public const float RainSightMetres = 24f, GaleStepScale = 0.6f;

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;

        // A man who stands at a post, or walks between several: on the open deck, or in a named room.
        void Man(string id, string? room, string outfit, bool officer, params (float X, float Z, float Yaw)[] beat)
        {
            string[] route = new string[beat.Length];
            for (int i = 0; i < beat.Length; i++)
            {
                route[i] = s.Post($"post.{id}.{i + 1}", room ?? s.At(beat[i].X, beat[i].Z), beat[i].X, beat[i].Z, beat[i].Yaw);
            }

            string first = room ?? s.At(beat[0].X, beat[0].Z);
            b.Guard(id, first, new Vector3(beat[0].X, b.RoomOf(first)?.FloorY ?? 0f, beat[0].Z), beat[0].Yaw, new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, route), outfit);
        }

        // Her officers wear a merchant officer's dark blue and a cap, not the army's grey (R34): the
        // one outfit already made that is cut so.
        const string oilskin = "rain_cape", overalls = "crew", uniform = OfficerOutfit;

        // 1. The foredeck: a lookout each side, one who walks the port side, one in the store, and the bosun at the companion.
        Man("fore.port", null, oilskin, false, (15.6f, 2.8f, FaceNorth));
        Man("fore.starboard", null, oilskin, false, (15.6f, 13.2f, FaceSouth));
        Man("fore.walk", null, oilskin, false, (18f, 3.4f, FaceEast), (27.6f, 3.4f, FaceWest));
        Man("fore.store", ForeStore, oilskin, false, (24.4f, 9.2f, FaceWest));
        string bosunAt = s.At(17.6f, 7.3f);
        b.Guard(Bosun, bosunAt, new Vector3(17.6f, MainY, 7.3f), FaceSouth,
            new GuardDef(GuardKind.Officer, [s.Post("post.fore.bosun", bosunAt, 17.6f, 7.3f, FaceSouth)], Carries: CardLevel.Blue), oilskin);

        // 2. The first hold: one in each bay between the tiers, one at the far door, and one who walks the middle bay.
        Man("hold1.a", HoldOne, overalls, false, (32.6f, 5.6f, FaceWest));
        Man("hold1.b", HoldOne, overalls, false, (44.8f, 6.6f, FaceWest));
        Man("hold1.c", HoldOne, overalls, false, (46.4f, 12.4f, FaceWest));
        Man("hold1.walk", HoldOne, overalls, false, (37.4f, 10.8f, FaceNorth), (37.4f, 3.4f, FaceSouth));

        // 3. The second hold: her mate by the stair's foot, three among the cargo, and one at the hatch's gear.
        Man("hold2.a", HoldTwo, overalls, false, (50.9f, 6.4f, FaceWest));
        Man("hold2.b", HoldTwo, overalls, false, (58.8f, 12.2f, FaceWest));
        Man("hold2.walk", HoldTwo, overalls, false, (53.5f, 3.6f, FaceEast), (62.6f, 3.6f, FaceWest));
        Man("hold2.gear", HoldTwo, overalls, false, (64.4f, 4.4f, FaceWest));
        Man("hold2.mate", HoldTwo, uniform, true, (63.8f, 9.6f, FaceWest));

        // 4. The deck cargo: three on the deck, one on the row of containers, and two on top of the stack.
        Man("cargo.a", null, oilskin, false, (80.2f, 4.4f, FaceEast));
        Man("cargo.b", null, oilskin, false, (82.4f, 9.2f, FaceWest));
        Man("cargo.walk", null, oilskin, false, (77.6f, 9.8f, FaceWest), (77.4f, 13.2f, FaceNorth));
        Man("cargo.row", CargoRow, oilskin, false, (78.6f, 1.8f, FaceWest));
        Man("top.a", CargoTop, oilskin, false, (88.4f, 9f, FaceWest));
        Man("top.b", CargoTop, oilskin, false, (92f, 11.4f, FaceWest));

        // 5. The house: two on the gallery, one in the alleyway, two in the mess, the operator at his
        // set; and below, in the engine room, one on each catwalk, and on the platform the chief and
        // the master, who has the bridge's key on him.
        Man("gallery.a", GalleryPort, oilskin, false, (101.4f, 5.2f, FaceWest));
        Man("gallery.b", GalleryStarboard, oilskin, false, (101.2f, 12f, FaceWest));
        Man("alley.a", Alley, overalls, false, (112f, 8f, FaceWest), (116.4f, 8f, FaceWest));
        Man("mess.a", Mess, overalls, false, (111.6f, 4.5f, FaceWest));
        Man("mess.b", Mess, overalls, false, (104.4f, 3.1f, FaceEast));
        Man("wireless.op", Wireless, uniform, false, (106.6f, 11.4f, FaceSouth));
        Man("engine.a", CatwalkPort, overalls, false, (114.6f, 5.2f, FaceEast));
        Man("engine.b", CatwalkStarboard, overalls, false, (108.8f, 12f, FaceEast), (117.4f, 12f, FaceWest));
        Man("engine.chief", Platform, uniform, true, (105.3f, 5.4f, FaceEast));
        b.Guard(Master, Platform, new Vector3(105.3f, EngineY, 8f), FaceEast,
            new GuardDef(GuardKind.Officer, [s.Post("post.house.master", Platform, 105.3f, 8f, FaceEast)]), uniform);
        b.Carried(BridgeKey, Master, ItemKind.Key);

        // 6. The bridge: one in the passage, the helmsman, a lookout, and the officer of the watch in the chart room.
        Man("passage.a", Passage, oilskin, false, (118.4f, 10.5f, FaceEast));
        Man("bridge.helm", Wheelhouse, oilskin, false, (105.4f, 8f, FaceWest));
        Man("bridge.lookout", Wheelhouse, oilskin, false, (107.4f, 4f, 135f));
        Man("bridge.watch", ChartRoom, uniform, true, (112f, 7.4f, FaceWest));

        // The boat deck's three: held where they stand until she has stopped and the lee door opens.
        (float X, float Z)[] aft = [(117.8f, 15.2f), (121f, 15.3f), (123.6f, 15.3f)];
        for (int i = 0; i < aft.Length; i++)
        {
            string post = s.Post($"post.boatdeck.{i + 1}", BoatDeck, aft[i].X, aft[i].Z, FaceWest);
            b.Guard($"boatdeck.{i + 1}", BoatDeck, new Vector3(aft[i].X, UpperY, aft[i].Z), FaceWest, new GuardDef(GuardKind.Soldier, [post], Wave: BoatDeckWave), oilskin);
        }

        // The pairs who come forward: nowhere until they set out (BuildMission), then each appears a
        // stage ahead of you, out of sight, and comes.
        (int Wave, string Room, string Outfit, (float X, float Z)[] At)[] parties =
        [
            (PartyFore, HoldOne, overalls, [(30.4f, 5.4f), (30.6f, 7.6f)]),
            (PartyHold, HoldTwo, overalls, [(49.4f, 10.6f), (49.4f, 12.6f)]),
            (PartyHatch, s.At(77.6f, 10.3f), oilskin, [(77.6f, 9.6f), (77.6f, 11f)]),
            (PartyGangway, Gallery, oilskin, [(102f, 7.4f), (102f, 8.8f)]),
            (PartyHouse, Passage, oilskin, [(123f, 10.3f), (121.4f, 10.3f)]),
            (PartyEngines, CatwalkStarboardAft, overalls, [(119.6f, 9.9f), (122.8f, 9.9f)]),
        ];
        foreach ((int wave, string room, string outfit, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                b.Guard($"party.{wave}.{i + 1}", room, new Vector3(at[i].X, b.RoomOf(room)?.FloorY ?? 0f, at[i].Z), FaceWest, new GuardDef(Wave: wave, Hidden: true), outfit);
            }
        }

        // Where it starts, and where each stage can be started from to try it.
        Vector3 start = new(Start.X, MainY, Start.Y);
        b.Pad(StartPad, Bow, start, FaceEast);
        b.Pad(HalcyonRig.StartPad, Bow, start, FaceEast);
        b.Pad("bay." + StageBays[0], HoldOne, new Vector3(30.4f, HoldY, 6.3f), FaceEast);
        b.Pad("bay." + StageBays[1], s.At(77.6f, 10.3f), new Vector3(77.6f, MainY, 10.3f), FaceEast);
        b.Pad("bay." + StageBays[2], Gallery, new Vector3(100.8f, UpperY, 8f), FaceEast);
        b.Pad("bay." + StageBays[3], Passage, new Vector3(122.6f, BridgeY, 10.3f), FaceWest);
        b.Pad("bay." + StageBays[4], BoatDeck, new Vector3(116.4f, UpperY, 15.4f), FaceEast);
    }

    private static void BuildMission(Site s) => s.Builder.Mission = new MissionDef("Freighter")
    {
        Place = "The " + Ship + ", at sea",
        When = "0340 hours. A gale",
        Briefing =
        [
            Company + " own one ship, the " + Ship + ", and Quill's Barnacle has been riding on her since the shipyard. She sailed for the island two nights ago. She is the only thing afloat their shore watch will not fire on, and her boat is how you land.",
            "A trawler puts you under her bows in the dark and you go up the anchor chain. There is a gale and she is steaming into it. Her well deck is awash and chained off, so the way aft is through her: the foredeck, down the companion, both holds, up among the deck cargo, over to the house, up to the bridge. Every stage has a door, and what opens each is in that stage. The crew are Varrick's, in oilskins, and there are a good many of them.",
            "Ring her engines to stop from the bridge. She cannot put a boat down with way on her, and I want her left drifting, not arriving. Then lower the boat and go. There is thunder about, and a shot fired under it is a shot nobody heard. I know you can count. H.",
            "At Secret Agent clearance and above: photograph whatever is in her second hold. At Covert Agent clearance: her wireless mast stands on the gallery in front of the house. Bring it down before you set foot on the bridge, or the island will know she was taken.",
        ],
        Notes =
        [
            new DossierNote("marsh", "I asked the register what she carries. Mineral samples, outward, every voyage. Nobody ships rocks to an island made of them. Wear something that dries. O."),
            new DossierNote("quill", "The Barnacle is still on her, so do thank it. A rifle, the quiet pistol, three grenades, a camera, and one charge on an eight-second fuse for anything tall and made of lattice. Stand round a corner. The camera is the waterproof one. Pemberton tested the other."),
        ],
        Loadout = [new LoadoutItem("kolt_varga_74"), new LoadoutItem("halden_s"), new LoadoutItem("knife"), new LoadoutItem("grenade", 3)],
        Kit = [ItemKind.Camera, ItemKind.Charge],
        Senses = new SensesDef { SightMetres = RainSightMetres, StepNoiseScale = GaleStepScale, DarkBelow = DarkBelow, LitAbove = LitAbove },

        // A first guess: thirteen minutes for someone who fights the length of her and does not stop to look.
        TargetSeconds = 780f,
        Objectives =
        [
            new ObjectiveDef("hatch", ObjectiveKind.Use, "Work the hatch gear in the second hold") { Targets = [HatchGear], Radio = "That's the hatch. Up you go, and mind the deck cargo." },
            new ObjectiveDef("gangway", ObjectiveKind.Use, "Lower the gangway to the house") { Targets = [GangwayWinch], Radio = "Gangway's down. They will have heard that winch." },
            new ObjectiveDef("bridge", ObjectiveKind.Reach, "Reach the bridge") { Targets = [Wheelhouse], Radio = "You're on her bridge. The telegraph, Sparrow. Stop her." },
            new ObjectiveDef("engines", ObjectiveKind.Use, "Stop her engines") { Targets = [Telegraph], Radio = "She's losing way. Lee side, and down to the boat deck." },
            new ObjectiveDef("boat", ObjectiveKind.Use, "Lower her boat") { Targets = [Falls], After = "engines", Radio = "Boat's on the water. Down the ladder and cast off." },
            new ObjectiveDef("cargo", ObjectiveKind.Collect, "Photograph the cargo in the second hold") { Targets = [CargoPhoto], From = "secret", Radio = "Fuel. So that is what their launch is waiting for." },
            new ObjectiveDef("mast", ObjectiveKind.Destroy, "Bring down the wireless mast before you reach the bridge") { Targets = [MastFoot], From = "covert", Before = [Wheelhouse], Radio = "Her wireless is gone. The island hears nothing." },
            new ObjectiveDef("go", ObjectiveKind.Escape, "Go down to the boat") { Targets = [Boat] },
        ],

        // Each stage's way on is shut until the thing in that stage is done.
        Unlocks =
        [
            new UnlockDef("hatch", HatchAt, MainY + 1f),
            new UnlockDef("gangway", GangwayGate, UpperY + 1f) { AfterSeconds = GangwaySeconds },
            new UnlockDef("engines", LeeDoor, BridgeY + 1f) { Message = LeeDoorOpens, Wave = BoatDeckWave },
            new UnlockDef("boat", BoatGate, UpperY + 1f) { AfterSeconds = BoatSeconds },
        ],

        // What is lowered is seen to come down (R34): the gangway on its fall, the boat on hers. The
        // gate at each waits for it.
        Changes =
        [
            new SceneChangeDef("gangway") { Moves = [.. GangwaySpan], Travel = new Vector3(0f, -GangwayHoist, 0f), TravelSeconds = GangwaySeconds, Shows = [GangwayFall], Message = GangwayDown },
            new SceneChangeDef("mast") { WhenGone = MastFoot, Hides = [.. MastStanding], Shows = [.. MastFallen], Message = MastDown },
            new SceneChangeDef("boat")
            {
                Moves = [.. BoatHung, .. BoatFalls], Travel = new Vector3(0f, -BoatHangs, 0f), TravelSeconds = BoatSeconds,
                Hides = [.. BoatHung], Shows = [.. BoatDown, .. BoatFallsOut], Message = BoatIsDown,
            },
        ],
        Parties =
        [
            new PartyDef(PartyFore) { Box = [13f, 0f, WellX, Beam], Heights = [MainY - 0.3f, MainY + 2f], Call = "TWO MORE, UP THE COMPANION" },
            new PartyDef(PartyHold) { Box = [31f, 2f, 47.5f, 14f], Heights = [HoldY - 0.3f, HoldY + 2f], Call = "MORE OF THEM, THROUGH THE BULKHEAD" },
            new PartyDef(PartyHatch) { After = "hatch", AfterSeconds = 3f, Call = "THE HATCH IS OPEN: THEY ARE COMING DOWN IT" },
            new PartyDef(PartyGangway) { After = "gangway", AfterSeconds = GangwaySeconds + 1f, Call = "THEY ARE COMING OVER THE GANGWAY" },
            new PartyDef(PartyHouse) { Box = [FrontX, 2f, 120f, 14f], Heights = [UpperY - 0.3f, UpperY + 2f], Call = "MORE OF THEM, DOWN FROM THE BRIDGE" },
            new PartyDef(PartyEngines) { After = "engines", AfterSeconds = 4f, Call = "THE WATCH BELOW IS COMING UP" },
        ],
        Cues =
        [
            new RadioCueDef("You're aboard. I can hear that wind from here. Go aft.") { Rooms = [Bow], NotBefore = 2f },
            new RadioCueDef("Thunder comes three seconds after the flash. Shoot under it.") { Rooms = [Bow], NotBefore = 9f },
            new RadioCueDef("The companion wants a card. Their bosun will have it.") { Box = [12f, 4f, 19f, 12f] },
            new RadioCueDef("Below decks. Two holds, and one door between them.") { Rooms = [HoldOne] },
            new RadioCueDef("Second hold. The hatch gear is on the far bulkhead.") { Rooms = [HoldTwo] },
            new RadioCueDef("Deck cargo. The way on is over the top of it.") { Box = [76.4f, 0f, 86f, Beam] },
            new RadioCueDef("That lattice is her wireless mast. The bridge wants the master's key.") { Rooms = [Gallery] },
            new RadioCueDef("He'll be below with the engines. The casing doors are aft: down the port one.") { Rooms = [Alley] },
            new RadioCueDef("Engine room. Their master is on the platform at the fore end, with the chief.") { Rooms = [LandingPort] },
            new RadioCueDef("That door is the bridge. Have the key ready.") { Rooms = [Passage] },
            new RadioCueDef("There's her boat. Work the falls.") { Rooms = [BoatDeck] },
        ],

        // Nobody takes a ship from bow to bridge unseen, or without a shot.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
    };
}
