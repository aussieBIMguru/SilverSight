using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the bedrooms, the attic, and the Meridian's own rooms underneath.
public static partial class Mansion
{
    private static void FurnishUpstairs(LevelBuilder b)
    {
        // The west side: a bedroom, its bathroom and dressing room, the next bedroom, a sitting room, and where the trunks go.
        new Fitter(b, BedNorth).Bed(0.2f, 3f, 2.3f, 4.6f, true, "cloth_blue").LampTable(0.4f, 2.5f).LampTable(0.4f, 5.1f, true).Solid(0.15f, 5.35f, 0.65f, 5.95f, 0.62f, "wood_polished", 0.8f).Rug(2.6f, 2.4f, 6f, 5.4f).Wardrobe(5.6f, 0.05f, 7.8f, 0.65f).Dresser(Side.North, 9.8f).Window(Side.North, 3.6f, "cloth_blue")
            .Solid(2.45f, 3.3f, 2.95f, 4.3f, 0.5f, "luggage", 0.8f).Chair(10.9f, 2.4f, Side.East, "cloth_blue").Hang(Side.East, 3.4f, 1.3f, 1.1f, 2.4f, "painting_landscape").Hang(Side.West, 3.8f, 1.2f, 1.5f, 2.5f, "painting_still").Window(Side.West, 6.6f, "cloth_blue");
        new Fitter(b, BathWest).Bath(0.05f, 9.2f, false).Basin(Side.South, 5.4f).Lavatory(Side.North, 5.6f).Window(Side.West, 11.2f, "cloth_white").Show(4.6f, 8.34f, 4.9f, 8.44f, 1f, 1.6f, "cloth_white", 0.6f).Show(1f, 9.4f, 1.9f, 10.8f, 0f, 0.02f, "cloth_white", 0.9f);

        // Whoever dresses here has left his coat over the chest.
        new Fitter(b, Dressing).Wardrobe(7.4f, 11.4f, 9.4f, 11.97f).Wardrobe(9.5f, 11.4f, 11.5f, 11.97f).Dresser(Side.North, 10.9f).Chair(7.7f, 8.75f, Side.North, "coat_mac").Show(10.35f, 8.4f, 10.7f, 8.75f, 0.87f, 0.95f, "coat_mac", 0.6f).Rug(8f, 9.2f, 10.8f, 10.9f);
        new Fitter(b, BedWest).Bed(0.2f, 14f, 2.3f, 15.6f, true, "cloth_green").LampTable(0.4f, 13.5f).LampTable(0.4f, 16.1f).Rug(2.6f, 13.4f, 6f, 16.4f).Wardrobe(8f, 19.35f, 10.4f, 19.97f).Dresser(Side.North, 8.4f).Chair(10.9f, 13.2f, Side.East, "cloth_green")
            .Window(Side.West, 18f, "cloth_green").Hang(Side.West, 14.8f, 1.2f, 1.5f, 2.5f, "painting_landscape").Hang(Side.South, 3f, 1.4f, 1.1f, 2.5f, "painting_portrait").Solid(1f, 19.2f, 2.4f, 19.9f, 0.5f, "luggage", 0.8f);
        new Fitter(b, Sitting).Fire(Side.West, 23.6f, "painting_portrait").Sofa(3.4f, 21.4f, 5.4f, 22.2f, Side.North, "cloth_green").Sofa(3.4f, 25f, 5.4f, 25.8f, Side.South, "cloth_green").Solid(3.9f, 23.1f, 4.9f, 24.1f, 0.42f, "wood_polished", 0.9f).Rug(2.4f, 21.6f, 6.4f, 25.6f)
            .Solid(8f, 20.33f, 11.3f, 20.75f, 2.3f, "bookshelf", 1.2f).Solid(0.05f, 20.6f, 0.45f, 22.2f, 2.3f, "bookshelf", 1.2f).Hang(Side.East, 25.8f, 1.3f, 1.1f, 2.4f, "painting_still").Solid(10.6f, 25.2f, 11.6f, 26.6f, 0.76f, "wood_polished", 1f).Window(Side.West, 25.8f, "cloth_green");
        new Fitter(b, UpperStore).Solid(3f, 28f, 3.6f, 31f, 2f, "shelf_goods", 2f).Solid(6f, 28.6f, 6.6f, 31.6f, 2f, "shelf_goods", 2f).Solid(0.2f, 27.5f, 1.8f, 28.5f, 0.9f, "luggage", 1f).Solid(0.3f, 29.4f, 1.7f, 30.4f, 1.2f, "crate_wood", 1.2f).Solid(0.4f, 30.8f, 2.2f, 31.6f, 0.6f, "luggage", 1f);

        // The master's rooms: he writes up his meetings at a desk by the window.
        new Fitter(b, Master).Bed(12.12f, 26.3f, 14.4f, 28.3f, true, "cloth_red").LampTable(12.35f, 28.75f, true).Rug(15f, 26.6f, 20.4f, 30.4f).Dresser(Side.North, 18.4f).Wardrobe(23.6f, 25.85f, 25.9f, 26.5f).Solid(16.4f, 31f, 18.2f, 31.67f, 0.8f, "wood_polished", 1.2f)
            .Chair(17.3f, 30.6f, Side.North).Show(16.5f, 31.1f, 16.75f, 31.35f, 0.8f, 1.1f, "lamp_glow", 0.4f).Window(Side.South, 14.6f).Window(Side.South, 20f).Window(Side.South, 24.6f).Fire(Side.North, 15.8f, "painting_landscape").Solid(14.55f, 26.6f, 15f, 28f, 0.5f, "cloth_red", 0.9f)
            .Hang(Side.East, 27.2f, 1.2f, 1.2f, 2.4f, "painting_portrait").Chair(25.3f, 30.8f, Side.East);
        new Fitter(b, MasterBath).Bath(28f, 30.9f, true).Basin(Side.North, 27.6f).Basin(Side.North, 28.7f).Lavatory(Side.North, 31f).Window(Side.South, 31f, "cloth_white").Show(28.2f, 29.9f, 29.6f, 30.7f, 0f, 0.02f, "cloth_white", 0.9f).Chair(26.8f, 31.2f, Side.South, "cloth_white");

        // The north side of the landing: a washroom for whoever has none, and where the maids keep their brooms.
        new Fitter(b, UpperWash).Lavatory(Side.West, 1f).Basin(Side.West, 2.4f).Bath(23f, 0.05f, true).Window(Side.North, 21.8f, "cloth_white");
        new Fitter(b, MaidCloset).Solid(26.35f, 0.4f, 26.9f, 3.4f, 2f, "shelf_goods", 1.6f).Solid(31.3f, 0.3f, 31.95f, 1.6f, 0.9f, "metal_panel", 0.9f).Show(31.5f, 2.4f, 31.6f, 2.5f, 0f, 1.5f, "joinery", 0.5f).Show(31.3f, 2.9f, 31.7f, 3.3f, 0f, 0.35f, "gun_steel", 0.4f);

        // The east: the guest room and its bathroom, and the linen.
        new Fitter(b, Guest).Bed(41.6f, 15f, 43.8f, 16.6f, false, "cloth_berry").LampTable(43.6f, 14.4f, true).Solid(43.35f, 13.55f, 43.85f, 14.15f, 0.62f, "wood_polished", 0.8f).LampTable(43.6f, 17.2f).Rug(38.2f, 14.2f, 41.4f, 17.4f).Solid(35.6f, 12.35f, 37.4f, 12.95f, 0.78f, "wood_polished", 1.2f).Chair(36.5f, 13.3f, Side.South, "cloth_berry").Wardrobe(39f, 18.35f, 41.2f, 18.97f)
            .Dresser(Side.North, 40.2f).Hang(Side.North, 36.5f, 1.2f, 1.2f, 2.4f, "painting_landscape").Hang(Side.East, 15.8f, 1.2f, 1.5f, 2.5f, "painting_still").Solid(41.1f, 15.3f, 41.5f, 16.3f, 0.5f, "luggage", 0.8f);
        new Fitter(b, GuestBath).Bath(32.35f, 19.6f, false).Lavatory(Side.North, 38.2f).Basin(Side.East, 21f).Show(33.3f, 19.9f, 34.1f, 21.2f, 0f, 0.02f, "cloth_white", 0.9f);
        new Fitter(b, Linen).Solid(36f, 25f, 36.6f, 30f, 2f, "shelf_goods", 2f).Solid(40f, 23f, 40.6f, 28f, 2f, "shelf_goods", 2f).Solid(33f, 30.2f, 34.6f, 31.6f, 0.9f, "cloth_white", 1f).Solid(42.8f, 30f, 43.8f, 31.4f, 1.9f, "boiler_grey", 1.4f).Show(38f, 22.34f, 39.6f, 22.4f, 0.6f, 1.9f, "cloth_white", 1f);

        // On the landing: something to get down behind on each side of it, and pictures all the way round.
        new Fitter(b, UpperNorth).Solid(21f, 4.55f, 22.8f, 5.25f, 1.2f, "wood_polished", 1.2f).Hang(Side.North, 18.6f, 1.4f, 1.1f, 2.5f, "painting_portrait").Hang(Side.North, 21.9f, 1.3f, 1.5f, 2.6f, "painting_landscape").Rug(13f, 5.4f, 27.4f, 7.2f, "carpet_sea").Plant(27.4f, 5f);
        new Fitter(b, UpperEast).Solid(31.25f, 13f, 31.95f, 14.8f, 1.2f, "wood_polished", 1.2f).Hang(Side.East, 13.9f, 1.4f, 1.4f, 2.6f, "painting_still").Plant(31.5f, 21.5f);
        new Fitter(b, UpperWest).Hang(Side.West, 13f, 1.4f, 1.1f, 2.5f, "painting_portrait").Solid(12.05f, 18.2f, 12.6f, 20f, 0.85f, "wood_polished", 1f).Hang(Side.West, 19.1f, 1.4f, 1.2f, 2.5f, "painting_landscape");
        new Fitter(b, UpperSouth).Hang(Side.South, 17f, 1.5f, 1.1f, 2.5f, "painting_still").Hang(Side.South, 26.5f, 1.5f, 1.1f, 2.5f, "painting_portrait").Solid(25.6f, 24.95f, 27.4f, 25.47f, 0.85f, "wood_polished", 1f);
        new Fitter(b, AtticFoot).Hang(Side.West, 2f, 1.1f, 1.2f, 2.2f, "picture").Solid(12.05f, 0.3f, 12.7f, 1.1f, 0.6f, "luggage", 0.7f);

        // The security room: a wall of screens, a desk before them, and the racks the alarms run on.
        new Fitter(b, Security).Solid(35f, 0.05f, 41f, 0.4f, 2.4f, "monitors", 1.6f, 0.8f).Solid(35f, 0.05f, 41f, 1f, 0.8f, "console", 0.8f).Solid(43.1f, 3f, 43.9f, 5f, 2f, "server_rack", 2f).Solid(43.1f, 7f, 43.9f, 9f, 2f, "server_rack", 2f).Solid(36.4f, 6f, 38.4f, 7.2f, 0.75f, "joinery", 1f)
            .Show(36.6f, 6.2f, 38.2f, 7f, 0.75f, 0.77f, "floor_plan", 1.4f).Solid(34f, 11.4f, 38f, 11.95f, 1.9f, "lockers", 1.9f).Hang(Side.West, 5f, 2f, 1f, 2.4f, "floor_plan", 1.6f).Hang(Side.South, 40.6f, 0.7f, 1.8f, 2.5f, "wall_clock", 0.7f).Chair(38f, 1.6f, Side.South, "cloth_black");

        // The attic: what three generations could not throw away.
        Fitter attic = new(b, Attic);
        foreach ((float x, float z, float wide, float deep, float high, string texture) in ((float, float, float, float, float, string)[])
            [(4f, 26f, 1.6f, 1f, 0.9f, "luggage"), (10f, 28f, 1f, 1.8f, 1.6f, "joinery"), (12f, 20f, 2f, 1f, 1.2f, "crate_wood"), (19f, 26f, 1f, 2f, 1.7f, "cloth_white"), (24f, 21f, 1.6f, 1f, 1.1f, "luggage"), (31f, 24f, 1f, 2.4f, 1.8f, "cloth_white"), (38f, 18f, 2f, 1f, 1f, "crate_wood"),
             (14f, 29.6f, 1.6f, 1.2f, 1f, "cloth_white"), (34f, 29f, 1.2f, 1.8f, 1.2f, "luggage"), (6f, 14f, 2.4f, 0.8f, 1.7f, "bookshelf"), (17f, 13f, 1.8f, 1.2f, 0.8f, "cloth_white"), (41.6f, 22.6f, 1.2f, 1.6f, 1.5f, "joinery")])
        {
            attic.Solid(x, z, x + wide, z + deep, high, texture, 1.2f);
        }

        new Fitter(b, AtticNorth).Solid(29f, 1f, 31.4f, 3.4f, 1.5f, "boiler_grey", 1.5f).Solid(21f, 9.6f, 23f, 10.8f, 1.1f, "crate_wood", 1.2f).Solid(30f, 8f, 31.2f, 10.4f, 1.4f, "cloth_white", 1.2f);
    }

    /// <summary>Underneath: an old cellar in front, and behind it a base that somebody works in all day and all night.</summary>
    private static void FurnishBasement(LevelBuilder b)
    {
        Fitter cellar = new(b, Cellar);
        for (int i = 0; i < 3; i++)
        {
            float z = 12.2f + i * 3f;
            cellar.Solid(3f, z, 9.6f, z + 0.6f, 1.9f, "wine_rack", 1.6f);
        }

        cellar.Solid(0.2f, 19.6f, 1.6f, 21.6f, 1.1f, "joinery", 1.1f).Solid(12.2f, 10.3f, 13.5f, 11.4f, 1.2f, "crate_wood", 1.2f);

        // The first room that is not a cellar: what came in by lorry, on its marks.
        Fitter crates = new(b, Crates);
        foreach ((float x, float z, float high, string texture) in ((float, float, float, string)[])
            [(1.4f, 24f, 1.2f, "crate_stencil"), (3f, 28.4f, 1.8f, "cargo_case"), (6.6f, 25.6f, 1.2f, "crate_stencil"), (9.4f, 29f, 1.2f, "crate_stencil"), (10.4f, 24f, 1.8f, "cargo_case")])
        {
            crates.Solid(x, z, x + 1.6f, z + 1.4f, high, texture, 1.4f).Show(x - 0.25f, z - 0.25f, x + 1.85f, z + 1.65f, 0f, 0.012f, "hazard_stripes", 1.2f);
        }

        crates.Hang(Side.West, 28f, 2.4f, 0.8f, 2.4f, "shipping_board", 1.6f).Show(0f, 31.3f, 13.7f, 31.68f, 2.7f, 3.2f, "pipes", 0.8f).Solid(0.1f, 29.9f, 1.1f, 31.4f, 0.8f, "metal_panel", 1f);

        // The spine: racks humming along one side, pipes overhead, a clock at each end.
        Fitter spine = new Fitter(b, Spine).Show(14.02f, 4f, 14.4f, 31.7f, 2.8f, 3.25f, "pipes", 0.8f).Show(16.7f, 4f, 16.98f, 31.7f, 2.9f, 3.2f, "pipes", 0.6f).Solid(14.02f, 10f, 14.6f, 13f, 2.1f, "server_rack", 1.5f).Solid(14.02f, 21.6f, 14.6f, 25.6f, 2.1f, "server_rack", 1.5f)
            .Hang(Side.North, 15.5f, 0.8f, 1.8f, 2.6f, "wall_clock", 0.8f).Hang(Side.South, 15.5f, 0.9f, 1.3f, 2.2f, "sign_danger", 0.9f).Hang(Side.East, 12f, 1f, 1.1f, 2.1f, "meridian_phone", 1f);
        foreach (float z in (float[])[7f, 9f, 18f, 18.5f, 28f])
        {
            spine.Show(14.6f, z - 0.75f, 16.4f, z - 0.65f, 0f, 0.012f, "hazard_stripes", 0.6f).Show(14.6f, z + 0.65f, 16.4f, z + 0.75f, 0f, 0.012f, "hazard_stripes", 0.6f);
        }

        // Signals: tapes along one wall, two sets to listen at, and a board of who is where.
        new Fitter(b, Signals).Solid(0.05f, 4.4f, 0.75f, 9.4f, 2f, "tape_drive", 1.4f).Solid(2.4f, 4.05f, 9.6f, 4.9f, 0.85f, "launch_desk", 0.9f).Solid(2.8f, 4.05f, 9.2f, 4.4f, 1.9f, "gun_mount", 0.9f, 0.85f).Chair(4.4f, 5.5f, Side.South, "cloth_black").Chair(7.6f, 5.5f, Side.South, "cloth_black")
            .Solid(4f, 7.2f, 7f, 8.3f, 0.78f, "metal_panel", 1f).Show(4.2f, 7.4f, 5.2f, 8.1f, 0.78f, 1.25f, "monitors", 0.7f).Show(5.6f, 7.4f, 6.6f, 8f, 0.78f, 0.8f, "papers_loose", 0.6f).Hang(Side.South, 4f, 3.4f, 1f, 2.6f, "ship_chart", 1.7f).Hang(Side.South, 7.6f, 1.2f, 1.2f, 2.4f, "blueprint", 1.2f)
            .Solid(12.9f, 4.1f, 13.6f, 5.8f, 1.9f, "filing_cabinet", 1.4f).Hang(Side.North, 11.4f, 0.8f, 1.7f, 2.5f, "wall_clock", 0.8f).Show(0.8f, 9.3f, 10f, 9.68f, 2.8f, 3.2f, "pipes", 0.8f);

        // Operations: consoles under a wall of screens, desks in two rows facing them, and the map the lines are drawn on.
        new Fitter(b, Operations).Solid(19f, 4.1f, 29f, 4.9f, 1.1f, "console", 1.1f).Show(20f, 4.02f, 28f, 4.12f, 1.3f, 2.9f, "monitors", 1.6f).Solid(22.4f, 8.2f, 25.6f, 10.2f, 0.9f, "metal_panel", 1f).Show(22.5f, 8.3f, 25.5f, 10.1f, 0.9f, 0.92f, "plans_map", 1.8f)
            .Solid(30f, 11f, 30.9f, 13.6f, 2f, "tape_drive", 1.4f).Hang(Side.South, 21f, 4.4f, 0.9f, 2.9f, "ship_chart", 2f).Hang(Side.East, 6f, 2f, 1f, 2.6f, "blueprint", 1.6f).Solid(18f, 12.9f, 20.4f, 13.7f, 0.78f, "metal_panel", 1f).Show(18.4f, 13f, 19.4f, 13.5f, 0.78f, 1.25f, "monitors", 0.7f)
            .Solid(27f, 12.8f, 29.2f, 13.6f, 0.78f, "metal_panel", 1f).Show(27.4f, 12.9f, 28.4f, 13.4f, 0.78f, 1.25f, "monitors", 0.7f).Chair(20.6f, 5.5f, Side.South, "cloth_black").Chair(24f, 5.5f, Side.South, "cloth_black").Chair(27.4f, 5.5f, Side.South, "cloth_black")
            .Show(17.4f, 4.02f, 18.8f, 4.1f, 1.6f, 2.4f, "launch_clock", 1.2f).Show(29.2f, 4.02f, 30.6f, 4.1f, 1.6f, 2.4f, "launch_clock", 1.2f).Show(17.3f, 13.6f, 31f, 13.98f, 2.95f, 3.3f, "pipes", 0.8f);
        // Stores: the storeman's desk is by the door, with what he has signed for on it.
        new Fitter(b, Stores).Solid(20f, 16f, 20.8f, 20.6f, 2f, "shadow_plates", 1.4f).Solid(27f, 15.6f, 29f, 17f, 1.3f, "crate_metal", 1.3f).Solid(26.8f, 20.4f, 28.4f, 22f, 1.7f, "cargo_case", 1.5f).Solid(22.6f, 14.35f, 25.8f, 14.95f, 2f, "shadow_plates", 1.4f).Solid(17.4f, 14.7f, 18.2f, 16.7f, 0.78f, "metal_panel", 1f)
            .Show(17.5f, 16.2f, 17.8f, 16.5f, 0.78f, 1.1f, "lamp_green_glow", 0.4f).Hang(Side.West, 15.7f, 1.4f, 1.2f, 2.2f, "shipping_board", 1f).Chair(18.7f, 15.7f, Side.East, "cloth_black").Hang(Side.East, 20.9f, 2f, 0.9f, 2.3f, "toolboard", 1.3f).Show(17.3f, 22.6f, 31f, 22.98f, 2.95f, 3.3f, "pipes", 0.8f);

        // Quarters: bunks, lockers, a table with a game left on it, and somewhere to wash.
        Fitter quarters = new Fitter(b, Quarters).Solid(35.6f, 12f, 38f, 13.4f, 0.8f, "joinery", 1f).Show(36.2f, 12.3f, 37f, 13f, 0.8f, 0.82f, "papers_loose", 0.6f).Solid(35f, 22.3f, 41f, 22.9f, 1.9f, "lockers", 1.9f).Chair(36.2f, 14f, Side.South, "cloth_grey").Chair(37.6f, 11.4f, Side.North, "cloth_grey").Basin(Side.North, 33f).Basin(Side.North, 34.2f)
            .Solid(41.6f, 20.4f, 43.9f, 21.4f, 0.95f, "metal_panel", 1f).Hang(Side.West, 14f, 1.6f, 1.1f, 2.2f, "floor_plan", 1.4f).Solid(39f, 4.05f, 39.2f, 9.6f, 2.2f, "metal_panel", 1.4f).Solid(39f, 11.4f, 39.2f, 16.4f, 2.2f, "metal_panel", 1.4f)
            .Solid(35f, 17.4f, 37.6f, 18.6f, 0.8f, "joinery", 1f).Show(35.4f, 17.7f, 35.8f, 18.1f, 0.8f, 0.815f, "dinner_plate", 0.4f).Show(36.6f, 17.9f, 37f, 18.3f, 0.8f, 0.815f, "dinner_plate", 0.4f).Chair(36.2f, 16.9f, Side.North, "cloth_grey").Chair(36.2f, 19.1f, Side.South, "cloth_grey")
            .Solid(32.4f, 7f, 34.6f, 7.8f, 0.5f, "cloth_green", 1f).Solid(31.35f, 11.4f, 32f, 13f, 1.3f, "tape_drive", 1.3f).Hang(Side.North, 36.6f, 2f, 1.2f, 2.5f, "blueprint", 1.4f).Show(31.3f, 4.02f, 44f, 4.4f, 2.95f, 3.3f, "pipes", 0.8f);
        for (int i = 0; i < 4; i++)
        {
            float z = 5.4f + i * 2.6f;
            quarters.Solid(41.8f, z, 43.9f, z + 0.95f, 0.5f, "blanket", 1f).Solid(41.8f, z, 43.9f, z + 0.95f, 1.62f, "blanket", 1f, 1.42f).Show(41.8f, z, 41.88f, z + 0.08f, 0.5f, 1.9f, "gun_steel", 0.5f).Show(41.8f, z + 0.87f, 41.88f, z + 0.95f, 0.5f, 1.9f, "gun_steel", 0.5f)
                .Show(43.4f, z + 0.15f, 43.85f, z + 0.8f, 0.5f, 0.62f, "cloth_white", 0.6f);
        }

        LayTheTable(b);
    }

    /// <summary>The long table, laid for eight: three chairs a side and one at each end, one of them lower than the rest.</summary>
    private static void LayTheTable(LevelBuilder b)
    {
        b.Prop("b.table", TableRoom, new Vector3(23.4f, BaseY, 26.7f), new Vector3(30.6f, BaseY + 0.78f, 28.3f), "wood_polished", 1.6f);
        List<(float X, float Z)> places = [(22.8f, 27.5f), (31.2f, 27.5f)];
        for (int i = 0; i < 3; i++)
        {
            places.Add((25.5f + i * 1.75f, 25.8f));
            places.Add((25.5f + i * 1.75f, LowChair.Z));
        }

        for (int i = 0; i < places.Count; i++)
        {
            (float x, float z) = places[i];
            float back = i == 3 ? 0.72f : 1.15f, seat = i == 3 ? 0.32f : 0.48f;
            b.Prop($"b.chair.{i + 1}", TableRoom, new Vector3(x - 0.26f, BaseY, z - 0.26f), new Vector3(x + 0.26f, BaseY + seat, z + 0.26f), "cloth_black", 0.6f);
            (Vector3 min, Vector3 max) = i < 2
                ? (new Vector3(i == 0 ? x - 0.3f : x + 0.22f, BaseY, z - 0.26f), new Vector3(i == 0 ? x - 0.22f : x + 0.3f, BaseY + back, z + 0.26f))
                : (new Vector3(x - 0.26f, BaseY, z < 27f ? z - 0.3f : z + 0.22f), new Vector3(x + 0.26f, BaseY + back, z < 27f ? z - 0.22f : z + 0.3f));
            b.Prop($"b.chair.{i + 1}.back", TableRoom, min, max, "cloth_black", 0.6f);
            Vector2 card = Vector2.Clamp(new Vector2(x, z), new Vector2(23.8f, 27.1f), new Vector2(30.2f, 27.9f));
            b.Scenery($"b.place.{i + 1}", TableRoom, new Vector3(card.X - 0.2f, BaseY + 0.78f, card.Y - 0.2f), new Vector3(card.X + 0.2f, BaseY + 0.8f, card.Y + 0.2f), "place_setting", 0.4f);
        }

        new Fitter(b, TableRoom).Solid(33f, 23.4f, 36f, 24f, 1f, "wood_polished", 1.2f).Hang(Side.North, 28.6f, 1.8f, 1.1f, 2.5f, "painting_landscape").Hang(Side.South, 24f, 1.6f, 1.1f, 2.5f, "painting_portrait").Hang(Side.South, 30f, 1.6f, 1.1f, 2.5f, "painting_still").Plant(17.9f, 24f).Plant(17.9f, 31f);
    }
}
