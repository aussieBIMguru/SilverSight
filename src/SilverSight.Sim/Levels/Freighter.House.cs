using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Her house, aft: the fore gallery the gangway lands on, with the wireless mast stepped on it; the upper
// deck's alleyway with the mess, the pantry, the wireless room and the master's cabin off it; the stair
// up; the bridge deck's passage to the bridge's door; the wheelhouse and the chart room; and, once she
// has stopped, the lee wing, the stair down to the boat deck, the boat and the ladder down her side.
public static partial class Freighter
{
    /// <summary>The house's rooms, by id.</summary>
    public const string Gallery = "gallery", GalleryPort = "gallery.port", GalleryStarboard = "gallery.starboard", BoatDeckGate = "boatdeck.gate", Alley = "alley", Mess = "mess", Pantry = "pantry", Wireless = "wireless", MasterCabin = "master", BridgeHead = "bridge.head",
        Passage = "passage", Wheelhouse = "wheelhouse", ChartRoom = "chartroom", Wing = "wing", BoatDeck = "boatdeck", LadderHead = "ladder.head", LadderFoot = "ladder.foot", Boat = "boat";

    /// <summary>The key to the bridge's door, which the master has on him; the lock it fits; the telegraph; and the boat's falls.</summary>
    public const string BridgeKey = "freighter.bridge_key", BridgeLock = "bridge.lock", Telegraph = "telegraph", Falls = "boat.falls";

    /// <summary>The wireless mast's foot, which a charge brings down, and the place the charge goes.</summary>
    public const string MastFoot = "mast.foot", MastCharge = "mast.charge";

    /// <summary>What stands of the mast until it is brought down, and what lies there after.</summary>
    public static IReadOnlyList<string> MastStanding { get; } = ["mast.pole", "mast.yard"];

    /// <inheritdoc cref="MastStanding"/>
    public static IReadOnlyList<string> MastFallen { get; } = ["mast.fallen", "mast.stump"];

    /// <summary>
    /// The boat while it hangs in its davits, and once it is on the water: the same parts twice. The
    /// first set is only looked at and goes down the falls over <see cref="BoatSeconds"/> when they are
    /// worked; the second is solid, and is there when the first has arrived.
    /// </summary>
    public static IReadOnlyList<string> BoatHung { get; } = BoatParts("boat.hung");

    /// <inheritdoc cref="BoatHung"/>
    public static IReadOnlyList<string> BoatDown { get; } = BoatParts("boat.down");

    /// <summary>The falls from the davits' arms to the boat as it hangs, which go down with it; and the length paid out above them, there once it is down.</summary>
    public static IReadOnlyList<string> BoatFalls { get; } = ["boat.fall.fore", "boat.fall.aft"];

    /// <inheritdoc cref="BoatFalls"/>
    public static IReadOnlyList<string> BoatFallsOut { get; } = ["boat.fall.out.fore", "boat.fall.out.aft"];

    /// <summary>Where the boat lies along her side, bow and stern; its beam; how far it hangs above the water; and the seconds it takes to go down. The last is a first guess.</summary>
    public const float BoatBow = 110.4f, BoatStern = 116.4f, BoatBeam = 2.2f, BoatHangs = UpperY + 1f - BoatY, BoatSeconds = 6f;

    private static readonly float[] DavitsAt = [111.8f, 115.2f];

    private static string[] BoatParts(string prefix) =>
        [.. ((string[])["hull", "north.fore", "north.aft", "south", "bow.1", "bow.2", "stern", "thwart.1", "thwart.2", "engine"]).Select(part => $"{prefix}.{part}")];

    /// <summary>The boat's parts, with its bottom boards at a height: solid for the one on the water, only looked at for the one in the davits.</summary>
    private static void BuildBoatAt(LevelBuilder b, string room, IReadOnlyList<string> names, float boards, float bottom, float z0, bool solid)
    {
        float x0 = BoatBow, x1 = BoatStern, z1 = z0 + BoatBeam, gunwale = boards + 0.55f;
        void Part(int i, Vector3 min, Vector3 max, string texture, float metres, bool inside = true)
        {
            // Her bow reaches past the boat's own place, and a solid thing may not leave its room.
            if (solid && inside)
            {
                b.Barrier(names[i], room, min, max, texture, metres);
            }
            else
            {
                b.Staged(names[i], room, min, max, texture, metres);
            }
        }

        // The gunwale on the ship's side is in two lengths: the ladder's foot comes aboard between them.
        Part(0, new Vector3(x0, bottom, z0), new Vector3(x1, boards, z1), "boat_hull", 1.15f);
        Part(1, new Vector3(x0, boards, z0), new Vector3(113.6f, gunwale, z0 + 0.12f), "boat_hull", 0.55f);
        Part(2, new Vector3(115f, boards, z0), new Vector3(x1, gunwale, z0 + 0.12f), "boat_hull", 0.55f);
        Part(3, new Vector3(x0, boards, z1 - 0.12f), new Vector3(x1, gunwale, z1), "boat_hull", 0.55f);
        Part(4, new Vector3(x0 - 0.5f, bottom, z0 + 0.35f), new Vector3(x0, gunwale, z1 - 0.35f), "boat_hull", 1.15f, inside: false);
        Part(5, new Vector3(x0 - 0.9f, bottom, z0 + 0.75f), new Vector3(x0 - 0.5f, gunwale, z1 - 0.75f), "boat_hull", 1.15f, inside: false);
        Part(6, new Vector3(x1 - 0.12f, boards, z0 + 0.12f), new Vector3(x1, gunwale, z1 - 0.12f), "boat_hull", 0.55f);
        Part(7, new Vector3(111f, boards, z0 + 0.12f), new Vector3(111.3f, boards + 0.35f, z1 - 0.12f), "wood_dark", 1f);
        Part(8, new Vector3(112.6f, boards, z0 + 0.12f), new Vector3(112.9f, boards + 0.35f, z1 - 0.12f), "wood_dark", 1f);
        Part(9, new Vector3(115.4f, boards, z0 + 0.7f), new Vector3(116.1f, boards + 0.6f, z1 - 0.7f), "engine", 0.8f);
    }

    /// <summary>What the screen says as the mast goes, as she loses way, and as the boat reaches the water.</summary>
    public const string MastDown = "HER WIRELESS MAST IS DOWN", LeeDoorOpens = "SHE IS LOSING WAY: THE WIND IS OFF THE LEE DOOR", BoatGoing = "THE BOAT IS GOING DOWN ITS FALLS",
        BoatIsDown = "THE BOAT IS ON THE WATER: THE GATE TO THE LADDER IS OPEN";

    /// <summary>Seconds of fuse on the mast's charge: long enough to get round the house's corner. A first guess.</summary>
    public const float MastFuseSeconds = 8f;

    /// <summary>The wave the men on the boat deck are held in until she has stopped (<see cref="UnlockDef.Wave"/>).</summary>
    public const int BoatDeckWave = 2;

    private const float CabinTop = UpperY + 2.4f, BridgeTop = BridgeY + 2.4f, HouseTop = BridgeTop + 0.4f;

    // A steel deckhead, not a ceiling of tiles: R34, when the house read as an office.
    private static readonly RoomLook CabinLook = new("ship_cabin", "ship_lino", "metal_panel");
    private static readonly RoomLook BridgeLook = new("ship_cabin", "floor_planks", "metal_panel");
    private static readonly RoomLook Outside = new("ship_house", "ship_deck", "ship_house");

    private static RoomDef Cabin(RoomDef room) => room with
    {
        Ambient = new Vector3(0.26f, 0.25f, 0.23f), TextureMetres = 2.4f, RailTexture = "glass_wall", RailHeight = 1.2f, Hum = 0.3f,
    };

    /// <summary>Open deck against the house: its inboard side is the house's own wall, drawn to the house's top.</summary>
    private static RoomDef Against(RoomDef room, int houseSide, params int[] rails)
    {
        string?[] textures = new string?[4];
        textures[houseSide] = "ship_house";
        return Open(room) with { CeilingY = HouseTop, RailEdges = rails, EdgeTextures = textures, TextureMetres = 2.8f };
    }

    /// <summary>The upper deck of the house: the gallery, the alleyway and its four rooms, and the stair to the bridge deck.</summary>
    private static void BuildHouse(Site s)
    {
        LevelBuilder b = s.Builder;
        // The gallery is three pieces of deck: where the gangway lands, and what lies to port and to
        // starboard of it. A railed side with an opening in it is drawn as a wall all the way along, so
        // the piece the gangway comes onto has no rail of its own, and the other two are railed only to
        // seaward: their forward sides are joined through a rail to the gap below (R34), so that the
        // deck cargo and all of her forward of it are seen from here. Each draws the house's front to
        // its top, with an opening wherever one of the wheelhouse's windows looks out through it.
        RoomDef Front(RoomDef room, params int[] rails) => Against(room, East, rails);
        string gallery = b.Box(Gallery, HouseX, 7f, FrontX, 9f, UpperY, HouseTop, Outside, room => Front(room));
        string port = b.Box(GalleryPort, HouseX, 0f, FrontX, 7f, UpperY, HouseTop, Outside, room => Front(room, North));
        string starboard = b.Box(GalleryStarboard, HouseX, 9f, FrontX, Beam, UpperY, HouseTop, Outside, room => Front(room, South));
        b.Link(Gangway, gallery);
        b.Link(gallery, port);
        b.Link(gallery, starboard);
        b.Link(GapPort, port, fence: true);
        b.Link(GapStarboard, starboard, fence: true);

        // The pantry and the master's cabin stop short of the alleyway's after end: the engine room's
        // two casings stand there (Freighter.Engine.cs).
        string alley = b.Box(Alley, FrontX + Wall, 7f, 119.5f, 9f, UpperY, CabinTop, CabinLook, Cabin);
        string mess = b.Box(Mess, FrontX + Wall, 2f + Wall, 113f, 7f - Wall, UpperY, CabinTop, CabinLook, Cabin);
        string pantry = b.Box(Pantry, 113f + Wall, 2f + Wall, CasingX - Wall, 7f - Wall, UpperY, CabinTop, CabinLook, Cabin);
        string wireless = b.Box(Wireless, FrontX + Wall, 9f + Wall, 109f, 14f - Wall, UpperY, CabinTop, CabinLook, Cabin);
        string master = b.Box(MasterCabin, 109f + Wall, 9f + Wall, CasingX - Wall, 14f - Wall, UpperY, CabinTop, new RoomLook("ship_cabin", "carpet_red", "metal_panel"), Cabin);
        b.Doorway(gallery, alley, new Vector2(FrontX + Wall / 2f, 8f), 1.2f, 2.1f, Frame, SteelDoor);
        b.Doorway(alley, mess, new Vector2(108f, 7f - Wall / 2f), 1.2f, 2.1f, Frame, CabinDoor);
        b.Doorway(mess, pantry, new Vector2(113f + Wall / 2f, 4.5f), 1.1f, 2.1f, Frame, CabinDoor);
        b.Doorway(alley, wireless, new Vector2(106f, 9f + Wall / 2f), 1.1f, 2.1f, Frame, CabinDoor);
        b.Doorway(alley, master, new Vector2(114f, 9f + Wall / 2f), 1.1f, 2.1f, Frame, CabinDoor);

        // The stair up, at the alleyway's aft end, and its head on the bridge deck.
        IReadOnlyList<string> steps = b.Steps("bridge.stair", new Vector2(119.5f, 7f), Vector2.UnitX, Vector2.UnitY, 2f, 14, 0.3f, UpperY, 0.2f, BridgeTop, CabinLook, Cabin);
        string head = b.Box(BridgeHead, 123.7f, 7f, 125.7f, 9f, BridgeY, BridgeTop, CabinLook, Cabin);
        b.Link(alley, steps[0]);
        b.Link(steps[^1], head);

        b.Lamp("gallery.lamp", gallery, new Vector3(FrontX - 0.12f, UpperY + 2.5f, 8f), WarmLamp, 9f);
        b.Lamp("alley.lamp.1", alley, new Vector3(107f, CabinTop - 0.12f, 8f), WarmLamp, 8f);
        b.Lamp("alley.lamp.2", alley, new Vector3(115.5f, CabinTop - 0.12f, 8f), WarmLamp, 8f);
        b.Lamp("mess.lamp", mess, new Vector3(108f, CabinTop - 0.12f, 4.5f), WarmLamp, 9f);
        b.Lamp("pantry.lamp", pantry, new Vector3(116f, CabinTop - 0.12f, 4.5f), CoolLamp * 0.8f, 6f);
        b.Lamp("wireless.lamp", wireless, new Vector3(106f, CabinTop - 0.12f, 11.6f), GreenLamp * 0.7f, 7f);
        b.Lamp("master.lamp", master, new Vector3(113.6f, CabinTop - 0.12f, 11.6f), WarmLamp, 8f);
        b.Lamp("bridge.stair.lamp", steps[7], new Vector3(121.7f, BridgeTop - 0.12f, 8f), WarmLamp, 8f);

        BuildMast(s, starboard);
    }

    /// <summary>
    /// The wireless mast, stepped on the gallery's starboard end: a foot that a charge takes away, and
    /// above it what is taken away with it (<see cref="MissionDef.Changes"/>).
    /// </summary>
    private static void BuildMast(Site s, string gallery)
    {
        LevelBuilder b = s.Builder;
        const float x = 101.4f, z = 13.6f;
        b.Barrier(MastFoot, gallery, new Vector3(x - 0.35f, UpperY, z - 0.35f), new Vector3(x + 0.35f, UpperY + 1.6f, z + 0.35f), "hull_rust", 0.8f);
        b.Barrier(MastStanding[0], gallery, new Vector3(x - 0.2f, UpperY + 1.6f, z - 0.2f), new Vector3(x + 0.2f, UpperY + 13f, z + 0.2f), "mast_lattice", 1.2f);
        b.Barrier(MastStanding[1], gallery, new Vector3(x - 0.06f, UpperY + 10.4f, z - 2.2f), new Vector3(x + 0.06f, UpperY + 10.55f, z + 2.2f), "hull_rust", 1f);

        // Once it is down: gone over the side, but for a length of it across the rail, and a stump.
        b.Barrier(MastFallen[0], gallery, new Vector3(x - 0.2f, UpperY + 0.75f, z + 0.3f), new Vector3(x + 0.2f, UpperY + 1.15f, Beam - 0.04f), "mast_lattice", 1.2f);
        b.Barrier(MastFallen[1], gallery, new Vector3(x - 0.3f, UpperY, z - 0.3f), new Vector3(x + 0.3f, UpperY + 0.4f, z + 0.3f), "hull_rust", 0.6f);
        b.Device(new DeviceDef
        {
            Id = MastCharge, Room = gallery, Position = new Vector3(x, UpperY + 0.9f, z - 0.38f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = MastFuseSeconds, Armoured = true,
        });
        b.Lamp("mast.lamp", gallery, new Vector3(x, UpperY + 2.2f, z - 0.5f), RedLamp, 5f);
    }

    /// <summary>
    /// The bridge deck: the passage from the stair's head to the bridge's door, the wheelhouse with its
    /// windows over the whole of her, and the chart room behind it.
    /// </summary>
    private static void BuildBridge(Site s)
    {
        LevelBuilder b = s.Builder;
        string passage = b.Box(Passage, 110f + Wall, 9f + Wall, 125.7f, 11.3f, BridgeY, BridgeTop, CabinLook, Cabin);
        string wheelhouse = b.Box(Wheelhouse, FrontX + Wall, 2f + Wall, 110f, 14f - Wall, BridgeY, BridgeTop, BridgeLook, room => Cabin(room) with { Ambient = new Vector3(0.2f, 0.2f, 0.21f) });
        string chart = b.Box(ChartRoom, 110f + Wall, 2f + Wall, 119.2f, 8.7f, BridgeY, BridgeTop, BridgeLook, Cabin);
        b.Doorway(BridgeHead, passage, new Vector2(124.7f, 9f + Wall / 2f), 1.2f, 2.1f, Frame);
        if (b.Doorway(passage, wheelhouse, BridgeDoor, 1.2f, 2.1f, Frame, HeldDoor).Count == 0)
        {
            s.Trouble.Add("The bridge's door could not be cut.");
        }

        b.Doorway(wheelhouse, chart, new Vector2(110f + Wall / 2f, 5f), 1.1f, 2.1f, Frame, CabinDoor);
        b.Device(new DeviceDef
        {
            Id = BridgeLock, Room = passage, Position = new Vector3(110f + Wall + 0.03f, BridgeY + 1.3f, 9.5f), Kind = DeviceKind.KeyLock, Key = BridgeKey, Door = BridgeDoor, Needed = true, Armoured = true,
        });

        // The windows: three forward, over the gallery and the whole length of her, and one each side.
        // Each is a sliver of open air in the thickness of the wall, glazed on the wheelhouse's side, and
        // open on its far side to the gallery below: so the gallery, the gap, the deck cargo and all of
        // her forward of it are drawn through the glass (R34: the panes were a solid sheet, and nothing
        // lay beyond them to be seen).
        const float sill = 0.9f, glassHead = 2.1f;
        void Window(string id, float x0, float z0, float x1, float z1, params string[] beyond)
        {
            string air = b.Box(id, x0, z0, x1, z1, BridgeY + sill, BridgeY + sill, Outside, room => Open(room) with { RailTexture = "glass_wall", RailHeight = glassHead - sill });
            b.Link(wheelhouse, air, fence: true, head: BridgeY + glassHead);
            foreach (string deck in beyond)
            {
                b.Link(air, deck, head: BridgeY + glassHead);
            }
        }

        Window("wheelhouse.win.1", FrontX, 2.9f, FrontX + Wall, 6f, GalleryPort);
        // The middle one stands over the house's front door, and one stretch of a room's side can have
        // only one opening in it: so it opens onto the gallery at its two ends, either side of the door.
        // That is enough: what is seen through an opening is drawn whole.
        Window("wheelhouse.win.2", FrontX, 6.5f, FrontX + Wall, 9.5f, GalleryPort, GalleryStarboard);
        Window("wheelhouse.win.3", FrontX, 10f, FrontX + Wall, 13.1f, GalleryStarboard);
        Window("wheelhouse.win.port", 104.2f, 2f, 108.8f, 2f + Wall);

        // The telegraph, at the forward windows beside the wheel.
        b.Prop("telegraph.stand", wheelhouse, new Vector3(104.2f, BridgeY, 9.3f), new Vector3(104.6f, BridgeY + 1.05f, 9.7f), "gun_steel", 0.5f);
        b.Device(new DeviceDef
        {
            Id = Telegraph, Room = wheelhouse, Position = new Vector3(104.63f, BridgeY + 1f, 9.5f), Kind = DeviceKind.Brake, UseSeconds = TelegraphSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("RING STOP ENGINES", "STOPPED", "STOP ENGINES: SHE IS LOSING WAY"),
        });

        b.Lamp("passage.lamp.1", passage, new Vector3(121f, BridgeTop - 0.12f, 10.3f), WarmLamp, 8f);
        b.Lamp("passage.lamp.2", passage, new Vector3(113.5f, BridgeTop - 0.12f, 10.3f), RedLamp, 7f);
        b.Lamp("wheelhouse.lamp", wheelhouse, new Vector3(107f, BridgeTop - 0.12f, 8f), RedLamp * 0.8f, 9f);
        b.Lamp("chart.lamp", chart, new Vector3(114.6f, BridgeTop - 0.12f, 5.4f), WarmLamp, 8f);

        // The lee wing, outside the wheelhouse's starboard door, and the stair down aft from it to the boat deck.
        string wing = b.Box(Wing, 104f, 14f, 110f, Beam, BridgeY, HouseTop, Outside, room => Against(room, North, West, South));
        if (b.Doorway(wheelhouse, wing, LeeDoor, 1.1f, 2.1f, Frame, HeldDoor).Count == 0)
        {
            s.Trouble.Add("The lee door could not be cut.");
        }

        IReadOnlyList<string> down = b.Steps("wing.stair", new Vector2(110f, 14f), Vector2.UnitX, Vector2.UnitY, 2f, 14, 0.3f, BridgeY, -0.2f, HouseTop, Outside,
            room => Open(room) with { CeilingY = HouseTop, RailEdges = [2], EdgeTextures = ["ship_house"], TextureMetres = 2.8f });

        // The boat deck, and at its after end the piece the ladder's gate opens off: its own piece of
        // deck, so that the rest of the boat deck's side is a rail with no opening in it.
        string boatDeck = b.Box(BoatDeck, 114.2f, 14f, 124.6f, Beam, UpperY, HouseTop, Outside, room => Against(room, North, South));
        string gateDeck = b.Box(BoatDeckGate, 124.6f, 14f, AftX, Beam, UpperY, HouseTop, Outside, room => Against(room, North, East));
        b.Link(wing, down[0]);
        b.Link(down[^1], boatDeck);
        b.Link(boatDeck, gateDeck);
        b.Lamp("wing.lamp", wing, new Vector3(107f, BridgeY + 2.3f, 14.12f), GreenLamp, 7f);
        b.Lamp("boatdeck.lamp", boatDeck, new Vector3(120f, UpperY + 2.5f, 14.12f), DeckLamp * 0.7f, 10f);
    }

    /// <summary>
    /// The boat: hung in its davits outboard of the boat deck until its falls are worked, then on the
    /// water at the foot of the ladder down her side, whose gate opens when it is. Standing in it ends
    /// the mission.
    /// </summary>
    private static void BuildBoat(Site s)
    {
        LevelBuilder b = s.Builder;
        const float outboard = 17.2f, ladderWide = outboard - Beam;
        Func<RoomDef, RoomDef> side = room => Open(room) with { CeilingY = UpperY + 1.1f, EdgeTextures = ["ship_hull"], TextureMetres = 3f };

        // The ladder's head, its thirty-two steps forward and down along her side, and the grating at its foot.
        string head = b.Box(LadderHead, 124.6f, Beam, AftX, outboard, UpperY, UpperY + 1.1f, GratingLook, room => Open(room) with { RailEdges = [East, South] });
        b.Link(BoatDeckGate, head, GateDoor);
        IReadOnlyList<string> steps = b.Steps("ladder", new Vector2(124.6f, Beam), -Vector2.UnitX, Vector2.UnitY, ladderWide, 32, 0.3f, UpperY, -0.2f, UpperY + 1.1f, GratingLook,
            room => side(room) with { RailEdges = [2] });
        string foot = b.Box(LadderFoot, 113.6f, Beam, 115f, outboard, BoatY, UpperY + 1.1f, GratingLook, room => side(room) with { RailEdges = [West], EdgeTextures = ["ship_hull"] });
        b.Link(head, steps[0]);
        b.Link(steps[^1], foot);

        // The boat's place on the water: a floor under the sea, which nobody stands on. What is stood on
        // is the boat, once it is there. Under the sea and not at it, because the sea leans and lifts
        // (SeaSway) and a patch of it that did not would show.
        string boat = b.Box(Boat, BoatBow, outboard, BoatStern, outboard + BoatBeam, SeaY - 0.75f, SeaY - 0.75f, new RoomLook("hull_rust", "sea_storm", "hull_rust"),
            room => Open(room) with { RailEdges = [North, East, South, West], RailHeight = 0.05f, TextureMetres = 8f });
        b.Link(foot, boat);

        // The boat, twice over: hanging in the davits, which is only looked at and goes down its falls
        // when they are worked (MissionDef.Changes), and on the water, which is solid and is there once
        // the other has arrived. They are the same shape, so one becomes the other unseen.
        float hung = UpperY + 1f;
        BuildBoatAt(b, boat, BoatHung, hung, hung - 0.7f, outboard, solid: false);
        BuildBoatAt(b, boat, BoatDown, BoatY, SeaY - 0.75f, outboard, solid: true);

        // The davits themselves stay: two posts on her side outboard of the rail, an arm from each over
        // the boat, and the falls: a length from each arm to the boat as it hangs, which goes down
        // with it, and the length paid out above that, which is there once it is on the water.
        float armY = UpperY + 3.3f, fallZ = outboard + BoatBeam / 2f, gunwale = 0.55f;
        for (int i = 0; i < DavitsAt.Length; i++)
        {
            float x = DavitsAt[i];
            string name = i == 0 ? "fore" : "aft";
            b.Scenery($"davit.{name}.post", BoatDeck, new Vector3(x - 0.12f, UpperY - 0.6f, Beam + 0.02f), new Vector3(x + 0.12f, armY + 0.1f, Beam + 0.24f), "hull_rust", 1f);
            b.Scenery($"davit.{name}.arm", BoatDeck, new Vector3(x - 0.1f, armY - 0.1f, Beam + 0.02f), new Vector3(x + 0.1f, armY + 0.1f, fallZ + 0.1f), "hull_rust", 1f);
            b.Staged(BoatFalls[i], boat, new Vector3(x - 0.03f, hung + gunwale, fallZ - 0.03f), new Vector3(x + 0.03f, armY - 0.1f, fallZ + 0.03f), "gun_steel", 1f);
            b.Staged(BoatFallsOut[i], boat, new Vector3(x - 0.03f, armY - 0.1f - (hung - BoatY), fallZ - 0.03f), new Vector3(x + 0.03f, armY - 0.1f, fallZ + 0.03f), "gun_steel", 1f);
        }

        b.Prop("boat.falls.drum", BoatDeck, new Vector3(118.9f, UpperY, 14.02f), new Vector3(119.9f, UpperY + 1f, 14.5f), "hull_rust", 0.8f);
        b.Device(new DeviceDef
        {
            Id = Falls, Room = BoatDeck, Position = new Vector3(119.4f, UpperY + 1.2f, 14.53f), Kind = DeviceKind.Recorder, UseSeconds = FallsSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("LOWER THE BOAT", "LOWERED", BoatGoing),
        });

        // What says whose she really is: beside the ladder's head, where a load mark goes, a ring with
        // one line through it, standing upright. Never pointed out.
        b.Scenery("load.mark", head, new Vector3(122.9f, UpperY - 2.5f, Beam - 0.01f), new Vector3(124.5f, UpperY - 0.9f, Beam + 0.02f), "load_mark", 1.6f);
        b.Prop("ladder.lamp.post", head, new Vector3(125.82f, UpperY, Beam + 0.04f), new Vector3(125.96f, UpperY + 2.1f, Beam + 0.18f), "hull_rust", 1f);
        b.Scenery("ladder.lamp.glow", head, new Vector3(125.76f, UpperY + 2.1f, Beam), new Vector3(126f, UpperY + 2.34f, Beam + 0.24f), "lamp_red_glow", 0.3f);
        b.BareLamp("ladder.lamp", head, new Vector3(125.6f, UpperY + 2.2f, Beam + 0.3f), RedLamp, 6f);
        b.BareLamp("ladder.foot.lamp", foot, new Vector3(114.3f, BoatY + 1.6f, Beam + 0.12f), CoolLamp * 0.7f, 7f);
    }
}
