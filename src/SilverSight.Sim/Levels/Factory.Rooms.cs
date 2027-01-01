using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The rooms beside the halls, which are the quieter way round, and the three ways from one hall to the other.
public static partial class Factory
{
    /// <summary>The camera in the passage.</summary>
    public const string PassageCamera = "passage.camera";

    /// <summary>The clean room's two doors, which the first talk opens: one on the passage and one on the assembly hall.</summary>
    public static readonly Vector2 CleanWestDoor = new(0.15f, -66f), CleanNorthDoor = new(14f, -75.85f);

    /// <summary>The lockers, the canteen and the tool room, one after another up the west side.</summary>
    private static void BuildWestRooms(LevelBuilder b, List<string> trouble)
    {
        b.Box(Lockers, -32f, -28f, -20.3f, -12f, 0f, 3.2f, StaffLook, Inside(0.34f));
        b.Box(Canteen, -32f, -44f, -20.3f, -28.3f, 0f, 3.2f, StaffLook, Inside(0.38f));
        b.Box(Tools, -32f, -60f, -20.3f, -44.3f, 0f, 3.6f, PlainLook, Inside(0.34f));
        Cut(b, trouble, Goods, Lockers, -20.15f, -14f, door: SteelDoor);
        Cut(b, trouble, Lockers, Machining, -20.15f, -25f, door: SteelDoor);
        Cut(b, trouble, Lockers, Canteen, -29f, -28.15f);
        Cut(b, trouble, Canteen, Machining, -20.15f, -43f, 1.1f, door: SteelDoor);
        Cut(b, trouble, Canteen, Tools, -29f, -44.15f, door: SteelDoor);
        Cut(b, trouble, Tools, Machining, -20.15f, -50f, door: SteelDoor);

        // Lockers in a row down the middle with a bench to each side, and overalls on hooks.
        RoomFitter lockers = new(b, Lockers);
        lockers.Lamp(WhiteLamp, 8f, (-29f, -24f), (-23f, -24f), (-29f, -16f), (-23f, -16f))
            .Solid(-26.7f, -25f, -25.5f, -17f, 2f, "locker_row", 2f).Solid(-29.2f, -23.4f, -28.7f, -18.6f, 0.45f, "floor_planks", 1f).Solid(-24f, -23.4f, -23.5f, -18.6f, 0.45f, "floor_planks", 1f)
            .Hang(West, -20f, 6f, 1f, 2.1f, "coat_rail", 2f, 0.3f).Hang(South, -26f, 1.2f, 1f, 2.2f, "sign_works_shoes").Solid(-32f, -13.6f, -30.6f, -12.1f, 0.9f, "wall_tiles", 1f);
        Locker(b, Lockers, -21.6f, -19.5f, -20.4f, -18f);

        // Three long tables, a counter, and a screen inside the lockers' door, so that nobody at the tables is looking at it.
        RoomFitter canteen = new(b, Canteen);
        canteen.Solid(-30f, -31f, -26.6f, -30.3f, 2f, "locker_row", 2f);
        canteen.Lamp(SoftLamp, 8f, (-29f, -40f), (-23f, -40f), (-29f, -32f), (-23f, -32f));
        foreach (float z in (float[])[-41.6f, -38f, -34.4f])
        {
            canteen.Solid(-27.6f, z - 0.4f, -23.4f, z + 0.4f, 0.76f, "maple_pale", 1.4f).Solid(-27.4f, z - 1.05f, -23.6f, z - 0.7f, 0.45f, "floor_planks", 1f).Solid(-27.4f, z + 0.7f, -23.6f, z + 1.05f, 0.45f, "floor_planks", 1f);
        }

        canteen.Show(-26.6f, -41.7f, -26.1f, -41.4f, 0.76f, 0.79f, "dinner_plate", 0.4f).Show(-24.4f, -38.1f, -24f, -37.8f, 0.76f, 0.79f, "dinner_plate", 0.4f).Show(-25.4f, -34.5f, -25f, -34.2f, 0.76f, 0.79f, "dinner_plate", 0.4f)
            .Solid(-32f, -38.8f, -30.9f, -31.4f, 1f, "metal_panel", 1f).Show(-31.8f, -37f, -31.2f, -36f, 1f, 1.4f, "cold_case", 0.8f).Hang(West, -33f, 1.2f, 1.5f, 2.7f, "sign_works_menu").Solid(-21.6f, -29.9f, -20.4f, -28.4f, 1.9f, "plant_yellow", 1.9f);

        // Shelves and a cutter's bench; the way round is between them.
        RoomFitter tools = new(b, Tools);
        tools.Lamp(WhiteLamp, 9f, (-29f, -56f), (-23f, -56f), (-29f, -48.5f), (-23f, -48.5f))
            .Solid(-27.2f, -58f, -26f, -52f, 2.2f, "shelf_stores", 2.2f).Solid(-24f, -58.6f, -22.6f, -53.4f, 0.95f, "metal_panel", 1f).Show(-23.9f, -58f, -22.8f, -56.6f, 0.95f, 1.4f, "lathe_iron", 1f).Show(-23.8f, -55.4f, -22.8f, -54.2f, 0.95f, 1.02f, "bench_clutter", 1f)
            .Solid(-32f, -58f, -31f, -50f, 1f, "metal_panel", 1f).Hang(West, -54f, 5f, 1.2f, 2.6f, "toolboard", 2.4f).Solid(-26.4f, -48.6f, -23.6f, -47.4f, 1.1f, "crate_metal", 1f);
        Locker(b, Tools, -21.6f, -46f, -20.4f, -44.5f);
    }

    /// <summary>The inspection room and the plant room, on the east side.</summary>
    private static void BuildEastRooms(LevelBuilder b, List<string> trouble)
    {
        b.Box(Inspection, 20.3f, -40f, 33f, -12f, 0f, 3.4f, CleanLook, Inside(0.42f));
        Cut(b, trouble, Dispatch, Inspection, 20.15f, -13.4f, door: SteelDoor);
        b.Box(Plant, 20.3f, -60f, 33f, -40.3f, 0f, 5f, TinLook, Inside(0.26f, 2f, 0.7f));
        Cut(b, trouble, Machining, Inspection, 20.15f, -27.4f, door: SteelDoor);
        Cut(b, trouble, Inspection, Plant, 29f, -40.15f, door: SteelDoor);
        Cut(b, trouble, Machining, Plant, 20.15f, -52f, door: SteelDoor);

        // Granite tables with a measuring arch over each, and the sheets on a desk in the far corner.
        RoomFitter inspection = new(b, Inspection);
        inspection.Lamp(CleanLamp, 9f, (24f, -35f), (30f, -35f), (24f, -25f), (30f, -25f), (27f, -16f)).Solid(23.4f, -18.9f, 28.6f, -17.9f, 2.3f, "shelf_stores", 2.3f).Solid(31.4f, -18f, 32.9f, -13f, 1.1f, "cargo_case", 1.1f);
        foreach (float z in (float[])[-34.5f, -29.4f, -24.3f])
        {
            inspection.Solid(25f, z - 0.9f, 28.4f, z + 0.9f, 0.9f, "marble_dark", 1.6f).Show(25.9f, z - 0.95f, 26.1f, z - 0.75f, 0.9f, 2f, "machine_white", 1f).Show(25.9f, z + 0.75f, 26.1f, z + 0.95f, 0.9f, 2f, "machine_white", 1f).Show(25.85f, z - 0.95f, 26.15f, z + 0.95f, 2f, 2.25f, "machine_white", 1f)
                .Show(25.94f, z - 0.06f, 26.06f, z + 0.06f, 1.3f, 2f, "gun_steel", 0.6f).Show(26.5f, z - 0.35f, 27.6f, z + 0.35f, 0.9f, 1.02f, "mirror_face", 1.1f);
        }

        inspection.Solid(31.4f, -38.6f, 32.8f, -35.6f, 0.78f, "maple_pale", 1.2f).Show(32.3f, -37.6f, 32.7f, -37f, 0.78f, 1.25f, "monitors", 0.6f).Solid(31.9f, -30f, 32.9f, -24f, 2f, "filing_cabinet", 2f).Hang(North, 24f, 3f, 1f, 2.2f, "blueprint", 2f).Hang(South, 27f, 1.2f, 1.1f, 2.3f, "sign_works_measure");

        // Pumps and a tank, with room to get round: it hums enough to cover a step.
        new RoomFitter(b, Plant).Lamp(WhiteLamp * 0.8f, 9f, (26f, -56f), (26f, -45f))
            .Solid(24.4f, -56.6f, 27.6f, -53.4f, 2.6f, "fuel_tank", 2.4f).Solid(24.6f, -49.6f, 27.4f, -46.8f, 1.5f, "reactor_pump", 1.5f).Solid(31.6f, -58f, 32.9f, -43f, 2.4f, "boiler_grey", 2.4f).Hang(North, 26f, 9f, 2.8f, 3.8f, "pipes", 1.4f, 0.4f).Hang(West, -46f, 3f, 1f, 2.4f, "junction_box", 1.4f, 0.16f)
            .Solid(21f, -59.8f, 23f, -58.4f, 1.2f, "crate_metal", 1f);
        Locker(b, Plant, 20.5f, -44f, 21.7f, -42.4f);
    }

    /// <summary>From one hall to the other: the line, the passage, and the clean room between them; and the stores to the west.</summary>
    private static void BuildBetween(LevelBuilder b, List<string> trouble)
    {
        b.Box(Tunnel, -13.1f, AssemblySouth, -10.9f, MachiningNorth, 0f, 3f, TinLook, Inside(0.3f, 1.5f, 0.5f, 0.3f));
        b.Box(Spine, -6f, -75.7f, 0f, -60.3f, 0f, 3.2f, PlainLook, Inside(0.36f));
        b.Box(Clean, 0.3f, -75.7f, 20f, -60.3f, 0f, 3.4f, CleanLook, Inside(0.46f));
        b.Box(Stores, -32f, -75.7f, -16f, -60.3f, 0f, 4f, PlainLook, Inside(0.3f));
        b.Link(Machining, Tunnel);
        Cut(b, trouble, Machining, Spine, -3f, -60.15f, 1.2f, door: SteelDoor);
        Cut(b, trouble, Spine, Clean, CleanWestDoor.X, CleanWestDoor.Y, door: HeldDoor);
        Cut(b, trouble, Tools, Stores, -26f, -60.15f, door: SteelDoor);

        LineBox(b, LineThrough, Tunnel, AssemblySouth, MachiningNorth, 4);
        foreach (BeltMachineDef machine in (BeltMachineDef[])[Bar, Press, Arm])
        {
            b.Ghost(machine.Props, Tunnel, machine.Min, machine.Max, "hazard_stripes", 0.6f);
        }

        // Each machine has a red lamp over it and a stripe on the wall where it comes, so that it can be seen from the one before.
        RoomFitter tunnel = new(b, Tunnel);
        foreach (float z in (float[])[-63.1f, -67.5f, -72.15f])
        {
            tunnel.Glow(-12f, 2.7f, z, new Vector3(0.9f, 0.3f, 0.18f), 4f).Show(-12.15f, z - 0.1f, -11.85f, z + 0.1f, 2.86f, 2.99f, "lamp_red_glow", 0.3f).Show(-13.1f, z - 0.35f, -13.07f, z + 0.35f, 0.4f, 2.6f, "hazard_stripes", 0.6f).Show(-10.93f, z - 0.35f, -10.9f, z + 0.35f, 0.4f, 2.6f, "hazard_stripes", 0.6f);
        }

        tunnel.Lamp(WhiteLamp * 0.7f, 6f, (-12f, -61.4f), (-12f, -69.8f), (-12f, -74.6f));

        // The passage: a trolley and a cabinet to get behind, and a camera over the far door.
        new RoomFitter(b, Spine).Lamp(WhiteLamp, 7f, (-3f, -64f), (-3f, -72f)).Solid(-5.9f, -65.4f, -4.9f, -63.4f, 1.1f, "crate_metal", 1f).Solid(-5.9f, -72.2f, -4.8f, -70f, 1.9f, "filing_cabinet", 1.9f).Solid(-1.1f, -70.4f, -0.1f, -68.6f, 1.1f, "crate_metal", 1f).Hang(West, -68f, 1.2f, 1.1f, 2.3f, "sign_works_quiet");
        b.Device(new DeviceDef
        {
            Id = PassageCamera, Room = Spine, Position = new Vector3(-5.7f, 2.9f, -75.3f), Kind = DeviceKind.Camera, YawDegrees = 205f, SweepDegrees = 50f, RangeMetres = 12f, ConeDegrees = 28f, PeriodSeconds = 9f,
        });

        // The clean room: two benches under hoods, and the thing itself in a case of its own at the far end.
        RoomFitter clean = new(b, Clean);
        clean.Lamp(CleanLamp, 9f, (5f, -72f), (11f, -72f), (17f, -72f), (5f, -64f), (11f, -64f), (17f, -64f)).Bench(3.4f, -70.6f, 8.4f, -69.4f).Bench(3.4f, -65.4f, 8.4f, -64.2f).Bench(11.6f, -65.4f, 16.6f, -64.2f)
            .Solid(12.1f, -70.7f, 13.1f, -69.7f, 0.95f, "machine_white", 1f).Show(12.15f, -70.65f, 13.05f, -69.75f, 0.95f, 0.99f, "cloth_black", 0.8f)
            .Solid(18.9f, -74f, 19.9f, -62f, 2.1f, "server_rack", 2f).Hang(South, 9f, 6f, 1f, 2.4f, "glass_dark", 2f).Hang(North, 6f, 1.2f, 1.1f, 2.3f, "sign_works_gloves");
        Locker(b, Clean, 0.5f, -75.6f, 1.9f, -74.4f);

        // Racks of finished parts, with an order on a clipboard at the end of them.
        new RoomFitter(b, Stores).Lamp(WhiteLamp * 0.85f, 8f, (-28f, -72f), (-20f, -72f), (-28f, -64f), (-20f, -64f)).Solid(-30f, -66.2f, -23f, -65f, 2.4f, "shelf_stores", 2.4f).Solid(-30f, -70.4f, -23f, -69.2f, 2.4f, "shelf_stores", 2.4f).Solid(-18.2f, -72f, -16.2f, -69.6f, 1.2f, "cargo_case", 1.2f).Solid(-19f, -63f, -17f, -61f, 1.2f, "crate_stencil", 1.2f)
            .Solid(-32f, -75f, -30.6f, -72.6f, 0.95f, "maple_pale", 1f).Hang(West, -66f, 2.4f, 1f, 2f, "manifest", 1.4f);
        Locker(b, Stores, -17.4f, -66.6f, -16.1f, -65.2f);

        // Off the assembly hall: where it was drawn, and where it is tried.
        b.Box(Drawing, -36f, -100f, -24.3f, -80f, 0f, 3.6f, OfficeLook, Inside(0.38f));
        b.Box(Laboratory, 24.3f, -112f, 36f, -88f, 0f, 3.6f, CleanLook, Inside(0.4f));
    }

    /// <summary>The two rooms off the assembly hall, once it is there.</summary>
    private static void FitFarRooms(LevelBuilder b, List<string> trouble)
    {
        Cut(b, trouble, Drawing, Assembly, -24.15f, -88f, 1.4f, door: SteelDoor);
        Cut(b, trouble, Assembly, Laboratory, 24.15f, -102f, 1.4f, door: SteelDoor);
        RoomFitter drawing = new(b, Drawing);
        drawing.Lamp(SoftLamp, 8f, (-33f, -96f), (-27f, -96f), (-33f, -84f), (-27f, -84f)).Hang(West, -90f, 9f, 0.8f, 2.8f, "blueprint", 2.4f).Hang(North, -30f, 4f, 0.9f, 2.4f, "blueprint", 2.4f);
        foreach (float z in (float[])[-95f, -90f, -85f])
        {
            drawing.Solid(-32.4f, z - 0.7f, -29f, z + 0.7f, 1f, "maple_pale", 1.4f).Show(-32.2f, z - 0.55f, -29.2f, z + 0.55f, 1f, 1.03f, "blueprint", 1.6f);
        }

        Locker(b, Drawing, -25.7f, -99.9f, -24.4f, -98.5f);
        RoomFitter laboratory = new(b, Laboratory);
        laboratory.Lamp(CleanLamp, 9f, (28f, -107f), (33f, -107f), (28f, -93f), (33f, -93f)).Bench(28f, -109.6f, 33f, -108.4f).Bench(28f, -94.6f, 33f, -93.4f).Solid(29f, -102f, 32f, -99f, 1f, "machine_white", 1.2f).Show(30.3f, -100.7f, 30.7f, -100.3f, 1f, 2.2f, "gun_steel", 0.6f).Show(29.9f, -101.1f, 31.1f, -99.9f, 2.2f, 2.3f, "mirror_face", 1.2f)
            .Solid(34.8f, -106f, 35.9f, -96f, 2f, "server_rack", 2f);
    }
}
