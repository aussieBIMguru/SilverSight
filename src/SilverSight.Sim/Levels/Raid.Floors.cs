using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The four floors at the top, the stairs between them, and the roof.
public static partial class Raid
{
    /// <summary>The tenth floor: where the lift lets you out, the big office, the passage, and the dead end with the computer in it.</summary>
    public static readonly string LiftHall = Room(Offices, "hall"), OpenPlan = Room(Offices, "open"), Passage = Room(Offices, "passage"), Records = Room(Offices, "records"), TenEast = Room(Offices, "side");

    /// <summary>The eleventh: the operations room, the servers off it, and the two dead ends with a file in each.</summary>
    public static readonly string Ops = Room(Operations, "ops"), Servers = Room(Operations, "servers"), Booth = Room(Operations, "booth"), Cables = Room(Operations, "cables");

    /// <summary>The twelfth: the armoury and its range, the lobby before the vault, the beams, and the vault.</summary>
    public static readonly string Armoury = Room(VaultFloor, "armoury"), Range = Room(VaultFloor, "range"), VaultLobby = Room(VaultFloor, "lobby"), Beams = Room(VaultFloor, "beams"), Vault = Room(VaultFloor, "vault"), TwelveEast = Room(VaultFloor, "back");

    /// <summary>The thirteenth: the ante-room, the boardroom with the windows, and the way to the roof.</summary>
    public static readonly string Ante = Room(Directors, "ante"), Board = Room(Directors, "board"), ThirteenWest = Room(Directors, "back");

    /// <summary>The roof, the window cleaners' stage that hangs off its east side, and the air beyond it.</summary>
    public const string RoofMain = "roof", Stage = "stage", Air = "air";

    /// <summary>The stage's gate, in plan.</summary>
    public static readonly Vector2 StageGate = new(Width, 12f);

    /// <summary>The door from the twelfth floor to the stair up, which having the plans lets go.</summary>
    public static readonly Vector2 VaultStairDoor = LandingDoor(west: false);

    /// <summary>Where along Z the passage of beams runs, and where along X it begins and ends.</summary>
    public const float BeamsZ0 = 14f, BeamsZ1 = 18.5f, BeamsX0 = 22.3f, BeamsX1 = 31f;

    /// <summary>The boardroom's windows that men come in by: the west side of each, and how wide it is.</summary>
    public static readonly float[] BoardWindows = [12.4f, 16.6f, 20.8f, 25f];

    /// <inheritdoc cref="BoardWindows"/>
    public const float BoardWindowWide = 2f;

    /// <summary>How much brighter the lamps above are than those below: people work here. A first guess.</summary>
    private const float UpstairsLight = 1.6f;

    /// <summary>How much brighter the open air is on the roof than in the yard. A first guess.</summary>
    private const float RoofGlow = 1.9f;

    /// <summary>Where the roof's lamps stand.</summary>
    private static readonly (float X, float Z)[] RoofLamps = [(9f, 7.6f), (24f, 20f), (37f, 9f)];

    private static void BuildFloors(LevelBuilder b)
    {
        BuildTen(b);
        BuildEleven(b);
        BuildTwelve(b);
        BuildThirteen(b);
        BuildCar(b, 3, LiftHall, caged: false);
    }

    /// <summary>One room of a numbered floor, with its lamps.</summary>
    private static string Part(LevelBuilder b, int floor, string id, float x0, float z0, float x1, float z1, RoomLook look, Vector3 light, float ambient = 0.32f)
    {
        float y = FloorY(floor);
        b.Box(id, x0, z0, x1, z1, y, y + Ceiling, look, Lit(ambient, "glass_wall", Head - Sill));
        int across = Math.Max(1, (int)((x1 - x0) / 7f)), deep = Math.Max(1, (int)((z1 - z0) / 7f));
        Lamps(b, id, [.. Enumerable.Range(0, across).Select(i => x0 + (i + 0.5f) * (x1 - x0) / across)], [.. Enumerable.Range(0, deep).Select(i => z0 + (i + 0.5f) * (z1 - z0) / deep)], y + Ceiling - 0.1f, light * UpstairsLight, 9f);
        return id;
    }

    private static void Well(LevelBuilder b, int floor, bool west, string beside, DoorDef? door = null)
    {
        float y = FloorY(floor);
        string landing = b.Box(Landing(floor, west), west ? 0f : EastX0, 0f, west ? WestX1 : Width, LandingZ1, y, y + Ceiling, Concrete, Lit(0.24f));
        b.Doorway(beside, landing, LandingDoor(west), 1.2f, 2.2f, Frame, door ?? FireDoor);
    }

    private static void BuildTen(LevelBuilder b)
    {
        Part(b, Offices, LiftHall, 14f, 0f, 26f, BackZ1, Office, Strip);
        Part(b, Offices, OpenPlan, 0f, FrontZ0, FX1, Depth, Office, Strip, 0.28f);
        Part(b, Offices, Passage, 8.3f, 0f, 13.7f, BackZ1, Office, Strip);
        Part(b, Offices, Records, 0f, 0f, 8f, BackZ1, Office, Warm);
        Part(b, Offices, TenEast, 26.3f, 0f, FX1, BackZ1, Office, Strip);
        b.Doorway(LiftHall, OpenPlan, new Vector2(20f, 9.15f), 1.8f, 2.2f, Frame, OfficeDoor);
        b.Doorway(OpenPlan, Passage, new Vector2(11f, 9.15f), 1.2f, 2.2f, Frame, OfficeDoor);
        b.Doorway(Passage, Records, new Vector2(8.15f, 4.5f), 1.2f, 2.2f, Frame, OfficeDoor);
        b.Doorway(OpenPlan, TenEast, new Vector2(33f, 9.15f), 1.2f, 2.2f, Frame, OfficeDoor);
        Well(b, Offices, west: false, TenEast);
        float y = FloorY(Offices);
        Glaze(b, OpenPlan, LevelBuilder.South, 0f, FX1, y);
        Glaze(b, OpenPlan, LevelBuilder.West, FrontZ0, Depth, y);
        Glaze(b, Records, LevelBuilder.West, 0f, BackZ1, y);
        BuildFlight(b, Offices);
    }

    private static void BuildEleven(LevelBuilder b)
    {
        string ante = Part(b, Operations, Room(Operations, "ante"), 26.3f, 0f, FX1, BackZ1, WarRoom, Strip);
        Part(b, Operations, Ops, 12.3f, FrontZ0, FX1, Depth, WarRoom, WarLight, 0.24f);
        Part(b, Operations, Servers, 14f, 0f, 26f, BackZ1, Steel, WarLight, 0.24f);
        string hall = Part(b, Operations, Room(Operations, "hall"), AX0, FrontZ0, 12f, Depth, WarRoom, Strip);
        string back = Part(b, Operations, Room(Operations, "back"), AX0, 0f, 13.7f, BackZ1, WarRoom, Strip);
        Part(b, Operations, Cables, 0f, WellZ1 + Wall, WestX1, Depth, Works, Sodium);
        Part(b, Operations, Booth, EastX0, WellZ1 + Wall, Width, Depth, Office, Warm, 0.2f);
        Well(b, Operations, west: false, ante);
        Well(b, Operations, west: true, back);
        b.Doorway(ante, Ops, new Vector2(31f, 9.15f), 1.8f, 2.2f, Frame, FireDoor);
        b.Doorway(Ops, Servers, new Vector2(20f, 9.15f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(Ops, hall, new Vector2(12.15f, 20.5f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(hall, back, new Vector2(7f, 9.15f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(hall, Cables, new Vector2(3.75f, 18f), 1f, 2.2f, Frame, FireDoor);
        b.Doorway(Ops, Booth, new Vector2(36.25f, 18f), 1f, 2.2f, Frame, OfficeDoor);
        Glaze(b, hall, LevelBuilder.South, AX0, 12f, FloorY(Operations));
        BuildFlight(b, Operations);
    }

    private static void BuildTwelve(LevelBuilder b)
    {
        string entry = Part(b, VaultFloor, Room(VaultFloor, "entry"), AX0, 0f, 13.7f, BackZ1, WarRoom, Strip);
        Part(b, VaultFloor, Armoury, AX0, FrontZ0, 16f, Depth, Steel, Strip, 0.28f);
        Part(b, VaultFloor, Range, 0f, WellZ1 + Wall, WestX1, Depth, Concrete, Strip);
        Part(b, VaultFloor, VaultLobby, 16.3f, FrontZ0, 22f, Depth, WarRoom, Strip);
        Part(b, VaultFloor, Beams, BeamsX0, BeamsZ0, BeamsX1, BeamsZ1, Steel, WarLight, 0.17f);
        Part(b, VaultFloor, Vault, 31.3f, 11f, FX1, 22f, Steel, Warm, 0.24f);
        Part(b, VaultFloor, TwelveEast, 14f, 0f, FX1, BackZ1, WarRoom, Strip);
        Well(b, VaultFloor, west: true, entry);
        Well(b, VaultFloor, west: false, TwelveEast, FireDoor with { Locked = true });
        b.Doorway(entry, Armoury, new Vector2(9f, 9.15f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(Armoury, Range, new Vector2(3.75f, 22.5f), 1f, 2.2f, Frame, FireDoor);
        b.Doorway(Armoury, VaultLobby, new Vector2(16.15f, 20.5f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(VaultLobby, TwelveEast, new Vector2(19f, 9.15f), 1.2f, 2.2f, Frame, FireDoor);
        b.Doorway(VaultLobby, Beams, new Vector2(22.15f, 16.25f), 1.8f, 2.2f, Frame);
        b.Doorway(Beams, Vault, new Vector2(31.15f, 16.25f), 1.8f, 2.2f, Frame);
        BuildFlight(b, VaultFloor);
    }

    private static void BuildThirteen(LevelBuilder b)
    {
        const float boardZ0 = 12.3f;
        float y = FloorY(Directors);
        Part(b, Directors, Ante, 22.3f, 0f, FX1, 12f, Panelled, Warm);
        Part(b, Directors, Board, 10.3f, boardZ0, 30f, Depth, Panelled, Warm, 0.28f);
        Part(b, Directors, ThirteenWest, AX0, 0f, 22f, 12f, Panelled, Warm);
        Well(b, Directors, west: false, Ante);
        Well(b, Directors, west: true, ThirteenWest);
        b.Doorway(Ante, Board, new Vector2(27.5f, 12.15f), 1.8f, 2.2f, Frame, OfficeDoor);
        b.Doorway(Board, ThirteenWest, new Vector2(12.5f, 12.15f), 1.2f, 2.2f, Frame, OfficeDoor);
        for (int i = 0; i < BoardWindows.Length; i++)
        {
            b.BreachWindow($"pane.board.{i + 1}", Board, LevelBuilder.South, BoardWindows[i], BoardWindows[i] + BoardWindowWide, y + Sill, y + Head, Top, Open);
            b.Pad($"land.board.{i + 1}", Board, new Vector3(BoardWindows[i] + BoardWindowWide / 2f, y, Depth - 1.4f), 0f);
        }

        BuildFlight(b, Directors);
    }

    /// <summary>The flight up from a floor, in whichever well has it: as TOWER's, a run of steps, a strip across the top, and a gallery back.</summary>
    private static void BuildFlight(LevelBuilder b, int floor)
    {
        bool west = WestGoesUpFrom(floor), toRoof = floor + 1 == Roof;
        float y = FloorY(floor), up = FloorY(floor + 1), x0 = west ? 0f : EastX0, x1 = west ? WestX1 : Width, flightX = west ? 0f : Width - FlightWidth;
        float galleryX0 = west ? FlightWidth : EastX0, galleryX1 = west ? WestX1 : Width - FlightWidth, head = up + (toRoof ? Parapet : Ceiling);
        string name = $"stair.{floor}";
        Func<RoomDef, RoomDef> stair = Lit(0.24f), above = toRoof ? RoofRoom : stair;
        IReadOnlyList<string> steps = b.Steps(name, new Vector2(flightX, LandingZ1), Vector2.UnitY, Vector2.UnitX, FlightWidth, (int)MathF.Round(Storey / Rise), Tread, y, Rise, up + Ceiling, Concrete, stair);
        string top = b.Box($"{name}.top", x0, FlightZ1, x1, WellZ1, up, head, toRoof ? Top : Concrete, above);
        string gallery = b.Box($"{name}.gallery", galleryX0, LandingZ1, galleryX1, FlightZ1, up, head, toRoof ? Top : Concrete, above);
        b.Link(Landing(floor, west), steps[0]);
        b.Link(steps[^1], top);
        b.Link(top, gallery);
        b.Lamp($"{name}.flight", steps[steps.Count / 2], new Vector3(flightX + FlightWidth / 2f, up + Ceiling - 0.15f, (LandingZ1 + FlightZ1) / 2f), Strip, 9f);
        if (toRoof)
        {
            return;
        }

        foreach (string step in steps)
        {
            b.Link(step, gallery, fence: true);
        }

        b.Lamp($"{name}.lamp", gallery, new Vector3((galleryX0 + galleryX1) / 2f, up + Ceiling - 0.15f, (LandingZ1 + FlightZ1) / 2f), Strip, 7f);
    }

    /// <summary>The flights join the landings above them, which must exist first.</summary>
    private static void JoinFlights(LevelBuilder b)
    {
        for (int floor = Offices; floor < Roof; floor++)
        {
            b.Link($"stair.{floor}.gallery", Landing(floor + 1, WestGoesUpFrom(floor)));
        }
    }

    // Up here a whole city's windows light the place: the street has only its own lamps.
    private static RoomDef RoofRoom(RoomDef room) => Open(room) with { RailHeight = Parapet, Ambient = NightAir * RoofGlow, SceneryCell = 16f };

    private static void BuildRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        string head = b.Box(Landing(Roof, west: true), 0f, 0f, WestX1, LandingZ1, y, y + Parapet, Top, RoofRoom);
        b.Box(RoofMain, WestX1, 0f, Width, Depth, y, y + Parapet, Top, RoofRoom);
        string corner = b.Box("roof.west", 0f, WellZ1, WestX1, Depth, y, y + Parapet, Top, RoofRoom);
        b.Link(head, RoofMain);
        b.Link(corner, RoofMain);
        b.Link($"stair.{Directors}.gallery", RoofMain);
        b.Link($"stair.{Directors}.top", RoofMain);
        b.Link($"stair.{Directors}.top", corner);
        JoinFlights(b);
        RoofHeads.OverStair(b, $"stair.{Directors}.gallery", head, FlightWidth, LandingZ1, FlightZ1, y, y + Ceiling, "concrete_wall");

        // The window cleaners' stage: a caged platform over the edge with a gate to it, and nothing on its far side.
        b.Box(Stage, Width, 10.8f, Width + 1.4f, 13.2f, y, y + 2.3f, Steel, room => Open(room) with { OpenSky = false, RailTexture = "gate_mesh", RailHeight = Parapet });
        b.Link(RoofMain, Stage, new DoorDef(DoorKind.Slide, "gate_mesh", OpenSeconds: 0.7f, HoldSeconds: 0f, Locked: true), head: y + 2.2f);
        b.Box(Air, Width + 1.4f, 0f, AvenueX0, Depth, PodiumY, PodiumY, Top, Open);
        b.Link(Stage, Air);
        BuildAvenue(b);
        foreach ((float x, float z) in RoofLamps)
        {
            b.Lamp($"roof.lamp.{x:0}", RoofMain, new Vector3(x, y + 2.7f, z), Sodium * 3.2f, 14f);
        }
    }

    /// <summary>A window: a fenced opening on to a sliver of open air outside the wall.</summary>
    private static void Glaze(LevelBuilder b, string room, int side, float from, float to, float y)
    {
        const float pier = 0.5f, deep = 0.25f;
        float length = to - from - pier;
        int bays = Math.Max(1, (int)(length / 4.4f));
        float bay = (length - pier * (bays - 1)) / bays;
        for (int i = 0; i < bays; i++)
        {
            float a = from + pier / 2f + i * (bay + pier), z = a + bay;
            (float X0, float Z0, float X1, float Z1) air = side == LevelBuilder.South ? (a, Depth, z, Depth + deep) : side == LevelBuilder.West ? (-deep, a, 0f, z) : (Width, a, Width + deep, z);
            string outside = b.Box($"{room}.win{side}.{i + 1}", air.X0, air.Z0, air.X1, air.Z1, y + Sill, y + Sill, Top, def => Open(def) with { RailTexture = "glass_wall", RailHeight = Head - Sill });
            b.Link(room, outside, fence: true, head: y + Head);
        }
    }
}
