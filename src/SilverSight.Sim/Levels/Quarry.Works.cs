using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// What stands in the quarry: ladders, plant and rock to hide behind, the blasting store, the relay, the
// two helicopters and what is left of one, and the truck at the rim that takes you home.
public static partial class Quarry
{
    /// <summary>The relay's copier, its generator, and where a charge goes beside it.</summary>
    public const string Copy = "relay.copy", Power = "relay.power", ChargeSpot = "relay.charge";

    /// <summary>What the last switch gives: the copier wants it.</summary>
    public const string Unlocked = "relay.open";

    /// <summary>The paper in the blasting store: who bought the quarry.</summary>
    public const string Deed = "quarry_deed";

    /// <summary>The three switches, by the colour of their covers.</summary>
    public const string Red = "switch.red", Green = "switch.green", Blue = "switch.blue";

    /// <summary>The front of the relay's cabin, which faces north, and its two ends.</summary>
    public const float CabinFront = 70f, CabinWest = 88f, CabinEast = 97f;

    /// <summary>The ground round the lorry on the west rim, and how far along the rim it runs.</summary>
    public const string Yard = "rim.yard";

    /// <inheritdoc cref="Yard"/>
    public const float YardNorth = 54f, YardSouth = 69f;

    /// <summary>The helicopters, by id.</summary>
    public const string FirstHeli = "heli.1", SecondHeli = "heli.2", ThirdHeli = "heli.3";

    private static void BuildWorks(LevelBuilder b)
    {
        // Ladders: a quick way up the east side from the floor, and one by the blasting store.
        Ladder(b, "ladder.low", "floor", "low.e", LandX - FloorIn, 64f, FloorY, LowY);
        Ladder(b, "ladder.middle", "low.e", "middle.e", LandX - LowIn, 70f, LowY, MiddleY);
        Ladder(b, "ladder.store", "middle.w", "high.w", MiddleIn, 78f, MiddleY, HighY);
        Ladder(b, "ladder.home", "high.w", "rim.w.south", HighIn, 88f, HighY, RimY);
        BuildCover(b);
        BuildDressing(b);
        BuildConveyor(b);
        BuildStore(b);
        BuildWorkings(b);
        b.Item("west.vest", "high.w", new Vector3(13f, HighY, 33f), ItemKind.Armour);
        b.Item("road.vest", "low.s.west", new Vector3(47f, LowY, 88f), ItemKind.Armour);
        b.Weapon("floor.rifle", "floor", new Vector3(91f, FloorY, 49.6f), "kolt_varga_74");
        b.Weapon("road.rifle", "low.s.west", new Vector3(46f, LowY, 87.2f), "kolt_varga_74");
        b.Weapon("middle.rifle", "middle.e", new Vector3(132f, MiddleY, 65.2f), "kolt_varga_74");
        BuildMouths(b);
        BuildRelay(b);
        Helicopter(b, FirstHeli, "floor", new Vector3(102f, 21f, 57f));
        Helicopter(b, SecondHeli, "middle.e", new Vector3(131f, 29f, 48f));
        Helicopter(b, ThirdHeli, "high.s.west", new Vector3(30f, 34f, 113f));

        // The truck home, on the west rim.
        BuildTruck(b);
    }

    /// <summary>
    /// A ladder up a bench's east or west wall, and its head on the step above: its rails carried on over the edge, two
    /// striped posts and a striped sill, all alike, so that from above you can see where to climb down (Gavin, 28 Dec 2026).
    /// </summary>
    private static void Ladder(LevelBuilder b, string id, string lower, string upper, float x, float z, float foot, float head)
    {
        const float wide = 0.7f, post = 0.12f;
        b.Ladder(id, lower, new Vector2(x, z), new Vector2(x, z + wide), foot, head, "ladder");

        // Which way the upper step lies from the edge.
        float back = b.RoomOf(upper)!.Outline.Average(corner => corner.X) > x ? 1f : -1f;
        void Head(string part, float from, float y0, float z0, float to, float y1, float z1, string texture) =>
            b.Scenery($"{id}.{part}", upper, new Vector3(MathF.Min(x + back * from, x + back * to), head + y0, z0), new Vector3(MathF.Max(x + back * from, x + back * to), head + y1, z1), texture, 1f);

        foreach ((string side, float at) in ((string, float)[])[("n", z - post - 0.06f), ("s", z + wide + 0.06f)])
        {
            Head($"post.{side}", 0.02f, 0f, at, 0.02f + post, 1.7f, at + post, "hazard_stripes");
            Head($"rail.{side}", 0.1f, 1.02f, at + 0.03f, 1f, 1.09f, at + 0.09f, "gun_steel");
            Head($"rail.{side}.foot", 0.94f, 0f, at + 0.03f, 1f, 1.09f, at + 0.09f, "gun_steel");
        }

        Head("sill", 0f, 0f, z - 0.06f, 0.4f, 0.05f, z + wide + 0.06f, "hazard_stripes");
    }
    /// <summary>Rock and plant, so that no bench can be seen from end to end and none has to be crossed in the open.</summary>
    private static void BuildCover(LevelBuilder b)
    {
        (string Room, float X, float Z, float Wide, float Deep, float High, string Texture)[] cover =
        [
            ("rim.s", 40f, 122.4f, 5f, 2.4f, 2f, "crate_metal"), ("rim.s", 70f, 122f, 3f, 3f, 1.6f, "rockfall"),
            ("high.s.west", 48f, 113f, 6f, 2.6f, 2.4f, "digger"), ("high.s.west", 32f, 116.6f, 3f, 3f, 1.5f, "rockfall"),
            ("high.w", 18.4f, 100f, 3f, 3f, 1.7f, "rockfall"), ("high.w", 15.4f, 82f, 2.6f, 6f, 2.4f, "crate_metal"), ("high.w", 18.6f, 60f, 3f, 5f, 1.4f, "sandbags"), ("high.w", 14f, 36f, 3f, 3f, 1.8f, "rockfall"),
            ("high.n", 30f, 17f, 6f, 2.6f, 2.4f, "crate_metal"), ("high.n", 42f, 19f, 3f, 2.4f, 1.4f, "rockfall"), ("high.n", 78f, 13.4f, 3f, 3f, 1.6f, "rockfall"), ("high.n", 112f, 17f, 6f, 2.6f, 2.4f, "digger"),
            ("middle.n.east", 106f, 31f, 3f, 2.4f, 1.6f, "rockfall"), ("middle.n.east", 122f, 26f, 2.6f, 3f, 2f, "crate_wood"),
            ("middle.e", 134.6f, 56f, 3f, 3f, 1.7f, "rockfall"), ("middle.e", 130f, 70f, 2.6f, 6f, 2.4f, "crate_metal"), ("middle.e", 135f, 92f, 3f, 3f, 1.6f, "rockfall"),
            ("middle.s", 112f, 101f, 6f, 2.6f, 2.4f, "crate_metal"), ("middle.s", 84f, 104f, 3f, 2.4f, 1.5f, "rockfall"), ("middle.w", 26f, 88f, 3f, 3f, 1.6f, "rockfall"),
            ("low.s.west", 56f, 93.4f, 2.6f, 2.6f, 1.6f, "rockfall"), ("low.s.west", 42f, 91f, 3f, 3f, 1.8f, "crate_wood"), ("low.w", 43f, 62f, 2.6f, 5f, 2f, "crate_metal"), ("low.e", 121f, 76f, 3f, 3f, 1.7f, "rockfall"),
            ("floor", 62f, 60f, 4f, 3f, 1.8f, "rockfall"), ("floor", 78f, 66f, 6f, 2.8f, 2.6f, "crate_metal"), ("floor", 88f, 59f, 3f, 3f, 1.3f, "sandbags"), ("floor", 106f, 70f, 2.6f, 4f, 1.4f, "sandbags"), ("floor", 60f, 76f, 5f, 3f, 2f, "rockfall"), ("floor", 96f, 80f, 3f, 2.4f, 1.6f, "crate_wood"),
        ];
        for (int i = 0; i < cover.Length; i++)
        {
            (string room, float x, float z, float wide, float deep, float high, string texture) = cover[i];
            float y = b.RoomOf(room)?.FloorY ?? 0f;
            if (texture == "crate_metal")
            {
                DumpTruck(b, $"cover.{i + 1}", room, x, y, z, wide, deep);
                continue;
            }

            if (texture == "digger")
            {
                Digger(b, $"cover.{i + 1}", room, x, z);
                continue;
            }

            if (texture == "rockfall")
            {
                Rock3(b, $"cover.{i + 1}", room, x, z, wide, deep, high);
                continue;
            }

            ShadowOf(b, $"cover.{i + 1}", room, x + wide / 2f, z, deep, high);
            b.Prop($"cover.{i + 1}", room, new Vector3(x - wide / 2f, y, z - deep / 2f), new Vector3(x + wide / 2f, y + high, z + deep / 2f), texture, texture == "sandbags" ? 1f : 2f);
        }
    }

    /// <summary>A conveyor from the floor up to the low bench's edge, stopped: each length is a step the player can walk up, the first of them from the ground.</summary>
    private static void BuildConveyor(LevelBuilder b)
    {
        const int pieces = 17;
        const float west = 99f, z0 = 78.6f, z1 = 79.8f, along = (LandX - FloorIn - west) / pieces, rise = LowY / pieces, belt = 0.6f, rail = 0.22f;
        for (int i = 0; i < pieces; i++)
        {
            float x = west + i * along, top = (i + 1) * rise, foot = MathF.Max(0f, top - belt);
            b.Prop($"conveyor.{i + 1}", "floor", new Vector3(x, foot, z0), new Vector3(x + along, top, z1), "gun_black", 1f);
            foreach (float side in (float[])[z0 - 0.1f, z1])
            {
                b.Scenery($"conveyor.rail.{i + 1}.{side:0}", "floor", new Vector3(x, foot, side), new Vector3(x + along, top + rail, side + 0.1f), Yellow, 2f);
            }

            if (i % 3 == 2)
            {
                b.Prop($"conveyor.leg.n.{i + 1}", "floor", new Vector3(x + 0.3f, 0f, z0), new Vector3(x + 0.5f, foot, z0 + 0.2f), "gun_steel");
                b.Prop($"conveyor.leg.s.{i + 1}", "floor", new Vector3(x + 0.3f, 0f, z1 - 0.2f), new Vector3(x + 0.5f, foot, z1), "gun_steel");
            }
        }

        Shade(b, "conveyor", "floor", west, z0, LandX, z1, 0.03f);
    }

    /// <summary>The blasting store: three walls and a roof against the rock, open to the north, with the launcher in it.</summary>
    private static void BuildStore(LevelBuilder b)
    {
        const float x0 = MiddleIn + 0.4f, x1 = MiddleIn + 5.4f, z0 = 60f, z1 = 65f, thick = 0.25f, high = 2.8f;
        b.Prop("store.back", "middle.w", new Vector3(x0, MiddleY, z1 - thick), new Vector3(x1, MiddleY + high, z1), "timber_wall", 2f);
        b.Prop("store.west", "middle.w", new Vector3(x0, MiddleY, z0), new Vector3(x0 + thick, MiddleY + high, z1 - thick), "timber_wall", 2f);
        b.Prop("store.east", "middle.w", new Vector3(x1 - thick, MiddleY, z0), new Vector3(x1, MiddleY + high, z1 - thick), "timber_wall", 2f);
        b.Scenery("store.roof", "middle.w", new Vector3(x0 - 0.2f, MiddleY + high, z0 - 0.4f), new Vector3(x1 + 0.2f, MiddleY + high + 0.12f, z1 + 0.2f), "hull_plate", 2f);
        b.Prop("store.bench", "middle.w", new Vector3(x0 + 0.6f, MiddleY, z1 - 1.6f), new Vector3(x1 - 0.6f, MiddleY + 0.85f, z1 - 0.85f), "crate_wood", 1f);
        b.Weapon("store.anvil", "middle.w", new Vector3(24.2f, MiddleY + 0.9f, z1 - 1.22f), "anvil");
        b.Item(Deed, "middle.w", new Vector3(25.2f, MiddleY + 0.9f, z1 - 1.22f), ItemKind.Quest);
        b.Item("store.vest", "middle.w", new Vector3(23.6f, MiddleY, z0 + 1f), ItemKind.Armour);
        b.Item("low.vest", "low.e", new Vector3(116f, LowY, 80f), ItemKind.Armour);
        b.Item("high.vest", "high.n", new Vector3(63f, HighY, 17f), ItemKind.Armour);
        b.Item("middle.vest", "middle.e", new Vector3(132f, MiddleY, 64f), ItemKind.Armour);
    }

    /// <summary>The relay: a mast with a cabin at its foot, three switches and a copier on its front, and its generator at one end.</summary>
    private static void BuildRelay(LevelBuilder b)
    {
        b.Prop("relay.cabin", "floor", new Vector3(CabinWest, FloorY, CabinFront), new Vector3(CabinEast, FloorY + 3f, CabinFront + 4f), "metal_panel", 2f);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? 91f : 93.6f, z = i < 2 ? 70.8f : 73f;
            b.Scenery($"relay.leg.{i + 1}", "floor", new Vector3(x, 3f, z), new Vector3(x + 0.2f, 21f, z + 0.2f), "gun_steel");
        }

        for (int i = 0; i < 6; i++)
        {
            b.Scenery($"relay.brace.{i + 1}", "floor", new Vector3(91f, 5f + i * 3f, 70.8f), new Vector3(93.8f, 5.15f + i * 3f, 73.2f), "gun_steel");
        }

        float front = CabinFront - 0.06f;
        BuildRelayYard(b);
        b.Button(Red, "floor", new Vector3(89.4f, 1.35f, front), ButtonAction.Switch, "switch_red", "THROW THE RED SWITCH");
        b.Button(Green, "floor", new Vector3(90.8f, 1.35f, front), ButtonAction.Switch, "switch_green", "THROW THE GREEN SWITCH");
        b.Button(Blue, "floor", new Vector3(92.2f, 1.35f, front), ButtonAction.Switch, "switch_blue", "THROW THE BLUE SWITCH");
        b.Device(new DeviceDef
        {
            Id = Copy, Room = "floor", Position = new Vector3(94.6f, 1.3f, front), Kind = DeviceKind.Recorder, UseSeconds = 5f, Needed = true, Armoured = true,
            Says = new DeviceWords("COPY THE BEARINGS", "COPIED", "YOU HAVE THE BEARINGS"), Wants = Unlocked, WantsPrompt = "THREE SWITCHES FIRST",
        });
        b.Device(new DeviceDef { Id = Power, Room = "floor", Position = new Vector3(98f, 0.6f, 72f), Kind = DeviceKind.Generator, ChargeOnly = true });
        b.Device(new DeviceDef { Id = ChargeSpot, Room = "floor", Position = new Vector3(97.06f, 1.1f, 71.4f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 10f });
    }

    /// <summary>The relay's fence, its dish, the board its switches are on, and the cable from its generator.</summary>
    private static void BuildRelayYard(LevelBuilder b)
    {
        b.Scenery("relay.board", "floor", new Vector3(88.8f, 0.8f, CabinFront - 0.03f), new Vector3(95.4f, 2.5f, CabinFront), "gun_black", 2f);
        foreach ((string colour, float x) in ((string, float)[])[("red", 89.4f), ("green", 90.8f), ("blue", 92.2f)])
        {
            b.Scenery($"relay.plate.{colour}", "floor", new Vector3(x - 0.34f, 1.72f, CabinFront - 0.07f), new Vector3(x + 0.34f, 2.2f, CabinFront - 0.03f), $"switch_{colour}", 1f);
        }

        b.Scenery("relay.sign", "floor", new Vector3(91.4f, 2.62f, CabinFront - 0.05f), new Vector3(93.4f, 3.4f, CabinFront), "sign_relay_glow", 2f);
        b.Scenery("relay.dish", "floor", new Vector3(90.4f, 15f, 70.3f), new Vector3(94.4f, 18.4f, 70.6f), "dome_white", 3.4f, 12f);
        b.Scenery("relay.cable", "floor", new Vector3(CabinEast, 0f, 72.9f), new Vector3(98.4f, 0.1f, 73f), "gun_black", 1f);
        b.Scenery("relay.power.sign", "floor", new Vector3(CabinEast, 1.5f, 72.2f), new Vector3(CabinEast + 0.04f, 2.3f, 73f), "sign_danger", 0.8f);

        // Posts and two rails, open in the middle of the north side and at the generator's end.
        (float X0, float Z0, float X1, float Z1)[] runs = [(85.5f, 65f, 90.5f, 65f), (97.5f, 65f, 101f, 65f), (85.5f, 65f, 85.5f, 76.6f), (85.5f, 76.6f, 101f, 76.6f), (101f, 65f, 101f, 69.4f)];
        for (int i = 0; i < runs.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = runs[i];
            foreach (float up in (float[])[0.55f, 1.05f])
            {
                b.Prop($"relay.rail.{i + 1}.{up:0.00}", "floor", new Vector3(x0 - 0.04f, up, z0 - 0.04f), new Vector3(x1 + 0.04f, up + 0.09f, z1 + 0.04f), "hazard_stripes", 1f);
            }

            int posts = Math.Max(1, (int)(MathF.Max(x1 - x0, z1 - z0) / 2.5f));
            for (int p = 0; p <= posts; p++)
            {
                float share = p / (float)posts, x = x0 + (x1 - x0) * share, z = z0 + (z1 - z0) * share;
                b.Scenery($"relay.post.{i + 1}.{p + 1}", "floor", new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, 1.3f, z + 0.06f), "gun_steel");
            }
        }
    }

    /// <summary>
    /// A helicopter where it hovers: one box, which is what its ropes hang from and a rocket strikes. What it looks like is
    /// the game's own model (HelicopterView), nose to the north where it hangs.
    /// </summary>
    private static void Helicopter(LevelBuilder b, string id, string room, Vector3 at) =>
        b.Scenery($"{id}.body", room, at + new Vector3(-1.1f, 0f, -2.4f), at + new Vector3(1.1f, 2.1f, 2.4f), "gun_black", 1.6f);

    /// <summary>Where each comes down: the floor's west end, away from the relay and the way out.</summary>
    private static Vector3 CrashOf(string id) => id == FirstHeli ? new Vector3(53f, FloorY, 78f) : id == SecondHeli ? new Vector3(66f, FloorY, 71f) : new Vector3(56f, FloorY, 60f);

    /// <summary>
    /// Three (Gavin, 28 Dec 2026), one after another: each brings its men, then stays and fights until it is brought down, its
    /// pilot is shot, or it has nobody left for its gun.
    /// </summary>
    private static readonly HelicopterDef[] Helicopters =
    [
        new(FirstHeli, FirstHeli + ".", FirstHeli + ".body")
        {
            After = "bearings", AfterSeconds = 7f, From = new Vector3(70f, 26f, -90f), Away = new Vector3(-90f, 30f, -60f),
            CrashAt = CrashOf(FirstHeli), Message = "A HELICOPTER, FROM THE NORTH", Gunners = DoorGunners, Round = Middle, Clear = Mast,
        },
        new(SecondHeli, SecondHeli + ".", SecondHeli + ".body")
        {
            // Not before the player is on the middle bench or higher.
            After = "bearings", AfterSeconds = 20f, Follows = FirstHeli, Boxes = [[0f, 0f, LandX, LowIn], [0f, 0f, LowIn, LandZ], [LandX - LowIn, 0f, LandX, LandZ], [0f, LandZ - LowIn, LandX, LandZ]],
            From = new Vector3(90f, 24f, -50f), Away = new Vector3(90f, 30f, 60f), CrashAt = CrashOf(SecondHeli), Message = "ANOTHER ONE, FROM THE EAST", Gunners = DoorGunners, Round = Middle, Clear = Mast,
        },
        new(ThirdHeli, ThirdHeli + ".", ThirdHeli + ".body")
        {
            // Not before the player is on the high bench or the rim, by whichever way.
            After = "bearings", AfterSeconds = 20f, Follows = SecondHeli, Boxes = [[0f, 0f, LandX, MiddleIn], [0f, 0f, MiddleIn, LandZ], [LandX - MiddleIn, 0f, LandX, LandZ], [0f, LandZ - MiddleIn, LandX, LandZ]],
            From = new Vector3(-90f, 20f, -40f), Away = new Vector3(80f, 34f, 70f), CrashAt = CrashOf(ThirdHeli), Message = "A THIRD, OUT OF THE SUN", Gunners = DoorGunners, Round = Middle, Clear = Mast,
        },
    ];

    /// <summary>How many men each has for its gun, and the middle of the pit, which they fight over. A first guess.</summary>
    private const int DoorGunners = 3;

    // Properties and not fields: the list above is made before any field written below it, and would find it empty.
    private static Vector3 Middle => new(LandX / 2f, 0f, LandZ / 2f);

    /// <summary>The relay's mast, and how far a rotor has to keep from it.</summary>
    private static Vector3 Mast => new(92.4f, 8f, 72f);
    private static DropDef[] Drops(LevelBuilder b)
    {
        b.Pad("lot.1.land", "floor", new Vector3(102f, FloorY, 57f), FaceSouth);
        b.Pad("lot.2.land", "middle.e", new Vector3(131f, MiddleY, 48f), FaceSouth);
        b.Pad("lot.3.land", "high.s.west", new Vector3(30f, HighY, 113f), FaceNorth);
        return
        [
            new DropDef(FirstLot, Ropes(FirstHeli, "lot.1.land", 21f)) { Helicopter = FirstHeli, WarnSeconds = 1.2f },
            new DropDef(SecondLot, Ropes(SecondHeli, "lot.2.land", 29f)) { Helicopter = SecondHeli, WarnSeconds = 1.2f },
            new DropDef(ThirdLot, Ropes(ThirdHeli, "lot.3.land", 34f)) { Helicopter = ThirdHeli, WarnSeconds = 1.2f },
        ];

        static DropLine[] Ropes(string id, string pad, float y) =>
        [
            new DropLine(pad, y) { From = id + ".body", Offset = new Vector3(-1.5f, 0f, 0f) },
            new DropLine(pad, y) { From = id + ".body", Offset = new Vector3(1.5f, 0f, 0f) },
        ];
    }
}
