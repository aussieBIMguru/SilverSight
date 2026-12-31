using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SAFEHOUSE (mission 4, R18): number 14, a tenement at dawn, held against three waves while the papers
/// burn. A cellar, a ground floor, three floors of two flats, and the roof.
/// <para>
/// Gavin, 24 Dec 2026: "alternate between two stairwells to force you across the apartments". So the two
/// stairs take turns. The west stair joins the cellar to the ground floor, the first floor to the second
/// and the third to the roof; the east stair joins the ground floor to the first and the second to the
/// third. Everywhere else a stairwell is only a landing. To change floor you cross the building, and the
/// only way across is through the flats: front room, back room, the hole knocked in the party wall, back
/// room, front room.
/// </para>
/// </summary>
public static partial class Safehouse
{
    /// <summary>The id of the pad the level starts at.</summary>
    public const string StartPad = "bay.safehouse";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "safehouse";

    /// <summary>From one floor to the next, and from a floor to its ceiling, in metres.</summary>
    public const float Storey = 3.2f, Ceiling = 2.8f;

    /// <summary>The number of the cellar, the ground floor, the top floor of flats and the roof, as <see cref="FloorY"/> counts them.</summary>
    public const int Cellar = -1, Ground = 0, Top = 3, Roof = 4;

    /// <summary>How high a floor is: −1 the cellar, 0 the ground floor, 1 to 3 the flats, 4 the roof.</summary>
    public static float FloorY(int floor) => floor * Storey;

    /// <summary>The building in plan: 24 m along the street (X) by 12 m deep (Z), the street to the south.</summary>
    public const float Width = 24f, Depth = 12f;

    /// <summary>The thickness of every wall with a door in it.</summary>
    public const float Wall = 0.3f;

    // Along the street: the west stairwell, flat A, flat B, the east stairwell.
    private const float WestX1 = 3.6f, AX0 = 3.9f, AX1 = 11.85f, BX0 = 12.15f, BX1 = 20.1f, EastX0 = 20.4f;

    // Front to back: the front rooms, the back rooms; and how far back a stairwell's landing reaches.
    // (A landing was 6.6 deep, which left 0.6 m to turn in at the head of a flight: a man 0.6 m across
    // wedged there, and a quarter of every wave stood on the top step for good. First hostile review.)
    private const float FrontZ1 = 5.85f, BackZ0 = 6.15f, LandingZ1 = 6f;

    // A flight: sixteen risers of 0.2 on treads of 0.3, 1.7 wide, against the outside wall of its well.
    private const int Risers = 16;
    private const float Rise = Storey / Risers, Tread = 0.3f, FlightWidth = 1.7f, FlightZ1 = LandingZ1 + Risers * Tread;

    /// <summary>The height of a window's sill and of its head above the floor, and half its width.</summary>
    private const float Sill = 1f, Head = 2.1f, HalfWindow = 0.85f;

    /// <summary>The id of the room you leave by, of the stove the papers are burnt in, and of the caretaker.</summary>
    public const string Culvert = "culvert", Stove = "safehouse.stove", Caretaker = "caretaker";

    /// <summary>The hidden evidence (STORY, mission 4): the caretaker's book of everyone who calls, on the table in his front room.</summary>
    public const string VisitorsBook = "safehouse.visitors_book";

    /// <summary>Where the street is, and the yard.</summary>
    public const string Street = "street", Yard = "yard";

    private static readonly RoomLook Flat = new("wallpaper", "timber_wall", "ceiling_plaster");
    private static readonly RoomLook Hall = new("wallpaper", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Well = new("stucco", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Under = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Outside = new("tenement", "cobbles", "concrete_wall");
    private static readonly RoomLook Tiles = new("concrete_wall", "roof_felt", "concrete_wall");
    private static readonly RoomLook Frame = new("door_frame", "floor_tiles", "door_frame");

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Heavy = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.7f);
    private static readonly DoorDef Grating = new(DoorKind.Slide, "grating") { Window = true };

    private static readonly Vector3 WarmLamp = new(1f, 0.78f, 0.5f);
    private static readonly Vector3 DimLamp = new(0.9f, 0.8f, 0.62f);
    private static readonly Vector3 DawnAir = new(0.34f, 0.29f, 0.3f);
    private static readonly Vector3 DawnHorizon = new(0.86f, 0.6f, 0.44f);
    private static readonly Vector3 DawnZenith = new(0.27f, 0.33f, 0.5f);

    /// <summary>The id of a room of a floor: <c>west</c>, <c>east</c>, <c>a.front</c>, <c>a.back</c>, <c>b.front</c> or <c>b.back</c>.</summary>
    public static string Room(int floor, string part) => $"f{floor}.{part}";

    /// <summary>The landing of a stairwell on a floor.</summary>
    public static string Landing(int floor, bool west) => Room(floor, west ? "west" : "east");

    /// <summary>Whether the west stair (true) or the east stair (false) has the flight up from a floor; the roof has none.</summary>
    public static bool WestGoesUpFrom(int floor) => floor is Cellar or 1 or Top;

    /// <summary>Builds the level.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildCellar(b);
        for (int floor = Ground; floor <= Top; floor++)
        {
            BuildFloor(b, floor);
        }

        BuildRoof(b);
        for (int floor = Cellar; floor <= Top; floor++)
        {
            BuildFlight(b, floor, WestGoesUpFrom(floor));
        }

        BuildOutside(b);
        Furnish(b);
        BuildPeople(b);
        BuildMission(b);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // Dawn over the roofs; the ground beyond the walls is only ever seen from a window.
            Sky = new SkyDef(DawnZenith, DawnHorizon, -0.3f, "cobbles", built.Sky.SkyTexture),
            RoundsLeave = true,
            Siege = new SiegeDef
            {
                WaveSeconds = [FirstWaveSeconds, FirstWaveSeconds + WaveGapSeconds, FirstWaveSeconds + WaveGapSeconds * 2f],
                OverSeconds = OverSeconds,
                Warnings = ["MEN IN THE STREET: THEY ARE COMING FOR THE FRONT DOOR", "MORE OF THEM: THE YARD AND THE CELLAR", "BOOTS ON THE NEXT ROOF"],
                Calls = ["THEY ARE AT THE STREET DOOR", "THEY ARE IN THE YARD AND THE CELLAR", "THEY ARE ON THE ROOF"],
                Away = [Street, StreetArch, Yard, YardPassage, Culvert, CulvertTunnel],
                LateCall = LateCall,
                Floors =
                [
                    new SiegeFloor("THE FIRST FLOOR", [Room(1, "a.back"), Room(1, "b.back")]),
                    new SiegeFloor("THE SECOND FLOOR", [Room(2, "a.back"), Room(2, "b.back")]),
                    new SiegeFloor("THE THIRD FLOOR", [Room(3, "a.back"), Room(3, "b.back")]),
                ],
            },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>
    /// When the first wave sets out, the gap to each wave after it, and how long after the last the
    /// attack is called off, in seconds. First guesses: long enough to climb the house and set a bar or two.
    /// </summary>
    public const float FirstWaveSeconds = 40f, WaveGapSeconds = 65f, OverSeconds = 45f;

    /// <summary>Where each wave waits out of sight: an archway off the street, a passage off the yard, the culvert beyond the house, the next roof.</summary>
    public const string StreetArch = "street.arch", YardPassage = "yard.passage", CulvertTunnel = "culvert.tunnel", NextRoof = "roof.next";

    private static RoomDef Indoors(RoomDef room) => room with
    {
        Ambient = new Vector3(0.1f, 0.09f, 0.09f), TextureMetres = Ceiling, RailTexture = "window_pane", RailHeight = Head - Sill,
    };

    private static RoomDef Stairs(RoomDef room) => room with
    {
        Ambient = new Vector3(0.15f, 0.145f, 0.15f), TextureMetres = Ceiling, RailTexture = "window_pane", RailHeight = Head - Sill,
    };

    /// <summary>A flight and the gallery beside it: what stands between them is a banister, not a wall.</summary>
    private static RoomDef Banistered(RoomDef room) => Stairs(room) with { RailTexture = "railing", RailHeight = 1f };

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = DawnAir, Fog = new FogDef(DawnHorizon * 0.8f, 30f, 160f), LightCell = 2f, TextureMetres = Storey,
    };

    /// <summary>A window: a fenced opening onto a sliver of open air just outside the wall.</summary>
    private static void Window(LevelBuilder b, string room, string id, float middle, float y, bool south)
    {
        float near = south ? -0.25f : Depth, far = south ? 0f : Depth + 0.25f;
        string air = b.Box(id, middle - HalfWindow, near, middle + HalfWindow, far, y + Sill, y + Sill, Outside, def => Open(def) with
        {
            RailTexture = "window_pane", RailHeight = Head - Sill,
        });
        b.Link(room, air, fence: true, head: y + Head);
    }

    /// <summary>One floor of flats: two landings, and between them four rooms in a chain.</summary>
    private static void BuildFloor(LevelBuilder b, int floor)
    {
        float y = FloorY(floor), top = y + Ceiling;
        string west = b.Box(Landing(floor, true), 0f, 0f, WestX1, LandingZ1, y, top, Well, Stairs);
        string east = b.Box(Landing(floor, false), EastX0, 0f, Width, LandingZ1, y, top, Well, Stairs);
        string aFront = b.Box(Room(floor, "a.front"), AX0, 0f, AX1, FrontZ1, y, top, floor == Ground ? Hall : Flat, Indoors);
        string aBack = b.Box(Room(floor, "a.back"), AX0, BackZ0, AX1, Depth, y, top, Flat, Indoors);
        string bFront = b.Box(Room(floor, "b.front"), BX0, 0f, BX1, FrontZ1, y, top, Flat, Indoors);
        string bBack = b.Box(Room(floor, "b.back"), BX0, BackZ0, BX1, Depth, y, top, Flat, Indoors);

        // The chain. The party wall between the two back rooms was knocked through years ago.
        b.Doorway(west, aFront, LandingDoor(true), 1.1f, 2.1f, Frame, Heavy);
        b.Doorway(aFront, aBack, new Vector2(8f, 6f), 1f, 2.1f, Frame, Wooden);
        b.Doorway(aBack, bBack, PartyDoor, 1f, 2.1f, Frame, Wooden);
        b.Doorway(bBack, bFront, new Vector2(16f, 6f), 1f, 2.1f, Frame, Wooden);
        b.Doorway(bFront, east, LandingDoor(false), 1.1f, 2.1f, Frame, Heavy);

        // A window on the street for each landing above the ground floor: the stairwells are lit by them.
        if (floor >= 1)
        {
            Window(b, west, $"{west}.win", WestX1 / 2f, y, south: true);
            Window(b, east, $"{east}.win", (EastX0 + Width) / 2f, y, south: true);
        }

        // Windows: two to a room, on the street and on the yard. The ground floor's hall has none.
        foreach ((string room, float x0, bool south) in new[] { (aFront, AX0, true), (bFront, BX0, true), (aBack, AX0, false), (bBack, BX0, false) })
        {
            if (floor == Ground && room == aFront)
            {
                continue;
            }

            for (int i = 0; i < 2; i++)
            {
                // Clear of the street and yard doors, which are in the middle of flat A's wall.
                float middle = x0 + (floor == Ground && room == aBack ? (i == 0 ? 1.6f : 6.6f) : 2f + i * 4f);
                Window(b, room, $"{room}.win{i + 1}", middle, y, south);
            }
        }
    }

    /// <summary>Where the door between a landing and the flat beside it is, in plan.</summary>
    public static Vector2 LandingDoor(bool west) => new(west ? (WestX1 + AX0) / 2f : (BX1 + EastX0) / 2f, 3f);

    /// <summary>Where the door in the party wall between the two back rooms is, in plan.</summary>
    public static Vector2 PartyDoor => new((AX1 + BX0) / 2f, 9f);

    /// <summary>
    /// A flight from a floor to the one above, in the west or the east stairwell: steps up along the
    /// outside wall, a strip across the top, and a gallery back to the landing above.
    /// </summary>
    private static void BuildFlight(LevelBuilder b, int floor, bool west)
    {
        float y = FloorY(floor), up = FloorY(floor + 1);
        bool toRoof = floor == Top;
        float x0 = west ? 0f : EastX0, x1 = west ? WestX1 : Width;
        float flightX = west ? 0f : Width - FlightWidth;
        float galleryX0 = west ? FlightWidth : EastX0, galleryX1 = west ? WestX1 : Width - FlightWidth;
        string name = $"stair.{(west ? "w" : "e")}{floor}";

        IReadOnlyList<string> steps = b.Steps(
            name, new Vector2(flightX, LandingZ1), Vector2.UnitY, Vector2.UnitX, FlightWidth, Risers, Tread, y, Rise, up + Ceiling, Well, Banistered);
        Func<RoomDef, RoomDef> above = toRoof ? RoofRoom : Stairs;
        float head = toRoof ? up + Parapet : up + Ceiling;
        string top = b.Box($"{name}.top", x0, FlightZ1, x1, Depth, up, head, toRoof ? Tiles : Well, above);
        string gallery = b.Box($"{name}.gallery", galleryX0, LandingZ1, galleryX1, FlightZ1, up, head, toRoof ? Tiles : Well, toRoof ? RoofRoom : Banistered);
        b.Link(Landing(floor, west), steps[0]);
        b.Link(steps[^1], top);
        b.Link(top, gallery);
        b.Link(gallery, Landing(floor + 1, west));

        // The gallery looks down on the flight over a banister: seen and shot through, never climbed.
        if (!toRoof)
        {
            foreach (string step in steps)
            {
                b.Link(step, gallery, fence: true);
            }
        }
        if (toRoof)
        {
            b.Link(gallery, RoofMain);
            b.Link(top, RoofMain);
            RoofHeads.OverStair(b, gallery, Landing(Roof, west), FlightWidth, LandingZ1, FlightZ1, up, up + Ceiling, "concrete_wall");
        }
        else
        {
            b.Lamp($"{name}.lamp", gallery, new Vector3((galleryX0 + galleryX1) / 2f, up + Ceiling - 0.15f, 9f), DimLamp, 7f);
        }

        // A lamp on the ceiling over the middle of the flight, so the steps can be read. (It was a
        // ceiling fitting stuck out from the wall in mid-air.)
        b.Lamp($"{name}.flight", steps[Risers / 2], new Vector3(flightX + FlightWidth / 2f, up + Ceiling - 0.15f, LandingZ1 + Risers * Tread / 2f), DimLamp, 8.5f);
    }

    /// <summary>The id of the open roof, and how high its parapet is.</summary>
    public const string RoofMain = "roof";

    private const float Parapet = 1.1f;

    private static RoomDef RoofRoom(RoomDef room) => Open(room) with { RailHeight = Parapet };

    /// <summary>The roof: flat, tarred, with a parapet. The west stair comes up onto it.</summary>
    private static void BuildRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        string head = b.Box(Landing(Roof, true), 0f, 0f, WestX1, LandingZ1, y, y + Parapet, Tiles, RoofRoom);
        string main = b.Box(RoofMain, WestX1, 0f, Width, Depth, y, y + Parapet, Tiles, RoofRoom);
        b.Link(head, main);

        // The next house's roof, level with this one: the third wave waits on it behind a chimney stack.
        string next = b.Box(NextRoof, Width, 0f, Width + 9f, Depth, y, y + Parapet, Tiles, RoofRoom);
        b.Link(main, next);
    }

    /// <summary>The cellar: the foot of the west stair, the coal, the boiler, and the culvert that is the way out.</summary>
    private static void BuildCellar(LevelBuilder b)
    {
        float y = FloorY(Cellar), top = y + Ceiling;
        RoomDef Dark(RoomDef room) => room with { Ambient = new Vector3(0.11f, 0.105f, 0.11f), TextureMetres = Ceiling, Hum = 0.6f };
        string west = b.Box(Landing(Cellar, true), 0f, 0f, WestX1, LandingZ1, y, top, Under, Dark);
        string coal = b.Box("cellar.coal", AX0, 0f, AX1, Depth, y, top, Under, Dark);
        string boiler = b.Box("cellar.boiler", BX0, 0f, BX1, Depth, y, top, Under, Dark);
        string culvert = b.Box(Culvert, EastX0, 4.5f, Width + 3f, 7.5f, y, y + 2.2f, Under, Dark);
        b.Doorway(west, coal, LandingDoor(true), 1.1f, 2.1f, Frame, Heavy);
        b.Doorway(coal, boiler, new Vector2((AX1 + BX0) / 2f, 6f), 1.1f, 2.1f, Frame, Wooden);
        b.Doorway(boiler, culvert, new Vector2((BX1 + EastX0) / 2f, 6f), 1.1f, 2f, Frame, Grating);

        // The culvert runs on under the next house to the canal: the cellar's men come up it.
        string tunnel = b.Box(CulvertTunnel, Width + 3f, 4.5f, Width + 13f, 7.5f, y, y + 2.2f, Under, Dark);
        b.Link(culvert, tunnel);
        b.Lamp("culvert.far.lamp", tunnel, new Vector3(Width + 12.4f, y + 2.05f, 6f), new Vector3(0.35f, 0.5f, 0.6f), 4.5f, breakable: false);
        b.Lamp("cellar.west.lamp", west, new Vector3(1.8f, top - 0.15f, 3f), DimLamp, 5.5f);
        b.Lamp("cellar.coal.lamp", coal, new Vector3(7.9f, top - 0.15f, 4f), DimLamp, 7.5f);
        b.Lamp("cellar.coal.lamp.2", coal, new Vector3(7.9f, top - 0.15f, 9.5f), DimLamp, 6.5f);
        b.Lamp("cellar.boiler.lamp.2", boiler, new Vector3(18.6f, top - 0.15f, 6f), new Vector3(0.5f, 0.85f, 0.6f), 5.5f);
        b.Lamp("cellar.boiler.lamp.3", boiler, new Vector3(16.1f, top - 0.15f, 10f), DimLamp, 6.5f);
        b.Lamp("cellar.boiler.lamp", boiler, new Vector3(16.1f, top - 0.15f, 6f), new Vector3(1f, 0.5f, 0.25f), 7f);
        b.Lamp("culvert.lamp", culvert, new Vector3(Width + 1f, y + 2.05f, 6f), new Vector3(0.4f, 0.6f, 0.7f), 5f);
    }

    /// <summary>The street in front and the yard behind: walled in to the height of the house on every side.</summary>
    private static void BuildOutside(LevelBuilder b)
    {
        float high = FloorY(Roof) + 0.8f;
        // The far side of each is drawn as a rail the height of a house front. It looks the same, and
        // it makes them rooms that are seen from any window or from the roof, as the open air is: the
        // street and the yard are down there to look at. (They cannot be shot into from a window, nor seen out of from below: a round that leaves the rooms is gone, RoundsLeave. Stacked
        // windows cannot each open onto one room's edge. See the round file.)
        string street = b.Box(Street, -6f, -9f, Width + 6f, -Wall, 0f, high, Outside, room => Open(room) with
        {
            RailEdges = [LevelBuilder.North], RailHeight = high, RailTexture = "tenement", RailMetres = Storey, EdgeTextures = [null, null, "stucco", null],
        });
        string yard = b.Box(Yard, 0f, Depth + Wall, Width, Depth + 8f, 0f, high, Outside, room => Open(room) with
        {
            RailEdges = [LevelBuilder.South], RailHeight = high, RailTexture = "tenement", RailMetres = Storey, EdgeTextures = ["stucco", null, null, null],
        });
        b.Doorway(Room(Ground, "a.front"), street, StreetDoor, 1.3f, 2.2f, Frame, Heavy);
        b.Doorway(Room(Ground, "a.back"), yard, YardDoor, 1.1f, 2.1f, Frame, Heavy);

        // Where the first two waves wait: a carriage arch at the street's east end, a passage out of the yard's.
        RoomDef Shadowed(RoomDef room) => room with { Ambient = new Vector3(0.06f, 0.055f, 0.06f), TextureMetres = Storey };
        string arch = b.Box(StreetArch, Width + 6f, -6.6f, Width + 13f, -3.4f, 0f, 3.2f, Outside, Shadowed);
        string passage = b.Box(YardPassage, Width, Depth + 1.2f, Width + 5f, Depth + 3.8f, 0f, 2.8f, Outside, Shadowed);
        b.Link(street, arch);
        b.Link(yard, passage);

        // Each lamp hangs on an arm clear of its post, so the post does not shadow its own foot.
        b.Lamp("street.lamp", street, new Vector3(4f, 4.6f, -2.5f), new Vector3(1f, 0.8f, 0.5f), 12f);
        b.Lamp("street.lamp.2", street, new Vector3(20f, 4.6f, -2.5f), new Vector3(1f, 0.8f, 0.5f), 12f);
        b.Lamp("yard.lamp", yard, new Vector3(12f, 3.4f, Depth + Wall + 0.1f), DimLamp, 9f);
    }

    /// <summary>Where the street door and the yard door are, in plan.</summary>
    public static Vector2 StreetDoor => new(8f, -Wall / 2f);

    /// <inheritdoc cref="StreetDoor"/>
    public static Vector2 YardDoor => new(8f, Depth + Wall / 2f);
}
