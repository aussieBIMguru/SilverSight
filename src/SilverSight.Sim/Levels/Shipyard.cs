using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SHIPYARD, the seventh mission (CAMPAIGN 7): a quay at night in the rain, worked from west to east. You
/// start on a warehouse roof with a loud rifle and the whole quay in front of you: two rows of containers
/// with a rail yard between them, two cranes, the harbour office, and the freighter at the far end. Men
/// in nests watch the open ground; patrols walk it. Clear the nests, plant the tracker on the freighter,
/// and leave by either boat.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the quay is at 0 and 204 by 56 metres. Its open ground is written by
/// <see cref="Yard"/>; everything that stands on it is a block. A block you can get onto has a room on
/// top, joined to the ground all round it so that eyes and bullets pass between roof and quay; its
/// edges have a kerb, and the way up is a ladder.
/// </para>
/// <para>
/// Three ways east: the apron along the water (lit, and what the nests watch), the lanes between the
/// containers (patrols and cameras), and the roof of the long transit shed on the north side. Nothing
/// can be seen over a block, by the rule that what is not drawn is not seen: a nest covers the open
/// ground it looks along, and a stack of containers is cover from all of them.
/// </para>
/// <para>
/// What stands about is in <c>Shipyard.Dressing.cs</c>, the freighter in <c>Shipyard.Ship.cs</c>, and
/// the people and the mission in <c>Shipyard.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Shipyard
{
    /// <summary>The pad the mission starts at: on the warehouse roof, looking east down the quay.</summary>
    public const string StartPad = "bay.shipyard";

    /// <summary>Where on the warehouse roof that is: near its east edge, so the first thing seen is the quay and not the roof.</summary>
    public static readonly Vector3 StartAt = new(33.4f, WarehouseRoofY, 30f);

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "shipyard";

    /// <summary>
    /// A second bay, for pictures and for trying the marksmen: the same level, started under the second
    /// lamp on the apron, in the west crane's arc and facing it.
    /// </summary>
    public const string LampBay = "shipyard.lamp";

    /// <summary>The size of the quay.</summary>
    public const float LandX = 204f, LandZ = 56f;

    /// <summary>The height every block's outside is drawn to from the ground: one container.</summary>
    public const float WallTop = 2.6f;

    /// <summary>Heights of the roofs you can get onto, of the freighter's deck and bridge, and of the sea.</summary>
    public const float WarehouseRoofY = 9f, ShedRoofY = 6f, CabY = 13f, OfficeRoofY = 3f, DeckY = 2.4f, BridgeY = 5.4f, SeaY = -2.5f, PontoonY = -2.2f;

    /// <summary>The rooms you can get onto, above the quay.</summary>
    public const string WarehouseRoof = "warehouse.roof", ShedRoof = "shed.roof", CraneWest = "crane.west.cab", CraneEast = "crane.east.cab", OfficeRoof = "office.roof";

    /// <summary>The rooms indoors: the harbour office's two, the container the dead drop is in, and the one the cargo is in.</summary>
    public const string OfficeFront = "office.front", OfficeBack = "office.back", DropBox = "box.drop", CargoBox = "box.cargo";

    /// <summary>The two pontoons under the quay, west and east: the ways out.</summary>
    public const string PontoonWest = "pontoon.west", PontoonEast = "pontoon.east";

    private const float Wall = 0.3f, KerbHigh = 0.5f, KerbThick = 0.25f, LadderWide = 0.8f, LadderGap = 0.9f;
    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;

    /// <summary>The rows of containers run west to east at these Z, north row first, each 2.5 m deep.</summary>
    private static readonly float[] RowZ = [16f, 20.5f, 25f, 29.5f];

    /// <summary>Where the stacks of the west and east blocks of containers start along X, each 12 m long.</summary>
    private static readonly float[] WestStackX = [46f, 61f, 76f], EastStackX = [152f, 167f, 182f];

    private const float StackLong = 12f, StackDeep = 2.5f;

    private static readonly RoomLook Quay = new("concrete_wall", "quay_concrete", "quay_concrete");
    private static readonly RoomLook RoofLook = new("shed_iron", "roof_felt", "roof_felt");
    private static readonly RoomLook CabLook = new("crane_steel", "grating", "crane_steel");
    private static readonly RoomLook Inside = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook BoxLook = new("shed_iron", "deck_plate", "shed_iron");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    /// <summary>
    /// Night under cloud: under the line the guards count as dark (<see cref="Actors.GuardTuning.DarkBelow"/>),
    /// so the ground between the lamps hides you. A first guess.
    /// </summary>
    public static readonly Vector3 Night = new(0.3f, 0.328f, 0.403f);

    /// <summary>
    /// What counts as dark and as lit here (R29). The yard is drawn about twice as bright as it was, so
    /// that it can be seen; these move with it, so the ground between the lamps hides you as it did.
    /// </summary>
    public const float DarkBelow = 0.36f, LitAbove = 0.61f;

    /// <summary>How far a rifle fired outside the thunder is heard along the quay, in metres. A first guess.</summary>
    public const float LoudShotMetres = 140f;

    /// <summary>Which way and how fast the harbour's water runs, in metres a second, and the light on it. First guesses.</summary>
    public static readonly Vector2 HarbourFlow = new(0.35f, 0.18f);

    /// <inheritdoc cref="HarbourFlow"/>
    public static readonly Vector3 HarbourLight = new(0.42f, 0.44f, 0.5f);

    private static readonly Vector3 Murk = new(0.075f, 0.082f, 0.1f);

    /// <summary>The sky: not black. Overhead the storm; low down the town's lamps on the cloud. First guesses.</summary>
    private static readonly Vector3 StormOverhead = new(0.035f, 0.04f, 0.06f), TownGlow = new(0.2f, 0.15f, 0.12f);
    private static readonly Vector3 SodiumLamp = new(2f, 1.45f, 0.75f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 RedLamp = new(0.95f, 0.25f, 0.18f);

    private static readonly DoorDef BoxDoor = new(DoorKind.Swing, "container_rust", OpenSeconds: 0.9f);
    private static readonly DoorDef OfficeDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, SeenFromAbove = true, Ambient = Night, Fog = new FogDef(Murk, 28f, 170f), LightCell = 2f,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        NightTuning night = NightTuning.Default;
        List<string> trouble = [];
        Yard yard = new(b, "quay", 0f, 0f, LandX, LandZ, 0f, WallTop, Quay, room => Open(room) with { TextureMetres = WallTop })
        {
            EdgeTexture = "shed_iron",
            FenceTexture = "fence_wire",
            FenceHeight = FenceHigh,
        };

        Site site = new(b, yard, trouble);
        PlaceBlocks(site);
        PlaceFences(site);

        // The heads of the two stairs down to the pontoons are pieces of ground of their own, so the
        // rest of the quay's edge can be a rail from end to end.
        foreach (float x in (float[])[8f, 11f, 196f, 199f])
        {
            yard.SplitAlongX(x);
        }

        yard.SplitAlongZ(44f);

        // The last of the quay before the water is ground of its own, so that its rail can be a low one
        // while the fences that come down to it are high.
        yard.SplitAlongZ(WatersideZ);
        yard.SplitAlongX(ShipsideX);
        yard.Build();
        RailTheWaterside(site);
        site.RaiseUppers();
        BuildRoofs(site);
        BuildIndoors(site);
        BuildGates(site);
        BuildPontoons(site);
        BuildShip(site);
        BuildPeople(site);
        BuildDressing(site);
        BuildPort(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            // The harbour runs (R29), and is no brighter than the night over it: as painted it outshone the quay.
            Sky = new SkyDef(StormOverhead, TownGlow, SeaY, built.Sky.SeaTexture, built.Sky.SkyTexture) { SeaFlow = HarbourFlow, SeaTint = HarbourLight },
            Storm = new StormDef { LoudShotMetres = LoudShotMetres },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Everything that stands on the quay, west to east.</summary>
    private static void PlaceBlocks(Site s)
    {
        s.Block("warehouse", 4f, 4f, 36f, 36f, "shed_iron", WarehouseRoofY);
        s.Block("shed", 44f, 0f, 200f, 8f, "shed_iron", ShedRoofY);

        // Containers: four rows of three, twice. Some are stacked two high; no two neighbours are one colour.
        string[] colours = ["container_red", "container_blue", "container_green", "container_rust"];
        for (int side = 0; side < 2; side++)
        {
            float[] starts = side == 0 ? WestStackX : EastStackX;
            for (int row = 0; row < RowZ.Length; row++)
            {
                for (int column = 0; column < starts.Length; column++)
                {
                    float x = starts[column], z = RowZ[row];
                    string id = $"stack.{(side == 0 ? "w" : "e")}.{row + 1}.{column + 1}";
                    string colour = colours[(row + column * 3 + side) % colours.Length];
                    // The two that stand open are one high: a room has no second container on its roof.
                    bool open = (side == 0 && row == 3 && column == 2) || (side == 1 && row == 2 && column == 2);
                    bool two = !open && (row * 2 + column + side) % 3 != 0;
                    s.Block(id, x, z, x + StackLong, z + StackDeep, colour, two ? WallTop * 2f : WallTop, colours[(row + column + side * 2 + 1) % colours.Length]);
                }
            }
        }

        // The cranes stand on the apron, and the harbour office between them.
        s.Block("crane.west", 61f, 38f, 67f, 44f, "crane_steel", CabY);
        s.Block("crane.east", 167f, 38f, 173f, 44f, "crane_steel", CabY);
        s.Block("office", 118f, 36f, 130f, 44f, "concrete_wall", OfficeRoofY);

        // The rail yard: four goods vans on two tracks.
        (float X, float Z)[] vans = [(96f, RowZ[1]), (112f, RowZ[1]), (104f, RowZ[2]), (130f, RowZ[2])];
        for (int i = 0; i < vans.Length; i++)
        {
            // Two are goods vans; two are flat wagons with a container aboard, so the sidings belong to a port.
            bool flat = i % 2 == 1;
            s.Block($"van.{i + 1}", vans[i].X, vans[i].Z, vans[i].X + StackLong, vans[i].Z + StackDeep, flat ? (i == 1 ? "container_green" : "container_blue") : "wagon_wood", 3.1f, flat ? "hull_rust" : "roof_felt");
        }
    }

    /// <summary>The three fence lines across the quay, west to east, each with the gate that is the only way through it.</summary>
    public static readonly float[] FenceX = [89.8f, 147.8f, 200.8f];

    /// <summary>The gates' doors, in the same order: the first yard's, the rail yard's, and the one before the gangway.</summary>
    public static IReadOnlyList<Vector2> Gates { get; } = [new(90f, 41f), new(148f, 41f), new(201f, 41f)];

    /// <summary>The card readers beside them, and the nests whose men carry each gate's pass.</summary>
    public static IReadOnlyList<string> GateReaders { get; } = ["gate.reader.1", "gate.reader.2", "gate.reader.3"];

    /// <summary>How high the fences are, how thick a gate's pier is, and how far along the quay's depth a pier runs.</summary>
    public const float FenceHigh = 2.8f, PierThick = 0.4f, PierNorth = 38f, PierSouth = 44f, WatersideZ = 54.8f, ShipsideX = 203.2f;

    private static readonly DoorDef YardGate = new(DoorKind.Slide, "gate_mesh", OpenSeconds: 1.2f, HoldSeconds: 0f, Locked: true, Window: true);

    /// <summary>
    /// The quay is three yards and the gangway's strip, with a wire fence between each (R29; Gavin: "the
    /// levels tend to feel a bit too broad/open so you can bypass a lot of them"). A fence is seen and shot
    /// through, so the nests still cover what they covered; nobody walks through one. In each there is one
    /// gate, in a short concrete pier, and its pass is on the man in the nest that watches it.
    /// </summary>
    private static void PlaceFences(Site s)
    {
        for (int i = 0; i < FenceX.Length; i++)
        {
            float x = FenceX[i];
            s.Yard.Solid($"gate.pier.{i + 1}", x, PierNorth, x + PierThick, PierSouth, "concrete_wall");

            // North of the pier to the long shed's face (or, past its end, to the land's edge); south of it to the water.
            s.Yard.Fence($"fence.{i + 1}.north", x, x > 200f ? 0f : 8f, x, PierNorth);
            s.Yard.Fence($"fence.{i + 1}.south", x, PierSouth, x, WatersideZ);
            s.Yard.Solid($"fence.{i + 1}.end", x, WatersideZ, x + PierThick, LandZ, "concrete_wall");
        }
    }

    /// <summary>Cuts each gate through its pier, and puts its reader on the pier's west face.</summary>
    private static void BuildGates(Site s)
    {
        LevelBuilder b = s.Builder;
        CardLevel[] cards = [CardLevel.Blue, CardLevel.Amber, CardLevel.Red];
        for (int i = 0; i < FenceX.Length; i++)
        {
            float x = FenceX[i];
            Vector2 at = Gates[i];
            string west = s.Ground(x - 0.4f, at.Y), east = s.Ground(x + PierThick + 0.4f, at.Y);
            if (b.Doorway(west, east, at, 3f, 2.5f, Frame, YardGate).Count == 0)
            {
                s.Trouble.Add($"Gate {i + 1} at ({at.X}, {at.Y}) could not be cut through its pier.");
            }

            b.Device(new DeviceDef
            {
                Id = GateReaders[i], Room = west, Position = new Vector3(x - 0.03f, 1.3f, at.Y - 1.9f), Kind = DeviceKind.CardReader, Card = cards[i], Door = at, Needed = true, Armoured = true,
            });

            // A lamp over the gate, so it is found, and a board on the pier.
            b.Lamp($"gate.lamp.{i + 1}", west, new Vector3(x - 0.3f, 3.1f, at.Y), RedLamp, 6f);
            b.Scenery($"gate.board.{i + 1}", west, new Vector3(x - 0.04f, 1.5f, at.Y + 1.7f), new Vector3(x - 0.01f, 2.2f, at.Y + 2.7f), "hazard_stripes", 0.7f);
            b.Scenery($"gate.lintel.{i + 1}", west, new Vector3(x - 0.05f, 2.5f, PierNorth), new Vector3(x + PierThick + 0.05f, 3f, PierSouth), "concrete_wall", 2f);
        }

        // The shed's roof is walled across at the first two fences: a fire wall, as high as a man can't climb.
        for (int i = 0; i < 2; i++)
        {
            float x = FenceX[i];
            b.Prop($"shed.firewall.{i + 1}", ShedRoof, new Vector3(x, ShedRoofY, 0.02f), new Vector3(x + PierThick, ShedRoofY + 2.6f, 7.98f), "concrete_wall", 2f);
        }
    }

    /// <summary>
    /// The quay's south side is the water: every piece of ground along it has a rail there, but the two
    /// stair heads, which open onto the stairs down.
    /// </summary>
    private static void RailTheWaterside(Site s)
    {
        // Its east side is the water between the quay and her hull: a low rail there too, not the yard's wire.
        for (float z = 0.25f; z < LandZ; z += 0.25f)
        {
            if (s.Yard.At(LandX - 0.3f, z) is { Length: > 0 } beside)
            {
                s.Builder.Change(beside, room => room with { RailHeight = 1f, RailTexture = "railing" });
            }
        }

        HashSet<string> done = [];
        for (float x = 0.5f; x < LandX; x += 0.5f)
        {
            string ground = s.Yard.At(x, LandZ - 0.2f);
            bool stairHead = x is (> 8f and < 11f) or (> 196f and < 199f);
            if (ground.Length > 0 && !stairHead && done.Add(ground))
            {
                s.Builder.Change(ground, room => room with { RailEdges = [South], RailHeight = 1f, RailTexture = "railing" });
            }
        }
    }

    /// <summary>The rooms on top of what can be climbed, their kerbs and their ladders.</summary>
    private static void BuildRoofs(Site s)
    {
        s.Roof(WarehouseRoof, 4f, 4f, 36f, 36f, WarehouseRoofY, RoofLook, (South, 20f), (East, 20f));
        // The long shed's roof has a way up in each yard, and none beyond the last fence.
        s.Roof(ShedRoof, 44f, 0f, 200f, 8f, ShedRoofY, RoofLook, (West, 6f), (South, 122f), (South, 190f));
        s.Roof(CraneWest, 61f, 38f, 67f, 44f, CabY, CabLook, (North, 64f));
        s.Roof(CraneEast, 167f, 38f, 173f, 44f, CabY, CabLook, (North, 170f));
        // The office's roof stops short of its north face, where its door is: a door and a roof's edge cannot share a wall.
        s.Roof(OfficeRoof, 118f, 36.6f, 130f, 44f, OfficeRoofY, RoofLook, (East, 40f));
    }

    /// <summary>The harbour office's two rooms, and the two containers that can be gone into.</summary>
    private static void BuildIndoors(Site s)
    {
        LevelBuilder b = s.Builder;
        RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.23f, 0.23f, 0.25f) };

        // The harbour office: the front room with the camera screens, the back room with the switchboard.
        string front = b.Box(OfficeFront, 118f + Wall, 36f + Wall, 124f - Wall / 2f, 44f - Wall, 0f, 2.5f, Inside, Dim);
        string back = b.Box(OfficeBack, 124f + Wall / 2f, 36f + Wall, 130f - Wall, 44f - Wall, 0f, 2.5f, Inside, Dim);
        b.Doorway(front, back, new Vector2(124f, 41f), 1.1f, 2.1f, Frame, OfficeDoor);
        s.Door(front, 121f, 36f + Wall / 2f, 1.2f, OfficeDoor);
        b.Lamp("office.front.lamp", front, new Vector3(121f, 2.35f, 40f), WarmLamp, 6f);
        b.Lamp("office.back.lamp", back, new Vector3(127f, 2.35f, 40f), CoolLamp, 6f);

        // Two containers stand open. Each is the south-east stack of its block, one high, gone into by its end.
        (float dx, float dz) = (WestStackX[2], RowZ[3]);
        string drop = b.Box(DropBox, dx + Wall, dz + Wall, dx + StackLong - Wall, dz + StackDeep - Wall, 0f, 2.3f, BoxLook, Dim);
        s.Door(drop, dx + StackLong - Wall / 2f, dz + StackDeep / 2f, 1.3f, BoxDoor);
        b.Lamp("box.drop.lamp", drop, new Vector3(dx + 4f, 2.15f, dz + StackDeep / 2f), RedLamp * 0.8f, 6f);

        (float cx, float cz) = (EastStackX[2], RowZ[2]);
        string cargo = b.Box(CargoBox, cx + Wall, cz + Wall, cx + StackLong - Wall, cz + StackDeep - Wall, 0f, 2.3f, BoxLook, Dim);
        s.Door(cargo, cx + Wall / 2f, cz + StackDeep / 2f, 1.3f, BoxDoor);
        b.Lamp("box.cargo.lamp", cargo, new Vector3(cx + 5f, 2.15f, cz + StackDeep / 2f), WarmLamp * 0.9f, 6f);
    }

    /// <summary>
    /// The two pontoons under the quay, each down a stair cut in its edge, with a boat tied alongside.
    /// </summary>
    private static void BuildPontoons(Site s)
    {
        LevelBuilder b = s.Builder;
        RoomLook steel = new("hull_rust", "deck_plate", "hull_rust");
        foreach ((string id, float x) in ((string, float)[])[(PontoonWest, 8f), (PontoonEast, 196f)])
        {
            // Eleven steps of 0.2 make the 2.2 m down.
            IReadOnlyList<string> steps = b.Steps(
                id + ".stair", new Vector2(x, LandZ), Vector2.UnitY, Vector2.UnitX, width: 3f, count: 11, tread: 0.3f, baseY: 0f, rise: -0.2f, ceilingY: 3f, steel,
                // A step's outline starts along its west side: edges 0 and 2 are its sides.
                room => Open(room) with { RailEdges = [0, 2], RailHeight = 1f });
            string float_ = b.Box(id, x - 3f, LandZ + 3.3f, x + 6f, LandZ + 7f, PontoonY, 3f, steel, room => Open(room) with { RailEdges = [East, South, West], RailHeight = 0.9f });
            b.Link(s.Ground(x + 1.5f, LandZ - 0.3f), steps[0]);
            b.Link(steps[^1], float_);
            b.Lamp(id + ".lamp", steps[0], new Vector3(x + 0.05f, 1.05f, LandZ + 0.15f), RedLamp, 5f);

            // The boat, on the water beyond the rail: a low hull, a screen and an engine.
            float water = SeaY - 0.15f, deck = SeaY + 0.5f, z = LandZ + 7.3f;
            b.Scenery(id + ".boat.hull", float_, new Vector3(x - 2f, water, z), new Vector3(x + 2.4f, deck, z + 1.7f), "hull_plate", 1.5f);
            b.Scenery(id + ".boat.bow", float_, new Vector3(x + 2.4f, water + 0.15f, z + 0.3f), new Vector3(x + 3.4f, deck - 0.1f, z + 1.4f), "hull_plate", 1.2f);
            b.Scenery(id + ".boat.screen", float_, new Vector3(x + 0.6f, deck, z + 0.2f), new Vector3(x + 0.7f, deck + 0.45f, z + 1.5f), "glass", 1f);
            b.Scenery(id + ".boat.engine", float_, new Vector3(x - 2.4f, water + 0.3f, z + 0.4f), new Vector3(x - 2f, deck + 0.3f, z + 1.3f), "console", 0.8f);
            b.Prop(id + ".bollard", float_, new Vector3(x + 5.3f, PontoonY, LandZ + 6.3f), new Vector3(x + 5.7f, PontoonY + 0.5f, LandZ + 6.7f), "hull_rust", 0.5f);
        }
    }

    /// <summary>What the level's builders share: the level, its ground, and what waits for the ground to be laid.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        private readonly List<(string Id, Vector3 Min, Vector3 Max, string Texture)> _uppers = [];

        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>The piece of ground at a point; said if there is none, and somewhere harmless given back.</summary>
        public string Ground(float x, float z)
        {
            if (Yard.At(x, z) is { Length: > 0 } room)
            {
                return room;
            }

            Trouble.Add($"There is no open ground at ({x}, {z}).");
            return Yard.At(40f, 50f);
        }

        /// <summary>
        /// Stands a block on the quay. Its outside is drawn to one container's height by the ground
        /// round it; what is above that is a box that is only looked at, raised once the ground is laid.
        /// </summary>
        public void Block(string id, float x0, float z0, float x1, float z1, string texture, float top = WallTop, string? upper = null)
        {
            Yard.Solid(id, x0, z0, x1, z1, texture);
            if (top > WallTop + 0.05f)
            {
                _uppers.Add((id + ".upper", new Vector3(x0, WallTop, z0), new Vector3(x1, top - 0.05f, z1), upper ?? texture));
            }
        }

        /// <summary>Raises what stands above one container's height: each filed under ground beside it, so the lamps that light that ground light it.</summary>
        public void RaiseUppers()
        {
            foreach ((string id, Vector3 min, Vector3 max, string texture) in _uppers)
            {
                Builder.Scenery(id, Beside(min, max), min, max, texture, WallTop);
            }
        }

        /// <summary>The ground beside a box that is only looked at: the first of its south, west, east and north sides to have any.</summary>
        public string Beside(Vector3 min, Vector3 max)
        {
            float x = (min.X + max.X) / 2f, z = (min.Z + max.Z) / 2f;
            foreach ((float px, float pz) in ((float, float)[])[(x, max.Z + 0.6f), (min.X - 0.6f, z), (max.X + 0.6f, z), (x, min.Z - 0.6f)])
            {
                if (Yard.At(px, pz) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return Yard.At(40f, 50f);
        }

        /// <summary>Every piece of ground that lies along the outside of a rectangle.</summary>
        public List<string> Around(float x0, float z0, float x1, float z1)
        {
            List<string> found = [];
            void Look(float x, float z)
            {
                if (Yard.At(x, z) is { Length: > 0 } room && !found.Contains(room))
                {
                    found.Add(room);
                }
            }

            const float Out = 0.2f, Every = 0.5f;
            for (float x = x0 + 0.25f; x < x1; x += Every)
            {
                Look(x, z0 - Out);
                Look(x, z1 + Out);
            }

            for (float z = z0 + 0.25f; z < z1; z += Every)
            {
                Look(x0 - Out, z);
                Look(x1 + Out, z);
            }

            return found;
        }

        /// <summary>
        /// The room on top of a block: open to the sky, joined to all the ground round it (so sight and
        /// shot pass between them), with a kerb along every edge and a ladder up each face named.
        /// </summary>
        /// <param name="ladders">Each a face and how far along it in the world's X or Z the ladder is.</param>
        public string Roof(string id, float x0, float z0, float x1, float z1, float y, RoomLook look, params (int Face, float At)[] ladders)
        {
            string room = Builder.Box(id, x0, z0, x1, z1, y, y + 0.3f, look, def => Open(def) with { TextureMetres = 3f });
            foreach (string ground in Around(x0, z0, x1, z1))
            {
                Builder.Link(ground, room);
            }

            HashSet<string> ladderNames = [];
            foreach ((int face, float at) in ladders)
            {
                (Vector2 a, Vector2 c, Vector2 foot) = face switch
                {
                    North => (new Vector2(at - LadderWide / 2f, z0), new Vector2(at + LadderWide / 2f, z0), new Vector2(at, z0 - 0.5f)),
                    South => (new Vector2(at - LadderWide / 2f, z1), new Vector2(at + LadderWide / 2f, z1), new Vector2(at, z1 + 0.5f)),
                    West => (new Vector2(x0, at - LadderWide / 2f), new Vector2(x0, at + LadderWide / 2f), new Vector2(x0 - 0.5f, at)),
                    _ => (new Vector2(x1, at - LadderWide / 2f), new Vector2(x1, at + LadderWide / 2f), new Vector2(x1 + 0.5f, at)),
                };
                Builder.Ladder(ladderNames.Add($"{id}.ladder.{face}") ? $"{id}.ladder.{face}" : $"{id}.ladder.{face}.{at:0}", Ground(foot.X, foot.Y), a, c, 0f, y, "ladder");
            }

            // The kerb: along every edge, with a gap where a ladder comes over it.
            for (int face = 0; face < 4; face++)
            {
                bool alongX = face is North or South;
                float from = alongX ? x0 : z0, to = alongX ? x1 : z1;
                List<float> cuts = [from + 0.02f];
                foreach ((int at, float where) in ladders)
                {
                    if (at == face)
                    {
                        cuts.Add(where - LadderGap);
                        cuts.Add(where + LadderGap);
                    }
                }

                cuts.Add(to - 0.02f);
                for (int piece = 0; piece + 1 < cuts.Count; piece += 2)
                {
                    float a = cuts[piece], c = cuts[piece + 1];
                    if (c - a < 0.1f)
                    {
                        continue;
                    }

                    Vector3 min = face switch
                    {
                        North => new Vector3(a, y, z0 + 0.02f),
                        South => new Vector3(a, y, z1 - 0.02f - KerbThick),
                        West => new Vector3(x0 + 0.02f, y, a),
                        _ => new Vector3(x1 - 0.02f - KerbThick, y, a),
                    };
                    Vector3 max = alongX ? new Vector3(c, y + KerbHigh, min.Z + KerbThick) : new Vector3(min.X + KerbThick, y + KerbHigh, c);
                    Builder.Prop($"{id}.kerb.{face}.{piece / 2}", room, min, max, look.Wall, 1.5f);
                }
            }

            return room;
        }

        /// <summary>Cuts a door from a room inside a block through to the ground beside it.</summary>
        public void Door(string room, float x, float z, float width, DoorDef? door)
        {
            const float Probe = Wall / 2f + 0.08f;
            string ground = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(Probe, 0f), (-Probe, 0f), (0f, Probe), (0f, -Probe)])
            {
                ground = ground.Length > 0 ? ground : Yard.At(x + dx, z + dz);
            }

            if (ground.Length == 0 || Builder.Doorway(ground, room, new Vector2(x, z), width, 2.1f, Frame, door).Count == 0)
            {
                Trouble.Add($"The outside door of '{room}' at ({x}, {z}) has no ground to open onto.");
            }
        }
    }
}
