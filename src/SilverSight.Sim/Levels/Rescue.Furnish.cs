using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

// What is in the parts of the castle that ESCAPE never goes to. The cells, the gantry, the walls and the road are furnished by ESCAPE.
public static partial class Rescue
{
    private static readonly string[] Pictures = ["painting_portrait", "painting_landscape", "painting_still"];

    private static void FurnishRescue(LevelBuilder b)
    {
        FurnishCells(b);
        FurnishWalls(b);
        FurnishYard(b);
        FurnishParapet(b);
        FurnishRoad(b);
        FurnishCouncil(b);
        FurnishCourt(b);
        FurnishWayUp(b);
        FurnishUpper(b);
    }

    /// <summary>A long table by firelight: the fire is behind the man at the head of it, and what other light there is runs along the walls, so that everyone at it is a shape.</summary>
    private static void FurnishCouncil(LevelBuilder b)
    {
        Fitter room = new(b, Chamber);
        room.Table(-29f, 29.25f, -21f, 30.75f, "wood_polished").Show(-32f, 28.2f, -31.4f, 31.8f, 0f, 2.6f, "wall_stone", 1.6f).Show(-31.4f, 28.9f, -31.35f, 31.1f, 0.1f, 1.5f, "flame_glow", 1.5f)
            .Glow(-30.9f, 1f, 30f, FireLight * 1.15f, 5.4f).Glow(-31f, 2.3f, 27.6f, FireLight * 0.7f, 2.6f).Glow(-31f, 2.3f, 32.4f, FireLight * 0.7f, 2.6f)
            .Show(-31f, 26f, -19.2f, 34f, 0f, 0.012f, "carpet_red", 1.6f);
        foreach ((float x, float z, bool north) in ((float, float, bool)[])[(-22.6f, 28.2f, true), (-24.5f, 28.2f, true), (-26.4f, 28.2f, true), (-23.6f, 31.8f, false), (-26f, 31.8f, false), (-28.3f, 31.8f, false)])
        {
            room.Solid(x - 0.26f, z - (north ? 0.1f : 0.36f), x + 0.26f, z + (north ? 0.36f : 0.1f), 0.45f, "carpet_red", 0.6f).Show(x - 0.26f, z - (north ? 0.16f : -0.1f), x + 0.26f, z - (north ? 0.1f : -0.16f), 0f, 1.25f, "wood_polished", 0.8f);
        }

        // The man at the head of it, and your own chair.
        room.Solid(-30.1f, 29.7f, -29.5f, 30.3f, 0.45f, "carpet_red", 0.6f).Show(-30.16f, 29.74f, -30.1f, 30.26f, 0f, 0.92f, "wood_polished", 0.8f).Solid(-20.5f, 29.74f, -20f, 30.26f, 0.45f, "carpet_red", 0.6f);
        Vector3 wash = new(1.5f, 1.15f, 0.95f);
        foreach (float x in (float[])[-29f, -25f, -21f])
        {
            room.Glow(x, 1.9f, 24.85f, wash, 2.5f).Glow(x, 1.9f, 34.45f, wash, 2.5f).Hang(LevelBuilder.South, x, 1.5f, 1.4f, 2.8f, Pictures[(int)(-x) / 4 % 3], 1.5f);
        }

        // Candles down the table, each with only the table to light.
        foreach (float x in (float[])[-27.4f, -25f, -22.6f])
        {
            room.Show(x - 0.09f, 29.91f, x + 0.09f, 30.09f, 0.79f, 0.82f, "brass", 0.3f).Show(x - 0.025f, 29.975f, x + 0.025f, 30.025f, 0.82f, 0.98f, "cloth_white", 0.3f).Show(x - 0.02f, 29.98f, x + 0.02f, 30.02f, 0.98f, 1.06f, "lamp_glow", 0.1f)
                .Glow(x, 1.16f, 30f, new Vector3(1.1f, 0.72f, 0.34f), 1.7f);
        }

        room.Show(-28.7f, 29.75f, -28.3f, 30.25f, 0.795f, 0.8f, "papers_loose", 0.5f).Show(-23f, 29.4f, -22.7f, 29.75f, 0.795f, 0.8f, "place_setting", 0.4f).Show(-26.6f, 29.4f, -26.2f, 29.75f, 0.795f, 0.8f, "place_setting", 0.4f)
            .Show(-23.8f, 30.25f, -23.4f, 30.6f, 0.795f, 0.8f, "place_setting", 0.4f).Show(-28.5f, 30.3f, -28.1f, 30.6f, 0.795f, 0.8f, "place_setting", 0.4f).Solid(-19f, 25f, -18.02f, 27.4f, 0.95f, "wood_polished", 1f).Solid(-18.7f, 32.6f, -18.02f, 34f, 2.2f, "bookshelf", 1.6f);

        new Fitter(b, Corridor).Lamp(OldLamp, 7f, (-18f, 22.5f), (-26.5f, 22.5f)).Show(-33.4f, 21.8f, -14.6f, 23.2f, 0f, 0.012f, "carpet_red", 1.6f).Hang(LevelBuilder.South, -24.6f, 1.2f, 1.2f, 2.5f, Pictures[0], 1.4f).Hang(LevelBuilder.South, -28.6f, 1.6f, 1.3f, 2.4f, Pictures[1], 1.6f)
            .Hang(LevelBuilder.North, -22.4f, 1.6f, 1.3f, 2.4f, Pictures[2], 1.6f).Solid(-15.2f, 23.3f, -14.02f, 23.98f, 0.95f, "wood_polished", 1f).Hang(LevelBuilder.West, 22.5f, 1.4f, 0.2f, 1.9f, "hat_on_hook", 0.9f);
        new Fitter(b, "council.stair.9").Glow(-29.5f, 3f, 17.9f, OldLamp, 7f);
        new Fitter(b, Lobby).Lamp(OldLamp, 6f, (-28.4f, 11.4f)).Solid(-30.98f, 11f, -30.4f, 13f, 0.46f, "oak_beams").Hang(LevelBuilder.West, 12f, 1.6f, 1f, 1.9f, "hat_on_hook", 0.9f).Solid(-27f, 13f, -26.02f, 13.98f, 1f, "crate_wood", 1f);
    }

    /// <summary>The court: a fire in the middle of it, a lamp over each door, and enough standing about to go from one shadow to the next.</summary>
    private static void FurnishCourt(LevelBuilder b)
    {
        Fitter court = new Fitter(b, Court).Brazier(-17f, 0.2f).Glow(-28.5f, 2.9f, 8.3f, OldLamp, 5f).Hang(LevelBuilder.South, -28.5f, 0.3f, 2.75f, 3f, "lamp_glow")
            // The two on the north side are nearly out: enough to say where the doors are, and not enough to be caught in.
            .Glow(-16f, 3f, -11.4f, OldLamp * 0.4f, 2.4f).Hang(LevelBuilder.North, -16f, 0.3f, 2.85f, 3.1f, "lamp_glow").Glow(-30.5f, 2.8f, -11.4f, OldLamp * 0.4f, 2.4f).Hang(LevelBuilder.North, -30.5f, 0.3f, 2.6f, 2.85f, "lamp_glow")

            .Glow(-6.8f, 2.9f, 4f, OldLamp, 4.6f).Hang(LevelBuilder.East, 4f, 0.3f, 2.75f, 3f, "lamp_glow");

        // The well, with its roof; two wagons; what is stacked against the walls; and snow that has been shovelled into heaps.
        court.Solid(-25.1f, -3.1f, -22.9f, -0.9f, 1f, "wall_stone", 1.2f).Show(-24.9f, -2.9f, -23.1f, -1.1f, 1f, 1.02f, "glass_dark", 1f).Show(-25.05f, -2.08f, -24.95f, -1.92f, 1f, 2.5f, "oak_beams").Show(-23.05f, -2.08f, -22.95f, -1.92f, 1f, 2.5f, "oak_beams")
            .Show(-25.4f, -3.3f, -22.6f, -0.7f, 2.5f, 2.62f, "snow_fresh", 1.5f)
            .Solid(-31f, -5.6f, -29.2f, -1.8f, 1.5f, "wagon_wood", 1.2f).Solid(-13.6f, -5.4f, -10.2f, -3.6f, 1.5f, "wagon_wood", 1.2f).Solid(-20.6f, 6.4f, -16f, 7.6f, 1.3f, "slat_timber", 1.2f).Show(-20.7f, 6.3f, -15.9f, 7.7f, 1.3f, 1.42f, "snow_fresh", 1.5f)
            .Solid(-26f, 2.2f, -24.4f, 3.6f, 1.2f, "crate_wood", 1.2f).Crate(-24.2f, 2.5f, 0.9f, 14f).Solid(-11.2f, -2.2f, -10f, 4.4f, 1.6f, "crate_wood", 1.6f).Solid(-20.6f, -7.4f, -18.4f, -6f, 1.2f, "crate_wood", 1.2f).Solid(-33.98f, -11.98f, -33f, -9f, 1.1f, "snow_fresh", 1.6f)

            // Logs for the shed, stacked where they keep whoever is at its door from being seen along the front of the stables.
            .Solid(-27.4f, -11.2f, -26.2f, -8f, 1.5f, "slat_timber", 1f).Show(-27.5f, -11.3f, -26.1f, -7.9f, 1.5f, 1.6f, "snow_fresh", 1.5f)

            // More of them down both sides of the way from the lobby, so that it is a lane too, with a gap in it.
            .Solid(-30.6f, -0.6f, -29.9f, 4.4f, 1.45f, "slat_timber", 1f).Show(-30.7f, -0.7f, -29.8f, 4.5f, 1.45f, 1.54f, "snow_fresh", 1.5f)
            .Solid(-25.6f, 3.6f, -24.8f, 6.8f, 1.45f, "slat_timber", 1f).Show(-25.7f, 3.5f, -24.7f, 6.9f, 1.45f, 1.54f, "snow_fresh", 1.5f)
            .Solid(-26.6f, -6.4f, -25.9f, -0.6f, 1.45f, "slat_timber", 1f).Show(-26.7f, -6.5f, -25.8f, -0.5f, 1.45f, 1.54f, "snow_fresh", 1.5f)

            // Hurdles stacked along the front of the stables: a lane behind them for whoever goes bent low.
            .Solid(-24.4f, -10f, -18.8f, -9.5f, 1.45f, "slat_timber", 1f).Show(-24.5f, -10.1f, -18.7f, -9.4f, 1.45f, 1.54f, "snow_fresh", 1.5f)
            .Solid(-16.2f, -10f, -10.6f, -9.5f, 1.45f, "slat_timber", 1f).Show(-16.3f, -10.1f, -10.5f, -9.4f, 1.45f, 1.54f, "snow_fresh", 1.5f)
            .Solid(-10.6f, -10f, -10f, -5.6f, 1.45f, "slat_timber", 1f).Show(-10.7f, -10.1f, -9.9f, -5.5f, 1.45f, 1.54f, "snow_fresh", 1.5f)
            .Solid(-33.98f, 7f, -31.6f, 8.98f, 1.2f, "snow_fresh", 1.6f).Solid(-8.6f, -11.98f, -6.02f, -10.4f, 1.3f, "snow_fresh", 1.6f).Solid(-13f, 7.8f, -10.6f, 8.98f, 1f, "snow_fresh", 1.6f);
        foreach ((float x, float up) in ((float, float)[])[(-31f, 4.4f), (-24f, 5f), (-20f, 4.4f), (-12.6f, 5f)])
        {
            court.Hang(LevelBuilder.South, x, 0.9f, up, up + 1.7f, x < -30f || x > -21f && x < -19f ? "window_glow" : "window_dark", 1.7f);
        }

        court.Hang(LevelBuilder.East, -4f, 0.9f, 3.4f, 5.1f, "window_dark", 1.7f).Hang(LevelBuilder.West, -4f, 0.9f, 4f, 5.7f, "window_dark", 1.7f).Hang(LevelBuilder.West, 3f, 0.9f, 4f, 5.7f, "window_glow", 1.7f);

        // Firewood, and what is hidden behind it.
        new Fitter(b, Woodshed).Lamp(OldLamp * 0.7f, 4.4f, (-30.4f, -13.6f)).Solid(-32.4f, -15.7f, -29.6f, -14.7f, 0.6f, "slat_timber", 1f).Solid(-32.98f, -14.6f, -32.2f, -12.5f, 1.7f, "slat_timber", 1f).Solid(-28.9f, -15.9f, -28.02f, -12.9f, 1.9f, "slat_timber", 1f);

        // The stables: three stalls, hay, and a chest of feed with a bundle on it.
        Fitter stables = new Fitter(b, Stables).Lamp(OldLamp * 0.8f, 6f, (-15.8f, -14.4f)).Solid(-19.6f, -17.6f, -18.2f, -16.7f, 0.78f, "oak_beams", 1.2f).Solid(-13.4f, -17.9f, -12.1f, -16.6f, 1.1f, "thatch", 1f).Solid(-13.2f, -13.6f, -12.1f, -12.5f, 0.9f, "thatch", 1f);
        // The first stall's side is the longer: whoever is in there is not seen from the door.
        foreach ((float x, float to) in ((float, float)[])[(-17.6f, -13.6f),(-15.4f, -15.4f)])
        {
            stables.Solid(x, -17.98f, x + 0.1f, to, 1.7f, "timber_wall", 1.5f);
        }
    }

    private static void FurnishWayUp(LevelBuilder b)
    {
        new Fitter(b, TowerFoot).Lamp(OldLamp * 0.8f, 4.6f, (-3.8f, 3.4f)).Solid(-2.9f, 2.02f, -2.02f, 2.9f, 0.9f, "crate_wood", 0.9f);
        new Fitter(b, TowerTop).Lamp(OldLamp, 6f, (-3f, 15.6f)).Solid(-5.68f, 17.4f, -4.4f, 18.98f, 1.1f, "crate_wood", 1.1f).Show(-0.33f, 15.76f, -0.3f, 15.96f, 0.92f, 1.2f, "brass", 0.4f);
        new Fitter(b, KeepTurn).Lamp(OldLamp, 7f, (42.1f, 16.4f)).Hang(LevelBuilder.North, 42.1f, 1.2f, 1f, 2.4f, Pictures[0], 1.4f);
        new Fitter(b, "keep.stair.a.9").Glow(36.6f, 3.4f, 16.4f, OldLamp, 7f);
        new Fitter(b, KeepHead).Lamp(OldLamp, 6f, (51.6f, 18.6f)).Hang(LevelBuilder.South, 51.6f, 1.2f, 0.2f, 1.9f, "hat_on_hook", 0.9f);

        // A lamp low behind whoever stands up here would give them away: there is only the snow's own light, and what the keep's windows let out.
        new Fitter(b, Parapet).Solid(53.32f, 24f, 54.1f, 25.6f, 0.9f, "crate_wood", 0.9f).Solid(53.32f, 38f, 54f, 39.4f, 0.7f, "snow_fresh", 1.4f).Glow(53.8f, 2.6f, 45f, OldLamp * 0.6f, 4f).Hang(LevelBuilder.West, 45f, 0.26f, 2.55f, 2.9f, "lamp_glow");
        new Fitter(b, Nest).Solid(57.4f, 29.2f, 58.4f, 30f, 0.5f, "crate_wood", 1f);
        foreach ((float z, bool lit) in ((float, bool)[])[(21.5f, false), (28f, true), (35.4f, false), (41f, true)])
        {
            b.Scenery($"parapet.window.{z:0}", Parapet, new Vector3(53.3f, NestY + 1f, z), new Vector3(53.35f, NestY + 2.7f, z + 0.9f), lit ? "window_glow" : "window_dark", 1.7f);
        }
    }

    /// <summary>The rooms nobody showed you the first time round: whoever used to live here shot things, read a good deal, and had a long way to walk to bed.</summary>
    private static void FurnishUpper(LevelBuilder b)
    {
        new Fitter(b, Landing).Lamp(OldLamp, 8f, (48f, 45f)).Solid(44f, 49f, 47f, 49.98f, 0.95f, "wood_polished", 1f).Solid(48.6f, 42f, 50f, 43.4f, 1.1f, "crate_wood", 1.1f).Hang(LevelBuilder.North, 48f, 1.8f, 1.2f, 2.6f, Pictures[1], 1.8f).Beacon(46f, 2.9f, 41.4f);

        Fitter trophies = new Fitter(b, Trophies).Lamp(OldLamp, 9f, (38f, 44f), (29f, 44f)).Show(24.6f, 43f, 42.1f, 45f, 0f, 0.012f, "carpet_red", 1.6f).Solid(33.4f, 40.6f, 36f, 41.8f, 1f, "wood_polished", 1.1f).Solid(31.6f, 46.4f, 34.6f, 47.6f, 1f, "wood_polished", 1.1f)
            .Solid(26.8f, 41.4f, 28.2f, 42.6f, 1.2f, "crate_wood", 1.2f).Show(31.6f, 38f, 34.6f, 38.5f, 0f, 2.6f, "wall_stone", 1.6f).Show(32.2f, 38.5f, 34f, 38.54f, 0.1f, 1.2f, "flame_glow", 1.2f).Glow(33.1f, 1f, 39.4f, FireLight, 9f)
            .Hang(LevelBuilder.South, 33.1f, 1.7f, 1.7f, 3.4f, "symbol_meridian").Beacon(25.4f, 3.8f, 48.6f);
        for (int i = 0; i < 4; i++)
        {
            float x = 26f + i * 3.7f;
            trophies.Hang(LevelBuilder.South, x < 32f ? x : x + 2.4f, 1.3f, 1.5f, 2.8f, Pictures[i % 3], 1.3f).Hang(LevelBuilder.North, x < 30f ? x : x + 3f, 1.2f, 1.5f, 2.7f, Pictures[(i + 1) % 3], 1.3f);
        }

        // Shelves out into the room, and a gap between each and the next.
        Fitter library = new Fitter(b, Library).Lamp(OldLamp, 9f, (19.6f, 47f), (12f, 47f)).Solid(16.6f, 40.02f, 17.2f, 44.4f, 2.4f, "bookshelf", 1.6f).Solid(16.6f, 49.4f, 17.2f, 53.98f, 2.4f, "bookshelf", 1.6f).Solid(11.4f, 40.02f, 12f, 41.8f, 2.4f, "bookshelf", 1.6f)
            .Solid(11.4f, 47.6f, 12f, 51.4f, 2.4f, "bookshelf", 1.6f).Solid(19.4f, 53.4f, 23f, 53.98f, 2.4f, "bookshelf", 1.6f).Table(13.4f, 45f, 15.2f, 47.4f, "map_routes").Solid(20.6f, 47.6f, 21.6f, 48.6f, 1.1f, "globe", 1.1f).Beacon(9.4f, 3.8f, 41.4f);
        library.Show(12.9f, 43f, 23.6f, 45f, 0f, 0.012f, "carpet_red", 1.6f);

        Fitter gallery = new Fitter(b, WestGallery).Lamp(OldLamp, 8f, (4.8f, 48f), (4.8f, 56f), (4.8f, 64f)).Show(3.8f, 45f, 6f, 67f, 0f, 0.012f, "carpet_red", 1.6f).Solid(2.02f, 52f, 2.9f, 53.8f, 0.95f, "wood_polished", 1f).Solid(6.8f, 58.4f, 7.68f, 60.4f, 0.95f, "wood_polished", 1f).Beacon(4.8f, 3f, 60f);
        for (int i = 0; i < 4; i++)
        {
            gallery.Hang(LevelBuilder.East, 54.6f + i * 3.4f, 1.3f, 1.4f, 2.6f, Pictures[i % 3], 1.3f).Hang(LevelBuilder.West, 47f + i * 3.6f, 1.2f, 1.4f, 2.6f, Pictures[(i + 2) % 3], 1.3f);
        }

        new Fitter(b, LastPassage).Lamp(OldLamp, 7f, (-2f, 63.5f), (-10f, 63.5f)).Solid(-4.6f, 64.2f, -3f, 64.98f, 0.95f, "wood_polished", 1f).Hang(LevelBuilder.North, -8f, 1.4f, 1.1f, 2.2f, Pictures[1], 1.4f);

        // Yours: a bed that has hardly been slept in, a coat, a radio, and nothing that says whose it is. No lamp near the window.
        new Fitter(b, Quarters).Glow(-16f, 2.2f, 58f, OldLamp * 0.8f, 6f).Hang(LevelBuilder.East, 58f, 0.24f, 2.1f, 2.4f, "lamp_glow").Solid(-20f, 56.1f, -17.8f, 57.1f, 0.5f, "blanket", 1f).Show(-20f, 56.14f, -19.5f, 57.06f, 0.5f, 0.6f, "cloth_white", 0.6f)
            .Table(-22f, 68.4f, -19.8f, 69.6f, "papers_loose").Show(-21.6f, 69f, -21f, 69.4f, 0.79f, 1.1f, "wireless", 0.6f).Solid(-15.4f, 67.8f, -14.02f, 69.6f, 2f, "wood_polished", 1f).Hang(LevelBuilder.East, 60.4f, 1f, 0.6f, 1.9f, "hat_on_hook", 0.9f)
            .Glow(-25f, 1.4f, 63f, new Vector3(0.24f, 0.3f, 0.45f), 3.4f)

            // A shaded lamp on the desk, a rug, a stove with a little left in it, and a rack for what is carried on the walls at night.
            .Show(-20.4f, 68.7f, -20.2f, 68.9f, 0.79f, 1.02f, "brass", 0.3f).Show(-20.5f, 68.6f, -20.1f, 69f, 1.02f, 1.2f, "lamp_glow", 0.4f).Glow(-20.6f, 1.6f, 68.2f, OldLamp * 0.8f, 5f)
            .Show(-24f, 61f, -17.6f, 65.6f, 0f, 0.012f, "carpet_red", 1.6f).Solid(-24.6f, 56.02f, -23.6f, 57f, 1.1f, "metal_panel", 1f).Show(-24.4f, 57f, -23.8f, 57.03f, 0.25f, 0.6f, "flame_glow", 0.5f).Glow(-24.1f, 0.6f, 57.8f, FireLight * 0.7f, 4f)
            .Solid(-19.2f, 67.4f, -18.7f, 67.9f, 0.45f, "wood_polished", 0.6f).Hang(LevelBuilder.South, -21f, 1.2f, 1.3f, 2.3f, Pictures[2], 1.2f).Solid(-17.2f, 69.1f, -15.8f, 69.68f, 1.9f, "bookshelf", 1.6f);
    }
}
