using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// COUNTDOWN (mission 16, R31), Gavin's own last mission: a missile silo under the volcano, against the
/// clock. One way down: the control room at the top, where the lift puts you; three gantries round the
/// missile, each with a launch terminal; the blast pit at the bottom, where Varrick is, behind glass;
/// and the flame trench out to the sea and a boat.
/// <para>
/// Gavin, 25 Dec 2026: "A: down the silo". Each gantry is a ring of walkway round the silo's shaft. You
/// come onto it at one corner, its terminal is part-way round, and the gate to the next stair is further
/// round still; the gate lets go when the terminal has been worked, so no gantry can be skipped. The
/// stairs take turns: control room to gantry three on the west, three to two on the east, two to one on
/// the west again, one to the pit on the south.
/// </para>
/// <para>
/// The shaft is five rooms one over another, each open to the sky and each with its own stretch of the
/// missile, because a room here cannot look down through another: from a gantry you see the missile in
/// front of you and going up to the silo's open doors, and the dark below; from the pit you see all of it.
/// </para>
/// </summary>
public static partial class Countdown
{
    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "countdown";

    /// <summary>The id of the pad the level starts at.</summary>
    public const string StartPad = "bay.countdown";

    /// <summary>
    /// The bays that start the same level with a gift from an earlier mission switched on: Ellery alive,
    /// Corvane spared, or both. The plain bay has neither.
    /// </summary>
    public const string ElleryBay = "countdown.ellery", CorvaneBay = "countdown.corvane", BothBay = "countdown.both";

    /// <summary>Every bay that is this level.</summary>
    public static IReadOnlyList<string> Bays { get; } = [Bay, ElleryBay, CorvaneBay, BothBay];

    /// <summary>The gifts a bay switches on.</summary>
    public static (bool ElleryAlive, bool CorvaneSpared) GiftsOf(string? bay) => (bay is ElleryBay or BothBay, bay is CorvaneBay or BothBay);

    /// <summary>The heights of the floors: the pit, the three gantries, the control room.</summary>
    public const float PitY = 0f, GantryOneY = 8f, GantryTwoY = 14f, GantryThreeY = 20f, ControlY = 26f;

    /// <summary>From a floor to its ceiling; the pit's is higher.</summary>
    public const float Ceiling = 3.4f, PitCeiling = 7.4f;

    /// <summary>Half the width of the silo's shaft, and of the ring of walkway round it.</summary>
    public const float Core = 5f, Ring = 9.5f;

    /// <summary>How high the silo goes: its doors stand open to the sky.</summary>
    public const float SiloTop = 31.4f;

    /// <summary>The stair wells: 3.5 m wide, half a metre of wall outside the ring.</summary>
    private const float WellNear = Ring + 0.5f, WellFar = Ring + 4f;

    // A step of a flight: 0.2 down on a tread of 0.3.
    private const float Rise = 0.2f, Tread = 0.3f;

    /// <summary>The height of a gantry: 1 is the lowest.</summary>
    public static float GantryY(int gantry) => gantry switch { 1 => GantryOneY, 2 => GantryTwoY, _ => GantryThreeY };

    /// <summary>The id of one side of a gantry's ring: <c>n</c>, <c>e</c>, <c>s</c> or <c>w</c>.</summary>
    public static string Side(int gantry, string side) => $"g{gantry}.{side}";

    /// <summary>The id of one side of the pit's floor round the missile.</summary>
    public static string PitSide(string side) => $"p.{side}";

    /// <summary>The rooms by name.</summary>
    public const string Lift = "lift", Control = "control", Hall = "hall", Apron = "apron", Booth = "booth", Vestibule = "vestibule",
        Pump = "pump", Bypass = "bypass", Jetty = "jetty", Boat = "boat", PitShaft = "shaft.pit", TopShaft = "shaft.top";

    /// <summary>The landings of the four stairs, top and foot.</summary>
    public const string ControlStairTop = "stair.c.top", ControlStairFoot = "stair.c.foot", EastStairTop = "stair.e.top", EastStairFoot = "stair.e.foot",
        WestStairTop = "stair.w.top", WestStairFoot = "stair.w.foot", PitStairTop = "stair.p.top", PitStairFoot = "stair.p.foot";

    /// <summary>
    /// The flame trench's four lengths (R36: twice as long as it was, 96 m): level to where the roof is
    /// already down across it; level again beyond that; a ramp down; and level to the sea. The first two
    /// are joined only by <see cref="Duct"/>.
    /// </summary>
    public static IReadOnlyList<string> Trench { get; } = ["trench.1", "trench.2", "trench.3", "trench.4"];

    /// <summary>The service duct beside the trench that goes round the fall.</summary>
    public const string Duct = "trench.duct";

    /// <summary>
    /// The trench in plan: where it starts, the fall that plugs it, the ramp, its far end, half its
    /// width, and how far its far end is below the pit. The jetty and the boat are beyond it.
    /// </summary>
    public const float TrenchX0 = Ring + 0.5f, TrenchPlugX0 = 30f, TrenchPlugX1 = 33f, TrenchRampX0 = 56f, TrenchRampX1 = 80f, TrenchX1 = 106f, TrenchHalf = 3f, SeaSideY = -2f;

    /// <inheritdoc cref="TrenchX0"/>
    public const float JettyX1 = TrenchX1 + 12f, BoatX1 = JettyX1 + 7f;

    /// <summary>The duct in plan: its two ends, and the doorways into it from the trench either side of the fall.</summary>
    public const float DuctX0 = 25.5f, DuctX1 = 37.5f, DuctDoorIn = 27f, DuctDoorOut = 36f, DuctWide = 1.7f, DuctHigh = 2.1f;

    /// <summary>The trench's room at a place along it; the first length for anywhere in the fall.</summary>
    public static string TrenchRoomAt(float x) => x >= TrenchRampX1 ? Trench[3] : x >= TrenchRampX0 ? Trench[2] : x >= TrenchPlugX1 ? Trench[1] : Trench[0];

    /// <summary>The gates at the end of each gantry, in plan: each lets go when its gantry's terminal has been worked.</summary>
    public static Vector2 GateThree => new(Ring + 0.25f, 3f);

    /// <inheritdoc cref="GateThree"/>
    public static Vector2 GateTwo => new(-Ring - 0.25f, 3f);

    /// <inheritdoc cref="GateThree"/>
    public static Vector2 GateOne => new(7.5f, Ring + 0.25f);

    /// <summary>The door of the booth's vestibule, and the trench's door, in plan.</summary>
    public static Vector2 ShutterDoor => new(6f, -19.7f);

    /// <inheritdoc cref="ShutterDoor"/>
    public static Vector2 TrenchDoor => new(Ring + 0.25f, 0f);

    /// <summary>
    /// The blast door across the foot of the west service stair, in plan. If Corvane was spared it stands
    /// open; if not there is no way through it, and the way on is round by the pump room.
    /// </summary>
    public static Vector2 CorvaneDoor => new(-Ring - 0.25f, -8.5f);

    private static readonly RoomLook Deck = new("silo_wall", "gantry_grate", "concrete_wall");
    private static readonly RoomLook PitFloor = new("silo_wall", "trench_floor", "concrete_wall");
    private static readonly RoomLook Desks = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Computers = new("wall_office", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Well = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Works = new("concrete_wall", "grating", "pipes");
    private static readonly RoomLook Burnt = new("trench_wall", "trench_floor", "trench_wall");
    private static readonly RoomLook Glassed = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Rock = new("cave_rock", "quay_concrete", "cave_rock");
    private static readonly RoomLook Planks = new("ship_hull", "bridge_planks", "ship_hull");
    private static readonly RoomLook Car = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef LiftDoors = new(DoorKind.Slide, "lift_door", OpenSeconds: 0.9f, HoldSeconds: 0f, StartsOpen: true);

    /// <summary>
    /// Seconds a gantry's gate takes to rise far enough to get under, once its terminal is worked (R34).
    /// The count runs through it, and whoever is coming has that long to arrive. A first guess.
    /// </summary>
    public const float GateSeconds = 14f;

    // Locked, with no reader: the mission lets each go when its stage is done (MissionDef.Unlocks). A
    // gantry's gate is a blast door on a motor: it is passable when four fifths up (DoorRules.BlocksBodiesBelow).
    private static readonly DoorDef Gate = new(DoorKind.Lift, "hazard_door", OpenSeconds: GateSeconds / DoorRules.BlocksBodiesBelow, HoldSeconds: 0f, Locked: true);
    private static readonly DoorDef Shutter = new(DoorKind.Lift, "door_blast", OpenSeconds: 1.5f, HoldSeconds: 0f, Locked: true);
    private static readonly DoorDef TrenchLeaf = new(DoorKind.Lift, "hazard_door", OpenSeconds: 1.6f, HoldSeconds: 0f, Locked: true);

    private static readonly Vector3 WorkLamp = new(0.95f, 0.9f, 0.78f);
    private static readonly Vector3 WarnLamp = new(1f, 0.55f, 0.2f);
    private static readonly Vector3 DeskLamp = new(0.75f, 0.9f, 0.85f);
    private static readonly Vector3 FireGlow = new(1f, 0.32f, 0.1f);
    private static readonly Vector3 DawnZenith = new(0.3f, 0.36f, 0.52f);
    private static readonly Vector3 DawnHorizon = new(0.9f, 0.58f, 0.36f);
    private static readonly Vector3 SiloAir = new(0.3f, 0.29f, 0.3f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    /// <param name="problems">What the builder could not do.</param>
    /// <param name="elleryAlive">True if Ellery was taken alive (SUMMIT): her code adds two minutes to the clock, once.</param>
    /// <param name="corvaneSpared">True if Corvane was spared (LAIR): the blast door across the west service stair stands open.</param>
    public static LevelDef Build(out IReadOnlyList<string> problems, bool elleryAlive = false, bool corvaneSpared = false)
    {
        LevelBuilder b = new(Bay);
        List<string> missile = [];
        BuildTop(b);
        BuildShaft(b, missile);
        for (int gantry = 3; gantry >= 1; gantry--)
        {
            BuildRing(b, gantry);
        }

        BuildPit(b);
        BuildStairs(b, corvaneSpared);
        BuildTrench(b);
        Dress(b, corvaneSpared);
        BuildPeople(b);
        BuildMission(b, missile, elleryAlive);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(officers: Weapons.Arsenal.OpusMagnum.Id) with
        {
            // Dawn, seen up the silo through its open doors and from the jetty at the trench's end.
            Sky = new SkyDef(DawnZenith, DawnHorizon, SeaSideY - 0.9f, built.Sky.SeaTexture, built.Sky.SkyTexture) { SeaFlow = new Vector2(0.25f, 0.1f), SeaTint = new Vector3(0.75f, 0.62f, 0.55f) },
            RoundsLeave = true,
        };
    }

    /// <summary>Builds the level with neither gift.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Builds the level for one of its bays.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems, string? bay)
    {
        (bool ellery, bool corvane) = GiftsOf(bay);
        return Build(out problems, ellery, corvane);
    }

    private static Func<RoomDef, RoomDef> Indoors(float textureMetres = Ceiling) => room => room with
    {
        Ambient = SiloAir, TextureMetres = textureMetres, Fog = new FogDef(new Vector3(0.08f, 0.07f, 0.07f), 14f, 70f),
    };

    private static RoomDef Railed(RoomDef room) => Indoors()(room) with { RailTexture = "railing", RailHeight = 1.1f, Hum = 0.5f };

    /// <summary>The control room, the lift that brings you, and the computer hall off it.</summary>
    private static void BuildTop(LevelBuilder b)
    {
        float y = ControlY, top = y + Ceiling;

        // The control room looks down the silo through a wall of glass.
        string control = b.Box(Control, -Ring, -17f, Ring, -Core, y, top, Desks, room => Indoors()(room) with { RailTexture = "glass_wall", RailHeight = 2.6f, Hum = 0.3f });
        string lift = b.Box(Lift, -1.5f, -20.2f, 1.5f, -17.5f, y, y + 2.6f, Car, room => room with { Ambient = new Vector3(0.3f, 0.28f, 0.24f), TextureMetres = 2.6f });
        b.Doorway(control, lift, new Vector2(0f, -17.25f), 1.6f, 2.2f, Frame, LiftDoors);
        string hall = b.Box(Hall, WellNear, -17f, 26f, -Core, y, top, Computers, Indoors());
        b.Doorway(control, hall, new Vector2(Ring + 0.25f, -11f), 1.4f, 2.2f, Frame, Steel);
    }

    /// <summary>
    /// The shaft, in five rooms one over another: each open to the sky, each with walls only as high as
    /// the next one's floor, so that none is on the same storey as another.
    /// </summary>
    private static void BuildShaft(LevelBuilder b, List<string> missile)
    {
        // Each room's floor and ceiling: the pit's, the three gantries', the top. Each begins a little
        // under its own deck, where the one below ends.
        const float Under = 0.4f;
        (string Id, float Floor, float Top)[] slices =
        [
            (PitShaft, PitY, GantryOneY - Under),
            (ShaftOf(1), GantryOneY - Under, GantryTwoY - Under),
            (ShaftOf(2), GantryTwoY - Under, GantryThreeY - Under),
            (ShaftOf(3), GantryThreeY - Under, ControlY - Under),
            (TopShaft, ControlY - Under, SiloTop),
        ];
        foreach ((string id, float floor, float top) in slices)
        {
            // What a room has no floor or ceiling of its own for is drawn in nothing at all, so that the
            // rest of the silo, which it has as scenery, is seen through it.
            RoomLook look = new("silo_wall", floor > PitY ? "clear" : "trench_floor", top < SiloTop ? "clear" : "hazard_stripes");
            b.Box(id, -Core, -Core, Core, Core, floor, top, look, room => room with
            {
                Ambient = SiloAir, LightCell = 2.5f, TextureMetres = Ceiling, RailTexture = "railing", RailHeight = 1.1f,
                Fog = new FogDef(new Vector3(0.1f, 0.08f, 0.07f), 22f, 110f),
            });
            BuildMissile(b, id, floor, top, missile);
            BuildSiloRound(b, id, floor, top);
        }

        // The control room's wall of glass, onto the top of it.
        b.Link(Control, TopShaft, fence: true);
    }

    /// <summary>
    /// The rest of the silo, as one of the shaft's rooms sees it: its wall below the room's floor and
    /// above its ceiling, the pit's floor at the bottom and the doors at the top, a lip at each gantry's
    /// deck, and what holds the missile at each height. Only looked at; it is drawn with its room.
    /// </summary>
    private static void BuildSiloRound(LevelBuilder b, string room, float floor, float top)
    {
        const float Thick = 0.3f;
        void Walls(string name, float y0, float y1)
        {
            if (y1 - y0 < 0.05f)
            {
                return;
            }

            b.Scenery($"{room}.{name}.n", room, new Vector3(-Core - Thick, y0, -Core - Thick), new Vector3(Core + Thick, y1, -Core), "silo_wall", Ceiling);
            b.Scenery($"{room}.{name}.s", room, new Vector3(-Core - Thick, y0, Core), new Vector3(Core + Thick, y1, Core + Thick), "silo_wall", Ceiling);
            b.Scenery($"{room}.{name}.w", room, new Vector3(-Core - Thick, y0, -Core), new Vector3(-Core, y1, Core), "silo_wall", Ceiling);
            b.Scenery($"{room}.{name}.e", room, new Vector3(Core, y0, -Core), new Vector3(Core + Thick, y1, Core), "silo_wall", Ceiling);
        }

        // R34: the silo's wall is not blank above and below. Where another gantry is, the wall is open
        // and the gantry is there to be seen: its deck, its rail, its back wall and its roof. (Nobody
        // is on it: a room here still cannot look into another through a floor.)
        void Recess(float deck)
        {
            string name = $"{room}.deck{deck:0}";
            float roof = deck + Ceiling;
            (string Side, float X0, float Z0, float X1, float Z1)[] ring =
            [
                ("n", -Ring, -Ring, Ring, -Core), ("s", -Ring, Core, Ring, Ring), ("w", -Ring, -Core, -Core, Core), ("e", Core, -Core, Ring, Core),
            ];
            foreach ((string side, float x0, float z0, float x1, float z1) in ring)
            {
                b.Scenery($"{name}.floor.{side}", room, new Vector3(x0, deck - 0.25f, z0), new Vector3(x1, deck, z1), "gantry_grate", Ceiling);
                b.Scenery($"{name}.roof.{side}", room, new Vector3(x0, roof, z0), new Vector3(x1, roof + 0.25f, z1), "concrete_wall", Ceiling);
            }

            b.Scenery($"{name}.back.n", room, new Vector3(-Ring - Thick, deck, -Ring - Thick), new Vector3(Ring + Thick, roof, -Ring), "silo_wall", Ceiling);
            b.Scenery($"{name}.back.s", room, new Vector3(-Ring - Thick, deck, Ring), new Vector3(Ring + Thick, roof, Ring + Thick), "silo_wall", Ceiling);
            b.Scenery($"{name}.back.w", room, new Vector3(-Ring - Thick, deck, -Ring), new Vector3(-Ring, roof, Ring), "silo_wall", Ceiling);
            b.Scenery($"{name}.back.e", room, new Vector3(Ring, deck, -Ring), new Vector3(Ring + Thick, roof, Ring), "silo_wall", Ceiling);

            const float Rail = 1.1f, Bar = 0.06f;
            b.Scenery($"{name}.rail.n", room, new Vector3(-Core, deck, -Core - Bar), new Vector3(Core, deck + Rail, -Core), "railing", Rail);
            b.Scenery($"{name}.rail.s", room, new Vector3(-Core, deck, Core), new Vector3(Core, deck + Rail, Core + Bar), "railing", Rail);
            b.Scenery($"{name}.rail.w", room, new Vector3(-Core - Bar, deck, -Core), new Vector3(-Core, deck + Rail, Core), "railing", Rail);
            b.Scenery($"{name}.rail.e", room, new Vector3(Core, deck, -Core), new Vector3(Core + Bar, deck + Rail, Core), "railing", Rail);
        }

        // The wall in bands, from the pit's floor to the doors: solid except across this room's own
        // height and across each other gantry's.
        List<(float From, float To, float Deck)> open = [(floor, top, float.NaN)];
        foreach (float deck in (float[])[GantryOneY, GantryTwoY, GantryThreeY])
        {
            if (deck < floor || deck > top)
            {
                open.Add((deck, deck + Ceiling, deck));
            }
        }

        open.Sort((a, c) => a.From.CompareTo(c.From));
        float wallFrom = PitY;
        int band = 0;
        foreach ((float from, float to, float deck) in open)
        {
            Walls($"wall{++band}", wallFrom, from);
            if (!float.IsNaN(deck))
            {
                Recess(deck);
            }

            wallFrom = MathF.Max(wallFrom, to);
        }

        Walls($"wall{++band}", wallFrom, SiloTop);
        if (floor > PitY)
        {
            b.Scenery($"{room}.bottom", room, new Vector3(-Core, PitY - 0.3f, -Core), new Vector3(Core, PitY, Core), "trench_floor", Ceiling);
            b.Scenery($"{room}.table", room, new Vector3(-2.7f, 2.4f, -2.7f), new Vector3(2.7f, MissileFoot, 2.7f), "hazard_stripes", 1f);
        }

        if (top < SiloTop)
        {
            b.Scenery($"{room}.doors", room, new Vector3(-Core, SiloTop, -Core), new Vector3(Core, SiloTop + 0.3f, Core), "hazard_stripes", 2f);
        }

        // A lip of deck round the shaft at each gantry, and at the control room's window.
        foreach (float deck in (float[])[GantryOneY, GantryTwoY, GantryThreeY, ControlY])
        {
            const float Lip = 0.35f;
            b.Scenery($"{room}.lip{deck:0}.n", room, new Vector3(-Core, deck - 0.25f, -Core), new Vector3(Core, deck, -Core + Lip), "hazard_stripes", 1f);
            b.Scenery($"{room}.lip{deck:0}.s", room, new Vector3(-Core, deck - 0.25f, Core - Lip), new Vector3(Core, deck, Core), "hazard_stripes", 1f);
            b.Scenery($"{room}.lip{deck:0}.w", room, new Vector3(-Core, deck - 0.25f, -Core + Lip), new Vector3(-Core + Lip, deck, Core - Lip), "hazard_stripes", 1f);
            b.Scenery($"{room}.lip{deck:0}.e", room, new Vector3(Core - Lip, deck - 0.25f, -Core + Lip), new Vector3(Core, deck, Core - Lip), "hazard_stripes", 1f);
        }

        // Gantry one's clamps: four arms from the silo's wall to the missile.
        float y = GantryOneY;
        b.Scenery($"{room}.clamp.e", room, new Vector3(MissileHalf, y + 0.4f, -0.35f), new Vector3(Core, y + 1f, 0.35f), "crane_steel", 1f);
        b.Scenery($"{room}.clamp.w", room, new Vector3(-Core, y + 0.4f, -0.35f), new Vector3(-MissileHalf, y + 1f, 0.35f), "crane_steel", 1f);
        b.Scenery($"{room}.clamp.n", room, new Vector3(-0.35f, y + 0.4f, -Core), new Vector3(0.35f, y + 1f, -MissileHalf), "crane_steel", 1f);
        b.Scenery($"{room}.clamp.s", room, new Vector3(-0.35f, y + 0.4f, MissileHalf), new Vector3(0.35f, y + 1f, Core), "crane_steel", 1f);

        // Gantry two's fuel hoses, and gantry three's umbilical.
        y = GantryTwoY;
        b.Scenery($"{room}.hose.1", room, new Vector3(-Core, y + 1f, 1f), new Vector3(-MissileHalf, y + 1.3f, 1.3f), "pipes", 1f);
        b.Scenery($"{room}.hose.2", room, new Vector3(1f, y + 1.6f, -Core), new Vector3(1.3f, y + 1.9f, -MissileHalf), "pipes", 1f);
        y = GantryThreeY;
        b.Scenery($"{room}.umbilical", room, new Vector3(-0.2f, y + 1.6f, MissileHalf - 0.3f), new Vector3(0.2f, y + 1.9f, Core), "pipes", 1f);
    }

    /// <summary>The id of the shaft's room beside a gantry.</summary>
    public static string ShaftOf(int gantry) => $"shaft.g{gantry}";

    /// <summary>Where the missile's body begins and ends, where its nose ends, and half its width.</summary>
    public const float MissileFoot = 3f, MissileShoulder = 21.5f, MissileTip = 27.5f, MissileHalf = 1.5f;

    /// <summary>
    /// One room's own missile: solid where it stands in the room, and above and below that only looked
    /// at. Every piece is set at an angle, which is what makes the body eight-sided, and is also what
    /// lets it be taken away if the count runs out.
    /// </summary>
    private static void BuildMissile(LevelBuilder b, string room, float floor, float top, List<string> ids)
    {
        void Piece(string name, float y0, float y1, float half, string skin, bool solid)
        {
            if (y1 - y0 < 0.05f)
            {
                return;
            }

            foreach ((string turn, float yaw) in new[] { ("a", 90f), ("b", 45f) })
            {
                string id = $"missile.{room}.{name}.{turn}";
                Vector3 min = new(-half, y0, -half), max = new(half, y1, half);
                if (solid)
                {
                    b.Prop(id, room, min, max, skin, 3.2f, yaw);
                }
                else
                {
                    b.Scenery(id, room, min, max, skin, 3.2f, yaw);
                }

                ids.Add(id);
            }
        }

        float from = Math.Clamp(floor, MissileFoot, MissileShoulder), to = Math.Clamp(top, MissileFoot, MissileShoulder);
        Piece("below", MissileFoot, from, MissileHalf, "missile_skin", solid: false);
        Piece("body", from, to, MissileHalf, "missile_skin", solid: true);
        Piece("above", to, MissileShoulder, MissileHalf, "missile_skin", solid: false);
        (float Y0, float Y1, float Half)[] nose = [(MissileShoulder, 23.5f, 1.25f), (23.5f, 25.5f, 0.9f), (25.5f, MissileTip, 0.5f)];
        for (int i = 0; i < nose.Length; i++)
        {
            Piece($"nose{i + 1}", nose[i].Y0, nose[i].Y1, nose[i].Half, "missile_nose", solid: false);
        }
    }

    /// <summary>One gantry: four lengths of walkway round the shaft, railed on the inside.</summary>
    private static void BuildRing(LevelBuilder b, int gantry)
    {
        float y = GantryY(gantry), top = y + Ceiling;
        string n = b.Box(Side(gantry, "n"), -Ring, -Ring, Ring, -Core, y, top, Deck, Railed);
        string s = b.Box(Side(gantry, "s"), -Ring, Core, Ring, Ring, y, top, Deck, Railed);
        string w = b.Box(Side(gantry, "w"), -Ring, -Core, -Core, Core, y, top, Deck, Railed);
        string e = b.Box(Side(gantry, "e"), Core, -Core, Ring, Core, y, top, Deck, Railed);
        foreach (string side in (string[])[n, s])
        {
            b.Link(side, w);
            b.Link(side, e);
        }

        foreach (string side in (string[])[n, s, w, e])
        {
            b.Link(side, ShaftOf(gantry), fence: true);
        }
    }

    /// <summary>A flight down from one landing to another, as a run of steps in a well.</summary>
    private static void Flight(LevelBuilder b, string name, string top, string foot, Vector2 corner, Vector2 along, Vector2 across, float fromY, float toY)
    {
        int risers = (int)MathF.Round((fromY - toY) / Rise);
        IReadOnlyList<string> steps = b.Steps(name, corner, along, across, WellFar - WellNear, risers, Tread, fromY, -Rise, fromY + Ceiling, Well, room => Indoors()(room) with { RailTexture = "railing", RailHeight = 1f });
        b.Link(top, steps[0]);
        b.Link(steps[^1], foot);
        Vector2 middle = corner + along * (risers * Tread / 2f) + across * ((WellFar - WellNear) / 2f);
        b.Lamp($"{name}.lamp", steps[risers / 2], new Vector3(middle.X, fromY + Ceiling - 0.15f, middle.Y), WorkLamp, 11f);
    }

    /// <summary>How long a flight is in plan, for a drop between two floors.</summary>
    private static float RunOf(float fromY, float toY) => MathF.Round((fromY - toY) / Rise) * Tread;

    /// <summary>
    /// The four stairs, and what each end of them opens onto. The gates are on the gantries; the way
    /// round Corvane's door is at the foot of the west stair.
    /// </summary>
    private static void BuildStairs(LevelBuilder b, bool corvaneSpared)
    {
        Func<RoomDef, RoomDef> landing = Indoors();

        // Control room to gantry three, on the west: down southwards.
        float run = RunOf(ControlY, GantryThreeY);
        string top = b.Box(ControlStairTop, -WellFar, -16f, -WellNear, -13f, ControlY, ControlY + Ceiling, Well, landing);
        string foot = b.Box(ControlStairFoot, -WellFar, -13f + run, -WellNear, -10f + run, GantryThreeY, GantryThreeY + Ceiling, Well, landing);
        b.Doorway(Control, top, new Vector2(-Ring - 0.25f, -14.5f), 1.3f, 2.2f, Frame, Steel);
        Flight(b, "stair.c", top, foot, new Vector2(-WellFar, -13f), Vector2.UnitY, Vector2.UnitX, ControlY, GantryThreeY);
        b.Doorway(foot, Side(3, "w"), new Vector2(-Ring - 0.25f, -11.5f + run), 1.3f, 2.2f, Frame, Steel);

        // Gantry three to gantry two, on the east: down northwards from the gate.
        run = RunOf(GantryThreeY, GantryTwoY);
        top = b.Box(EastStairTop, WellNear, 1.5f, WellFar, 4.5f, GantryThreeY, GantryThreeY + Ceiling, Well, landing);
        foot = b.Box(EastStairFoot, WellNear, -1.5f - run, WellFar, 1.5f - run, GantryTwoY, GantryTwoY + Ceiling, Well, landing);
        b.Doorway(Side(3, "e"), top, GateThree, 1.4f, 2.3f, Frame, Gate);
        Flight(b, "stair.e", top, foot, new Vector2(WellNear, 1.5f), -Vector2.UnitY, Vector2.UnitX, GantryThreeY, GantryTwoY);
        b.Doorway(foot, Side(2, "n"), new Vector2(Ring + 0.25f, -8.5f), 1.3f, 2.2f, Frame, Steel);

        // Gantry two to gantry one, on the west: down northwards from the gate.
        run = RunOf(GantryTwoY, GantryOneY);
        top = b.Box(WestStairTop, -WellFar, 1.5f, -WellNear, 4.5f, GantryTwoY, GantryTwoY + Ceiling, Well, landing);
        foot = b.Box(WestStairFoot, -WellFar, -1.5f - run, -WellNear, 1.5f - run, GantryOneY, GantryOneY + Ceiling, Well, landing);
        b.Doorway(Side(2, "w"), top, GateTwo, 1.4f, 2.3f, Frame, Gate);
        Flight(b, "stair.w", top, foot, new Vector2(-WellFar, 1.5f), -Vector2.UnitY, Vector2.UnitX, GantryTwoY, GantryOneY);

        // At its foot: the blast door onto gantry one, which is a wall unless Corvane was spared; and
        // the way round it, by the pump room and a pipe passage, with the men in them.
        if (corvaneSpared)
        {
            b.Doorway(foot, Side(1, "n"), CorvaneDoor, 1.4f, 2.3f, Frame);
        }

        string pump = b.Box(Pump, -22f, -13.8f, -WellFar - 0.5f, -2f, GantryOneY, GantryOneY + Ceiling, Works, room => Indoors()(room) with { Hum = 0.9f });
        string bypass = b.Box(Bypass, -WellFar, -13.8f, -4f, -10.8f, GantryOneY, GantryOneY + 3f, Works, room => Indoors(3f)(room) with { Hum = 0.6f });
        b.Doorway(foot, pump, new Vector2(-WellFar - 0.25f, -9f), 1.3f, 2.2f, Frame, Steel);
        b.Doorway(pump, bypass, new Vector2(-WellFar - 0.25f, -12.3f), 1.3f, 2.2f, Frame);
        b.Doorway(bypass, Side(1, "n"), new Vector2(-6f, -10.15f), 1.3f, 2.2f, Frame, Steel);

        // Gantry one to the pit, on the south: down westwards from the gate.
        run = RunOf(GantryOneY, PitY);
        top = b.Box(PitStairTop, 6f, WellNear, 9f, WellFar, GantryOneY, GantryOneY + Ceiling, Well, landing);
        foot = b.Box(PitStairFoot, 3f - run, WellNear, 6f - run, WellFar, PitY, PitY + Ceiling, Well, landing);
        b.Doorway(Side(1, "s"), top, GateOne, 1.4f, 2.3f, Frame, Gate);
        Flight(b, "stair.p", top, foot, new Vector2(6f, WellNear), -Vector2.UnitX, Vector2.UnitY, GantryOneY, PitY);
        b.Doorway(foot, PitSide("s"), new Vector2(4.5f - run, Ring + 0.25f), 1.4f, 2.3f, Frame, Steel);
    }

    /// <summary>
    /// The blast pit: the floor round the missile's foot, an apron to the north of it, Varrick's booth
    /// behind glass at the apron's end, and the booth's vestibule with a shutter on it.
    /// </summary>
    private static void BuildPit(LevelBuilder b)
    {
        float top = PitY + PitCeiling;
        Func<RoomDef, RoomDef> pit = room => Indoors(PitCeiling / 2f)(room) with { RailTexture = "glass_wall", RailHeight = BoothGlass, Hum = 0.7f, LightCell = 1.5f };
        string n = b.Box(PitSide("n"), -Ring, -Ring, Ring, -Core, PitY, top, PitFloor, pit);
        string s = b.Box(PitSide("s"), -Ring, Core, Ring, Ring, PitY, top, PitFloor, pit);
        string w = b.Box(PitSide("w"), -Ring, -Core, -Core, Core, PitY, top, PitFloor, pit);
        string e = b.Box(PitSide("e"), Core, -Core, Ring, Core, PitY, top, PitFloor, pit);
        foreach (string side in (string[])[n, s])
        {
            b.Link(side, w);
            b.Link(side, e);
        }

        foreach (string side in (string[])[n, s, w, e])
        {
            b.Link(side, PitShaft);
        }

        string apron = b.Box(Apron, -Ring, -19.5f, Ring, -Ring, PitY, top, PitFloor, pit);
        b.Link(n, apron);

        // The booth: its front is glass nobody walks or shoots through. (R31 put its floor over a drop,
        // and the floor went with him; R36 gave it a floor like any other, and the base's own guns.)
        string booth = b.Box(Booth, -BoothHalf, BoothZ0, BoothHalf, -19.5f, PitY, PitY + BoothCeiling, Glassed, room => room with
        {
            Ambient = new Vector3(0.34f, 0.33f, 0.36f), TextureMetres = 3.2f, RailTexture = "glass_wall", RailHeight = BoothGlass,
        });
        b.Link(apron, booth, fence: true, head: PitY + BoothGlass);

        // The vestibule is against the booth's east side, and what is between them is the same glass
        // (R34): from it you watch him telephone, and nobody gets at him. R31 had a doorway here, by
        // which he could be shot the moment his shutter was up, and the story's last scene with him.
        string vestibule = b.Box(Vestibule, BoothHalf, BoothZ0, BoothHalf + 3.5f, -19.9f, PitY, PitY + 3f, Desks, room => Indoors(3f)(room) with { RailTexture = "glass_wall", RailHeight = BoothGlass });
        b.Doorway(apron, vestibule, ShutterDoor, 1.4f, 2.3f, Frame, Shutter);
        b.Link(vestibule, booth, fence: true, head: PitY + BoothGlass);

        // Two ready rooms off the pit (R34), where the men who come as the junction boxes go are until
        // they come: a place for them to come out of that is not a gate.
        Func<RoomDef, RoomDef> ready = room => Indoors()(room) with { Hum = 0.3f };
        string west = b.Box(ReadyWest, -16.5f, -4.5f, -WellNear, 4.5f, PitY, PitY + Ceiling, Well, ready);
        string east = b.Box(ReadyEast, WellNear, -18.5f, 16.5f, -12f, PitY, PitY + Ceiling, Well, ready);
        b.Doorway(w, west, ReadyWestDoor, 1.3f, 2.2f, Frame, Steel);
        b.Doorway(apron, east, ReadyEastDoor, 1.3f, 2.2f, Frame, Steel);
    }

    /// <summary>The two ready rooms off the pit, and their doors in plan.</summary>
    public const string ReadyWest = "ready.w", ReadyEast = "ready.e";

    /// <inheritdoc cref="ReadyWest"/>
    public static Vector2 ReadyWestDoor => new(-Ring - 0.25f, -3f);

    /// <inheritdoc cref="ReadyWest"/>
    public static Vector2 ReadyEastDoor => new(Ring + 0.25f, -15.5f);

    /// <summary>The booth in plan, how high its glass stands, and how high its ceiling is.</summary>
    public const float BoothHalf = 4f, BoothZ0 = -23.5f, BoothGlass = 2.8f, BoothCeiling = 3.2f;

    /// <summary>
    /// The flame trench: out of the pit's east side, round a fall by a duct, down a ramp, to a jetty in
    /// a sea cave's mouth and the boat. What happens in it as the base goes is in Countdown.Escape.cs.
    /// </summary>
    private static void BuildTrench(LevelBuilder b)
    {
        Func<RoomDef, RoomDef> burnt = room => room with { Ambient = new Vector3(0.26f, 0.2f, 0.17f), TextureMetres = 3.6f, Fog = new FogDef(new Vector3(0.16f, 0.1f, 0.07f), 10f, 60f) };
        string first = b.Box(Trench[0], TrenchX0, -TrenchHalf, TrenchPlugX0, TrenchHalf, PitY, PitY + 3.6f, Burnt, burnt);
        string second = b.Box(Trench[1], TrenchPlugX1, -TrenchHalf, TrenchRampX0, TrenchHalf, PitY, PitY + 3.6f, Burnt, burnt);
        string ramp = b.Box(Trench[2], TrenchRampX0, -TrenchHalf, TrenchRampX1, TrenchHalf, PitY, PitY + 3.6f, Burnt,
            room => burnt(room) with { FloorGradient = new Vector2((SeaSideY - PitY) / (TrenchRampX1 - TrenchRampX0), 0f) });
        string last = b.Box(Trench[3], TrenchRampX1, -TrenchHalf, TrenchX1, TrenchHalf, SeaSideY, SeaSideY + 4.2f, Burnt, burnt);
        b.Doorway(PitSide("e"), first, TrenchDoor, 3f, 3f, Frame, TrenchLeaf);

        // R36: the roof is already down across the trench between its first two lengths, and the way
        // on is a service duct along its north side: low, narrow, and the only way round.
        float ductZ1 = -TrenchHalf - 0.5f;
        string duct = b.Box(Duct, DuctX0, ductZ1 - DuctWide, DuctX1, ductZ1, PitY, PitY + DuctHigh, Works,
            room => burnt(room) with { TextureMetres = DuctHigh, Hum = 0.5f });
        b.Doorway(first, duct, new Vector2(DuctDoorIn, -TrenchHalf - 0.25f), 1.3f, 1.95f, Frame);
        b.Doorway(duct, second, new Vector2(DuctDoorOut, -TrenchHalf - 0.25f), 1.3f, 1.95f, Frame);
        b.Link(second, ramp);
        b.Link(ramp, last);

        // The jetty, under the sky at dawn, and the boat tied up at its end.
        Func<RoomDef, RoomDef> open = room => room with
        {
            OpenSky = true, Ambient = new Vector3(0.5f, 0.42f, 0.38f), Fog = new FogDef(DawnHorizon * 0.8f, 40f, 220f), LightCell = 2f, TextureMetres = 4f,
        };
        // Both are as wide as the trench: an opening in part of an open side would be drawn as a wall.
        string jetty = b.Box(Jetty, TrenchX1, -TrenchHalf, JettyX1, TrenchHalf, SeaSideY, SeaSideY + 5f, Rock, room => open(room) with
        {
            RailEdges = [LevelBuilder.North, LevelBuilder.South], RailHeight = 0.9f, RailTexture = "rope_rail",
        });
        string boat = b.Box(Boat, JettyX1, -TrenchHalf, BoatX1, TrenchHalf, SeaSideY, SeaSideY + 1f, Planks, room => open(room) with
        {
            RailEdges = [LevelBuilder.North, LevelBuilder.East, LevelBuilder.South], RailHeight = 0.8f, RailTexture = "ship_hull", TextureMetres = 2f,
        });
        b.Link(last, jetty);
        b.Link(jetty, boat);
    }
}
