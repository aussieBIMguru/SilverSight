using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the open: lamps, spotlights, towers, trees, cover, the dead drops and the start.
public static partial class Barracks
{
    /// <summary>The height a path lamp burns at, and the height its post stops at: the neck between them casts no shadow.</summary>
    public const float LampY = 3.8f, PostTopY = 3.3f;

    /// <summary>Where the path lamps stand, in the order they are numbered.</summary>
    public static IReadOnlyList<Vector2> PathLamps { get; private set; } = [];

    /// <summary>
    /// What stands in the open: lamps along the paths and none behind the buildings, the three spotlights,
    /// the towers' cabs, a flagpole, firs, and the two dead drops.
    /// </summary>
    private static void BuildOutdoors(Site s)
    {
        LevelBuilder b = s.Builder;
        string far = s.Yard.At(10f, 110f);

        // Lit: the gate, the road in to the headquarters, and the way from there round the parade ground
        // to the mess and the huts. A lamp every fourteen metres or so, each a pool with dark between.
        // They stand on the verge: none in the roadway, none in front of a door. The second is on the
        // far side of the road from the headquarters' side door, which the first build lit by mistake.
        (float X, float Z)[] lamps =
        [
            (126.8f, 73f), (118f, 79.8f), (99f, 79.8f), (92.5f, 59.4f), (90f, 49f), (84.2f, 36.5f), (72f, 33f),
            (52f, 40f), (52f, 56f), (56f, 70f), (59f, 74.5f), (112f, 33f),

            // Two more, where the lit road had dark stretches: half-way along the gate road, and on the
            // verge of the road up to the headquarters' door.
            (108.5f, 79.8f), (94.3f, 69.4f),
        ];
        PathLamps = [.. lamps.Select(lamp => new Vector2(lamp.X, lamp.Z))];
        for (int i = 0; i < lamps.Length; i++)
        {
            (float x, float z) = lamps[i];
            string room = s.Yard.At(x, z);
            if (room.Length == 0)
            {
                s.Trouble.Add($"Path lamp {i + 1} at ({x}, {z}) is not on open ground.");
                continue;
            }

            // The post stops well short of the lamp: a post up to the lamp's own height threw a square
            // shadow three metres across at its foot, and a man standing in it on the lit road counted as
            // in the dark. Stopping it short left the lamp hanging half a metre above it in the air, so a
            // thin neck joins the two. The neck is filed under ground far away, where nothing looks for
            // it: it is seen, it is in nobody's way, and it throws no shadow. Anything solid beside or
            // under a lamp does (a post to one side was tried, and laid a dark stripe across the road).
            b.Lamp($"path.lamp.{i + 1}", room, new Vector3(x, LampY, z), PathLamp, 9.5f);
            b.Scenery($"path.post.{i + 1}", room, new Vector3(x - 0.07f, 0f, z - 0.07f), new Vector3(x + 0.07f, PostTopY, z + 0.07f), "hull_rust");
            b.Scenery($"path.neck.{i + 1}", room == far ? s.Yard.At(140f, 10f) : far, new Vector3(x - 0.025f, PostTopY, z - 0.025f), new Vector3(x + 0.025f, LampY + 0.12f, z + 0.025f), "gun_black");
            b.Scenery($"path.shade.{i + 1}", room, new Vector3(x - 0.3f, LampY + 0.12f, z - 0.3f), new Vector3(x + 0.3f, LampY + 0.2f, z + 0.3f), "hull_rust");
        }

        // The spotlights: one from each tower, one from the headquarters' wall across the parade ground.
        void Spot(string id, float x, float y, float z, float yaw, float sweep, float range, float period) => b.MovingLight(new MovingLightDef
        {
            Id = id, Room = s.Yard.At(x, z), Position = new Vector3(x, y, z), Kind = MovingLightKind.Sweep, Colour = new Vector3(1.5f, 1.45f, 1.25f), Range = range,
            ConeDegrees = 26f, YawDegrees = yaw, PitchDegrees = -24f, SweepDegrees = sweep, PeriodSeconds = period, Spotlight = true,
        });
        Spot(Spotlights[0], 35.8f, 6.2f, 89.4f, 200f, 110f, 30f, 8f);
        Spot(Spotlights[1], 123.6f, 6.2f, 22.4f, 115f, 90f, 34f, 9f);
        Spot(Spotlights[2], 95f, 6.6f, 58f, 90f, 80f, 40f, 10f);

        string anywhere = far;

        // The tops of the firs, cut out against the sky, one row of them stood behind the dark of the
        // wood on every side. The board is one tile high, so no tree stands on another.
        const float TreesBase = 2f, TreesTop = 13f, TreesTile = TreesTop - TreesBase;
        b.Scenery("trees.north", anywhere, new Vector3(-4f, TreesBase, -0.6f), new Vector3(LandX + 4f, TreesTop, -0.4f), "treeline", TreesTile);
        b.Scenery("trees.south", anywhere, new Vector3(-4f, TreesBase, LandZ + 0.4f), new Vector3(LandX + 4f, TreesTop, LandZ + 0.6f), "treeline", TreesTile);
        b.Scenery("trees.west", anywhere, new Vector3(-0.6f, TreesBase, -4f), new Vector3(-0.4f, TreesTop, LandZ + 4f), "treeline", TreesTile);
        b.Scenery("trees.east", anywhere, new Vector3(LandX + 0.4f, TreesBase, -4f), new Vector3(LandX + 0.6f, TreesTop, LandZ + 4f), "treeline", TreesTile);

        // The flagpole is a thing on the ground where it stands: you walk round it.
        b.Prop("parade.flagpole", s.Yard.Holding(73.7f, 54.7f, 74.3f, 55.3f) is { Length: > 0 } pole ? pole : anywhere, new Vector3(73.92f, 0f, 54.92f), new Vector3(74.08f, 8.2f, 55.08f), "metal_panel", 1f);

        // Firs out in the snow between you and the wire: something to stand behind on the way down.
        // And in threes along the north and east sides, so that there too the wood begins before its edge.
        (float X, float Z)[] firs =
        [
            (12f, 100f), (22f, 96f), (9f, 84f), (20f, 76f), (48f, 104f), (62f, 110f), (58f, 99f), (84f, 106f), (104f, 101f), (20f, 52f), (12f, 34f),
            (40f, 6f), (44f, 9.5f), (47.5f, 5f), (90f, 7f), (94f, 10.4f), (98f, 5.6f), (124f, 8f), (128.6f, 11f),
            (138f, 20f), (142.4f, 24f), (139f, 29f), (140f, 50f), (144.4f, 54f), (138.4f, 58.6f), (140f, 98f), (144f, 102.6f), (136f, 104.6f), (120f, 104f),
        ];
        for (int i = 0; i < firs.Length; i++)
        {
            (float x, float z) = firs[i];
            string room = s.Yard.Holding(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
            if (room.Length == 0)
            {
                continue;
            }

            float foot = s.Yard.HeightAt(x, z);
            b.Prop($"fir.{i + 1}.trunk", room, new Vector3(x - 0.25f, foot - 0.3f, z - 0.25f), new Vector3(x + 0.25f, foot + 2.2f, z + 0.25f), "bark", 0.8f);
            // Three tiers of boughs, each smaller and turned against the one below, in a leaf pattern
            // with holes in it: a fir by its outline, not a box with a picture of trees on it.
            for (int tier = 0; tier < 3; tier++)
            {
                float half = 1.7f - tier * 0.5f, low = foot + 1.3f + tier * 1.3f;
                b.Scenery($"fir.{i + 1}.boughs.{tier + 1}", room, new Vector3(x - half, low, z - half), new Vector3(x + half, low + 1.5f, z + half), "foliage", 1.5f, yawDegrees: 12f + tier * 33f + i * 7f);
            }
        }

        // Cover inside the wire, off the paths: crates by the motor pool and behind the mess.
        // None on the lit road, none on a sentry's line.
        (string Id, float X, float Z, float Size)[] crates = [("wire", 40.2f, 87.9f, 1.1f), ("motor", 54.5f, 73f, 1f), ("mess", 99f, 26f, 1.2f), ("huts", 50f, 46.5f, 1f), ("hq", 88.4f, 70.4f, 1.1f)];
        foreach ((string id, float x, float z, float size) in crates)
        {
            string room = s.Yard.Holding(x - 0.3f, z - 0.3f, x + size + 0.3f, z + size + 0.3f);
            if (room.Length > 0)
            {
                b.Crate($"yard.crate.{id}", room, new Vector3(x, 0f, z), new Vector3(x + size, size, z + size), yawDegrees: 20f + 17f * id.Length);
            }
        }

        // The wash house is the one building you have to find: a painted board over its door, and a lamp on it.
        Cabin wash = s.Cabins["wash"];
        Vector3 overDoor = wash.Point(0f, -3.5f - Wall - 0.06f, 2.6f), beforeDoor = wash.Point(0f, -3.5f - Wall - 0.8f, 3.1f);
        string doorstep = s.Yard.At(beforeDoor.X, beforeDoor.Z);
        b.Scenery("wash.sign", doorstep, overDoor - new Vector3(0.4f, 0.4f, 0.04f), overDoor + new Vector3(0.4f, 0.4f, 0.04f), "sign_wash", 0.8f, wash.Yaw);
        b.Lamp("wash.door.lamp", doorstep, beforeDoor, WarmLamp, 5.5f);

        // Dead drop one, outside the cut in the wire: spare magazines. Dead drop two is in the motor pool:
        // a rifle and grenades for the way out. Carrying the rifle in uniform is your own look-out.
        b.Weapon("drop.wire", s.Yard.At(38f, 97f), new Vector3(38f, s.Yard.HeightAt(38f, 97f), 97f), "halden_s");

        // Left under a corner of tarpaulin weighted with a stone, not lying on bare snow.
        float dropY = s.Yard.HeightAt(38f, 97f);
        b.Scenery("drop.wire.tarp", s.Yard.At(38f, 97f), new Vector3(37.3f, dropY + 0.005f, 96.5f), new Vector3(38.5f, dropY + 0.05f, 97.6f), "cloth_olive", 1f, 20f);
        b.Scenery("drop.wire.stone", s.Yard.At(38f, 97f), new Vector3(37.4f, dropY, 96.6f), new Vector3(37.7f, dropY + 0.22f, 96.9f), "concrete_wall", 0.4f);
        b.Weapon("drop.motor.rifle", "motor", new Vector3(44.6f, 0f, 78.2f), "kolt_varga_74");
        b.Weapon("drop.motor.grenades", "motor", new Vector3(45.4f, 0f, 78.2f), "grenade");
        b.Carried("barracks.uniform", "soldier.wash", ItemKind.Uniform);

        // The side door's key hangs on a nail by the lockers, at a hand's height.
        b.Item("barracks.side_key", wash.Room, wash.Point(3.85f, 1.95f, 1.3f), ItemKind.Key);

        // The side door's lock is on the outside, where the man with the key needs it; from inside it opens by hand.
        b.Device(new DeviceDef { Id = "hq.side.lock", Room = s.Yard.At(115.2f, 72.7f), Position = new Vector3(115.2f, 1.2f, 72.33f), Kind = DeviceKind.KeyLock, Key = "barracks.side_key", Door = new Vector2(114f, 72.15f), Armoured = true });

        Vector3 start = new(18f, s.Yard.HeightAt(18f, 112f), 112f);
        b.Pad(StartPad, s.Yard.At(start.X, start.Z), start, -40f);
        b.Pad(HalcyonRig.StartPad, s.Yard.At(start.X, start.Z), start, -40f);
    }
}
