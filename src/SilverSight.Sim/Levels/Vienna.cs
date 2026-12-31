using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// VIENNA, the third mission (CAMPAIGN 3 ◆): a canal quay and the old streets behind it at dusk. A dead
/// drop in the courtyards sends you to a man in the church, who gives you a word; you give the word to
/// the contact at the rail; he is shot from across the water; the police come out to look for whoever
/// was standing over him; and you get to the safe house, number 14, by the lit streets, the dark towpath
/// and lanes, the courtyards (the dead man's key opens the way through them), or over two roofs by fire ladder.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the ground is at 0. The land is 160 by 120 metres. The canal runs along
/// the north edge behind a rail; the quay is south of it; the town is blocks with streets between, three
/// of them set at an angle so no two streets quite line up (Gavin's layout A, and his note on BARRACKS
/// that it should not feel orthogonal). The safe house is in the south-east corner.
/// </para>
/// <para>
/// The open ground is written by <see cref="Yard"/>. The roofs are in <c>Vienna.Roofs.cs</c>, the
/// streets' lamps and cover in <c>Vienna.Streets.cs</c>, what is only looked at in
/// <c>Vienna.Skyline.cs</c> and <c>Vienna.Dressing.cs</c>, and the people and the mission in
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

    /// <summary>Where along the quay each footbridge comes over the rail.</summary>
    private static readonly float[] BridgeX = [81f, 118f];

    private const float Wall = 0.3f, Ceiling = 3f, Probe = Wall / 2f + 0.06f;

    private static readonly RoomLook Street = new("facade_town", "cobbles", "cobbles");
    private static readonly RoomLook Court = new("tenement", "cobbles", "cobbles");
    private static readonly RoomLook Parlour = new("wallpaper", "parquet", "ceiling_plaster");
    private static readonly RoomLook Station = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Frame = new("door_frame", "cobbles", "door_frame");

    /// <summary>
    /// Dusk: enough to see the street by, and still under the line the police count as dark
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>). Dark shortens how far a man is seen, to about
    /// fifteen metres; it does not hide anyone nearer than that. What hides you close to is something
    /// between you and him. A first guess.
    /// </summary>
    public static readonly Vector3 Dusk = new(0.17f, 0.145f, 0.16f);

    private static readonly Vector3 Haze = new(0.11f, 0.075f, 0.085f);
    private static readonly Vector3 GasLamp = new(1.8f, 1.35f, 0.75f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Gate = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.7f) { Locked = true, HoldSeconds = 8f };

    /// <summary>A block of houses that stands square: where it is on the ground, and which house front it wears.</summary>
    private static readonly (string Id, float X0, float Z0, float X1, float Z1, string Front)[] Blocks =
    [
        ("block.west", 6f, 22f, 38f, 48f, "facade_town"),
        ("block.square.west", 6f, 55f, 32f, 81f, "tenement"),
        ("block.south.west", 6f, 88f, 58f, 114f, "tenement"),
        ("block.safe.west", 124f, 88f, 127.7f, 114f, "facade_town"),
        ("block.safe.east", 142.3f, 88f, 146f, 114f, "facade_town"),
        ("block.safe.south", 127.7f, 100.3f, 142.3f, 114f, "facade_town"),
    ];

    /// <summary>
    /// A block, or the church, set at an angle: its middle, its size, how far it is turned, how high it
    /// is drawn, and its front. The ground takes turns of 10 to 80 degrees and no others
    /// (<see cref="Yard.Angled"/> reports any other): a lean the other way is a turn of nearly ninety
    /// with the width and depth changed over.
    /// </summary>
    private static readonly (string Id, float X, float Z, float Width, float Depth, float Yaw, float Top, string Front)[] Turned =
    [
        ("block.east", 124f, 35f, 44f, 22f, 12f, RoofTop, "facade_town"),
        ("block.square.east", 125f, 69f, 22f, 36f, 78f, RoofTop, "facade_town"),
        ("block.south", 92f, 101f, 46f, 20f, 10f, RoofTop, "tenement"),
        ("church", 76f, 68f, 14f, 20f, 18f, 14f, "wall_stone"),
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

        foreach ((string id, float x0, float z0, float x1, float z1, string front) in Blocks)
        {
            yard.Solid(id, x0, z0, x1, z1, front);
        }

        foreach ((string id, float x, float z, float width, float depth, float yaw, _, string front) in Turned)
        {
            yard.Angled(id, new Vector2(x, z), width, depth, yaw, front);
        }

        // The courtyards are one block of houses seen from behind; the safe house is a room with a front on the lane.
        yard.Solid("courts", 46.7f, 22f, 93.3f, 44.3f, "facade_town");
        yard.Solid(SafeHouse, 127.7f, 88f, 142.3f, 100.3f, "facade_town");
        yard.Build();

        Site site = new(b, yard, trouble);
        BuildCourtyards(site);
        BuildSafeHouse(site);
        BuildChurch(site);
        BuildSkyline(site);
        BuildRoofs(site);
        BuildStreets(site);
        BuildDressing(site);
        BuildLandmarks(site);
        BuildPeople(site);
        BuildMission(b);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();

        // Every build finds the same places, so whichever finishes last leaves the same lists.
        _hides = [.. site.Hides];
        _ladderFeet = [.. site.LadderFeet];
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // The last of the light in the west. What lies under the sky where nothing is drawn is more
            // street: the first build had the canal's water there, and a courtyard nobody could see into
            // from the roofs showed as a lit lake.
            Sky = new SkyDef(new Vector3(0.09f, 0.09f, 0.2f), new Vector3(0.44f, 0.22f, 0.13f), -0.8f, "cobbles", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>
    /// Three yards behind a row of houses, dark, with washing and handcarts, and the houses' back
    /// windows over them. The gate from the arcade street is open, and the dead drop is in the middle
    /// yard at the foot of the well (Gavin, 24 Dec 2026). The door on into the third yard, the door from
    /// the alley and the door into the lane are locked, and the dead man's key opens any of them (try
    /// the door with the key on you, or its lock); from the third yard's side they open by hand. So the
    /// first two yards are a dead end for anyone, and the three are a way through and a way south for
    /// someone who went back to the body.
    /// </summary>
    private static void BuildCourtyards(Site s)
    {
        LevelBuilder b = s.Builder;
        RoomDef Open(RoomDef room) => room with
        {
            OpenSky = true, SeenFromAbove = true, Ambient = Dusk, Fog = new FogDef(Haze, 20f, 110f), LightCell = 2f, TextureMetres = WallTop,
        };
        (float X0, float X1)[] spans = [(47f, 62f), (62.3f, 77.3f), (77.6f, 93f)];
        for (int i = 0; i < spans.Length; i++)
        {
            b.Box(Courtyards[i], spans[i].X0, 22.6f, spans[i].X1, 44f, 0f, WallTop, Court, Open);
        }

        b.Doorway(Courtyards[0], Courtyards[1], new Vector2(62.15f, 30f), 1.3f, 2.1f, Frame, Wooden);
        // The door on into the third yard is locked from this side, and the dead man's key opens it: without
        // the key the first two yards are a dead end with the drop in it, and with it they are a way through.
        b.Doorway(Courtyards[1], Courtyards[2], new Vector2(77.45f, 38f), 1.3f, 2.1f, Frame, Gate);
        b.Device(new DeviceDef
        {
            Id = "court.inner.lock", Room = Courtyards[1], Position = new Vector3(77.27f, 1.2f, 39.1f), Kind = DeviceKind.KeyLock, Key = "vienna.key", Door = new Vector2(77.45f, 38f), Armoured = true,
        });
        // Each way in: its door, the lock on the street side of it, and a spot in the street the lock is filed under.
        (string Id, int Yard, float X, float Z, float Width, float LockX, float LockZ, float StreetX, float StreetZ)[] gates =
        [
            ("court.gate.lock", 0, 46.85f, 34f, 1.4f, 46.67f, 35.4f, 46.2f, 35.4f),
            ("court.alley.lock", 2, 93.15f, 30f, 1.2f, 93.33f, 31.4f, 93.8f, 31.4f),
            ("court.lane.lock", 2, 85f, 44.15f, 1.2f, 86.4f, 44.33f, 86.4f, 44.8f),
        ];
        foreach ((string id, int yardIndex, float x, float z, float width, float lockX, float lockZ, float streetX, float streetZ) in gates)
        {
            // The gate from the arcade street stands unlocked: the drop is behind it, and you are sent to it.
            if (id == "court.gate.lock")
            {
                s.StreetDoor(Courtyards[yardIndex], x, z, width, Gate with { Locked = false });
                continue;
            }

            s.StreetDoor(Courtyards[yardIndex], x, z, width, Gate);
            b.Device(new DeviceDef
            {
                Id = id, Room = s.Yard.At(streetX, streetZ), Position = new Vector3(lockX, 1.2f, lockZ), Kind = DeviceKind.KeyLock, Key = "vienna.key", Door = new Vector2(x, z), Armoured = true,
            });
        }

        // What is in them: things to stand behind, and one lamp over a cellar door in the middle yard.
        b.Prop("court.1.cart", Courtyards[0], new Vector3(47.4f, 0f, 24f), new Vector3(49.8f, 1.1f, 25.4f), "crate_wood", 1.2f);
        b.Prop("court.1.bush", Courtyards[0], new Vector3(55f, 0f, 41.6f), new Vector3(60f, 1.2f, 43f), "hedge", 1.2f);
        b.Crate("court.1.crates", Courtyards[0], new Vector3(48f, 0f, 41f), new Vector3(49.2f, 1.2f, 42.2f), yawDegrees: 15f);
        b.Prop("court.2.well", Courtyards[1], new Vector3(68.6f, 0f, 31.6f), new Vector3(70.6f, 0.9f, 33.6f), "wall_stone", 1f, 30f);
        b.Prop("court.2.bush", Courtyards[1], new Vector3(71f, 0f, 41.6f), new Vector3(76f, 1.2f, 43f), "hedge", 1.2f);
        // The lamp is on a bracket on the wall over the cellar door. It hung half a metre out in the air.
        b.Lamp("court.2.lamp", Courtyards[1], new Vector3(69.8f, 2.9f, 22.82f), WarmLamp, 5f);
        b.Scenery("court.2.cellar", Courtyards[1], new Vector3(69.2f, 0f, 22.62f), new Vector3(70.4f, 1.9f, 22.68f), "door_panel", 1.9f);
        b.Prop("court.3.barrels", Courtyards[2], new Vector3(78f, 0f, 22.9f), new Vector3(80f, 1.1f, 24.1f), "wood_dark", 1f);
        b.Prop("court.3.cart", Courtyards[2], new Vector3(90.2f, 0f, 37f), new Vector3(92.7f, 1.1f, 38.5f), "crate_wood", 1.2f);
        b.Prop("court.3.bush", Courtyards[2], new Vector3(87f, 0f, 22.9f), new Vector3(92.4f, 1.2f, 24.4f), "hedge", 1.2f);

        // Washing, on a line strung from wall to wall across each yard: sheets down to the knee, with
        // gaps to walk through. Each sheet hung in the air with no line when this was first played.
        (int Yard, float Z, float[] Sheets)[] lines = [(0, 30f, [50.2f, 53.4f, 56.6f]), (1, 26f, [64.4f, 67.8f, 72.6f]), (2, 34f, [79.2f, 82.6f, 86f])];
        foreach ((int yardIndex, float z, float[] sheets) in lines)
        {
            b.Scenery($"court.{yardIndex + 1}.line", Courtyards[yardIndex], new Vector3(spans[yardIndex].X0, 2.3f, z + 0.04f), new Vector3(spans[yardIndex].X1, 2.33f, z + 0.06f), "gun_black", 0.5f);
            for (int i = 0; i < sheets.Length; i++)
            {
                b.Prop($"court.{yardIndex + 1}.washing.{i + 1}", Courtyards[yardIndex], new Vector3(sheets[i], 0.6f + i % 2 * 0.3f, z), new Vector3(sheets[i] + 2.2f, 2.3f, z + 0.1f), i % 2 == 0 ? "cloth_white" : "cloth_grey", 1.5f);
            }
        }

        // Round the well: a bench against the back wall, a wash tub and a pail.
        b.Prop("court.2.bench", Courtyards[1], new Vector3(64f, 0f, 43.4f), new Vector3(66f, 0.45f, 43.95f), "joinery", 1f);
        b.Prop("court.2.tub", Courtyards[1], new Vector3(71.6f, 0f, 31.4f), new Vector3(72.5f, 0.6f, 32.3f), "wood_dark", 0.9f);
        b.Scenery("court.2.pail", Courtyards[1], new Vector3(68f, 0f, 34f), new Vector3(68.3f, 0.35f, 34.3f), "hull_rust", 0.4f);
        b.Prop("court.1.barrow", Courtyards[0], new Vector3(52f, 0f, 22.9f), new Vector3(53.6f, 0.7f, 23.8f), "wood_dark", 1f);

        // The dead drop: a folded paper under a loose stone at the foot of the well in the middle yard.
        b.Item(DeadDrop, Courtyards[1], new Vector3(69.6f, 0f, 34.3f), ItemKind.Quest);
        b.Scenery("court.2.stone", Courtyards[1], new Vector3(69.2f, 0f, 34.1f), new Vector3(70f, 0.06f, 34.5f), "wall_stone", 0.8f);
        // The houses these are the backs of: their upper floors on all four sides, lit and dark windows,
        // letter boxes by the doors, and two people at home.
        string anywhere = Courtyards[1];
        (float X0, float Z0, float X1, float Z1)[] backs = [(46.7f, 22f, 93.3f, 22.6f), (46.7f, 44f, 93.3f, 44.3f), (46.7f, 22f, 47f, 44.3f), (93f, 22f, 93.3f, 44.3f)];
        for (int i = 0; i < backs.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = backs[i];
            b.Scenery($"courts.back.{i + 1}", anywhere, new Vector3(x0, WallTop, z0), new Vector3(x1, RoofTop, z1), "tenement", WallTop);
        }

        b.Scenery("courts.roof", anywhere, new Vector3(46.2f, RoofTop, 21.8f), new Vector3(93.8f, RoofTop + 0.2f, 22.9f), "roof_felt", 3f);
        b.Scenery("courts.roof.south", anywhere, new Vector3(46.2f, RoofTop, 43.7f), new Vector3(93.8f, RoofTop + 0.2f, 44.8f), "roof_felt", 3f);
        for (int i = 0; i < 3; i++)
        {
            float x = spans[i].X0 + 3f;
            b.Scenery($"court.{i + 1}.letters", Courtyards[i], new Vector3(x, 1f, 43.9f), new Vector3(x + 1.2f, 1.9f, 43.98f), "mailboxes", 1.2f);
            b.Scenery($"court.{i + 1}.backdoor", Courtyards[i], new Vector3(x + 2f, 0f, 43.92f), new Vector3(x + 3.1f, 2.1f, 43.98f), "door_panel", 2.1f);
        }

        b.Person("court.woman", Courtyards[1], new Vector3(66f, 0f, 27f), South, "coat_woman", FigureRole.Civilian, follows: false);
        b.Person("court.man", Courtyards[2], new Vector3(84f, 0f, 30f), West, "traveller", FigureRole.Civilian, follows: false);
    }

    /// <summary>Number 14: one room behind a front door on the lane. The mission ends when you are inside.</summary>
    private static void BuildSafeHouse(Site s)
    {
        LevelBuilder b = s.Builder;

        // A front room, not a hall: eight metres by seven, papered, lit warm, with what a room kept ready has in it.
        b.Box(SafeHouse, 131f, 88.3f, 139f, 95.3f, 0f, Ceiling, Parlour, room => room with { Ambient = new Vector3(0.15f, 0.13f, 0.11f), TextureMetres = 1.5f });
        s.StreetDoor(SafeHouse, 135f, 88.15f, 1.2f, Wooden);
        b.Lamp("safehouse.lamp", SafeHouse, new Vector3(135f, Ceiling - 0.4f, 92f), WarmLamp, 7.5f);
        b.Prop("safehouse.table", SafeHouse, new Vector3(135.8f, 0f, 92.2f), new Vector3(137.8f, 0.8f, 93.4f), "wood_polished", 1.2f);
        b.Prop("safehouse.chair.1", SafeHouse, new Vector3(135.1f, 0f, 92.5f), new Vector3(135.6f, 0.45f, 93f), "joinery", 0.6f);
        b.Prop("safehouse.chair.2", SafeHouse, new Vector3(136.5f, 0f, 93.6f), new Vector3(137f, 0.45f, 94.1f), "joinery", 0.6f);
        b.Prop("safehouse.wireless", SafeHouse, new Vector3(136.9f, 0.8f, 92.4f), new Vector3(137.6f, 1.2f, 92.9f), "console", 0.6f);
        b.Prop("safehouse.stove", SafeHouse, new Vector3(131.2f, 0f, 93.6f), new Vector3(132.2f, 1.3f, 95.1f), "hull_rust", 1f);
        b.Prop("safehouse.dresser", SafeHouse, new Vector3(138.1f, 0f, 89.2f), new Vector3(138.8f, 1.9f, 91.6f), "bookshelf", 1.9f);
        b.Prop("safehouse.bed", SafeHouse, new Vector3(131.2f, 0f, 88.6f), new Vector3(133.2f, 0.55f, 89.6f), "cloth_white", 1f);
        b.Scenery("safehouse.rug", SafeHouse, new Vector3(132.6f, 0.005f, 90.2f), new Vector3(135.4f, 0.03f, 92f), "rug", 2.8f);
        b.Scenery("safehouse.picture", SafeHouse, new Vector3(133.6f, 1.3f, 95.22f), new Vector3(135f, 2.3f, 95.28f), "painting_landscape", 1.4f);
        b.Scenery("safehouse.portrait", SafeHouse, new Vector3(138.92f, 1.3f, 93f), new Vector3(138.98f, 2.2f, 93.8f), "painting_portrait", 0.9f);

        // The front windows from inside: curtains drawn across both.
        foreach (float x in (float[])[131.6f, 136.6f])
        {
            b.Scenery($"safehouse.curtain.{x:0}", SafeHouse, new Vector3(x, 0.8f, 88.32f), new Vector3(x + 1.8f, 2.5f, 88.38f), "cloth_red", 1.2f);
        }

        // The number on the door, a stone case round it, and the lamp over it: the one front you are looking for.
        string step = s.Yard.At(135f, 87.4f);
        b.Scenery("safehouse.case.w", step, new Vector3(133.9f, 0f, 87.9f), new Vector3(134.38f, 2.7f, 88f), "wall_stone", 1.5f);
        b.Scenery("safehouse.case.e", step, new Vector3(135.62f, 0f, 87.9f), new Vector3(136.6f, 2.7f, 88f), "wall_stone", 1.5f);
        b.Scenery("safehouse.case.top", step, new Vector3(133.9f, 2.12f, 87.9f), new Vector3(136.6f, 2.9f, 88f), "wall_stone", 1.5f);
        b.Scenery("safehouse.number", step, new Vector3(135.9f, 1.45f, 87.84f), new Vector3(136.4f, 1.95f, 87.9f), "sign_14", 0.5f);
        b.Lamp("safehouse.door.lamp", step, new Vector3(135f, 2.5f, 87.72f), WarmLamp, 4.5f);
    }

    /// <summary>What the level's builders share: the level, its ground, and ways to put things on it.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        // What a build finds out as it goes, kept with the build: two builds at once (two test classes)
        // wrote the same static lists and read each other's half-made ones. Published once, at the end.
        public List<(string Id, Vector2 Spot, Vector2 Out)> Hides { get; } = [];

        public List<Vector2> LadderFeet { get; } = [];

        public Vector3 RoofStart { get; set; }

        /// <summary>A piece of street to file something under when it has none of its own: the start of the quay.</summary>
        public string Anywhere { get; } = yard.At(3f, 17f);

        /// <summary>Cuts a door from a room through to the street beside it.</summary>
        public void StreetDoor(string room, float x, float z, float width, DoorDef? door)
        {
            string ground = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(Probe, 0f), (-Probe, 0f), (0f, Probe), (0f, -Probe)])
            {
                ground = ground.Length > 0 ? ground : Yard.At(x + dx, z + dz);
            }

            if (ground.Length == 0 || Builder.Doorway(ground, room, new Vector2(x, z), width, 2.1f, Frame, door).Count == 0)
            {
                Trouble.Add($"The street door of '{room}' at ({x}, {z}) has no street to open onto.");
            }
        }

        /// <summary>
        /// Stands something on the street, looking a little way round where it was asked for until it
        /// sits in one piece of ground. Returns where it went, or null if nowhere would take it.
        /// </summary>
        public Vector3? Stand(string id, float x, float z, float w, float d, float h, string texture, float yaw = 0f, float metres = 1.2f, int rings = 8)
        {
            float reach = MathF.Max(w, d) / 2f + 0.15f;
            for (int ring = 0; ring <= rings; ring++)
            {
                for (int step = 0; step < (ring == 0 ? 1 : 8); step++)
                {
                    (float sin, float cos) = MathF.SinCos(step * MathF.PI / 4f);
                    float px = x + cos * ring * 0.5f, pz = z + sin * ring * 0.5f, cx = px + w / 2f, cz = pz + d / 2f;
                    string room = Yard.Holding(cx - reach, cz - reach, cx + reach, cz + reach);
                    if (room.Length > 0)
                    {
                        Builder.Prop(id, room, new Vector3(px, 0f, pz), new Vector3(px + w, h, pz + d), texture, metres, yaw);
                        return new Vector3(px, 0f, pz);
                    }
                }
            }

            Trouble.Add($"'{id}' at ({x}, {z}) does not sit in one piece of street.");
            return null;
        }

        /// <summary>
        /// Stands a box hard against a wall, exactly where it is asked for: its own footprint must lie in
        /// one piece of ground, with no margin. For buttresses, hedges and carts that leave no gap behind.
        /// </summary>
        public bool Against(string id, float x0, float z0, float x1, float z1, float h, string texture, float metres = 1.2f)
        {
            string room = Yard.Holding(x0 + 0.03f, z0 + 0.03f, x1 - 0.03f, z1 - 0.03f);
            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x0}, {z0}) to ({x1}, {z1}) does not sit in one piece of street.");
                return false;
            }

            Builder.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x1, h, z1), texture, metres);
            return true;
        }

        /// <summary>Something only looked at, lit by the street it stands in.</summary>
        public void Slab(string id, Vector3 min, Vector3 max, string texture, float metres = 1.2f, float yaw = 0f)
        {
            string room = Yard.At((min.X + max.X) / 2f, (min.Z + max.Z) / 2f);
            Builder.Scenery(id, room.Length > 0 ? room : Anywhere, min, max, texture, metres, yaw);
        }

        /// <summary>A small light with no post: a shop window's, a door lamp's.</summary>
        public void Glow(string id, float x, float y, float z, float radius, Vector3 colour)
        {
            string room = Yard.At(x, z);
            if (room.Length > 0)
            {
                // Bare: the glow is a window's or a doorway's. A fitting drawn at it hung in the air in front of every shop.
                Builder.BareLamp(id, room, new Vector3(x, y, z), colour, radius);
            }
        }

        /// <summary>Someone standing in the street, if there is street there.</summary>
        public void Person(string id, float x, float z, float yaw, string outfit)
        {
            string room = Yard.At(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x}, {z}) is not in a street.");
                return;
            }

            Builder.Person(id, room, new Vector3(x, 0f, z), yaw, outfit, FigureRole.Civilian, follows: false);
        }
    }
}
