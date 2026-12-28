using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes each step of the quarry its own place, and the hour it is (R48's look review): plant and rock, a low sun
// in the west and the long shadows it throws east, and one thing on every bench that is on no other.
public static partial class Quarry
{
    /// <summary>How many times its height a thing's shadow is long, with the sun as low as this.</summary>
    private const float ShadowLong = 3.2f;

    private const string ShadowGround = "quarry_ground_dark", Yellow = "plant_yellow", DarkGlass = "glass_dark", LitRock = "quarry_rock_lit", PlainRock = "quarry_rock";

    /// <summary>A strip of ground in shadow, cut off at the edges of its own room.</summary>
    private static void Shade(LevelBuilder b, string id, string roomId, float x0, float z0, float x1, float z1, float lift)
    {
        if (b.RoomOf(roomId) is not RoomDef room)
        {
            return;
        }

        (x0, x1) = (MathF.Max(x0, room.Outline.Min(corner => corner.X)), MathF.Min(x1, room.Outline.Max(corner => corner.X)));
        (z0, z1) = (MathF.Max(z0, room.Outline.Min(corner => corner.Y)), MathF.Min(z1, room.Outline.Max(corner => corner.Y)));
        if (x1 - x0 > 0.3f && z1 - z0 > 0.3f)
        {
            b.Scenery($"shade.{id}", roomId, new Vector3(x0, room.FloorY, z0), new Vector3(x1, room.FloorY + lift, z1), ShadowGround, 4f);
        }
    }

    /// <summary>The shadow of something stood on the ground, thrown east.</summary>
    private static void ShadowOf(LevelBuilder b, string id, string room, float x, float z, float deep, float high) =>
        Shade(b, id, room, x, z - deep / 2f, x + high * ShadowLong, z + deep / 2f, 0.04f);

    private static void BuildDressing(LevelBuilder b)
    {
        // The west of every step lies in the shadow of the one above it.
        (string Room, float West, float Wide)[] shaded =
        [
            ("rim.w.north", 0f, 5f), (Yard, 0f, 5f), ("rim.w.south", 0f, 5f), ("rim.n", 0f, 5f), ("rim.s", 0f, 5f),
            ("high.w", HighIn, 7f), ("high.n", HighIn, 7f), ("high.s.west", HighIn, 7f), ("middle.w", MiddleIn, 7f), ("middle.n.west", MiddleIn, 7f), ("middle.s", MiddleIn, 7f),
            ("low.w", LowIn, 7f), ("low.n", LowIn, 7f), ("low.s.west", LowIn, 7f), ("floor", FloorIn, 11f),
        ];
        foreach ((string room, float west, float wide) in shaded)
        {
            Shade(b, "wall." + room, room, west, 0f, west + wide, LandZ, 0.02f);
        }

        Shade(b, "mast", "floor", CabinEast, 71.4f, LandX, 72.6f, 0.03f);

        // The sun itself, a hand above the western rim.
        b.Scenery("sun", Yard, new Vector3(-24f, 33f, 57f), new Vector3(-23.9f, 42f, 66f), "sun_glow", 9f);

        BuildButtresses(b);
        BuildLandmarks(b);
    }

    /// <summary>Ribs of harder rock left standing where the cut went round them, so that no wall is one flat line.</summary>
    private static void BuildButtresses(LevelBuilder b)
    {
        const float deep = 1.3f;
        (string Room, float X, float Z, float Wide)[] east = [("high.e", LandX - HighIn, 38f, 4f), ("high.e", LandX - HighIn, 92f, 5f), ("middle.e", LandX - MiddleIn, 43f, 4f), ("middle.e", LandX - MiddleIn, 79f, 3f), ("low.e", LandX - LowIn, 63f, 3f), ("floor", LandX - FloorIn, 57f, 3f)];
        for (int i = 0; i < east.Length; i++)
        {
            (string room, float x, float z, float wide) = east[i];
            float y = b.RoomOf(room)!.FloorY;
            b.Prop($"rib.e.{i + 1}", room, new Vector3(x - deep, y, z - wide / 2f), new Vector3(x, y + Step - 0.6f, z + wide / 2f), LitRock, 5f);
        }

        (string Room, float X, float Z, float Wide)[] north = [("high.n", 88f, HighIn, 4f), ("high.n", 132f, HighIn, 5f), ("low.n", 66f, LowIn, 4f), ("low.n", 98f, LowIn, 5f)];
        for (int i = 0; i < north.Length; i++)
        {
            (string room, float x, float z, float wide) = north[i];
            float y = b.RoomOf(room)!.FloorY;
            b.Prop($"rib.n.{i + 1}", room, new Vector3(x - wide / 2f, y, z), new Vector3(x + wide / 2f, y + Step - 0.9f, z + deep), PlainRock, 5f);
            ShadowOf(b, $"rib.n.{i + 1}", room, x + wide / 2f, z + deep / 2f, deep, 3f);
        }
    }

    /// <summary>One thing on each step that is on no other.</summary>
    private static void BuildLandmarks(LevelBuilder b)
    {
        // The rim: the site office, and the barrier at the head of the road.
        b.Prop("office", "rim.s", new Vector3(28f, RimY, 120.4f), new Vector3(33f, RimY + 2.6f, 123f), "timber_wall", 2f);
        b.Scenery("office.roof", "rim.s", new Vector3(27.7f, RimY + 2.6f, 120.2f), new Vector3(33.3f, RimY + 2.75f, 123.4f), "shed_iron", 2f);
        b.Scenery("office.door", "rim.s", new Vector3(29f, RimY, 123f), new Vector3(29.9f, RimY + 2f, 123.04f), "door_wood", 2f);
        b.Scenery("office.window", "rim.s", new Vector3(30.7f, RimY + 1f, 123f), new Vector3(32.1f, RimY + 1.9f, 123.03f), DarkGlass, 1f);
        ShadowOf(b, "office", "rim.s", 33f, 121.7f, 2.6f, 2.6f);
        b.Prop("barrier.post", "rim.s", new Vector3(99f, RimY, 120.4f), new Vector3(99.4f, RimY + 1.1f, 120.8f), "hazard_stripes", 1f);
        b.Scenery("barrier.arm", "rim.s", new Vector3(99.12f, RimY + 1f, 120.52f), new Vector3(99.28f, RimY + 6f, 120.68f), "hazard_stripes", 1f);

        // The high bench: a drill rig on the long east side, and flags on the holes it has bored.
        b.Prop("rig.tracks", "high.e", new Vector3(144f, HighY, 60f), new Vector3(146.6f, HighY + 0.9f, 64f), "rubber_tyre", 0.9f);
        b.Prop("rig.house", "high.e", new Vector3(144.2f, HighY + 0.9f, 61.6f), new Vector3(146.4f, HighY + 2.5f, 64f), Yellow, 2f);
        b.Prop("rig.mast", "high.e", new Vector3(144.9f, HighY, 59.4f), new Vector3(145.7f, HighY + 8.5f, 60.1f), "mast_lattice", 1.6f);
        ShadowOf(b, "rig", "high.e", 146.6f, 62f, 4f, 2.5f);
        for (int i = 0; i < 5; i++)
        {
            float z = 68f + i * 4f;
            b.Scenery($"flag.pole.{i + 1}", "high.e", new Vector3(141f, HighY, z), new Vector3(141.05f, HighY + 1.5f, z + 0.05f), "gun_steel");
            b.Scenery($"flag.{i + 1}", "high.e", new Vector3(141.05f, HighY + 1.1f, z), new Vector3(141.6f, HighY + 1.48f, z + 0.03f), "cloth_red", 1f);
        }

        // The head of the ladder to the blasting store: two posts and a warning, so it is seen from the road.
        foreach (float z in (float[])[77.5f, 79f])
        {
            b.Scenery($"store.post.{z:0}", "high.w", new Vector3(MiddleIn - 0.35f, HighY, z), new Vector3(MiddleIn - 0.23f, HighY + 1.7f, z + 0.12f), "hazard_stripes", 1f);
        }

        b.Scenery("store.warning", "high.w", new Vector3(MiddleIn - 0.4f, HighY + 1.1f, 79.2f), new Vector3(MiddleIn - 0.36f, HighY + 1.9f, 80f), "sign_danger", 0.8f);

        // The middle bench: drums by the store, and what it is, in words.
        foreach ((float x, float z) in ((float, float)[])[(28f, 62f), (28.7f, 62.3f), (28.2f, 62.8f)])
        {
            b.Prop($"store.drum.{x:0.0}", "middle.w", new Vector3(x, MiddleY, z), new Vector3(x + 0.6f, MiddleY + 0.9f, z + 0.6f), "drum", 0.9f);
        }

        b.Scenery("store.sign", "middle.w", new Vector3(MiddleIn + 1.9f, MiddleY + 2.15f, 59.5f), new Vector3(MiddleIn + 3.1f, MiddleY + 3.35f, 59.56f), "sign_danger", 1.2f);

        // The low bench: the crusher with its heap, and a level belt on the far side to crouch along.
        b.Prop("crusher", "low.e", new Vector3(118f, LowY, 49f), new Vector3(121.6f, LowY + 3.6f, 53f), Yellow, 2.4f);
        b.Prop("crusher.hopper", "low.e", new Vector3(117.6f, LowY + 3.6f, 48.6f), new Vector3(122f, LowY + 4.8f, 53.4f), "hull_rust", 2f);
        b.Scenery("crusher.mouth", "low.e", new Vector3(118.6f, LowY + 0.3f, 53f), new Vector3(121f, LowY + 1.9f, 53.05f), "gun_black", 1f);
        Rock3(b, "spoil", "low.e", 119.8f, 55.4f, 5f, 3.6f, 1.7f);
        ShadowOf(b, "crusher", "low.e", 121.6f, 51f, 4f, 3.6f);
        b.Prop("belt.low", "low.w", new Vector3(41.3f, LowY, 66.4f), new Vector3(42.5f, LowY + 1.15f, 80f), "gun_black", 1f);
        b.Scenery("belt.low.rail.w", "low.w", new Vector3(41.2f, LowY + 0.85f, 66.2f), new Vector3(41.32f, LowY + 1.28f, 80.2f), Yellow, 2f);
        b.Scenery("belt.low.rail.e", "low.w", new Vector3(42.48f, LowY + 0.85f, 66.2f), new Vector3(42.6f, LowY + 1.28f, 80.2f), Yellow, 2f);
        ShadowOf(b, "belt.low", "low.w", 42.5f, 73.2f, 13.6f, 1.2f);
    }

    /// <summary>A heap of blasted rock: a wide low block, a narrower one on it, and a lump fallen off the side.</summary>
    private static void Rock3(LevelBuilder b, string id, string room, float x, float z, float wide, float deep, float high)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        b.Prop(id, room, new Vector3(x - wide / 2f, y, z - deep / 2f), new Vector3(x + wide / 2f, y + high * 0.72f, z + deep / 2f), PlainRock, 3.4f);
        b.Prop($"{id}.top", room, new Vector3(x - wide * 0.4f, y + high * 0.72f, z - deep * 0.32f), new Vector3(x + wide * 0.26f, y + high, z + deep * 0.4f), LitRock, 3.1f);
        b.Scenery($"{id}.lump", room, new Vector3(x + wide * 0.24f, y, z + deep * 0.2f), new Vector3(x + wide * 0.24f + 1.1f, y + high * 0.45f, z + deep * 0.2f + 1f), LitRock, 2.7f, 33f);
        ShadowOf(b, id, room, x + wide / 2f, z, deep, high);
    }

    /// <summary>A dump truck stood where it was left on the last day: four great wheels, a chassis, a tray with its lip over the cab, and the cab at its west or north end.</summary>
    private static void DumpTruck(LevelBuilder b, string id, string room, float x, float y, float z, float wide, float deep)
    {
        const float wheel = 1.3f, tyre = 0.55f, cab = 1.5f;
        bool along = wide > deep;
        float length = along ? wide : deep, width = along ? deep : wide;

        // Written nose to the west; turned a quarter for one that points north.
        Vector3 At(float forward, float up, float across) => along ? new Vector3(x - length / 2f + forward, y + up, z - width / 2f + across) : new Vector3(x - width / 2f + across, y + up, z - length / 2f + forward);
        b.Prop(id, room, At(0.3f, 0.3f, tyre - 0.1f), At(length - 0.2f, 1.35f, width - tyre + 0.1f), "gun_black", 2f);
        foreach (float axle in (float[])[0.35f, length - wheel - 0.5f])
        {
            foreach (float side in (float[])[0f, width - tyre])
            {
                b.Prop($"{id}.wheel.{axle:0}.{side:0}", room, At(axle, 0f, side), At(axle + wheel, wheel, side + tyre), "car_wheel", wheel);
            }
        }

        b.Prop($"{id}.tray", room, At(cab + 0.1f, 1.35f, 0.05f), At(length, 2.55f, width - 0.05f), Yellow, 2f);
        b.Prop($"{id}.cab", room, At(0.1f, 1.35f, 0.3f), At(cab, 2.45f, width - 0.3f), Yellow, 2f);
        b.Scenery($"{id}.lip", room, At(0f, 2.55f, 0.05f), At(length, 2.75f, width - 0.05f), Yellow, 2f);
        b.Scenery($"{id}.glass", room, At(0.06f, 1.75f, 0.45f), At(0.1f, 2.35f, width - 0.45f), DarkGlass, 1f);
        ShadowOf(b, id, room, x + wide / 2f, z, deep, 2.6f);
    }

    /// <summary>A digger on its tracks, its arm out to the east and its bucket on the ground.</summary>
    private static void Digger(LevelBuilder b, string id, string room, float x, float z)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        Vector3 at = new(x, y, z);
        foreach (float side in (float[])[-1.3f, 0.7f])
        {
            b.Prop($"{id}.track.{(side < 0f ? "n" : "s")}", room, at + new Vector3(-3f, 0f, side), at + new Vector3(0.8f, 0.95f, side + 0.6f), "rubber_tyre", 0.95f);
        }

        b.Prop(id, room, at + new Vector3(-2.7f, 0.35f, -0.75f), at + new Vector3(0.5f, 1.1f, 0.75f), "gun_black", 2f);
        b.Prop($"{id}.house", room, at + new Vector3(-3f, 1.1f, -1.2f), at + new Vector3(0.4f, 2.5f, 1.2f), Yellow, 2f);
        b.Prop($"{id}.cab", room, at + new Vector3(-0.9f, 2.5f, -1.2f), at + new Vector3(0.4f, 3.1f, 0f), DarkGlass, 1f);
        b.Scenery($"{id}.boom", room, at + new Vector3(0.3f, 2.1f, 0.2f), at + new Vector3(2.2f, 2.6f, 0.6f), Yellow, 2f);
        b.Scenery($"{id}.elbow", room, at + new Vector3(1.8f, 2.4f, 0.2f), at + new Vector3(3.3f, 2.9f, 0.6f), Yellow, 2f);
        b.Scenery($"{id}.arm", room, at + new Vector3(2.9f, 0.8f, 0.22f), at + new Vector3(3.3f, 2.6f, 0.58f), Yellow, 2f);
        b.Prop($"{id}.bucket", room, at + new Vector3(2.4f, 0f, -0.4f), at + new Vector3(3.5f, 0.9f, 1.2f), "hull_rust", 1f);
        ShadowOf(b, id, room, x + 0.8f, z, 2.6f, 2.8f);
    }
}
