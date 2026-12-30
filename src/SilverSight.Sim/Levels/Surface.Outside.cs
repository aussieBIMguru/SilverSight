using System.Numerics;

namespace SilverSight.Sim.Levels;

// What is seen from the snow and never stood on: the bunker's great bulk behind its doors, the runway below the east outpost with the
// planes on it that nobody is getting ready to leave, and the mountains round the plain.
public static partial class Surface
{
    /// <summary>The runway's west and east edges, beyond the stand the planes are on.</summary>
    private const float RunwayWest = 226f, RunwayEast = 250f;

    /// <summary>The planes, side on to the window and their marks to it: the middle of each, and how far north its tail is.</summary>
    private static readonly Vector2[] Parked = [new(186f, 22f), new(192f, 72f), new(207f, -30f), new(212f, 118f)];

    private static void FurnishOutside(Field field)
    {
        BuildBunkerFront(field);
        BuildRunway(field);
        BuildRoofs(field);

        // Peaks, each a heap of turned blocks, further off than anybody can walk.
        (float X, float Z, float Wide, float High)[] peaks =
        [
            (-150f, -150f, 90f, 62f), (-40f, -230f, 110f, 84f), (90f, -260f, 130f, 96f), (230f, -210f, 100f, 70f), (330f, -60f, 100f, 66f), (340f, 110f, 90f, 54f),
            (240f, 260f, 110f, 70f), (70f, 290f, 120f, 78f), (-110f, 240f, 100f, 60f), (-210f, 40f, 90f, 52f),
        ];
        for (int i = 0; i < peaks.Length; i++)
        {
            // Many thin courses, narrowing quickly low down and slowly at the top, so that it comes to a point.
            const int steps = 14;
            for (int step = 0; step < steps; step++)
            {
                float share = 1f - step / (float)steps, half = peaks[i].Wide * share * (0.35f + 0.65f * share) * 0.5f, from = PlainY - 1f + peaks[i].High * step / steps, to = PlainY + peaks[i].High * (step + 1) / steps;
                float x = peaks[i].X + (step * 7 % 5 - 2) * 1.1f, z = peaks[i].Z + (step * 11 % 5 - 2) * 1.1f;
                field.Builder.Scenery($"peak.{i + 1}.{step + 1}", field.Far, new Vector3(x - half, from, z - half), new Vector3(x + half, to, z + half), step >= steps - 5 ? "snow" : "rock_snow", 24f, 20f + i * 37f + step * 31f);
            }
        }
    }

    /// <summary>The bunker: a brow over its doors and three great steps of concrete behind, with its lamps lit.</summary>
    private static void BuildBunkerFront(Field field)
    {
        int count = 0;
        void Show(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 6f) =>
            field.Builder.Scenery($"bunker.far.{++count}", field.Far, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        const string stone = "concrete_wall";
        const float face = BunkerFace;

        // The tunnel behind the doors goes up to 6.4 m: nothing may stand in it.
        Show(56f, 94f, 4.5f, 8.2f, face - 0.28f, face - 0.02f, stone);
        Show(1f, 66f, 4.4f, 9.6f, face - 34f, face - 1.5f, stone);
        Show(84f, 149f, 4.4f, 9.6f, face - 34f, face - 1.5f, stone);
        Show(66f, 84f, 6.7f, 9.6f, face - 34f, face - 0.3f, stone);
        Show(18f, 132f, 9.6f, 17f, face - 48f, face - 14f, stone);
        Show(42f, 108f, 17f, 25f, face - 56f, face - 26f, stone);

        // Snow along the top of each step, and buttresses down the face of it.
        Show(0f, 150f, 9.6f, 10f, face - 34f, face - 1.2f, "snow_fresh");
        Show(17f, 133f, 17f, 17.4f, face - 48f, face - 13.7f, "snow_fresh");
        Show(41f, 109f, 25f, 25.4f, face - 56f, face - 25.7f, "snow_fresh");
        for (int i = 0; i < 10; i++)
        {
            float x = i < 5 ? 6f + i * 12f : 96f + (i - 5) * 12f;
            Show(x, x + 2f, 4.4f, 9f, face - 1.5f, face - 0.4f, stone, 3f);
            Show(x + 5.4f, x + 7.8f, 7f, 7.5f, face - 1.5f, face - 1.42f, "lamp_white_glow", 1f);
        }

        for (int i = 0; i < 12; i++)
        {
            Show(24f + i * 9f, 26.4f + i * 9f, 13f, 13.7f, face - 14f, face - 13.92f, i % 3 == 1 ? "window_glow" : "lamp_white_glow", 1.2f);
        }

        // Its mark over the doors, and a red lamp at each corner of the top.
        Show(72.6f, 77.4f, 4.9f, 9.5f, face - 0.02f, face + 0.02f, "symbol_meridian", 4.8f);
        foreach (float x in (float[])[42f, 75f, 107.4f])
        {
            Show(x - 0.12f, x + 0.12f, 25f, 31f, face - 30f, face - 29.76f, "gun_steel");
            Show(x - 0.3f, x + 0.3f, 31f, 31.5f, face - 30.2f, face - 29.6f, "lamp_red_glow", 0.6f);
        }
    }

    /// <summary>
    /// What makes three long sheds into command posts, and tells them apart from across the lake: snow on the roof, a lit band of windows, and
    /// on the west a mast, on the east a control tower's glass, on the south two white domes.
    /// </summary>
    private static void BuildRoofs(Field field)
    {
        int count = 0;
        void Show(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f, float yaw = 0f) =>
            field.Builder.Scenery($"roof.{++count}", field.Far, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres, yaw);

        (float X0, float Z0, float X1, float Z1)[] sheds = [(0f, LakeNorth, OutpostDeep, LakeSouth), (LandX - OutpostDeep, LakeNorth, LandX, LakeSouth), (LakeWest, 98f, LakeEast, LandZ)];
        foreach ((float x0, float z0, float x1, float z1) in sheds)
        {
            Show(x0 - 0.3f, x1 + 0.3f, WallTop - 0.1f, WallTop + 0.28f, z0 - 0.3f, z1 + 0.3f, "snow_fresh", 4f);
            Show(x0 + 6f, x1 - 6f, WallTop + 0.28f, WallTop + 0.8f, z0 + 5f, z1 - 5f, "snow_fresh", 4f);
        }

        // Windows along each face, either side of its door, and a hood over the door.
        foreach (float z in (float[])[43f, 48f, 60.4f, 65.4f])
        {
            Show(OutpostDeep, OutpostDeep + 0.05f, 1.5f, 2.5f, z - 1f, z + 1f, "window_lit", 1f);
            Show(LandX - OutpostDeep - 0.05f, LandX - OutpostDeep, 1.5f, 2.5f, z - 1f, z + 1f, "window_lit", 1f);
        }

        foreach (float x in (float[])[59f, 65f, 85f, 91f])
        {
            Show(x - 1f, x + 1f, 1.5f, 2.5f, 97.95f, 98f, "window_lit", 1f);
        }

        Show(OutpostDeep, OutpostDeep + 1.1f, 3.2f, 3.4f, 53.4f, 56.6f, "metal_panel");
        Show(LandX - OutpostDeep - 1.1f, LandX - OutpostDeep, 3.2f, 3.4f, 53.4f, 56.6f, "metal_panel");
        Show(73.4f, 76.6f, 3.2f, 3.4f, 96.9f, 98f, "metal_panel");

        // West: the mast, with a dish at its foot.
        Show(11.4f, 12.6f, WallTop, 19f, 54.4f, 55.6f, "mast_lattice", 1.2f);
        Show(11.7f, 12.3f, 19f, 19.6f, 54.7f, 55.3f, "lamp_red_glow", 0.6f);
        Show(16f, 19.6f, WallTop + 0.8f, WallTop + 4.2f, 47.6f, 48f, "dome_white", 2f, 24f);

        // East: a glazed cabin over the control room.
        Show(133f, 141f, WallTop, WallTop + 1.4f, 50f, 60f, "hull_plate");
        Show(132.8f, 141.2f, WallTop + 1.4f, WallTop + 3f, 49.8f, 60.2f, "glass_wall", 3f);
        Show(132.4f, 141.6f, WallTop + 3f, WallTop + 3.4f, 49.4f, 60.6f, "snow_fresh", 3f);
        Show(136.8f, 137.2f, WallTop + 3.4f, WallTop + 7f, 54.8f, 55.2f, "gun_steel");
        Show(136.7f, 137.3f, WallTop + 7f, WallTop + 7.5f, 54.7f, 55.3f, "lamp_red_glow", 0.6f);

        // South: two domes, each three boxes turned over one another.
        foreach (float x in (float[])[65.4f, 84.6f])
        {
            for (int turn = 0; turn < 3; turn++)
            {
                Show(x - 2.6f, x + 2.6f, WallTop, WallTop + 2.6f, 105.4f, 110.6f, "dome_white", 2.6f, turn * 30f);
                Show(x - 1.9f, x + 1.9f, WallTop + 2.6f, WallTop + 4f, 106.1f, 109.9f, "dome_white", 2.6f, turn * 30f);
                Show(x - 1f, x + 1f, WallTop + 4f, WallTop + 4.6f, 107f, 109f, "dome_white", 2.6f, turn * 30f);
            }
        }
    }

    private static void BuildRunway(Field field)
    {
        int count = 0;
        void Show(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 6f) =>
            field.Builder.Scenery($"runway.far.{++count}", field.Far, new Vector3(x0, PlainY + y0, z0), new Vector3(x1, PlainY + y1, z1), texture, metres);

        const float north = -150f, south = 250f, middle = (RunwayWest + RunwayEast) / 2f;
        Show(RunwayWest, RunwayEast, 0f, 0.06f, north, south, "tarmac", 8f);
        Show(160f, RunwayWest, 0f, 0.05f, -60f, 160f, "tarmac", 8f);
        for (float z = north + 10f; z < south - 10f; z += 26f)
        {
            Show(middle - 0.5f, middle + 0.5f, 0.06f, 0.09f, z, z + 13f, "snow_fresh");
            Show(RunwayWest - 0.4f, RunwayWest, 0f, 0.5f, z, z + 0.4f, "lamp_white_glow", 0.5f);
            Show(RunwayEast, RunwayEast + 0.4f, 0f, 0.5f, z, z + 0.4f, "lamp_white_glow", 0.5f);
        }

        for (int i = 0; i < Parked.Length; i++)
        {
            (float x, float z) = (Parked[i].X, Parked[i].Y);
            Park(field, i + 1, x, z);

            // Wheels chocked, a tug left where it stopped, what came off them in a row, and covers on the engines: they aren't going anywhere.
            Show(x - 7f, x - 4.6f, 0f, 1.7f, z + 28f, z + 31.4f, "plant_yellow", 1.4f);
            Show(x - 15f, x - 12.6f, 0f, 2.4f, z - 3f, z + 3f, i % 2 == 0 ? "container_red" : "container_green", 2.4f);
            Show(x - 15f, x - 12.6f, 0f, 2.4f, z + 4f, z + 10f, "container_blue", 2.4f);

            // A floodlight on a mast by each, which is what they are seen by.
            Show(x - 16.2f, x - 16f, 0f, 11f, z + 14f, z + 14.2f, "gun_steel");
            Show(x - 16.4f, x - 15.8f, 11f, 11.6f, z + 13.2f, z + 15f, "lamp_white_glow", 1f);
            field.Builder.BareLamp($"runway.flood.{i + 1}", field.Far, new Vector3(x - 14f, PlainY + 10f, z + 14f), new Vector3(2.4f, 2.1f, 1.6f), 40f);
        }
    }

    /// <summary>One of the Meridian's planes, as AIRPORT had it, standing nose to the south with its ramp shut and covers over its engines.</summary>
    private static void Park(Field field, int number, float across, float from)
    {
        int count = 0;
        const float hold = 1.7f, tall = 2.9f, longWays = 36.6f, outer = 2.1f;

        // From the tail's end of the hold: metres either side of the middle, up from its floor, and on towards the nose.
        void Part(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 5f) => field.Builder.Scenery(
            $"parked.{number}.{++count}", field.Far, new Vector3(across + x0, PlainY + hold + y0, from + z0), new Vector3(across + x1, PlainY + hold + y1, from + z1), texture, metres);
        void Both(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 5f)
        {
            Part(x0, x1, y0, y1, z0, z1, texture, metres);
            Part(-x1, -x0, y0, y1, z0, z1, texture, metres);
        }

        const string skin = "plane_skin";
        Part(-outer, outer, -0.7f, tall + 0.75f, 0f, 30f, skin);
        Part(-outer - 0.3f, outer + 0.3f, 0.2f, 2.5f, 0f, 30f, skin);
        Part(-outer, outer, -0.5f, 3.2f, 30f, 33.4f, skin);
        Part(-1.5f, 1.5f, -0.3f, 2.4f, 33.4f, 35.4f, skin);
        Part(-0.9f, 0.9f, 0f, 1.6f, 35.4f, longWays, "metal_panel");
        Part(-1.7f, 1.7f, 2f, 3f, 33.35f, 33.55f, "glass_dark", 1.2f);
        Part(-1.5f, 1.5f, tall + 0.3f, tall + 2f, -7f, 5f, skin);
        Part(-1.1f, 1.1f, tall + 1.3f, tall + 2.5f, -12f, -7f, skin);
        Part(-0.28f, 0.28f, tall + 2f, tall + 9.4f, -12f, -6.4f, skin);
        Part(-0.32f, 0.32f, tall + 5f, tall + 7.6f, -11f, -8.4f, "symbol_meridian", 2.6f);
        Both(0f, 7.4f, tall + 2.3f, tall + 2.6f, -12.4f, -9.2f, skin);
        Part(-20f, 20f, tall + 0.7f, tall + 1.15f, 13f, 18.4f, skin);
        Part(-20f, 20f, tall + 1.15f, tall + 1.27f, 13.2f, 18.2f, "snow_fresh");
        foreach (float along in (float[])[6.6f, 13f])
        {
            Both(along - 0.75f, along + 0.75f, tall - 0.6f, tall + 0.85f, 14f, 20.1f, "cloth_orange", 2f);
        }

        Both(outer + 0.1f, outer + 1.1f, -0.9f, 0.5f, 12f, 19f, skin);
        Both(outer + 0.2f, outer + 0.8f, -hold, -0.5f, 12.8f, 17.6f, "tyre", 1.2f);
        Both(0.1f, 0.5f, -hold, -0.4f, 31f, 32f, "tyre", 1f);
    }
}
