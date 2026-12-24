using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// Halcyon Platform: a decommissioned oil rig, the test level (BRIEF §14). Written in C# until the level
/// designer can rebuild it. X runs east, Z south, Y up; the accommodation block's corridor runs east from the
/// origin, the drill hall is to the west and the main deck to the east.
/// </summary>
/// <remarks>Each test bay starts at a pad called <c>bay.&lt;name&gt;</c>.</remarks>
public static partial class HalcyonRig
{
    /// <summary>The pad a plain launch starts at.</summary>
    public const string StartPad = "start";

    /// <summary>Thickness of the walls between rooms, in metres.</summary>
    private const float Wall = 0.3f;

    private static readonly RoomLook Interior = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Plant = new("hull_plate", "deck_plate", "ceiling_panels");
    private static readonly RoomLook Outdoors = new("hull_plate", "deck_plate", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");

    private static readonly Vector3 CoolLamp = new(0.86f, 0.9f, 0.94f);
    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 RedLamp = new(0.95f, 0.25f, 0.18f);

    private static readonly DoorDef SlidingDoor = new(DoorKind.Slide, "door_metal");
    private static readonly DoorDef SwingDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef LiftDoor = new(DoorKind.Lift, "door_metal", OpenSeconds: 0.9f, HoldSeconds: 5f);

    /// <summary>Builds the rig's data. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    /// <param name="problems">Any trouble the builder had.</param>
    /// <param name="guards">
    /// Who is on the rig. With nobody, the posts, alarm buttons and beacons stay, and so do the dummies in
    /// the drill room: the bays that are about something else (moving, light, guns) are tried in peace.
    /// </param>
    public static LevelDef Build(out IReadOnlyList<string> problems, RigGuards guards = RigGuards.Garrison)
    {
        LevelBuilder b = new("halcyon");
        BuildBlock(b);
        BuildLanding(b);
        BuildDrillHall(b);
        BuildDeck(b);
        BuildLightBay(b);
        BuildRange(b);
        BuildDummyBay(b);
        BuildGarrison(b, guards);
        BuildWing(b, guards);
        BuildMission(b, guards);
        problems = b.Problems;
        return b.Build();
    }

    /// <summary>Builds the rig's data.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The accommodation block: corridor, storeroom, control room, mess, stairwell and the pump room below.</summary>
    private static void BuildBlock(LevelBuilder b)
    {
        RoomDef Warm(RoomDef r) => r with { Ambient = new Vector3(0.16f, 0.14f, 0.13f) };
        RoomDef Dim(RoomDef r) => r with { Ambient = new Vector3(0.08f, 0.08f, 0.1f) };

        string corridor = b.Box("corridor", 0f, -2f, 14f, 0f, 0f, 2.6f, Interior, Warm);
        string store = b.Box("store", 0f, -8.3f, 6f, -2.3f, 0f, 3f, Interior with { Floor = "concrete_floor" });
        string control = b.Box("control", 6.3f, -8.3f, 14f, -2.3f, 0f, 3f, Interior with { Wall = "metal_panel" });
        string mess = b.Box("mess", 0f, 0.3f, 6f, 5.3f, 0f, 3f, Interior, Warm);

        b.Doorway(corridor, store, new Vector2(3f, -2.15f), 1.2f, 2.1f, Frame, SlidingDoor);
        b.Doorway(corridor, control, new Vector2(10f, -2.15f), 1.4f, 2.1f, Frame);
        b.Doorway(corridor, mess, new Vector2(3f, 0.15f), 1.2f, 2.1f, Frame, SwingDoor with { Texture = "door_wood" });

        // Signs and a window: thin boxes on the walls.
        b.Prop("corridor.sign.exit", corridor, new Vector3(12.9f, 1.6f, -2f), new Vector3(13.4f, 2.1f, -1.97f), "sign_exit", 0.5f);
        b.Prop("corridor.sign.stairs", corridor, new Vector3(9f, 1.5f, -0.03f), new Vector3(9.5f, 2f, 0f), "sign_danger", 0.5f);
        b.Prop("control.window", control, new Vector3(7f, 1f, -2.33f), new Vector3(9f, 2f, -2.3f), "glass", 1f);

        // The stairwell: a landing, sixteen risers of 0.2 m down to the pump room's level.
        string stairsTop = b.Box("stairs.top", 6.3f, 0.3f, 9.3f, 1.3f, 0f, 3f, Plant, Dim);
        IReadOnlyList<string> steps = b.Steps(
            "stairs", new Vector2(6.3f, 1.3f), Vector2.UnitY, Vector2.UnitX, width: 3f, count: 15, tread: 0.2f,
            baseY: 0f, rise: -0.2f, ceilingY: 3f, Plant, Dim);
        string stairsBottom = b.Box("stairs.bottom", 6.3f, 4.3f, 9.3f, 5.3f, -3.2f, 3f, Plant, Dim);
        b.Doorway(corridor, stairsTop, new Vector2(7.8f, 0.15f), 1.4f, 2.1f, Frame);
        b.Link(stairsTop, steps[0]);
        b.Link(steps[^1], stairsBottom);

        // Directly under the mess.
        string pump = b.Box("pump", 0f, 0.3f, 6f, 5.3f, -3.2f, -0.4f, Plant, Dim);
        b.Doorway(stairsBottom, pump, new Vector2(6.15f, 4.8f), 0.9f, 2f, Frame, SlidingDoor);

        b.Lamp("corridor.1", corridor, new Vector3(2.5f, 2.45f, -1f), WarmLamp, 5.5f);
        b.Lamp("corridor.2", corridor, new Vector3(7f, 2.45f, -1f), WarmLamp, 5.5f);
        b.Lamp("corridor.3", corridor, new Vector3(11.5f, 2.45f, -1f), WarmLamp, 5.5f);
        b.Lamp("store.1", store, new Vector3(1.8f, 2.85f, -5.3f), CoolLamp, 6.5f);
        b.Lamp("store.2", store, new Vector3(4.4f, 2.85f, -5.3f), CoolLamp, 6.5f);
        b.Lamp("control.1", control, new Vector3(8.5f, 2.85f, -5.3f), CoolLamp, 7f);
        b.Lamp("control.2", control, new Vector3(12f, 2.85f, -5.3f), CoolLamp, 7f);
        b.Lamp("mess.1", mess, new Vector3(3f, 2.85f, 2.8f), WarmLamp, 7f);
        b.Lamp("stairs.1", stairsTop, new Vector3(7.8f, 2.85f, 0.8f), CoolLamp, 6f);
        b.Lamp("stairs.2", stairsBottom, new Vector3(7.8f, -0.6f, 5f), RedLamp, 6f);
        b.Lamp("pump.1", pump, new Vector3(1.5f, -0.55f, 2.8f), RedLamp, 6f);
        b.Lamp("pump.2", pump, new Vector3(4.5f, -0.55f, 2.8f), CoolLamp, 5f);

        // Storeroom: a stack in the north-west corner, loose crates by the east wall.
        b.Prop("store.crate.1", store, new Vector3(0.3f, 0f, -8f), new Vector3(1.3f, 1f, -7f), "crate_wood");
        b.Prop("store.crate.2", store, new Vector3(0.45f, 1f, -7.85f), new Vector3(1.25f, 1.8f, -7.05f), "crate_wood", 0.8f);
        b.Prop("store.crate.3", store, new Vector3(1.5f, 0f, -7.9f), new Vector3(2.5f, 1f, -6.9f), "crate_wood");
        b.Prop("store.crate.4", store, new Vector3(4.6f, 0f, -5.2f), new Vector3(5.6f, 1f, -4.2f), "crate_metal");
        b.Prop("store.crate.5", store, new Vector3(4.9f, 0f, -6.4f), new Vector3(5.6f, 0.7f, -5.7f), "crate_wood", 0.7f);

        // Control room: a console desk along the north wall and one in the middle.
        b.Prop("control.desk.1", control, new Vector3(7f, 0f, -8.2f), new Vector3(13.3f, 0.9f, -7.5f), "console");
        b.Prop("control.desk.2", control, new Vector3(9f, 0f, -5.6f), new Vector3(11.5f, 0.9f, -4.9f), "console");

        // Mess: two tables. Pump room: two tanks.
        b.Prop("mess.table.1", mess, new Vector3(1f, 0f, 2f), new Vector3(2.6f, 0.75f, 3f), "crate_wood", 1.6f);
        b.Prop("mess.table.2", mess, new Vector3(3.6f, 0f, 3.4f), new Vector3(5.2f, 0.75f, 4.4f), "crate_wood", 1.6f);
        b.Prop("pump.tank.1", pump, new Vector3(0.4f, -3.2f, 0.7f), new Vector3(2f, -1.2f, 2f), "hull_plate", 2f);
        b.Prop("pump.tank.2", pump, new Vector3(3.2f, -3.2f, 0.7f), new Vector3(4.8f, -1.2f, 2f), "hull_plate", 2f);

        b.Pad(StartPad, corridor, new Vector3(1.2f, 0f, -1f), -90f);
        b.Pad("bay.store", store, new Vector3(3f, 0f, -3.2f), 20f);

        // Facing the blast door to the deck, within reach of it, for pictures of what shooting a door leaves.
        b.Pad("bay.door", corridor, new Vector3(12.6f, 0f, -1f), -90f);
        b.Pad("bay.pump", pump, new Vector3(5f, -3.2f, 4.6f), 60f);
    }
}
