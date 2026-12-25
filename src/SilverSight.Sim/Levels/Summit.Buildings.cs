using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands on the mountain below the dome: the cable-car station, the three gates and their readers,
// the staff block, the uplink dish, the floodlights of each stage and the breaker that puts them out.
public static partial class Summit
{
    /// <summary>The ids of the rooms you can go into.</summary>
    public const string Station = "station.hall", Staff = "terrace.staff", Dome = "summit.dome";

    /// <summary>The galleries either side of the dome's door, where the marksmen are.</summary>
    public static IReadOnlyList<string> Galleries { get; } = ["dome.gallery.west", "dome.gallery.east"];

    /// <summary>The uplink dish, as the thing a blast takes away, and the place its charge goes.</summary>
    public const string Dish = "uplink.dish", DishCharge = "uplink.charge";

    /// <summary>The guidance data, as carried once copied, and the terminal's place for the copier.</summary>
    public const string Guidance = "summit.guidance_data", GuidanceSpot = "staff.terminal.copier";

    /// <summary>The breakers: the road's is by the first gate, the terrace's by the second, the summit's in the staff block.</summary>
    public const string RoadBreaker = "breaker.road", TerraceBreaker = "breaker.terrace", SummitBreaker = "breaker.summit";

    /// <summary>The floodlights of each stage, which its breaker powers.</summary>
    public static IReadOnlyList<string> RoadFloods { get; } = ["flood.road.1", "flood.road.2", "flood.road.3", "flood.road.4", "flood.road.5", "flood.road.6"];

    /// <inheritdoc cref="RoadFloods"/>
    public static IReadOnlyList<string> TerraceFloods { get; } = ["flood.terrace.1", "flood.terrace.2", "flood.terrace.3"];

    /// <inheritdoc cref="RoadFloods"/>
    public static IReadOnlyList<string> SummitFloods { get; } = ["flood.summit.1", "flood.summit.2", "flood.summit.3"];

    /// <summary>The middle of the dish in plan.</summary>
    public static readonly Vector2 DishAt = new(50f, 80f);

    /// <summary>
    /// The three gates, each a wall right across the way with one door in it, as the line of X the wall
    /// stands on: at the foot of the road, at its head, and at the foot of the last ramp.
    /// </summary>
    public const float GateStationX = 64f, GateRoadX = 24f, GateTerraceX = 66f, GateThick = 0.5f;

    /// <summary>The gates' doors, as points in plan on their doorways.</summary>
    public static readonly Vector2 GateStation = new(GateStationX + GateThick / 2f, 18f), GateRoad = new(GateRoadX + GateThick / 2f, 60f), GateTerrace = new(GateTerraceX + GateThick / 2f, 101f);

    /// <summary>The readers that open them: blue, amber and red, each on the side you come to.</summary>
    public const string StationReader = "reader.gate.station", RoadReader = "reader.gate.road", TerraceReader = "reader.gate.terrace";

    /// <summary>The dome's door, as a point in plan: shut until the dish is down.</summary>
    public static Vector2 DomeDoor => new(34f, DomeBox.Z0 - Wall / 2f);

    // Insides, as west, north, east, south.
    private static readonly (float X0, float Z0, float X1, float Z1) StationBox = (5f, 4f, 25f, 18f), StaffBox = (12f, 86f, 36f, 100f), DomeBox = (23f, 123f, 45f, 145f);

    private static readonly DoorDef GateDoor = new(DoorKind.Slide, "door_blast", OpenSeconds: 1.1f, HoldSeconds: 0f, Locked: true, Window: true);

    /// <summary>What must stand on the ground before it is laid: the buildings' outsides, and the blocks the galleries are on.</summary>
    private static void BuildBlocks(Site s)
    {
        foreach ((string id, (float x0, float z0, float x1, float z1), string outside) in ((string, (float, float, float, float), string)[])
            [(Station, StationBox, "shed_iron"), (Staff, StaffBox, "concrete_wall"), (Dome, DomeBox, "concrete_wall")])
        {
            s.Rock(id, x0 - Wall, z0 - Wall, x1 + Wall, z1 + Wall, outside);
        }

        for (int i = 0; i < GalleryBoxes.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = GalleryBoxes[i];
            s.YardOf("s").Solid(Galleries[i] + ".block", x0, z0, x1, z1, "concrete_wall");
        }
    }

    private static string Inside(Site s, string id, (float X0, float Z0, float X1, float Z1) box, float floor, float height, RoomLook look, Vector2 door, DoorDef? leaf = null)
    {
        LevelBuilder b = s.Builder;
        string room = b.Box(id, box.X0, box.Z0, box.X1, box.Z1, floor, floor + height, look, def => def with { Ambient = new Vector3(0.16f, 0.16f, 0.17f), TextureMetres = 2f });
        Enter(s, id, room, door, leaf ?? MetalDoor);
        return room;
    }

    /// <summary>Cuts a building's door through to the ground outside it.</summary>
    private static void Enter(Site s, string id, string room, Vector2 door, DoorDef leaf, float width = 1.3f, float height = 2.1f)
    {
        string ground = string.Empty;
        foreach ((float dx, float dz) in ((float, float)[])[(0.3f, 0f), (-0.3f, 0f), (0f, 0.3f), (0f, -0.3f)])
        {
            ground = ground.Length > 0 ? ground : s.Ground(door.X + dx, door.Y + dz);
        }

        if (ground.Length == 0 || s.Builder.Doorway(ground, room, door, width, height, Frame, leaf).Count == 0)
        {
            s.Trouble.Add($"The door of '{id}' at ({door.X}, {door.Y}) has no ground to open onto.");
        }
    }

    private static void BuildBuildings(Site s)
    {
        LevelBuilder b = s.Builder;
        string hall = Inside(s, Station, StationBox, StationY, Ceiling + 1.6f, Hall, new Vector2(StationBox.X1 + Wall / 2f, 11f));
        b.Change(hall, def => def with { Ambient = new Vector3(0.3f, 0.3f, 0.33f) });
        string staff = Inside(s, Staff, StaffBox, TerraceY, Ceiling, Office, new Vector2(StaffBox.X1 + Wall / 2f, 93f));

        // The station: the car you came up in, hung in its dock at the north end under the big wheel the
        // rope runs round; the winding engine; a waiting bench, lockers, and the way out.
        const float CarX = 12f, CarZ = 6.4f, RopeY = StationY + 4.1f;
        b.Prop("station.car", hall, new Vector3(CarX - 1.6f, StationY + 0.5f, CarZ - 1.5f), new Vector3(CarX + 1.6f, StationY + 2.8f, CarZ + 1.5f), "container_red", 2.2f);
        b.Scenery("station.car.windows", hall, new Vector3(CarX - 1.63f, StationY + 1.6f, CarZ - 1.53f), new Vector3(CarX + 1.63f, StationY + 2.4f, CarZ + 1.53f), "window_glow", 1.2f);
        b.Scenery("station.car.roof", hall, new Vector3(CarX - 1.66f, StationY + 2.6f, CarZ - 1.56f), new Vector3(CarX + 1.66f, StationY + 2.86f, CarZ + 1.56f), "dome_white", 2f);
        b.Scenery("station.car.hanger", hall, new Vector3(CarX - 0.12f, StationY + 2.8f, CarZ - 0.12f), new Vector3(CarX + 0.12f, RopeY, CarZ + 0.12f), "gun_steel", 1f);
        b.Scenery("station.car.truck", hall, new Vector3(CarX - 0.3f, RopeY - 0.15f, CarZ - 0.9f), new Vector3(CarX + 0.3f, RopeY + 0.15f, CarZ + 0.9f), "hull_rust", 1f);
        b.Prop("station.dock", hall, new Vector3(CarX - 2.6f, StationY, 4.1f), new Vector3(CarX + 2.6f, StationY + 0.5f, 9.4f), "grating", 1.2f);
        b.Scenery("station.dock.edge", hall, new Vector3(CarX - 2.6f, StationY + 0.5f, 9.2f), new Vector3(CarX + 2.6f, StationY + 0.52f, 9.4f), "hazard_stripes", 1f);
        b.Scenery("station.rope.up", hall, new Vector3(CarX - 0.04f, RopeY, 4.05f), new Vector3(CarX + 0.04f, RopeY + 0.08f, 13f), "gun_steel", 1f);
        b.Scenery("station.rope.down", hall, new Vector3(CarX + 2.96f, RopeY, 4.05f), new Vector3(CarX + 3.04f, RopeY + 0.08f, 13f), "gun_steel", 1f);

        // The bull wheel: a twelve-sided wheel lying flat under the roof, on an axle from the engine.
        for (int i = 0; i < 3; i++)
        {
            b.Scenery($"station.wheel.{i + 1}", hall, new Vector3(CarX + 0.2f, RopeY - 0.1f, 11.7f), new Vector3(CarX + 2.8f, RopeY + 0.18f, 14.3f), "hull_rust", 1.3f, i * 30f);
        }

        b.Scenery("station.wheel.axle", hall, new Vector3(CarX + 1.3f, StationY + 1.7f, 12.8f), new Vector3(CarX + 1.7f, RopeY, 13.2f), "gun_steel", 1f);
        b.Prop("station.winch", hall, new Vector3(CarX + 0.2f, StationY, 11.9f), new Vector3(CarX + 2.8f, StationY + 1.7f, 14.1f), "engine", 1.6f);
        b.Scenery("station.portal", hall, new Vector3(CarX - 2.4f, StationY + 0.5f, 4.02f), new Vector3(CarX + 4f, StationY + 4.3f, 4.08f), "window_dark", 3f);
        b.Scenery("station.board", hall, new Vector3(18f, StationY + 1.5f, 4.03f), new Vector3(21f, StationY + 2.7f, 4.09f), "notice_board", 1.5f);
        b.Prop("station.bench", hall, new Vector3(6f, StationY, 16.2f), new Vector3(10f, StationY + 0.45f, 17.2f), "wood_dark", 1f);
        b.Prop("station.lockers", hall, new Vector3(13f, StationY, 16.9f), new Vector3(17f, StationY + 1.9f, 17.7f), "filing_cabinet", 1f);
        b.Crate("station.crate", hall, new Vector3(20.6f, StationY, 14.4f), new Vector3(21.8f, StationY + 0.9f, 15.6f));
        b.Crate("station.crate.2", hall, new Vector3(22f, StationY, 14.8f), new Vector3(23.2f, StationY + 0.7f, 16f));
        b.Prop("station.stove", hall, new Vector3(22.6f, StationY, 5f), new Vector3(23.8f, StationY + 1.1f, 6.2f), "range_front", 1f);
        b.Lamp("station.lamp", hall, new Vector3(18f, StationY + Ceiling + 1.45f, 11f), WarmLamp, 13f);
        b.Lamp("station.lamp.dock", hall, new Vector3(CarX, StationY + Ceiling + 1.45f, 7f), new Vector3(0.9f, 0.95f, 1.05f), 9f);
        b.Pad(StartPad, hall, new Vector3(20.5f, StationY, 10.4f), 90f);
        b.Pad(HalcyonRig.StartPad, hall, new Vector3(20.5f, StationY, 10.4f), 90f);

        // The staff block: desks, bunks, the terminal with the guidance data, and the summit's breaker.
        for (int i = 0; i < 3; i++)
        {
            float x = 16f + i * 5.5f;
            b.Prop($"staff.desk.{i + 1}", staff, new Vector3(x, TerraceY, 88f), new Vector3(x + 2.2f, TerraceY + 0.78f, 89.1f), "wood_dark", 1f);
            b.Prop($"staff.bunk.{i + 1}", staff, new Vector3(x, TerraceY, 98.6f), new Vector3(x + 2f, TerraceY + 0.45f, 99.6f), "blanket", 1f);
        }

        b.Prop("staff.terminal", staff, new Vector3(12.2f, TerraceY, 95f), new Vector3(13f, TerraceY + 1.3f, 97f), "console", 1f);
        b.Scenery("staff.screens", staff, new Vector3(12.05f, TerraceY + 1.4f, 95f), new Vector3(12.12f, TerraceY + 2.1f, 97f), "monitors", 1f);
        b.Device(new DeviceDef { Id = GuidanceSpot, Room = staff, Position = new Vector3(13.04f, TerraceY + 1f, 96f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Guidance });
        b.Device(new DeviceDef { Id = SummitBreaker, Room = staff, Position = new Vector3(StaffBox.X0 + 0.03f, TerraceY + 1.4f, 90.5f), Kind = DeviceKind.BreakerBox, Links = [.. SummitFloods] });
        b.Prop("staff.files", staff, new Vector3(30f, TerraceY, 86.2f), new Vector3(34f, TerraceY + 1.5f, 86.9f), "filing_cabinet", 1f);
        b.Prop("staff.stove", staff, new Vector3(33.6f, TerraceY, 98f), new Vector3(34.8f, TerraceY + 1.1f, 99.2f), "range_front", 1f);
        b.Lamp("staff.lamp.west", staff, new Vector3(18f, TerraceY + Ceiling - 0.15f, 93f), WarmLamp, 9f);
        b.Lamp("staff.lamp.east", staff, new Vector3(30f, TerraceY + Ceiling - 0.15f, 93f), WarmLamp, 9f);

        BuildGates(s);
        BuildUplink(s);
        BuildLights(s);
    }

    /// <summary>
    /// The gates: a steel door in each wall, shut until its card is put to the reader beside it; the end
    /// of each wall, which the ground was laid short of; a lamp and a board over each door. The card is
    /// on whoever has the stage (Summit.People.cs), so a stage is fought through and not run through.
    /// </summary>
    private static void BuildGates(Site s)
    {
        LevelBuilder b = s.Builder;
        (string Id, Vector2 At, bool FromWest, string Reader, CardLevel Card)[] gates =
        [
            ("gate.station", GateStation, true, StationReader, CardLevel.Blue),
            ("gate.road", GateRoad, false, RoadReader, CardLevel.Amber),
            ("gate.terrace", GateTerrace, true, TerraceReader, CardLevel.Red),
        ];
        foreach ((string id, Vector2 at, bool fromWest, string reader, CardLevel card) in gates)
        {
            float x0 = at.X - GateThick / 2f, x1 = at.X + GateThick / 2f, y = s.Y(at.X, at.Y);
            string west = s.At(x0 - 0.3f, at.Y, id), east = s.At(x1 + 0.3f, at.Y, id);
            if (b.Doorway(west, east, at, 3.4f, 2.8f, Frame, GateDoor).Count == 0)
            {
                s.Trouble.Add($"'{id}' at ({at.X}, {at.Y}) has no ground both sides to open between.");
            }

            // The reader, a lamp and a board over the door, on the side you come to.
            float face = fromWest ? x0 - 0.03f : x1 + 0.03f, off = fromWest ? x0 - 0.5f : x1 + 0.5f;
            string near = fromWest ? west : east;
            b.Device(new DeviceDef { Id = reader, Room = near, Position = new Vector3(face, y + 1.3f, at.Y + 2.3f), Kind = DeviceKind.CardReader, Card = card, Door = at, Needed = true, Armoured = true });
            b.Lamp(id + ".lamp", near, new Vector3(off, y + 3.6f, at.Y), new Vector3(1.2f, 0.3f, 0.25f), 7f);
            b.Scenery(id + ".board", near, new Vector3(MathF.Min(face, face + (fromWest ? -0.06f : 0.06f)), y + 3f, at.Y - 1.6f), new Vector3(MathF.Max(face, face + (fromWest ? -0.06f : 0.06f)), y + 3.5f, at.Y + 1.6f), "hazard_stripes", 1f);
        }
    }

    /// <summary>
    /// The uplink: a mount a charge takes away, and on it a round dish stood on edge and looking out
    /// over the valley, with its horn on three struts; its cabinet; and the charge's place on the side
    /// you come to.
    /// </summary>
    private static void BuildUplink(Site s)
    {
        LevelBuilder b = s.Builder;
        string room = s.YardOf("t").Holding(DishAt.X - 3.6f, DishAt.Y - 3.6f, DishAt.X + 3.6f, DishAt.Y + 3.6f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The dish is not on one piece of ground.");
            return;
        }

        const float Radius = 3.1f, Row = 0.52f;
        float y = TerraceY, hub = y + 2.5f + Radius;
        b.Barrier(Dish, room, new Vector3(DishAt.X - 1.1f, y, DishAt.Y - 1.1f), new Vector3(DishAt.X + 1.1f, y + 1.8f, DishAt.Y + 1.1f), "gun_mount", 2.2f);
        b.Scenery(Dish + ".snow", room, new Vector3(DishAt.X - 1.05f, y + 1.8f, DishAt.Y - 1.05f), new Vector3(DishAt.X + 1.05f, y + 1.9f, DishAt.Y + 1.05f), "snow_fresh", 2f);
        b.Scenery(Dish + ".yoke.north", room, new Vector3(DishAt.X - 0.1f, y + 1.8f, DishAt.Y - 0.95f), new Vector3(DishAt.X + 0.5f, hub + 0.3f, DishAt.Y - 0.65f), "hull_rust", 1.5f);
        b.Scenery(Dish + ".yoke.south", room, new Vector3(DishAt.X - 0.1f, y + 1.8f, DishAt.Y + 0.65f), new Vector3(DishAt.X + 0.5f, hub + 0.3f, DishAt.Y + 0.95f), "hull_rust", 1.5f);

        // The bowl: a disc drawn in rows, its face to the west where you come from, each row as wide as
        // the circle is at its height; and behind it a smaller one, which is its back.
        int rows = (int)MathF.Round(2f * Radius / Row);
        for (int i = 0; i < rows; i++)
        {
            float low = -Radius + i * Row, middle = low + Row / 2f;
            float half = MathF.Sqrt(MathF.Max(0.04f, Radius * Radius - middle * middle)), back = MathF.Sqrt(MathF.Max(0f, Radius * Radius * 0.42f - middle * middle));
            b.Scenery($"{Dish}.bowl.{i + 1}", room, new Vector3(DishAt.X - 0.5f, hub + low, DishAt.Y - half), new Vector3(DishAt.X - 0.28f, hub + low + Row, DishAt.Y + half), "dome_white", 2f);
            if (back > 0.3f)
            {
                b.Scenery($"{Dish}.back.{i + 1}", room, new Vector3(DishAt.X - 0.28f, hub + low, DishAt.Y - back), new Vector3(DishAt.X + 0.2f, hub + low + Row, DishAt.Y + back), "hull_plate", 2f);
            }
        }

        // The rim, a shade darker, top and bottom; the horn out in front on its struts.
        b.Scenery(Dish + ".horn", room, new Vector3(DishAt.X - 2.5f, hub - 0.22f, DishAt.Y - 0.22f), new Vector3(DishAt.X - 2.05f, hub + 0.22f, DishAt.Y + 0.22f), "gun_steel", 0.5f);
        b.Scenery(Dish + ".strut.mid", room, new Vector3(DishAt.X - 2.1f, hub - 0.05f, DishAt.Y - 0.05f), new Vector3(DishAt.X - 0.5f, hub + 0.05f, DishAt.Y + 0.05f), "gun_steel", 1f);
        b.Scenery(Dish + ".strut.north", room, new Vector3(DishAt.X - 2.1f, hub - 0.05f, DishAt.Y - 1.7f), new Vector3(DishAt.X - 0.5f, hub + 0.05f, DishAt.Y - 1.6f), "gun_steel", 1f, 38f);
        b.Scenery(Dish + ".strut.south", room, new Vector3(DishAt.X - 2.1f, hub - 0.05f, DishAt.Y + 1.6f), new Vector3(DishAt.X - 0.5f, hub + 0.05f, DishAt.Y + 1.7f), "gun_steel", 1f, -38f);
        b.Prop(Dish + ".cabinet", room, new Vector3(DishAt.X + 1.5f, y, DishAt.Y + 1.3f), new Vector3(DishAt.X + 2.4f, y + 1.4f, DishAt.Y + 2.3f), "console", 1f);
        b.Scenery(Dish + ".cable", room, new Vector3(DishAt.X + 1.1f, y, DishAt.Y + 1.7f), new Vector3(DishAt.X + 1.5f, y + 0.12f, DishAt.Y + 1.9f), "gun_black", 1f);
        b.BareLamp(Dish + ".light", room, new Vector3(DishAt.X - 1.6f, y + 2.6f, DishAt.Y), new Vector3(1.2f, 0.25f, 0.2f), 9f);
        b.BareLamp(Dish + ".glow", room, new Vector3(DishAt.X - 3.4f, hub, DishAt.Y), new Vector3(0.75f, 0.8f, 0.9f), 9f);
        b.Device(new DeviceDef
        {
            Id = DishCharge, Room = room, Position = new Vector3(DishAt.X - 1.14f, y + 0.9f, DishAt.Y), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Needed = true,
        });
    }

    /// <summary>
    /// The floodlights: each stage's stand on poles along the rock or a wall and look down at the ground
    /// you must cross, swinging a little; and one breaker a stage, a stage below, puts them out.
    /// </summary>
    private static void BuildLights(Site s)
    {
        LevelBuilder b = s.Builder;
        const float FaceSouth = 180f, FaceNorth = 0f, FaceEast = -90f;
        void Flood(string id, float x, float z, float yaw, float period, float sweep = 44f)
        {
            float lean = yaw == FaceSouth ? 0.7f : yaw == FaceNorth ? -0.7f : 0f, side = yaw == FaceEast ? 0.7f : 0f;
            float px = x + side, pz = z + lean;
            string room = s.At(px, pz, id);
            float foot = s.Y(px, pz), y = foot + 4.8f;
            b.MovingLight(new MovingLightDef
            {
                Id = id, Room = room, Position = new Vector3(px, y, pz), Kind = MovingLightKind.Sweep, Colour = FloodLamp, Range = 26f,
                ConeDegrees = 38f, YawDegrees = yaw, PitchDegrees = -38f, SweepDegrees = sweep, PeriodSeconds = period, Spotlight = true,
            });
            b.Scenery(id + ".lamp", room, new Vector3(px - 0.22f, y - 0.2f, pz - 0.22f), new Vector3(px + 0.22f, y + 0.2f, pz + 0.22f), "lamp_glow", 0.4f);
            b.Scenery(id + ".pole", room, new Vector3(px - 0.07f - side * 0.5f, foot, pz - 0.07f - lean * 0.5f), new Vector3(px + 0.07f - side * 0.5f, y + 0.5f, pz + 0.07f - lean * 0.5f), "gun_steel", 1f);
            b.Scenery(id + ".arm", room, new Vector3(MathF.Min(px, px - side * 0.5f) - 0.05f, y + 0.24f, MathF.Min(pz, pz - lean * 0.5f) - 0.05f), new Vector3(MathF.Max(px, px - side * 0.5f) + 0.05f, y + 0.32f, MathF.Max(pz, pz - lean * 0.5f) + 0.05f), "gun_steel", 1f);
        }

        // The road's: two a leg, on the rock side, looking out across the way.
        Flood(RoadFloods[0], 62f, Z2, FaceNorth, 11f);
        Flood(RoadFloods[1], 24f, Z2, FaceNorth, 13f);
        Flood(RoadFloods[2], 22f, Z3, FaceNorth, 12f);
        Flood(RoadFloods[3], 68f, Z3, FaceNorth, 10f);
        Flood(RoadFloods[4], 66f, Z4, FaceNorth, 11f);
        Flood(RoadFloods[5], 36f, Z4, FaceNorth, 13f);

        Flood(TerraceFloods[0], 44f, Z5, FaceNorth, 11f);
        Flood(TerraceFloods[1], 58f, Z5, FaceNorth, 13f);
        Flood(TerraceFloods[2], StaffBox.X1 + Wall, 90f, FaceEast, 12f);

        // The summit's hardly move: three pools of light that the marksmen above can count on.
        Flood(SummitFloods[0], 74f, Z5, FaceSouth, 11f, 8f);
        Flood(SummitFloods[1], 56f, Z5, FaceSouth, 13f, 8f);
        Flood(SummitFloods[2], 40f, Z5, FaceSouth, 12f, 8f);

        // The road's breaker is on the first gate's wall, the terrace's on the second's: each on the side you come to.
        b.Device(new DeviceDef { Id = RoadBreaker, Room = s.At(GateStationX - 0.4f, 23f, RoadBreaker), Position = new Vector3(GateStationX - 0.03f, StationY + 1.4f, 23f), Kind = DeviceKind.BreakerBox, Links = [.. RoadFloods] });
        b.Device(new DeviceDef { Id = TerraceBreaker, Room = s.At(GateRoadX + GateThick + 0.4f, 57f, TerraceBreaker), Position = new Vector3(GateRoadX + GateThick + 0.03f, LegCY + 1.4f, 57f), Kind = DeviceKind.BreakerBox, Links = [.. TerraceFloods] });
    }
}
