using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What grows on the island: palms and broadleaf in the wood and along every edge, trees and leaf on top of the thick, and in the
// caves stone up from the floors and down from the roofs. All placed by rule, the same every time, and none of it on the trodden
// way, where men stand, or under a helicopter.
public static partial class Retreat
{
    /// <summary>The trodden way from the cabin to the sea and back, and from the back gate to the far side: nothing solid grows near it.</summary>
    public static IReadOnlyList<(float X, float Z)[]> Way { get; } =
    [
        // Down by the south of the wood, and back up by the north.
        [(62.6f, 44f), (59f, 48f), (52f, 54f), (44f, 57f), (36f, 52f), (30f, 47f), (22f, 45f), (Chair.X + 1.6f, Chair.Y + 0.4f)],
        [(18f, 40f), (28f, 34f), (36f, 30f), (44f, 34f), (51f, 38f), (58f, 40f), (62.6f, 44f)],
        [(58f, 40f), (60f, 33f), (70f, 32f), (80f, 34f), (81f, 46f), (BackGate.X, BackGate.Y)],
        [
            (BackGate.X, BackGate.Y), (92f, 46f), (98f, 44f), (98f, 32f), (104f, 29f), (112f, 30f), (125f, 32f), (131f, 33f), (144f, 33f), (150f, 40f), (163f, 46f), (175f, 46f), (185f, 46f),
            (191f, 43f), (193.4f, 40.9f), (203.6f, 40.9f), (208f, 42f), (213f, 42f), (222f, 42f), (231f, 34f), (237f, 33f), (240.6f, 37f), (241f, 48f), (247f, 50f), (257f, 52f), (263f, 52f),
            (270f, 52f), (281f, 51f), (290f, 51f), (295f, 47f), (295.4f, 36f), (302f, 34f), (316f, 36f), (321f, 44f), (322f, 51f), (331f, 52f), (339f, 45f), (346f, 44f), (355f, 44f), (365f, 44f),
        ],
        [(104f, 29f), (107f, 22f)],
        [(150f, 40f), (152f, 62f), (155f, 82f)],
        [(163f, 46f), (163f, 64f), (167f, 82.6f)],
        [(270f, 52f), (278.5f, 46f), (278.5f, 29f), (271f, 28f), (270.5f, 21f), (273f, 14f)],
    ];

    private static float FromTheWay(float x, float z)
    {
        float nearest = float.MaxValue;
        Vector2 at = new(x, z);
        foreach ((float X, float Z)[] line in Way)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = new(line[i].X, line[i].Z), along = new Vector2(line[i + 1].X, line[i + 1].Z) - a;
                float t = along.LengthSquared() < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(at - a, along) / along.LengthSquared(), 0f, 1f);
                nearest = MathF.Min(nearest, Vector2.Distance(at, a + along * t));
            }
        }

        return nearest;
    }

    private static void BuildGrowth(Site s)
    {
        BuildWood(s);
        BuildTops(s);
        BuildStone(s);
        BuildShore(s);
    }

    /// <summary>The wood: thick with palms between the cabin and the sea, thinner elsewhere, and a line of it in front of every edge.</summary>
    private static void BuildWood(Site s)
    {
        const float grid = 3.7f;
        int grown = 0;
        for (int i = 0; i * grid < BehindX; i++)
        {
            for (int j = 0; j * grid < LandZ; j++)
            {
                float x = 1.2f + i * grid + Chance(i, j, 1) * 2.2f, z = 1.2f + j * grid + Chance(i, j, 2) * 2.2f;
                if (OpenAt(x, z) is not Open place || place.Kind is Footing.Cave or Footing.Water || !s.Free(x, z) || InRavine(x, z))
                {
                    continue;
                }

                bool edge = ClearOf(x, z, 1.9f, out _) < 1.9f, wood = place.Name == "palms";
                float share = edge ? 0.62f : place.Kind == Footing.Sand ? 0.05f : place.Kind == Footing.Track ? 0f : wood ? 0.5f : 0.2f;
                if (Chance(i, j, 3) > share || FromTheWay(x, z) < (wood ? 1.5f : 1.9f) || (place.Kind == Footing.Sand && (x < 20f || z > 66f)))
                {
                    continue;
                }

                string id = $"grown.{++grown}";
                float kind = Chance(i, j, 4);
                bool palmy = x < 60f || place.Kind == Footing.Sand;
                if (kind < 0.55f || (palmy && kind < 0.8f))
                {
                    bool palm = palmy || Chance(i, j, 5) < 0.4f;
                    Tree(s, id, x, z, palm ? 0.18f : 0.3f, (palm ? 6f : 5.4f) + Chance(i, j, 6) * 3.2f, palm, grown);
                }
                else if (kind < 0.9f)
                {
                    Bush(s, id, x, z, 1.1f + Chance(i, j, 7) * 0.7f, Chance(i, j, 8) * 40f);
                }
                else
                {
                    s.Stand(id, x - 0.8f, z - 0.6f, x + 0.8f, z + 0.6f, 0.9f + Chance(i, j, 9) * 0.8f, "rock_wet", 1.5f, exact: true);
                }
            }
        }
    }

    /// <summary>What stands on top of the thick, along every open edge of it: crowns against the sky, and leaf hanging over the lip.</summary>
    private static void BuildTops(Site s)
    {
        const float grid = 5.2f;
        int tops = 0;
        for (int i = 0; i * grid < 364f; i++)
        {
            for (int j = 0; j * grid < LandZ; j++)
            {
                float x = 2f + i * grid + Chance(i, j, 21) * 2f, z = 2f + j * grid + Chance(i, j, 22) * 2f;
                if (!IsThick(x, z) || !Beside(x, z, 4.6f, out Vector2 open, out Vector2 way))
                {
                    continue;
                }

                // Clear of the great fall, and of the ways the helicopters come in.
                if ((x > 350f && z is > 33f and < 55f) || !s.Free(x, z))
                {
                    continue;
                }

                string id = $"top.{++tops}", away = s.Away(x, z);
                float top = s.Y(open.X, open.Y) + WallHigh, height = 2.6f + Chance(i, j, 23) * 3.4f;
                s.Builder.Scenery(id + ".trunk", away, new Vector3(x - 0.24f, top - 0.3f, z - 0.24f), new Vector3(x + 0.24f, top + height, z + 0.24f), "bark", 0.9f);
                Crown(s, id, x, z, top + height, Chance(i, j, 24) < 0.5f, 900 + tops);

                // Undergrowth over the lip, and a creeper down the face.
                Vector2 lip = open - way * 0.5f;
                s.Builder.Scenery(id + ".lip", away, new Vector3(lip.X - 1.6f, top - 0.5f, lip.Y - 1.6f), new Vector3(lip.X + 1.6f, top + 0.7f, lip.Y + 1.6f), "undergrowth", 1.4f, 17f * tops);
                if (Chance(i, j, 25) < 0.6f)
                {
                    Vector2 face = open + way * 0.07f;
                    bool alongX = MathF.Abs(way.Y) > MathF.Abs(way.X);
                    Vector3 half = alongX ? new Vector3(1.9f, 0f, 0.02f) : new Vector3(0.02f, 0f, 1.9f);

                    // A hair short of one repeat: all of it, and the leaf along the picture's top came round again as a thin line along the bottom.
                    s.Builder.Scenery(id + ".liana", away, new Vector3(face.X, top - 3.7f, face.Y) - half, new Vector3(face.X, top, face.Y) + half, "liana", 3.8f);
                }
            }
        }
    }

    /// <summary>Whether a point in the thick is near ground under the sky, straight along X or Z: where that begins, and which way it is.</summary>
    private static bool Beside(float x, float z, float most, out Vector2 open, out Vector2 way)
    {
        for (float along = 0.5f; along < most; along += 0.25f)
        {
            foreach (Vector2 to in (Vector2[])[Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY])
            {
                Vector2 at = new Vector2(x, z) + to * along;
                if (OpenAt(at.X, at.Y) is { Kind: not Footing.Cave })
                {
                    (open, way) = (at, to);
                    return true;
                }
            }
        }

        (open, way) = (default, default);
        return false;
    }

    /// <summary>Stone in the caves: spikes to fight from behind, and more hanging clear of anybody's head.</summary>
    private static void BuildStone(Site s)
    {
        LevelBuilder b = s.Builder;
        int spikes = 0, hanging = 0;
        for (int i = 0; i * 3.1f < 54f; i++)
        {
            for (int j = 0; j * 3.1f < 44f; j++)
            {
                float x = 212f + i * 3.1f + Chance(i, j, 41) * 2f, z = 21f + j * 3.1f + Chance(i, j, 42) * 2f;
                if (OpenAt(x, z) is not { Kind: Footing.Cave } place)
                {
                    continue;
                }

                float half = 0.3f + Chance(i, j, 43) * 0.3f, foot = s.Y(x, z);
                if (Chance(i, j, 44) < 0.5f && s.Yard.Holding(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f) is { Length: > 0 } room && b.RoomOf(room) is RoomDef def)
                {
                    float spare = MathF.Min(def.CeilingY - foot - 2.4f, 0.5f + Chance(i, j, 45) * 2f);
                    if (spare > 0.35f)
                    {
                        hanging++;
                        b.Scenery($"hang.{hanging}.root", room, new Vector3(x - half, def.CeilingY - spare * 0.55f, z - half), new Vector3(x + half, def.CeilingY + 0.1f, z + half), "cave_rock", 1.4f, 80f * Chance(i, j, 46));
                        b.Scenery($"hang.{hanging}.tip", room, new Vector3(x - half * 0.5f, def.CeilingY - spare, z - half * 0.5f), new Vector3(x + half * 0.5f, def.CeilingY - spare * 0.55f, z + half * 0.5f), "cave_rock", 1.4f, 80f * Chance(i, j, 47));
                    }
                }

                bool roomy = place.Name is "cave.hall" or "cave.pool" or "cave.north";
                if (roomy && Chance(i, j, 48) < 0.4f && FromTheWay(x, z) > 1.9f && s.Free(x, z) && ClearOf(x, z, 1.8f, out _) >= 1.8f)
                {
                    s.Stand($"spike.{++spikes}", x - half - 0.15f, z - half - 0.15f, x + half + 0.15f, z + half + 0.15f, 1.2f + Chance(i, j, 49) * 1.1f, "cave_rock", 1.4f, 60f * Chance(i, j, 50), exact: true);
                }
            }
        }
    }

    /// <summary>Along the beach: what the sea has left, and rocks off the point.</summary>
    private static void BuildShore(Site s)
    {
        s.Stand("shore.log.1", 9f, 30f, 13f, 30.7f, 0.5f, "bark", 1f, 24f);
        s.Stand("shore.log.2", 19f, 58f, 22.6f, 58.7f, 0.5f, "bark", 1f, -30f);
        (float X, float Z, float Size)[] rocks = [(4f, 17f, 2.4f), (7.6f, 15.6f, 1.6f), (3f, 66f, 2.6f), (8f, 67.6f, 1.7f), (26f, 16f, 2f)];
        for (int i = 0; i < rocks.Length; i++)
        {
            s.Stand($"shore.rock.{i + 1}", rocks[i].X, rocks[i].Z, rocks[i].X + rocks[i].Size, rocks[i].Z + rocks[i].Size * 0.8f, 0.9f + 0.3f * (i % 3), "rock_wet", 1.7f, 14f * i);
        }

        // Off the land altogether: rocks standing in the sea.
        foreach ((int n, float x, float z, float size, float high) in ((int, float, float, float, float)[])[(1, -60f, -6f, 14f, 10f), (2, -48f, 6f, 7f, 5f), (3, -90f, 96f, 18f, 13f)])
        {
            s.Builder.Scenery($"sea.stack.{n}", s.Away(x, z), new Vector3(x, SeaY - 1f, z), new Vector3(x + size, SeaY + high, z + size * 0.8f), "rock_wet", 5f, 20f * n);
            s.Builder.Scenery($"sea.stack.{n}.green", s.Away(x, z), new Vector3(x + 0.6f, SeaY + high - 0.2f, z + 0.5f), new Vector3(x + size - 0.6f, SeaY + high + 1.6f, z + size * 0.8f - 0.5f), "undergrowth", 2.4f, 20f * n);
        }
    }

    /// <summary>Stands a tree: a trunk that is cover, and a crown over it. False if there was no ground for it.</summary>
    private static bool Tree(Site s, string id, float x, float z, float half, float height, bool palm, int seed)
    {
        if (!s.Stand(id + ".trunk", x - half, z - half, x + half, z + half, height, "bark", 0.9f, sunk: 0.4f, exact: true))
        {
            return false;
        }

        float foot = s.Y(x, z);
        Crown(s, id, x, z, foot + height, palm, seed);
        s.Builder.Scenery(id + ".fern", s.Away(x, z), new Vector3(x - 0.9f, foot, z + half + 0.2f), new Vector3(x + 0.9f, foot + 1.7f, z + half + 0.24f), "fern", 1.8f, 31f * seed);
        return true;
    }

    /// <summary>A crown at a trunk's head: fronds on three crossed planes for a palm, shelves of leaf for a broadleaf.</summary>
    private static void Crown(Site s, string id, float x, float z, float head, bool palm, int seed)
    {
        LevelBuilder b = s.Builder;
        string away = s.Away(x, z);
        if (palm)
        {
            const float size = 5.8f;
            for (int plane = 0; plane < 3; plane++)
            {
                b.Scenery($"{id}.frond.{plane + 1}", away, new Vector3(x - size / 2f, head - size * 0.62f, z - 0.02f), new Vector3(x + size / 2f, head + size * 0.38f, z + 0.02f), "palm_frond", size, 23f * seed + plane * 60f);
            }

            return;
        }

        float wide = 2.9f + Chance(seed, 2, 31) * 1f;
        b.Scenery($"{id}.crown.1", away, new Vector3(x - wide, head - 1.7f, z - wide), new Vector3(x + wide, head - 0.8f, z + wide), "jungle_leaves", 2.4f, 17f * seed);
        b.Scenery($"{id}.crown.2", away, new Vector3(x - wide * 0.62f, head - 0.8f, z - wide * 0.62f), new Vector3(x + wide * 0.62f, head + 0.6f, z + wide * 0.62f), "jungle_leaves", 2.4f, 17f * seed + 41f);
    }

    /// <summary>A clump of undergrowth, chest-high to someone crouched, with fern standing out of it.</summary>
    private static void Bush(Site s, string id, float x, float z, float wide, float yaw)
    {
        if (s.Stand(id, x - wide / 2f, z - wide / 2f, x + wide / 2f, z + wide / 2f, 1.05f, "undergrowth", 1.4f, yaw, 0.1f, exact: true))
        {
            float foot = s.Y(x, z);
            s.Builder.Scenery(id + ".fern", s.Away(x, z), new Vector3(x - 1f, foot + 0.2f, z - 0.02f), new Vector3(x + 1f, foot + 2.2f, z + 0.02f), "fern", 2f, yaw + 20f);
        }
    }
}
