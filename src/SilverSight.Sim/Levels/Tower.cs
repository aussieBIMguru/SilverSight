using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// TOWER (mission 11, R27): the offices of Calder &amp; Voss Mineral Survey, a city tower at night. You are
/// put down on the roof and go down, floor by floor, to the street: the penthouse, the executive floor,
/// the records floor, the trading floor, the lobby.
/// <para>
/// Gavin, 24 Dec 2026: "an office tower where we hunt down the location of the base of operations", and
/// of every level, "too broad/open so you can bypass a lot of them". So there is one way down. The two
/// stairs take turns, as SAFEHOUSE's do: the west stair joins the roof to the penthouse, the executive
/// floor to the records floor and the trading floor to the lobby; the east stair joins the penthouse to
/// the executive floor and the records floor to the trading floor. To change floor you cross the
/// building, and the only way across is through its three rooms in a row. The lifts are shut for the
/// night and stay shut.
/// </para>
/// <para>
/// Quiet at the top, loud at the bottom. What you came for is in the strongroom on the records floor;
/// taking it trips the building, and the rest is a fight down (<c>Tower.People.cs</c>).
/// </para>
/// </summary>
public static partial class Tower
{
    /// <summary>The id of the pad the level starts at.</summary>
    public const string StartPad = "bay.tower";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "tower";

    /// <summary>The front company's name, as SUMMIT's ending gives it.</summary>
    public const string Company = "Calder & Voss Mineral Survey";

    /// <summary>From one floor to the next, and from a floor to its ceiling, in metres.</summary>
    public const float Storey = 3.6f, Ceiling = 3f;

    /// <summary>The floors, as <see cref="FloorY"/> counts them.</summary>
    public const int Lobby = 0, Trading = 1, Records = 2, Executive = 3, Penthouse = 4, Roof = 5;

    /// <summary>How high a floor is.</summary>
    public static float FloorY(int floor) => floor * Storey;

    /// <summary>The building in plan: 34 m along the street (X) by 14 m deep (Z), the street to the south.</summary>
    public const float Width = 34f, Depth = 14f;

    /// <summary>The thickness of every wall with a door in it.</summary>
    public const float Wall = 0.3f;

    // Along the street: the west stairwell, rooms A, B and C, the east stairwell.
    private const float WestX1 = 3.6f, AX0 = 3.9f, AX1 = 12.85f, BX0 = 13.15f, BX1 = 20.85f, CX0 = 21.15f, CX1 = 30.1f, EastX0 = 30.4f;

    // Front to back: the three rooms, then the small rooms behind them; and how far back a landing reaches.
    private const float ChainZ1 = 9.85f, SideZ0 = 10.15f, LandingZ1 = 6f;

    // A flight: eighteen risers of 0.2 on treads of 0.3, 1.7 wide, against the outside wall of its well.
    private const int Risers = 18;
    private const float Rise = Storey / Risers, Tread = 0.3f, FlightWidth = 1.7f, FlightZ1 = LandingZ1 + Risers * Tread;

    /// <summary>The height of a window's sill and of its head above the floor, and half its width.</summary>
    private const float Sill = 0.9f, Head = 2.5f, HalfWindow = 1.2f;

    /// <summary>Where the street is: reaching it ends the mission.</summary>
    public const string Street = "street";

    /// <summary>The id of the open roof, and how high its parapet is.</summary>
    public const string RoofMain = "roof";

    private const float Parapet = 1.1f;

    private static readonly RoomLook Office = new("wall_damask", "carpet_red", "ceiling_panels");
    private static readonly RoomLook Plain = new("stucco", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Marble = new("wall_stone", "floor_marble", "ceiling_panels");
    private static readonly RoomLook Well = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Vault = new("metal_panel", "concrete_floor", "metal_panel");
    private static readonly RoomLook Outside = new("concrete_wall", "quay_concrete", "concrete_wall");
    private static readonly RoomLook Top = new("concrete_wall", "roof_felt", "concrete_wall");
    private static readonly RoomLook Frame = new("door_frame", "floor_tiles", "door_frame");

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    private static readonly Vector3 OfficeLamp = new(0.95f, 0.92f, 0.82f);
    private static readonly Vector3 DeskLamp = new(1f, 0.8f, 0.5f);
    private static readonly Vector3 StairLamp = new(0.7f, 0.8f, 0.75f);
    private static readonly Vector3 NightAir = new(0.13f, 0.14f, 0.19f);
    private static readonly Vector3 CityGlow = new(0.3f, 0.22f, 0.2f);
    private static readonly Vector3 NightZenith = new(0.03f, 0.035f, 0.07f);

    /// <summary>The id of a room of a floor: <c>west</c>, <c>east</c>, <c>a</c>, <c>b</c>, <c>c</c>, or one of the small rooms behind them.</summary>
    public static string Room(int floor, string part) => $"f{floor}.{part}";

    /// <summary>The landing of a stairwell on a floor.</summary>
    public static string Landing(int floor, bool west) => Room(floor, west ? "west" : "east");

    /// <summary>Whether the west stair (true) or the east stair (false) has the flight up from a floor.</summary>
    public static bool WestGoesUpFrom(int floor) => floor % 2 == 0;

    /// <summary>
    /// The small rooms behind the three in a row: the floor, its name, its west and east sides, which
    /// of the three it opens off, and where along the wall its door is.
    /// </summary>
    private static readonly (int Floor, string Part, float X0, float X1, string Off, float DoorX)[] SideRooms =
    [
        (Penthouse, "a.bar", 4.2f, 8.6f, "a", 6.4f),
        (Penthouse, "c.private", 23.6f, 29.8f, "c", 27f),
        (Executive, "a.pantry", 4.2f, 8.6f, "a", 6.4f),
        (Executive, "b.files", 13.5f, 20.5f, "b", 17f),
        (Records, "b.guardroom", 13.5f, 20.5f, "b", 17f),
        (Trading, "b.server", 13.5f, 20.5f, "b", 17f),
        (Trading, "c.kitchen", 23.6f, 29.8f, "c", 27f),
        (Lobby, "a.post", 4.2f, 8.6f, "a", 6.4f),
    ];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            BuildFloor(b, floor);
        }

        BuildRoof(b);
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            BuildFlight(b, floor, WestGoesUpFrom(floor));
        }

        BuildOutside(b);
        Furnish(b);
        BuildPeople(b);
        BuildMission(b);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built with
        {
            // The city at night: the ground beyond the walls is only ever seen from a window or the roof.
            Sky = new SkyDef(NightZenith, CityGlow, -0.3f, "quay_concrete", built.Sky.SkyTexture),
            RoundsLeave = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>How bright a floor's rooms are with nothing lit: the top two are dark for the night, the lower ones are worked in.</summary>
    private static Vector3 AmbientOf(int floor) => floor >= Executive ? new Vector3(0.1f, 0.1f, 0.12f) : new Vector3(0.12f, 0.12f, 0.13f);

    private static Func<RoomDef, RoomDef> Indoors(int floor) => room => room with
    {
        Ambient = AmbientOf(floor), TextureMetres = Ceiling, RailTexture = "window_pane", RailHeight = Head - Sill,
    };

    private static RoomDef Stairs(RoomDef room) => room with
    {
        Ambient = new Vector3(0.13f, 0.14f, 0.14f), TextureMetres = Ceiling, RailTexture = "railing", RailHeight = 1f,
    };

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightAir, Fog = new FogDef(CityGlow * 0.6f, 40f, 220f), LightCell = 2f, TextureMetres = Storey,
    };

    private static RoomDef RoofRoom(RoomDef room) => Open(room) with { RailHeight = Parapet };

    /// <summary>A window: a fenced opening onto a sliver of open air just outside the wall.</summary>
    private static void Window(LevelBuilder b, string room, string id, float middle, float y)
    {
        string air = b.Box(id, middle - HalfWindow, -0.25f, middle + HalfWindow, 0f, y + Sill, y + Sill, Outside, def => Open(def) with
        {
            RailTexture = "window_pane", RailHeight = Head - Sill,
        });
        b.Link(room, air, fence: true, head: y + Head);
    }

    /// <summary>The look of a floor's three rooms.</summary>
    private static RoomLook LookOf(int floor, string part) => floor switch
    {
        Lobby => Marble,
        Records => part == "c" ? Vault : Plain,
        Trading => Plain,
        _ => Office,
    };

    /// <summary>Where along Z the door between rooms A and B is on a floor, and the one between B and C: they take turns, so no floor is one straight line.</summary>
    public static float DoorZ(int floor, bool aToB) => (floor % 2 == 0) == aToB ? 2.6f : 7.4f;

    /// <summary>Where the door between a landing and the room beside it is, in plan.</summary>
    public static Vector2 LandingDoor(bool west) => new(west ? (WestX1 + AX0) / 2f : (CX1 + EastX0) / 2f, 3f);

    /// <summary>One floor: two landings, three rooms in a row between them, and the small rooms behind.</summary>
    private static void BuildFloor(LevelBuilder b, int floor)
    {
        float y = FloorY(floor), top = y + Ceiling;
        string west = b.Box(Landing(floor, true), 0f, 0f, WestX1, LandingZ1, y, top, Well, Stairs);
        string east = b.Box(Landing(floor, false), EastX0, 0f, Width, LandingZ1, y, top, Well, Stairs);
        string a = b.Box(Room(floor, "a"), AX0, 0f, AX1, ChainZ1, y, top, LookOf(floor, "a"), Indoors(floor));
        string mid = b.Box(Room(floor, "b"), BX0, 0f, BX1, ChainZ1, y, top, LookOf(floor, "b"), Indoors(floor));
        string c = b.Box(Room(floor, "c"), CX0, 0f, CX1, ChainZ1, y, top, LookOf(floor, "c"), Indoors(floor));

        // The row. Stair doors are steel fire doors; the rest are the offices' own.
        b.Doorway(west, a, LandingDoor(true), 1.2f, 2.2f, Frame, Steel);
        b.Doorway(a, mid, new Vector2((AX1 + BX0) / 2f, DoorZ(floor, aToB: true)), 1.2f, 2.2f, Frame, Wooden);
        b.Doorway(mid, c, new Vector2((BX1 + CX0) / 2f, DoorZ(floor, aToB: false)), 1.2f, 2.2f, Frame, floor == Records ? Steel : Wooden);
        b.Doorway(c, east, LandingDoor(false), 1.2f, 2.2f, Frame, Steel);

        foreach ((int onFloor, string part, float x0, float x1, string off, float doorX) in SideRooms)
        {
            if (onFloor == floor)
            {
                string side = b.Box(Room(floor, part), x0, SideZ0, x1, Depth, y, top, Plain, Indoors(floor));
                b.Doorway(Room(floor, off), side, new Vector2(doorX, (ChainZ1 + SideZ0) / 2f), 1f, 2.1f, Frame, Wooden);
            }
        }

        // Windows on the street, two to a room, above the lobby.
        if (floor >= Trading)
        {
            foreach ((string room, float first) in new[] { (a, 6.3f), (mid, 15.1f), (c, 23.7f) })
            {
                for (int i = 0; i < 2; i++)
                {
                    Window(b, room, $"{room}.win{i + 1}", first + i * 3.8f, y);
                }
            }
        }
    }

    /// <summary>
    /// A flight from a floor to the one above, in the west or the east stairwell: steps up along the
    /// outside wall, a strip across the top, and a gallery back to the landing above.
    /// </summary>
    private static void BuildFlight(LevelBuilder b, int floor, bool west)
    {
        float y = FloorY(floor), up = FloorY(floor + 1);
        bool toRoof = floor == Penthouse;
        float x0 = west ? 0f : EastX0, x1 = west ? WestX1 : Width;
        float flightX = west ? 0f : Width - FlightWidth;
        float galleryX0 = west ? FlightWidth : EastX0, galleryX1 = west ? WestX1 : Width - FlightWidth;
        string name = $"stair.{(west ? "w" : "e")}{floor}";

        IReadOnlyList<string> steps = b.Steps(
            name, new Vector2(flightX, LandingZ1), Vector2.UnitY, Vector2.UnitX, FlightWidth, Risers, Tread, y, Rise, up + Ceiling, Well, Stairs);
        Func<RoomDef, RoomDef> above = toRoof ? RoofRoom : Stairs;
        float head = toRoof ? up + Parapet : up + Ceiling;
        string top = b.Box($"{name}.top", x0, FlightZ1, x1, Depth, up, head, toRoof ? Top : Well, above);
        string gallery = b.Box($"{name}.gallery", galleryX0, LandingZ1, galleryX1, FlightZ1, up, head, toRoof ? Top : Well, above);
        b.Link(Landing(floor, west), steps[0]);
        b.Link(steps[^1], top);
        b.Link(top, gallery);
        b.Link(gallery, Landing(floor + 1, west));

        // The gallery looks down on the flight over a rail: seen and shot through, never climbed.
        if (!toRoof)
        {
            foreach (string step in steps)
            {
                b.Link(step, gallery, fence: true);
            }

            b.Lamp($"{name}.lamp", gallery, new Vector3((galleryX0 + galleryX1) / 2f, up + Ceiling - 0.15f, 9f), StairLamp, 7f);
        }
        else
        {
            b.Link(gallery, RoofMain);
            b.Link(top, RoofMain);
        }

        b.Lamp($"{name}.flight", steps[Risers / 2], new Vector3(flightX + FlightWidth / 2f, up + Ceiling - 0.15f, LandingZ1 + Risers * Tread / 2f), StairLamp, 8.5f);
    }

    /// <summary>The roof: flat, felted, with a parapet. The west stair goes down from it.</summary>
    private static void BuildRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        string head = b.Box(Landing(Roof, true), 0f, 0f, WestX1, LandingZ1, y, y + Parapet, Top, RoofRoom);
        string main = b.Box(RoofMain, WestX1, 0f, Width, Depth, y, y + Parapet, Top, RoofRoom);
        b.Link(head, main);
    }

    /// <summary>The street in front, walled in; and the city beyond it, which is only looked at.</summary>
    private static void BuildOutside(LevelBuilder b)
    {
        float high = FloorY(Roof) + 0.8f;
        // The building's own front is drawn as the street's north rail, the height of the tower: seen
        // from the street, and never from a window (a window opens on its own sliver of air).
        string street = b.Box(Street, -6f, -10f, Width + 6f, -Wall, 0f, high, Outside, room => Open(room) with
        {
            RailEdges = [LevelBuilder.North], RailHeight = high, RailTexture = "tower_night", EdgeTextures = [null, null, "concrete_wall", null],
        });
        b.Doorway(Room(Lobby, "c"), street, StreetDoor, 1.6f, 2.3f, Frame, new DoorDef(DoorKind.Slide, "glass", OpenSeconds: 0.6f) { Window = true });
        b.Lamp("street.lamp", street, new Vector3(8f, 4.6f, -3f), new Vector3(1f, 0.8f, 0.5f), 12f);
        b.Lamp("street.lamp.2", street, new Vector3(26f, 4.6f, -3f), new Vector3(1f, 0.8f, 0.5f), 12f);

        // The skyline: other towers, lit and unlit, across the street and to either side. Looked at only.
        (float X, float Z, float W, float D, float H, string Skin)[] city =
        [
            (-30f, -62f, 18f, 14f, 46f, "tower_night"), (-6f, -70f, 14f, 14f, 64f, "tower_night"), (14f, -58f, 20f, 12f, 38f, "window_dark"),
            (40f, -66f, 16f, 14f, 72f, "tower_night"), (62f, -56f, 18f, 12f, 44f, "tower_night"), (-52f, -40f, 16f, 16f, 30f, "window_dark"),
            (70f, -30f, 16f, 18f, 52f, "tower_night"), (-58f, 2f, 14f, 22f, 58f, "tower_night"), (76f, 10f, 14f, 20f, 36f, "window_dark"),
            (-40f, 44f, 22f, 14f, 50f, "tower_night"), (2f, 52f, 18f, 14f, 68f, "tower_night"), (30f, 48f, 16f, 12f, 40f, "window_dark"), (56f, 46f, 20f, 14f, 56f, "tower_night"),
        ];
        for (int i = 0; i < city.Length; i++)
        {
            (float x, float z, float w, float d, float h, string skin) = city[i];
            b.Scenery($"city.{i + 1}", street, new Vector3(x, -0.3f, z), new Vector3(x + w, h, z + d), skin, 12f);
        }
    }

    /// <summary>Where the street door is, in plan.</summary>
    public static Vector2 StreetDoor => new(25.6f, -Wall / 2f);
}
