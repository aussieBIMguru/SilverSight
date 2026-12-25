using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// PRISON (mission 9, R25): a prison with no name, run by the Chief's hired contractors. Three floors,
/// climbed in one line: the cells at the bottom, the property store and the records room in the middle,
/// the contractors' quarters and the loading bay on top. You start in a cell with nothing, take a gun
/// from whoever brings the meal, and shoot your way up and out (Gavin, 24 Dec 2026: "a break out and
/// escape ... quite a run and gun sort of escape through the facility"; "Fight from the start").
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The top floor is at ground level (0), the middle 3.6 m under it, the
/// cells 3.6 m under that. The floors lie over one another in plan. Each is one corridor with rooms off
/// it and a card's gate at its far end, so there is one way through and nothing to go round: the blue
/// card the meal-round guard carries opens the cells' gate, the amber card on the middle floor's chief
/// opens that floor's, and the red card on the bay foreman starts the shutter.
/// </para>
/// <para>
/// This file lays the rooms, doors, gates and stairs. What stands in them is in
/// <c>Prison.Furnish.cs</c>; who is there and what you are there to do in <c>Prison.People.cs</c>.
/// Every number is a first guess: nobody has played it.
/// </para>
/// </remarks>
public static partial class Prison
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "prison";

    /// <summary>The pad the mission starts at: in your cell, behind whoever brought the meal.</summary>
    public const string StartPad = "bay.prison";

    /// <summary>Floor heights: the cells, the middle floor, the top floor (ground level).</summary>
    public const float CellsY = -7.2f, MiddleY = -3.6f, TopY = 0f;

    /// <summary>Ids of rooms the tests and the mission name.</summary>
    public const string Cell = "c.cell.1", OtherCell = "c.cell.3", Block = "c.block", GuardRoom = "c.guard", CellLobby = "c.lobby",
        MiddleLanding = "m.landing", Corridor = "m.corridor", Intake = "m.intake", Property = "m.property", Records = "m.records",
        Watch = "m.watch", Office = "m.office", MiddleLobby = "m.lobby",
        TopLanding = "t.landing", TopCorridor = "t.corridor", Bunks = "t.bunks", Mess = "t.mess", Armoury = "t.armoury", Wash = "t.wash",
        Duty = "t.duty", LoadingBay = "t.bay", Yard = "yard", Road = "road";

    /// <summary>The three gates, as points in plan on their doorways: the cells', the middle floor's, and the bay's shutter.</summary>
    public static readonly Vector2 CellGate = new(30.15f, 7.5f), MiddleGate = new(5.85f, 10.8f), ShutterAt = new(58.15f, -1f);

    /// <summary>The pipe passage behind the middle floor's north rooms, and the room at its landing end.</summary>
    public const string Service = "m.service", ServiceEnd = "m.service.end";

    /// <summary>The service door on the landing and the property store's back door, as points in plan on their doorways.</summary>
    public static readonly Vector2 ServiceDoor = new(43.7f, 3.85f), StoreBackDoor = new(24.8f, 2.85f);

    /// <summary>The readers that open them.</summary>
    public const string CellReader = "reader.cells", MiddleReader = "reader.middle", ShutterReader = "reader.shutter";

    /// <summary>
    /// Seconds from starting the shutter until there is room to get out under it (Gavin: "hold the bay
    /// for about a minute against waves while it rises"). A first guess.
    /// </summary>
    public const float ShutterSeconds = 60f;

    /// <summary>Seconds the cells' gate stands open before it slides shut again. A first guess.</summary>
    public const float CellGateHoldSeconds = 3f;

    private const float Wall = 0.3f, Height = 3f, BayHeight = 5f;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceEast = -90f, FaceSouth = 180f;

    private static readonly RoomLook Concrete = new("concrete_wall", "concrete_floor", "concrete_wall");

    // Each floor is its own place (R29: "three floors of the same corridor"). The cells: gloss green over
    // damp grey, a floor that is never dry. The middle: cream over boarding, brown lino, a hung ceiling.
    // The top: painted brick and boards, where people live.
    private static readonly RoomLook BlockLook = new("prison_wall", "prison_floor", "concrete_wall");
    private static readonly RoomLook CageLook = new("metal_panel", "prison_floor", "concrete_wall");
    private static readonly RoomLook OfficeLook = new("prison_office", "prison_lino", "ceiling_panels");
    private static readonly RoomLook StoreLook = new("metal_panel", "prison_lino", "ceiling_panels");
    private static readonly RoomLook QuartersLook = new("prison_brick", "floor_planks", "ceiling_plaster");
    private static readonly RoomLook MessLook = new("prison_brick", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Panel = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Shed = new("shed_iron", "prison_bay", "shed_iron");
    private static readonly RoomLook Snow = new("prison_outer", "snow_path", "prison_outer");
    private static readonly RoomLook Forest = new("treeline", "snow_path", "treeline");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    private static readonly Vector3 TubeLamp = new(0.82f, 0.88f, 0.92f);
    private static readonly Vector3 CageLamp = new(0.9f, 0.78f, 0.5f);
    private static readonly Vector3 RedLamp = new(0.9f, 0.12f, 0.1f);

    // The light of each floor: a sick green in the cells, hard white over the desks, tungsten upstairs.
    private static readonly Vector3 CellLamp = new(0.78f, 0.9f, 0.56f);
    private static readonly Vector3 DeskLamp = new(0.95f, 1f, 1.08f);
    private static readonly Vector3 WarmLamp = new(1.1f, 0.84f, 0.5f);
    private static readonly Vector3 YardLamp = new(1.25f, 1.2f, 1.05f);
    private static readonly FogDef Indoors = new(new Vector3(0.03f, 0.03f, 0.035f), 16f, 70f);

    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef CellDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f, Window: true);
    private static readonly DoorDef Bars = new(DoorKind.Swing, "cell_bars", OpenSeconds: 0.7f, Window: true);
    private static readonly DoorDef Gate = new(DoorKind.Slide, "door_blast", OpenSeconds: 0.9f, HoldSeconds: 0f, Locked: true, Window: true);

    // It is passable when four fifths open (DoorRules.BlocksBodiesBelow): timed so that is the minute.
    private static readonly DoorDef Shutter = new(DoorKind.Lift, "door_blast", OpenSeconds: ShutterSeconds / DoorRules.BlocksBodiesBelow, HoldSeconds: 0f, Locked: true);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildCells(b);
        BuildMiddle(b);
        BuildTop(b);
        BuildOutside(b);
        Furnish(b);
        BuildPeople(b);
        BuildMission(b);

        problems = b.Problems;
        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // A snow sky is not black: the cloud is low and takes the yard's lamps.
            Sky = new SkyDef(SnowZenith, SnowHorizon, -0.4f, "snow", built.Sky.SkyTexture),

            // It is snowing when you get out. The whiteouts are SUMMIT's; here there never is one.
            Blizzard = new BlizzardDef { FirstSeconds = NoWhiteout },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Seconds to the first whiteout: longer than anybody is here.</summary>
    public const float NoWhiteout = 1e7f;

    private static readonly Vector3 SnowZenith = new(0.05f, 0.06f, 0.1f), SnowHorizon = new(0.2f, 0.22f, 0.28f);

    /// <summary>The cells' floor: dim and green.</summary>
    private static RoomDef LitCells(RoomDef room) => room with { Ambient = new Vector3(0.1f, 0.125f, 0.105f), TextureMetres = Height, Fog = Indoors };

    /// <summary>The middle floor: the brightest of the three, and cold.</summary>
    private static RoomDef LitOffice(RoomDef room) => room with { Ambient = new Vector3(0.17f, 0.18f, 0.2f), TextureMetres = Height, Fog = Indoors };

    /// <summary>The top floor: warm, and low.</summary>
    private static RoomDef LitQuarters(RoomDef room) => room with { Ambient = new Vector3(0.16f, 0.13f, 0.1f), TextureMetres = Height, Fog = Indoors };

    /// <summary>A room under strip lights that are never turned off.</summary>
    private static RoomDef Lit(RoomDef room) => room with { Ambient = new Vector3(0.13f, 0.135f, 0.145f), TextureMetres = Height, Fog = Indoors };

    /// <summary>The pipe passage: nobody lights it, and nobody is in it.</summary>
    private static RoomDef Unlit(RoomDef room) => room with { Ambient = new Vector3(0.13f, 0.14f, 0.15f), TextureMetres = Height, Fog = Indoors };

    /// <summary>
    /// The cell block: its gate end has no lamp, so the room's own light is lifted to just under what
    /// the guards count as dark (<see cref="Actors.GuardTuning.DarkBelow"/>, 0.2): seen by, not seen in.
    /// </summary>
    private static RoomDef LitBlock(RoomDef room) => LitCells(room) with { Ambient = new Vector3(0.15f, 0.185f, 0.155f) };

    /// <summary>A cell: darker than the corridor outside it.</summary>
    private static RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.12f, 0.14f, 0.12f), TextureMetres = Height, Fog = Indoors };

    /// <summary>Out in the snow at night.</summary>
    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = new Vector3(0.2f, 0.22f, 0.28f), LightCell = 2f, TextureMetres = 4.5f,
        Fog = new FogDef(SnowHorizon, 10f, 60f),
    };

    /// <summary>
    /// The bottom floor: the cell block's corridor with four cells and the showers on its north side, an
    /// interview room, the guardroom and a store on its south, and at its east end the gate, a lobby and
    /// the stair up.
    /// </summary>
    private static void BuildCells(LevelBuilder b)
    {
        float y = CellsY, top = CellsY + Height;
        string block = b.Box(Block, 0f, 6f, 30f, 9f, y, top, BlockLook, LitBlock);
        for (int i = 0; i < 4; i++)
        {
            float x = i * 5f;
            string cell = b.Box($"c.cell.{i + 1}", x, 0f, x + 4.7f, 5.7f, y, top, BlockLook, Dim);

            // Yours is shut until whoever brings the meal opens it and comes in (R29: they used to be
            // stood inside already). The next is empty and stands open.
            DoorDef door = i == 1 ? Bars with { StartsOpen = true, HoldSeconds = 0f } : Bars;
            b.Doorway(cell, block, new Vector2(x + 2.35f, 5.85f), 1f, 2.1f, Frame, door);
            b.Lamp($"c.cell.{i + 1}.lamp", cell, new Vector3(x + 2.35f, top - 0.15f, 2.4f), CellLamp * (i == 0 ? 1.25f : 0.8f), i == 0 ? 7f : 5f);
        }

        string showers = b.Box("c.showers", 20f, 0f, 29.7f, 5.7f, y, top, Tiled, LitCells);
        string interview = b.Box("c.interview", 0f, 9.3f, 9.7f, 14f, y, top, BlockLook, LitCells);
        string guard = b.Box(GuardRoom, 10f, 9.3f, 19.7f, 14f, y, top, CageLook, Lit);
        string store = b.Box("c.store", 20f, 9.3f, 29.7f, 14f, y, top, Concrete, LitCells);
        b.Doorway(showers, block, new Vector2(25f, 5.85f), 1.2f, 2.1f, Frame);

        // The day room is open to the block: a bay of fixed tables, wide enough to fight out of.
        b.Doorway(block, interview, new Vector2(5f, 9.15f), 5f, 2.5f, Frame);

        // A steel door, not bars: the two inside used to watch a stretch of the block through it, and
        // nobody could cross that stretch quietly (Gavin, 25 Dec 2026: "sneak to gear, then loud").
        b.Doorway(block, guard, new Vector2(15f, 9.15f), 1.2f, 2.1f, Frame, Steel);
        b.Doorway(block, store, new Vector2(25f, 9.15f), 1f, 2.1f, Frame, Steel);

        // The gate: a blue card's. Beyond it the lobby, and the stair east and up.
        string lobby = b.Box(CellLobby, 30.3f, 4f, 36f, 11f, y, top, BlockLook, LitCells);


        // This one shuts itself behind you: left open, the lit lobby showed all the way down the block.
        b.Doorway(block, lobby, CellGate, 1.4f, 2.2f, Frame, Gate with { HoldSeconds = CellGateHoldSeconds });
        b.Device(new DeviceDef
        {
            Id = CellReader, Room = block, Position = new Vector3(29.97f, y + 1.3f, 8.6f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = CellGate, Needed = true, Armoured = true,
        });
        IReadOnlyList<string> up = b.Steps("c.up", new Vector2(36f, 6.5f), Vector2.UnitX, Vector2.UnitY, width: 2f, count: 18, tread: 0.3f, baseY: y, rise: 0.2f, ceilingY: MiddleY + Height, Concrete, Lit);
        b.Link(lobby, up[0]);

        b.Lamp("c.block.lamp.w", block, new Vector3(5f, top - 0.15f, 7.5f), CellLamp, 8f);
        b.Lamp("c.block.lamp.m", block, new Vector3(15f, top - 0.15f, 7.5f), CellLamp, 8f);

        // The tube at the gate end of the block is dead: the last few metres before the gate are dark,
        // and whoever waits beside its reader is not seen from down the block (25 Dec 2026).
        b.Lamp("c.showers.lamp", showers, new Vector3(25f, top - 0.15f, 2.8f), CellLamp * 0.8f, 7f);
        b.Lamp("c.interview.lamp", interview, new Vector3(5f, top - 0.15f, 11.6f), CellLamp, 7f);
        b.Lamp("c.guard.lamp", guard, new Vector3(15f, top - 0.15f, 11.6f), TubeLamp, 8f);
        b.Lamp("c.store.lamp", store, new Vector3(25f, top - 0.15f, 11.6f), CageLamp, 6f);
        b.Lamp("c.lobby.lamp", lobby, new Vector3(33f, top - 0.15f, 7.5f), CellLamp, 7f);
        b.Lamp("c.up.lamp", up[9], new Vector3(38.85f, MiddleY + 2.2f, 6.65f), TubeLamp, 6f);
    }

    /// <summary>
    /// The middle floor, walked east to west: the landing at the head of the cells' stair, a corridor
    /// with intake, the property store and the records room on its north side and the camera room and
    /// the floor chief's office on its south, and at its west end the amber gate, a lobby and the stair up.
    /// </summary>
    private static void BuildMiddle(LevelBuilder b)
    {
        float y = MiddleY, top = MiddleY + Height;
        string landing = b.Box(MiddleLanding, 41.4f, 4f, 44.4f, 12.5f, y, top, OfficeLook, LitOffice);
        b.Link("c.up.18", landing);
        string corridor = b.Box(Corridor, 6f, 9.3f, 41.1f, 12.3f, y, top, OfficeLook, LitOffice);
        b.Doorway(landing, corridor, new Vector2(41.25f, 10.8f), 1.6f, 2.2f, Frame, Steel);

        string intake = b.Box(Intake, 26.3f, 3f, 35.7f, 9f, y, top, Tiled, LitOffice);
        string property = b.Box(Property, 16.3f, 3f, 26f, 9f, y, top, StoreLook, LitOffice);
        string records = b.Box(Records, 6f, 3f, 16f, 9f, y, top, OfficeLook, LitOffice);
        string watch = b.Box(Watch, 22f, 12.6f, 31.7f, 18f, y, top, Panel, room => Lit(room) with { Ambient = new Vector3(0.08f, 0.1f, 0.095f) });
        string office = b.Box(Office, 8f, 12.6f, 21.7f, 18f, y, top, OfficeLook, LitOffice);

        // Intake is a hall with a counter, open to the corridor for most of its width.
        b.Doorway(intake, corridor, new Vector2(31f, 9.15f), 5f, 2.5f, Frame);
        b.Doorway(property, corridor, new Vector2(21f, 9.15f), 1.1f, 2.1f, Frame, CellDoor);
        b.Doorway(records, corridor, new Vector2(11f, 9.15f), 1.1f, 2.1f, Frame, Steel);
        b.Doorway(corridor, watch, new Vector2(27f, 12.45f), 1f, 2.1f, Frame, Steel);
        b.Doorway(corridor, office, new Vector2(15f, 12.45f), 1.1f, 2.1f, Frame, CellDoor);

        // The gate: an amber card's. Beyond it a lobby, and the stair north and up.
        string lobby = b.Box(MiddleLobby, 0f, 6f, 5.7f, 13f, y, top, OfficeLook, LitOffice);
        b.Doorway(corridor, lobby, MiddleGate, 1.4f, 2.2f, Frame, Gate);
        b.Device(new DeviceDef
        {
            Id = MiddleReader, Room = corridor, Position = new Vector3(6.03f, y + 1.3f, 11.9f), Kind = DeviceKind.CardReader, Card = CardLevel.Amber, Door = MiddleGate, Needed = true, Armoured = true,
        });
        IReadOnlyList<string> up = b.Steps("m.up", new Vector2(2f, 6f), -Vector2.UnitY, Vector2.UnitX, width: 2f, count: 18, tread: 0.3f, baseY: y, rise: 0.2f, ceilingY: TopY + Height, Concrete, Lit);
        b.Link(lobby, up[0]);

        // The quiet way to your things (Gavin, 25 Dec 2026: "It also didnt seem possible to get to my
        // gear without being seen"; he chose "sneak to gear, then loud"). A service door on the landing,
        // straight ahead as you come up the stair, a pipe passage along the back of intake and the
        // property store, and a door into the store behind the clerk. It reaches nothing else: the
        // amber gate is still the only way on.
        string serviceEnd = b.Box(ServiceEnd, 41.4f, 0.9f, 44.4f, 3.7f, y, top, Concrete, Unlit);
        string service = b.Box(Service, 16.3f, 0.9f, 41.1f, 2.7f, y, top, Concrete, Unlit);
        b.Doorway(serviceEnd, landing, ServiceDoor, 1f, 2.1f, Frame, Steel);
        b.Doorway(service, serviceEnd, new Vector2(41.25f, 1.8f), 1.2f, 2.1f, Frame);
        b.Doorway(service, property, StoreBackDoor, 1f, 2.1f, Frame, Steel);
        b.Lamp("m.service.lamp", service, new Vector3(34f, top - 0.15f, 1.8f), CageLamp * 0.8f, 7f);
        b.Lamp("m.service.lamp.w", service, new Vector3(22f, top - 0.15f, 1.8f), CageLamp * 0.8f, 7f);
        b.BareLamp("m.service.door.lamp", landing, new Vector3(43.7f, top - 0.35f, 4.1f), new Vector3(0.2f, 0.9f, 0.3f), 2.5f);

        b.Lamp("m.landing.lamp", landing, new Vector3(42.9f, top - 0.15f, 8f), DeskLamp, 7f);
        b.Lamp("m.corridor.lamp.e", corridor, new Vector3(35f, top - 0.15f, 10.8f), DeskLamp, 8f);
        b.Lamp("m.corridor.lamp.m", corridor, new Vector3(24f, top - 0.15f, 10.8f), DeskLamp, 8f);
        b.Lamp("m.corridor.lamp.w", corridor, new Vector3(12f, top - 0.15f, 10.8f), DeskLamp, 8f);
        b.Lamp("m.intake.lamp", intake, new Vector3(31f, top - 0.15f, 6f), DeskLamp, 8f);
        b.Lamp("m.property.lamp", property, new Vector3(21f, top - 0.15f, 6f), CageLamp, 8f);
        b.Lamp("m.records.lamp", records, new Vector3(11f, top - 0.15f, 6f), DeskLamp, 8f);
        b.Lamp("m.office.lamp", office, new Vector3(15f, top - 0.15f, 15.3f), DeskLamp, 9f);
        b.Lamp("m.lobby.lamp", lobby, new Vector3(2.8f, top - 0.15f, 10f), DeskLamp, 7f);
        b.Lamp("m.up.lamp", up[9], new Vector3(2.15f, TopY + 2.2f, 3.15f), TubeLamp, 6f);
    }

    /// <summary>
    /// The top floor, walked west to east: the landing, a corridor with the bunk room and the mess on
    /// its north side and the armoury and a wash room on its south, the duty office across its east end,
    /// and through that the loading bay with its shutter.
    /// </summary>
    private static void BuildTop(LevelBuilder b)
    {
        float y = TopY, top = TopY + Height;
        string landing = b.Box(TopLanding, 0f, -3f, 5.7f, 0.6f, y, top, QuartersLook, LitQuarters);
        b.Link("m.up.18", landing);
        string corridor = b.Box(TopCorridor, 6f, -3f, 30f, 0f, y, top, QuartersLook, LitQuarters);
        b.Doorway(landing, corridor, new Vector2(5.85f, -1.5f), 1.6f, 2.2f, Frame, Steel);

        string bunks = b.Box(Bunks, 6f, -9f, 17.7f, -3.3f, y, top, QuartersLook, LitQuarters);
        string mess = b.Box(Mess, 18f, -9f, 30f, -3.3f, y, top, MessLook, LitQuarters);
        string armoury = b.Box(Armoury, 6f, 0.3f, 17.7f, 6f, y, top, CageLook with { Floor = "concrete_floor" }, Lit);
        string wash = b.Box(Wash, 18f, 0.3f, 30f, 6f, y, top, Tiled, LitQuarters);
        b.Doorway(bunks, corridor, new Vector2(12f, -3.15f), 1.1f, 2.1f, Frame, Steel);
        b.Doorway(mess, corridor, new Vector2(24f, -3.15f), 4f, 2.5f, Frame);
        b.Doorway(corridor, armoury, new Vector2(12f, 0.15f), 1.1f, 2.1f, Frame, CellDoor);
        b.Doorway(corridor, wash, new Vector2(24f, 0.15f), 1f, 2.1f, Frame, Steel);

        string duty = b.Box(Duty, 30.3f, -6f, 38f, 3f, y, top, QuartersLook with { Floor = "prison_lino" }, LitQuarters);
        b.Doorway(corridor, duty, new Vector2(30.15f, -1.5f), 1.4f, 2.2f, Frame, CellDoor);
        string bay = b.Box(LoadingBay, 38.3f, -9f, 58f, 7f, y, y + BayHeight, Shed, room => Lit(room) with { TextureMetres = BayHeight, Ambient = new Vector3(0.17f, 0.175f, 0.19f) });
        b.Doorway(duty, bay, new Vector2(38.15f, -1.5f), 2f, 2.4f, Frame, Steel);

        b.Lamp("t.landing.lamp", landing, new Vector3(2.8f, top - 0.15f, -1.2f), WarmLamp, 7f);
        b.Lamp("t.corridor.lamp.w", corridor, new Vector3(11f, top - 0.15f, -1.5f), WarmLamp, 8f);
        b.Lamp("t.corridor.lamp.e", corridor, new Vector3(25f, top - 0.15f, -1.5f), WarmLamp, 8f);
        b.Lamp("t.bunks.lamp", bunks, new Vector3(12f, top - 0.15f, -6f), WarmLamp * 0.7f, 7f);
        b.Lamp("t.mess.lamp", mess, new Vector3(24f, top - 0.15f, -6f), WarmLamp, 9f);
        b.Lamp("t.armoury.lamp", armoury, new Vector3(12f, top - 0.15f, 3.2f), CageLamp, 7f);
        b.Lamp("t.wash.lamp", wash, new Vector3(24f, top - 0.15f, 3.2f), WarmLamp, 7f);
        b.Lamp("t.duty.lamp", duty, new Vector3(34f, top - 0.15f, -1.5f), WarmLamp, 8f);
        b.Lamp("t.bay.lamp.w", bay, new Vector3(43f, y + BayHeight - 0.15f, -1f), DeskLamp * 1.15f, 14f);
        b.Lamp("t.bay.lamp.n", bay, new Vector3(48f, y + BayHeight - 0.15f, -6f), DeskLamp, 12f);
        b.Lamp("t.bay.lamp.s", bay, new Vector3(48f, y + BayHeight - 0.15f, 4.5f), DeskLamp, 12f);
        b.Lamp("t.bay.lamp.e", bay, new Vector3(53f, y + BayHeight - 0.15f, -1f), DeskLamp * 1.15f, 14f);
    }

    /// <summary>
    /// Outside: the yard in front of the shutter, in snow, and the road beyond it, which is the way out.
    /// The shutter answers to the red card, and takes a minute to rise far enough to get under.
    /// </summary>
    private static void BuildOutside(LevelBuilder b)
    {
        // A walled yard under floodlights, its gate standing open, and beyond the gate a road through
        // trees (R29: the mission used to end facing a blank wall under one lamp). The road is the way out.
        string yard = b.Box(Yard, 58.3f, -14f, 66f, 12f, TopY, TopY + 4.5f, Snow, Open);
        string road = b.Box(Road, 66.3f, -7f, 90f, 5f, TopY, TopY + 4.5f, Forest, Open);
        b.Doorway(yard, road, GateAt, 5f, 3.8f, Frame);
        b.Doorway(LoadingBay, yard, ShutterAt, 4f, 3.4f, Frame, Shutter);
        b.Device(new DeviceDef
        {
            Id = ShutterReader, Room = LoadingBay, Position = new Vector3(57.97f, TopY + 1.3f, 2.2f), Kind = DeviceKind.CardReader, Card = CardLevel.Red, Door = ShutterAt, Needed = true, Armoured = true,
        });
        b.BareLamp("shutter.light", LoadingBay, new Vector3(57.9f, TopY + 3.7f, -1f), RedLamp, 5f);
        b.Lamp("yard.lamp", yard, new Vector3(58.45f, TopY + 4f, -1f), YardLamp, 13f);
        b.Lamp("yard.lamp.north", yard, new Vector3(62f, TopY + 4.3f, -13.85f), YardLamp, 12f);
        b.Lamp("yard.lamp.south", yard, new Vector3(62f, TopY + 4.3f, 11.85f), YardLamp, 12f);
        b.Lamp("road.lamp.gate", road, new Vector3(67.2f, TopY + 4.2f, -6.85f), YardLamp, 12f);
        b.Lamp("road.lamp.far", road, new Vector3(80f, TopY + 4.2f, 4.85f), YardLamp * 0.8f, 12f);
    }

    /// <summary>The yard's gate, as a point in plan on its opening. It stands open: nobody expected you this far.</summary>
    public static readonly Vector2 GateAt = new(66.15f, -1f);
}
