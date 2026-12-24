using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands on the mountain: the cable-car station, the staff block, the dome with a gallery either
// side of its door, the uplink dish, the floodlights of each stage and the breaker that puts them out.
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

    /// <summary>The breakers: the road's is in the station's forecourt, the terrace's at the top of the road, the summit's in the staff block.</summary>
    public const string RoadBreaker = "breaker.road", TerraceBreaker = "breaker.terrace", SummitBreaker = "breaker.summit";

    /// <summary>The floodlights of each stage, which its breaker powers.</summary>
    public static IReadOnlyList<string> RoadFloods { get; } = ["flood.road.1", "flood.road.2", "flood.road.3", "flood.road.4"];

    /// <inheritdoc cref="RoadFloods"/>
    public static IReadOnlyList<string> TerraceFloods { get; } = ["flood.terrace.1", "flood.terrace.2", "flood.terrace.3"];

    /// <inheritdoc cref="RoadFloods"/>
    public static IReadOnlyList<string> SummitFloods { get; } = ["flood.summit.1", "flood.summit.2", "flood.summit.3"];

    /// <summary>The middle of the dish in plan.</summary>
    public static readonly Vector2 DishAt = new(55f, 84.5f);

    /// <summary>The height of the galleries' floor.</summary>
    public const float GalleryY = SummitY + WallTop;

    // Insides, as west, north, east, south.
    private static readonly (float X0, float Z0, float X1, float Z1) StationBox = (5f, 4f, 25f, 18f), StaffBox = (6f, 76f, 30f, 90f), DomeBox = (26f, 130f, 48f, 150f);
    private static readonly (float X0, float Z0, float X1, float Z1)[] GalleryBoxes = [(25.7f, 126f, 33f, 129.7f), (41f, 126f, 48.3f, 129.7f)];

    /// <summary>What must stand on the ground before it is laid: the buildings' outsides, and the blocks the galleries are on.</summary>
    private static void BuildBlocks(Site s)
    {
        foreach ((string id, (float x0, float z0, float x1, float z1), string outside) in ((string, (float, float, float, float), string)[])
            [(Station, StationBox, "shed_iron"), (Staff, StaffBox, "concrete_wall"), (Dome, DomeBox, "metal_panel")])
        {
            s.Yard.Solid(id, x0 - Wall, z0 - Wall, x1 + Wall, z1 + Wall, outside);
        }

        for (int i = 0; i < GalleryBoxes.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = GalleryBoxes[i];
            s.Yard.Solid(Galleries[i] + ".block", x0, z0, x1, z1, "concrete_wall");
        }
    }

    private static void BuildBuildings(Site s)
    {
        LevelBuilder b = s.Builder;
        string Inside(string id, (float X0, float Z0, float X1, float Z1) box, float floor, float height, RoomLook look, Vector2 door)
        {
            string room = b.Box(id, box.X0, box.Z0, box.X1, box.Z1, floor, floor + height, look, def => def with { Ambient = new Vector3(0.16f, 0.16f, 0.17f), TextureMetres = 2f });
            string ground = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(0.3f, 0f), (-0.3f, 0f), (0f, 0.3f), (0f, -0.3f)])
            {
                ground = ground.Length > 0 ? ground : s.Yard.At(door.X + dx, door.Y + dz);
            }

            if (ground.Length == 0 || b.Doorway(ground, room, door, 1.3f, 2.1f, Frame, MetalDoor).Count == 0)
            {
                s.Trouble.Add($"The door of '{id}' at ({door.X}, {door.Y}) has no ground to open onto.");
            }

            return room;
        }

        string hall = Inside(Station, StationBox, StationY, Ceiling + 1f, Hall, new Vector2(StationBox.X1 + Wall / 2f, 11f));
        string staff = Inside(Staff, StaffBox, TerraceY, Ceiling, Office, new Vector2(StaffBox.X1 + Wall / 2f, 83f));
        string dome = Inside(Dome, DomeBox, SummitY, 6f, DomeLook, new Vector2(37f, DomeBox.Z0 - Wall / 2f));

        // The station: the car you came up in, its winding engine, a bench, and the way out.
        b.Prop("station.car", hall, new Vector3(6f, StationY, 5f), new Vector3(9.4f, StationY + 2.4f, 8.6f), "cab_plate", 1.8f);
        b.Prop("station.winch", hall, new Vector3(19.6f, StationY, 5f), new Vector3(23.4f, StationY + 1.7f, 7.6f), "engine", 1.6f);
        b.Prop("station.bench", hall, new Vector3(6f, StationY, 16.2f), new Vector3(10f, StationY + 0.45f, 17.2f), "wood_dark", 1f);
        b.Prop("station.lockers", hall, new Vector3(13f, StationY, 16.9f), new Vector3(17f, StationY + 1.9f, 17.7f), "filing_cabinet", 1f);
        b.Crate("station.crate", hall, new Vector3(20.6f, StationY, 14.4f), new Vector3(21.8f, StationY + 0.9f, 15.6f));
        b.Lamp("station.lamp", hall, new Vector3(15f, StationY + Ceiling + 0.85f, 11f), WarmLamp, 12f);
        b.Pad(StartPad, hall, new Vector3(11.4f, StationY, 11f), -90f);
        b.Pad(HalcyonRig.StartPad, hall, new Vector3(11.4f, StationY, 11f), -90f);

        // The staff block: desks, bunks, the terminal with the guidance data, and the summit's breaker.
        for (int i = 0; i < 3; i++)
        {
            float x = 10f + i * 5.5f;
            b.Prop($"staff.desk.{i + 1}", staff, new Vector3(x, TerraceY, 78f), new Vector3(x + 2.2f, TerraceY + 0.78f, 79.1f), "wood_dark", 1f);
            b.Prop($"staff.bunk.{i + 1}", staff, new Vector3(x, TerraceY, 88.6f), new Vector3(x + 2f, TerraceY + 0.45f, 89.6f), "blanket", 1f);
        }

        b.Prop("staff.terminal", staff, new Vector3(6.2f, TerraceY, 85f), new Vector3(7f, TerraceY + 1.3f, 87f), "console", 1f);
        b.Scenery("staff.screens", staff, new Vector3(6.05f, TerraceY + 1.4f, 85f), new Vector3(6.12f, TerraceY + 2.1f, 87f), "monitors", 1f);
        b.Device(new DeviceDef { Id = GuidanceSpot, Room = staff, Position = new Vector3(7.04f, TerraceY + 1f, 86f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Guidance });
        b.Device(new DeviceDef { Id = SummitBreaker, Room = staff, Position = new Vector3(StaffBox.X0 + 0.03f, TerraceY + 1.4f, 80.5f), Kind = DeviceKind.BreakerBox, Links = [.. SummitFloods] });
        b.Prop("staff.files", staff, new Vector3(24f, TerraceY, 76.2f), new Vector3(28f, TerraceY + 1.5f, 76.9f), "filing_cabinet", 1f);
        b.Prop("staff.stove", staff, new Vector3(27.6f, TerraceY, 88f), new Vector3(28.8f, TerraceY + 1.1f, 89.2f), "range_front", 1f);
        b.Lamp("staff.lamp.west", staff, new Vector3(12f, TerraceY + Ceiling - 0.15f, 83f), WarmLamp, 9f);
        b.Lamp("staff.lamp.east", staff, new Vector3(24f, TerraceY + Ceiling - 0.15f, 83f), WarmLamp, 9f);

        // The dome: the telescope on its pier, consoles along the east wall, cover for her last men,
        // and at the back her desk.
        b.Prop("dome.pier", dome, new Vector3(35.8f, SummitY, 138.8f), new Vector3(38.2f, SummitY + 2.2f, 141.2f), "concrete_wall", 1.5f);
        b.Scenery("dome.tube", dome, new Vector3(36.1f, SummitY + 2.2f, 136.6f), new Vector3(37.9f, SummitY + 4f, 143.4f), "hull_plate", 2f);
        b.Scenery("dome.tube.eye", dome, new Vector3(36.5f, SummitY + 1.2f, 143.4f), new Vector3(37.5f, SummitY + 2.6f, 144f), "gun_steel", 1f);
        b.Prop("dome.consoles", dome, new Vector3(46.6f, SummitY, 134f), new Vector3(47.8f, SummitY + 1.2f, 142f), "console", 1.2f);
        b.Scenery("dome.screens", dome, new Vector3(47.88f, SummitY + 1.3f, 134f), new Vector3(47.95f, SummitY + 2.2f, 142f), "monitors", 1.2f);
        b.Prop("dome.cover.west", dome, new Vector3(29f, SummitY, 135.6f), new Vector3(32.4f, SummitY + 1.05f, 136.4f), "crate_metal", 1f);
        b.Prop("dome.cover.east", dome, new Vector3(41.6f, SummitY, 135.6f), new Vector3(45f, SummitY + 1.05f, 136.4f), "crate_metal", 1f);
        b.Prop("dome.racks", dome, new Vector3(26.2f, SummitY, 138f), new Vector3(27f, SummitY + 1.9f, 146f), "card_index", 1.2f);
        b.Prop("dome.desk", dome, new Vector3(35.4f, SummitY, 146.4f), new Vector3(38.6f, SummitY + 0.8f, 147.5f), "wood_polished", 1f);
        b.Item(Letter, dome, new Vector3(38.1f, SummitY + 0.86f, 147f), ItemKind.Quest);
        b.Lamp("dome.lamp.front", dome, new Vector3(37f, SummitY + 5.6f, 134f), new Vector3(1.5f, 1.55f, 1.65f), 17f);
        b.Lamp("dome.lamp.back", dome, new Vector3(37f, SummitY + 5.6f, 146f), WarmLamp * 1.4f, 15f);
        b.Lamp("dome.lamp.desk", dome, new Vector3(36f, SummitY + 1.5f, 147f), WarmLamp, 5f);

        // What stands above the wall's height, only looked at: the drum and the cap of the dome, with its slit.
        string front = s.At(37f, 128f, "dome.front");
        b.Scenery("dome.drum", front, new Vector3(DomeBox.X0 - Wall, SummitY + WallTop, DomeBox.Z0 - Wall), new Vector3(DomeBox.X1 + Wall, SummitY + 7.5f, DomeBox.Z1 + Wall), "metal_panel", 2.5f);
        b.Scenery("dome.cap", front, new Vector3(DomeBox.X0 + 2.4f, SummitY + 7.5f, DomeBox.Z0 + 2f), new Vector3(DomeBox.X1 - 2.4f, SummitY + 10.5f, DomeBox.Z1 - 2f), "hull_plate", 3f);
        b.Scenery("dome.crown", front, new Vector3(DomeBox.X0 + 6f, SummitY + 10.5f, DomeBox.Z0 + 5f), new Vector3(DomeBox.X1 - 6f, SummitY + 12.2f, DomeBox.Z1 - 5f), "hull_plate", 3f);
        b.Scenery("dome.slit", front, new Vector3(36.2f, SummitY + 7.4f, DomeBox.Z0 + 1.9f), new Vector3(37.8f, SummitY + 12.25f, DomeBox.Z0 + 5.1f), "window_dark", 2f);
        b.Lamp("dome.door.lamp", front, new Vector3(37f, SummitY + 3.1f, DomeBox.Z0 - Wall - 0.25f), new Vector3(1.2f, 0.3f, 0.25f), 6f);

        BuildGalleries(s);
        BuildUplink(s);
        BuildLights(s);
    }

    /// <summary>The galleries: open to the sky on top of their blocks and joined to the ground round them, so sight and shot pass. Nobody climbs to them.</summary>
    private static void BuildGalleries(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i < GalleryBoxes.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = GalleryBoxes[i];
            string room = b.Box(Galleries[i], x0, z0, x1, z1, GalleryY, GalleryY + 0.3f, new RoomLook("concrete_wall", "grating", "grating"), Open);
            foreach (string ground in s.Around(x0, z0, x1, z1))
            {
                b.Link(ground, room);
            }

            // A parapet along the front, low enough to shoot over.
            b.Prop(Galleries[i] + ".parapet", room, new Vector3(x0 + 0.02f, GalleryY, z0 + 0.02f), new Vector3(x1 - 0.02f, GalleryY + 0.55f, z0 + 0.27f), "concrete_wall", 1.5f);
        }
    }

    /// <summary>The uplink: a mount a charge takes away, the bowl above it, its cabinet, and the charge's place on the side you come to.</summary>
    private static void BuildUplink(Site s)
    {
        LevelBuilder b = s.Builder;
        string room = s.Yard.Holding(DishAt.X - 2.4f, DishAt.Y - 2.4f, DishAt.X + 2.4f, DishAt.Y + 2.4f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The dish is not on one piece of ground.");
            return;
        }

        b.Barrier(Dish, room, new Vector3(DishAt.X - 0.8f, TerraceY, DishAt.Y - 0.8f), new Vector3(DishAt.X + 0.8f, TerraceY + 1.7f, DishAt.Y + 0.8f), "gun_mount", 1.6f);
        b.Scenery(Dish + ".mast", room, new Vector3(DishAt.X - 0.2f, TerraceY + 1.7f, DishAt.Y - 0.2f), new Vector3(DishAt.X + 0.2f, TerraceY + 3.4f, DishAt.Y + 0.2f), "mast_lattice", 1.7f);
        b.Scenery(Dish + ".bowl", room, new Vector3(DishAt.X - 2.2f, TerraceY + 3f, DishAt.Y - 0.25f), new Vector3(DishAt.X + 2.2f, TerraceY + 7f, DishAt.Y + 0.25f), "hull_plate", 4f, 25f);
        b.Scenery(Dish + ".horn", room, new Vector3(DishAt.X - 0.12f, TerraceY + 4.6f, DishAt.Y - 1.9f), new Vector3(DishAt.X + 0.12f, TerraceY + 4.85f, DishAt.Y), "gun_steel", 1f, 25f);
        b.Prop(Dish + ".cabinet", room, new Vector3(DishAt.X + 1.3f, TerraceY, DishAt.Y + 0.9f), new Vector3(DishAt.X + 2.2f, TerraceY + 1.4f, DishAt.Y + 1.9f), "console", 1f);
        b.BareLamp(Dish + ".light", room, new Vector3(DishAt.X, TerraceY + 2.4f, DishAt.Y - 1.1f), new Vector3(1.2f, 0.25f, 0.2f), 8f);
        b.Device(new DeviceDef
        {
            Id = DishCharge, Room = room, Position = new Vector3(DishAt.X, TerraceY + 0.9f, DishAt.Y - 0.84f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Needed = true,
        });
    }

    /// <summary>
    /// The floodlights: each stage's stand on the rock or a wall and look down at the ground you must
    /// cross, swinging a little; and one breaker a stage, a stage below, puts them out.
    /// </summary>
    private static void BuildLights(Site s)
    {
        LevelBuilder b = s.Builder;
        const float FaceSouth = 180f, FaceNorth = 0f, FaceEast = -90f;
        void Flood(string id, float x, float z, float yaw, float period, float sweep = 44f)
        {
            float lean = yaw == FaceSouth ? 0.6f : yaw == FaceNorth ? -0.6f : 0f, side = yaw == FaceEast ? 0.6f : 0f;
            string room = s.At(x + side, z + lean, id);
            float y = s.Y(x + side, z + lean) + 4.6f;
            b.MovingLight(new MovingLightDef
            {
                Id = id, Room = room, Position = new Vector3(x + side * 0.4f, y, z + lean * 0.4f), Kind = MovingLightKind.Sweep, Colour = FloodLamp, Range = 24f,
                ConeDegrees = 36f, YawDegrees = yaw, PitchDegrees = -38f, SweepDegrees = sweep, PeriodSeconds = period, Spotlight = true,
            });
            b.Scenery(id + ".lamp", room, new Vector3(x + side * 0.4f - 0.2f, y - 0.2f, z + lean * 0.4f - 0.2f), new Vector3(x + side * 0.4f + 0.2f, y + 0.2f, z + lean * 0.4f + 0.2f), "lamp_glow", 0.4f);
        }

        Flood(RoadFloods[0], 48f, Z2, FaceSouth, 11f);
        Flood(RoadFloods[1], 22f, Z2, FaceSouth, 13f);
        Flood(RoadFloods[2], 20f, Z4, FaceSouth, 12f);
        Flood(RoadFloods[3], 58f, Z4, FaceSouth, 10f);
        Flood(TerraceFloods[0], 56f, Z6, FaceSouth, 11f);
        Flood(TerraceFloods[1], 36f, Z6, FaceSouth, 13f);
        Flood(TerraceFloods[2], StaffBox.X1 + Wall, 80f, FaceEast, 12f);

        // The summit's hardly move: three pools of light that the marksmen above can count on.
        Flood(SummitFloods[0], 29.3f, GalleryBoxes[0].Z0, FaceNorth, 11f, 8f);
        Flood(SummitFloods[1], 44.6f, GalleryBoxes[1].Z0, FaceNorth, 13f, 8f);
        Flood(SummitFloods[2], 22f, Z8, FaceSouth, 12f, 8f);

        // The road's breaker is on the rock by the first ramp; the terrace's on the rock at the head of the road.
        b.Device(new DeviceDef { Id = RoadBreaker, Room = s.At(54f, Z1 - 0.5f, RoadBreaker), Position = new Vector3(54f, StationY + 1.4f, Z1 - 0.03f), Kind = DeviceKind.BreakerBox, Links = [.. RoadFloods] });
        b.Device(new DeviceDef { Id = TerraceBreaker, Room = s.At(54f, Z5 - 0.5f, TerraceBreaker), Position = new Vector3(54f, LegBY + 1.4f, Z5 - 0.03f), Kind = DeviceKind.BreakerBox, Links = [.. TerraceFloods] });
    }
}
