using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the house and in the laboratory: pictures, damask and dark wood upstairs; benches, glass and nothing out of place below.
public static partial class Fortress
{
    /// <summary>The tanks' shields: how high they rise, and what each is called.</summary>
    private const float ShieldHigh = TankTop + 0.4f;

    private static string ShieldOf(string tank) => tank + ".shield";

    private static void FurnishHouse(LevelBuilder b)
    {
        const int north = LevelBuilder.North, south = LevelBuilder.South, east = LevelBuilder.East, west = LevelBuilder.West;

        // The hall: pillars, a carpet, a gallery nobody can reach, and two heavy tables to die behind.
        new RoomFitter(b, Hall).Column(15.4f, 9f, 7f).Column(24.6f, 7.4f, 7f).Column(15.4f, 5.8f, 7f).Column(24.6f, 12.4f, 7f).Rug(18.4f, 3f, 21.6f, 17.4f, "carpet_red", 2f)
            .Solid(17f, 7f, 18.2f, 8f, 0.95f, "marble_dark", 1.2f).Solid(21.6f, 7f, 22.8f, 8f, 0.95f, "marble_dark", 1.2f)
            .Show(12f, 2f, 28f, 3f, 3.6f, 3.85f, "marble_wall").Show(12f, 2.94f, 28f, 3f, 3.85f, 4.7f, "balustrade", 0.85f)
            .Hang(north, 20f, 2.6f, 0.9f, 3.1f, "painting_portrait").Hang(west, 6f, 2.2f, 1.2f, 2.8f, "painting_landscape").Hang(west, 12f, 2.2f, 1.2f, 2.8f, "painting_still").Hang(east, 6f, 2.2f, 1.2f, 2.8f, "painting_landscape")
            .Plant(12.8f, 16.8f).Plant(27.2f, 16.8f).Show(19.1f, 9.1f, 20.9f, 10.9f, 4.9f, 5.2f, "brass").Show(19.96f, 9.96f, 20.04f, 10.04f, 5.2f, 7f, "gun_black").Lamp(LampLight, 10f, (15f, 12f), (25f, 5f), (20f, 9.4f));

        new RoomFitter(b, Gallery).Rug(29.4f, -2.4f, 31.2f, 17f, "carpet_red", 1.8f).Table(31.7f, 5.4f, 32.3f, 7.4f, "papers_loose", high: 0.85f).Solid(28.5f, 7f, 29.1f, 7.6f, 1.1f, "marble_dark").Show(28.62f, 7.12f, 28.98f, 7.48f, 1.1f, 1.7f, "marble_wall", 0.6f)
            .Plant(31.7f, 11f).Hang(west, 4f, 1.8f, 1.2f, 2.5f, "painting_portrait").Hang(east, 9f, 2f, 1.2f, 2.6f, "painting_landscape").Hang(east, 14f, 1.6f, 1.2f, 2.5f, "painting_still").Hang(south, 30.3f, 1.4f, 0.9f, 3f, "sash_window").Lamp(LampLight, 8f, (30.3f, 5f), (30.3f, 15f));

        // Dinner had been laid for twelve.
        RoomFitter dining = new RoomFitter(b, Dining).Rug(35f, 0.8f, 43f, 4.8f).Table(36f, 2.2f, 42f, 3.5f, "place_setting", high: 0.8f);
        for (float x = 36.8f; x < 42f; x += 1.5f)
        {
            dining.Chair(x, 1.7f, north).Chair(x, 4f, south);
        }

        dining.Solid(41.4f, -3f, 45f, -2.4f, 1.05f, "wood_polished").Show(41.8f, -2.9f, 44.6f, -2.5f, 1.05f, 1.08f, "dinner_plate", 0.5f).Hang(east, 3f, 2.6f, 1.2f, 3f, "painting_still").Hang(west, 5f, 2f, 1.2f, 2.8f, "painting_landscape").Hang(south, 37f, 2f, 1.2f, 2.8f, "painting_portrait").Plant(45.4f, 7.3f).Plant(33.2f, -2.4f)
            .Lamp(LampLight, 8f, (37f, 0f), (42f, 5f));

        new RoomFitter(b, Pantry).Solid(37f, 12.9f, 41f, 13.9f, 0.94f, "wood_dark", 1.2f).Solid(32.6f, 9f, 33.3f, 13.4f, 2f, "china_cupboard", 2f).Solid(45.3f, 9.6f, 46f, 15f, 0.95f, "metal_panel").Show(45.4f, 11f, 45.9f, 12.4f, 0.95f, 1.5f, "brass").Solid(37f, 17.1f, 41f, 17.7f, 2f, "wine_rack").Solid(33f, 16.9f, 34f, 17.6f, 1f, "crate_wood")
            .Hang(east, 12.3f, 1.8f, 1.7f, 3f, "sash_window").Lamp(LampLight, 8f, (36f, 11f), (42.6f, 15f));

        // The music room. The wall with the way down in it is panelled all along (PanelMusicRoom).
        new RoomFitter(b, Music).Rug(35.6f, -14.6f, 41.6f, -8.6f).Solid(37f, -13f, 39.4f, -11.2f, 0.98f, "wood_polished", 1.4f).Show(37.1f, -11.2f, 39.3f, -10.85f, 0.68f, 0.76f, "ceiling_plaster").Chair(38.2f, -10.3f, south, "cloth_black")
            .Sofa(40.6f, -16.8f, 44f, -15.9f, true, "cloth_red").Chair(43f, -7.4f, south).Chair(41.6f, -7.4f, south).Chair(34f, -6f, west).Plant(45.4f, -16.4f).Plant(33.2f, -4f)
            .Hang(east, -12.2f, 1.1f, 1f, 2.1f, "painting_landscape", thick: 0.08f).Hang(east, -5.6f, 1.1f, 1f, 2.1f, "painting_portrait", thick: 0.08f).Hang(north, 36f, 1.4f, 0.9f, 3f, "sash_window").Hang(north, 39f, 1.4f, 0.9f, 3f, "sash_window").Hang(south, 35f, 1.8f, 1.1f, 2.7f, "painting_still").Hang(west, -8f, 2f, 1.1f, 2.7f, "painting_landscape")
            .Lamp(LampLight, 8f, (36f, -7f), (42f, -12f));

        new RoomFitter(b, Library).Solid(18f, -12.8f, 26f, -12.2f, 2.3f, "bookshelf", 2.3f).Solid(18f, -7.2f, 26f, -6.6f, 2.3f, "bookshelf", 2.3f).Table(20f, -10.3f, 24f, -9.1f, "books", high: 0.8f).Chair(21f, -8.6f, south, "cloth_green").Chair(23f, -8.6f, south, "cloth_green").Rug(15f, -11.6f, 30f, -8f, "carpet_red", 2f)
            .Solid(18f, -17f, 30f, -16.6f, 2.8f, "bookshelf", 2.8f).Solid(18f, -3.7f, 26f, -3.3f, 2.8f, "bookshelf", 2.8f).Solid(29.4f, -8.8f, 30.4f, -7.8f, 0.7f, "wood_polished").Show(29.55f, -8.65f, 30.25f, -7.95f, 0.7f, 1.4f, "globe", 0.7f).Hang(west, -13f, 2f, 1.1f, 2.7f, "painting_portrait")
            .Lamp(LampLight, 8f, (17f, -10f), (28.6f, -10f));

        new RoomFitter(b, WinterGarden).Solid(6f, -11.6f, 10f, -10f, 0.55f, "limestone", 1.4f).Show(6.2f, -11.4f, 9.8f, -10.2f, 0.55f, 1.9f, "hedge", 1.6f).Solid(6f, -6f, 9.4f, -4.4f, 0.55f, "limestone", 1.4f).Show(6.2f, -5.8f, 9.2f, -4.6f, 0.55f, 2.1f, "hedge", 1.6f).Solid(6f, -16.4f, 10f, -14.8f, 0.55f, "limestone", 1.4f).Show(6.2f, -16.2f, 9.8f, -15f, 0.55f, 1.8f, "hedge", 1.6f)
            .Plant(12.6f, -10.4f, 2.6f).Plant(12.6f, -14f, 2.4f).Plant(2.8f, -4.2f, 2.5f).Plant(2.8f, -9.6f, 2.2f).Hang(north, 8f, 11f, 0.4f, 4f, "window_dark", 2f).Lamp(LampLight, 7f, (11f, -8.6f), (4.4f, -13f));

        // The study, as far as the house goes: the desk, and the drawing on it.
        new RoomFitter(b, Study).Rug(-8f, -13.4f, -2f, -8.4f).Solid(-6.5f, -11.3f, -3.6f, -10.1f, 0.84f, "wood_polished", 1.3f).Show(-4.06f, -10.86f, -3.94f, -10.74f, 0.84f, 1.14f, "brass", 0.5f).Show(-4.19f, -10.99f, -3.81f, -10.61f, 1.12f, 1.29f, "cloth_green", 0.5f).Show(-6.3f, -10.7f, -5.7f, -10.3f, 0.84f, 0.86f, "papers_loose", 0.5f).Chair(-5f, -11.9f, north, "cloth_green")
            .Solid(-11f, -15f, -10.6f, -8f, 2.8f, "bookshelf", 2.8f).Solid(-8f, -5.4f, -1f, -5f, 2.8f, "bookshelf", 2.8f).Solid(-2.6f, -17f, -0.4f, -16.4f, 1.35f, "filing_cabinet", 1.35f).Hang(north, -6f, 2.4f, 1.2f, 2.9f, "painting_landscape").Hang(east, -7.6f, 1.6f, 1.2f, 2.6f, "plans_map").Plant(1f, -6f)
            .Solid(-9.4f, -13.4f, -8.4f, -12.4f, 0.46f, "cloth_green").Lamp(LampLight, 8f, (-7f, -9f), (-1.6f, -13f)).Glow(-4f, 1.2f, -10.8f, new Vector3(0.2f, 0.6f, 0.3f), 3f);

        // The shade of the desk lamp as it is lit, over the same one dark: it goes with the mains.
        b.Staged(DeskLampLit, Study, new Vector3(-4.2f, VillaY + 1.11f, -11f), new Vector3(-3.8f, VillaY + 1.3f, -10.6f), "lamp_green_glow", 0.5f);
        new RoomFitter(b, Closet).Glow(47.3f, 2.4f, -10f, StripLight * 0.5f, 3f).Show(47f, -10.3f, 47.6f, -9.7f, 2.54f, 2.6f, "lamp_white_glow");
    }

    private static void FurnishLab(LevelBuilder b)
    {
        const int north = LevelBuilder.North, south = LevelBuilder.South, east = LevelBuilder.East, west = LevelBuilder.West;
        new RoomFitter(b, Reception).Solid(42f, -11.8f, 43.1f, -8.2f, 1.1f, "lab_panel", 1.4f).Show(41.94f, -11.86f, 43.16f, -8.14f, 1.1f, 1.15f, "metal_panel").Show(42.2f, -10.8f, 42.7f, -10.2f, 1.15f, 1.55f, "monitors", 0.5f).Solid(38.4f, -10f, 39.1f, -7.6f, 0.45f, "seat_blue").Solid(45f, -15.6f, 47.4f, -14.9f, 0.45f, "seat_blue")
            .Hang(west, -8.8f, 1.8f, 1f, 2.4f, "symbol_meridian").Hang(south, 46.4f, 1.6f, 1f, 2.2f, "notice_no_entry").Plant(47.6f, -5f).Lamp(StripLight, 8f, (41f, -13f), (45.6f, -10f), (41f, -7f)).Beacon(43f, 2.9f, -15.6f);
        new RoomFitter(b, GuardRoom).Solid(42.4f, 4.1f, 47.8f, 5.1f, 0.82f, "metal_panel").Show(44.6f, 4.3f, 45.2f, 4.8f, 0.82f, 0.84f, "papers_loose", 0.5f).Chair(44f, 3.6f, north, "seat_blue").Chair(46f, 3.6f, north, "seat_blue").Solid(47.6f, -3.4f, 48.3f, -0.6f, 2f, "locker_row", 2f).Solid(38f, -3.5f, 38.6f, -1.4f, 2f, "locker_row", 2f).Solid(41.4f, -1.4f, 43f, -0.6f, 1.1f, "crate_metal")
            .Hang(east, 2f, 2.6f, 1f, 2.3f, "monitors", 1.3f).Hang(south, 40.6f, 1.2f, 1f, 2.1f, "duty_board").Lamp(StripLight, 8f, (41f, 2f), (46f, 0f)).Beacon(38.6f, 2.8f, 5.6f);
        new RoomFitter(b, Passage).Stripe(west, -16f, -7f).Stripe(west, -5f, 6f).Stripe(east, -16f, -14f).Stripe(east, -12f, 2f).Stripe(east, 4f, 6f).Solid(36.7f, -9.4f, 37.7f, -8.2f, 1.2f, "cargo_case").Solid(34f, 0.6f, 34.9f, 1.8f, 1.2f, "cargo_case").Hang(west, -11f, 1.2f, 1f, 2.1f, "fire_point").Hang(north, 35.8f, 1.4f, 1f, 2.2f, "notice_clear")
            .Lamp(StripLight, 7f, (35.8f, -13f), (35.8f, -6f), (35.8f, 1f)).Beacon(35.8f, 2.9f, -9.6f);
        new RoomFitter(b, Airlock).Show(29f, -8f, 33.7f, -7.96f, 1f, 1.5f, "hazard_stripes", 0.5f).Show(29f, -4.04f, 33.7f, -4f, 1f, 1.5f, "hazard_stripes", 0.5f).Show(30.6f, -7.6f, 32.2f, -7.5f, 2f, 2.1f, "pipes").Show(30.6f, -4.5f, 32.2f, -4.4f, 2f, 2.1f, "pipes").Show(30.4f, -7f, 32.4f, -5f, 0f, 0.02f, "grating").Lamp(new Vector3(0.6f, 0.95f, 1.2f), 5f, (31.35f, -6f));

        new RoomFitter(b, LabOne).Bench(21f, -9.6f, 24.4f, -8.5f).Bench(21f, -3.6f, 24.4f, -2.5f).Bench(16f, -6.6f, 18.8f, -5.6f).Hang(east, -10.6f, 1.4f, 1f, 2.2f, "notice_no_entry").Hang(west, -4.5f, 3f, 1f, 2.5f, "monitors", 1.5f).Solid(14f, -13.6f, 14.7f, -11.6f, 2f, "cold_case", 2f)
            .Lamp(StripLight, 8f, (25f, -11f), (18f, -11f), (25f, -2.4f), (18f, -2f)).Beacon(21f, 2.9f, -6f);
        new RoomFitter(b, ColdStore).Solid(18.8f, -20.3f, 21.2f, -19.2f, 0.94f, "cold_case", 0.94f).Solid(16f, -20.8f, 16.8f, -15f, 2.1f, "cold_case", 2.1f).Solid(23.2f, -20.8f, 24f, -15f, 2.1f, "cold_case", 2.1f).Lamp(new Vector3(0.6f, 0.9f, 1.3f), 6f, (20f, -17f));
        new RoomFitter(b, LabStores).Solid(17f, 5f, 17.8f, 8.8f, 2.1f, "shelf_medicine", 2.1f).Solid(20f, 8.2f, 26f, 9f, 2.1f, "shelf_medicine", 2.1f).Solid(26.2f, 3.4f, 27f, 7f, 2.1f, "shelf_medicine", 2.1f).Solid(19.6f, 6.4f, 21f, 7.4f, 1f, "cargo_case").Lamp(StripLight, 7f, (22f, 5.6f));
        new RoomFitter(b, PassageTwo).Stripe(west, -14f, -3f).Stripe(west, -1f, 2f).Stripe(east, -14f, -11f).Stripe(east, -9f, 2f).Solid(12.7f, -6f, 13.7f, -4.8f, 1.2f, "cargo_case").Hang(south, 11.8f, 1.4f, 1f, 2.2f, "sign_danger").Lamp(StripLight, 7f, (11.8f, -9f), (11.8f, -2f)).Beacon(11.8f, 2.9f, -5.6f);
        // A case just inside the door from the passage, to get behind: this is the room most runs ended in.
        new RoomFitter(b, LabTwo).Solid(4.6f, -3.3f, 5.6f, -2.1f, 1.25f, "cargo_case").Bench(0f, -7.8f, 3.4f, -6.7f).Bench(-5.4f, -9f, -2f, -7.9f).Bench(-3.4f, -2.8f, 0f, -1.7f).Bench(6f, -9.2f, 8.6f, -8.1f).Hang(north, 1f, 3f, 1f, 2.5f, "monitors", 1.5f).Lamp(StripLight, 8f, (6f, -11f), (-3f, -11f), (6.6f, -4f), (-4f, -4.4f)).Beacon(1f, 2.9f, -5f);
        new RoomFitter(b, CellBlock).Solid(7.3f, 2.5f, 8.2f, 3.4f, 1f, "cargo_case").Hang(west, 4f, 1.2f, 1f, 2f, "duty_board").Lamp(StripLight, 6f, (-3f, 4f), (4f, 4f));
        foreach ((string cell, Vector2 door) in Cells.Zip(CellDoors))
        {
            new RoomFitter(b, cell).Solid(door.X + 1.2f, 7.4f, door.X + 2.1f, 9.4f, 0.45f, "prison_bay").Show(door.X + 1.2f, 7.4f, door.X + 2.1f, 9.4f, 0.45f, 0.55f, "blanket").Lamp(StripLight * 0.6f, 4f, (door.X - 0.6f, 8f));
        }

        FurnishMainLab(b);

        // Steel boxes under the floor about every tank, to come up out of it.
        foreach ((string id, string room, float x, float z) in Tanks)
        {
            const float half = TankWide / 2f + 0.16f;
            b.Staged(ShieldOf(id), room, new Vector3(x - half, LabY - ShieldHigh - 0.02f, z - half), new Vector3(x + half, LabY - 0.02f, z + half), "blast_shield", 1.4f);
        }
    }

    private static void FurnishMainLab(LevelBuilder b)
    {
        RoomFitter main = new RoomFitter(b, MainLab).Bench(-21.4f, -9.4f, -18f, -8.3f).Bench(-21.4f, -3.4f, -18f, -2.3f).Solid(-26f, -13.4f, -22f, -12.5f, 2f, "server_rack", 2f).Solid(-14.4f, -10.4f, -13.4f, -8.6f, 1.2f, "cargo_case").Solid(-14.4f, -3.2f, -13.4f, -1.4f, 1.2f, "cargo_case")

            // The console under the screen.
            .Solid(-29.8f, -8f, -28.9f, -4f, 0.95f, "console", 1f).Show(-29.8f, -8f, -29.3f, -4f, 0.95f, 1.3f, "monitors", 0.7f)
            .Show(-29f, -17.4f, -9f, -17.2f, 3.6f, 3.8f, "pipes").Show(-29f, 5.2f, -9f, 5.4f, 3.6f, 3.8f, "pipes")
            .Lamp(StripLight, 10f, (-12f, -13f), (-12f, 1f), (-19f, -6f), (-26f, -13f), (-26f, 1f)).Beacon(-20f, 4.7f, -12f).Beacon(-20f, 4.7f, 1f).Glow(-28.4f, 2.8f, -6f, new Vector3(0.35f, 0.5f, 0.6f), 7f);
        main.Show(-9.8f, -13.6f, -8.32f, -11.6f, 4.9f, 4.95f, "metal_panel").Hang(LevelBuilder.East, -12.4f, 2.2f, 1f, 3.2f, "symbol_meridian");
    }
}
