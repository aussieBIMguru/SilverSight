using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// TOWER (mission 11, R27; rebuilt in R29's review): the offices of Calder &amp; Voss Mineral Survey, a city
/// tower at night. You are put down on the roof and go down, floor by floor, to the street: the
/// penthouse, the executive floor, the records floor, the trading floor, the lobby.
/// <para>
/// Gavin, 24 Dec 2026: "an office tower where we hunt down the location of the base of operations", and
/// of every level, "too broad/open so you can bypass a lot of them". So there is one way down. The two
/// stairs take turns, as SAFEHOUSE's do: the west stair joins the roof to the penthouse, the executive
/// floor to the records floor and the trading floor to the lobby; the east stair joins the penthouse to
/// the executive floor and the records floor to the trading floor. To change floor you cross the
/// building, and the only way across is through its rooms in a row.
/// </para>
/// <para>
/// The review (25 Dec 2026) found it "a few small dim boxes" with "no windows where it matters". So the
/// floor is 46 m by 22, its street side is glass from knee to head on every floor, the back rooms are
/// glazed too, the trading floor is one hall with a raised gallery, and the lobby is two storeys high
/// behind a glass front. The lifts stand open and lit until the building is tripped; then they shut.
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

    /// <summary>From one floor to the next, and from a floor to its ceiling, in metres. The lobby is two storeys.</summary>
    public const float Storey = 3.6f, Ceiling = 3f, LobbyCeiling = 6.6f;

    /// <summary>The floors, as <see cref="FloorY"/> counts them.</summary>
    public const int Lobby = 0, Trading = 1, Records = 2, Executive = 3, Penthouse = 4, Roof = 5;

    /// <summary>How high a floor is: the lobby takes two storeys, so everything above it is one higher.</summary>
    public static float FloorY(int floor) => floor == Lobby ? 0f : (floor + 1) * Storey;

    /// <summary>The building in plan: 46 m along the street (X) by 22 m deep (Z), the street in front of Z = 0.</summary>
    public const float Width = 46f, Depth = 22f;

    /// <summary>The thickness of every wall with a door in it.</summary>
    public const float Wall = 0.3f;

    // Along the street: the west stairwell, the floor between, the east stairwell.
    private const float WestX1 = 3.6f, AX0 = 3.9f, FX1 = Width - 3.9f, EastX0 = Width - 3.6f;

    // Front to back: the rooms in a row, then the rooms behind them; and how far back a landing reaches.
    private const float ChainZ1 = 13.85f, SideZ0 = 14.15f, LandingZ1 = 6f;

    // A step of a flight: 0.2 up on a tread of 0.3, 1.7 wide, against the outside wall of its well.
    private const float Rise = 0.2f, Tread = 0.3f, FlightWidth = 1.7f, FlightTop = 2.6f;

    /// <summary>The height of a window's sill and of its head above the floor: glass from the knee to over the head.</summary>
    private const float Sill = 0.4f, Head = 2.8f;

    /// <summary>The lobby's glass front: from a kerb of stone to well up the hall.</summary>
    private const float FrontSill = 0.3f, FrontHead = 5.5f;

    /// <summary>Where the street is: reaching it ends the mission.</summary>
    public const string Street = "street";

    /// <summary>The id of the open roof, and how high its parapet is.</summary>
    public const string RoofMain = "roof";

    private const float Parapet = 1.1f;

    private static readonly RoomLook Flat = new("wallpaper", "parquet", "ceiling_plaster");
    private static readonly RoomLook Panelled = new("wall_panelled", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Office = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook Plain = new("wall_office", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Marble = new("marble_wall", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook Well = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Vault = new("metal_panel", "concrete_floor", "metal_panel");
    private static readonly RoomLook LiftCar = new("wall_panelled", "carpet_red", "ceiling_panels");
    private static readonly RoomLook Outside = new("tower_night", "asphalt", "concrete_wall");
    private static readonly RoomLook Top = new("concrete_wall", "roof_felt", "concrete_wall");
    private static readonly RoomLook Frame = new("door_frame", "floor_tiles", "door_frame");

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef Glazed = new(DoorKind.Slide, "glass", OpenSeconds: 0.6f) { Window = true };

    /// <summary>A lift's doors: open and waiting until the alarm, then shut for good.</summary>
    private static readonly DoorDef LiftDoors = new(DoorKind.Slide, "lift_door", OpenSeconds: 0.9f, HoldSeconds: 0f, StartsOpen: true) { ShutsOnAlarm = true };

    private static readonly Vector3 OfficeLamp = new(0.95f, 0.92f, 0.82f);
    private static readonly Vector3 DeskLamp = new(1f, 0.8f, 0.5f);
    private static readonly Vector3 StairLamp = new(0.7f, 0.8f, 0.75f);
    private static readonly Vector3 NightAir = new(0.24f, 0.25f, 0.32f);
    private static readonly Vector3 CityGlow = new(0.3f, 0.22f, 0.2f);
    private static readonly Vector3 NightZenith = new(0.03f, 0.035f, 0.07f);

    /// <summary>The id of a room of a floor: <c>west</c>, <c>east</c>, <c>a</c>, <c>b</c>, <c>c</c>, or one of the rooms behind them.</summary>
    public static string Room(int floor, string part) => $"f{floor}.{part}";

    /// <summary>The landing of a stairwell on a floor.</summary>
    public static string Landing(int floor, bool west) => Room(floor, west ? "west" : "east");

    /// <summary>Whether the west stair (true) or the east stair (false) has the flight up from a floor.</summary>
    public static bool WestGoesUpFrom(int floor) => floor % 2 == 0;

    /// <summary>How many steps the flight up from a floor has.</summary>
    public static int Risers(int floor) => (int)MathF.Round((FloorY(floor + 1) - FloorY(floor)) / Rise);

    /// <summary>How far back the flight up from a floor runs: where its top strip begins.</summary>
    public static float FlightZ1(int floor) => LandingZ1 + Risers(floor) * Tread;

    /// <summary>
    /// Where each floor's rooms in a row are cut: the east side of room A and the east side of room B.
    /// Room C runs on to the east stair. (The lobby has no room C: its hall is the whole east end.)
    /// </summary>
    public static (float AX1, float BX1) Cuts(int floor) => floor switch
    {
        Penthouse => (17.85f, 28.85f),
        Executive => (13.85f, 27.85f),
        Records => (13.85f, 30.85f),
        Trading => (9.85f, 37.85f),
        _ => (11.85f, Width - Wall),
    };

    /// <summary>How far back the trading hall's floor runs, where its gallery begins, and how high the gallery stands.</summary>
    public const float HallZ1 = 17.5f, GalleryZ0 = 19f, GalleryRise = 0.72f;

    /// <summary>The lift: where its car is in plan, on every floor.</summary>
    public const float LiftX0 = 4.6f, LiftX1 = 6.6f, LiftZ1 = 15.7f;

    /// <summary>
    /// The rooms behind the row: the floor, its name, its west and east sides, which of the row it
    /// opens off, where along the wall its door is, and its look.
    /// </summary>
    private static readonly (int Floor, string Part, float X0, float X1, string Off, float DoorX, RoomLook Look)[] SideRooms =
    [
        (Penthouse, "a.bar", 8.2f, 17.6f, "a", 12.6f, Flat),
        (Penthouse, "c.private", 29.6f, 41.8f, "c", 35.6f, Flat),
        (Executive, "a.pantry", 8.2f, 13.6f, "a", 10.8f, Plain),
        (Executive, "b.boardroom", 14.4f, 30f, "b", 21f, Panelled),
        (Records, "b.guardroom", 15f, 24f, "b", 19.4f, Plain),
        (Records, "b.sorting", 24.6f, 30.6f, "b", 27.6f, Plain),
    ];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildOutside(b);
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            BuildFloor(b, floor);
        }

        BuildRoof(b);
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            BuildFlight(b, floor, WestGoesUpFrom(floor));
        }

        BuildFront(b);
        Furnish(b);
        BuildPeople(b);
        BuildMission(b);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // The city at night: the ground beyond the walls is only ever seen from a window or the roof.
            Sky = new SkyDef(NightZenith, CityGlow, -0.3f, "asphalt", built.Sky.SkyTexture),
            RoundsLeave = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>How bright a floor's rooms are with nothing lit: the top two are dim for the night, the lower ones are worked in.</summary>
    private static Vector3 AmbientOf(int floor) => floor >= Executive ? new Vector3(0.24f, 0.23f, 0.25f) : new Vector3(0.32f, 0.32f, 0.34f);

    private static Func<RoomDef, RoomDef> Indoors(int floor) => room => room with
    {
        Ambient = AmbientOf(floor), TextureMetres = Ceiling, RailTexture = "glass_wall", RailHeight = Head - Sill,
    };

    private static RoomDef Stairs(RoomDef room) => room with
    {
        Ambient = new Vector3(0.24f, 0.25f, 0.25f), TextureMetres = Ceiling, RailTexture = "railing", RailHeight = 1f,
    };

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightAir, Fog = new FogDef(CityGlow * 0.6f, 60f, 260f), LightCell = 2f, TextureMetres = Storey,
    };

    private static RoomDef RoofRoom(RoomDef room) => Open(room) with { RailHeight = Parapet };

    /// <summary>
    /// A window: a fenced opening onto a sliver of open air just outside the wall, at the front of the
    /// building or at its back. From sill to head it is glass.
    /// </summary>
    private static void Window(LevelBuilder b, string room, string id, float x0, float x1, float y, bool front)
    {
        float z0 = front ? -0.25f : Depth, z1 = front ? 0f : Depth + 0.25f;
        string air = b.Box(id, x0, z0, x1, z1, y + Sill, y + Sill, Outside, def => Open(def) with
        {
            RailTexture = "glass_wall", RailHeight = Head - Sill,
        });
        b.Link(room, air, fence: true, head: y + Head);
    }

    /// <summary>Glazes a room's outside wall from one X to another, in bays of about five metres with a pier between.</summary>
    private static void Glaze(LevelBuilder b, string room, float x0, float x1, float y, bool front)
    {
        const float Pier = 0.5f;
        float length = x1 - x0 - Pier;
        int bays = Math.Max(1, (int)MathF.Floor(length / 5.2f));
        float bay = (length - Pier * (bays - 1)) / bays;
        for (int i = 0; i < bays; i++)
        {
            float from = x0 + Pier / 2f + i * (bay + Pier);
            Window(b, room, $"{room}.{(front ? "win" : "back")}{i + 1}", from, from + bay, y, front);
        }
    }

    /// <summary>The look of a floor's rooms in a row.</summary>
    private static RoomLook LookOf(int floor, string part) => floor switch
    {
        Lobby => Marble,
        Trading => part == "b" ? Office : Marble,
        Records => part == "c" ? Vault : Office,
        Executive => Panelled,
        _ => Flat,
    };

    /// <summary>Where along Z the door between rooms A and B is on a floor, and the one between B and C: they take turns, so no floor is one straight line.</summary>
    public static float DoorZ(int floor, bool aToB) => (floor % 2 == 0) == aToB ? 3.4f : 10.6f;

    /// <summary>Where the door between a landing and the room beside it is, in plan.</summary>
    public static Vector2 LandingDoor(bool west) => new(west ? (WestX1 + AX0) / 2f : (FX1 + EastX0) / 2f, 3f);

    /// <summary>One floor: its landings, its rooms in a row between them, the rooms behind, the lift, the glass.</summary>
    private static void BuildFloor(LevelBuilder b, int floor)
    {
        float y = FloorY(floor), top = y + Ceiling;
        (float ax1, float bx1) = Cuts(floor);
        string west = b.Box(Landing(floor, true), 0f, 0f, WestX1, LandingZ1, y, top, Well, Stairs);
        string a = b.Box(Room(floor, "a"), AX0, 0f, ax1, ChainZ1, y, top, LookOf(floor, "a"), Indoors(floor));
        b.Doorway(west, a, LandingDoor(true), 1.2f, 2.2f, Frame, Steel);
        BuildLift(b, floor, a);

        if (floor == Lobby)
        {
            BuildLobby(b, a);
            return;
        }

        string east = b.Box(Landing(floor, false), EastX0, 0f, Width, LandingZ1, y, top, Well, Stairs);
        float bz1 = floor == Trading ? HallZ1 : ChainZ1;
        string mid = b.Box(Room(floor, "b"), ax1 + Wall, 0f, bx1, bz1, y, top, LookOf(floor, "b"), Indoors(floor));
        string c = b.Box(Room(floor, "c"), bx1 + Wall, 0f, FX1, ChainZ1, y, top, LookOf(floor, "c"), Indoors(floor));

        // The row. Stair doors are steel fire doors; the trading hall's are glass; the rest are the offices' own.
        DoorDef inner = floor == Trading ? Glazed : Wooden;
        b.Doorway(a, mid, new Vector2(ax1 + Wall / 2f, DoorZ(floor, aToB: true)), floor == Trading ? 1.8f : 1.2f, 2.2f, Frame, inner);
        b.Doorway(mid, c, new Vector2(bx1 + Wall / 2f, DoorZ(floor, aToB: false)), floor == Trading ? 1.8f : 1.2f, 2.2f, Frame, floor == Records ? Steel : inner);
        b.Doorway(c, east, LandingDoor(false), 1.2f, 2.2f, Frame, Steel);

        foreach ((int onFloor, string part, float x0, float x1, string off, float doorX, RoomLook look) in SideRooms)
        {
            if (onFloor == floor)
            {
                string side = b.Box(Room(floor, part), x0, SideZ0, x1, Depth, y, top, look, Indoors(floor));
                b.Doorway(Room(floor, off), side, new Vector2(doorX, (ChainZ1 + SideZ0) / 2f), 1.2f, 2.2f, Frame, Wooden);

                // The back of the building is glass too, but for the guard room.
                if (part != "b.guardroom")
                {
                    Glaze(b, side, x0, x1, y, front: false);
                }
            }
        }

        // The street side is glass the length of the floor; a strongroom has none.
        Glaze(b, a, AX0, ax1, y, front: true);
        Glaze(b, mid, ax1 + Wall, bx1, y, front: true);
        if (floor != Records)
        {
            Glaze(b, c, bx1 + Wall, FX1, y, front: true);
        }

        if (floor == Trading)
        {
            BuildGallery(b, mid, y, top, ax1 + Wall, bx1);
        }
    }

    /// <summary>
    /// The lift: a car behind room A's back wall on every floor, its doors open and its lamp lit. They
    /// shut when the alarm rings (<see cref="DoorDef.ShutsOnAlarm"/>). It goes nowhere: nobody rides it.
    /// </summary>
    private static void BuildLift(LevelBuilder b, int floor, string a)
    {
        float y = FloorY(floor);
        string car = b.Box(Room(floor, "lift"), LiftX0, ChainZ1, LiftX1, LiftZ1, y, y + 2.4f, LiftCar, room => room with
        {
            Ambient = new Vector3(0.2f, 0.19f, 0.16f), TextureMetres = 2.4f,
        });
        b.Link(a, car, LiftDoors, head: y + 2.2f);
        b.Lamp($"f{floor}.lift.lamp", car, new Vector3((LiftX0 + LiftX1) / 2f, y + 2.3f, (ChainZ1 + LiftZ1) / 2f), DeskLamp, 4.5f, breakable: false);
    }

    /// <summary>
    /// The trading hall's gallery: a strip of floor along the back, four steps up at either end, behind a
    /// rail. From it the whole hall is seen, and from the hall its edge is a wall to stand behind.
    /// </summary>
    private static void BuildGallery(LevelBuilder b, string hall, float y, float top, float x0, float x1)
    {
        const int Steps = 4;
        const float Run = 2.85f, StepTread = (GalleryZ0 - HallZ1) / Steps;
        Func<RoomDef, RoomDef> railed = room => Indoors(Trading)(room) with { RailTexture = "railing", RailHeight = 1f };
        string gallery = b.Box(Room(Trading, "b.gallery"), x0, GalleryZ0, x1, Depth, y + GalleryRise, top, Office, room => Indoors(Trading)(room));
        string edge = b.Box(Room(Trading, "b.edge"), x0 + Run, HallZ1, x1 - Run, GalleryZ0, y, top, Office, railed);
        b.Link(hall, edge);
        b.Link(edge, gallery, fence: true);
        foreach ((string name, float from) in new[] { ("b.steps.w", x0), ("b.steps.e", x1 - Run) })
        {
            IReadOnlyList<string> steps = b.Steps(
                Room(Trading, name), new Vector2(from, HallZ1), Vector2.UnitY, Vector2.UnitX, Run, Steps, StepTread, y, GalleryRise / Steps, top, Office, railed);
            b.Link(hall, steps[0]);
            b.Link(steps[^1], gallery);
            foreach (string step in steps)
            {
                b.Link(step, edge, fence: true);
            }
        }

        Glaze(b, gallery, x0, x1, y + GalleryRise - Sill + 0.3f, front: false);
    }

    /// <summary>
    /// The lobby: the lift hall at the foot of the west stair, and beyond it the great hall, two storeys
    /// high, the whole east end of the building, with the night desk's office behind the lifts.
    /// </summary>
    private static void BuildLobby(LevelBuilder b, string liftHall)
    {
        (float ax1, float bx1) = Cuts(Lobby);
        string hall = b.Box(Room(Lobby, "b"), ax1 + Wall, 0f, bx1, Depth, 0f, LobbyCeiling, Marble, room => room with
        {
            Ambient = new Vector3(0.4f, 0.39f, 0.37f), TextureMetres = 3.3f, RailTexture = "glass_wall", RailHeight = FrontHead - FrontSill,
        });
        b.Doorway(liftHall, hall, new Vector2(ax1 + Wall / 2f, 7f), 4f, 2.7f, Frame);
        string post = b.Box(Room(Lobby, "a.post"), AX0, 16f, ax1, Depth, 0f, Ceiling, Plain, Indoors(Lobby));
        b.Doorway(hall, post, new Vector2(ax1 + Wall / 2f, 19f), 1.2f, 2.2f, Frame, Wooden);
    }

    /// <summary>The lobby's two street doors, in plan, and the drum of the revolving door between them.</summary>
    public static Vector2 StreetDoor => new(24.6f, -Wall / 2f);

    /// <inheritdoc cref="StreetDoor"/>
    public static Vector2 StreetDoorEast => new(32.4f, -Wall / 2f);

    /// <summary>
    /// The lobby's front: glass from a stone kerb to well up the hall, in bays between stone piers, a
    /// sliding door either side of a revolving one that is locked for the night.
    /// </summary>
    private static void BuildFront(LevelBuilder b)
    {
        string hall = Room(Lobby, "b");
        (float X0, float X1)[] bays = [(13f, 17.6f), (18.2f, 22.8f), (26.4f, 30.6f), (34.2f, 38.8f), (39.4f, 44f)];
        for (int i = 0; i < bays.Length; i++)
        {
            string pane = b.Box($"f0.front{i + 1}", bays[i].X0, -Wall, bays[i].X1, 0f, FrontSill, FrontHead, Marble, room => room with
            {
                Ambient = NightAir, RailTexture = "glass_wall", RailHeight = 0.02f,
            });
            b.Link(hall, pane, fence: true);
            b.Link(pane, Street, fence: true);
        }

        b.Doorway(hall, Street, StreetDoor, 1.8f, 2.4f, Frame, Glazed);

        // The second: two doorways between the same pair of rooms would share a name, so this one is
        // its own piece of threshold with the door on the hall's side of it.
        string threshold = b.Box("f0.front.door.e", StreetDoorEast.X - 0.9f, -Wall, StreetDoorEast.X + 0.9f, 0f, 0f, 2.4f, Frame);
        b.Link(hall, threshold, Glazed);
        b.Link(threshold, Street);
    }

    /// <summary>
    /// A flight from a floor to the one above, in the west or the east stairwell: steps up along the
    /// outside wall, a strip across the top, and a gallery back to the landing above.
    /// </summary>
    private static void BuildFlight(LevelBuilder b, int floor, bool west)
    {
        float y = FloorY(floor), up = FloorY(floor + 1);
        bool toRoof = floor == Penthouse;
        int risers = Risers(floor);
        float flightZ1 = FlightZ1(floor);
        float x0 = west ? 0f : EastX0, x1 = west ? WestX1 : Width;
        float flightX = west ? 0f : Width - FlightWidth;
        float galleryX0 = west ? FlightWidth : EastX0, galleryX1 = west ? WestX1 : Width - FlightWidth;
        string name = $"stair.{(west ? "w" : "e")}{floor}";

        IReadOnlyList<string> steps = b.Steps(
            name, new Vector2(flightX, LandingZ1), Vector2.UnitY, Vector2.UnitX, FlightWidth, risers, Tread, y, Rise, up + Ceiling, Well, Stairs);
        Func<RoomDef, RoomDef> above = toRoof ? RoofRoom : Stairs;
        float head = toRoof ? up + Parapet : up + Ceiling;
        string top = b.Box($"{name}.top", x0, flightZ1, x1, flightZ1 + FlightTop, up, head, toRoof ? Top : Well, above);
        string gallery = b.Box($"{name}.gallery", galleryX0, LandingZ1, galleryX1, flightZ1, up, head, toRoof ? Top : Well, above);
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

            b.Lamp($"{name}.lamp", gallery, new Vector3((galleryX0 + galleryX1) / 2f, up + Ceiling - 0.15f, (LandingZ1 + flightZ1) / 2f), StairLamp, 8f);
        }
        else
        {
            b.Link(gallery, RoofMain);
            b.Link(top, RoofMain);
            b.Link(top, "roof.west");
            RoofHeads.OverStair(b, gallery, Landing(Roof, west), FlightWidth, LandingZ1, flightZ1, up, up + Ceiling, "concrete_wall");
        }

        for (int lamp = 0; lamp < (risers > 20 ? 2 : 1); lamp++)
        {
            int at = risers > 20 ? risers / 4 + lamp * risers / 2 : risers / 2;
            b.Lamp($"{name}.flight{lamp + 1}", steps[at], new Vector3(flightX + FlightWidth / 2f, up + Ceiling - 0.15f, LandingZ1 + at * Tread), StairLamp, 9f);
        }
    }

    /// <summary>The roof: flat, felted, with a parapet. The west stair goes down from it.</summary>
    private static void BuildRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        string head = b.Box(Landing(Roof, true), 0f, 0f, WestX1, LandingZ1, y, y + Parapet, Top, RoofRoom);
        string main = b.Box(RoofMain, WestX1, 0f, Width, Depth, y, y + Parapet, Top, RoofRoom);
        string west = b.Box("roof.west", 0f, FlightZ1(Penthouse) + FlightTop, WestX1, Depth, y, y + Parapet, Top, RoofRoom);
        b.Link(head, main);
        b.Link(west, main);
    }

    /// <summary>The street in front, walled in by the city; and the skyline beyond it, which is only looked at.</summary>
    private static void BuildOutside(LevelBuilder b)
    {
        float high = FloorY(Roof) + 0.8f;

        // The building's own front above the lobby's glass is the street's wall on that side; the other
        // three sides are the buildings opposite and the ends of the block.
        b.Box(Street, -10f, -18f, Width + 10f, -Wall, 0f, high, Outside, room => Open(room) with
        {
            RailTexture = "glass_wall", RailHeight = FrontHead - FrontSill, TextureMetres = 7.2f,
        });

        // The skyline: other towers, lit and unlit, across the street and to either side. Looked at only.
        (float X, float Z, float W, float D, float H, string Skin)[] city =
        [
            (-34f, -74f, 18f, 14f, 46f, "tower_night"), (-8f, -82f, 14f, 14f, 64f, "tower_night"), (14f, -70f, 20f, 12f, 38f, "window_dark"),
            (40f, -78f, 16f, 14f, 72f, "tower_night"), (64f, -68f, 18f, 12f, 44f, "tower_night"), (-58f, -48f, 16f, 16f, 30f, "window_dark"),
            (78f, -40f, 16f, 18f, 52f, "tower_night"), (-64f, 2f, 14f, 22f, 58f, "tower_night"), (86f, 10f, 14f, 20f, 36f, "window_dark"),
            (-44f, 54f, 22f, 14f, 50f, "tower_night"), (-14f, 70f, 16f, 14f, 78f, "tower_night"), (6f, 60f, 18f, 14f, 68f, "tower_night"),
            (34f, 56f, 16f, 12f, 40f, "window_dark"), (60f, 54f, 20f, 14f, 56f, "tower_night"), (22f, 84f, 14f, 14f, 90f, "tower_night"),
            (-30f, -30f, 12f, 10f, 26f, "tower_night"), (70f, -22f, 12f, 12f, 34f, "tower_night"),

            // Across the street, and behind the building: near enough to fill a window.
            (-14f, -34f, 22f, 15f, 34f, "tower_lit"), (10f, -36f, 20f, 17f, 54f, "tower_lit"), (32f, -33f, 26f, 14f, 42f, "tower_lit"),
            (-10f, 30f, 22f, 14f, 46f, "tower_lit"), (16f, 34f, 20f, 14f, 32f, "tower_lit"), (40f, 31f, 20f, 14f, 58f, "tower_lit"),
        ];
        for (int i = 0; i < city.Length; i++)
        {
            (float x, float z, float w, float d, float h, string skin) = city[i];
            b.Scenery($"city.{i + 1}", Street, new Vector3(x, -0.3f, z), new Vector3(x + w, h, z + d), skin, skin == "tower_lit" ? 24f : 12f);
        }
    }
}
