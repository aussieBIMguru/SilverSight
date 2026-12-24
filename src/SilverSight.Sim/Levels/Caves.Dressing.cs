using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is stood about: the boat you came in, the shore watch's fire, lanterns at each post with dark
// between them, sandbags and crates to fight from, the crystal's own light, stone teeth hanging from the
// high roofs, and what has been left in the two dead ends.
public static partial class Caves
{
    /// <summary>Where the start is: by the boat, at the south end of the beach.</summary>
    public static readonly Vector2 Start = new(6f, 57.2f);

    /// <summary>Which way the start faces: a little east of north, up the length of the beach.</summary>
    public const float StartYaw = -24f;

    /// <summary>Bays that start part-way along, for trying a stage: the sea cave, the gallery, the chasm, the crystal chamber, the door.</summary>
    public static IReadOnlyList<string> StageBays { get; } = ["caves.cave", "caves.gallery", "caves.chasm", "caves.crystal", "caves.door"];

    /// <summary>What the story's page for this mission is found by: the shore watch's slate, left among the crystal.</summary>
    public const string Evidence = "caves.slate";

    /// <summary>The things left in the dead ends: a vest and a shotgun in the sea cave's store, a vest among the crystal.</summary>
    public const string StoreVest = "store.vest", StoreGun = "store.shotgun", CrystalVest = "crystal.vest";

    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;

        // The boat, drawn up at the water's edge, and where you stand beside it.
        s.Stand("boat.hull", 0.4f, 58.2f, 3.8f, 59.8f, 0.9f, "ship_hull", 2f, sunk: 0.3f);
        Vector3 start = s.On(Start.X, Start.Y);
        // Facing up the beach, with the surf on the left hand and the cliff and the watch's fire on the
        // right: the first thing seen is where you are (R29).
        b.Pad(StartPad, s.At(Start.X, Start.Y, StartPad), start, StartYaw);
        b.Pad(HalcyonRig.StartPad, s.At(Start.X, Start.Y, StartPad), start, StartYaw);

        // A way to start at each stage, for trying one without playing up to it: --bay caves.cave and so on.
        (float X, float Z)[] stages = [(50f, 36f), (82f, 32.5f), (141.5f, 30f), (184f, 45f), (220f, 41f)];
        for (int i = 0; i < StageBays.Count; i++)
        {
            b.Pad("bay." + StageBays[i], s.At(stages[i].X, stages[i].Z, StageBays[i]), s.On(stages[i].X, stages[i].Z), -90f);
        }

        // The beach: the watch's fire, their stores by the cave mouth.
        Lantern(s, "beach.fire", 26f, 31.2f, WarmLamp * 1.2f, 11f);
        Crates(s, "beach.stores", 35.6f, 26.4f, 3);
        Bags(s, "beach.bags", 36.4f, 39.4f, 36.9f, 42.6f);

        // The sea cave: a post behind sandbags in the middle, lanterns at the jetty and the way on.
        Lantern(s, "cave.post", 71.6f, 35.4f, WarmLamp, 12f);
        Bags(s, "cave.bags.north", 65.4f, 30.6f, 65.9f, 33.8f);
        Bags(s, "cave.bags.south", 65.4f, 37.2f, 65.9f, 40.2f);
        Crates(s, "cave.crates", 72.6f, 31.4f, 4);
        Lantern(s, "cave.jetty", 58.4f, 23.4f, WarmLamp * 0.8f, 9f);
        Lantern(s, "cave.east", 78.2f, 38.4f, WarmLamp * 0.7f, 8f);
        Crates(s, "cave.wreck", 49.4f, 47.6f, 2);

        // The store: a dead end, and worth the look.
        Crates(s, "store.crates", 60.4f, 58.2f, 2);
        b.Item(StoreVest, s.At(63.6f, 57f, StoreVest), s.On(63.6f, 57f, 0.1f), ItemKind.Armour);
        b.Weapon(StoreGun, s.At(63.4f, 58.8f, StoreGun), s.On(63.4f, 58.8f, 0.1f), Weapons.Arsenal.Harrow12.Id);

        // The gallery: one lantern at its second bend and one in the alcove, and the dark between.
        Lantern(s, "gallery.bend", 102.6f, 29.2f, WarmLamp * 0.7f, 8f);
        Lantern(s, "gallery.alcove", 111.8f, 38f, WarmLamp * 0.6f, 7f);
        Crates(s, "alcove.crates", 108.6f, 36.4f, 2);
        s.Stand("neck.rubble.1", 115.2f, 29.2f, 116.2f, 30f, 0.34f, "rockfall", 1f, yaw: 20f);
        s.Stand("neck.rubble.2", 114.6f, 32f, 115.4f, 32.8f, 0.3f, "rockfall", 1f, yaw: 50f);

        // The chasm: a hall with a lantern, cover at the west rim, the island's two posts, the far side.
        Lantern(s, "hall.lamp", 138.6f, 25.4f, WarmLamp * 0.8f, 9f);
        Crates(s, "hall.crates", 134f, 37f, 3);
        Bags(s, "rim.west.bags.north", 144.2f, 21.4f, 144.7f, 24.6f);
        Bags(s, "rim.west.bags.south", 144.2f, 40.4f, 144.7f, 43.6f);
        Crates(s, "rim.west.crates", 140.3f, 30.4f, 2);
        Bags(s, "island.bags.north", 154.4f, 22.6f, 154.9f, 25.4f);
        Bags(s, "island.bags.south", 154.4f, 37.6f, 154.9f, 41f);
        Lantern(s, "island.lamp.north", 158.6f, 30.6f, WarmLamp * 0.8f, 9f);
        Lantern(s, "island.lamp.south", 158.6f, 51.4f, WarmLamp * 0.7f, 8f);
        Crates(s, "island.crates", 154.6f, 47f, 1);
        Lantern(s, "rim.east.lamp", 172.6f, 39.4f, WarmLamp * 0.8f, 9f);
        Bags(s, "rim.east.bags", 168.4f, 46.6f, 168.9f, 50f);

        // The crystal chamber: the crystal lights itself, a cold green; the garrison's post is warm.
        (float X, float Z)[] glows = [(190.3f, 36f), (197.3f, 47.2f), (186.3f, 51.5f), (198.4f, 17.4f), (190.4f, 22.4f), (195.4f, 60.4f)];
        for (int i = 0; i < glows.Length; i++)
        {
            (float x, float z) = glows[i];
            b.BareLamp($"crystal.glow.{i + 1}", s.At(x, z, "crystal glow"), s.On(x, z, 1.3f), CrystalGlow * (i < 3 ? 1.5f : 1.1f), i < 3 ? 11f : 8f);
        }

        Shards(s, "crystal.shards.side", 194.8f, 13.6f, 5);
        Shards(s, "crystal.shards.north", 188f, 21f, 3);
        Shards(s, "crystal.shards.south", 197.4f, 59.6f, 2);
        Bags(s, "crystal.bags.north", 196.6f, 39.4f, 197.1f, 42.6f);
        Bags(s, "crystal.bags.south", 202.4f, 50.6f, 202.9f, 53.6f);
        Lantern(s, "crystal.post", 204.6f, 41.6f, WarmLamp * 0.9f, 9f);
        Crates(s, "crystal.crates", 205f, 30f, 3);
        b.Item(Evidence, s.At(195.4f, 16.6f, Evidence), s.On(195.4f, 16.6f, 0.1f), ItemKind.Quest);
        b.Item(CrystalVest, s.At(196f, 18.4f, CrystalVest), s.On(196f, 18.4f, 0.1f), ItemKind.Armour);

        // The door's chamber: lit, because it is theirs. Lamps either side of the door, cover in front of it.
        Lantern(s, "door.lamp.north", 234.4f, 36.4f, WarmLamp * 1.1f, 11f);
        Lantern(s, "door.lamp.south", 234.4f, 45.6f, WarmLamp * 1.1f, 11f);
        Bags(s, "door.bags.north", 229.4f, 32.4f, 229.9f, 35.6f);
        Bags(s, "door.bags.south", 229.4f, 44.4f, 229.9f, 47.8f);
        Crates(s, "door.crates", 218.5f, 47f, 1);
        Crates(s, "door.crates.north", 223.4f, 30.4f, 1);
        Lantern(s, "sally.lamp", 226f, 20.4f, new Vector3(1.1f, 0.3f, 0.25f), 6f);

        BuildTeeth(s);
        BuildBeach(s);
        BuildCliff(s);
        BuildCrystal(s);
        BuildRock(s);
    }

    /// <summary>
    /// The beach (R29: "black sand to a line and then the sea"): the surf's white line and the wet sand
    /// behind it, rocks in the shallows, an old wreck half buried, the watch's driftwood and nets, and
    /// the cave's mouth marked so that it is the place the eye goes.
    /// </summary>
    private static void BuildBeach(Site s)
    {
        LevelBuilder b = s.Builder;

        // The rocks the beach had were columns to the cliff's height. Now they are boulders: two or
        // three stones heaped, to get behind.
        (float X, float Z, float Half, float High, float Yaw)[] heaps = [(18.7f, 23f, 1.7f, 2.3f, 25f), (27.7f, 44.5f, 1.6f, 1.9f, 60f), (15.5f, 51.5f, 1.4f, 1.6f, 15f), (33.5f, 17.7f, 1.6f, 2.6f, 40f)];
        for (int i = 0; i < heaps.Length; i++)
        {
            (float x, float z, float half, float high, float yaw) = heaps[i];
            string room = s.Yard.Holding(x - half * 1.5f, z - half * 1.5f, x + half * 1.5f, z + half * 1.5f);
            if (room.Length == 0)
            {
                continue;
            }

            float foot = s.Y(x, z);
            s.Kept.Add(new Vector2(x, z));
            b.Prop($"heap.{i + 1}.foot", room, new Vector3(x - half, foot - 0.5f, z - half * 0.8f), new Vector3(x + half, foot + high * 0.55f, z + half * 0.8f), "rock_wet", 2f, yaw);
            b.Prop($"heap.{i + 1}.top", room, new Vector3(x - half * 0.6f, foot + high * 0.55f, z - half * 0.55f), new Vector3(x + half * 0.6f, foot + high, z + half * 0.55f), "rock_wet", 2f, yaw + 35f);
            b.Prop($"heap.{i + 1}.side", room, new Vector3(x + half * 0.5f, foot - 0.4f, z + half * 0.3f), new Vector3(x + half * 1.3f, foot + high * 0.35f, z + half * 1.1f), "rock_wet", 2f, yaw - 20f);
        }

        // The cliff's top was one ruled line against the sky. Rock is heaped along it, behind the edge,
        // each mass its own height; and behind that the mountain itself, a shape in the haze.
        string seen = s.At(8f, 36f, "skyline");
        float top = BeachY + CliffHeight - 0.3f;
        int mass = 0;
        for (float z = 2f; z < LandZ; z += 3.4f)
        {
            float high = 1f + Chance((int)z, 1, 121) * 5.5f, deep = 3f + Chance((int)z, 2, 122) * 3f, wide = 3.2f + Chance((int)z, 3, 123) * 2.4f;
            b.Scenery($"skyline.east.{++mass}", seen, new Vector3(CliffX + 0.4f, top, z), new Vector3(CliffX + 0.4f + deep, top + high, z + wide), "cave_rock", 3f, Chance((int)z, 4, 124) * 16f - 8f);
        }

        for (float x = 2f; x < CliffX; x += 3.6f)
        {
            float high = 0.8f + Chance((int)x, 5, 125) * 4.6f, wide = 3.4f + Chance((int)x, 6, 126) * 2.2f;
            b.Scenery($"skyline.north.{++mass}", seen, new Vector3(x, top, 4.4f), new Vector3(x + wide, top + high, 9.6f), "cave_rock", 3f, Chance((int)x, 7, 127) * 14f - 7f);
            b.Scenery($"skyline.south.{++mass}", seen, new Vector3(x, top, 62.4f), new Vector3(x + wide, top + high * 0.8f, 67.6f), "cave_rock", 3f, Chance((int)x, 8, 128) * 14f - 7f);
        }

        (float X0, float Z0, float X1, float Z1, float High)[] mountain = [(50f, -30f, 250f, 110f, 26f), (78f, -6f, 236f, 90f, 52f), (106f, 12f, 216f, 72f, 80f), (132f, 24f, 196f, 58f, 104f)];
        for (int i = 0; i < mountain.Length; i++)
        {
            b.Scenery($"mountain.{i + 1}", seen, new Vector3(mountain[i].X0, top, mountain[i].Z0), new Vector3(mountain[i].X1, mountain[i].High, mountain[i].Z1), "cave_rock", 9f, i * 9f - 12f);
        }
        // The water's edge is where the rising sand meets the sea's height: a line of foam along it, a
        // second breaking further out, and a band of wet sand above. Each in pieces, so it is not ruled.
        float edge = 4f + 8f * (SeaY - SeaBedY) / (BeachY - SeaBedY);
        for (int i = 0; i < 13; i++)
        {
            float z0 = 10f + i * 4f, z1 = z0 + 4f, in1 = Chance(i, 1, 111) * 0.9f, in2 = Chance(i, 2, 112) * 1.4f;
            string wet = s.Yard.At(edge + 1f, (z0 + z1) / 2f);
            if (wet.Length == 0)
            {
                continue;
            }

            b.Scenery($"surf.line.{i + 1}", wet, new Vector3(edge - 0.5f + in1, SeaY + 0.01f, z0), new Vector3(edge + 0.35f + in1, SeaY + 0.035f, z1), "waterfall", 1.6f, Chance(i, 3, 113) * 10f - 5f);
            b.Scenery($"surf.break.{i + 1}", wet, new Vector3(edge - 3.6f + in2, SeaY + 0.01f, z0 + 0.4f), new Vector3(edge - 3.1f + in2, SeaY + 0.03f, z1 - 0.6f), "waterfall", 1.6f, Chance(i, 4, 114) * 12f - 6f);
            b.Scenery($"surf.wet.{i + 1}", wet, new Vector3(edge + 0.35f + in1, s.Y(edge + 1f, z0) - 0.06f, z0), new Vector3(edge + 2.2f + in1, s.Y(edge + 2.2f, z0) + 0.012f, z1), "rock_wet", 2f);
        }

        // Rocks standing in the shallows, north and south of where the boat came in.
        (float X, float Z, float Half, float High, float Yaw)[] rocks =
        [
            (3.2f, 16f, 1.3f, 1.5f, 20f), (5.4f, 22.4f, 0.8f, 0.8f, 55f), (2.4f, 31f, 1.6f, 2.1f, 35f), (6.2f, 38.6f, 0.7f, 0.6f, 10f), (2.8f, 47f, 1.1f, 1.2f, 65f),
            (9.4f, 13f, 1.2f, 1.4f, 40f), (11.6f, 60f, 1.4f, 1.8f, 25f),
        ];
        for (int i = 0; i < rocks.Length; i++)
        {
            (float x, float z, float half, float high, float yaw) = rocks[i];
            string room = s.Yard.Holding(x - half * 1.5f, z - half * 1.5f, x + half * 1.5f, z + half * 1.5f);
            if (room.Length > 0)
            {
                s.Kept.Add(new Vector2(x, z));
                b.Prop($"shallows.rock.{i + 1}", room, new Vector3(x - half, s.Y(x, z) - 0.5f, z - half * 0.8f), new Vector3(x + half, s.Y(x, z) + high, z + half * 0.8f), "rock_wet", 1.8f, yaw);
                b.Scenery($"shallows.rock.{i + 1}.cap", room, new Vector3(x - half * 0.55f, s.Y(x, z) + high, z - half * 0.5f), new Vector3(x + half * 0.55f, s.Y(x, z) + high + half * 0.5f, z + half * 0.5f), "rock_wet", 1.8f, yaw + 30f);
            }
        }

        // The wreck: a keel and what is left of one side, the ribs standing out of the sand.
        const float wx = 19f, wz = 54.4f;
        if (s.Yard.Holding(wx - 4.2f, wz - 2.6f, wx + 4.2f, wz + 2.6f) is { Length: > 0 } wreck)
        {
            float foot = s.Y(wx, wz);
            s.Kept.Add(new Vector2(wx, wz));
            b.Prop("wreck.keel", wreck, new Vector3(wx - 3.6f, foot - 0.3f, wz - 0.22f), new Vector3(wx + 3.6f, foot + 0.4f, wz + 0.22f), "ship_hull", 2f, 18f);
            b.Prop("wreck.side", wreck, new Vector3(wx - 2.8f, foot - 0.3f, wz + 0.9f), new Vector3(wx + 2.2f, foot + 1.15f, wz + 1.15f), "ship_hull", 2f, 24f);
            for (int rib = 0; rib < 6; rib++)
            {
                (float sin, float cos) = MathF.SinCos(18f * MathF.PI / 180f);
                float alongKeel = -3f + rib * 1.2f, rx = wx + alongKeel * cos - 1.05f * sin, rz = wz - alongKeel * sin - 1.05f * cos;
                b.Scenery($"wreck.rib.{rib + 1}", wreck, new Vector3(rx - 0.07f, foot - 0.2f, rz - 0.07f), new Vector3(rx + 0.07f, foot + 0.7f + Chance(rib, 5, 115) * 0.9f, rz + 0.07f), "wood_dark", 1f, 18f);
            }

            b.Prop("wreck.mast", wreck, new Vector3(wx - 0.4f, foot - 0.1f, wz - 2.3f), new Vector3(wx + 3.4f, foot + 0.22f, wz - 2.05f), "wood_dark", 1.5f, -30f);
        }

        // The watch's own things: a rack of nets drying, driftwood stacked for the fire, an upturned skiff.
        s.Stand("beach.nets", 21.4f, 35.4f, 24.2f, 35.6f, 1.7f, "camo_net", 1.4f, yaw: 12f);
        s.Stand("beach.driftwood", 27.6f, 32.6f, 29f, 33.2f, 0.45f, "wood_dark", 1f, yaw: 30f);
        s.Stand("beach.skiff", 30.4f, 48.4f, 33.6f, 49.8f, 0.6f, "ship_hull", 2f, yaw: 15f, sunk: 0.2f);
        foreach ((float x, float z) in ((float, float)[])[(22.8f, 35.5f), (28.3f, 32.9f), (32f, 49.1f)])
        {
            s.Kept.Add(new Vector2(x, z));
        }

        // The cave's mouth: timber shoring round it and a lantern either side, so that it reads as a way in.
        float mouthFoot = s.Y(CliffX - 0.6f, 34f);
        string front = s.At(CliffX - 0.6f, 34f, "mouth.frame");
        b.Scenery("mouth.post.north", front, new Vector3(CliffX - 0.35f, mouthFoot - 0.2f, 29.5f), new Vector3(CliffX - 0.05f, mouthFoot + 4.4f, 29.85f), "wood_dark", 1.2f);
        b.Scenery("mouth.post.south", front, new Vector3(CliffX - 0.35f, mouthFoot - 0.2f, 38.15f), new Vector3(CliffX - 0.05f, mouthFoot + 4.4f, 38.5f), "wood_dark", 1.2f);
        b.Scenery("mouth.lintel", front, new Vector3(CliffX - 0.4f, mouthFoot + 4.3f, 29.3f), new Vector3(CliffX - 0.02f, mouthFoot + 4.75f, 38.7f), "wood_dark", 1.2f);
        Lantern(s, "mouth.lamp.north", CliffX - 1.2f, 28.6f, WarmLamp * 0.9f, 9f);
        Lantern(s, "mouth.lamp.south", CliffX - 1.2f, 39.6f, WarmLamp * 0.9f, 9f);
    }

    /// <summary>A lantern on a pole: a light with something drawn at it, that a bullet puts out.</summary>
    private static void Lantern(Site s, string id, float x, float z, Vector3 colour, float radius)
    {
        string room = s.Yard.Holding(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.4f);
        if (room.Length == 0)
        {
            s.Trouble.Add($"The lantern '{id}' at ({x}, {z}) is not on one piece of ground.");
            return;
        }

        s.Kept.Add(new Vector2(x, z));
        float foot = s.Y(x, z);
        s.Builder.Prop(id + ".pole", room, new Vector3(x - 0.06f, foot - 0.15f, z - 0.06f), new Vector3(x + 0.06f, foot + 1.7f, z + 0.06f), "wood_dark", 1f);
        s.Builder.Prop(id + ".glass", room, new Vector3(x - 0.13f, foot + 1.7f, z - 0.13f), new Vector3(x + 0.13f, foot + 2f, z + 0.13f), "flame_glow", 0.3f);
        // Wider than they were (R29): a post's lamp shows the shape of the place it is in, its roof as well.
        s.Builder.BareLamp(id, room, new Vector3(x, foot + 1.86f, z + 0.2f), colour * 1.15f, radius * 1.45f, breakable: true);
    }

    /// <summary>A wall of sandbags, chest high: cover that stays.</summary>
    private static void Bags(Site s, string id, float x0, float z0, float x1, float z1)
    {
        s.Kept.Add(new Vector2(x0, z0));
        s.Kept.Add(new Vector2(x1, z1));
        s.Stand(id, x0, z0, x1, z1, 1.05f, "sandbags", 1f);
    }

    /// <summary>A few crates stood together: cover that bursts.</summary>
    private static void Crates(Site s, string id, float x, float z, int count)
    {
        s.Kept.Add(new Vector2(x + 0.6f, z + 0.6f));
        s.Kept.Add(new Vector2(x + 1.4f, z + 1.6f));
        for (int i = 0; i < count; i++)
        {
            float size = 0.8f + Chance((int)(x * 3f), i, 21) * 0.4f, dx = i % 2 * 1.25f, dz = i / 2 * 1.3f + i % 2 * 0.2f;
            s.Stand($"{id}.{i + 1}", x + dx, z + dz, x + dx + size, z + dz + size, size, "crate_wood", size, yaw: Chance((int)x, i, 22) * 24f - 12f, sunk: 0f, breaks: 3);
        }
    }

    /// <summary>Loose crystal standing out of the floor: spikes of different heights, leaning.</summary>
    private static void Shards(Site s, string id, float x, float z, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float half = 0.16f + Chance(i, (int)x, 31) * 0.16f, height = 0.7f + Chance(i, (int)z, 32) * 1.3f;
            float at = x + i * 0.75f, across = z + Chance(i, (int)x, 33) * 1.6f;
            s.Kept.Add(new Vector2(at, across));
            s.Stand($"{id}.{i + 1}", at - half, across - half, at + half, across + half, height, "crystal", 0.8f, yaw: Chance(i, (int)x, 34) * 60f);
        }
    }

    /// <summary>
    /// Stone teeth hanging from the roofs of the high places: only looked at, and well over anyone's
    /// head. Each is filed under the ground it hangs over, so it is drawn and lit with that ground.
    /// </summary>
    private static void BuildTeeth(Site s)
    {
        LevelBuilder b = s.Builder;
        int teeth = 0;
        for (int i = 0; i * 5.5f < LandX; i++)
        {
            for (int j = 0; j * 5.5f < LandZ; j++)
            {
                float x = 2f + i * 5.5f + Chance(i, j, 41) * 3f, z = 2f + j * 5.5f + Chance(i, j, 42) * 3f;
                if (OpenAt(x, z) is not Open place || place.Head < 5f || Chance(i, j, 43) < 0.35f)
                {
                    continue;
                }

                string room = s.Yard.Holding(x - 1.1f, z - 1.1f, x + 1.1f, z + 1.1f);
                if (room.Length == 0 || b.RoomOf(room) is not RoomDef def || def.OpenSky)
                {
                    continue;
                }

                float drop = 1.1f + Chance(i, j, 44) * 1.3f, roof = def.CeilingY;
                if (roof - drop < s.Y(x, z) + 2.8f)
                {
                    continue;
                }

                b.Scenery($"teeth.{++teeth}", room, new Vector3(x - 1f, roof - drop, z - 0.03f), new Vector3(x + 1f, roof, z + 0.03f), "stalactites", 2f, Chance(i, j, 45) * 180f);
            }
        }
    }
}
