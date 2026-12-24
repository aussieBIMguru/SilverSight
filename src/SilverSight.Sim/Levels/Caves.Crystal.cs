using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// R29's second go at two places that still did not read. The crystal chamber had three slabs of crystal
// from floor to roof, which were teal walls: now it has clusters of prisms, each prism taller than it
// is wide and leaning its own way, some hanging from the roof, each cluster with a light of its own. And
// the cliff behind the beach was one flat wall: now rock stands out of it at different depths and
// angles in two tiers, there is a talus at its foot and an overhang over the cave's mouth, and a moon
// hangs over the sea with its path on the water.
public static partial class Caves
{
    /// <summary>Where the clusters of crystal stand in the chamber, how many prisms each has, and how tall its tallest is.</summary>
    public static IReadOnlyList<(float X, float Z, int Prisms, float Tall)> CrystalClusters { get; } =
    [
        (192.7f, 36f, 9, 5.4f), (199.6f, 47.6f, 9, 4.8f), (188.8f, 51.4f, 7, 3.8f), (201.6f, 31.4f, 7, 4.2f), (190.2f, 29.2f, 5, 2.8f), (194.6f, 53.4f, 5, 3f),
        (206f, 47.4f, 4, 2.4f), (196.6f, 15.6f, 5, 2.2f), (197f, 60f, 4, 2f),
    ];

    /// <summary>Where the moon hangs: low in the north, over the rock that shuts the beach in, in the first view from the boat.</summary>
    public static readonly Vector3 Moon = new(8.5f, 25f, -11f);

    /// <summary>The clusters of crystal: prisms standing and hanging, shards round their feet, a soft light in each.</summary>
    private static void BuildCrystal(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int c = 0; c < CrystalClusters.Count; c++)
        {
            (float cx, float cz, int prisms, float tall) = CrystalClusters[c];
            string room = s.Yard.At(cx, cz);
            if (room.Length == 0 || b.RoomOf(room) is not RoomDef def)
            {
                s.Trouble.Add($"The crystal cluster at ({cx}, {cz}) is not on open ground.");
                continue;
            }

            s.Kept.Add(new Vector2(cx, cz));
            float foot = s.Y(cx, cz), roof = def.CeilingY;
            for (int i = 0; i < prisms; i++)
            {
                // The first is the tallest and stands in the middle; the rest stand round it, shorter the
                // further out, each leaning away from the middle.
                float angle = Chance(c, i, 131) * MathF.Tau, out1 = i == 0 ? 0f : 0.45f + Chance(c, i, 132) * 1.15f;
                (float sin, float cos) = MathF.SinCos(angle);
                float x = cx + cos * out1, z = cz + sin * out1;
                float half = i == 0 ? 0.42f + Chance(c, i, 133) * 0.18f : 0.15f + Chance(c, i, 134) * 0.3f;
                float height = MathF.Min(roof - foot - 0.3f, i == 0 ? tall : tall * (1f - out1 / 2.4f) * (0.45f + 0.55f * Chance(c, i, 135)));
                float lean = i == 0 ? 0.06f : 0.1f + Chance(c, i, 136) * 0.22f, yaw = Chance(c, i, 137) * 90f;
                string under = s.Yard.At(x, z);
                if (under.Length == 0 || height < 0.5f)
                {
                    continue;
                }

                // A box cannot be tipped, so a lean is three lengths of it, each stood a little further over.
                int lengths = height > 1.8f ? 3 : 2;
                for (int k = 0; k < lengths; k++)
                {
                    float thin = half * (1f - 0.24f * k), ox = x + cos * lean * k, oz = z + sin * lean * k;
                    float y0 = foot + height * k / lengths - (k == 0 ? 0.3f : 0f), y1 = foot + height * (k + 1) / lengths;
                    b.Scenery($"crystal.{c + 1}.{i + 1}.{k + 1}", under, new Vector3(ox - thin, y0, oz - thin), new Vector3(ox + thin, y1, oz + thin), "crystal", 1.1f, yaw + k * 7f);
                }

                // Its point: a last short length, half as thick again.
                float tipX = x + cos * lean * lengths, tipZ = z + sin * lean * lengths;
                b.Scenery($"crystal.{c + 1}.{i + 1}.tip", under, new Vector3(tipX - half * 0.3f, foot + height, tipZ - half * 0.3f), new Vector3(tipX + half * 0.3f, foot + height + half * 1.1f, tipZ + half * 0.3f), "crystal", 1.1f, yaw + 30f);
            }

            // Shards lying round its foot.
            for (int i = 0; i < prisms + 2; i++)
            {
                float angle = Chance(c, i, 141) * MathF.Tau, out1 = 1.3f + Chance(c, i, 142) * 1.2f;
                float x = cx + MathF.Cos(angle) * out1, z = cz + MathF.Sin(angle) * out1, half = 0.07f + Chance(c, i, 143) * 0.1f;
                string under = s.Yard.At(x, z);
                if (under.Length > 0 && FromTheWay(x, z) > 0.9f)
                {
                    b.Scenery($"crystal.{c + 1}.shard.{i + 1}", under, new Vector3(x - half, s.Y(x, z) - 0.05f, z - half * 2.4f), new Vector3(x + half, s.Y(x, z) + 0.12f + Chance(c, i, 144) * 0.3f, z + half * 2.4f), "crystal", 0.6f, Chance(c, i, 145) * 170f);
                }
            }

            // And from the roof over it, where the roof is high enough to spare the length.
            for (int i = 0; i < 4 && roof - foot > 4.6f; i++)
            {
                float x = cx + Chance(c, i, 151) * 2.6f - 1.3f, z = cz + Chance(c, i, 152) * 2.6f - 1.3f, half = 0.12f + Chance(c, i, 153) * 0.2f;
                float drop = MathF.Min(roof - foot - 2.6f, 0.8f + Chance(c, i, 154) * 1.8f);
                string under = s.Yard.At(x, z);
                if (under.Length > 0 && b.RoomOf(under) is RoomDef over)
                {
                    b.Scenery($"crystal.{c + 1}.hang.{i + 1}", under, new Vector3(x - half, over.CeilingY - drop * 0.6f, z - half), new Vector3(x + half, over.CeilingY + 0.1f, z + half), "crystal", 1.1f, Chance(c, i, 155) * 90f);
                    b.Scenery($"crystal.{c + 1}.hang.{i + 1}.tip", under, new Vector3(x - half * 0.5f, over.CeilingY - drop, z - half * 0.5f), new Vector3(x + half * 0.5f, over.CeilingY - drop * 0.6f, z + half * 0.5f), "crystal", 1.1f, Chance(c, i, 156) * 90f);
                }
            }

            // Its own light, inside it at about a man's height.
            // Two, a pace out from it on opposite sides, so that its faces are lit and not only its floor.
            b.BareLamp($"crystal.cluster.{c + 1}.low", s.Yard.At(cx + 1.5f, cz + 0.9f) is { Length: > 0 } lowRoom ? lowRoom : room, new Vector3(cx + 1.5f, foot + 0.7f, cz + 0.9f), CrystalGlow * (1.5f + tall * 0.2f), 7f + tall);
            b.BareLamp($"crystal.cluster.{c + 1}.high", s.Yard.At(cx - 1.4f, cz - 1.1f) is { Length: > 0 } highRoom ? highRoom : room, new Vector3(cx - 1.4f, foot + MathF.Max(1.4f, tall * 0.7f), cz - 1.1f), CrystalGlow * (1.3f + tall * 0.2f), 7f + tall);
        }
    }

    /// <summary>The cliff, its talus, the overhang at the cave's mouth, a second line of rock behind the skyline, and the moon.</summary>
    private static void BuildCliff(Site s)
    {
        LevelBuilder b = s.Builder;
        int faces = 0;
        float mouth = 34f;

        // Rock standing out of the cliff's face, in two tiers: each its own depth, width, height and angle.
        for (float z = 11.4f; z < 61f; z += 2.7f + Chance((int)z, 1, 161) * 1.4f)
        {
            float depth = 0.9f + Chance((int)z, 2, 162) * 3.6f, width = 2.8f + Chance((int)z, 3, 163) * 3.4f, height = 2.4f + Chance((int)z, 4, 164) * 6.4f;
            string room = s.Yard.At(CliffX - 0.8f, z);
            if (MathF.Abs(z - mouth) < 6.8f || room.Length == 0 || NearKept(s, CliffX - depth, z, 3f) || FromTheWay(CliffX - depth, z) < 2.6f)
            {
                continue;
            }

            float foot = s.Y(CliffX - 1f, z);
            string texture = faces % 2 == 0 ? "rock_wet" : "cave_rock";
            faces++;
            b.Scenery($"cliff.face.{faces}", room, new Vector3(CliffX - depth, foot - 0.4f, z - width / 2f), new Vector3(CliffX + 0.8f, foot + height, z + width / 2f), texture, 2.6f, Chance((int)z, 5, 165) * 26f - 13f);
            if (Chance((int)z, 6, 166) < 0.65f)
            {
                float up = 1.4f + Chance((int)z, 7, 167) * 2.6f, shift = Chance((int)z, 8, 168) * 2.4f - 1.2f;
                b.Scenery($"cliff.face.{faces}.upper", room, new Vector3(CliffX - depth * 0.45f, foot + height - 0.3f, z + shift - width * 0.35f), new Vector3(CliffX + 0.8f, foot + height + up, z + shift + width * 0.35f),
                    texture == "rock_wet" ? "cave_rock" : "rock_wet", 2.6f, Chance((int)z, 9, 169) * 30f - 15f);
            }
        }

        // The same, shallower, along the rock that shuts the beach in to north and south.
        for (float x = 9f; x < CliffX - 3f; x += 3f + Chance((int)x, 1, 171) * 1.6f)
        {
            foreach ((float wall, float into, string tag) in ((float, float, string)[])[(10f, 1f, "north"), (62f, -1f, "south")])
            {
                float depth = 0.5f + Chance((int)x, tag.Length, 172) * 1.7f, width = 2.6f + Chance((int)x, tag.Length, 173) * 2.6f, height = 2f + Chance((int)x, tag.Length, 174) * 4.6f;
                string room = s.Yard.At(x, wall + into * 0.8f);
                if (room.Length == 0 || NearKept(s, x, wall + into * depth, 3.2f) || FromTheWay(x, wall + into * depth) < 2.6f)
                {
                    continue;
                }

                float foot = s.Y(x, wall + into);
                b.Scenery($"cliff.{tag}.{++faces}", room, new Vector3(x - width / 2f, foot - 0.4f, MathF.Min(wall - into * 0.8f, wall + into * depth)), new Vector3(x + width / 2f, foot + height, MathF.Max(wall - into * 0.8f, wall + into * depth)),
                    faces % 2 == 0 ? "rock_wet" : "cave_rock", 2.6f, Chance((int)x, tag.Length, 175) * 24f - 12f);
            }
        }

        // The talus: what has come down off it, lying along its foot.
        int stones = 0;
        for (float z = 11f; z < 61.4f; z += 0.9f + Chance((int)(z * 3f), 1, 181) * 1.3f)
        {
            float x = CliffX - 0.9f - Chance((int)(z * 3f), 2, 182) * 3.2f, half = 0.28f + Chance((int)(z * 3f), 3, 183) * 0.5f;
            string room = s.Yard.At(x, z);
            if (MathF.Abs(z - mouth) < 4.8f || room.Length == 0 || NearKept(s, x, z, 2f) || FromTheWay(x, z) < 1.9f)
            {
                continue;
            }

            float foot = s.Y(x, z);
            b.Scenery($"talus.{++stones}", room, new Vector3(x - half * 1.3f, foot - 0.3f, z - half), new Vector3(x + half * 1.3f, foot + half * (0.7f + Chance((int)(z * 3f), 4, 184)), z + half), stones % 3 == 0 ? "cave_rock" : "rock_wet", 1.5f,
                Chance((int)(z * 3f), 5, 185) * 90f);
        }

        // Over the cave's mouth the rock hangs out, and it is darker under it.
        string front = s.At(CliffX - 1f, mouth, "mouth.overhang");
        float sill = s.Y(CliffX - 1f, mouth) + 4.85f;
        b.Scenery("mouth.overhang.low", front, new Vector3(CliffX - 2.2f, sill, 28.2f), new Vector3(CliffX + 0.8f, sill + 1.5f, 39.8f), "cave_rock", 2.6f, 4f);
        b.Scenery("mouth.overhang.high", front, new Vector3(CliffX - 1.3f, sill + 1.5f, 26.8f), new Vector3(CliffX + 0.8f, BeachY + CliffHeight + 0.6f, 41.4f), "rock_wet", 2.6f, -5f);
        b.Scenery("mouth.shoulder.north", front, new Vector3(CliffX - 1.7f, sill - 5.2f, 26.4f), new Vector3(CliffX + 0.8f, sill + 0.4f, 29.2f), "rock_wet", 2.6f, 14f);
        b.Scenery("mouth.shoulder.south", front, new Vector3(CliffX - 1.5f, sill - 5.2f, 38.9f), new Vector3(CliffX + 0.8f, sill + 0.2f, 42f), "cave_rock", 2.6f, -12f);

        // A second line of rock behind the first along the top, taller, so that the skyline has a near and a far.
        string seen = s.At(8f, 36f, "skyline.far");
        float top = BeachY + CliffHeight - 0.3f;
        int mass = 0;
        for (float z = -2f; z < LandZ + 2f; z += 5.2f)
        {
            float high = 4f + Chance((int)z, 1, 191) * 9f, wide = 5f + Chance((int)z, 2, 192) * 4f;
            b.Scenery($"skyline.far.{++mass}", seen, new Vector3(CliffX + 6.5f, top, z), new Vector3(CliffX + 14f, top + high, z + wide), "cave_rock", 4f, Chance((int)z, 3, 193) * 24f - 12f);
        }

        // The moon. Nothing lights what stands outside the rooms but the night's own
        // light, so it is made of the whitest thing there is and comes out pale and cold.
        string shore = s.At(2f, 24f, "moon");
        foreach ((float high, float wide) in ((float, float)[])[(2.9f, 1.8f), (1.8f, 2.9f), (2.5f, 2.5f)])
        {
            // Three plates one on another make its round: a square is not a moon.
            b.Scenery($"moon.{high:0.0}", shore, new Vector3(Moon.X - wide, Moon.Y - high, Moon.Z - 0.05f - high * 0.01f), new Vector3(Moon.X + wide, Moon.Y + high, Moon.Z + 0.05f), "snow", 8f);
        }

        // Its light on the water: broken glints out beyond the surf, thicker towards the north where it hangs.
        for (int i = 0; i < 60; i++)
        {
            float out1 = Chance(i, 1, 195), x = 1.5f - out1 * 34f, z = 6f + Chance(i, 2, 196) * Chance(i, 4, 198) * 52f, half = 0.4f + Chance(i, 3, 197) * 0.9f;
            b.Scenery($"moon.path.{i + 1}", shore, new Vector3(x - half, SeaY + 0.015f, z - 0.12f), new Vector3(x + half, SeaY + 0.03f, z + 0.12f), "snow", 4f);
        }
    }
}
