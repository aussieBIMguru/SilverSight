using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// BARRACKS, the first mission (CAMPAIGN 1 ◆): a fenced camp in the snow at night. You start in the trees
/// to the south-west with a long open walk down to the wire, go in through a cut in the fence, take a
/// uniform from the wash house, cross the camp as one of them, open the commandant's safe upstairs in the
/// headquarters, and leave by the gate or the wire.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up; the ground is at 0. The land is 150 by 120 metres and the camp inside the
/// wire 100 by 76, with its buildings well apart: paths between the main ones are lit, the ground behind
/// them is not (Gavin, 23 Dec 2026: "spotlights along pathways, less between buildings but darker").
/// </para>
/// <para>
/// The open ground is written by <see cref="Yard"/>. Every building stands square to the axes: the yard
/// cannot yet cut ground to fit one set at an angle. The people and the mission are in
/// <c>Barracks.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Barracks
{
    /// <summary>The pad the mission starts at: in the trees, facing the camp.</summary>
    public const string StartPad = "bay.barracks";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "barracks";

    /// <summary>The size of the land, and where the wire runs inside it.</summary>
    public const float LandX = 150f, LandZ = 120f, WireWest = 30f, WireNorth = 16f, WireEast = 130f, WireSouth = 92f;

    /// <summary>The height every outside wall and fence is drawn to, and of the headquarters' upper floor.</summary>
    public const float WallTop = 3.4f, UpperY = 3.2f;

    private const float Wall = 0.3f, Ceiling = 3f;

    /// <summary>How far out from the middle of a wall the ground is looked for: just clear of the wall's face.</summary>
    private const float Probe = Wall / 2f + 0.06f;

    private static readonly RoomLook Ground = new("timber_wall", "snow", "snow");
    private static readonly RoomLook Hut = new("timber_wall", "concrete_floor", "timber_wall");
    private static readonly RoomLook Office = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Shed = new("metal_panel", "concrete_floor", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    /// <summary>
    /// Moon on snow: enough to see the camp by, and still under the line the guards count as dark
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>), so open ground at night hides you. A first guess.
    /// </summary>
    public static readonly Vector3 Moonlight = new(0.14f, 0.16f, 0.2f);

    private static readonly Vector3 Haze = new(0.045f, 0.06f, 0.09f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 PathLamp = new(1.9f, 1.55f, 1f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);
    private static readonly DoorDef Metal = new(DoorKind.Slide, "door_metal");
    private static readonly DoorDef Locked = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f) { Locked = true, HoldSeconds = 6f };

    /// <summary>The three spotlights the camp is watched by: a mission asks for them all to be put out.</summary>
    public static IReadOnlyList<string> Spotlights { get; } = ["spot.southwest", "spot.northeast", "spot.headquarters"];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        NightTuning night = NightTuning.Default;
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, 0f, WallTop, Ground, room => room with
        {
            Ambient = Moonlight,
            Fog = new FogDef(Haze, 18f, 95f),
            LightCell = 2f,
            TextureMetres = WallTop,
        })
        {
            EdgeTexture = "wood_dark",
            FenceTexture = "fence_wire",
        };

        // The camp is on the level; the ground climbs away from it to the trees on three sides, so you
        // start above it looking down, and the wire is at the foot of a slope.
        yard.RiseAlongZ(96f, 114f, 3f);
        yard.RiseAlongX(26f, 8f, 2.5f);
        yard.RiseAlongZ(12f, 3f, 1.5f);

        Site site = new(b, yard, trouble);
        BuildWire(yard);
        BuildHuts(site);
        BuildHeadquarters(site);
        yard.Build();
        site.CutDoors();
        BuildPeople(site);
        BuildOutdoors(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            // Beyond the trees the snow goes on: the "sea" is a field of it, a hand below the ground.
            Sky = new SkyDef(night.Zenith, Haze, -0.4f, "snow", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The wire: four sides, a cut at the south-west for you, and the gate in the east side.</summary>
    private static void BuildWire(Yard yard)
    {
        yard.Fence("wire.north", WireWest, WireNorth, WireEast, WireNorth);
        yard.Fence("wire.west", WireWest, WireNorth, WireWest, WireSouth);
        yard.Fence("wire.south.west", WireWest, WireSouth, 37f, WireSouth);
        yard.Fence("wire.south.east", 39f, WireSouth, WireEast, WireSouth);
        yard.Fence("wire.east.north", WireEast, WireNorth, WireEast, 74f);
        yard.Fence("wire.east.south", WireEast, 80f, WireEast, WireSouth);

        // Two watchtowers: solid legs here, a cab and a lamp above them later.
        yard.Solid("tower.southwest", 33f, 86f, 35.4f, 88.4f, "timber_wall");
        yard.Solid("tower.northeast", 124f, 19f, 126.4f, 21.4f, "timber_wall");
    }

    /// <summary>
    /// Everything with one room: the motor pool, the wash house, three sleeping huts, the mess, the radio
    /// hut, the generator shed and the gatehouse. Each has one job, and they stand well apart.
    /// </summary>
    private static void BuildHuts(Site s)
    {
        LevelBuilder b = s.Builder;

        // The motor pool: two lorries, fuel, and the second dead drop under a tarpaulin. Square to the road.
        string motor = s.Building("motor", 36f, 72f, 52f, 84f, "metal_panel", Shed);
        s.Door(motor, 44f, 72f - Wall / 2f, 2.6f, null);
        s.Door(motor, 52f + Wall / 2f, 80f, 1.2f, Metal);
        b.Lamp("motor.lamp.1", motor, new Vector3(41f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        b.Lamp("motor.lamp.2", motor, new Vector3(48.5f, Ceiling - 0.15f, 78.1f), CoolLamp, 9f);
        foreach ((string id, float z, float yaw) in new[] { ("a", 74.6f, 0f), ("b", 79.4f, 0f) })
        {
            b.Prop($"motor.lorry.{id}.cab", motor, new Vector3(37f, 0f, z), new Vector3(39.2f, 2.2f, z + 2.3f), "hull_plate", 1.1f, yaw);
            b.Prop($"motor.lorry.{id}.bed", motor, new Vector3(39.2f, 0f, z), new Vector3(43.6f, 1.2f, z + 2.3f), "crate_wood", 1.2f, yaw);
            b.Prop($"motor.lorry.{id}.tilt", motor, new Vector3(39.4f, 1.2f, z + 0.1f), new Vector3(43.6f, 2.3f, z + 2.2f), "cloth_olive", 1f, yaw);
        }

        b.Drum("motor.drum.1", motor, new Vector3(50.8f, 0f, 73.2f));
        b.Drum("motor.drum.2", motor, new Vector3(49.8f, 0f, 73.2f));
        b.Drum("motor.drum.3", motor, new Vector3(50.8f, 0f, 74.3f));
        b.Prop("motor.bench", motor, new Vector3(46f, 0f, 83f), new Vector3(51.6f, 0.9f, 83.8f), "crate_metal", 1.2f);
        b.Crate("motor.crate", motor, new Vector3(44.4f, 0f, 82.4f), new Vector3(45.4f, 1f, 83.4f), yawDegrees: 25f);

        // The wash house, set at an angle to everything: the man in it has the uniform on him, and the
        // key to the headquarters' side door is in a locker. Inside, x runs along its length and z across.
        Cabin wash = s.Cabin("wash", new Vector2(64.3f, 80.6f), 8f, 7f, 20f, "timber_wall", Hut);
        wash.Door(0f, -1, 1.1f, Wooden);
        wash.Lamp("wash.lamp", 0f, 0f, WarmLamp, 6f);
        wash.Prop("wash.trough", -3.7f, 2.7f, 1f, 3.3f, 0f, 0.85f, "metal_panel", 1.2f);
        wash.Prop("wash.lockers", 3.3f, -2.5f, 3.8f, 1.5f, 0f, 1.9f, "crate_metal", 1.2f);
        wash.Prop("wash.bench", -3.6f, -3.1f, -1.6f, -2.5f, 0f, 0.45f, "crate_wood", 1.4f);

        // Three sleeping huts, none square to another: bunks down both long walls. Two are where an
        // alarm's men come from; in the third, two sleep.
        Cabin[] huts =
        [
            s.Cabin("hut.1", new Vector2(42f, 54f), 12f, 8f, 14f, "timber_wall", Hut),
            s.Cabin("hut.2", new Vector2(42f, 38f), 12f, 8f, 76f, "timber_wall", Hut),
            s.Cabin("hut.3", new Vector2(62f, 26f), 12f, 8f, 18f, "timber_wall", Hut),
        ];
        huts[0].Door(0f, 1, 1.1f, Wooden, alongX: false);
        huts[1].Door(0f, 1, 1.1f, Wooden);
        huts[2].Door(0f, 1, 1.1f, Wooden);
        for (int hut = 0; hut < huts.Length; hut++)
        {
            huts[hut].Lamp($"hut.{hut + 1}.lamp", 0f, 0f, WarmLamp, hut == 2 ? 3.5f : 6f);
            for (int bunk = 0; bunk < 3; bunk++)
            {
                float along = -5.5f + bunk * 3.4f;
                huts[hut].Prop($"hut.{hut + 1}.bunk.n{bunk + 1}", along, -3.7f, along + 2f, -2.8f, 0f, 0.5f, "crate_wood", 2f);

                // The middle of the south wall is where two of the huts have their door: no bunk across it.
                if (bunk != 1)
                {
                    huts[hut].Prop($"hut.{hut + 1}.bunk.s{bunk + 1}", along, 2.8f, along + 2f, 3.7f, 0f, 0.5f, "crate_wood", 2f);
                }
            }
        }

        // The mess: long tables, a stove, the cook. Square, facing the parade ground.
        string mess = s.Building("mess", 78f, 21f, 96f, 33f, "timber_wall", Hut);
        s.Door(mess, 87f, 33f + Wall / 2f, 1.3f, Wooden);
        s.Door(mess, 78f - Wall / 2f, 27f, 1.1f, Wooden);
        b.Lamp("mess.lamp.1", mess, new Vector3(83f, Ceiling - 0.15f, 27f), WarmLamp, 7.5f);
        b.Lamp("mess.lamp.2", mess, new Vector3(91f, Ceiling - 0.15f, 27f), WarmLamp, 7.5f);
        b.Prop("mess.table.1", mess, new Vector3(80.5f, 0f, 23f), new Vector3(85.5f, 0.75f, 24.2f), "crate_wood", 1.6f, 6f);
        b.Prop("mess.table.2", mess, new Vector3(80.5f, 0f, 29.6f), new Vector3(85.5f, 0.75f, 30.8f), "crate_wood", 1.6f, -4f);
        b.Prop("mess.table.3", mess, new Vector3(88.6f, 0f, 23f), new Vector3(93.6f, 0.75f, 24.2f), "crate_wood", 1.6f);
        b.Prop("mess.stove", mess, new Vector3(94.4f, 0f, 30.4f), new Vector3(95.7f, 1.1f, 32.6f), "hull_rust", 1f);
        b.Button("alarm.mess", mess, new Vector3(95.97f, 1.3f, 22f), ButtonAction.Alarm, "button_hurt");

        // The radio hut, turned to face the mast that isn't drawn: the set, and the terminal with the codes.
        Cabin radio = s.Cabin("radio", new Vector2(111.2f, 26f), 8f, 8f, 70f, "timber_wall", Hut);
        radio.Door(0f, -1, 1.1f, Wooden, alongX: false);
        radio.Lamp("radio.lamp", 0f, 0f, CoolLamp, 6f);
        radio.Prop("radio.desk", -3f, -3.8f, 3f, -3f, 0f, 0.9f, "console", 1.2f);
        b.Device(new DeviceDef
        {
            Id = "radio.terminal", Room = radio.Room, Position = radio.Point(0f, -2.94f, 1.1f), Kind = DeviceKind.Terminal,
            Menu = [new TerminalEntry("COPY CODE BOOK", TerminalAction.CopyFiles, Target: "barracks.codes", Seconds: 6f), new TerminalEntry("ALARM", TerminalAction.StopAlarm)],
        });
        b.Button("alarm.radio", radio.Room, radio.Point(-3.97f, 2.6f, 1.3f), ButtonAction.Alarm, "button_hurt");

        // The generator shed: the breaker that feeds the three spotlights.
        string generator = s.Building("generator", 118f, 40f, 125f, 47f, "metal_panel", Shed);
        s.Door(generator, 118f - Wall / 2f, 43.5f, 1.1f, Metal);
        b.Lamp("generator.lamp", generator, new Vector3(121.5f, Ceiling - 0.15f, 43.5f), new Vector3(0.95f, 0.25f, 0.18f), 5.5f);
        b.Prop("generator.set", generator, new Vector3(122f, 0f, 44.5f), new Vector3(124.6f, 1.4f, 46.6f), "console", 1.2f);
        b.Device(new DeviceDef
        {
            Id = "generator.breaker", Room = generator, Position = new Vector3(121.5f, 1.3f, 40.03f), Kind = DeviceKind.BreakerBox, Links = [.. Spotlights],
        });
        b.Change(generator, room => room with { Hum = 1f });

        // The gatehouse, inside the wire by the gate, turned to watch the road.
        Cabin gate = s.Cabin("gatehouse", new Vector2(124f, 85f), 6f, 6f, 15f, "timber_wall", Hut);
        gate.Door(0f, -1, 1.1f, Wooden);
        gate.Lamp("gatehouse.lamp", 0f, 0f, WarmLamp, 5.5f);
        gate.Prop("gatehouse.desk", -2.7f, 1.8f, -0.6f, 2.7f, 0f, 0.9f, "crate_wood", 1.4f);
        b.Button("alarm.gate", gate.Room, gate.Point(2.97f, -2f, 1.3f), ButtonAction.Alarm, "button_hurt");
    }
    /// <summary>
    /// The headquarters, on two floors. Below: a hall behind the front door, the duty room, a strong room
    /// (which holds the safe's alarm box and nothing else worth having), a corridor, a back room with the
    /// side door, and the stair. Above: a corridor, the commandant's office with the safe, and the room he
    /// sleeps in.
    /// </summary>
    private static void BuildHeadquarters(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Yard.Solid("headquarters", 96f - Wall, 54f - Wall, 120f + Wall, 72f + Wall, "concrete_wall");
        s.Roof("headquarters.upper", 96f - Wall, 54f - Wall, 120f + Wall, 72f + Wall, WallTop, UpperY + Ceiling + 0.3f, "concrete_wall");
        s.Roof("headquarters.roof", 96f - 0.8f, 54f - 0.8f, 120f + 0.8f, 72f + 0.8f, UpperY + Ceiling + 0.3f, UpperY + Ceiling + 0.5f, "snow");

        RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) };
        string hall = b.Box("hq.hall", 96f, 60f, 104f, 66f, 0f, Ceiling, Office, Dim);
        string duty = b.Box("hq.duty", 96f, 54f, 104f, 59.7f, 0f, Ceiling, Office, Dim);
        string strong = b.Box("hq.strong", 96f, 66.3f, 104f, 72f, 0f, Ceiling, Shed, Dim);
        string corridor = b.Box("hq.corridor", 104.3f, 54f, 108f, 72f, 0f, Ceiling, Office, Dim);
        string back = b.Box("hq.back", 108.3f, 66f, 120f, 72f, 0f, Ceiling, Office, Dim);
        string foot = b.Box("hq.stair.foot", 108.3f, 54f, 111.3f, 57f, 0f, Ceiling, Office, Dim);

        s.Door(hall, 96f - Wall / 2f, 63f, 1.4f, Wooden);
        s.Door(back, 114f, 72f + Wall / 2f, 1.1f, Locked);

        b.Doorway(hall, duty, new Vector2(100f, 59.85f), 1.1f, 2.1f, Frame, Wooden);
        b.Doorway(hall, strong, new Vector2(100f, 66.15f), 1.1f, 2.1f, Frame, Metal);
        b.Doorway(hall, corridor, new Vector2(104.15f, 63f), 1.3f, 2.1f, Frame);
        b.Doorway(corridor, back, new Vector2(108.15f, 69f), 1.1f, 2.1f, Frame, Wooden);
        b.Doorway(corridor, foot, new Vector2(108.15f, 55.5f), 1.2f, 2.1f, Frame);

        // The stair: sixteen risers south from its foot, up to a landing on the upper floor.
        IReadOnlyList<string> steps = b.Steps(
            "hq.stair", new Vector2(108.3f, 57f), Vector2.UnitY, Vector2.UnitX, width: 3f, count: 16, tread: 0.3f, baseY: 0f, rise: 0.2f, ceilingY: UpperY + Ceiling, Office, Dim);
        string landing = b.Box("hq.landing", 108.3f, 61.8f, 111.3f, 64.5f, UpperY, UpperY + Ceiling, Office, Dim);
        b.Link(foot, steps[0]);
        b.Link(steps[^1], landing);

        string upper = b.Box("hq.upper", 104.3f, 54f, 108f, 72f, UpperY, UpperY + Ceiling, Office, Dim);
        string office = b.Box("hq.office", 96f, 60f, 104f, 72f, UpperY, UpperY + Ceiling, Office, Dim);
        string bedroom = b.Box("hq.bedroom", 96f, 54f, 104f, 59.7f, UpperY, UpperY + Ceiling, Office, room => room with { Ambient = new Vector3(0.035f, 0.035f, 0.045f) });
        b.Doorway(landing, upper, new Vector2(108.15f, 63.2f), 1.2f, 2.1f, Frame);

        // The office door answers to the duty officer's card. Nobody else has one.
        b.Doorway(upper, office, new Vector2(104.15f, 66f), 1.2f, 2.1f, Frame, new DoorDef(DoorKind.Slide, "door_metal") { Locked = true, HoldSeconds = 6f });
        b.Device(new DeviceDef { Id = "hq.office.reader", Room = upper, Position = new Vector3(104.33f, UpperY + 1.3f, 67.2f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = new Vector2(104.15f, 66f) });
        b.Doorway(office, bedroom, new Vector2(100f, 59.85f), 1.1f, 2.1f, Frame, Wooden);

        b.Lamp("hq.hall.lamp", hall, new Vector3(100f, Ceiling - 0.15f, 63f), WarmLamp, 7f);
        b.Lamp("hq.duty.lamp", duty, new Vector3(100f, Ceiling - 0.15f, 57f), WarmLamp, 6f);
        b.Lamp("hq.strong.lamp", strong, new Vector3(100f, Ceiling - 0.15f, 69f), CoolLamp, 5f);
        b.Lamp("hq.corridor.lamp.1", corridor, new Vector3(106.1f, Ceiling - 0.15f, 58f), CoolLamp, 6f);
        b.Lamp("hq.corridor.lamp.2", corridor, new Vector3(106.1f, Ceiling - 0.15f, 68f), CoolLamp, 6f);
        b.Lamp("hq.back.lamp", back, new Vector3(114f, Ceiling - 0.15f, 69f), CoolLamp, 6f);
        b.Lamp("hq.landing.lamp", landing, new Vector3(109.8f, UpperY + Ceiling - 0.15f, 63f), WarmLamp, 6f);
        b.Lamp("hq.upper.lamp", upper, new Vector3(106.1f, UpperY + Ceiling - 0.15f, 63f), CoolLamp, 7f);
        b.Lamp("hq.office.lamp", office, new Vector3(100f, UpperY + Ceiling - 0.15f, 67f), WarmLamp, 6.5f);

        // A night light by his cot: enough to see him by, not enough to be seen by.
        b.Lamp("hq.bedroom.lamp", bedroom, new Vector3(99.1f, UpperY + 1.5f, 54.3f), new Vector3(0.5f, 0.32f, 0.18f), 4f);

        // The duty room: a desk, the camp's main alarm box, and the one vest in the place.
        b.Prop("hq.duty.desk", duty, new Vector3(96.4f, 0f, 54.4f), new Vector3(99f, 0.9f, 55.3f), "crate_wood", 1.4f);
        b.Prop("hq.duty.cabinet", duty, new Vector3(103.2f, 0f, 54.4f), new Vector3(103.8f, 1.8f, 56.4f), "crate_metal", 1.2f);
        b.Button("alarm.duty", duty, new Vector3(96.03f, 1.3f, 58.6f), ButtonAction.Alarm, "button_hurt");
        b.Item("hq.armour", duty, new Vector3(102.6f, 0f, 58.6f), ItemKind.Armour);

        // The strong room: shelves of stamped, numbered boxes, and on the wall the box the safe upstairs is wired to.
        b.Prop("hq.strong.shelf.1", strong, new Vector3(96.3f, 0f, 70.9f), new Vector3(101f, 1.8f, 71.7f), "crate_metal", 1.2f);
        b.Prop("hq.strong.shelf.2", strong, new Vector3(96.3f, 0f, 66.7f), new Vector3(96.9f, 1.8f, 70.5f), "crate_metal", 1.2f);
        b.Device(new DeviceDef { Id = "hq.wire", Room = strong, Position = new Vector3(103.97f, 1.4f, 70f), Kind = DeviceKind.BreakerBox });
        b.Crate("hq.back.crates", back, new Vector3(117.8f, 0f, 66.6f), new Vector3(119.2f, 1.2f, 68f), yawDegrees: 15f);

        // The office: his desk, a wall of books, and the safe behind them, not down in the strong room.
        b.Prop("hq.office.desk", office, new Vector3(98f, UpperY, 68.4f), new Vector3(101.6f, UpperY + 0.85f, 69.6f), "crate_wood", 1.6f);
        b.Prop("hq.office.books.1", office, new Vector3(96.2f, UpperY, 60.4f), new Vector3(96.7f, UpperY + 2.2f, 64.4f), "crate_wood", 0.8f);
        b.Prop("hq.office.books.2", office, new Vector3(96.2f, UpperY, 66f), new Vector3(96.7f, UpperY + 2.2f, 71.6f), "crate_wood", 0.8f);
        b.Device(new DeviceDef
        {
            Id = "hq.safe", Room = office, Position = new Vector3(96.03f, UpperY + 1.2f, 65.2f), Kind = DeviceKind.Safe,
            Combination = [12, 31, 7], Holds = "barracks.dossier", AlarmWire = "hq.wire",
        });

        // His bedroom: a cot, and on the table beside it the letter he never finished.
        b.Prop("hq.bedroom.cot", bedroom, new Vector3(96.3f, UpperY, 54.4f), new Vector3(98.4f, UpperY + 0.5f, 55.4f), "crate_wood", 2f);
        b.Prop("hq.bedroom.table", bedroom, new Vector3(98.7f, UpperY, 54.4f), new Vector3(99.5f, UpperY + 0.6f, 55.1f), "crate_wood", 0.8f);
        b.Item("barracks.letter", bedroom, new Vector3(99.4f, UpperY, 55.9f), ItemKind.Quest);
    }

    /// <summary>
    /// What stands in the open: lamps along the paths and none behind the buildings, the three spotlights,
    /// the towers' cabs, a flagpole, firs, and the two dead drops.
    /// </summary>
    private static void BuildOutdoors(Site s)
    {
        LevelBuilder b = s.Builder;

        // Lit: the gate, the road in to the headquarters, and the way from there round the parade ground
        // to the mess and the huts. A lamp every fourteen metres or so, each a pool with dark between.
        (float X, float Z)[] lamps =
        [
            (126f, 77f), (112f, 77f), (93f, 76f), (92.5f, 63f), (90f, 49f), (87f, 36.5f), (72f, 33f),
            (52f, 40f), (52f, 56f), (56f, 70f), (59f, 74.5f), (112f, 33f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            (float x, float z) = lamps[i];
            string room = s.Yard.At(x, z);
            if (room.Length == 0)
            {
                s.Trouble.Add($"Path lamp {i + 1} at ({x}, {z}) is not on open ground.");
                continue;
            }

            b.Lamp($"path.lamp.{i + 1}", room, new Vector3(x, 4f, z), PathLamp, 9.5f);
            b.Scenery($"path.post.{i + 1}", room, new Vector3(x - 0.07f, 0f, z - 0.07f), new Vector3(x + 0.07f, 3.9f, z + 0.07f), "hull_rust");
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

        string anywhere = s.Yard.At(10f, 110f);

        // The tops of the firs, cut out against the sky, one row of them stood behind the dark of the
        // wood on every side. The board is one tile high, so no tree stands on another.
        const float TreesBase = 2f, TreesTop = 13f, TreesTile = TreesTop - TreesBase;
        b.Scenery("trees.north", anywhere, new Vector3(-4f, TreesBase, -0.6f), new Vector3(LandX + 4f, TreesTop, -0.4f), "treeline", TreesTile);
        b.Scenery("trees.south", anywhere, new Vector3(-4f, TreesBase, LandZ + 0.4f), new Vector3(LandX + 4f, TreesTop, LandZ + 0.6f), "treeline", TreesTile);
        b.Scenery("trees.west", anywhere, new Vector3(-0.6f, TreesBase, -4f), new Vector3(-0.4f, TreesTop, LandZ + 4f), "treeline", TreesTile);
        b.Scenery("trees.east", anywhere, new Vector3(LandX + 0.4f, TreesBase, -4f), new Vector3(LandX + 0.6f, TreesTop, LandZ + 4f), "treeline", TreesTile);
        b.Scenery("tower.southwest.cab", anywhere, new Vector3(32.6f, 4.6f, 85.6f), new Vector3(35.8f, 6.8f, 88.8f), "timber_wall", 2f);
        b.Scenery("tower.southwest.legs", anywhere, new Vector3(33.2f, WallTop, 86.2f), new Vector3(35.2f, 4.6f, 88.2f), "timber_wall", 2f);
        b.Scenery("tower.northeast.cab", anywhere, new Vector3(123.6f, 4.6f, 18.6f), new Vector3(126.8f, 6.8f, 21.8f), "timber_wall", 2f);
        b.Scenery("tower.northeast.legs", anywhere, new Vector3(124.2f, WallTop, 19.2f), new Vector3(126.2f, 4.6f, 21.2f), "timber_wall", 2f);
        b.Scenery("parade.flagpole", anywhere, new Vector3(73.9f, 0f, 54.9f), new Vector3(74.1f, 8f, 55.1f), "metal_panel");
        b.Scenery("gate.bar", anywhere, new Vector3(129.8f, 1f, 74f), new Vector3(129.95f, 1.12f, 74.6f), "hazard_stripes", 0.5f);

        // Firs out in the snow between you and the wire: something to stand behind on the way down.
        (float X, float Z)[] firs = [(12f, 100f), (22f, 96f), (9f, 84f), (20f, 76f), (48f, 104f), (62f, 110f), (58f, 99f), (84f, 106f), (104f, 101f), (20f, 52f), (12f, 34f)];
        for (int i = 0; i < firs.Length; i++)
        {
            (float x, float z) = firs[i];
            string room = s.Yard.Holding(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
            if (room.Length == 0)
            {
                continue;
            }

            float foot = s.Yard.HeightAt(x, z);
            b.Prop($"fir.{i + 1}.trunk", room, new Vector3(x - 0.25f, foot - 0.3f, z - 0.25f), new Vector3(x + 0.25f, foot + 2.2f, z + 0.25f), "timber_wall", 1f);
            // Three tiers of boughs, each smaller and turned against the one below, in a leaf pattern
            // with holes in it: a fir by its outline, not a box with a picture of trees on it.
            for (int tier = 0; tier < 3; tier++)
            {
                float half = 1.7f - tier * 0.5f, low = foot + 1.3f + tier * 1.3f;
                b.Scenery($"fir.{i + 1}.boughs.{tier + 1}", room, new Vector3(x - half, low, z - half), new Vector3(x + half, low + 1.5f, z + half), "foliage", 1.5f, yawDegrees: 12f + tier * 33f + i * 7f);
            }
        }

        // Cover inside the wire, off the paths: crates by the motor pool and behind the mess.
        (string Id, float X, float Z, float Size)[] crates = [("wire", 41f, 88.5f, 1.1f), ("motor", 54.5f, 73f, 1f), ("mess", 99f, 26f, 1.2f), ("huts", 50f, 46.5f, 1f), ("hq", 92f, 70f, 1.1f)];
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
        b.Weapon("drop.motor.rifle", "motor", new Vector3(44.6f, 0f, 78.2f), "kolt_varga_74");
        b.Weapon("drop.motor.grenades", "motor", new Vector3(45.4f, 0f, 78.2f), "grenade");
        b.Carried("barracks.uniform", "soldier.wash", ItemKind.Uniform);
        b.Item("barracks.side_key", wash.Room, wash.Point(2.6f, 2.6f), ItemKind.Key);

        // The side door's lock is on the outside, where the man with the key needs it; from inside it opens by hand.
        b.Device(new DeviceDef { Id = "hq.side.lock", Room = s.Yard.At(115.2f, 72.7f), Position = new Vector3(115.2f, 1.2f, 72.33f), Kind = DeviceKind.KeyLock, Key = "barracks.side_key", Door = new Vector2(114f, 72.15f) });

        Vector3 start = new(18f, s.Yard.HeightAt(18f, 112f), 112f);
        b.Pad(StartPad, s.Yard.At(start.X, start.Z), start, -40f);
        b.Pad(HalcyonRig.StartPad, s.Yard.At(start.X, start.Z), start, -40f);
    }

    /// <summary>What the level's builders share: the level, its ground, and the doors waiting for the ground to be laid.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        private readonly List<(string Room, float X, float Z, float Width, DoorDef? Door)> _doors = [];
        private readonly List<(string Room, Vector2 At, Vector2 Outside, float Width, DoorDef? Door)> _cabinDoors = [];

        /// <summary>The cabins set at an angle, by name.</summary>
        public Dictionary<string, Cabin> Cabins { get; } = new(StringComparer.Ordinal);

        /// <summary>
        /// A one-room cabin set at an angle: its inside as a turned room, its outside as an angled plot
        /// on the ground, and a roof of snow turned with it.
        /// </summary>
        public Cabin Cabin(string id, Vector2 centre, float width, float depth, float yaw, string outside, RoomLook look)
        {
            Yard.Angled(id, centre, width + Wall * 2f, depth + Wall * 2f, yaw, outside);
            _turnedRoofs.Add((id + ".roof", new Vector3(centre.X - width / 2f - 0.8f, WallTop, centre.Y - depth / 2f - 0.8f), new Vector3(centre.X + width / 2f + 0.8f, WallTop + 0.25f, centre.Y + depth / 2f + 0.8f), yaw));
            string room = Builder.Turned(id, centre, width, depth, yaw, 0f, Ceiling, look, def => def with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) });
            Cabin cabin = new(this, room, centre, width, depth, yaw);
            Cabins[id] = cabin;
            return cabin;
        }

        /// <summary>Notes a cabin's outside door, with a point on the ground in front of it.</summary>
        public void CabinDoor(string room, Vector2 at, Vector2 outside, float width, DoorDef? door) => _cabinDoors.Add((room, at, outside, width, door));

        private readonly List<(string Id, Vector3 Min, Vector3 Max, float Yaw)> _turnedRoofs = [];
        private readonly List<(string Id, Vector3 Min, Vector3 Max, string Texture)> _roofs = [];

        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>A one-room building: its inside as a room, its outside as a block on the ground, and a roof of snow.</summary>
        public string Building(string id, float x0, float z0, float x1, float z1, string outside, RoomLook look)
        {
            Yard.Solid(id, x0 - Wall, z0 - Wall, x1 + Wall, z1 + Wall, outside);
            Roof(id + ".roof", x0 - 0.8f, z0 - 0.8f, x1 + 0.8f, z1 + 0.8f, WallTop, WallTop + 0.25f, "snow");
            return Builder.Box(id, x0, z0, x1, z1, 0f, Ceiling, look, room => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) });
        }

        /// <summary>Something over a building that is only looked at: a roof, an upper storey's outside.</summary>
        public void Roof(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture) =>
            _roofs.Add((id, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture));

        /// <summary>Notes an outside door, in the middle of a building's wall: cut once the ground is laid.</summary>
        public void Door(string room, float x, float z, float width, DoorDef? door) => _doors.Add((room, x, z, width, door));

        /// <summary>Cuts every outside door through to the ground beside it, and puts the roofs on.</summary>
        public void CutDoors()
        {
            foreach ((string room, float x, float z, float width, DoorDef? door) in _doors)
            {
                // The ground is on exactly one side of a point in the middle of an outside wall.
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

            foreach ((string room, Vector2 at, Vector2 outside, float width, DoorDef? door) in _cabinDoors)
            {
                string ground = Yard.At(outside.X, outside.Y);
                if (ground.Length == 0 || Builder.Doorway(ground, room, at, width, 2.1f, Frame, door).Count == 0)
                {
                    Trouble.Add($"The outside door of '{room}' at ({at.X}, {at.Y}) has no ground to open onto.");
                }
            }

            string anywhere = Yard.At(10f, 110f);
            foreach ((string id, Vector3 min, Vector3 max, string texture) in _roofs)
            {
                Builder.Scenery(id, anywhere, min, max, texture, 3f);
            }

            foreach ((string id, Vector3 min, Vector3 max, float yaw) in _turnedRoofs)
            {
                Builder.Scenery(id, anywhere, min, max, "snow", 3f, yaw);
            }
        }
    }

    /// <summary>
    /// A cabin set at an angle, and where things are inside it: x runs along its width and z along its
    /// depth from its middle, as if it stood square, and it works out where that really is.
    /// </summary>
    private sealed class Cabin(Site site, string room, Vector2 centre, float width, float depth, float yaw)
    {
        /// <summary>The id of its room.</summary>
        public string Room => room;

        /// <summary>How far it is turned, in degrees.</summary>
        public float Yaw => yaw;

        /// <summary>A place inside it, in the world.</summary>
        public Vector3 Point(float x, float z, float y = 0f)
        {
            (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
            return new Vector3(centre.X + x * cos + z * sin, y, centre.Y - x * sin + z * cos);
        }

        /// <summary>A facing inside it (0 is towards its own north wall), as a facing in the world.</summary>
        public float Facing(float degrees) => degrees + yaw;

        /// <summary>Hangs a lamp from its ceiling.</summary>
        public void Lamp(string id, float x, float z, Vector3 colour, float radius) => site.Builder.Lamp(id, room, Point(x, z, Ceiling - 0.15f), colour, radius);

        /// <summary>Stands a box in it, square to its walls.</summary>
        public void Prop(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres)
        {
            Vector3 middle = Point((x0 + x1) / 2f, (z0 + z1) / 2f);
            float halfX = MathF.Abs(x1 - x0) / 2f, halfZ = MathF.Abs(z1 - z0) / 2f;
            site.Builder.Prop(id, room, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, yaw);
        }

        /// <summary>
        /// Cuts an outside door. With <paramref name="alongX"/>, in a wall that runs along its width:
        /// <paramref name="side"/> −1 for its north wall, 1 for its south. Without, in an end wall: −1 west, 1 east.
        /// </summary>
        public void Door(float along, int side, float doorWidth, DoorDef? door, bool alongX = true)
        {
            float out1 = (alongX ? depth : width) / 2f + Wall / 2f, out2 = out1 + Probe;
            Vector3 at = alongX ? Point(along, side * out1) : Point(side * out1, along);
            Vector3 outside = alongX ? Point(along, side * out2) : Point(side * out2, along);
            site.CabinDoor(room, new Vector2(at.X, at.Z), new Vector2(outside.X, outside.Z), doorWidth, door);
        }
    }
}
