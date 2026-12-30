using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is seen from the snow and never stood on: the bunker's great bulk behind its doors, the runway below the east outpost with the
// planes on it that nobody is getting ready to leave, and the mountains round the plain.
public static partial class Surface
{
    /// <summary>The runway's west and east edges, beyond the stand the planes are on.</summary>
    private const float RunwayWest = 226f, RunwayEast = 250f;

    /// <summary>The planes: the middle of each.</summary>
    private static readonly Vector2[] Parked = [new(186f, 30f), new(192f, 82f), new(196f, -24f), new(200f, 134f)];

    private static void FurnishOutside(Field field)
    {
        BuildBunkerFront(field);
        BuildRunway(field);
        BuildRoofs(field);
        BuildSiloHeads(field);
        BreakTheCliffs(field);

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

    /// <summary>
    /// Takes the ruler out of the ice cliffs: blocks of all heights standing up behind their long faces, with snow on them, and others that
    /// have come down and lean against the foot. Those are only looked at, and none reaches further out than somebody's shoulder would.
    /// </summary>
    private static void BreakTheCliffs(Field field)
    {
        (float From, float To, float Face, float Back)[] faces = [(LaneWide, LakeWest, 0f, -1f), (LakeEast, LandX - LaneWide, 0f, -1f), (LaneWide, LakeWest, 98f, 1f), (LakeEast, LandX - LaneWide, 98f, 1f)];
        int block = 0;
        foreach ((float from, float to, float face, float back) in faces)
        {
            for (float x = from + 3f; x < to - 2f; x += 5.2f)
            {
                block++;
                float half = 2.4f + block * 7 % 5 * 0.35f, deep = 2f + block * 3 % 4 * 0.5f, top = WallTop + 1.7f + block * 11 % 7 * 0.42f, z = face + back * (deep + 1.1f), yaw = (block * 13 % 9 - 4) * 4f;
                field.Builder.Scenery($"cliff.top.{block}", field.Far, new Vector3(x - half, WallTop - 1f, z - deep), new Vector3(x + half, top, z + deep), "ice_cliff", 4f, yaw);
                field.Builder.Scenery($"cliff.snow.{block}", field.Far, new Vector3(x - half - 0.1f, top, z - deep - 0.1f), new Vector3(x + half + 0.1f, top + 0.3f, z + deep + 0.1f), "snow_fresh", 4f, yaw);

                float at = x + 1.6f, high = 0.8f + block * 5 % 6 * 0.35f, wide = 0.7f + block * 3 % 4 * 0.25f, foot = field.Y(at, face - back * 0.3f);
                field.Builder.Scenery($"cliff.fallen.{block}", field.At(at, face - back * 0.3f, "fallen ice"), new Vector3(at - wide, foot - 0.5f, face - 0.38f), new Vector3(at + wide, foot + high, face + 0.38f), "ice_cliff", 3f, (block * 17 % 7 - 3) * 6f);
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

        // Each wall goes up as far as the ground before it does, and the snow lies on top of that and not across the middle of it.
        const float west = WallTop + WestSwell, east = WallTop + EastSwell;
        (float X0, float Z0, float X1, float Z1, float Top)[] sheds =
            [(0f, LakeNorth, OutpostDeep, LakeSouth, west), (LandX - OutpostDeep, LakeNorth, LandX, LakeSouth, east), (LakeWest, 98f, LakeEast, LandZ, WallTop)];
        foreach ((float x0, float z0, float x1, float z1, float top) in sheds)
        {
            Show(x0 - 0.3f, x1 + 0.3f, top - 0.12f, top + 0.3f, z0 - 0.3f, z1 + 0.3f, "snow_fresh", 4f);
            Show(x0 + 6f, x1 - 6f, top + 0.3f, top + 0.8f, z0 + 5f, z1 - 5f, "snow_fresh", 4f);
        }

        // Its number, by each door.
        Show(OutpostDeep, OutpostDeep + 0.06f, 1.75f, 3.15f, 51.8f, 53.2f, "sign_outpost_1", 1.4f);
        Show(LandX - OutpostDeep - 0.06f, LandX - OutpostDeep, 1.75f, 3.15f, 51.8f, 53.2f, "sign_outpost_2", 1.4f);
        Show(71.8f, 73.2f, 1.75f, 3.15f, 97.94f, 98f, "sign_outpost_3", 1.4f);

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
        Show(11.4f, 12.6f, west, 19f, 54.4f, 55.6f, "mast_lattice", 1.2f);
        Show(11.7f, 12.3f, 19f, 19.6f, 54.7f, 55.3f, "lamp_red_glow", 0.6f);

        // The dish: a deep ring of eight sides on edge, with its back to the bunker and its horn standing out of the middle.
        const float dishX = 19f, dishZ = 47f, dishY = west + 3.4f;
        Show(dishX - 0.25f, dishX + 0.25f, west, dishY, dishZ - 0.25f, dishZ + 0.25f, "gun_steel");
        for (int ring = 0; ring < 3; ring++)
        {
            float half = 2.2f - ring * 0.6f, cut = half * 0.42f, at = dishX + 0.6f - ring * 0.18f;
            Show(at, at + 0.18f, dishY - half, dishY + half, dishZ - cut, dishZ + cut, "dome_white", 2f);
            Show(at, at + 0.18f, dishY - cut, dishY + cut, dishZ - half, dishZ + half, "dome_white", 2f);
            Show(at, at + 0.18f, dishY - half * 0.74f, dishY + half * 0.74f, dishZ - half * 0.74f, dishZ + half * 0.74f, "dome_white", 2f);
        }

        Show(dishX + 0.6f, dishX + 1.9f, dishY - 0.08f, dishY + 0.08f, dishZ - 0.08f, dishZ + 0.08f, "gun_steel");
        Show(dishX + 1.8f, dishX + 2.1f, dishY - 0.2f, dishY + 0.2f, dishZ - 0.2f, dishZ + 0.2f, "metal_panel");

        // East: a glazed cabin over the control room.
        Show(133f, 141f, east, east + 1.4f, 50f, 60f, "hull_plate");
        Show(132.8f, 141.2f, east + 1.4f, east + 3f, 49.8f, 60.2f, "glass_wall", 3f);
        Show(132.4f, 141.6f, east + 3f, east + 3.4f, 49.4f, 60.6f, "snow_fresh", 3f);
        Show(136.8f, 137.2f, east + 3.4f, east + 7f, 54.8f, 55.2f, "gun_steel");
        Show(136.7f, 137.3f, east + 7f, east + 7.5f, 54.7f, 55.3f, "lamp_red_glow", 0.6f);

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
            Show(x - 23f, x - 20.4f, 0f, 1.5f, z + 16f, z + 19.4f, "plant_yellow", 1.4f);
            Show(x + 2f, x + 4.4f, 0f, 2.4f, z + 22f, z + 28f, i % 2 == 0 ? "container_red" : "container_green", 2.4f);
            Show(x - 2f, x + 0.4f, 0f, 2.4f, z + 24f, z + 30f, "container_blue", 2.4f);

            // A floodlight on a mast by each, which is what they are seen by.
            Show(x - 12.2f, x - 12f, 0f, 11f, z + 27f, z + 27.2f, "gun_steel");
            Show(x - 12.4f, x - 11.8f, 11f, 11.6f, z + 26.2f, z + 28f, "lamp_white_glow", 1f);
            field.Builder.BareLamp($"runway.flood.{i + 1}", field.Far, new Vector3(x - 12f, PlainY + 13f, z + 12f), new Vector3(4f, 3.6f, 2.9f), 50f);
        }
    }

    /// <summary>Which way they all stand, in degrees: noses in towards the window, a little to the south, so that each is seen from its front corner.</summary>
    private const float ParkedYaw = 128f;

    /// <summary>One of the Meridian's transports. The box is only where its body is; what it looks like is a model (<see cref="PropModels.Transport"/>).</summary>
    private static void Park(Field field, int number, float x, float z) => field.Builder.Add(new PropDef(
        $"parked.{number}", field.Far, new Vector3(x - 2.6f, PlainY + 0.05f, z - 22f), new Vector3(x + 2.6f, PlainY + 7f, z + 22f), "plane_skin", 3f, Scenery: true, YawDegrees: ParkedYaw) { Model = PropModels.Transport });
}
