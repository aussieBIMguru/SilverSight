using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a jungle and a camp: trees with a canopy over them, undergrowth to crouch behind, ferns
// and vines, the falls, the log bridge, the checkpoint and its lorry, the landing's dugout, lanterns,
// crates, and the wall of forest round the edge. Trunks and undergrowth are solid and are cover; leaves
// are only looked at, and are in nobody's way.
public static partial class Jungle
{
    /// <summary>How far apart trees are tried, in metres, and the share of those places that get one.</summary>
    public const float TreeGrid = 6.5f, TreeShare = 0.62f;

    /// <summary>Where the start is: on the landing, by the dugout.</summary>
    public static readonly Vector2 Start = new(8f, 72f);

    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;
        BuildTrees(s);
        BuildRiver(s);
        BuildTrack(s);
        BuildCampDressing(s);

        // The forest's wall beyond the land, in two heights of cut-out crowns behind the dark of its edge.
        const float low = 3.5f, top = 17f;
        b.Scenery("forest.north", s.Far, new Vector3(-6f, low, -0.7f), new Vector3(LandX + 6f, top + HillY, -0.5f), "jungle_canopy", top - low);
        b.Scenery("forest.south", s.Far, new Vector3(-6f, low, LandZ + 0.5f), new Vector3(LandX + 6f, top + HillY, LandZ + 0.7f), "jungle_canopy", top - low);
        b.Scenery("forest.west", s.Far, new Vector3(-0.7f, low, -6f), new Vector3(-0.5f, top, LandZ + 6f), "jungle_canopy", top - low);
        b.Scenery("forest.east", s.Far, new Vector3(LandX + 0.5f, low + HillY, -6f), new Vector3(LandX + 0.7f, top + HillY, LandZ + 6f), "jungle_canopy", top - low);

        // Crowns over the rock banks, so the gullies are roofed with green and not with sky.
        for (int i = 0; i < 12; i++)
        {
            float x = 34f + i * 13.5f, y = s.Y(x, 59f) + WallTop;
            b.Scenery($"bank.crown.north.{i + 1}", s.Far, new Vector3(x - 4f, y - 0.3f, 56.5f), new Vector3(x + 4f, y + 3.2f, GullyNorth + 0.05f), "jungle_leaves", 3f, 9f * i);
            b.Scenery($"bank.crown.south.{i + 1}", s.Far, new Vector3(x - 1f, y - 0.3f, GullySouth - 0.05f), new Vector3(x + 7f, y + 3.6f, 84f), "jungle_leaves", 3f, 14f * i);
        }

        Vector3 start = s.On(Start.X, Start.Y);
        b.Pad(StartPad, s.At(Start.X, Start.Y, StartPad), start, -80f);
        b.Pad(HalcyonRig.StartPad, s.At(Start.X, Start.Y, StartPad), start, -80f);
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

    /// <summary>Whether a tree, a bush or a crate may stand at a place: not in the water, the camp, the track, or on anyone's beat.</summary>
    private static bool Wooded(float x, float z)
    {
        Vector2 at = new(x, z);
        bool onTrack = x <= CampWest + 2f && z > GateNorth - 2f && z < GateSouth + 2f;
        bool camp = x > CampWest - 3f && x < CampEast + 3f && z > CampNorth - 1f && z < CampSouth + 1f;
        bool river = z > 54f && z < 80f;
        bool landing = x < LandingEast && z > 54f;
        bool hillPath = x > 162f && x < 172f && z > 28f;
        bool mast = Vector2.Distance(at, Mast) < 6f || (x > 182f && x < 192f && z > 20f && z < 48f);
        bool commandos = x > 102f && x < 109f;
        return !(onTrack || camp || river || landing || hillPath || mast || commandos);
    }

    private static void BuildTrees(Site s)
    {
        LevelBuilder b = s.Builder;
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
                    float half = 0.24f + Chance(i, j, 4) * 0.16f, height = 5.2f + Chance(i, j, 5) * 2.6f;
                    string id = $"tree.{++trees}";
                    if (!s.Stand(id + ".trunk", x - half, z - half, x + half, z + half, height, "bark", 0.9f, sunk: 0.4f))
                    {
                        trees--;
                        continue;
                    }

                    // The crown: two tiers turned against each other, and a skirt of vine down one side.
                    float foot = s.Y(x, z);
                    for (int tier = 0; tier < 2; tier++)
                    {
                        float spread = 2.9f - tier * 0.9f + Chance(i, j, 6 + tier) * 0.8f, low = foot + height - 1.6f + tier * 1.7f;
                        b.Scenery($"{id}.crown.{tier + 1}", s.Away(x, z), new Vector3(x - spread, low, z - spread), new Vector3(x + spread, low + 2.2f, z + spread), "jungle_leaves", 2.2f, 17f * trees + tier * 41f);
                    }

                    if (Chance(i, j, 9) > 0.55f)
                    {
                        b.Scenery($"{id}.vine", s.Away(x, z), new Vector3(x - half - 0.04f, foot + 1.2f, z - 0.5f), new Vector3(x - half - 0.02f, foot + height - 1.2f, z + 0.5f), "vine", 1f, 23f * trees);
                    }

                    // Ferns at the foot: walked through.
                    b.Scenery($"{id}.fern.a", s.Away(x, z), new Vector3(x - 0.95f, foot, z + half + 0.2f), new Vector3(x + 0.95f, foot + 0.95f, z + half + 0.24f), "fern", 1.9f, 31f * trees);
                    b.Scenery($"{id}.fern.b", s.Away(x, z), new Vector3(x + half + 0.2f, foot, z - 0.95f), new Vector3(x + half + 0.24f, foot + 0.85f, z + 0.95f), "fern", 1.9f, 12f * trees);
                }
                else if (Chance(i, j, 10) < 0.7f)
                {
                    // Undergrowth: a clump chest-high to someone crouched.
                    float wide = 1f + Chance(i, j, 11) * 0.9f;
                    if (s.Stand($"bush.{++bushes}", x - wide / 2f, z - wide / 2f, x + wide / 2f, z + wide / 2f, 1.15f, "undergrowth", 1.2f, Chance(i, j, 12) * 40f, 0.1f))
                    {
                        b.Scenery($"bush.{bushes}.fern", s.Away(x, z), new Vector3(x - 1.1f, s.Y(x, z), z - 0.02f), new Vector3(x + 1.1f, s.Y(x, z) + 1.5f, z + 0.02f), "fern", 2.2f, Chance(i, j, 13) * 90f);
                    }
                    else
                    {
                        bushes--;
                    }
                }
            }
        }
    }

    /// <summary>The river: boulders and roots in its bed, the dugout, the falls, the cave's roof, the log bridge, the drain.</summary>
    private static void BuildRiver(Site s)
    {
        LevelBuilder b = s.Builder;

        // Boulders and root tangles in the bed, off the men's line down its middle: somewhere to be when one comes.
        (float X, float Z, float Size)[] boulders =
        [
            (33f, 64.5f, 1.6f), (44f, 75f, 1.9f), (55f, 64.4f, 1.5f), (63f, 75.6f, 1.7f), (72f, 64.6f, 1.8f), (81f, 75.4f, 1.6f),
            (108f, 64.6f, 1.7f), (116f, 75.6f, 1.6f), (126f, 75.4f, 1.9f), (136f, 64.4f, 1.6f), (146f, 75.6f, 1.7f), (154f, 64.6f, 1.8f),
        ];
        for (int i = 0; i < boulders.Length; i++)
        {
            (float x, float z, float size) = boulders[i];
            s.Stand($"river.boulder.{i + 1}", x, z, x + size, z + size * 0.8f, 1.05f + (i % 3) * 0.2f, "rock_wet", 1.6f, 11f * i);
        }

        for (int i = 0; i < 9; i++)
        {
            // Roots down the north bank, and reeds along the south: looked at.
            float x = 31f + i * 14.6f;
            s.Show($"river.roots.{i + 1}", x, GullyNorth + 0.03f, x + 3.2f, GullyNorth + 0.07f, 0f, 3.4f, "vine", 3.2f);
            s.Show($"river.reeds.{i + 1}", x + 6f, GullySouth - 0.5f, x + 9f, GullySouth - 0.46f, 0f, 1.3f, "fern", 3f);
        }

        // The landing: a dugout drawn up at the water's edge, a paddle, a kit bag.
        s.Stand("landing.dugout", 15f, 69f, 20.4f, 70.1f, 0.5f, "wood_dark", 2f, 12f, 0.05f);
        s.Stand("landing.bag", 9.4f, 73f, 10.2f, 73.6f, 0.4f, "cloth_olive");
        s.Show("landing.paddle", 15.6f, 70.4f, 17.6f, 70.52f, 0.02f, 0.08f, "wood_dark", 1f, 12f);

        // The falls, south of the rock: three steps of white water across the bed, and a curtain of it at
        // the top. The cave, north of the rock, is roofed over and dark.
        for (int step = 0; step < 3; step++)
        {
            float x = FallsWest + 3f + step * 4f;
            s.Show($"falls.step.{step + 1}", x, 72.1f, x + 0.12f, GullySouth - 0.1f, 0f, 0.75f, "waterfall", 1.5f);
        }

        b.Scenery("falls.curtain", s.Far, new Vector3(FallsEast - 0.3f, CampY - 0.4f, 72.1f), new Vector3(FallsEast - 0.18f, CampY + 1.5f, GullySouth - 0.1f), "waterfall", 1.9f);
        b.Scenery("cave.roof", s.Far, new Vector3(FallsWest - 1f, CampY + 2.6f, GullyNorth - 0.2f), new Vector3(FallsEast + 1f, CampY + 3.3f, 68.2f), "rock_wet", 3f);

        // The log bridge that carries a path over the lower gully, overhead: three trunks and a rail.
        for (int log = 0; log < 3; log++)
        {
            b.Scenery($"bridge.log.{log + 1}", s.Far, new Vector3(46.6f + log * 0.95f, WallTop, 55.6f), new Vector3(47.4f + log * 0.95f, WallTop + 0.5f, GullySouth + 0.6f), "bark", 1f);
        }

        b.Scenery("bridge.rail", s.Far, new Vector3(46.5f, WallTop + 1.3f, 55.6f), new Vector3(46.6f, WallTop + 1.4f, GullySouth + 0.6f), "wood_dark", 1f);
        b.Scenery("bridge.post", s.Far, new Vector3(46.5f, WallTop + 0.5f, 55.6f), new Vector3(46.6f, WallTop + 1.3f, 55.7f), "wood_dark", 1f);

        // The drain: the camp's water pipe along the upper bed, and the grating that was over the hole, leant aside.
        s.Show("drain.pipe", 112f, GullyNorth + 0.25f, DrainWest, GullyNorth + 0.6f, 0f, 0.35f, "pipes", 1f);
        s.Stand("drain.grating", DrainEast + 0.5f, GullyNorth + 0.2f, DrainEast + 1.8f, GullyNorth + 0.34f, 1.5f, "grating");
        b.Weapon("drop.river.rifle", s.At(126f, 66f, "drop.river.rifle"), s.On(126f, 66f), "kolt_varga_74");
        s.Show("drop.river.tarp", 125.4f, 65.5f, 126.6f, 66.5f, 0.005f, 0.05f, "cloth_olive", 1f, 20f);
    }

    /// <summary>The track: the checkpoint's hut, pole and lantern, a lorry, ruts.</summary>
    private static void BuildTrack(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Stand("checkpoint.hut", 58.4f, 23.6f, 61.2f, 26.6f, 2.5f, "timber_wall", 2f);
        s.Show("checkpoint.roof", 58f, 23.2f, 61.6f, 27f, 2.5f, 2.72f, "thatch", 2f);
        s.Stand("checkpoint.post.north", 63.4f, 27.4f, 63.6f, 27.6f, 1.2f, "wood_dark");
        s.Show("checkpoint.pole", 63.44f, 27.5f, 63.56f, 34.6f, 1.06f, 1.18f, "hazard_stripes", 1f);
        b.BareLamp("checkpoint.lantern", s.At(62f, 27f, "checkpoint.lantern"), s.On(62f, 27.2f, 2.1f), WarmLamp, 9f);
        s.Show("checkpoint.lantern.case", 61.9f, 27.1f, 62.1f, 27.3f, 1.95f, 2.25f, "lamp_glow", 0.3f);
        s.Stand("checkpoint.lantern.post", 61.94f, 27.14f, 62.06f, 27.26f, 1.95f, "wood_dark");

        // A lorry on the track, tail to the gate: something to go round, and where the manifest is.
        s.Stand("lorry.body", 78f, 29.4f, 83.6f, 31.8f, 2.3f, "cloth_olive", 2f);
        s.Stand("lorry.cab", 76f, 29.5f, 78f, 31.7f, 1.9f, "metal_panel", 2f);
        s.Stand("lorry.crate", 84.2f, 30f, 85.2f, 31f, 0.9f, "crate_wood");
        b.Item(Manifest, s.At(84.7f, 31.4f, Manifest), s.On(84.7f, 31.4f, 0.05f), ItemKind.Quest);
    }

    /// <summary>Inside the palisade: a flagpole, lanterns with dark between, crates and drums, the cages' roof, tarpaulins.</summary>
    private static void BuildCampDressing(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Stand("camp.flagpole", 134f, 31.4f, 134.16f, 31.56f, 7f, "metal_panel");
        s.Show("camp.flag", 134.16f, 31.44f, 135.5f, 31.5f, 6f, 6.9f, "flag_garrison", 1.3f);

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

        // Cover: crates where the drain comes up, by the generator, across the parade ground, by the guns.
        (string Id, float X, float Z, float Size)[] crates =
        [
            ("drain.a", 133f, 51.2f, 1.1f), ("drain.b", 127.6f, 51.6f, 1f), ("parade.a", 127f, 30f, 1.2f), ("parade.b", 127.4f, 34.4f, 1f), ("parade.c", 138f, 36f, 1.2f),
            ("parade.d", 137.4f, 27f, 1.1f), ("east.a", 145f, 21.6f, 1.1f), ("command.a", 130.4f, 21.6f, 1f), ("gate.a", 119.4f, 36.6f, 1.1f), ("gate.b", 119.6f, 25f, 1f),
        ];
        foreach ((string id, float x, float z, float size) in crates)
        {
            string room = s.Yard.Holding(x - 0.2f, z - 0.2f, x + size + 0.2f, z + size + 0.2f);
            if (room.Length > 0)
            {
                b.Crate($"camp.crate.{id}", room, new Vector3(x, CampY, z), new Vector3(x + size, CampY + size, z + size), 12f + 9f * id.Length);
            }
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
