using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a jungle and a camp: trees of two kinds with crowns that are not cubes, undergrowth to
// crouch behind, the lorry and the felled trunks outside the gate, cover along the north wall, and inside
// the palisade the tents, duckboards, fire and strongpoint. The river and its falls are in
// Jungle.River.cs. Trunks, rocks and undergrowth are solid and are cover; leaves are only looked at.
public static partial class Jungle
{
    /// <summary>How far apart trees are tried, in metres, the share of those places that get one, and the share of trees that are palms.</summary>
    public const float TreeGrid = 6.5f, TreeShare = 0.62f, PalmShare = 0.34f;

    /// <summary>Where the start is: on the landing, by the dugout.</summary>
    public static readonly Vector2 Start = new(8f, 72f);

    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;
        BuildTrees(s);
        BuildRiver(s);
        BuildApproach(s);
        BuildCampDressing(s);

        BuildEdges(s);

        Vector3 start = s.On(Start.X, Start.Y);
        b.Pad(StartPad, s.At(Start.X, Start.Y, StartPad), start, -80f);
        b.Pad(HalcyonRig.StartPad, s.At(Start.X, Start.Y, StartPad), start, -80f);
    }

    /// <summary>
    /// The land's own edge, wherever it can be walked up to (R29; Gavin: "the very edge of the jungle, the
    /// texture/wall have gaps in between and look weird": the forest behind the edge was a row of cut-out
    /// trunks with sky between them). Behind the edge wall there is now a mass of forest with nothing
    /// showing through it, as tall as the wall and half as much again whatever height the ground is at;
    /// ragged leaf above that at two depths; and in front of the wall a line of trees, clumps and rocks.
    /// </summary>
    private static void BuildEdges(Site s)
    {
        // Each stretch: where it runs, the height of the ground along it, and which way is out of the land.
        (string Id, float X0, float Z0, float X1, float Z1, float Ground, float OutX, float OutZ)[] stretches =
        [
            ("north.camp", ThicketEast - 2f, 0f, 171f, 0f, CampY, 0f, -1f), ("north.hill", 169f, 0f, LandX + 3f, 0f, HillY, 0f, -1f),
            ("east", LandX, -3f, LandX, GullySouth + 4f, HillY, 1f, 0f), ("west", 0f, 54f, 0f, LandZ + 3f, 0f, -1f, 0f),
            ("south", -3f, LandZ, LandingEast + 4f, LandZ, 0f, 0f, 1f),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float ground, float outX, float outZ) in stretches)
        {
            void Slab(string part, float back, float deep, float low, float top, string texture, float metres)
            {
                Vector3 a = new(x0 + outX * back, ground + low, z0 + outZ * back), c = new(x1 + outX * (back + deep), ground + top, z1 + outZ * (back + deep));
                s.Builder.Scenery($"edge.{id}.{part}", s.Far, Vector3.Min(a, c), Vector3.Max(a, c), texture, metres);
            }

            Slab("mass", 0.08f, 0.5f, -1.5f, WallTop + 3f, "undergrowth", 3f);
            Slab("leaf.near", 0.02f, 0.05f, WallTop - 1f, WallTop + 6.5f, "jungle_leaves", 5f);
            Slab("leaf.far", 2.2f, 0.05f, WallTop + 2f, WallTop + 11f, "jungle_leaves", 7f);
            Slab("dark", 2.6f, 0.3f, -1.5f, WallTop + 7f, "jungle_wall", 6f);
        }

        // The line in front of it: along the north road and the north of the hill, and down the hill's east side.
        int line = 0;
        for (float x = ThicketEast + 2.4f; x < LandX - 2f; x += 4.3f)
        {
            line++;
            EdgeGrowth(s, $"edge.line.{line}", x + Chance(line, 0, 101) * 1.4f, 1.1f + Chance(line, 1, 102) * 1.1f, line);
        }

        for (float z = 5f; z < GullySouth - 2f; z += 4.6f)
        {
            line++;
            EdgeGrowth(s, $"edge.line.{line}", LandX - 1.2f - Chance(line, 0, 101) * 1.1f, z + Chance(line, 1, 102) * 1.4f, line);
        }
    }

    /// <summary>One thing in the line that stands in front of the land's edge: a tree, a clump, or a rock with fern on it.</summary>
    private static void EdgeGrowth(Site s, string id, float x, float z, int seed)
    {
        switch (seed % 4)
        {
            case 0:
                Bush(s, id, x, z, 1.3f + Chance(seed, 2, 103) * 0.6f, 12f * seed);
                break;
            case 3:
                if (s.Stand(id, x - 0.8f, z - 0.6f, x + 0.8f, z + 0.6f, 1.1f + Chance(seed, 3, 104) * 0.9f, "rock_wet", 1.5f))
                {
                    float foot = s.Y(x, z);
                    s.Builder.Scenery(id + ".fern", s.Away(x, z), new Vector3(x - 1f, foot + 0.8f, z - 0.02f), new Vector3(x + 1f, foot + 2.8f, z + 0.02f), "fern", 2f, 35f * seed);
                }

                break;
            default:
                bool palm = Chance(seed, 4, 105) < 0.45f;
                Tree(s, id, x, z, palm ? 0.19f : 0.3f, 6f + Chance(seed, 5, 106) * 3.4f, palm, 800 + seed);
                break;
        }
    }

    /// <summary>A number from 0 to 1 that depends only on a place: the level is the same every time it is built.</summary>
    private static float Chance(int i, int j, int salt)
    {
        uint hash = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(salt * 83492791);
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        return (hash & 0xFFFFFF) / 16777216f;
    }

    /// <summary>Whether a tree or a bush may stand at a place: not in the water, the camp, the track, or on anyone's beat.</summary>
    private static bool Wooded(float x, float z)
    {
        Vector2 at = new(x, z);
        bool onTrack = x <= CampWest + 2f && z > GateNorth - 2f && z < GateSouth + 2f;
        bool camp = x > CampWest - 3f && x < CampEast + 3f && z > CampNorth - 1f && z < CampSouth + 1f;
        bool river = z > 54f && z < 80f;
        bool landing = x < LandingEast && z > 54f;
        bool eastSide = x > CampEast && x < 172f;
        bool mast = Vector2.Distance(at, Mast) < 6f || (x > 182f && x < 192f && z > 20f && z < 48f);
        bool commandos = x > ThicketEast && x < 110f && z > 8f;

        // The north road is planted by hand (BuildEdges, BuildApproach): its edge row, and cover along it.
        bool northRoad = x > ThicketEast && z < CampNorth;
        bool thicket = x < ThicketEast + 0.8f;
        return !(onTrack || camp || river || landing || eastSide || mast || commandos || northRoad || thicket);
    }

    private static void BuildTrees(Site s)
    {
        int trees = 0, bushes = 0;
        for (int i = 0; i * TreeGrid < LandX - 4f; i++)
        {
            for (int j = 0; j * TreeGrid < 56f; j++)
            {
                float x = 3f + i * TreeGrid + Chance(i, j, 1) * 3.4f, z = 2.5f + j * TreeGrid + Chance(i, j, 2) * 3.4f;
                if (!Wooded(x, z))
                {
                    continue;
                }

                if (Chance(i, j, 3) < TreeShare)
                {
                    bool palm = Chance(i, j, 14) < PalmShare;
                    float half = palm ? 0.17f + Chance(i, j, 4) * 0.06f : 0.26f + Chance(i, j, 4) * 0.2f;
                    float height = palm ? 6.4f + Chance(i, j, 5) * 3.4f : 5.4f + Chance(i, j, 5) * 3.2f;
                    trees += Tree(s, $"tree.{trees + 1}", x, z, half, height, palm, trees + 1) ? 1 : 0;
                }
                else if (Chance(i, j, 10) < 0.7f)
                {
                    bushes += Bush(s, $"bush.{bushes + 1}", x, z, 1.1f + Chance(i, j, 11) * 1.1f, Chance(i, j, 12) * 40f) ? 1 : 0;
                }
            }
        }
    }

    /// <summary>Stands a tree: a trunk that is cover, and a crown over it. False if there was no ground for it.</summary>
    private static bool Tree(Site s, string id, float x, float z, float half, float height, bool palm, int seed)
    {
        if (!s.Stand(id + ".trunk", x - half, z - half, x + half, z + half, height, "bark", 0.9f, sunk: 0.4f))
        {
            return false;
        }

        float foot = s.Y(x, z);
        Crown(s, id, x, z, foot + height, palm, seed);

        // Ferns at the foot: walked through.
        string away = s.Away(x, z);
        s.Builder.Scenery($"{id}.fern.a", away, new Vector3(x - 0.9f, foot, z + half + 0.2f), new Vector3(x + 0.9f, foot + 1.8f, z + half + 0.24f), "fern", 1.8f, 31f * seed);
        s.Builder.Scenery($"{id}.fern.b", away, new Vector3(x + half + 0.2f, foot, z - 0.8f), new Vector3(x + half + 0.24f, foot + 1.6f, z + 0.8f), "fern", 1.6f, 12f * seed);
        return true;
    }

    /// <summary>
    /// A crown at a trunk's head. A palm's is fronds on three crossed planes; a broadleaf's is three
    /// shelves of leaf, each smaller than the one under it and turned against it, with creeper hanging
    /// from the lowest. (R29: two stacked squares read as "leafy cubes".)
    /// </summary>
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

        float wide = 3.1f + Chance(seed, 2, 21) * 1.1f;
        (float Spread, float Low, float Thick)[] shelves = [(wide, -1.9f, 0.9f), (wide * 0.72f, -1.1f, 1.3f), (wide * 0.42f, 0.1f, 1.4f)];
        for (int shelf = 0; shelf < shelves.Length; shelf++)
        {
            (float spread, float low, float thick) = shelves[shelf];
            b.Scenery($"{id}.crown.{shelf + 1}", away, new Vector3(x - spread, head + low, z - spread), new Vector3(x + spread, head + low + thick, z + spread), "jungle_leaves", 2.4f, 17f * seed + shelf * 37f);
        }

        if (Chance(seed, 3, 22) > 0.4f)
        {
            b.Scenery($"{id}.liana", away, new Vector3(x - 1.8f, head - 5.4f, z - wide * 0.6f), new Vector3(x + 1.8f, head - 1.8f, z - wide * 0.6f + 0.04f), "liana", 3.6f, 29f * seed);
        }
    }

    /// <summary>A clump of undergrowth, chest-high to someone crouched, with fern standing out of it. False if there was no ground for it.</summary>
    private static bool Bush(Site s, string id, float x, float z, float wide, float yaw)
    {
        if (!s.Stand(id, x - wide / 2f, z - wide / 2f, x + wide / 2f, z + wide / 2f, 1.05f, "undergrowth", 1.4f, yaw, 0.1f))
        {
            return false;
        }

        float foot = s.Y(x, z);
        string away = s.Away(x, z);
        s.Builder.Scenery(id + ".fern.a", away, new Vector3(x - 1f, foot + 0.2f, z - 0.02f), new Vector3(x + 1f, foot + 2.2f, z + 0.02f), "fern", 2f, yaw + 20f);
        s.Builder.Scenery(id + ".fern.b", away, new Vector3(x - 1f, foot + 0.2f, z - 0.02f), new Vector3(x + 1f, foot + 2.2f, z + 0.02f), "fern", 2f, yaw + 110f);
        return true;
    }

    /// <summary>
    /// Outside the gate and along the north wall: the lorry that stands across the track, the felled
    /// trunks where the forest shuts it, and rocks and logs to fight from on the road round the camp.
    /// </summary>
    private static void BuildApproach(Site s)
    {
        LevelBuilder b = s.Builder;

        // The lorry, nose to the forest and tail to the gate: something between you and the towers, and
        // where the manifest is.
        s.Stand("lorry.cab", 102.3f, 29.5f, 103.9f, 31.7f, 1.9f, "metal_panel", 2f);
        s.Stand("lorry.body", 103.9f, 29.4f, 107.4f, 31.8f, 2.3f, "cloth_olive", 2f);
        s.Stand("lorry.crate", 108.7f, 32.4f, 109.7f, 33.4f, 0.9f, "crate_wood");
        b.Item(Manifest, s.At(109.2f, 31.9f, Manifest), s.On(109.2f, 31.9f, 0.05f), ItemKind.Quest);

        // Its wheels and its windscreen, so it is a lorry and not a green box: looked at.
        foreach ((float x, int n) in ((float, int)[])[(102.6f, 1), (104.6f, 2), (106.2f, 3)])
        {
            b.Scenery($"lorry.tyre.{n}.north", s.Far, new Vector3(x, CampY, 29.22f), new Vector3(x + 0.9f, CampY + 0.9f, 29.42f), "tyre", 0.9f);
            b.Scenery($"lorry.tyre.{n}.south", s.Far, new Vector3(x, CampY, 31.78f), new Vector3(x + 0.9f, CampY + 0.9f, 31.98f), "tyre", 0.9f);
        }

        b.Scenery("lorry.windscreen", s.Far, new Vector3(102.24f, CampY + 1.1f, 29.7f), new Vector3(102.34f, CampY + 1.75f, 31.5f), "window_dark", 1.7f);
        b.Scenery("lorry.tilt", s.Far, new Vector3(103.8f, CampY + 2.3f, 29.33f), new Vector3(107.5f, CampY + 2.5f, 31.87f), "cloth_olive", 2f);

        // The forest leans out over the track where it ends, and creeper hangs from it.
        b.Scenery("approach.canopy.a", s.Far, new Vector3(ThicketEast - 4f, CampY + 5.6f, 22f), new Vector3(ThicketEast + 7.5f, CampY + 6.2f, 41f), "jungle_leaves", 3.4f, 6f);
        b.Scenery("approach.canopy.b", s.Far, new Vector3(ThicketEast - 3f, CampY + 7.4f, 8f), new Vector3(ThicketEast + 5f, CampY + 8f, 26f), "jungle_leaves", 3.4f, -5f);
        b.Scenery("approach.canopy.c", s.Far, new Vector3(ThicketEast - 3f, CampY + 6.8f, 38f), new Vector3(ThicketEast + 6f, CampY + 7.4f, 54f), "jungle_leaves", 3.4f, 4f);
        s.Show("approach.liana.a", ThicketEast + 5f, 25f, ThicketEast + 5.04f, 28.6f, 0f, 5.8f, "liana", 5.8f);
        s.Show("approach.liana.b", ThicketEast + 3f, 34.6f, ThicketEast + 3.04f, 38.2f, 0f, 6f, "liana", 6f);

        // Clumps against the foot of the palisade, outside.
        float[] feet = [10.4f, 15.6f, 21f, 25.6f, 36.6f, 42f, 48f];
        for (int i = 0; i < feet.Length; i++)
        {
            Bush(s, $"palisade.clump.{i + 1}", CampWest - 1f, feet[i], 1.2f, 0f);
        }

        // Where the forest closes over the track: trunks felled across it, and undergrowth grown over them.
        s.Stand("thicket.trunk.1", ThicketEast + 0.1f, 28.2f, ThicketEast + 0.9f, 33.8f, 0.8f, "bark", 1f);
        s.Stand("thicket.trunk.2", ThicketEast + 1f, 28.6f, ThicketEast + 1.7f, 33.6f, 0.7f, "bark", 1f);
        s.Show("thicket.fern.1", ThicketEast + 0.2f, 28f, ThicketEast + 0.24f, 30.4f, 0.6f, 3f, "fern", 2.4f);
        s.Show("thicket.fern.2", ThicketEast + 0.2f, 31.6f, ThicketEast + 0.24f, 34f, 0.6f, 3f, "fern", 2.4f);
        for (int i = 0; i < 9; i++)
        {
            float z = 2f + i * 6f;
            s.Show($"thicket.liana.{i + 1}", ThicketEast + 0.04f, z, ThicketEast + 0.08f, z + 4f, 0.5f, 4.5f, "liana", 4f);
        }

        // The forest's face: trees standing out in front of it, and more behind them on its top, so it
        // is a wood's edge and not a green wall.
        for (int i = 0; i < 11; i++)
        {
            float z = 2.6f + i * 5.2f + Chance(i, 4, 91) * 1.6f, top = CampY + WallTop;
            if (z < GateNorth - 1.5f || z > GateSouth + 1.5f)
            {
                Tree(s, $"face.tree.{i + 1}", ThicketEast + 1.2f + Chance(i, 5, 92) * 1.2f, z, 0.3f, 6f + Chance(i, 6, 93) * 3f, Chance(i, 7, 94) < 0.4f, 700 + i);
            }

            for (int row = 0; row < 2; row++)
            {
                float x = ThicketEast - 1.6f - row * 4.4f - Chance(i, 8 + row, 95) * 2f, height = 3.4f + Chance(i, 10 + row, 96) * 3.6f;
                string id = $"face.back.{i + 1}.{row + 1}";
                b.Scenery(id + ".trunk", s.Far, new Vector3(x - 0.26f, top - 0.2f, z + row * 2.4f - 0.26f), new Vector3(x + 0.26f, top + height, z + row * 2.4f + 0.26f), "bark", 0.9f);
                Crown(s, id, x, z + row * 2.4f, top + height, (i + row) % 3 == 0, 720 + i * 2 + row);
            }
        }

        // A lantern on a post by the lorry: the one light outside the wall that is not a tower's.
        if (s.Stand("approach.lantern.post", 108.54f, 25.34f, 108.66f, 25.46f, 2.3f, "wood_dark"))
        {
            b.BareLamp("approach.lantern", s.At(108.9f, 25.4f, "approach.lantern"), s.On(108.9f, 25.4f, 2.2f), WarmLamp, 8f);
            s.Show("approach.lantern.case", 108.64f, 25.3f, 108.9f, 25.5f, 2.05f, 2.35f, "lamp_glow", 0.3f);
        }

        // The road round the north wall: rocks, logs and clumps to go from one to the next.
        (float X, float Z, float Long, float Deep, float High, string Texture, float Yaw)[] cover =
        [
            (116f, 1.6f, 1.8f, 1.4f, 1.2f, "rock_wet", 0f), (124.4f, 6.2f, 3.6f, 0.7f, 0.7f, "bark", 14f), (130f, 2f, 1.6f, 1.5f, 1.4f, "rock_wet", 0f),
            (139f, 5.6f, 1.4f, 1.2f, 1.1f, "undergrowth", 20f), (145f, 1.8f, 3.8f, 0.7f, 0.7f, "bark", -12f), (151.6f, 6f, 1.7f, 1.3f, 1.3f, "rock_wet", 0f),
            (158.6f, 2.4f, 1.5f, 1.4f, 1.1f, "undergrowth", 35f), (166f, 7f, 1.8f, 1.5f, 1.5f, "rock_wet", 0f), (104f, 3f, 1.7f, 1.5f, 1.3f, "rock_wet", 0f),
            (103.4f, 10f, 1.4f, 1.3f, 1.1f, "undergrowth", 15f), (109.4f, 13f, 1.6f, 1.3f, 1.2f, "rock_wet", 0f), (103.6f, 18f, 3.4f, 0.7f, 0.7f, "bark", 78f),
            (166.6f, 18f, 1.6f, 1.4f, 1.3f, "rock_wet", 0f), (162.8f, 24f, 1.4f, 1.2f, 1.1f, "undergrowth", 25f), (169f, 42f, 1.8f, 1.5f, 1.4f, "rock_wet", 0f),
            (169.4f, 52f, 3.4f, 0.7f, 0.7f, "bark", 60f),
        ];
        for (int i = 0; i < cover.Length; i++)
        {
            (float x, float z, float along, float deep, float high, string texture, float yaw) = cover[i];
            if (s.Stand($"road.cover.{i + 1}", x, z, x + along, z + deep, high, texture, 1.4f, yaw) && texture != "bark")
            {
                float foot = s.Y(x, z);
                b.Scenery($"road.cover.{i + 1}.fern", s.Away(x, z), new Vector3(x - 0.2f, foot + 0.1f, z + deep / 2f), new Vector3(x + along + 0.2f, foot + along + 0.5f, z + deep / 2f + 0.04f), "fern", along + 0.4f, 30f * i);
            }
        }

        // Palms that lean out over the palisade from outside, so its top is not a ruled line against the sky.
        (float X, float Z)[] palms = [(110.6f, 11f), (110.4f, 18.6f), (110.6f, 40f), (110.2f, 47f), (120f, 6.4f), (137f, 6.6f), (149f, 6.4f), (162.2f, 16f), (162f, 38f), (162.4f, 47f)];
        for (int i = 0; i < palms.Length; i++)
        {
            Tree(s, $"wall.palm.{i + 1}", palms[i].X, palms[i].Z, 0.19f, 7.6f + Chance(i, 0, 31) * 2.4f, palm: true, 200 + i);
        }
    }

    /// <summary>Inside the palisade: tents, duckboards over the mud, a fire, stores, palms, the strongpoint at the gap in the inner wall, lanterns.</summary>
    private static void BuildCampDressing(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Stand("camp.flagpole", 136f, 31.4f, 136.16f, 31.56f, 7f, "metal_panel");
        s.Show("camp.flag", 136.16f, 31.44f, 137.5f, 31.5f, 6f, 6.9f, "flag_garrison", 1.3f);

        // Lanterns on posts: the gate, the command hut's door, the parade ground's far side, the cages.
        (float X, float Z)[] lanterns = [(116.5f, 30.9f), (121.4f, 21.6f), (146f, 30.5f), (144.6f, 46.8f), (136f, 22f)];
        for (int i = 0; i < lanterns.Length; i++)
        {
            (float x, float z) = lanterns[i];
            if (s.Stand($"camp.lantern.{i + 1}.post", x - 0.06f, z - 0.06f, x + 0.06f, z + 0.06f, 2.3f, "wood_dark"))
            {
                b.BareLamp($"camp.lantern.{i + 1}", s.At(x, z, "lantern"), s.On(x + 0.3f, z, 2.2f), WarmLamp, 10f);
                s.Show($"camp.lantern.{i + 1}.case", x + 0.06f, z - 0.1f, x + 0.3f, z + 0.1f, 2.05f, 2.35f, "lamp_glow", 0.3f);
            }
        }

        // Cover: crates by the generator, across the parade ground, by the guns.
        (string Id, float X, float Z, float Size)[] crates =
        [
            ("south.a", 134f, 51.2f, 1.1f), ("south.b", 129.4f, 51.6f, 1f), ("parade.a", 127f, 30f, 1.2f), ("parade.b", 127.4f, 34.4f, 1f), ("parade.c", 140f, 36f, 1.2f),
            ("parade.d", 139.6f, 26f, 1.1f), ("east.a", 148f, 23.4f, 1.1f), ("command.a", 130.4f, 21.6f, 1f), ("gate.a", 120.4f, 36.4f, 1.1f), ("gate.b", 120.6f, 25f, 1f),
        ];
        foreach ((string id, float x, float z, float size) in crates)
        {
            string room = s.Yard.Holding(x - 0.2f, z - 0.2f, x + size + 0.2f, z + size + 0.2f);
            if (room.Length > 0)
            {
                b.Crate($"camp.crate.{id}", room, new Vector3(x, CampY, z), new Vector3(x + size, CampY + size, z + size), 12f + 9f * id.Length);
            }
            else
            {
                s.Trouble.Add($"The crate '{id}' at ({x}, {z}) is not on one piece of ground.");
            }
        }

        // The strongpoint (R29): sandbags either side of the gap in the inner wall, on its east side. The
        // east half of the camp is taken through here or not at all.
        s.Stand("strongpoint.north", InnerWall + 3f, InnerGapNorth - 2.6f, InnerWall + 3.6f, InnerGapNorth - 0.1f, 1f, "sandbags");
        s.Stand("strongpoint.south", InnerWall + 3f, InnerGapSouth + 0.1f, InnerWall + 3.6f, InnerGapSouth + 1.6f, 1f, "sandbags");
        s.Stand("strongpoint.north.wing", InnerWall + 3.6f, InnerGapNorth - 2.6f, InnerWall + 5.2f, InnerGapNorth - 2f, 1f, "sandbags");
        s.Stand("strongpoint.south.wing", InnerWall + 3.6f, InnerGapSouth + 1f, InnerWall + 5.2f, InnerGapSouth + 1.6f, 1f, "sandbags");

        // Tents between the gun pits, a ridge and two slopes apiece: looked at over a solid foot.
        foreach ((string id, float x) in ((string, float)[])[("a", 141.2f), ("b", 147.4f)])
        {
            if (s.Stand($"tent.{id}", x, 12.2f, x + 3.2f, 16.4f, 1.2f, "cloth_olive", 2f))
            {
                b.Scenery($"tent.{id}.roof.west", s.Far, new Vector3(x - 0.1f, CampY + 1.15f, 12f), new Vector3(x + 1.95f, CampY + 1.3f, 16.6f), "cloth_olive", 2f);
                b.Scenery($"tent.{id}.roof.east", s.Far, new Vector3(x + 1.25f, CampY + 1.15f, 12f), new Vector3(x + 3.3f, CampY + 1.3f, 16.6f), "cloth_olive", 2f);
                b.Scenery($"tent.{id}.ridge", s.Far, new Vector3(x + 0.9f, CampY + 1.3f, 12f), new Vector3(x + 2.3f, CampY + 1.75f, 16.6f), "cloth_olive", 2f);
                b.Scenery($"tent.{id}.pole", s.Far, new Vector3(x + 1.56f, CampY, 11.86f), new Vector3(x + 1.64f, CampY + 2.1f, 11.94f), "wood_dark", 1f);
            }
        }

        // Duckboards over the mud: from the gate to the gap, on to the bunkhouse, and up to the command hut.
        s.Show("duckboard.gate", 113.2f, 30.5f, 131.4f, 31.5f, 0.02f, 0.07f, "floor_planks", 1f);
        s.Show("duckboard.east", 133f, 30.5f, 146f, 31.5f, 0.02f, 0.07f, "floor_planks", 1f);
        s.Show("duckboard.command", 122.5f, 20.6f, 123.5f, 30.5f, 0.02f, 0.07f, "floor_planks", 1f);
        s.Show("duckboard.cages", 150.5f, 31.5f, 151.5f, 46f, 0.02f, 0.07f, "floor_planks", 1f);

        // A fire with logs to sit on, a wood pile, a water tank on a stand, a washing line.
        s.Stand("fire.stones", 139f, 46.6f, 140.1f, 47.7f, 0.3f, "rock_wet", 1f);
        s.Show("fire.glow", 139.25f, 46.85f, 139.85f, 47.45f, 0.3f, 0.42f, "flame_glow", 0.6f);
        b.BareLamp("fire.light", s.At(139.5f, 47.1f, "fire.light"), s.On(139.5f, 47.1f, 0.8f), new Vector3(1.4f, 0.75f, 0.3f), 7f);
        s.Stand("fire.log.a", 137.4f, 46.2f, 138f, 48.2f, 0.45f, "bark", 1f);
        s.Stand("fire.log.b", 138.8f, 48.6f, 140.6f, 49.2f, 0.45f, "bark", 1f);
        s.Stand("wood.pile", 113f, 12f, 114.4f, 16f, 1.3f, "bark", 0.8f);
        s.Stand("water.tank", 124.6f, 50.6f, 126.4f, 52.4f, 2.2f, "hull_rust", 1.8f);
        s.Show("wash.line", 126f, 45f, 131.4f, 45.04f, 1.9f, 1.93f, "gun_black", 1f);
        s.Show("wash.shirt.a", 127f, 45f, 127.7f, 45.04f, 1.1f, 1.9f, "cloth_khaki", 1f);
        s.Show("wash.shirt.b", 129f, 45f, 129.8f, 45.04f, 1.2f, 1.9f, "cloth_olive", 1f);
        s.Stand("wash.post.a", 125.9f, 44.96f, 126f, 45.08f, 2f, "wood_dark");
        s.Stand("wash.post.b", 131.4f, 44.96f, 131.5f, 45.08f, 2f, "wood_dark");

        // Palms inside the wall, and clumps at its foot: the camp was cut out of the forest, not laid on a floor.
        (float X, float Z)[] palms = [(114f, 10.4f), (130.4f, 10f), (158.6f, 10.6f), (158.4f, 33.6f), (114.2f, 52f), (140.6f, 52.4f), (134.6f, 41f)];
        for (int i = 0; i < palms.Length; i++)
        {
            Tree(s, $"camp.palm.{i + 1}", palms[i].X, palms[i].Z, 0.19f, 7f + Chance(i, 1, 32) * 2.6f, palm: true, 300 + i);
        }

        (float X, float Z)[] clumps = [(113.4f, 18f), (113.4f, 41.6f), (130.6f, 14f), (133.6f, 13.6f), (133.6f, 52f), (158.6f, 22.4f), (140f, 9.8f), (155f, 9.8f)];
        for (int i = 0; i < clumps.Length; i++)
        {
            Bush(s, $"camp.clump.{i + 1}", clumps[i].X, clumps[i].Z, 1.2f, 15f * i);
        }

        // Fuel outside the generator shed: a careless place to have left it.
        foreach ((float x, float z) in ((float, float)[])[(123.4f, 44.6f), (124.4f, 44.8f)])
        {
            string room = s.Yard.Holding(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f);
            if (room.Length > 0)
            {
                b.Drum($"camp.drum.{x}", room, new Vector3(x, CampY, z));
            }
        }

        // The cages: a tarpaulin roof over them on poles, and straw.
        s.Show("cages.roof", BunkBox.X0 - Wall, 46f, CampEast, CampSouth, 2.6f, 2.68f, "cloth_olive", 3f);
        s.Stand("cages.pallet", 155.4f, 51.6f, 157.6f, 53.4f, 0.25f, "floor_planks", 1f);

        // Power lines from the shed to the towers: looked at.
        b.Scenery("power.line.north", s.Far, new Vector3(115.3f, CampY + WallTop + 0.3f, 24f), new Vector3(115.36f, CampY + WallTop + 0.36f, 44f), "gun_black", 1f);
        b.Scenery("power.line.south", s.Far, new Vector3(115.3f, CampY + WallTop + 0.3f, 38.4f), new Vector3(118.8f, CampY + WallTop + 0.36f, 38.46f), "gun_black", 1f);

        // Camouflage nets over the gun pits, on poles: looked at.
        foreach ((string id, Vector2 at) in ((string, Vector2)[])[("west", GunWest), ("east", GunEast)])
        {
            b.Scenery($"gun.net.{id}", s.Far, new Vector3(at.X - 2.6f, CampY + 3.6f, at.Y - 2.6f), new Vector3(at.X + 2.6f, CampY + 3.66f, at.Y + 2.2f), "camo_net", 2.6f);
            foreach ((float dx, float dz) in ((float, float)[])[(-2.5f, -2.5f), (2.5f, -2.5f), (-2.5f, 2.1f), (2.5f, 2.1f)])
            {
                b.Scenery($"gun.net.{id}.pole.{dx}.{dz}", s.Far, new Vector3(at.X + dx - 0.05f, CampY, at.Y + dz - 0.05f), new Vector3(at.X + dx + 0.05f, CampY + 3.6f, at.Y + dz + 0.05f), "wood_dark", 1f);
            }
        }
    }
}
