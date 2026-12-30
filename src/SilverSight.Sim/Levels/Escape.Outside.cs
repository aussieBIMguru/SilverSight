using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The castle as it is seen from its own walls, and the road away from it: nothing here is ever stood on.
public static partial class Escape
{
    /// <summary>The bottom of the yard inside the walls, and how high the keep stands over it.</summary>
    internal const float YardY = -9f, KeepTop = 21f;

    internal static void FurnishOutside(LevelBuilder b)
    {
        FurnishYard(b);
        FurnishKeepFace(b);

        // The parapet nobody has a light on. That is where it is done from.
        FurnishParapet(b);
        FurnishRoad(b);
    }

    /// <summary>What the walls stand on, the yard they go round, and the turrets at its corners.</summary>
    internal static void FurnishYard(LevelBuilder b)
    {
        int count = 0;
        void Block(string room, float x0, float z0, float x1, float z1, float y0, float y1, string texture, float metres = 3f) =>
            b.Scenery($"castle.{++count}", room, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        // What each wall walk stands on, and the yard they go round.
        Block(WallNorth, 53.3f, 5.3f, 93.4f, 9.1f, CloudY, WallY - 0.02f, "wall_ashlar", 4f);
        Block(WallEast, 95.7f, 11.6f, 99.5f, 52f, CloudY, WallY - 0.02f, "wall_ashlar", 4f);
        Block(WallSouth, 53.3f, 54.1f, 93.4f, 57.9f, CloudY, WallY - 0.02f, "wall_ashlar", 4f);
        Block(WallEast, 53.3f, 9.1f, 95.7f, 54.1f, YardY - 0.5f, YardY, "snow_fresh", 4f);

        // The turrets: a shell round each, open where the walks go in, and a cap on top.
        foreach ((string walk, float z0, float z1, bool north) in ((string, float, float, bool)[])[(WallNorth, 3.4f, 11.5f, true), (WallSouth, 52.1f, 60.1f, false)])
        {
            const float x0 = 93.6f, x1 = 101.6f, thick = 0.24f;
            float foot = CloudY, top = WallY + 4.05f, outer = north ? z0 : z1, inner = north ? z1 : z0;
            Block(walk, x1 + 0.02f, z0 - thick, x1 + thick, z1 + thick, foot, top, "wall_ashlar");
            Block(walk, x0 - thick, outer - (north ? thick : 0f), x1 + thick, outer + (north ? -0.02f : thick), foot, top, "wall_ashlar");
            Block(walk, x0 - thick, inner - (north ? 0f : thick) + (north ? 0.02f : 0f), 95.7f, inner + (north ? thick : -0.02f), foot, top, "wall_ashlar");
            Block(walk, 99.5f, inner - (north ? 0f : thick) + (north ? 0.02f : 0f), x1 + thick, inner + (north ? thick : -0.02f), foot, top, "wall_ashlar");
            // A hair inside the sides of the walk, or the dark behind shows down either edge of it.
            (float from, float to) = north ? (5.42f, 8.98f) : (54.22f, 57.78f);
            Block(walk, x0 - thick, z0 - thick, x0 - 0.02f, from, foot, top, "wall_ashlar");
            Block(walk, x0 - thick, to, x0 - 0.02f, z1 + thick, foot, top, "wall_ashlar");
            Block(walk, x0 - 0.5f, z0 - 0.5f, x1 + 0.5f, z1 + 0.5f, top, top + 2.6f, "wall_ashlar");
            Block(walk, x0 - 0.7f, z0 - 0.7f, x1 + 0.7f, z1 + 0.7f, top + 2.6f, top + 2.8f, "snow_fresh");
            Block(walk, x0 + 0.8f, z0 + 0.8f, x1 - 0.8f, z1 - 0.8f, top + 2.8f, top + 5f, "roof_slate");
            Block(walk, x0 + 2.4f, z0 + 2.4f, x1 - 2.4f, z1 - 2.4f, top + 5f, top + 7f, "roof_slate");
        }
    }

    /// <summary>The keep, whose face is the west side of the yard: some of its windows lit, and nobody looking out of them. RESCUE stands on it, and sees none of it.</summary>
    internal static void FurnishKeepFace(LevelBuilder b)
    {
        int count = 0;
        void Block(string room, float x0, float z0, float x1, float z1, float y0, float y1, string texture, float metres = 3f) =>
            b.Scenery($"keep.face.{++count}", room, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        Block(WallNorth, 53.02f, 9.1f, 53.26f, 54.1f, YardY, KeepTop, "wall_ashlar", 4f);
        Block(WallNorth, 53.02f, 2f, 53.26f, 9.1f, WallY + 5.02f, KeepTop, "wall_ashlar", 4f);
        Block(WallSouth, 53.02f, 54.1f, 53.26f, 62f, WallY + 5.02f, KeepTop, "wall_ashlar", 4f);
        Block(WallNorth, 47f, 1.6f, 53.5f, 62.4f, KeepTop, KeepTop + 0.4f, "snow_fresh", 3f);
        for (int row = 0; row < 4; row++)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = 13f + i * 6f, y = -3f + row * 5.4f;
                bool lit = (i * 5 + row * 3) % 7 < 3;
                Block(WallNorth, 53.26f, z, 53.32f, z + 0.9f, y, y + 1.7f, lit ? "window_glow" : "window_dark", 1.7f);
                Block(WallNorth, 53.26f, z - 0.15f, 53.5f, z + 1.05f, y - 0.16f, y, "snow_fresh", 1f);
            }
        }
    }

    /// <summary>Where the parapet runs along the keep's face, and where the middle of it comes further out, along Z.</summary>
    public const float ParapetNorth = 16f, ParapetSouth = 48f, NestNorth = 29f, NestSouth = 35f;

    /// <summary>How thick the stone round the parapet is, and how high it stands: lower at the middle, so that the whole of the walls is seen over it.</summary>
    internal const float ParapetThick = 0.35f, ParapetHigh = 1.05f, NestHigh = 0.86f;

    /// <summary>The parapet as it is seen from below: its floor, what holds it up, and the stone round it. What stands on it is RESCUE's.</summary>
    internal static void FurnishParapet(LevelBuilder b)
    {
        int count = 0;
        void Stone(float x0, float z0, float x1, float z1, float from, float to, string texture = "wall_ashlar") =>
            b.Scenery($"parapet.{++count}", WallNorth, new Vector3(x0, NestY + from, z0), new Vector3(x1, NestY + to, z1), texture, 2f);

        Stone(53.26f, ParapetNorth, ParapetX, ParapetSouth, -0.6f, -0.02f);
        Stone(ParapetX, NestNorth, NestX, NestSouth, -0.6f, -0.02f);
        foreach ((float z0, float z1) in ((float, float)[])[(ParapetNorth, NestNorth), (NestSouth, ParapetSouth)])
        {
            Stone(ParapetX, z0, ParapetX + ParapetThick, z1, -0.6f, ParapetHigh);
            Stone(ParapetX - 0.04f, z0, ParapetX + ParapetThick + 0.04f, z1, ParapetHigh, ParapetHigh + 0.08f, "snow_fresh");
            for (float z = z0 + 0.6f; z + ToothWide < z1 - 0.3f; z += ToothGap)
            {
                Stone(ParapetX, z, ParapetX + ParapetThick, z + ToothWide, ParapetHigh + 0.08f, 1.9f);
            }
        }

        Stone(53.26f, ParapetNorth - ParapetThick, ParapetX + ParapetThick, ParapetNorth, -0.6f, 1.9f);
        Stone(53.26f, ParapetSouth, ParapetX + ParapetThick, ParapetSouth + ParapetThick, -0.6f, 1.9f);

        // The middle, on its corbels, with nothing on its rail to shoot past.
        Stone(NestX, NestNorth - ParapetThick, NestX + ParapetThick, NestSouth + ParapetThick, -0.6f, NestHigh);
        Stone(ParapetX, NestNorth - ParapetThick, NestX, NestNorth, -0.6f, NestHigh);
        Stone(ParapetX, NestSouth, NestX, NestSouth + ParapetThick, -0.6f, NestHigh);
        for (float z = ParapetNorth + 1f; z < ParapetSouth; z += 3.75f)
        {
            float x = z > NestNorth && z < NestSouth ? NestX : ParapetX;
            Stone(53.26f, z - 0.3f, x - 0.5f, z + 0.3f, -1.4f, -0.6f);
            Stone(53.26f, z - 0.3f, 53.26f + (x - 53.26f) * 0.5f, z + 0.3f, -2.3f, -1.4f);
        }
    }

    /// <summary>The way out: a lamp over the shed's door, posts with reflectors down both sides, and trees standing in the snow.</summary>
    internal static void FurnishRoad(LevelBuilder b)
    {
        new Fitter(b, Forecourt).Glow(-18f, 4f, 86f, ColdLamp, 13f).Show(-16.7f, 85.6f, -16.3f, 86.4f, 3.8f, 4.1f, "lamp_white_glow", 0.8f).Solid(-24f, 76f, -21.6f, 78f, 1.2f, "snow_fresh", 2f).Solid(-34f, 95f, -30.6f, 98f, 1.4f, "snow_fresh", 2f);
        int count = 0;
        for (float x = -40f; x > -236f; x -= 14f)
        {
            string room = x > -60f ? Forecourt : Road;
            foreach (float z in (float[])[79.6f, 95.4f])
            {
                count++;
                b.Scenery($"road.post.{count}", room, new Vector3(x - 0.05f, ShedY, z - 0.05f), new Vector3(x + 0.05f, ShedY + 1.5f, z + 0.05f), "gun_black");
                b.Scenery($"road.post.{count}.eye", room, new Vector3(x - 0.07f, ShedY + 1.2f, z - 0.07f), new Vector3(x + 0.07f, ShedY + 1.36f, z + 0.07f), "lamp_red_glow", 0.4f);
            }
        }

        // Trees: two sheets crossed, each a little different, and never on the way.
        for (int i = 0; i < 46; i++)
        {
            float x = -30f - i * 4.6f, deep = (i * 37 % 10) / 10f, z = i % 2 == 0 ? 74.8f + deep * 3f : 97.2f - deep * 3f, high = 4.6f + (i * 53 % 7) * 0.5f, half = high * 0.3f;
            string room = x > -60f ? Forecourt : Road;
            b.Scenery($"road.tree.{i}.a", room, new Vector3(x - half, ShedY - 0.1f, z - 0.01f), new Vector3(x + half, ShedY + high, z + 0.01f), "pine_snow", high);
            b.Scenery($"road.tree.{i}.b", room, new Vector3(x - 0.01f, ShedY - 0.1f, z - half), new Vector3(x + 0.01f, ShedY + high, z + half), "pine_snow", high);
        }
    }
}
