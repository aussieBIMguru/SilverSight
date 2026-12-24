using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The river (R29: it was "a trench of boxes" with "leafy cubes" on top, and its falls were "a ramp"). The
// bed winds round four spurs of rock (Jungle.cs). Here is everything that makes the walls banks and the
// trench a river under forest: rock that stands out of the walls at every height, a canopy over the water
// with sky between its leaves, trees on the bank tops, lianas down the rock, trunks fallen across
// overhead and into the water, reeds, and the falls: white water down a staircase of ledges, a curtain
// of it down the rock that parts the stream, foam in the pool and spray over it.
public static partial class Jungle
{
    /// <summary>The ledges the falls come down, as west, north, east, south: each stands across part of the climb, and the way up goes round its end.</summary>
    public static IReadOnlyList<(float X0, float Z0, float X1, float Z1)> Ledges { get; } =
    [
        (96.2f, 72.1f, 97.1f, 75.7f), (98.2f, 74.3f, 99.1f, 77.9f), (100.2f, 72.1f, 101.1f, 75.5f),
    ];

    private static void BuildRiver(Site s)
    {
        BuildBanks(s);
        BuildCanopy(s);
        BuildBed(s);
        BuildFalls(s);
        BuildLanding(s);
    }

    /// <summary>Whether a stretch of bank is clear of the spurs and the falls' rock, with a little to spare.</summary>
    private static bool ClearBank(float x0, float x1, bool north)
    {
        foreach ((float sx0, float sz0, float sx1, float sz1) in Spurs)
        {
            bool sameSide = north ? sz0 <= GullyNorth + 0.01f : sz1 >= GullySouth - 0.01f;
            if (sameSide && x1 > sx0 - 0.6f && x0 < sx1 + 0.6f)
            {
                return false;
            }
        }

        return x1 < FallsWest - 3f || x0 > FallsEast + 1f;
    }

    /// <summary>Rock standing out of both walls at every height and depth, lianas down them, and trees along their tops.</summary>
    private static void BuildBanks(Site s)
    {
        LevelBuilder b = s.Builder;
        int rocks = 0, trees = 0, lianas = 0;
        for (int i = 0; i < 26; i++)
        {
            for (int side = 0; side < 2; side++)
            {
                bool north = side == 0;
                float x = 30f + i * 5.1f + Chance(i, side, 41) * 2.2f, along = 1.5f + Chance(i, side, 42) * 2.4f;
                if (x + along > 163f)
                {
                    continue;
                }

                float wall = north ? GullyNorth : GullySouth, out1 = 0.6f + Chance(i, side, 43) * 1.3f;
                if (ClearBank(x, x + along, north))
                {
                    // A low shelf, and often a taller rib of rock behind it against the wall.
                    float high = 0.7f + Chance(i, side, 44) * 1.5f;
                    float z0 = north ? wall + 0.06f : wall - out1, z1 = north ? wall + out1 : wall - 0.06f;
                    rocks += s.Stand($"bank.rock.{rocks + 1}", x, z0, x + along, z1, high, "rock_wet", 1.7f) ? 1 : 0;
                    if (Chance(i, side, 45) > 0.4f)
                    {
                        float rib = along * (0.35f + Chance(i, side, 46) * 0.3f), deep = out1 * 0.55f;
                        float rz0 = north ? wall + 0.06f : wall - deep, rz1 = north ? wall + deep : wall - 0.06f;
                        rocks += s.Stand($"bank.rock.{rocks + 1}", x + 0.2f, rz0, x + 0.2f + rib, rz1, 2.4f + Chance(i, side, 47) * 2f, "rock_wet", 1.7f) ? 1 : 0;
                    }
                }

                // Lianas down the rock, a hand's breadth off it.
                if (Chance(i, side, 48) > 0.3f && (x < FallsWest - 1f || x > FallsEast + 1f))
                {
                    float top = s.Y(x, 70f) + WallTop + 0.3f, z = north ? wall + 0.06f : wall - 0.1f, wide = 3.2f + Chance(i, side, 49) * 1.6f;
                    b.Scenery($"bank.liana.{++lianas}", s.Away(x, 70f), new Vector3(x, top - wide, z), new Vector3(x + wide, top, z + 0.04f), "liana", wide);
                }

                // A tree on the bank top, back from the edge: nobody gets up there, so it is only looked at.
                float tz = north ? GullyNorth - 1.2f - Chance(i, side, 50) * 2.8f : GullySouth + 1.2f + Chance(i, side, 50) * 3.4f;
                float tx = x + along / 2f, foot = s.Y(tx, 70f) + WallTop, height = 4.2f + Chance(i, side, 51) * 3.6f, half = 0.2f + Chance(i, side, 52) * 0.16f;
                bool palm = Chance(i, side, 53) < 0.45f;
                string id = $"bank.tree.{++trees}";
                b.Scenery(id + ".trunk", s.Away(tx, 70f), new Vector3(tx - half, foot - 0.2f, tz - half), new Vector3(tx + half, foot + height, tz + half), "bark", 0.9f);
                Crown(s, id, tx, tz, foot + height, palm, 400 + trees);

                // Undergrowth along the lip, hanging a little over it.
                float lip = north ? GullyNorth - 1.5f : GullySouth - 0.5f;
                b.Scenery($"bank.lip.{trees}", s.Away(tx, 70f), new Vector3(x - 0.6f, foot - 0.25f, lip), new Vector3(x + along + 1.4f, foot + 0.9f, lip + 2f), "undergrowth", 1.4f, north ? 0f : 4f);
                b.Scenery($"bank.lip.{trees}.fern", s.Away(tx, 70f), new Vector3(x, foot - 0.3f, north ? GullyNorth + 0.3f : GullySouth - 0.34f), new Vector3(x + 2.2f, foot + 1.9f, north ? GullyNorth + 0.34f : GullySouth - 0.3f), "fern", 2.2f);
            }
        }

        // The spurs: rock piled against their ends so they do not stop square, and trees on their tops.
        for (int i = 0; i < Spurs.Count; i++)
        {
            (float x0, float z0, float x1, float z1) = Spurs[i];
            bool north = z0 <= GullyNorth + 0.01f;
            float tip = north ? z1 : z0, far = north ? 1f : -1f, midX = (x0 + x1) / 2f, top = s.Y(midX, 70f) + WallTop;
            s.Stand($"spur.{i + 1}.tip.a", x0 + 0.8f, north ? tip + 0.06f : tip - 1.5f, x0 + 3.6f, north ? tip + 1.5f : tip - 0.06f, 2.6f, "rock_wet", 1.7f);
            s.Stand($"spur.{i + 1}.tip.b", x0 + 3f, north ? tip + 0.06f : tip - 0.9f, x1 - 1f, north ? tip + 0.9f : tip - 0.06f, 0.34f, "rock_wet", 1.7f);
            s.Stand($"spur.{i + 1}.west", x0 - 1.3f, north ? z0 + 0.4f : z0 + 1.6f, x0 - 0.06f, north ? z1 - 1.8f : z1 - 0.4f, 1.9f, "rock_wet", 1.7f);
            s.Stand($"spur.{i + 1}.east", x1 + 0.06f, north ? z0 + 0.4f : z0 + 2.4f, x1 + 1.1f, north ? z1 - 3f : z1 - 0.4f, 1.2f, "rock_wet", 1.7f);
            s.Show($"spur.{i + 1}.liana.west", x0 - 0.1f, MathF.Min(z0, z1) + 1.5f, x0 - 0.06f, MathF.Min(z0, z1) + 5.5f, 0.6f, 4.6f, "liana", 4f);
            s.Show($"spur.{i + 1}.liana.tip", x0 + 2f, tip + far * 0.06f, x0 + 6f, tip + far * 0.1f, 0.6f, 4.6f, "liana", 4f);
            for (int tree = 0; tree < 2; tree++)
            {
                float tx = x0 + 1.6f + tree * (x1 - x0 - 3.2f), tz = (z0 + z1) / 2f + (tree == 0 ? -1.4f : 1.6f), height = 4.6f + Chance(i, tree, 54) * 3f;
                string id = $"spur.{i + 1}.tree.{tree + 1}";
                b.Scenery(id + ".trunk", s.Away(tx, tz), new Vector3(tx - 0.24f, top - 0.2f, tz - 0.24f), new Vector3(tx + 0.24f, top + height, tz + 0.24f), "bark", 0.9f);
                Crown(s, id, tx, tz, top + height, tree == 1, 500 + i * 2 + tree);
            }

            b.Scenery($"spur.{i + 1}.growth", s.Away(midX, 70f), new Vector3(x0 + 0.3f, top - 0.2f, MathF.Min(z0, z1) + 0.3f), new Vector3(x1 - 0.3f, top + 0.8f, MathF.Max(z0, z1) - 0.3f), "undergrowth", 1.4f);
        }
    }

    /// <summary>
    /// The forest's roof over the water: shelves of leaf at several heights reaching out from one bank or
    /// the other, with the mist showing between them and through them, and trunks that have fallen
    /// across from bank to bank, lianas hanging from each. Open over the falls.
    /// </summary>
    private static void BuildCanopy(Site s)
    {
        LevelBuilder b = s.Builder;
        int shelves = 0;
        for (float x = 31f; x < 162f; x += 7.4f)
        {
            if (x > FallsWest - 5f && x < FallsEast + 3f)
            {
                continue;
            }

            int i = shelves++;
            float low = s.Y(x, 70f) + WallTop + 0.9f + Chance(i, 0, 61) * 2.4f, reach = 9f + Chance(i, 1, 62) * 7f, wide = 8.5f + Chance(i, 2, 63) * 3.5f;
            bool north = i % 2 == 0;
            float z0 = north ? 55f : GullySouth + 7f - reach - 7f, z1 = north ? 55f + 7f + reach : GullySouth + 7f;
            b.Scenery($"canopy.{i + 1}", s.Away(x, 70f), new Vector3(x, low, z0), new Vector3(x + wide, low + 0.6f, z1), "jungle_leaves", 3.4f, north ? 5f : -4f);

            // A higher, smaller shelf from the other bank over every other one, so the gap between them
            // is never a straight slot and the sky still comes down between.
            if (i % 2 == 1)
            {
                continue;
            }

            float high = low + 1.6f + Chance(i, 3, 64) * 1.4f;
            b.Scenery($"canopy.{i + 1}.over", s.Away(x, 70f), new Vector3(x + 2.5f, high, north ? 67f : 55f), new Vector3(x + 2.5f + wide * 0.8f, high + 0.6f, north ? GullySouth + 6f : 71f), "jungle_leaves", 3.4f, north ? -7f : 6f);
        }

        // Trunks fallen from bank to bank, overhead; and the three of the old bridge.
        (float X, float Yaw, float Sag)[] fallen = [(38f, 14f, 0.2f), (47.6f, 0f, 0f), (66f, -18f, 0.1f), (83f, 9f, 0.3f), (109f, -12f, 0.2f), (128f, 16f, 0.1f), (136f, -8f, 0.4f), (153f, 11f, 0.2f)];
        for (int i = 0; i < fallen.Length; i++)
        {
            (float x, float yaw, float sag) = fallen[i];
            float y = s.Y(x, 70f) + WallTop - 0.25f - sag;
            b.Scenery($"fallen.over.{i + 1}", s.Away(x, 70f), new Vector3(x - 0.36f, y, GullyNorth - 2.5f), new Vector3(x + 0.36f, y + 0.72f, GullySouth + 2.5f), "bark", 1f, yaw);
            b.Scenery($"fallen.over.{i + 1}.liana", s.Away(x, 70f), new Vector3(x - 0.02f, y - 3.3f, 66f + (i % 3) * 2.4f), new Vector3(x + 0.02f, y + 0.1f, 69.4f + (i % 3) * 2.4f), "liana", 3.4f, yaw);
        }
    }

    /// <summary>What is in the water: boulders, trunks that came down in the last flood, reeds at the margins, the rifle under its tarpaulin, the drain's mouth.</summary>
    private static void BuildBed(Site s)
    {
        LevelBuilder b = s.Builder;

        // Boulders in the bed, off the men's line down its middle: somewhere to be when one comes.
        (float X, float Z, float Size)[] boulders =
        [
            (33f, 64.5f, 1.6f), (44f, 75f, 1.9f), (51.5f, 66f, 1.5f), (66f, 75.6f, 1.7f), (68f, 63.6f, 1.6f), (80.6f, 62.6f, 1.6f),
            (107f, 64.6f, 1.7f), (110.6f, 75.6f, 1.6f), (126f, 75.4f, 1.9f), (136f, 64.4f, 1.6f), (142.6f, 66.6f, 1.7f), (159.6f, 76f, 1.5f),
        ];
        for (int i = 0; i < boulders.Length; i++)
        {
            (float x, float z, float size) = boulders[i];
            if (s.Stand($"river.boulder.{i + 1}", x, z, x + size, z + size * 0.8f, 1.05f + (i % 3) * 0.2f, "rock_wet", 1.6f, 11f * i))
            {
                Reeds(s, $"river.boulder.{i + 1}.reeds", x + size + 0.3f, z + 0.2f, i);
            }
        }

        // Trunks lying in the water, each with a root plate at one end.
        (float X, float Z, float Long, float Yaw)[] logs = [(38f, 71.6f, 5.2f, 24f), (131f, 71.4f, 5.4f, -18f), (155f, 64.6f, 4.8f, 12f)];
        for (int i = 0; i < logs.Length; i++)
        {
            (float x, float z, float along, float yaw) = logs[i];
            s.Stand($"river.log.{i + 1}", x, z, x + along, z + 0.75f, 0.75f, "bark", 1f, yaw, 0.15f);
            s.Stand($"river.log.{i + 1}.root", x - 0.5f, z - 0.5f, x + 0.1f, z + 1.2f, 1.5f, "bark", 0.8f, yaw, 0.15f);
        }

        // Reeds along both margins.
        for (int i = 0; i < 30; i++)
        {
            float x = 30f + i * 4.4f + Chance(i, 0, 71) * 2f;
            bool north = i % 2 == 0;
            if (x < FallsWest - 1f || x > FallsEast + 1f)
            {
                Reeds(s, $"river.reeds.{i + 1}", x, north ? GullyNorth + 0.9f + Chance(i, 1, 72) * 1.4f : GullySouth - 1f - Chance(i, 1, 72) * 1.4f, i);
            }
        }

        // The drain's mouth: a grated pipe in the rock with the camp's water running out of it.
        s.Show("drain.mouth", DrainWest - 0.2f, GullyNorth + 0.02f, DrainEast + 0.2f, GullyNorth + 0.07f, 0.3f, 2.1f, "grating", 1.8f);
        s.Show("drain.spill", DrainWest + 0.2f, GullyNorth + 0.08f, DrainEast - 0.2f, GullyNorth + 0.12f, 0f, 0.5f, "waterfall", 1.2f);
        s.Show("drain.foam", DrainWest - 0.6f, GullyNorth + 0.1f, DrainEast + 0.6f, GullyNorth + 1.8f, 0.03f, 0.05f, "river_foam", 2f);
        b.Weapon("drop.river.rifle", s.At(126f, 66f, "drop.river.rifle"), s.On(126f, 66f), "kolt_varga_74");
        s.Show("drop.river.tarp", 125.4f, 65.5f, 126.6f, 66.5f, 0.005f, 0.05f, "cloth_olive", 1f, 20f);
    }

    /// <summary>A clump of reeds: two planes of blade crossed, standing in the water.</summary>
    private static void Reeds(Site s, string id, float x, float z, int seed)
    {
        // Only in the water: a clump that would stand in a spur or a bank is left out.
        if (s.Yard.At(x - 0.7f, z).Length == 0 || s.Yard.At(x + 0.7f, z).Length == 0 || !InRiver(new Vector2(x, z)) && x > LandingEast)
        {
            return;
        }

        float foot = s.Y(x, z), size = 1.5f + Chance(seed, 2, 73) * 0.6f;
        string away = s.Away(x, z);
        s.Builder.Scenery(id + ".a", away, new Vector3(x - size / 2f, foot, z - 0.02f), new Vector3(x + size / 2f, foot + size, z + 0.02f), "fern", size, 25f + 40f * seed);
        s.Builder.Scenery(id + ".b", away, new Vector3(x - size / 2f, foot, z - 0.02f), new Vector3(x + size / 2f, foot + size, z + 0.02f), "fern", size, 115f + 40f * seed);
    }

    /// <summary>
    /// The falls. South of the rock the river comes down a staircase of three ledges, white, and the way
    /// up goes round the end of each. Over the rock itself, and down the south bank, it falls sheer into
    /// the pool. North of the rock is the cave: the same climb, roofed and dark.
    /// </summary>
    private static void BuildFalls(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i < Ledges.Count; i++)
        {
            (float x0, float z0, float x1, float z1) = Ledges[i];
            float low = s.Y(x0, z0), top = s.Y(x1, z0) + 0.55f;
            if (!s.Stand($"falls.ledge.{i + 1}", x0, z0, x1, z1, top - low, "rock_wet", 1.4f))
            {
                s.Trouble.Add($"The falls' ledge {i + 1} is not on one piece of ground.");
                continue;
            }

            // Water over its top and down its face.
            b.Scenery($"falls.ledge.{i + 1}.face", s.Far, new Vector3(x0 - 0.07f, low - 0.1f, z0 + 0.1f), new Vector3(x0 - 0.02f, top + 0.06f, z1 - 0.1f), "waterfall", 1.4f);
            b.Scenery($"falls.ledge.{i + 1}.top", s.Far, new Vector3(x0 - 0.05f, top + 0.01f, z0 + 0.1f), new Vector3(x1 + 0.05f, top + 0.06f, z1 - 0.1f), "waterfall", 1.4f);
        }

        // Sheer falls into the pool: down the west face of the rock that parts the stream, and down the
        // south bank beside it. Each has spray at its foot.
        float rockTop = s.Y(FallsWest, 70f) + WallTop;
        b.Scenery("falls.curtain.rock", s.Far, new Vector3(FallsWest - 0.09f, -0.1f, 68.5f), new Vector3(FallsWest - 0.03f, rockTop + 0.05f, 71.5f), "waterfall", 2.2f);
        b.Scenery("falls.curtain.rock.lip", s.Far, new Vector3(FallsWest - 0.09f, rockTop - 0.02f, 68.5f), new Vector3(FallsWest + 2.4f, rockTop + 0.05f, 71.5f), "waterfall", 2.2f);
        b.Scenery("falls.curtain.bank", s.Far, new Vector3(89.6f, -0.1f, GullySouth - 0.09f), new Vector3(92.6f, rockTop + 0.05f, GullySouth - 0.03f), "waterfall", 2.2f);
        b.Scenery("falls.curtain.bank.lip", s.Far, new Vector3(89.6f, rockTop - 0.02f, GullySouth - 0.09f), new Vector3(92.6f, rockTop + 0.05f, GullySouth + 2f), "waterfall", 2.2f);

        // A little foam lying in the pool under each. The spray is not painted: it is mist (RiverMists).
        s.Show("falls.foam.rock", FallsWest - 3.4f, 67.4f, FallsWest - 0.1f, 72.6f, 0.03f, 0.05f, "river_foam", 3.2f);
        s.Show("falls.foam.bank", 89f, GullySouth - 2.6f, 93.2f, GullySouth - 0.1f, 0.03f, 0.05f, "river_foam", 3.2f);

        // The light comes down here, where the canopy is open: the one bright place on the river.
        b.BareLamp("falls.light", s.At(91f, 75f, "falls.light"), new Vector3(91f, 7.5f, 74.5f), new Vector3(1.5f, 0.95f, 0.6f), 15f);

        // Wet boulders in the pool to cross by and crouch behind.
        s.Stand("falls.pool.rock.a", 90.4f, 73.6f, 92.2f, 75.2f, 0.9f, "rock_wet", 1.4f);
        s.Stand("falls.pool.rock.b", 85f, 66f, 86.6f, 67.2f, 0.8f, "rock_wet", 1.4f);

        // The cave, north of the rock: roofed over, with creeper across its mouth.
        b.Scenery("cave.roof", s.Far, new Vector3(FallsWest - 1f, CampY + 2.6f, GullyNorth - 0.2f), new Vector3(FallsEast + 1f, CampY + 3.3f, 68.2f), "rock_wet", 3f);
        b.Scenery("cave.mouth.liana", s.Far, new Vector3(FallsWest - 1.06f, 2.2f, GullyNorth), new Vector3(FallsWest - 1.02f, 5.7f, 68f), "liana", 3.5f);
    }

    /// <summary>
    /// Where the river kicks up mist (Gavin, 25 Dec 2026: "the river rapids would ideally look mistier,
    /// like water kicking up vs a texture for the breakers"): under each sheer fall, at the foot of each
    /// ledge, over the pool, and where the bed squeezes past the end of each spur.
    /// </summary>
    private static MistDef[] RiverMists(Site s)
    {
        // White as the last of the light has it.
        Vector3 warm = new(0.95f, 0.82f, 0.72f);
        List<MistDef> mists =
        [
            new MistDef(new Vector3(FallsWest - 1.1f, 0.1f, 70f)) { Wide = 4.6f, Rise = 3.6f, Puffs = 10, Seconds = 3.4f, Drift = new Vector2(-1.4f, 0f), Colour = warm },
            new MistDef(new Vector3(91.1f, 0.1f, GullySouth - 1f)) { Wide = 3.8f, Rise = 3.2f, Puffs = 8, Seconds = 3.2f, Drift = new Vector2(-0.6f, -0.8f), Colour = warm },
            new MistDef(new Vector3(91f, 0.1f, 74.6f)) { Wide = 7f, Rise = 2.2f, Puffs = 7, Seconds = 4.6f, Drift = new Vector2(-1.6f, 0f), Colour = warm },
            new MistDef(new Vector3(92.5f, 0.1f, 65f)) { Wide = 4.4f, Rise = 1.8f, Puffs = 4, Seconds = 4.2f, Drift = new Vector2(-1.2f, 0f), Colour = warm },
            new MistDef(new Vector3(DrainWest + 1f, CampY + 0.1f, GullyNorth + 0.8f)) { Wide = 1.8f, Rise = 1f, Puffs = 3, Seconds = 2.6f, Colour = warm },
        ];
        foreach ((float x0, float z0, float _, float z1) in Ledges)
        {
            mists.Add(new MistDef(new Vector3(x0 - 0.6f, s.Y(x0 - 0.6f, z0), (z0 + z1) / 2f)) { Wide = 3.2f, Rise = 1.9f, Puffs = 6, Seconds = 2.6f, Drift = new Vector2(-0.9f, 0f), Colour = warm });
        }

        foreach ((float x0, float z0, float x1, float z1) in Spurs)
        {
            // The rapid: the channel past the spur's end, at its downstream corner.
            bool north = z0 <= GullyNorth + 0.01f;
            float z = north ? (z1 + GullySouth) / 2f : (GullyNorth + z0) / 2f;
            mists.Add(new MistDef(new Vector3(x0 - 0.8f, s.Y(x0, z) + 0.05f, z)) { Wide = 3.4f, Rise = 1.2f, Puffs = 5, Seconds = 2.8f, Drift = new Vector2(-1.8f, 0f), Colour = warm });
        }

        return [.. mists];
    }

    /// <summary>The landing: a dugout drawn up at the water's edge, a paddle, a kit bag, and the palms it lies under.</summary>
    private static void BuildLanding(Site s)
    {
        s.Stand("landing.dugout", 15f, 66.4f, 20.4f, 67.5f, 0.5f, "wood_dark", 2f, 12f, 0.05f);
        s.Stand("landing.bag", 9.4f, 73f, 10.2f, 73.6f, 0.4f, "cloth_olive");
        s.Show("landing.paddle", 15.6f, 68.2f, 17.6f, 68.32f, 0.02f, 0.08f, "wood_dark", 1f, 12f);

        (float X, float Z, bool Palm)[] trees = [(4f, 65.6f, true), (11f, 64.4f, false), (21.6f, 64f, true), (5f, 83f, false), (13f, 86.6f, true), (22f, 84f, true), (3f, 77.6f, true), (25.6f, 88f, false)];
        for (int i = 0; i < trees.Length; i++)
        {
            Tree(s, $"landing.tree.{i + 1}", trees[i].X, trees[i].Z, trees[i].Palm ? 0.19f : 0.32f, 6f + Chance(i, 2, 81) * 3f, trees[i].Palm, 600 + i);
        }

        (float X, float Z)[] clumps = [(7.6f, 64.6f), (17f, 65f), (9f, 88f), (18f, 82f), (24.6f, 79.6f), (2.4f, 70f)];
        for (int i = 0; i < clumps.Length; i++)
        {
            Bush(s, $"landing.clump.{i + 1}", clumps[i].X, clumps[i].Z, 1.3f, 20f * i);
        }

        for (int i = 0; i < 6; i++)
        {
            Reeds(s, $"landing.reeds.{i + 1}", 14.6f + (i % 2) * 1.2f, 64f + i * 2.6f, 40 + i);
        }
    }
}
