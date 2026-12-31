using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// EMBASSY (mission 5, R19): an embassy's residence on the night of a reception. You come up the drive as
/// a guest with nothing on you but a camera and a bug. Downstairs is the party: hall, ballroom, terrace,
/// garden, smoking room, dining room. Upstairs is private: the study with the safe and the ledger, the
/// ambassador's office with his telephone. Below stairs is the staff's: kitchen, service corridor, wine
/// cellar, and a door to the lane. Four ways up: the grand stair, the back stair off the pantry, and up the
/// garden front by the trellis or by the ivy, each from the terrace to a balcony.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The ground floor is at 0, the upper floor at <see cref="UpperY"/>, the
/// cellar and the lane at <see cref="CellarY"/>. Rooms stand a wall's thickness apart and are joined by
/// doorways. What is in the rooms is in <c>Embassy.Furnish.cs</c>; who is there and what you are there
/// to do, in <c>Embassy.People.cs</c>. Every number is a first guess: nobody has played it.
/// </remarks>
public static partial class Embassy
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "embassy";

    /// <summary>The pad the mission starts at: on the drive, facing the front door.</summary>
    public const string StartPad = "bay.embassy";

    /// <summary>Heights of the upper floor and of the cellar and the lane behind the house.</summary>
    public const float UpperY = 3.6f;

    /// <inheritdoc cref="UpperY"/>
    public const float CellarY = -3f;

    /// <summary>Ids of rooms the tests and the mission name.</summary>
    public const string Forecourt = "forecourt", Gate = "gate", Hall = "hall", Cloakroom = "cloakroom", Smoking = "smoking", Ballroom = "ballroom",
        Dining = "dining", Pantry = "pantry", Terrace = "terrace", TerraceWest = "terrace.west", Garden = "garden", Kitchen = "svc.kitchen", ServiceCorridor = "svc.corridor",
        WineCellar = "svc.cellar", Lane = "svc.lane", LaneEnd = "svc.lane.end", Landing = "up.landing", Gallery = "up.gallery", Study = "up.study",
        Office = "up.office", Balcony = "up.balcony", BackLanding = "up.back", GuestRoom = "up.guest.2", BalconyWest = "up.balcony.west",
        GuestRoomWest = "up.guest.1";

    /// <summary>Ids of the safe, the ledger in it, the telephone, and what each gives or asks for.</summary>
    public const string Safe = "study.safe", Ledger = "study.ledger", Phone = "office.phone", Combination = "embassy.combination",
        Photographs = "embassy.ledger_photographs", Jacket = "embassy.jacket", Pistol = "embassy.pistol", StudyKey = "embassy.study_key";

    /// <summary>The hidden evidence (STORY, mission 5): the guest list, by the visitors' book in the hall.</summary>
    public const string GuestList = "embassy.guest_list";

    /// <summary>Ids of the rooms an alarm's men wait in, out of sight: a lodge by the gate and a shed down the lane.</summary>
    public const string Lodge = "gate.lodge", Shed = "svc.lane.shed";

    /// <summary>The three cameras upstairs, and the box in the cellar that powers them.</summary>
    public static readonly string[] Cameras = ["cam.gallery", "cam.study", "cam.office"];

    private const float Wall = 0.3f, Ceiling = 3.4f, UpperCeiling = UpperY + 3f, CellarCeiling = -0.4f, GardenWall = 3.4f;
    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;

    private static readonly RoomLook Grand = new("wall_damask", "parquet", "ceiling_plaster");
    private static readonly RoomLook Marble = new("wall_damask", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook Private = new("carriage_panel", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Service = new("ceiling_plaster", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Cellar = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly RoomLook Stone = new("wall_stone", "gravel", "wall_stone");
    private static readonly RoomLook Lawn = new("hedge", "lawn", "hedge");
    private static readonly RoomLook Paved = new("wall_stone", "floor_marble", "wall_stone");
    private static readonly RoomLook Frame = new("door_frame", "parquet", "door_frame");

    private static readonly Vector3 WarmLamp = new(1.05f, 0.82f, 0.52f);
    private static readonly Vector3 Chandelier = new(1.5f, 1.25f, 0.85f);
    private static readonly Vector3 DimLamp = new(0.5f, 0.38f, 0.24f);
    private static readonly Vector3 CoolLamp = new(0.8f, 0.86f, 0.92f);
    private static readonly Vector3 Lantern = new(1.1f, 0.7f, 0.3f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Baize = new(DoorKind.Swing, "door_baize", OpenSeconds: 0.6f);
    private static readonly DoorDef StudyDoor = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f) { Locked = true, HoldSeconds = 6f };
    private static readonly DoorDef Glazed = new(DoorKind.Swing, "door_french", OpenSeconds: 0.6f);
    private static readonly FogDef Indoors = new(new Vector3(0.035f, 0.03f, 0.028f), 16f, 80f);

    /// <summary>What is being built, and the lists the mission is written from.</summary>
    private sealed class Plan(LevelBuilder builder)
    {
        /// <summary>The builder.</summary>
        public LevelBuilder Builder { get; } = builder;

        /// <summary>Every room on the upper floor, the stairs up to it included: no guest's business, nor a waiter's.</summary>
        public List<string> Upstairs { get; } = [];

        /// <summary>Every room below stairs: the staff's, and no guest's.</summary>
        public List<string> BelowStairs { get; } = [];

        /// <summary>The back stair and its landing: no guest's business, but a waiter's way up with a tray.</summary>
        public List<string> BackStair { get; } = [];

        /// <summary>The top steps of the grand stair and the back stair, for joining the upper floor to them.</summary>
        public string GrandStairTop { get; set; } = string.Empty;

        /// <inheritdoc cref="GrandStairTop"/>
        public string BackStairTop { get; set; } = string.Empty;
    }

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        Plan plan = new(b);
        BuildGround(plan);
        BuildUpstairs(plan);
        BuildBelowStairs(plan);
        BuildOutside(plan);
        BuildFacade(plan);
        Furnish(plan);
        Dress(plan);
        DressMore(plan);
        BuildPeople(plan);
        BuildCrowd(plan);
        BuildMission(plan);

        problems = b.Problems;
        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // Beyond the walls: dark ground a little below the lane, and the night.
            Sky = new SkyDef(night.Zenith, night.Horizon, CellarY - 0.4f, "gravel", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>A room of the party: warm and well lit.</summary>
    private static RoomDef Lit(RoomDef room) => room with { Ambient = new Vector3(0.15f, 0.13f, 0.11f), TextureMetres = Ceiling, Hum = 0.2f, Fog = Indoors };

    /// <summary>A private room upstairs: lamps left low.</summary>
    private static RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.12f, 0.11f, 0.112f), TextureMetres = 3f, Fog = Indoors };

    /// <summary>A room of the staff's: plain and bright enough to work in.</summary>
    private static RoomDef Plain(RoomDef room) => room with { Ambient = new Vector3(0.1f, 0.1f, 0.105f), Fog = Indoors };

    /// <summary>A room under the night sky, walled to the height its ceiling says.</summary>
    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightTuning.Default.OutdoorAmbient * 2.3f, LightCell = 2f, TextureMetres = 2.4f,
        Fog = new FogDef(NightTuning.Default.Horizon, 14f, 90f),
    };

    /// <summary>
    /// The ground floor: the hall with the grand stair rising out of its south side, the cloakroom and
    /// smoking room west of it, the pantry and dining room east, and across the back the ballroom, the
    /// service corridor and the kitchen.
    /// </summary>
    private static void BuildGround(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string hall = b.Box(Hall, 16f, 0f, 28f, 9f, 0f, Ceiling, Marble, Lit);
        string cloak = b.Box(Cloakroom, 6f, 0f, 15.7f, 5.7f, 0f, Ceiling, Grand, Lit);
        string smoking = b.Box(Smoking, 6f, 6f, 15.7f, 13.7f, 0f, Ceiling, Private, room => Lit(room) with { Ambient = new Vector3(0.135f, 0.115f, 0.095f) });
        string passWest = b.Box("pass.west", 16f, 9.3f, 19.3f, 14.4f, 0f, Ceiling, Marble, Lit);
        string passEast = b.Box("pass.east", 24.7f, 9.3f, 28f, 14.4f, 0f, Ceiling, Marble, Lit);
        string pantry = b.Box(Pantry, 28.3f, 3f, 30.7f, 8.7f, 0f, Ceiling, Service, Plain);
        string dining = b.Box(Dining, 31f, 0f, 40f, 13.7f, 0f, Ceiling, Grand, Lit);
        string ballroom = b.Box(Ballroom, 6f, 14.7f, 28f, 26.7f, 0f, Ceiling, Grand, room => Lit(room) with { Ambient = new Vector3(0.17f, 0.15f, 0.12f) });
        string corridor = b.Box(ServiceCorridor, 28.3f, 14.4f, 30.7f, 26.7f, 0f, Ceiling, Service, Plain);
        string kitchen = b.Box(Kitchen, 31f, 14f, 40f, 26.7f, 0f, Ceiling, Tiled, room => Plain(room) with { TextureMetres = 1.6f });
        plan.BelowStairs.AddRange([corridor, kitchen]);

        b.Doorway(hall, cloak, new Vector2(15.85f, 3f), 1.2f, 2.2f, Frame);
        b.Doorway(hall, smoking, new Vector2(15.85f, 7.5f), 1.2f, 2.2f, Frame, Wooden);
        b.Doorway(hall, passWest, new Vector2(17.65f, 9.15f), 2.4f, 2.6f, Frame);
        b.Doorway(hall, passEast, new Vector2(26.35f, 9.15f), 2.4f, 2.6f, Frame);
        b.Doorway(passWest, ballroom, new Vector2(17.65f, 14.55f), 2.4f, 2.6f, Frame);
        b.Doorway(passEast, ballroom, new Vector2(26.35f, 14.55f), 2.4f, 2.6f, Frame);
        b.Doorway(hall, pantry, new Vector2(28.15f, 6f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(pantry, dining, new Vector2(30.85f, 6f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(dining, kitchen, new Vector2(35.5f, 13.85f), 1.1f, 2.2f, Frame, Baize);
        b.Doorway(ballroom, corridor, new Vector2(28.15f, 21f), 1f, 2.2f, Frame, Baize);
        b.Doorway(corridor, kitchen, new Vector2(30.85f, 21f), 1.1f, 2.2f, Frame, Baize);

        // The grand stair: eighteen risers south out of the hall, between the two ways through to the ballroom.
        IReadOnlyList<string> grand = b.Steps(
            "up.grand", new Vector2(19.6f, 9f), Vector2.UnitY, Vector2.UnitX, width: 4.8f, count: 18, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: UpperCeiling, Marble with { Floor = "carpet_red", Wall = "ceiling_plaster" }, Lit);
        b.Link(hall, grand[0]);
        plan.Upstairs.AddRange(grand);

        // The back stair: the same climb, out of the pantry, for trays and for anyone not meant to be seen.
        IReadOnlyList<string> back = b.Steps(
            "up.backstair", new Vector2(28.3f, 8.7f), Vector2.UnitY, Vector2.UnitX, width: 2.4f, count: 18, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: UpperCeiling, Service, Plain);
        b.Link(pantry, back[0]);
        plan.BackStair.AddRange(back);
        plan.GrandStairTop = grand[^1];
        plan.BackStairTop = back[^1];

        b.Lamp("hall.chandelier", hall, new Vector3(22f, Ceiling - 0.78f, 4.5f), Chandelier, 10f);
        b.Lamp("hall.lamp.stair", grand[8], new Vector3(22f, UpperY + 2.6f, 11.6f), Chandelier, 9f);
        b.Lamp("cloak.lamp", cloak, new Vector3(11f, Ceiling - 0.2f, 2.8f), WarmLamp, 6.5f);
        b.Lamp("smoking.lamp", smoking, new Vector3(10.8f, 1.35f, 13.3f), Lantern, 6f);
        b.Lamp("pass.west.lamp", passWest, new Vector3(17.65f, Ceiling - 0.2f, 11.8f), WarmLamp, 5f);
        b.Lamp("pass.east.lamp", passEast, new Vector3(26.35f, Ceiling - 0.2f, 11.8f), WarmLamp, 5f);
        b.Lamp("pantry.lamp", pantry, new Vector3(29.5f, Ceiling - 0.2f, 5.8f), CoolLamp, 5f);
        // The back stair has a bulkhead light on each wall: without them no tread could be seen.
        b.Lamp("backstair.lamp", back[9], new Vector3(28.45f, UpperY + 1.2f, 11.5f), CoolLamp, 6f);
        b.Lamp("backstair.lamp.foot", back[1], new Vector3(30.55f, 2.3f, 9.3f), CoolLamp, 5f);
        b.Lamp("dining.lamp.n", dining, new Vector3(35.5f, Ceiling - 0.78f, 4f), Chandelier, 8f);
        b.Lamp("dining.lamp.s", dining, new Vector3(35.5f, Ceiling - 0.78f, 10f), Chandelier, 8f);
        b.Lamp("ballroom.chandelier.w", ballroom, new Vector3(11.5f, Ceiling - 0.78f, 20.7f), Chandelier, 11f);
        b.Lamp("ballroom.chandelier.e", ballroom, new Vector3(22.5f, Ceiling - 0.78f, 20.7f), Chandelier, 11f);
        b.Lamp("corridor.lamp.n", corridor, new Vector3(29.5f, Ceiling - 0.2f, 16.5f), CoolLamp, 5f);
        b.Lamp("corridor.lamp.s", corridor, new Vector3(29.5f, Ceiling - 0.2f, 24.5f), CoolLamp, 5f);
        b.Lamp("kitchen.lamp.n", kitchen, new Vector3(35.5f, Ceiling - 0.2f, 17f), CoolLamp, 7f);
        b.Lamp("kitchen.lamp.s", kitchen, new Vector3(35.5f, Ceiling - 0.2f, 23.5f), CoolLamp, 7f);
    }


    /// <summary>
    /// The upper floor: a landing at the head of the grand stair, a gallery the length of the house, the
    /// study and the ambassador's office north of it, two guest rooms south, and a balcony over the terrace.
    /// </summary>
    private static void BuildUpstairs(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string Upper(string id, float x0, float z0, float x1, float z1, RoomLook look, Func<RoomDef, RoomDef>? change = null)
        {
            string room = b.Box(id, x0, z0, x1, z1, UpperY, UpperCeiling, look, change ?? Dim);
            plan.Upstairs.Add(room);
            return room;
        }

        string landing = Upper(Landing, 19.6f, 14.4f, 24.4f, 17f, Marble with { Floor = "carpet_red" }, room => Lit(room) with { TextureMetres = 3f });
        string gallery = Upper(Gallery, 6f, 17.3f, 40f, 20f, Private);
        string study = Upper(Study, 6f, 9f, 19.3f, 17f, Private);
        string eastPass = Upper("up.pass", 24.7f, 6.3f, 28f, 17f, Private);
        string backLanding = b.Box(BackLanding, 28.3f, 14.1f, 30.7f, 17f, UpperY, UpperCeiling, Service, room => Plain(room) with { Ambient = new Vector3(0.11f, 0.11f, 0.115f) });
        plan.BackStair.Add(backLanding);
        string office = Upper(Office, 31f, 6.3f, 40f, 17f, Private);
        string guestWest = Upper(GuestRoomWest, 6f, 20.3f, 16f, 25.2f, Private);
        string guestEast = Upper(GuestRoom, 16.3f, 20.3f, 28f, 25.2f, Private);
        string balcony = Upper(Balcony, 19f, 25.5f, 27f, 27f, Paved, room => Open(room) with { RailEdges = [East, West], CeilingY = UpperY + 2.5f });

        b.Link(plan.GrandStairTop, landing);
        b.Link(plan.BackStairTop, backLanding);
        b.Doorway(landing, gallery, new Vector2(22f, 17.15f), 2.2f, 2.4f, Frame);
        // The study is kept locked. The key is on his desk in the office; from inside it opens by hand.
        b.Doorway(gallery, study, new Vector2(12f, 17.15f), 1.1f, 2.2f, Frame, StudyDoor);
        b.Device(new DeviceDef { Id = "study.lock", Room = gallery, Position = new Vector3(12.9f, UpperY + 1.2f, 17.33f), Kind = DeviceKind.KeyLock, Key = StudyKey, Door = new Vector2(12f, 17.15f), Armoured = true });
        b.Doorway(gallery, eastPass, new Vector2(26.35f, 17.15f), 1.3f, 2.2f, Frame);
        b.Doorway(eastPass, backLanding, new Vector2(28.15f, 15.5f), 1f, 2.2f, Frame, Wooden);
        b.Doorway(backLanding, office, new Vector2(30.85f, 15.5f), 1f, 2.2f, Frame, Wooden);
        b.Doorway(gallery, office, new Vector2(35f, 17.15f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(gallery, guestWest, new Vector2(11f, 20.15f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(gallery, guestEast, new Vector2(22f, 20.15f), 1.1f, 2.2f, Frame, Wooden);
        b.Doorway(guestEast, balcony, new Vector2(23f, 25.35f), 1.4f, 2.2f, Frame, Glazed);

        // The west guest room has a balcony of its own, between the ballroom's two garden doors: the ivy
        // comes up to it. (Over a door it could not be: the way up the wall and the way through it would
        // be one opening.)
        string balconyWest = Upper(BalconyWest, 11.1f, 25.5f, 15.1f, 27f, Paved, room => Open(room) with { RailEdges = [East, West], CeilingY = UpperY + 2.5f });
        b.Doorway(guestWest, balconyWest, new Vector2(13.1f, 25.35f), 1.4f, 2.2f, Frame, Glazed);

        b.Lamp("landing.lamp", landing, new Vector3(22f, UpperCeiling - 0.3f, 15.7f), WarmLamp, 6f);
        // The gallery is lit where the office is and at the head of the stair, and left dark at the
        // study's end: a man there is not seen from far off, and has to be found by someone walking up.
        b.Lamp("gallery.lamp.m", gallery, new Vector3(22f, UpperCeiling - 0.2f, 18.65f), WarmLamp, 4.5f);
        b.Lamp("gallery.lamp.e", gallery, new Vector3(34f, UpperCeiling - 0.2f, 18.65f), WarmLamp, 7f);
        b.Lamp("study.lamp", study, new Vector3(13.4f, UpperY + 1.25f, 12f), Lantern, 7f);

        // A picture light over the safe: the one thing in the room you came for should not be the darkest.
        b.Lamp("study.safe.lamp", study, new Vector3(6.4f, UpperY + 2.1f, 14.2f), WarmLamp, 4.5f);
        b.Lamp("pass.up.lamp", eastPass, new Vector3(26.35f, UpperCeiling - 0.2f, 11f), DimLamp, 5f);
        b.Lamp("back.lamp", backLanding, new Vector3(29.5f, UpperCeiling - 0.2f, 15.6f), DimLamp, 4f);
        b.Lamp("office.lamp", office, new Vector3(36.4f, UpperY + 1.25f, 9.3f), Lantern, 7f);
        b.Lamp("guest.1.lamp", guestWest, new Vector3(11f, UpperCeiling - 0.2f, 22.7f), WarmLamp, 6f);
        b.Lamp("guest.2.lamp", guestEast, new Vector3(22f, UpperCeiling - 0.2f, 22.7f), WarmLamp, 6f);
    }

    /// <summary>
    /// Below stairs and behind the house: a stair down from a lobby off the kitchen, the wine cellar with
    /// the box the cameras run from, and the staff door to a sunk lane that leads away.
    /// </summary>
    private static void BuildBelowStairs(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string lobby = b.Box("svc.lobby", 40.3f, 21.5f, 42.7f, 24.5f, 0f, Ceiling, Service, Plain);
        IReadOnlyList<string> down = b.Steps(
            "svc.cellarstair", new Vector2(40.3f, 17f), Vector2.UnitY, Vector2.UnitX, width: 2.4f, count: 15, tread: 0.3f, baseY: CellarY, rise: 0.2f, ceilingY: Ceiling, Cellar, Plain);
        string foot = b.Box("svc.cellar.foot", 40.3f, 14f, 42.7f, 17f, CellarY, CellarCeiling, Cellar, Plain);
        string wine = b.Box(WineCellar, 31f, 14f, 40f, 22f, CellarY, CellarCeiling, Cellar, room => room with { Ambient = new Vector3(0.12f, 0.11f, 0.1f), Fog = Indoors });
        string lane = b.Box(Lane, 43f, 6f, 48f, 30f, CellarY, CellarY + GardenWall, Stone, Open);
        string laneEnd = b.Box(LaneEnd, 43f, 30f, 48f, 36f, CellarY, CellarY + GardenWall, Stone, Open);
        plan.BelowStairs.AddRange([lobby, .. down, foot, wine, lane, laneEnd]);

        b.Doorway(Kitchen, lobby, new Vector2(40.15f, 23f), 1f, 2.2f, Frame, Baize);
        b.Link(down[^1], lobby);
        b.Link(foot, down[0]);
        b.Doorway(foot, wine, new Vector2(40.15f, 15.5f), 1f, 2.1f, Frame, Baize);
        b.Doorway(foot, lane, new Vector2(42.85f, 15.5f), 1f, 2.1f, Frame, Baize);
        b.Link(lane, laneEnd);

        b.Lamp("lobby.lamp", lobby, new Vector3(41.5f, Ceiling - 0.2f, 23f), CoolLamp, 4.5f);
        b.Lamp("cellar.stair.lamp", down[7], new Vector3(42.55f, CellarY + 2.9f, 19.2f), CoolLamp, 6f);
        b.Lamp("cellar.foot.lamp", foot, new Vector3(41.5f, CellarCeiling - 0.15f, 15.5f), WarmLamp, 5f);

        // A lamp in each aisle between the racks, at head height on the wall end: over a rack, or up at
        // the vault, it lit nothing but the tops of the racks.
        b.Lamp("cellar.lamp.1", wine, new Vector3(38.9f, CellarY + 1.7f, 16.4f), WarmLamp, 6f);
        b.Lamp("cellar.lamp.2", wine, new Vector3(31.4f, CellarY + 1.7f, 18.8f), WarmLamp, 6f);
        b.Lamp("cellar.lamp.3", wine, new Vector3(38.9f, CellarY + 1.7f, 21.2f), WarmLamp, 6f);

        // Where the alarm's men wait: a shed off the lane with its door shut, not the open end of it,
        // which is also the way out.
        string shed = b.Box(Shed, 48.3f, 22f, 52.5f, 28f, CellarY, CellarY + 2.8f, Cellar, Plain);
        plan.BelowStairs.Add(shed);
        b.Doorway(lane, shed, new Vector2(48.15f, 25f), 1.1f, 2.1f, Frame, Baize);
        b.Lamp("lane.lamp", lane, new Vector3(43.3f, CellarY + 2.6f, 16.6f), Lantern, 7f);
    }

    /// <summary>
    /// Outside: the forecourt and its gate to the north, the terrace along the back of the ballroom with a
    /// trellis up to the balcony, the garden beyond, and the outside of the house, which no room draws.
    /// </summary>
    private static void BuildOutside(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        RoomDef Walled(RoomDef room) => Open(room) with { CeilingY = GardenWall };
        string forecourt = b.Box(Forecourt, 6f, -14f, 40f, -Wall, 0f, GardenWall, Stone, Walled);
        string gate = b.Box(Gate, 19f, -20f, 25f, -14f, 0f, GardenWall, Stone, Walled);
        // The terrace is two rooms, so each of the ballroom's garden doors opens into its own.
        string terraceWest = b.Box(TerraceWest, 6f, 27f, 13f, 32f, 0f, GardenWall, Paved, Walled);
        string terrace = b.Box(Terrace, 13f, 27f, 28f, 32f, 0f, GardenWall, Paved, Walled);
        string side = b.Box("garden.side", 28f, 27f, 40f, 32f, 0f, GardenWall, Lawn with { Wall = "wall_stone" }, Walled);
        string garden = b.Box(Garden, 6f, 33f, 28f, 46f, 0f, GardenWall, Lawn, Walled);
        string gardenEast = b.Box("garden.east", 28f, 32f, 40f, 46f, 0f, GardenWall, Lawn, Walled);

        b.Link(forecourt, gate);

        // The lodge beside the gate: the guard's own room, with its door shut. An alarm's men come out of it.
        string lodge = b.Box(Lodge, 13f, -20f, 18.7f, -14.3f, 0f, 2.8f, Stone with { Floor = "floor_tiles" }, Plain);
        b.Doorway(gate, lodge, new Vector2(18.85f, -17f), 1.1f, 2.1f, Frame, Baize);
        b.Lamp("lodge.lamp", lodge, new Vector3(15.8f, 2.6f, -17f), CoolLamp, 5f);
        b.Doorway(forecourt, Hall, new Vector2(22f, -Wall / 2f), 2f, 2.6f, Frame, Wooden);
        b.Doorway(Ballroom, terraceWest, new Vector2(10f, 26.85f), 1.8f, 2.4f, Frame, Glazed);
        b.Doorway(Ballroom, terrace, new Vector2(16f, 26.85f), 1.8f, 2.4f, Frame, Glazed);
        b.Doorway(Kitchen, side, new Vector2(36f, 26.85f), 1f, 2.2f, Frame, Baize);
        b.Link(terraceWest, terrace);
        b.Link(terrace, side);

        // The terrace's edge: a rail along it with flower beds below, and two flights of steps down to
        // the lawn. A bed is a room you see and shoot across but do not step into from the terrace.
        (string Id, float X0, float X1, bool Steps)[] edge =
        [
            ("bed.1", 6f, 9f, false), ("steps.w", 9f, 11.5f, true), ("bed.2", 11.5f, 13f, false),
            ("bed.3", 13f, 18.5f, false), ("steps.e", 18.5f, 22f, true), ("bed.4", 22f, 28f, false),
        ];
        string? before = null;
        foreach ((string id, float x0, float x1, bool steps) in edge)
        {
            string strip = b.Box($"terrace.{id}", x0, 32f, x1, 33f, 0f, GardenWall, steps ? Paved : Lawn, Walled);
            b.Link(x1 <= 13f ? terraceWest : terrace, strip, fence: !steps);
            b.Link(strip, garden);
            if (before is not null)
            {
                b.Link(before, strip);
            }

            if (!steps)
            {
                // Scenery, so the bed can still be walked through from the lawn: low enough to step over.
                b.Scenery($"terrace.{id}.flowers", strip, new Vector3(x0 + 0.2f, 0f, 32.2f), new Vector3(x1 - 0.2f, 0.4f, 32.8f), "hedge", 0.9f);
            }

            before = strip;
        }

        b.Link(before!, gardenEast);
        b.Link(side, gardenEast);
        b.Link(garden, gardenEast);

        // The trellis: up the wall from the terrace to the balcony of the east guest room.
        b.Link(terrace, Balcony);
        b.Ladder("trellis", terrace, new Vector2(24.6f, 27f), new Vector2(25.4f, 27f), 0f, UpperY, "trellis");

        // The ivy (play-test: "vines you can climb outside embassy"): old growth up the garden front at
        // the terrace's west end, thick enough to climb, to the west guest room's balcony. It comes up
        // at the study's end of the gallery, and its foot is under a lantern, where the terrace man turns.
        b.Link(terraceWest, BalconyWest);
        b.Ladder("ivy", terraceWest, new Vector2(11.4f, 27f), new Vector2(12.2f, 27f), 0f, UpperY, "ivy");

        // The house from outside. Each open room's own wall is the ground floor's face; above it, the
        // upper storey, a cornice and the roof's edge. Thin slabs, clear of every room.
        const float top = UpperCeiling + 0.5f;
        b.Scenery("house.north", forecourt, new Vector3(5.7f, GardenWall, -Wall), new Vector3(40.3f, top, -0.02f), "wall_stone", 2.4f);
        b.Scenery("house.cornice.north", forecourt, new Vector3(5.5f, top, -0.5f), new Vector3(40.5f, top + 0.3f, 0f), "ceiling_plaster", 2f);
        b.Scenery("house.south.w", terraceWest, new Vector3(5.7f, GardenWall, 26.72f), new Vector3(10.85f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.south.m", terraceWest, new Vector3(15.35f, GardenWall, 26.72f), new Vector3(18.75f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.back.w", terraceWest, new Vector3(10.85f, UpperY, 25.22f), new Vector3(12.4f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.back.e", terraceWest, new Vector3(13.8f, UpperY, 25.22f), new Vector3(15.35f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.back.top", terraceWest, new Vector3(12.4f, UpperY + 2.2f, 25.22f), new Vector3(13.8f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.side.w", terraceWest, new Vector3(10.85f, UpperY + 1.1f, 25.48f), new Vector3(11.08f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.side.e", terraceWest, new Vector3(15.12f, UpperY + 1.1f, 25.48f), new Vector3(15.35f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.w.floor", terraceWest, new Vector3(10.85f, GardenWall, 25.48f), new Vector3(15.35f, UpperY - 0.02f, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.south.e", terrace, new Vector3(27.25f, GardenWall, 26.72f), new Vector3(40.3f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.back.w", terrace, new Vector3(18.75f, UpperY, 25.22f), new Vector3(22.3f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.back.e", terrace, new Vector3(23.7f, UpperY, 25.22f), new Vector3(27.25f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.back.top", terrace, new Vector3(22.3f, UpperY + 2.2f, 25.22f), new Vector3(23.7f, top, 25.48f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.side.w", terrace, new Vector3(18.75f, UpperY + 1.1f, 25.48f), new Vector3(18.98f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.side.e", terrace, new Vector3(27.02f, UpperY + 1.1f, 25.48f), new Vector3(27.25f, top, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.balcony.floor", terrace, new Vector3(18.75f, GardenWall, 25.48f), new Vector3(27.25f, UpperY - 0.02f, 26.98f), "wall_stone", 2.4f);
        b.Scenery("house.cornice.south", terrace, new Vector3(5.5f, top, 25.2f), new Vector3(40.5f, top + 0.3f, 27.2f), "ceiling_plaster", 2f);
        b.Scenery("house.east", Lane, new Vector3(42.72f, CellarY + GardenWall, 0f), new Vector3(42.98f, top, 27f), "wall_stone", 2.4f);

        // Lamps: the drive and the terrace lit, the garden left to lanterns and the dark between them.
        b.Lamp("forecourt.lamp.door.w", forecourt, new Vector3(20f, 2.8f, -0.8f), Lantern, 8f);
        b.Lamp("forecourt.lamp.door.e", forecourt, new Vector3(24f, 2.8f, -0.8f), Lantern, 8f);
        // The gate's lantern hangs from an iron arch between the piers.
        b.Lamp("forecourt.lamp.gate", gate, new Vector3(22f, 3.7f, -14.05f), WarmLamp, 9f);
        b.Scenery("gate.arch", gate, new Vector3(18.6f, 4.1f, -14.15f), new Vector3(25.4f, 4.25f, -13.95f), "gun_black", 1f);
        b.Scenery("gate.arch.drop", gate, new Vector3(21.96f, 3.85f, -14.09f), new Vector3(22.04f, 4.1f, -14.01f), "gun_black", 1f);
        b.Lamp("terrace.lamp.w", terraceWest, new Vector3(8f, 2.7f, 27.5f), Lantern, 7f);
        b.Lamp("terrace.lamp.m", terrace, new Vector3(17.5f, 2.7f, 27.5f), Lantern, 7f);
        b.Lamp("garden.lantern.w", garden, new Vector3(9f, 1.8f, 38f), Lantern, 8f);
        b.Lamp("garden.lantern.fountain", garden, new Vector3(17f, 1.9f, 39f), CoolLamp, 8f);
        b.Lamp("garden.lantern.e", gardenEast, new Vector3(32.2f, 1.8f, 42f), Lantern, 8f);
    }
}
