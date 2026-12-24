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
        b.Pad(StartPad, s.At(Start.X, Start.Y, StartPad), start, -90f);
        b.Pad(HalcyonRig.StartPad, s.At(Start.X, Start.Y, StartPad), start, -90f);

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

        float foot = s.Y(x, z);
        s.Builder.Prop(id + ".pole", room, new Vector3(x - 0.06f, foot - 0.15f, z - 0.06f), new Vector3(x + 0.06f, foot + 1.7f, z + 0.06f), "wood_dark", 1f);
        s.Builder.Prop(id + ".glass", room, new Vector3(x - 0.13f, foot + 1.7f, z - 0.13f), new Vector3(x + 0.13f, foot + 2f, z + 0.13f), "flame_glow", 0.3f);
        s.Builder.BareLamp(id, room, new Vector3(x, foot + 1.86f, z + 0.2f), colour, radius, breakable: true);
    }

    /// <summary>A wall of sandbags, chest high: cover that stays.</summary>
    private static void Bags(Site s, string id, float x0, float z0, float x1, float z1) => s.Stand(id, x0, z0, x1, z1, 1.05f, "sandbags", 1f);

    /// <summary>A few crates stood together: cover that bursts.</summary>
    private static void Crates(Site s, string id, float x, float z, int count)
    {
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
