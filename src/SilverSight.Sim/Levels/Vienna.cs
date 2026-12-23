using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// VIENNA, the third mission (CAMPAIGN 3 ◆): a canal quay and the old streets behind it at dusk. You meet
/// the contact at the rail; he is shot from across the water; the police are called to look for whoever
/// was standing over him; and you get to the safe house, number 14, by the lit streets, the dark towpath,
/// or three locked courtyards that the dead man's key opens.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the ground is at 0. The land is 160 by 120 metres. The canal runs along
/// the north edge behind a rail; the quay is south of it; the town is blocks with streets between, three
/// of them set at an angle so no two streets quite line up (Gavin's layout A, and his note on BARRACKS
/// that it should not feel orthogonal). The safe house is in the south-east corner.
/// </para>
/// <para>
/// The open ground is written by <see cref="Yard"/>. The people and the mission are in
/// <c>Vienna.People.cs</c>. The streets are invented: no real square or building is copied.
/// </para>
/// </remarks>
public static partial class Vienna
{
    /// <summary>The pad the mission starts at: the west end of the quay.</summary>
    public const string StartPad = "bay.vienna";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "vienna";

    /// <summary>The size of the land, and where the rail along the canal runs.</summary>
    public const float LandX = 160f, LandZ = 120f, RailZ = 12f;

    /// <summary>The height the street fronts are built to as walls, and the height they are drawn to above that.</summary>
    public const float WallTop = 3.6f, RoofTop = 11f;

    /// <summary>The room that is the safe house, and the three courtyards west to east.</summary>
    public const string SafeHouse = "safehouse";

    /// <inheritdoc cref="SafeHouse"/>
    public static IReadOnlyList<string> Courtyards { get; } = ["court.1", "court.2", "court.3"];

    /// <summary>Where the contact waits, at the rail.</summary>
    public static readonly Vector3 Meeting = new(26f, 0f, 14.2f);

    private const float Wall = 0.3f, Ceiling = 3f, Probe = Wall / 2f + 0.06f;

    private static readonly RoomLook Street = new("facade_town", "cobbles", "cobbles");
    private static readonly RoomLook Court = new("concrete_wall", "cobbles", "cobbles");
    private static readonly RoomLook Parlour = new("carriage_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Frame = new("door_frame", "cobbles", "door_frame");

    /// <summary>
    /// Dusk: enough to see the street by, and still under the line the police count as dark
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>), so anywhere without a lamp hides you. A first guess.
    /// </summary>
    public static readonly Vector3 Dusk = new(0.17f, 0.145f, 0.16f);

    private static readonly Vector3 Haze = new(0.11f, 0.075f, 0.085f);
    private static readonly Vector3 GasLamp = new(1.8f, 1.35f, 0.75f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Gate = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.7f) { Locked = true, HoldSeconds = 8f };

    /// <summary>A block of houses that stands square: where it is on the ground.</summary>
    private static readonly (string Id, float X0, float Z0, float X1, float Z1)[] Blocks =
    [
        ("block.west", 6f, 22f, 38f, 48f),
        ("block.square.west", 6f, 55f, 32f, 81f),
        ("block.south.west", 6f, 88f, 58f, 114f),
        ("block.safe.west", 124f, 88f, 127.7f, 114f),
        ("block.safe.east", 142.3f, 88f, 146f, 114f),
        ("block.safe.south", 127.7f, 100.3f, 142.3f, 114f),
    ];

    /// <summary>
    /// A block, or the church, set at an angle: its middle, its size, and how far it is turned. The
    /// ground takes turns of 10 to 80 degrees and no others (<see cref="Yard.Angled"/> clamps, which is
    /// how the first build came to have walls at one angle and upper floors at another): a lean the
    /// other way is a turn of nearly ninety with the width and depth changed over.
    /// </summary>
    private static readonly (string Id, float X, float Z, float Width, float Depth, float Yaw, float Top)[] Turned =
    [
        ("block.east", 124f, 35f, 44f, 22f, 12f, RoofTop),
        ("block.square.east", 125f, 69f, 22f, 36f, 78f, RoofTop),
        ("block.south", 92f, 101f, 46f, 20f, 10f, RoofTop),
        ("church", 76f, 68f, 14f, 20f, 18f, 14f),
    ];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Yard yard = new(b, "street", 0f, 0f, LandX, LandZ, 0f, WallTop, Street, room => room with
        {
            Ambient = Dusk,
            Fog = new FogDef(Haze, 20f, 110f),
            LightCell = 2f,
            TextureMetres = WallTop,
        })
        {
            EdgeTexture = "facade_town",
            FenceTexture = "railing",
            FenceHeight = 1.1f,
        };

        // The rail along the water, the whole length of the quay.
        yard.Fence("quay.rail", 0f, RailZ, LandX, RailZ);

        foreach ((string id, float x0, float z0, float x1, float z1) in Blocks)
        {
            yard.Solid(id, x0, z0, x1, z1, "facade_town");
        }

        foreach ((string id, float x, float z, float width, float depth, float yaw, _) in Turned)
        {
            yard.Angled(id, new Vector2(x, z), width, depth, yaw, id == "church" ? "concrete_wall" : "facade_town");
        }

        // The courtyards are one walled block; the safe house is a room with a front on the lane.
        yard.Solid("courts", 46.7f, 22.3f, 93.3f, 44.3f, "concrete_wall");
        yard.Solid(SafeHouse, 127.7f, 88f, 142.3f, 100.3f, "facade_town");
        yard.Build();

        BuildCourtyards(b, yard, trouble);
        BuildSafeHouse(b, yard, trouble);
        BuildSkyline(b, yard);
        BuildRoofs(b, yard, trouble);
        BuildStreets(b, yard, trouble);
        BuildDressing(b, yard, trouble);
        BuildPeople(b, yard, trouble);
        BuildMission(b);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            // The last of the light in the west, and the canal's water for what lies beyond the roofs.
            Sky = new SkyDef(new Vector3(0.09f, 0.09f, 0.2f), new Vector3(0.44f, 0.22f, 0.13f), -0.8f, "sea", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Cuts a door from a room through to the street beside it.</summary>
    private static void StreetDoor(LevelBuilder b, Yard yard, List<string> trouble, string room, float x, float z, float width, DoorDef? door)
    {
        string ground = string.Empty;
        foreach ((float dx, float dz) in ((float, float)[])[(Probe, 0f), (-Probe, 0f), (0f, Probe), (0f, -Probe)])
        {
            ground = ground.Length > 0 ? ground : yard.At(x + dx, z + dz);
        }

        if (ground.Length == 0 || b.Doorway(ground, room, new Vector2(x, z), width, 2.1f, Frame, door).Count == 0)
        {
            trouble.Add($"The street door of '{room}' at ({x}, {z}) has no street to open onto.");
        }
    }

    /// <summary>
    /// Three walled yards in a row behind the quay, dark, with washing and handcarts. The gate from the
    /// arcade street and the door from the alley are both locked from the street, and the dead man's key
    /// opens either; from inside they open by hand. So they are a way through for someone who went back
    /// to the body, and for nobody else.
    /// </summary>
    private static void BuildCourtyards(LevelBuilder b, Yard yard, List<string> trouble)
    {
        RoomDef Open(RoomDef room) => room with { OpenSky = true, Ambient = Dusk, Fog = new FogDef(Haze, 20f, 110f), LightCell = 2f, TextureMetres = WallTop };
        (float X0, float X1)[] spans = [(47f, 62f), (62.3f, 77.3f), (77.6f, 93f)];
        for (int i = 0; i < spans.Length; i++)
        {
            b.Box(Courtyards[i], spans[i].X0, 22.6f, spans[i].X1, 44f, 0f, WallTop, Court, Open);
        }

        b.Doorway(Courtyards[0], Courtyards[1], new Vector2(62.15f, 30f), 1.3f, 2.1f, Frame, Wooden);
        b.Doorway(Courtyards[1], Courtyards[2], new Vector2(77.45f, 38f), 1.3f, 2.1f, Frame, Wooden);
        StreetDoor(b, yard, trouble, Courtyards[0], 46.85f, 34f, 1.4f, Gate);
        StreetDoor(b, yard, trouble, Courtyards[2], 93.15f, 30f, 1.2f, Gate);
        b.Device(new DeviceDef { Id = "court.gate.lock", Room = yard.At(46.2f, 35.4f), Position = new Vector3(46.67f, 1.2f, 35.4f), Kind = DeviceKind.KeyLock, Key = "vienna.key", Door = new Vector2(46.85f, 34f) });
        b.Device(new DeviceDef { Id = "court.alley.lock", Room = yard.At(93.8f, 31.4f), Position = new Vector3(93.33f, 1.2f, 31.4f), Kind = DeviceKind.KeyLock, Key = "vienna.key", Door = new Vector2(93.15f, 30f) });

        // What is in them: things to stand behind, and one lamp over a cellar door in the middle yard.
        b.Prop("court.1.cart", Courtyards[0], new Vector3(50f, 0f, 25f), new Vector3(52.4f, 1.1f, 26.4f), "crate_wood", 1.2f, 24f);
        b.Prop("court.1.bush", Courtyards[0], new Vector3(55f, 0f, 40.4f), new Vector3(59f, 1.2f, 42f), "foliage", 1.2f);
        b.Crate("court.1.crates", Courtyards[0], new Vector3(48f, 0f, 41f), new Vector3(49.2f, 1.2f, 42.2f), yawDegrees: 15f);
        b.Prop("court.2.well", Courtyards[1], new Vector3(68.6f, 0f, 31.6f), new Vector3(70.6f, 0.9f, 33.6f), "concrete_wall", 1f, 30f);
        b.Prop("court.2.washing", Courtyards[1], new Vector3(64f, 1.5f, 26f), new Vector3(76f, 2.3f, 26.1f), "cloth_white", 1.5f);
        b.Prop("court.2.bush", Courtyards[1], new Vector3(72f, 0f, 41f), new Vector3(76f, 1.2f, 42.6f), "foliage", 1.2f);
        b.Lamp("court.2.lamp", Courtyards[1], new Vector3(69.8f, 2.9f, 23.2f), WarmLamp, 5f);
        b.Prop("court.3.barrels", Courtyards[2], new Vector3(79f, 0f, 24f), new Vector3(81f, 1.1f, 25.2f), "drum", 1f);
        b.Prop("court.3.cart", Courtyards[2], new Vector3(85f, 0f, 39f), new Vector3(87.6f, 1.1f, 40.5f), "crate_wood", 1.2f, -20f);
        b.Prop("court.3.bush", Courtyards[2], new Vector3(88f, 0f, 24f), new Vector3(92f, 1.2f, 25.6f), "foliage", 1.2f);
    }

    /// <summary>Number 14: one room behind a front door on the lane. The mission ends when you are inside.</summary>
    private static void BuildSafeHouse(LevelBuilder b, Yard yard, List<string> trouble)
    {
        // A front room, not a hall: eight metres by seven, lit warm, with what a room kept ready has in it.
        b.Box(SafeHouse, 131f, 88.3f, 139f, 95.3f, 0f, Ceiling, Parlour, room => room with { Ambient = new Vector3(0.15f, 0.13f, 0.11f), TextureMetres = 2.55f });
        StreetDoor(b, yard, trouble, SafeHouse, 135f, 88.15f, 1.2f, Wooden);
        b.Lamp("safehouse.lamp", SafeHouse, new Vector3(135f, Ceiling - 0.15f, 92f), WarmLamp, 7.5f);
        b.Prop("safehouse.table", SafeHouse, new Vector3(135.8f, 0f, 92.2f), new Vector3(137.8f, 0.8f, 93.4f), "timber_wall", 1.2f);
        b.Prop("safehouse.chair.1", SafeHouse, new Vector3(135.1f, 0f, 92.5f), new Vector3(135.6f, 0.45f, 93f), "timber_wall", 0.6f);
        b.Prop("safehouse.chair.2", SafeHouse, new Vector3(136.5f, 0f, 93.6f), new Vector3(137f, 0.45f, 94.1f), "timber_wall", 0.6f);
        b.Prop("safehouse.wireless", SafeHouse, new Vector3(136.9f, 0.8f, 92.4f), new Vector3(137.6f, 1.2f, 92.9f), "console", 0.6f);
        b.Prop("safehouse.stove", SafeHouse, new Vector3(131.2f, 0f, 93.6f), new Vector3(132.2f, 1.3f, 95.1f), "hull_rust", 1f);
        b.Prop("safehouse.dresser", SafeHouse, new Vector3(138.1f, 0f, 89.2f), new Vector3(138.8f, 1.9f, 91.6f), "timber_wall", 1f);
        b.Prop("safehouse.bed", SafeHouse, new Vector3(131.2f, 0f, 88.6f), new Vector3(133.2f, 0.55f, 89.6f), "cloth_white", 1f);
        b.Scenery("safehouse.rug", SafeHouse, new Vector3(132.6f, 0.005f, 90.2f), new Vector3(136.2f, 0.02f, 92f), "cloth_orange", 1.5f);
        b.Scenery("safehouse.picture", SafeHouse, new Vector3(133.6f, 1.4f, 95.24f), new Vector3(135f, 2.3f, 95.28f), "window_lit", 1f);

        // The number on the door, and the lamp over it: the one front you are looking for.
        string step = yard.At(135f, 87.4f);
        b.Scenery("safehouse.number", step, new Vector3(136f, 1.5f, 87.94f), new Vector3(136.5f, 2f, 87.99f), "sign_14", 0.5f);
        b.Lamp("safehouse.door.lamp", step, new Vector3(135f, 2.7f, 87.4f), WarmLamp, 4.5f);
    }

    /// <summary>The roofs you can get onto: the two turned blocks on the east side, north then south.</summary>
    public static IReadOnlyList<string> Roofs { get; } = ["roof.east", "roof.square.east"];

    /// <summary>The height of a roof you can walk on: the top of the slab drawn over the block.</summary>
    public const float RoofWalkY = RoofTop + 0.3f;

    /// <summary>
    /// The way over the tiles (layout A's third route). Each of the two turned blocks on the east side
    /// has a fire ladder up one face and down another: up from the alley and down into the lane, then
    /// up from the lane and down into the street number 14 is in. Nobody in a uniform climbs. Chimney
    /// stacks to keep behind; the lamps are all below you.
    /// </summary>
    private static void BuildRoofs(LevelBuilder b, Yard yard, List<string> trouble)
    {
        // (roof, the block it is on, [ladder: along the face, which face (0 north, 1 east, 2 south, 3 west)]).
        (string Roof, int Block, (float Along, int Face)[] Ladders)[] roofs =
        [
            (Roofs[0], 0, [(4.5f, 3), (14.5f, 2)]),

            // This block is turned nearly a quarter: its own east face looks north and its west face south.
            (Roofs[1], 1, [(8f, 1), (4f, 3)]),
        ];
        foreach ((string roof, int block, (float Along, int Face)[] ladders) in roofs)
        {
            (_, float cx, float cz, float width, float depth, float yaw, _) = Turned[block];
            (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
            Vector2 Point(float x, float z) => new(cx + x * cos + z * sin, cz - x * sin + z * cos);

            b.Turned(roof, new Vector2(cx, cz), width, depth, yaw, RoofWalkY, RoofWalkY + 0.3f, new RoomLook("hull_plate", "hull_plate", "hull_plate"), room => room with
            {
                OpenSky = true, Ambient = Dusk, Fog = new FogDef(Haze, 20f, 110f), LightCell = 2f,
            });

            for (int i = 0; i < ladders.Length; i++)
            {
                (float along, int face) = ladders[i];
                float halfW = width / 2f, halfD = depth / 2f, out1 = 0.6f;
                (Vector2 a, Vector2 c, Vector2 foot) = face switch
                {
                    0 => (Point(along - 0.4f, -halfD), Point(along + 0.4f, -halfD), Point(along, -halfD - out1)),
                    1 => (Point(halfW, along - 0.4f), Point(halfW, along + 0.4f), Point(halfW + out1, along)),
                    2 => (Point(along - 0.4f, halfD), Point(along + 0.4f, halfD), Point(along, halfD + out1)),
                    _ => (Point(-halfW, along - 0.4f), Point(-halfW, along + 0.4f), Point(-halfW - out1, along)),
                };
                string ground = yard.At(foot.X, foot.Y);
                if (ground.Length == 0)
                {
                    trouble.Add($"The fire ladder {i + 1} of '{roof}' at ({foot.X:0.0}, {foot.Y:0.0}) has no street at its foot.");
                    continue;
                }

                b.Link(ground, roof);
                b.Ladder($"{roof}.ladder.{i + 1}", ground, a, c, 0f, RoofWalkY, "ladder");
            }

            // Chimney stacks, three to a roof, and a skylight's box.
            foreach ((float x, float z) in new[] { (-width / 4f, -3f), (2f, 3.5f), (width / 4f, -4f) })
            {
                Vector2 at = Point(x, z);
                b.Prop($"{roof}.chimney.{x:0}", roof, new Vector3(at.X - 0.7f, RoofWalkY, at.Y - 0.5f), new Vector3(at.X + 0.7f, RoofWalkY + 1.7f, at.Y + 0.5f), "concrete_wall", 1.2f, yaw);
            }

            Vector2 light = Point(-width / 8f, 5f);
            b.Prop($"{roof}.skylight", roof, new Vector3(light.X - 1f, RoofWalkY, light.Y - 0.7f), new Vector3(light.X + 1f, RoofWalkY + 0.5f, light.Y + 0.7f), "window_lit", 1.4f, yaw);
        }
    }

    /// <summary>
    /// What is only looked at: the upper floors of every block, the church's tower, the far bank, the
    /// water, and two bridges over the canal that put the towpath under them in shadow.
    /// </summary>
    private static void BuildSkyline(LevelBuilder b, Yard yard)
    {
        string anywhere = yard.At(3f, 17f);
        foreach ((string id, float x0, float z0, float x1, float z1) in Blocks)
        {
            b.Scenery(id + ".upper", anywhere, new Vector3(x0, WallTop, z0), new Vector3(x1, RoofTop, z1), "facade_town", WallTop);
            b.Scenery(id + ".roof", anywhere, new Vector3(x0 - 0.5f, RoofTop, z0 - 0.5f), new Vector3(x1 + 0.5f, RoofTop + 0.3f, z1 + 0.5f), "hull_plate", 3f);
        }

        foreach ((string id, float x, float z, float width, float depth, float yaw, float top) in Turned)
        {
            string texture = id == "church" ? "concrete_wall" : "facade_town";
            b.Scenery(id + ".upper", anywhere, new Vector3(x - width / 2f, WallTop, z - depth / 2f), new Vector3(x + width / 2f, top, z + depth / 2f), texture, WallTop, yaw);
            b.Scenery(id + ".roof", anywhere, new Vector3(x - width / 2f - 0.5f, top, z - depth / 2f - 0.5f), new Vector3(x + width / 2f + 0.5f, top + 0.3f, z + depth / 2f + 0.5f), "hull_plate", 3f, yaw);
        }

        b.Scenery("church.tower", anywhere, new Vector3(73f, 14f, 58.5f), new Vector3(79f, 24f, 64.5f), "concrete_wall", 3f, 18f);
        b.Scenery("safehouse.upper", anywhere, new Vector3(127.7f, WallTop, 88f), new Vector3(142.3f, RoofTop, 100.3f), "facade_town", WallTop);


        // The town goes on past the edge of the land on every side, and over the water.
        b.Scenery("edge.north", anywhere, new Vector3(-4f, WallTop, -6f), new Vector3(LandX + 4f, RoofTop + 1f, 0f), "facade_town", WallTop);
        b.Scenery("edge.south", anywhere, new Vector3(-4f, WallTop, LandZ), new Vector3(LandX + 4f, RoofTop, LandZ + 6f), "facade_town", WallTop);
        b.Scenery("edge.west", anywhere, new Vector3(-6f, WallTop, 0f), new Vector3(0f, RoofTop, LandZ), "facade_town", WallTop);
        b.Scenery("edge.east", anywhere, new Vector3(LandX, WallTop, 0f), new Vector3(LandX + 6f, RoofTop, LandZ), "facade_town", WallTop);

        // The canal: water from a pavement's width off the far wall to the rail, a hand below the quay.
        b.Scenery("canal.water", anywhere, new Vector3(0f, 0.02f, 3f), new Vector3(LandX, 0.05f, RailZ - 0.2f), "sea", 6f);
        foreach ((string id, float x) in new[] { ("west", 78f), ("east", 118f) })
        {
            // Each bridge carries a street over the quay on four piers and in between the houses.

            b.Scenery($"bridge.{id}.deck", anywhere, new Vector3(x, 3.3f, 0f), new Vector3(x + 6f, 3.9f, 22f), "concrete_wall", 3f);
            b.Scenery($"bridge.{id}.rail.w", anywhere, new Vector3(x, 3.9f, 0f), new Vector3(x + 0.2f, 4.8f, 22f), "railing", 1f);
            b.Scenery($"bridge.{id}.rail.e", anywhere, new Vector3(x + 5.8f, 3.9f, 0f), new Vector3(x + 6f, 4.8f, 22f), "railing", 1f);
        }
    }

    /// <summary>
    /// What stands in the streets. Gas lamps on the quay's west end, the arcade street, the square and
    /// the east road, and none on the towpath, in the alley or down the lanes: a lit way and a dark way
    /// to everywhere. Bushes in planters, carts and barrels to get behind as a patrol goes by.
    /// </summary>
    private static void BuildStreets(LevelBuilder b, Yard yard, List<string> trouble)
    {
        (float X, float Z)[] lamps =
        [
            (10f, 19f), (26f, 19f), (42f, 19f), (58f, 19f),
            (42f, 32f), (42f, 46f),
            (40f, 58f), (56f, 78f), (62f, 56f), (92f, 58f), (98f, 78f),
            (152f, 24f), (152f, 34f), (152f, 44f), (152f, 54f), (152f, 64f), (152f, 74f), (152f, 84f),
            (136f, 85f), (112f, 85f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            (float x, float z) = lamps[i];
            string room = yard.At(x, z);
            if (room.Length == 0)
            {
                trouble.Add($"Street lamp {i + 1} at ({x}, {z}) is not in a street.");
                continue;
            }

            b.Lamp($"street.lamp.{i + 1}", room, new Vector3(x, 3.6f, z), GasLamp, 13f);
            // The post stops half a metre under the lamp: up to it, it shadowed its own foot (BARRACKS' review).
            b.Scenery($"street.post.{i + 1}", room, new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, 3.1f, z + 0.06f), "hull_rust");
        }

        // Somewhere to hide every twenty metres or so, off the lit line: (id, x, z, width, depth, height, texture, yaw).
        (string Id, float X, float Z, float W, float D, float H, string Texture, float Yaw)[] cover =
        [
            ("quay.crates", 66f, 20f, 1.2f, 1.2f, 1.2f, "crate_wood", 20f), ("quay.bollards", 72f, 13f, 2.4f, 0.8f, 0.9f, "hull_rust", 0f),
            ("quay.nets", 90f, 19.6f, 3f, 1.4f, 1.1f, "cloth_grey", 8f), ("quay.barrels", 104f, 13f, 2f, 1f, 1.1f, "drum", 0f),
            ("quay.bush.1", 112f, 20f, 4f, 1.4f, 1.2f, "foliage", 4f), ("quay.boat", 132f, 13.2f, 4.5f, 1.6f, 0.9f, "crate_wood", 6f),
            ("quay.bush.2", 142f, 19f, 3f, 1.4f, 1.2f, "foliage", -10f),
            ("alley.bins", 94f, 36f, 1f, 2.4f, 1.2f, "crate_metal", 0f), ("alley.cart", 98.6f, 46f, 1.2f, 2.4f, 1.1f, "crate_wood", 12f),
            ("lane.bush.1", 20f, 49.4f, 4f, 1.2f, 1.2f, "foliage", 0f), ("lane.crates", 70f, 46.4f, 1.2f, 1.2f, 1.2f, "crate_wood", 30f),
            ("lane.bush.2", 110f, 50.4f, 3.4f, 1.2f, 1.2f, "foliage", 6f),
            ("square.planter.1", 46f, 64f, 4f, 1.6f, 1.2f, "foliage", 0f), ("square.planter.2", 58f, 74f, 4f, 1.6f, 1.2f, "foliage", 90f),
            ("square.planter.3", 90f, 74f, 4f, 1.6f, 1.2f, "foliage", 20f), ("square.planter.4", 96f, 62f, 1.6f, 4f, 1.2f, "foliage", 0f),
            ("square.fountain", 54f, 66f, 3f, 3f, 1f, "concrete_wall", 45f), ("square.van", 36f, 76f, 2.2f, 5f, 2.1f, "hull_plate", 8f),
            ("lane2.bush", 80f, 85.6f, 4f, 1.2f, 1.2f, "foliage", 0f),
            ("south.bins", 62f, 104f, 1f, 2.4f, 1.2f, "crate_metal", 0f), ("south.bush", 100f, 117.4f, 3f, 1.2f, 1.2f, "foliage", 0f),
            ("east.van", 156f, 50f, 2.2f, 5f, 2.1f, "hull_plate", -4f), ("east.bush", 148.6f, 76f, 1.2f, 4f, 1.2f, "foliage", 0f),
            ("safe.bush", 148.4f, 96f, 1.2f, 5f, 1.2f, "foliage", 0f), ("west.cart", 2.4f, 66f, 1.2f, 2.4f, 1.1f, "crate_wood", 6f),
        ];
        foreach ((string id, float x, float z, float w, float d, float h, string texture, float yaw) in cover)
        {
            // The ground is cut into pieces round the turned blocks, and a thing must stand in one of
            // them: look a little way round where it was asked for until it does.
            float reach = MathF.Max(w, d) / 2f + 0.2f;
            string room = string.Empty;
            float px = x, pz = z;
            for (int ring = 0; ring <= 8 && room.Length == 0; ring++)
            {
                for (int step = 0; step < (ring == 0 ? 1 : 8) && room.Length == 0; step++)
                {
                    (float sin, float cos) = MathF.SinCos(step * MathF.PI / 4f);
                    px = x + cos * ring * 0.75f;
                    pz = z + sin * ring * 0.75f;
                    float cx = px + w / 2f, cz = pz + d / 2f;
                    room = yard.Holding(cx - reach, cz - reach, cx + reach, cz + reach);
                }
            }

            if (room.Length == 0)
            {
                trouble.Add($"'{id}' at ({x}, {z}) does not sit in one piece of street.");
                continue;
            }

            b.Prop(id, room, new Vector3(px, 0f, pz), new Vector3(px + w, h, pz + d), texture, 1.2f, yaw);
        }

        // The spare magazine nobody asked about: behind the bollards on the dark part of the quay.
        b.Weapon("drop.quay", yard.At(74f, 15f), new Vector3(74f, 0f, 15f), "halden_s");

        Vector3 start = new(8f, 0f, 17f);
        b.Pad(StartPad, yard.At(start.X, start.Z), start, -90f);
        b.Pad(HalcyonRig.StartPad, yard.At(start.X, start.Z), start, -90f);
    }
}
