using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Behind the staff door, under the floor and out on the field: what is there, and what lights all of it.
public static partial class Airport
{
    /// <summary>How high the belts in baggage are, over their floor.</summary>
    private const float BeltsHigh = 0.7f;

    private static readonly Vector3 HallLight = new(0.74f, 0.71f, 0.63f), StaffLight = new(0.84f, 0.92f, 0.8f), WorksLight = new(1.25f, 1.06f, 0.72f),
        FloodLight = new(1.2f, 1.08f, 0.84f), RedLight = new(0.9f, 0.16f, 0.1f);

    /// <summary>A belt on legs, along X.</summary>
    private static Fitter Belt(Fitter room, float x0, float x1, float z) =>
        room.Solid(x0, z - 0.6f, x1, z + 0.6f, BeltsHigh - 0.02f, "metal_panel", 1.4f).Show(x0, z - 0.48f, x1, z + 0.48f, BeltsHigh - 0.02f, BeltsHigh, "belt_rubber", 1f)
            .Show(x0, z - 0.62f, x1, z - 0.6f, 0.44f, 0.6f, "hazard_stripes", 0.6f).Show(x0, z + 0.6f, x1, z + 0.62f, 0.44f, 0.6f, "hazard_stripes", 0.6f);

    private static void FurnishBehind(LevelBuilder b)
    {
        // Where the paint stops: lockers, a rota, a mop.
        new Fitter(b, Lobby).Hang(Wall.West, 49f, 5.6f, 0f, 1.9f, "lockers", 1.9f, 0.5f).Hang(Wall.South, 95f, 1.6f, 1.1f, 2.3f, "notice_board").Hang(Wall.North, 91.4f, 1.2f, 1.1f, 2.3f, "notice_staff")
            .Solid(91.4f, 48f, 91.9f, 51f, 0.45f, "slat_timber", 0.8f).Hang(Wall.East, 48f, 2.2f, 2.4f, 2.95f, "sign_baggage_ahead", 2.2f).Bin(97.4f, 52.4f);
        new Fitter(b, BackWest).Hang(Wall.North, 104f, 9f, 2.6f, 2.9f, "pipes", 1f, 0.2f).Hang(Wall.South, 102f, 2f, 2.4f, 2.9f, "sign_canteen", 2f).Hang(Wall.North, 107f, 1.6f, 1f, 2.2f, "notice_board")
            .Solid(109.4f, 46.2f, 110.8f, 47.6f, 1.3f, "crate_wood", 1.3f).Bags(0f, (108.6f, 49.5f, 1), (109.6f, 49.4f, 2)).Hang(Wall.North, 100.6f, 1.4f, 1f, 2.3f, "floor_plan");

        // The canteen: breakfast, left where it was. Somebody who doesn't work here has scratched a ring on the wall.
        new Fitter(b, Canteen).Solid(105.4f, 58.8f, 110.9f, 59.5f, 1.05f, "metal_panel", 1.4f).Show(105.6f, 58.9f, 107f, 59.4f, 1.05f, 1.3f, "produce", 0.8f).Hang(Wall.South, 108.6f, 3.6f, 1.2f, 2.4f, "shelf_bar", 1.2f, 0.25f)
            .Table(105f, 53.2f, 0.5f, "maple_pale").Chair(104.1f, 53.2f).Chair(105.9f, 53.2f).Table(105f, 56.2f, 0.5f, "maple_pale").Chair(104.1f, 56.2f).Chair(105.9f, 56.2f).Table(101f, 57.4f, 0.5f, "maple_pale").Chair(101f, 58.3f)
            .Show(104.8f, 53f, 105.2f, 53.4f, 0.74f, 0.77f, "dinner_plate", 0.4f).Show(104.8f, 56f, 105.2f, 56.4f, 0.74f, 0.77f, "dinner_plate", 0.4f)
            .Hang(Wall.West, 54f, 1.6f, 1f, 2.6f, "poster_tea").Hang(Wall.West, 58.6f, 0.7f, 1.3f, 2f, "symbol_scratched").Hang(Wall.East, 52.6f, 1.7f, 0f, 1.9f, "ticket_machine", 1.9f, 0.6f).Hang(Wall.North, 107f, 0.7f, 1.8f, 2.5f, "wall_clock");

        // Everything anybody ever left here, and one thing nobody did.
        new Fitter(b, LostProperty).Hang(Wall.South, 118.6f, 12.5f, 0f, 2.5f, "shelf_lost", 2.5f, 0.6f).Hang(Wall.East, 56.6f, 6f, 0f, 2.4f, "box_files", 1.4f, 0.5f).Hang(Wall.West, 53.4f, 2.6f, 1.6f, 2.25f, "sign_lost_property", 2.6f)
            .Solid(119f, 54.4f, 119.8f, 58.6f, 2.1f, "shelf_lost", 2.1f).Solid(117.7f, 51f, 119.6f, 52f, 0.9f, "maple_pale", 1f).Show(118.1f, 51.2f, 119.1f, 51.8f, 0.9f, 0.96f, "cloth_black", 0.8f).Show(118.1f, 51.2f, 119.1f, 51.24f, 0.96f, 1.5f, "cargo_case", 0.8f)
            .Bags(0f, (112.2f, 51.4f, 0), (113f, 51.2f, 1), (113.8f, 51.5f, 2), (112.4f, 52.2f, 3), (124.8f, 59.4f, 2), (120.6f, 54.8f, 1), (116.6f, 51.4f, 1))
            .Show(115f, 51f, 115.5f, 51.5f, 0f, 1.5f, "hat_on_hook", 1.5f).Hang(Wall.North, 116f, 1.4f, 1f, 2.4f, "notice_lost").Hang(Wall.North, 120.8f, 1f, 1.2f, 2.2f, "notice_staff");
        new Fitter(b, BackEast).Hang(Wall.South, 117f, 9f, 2.6f, 2.9f, "pipes", 1f, 0.2f).Hang(Wall.North, 126f, 2.6f, 2.2f, 2.85f, "sign_baggage", 2.6f).Hang(Wall.North, 117.6f, 1.4f, 1f, 2.3f, "notice_clear").Hang(Wall.South, 127.4f, 2f, 0f, 1.9f, "lockers", 1.9f, 0.45f)
            .Solid(112f, 48.4f, 113.6f, 49.8f, 1.2f, "crate_wood", 1.2f);

        // The office of whoever sold forty tickets to nobody.
        new Fitter(b, Office).Solid(126.4f, 36.6f, 128.7f, 38f, 0.78f, "desk_green", 1f).Hang(Wall.North, 121f, 5f, 0f, 2f, "filing_cabinet", 1f, 0.5f).Hang(Wall.West, 40.6f, 5f, 0.2f, 2.3f, "box_files", 1.4f, 0.4f)
            .Solid(121.4f, 38.6f, 123.8f, 39.8f, 0.78f, "desk_green", 1f).Show(122f, 38.8f, 122.6f, 39.4f, 0.78f, 1.2f, "monitors", 0.6f).Hang(Wall.East, 41.6f, 2.8f, 0.9f, 2.4f, "plans_airport", 2.8f).Hang(Wall.South, 126.4f, 2f, 1f, 2.4f, "shipping_board")
            .Chair(127.4f, 38.9f).Hang(Wall.South, 118.4f, 1f, 1f, 2.2f, "notice_no_entry").Plant(116.9f, 45f);

        FurnishBags(b);
    }

    /// <summary>The floor under the terminal: belts, cages and lorries, with a clear way down the middle for somebody in a hurry.</summary>
    private static void FurnishBags(LevelBuilder b)
    {
        Fitter west = new(b, BagsWest), east = new(b, BagsEast);
        Belt(Belt(west, 139.6f, 157.6f, 41.6f), 140f, 149.6f, 54.6f).Bags(BeltsHigh, (141.4f, 41.6f, 0), (143.6f, 41.5f, 1), (146.8f, 41.7f, 2), (149.4f, 41.6f, 3), (155f, 41.6f, 1), (141.6f, 54.6f, 2), (145.2f, 54.5f, 0), (147.4f, 54.7f, 1));
        Belt(west, 153f, 159f, 54.6f).Bags(BeltsHigh, (154.4f, 54.6f, 3), (157.2f, 54.6f, 0)).Column(148f, 45f, 0.4f, "concrete_wall").Column(148f, 52f, 0.4f, "concrete_wall").Column(159f, 45f, 0.4f, "concrete_wall").Column(159f, 52f, 0.4f, "concrete_wall")
            .Solid(141f, 44.2f, 142.6f, 45.4f, 1.25f, "crate_metal", 1.25f).Solid(152.6f, 51f, 154.4f, 52.4f, 1.25f, "crate_metal", 1.25f).Solid(143f, 62.6f, 145.4f, 64.6f, 1.8f, "crate_stencil", 1.8f).Solid(137f, 62.6f, 139.4f, 65.4f, 2.2f, "crate_metal", 1.4f)
            .Show(136f, 45.8f, 160f, 45.92f, 0f, 0.01f, "quay_paint", 1f).Show(136f, 50.6f, 160f, 50.72f, 0f, 0.01f, "quay_paint", 1f)
            .Hang(Wall.North, 143f, 3f, 1f, 2.6f, "shipping_board").Hang(Wall.North, 150f, 16f, 4.4f, 5f, "pipes", 1.4f, 0.3f).Hang(Wall.South, 153.4f, 2f, 0f, 2f, "console", 2f, 0.6f).Hang(Wall.West, 58f, 6f, 0f, 1.9f, "lockers", 1.9f, 0.5f).Hang(Wall.West, 40f, 2f, 1.2f, 2.6f, "notice_board");
        Belt(Belt(east, 163f, 178f, 42f), 164f, 180f, 54f).Bags(BeltsHigh, (164.6f, 42f, 2), (167.6f, 42.1f, 0), (171.8f, 41.9f, 3), (175.4f, 42f, 1), (165.8f, 54f, 1), (169f, 53.9f, 3), (172.8f, 54.1f, 2), (179f, 54f, 0))
            .Column(172f, 45.4f, 0.4f, "concrete_wall").Column(172f, 51.6f, 0.4f, "concrete_wall").Solid(164.6f, 45f, 166.4f, 46.2f, 1.25f, "crate_metal", 1.25f).Solid(176f, 46f, 177.8f, 47.4f, 1.25f, "crate_metal", 1.25f)
            .Solid(162f, 57.4f, 164.8f, 60.2f, 2f, "gate_mesh", 1.4f).Solid(175.4f, 59.6f, 178.6f, 62.4f, 1.8f, "crate_stencil", 1.8f).Solid(168f, 62f, 170.6f, 65f, 2.2f, "crate_metal", 1.4f)
            .Show(160f, 47.4f, 184f, 47.52f, 0f, 0.01f, "quay_paint", 1f).Show(160f, 52.4f, 184f, 52.52f, 0f, 0.01f, "quay_paint", 1f)
            .Hang(Wall.North, 178f, 2.6f, 0f, 2f, "console", 2f, 0.6f).Hang(Wall.North, 165f, 1.6f, 1.1f, 2.7f, "notice_customs").Hang(Wall.South, 172f, 20f, 4.4f, 5f, "pipes", 1.4f, 0.3f).Hang(Wall.East, 50f, 5f, 3f, 3.5f, "hazard_stripes", 1f).Hang(Wall.East, 58f, 3f, 1f, 2.6f, "shipping_board").Show(183.8f, 49.8f, 184f, 50.2f, 3.6f, 3.9f, "lamp_red_glow", 0.4f);

        new Fitter(b, Sorting).Hang(Wall.North, 145f, 2f, 1f, 2.4f, "notice_customs").Solid(155f, 74f, 156.6f, 75.6f, 1.25f, "crate_metal", 1.25f).Bags(1.25f, (155.7f, 74.8f, 3)).Hang(Wall.North, 154f, 1.4f, 1.1f, 2.5f, "wall_clock").Hang(Wall.West, 71f, 7.2f, 0f, 2.4f, "shelf_lost", 2.4f, 0.6f).Solid(149.6f, 72f, 152f, 73.4f, 0.8f, "crate_wood", 1f).Hang(Wall.South, 153f, 5f, 0f, 2.2f, "gate_mesh", 1.4f, 0.4f)
            .Bags(0f, (146f, 75.8f, 0), (147f, 76f, 2), (148.8f, 75.6f, 1), (146.4f, 74.6f, 3), (149f, 74.4f, 0), (155.6f, 68f, 2), (155.8f, 69.2f, 1)).Bags(0.8f, (150.6f, 72.7f, 3)).Hang(Wall.East, 73f, 2f, 1f, 2.4f, "shipping_board");
        new Fitter(b, Hold).Bags(0f, (165.4f, 34.8f, 0), (166.2f, 34.6f, 2), (165.2f, 27f, 3)).Hang(Wall.South, 173.4f, 2.4f, 0f, 1.9f, "lockers", 1.9f, 0.45f).Hang(Wall.West, 32f, 5f, 0f, 2.2f, "gate_mesh", 1.4f, 0.4f).Hang(Wall.North, 170f, 7f, 0f, 2f, "box_files", 1.4f, 0.5f).Solid(169f, 30.4f, 171.4f, 31.6f, 0.8f, "desk_green", 1f).Show(169.4f, 30.6f, 170.2f, 31.2f, 0.8f, 1.3f, "trial_xray", 0.8f)
            .Solid(174.6f, 27f, 175.8f, 28f, 1f, "crate_wood", 1f).Hang(Wall.East, 31f, 1.6f, 1f, 2.6f, "notice_customs");

        // The bay: two lorries, and what came off them.
        new Fitter(b, Loading).Solid(192.5f, 39.1f, 194.1f, 41.3f, 1.4f, "car_side", 2.2f, 0.4f).Solid(192.5f, 39.2f, 193.9f, 41.2f, 2.3f, "car_glass", 2f, 1.4f).Show(192.9f, 38.98f, 193.7f, 41.42f, 0f, 0.8f, "tyre", 0.8f)
            .Solid(186f, 39f, 192.4f, 41.4f, 2.7f, "van_boards", 2.4f, 0.5f).Show(186.8f, 38.95f, 187.7f, 41.45f, 0f, 0.9f, "tyre", 0.9f).Show(190.6f, 38.95f, 191.5f, 41.45f, 0f, 0.9f, "tyre", 0.9f)
            .Solid(189.6f, 45f, 191.4f, 46.8f, 1.25f, "crate_metal", 1.25f).Solid(195.4f, 53f, 197.2f, 54.6f, 1.25f, "crate_metal", 1.25f).Solid(197f, 44f, 199.6f, 46f, 1.8f, "crate_stencil", 1.8f).Solid(188.6f, 53f, 190.4f, 54.4f, 1.25f, "crate_wood", 1.25f).Solid(200.6f, 58.6f, 203f, 61f, 2.2f, "crate_metal", 1.4f)
            .Show(184.3f, 47.5f, 204f, 47.62f, 0f, 0.01f, "quay_paint", 1f).Show(184.3f, 52.4f, 204f, 52.52f, 0f, 0.01f, "quay_paint", 1f).Hang(Wall.South, 194f, 6f, 0f, 1.9f, "lockers", 1.9f, 0.5f).Hang(Wall.East, 50f, 6f, 4.6f, 5.1f, "hazard_stripes", 1f).Hang(Wall.North, 198f, 3f, 1f, 2.6f, "shipping_board");
    }

    private static void BuildSkyline(LevelBuilder b)
    {
        // Out of the windows: two planes asleep, a tower, and the lights of the far side.
        Fitter view = new(b, "field.view", "sky");
        foreach ((float x, float z, string tail) in ((float, float, string)[])[(66f, -14f, "cloth_teal"), (96f, -20f, "cloth_berry")])
        {
            view.Show(x - 1.8f, z - 14f, x + 1.8f, z + 12f, 1.6f, 5f, "plane_skin", 4f).Show(x - 1.3f, z + 12f, x + 1.3f, z + 14f, 1.9f, 4.4f, "plane_skin", 4f).Show(x - 1.82f, z - 11f, x + 1.82f, z + 10f, 3.5f, 3.9f, "window_lit", 0.6f)
                .Show(x - 14f, z - 4f, x + 14f, z + 0.6f, 2f, 2.4f, "plane_skin", 4f).Show(x - 0.2f, z - 14f, x + 0.2f, z - 10f, 5f, 9.4f, tail, 3f).Show(x - 5f, z - 14f, x + 5f, z - 11.6f, 5f, 5.25f, "plane_skin", 4f)
                .Show(x - 6.6f, z - 4.6f, x - 5.2f, z - 1f, 0.8f, 2f, "metal_panel").Show(x + 5.2f, z - 4.6f, x + 6.6f, z - 1f, 0.8f, 2f, "metal_panel").Show(x - 0.3f, z + 10f, x + 0.3f, z + 10.8f, 0f, 1.6f, "tyre", 0.8f).Show(x - 2.4f, z - 3f, x + 2.4f, z - 2f, 0f, 1.6f, "tyre", 0.8f);
        }

        view.Show(108f, -46f, 112f, -42f, 0f, 19f, "concrete_wall", 3f).Show(106.4f, -47.6f, 113.6f, -40.4f, 19f, 22f, "window_lit", 1.8f).Show(106f, -48f, 114f, -40f, 22f, 22.6f, "metal_panel").Show(109.9f, -44.1f, 110.1f, -43.9f, 22.6f, 26f, "metal_panel").Show(109.8f, -44.2f, 110.2f, -43.8f, 26f, 26.4f, "lamp_red_glow", 0.4f)
            .Show(46f, -49.9f, 100f, -49f, 0f, 5f, "terminal_night_glow", 8f);
        for (int i = 0; i < 9; i++)
        {
            view.Show(50f + i * 8f, -34f, 50.2f + i * 8f, -33.8f, 0f, 0.35f, i % 3 == 0 ? "lamp_green_glow" : "lamp_white_glow", 0.3f);
        }

        foreach ((string id, float x, float z) in ((string, float, float)[])[("a", 60f, -4f), ("b", 74f, -16f), ("c", 90f, -8f), ("d", 104f, -22f)])
        {
            b.BareLamp($"view.flood.{id}", "field.view", new Vector3(x, FieldY + 7f, z), FloodLight, 20f);
        }

        // The back of the terminal, as seen from the field.
        Fitter apron = new(b, Apron, "sky");
        apron.Solid(204.3f, 24f, 204.7f, 46.9f, 11f, "concrete_wall", 4f).Solid(204.3f, 53.1f, 204.7f, 70f, 11f, "concrete_wall", 4f).Show(204.3f, 46.9f, 204.7f, 53.1f, 4.7f, 11f, "concrete_wall", 4f)
            .Show(204.7f, 24.6f, 204.74f, 69.4f, 6.4f, 9.6f, "terminal_night_glow", 6f).Show(204.7f, 46.9f, 204.76f, 53.1f, 4.7f, 5.2f, "hazard_stripes", 1f)
            .Solid(209f, 42f, 211.4f, 43.6f, 1.3f, "container_blue", 2f).Solid(218f, 52f, 220.8f, 53.6f, 1.2f, "luggage_grey", 1.4f, 0.3f).Show(218.2f, 51.95f, 218.7f, 53.65f, 0f, 0.5f, "tyre", 0.5f).Show(220.1f, 51.95f, 220.6f, 53.65f, 0f, 0.5f, "tyre", 0.5f)
            .Solid(214f, 58f, 216.4f, 59.6f, 1.3f, "crate_metal", 1.3f).Solid(229f, 45f, 231.8f, 46.6f, 1.3f, "crate_metal", 1.3f).Solid(236f, 60f, 238.4f, 61.6f, 1.3f, "container_green", 2f).Solid(222f, 34f, 228f, 36.4f, 2.6f, "container_red", 2.6f).Solid(240f, 30f, 246f, 32.4f, 2.6f, "container_rust", 2.6f)
            .Show(204.8f, 49.4f, 226.4f, 49.6f, 0f, 0.012f, "runway_paint", 1f).Show(226.4f, 49.4f, 226.6f, 70f, 0f, 0.012f, "runway_paint", 1f);
        foreach ((float x, float z) in ((float, float)[])[(207f, 28f), (248f, 40f), (207.4f, 66f), (248f, 67f)])
        {
            apron.Solid(x - 0.16f, z - 0.16f, x + 0.16f, z + 0.16f, 11f, "metal_panel", 1f).Show(x - 0.9f, z - 0.3f, x + 0.9f, z + 0.3f, 11f, 11.5f, "lamp_white_glow", 1.8f);
        }

        // Green lamps set in the ground, from the bay to the runway: the way to go, for somebody with no time to look for it.
        for (float x = 207f; x < 226f; x += 3f)
        {
            apron.Show(x - 0.12f, 49.9f, x + 0.12f, 50.1f, 0f, 0.14f, "lamp_green_glow", 0.3f);
        }

        for (float z = 52f; z < 73f; z += 3f)
        {
            apron.Show(226.8f, z - 0.12f, 227f, z + 0.12f, 0f, 0.14f, "lamp_green_glow", 0.3f);
        }

        BuildShell(apron);

        // The runway: its number, its threshold, a dash every thirty metres and a lamp each side every twenty.
        Fitter runway = new(b, Runway, "sky");
        for (int i = 0; i < 8; i++)
        {
            float x = 212f + i * 4f + (i >= 4 ? 2f : 0f);
            runway.Show(x - 0.8f, 73f, x + 0.8f, 86f, 0f, 0.012f, "runway_paint", 2f);
        }

        for (float z = 96f; z < RunwayEnd - 20f; z += 30f)
        {
            runway.Show(226.7f, z, 227.3f, z + 14f, 0f, 0.012f, "runway_paint", 2f);
        }

        for (float z = 74f; z < RunwayEnd - 4f; z += 20f)
        {
            string glow = z > RunwayEnd - 160f ? "lamp_red_glow" : "lamp_white_glow";
            runway.Show(208.9f, z, 209.1f, z + 0.2f, 0f, 0.34f, glow, 0.3f).Show(244.9f, z, 245.1f, z + 0.2f, 0f, 0.34f, glow, 0.3f);
        }
    }

    private static void BuildLights(LevelBuilder b)
    {
        Fitter In(string room) => new(b, room, "light");
        In(Forecourt);
        b.BareLamp("road.w", Forecourt, new Vector3(8f, 3f, 41.4f), FloodLight, 9f);
        b.BareLamp("road.m", Forecourt, new Vector3(15f, 3f, 41.4f), FloodLight, 9f);
        b.BareLamp("road.e", Forecourt, new Vector3(22f, 3f, 41.4f), FloodLight, 9f);
        In(CheckIn).Strips(HallLight, 11f, 1.2f, (5f, 18f), (15f, 18f), (25f, 18f), (5f, 26f), (15f, 26f), (25f, 26f), (5f, 34f), (15f, 34f), (25f, 34f));
        In(CustomsNear).Strips(HallLight, 8f, 0.7f, (33f, 22f), (37.4f, 22f), (33f, 30f), (37.4f, 30f));
        In(CustomsFar).Strips(HallLight, 8f, 0.7f, (43.4f, 22f), (47.6f, 22f), (43.4f, 30f), (47.6f, 30f));
        In(CustomsOffice).Strips(StaffLight, 7f, 0.5f, (45.5f, 38.6f));
        In(HallWest).Strips(HallLight, 13f, 1.6f, (56f, 12f), (68f, 12f), (56f, 24f), (68f, 24f), (56f, 38f), (68f, 38f));
        In(HallEast).Strips(HallLight, 13f, 1.6f, (81f, 12f), (93f, 12f), (81f, 24f), (93f, 24f), (81f, 38f), (93f, 38f));
        In(ShopBooks).Strips(HallLight, 8f, 0.6f, (55f, 48.6f), (60f, 48.6f));
        In(ShopHats).Strips(HallLight, 8f, 0.6f, (67f, 48.6f), (72f, 48.6f));
        In(Cafe).Strips(WorksLight * 0.9f, 8f, 0.6f, (79f, 48f), (86f, 48f));
        In(LoungeNorth).Strips(HallLight * 0.85f, 8.5f, 0.7f, (104f, 13f), (112f, 13f), (104f, 21f), (112f, 21f));
        In(LoungeSouth).Strips(HallLight * 0.85f, 8.5f, 0.7f, (104f, 31f), (112f, 31f), (104f, 39f), (112f, 39f));
        In(Lobby).Strips(StaffLight, 6.5f, 0.5f, (94f, 48.6f));
        In(BackWest).Strips(StaffLight, 6f, 0.5f, (102f, 48f), (108f, 48f));
        In(BackEast).Strips(StaffLight, 6f, 0.5f, (115f, 48f), (122f, 48f), (128f, 48f));
        In(Canteen).Strips(StaffLight, 7f, 0.5f, (102.6f, 54f), (107.6f, 57f));
        In(LostProperty).Strips(StaffLight, 7f, 0.5f, (115f, 56f), (122.6f, 55f));
        In(Office).Strips(StaffLight, 7f, 0.5f, (120f, 41f), (126f, 41f));
        In(BagsWest).Strips(WorksLight, 10f, 1.4f, (141f, 43f), (152f, 43f), (141f, 56f), (153f, 57f), (147f, 48f));
        In(BagsEast).Strips(WorksLight, 10f, 1.4f, (166f, 43f), (177f, 43f), (166f, 56f), (177f, 57f), (171f, 49f));
        In(Sorting).Strips(WorksLight, 8f, 0.8f, (146f, 71f), (153f, 71f));
        In(Hold).Strips(StaffLight, 8f, 0.6f, (170f, 31f));
        In(Loading).Strips(WorksLight, 10f, 1.4f, (189f, 44f), (199f, 44f), (189f, 56f), (199f, 56f));
        b.BareLamp("bay.door.red", BagsEast, new Vector3(183.4f, FieldY + 3.4f, 50f), RedLight, 5f);
        foreach ((string id, float x, float z) in ((string, float, float)[])[("nw", 208f, 29f), ("e", 246f, 41f), ("sw", 208.6f, 65f), ("se", 246f, 66f), ("door", 207f, 50f), ("mid", 226f, 52f)])
        {
            b.BareLamp($"apron.flood.{id}", Apron, new Vector3(x, FieldY + 8f, z), FloodLight, 22f);
        }

        for (int i = 0; i < 8; i++)
        {
            float z = 84f + i * 40f;
            b.BareLamp($"runway.w.{i}", Runway, new Vector3(212f, FieldY + 2.4f, z), FloodLight * 0.6f, 20f);
            b.BareLamp($"runway.e.{i}", Runway, new Vector3(242f, FieldY + 2.4f, z), FloodLight * 0.6f, 20f);
        }
    }
}
