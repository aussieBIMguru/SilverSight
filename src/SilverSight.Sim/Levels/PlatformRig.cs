using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// Halcyon Platform, rebuilt to Gavin's map (23 Dec 2026): a real level, not a set of test bays. You come
/// in by speedboat at night to a pontoon between the rig's four legs, climb one leg to a network of
/// gantries under the rig, go in through the rooms below the main level, and up an inside stair to the hub
/// corridor. Off the hub: a hostage, the guards' room with the blue card, a door for that card to the
/// barracks and the rooms west of it, and the deck and helipad to the east. The way out is the boat.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The main level's floor is at 0, the gantries and lower rooms at
/// <see cref="LowerY"/>, the pontoon at <see cref="PontoonY"/>, the sea just under it. The first rig
/// (<see cref="HalcyonRig"/>) stays as the demo and test level. The people are in <c>PlatformRig.People.cs</c>.
/// </remarks>
public static partial class PlatformRig
{
    /// <summary>The pad the mission starts at: on the pontoon, beside the boat, facing the ladder.</summary>
    public const string StartPad = "bay.platform";

    /// <summary>The bay name that asks for this level.</summary>
    public const string Bay = "platform";

    /// <summary>The pontoon's room: where the mission begins and, with everything done, ends.</summary>
    public const string BoatRoom = "boat";

    /// <summary>The helipad's room: where a freed hostage is safe.</summary>
    public const string PadRoom = "deck.pad";

    /// <summary>Heights of the gantries and lower rooms, of the pontoon, and of the sea.</summary>
    public const float LowerY = -4.4f;

    /// <inheritdoc cref="LowerY"/>
    public const float PontoonY = -11.2f;

    /// <inheritdoc cref="LowerY"/>
    public const float SeaY = -11.9f;

    private const float Top = 2.9f;
    private const float LowerTop = -1.4f;
    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;

    // A steel platform has steel rooms: the accommodation's walls were concrete, which no rig's are
    // (first hostile review, 24 Dec 2026).
    private static readonly RoomLook Interior = new("metal_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Plant = new("hull_plate", "deck_plate", "ceiling_panels");
    private static readonly RoomLook Under = new("hull_rust", "deck_plate", "hull_plate");
    private static readonly RoomLook Outdoors = new("hull_plate", "deck_plate", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");

    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 RedLamp = new(0.95f, 0.25f, 0.18f);
    private static readonly Vector3 FloodLamp = new(2.1f, 1.9f, 1.4f);

    private static readonly DoorDef Sliding = new(DoorKind.Slide, "door_metal");
    private static readonly DoorDef Swing = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);
    private static readonly DoorDef Blast = new(DoorKind.Slide, "door_blast", OpenSeconds: 1.1f);
    private static readonly DoorDef Secure = new(DoorKind.Slide, "door_metal") { Locked = true, Window = true, HoldSeconds = 6f };

    /// <summary>The six beams across the vault.</summary>
    private static readonly string[] Lasers = ["vault.laser.1", "vault.laser.2", "vault.laser.3", "vault.laser.4", "vault.laser.5", "vault.laser.6"];

    /// <summary>Builds the level. It is always night here. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("platform");
        BuildSeaLevel(b);
        BuildLowerRooms(b);
        BuildHub(b);
        BuildWest(b);
        BuildDeck(b);
        BuildDressing(b);
        BuildPeople(b);
        problems = b.Problems;

        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built with
        {
            Sky = built.Sky with { Zenith = night.Zenith, Horizon = night.Horizon, SeaLevel = SeaY },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>A room under the night sky, or under the rig with the sea showing past its rails.</summary>
    private static RoomDef Open(RoomDef room, bool sky, params int[] rails)
    {
        NightTuning night = NightTuning.Default;
        return room with
        {
            OpenSky = sky,
            RailEdges = rails,
            Ambient = sky ? night.OutdoorAmbient : night.OutdoorAmbient * 0.6f,
            Fog = new FogDef(night.Horizon, night.OutdoorFogStart, night.OutdoorFogEnd),
            LightCell = 2f,
        };
    }

    private static RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.07f, 0.07f, 0.08f) };

    private static RoomDef Dark(RoomDef room) => room with { Ambient = new Vector3(0.03f, 0.03f, 0.04f), Fog = new FogDef(new Vector3(0.02f, 0.02f, 0.03f), 2f, 16f) };

    /// <summary>
    /// The pontoon with the boat tied to it, the leg and its ladder, and the gantries under the rig: a walk
    /// east to west with a branch north at each end to a platform, and a spur to the rig's lower door. The
    /// rig's underside is over all of it, and its four legs stand in the sea.
    /// </summary>
    private static void BuildSeaLevel(LevelBuilder b)
    {
        // The pontoon: open to the sky on three sides, the face of the leg on the fourth.
        string boat = b.Box(BoatRoom, -6f, 20f, 0f, 23.4f, PontoonY, LowerY, Outdoors with { Wall = "hull_rust", Floor = "deck_plate" }, r => Open(r, true, East, South, West));
        b.Ladder("boat.ladder", boat, new Vector2(-3.4f, 20f), new Vector2(-2.6f, 20f), PontoonY, LowerY, "ladder");
        b.Lamp("boat.lamp", boat, new Vector3(-1f, PontoonY + 2.6f, 20.06f), RedLamp, 6f);
        b.Prop("boat.bollard", boat, new Vector3(-5.7f, PontoonY, 22.7f), new Vector3(-5.3f, PontoonY + 0.5f, 23.1f), "hull_rust", 0.5f);
        b.Prop("boat.crate", boat, new Vector3(-0.9f, PontoonY, 20.3f), new Vector3(-0.2f, PontoonY + 0.6f, 21f), "crate_metal", 0.7f);

        // The speedboat, on the water beyond the pontoon's rail: a long low hull, a raked bow, a screen and an engine.
        const float water = SeaY - 0.15f, deck = SeaY + 0.55f;
        b.Scenery("boat.hull", boat, new Vector3(-5.2f, water, 23.8f), new Vector3(-1.2f, deck, 25.6f), "hull_plate", 1.5f);
        b.Scenery("boat.bow", boat, new Vector3(-1.2f, water + 0.15f, 24.1f), new Vector3(-0.2f, deck - 0.1f, 25.3f), "hull_plate", 1.2f);
        b.Scenery("boat.screen", boat, new Vector3(-2.6f, deck, 24f), new Vector3(-2.5f, deck + 0.45f, 25.4f), "glass", 1f);
        b.Scenery("boat.seat", boat, new Vector3(-3.9f, deck, 24.2f), new Vector3(-3.3f, deck + 0.35f, 25.2f), "cloth_grey", 0.8f);
        b.Scenery("boat.engine", boat, new Vector3(-5.6f, water + 0.3f, 24.3f), new Vector3(-5.2f, deck + 0.3f, 25.1f), "console", 0.8f);

        // The gantries: steel walks hung under the rig, railed. They are open rooms, so the sea and the night show
        // past the rails; the roof over them is the rig's underside, a piece of scenery further down.
        // An edge is railed only if nothing opens through it, so the walks are cut into pieces whose
        // openings each take a whole edge: a corner, the ladder's head, a run, the spur's junction, a run,
        // a corner; and each platform in two.
        string Walk(string id, float x0, float z0, float x1, float z1, params int[] rails) =>
            b.Box(id, x0, z0, x1, z1, LowerY, LowerTop, Under with { Floor = "grating" }, r => Open(r, true, rails));

        string cornerWest = Walk("gantry.corner.w", -6f, 18f, -4f, 20f, West);
        string head = Walk("gantry.head", -4f, 18f, 0f, 20f, North);
        string main = Walk("gantry.a", 0f, 18f, 9f, 20f, North, South);
        string junction = Walk("gantry.b", 9f, 18f, 12f, 20f, South);
        string runEast = Walk("gantry.c", 12f, 18f, 20f, 20f, North, South);
        string cornerEast = Walk("gantry.corner.e", 20f, 18f, 22f, 20f, East, South);
        string west = Walk("gantry.west", -6f, 8f, -4f, 18f, East, West);
        string platWestNear = Walk("gantry.plat.w.a", -6f, 3f, -4f, 8f, North, East);
        string platWest = Walk("gantry.plat.w", -10f, 3f, -6f, 8f, North, South, West);
        string east = Walk("gantry.east", 20f, 8f, 22f, 18f, East, West);
        string platEastNear = Walk("gantry.plat.e.a", 20f, 3f, 22f, 8f, North, West);
        string platEast = Walk("gantry.plat.e", 22f, 3f, 26f, 8f, North, East, South);
        string spur = Walk("gantry.spur", 9f, 15.9f, 12f, 18f, East, West);
        b.Link(boat, cornerWest);
        b.Link(boat, head);
        b.Link(cornerWest, head);
        b.Link(head, main);
        b.Link(main, junction);
        b.Link(junction, runEast);
        b.Link(runEast, cornerEast);
        b.Link(cornerWest, west);
        b.Link(west, platWestNear);
        b.Link(platWestNear, platWest);
        b.Link(cornerEast, east);
        b.Link(east, platEastNear);
        b.Link(platEastNear, platEast);
        b.Link(spur, junction);

        // Fixed to the rig's underside, not hung in the air under it.
        const float lampY = LowerTop + 0.12f;
        b.Lamp("gantry.lamp.ladder", head, new Vector3(-3f, lampY, 19f), CoolLamp, 6f);
        b.Lamp("gantry.lamp.spur", spur, new Vector3(10.5f, lampY, 16.6f), WarmLamp, 6.5f);
        b.Lamp("gantry.lamp.east", runEast, new Vector3(19f, lampY, 19f), CoolLamp, 6f);
        b.Lamp("gantry.lamp.plat.w", platWest, new Vector3(-8f, lampY, 5.5f), RedLamp, 6f);
        b.Lamp("gantry.lamp.plat.e", platEast, new Vector3(24f, lampY, 5.5f), RedLamp, 6f);
        b.Prop("gantry.crate.w1", platWest, new Vector3(-9.6f, LowerY, 3.4f), new Vector3(-8.5f, LowerY + 1f, 4.5f), "crate_wood");
        b.Prop("gantry.crate.w2", platWest, new Vector3(-8.3f, LowerY, 3.4f), new Vector3(-7.5f, LowerY + 0.7f, 4.2f), "crate_metal", 0.8f);
        b.Prop("gantry.crate.e1", platEast, new Vector3(24.5f, LowerY, 3.4f), new Vector3(25.6f, LowerY + 1f, 4.5f), "crate_wood");
        b.Prop("gantry.drum.e", platEast, new Vector3(23.4f, LowerY, 3.4f), new Vector3(24.2f, LowerY + 1.1f, 4.2f), "drum", 1.1f);
        b.Prop("gantry.crate.main", runEast, new Vector3(14.6f, LowerY, 18.2f), new Vector3(15.6f, LowerY + 0.9f, 19f), "crate_metal", 0.9f);

        // The rig above, and the four legs it stands on. Seen from the pontoon and the gantries; never reached.
        // The underside is in four pieces round the stairwell, which climbs through it.
        const float under = LowerTop + 0.2f, deckBelow = LowerTop + 0.9f;
        b.Scenery("rig.underside.w", main, new Vector3(-14f, under, -1f), new Vector3(9f, deckBelow, 28f), "hull_plate", 4f);
        b.Scenery("rig.underside.e", main, new Vector3(12f, under, -1f), new Vector3(31f, deckBelow, 28f), "hull_plate", 4f);
        b.Scenery("rig.underside.n", main, new Vector3(9f, under, -1f), new Vector3(12f, deckBelow, 1.8f), "hull_plate", 4f);
        b.Scenery("rig.underside.s", main, new Vector3(9f, under, 11.3f), new Vector3(12f, deckBelow, 28f), "hull_plate", 4f);

        // The outside of the rooms that hang under the rig: a room is only drawn from within, so without a
        // shell the lobby showed as a lit floor and far walls floating over the sea (Gavin, 23 Dec 2026).
        // Four walls and a bottom, clear of the rooms' own walls, with a gap for the lower door.
        const float shellLow = LowerY - 0.3f;
        b.Scenery("rig.shell.south.w", main, new Vector3(3.7f, shellLow, 15.62f), new Vector3(9.8f, under, 15.88f), "hull_rust", 2f);
        b.Scenery("rig.shell.south.e", main, new Vector3(11.2f, shellLow, 15.62f), new Vector3(17.3f, under, 15.88f), "hull_rust", 2f);
        b.Scenery("rig.shell.south.top", main, new Vector3(9.8f, LowerY + 2.1f, 15.62f), new Vector3(11.2f, under, 15.88f), "hull_rust", 2f);
        b.Scenery("rig.shell.north", main, new Vector3(3.7f, shellLow, 2.7f), new Vector3(17.3f, under, 2.98f), "hull_rust", 2f);
        b.Scenery("rig.shell.west", main, new Vector3(3.7f, shellLow, 2.98f), new Vector3(3.98f, under, 15.62f), "hull_rust", 2f);
        b.Scenery("rig.shell.east", main, new Vector3(17.02f, shellLow, 2.98f), new Vector3(17.3f, under, 15.62f), "hull_rust", 2f);
        b.Scenery("rig.shell.bottom", main, new Vector3(3.7f, shellLow, 2.7f), new Vector3(17.3f, LowerY - 0.02f, 15.88f), "hull_rust", 2f);
        foreach ((string id, float x, float z) in new[] { ("nw", -13.5f, 0f), ("ne", 27.5f, 0f), ("sw", -13.5f, 24.5f), ("se", 27.5f, 24.5f) })
        {
            b.Scenery($"rig.leg.{id}", main, new Vector3(x, SeaY - 2f, z), new Vector3(x + 3f, LowerTop + 0.2f, z + 3f), "hull_rust", 3f);
        }

        // Braces between the legs, low over the water.
        b.Scenery("rig.brace.south", main, new Vector3(-10.5f, SeaY + 1.4f, 25.6f), new Vector3(27.5f, SeaY + 2f, 26.2f), "hull_rust", 2f);
        b.Scenery("rig.brace.north", main, new Vector3(-10.5f, SeaY + 1.4f, 1.2f), new Vector3(27.5f, SeaY + 2f, 1.8f), "hull_rust", 2f);

        b.Pad(StartPad, boat, new Vector3(-2f, PontoonY, 22.4f), 20f);
        b.Pad(HalcyonRig.StartPad, boat, new Vector3(-2f, PontoonY, 22.4f), 20f);
    }

    /// <summary>
    /// The rooms under the main level: a lobby behind the lower door, a store, the generator room, and the
    /// foot of the stair, all opening into one another, so there is more than one way through.
    /// </summary>
    private static void BuildLowerRooms(LevelBuilder b)
    {
        string lobby = b.Box("under.lobby", 4f, 11.6f, 17f, 15.6f, LowerY, LowerTop, Plant, Dim);
        string store = b.Box("under.store", 4f, 6f, 8.7f, 11.3f, LowerY, LowerTop, Plant with { Floor = "concrete_floor" }, Dim);
        string plant = b.Box("under.plant", 12.3f, 6f, 17f, 11.3f, LowerY, LowerTop, Plant, r => Dim(r) with { Hum = 1f });
        string foot = b.Box("stair.foot", 9f, 9.3f, 12f, 11.3f, LowerY, Top, Plant, Dim);

        b.Doorway(lobby, "gantry.spur", new Vector2(10.5f, 15.75f), 1.4f, 2.1f, Frame, Blast);
        b.Doorway(lobby, foot, new Vector2(10.5f, 11.45f), 1.4f, 2.1f, Frame);
        b.Doorway(lobby, store, new Vector2(6.3f, 11.45f), 1.1f, 2.1f, Frame, Sliding);
        b.Doorway(lobby, plant, new Vector2(14.6f, 11.45f), 1.1f, 2.1f, Frame, Sliding);
        b.Doorway(store, foot, new Vector2(8.85f, 10.3f), 1f, 2.1f, Frame);
        b.Doorway(plant, foot, new Vector2(12.15f, 10.3f), 1f, 2.1f, Frame, Sliding);

        b.Lamp("under.lobby.1", lobby, new Vector3(7f, LowerTop - 0.15f, 13.6f), WarmLamp, 6.5f);
        b.Lamp("under.lobby.2", lobby, new Vector3(14f, LowerTop - 0.15f, 13.6f), WarmLamp, 6.5f);
        b.Lamp("under.store.1", store, new Vector3(6.3f, LowerTop - 0.15f, 8.6f), CoolLamp, 5.5f);
        b.Lamp("under.plant.1", plant, new Vector3(14.6f, LowerTop - 0.15f, 8.6f), RedLamp, 6f);
        b.Lamp("stair.foot.1", foot, new Vector3(10.5f, LowerY + 2.5f, 11.22f), CoolLamp, 5f);

        b.Prop("under.lobby.crate.1", lobby, new Vector3(4.3f, LowerY, 14.2f), new Vector3(5.4f, LowerY + 1f, 15.3f), "crate_wood");
        b.Prop("under.lobby.crate.2", lobby, new Vector3(15.7f, LowerY, 14.4f), new Vector3(16.7f, LowerY + 0.8f, 15.3f), "crate_metal", 0.9f);
        b.Prop("under.store.shelf", store, new Vector3(4.2f, LowerY, 6.2f), new Vector3(8.4f, LowerY + 1.6f, 6.9f), "crate_wood", 1.4f);
        b.Prop("under.store.crate", store, new Vector3(4.3f, LowerY, 8.2f), new Vector3(5.3f, LowerY + 1f, 9.2f), "crate_metal");

        // The generator: everything electric upstairs hangs off it. A charge on it is the loud way to deal with the lot.
        // A steel set the size of a small car, with its panel on the face you come to and a riser up through
        // the roof. It is not marked as needed whole: destroying it is one of the mission's objectives, and
        // doing so used to be answered with "THAT WAS NEEDED".
        b.Prop("under.generator.body", plant, new Vector3(15.2f, LowerY, 6.2f), new Vector3(16.8f, LowerY + 1.6f, 8.2f), "metal_panel", 1.6f);
        b.Scenery("under.generator.panel", plant, new Vector3(15.14f, LowerY + 0.5f, 6.5f), new Vector3(15.2f, LowerY + 1.35f, 7.9f), "console");
        b.Scenery("under.generator.riser", plant, new Vector3(16.5f, LowerY + 1.6f, 6.22f), new Vector3(16.78f, LowerTop, 6.5f), "pipes", 0.8f);
        b.Device(new DeviceDef
        {
            Id = "under.generator", Room = plant, Position = new Vector3(16f, LowerY + 1.7f, 7.2f), Kind = DeviceKind.Generator,
            Links = ["ante.camera", "west.terminal", .. Lasers],
        });
        b.Device(new DeviceDef { Id = "under.spot.charge", Room = plant, Position = new Vector3(15.1f, LowerY + 0.8f, 7.2f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 6f });
        b.Drum("under.drum.1", plant, new Vector3(13f, LowerY, 6.6f));
        b.Drum("under.drum.2", plant, new Vector3(13.9f, LowerY, 6.6f));

        // The stair: twenty-one risers and the landing make the 4.4 m up to the hub.
        string landing = b.Box("stair.top", 9f, 1.8f, 12f, 3f, 0f, Top, Plant, Dim);
        IReadOnlyList<string> steps = b.Steps(
            "stair", new Vector2(9f, 3f), Vector2.UnitY, Vector2.UnitX, width: 3f, count: 21, tread: 0.3f, baseY: 0f, rise: -0.2f, ceilingY: Top, Plant, Dim);
        b.Link(landing, steps[0]);
        b.Link(steps[^1], foot);
        b.Lamp("stair.top.1", landing, new Vector3(10.5f, Top - 0.15f, 2.4f), CoolLamp, 6f);
        b.Lamp("stair.mid.1", steps[10], new Vector3(10.5f, Top - 0.15f, 6.2f), RedLamp, 6f);
    }

    /// <summary>The hub corridor and the two rooms north of it: a hostage's, and the guards' with the blue card and the armour.</summary>
    private static void BuildHub(LevelBuilder b)
    {
        string hub = b.Box("hub", 0f, -1.5f, 22f, 1.5f, 0f, 2.7f, Interior, r => r with { Ambient = new Vector3(0.09f, 0.08f, 0.08f) });
        string held = b.Box("hub.held", 0f, -8.8f, 7f, -1.8f, 0f, Top, Interior, Dim);
        string guards = b.Box("hub.guards", 7.3f, -8.8f, 22f, -1.8f, 0f, Top, Interior, Dim);

        b.Doorway(hub, "stair.top", new Vector2(10.5f, 1.65f), 1.4f, 2.1f, Frame);
        b.Doorway(hub, held, new Vector2(3.5f, -1.65f), 1.1f, 2.1f, Frame, Swing);
        b.Doorway(hub, guards, new Vector2(15f, -1.65f), 1.3f, 2.1f, Frame, Sliding);

        b.Lamp("hub.1", hub, new Vector3(3.5f, 2.55f, 0f), WarmLamp, 5.5f);
        b.Lamp("hub.2", hub, new Vector3(11f, 2.55f, 0f), WarmLamp, 5.5f);
        b.Lamp("hub.3", hub, new Vector3(18.5f, 2.55f, 0f), WarmLamp, 5.5f);
        b.Lamp("hub.held.1", held, new Vector3(3.5f, Top - 0.15f, -5.3f), CoolLamp, 6.5f);
        b.Lamp("hub.guards.1", guards, new Vector3(11f, Top - 0.15f, -5.3f), WarmLamp, 7f);
        b.Lamp("hub.guards.2", guards, new Vector3(18.5f, Top - 0.15f, -5.3f), WarmLamp, 7f);

        // The alarm: a button at the hub's east end and one in the guards' room, and a beacon that turns while it rings.
        b.Button("alarm.hub", hub, new Vector3(21.97f, 1.3f, 1.1f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.guards", guards, new Vector3(21.97f, 1.3f, -8f), ButtonAction.Alarm, "button_hurt");
        Beacon(b, "alarm.beacon.hub", hub, new Vector3(11f, 2.4f, 0f), 10f);

        b.Prop("hub.sign.exit", hub, new Vector3(21.3f, 1.7f, -1.5f), new Vector3(21.8f, 2.2f, -1.47f), "sign_exit", 0.5f);
        b.Prop("hub.held.table", held, new Vector3(0.4f, 0f, -8.4f), new Vector3(2f, 0.75f, -7.4f), "joinery", 1.6f);
        b.Prop("hub.held.crate", held, new Vector3(5.6f, 0f, -8.4f), new Vector3(6.6f, 1f, -7.4f), "crate_metal");

        // The guards' room: two-tier bunks along the north wall, a table, lockers by the west wall; the armour lies on the floor at the east end.
        for (int bunk = 0; bunk < 4; bunk++)
        {
            float x = 8f + bunk * 3.2f;
            Bed(b, $"hub.guards.bunk.{bunk + 1}", guards, x, -8.6f, x + 2f, -7.7f, upper: true);
        }

        b.Prop("hub.guards.table", guards, new Vector3(12.5f, 0f, -5.2f), new Vector3(14.6f, 0.75f, -4.1f), "joinery", 1.6f);
        b.Prop("hub.guards.lockers", guards, new Vector3(7.5f, 0f, -4.6f), new Vector3(8.1f, 1.9f, -2.2f), "door_metal", 0.6f);
        b.Item("hub.armour", guards, new Vector3(20.6f, 0f, -3f), ItemKind.Armour);
    }

    /// <summary>
    /// West of the hub, behind the blue door: the barracks room, the three rooms off its west side, and
    /// beyond the second card's door the terminal room, a guard post and the vault with its lasers.
    /// </summary>
    private static void BuildWest(LevelBuilder b)
    {
        string barracks = b.Box("barracks", -10f, -8.8f, -0.3f, 6f, 0f, 3.2f, Interior, Dim);
        string ante = b.Box("west.ante", -17.3f, -8.8f, -10.3f, -4.3f, 0f, Top, Interior, Dim);
        string lab = b.Box("west.lab", -17.3f, -4f, -10.3f, 1f, 0f, Top, Interior, Dim);
        string held = b.Box("west.held", -17.3f, 1.3f, -10.3f, 6f, 0f, Top, Interior, Dim);
        string terminal = b.Box("west.terminal.room", -24.6f, -8.8f, -17.6f, -4.3f, 0f, Top, Interior, Dim);
        string post = b.Box("west.post", -31.9f, -8.8f, -24.9f, -4.3f, 0f, Top, Interior, Dim);
        string vault = b.Box("vault", -31.9f, -4f, -24.9f, 7f, 0f, Top, Plant, Dark);

        // b: the blue card's door. g: the second card's.
        b.Doorway("hub", barracks, new Vector2(-0.15f, 0f), 1.3f, 2.1f, Frame, Secure);
        b.Device(new DeviceDef { Id = "reader.blue", Room = "hub", Position = new Vector3(0.03f, 1.3f, 1f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = new Vector2(-0.15f, 0f) });
        b.Doorway(barracks, ante, new Vector2(-10.15f, -6.5f), 1.2f, 2.1f, Frame, Secure);
        b.Device(new DeviceDef { Id = "reader.amber", Room = barracks, Position = new Vector3(-9.97f, 1.3f, -5.5f), Kind = DeviceKind.CardReader, Card = CardLevel.Amber, Door = new Vector2(-10.15f, -6.5f) });
        b.Doorway(barracks, lab, new Vector2(-10.15f, -1.5f), 1.1f, 2.1f, Frame, Swing);
        b.Doorway(barracks, held, new Vector2(-10.15f, 3.6f), 1.1f, 2.1f, Frame, Swing);
        b.Doorway(ante, terminal, new Vector2(-17.45f, -6.5f), 1.2f, 2.1f, Frame, Sliding);
        b.Doorway(terminal, post, new Vector2(-24.75f, -6.5f), 1.2f, 2.1f, Frame, Sliding);

        // The vault's door answers to no card anyone here carries: the decoder, or the terminal.
        b.Doorway(post, vault, new Vector2(-28.4f, -4.15f), 1.2f, 2.1f, Frame, Secure with { Texture = "door_blast", Window = false });
        b.Device(new DeviceDef { Id = "reader.vault", Room = post, Position = new Vector3(-27.2f, 1.3f, -4.33f), Kind = DeviceKind.CardReader, Card = CardLevel.Red, Door = new Vector2(-28.4f, -4.15f) });

        b.Lamp("barracks.1", barracks, new Vector3(-5.2f, 3.05f, -5f), WarmLamp, 7.5f);
        b.Lamp("barracks.2", barracks, new Vector3(-5.2f, 3.05f, 2f), WarmLamp, 7.5f);
        b.Lamp("west.ante.1", ante, new Vector3(-13.8f, Top - 0.15f, -6.5f), CoolLamp, 6.5f);
        b.Lamp("west.lab.1", lab, new Vector3(-13.8f, Top - 0.15f, -1.5f), CoolLamp, 6.5f);
        b.Lamp("west.held.1", held, new Vector3(-13.8f, Top - 0.15f, 3.6f), WarmLamp, 6f);
        b.Lamp("west.terminal.1", terminal, new Vector3(-21.1f, Top - 0.15f, -6.5f), CoolLamp, 6.5f);
        b.Lamp("west.post.1", post, new Vector3(-28.4f, Top - 0.15f, -6.5f), WarmLamp, 6.5f);
        b.Lamp("vault.1", vault, new Vector3(-28.4f, Top - 0.15f, 5.8f), RedLamp, 4.5f);

        b.Button("alarm.barracks", barracks, new Vector3(-0.33f, 1.3f, -7.8f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.post", post, new Vector3(-31.87f, 1.3f, -6.5f), ButtonAction.Alarm, "button_hurt");
        Beacon(b, "alarm.beacon.barracks", barracks, new Vector3(-5.2f, 2.9f, -1.5f), 10f);

        // The barracks: bunks along the east wall, two each side of the blue door and well clear of it,
        // and a table in the middle.
        float[] bunks = [-6.6f, -4.2f, 1.6f, 3.9f];
        for (int bunk = 0; bunk < bunks.Length; bunk++)
        {
            Bed(b, $"barracks.bunk.e{bunk + 1}", barracks, -1.3f, bunks[bunk], -0.4f, bunks[bunk] + 2f, upper: true);
        }

        b.Prop("barracks.table", barracks, new Vector3(-6.2f, 0f, -0.6f), new Vector3(-4.2f, 0.75f, 0.6f), "joinery", 1.6f);
        b.Prop("barracks.lockers", barracks, new Vector3(-9.8f, 0f, -0.2f), new Vector3(-9.2f, 1.9f, 2f), "door_metal", 0.6f);

        // The anteroom: a camera in the corner by the door you came in by, watching the way on.
        b.Device(new DeviceDef
        {
            Id = "ante.camera", Room = ante, Position = new Vector3(-10.5f, 2.55f, -8.5f), Kind = DeviceKind.Camera,
            YawDegrees = 120f, SweepDegrees = 70f, PeriodSeconds = 7f, RangeMetres = 8f, ConeDegrees = 54f,
        });
        b.Prop("west.ante.crate", ante, new Vector3(-13f, 0f, -5.4f), new Vector3(-12f, 1f, -4.5f), "crate_metal");

        // The laboratory: an instrument bench and a steel one. The scientist works here under guard.
        b.Prop("west.lab.bench.1", lab, new Vector3(-17f, 0f, -3.7f), new Vector3(-12.5f, 0.9f, -3f), "console");
        b.Prop("west.lab.bench.2", lab, new Vector3(-17f, 0f, 0f), new Vector3(-14.5f, 0.9f, 0.7f), "metal_panel", 0.9f);
        b.Prop("west.held.crate", held, new Vector3(-17f, 0f, 4.8f), new Vector3(-16f, 1f, 5.8f), "crate_wood");

        // The terminal room: the shipping files, the laser grid's switch, the vault door, and the safe's combination on the floor by the door.
        b.Prop("west.terminal.desk", terminal, new Vector3(-22.6f, 0f, -8.6f), new Vector3(-19.4f, 0.9f, -7.9f), "console");
        b.Device(new DeviceDef
        {
            Id = "west.terminal", Room = terminal, Position = new Vector3(-21f, 1.1f, -7.86f), Kind = DeviceKind.Terminal, Links = Lasers,
            Menu =
            [
                new TerminalEntry("ANTEROOM CAMERA", TerminalAction.WatchCamera, Target: "ante.camera"),
                new TerminalEntry("VAULT DOOR", TerminalAction.UnlockDoor, Door: new Vector2(-28.4f, -4.15f)),
                new TerminalEntry("LASER GRID", TerminalAction.SwitchPower),
                new TerminalEntry("ALARM", TerminalAction.StopAlarm),
                new TerminalEntry("COPY FILES", TerminalAction.CopyFiles, Target: "platform.files", Seconds: 8f),
            ],
        });
        b.Device(new DeviceDef { Id = "west.spot.copier", Room = terminal, Position = new Vector3(-21.7f, 1f, -7.86f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = "platform.files" });
        b.Item("vault.code", terminal, new Vector3(-18.3f, 0f, -5f), ItemKind.Code);
        b.Prop("west.post.desk", post, new Vector3(-31.6f, 0f, -8.5f), new Vector3(-29.6f, 0.9f, -7.8f), "console");

        // The vault: dark, six beams across it from wall to wall, and the safe in the far wall.
        LaserDef Across(int n, float z, float height) => new()
        {
            Id = Lasers[n - 1], Room = vault, From = new Vector3(-31.85f, height, z), To = new Vector3(-24.95f, height, z),
        };

        // Step over, duck under, step over; one that rides up and down; two that take turns.
        b.Laser(Across(1, -2.6f, 0.3f));
        b.Laser(Across(2, -1.4f, 1.5f));
        b.Laser(Across(3, -0.2f, 0.3f));
        b.Laser(Across(4, 1.2f, 0.3f) with { Pattern = LaserPattern.Sweep, Travel = new Vector3(0f, 1.4f, 0f), PeriodSeconds = 5f });
        b.Laser(Across(5, 2.6f, 1f) with { Pattern = LaserPattern.Switch, PeriodSeconds = 3.2f, OnShare = 0.5f });
        b.Laser(Across(6, 3.8f, 1f) with { Pattern = LaserPattern.Switch, PeriodSeconds = 3.2f, OnShare = 0.5f, Phase = 0.5f });
        b.Device(new DeviceDef
        {
            Id = "vault.safe", Room = vault, Position = new Vector3(-28.4f, 1.2f, 6.97f), Kind = DeviceKind.Safe,
            Combination = [8, 27, 15], Key = "vault.code", Holds = "platform.ledger",
        });
        b.Prop("vault.crate", vault, new Vector3(-31.6f, 0f, 5.6f), new Vector3(-30.6f, 1f, 6.6f), "crate_metal");
    }

    /// <summary>The deck east of the hub, under the sky, and the helipad at its far end: where the crew are lifted off.</summary>
    private static void BuildDeck(LevelBuilder b)
    {
        const float wallTop = 3.6f;
        string deck = b.Box("deck.main", 22.3f, -9f, 32f, 9f, 0f, wallTop, Outdoors, r => Open(r, true, North, South));
        string pad = b.Box(PadRoom, 32f, -9f, 40f, 9f, 0f, wallTop, Outdoors, r => Open(r, true, North, East, South));
        b.Doorway("hub", deck, new Vector2(22.15f, 0f), 1.4f, 2.1f, Frame, Blast);
        b.Link(deck, pad);

        // Floodlights, placed so the middle of the deck and the cargo fall between their pools. The one over
        // the hub door is fixed to the wall, and the posts stand at the rails and the pad's corners: nothing
        // stands where anyone walks (Gavin walked into two of them, 23 Dec 2026).
        b.Lamp("deck.flood.door", deck, new Vector3(22.6f, 3.2f, 0f), FloodLamp, 10f);
        foreach ((string id, string room, Vector3 at, float range) in new[]
        {
            ("deck.flood.north", deck, new Vector3(28f, 4.2f, -8.6f), 10f), ("deck.flood.south", deck, new Vector3(28f, 4.2f, 8.6f), 10f),
            ("deck.flood.pad.north", pad, new Vector3(39.6f, 4.6f, -8.6f), 12f), ("deck.flood.pad.south", pad, new Vector3(39.6f, 4.6f, 8.6f), 12f),
        })
        {
            b.Lamp(id, room, at, FloodLamp, range);
            b.Prop(id + ".post", room, new Vector3(at.X - 0.08f, 0f, at.Z - 0.08f), new Vector3(at.X + 0.08f, at.Y - 0.15f, at.Z + 0.08f), "hull_rust");
        }

        b.Button("alarm.deck", deck, new Vector3(22.33f, 1.3f, 1.4f), ButtonAction.Alarm, "button_hurt");
        Beacon(b, "alarm.beacon.deck", deck, new Vector3(23f, 3.4f, -3f), 16f);
        b.Prop("deck.cargo.1", deck, new Vector3(25.5f, 0f, -6.5f), new Vector3(27.5f, 1.2f, -4.5f), "crate_metal", 1.2f);
        b.Prop("deck.cargo.2", deck, new Vector3(27.7f, 0f, -6.3f), new Vector3(28.9f, 0.8f, -5.1f), "crate_wood");
        b.Prop("deck.cargo.3", deck, new Vector3(25f, 0f, 4.6f), new Vector3(26.4f, 1f, 6f), "crate_wood");
        b.Prop("deck.cargo.4", deck, new Vector3(29f, 0f, 5.2f), new Vector3(30.2f, 1.4f, 7.6f), "crate_metal", 1.2f);
        b.Prop("deck.drum", deck, new Vector3(30.6f, 0f, -2f), new Vector3(31.4f, 1.1f, -1.2f), "drum", 1.1f);

        // The pad's marking: a low ring of striped plates, so it reads as a helipad from the door.
        b.Prop("deck.pad.mark.n", pad, new Vector3(33.5f, 0f, -4.5f), new Vector3(38.5f, 0.04f, -4.2f), "hazard_stripes", 0.7f);
        b.Prop("deck.pad.mark.s", pad, new Vector3(33.5f, 0f, 4.2f), new Vector3(38.5f, 0.04f, 4.5f), "hazard_stripes", 0.7f);
        b.Prop("deck.pad.mark.w", pad, new Vector3(33.5f, 0f, -4.2f), new Vector3(33.8f, 0.04f, 4.2f), "hazard_stripes", 0.7f);
        b.Prop("deck.pad.mark.e", pad, new Vector3(38.2f, 0f, -4.2f), new Vector3(38.5f, 0.04f, 4.2f), "hazard_stripes", 0.7f);
    }

    /// <summary>A red beacon that turns only while the alarm rings.</summary>
    private static void Beacon(LevelBuilder b, string id, string room, Vector3 at, float range) => b.MovingLight(new MovingLightDef
    {
        Id = id, Room = room, Position = at, Kind = MovingLightKind.Spin, Colour = new Vector3(1.6f, 0.18f, 0.1f), Range = range,
        ConeDegrees = 80f, PitchDegrees = -24f, PeriodSeconds = 1.5f, OnAlarm = true,
    });
}
