using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the rooms downstairs: the hall, the family's side to the west, and the gallery, dining room and servants' side to
// the east (Gavin, 29 Dec 2026: "add proper kitchen and butlers zone", "it should be a somewhat believable manor").
public static partial class Mansion
{
    /// <summary>The bust by the study's bookcase, whose head is a switch.</summary>
    public const string Bust = "study.bust";

    /// <summary>Where the long table is, and the one chair that is lower than the rest.</summary>
    public static readonly Vector3 TableMiddle = new(27f, BaseY, 27.5f), LowChair = new(25.5f, BaseY, 29.2f);

    private static void Furnish(LevelBuilder b)
    {
        FurnishHall(b);
        FurnishStudy(b);
        FurnishWest(b);
        FurnishEast(b);
        FurnishService(b);
        FurnishUpstairs(b);
        FurnishBasement(b);
    }

    /// <summary>The hall: pillars under the landing, the stair with its runner and newel posts, and the chandelier.</summary>
    private static void FurnishHall(LevelBuilder b)
    {
        Fitter hall = new(b, Foyer), west = new(b, FoyerWest), east = new(b, FoyerEast);
        void Pillar(Fitter room, float x, float z) =>
            room.Solid(x - 0.26f, z - 0.26f, x + 0.26f, z + 0.26f, 0.32f, "marble_dark", 1f).Solid(x - 0.18f, z - 0.18f, x + 0.18f, z + 0.18f, 3.3f, "marble_wall", 1.6f, 0.32f)
                .Show(x - 0.28f, z - 0.28f, x + 0.28f, z + 0.28f, 3.3f, Ceiling, "marble_wall", 0.8f);

        foreach (float z in (float[])[8.3f, 11.9f, 15.4f])
        {
            Pillar(hall, 16.3f, z);
            Pillar(hall, 27.7f, z);
        }

        Pillar(hall, 19.8f, 8.3f);
        Pillar(hall, 24.2f, 8.3f);
        foreach (float z in (float[])[18.6f, 21.7f])
        {
            Pillar(west, 16.3f, z);
            Pillar(east, 27.7f, z);
        }

        // The stair: a red runner up marble steps, and a post with a lamp either side of the foot.
        for (int i = 0; i < 20; i++)
        {
            float z = 16f + i * 0.3f, y = (i + 1) * 0.2f;
            b.Scenery($"stair.runner.{i + 1}", $"stair.{i + 1}", new Vector3(20.8f, y - 0.19f, z - 0.012f), new Vector3(23.2f, y + 0.015f, z + 0.3f), "carpet_red", 1.2f);
        }

        foreach (float x in (float[])[19.75f, 24.25f])
        {
            hall.Solid(x - 0.2f, 15.5f, x + 0.2f, 15.9f, 1.25f, "marble_dark", 0.8f).Show(x - 0.04f, 15.66f, x + 0.04f, 15.74f, 1.25f, 1.6f, "brass", 0.4f).Show(x - 0.15f, 15.55f, x + 0.15f, 15.85f, 1.6f, 1.9f, "lamp_glow", 0.4f);
        }

        // The chandelier: a chain, two rings of arms with a light at the end of each, and glass hung under them.
        Vector3 at = Chandelier;
        hall.Show(at.X - 0.03f, at.Z - 0.03f, at.X + 0.03f, at.Z + 0.03f, at.Y + 0.5f, UpperCeiling, "brass", 0.4f).Show(at.X - 0.1f, at.Z - 0.1f, at.X + 0.1f, at.Z + 0.1f, at.Y - 0.35f, at.Y + 0.5f, "brass", 0.5f)
            .Show(at.X - 0.22f, at.Z - 0.22f, at.X + 0.22f, at.Z + 0.22f, at.Y - 0.7f, at.Y - 0.35f, "crystal", 0.5f);
        foreach ((float reach, float y) in ((float, float)[])[(1.1f, at.Y - 0.1f), (0.65f, at.Y + 0.3f)])
        {
            hall.Show(at.X - reach, at.Z - 0.03f, at.X + reach, at.Z + 0.03f, y - 0.03f, y + 0.03f, "brass", 0.4f).Show(at.X - 0.03f, at.Z - reach, at.X + 0.03f, at.Z + reach, y - 0.03f, y + 0.03f, "brass", 0.4f);
            foreach ((float dx, float dz) in ((float, float)[])[(reach, 0f), (-reach, 0f), (0f, reach), (0f, -reach)])
            {
                hall.Show(at.X + dx - 0.07f, at.Z + dz - 0.07f, at.X + dx + 0.07f, at.Z + dz + 0.07f, y, y + 0.26f, "lamp_glow", 0.3f).Show(at.X + dx - 0.06f, at.Z + dz - 0.06f, at.X + dx + 0.06f, at.Z + dz + 0.06f, y - 0.24f, y - 0.03f, "crystal", 0.3f);
            }
        }

        hall.Rug(19.4f, 9.6f, 24.6f, 14.8f).Solid(21.2f, 11.2f, 22.8f, 12.8f, 0.8f, "wood_polished", 1.2f).Solid(21.7f, 11.7f, 22.3f, 12.3f, 1.5f, "foliage", 0.8f, 0.8f);
        west.Plant(16.7f, 20.2f);
        east.Plant(27.3f, 20.2f);

        new Fitter(b, Vestibule).Solid(20.8f, 0.02f, 23.2f, 0.12f, 2.8f, "door_ornate", 2.8f).Rug(20.6f, 0.5f, 23.4f, 3f, "carpet_red").Hang(Side.West, 1.4f, 0.9f, 1.2f, 1.9f, "hat_on_hook").Solid(25.4f, 2.6f, 25.8f, 3.2f, 0.6f, "brass", 0.5f)
            .Window(Side.North, 19.5f).Window(Side.North, 24.6f);
        new Fitter(b, RingNorth).Solid(24.4f, 4.55f, 26.4f, 5.1f, 0.85f, "wood_polished", 1f).Hang(Side.North, 25.4f, 1.3f, 1.3f, 2.4f, "painting_landscape").Hang(Side.North, 19.3f, 1.2f, 1.2f, 2.5f, "painting_portrait").Plant(12.6f, 5.1f);
        new Fitter(b, RingSouth).Solid(25f, 24.9f, 27f, 25.45f, 0.85f, "wood_polished", 1f).Hang(Side.South, 26f, 1.3f, 1.3f, 2.4f, "painting_still").Hang(Side.South, 17.4f, 1.3f, 1.2f, 2.4f, "painting_landscape").Plant(31.4f, 24.8f);
        new Fitter(b, RingWest).Hang(Side.West, 13.6f, 1.4f, 1.1f, 2.5f, "painting_portrait").Sofa(12.1f, 15f, 12.9f, 17.2f, Side.West, "cloth_red").Hang(Side.West, 19.6f, 1.4f, 1.1f, 2.5f, "painting_landscape");
        new Fitter(b, RingEast).Sofa(31.1f, 18f, 31.9f, 20.2f, Side.East, "cloth_red").Hang(Side.East, 19.1f, 1.4f, 1.1f, 2.5f, "painting_still");

        new Fitter(b, Cloakroom).Lavatory(Side.West, 0.9f).Basin(Side.West, 2.3f).Hang(Side.East, 1.2f, 0.9f, 1.1f, 1.8f, "hat_on_hook").Hang(Side.East, 2.3f, 0.9f, 1.1f, 1.8f, "hat_on_hook").Solid(17.2f, 0.7f, 17.68f, 2.8f, 0.45f, "joinery", 1f)
            .Show(15.6f, 0.04f, 16.6f, 0.5f, 0f, 0.5f, "boot", 0.5f);
        new Fitter(b, GunRoom).Solid(31.4f, 0.6f, 31.97f, 3.6f, 2.1f, "shadow_plates", 1.5f).Hang(Side.North, 28f, 1.8f, 1.1f, 2.1f, "toolboard", 1f).Solid(27f, 0.06f, 29f, 0.7f, 0.85f, "joinery", 1.2f).Hang(Side.West, 2.1f, 1.1f, 1.2f, 2.2f, "painting_landscape")
            .Show(27.3f, 0.2f, 27.9f, 0.5f, 0.85f, 1.05f, "cargo_case", 0.6f);
    }

    /// <summary>The study: a desk with the lamp and its papers on it, books on every wall, and by one stretch of them a bust.</summary>
    private static void FurnishStudy(LevelBuilder b)
    {
        Fitter study = new Fitter(b, Study).Solid(4.6f, 5.6f, 7f, 6.8f, 0.85f, "wood_polished", 1.4f).Show(5.65f, 6.05f, 5.95f, 6.35f, 0.85f, 1.2f, "lamp_green_glow", 0.4f).Rug(3.2f, 4.4f, 8.4f, 9f).Chair(5.8f, 5.1f, Side.North, "cloth_green")
            .Show(4.8f, 5.8f, 5.3f, 6.1f, 0.85f, 0.95f, "gun_black", 0.4f).Show(5f, 6.35f, 5.5f, 6.7f, 0.85f, 0.87f, "papers_loose", 0.5f);
        foreach ((float x0, float x1) in ((float, float)[])[(0.5f, 2.2f), (4.2f, 6.4f), (8.4f, 11.2f)])
        {
            study.Solid(x0, 0.05f, x1, 0.45f, 2.4f, "bookshelf", 1.2f);
        }

        study.Solid(0.05f, 0.6f, 0.45f, 4.3f, 2.4f, "bookshelf", 1.2f).Solid(0.05f, 7.9f, 0.45f, 11.6f, 2.4f, "bookshelf", 1.2f).Solid(0.1f, 6.85f, 0.6f, 7.35f, 1.15f, "marble_dark", 0.8f)
            .Show(0.27f, 7.02f, 0.43f, 7.18f, 1.15f, 1.32f, "marble_wall", 0.5f).Show(0.22f, 6.96f, 0.48f, 7.24f, 1.32f, 1.62f, "marble_wall", 0.5f)
            .Sofa(10.6f, 2.6f, 11.5f, 5f, Side.East, "cloth_green").Hang(Side.East, 3.8f, 1.6f, 1.2f, 2.5f, "ship_chart").Solid(8.2f, 11.45f, 10.6f, 11.95f, 1.3f, "card_index", 1.2f).Hang(Side.South, 9.4f, 1.2f, 1.6f, 2.8f, "painting_portrait")
            .Solid(1.6f, 11.5f, 4f, 11.95f, 2.4f, "bookshelf", 1.2f).Solid(9.8f, 6.6f, 10.4f, 7.2f, 0.7f, "joinery", 0.8f).Show(9.85f, 6.65f, 10.35f, 7.15f, 0.7f, 1.2f, "ship_chart", 0.8f);
    }

    /// <summary>The family's side: the greenhouse, the morning room, and the salon along the garden front.</summary>
    private static void FurnishWest(LevelBuilder b)
    {
        new Fitter(b, Morning).Fire(Side.West, 15.5f, "painting_landscape").Sofa(4f, 14f, 6.4f, 14.9f, Side.North, "cloth_red").Sofa(4f, 17.6f, 6.4f, 18.5f, Side.South, "cloth_red").Solid(4.6f, 15.8f, 5.9f, 16.7f, 0.42f, "wood_polished", 1f).Rug(3f, 13.8f, 7.6f, 18.4f)
            .Solid(9.2f, 21.2f, 11.2f, 21.95f, 0.78f, "wood_polished", 1.2f).Chair(10.2f, 20.7f, Side.North).Hang(Side.South, 10.2f, 1.2f, 1.2f, 2.3f, "painting_portrait").Solid(0.05f, 18.6f, 0.45f, 21.4f, 2.3f, "bookshelf", 1.2f)
            .Hang(Side.East, 14.6f, 1.4f, 1.2f, 2.5f, "painting_still").Hang(Side.East, 18.4f, 1.4f, 1.2f, 2.5f, "painting_landscape").Wardrobe(9f, 12.33f, 11.4f, 12.85f, 1f).Plant(1f, 13f);

        Fitter glass = new(b, Greenhouse);
        for (int i = 0; i < 3; i++)
        {
            float x = 1f + i * 3f;
            glass.Solid(x, 25.6f, x + 1.1f, 32.6f, 0.85f, "joinery", 1f).Show(x + 0.05f, 25.7f, x + 1.05f, 32.5f, 0.85f, 1.7f, i == 1 ? "fern" : "foliage", 1f);
        }

        glass.Solid(9.6f, 33.6f, 11.4f, 34.4f, 0.8f, "joinery", 1f).Show(9.8f, 33.7f, 11.2f, 34.3f, 0.8f, 1.05f, "drum", 0.4f).Plant(0.6f, 23f).Plant(9f, 23f).Plant(3f, 34.1f).Solid(10.9f, 25.6f, 11.6f, 26.4f, 0.9f, "drum", 0.8f);

        new Fitter(b, Salon).Fire(Side.South, 22f, "painting_landscape").Sofa(18f, 27.2f, 19f, 29.8f, Side.West, "cloth_red").Sofa(25f, 27.2f, 26f, 29.8f, Side.East, "cloth_red").Rug(19.4f, 26.8f, 24.6f, 30.6f).Solid(21.2f, 28f, 22.8f, 29f, 0.42f, "wood_polished", 1f)
            .Solid(28.2f, 29.7f, 30.6f, 31.2f, 1f, "cloth_black", 1.2f).Show(28.4f, 29.5f, 30.4f, 29.7f, 0.7f, 0.78f, "cloth_white", 0.4f).Chair(29.4f, 28.9f, Side.North, "cloth_black").Window(Side.South, 18.6f).Window(Side.South, 25.6f)
            .Hang(Side.North, 15.6f, 1.6f, 1.1f, 2.6f, "painting_portrait").Hang(Side.North, 28.4f, 1.6f, 1.1f, 2.6f, "painting_still").Plant(12.6f, 31f).Solid(13f, 25.85f, 14.4f, 26.35f, 0.9f, "wood_polished", 1f);
    }

    /// <summary>The gallery and the dining room.</summary>
    private static void FurnishEast(LevelBuilder b)
    {
        string[] paintings = ["painting_landscape", "painting_portrait", "painting_still"];
        Fitter gallery = new Fitter(b, Gallery).Solid(37.8f, 2.4f, 38.2f, 6.8f, 2.6f, "wall_damask", 2f).Solid(35f, 5.4f, 35.6f, 7.2f, 0.45f, "cloth_red", 1f).Solid(40.6f, 5f, 41.2f, 6.8f, 0.45f, "cloth_red", 1f);
        for (int i = 0; i < 4; i++)
        {
            gallery.Hang(Side.East, 1.6f + i * 2.4f, 1.5f, 1f, 2.5f, paintings[i % 3]).Hang(Side.North, 34f + i * 2.7f, 1.3f, 1.1f, 2.4f, paintings[(i + 1) % 3]);
        }

        for (int i = 0; i < 2; i++)
        {
            float z = 3.6f + i * 2f;
            gallery.Show(37.74f, z - 0.65f, 37.79f, z + 0.65f, 1f, 2.3f, paintings[i], 1.3f).Show(38.21f, z - 0.65f, 38.26f, z + 0.65f, 1f, 2.3f, paintings[2 - i], 1.3f);

            // Marble heads on plinths, none of which does anything.
            float x = 33.4f + i * 9.6f;
            gallery.Solid(x - 0.25f, 0.5f, x + 0.25f, 1f, 1.15f, "marble_dark", 0.8f).Show(x - 0.13f, 0.62f, x + 0.13f, 0.9f, 1.15f, 1.6f, "marble_wall", 0.5f);
        }

        // Laid for twelve, by people who expect to be waited on.
        Fitter dining = new Fitter(b, Dining).Solid(35.4f, 14.7f, 41.8f, 16.1f, 0.76f, "wood_polished", 1.4f).Rug(34.4f, 13.4f, 42.6f, 17.4f, "carpet_red").Fire(Side.East, 15.4f, "painting_portrait")
            .Solid(37.4f, 18.95f, 40.6f, 19.47f, 0.95f, "wood_polished", 1.2f).Show(37.8f, 19.1f, 40.2f, 19.4f, 0.95f, 1.15f, "gun_silver", 0.4f).Hang(Side.South, 39f, 1.8f, 1.4f, 2.8f, "painting_still").Hang(Side.North, 36.5f, 1.8f, 1.2f, 2.6f, "painting_landscape")
            .Show(38.4f, 15.2f, 38.8f, 15.6f, 0.76f, 1.15f, "brass", 0.4f);
        for (int i = 0; i < 5; i++)
        {
            float x = 36.2f + i * 1.2f;
            dining.Chair(x, 14.3f, Side.North).Chair(x, 16.5f, Side.South).Show(x - 0.2f, 14.75f, x + 0.2f, 15.1f, 0.76f, 0.775f, "place_setting", 0.4f).Show(x - 0.2f, 15.7f, x + 0.2f, 16.05f, 0.76f, 0.775f, "place_setting", 0.4f);
        }

        dining.Chair(35f, 15.4f, Side.West).Chair(42.2f, 15.4f, Side.East);
    }

    /// <summary>The servants' side: the butler's pantry with the keys, the kitchen, and the hall where they eat.</summary>
    private static void FurnishService(LevelBuilder b)
    {
        // The butler's desk is under the board with the keys on it. The list of who is staying is on the desk, and his pass.
        new Fitter(b, Pantry).Solid(32.33f, 21f, 33.05f, 22.9f, 0.8f, "joinery", 1.2f).Hang(Side.West, 21.95f, 1.5f, 1.15f, 2.1f, "key_board", 0.95f).Chair(33.45f, 23.1f, Side.South, "cloth_green").Show(32.4f, 22.55f, 32.65f, 22.8f, 0.8f, 1.1f, "lamp_green_glow", 0.4f)
            .Wardrobe(36f, 23.95f, 37.45f, 24.47f, 2.2f, "china_cupboard").Solid(32.33f, 23.5f, 32.95f, 24.45f, 1.9f, "wine_rack", 1.2f).Solid(36.9f, 19.85f, 37.47f, 21.6f, 0.9f, "metal_panel", 0.9f).Hang(Side.East, 20.7f, 1.6f, 1.4f, 2.2f, "china_cupboard", 1.2f, 0.2f)
            .Hang(Side.North, 33.3f, 0.6f, 1.8f, 2.4f, "wall_clock", 0.6f);

        new Fitter(b, Servants).Solid(34.3f, 26.6f, 35.4f, 30.4f, 0.76f, "joinery", 1.4f).Solid(33.5f, 26.7f, 33.85f, 28f, 0.45f, "joinery", 1f).Solid(35.8f, 26.7f, 36.15f, 28f, 0.45f, "joinery", 1f).Solid(35.8f, 29.2f, 36.15f, 30.3f, 0.45f, "joinery", 1f)
            .Show(34.5f, 27f, 34.9f, 27.4f, 0.76f, 0.775f, "dinner_plate", 0.4f).Show(34.8f, 28.6f, 35.2f, 29f, 0.76f, 0.775f, "dinner_plate", 0.4f).Hang(Side.North, 36.4f, 1.8f, 1.7f, 2.2f, "brass_bell", 0.45f).Hang(Side.South, 33.6f, 0.9f, 1.1f, 1.8f, "hat_on_hook").Hang(Side.South, 34.8f, 0.9f, 1.1f, 1.8f, "hat_on_hook")
            .Wardrobe(35.8f, 31.15f, 37.4f, 31.67f, 1.9f, "china_cupboard").Hang(Side.West, 26f, 0.6f, 1.8f, 2.4f, "wall_clock", 0.6f);

        Fitter kitchen = new Fitter(b, Kitchen).Solid(43.1f, 21.8f, 43.95f, 27f, 0.95f, "range_front", 0.95f).Show(43.4f, 21.8f, 43.96f, 27f, 2.1f, 2.6f, "gun_steel", 1f).Solid(39.8f, 22.4f, 41.2f, 27.2f, 0.9f, "joinery", 1.4f)
            .Solid(39f, 31.05f, 42.2f, 31.67f, 0.9f, "metal_panel", 0.9f).Hang(Side.South, 40.6f, 1.2f, 1.2f, 2.3f, "sash_window", 1.2f).Solid(39.4f, 19.83f, 42.4f, 20.35f, 2.2f, "china_cupboard", 1.2f).Solid(43.05f, 28.2f, 43.95f, 29.8f, 2f, "cloth_white", 1.4f)
            .Show(43.02f, 28.9f, 43.05f, 29.1f, 1f, 1.3f, "gun_steel", 0.4f).Solid(43.1f, 20f, 43.95f, 21.4f, 1.8f, "shelf_goods", 1.2f).Solid(37.85f, 24.6f, 38.3f, 27f, 2f, "shelf_goods", 1.2f).Solid(42.9f, 30.4f, 43.9f, 31.4f, 0.8f, "crate_wood", 0.9f);
        for (int i = 0; i < 4; i++)
        {
            // Pans on a rail over the table, and what tomorrow's lunch is to be.
            float z = 23f + i * 1.1f;
            kitchen.Show(40.3f, z, 40.7f, z + 0.35f, 2.2f, 2.45f, "brass", 0.4f).Show(40f + i % 2 * 0.6f, z, 40.4f + i % 2 * 0.6f, z + 0.35f, 0.9f, 1.05f, i % 2 == 0 ? "produce" : "drum", 0.4f);
        }

        kitchen.Show(40.48f, 22.8f, 40.52f, 26.9f, 2.45f, 2.5f, "gun_steel", 0.5f);
    }
}
