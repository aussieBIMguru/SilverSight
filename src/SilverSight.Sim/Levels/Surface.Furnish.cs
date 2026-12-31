using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands on the snow and in the three outposts. Out of doors all of it is cover: something every few strides, and none of it on the
// snowmobiles' way, under a helicopter's ropes, or where the ice goes (a test holds it to that).
public static partial class Surface
{
    /// <summary>The fuel the helicopters fly on: a tank that only a blast brings down, and the drums beside it.</summary>
    public const string FuelTank = "dump.tank";

    private static void FurnishField(Field field)
    {
        BuildHut(field);
        BuildDump(field);

        // Crates and drums on the lake, round the hut.
        Crates(field, "lake.1", 68.4f, 51.5f, 12f);
        Crates(field, "lake.2", 79.6f, 59.6f, -20f);
        field.Stand("lake.sled", 81.4f, 50.4f, 2.4f, 1.2f, 1.1f, "plant_yellow", 1.4f, 24f);
        field.Stand("lake.bags", 68.6f, 59.4f, 3f, 0.8f, 1.05f, "sandbags", 1f, -8f);
        Drift(field, "lake.drift.n", 75f, 43.6f, 6f);
        Drift(field, "lake.drift.s", 75.6f, 66.4f, -9f);
        field.Stand("lake.box.w", 61.4f, 55.2f, 2f, 1.4f, 1.3f, "container_rust", 1.6f, 30f);
        field.Stand("lake.box.e", 88.4f, 54.6f, 2f, 1.4f, 1.3f, "container_green", 1.6f, -24f);

        // Down from the start, and round it.
        Drift(field, "south.drift.1", 69.6f, 80.6f, 10f);
        Drift(field, "south.drift.2", 80.4f, 80.2f, -14f);
        Crates(field, "south.1", 62.6f, 81f, 18f);
        Crates(field, "south.2", 87.6f, 81.2f, -12f);
        field.Stand("south.box", 74.6f, 73.8f, 2.4f, 1.3f, 1.3f, "crate_metal", 1.3f, 4f);
        field.Stand("south.bags.w", 69.4f, 96f, 2.8f, 0.8f, 1.05f, "sandbags", 1f, 0f);
        field.Stand("south.bags.e", 80.6f, 96f, 2.8f, 0.8f, 1.05f, "sandbags", 1f, 0f);
        Crates(field, "south.3", 26.6f, 81f, 8f);
        Crates(field, "south.4", 121.4f, 81f, -8f);

        // West, before the first outpost, and east, before the second.
        field.Stand("west.box", 42f, 45.4f, 2.4f, 5f, 2.4f, "container_blue", 2.4f);
        Crates(field, "west.1", 42.4f, 63.6f, 22f);
        Drift(field, "west.drift", 42f, 59f, 84f);
        Drift(field, "east.drift", 106.2f, 59f, -84f);
        field.Stand("west.bags.n", 32.4f, 50.8f, 0.8f, 2.8f, 1.05f, "sandbags", 1f);
        field.Stand("west.bags.s", 32.4f, 59.2f, 0.8f, 2.8f, 1.05f, "sandbags", 1f);
        field.Stand("east.box", 108f, 45.4f, 2.4f, 5f, 2.4f, "container_red", 2.4f);
        Crates(field, "east.1", 107.6f, 63.6f, -22f);
        field.Stand("east.bags.n", 117.6f, 50.8f, 0.8f, 2.8f, 1.05f, "sandbags", 1f);
        field.Stand("east.bags.s", 117.6f, 59.2f, 0.8f, 2.8f, 1.05f, "sandbags", 1f);

        // North, on the way up to the great doors.
        Drift(field, "north.drift.1", 68f, 25.4f, -8f);
        Drift(field, "north.drift.2", 82.4f, 27f, 12f);
        Crates(field, "north.1", 66f, 8f, 14f);
        Crates(field, "north.2", 84.6f, 7f, -16f);
        field.Stand("north.box", 75f, 10.4f, 5f, 2.4f, 2.4f, "container_rust", 2.4f);
        Crates(field, "north.3", 42f, 7f, 30f);
        Crates(field, "north.4", 105.6f, 7f, -30f);
        field.Stand("apron.w", 64f, -14f, 2.4f, 5f, 2.4f, "container_blue", 2.4f);
        field.Stand("apron.e", 86f, -20f, 2.4f, 5f, 2.4f, "container_green", 2.4f);
        field.Stand("apron.bags.1", 72f, -10f, 3f, 0.8f, 1.05f, "sandbags", 1f);
        field.Stand("apron.bags.2", 79f, -28f, 3f, 0.8f, 1.05f, "sandbags", 1f);
        field.Stand("apron.bags.3", 69f, -32f, 3f, 0.8f, 1.05f, "sandbags", 1f);

        // Lamps by each door, so that all three are found from the middle.
        DoorLamps(field, "one", 30.02f, 55f, alongX: false);
        DoorLamps(field, "two", 119.98f, 55f, alongX: false);
        DoorLamps(field, "three", 75f, 97.98f, alongX: true);
        foreach (float x in (float[])[69.4f, 80.6f])
        {
            string room = field.At(x, BunkerFace + 1f, "bunker lamp");
            field.Builder.Lamp($"bunker.lamp.{x:0}", room, new Vector3(x, 3.9f, BunkerFace + 0.25f), WorkLight * 1.2f, 13f, breakable: false);
        }
    }

    /// <summary>Two crates and a third on top of one: two are broken by shooting, and the metal one isn't.</summary>
    private static void Crates(Field field, string id, float x, float z, float yaw)
    {
        field.Stand(id + ".metal", x, z, 1.5f, 1.3f, 1.25f, "crate_metal", 1.3f, yaw);
        field.Stand(id + ".wood", x + 1.7f, z + 0.5f, 1.1f, 1.1f, 1.1f, "crate_wood", 1.1f, yaw + 14f, shots: 6);
    }

    /// <summary>A bank of blown snow, high enough to crouch behind: a solid core, and lower heaps lying against it at other angles so that it isn't a box.</summary>
    private static void Drift(Field field, string id, float x, float z, float yaw)
    {
        const float wide = 3.6f, deep = 1.2f, high = 1.1f;
        field.Stand(id, x, z, wide, deep, high, "snow_fresh", 2f, yaw);
        string room = field.At(x, z, id);
        float turn = yaw * MathF.PI / 180f;
        for (int i = 0; i < 6; i++)
        {
            // Along it, and to one side of it and the other.
            float along = (i - 2.5f) * 0.8f, side = i % 2 == 0 ? 0.5f : -0.5f, half = 1.15f - 0.12f * MathF.Abs(i - 2.5f), top = high * (0.86f - 0.14f * MathF.Abs(i - 2.5f));
            float px = x + along * MathF.Cos(turn) + side * MathF.Sin(turn), pz = z - along * MathF.Sin(turn) + side * MathF.Cos(turn), y = field.Y(px, pz);
            field.Builder.Scenery($"{id}.heap.{i + 1}", room, new Vector3(px - half, y - 0.4f, pz - half * 0.7f), new Vector3(px + half, y + top, pz + half * 0.7f), "snow_fresh", 2f, yaw + 18f + i * 29f);
        }
    }

    /// <summary>A lamp and a number over an outpost's door.</summary>
    private static void DoorLamps(Field field, string id, float x, float z, bool alongX)
    {
        float inX = alongX ? 0f : x < LandX / 2f ? 0.3f : -0.3f, inZ = alongX ? -0.3f : 0f;
        string room = field.At(x + inX * 3f, z + inZ * 3f, id + " lamp");
        field.Builder.Lamp($"{id}.door.lamp", room, new Vector3(x + inX, 2.95f, z + inZ), WorkLight, 11f, breakable: false);
    }

    /// <summary>
    /// The survey hut: four low walls round an old drill, long since without a roof, and the mast beside it. The middle of the field, and
    /// what a machine with nobody steering runs into.
    /// </summary>
    private static void BuildHut(Field field)
    {
        const float x = 75f, z = 55f, half = 2.6f, thick = 0.24f, high = 1.7f, gap = 0.75f;
        void Wall(string id, float x0, float z0, float x1, float z1) => field.Stand($"hut.{id}", (x0 + x1) / 2f, (z0 + z1) / 2f, x1 - x0, z1 - z0, high, "hull_rust", 1.6f);
        Wall("nw", x - half, z - half, x - gap, z - half + thick);
        Wall("ne", x + gap, z - half, x + half, z - half + thick);
        Wall("sw", x - half, z + half - thick, x - gap, z + half);
        Wall("se", x + gap, z + half - thick, x + half, z + half);
        Wall("w", x - half, z - half + thick, x - half + thick, z + half - thick);
        Wall("e", x + half - thick, z - half + thick, x + half, z + half - thick);
        field.Stand("hut.drill", x + 1.5f, z - 1.2f, 0.9f, 0.9f, 1.4f, "engine", 1f);
        string room = field.At(x, z, "hut");
        field.Builder.Scenery("hut.mast", room, new Vector3(x + 1.3f, 1.4f, z - 1.4f), new Vector3(x + 1.7f, 8.4f, z - 1f), "mast_lattice", 0.8f);
        field.Builder.Scenery("hut.mast.lamp", room, new Vector3(x + 1.36f, 8.4f, z - 1.34f), new Vector3(x + 1.64f, 8.7f, z - 1.06f), "lamp_red_glow", 0.4f);
        for (int i = 0; i < 2; i++)
        {
            float at = z - half + 0.02f + i * (2f * half - 0.26f);
            field.Builder.Scenery($"hut.snow.{i + 1}", room, new Vector3(x - half - 0.05f, high, at), new Vector3(x - gap, high + 0.09f, at + thick), "snow_fresh", 1f);
        }
    }

    private static void BuildDump(Field field)
    {
        LevelBuilder b = field.Builder;
        const float x = 131f, z = 6f;
        string room = field.At(x, z, "fuel dump");
        b.Barrier(FuelTank, room, new Vector3(x - 1.5f, 0.5f, z - 3.2f), new Vector3(x + 1.5f, 3.3f, z + 3.2f), "fuel_tank", 3f);
        foreach (float end in (float[])[-2.4f, 1.8f])
        {
            field.Stand($"dump.cradle.{(end < 0f ? "n" : "s")}", x, z + end + 0.3f, 2.8f, 0.6f, 0.5f, "gun_steel");
        }

        b.Drum("dump.drum.1", room, new Vector3(x - 2.3f, 0f, z - 1.4f));
        b.Drum("dump.drum.2", room, new Vector3(x - 2.4f, 0f, z + 0.1f));
        b.Drum("dump.drum.3", room, new Vector3(x - 2.2f, 0f, z + 1.6f));
        b.Drum("dump.drum.4", room, new Vector3(x + 0.6f, 0f, z + 4.1f));
        field.Stand("dump.sign.post", x - 5f, z + 1f, 0.1f, 0.1f, 1.3f, "gun_steel");
        b.Scenery("dump.sign", room, new Vector3(x - 5.09f, 1.1f, z + 0.4f), new Vector3(x - 5.05f, 2.3f, z + 1.6f), "sign_danger", 1.2f);
        field.Stand("dump.bags", x - 6f, z - 3f, 0.8f, 3f, 1.05f, "sandbags", 1f);
        b.Lamp("dump.lamp", room, new Vector3(x - 1.8f, 3.6f, z), RedLight, 10f, breakable: false);
        b.Scenery("dump.post", room, new Vector3(x - 1.86f, 0f, z - 0.06f), new Vector3(x - 1.74f, 3.5f, z + 0.06f), "gun_steel");
    }

    private static void FurnishIndoors(LevelBuilder b)
    {
        FurnishOne(b);
        FurnishTwo(b);
        FurnishThree(b);

        FurnishSilo(b, OneRelay, Silos[0], "w");
        FurnishSilo(b, TwoRelay, Silos[1], "s");
        FurnishSilo(b, ThreeRelay, Silos[2], "s");
        new RoomFitter(b, GantryOf(ThreeRelay, "w")).Hang(LevelBuilder.West, 120.9f, 0.8f, 1.1f, 1.9f, "symbol_scratched");

        new RoomFitter(b, Mouth).Lamp(ColdLight, 14f, (75f, -50f)).Show(67.02f, TunnelFrom, 67.1f, -45f, 0.9f, 1.05f, "lamp_white_glow", 1f).Show(82.9f, TunnelFrom, 82.98f, -45f, 0.9f, 1.05f, "lamp_white_glow", 1f)
            .Solid(68.4f, -57.4f, 71f, -53.4f, 1.3f, "crate_stencil", 1.3f);
        new RoomFitter(b, Tunnel).Lamp(ColdLight, 14f, (75f, -62f), (75f, -73f), (75f, -83f)).Hang(LevelBuilder.North, 75f, 5f, 0.6f, 5.6f, "symbol_meridian")
            .Show(67.02f, -85f, 67.1f, TunnelFrom, 0.9f, 1.05f, "lamp_white_glow", 1f).Show(82.9f, -85f, 82.98f, TunnelFrom, 0.9f, 1.05f, "lamp_white_glow", 1f)
            .Solid(79f, -72f, 81.6f, -68f, 1.3f, "crate_stencil", 1.3f);
    }

    /// <summary>West: where the garrison sleeps and eats.</summary>
    private static void FurnishOne(LevelBuilder b)
    {
        new RoomFitter(b, OneCorridor).Lamp(ColdLight, 7f, (26.5f, 55f), (20.5f, 55f), (14.6f, 55f)).Hang(LevelBuilder.North, 21.4f, 3f, 1.8f, 2.1f, "pipes").Hang(LevelBuilder.South, 18.4f, 1f, 0.8f, 2f, "notice_board");
        RoomFitter bunks = new(b, OneBunks);
        bunks.Lamp(WorkLight, 8f, (24.8f, 49f)).Hang(LevelBuilder.North, 26f, 1.2f, 1f, 2f, "poster_haven").Solid(20.2f, 48.6f, 20.8f, 51.4f, 1.9f, "lockers", 1.9f);
        for (int i = 0; i < 3; i++)
        {
            float z = 44.6f + i * 2.7f;
            bunks.Solid(27.5f, z, 29.5f, z + 0.95f, 0.5f, "blanket", 1f).Solid(27.5f, z, 29.5f, z + 0.95f, 1.6f, "blanket", 1f, 1.4f).Show(27.42f, z, 27.5f, z + 0.08f, 0f, 1.75f, "gun_steel").Show(27.42f, z + 0.87f, 27.5f, z + 0.95f, 0f, 1.75f, "gun_steel");
        }

        new RoomFitter(b, OneMess).Lamp(WorkLight, 8f, (14.6f, 48.4f), (17.8f, 48.4f)).Table(14.4f, 47f, 18f, 48.2f, "wood_polished").Chair(15.2f, 46.4f, LevelBuilder.North, "cloth_slate").Chair(17.2f, 46.4f, LevelBuilder.North, "cloth_slate").Chair(16f, 48.9f, LevelBuilder.South, "cloth_slate")
            .Solid(13f, 49.4f, 13.8f, 53f, 0.95f, "metal_panel", 1f).Show(13.1f, 50f, 13.7f, 51.2f, 0.95f, 1.6f, "shelf_stores", 1.2f).Hang(LevelBuilder.North, 16.3f, 1.4f, 0.9f, 2.1f, "notice_board");
        new RoomFitter(b, OneStores).Lamp(WorkLight, 8f, (24.8f, 61f)).Solid(20.2f, 57f, 20.9f, 61.4f, 2f, "shelf_stores", 2f).Solid(28.9f, 58f, 29.5f, 65f, 2f, "shelf_stores", 2f).Solid(23.4f, 63.4f, 26.6f, 64.8f, 1.2f, "crate_wood", 1.2f)
            .Hang(LevelBuilder.South, 22f, 2f, 0.3f, 2.1f, "coat_rail");
        new RoomFitter(b, OnePlant).Lamp(ColdLight, 8f, (16.3f, 60.4f)).Solid(14.6f, 61f, 17.8f, 63.4f, 1.6f, "engine", 1.6f).Show(15f, 61.6f, 15.2f, 61.8f, 1.6f, 3f, "gun_steel", 1f).Hang(LevelBuilder.West, 59.4f, 1.3f, 0.7f, 2f, "junction_box").Hang(LevelBuilder.South, 16.3f, 5f, 2.1f, 2.6f, "pipes");
    }

    /// <summary>East: the runway's control, with nothing to control.</summary>
    private static void FurnishTwo(LevelBuilder b)
    {
        new RoomFitter(b, TwoCorridor).Lamp(ColdLight, 7f, (123f, 55f), (129.4f, 55f)).Hang(LevelBuilder.North, 129.4f, 2.4f, 1.8f, 2.1f, "pipes");
        new RoomFitter(b, TwoQuarters).Lamp(WorkLight, 8f, (123.6f, 49f), (129f, 49f)).Solid(121.2f, 44.4f, 123.2f, 45.4f, 0.5f, "blanket", 1f).Solid(121.2f, 47.4f, 123.2f, 48.4f, 0.5f, "blanket", 1f).Solid(127f, 44.2f, 131f, 44.8f, 1.9f, "lockers", 1.9f)
            .Table(126f, 48.6f, 128.4f, 49.8f, "wood_polished").Chair(127f, 50.4f, LevelBuilder.South).Hang(LevelBuilder.West, 51f, 1.2f, 1f, 2f, "poster_haven");
        new RoomFitter(b, TwoLockers).Lamp(WorkLight, 8f, (126f, 61.4f)).Solid(121.2f, 57f, 121.8f, 65f, 1.9f, "lockers", 1.9f).Solid(125f, 60.6f, 128f, 61.2f, 0.45f, "wood_polished", 1f).Hang(LevelBuilder.South, 126f, 3f, 0.3f, 2.1f, "coat_rail")
            .Table(128.6f, 64.4f, 131.4f, 65.8f, "metal_panel", "crate_wood", 0.85f);
        RoomFitter control = new(b, TwoControl);
        control.Lamp(ColdLight, 9f, (134.5f, 49f), (134.5f, 55f), (134.5f, 61f)).Hang(LevelBuilder.North, 133.6f, 2f, 0.8f, 2.8f, "board_no_departures").Hang(LevelBuilder.North, 136.2f, 2.6f, 1f, 2.6f, "monitors").Hang(LevelBuilder.South, 134.9f, 4f, 0.9f, 2.7f, "monitors_dark");
        for (int i = 0; i < 3; i++)
        {
            float z = 47.4f + i * 6.4f;
            control.Solid(133.8f, z, 136.4f, z + 1.2f, 1f, "console", 1.4f).Show(133.9f, z + 0.1f, 136.3f, z + 0.3f, 1f, 1.6f, i == 1 ? "monitors_dark" : "monitors", 1.2f).Chair(135.1f, z + 1.75f, LevelBuilder.South, "cloth_slate");
        }

        new RoomFitter(b, TwoGallery).Lamp(RedLight * 0.5f, 7f, (145.5f, 46f), (145.5f, 55f)).Solid(144f, 47.6f, 145.2f, 50f, 0.85f, "wood_polished", 1.2f).Solid(144f, 53f, 145.2f, 55f, 0.95f, "console", 1.2f).Glow(148.8f, 1.8f, 51f, new Vector3(0.45f, 0.5f, 0.7f), 7f);    }

    /// <summary>South: a workshop on top, and a chamber sawn out of the ice underneath, where the machines keep cool.</summary>
    private static void FurnishThree(LevelBuilder b)
    {
        new RoomFitter(b, ThreeHall).Lamp(ColdLight, 7f, (75f, 100f), (75f, 104.4f)).Hang(LevelBuilder.West, 100.2f, 2f, 0.3f, 2.1f, "coat_rail").Hang(LevelBuilder.East, 100f, 1.2f, 1f, 2f, "notice_board");
        new RoomFitter(b, ThreeWorkshop).Lamp(WorkLight, 9f, (66.5f, 102.4f)).Solid(64f, 101.4f, 68.4f, 103f, 0.9f, "crate_wood", 1.2f).Show(64.4f, 101.7f, 66.4f, 102.7f, 0.9f, 1.3f, "engine", 0.8f).Solid(60.2f, 99.4f, 60.9f, 104.6f, 2f, "shelf_stores", 2f).Hang(LevelBuilder.North, 67f, 4f, 0.6f, 2.6f, "shelf_stores", 2f, 0.4f);
        new RoomFitter(b, ThreeRadio).Lamp(WorkLight, 8f, (83.4f, 102.4f)).Solid(80f, 99.1f, 86f, 100f, 0.85f, "console", 1.3f).Show(80.4f, 99.15f, 85.6f, 99.3f, 0.85f, 1.7f, "monitors_dark", 1.3f).Chair(83f, 100.8f, LevelBuilder.South).Table(86.6f, 103f, 89.4f, 104.2f, "terminal_glow", "metal_panel").Solid(77.2f, 104.8f, 80.6f, 105.6f, 0.5f, "blanket", 1f);
        new RoomFitter(b, ThreeCross).Lamp(ColdLight, 8f, (64.5f, 107.7f), (75f, 107.7f), (86.6f, 107.7f)).Hang(LevelBuilder.South, 71.4f, 2.4f, 1.8f, 2.1f, "pipes");
        new RoomFitter(b, ThreeGenerator).Lamp(ColdLight, 9f, (67f, 111.4f), (67f, 117f)).Solid(62f, 112.6f, 65f, 117f, 1.7f, "engine", 1.7f).Solid(69f, 112.6f, 72f, 117f, 1.7f, "engine", 1.7f).Hang(LevelBuilder.South, 67f, 3f, 0.6f, 2.2f, "junction_box").Hang(LevelBuilder.West, 114f, 6f, 2.4f, 2.9f, "pipes");    }
}
