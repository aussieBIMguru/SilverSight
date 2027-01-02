using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Goods in, the two halls, and the line that runs between them.
public static partial class Factory
{
    /// <summary>The crate the player comes in, what is left of it once they are out, and how far back along the belt it starts.</summary>
    public const string Crate = "crate.", OpenCrate = "opened.crate";

    /// <summary>The pieces of the line, by the ids of the boxes they are the tops of: in the machining hall, in the tunnel and in the assembly hall.</summary>
    public const string LineIn = "line.in", LineThrough = "line.through", LineOut = "line.out";

    /// <summary>How fast the line goes, in metres a second. A first guess.</summary>
    public const float LineSpeed = 1.4f;

    /// <summary>Where the two halls begin and end, going north.</summary>
    private const float MachiningSouth = -16.3f, MachiningNorth = -60f, AssemblySouth = -76f, AssemblyNorth = -120f;

    /// <summary>Where the crate stops, and how far west of it the ride begins.</summary>
    private const float CrateX = -9f, CrateZ = -8f, CrateRide = 17f;

    /// <summary>The doorway to the apron: where it is, half its width, and its height.</summary>
    private const float ShutterX = 4f, ShutterHalf = 2.5f, ShutterHigh = 3.6f;

    private static readonly BeltMachineDef Bar = new("machine.bar", new Vector3(-13.1f, BeltTop + 1.1f, -63.2f), new Vector3(-10.9f, BeltTop + 1.3f, -63f));

    private static readonly BeltMachineDef Press = new("machine.press", new Vector3(-13f, BeltTop + 0.1f, -68f), new Vector3(-11f, BeltTop + 0.9f, -67f)) { Travel = new Vector3(0f, 1.7f, 0f), PeriodSeconds = 4f, ClearShare = 0.55f };

    private static readonly BeltMachineDef Arm = new("machine.arm", new Vector3(-13f, BeltTop + 0.13f, -72.3f), new Vector3(-11f, BeltTop + 0.8f, -72f)) { Travel = new Vector3(-2.1f, 0f, 0f), PeriodSeconds = 3.6f, ClearShare = 0.5f };

    private static BeltsDef TheLine => new(
        [new BeltDef(LineIn, new Vector2(0f, -LineSpeed)), new BeltDef(LineThrough, new Vector2(0f, -LineSpeed)), new BeltDef(LineOut, new Vector2(0f, -LineSpeed))], [Bar, Press, Arm]) { Until = Loud, LookFrom = ["line.look.s", "line.look.n"] };

    private static void BuildGoods(LevelBuilder b, List<string> trouble)
    {
        b.Box(Intake, -28f, -9.5f, -20f, -6.5f, 0f, 3f, TinLook, Inside(0.24f));
        b.Box(Goods, -20f, -16f, -4.15f, 0f, 0f, 6f, HallLook, Inside(0.5f, 3f));
        b.Box(Dispatch, -3.85f, -16f, 20f, 0f, 0f, 6f, HallLook, Inside(0.5f, 3f));
        b.Link(Intake, Goods);
        Cut(b, trouble, Goods, Dispatch, -4f, -12.6f, 1.4f, door: SteelDoor);
        Cut(b, trouble, Goods, Dispatch, -4f, -2.6f, 1.4f, door: SteelDoor);

        // The belt the goods come in on. It is for goods: it stands still once the crate is there, and nobody rides it but in one.
        foreach ((string id, string room, float from, float to) in ((string, string, float, float)[])[("goods.belt.1", Intake, -28f, -20f), ("goods.belt.2", Goods, -20f, -8f)])
        {
            b.Belt(id, room, new Vector3(from, 0f, CrateZ - 0.9f), new Vector3(to, BeltTop, CrateZ + 0.9f), "belt_rubber", 1.8f);
        }

        BuildCrate(b);
        RoomFitter goods = new(b, Goods);
        goods.Lamp(WhiteLamp, 13f, (-16f, -12f), (-8f, -12f), (-16f, -4f), (-8f, -4f))
            .Solid(-19.9f, -4.6f, -18.7f, -0.4f, 2.6f, "shelf_stores", 2.6f).Solid(-16.4f, -1.5f, -13.6f, -0.2f, 1.3f, "crate_stencil", 1.3f).Solid(-13.4f, -1.5f, -12.1f, -0.2f, 2.5f, "crate_metal", 1.3f)
            .Solid(-10.2f, -4.3f, -8.2f, -3f, 1.2f, "crate_stencil", 1.2f).Solid(-15.6f, -5.2f, -13.8f, -3.7f, 1.2f, "cargo_case", 1.2f)
            .Solid(-18.6f, -13f, -16.6f, -11.8f, 1.2f, "cargo_case", 1.2f).Solid(-9.4f, -13f, -7.4f, -11.8f, 1.2f, "crate_stencil", 1.2f)
            // Stacked along the far side of the belt: whoever climbs out on this side of it is seen by nobody on that.
            .Solid(-15.2f, -6.9f, -7.9f, -6.2f, 2.4f, "crate_metal", 1.2f)
            .Hang(North, -17f, 1.6f, 1.2f, 2.8f, "sign_works_goods").Hang(West, -11.6f, 1.6f, 1.2f, 2f, "notice_board", 1.6f)
            .Show(-20f, -6.4f, -4.15f, -6.28f, 0f, 0.012f, "hazard_stripes", 0.6f).Show(-20f, -9.72f, -4.15f, -9.6f, 0f, 0.012f, "hazard_stripes", 0.6f);

        // A lift truck, parked: a body, a cage, and forks.
        goods.Solid(-7.4f, -5.9f, -5.9f, -4f, 1f, "plant_yellow", 1.5f).Show(-7.3f, -5.8f, -7.2f, -5.7f, 1f, 2.1f, "gun_black").Show(-6.1f, -5.8f, -6f, -5.7f, 1f, 2.1f, "gun_black").Show(-7.3f, -4.2f, -7.2f, -4.1f, 1f, 2.1f, "gun_black").Show(-6.1f, -4.2f, -6f, -4.1f, 1f, 2.1f, "gun_black")
            .Show(-7.4f, -5.9f, -5.9f, -4f, 2.1f, 2.18f, "plant_yellow");
        Locker(b, Goods, -5.1f, -15.9f, -4.2f, -14.5f);

        RoomFitter dispatch = new(b, Dispatch);
        dispatch.Lamp(WhiteLamp, 13f, (1f, -12f), (9f, -12f), (17f, -12f), (1f, -4f), (9f, -4f), (17f, -4f))
            .Solid(-2.6f, -6.6f, -0.6f, -5.3f, 1.2f, "crate_stencil", 1.2f).Solid(8.4f, -5.6f, 11.2f, -4.4f, 1.2f, "cargo_case", 1.2f).Solid(0.6f, -11.3f, 3.4f, -10.1f, 1.2f, "cargo_case", 1.2f).Solid(12.6f, -11.6f, 15.4f, -10.4f, 1.2f, "crate_stencil", 1.2f)
            .Solid(15.6f, -2.4f, 19.8f, -0.3f, 2.4f, "crate_metal", 1.2f).Solid(18.7f, -9f, 19.9f, -4f, 2.6f, "shelf_stores", 2.6f)
            // The way out at the end, to be noticed on the way in.
            .Hang(South, ShutterX, 0.8f, 4.3f, 5.1f, "sign_exit")
            .Hang(North, 1f, 1.6f, 1.2f, 2.8f, "sign_works_dispatch").Show(1.2f, -4.2f, 6.8f, -4.08f, 0f, 0.012f, "hazard_stripes", 0.6f);
        Locker(b, Dispatch, 14.6f, -15.9f, 16f, -14.7f);
        b.Button("alarm.goods", Goods, new Vector3(-4.18f, 1.3f, -10.4f), ButtonAction.Alarm, "button_hurt");
    }

    /// <summary>A crate for a part: a floor, four corner posts, and slats with gaps between them, wide enough to look out of.</summary>
    private static void BuildCrate(LevelBuilder b)
    {
        const float half = 0.72f, slat = 0.05f;
        int at = 0;
        void Side(float x0, float y0, float z0, float x1, float y1, float z1) =>
            b.Ghost($"{Crate}{++at}", Goods, new Vector3(CrateX + x0, BeltTop + y0, CrateZ + z0), new Vector3(CrateX + x1, BeltTop + y1, CrateZ + z1), "slat_timber", 1.2f);

        Side(-half, 0f, -half, half, 0.06f, half);
        Side(-half, 1.5f, -half, half, 1.56f, half);
        foreach ((float low, float high) in ((float, float)[])[(0.08f, 0.36f), (0.44f, 0.72f), (0.8f, 1.0f), (1.2f, 1.48f)])
        {
            Side(-half, low, -half, half, high, -half + slat);
            Side(-half, low, half - slat, half, high, half);
            Side(-half, low, -half, -half + slat, high, half);
            Side(half - slat, low, -half, half, high, half);
        }

        foreach ((float x, float z) in ((float, float)[])[(-half, -half), (half - 0.08f, -half), (-half, half - 0.08f), (half - 0.08f, half - 0.08f)])
        {
            Side(x, 0f, z, x + 0.08f, 1.5f, z + 0.08f);
        }

        // Once they are out of it: the same crate with its lid off. Drawn by itself and not as part of the room, or it is seen from the
        // start, and ridden into ("there's still a crate at the end of the conveyor when you come in").
        b.Barrier(OpenCrate, Goods, new Vector3(CrateX - half, BeltTop, CrateZ - half), new Vector3(CrateX + half, BeltTop + 1f, CrateZ + half), "crate_wood", 1f);
    }

    private static void BuildMachining(LevelBuilder b, List<string> trouble)
    {
        b.Box(Machining, -20f, MachiningNorth, 20f, MachiningSouth, 0f, MachiningHigh, HallLook, room => Inside(0.6f, 4f, 0.45f, 0.5f)(room) with { LightCell = 1.5f });
        Cut(b, trouble, Goods, Machining, -12f, -16.15f, 1.4f, door: SteelDoor);
        Cut(b, trouble, Dispatch, Machining, 10f, -16.15f, 2.6f, 2.8f);

        RoomFitter hall = new(b, Machining);
        hall.Lamp(WhiteLamp * 1.05f, 20f, (-12f, -24f), (0f, -24f), (12f, -24f), (-12f, -38f), (0f, -38f), (12f, -38f), (-12f, -52f), (0f, -52f), (12f, -52f));

        // Two rows of machines, each as high as a man can't see over, with what they have cut in front of them.
        int made = 0;
        foreach (float z in (float[])[-23.5f, -31f])
        {
            foreach (float x in (float[])[-7f, 2f, 15f])
            {
                Machine(b, Machining, ++made, x, z, facesSouth: z > -28f);
            }
        }

        // Low things to get behind, between one machine and the next and all the way to the far end.
        hall.Solid(-16.2f, -27.6f, -13.4f, -26.4f, 1.15f, "crate_metal", 1.2f).Solid(7.4f, -28.2f, 10f, -27f, 1.1f, "machine_white", 1.2f).Solid(-4.4f, -37f, -1.4f, -35.8f, 1.15f, "cargo_case", 1.2f)
            .Solid(-9f, -42.6f, -6.2f, -41.4f, 1.15f, "crate_metal", 1.2f).Solid(-5.6f, -49.4f, -2.8f, -48.2f, 1.15f, "crate_stencil", 1.2f).Solid(3.6f, -56.4f, 6.8f, -55.2f, 1.1f, "machine_white", 1.2f).Solid(13f, -56.6f, 16f, -55.4f, 1.15f, "cargo_case", 1.2f).Solid(-8.8f, -56.6f, -6f, -55.4f, 1.15f, "cargo_case", 1.2f);

        // Tall shelves up the west side, which is the quiet way up the hall: a screen inside the lockers' door, and three that stand round a place to
        // listen from. Out of that one the only thing to be seen is the stand with the mirror on it, and whoever is beside it.
        hall.Solid(-17.6f, -28.2f, -16.6f, -22.6f, 2.3f, "shelf_stores", 2.3f).Solid(-16.8f, -33.4f, -12.4f, -32.4f, 2.3f, "shelf_stores", 2.3f).Solid(-11.9f, -35.2f, -10.9f, -33f, 2.3f, "shelf_stores", 2.3f).Solid(-17.4f, -37.6f, -12.6f, -36.6f, 2.3f, "shelf_stores", 2.3f);

        // Mirrors in racks, and one laid out on a stand where it is looked over.
        foreach ((float x, float z, int number) in ((float, float, int)[])[(5f, -37.4f, 1), (13f, -37.4f, 2), (5f, -50f, 3), (13f, -50f, 4)])
        {
            MirrorRack(b, Machining, number, x, z);
        }

        hall.Solid(7.6f, -44.4f, 10.4f, -42.6f, 0.86f, "machine_white", 1.4f);
        hall.Show(7.7f, -44.3f, 10.3f, -42.7f, 0.86f, 0.9f, "mirror_face", 2.6f);

        // The line starts here: parts go on to it by hand.
        LineBox(b, LineIn, Machining, MachiningNorth, -44f, 4);
        hall.Solid(-16.9f, -46.4f, -15.3f, -44.6f, 1f, "crate_metal", 1f).Solid(-19.9f, -58f, -18.9f, -54f, 2f, "shelf_stores", 2f)
            // What the parts come out of: a cabin over the near end of the belt.
            .Solid(-13.1f, -45.3f, -10.9f, -43.9f, 1.3f, "machine_white", 1.4f).Show(-12.9f, -45.34f, -11.1f, -45.3f, 0.42f, 1.1f, "belt_rubber", 1f)
            .Show(-13.3f, MachiningNorth, -13.16f, -44f, 0f, 0.014f, "hazard_stripes", 0.6f).Show(-10.84f, MachiningNorth, -10.7f, -44f, 0f, 0.014f, "hazard_stripes", 0.6f);

        // Overhead: a crane on two rails the length of the hall, and pipes along both sides.
        hall.Show(-18.4f, -59.9f, -18f, -16.4f, 9.6f, 10f, "plant_yellow", 2f).Show(18f, -59.9f, 18.4f, -16.4f, 9.6f, 10f, "plant_yellow", 2f).Show(-18.4f, -41f, 18.4f, -40f, 10f, 10.9f, "plant_yellow", 2f).Show(8.6f, -40.9f, 9.4f, -40.1f, 9.2f, 10f, "gun_black", 1f).Show(8.96f, -40.54f, 9.04f, -40.46f, 6.4f, 9.2f, "gun_steel", 1f)
            .Hang(West, -38f, 30f, 7.2f, 7.9f, "pipes", 1.6f, 0.4f).Hang(East, -30f, 24f, 7.2f, 7.9f, "pipes", 1.6f, 0.4f).Hang(North, 8f, 3.2f, 3.6f, 6.8f, "sign_works_machining").Beacon(-19.7f, 4f, -40f).Beacon(19.7f, 4f, -40f);

        // The ways across are painted on the floor.
        hall.Show(-11.2f, -43f, -11.05f, -17f, 0f, 0.012f, "runway_paint", 1f).Show(-9.95f, -43f, -9.8f, -17f, 0f, 0.012f, "runway_paint", 1f).Show(-9.8f, -46.2f, 19f, -46.05f, 0f, 0.012f, "runway_paint", 1f).Show(-9.8f, -47.4f, 19f, -47.25f, 0f, 0.012f, "runway_paint", 1f);
        b.Button("alarm.machining", Machining, new Vector3(19.97f, 1.3f, -46.6f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.machining.west", Machining, new Vector3(-19.97f, 1.3f, -33f), ButtonAction.Alarm, "button_hurt");
        Locker(b, Machining, 18.9f, -19f, 19.9f, -17f);
    }

    /// <summary>A machine that cuts metal by itself: a white cabin with a window to watch through, a desk of switches on an arm, and a lamp on top.</summary>
    private static void Machine(LevelBuilder b, string room, int number, float x, float z, bool facesSouth)
    {
        string id = $"{room}.machine.{number}";
        float front = facesSouth ? z + 1.3f : z - 1.3f, out1 = facesSouth ? 1f : -1f;
        void Skin(string part, float x0, float y0, float x1, float y1, float deep, string texture, float metres) =>
            b.Scenery($"{id}.{part}", room, new Vector3(x + x0, y0, MathF.Min(front, front + out1 * deep)), new Vector3(x + x1, y1, MathF.Max(front, front + out1 * deep)), texture, metres);

        b.Prop(id, room, new Vector3(x - 2.1f, 0f, z - 1.3f), new Vector3(x + 2.1f, 2.3f, z + 1.3f), "machine_white", 2.3f);
        Skin("window", -1.3f, 1.05f, 0.5f, 1.95f, 0.03f, "glass_dark", 1f);
        Skin("rim", -1.4f, 0.97f, 0.6f, 1.05f, 0.05f, "gun_steel", 1f);
        Skin("vent", -1.9f, 0.15f, 1.9f, 0.5f, 0.02f, "vent_grille", 0.5f);
        Skin("desk", 1f, 1.15f, 1.7f, 1.75f, 0.14f, "console", 0.7f);
        b.Scenery($"{id}.stripe", room, new Vector3(x - 2.11f, 2.06f, z - 1.31f), new Vector3(x + 2.11f, 2.2f, z + 1.31f), "cloth_teal", 1f);
        b.Scenery($"{id}.lamp", room, new Vector3(x + 1.7f, 2.3f, z - 0.05f), new Vector3(x + 1.8f, 2.7f, z + 0.05f), number % 3 == 0 ? "glass_amber" : "lamp_green_glow", 0.4f);
    }

    /// <summary>A rack of mirrors on edge, as plates are kept: too high to see over, with gaps too narrow to see through.</summary>
    private static void MirrorRack(LevelBuilder b, string room, int number, float x, float z)
    {
        string id = $"{room}.mirrors.{number}";
        b.Prop(id, room, new Vector3(x - 2f, 0.3f, z - 0.55f), new Vector3(x + 2f, 2.05f, z + 0.55f), "mirror_rack", 1.75f);
        b.Prop(id + ".foot", room, new Vector3(x - 2.1f, 0f, z - 0.62f), new Vector3(x + 2.1f, 0.3f, z + 0.62f), "machine_white", 1f);
        foreach (float side in (float[])[-2.1f, 2.02f])
        {
            b.Scenery($"{id}.end.{(side < 0f ? 'w' : 'e')}", room, new Vector3(x + side, 0.3f, z - 0.62f), new Vector3(x + side + 0.08f, 2.16f, z + 0.62f), "gun_steel", 1f);
        }
    }

    /// <summary>A stretch of the line, and what it carries.</summary>
    private static void LineBox(LevelBuilder b, string id, string room, float north, float south, int loads)
    {
        b.Belt(id, room, new Vector3(-13f, 0f, north), new Vector3(-11f, BeltTop, south), "belt_rubber", 2f);
        for (int i = 0; i < loads; i++)
        {
            float z = south - (i + 0.5f) * (south - north) / loads;
            b.Ghost($"{id}.load.{i}", room, new Vector3(-12.45f, BeltTop, z - 0.45f), new Vector3(-11.55f, BeltTop + 0.1f, z + 0.45f), i % 2 == 0 ? "mirror_face" : "gun_steel", 0.9f);
        }
    }

    private static void BuildAssembly(LevelBuilder b, List<string> trouble)
    {
        b.Box(Assembly, -24f, AssemblyNorth, 24f, AssemblySouth, 0f, AssemblyHigh, HallLook, room => Inside(0.58f, 4f, 0.3f, 0.6f)(room) with { LightCell = 1.5f });
        b.Box(Office, -9f, AssemblyNorth - 10f, 9f, AssemblyNorth, OfficeY, OfficeTop, OfficeLook, Inside(0.46f));
        b.Link(Assembly, Office);
        b.Link(Tunnel, Assembly);
        Cut(b, trouble, Assembly, Spine, InnerDoors[0].X, InnerDoors[0].Y, 1.2f, door: InnerDoor);
        Cut(b, trouble, Assembly, Stores, InnerDoors[1].X, InnerDoors[1].Y, 1.2f, door: InnerDoor);
        Cut(b, trouble, Assembly, Clean, InnerDoors[2].X, InnerDoors[2].Y, 1.2f, door: HeldInnerDoor);

        RoomFitter hall = new(b, Assembly);
        hall.Lamp(WhiteLamp * 1.05f, 22f, (-15f, -84f), (0f, -84f), (15f, -84f), (-17f, -98f), (17f, -98f), (-15f, -113f), (0f, -113f), (15f, -113f));

        // The office over the end of the hall: a pane the whole height of it, and the frame round the pane.
        b.Glass("office.pane", Assembly, new Vector3(-9f, OfficeY, AssemblyNorth + 0.02f), new Vector3(9f, OfficeTop, AssemblyNorth + 0.06f));
        foreach (float x in (float[])[-9f, -4.5f, 4.4f, 8.9f])
        {
            b.Scenery($"office.post.{x:0.0}", Assembly, new Vector3(x, OfficeY - 0.2f, AssemblyNorth), new Vector3(x + 0.1f, OfficeTop + 0.2f, AssemblyNorth + 0.14f), "gun_steel", 1f);
        }

        b.Scenery("office.sill", Assembly, new Vector3(-9.3f, OfficeY - 0.5f, AssemblyNorth), new Vector3(9.3f, OfficeY, AssemblyNorth + 0.3f), "machine_white", 1f);
        b.Scenery("office.head", Assembly, new Vector3(-9.3f, OfficeTop, AssemblyNorth), new Vector3(9.3f, OfficeTop + 0.4f, AssemblyNorth + 0.3f), "machine_white", 1f);
        new RoomFitter(b, Office).Lamp(SoftLamp, 9f, (-5f, -124f), (5f, -124f)).Solid(-2.4f, -126.4f, 2.4f, -125f, 0.78f, "wood_polished", 1.4f).Show(-0.5f, -125.9f, 0f, -125.5f, 0.78f, 0.88f, "meridian_phone", 0.5f).Solid(-5.9f, -129.9f, -3f, -129.3f, 2.1f, "filing_cabinet", 2.1f).Hang(West, -128f, 1f, 0f, 2.1f, "door_side").Hang(North, 2f, 5f, 1f, 2.8f, "blueprint", 2.6f);

        BuildRing(b);

        // What is made here waits to go together: benches, racks, and cases to get behind, down both sides and along the near end.
        hall.Solid(-20.4f, -82.4f, -17.4f, -81.2f, 1.15f, "cargo_case", 1.2f).Solid(-14.6f, -87.6f, -11.6f, -86.4f, 1.15f, "crate_metal", 1.2f).Solid(-5.4f, -85f, -2.4f, -83.8f, 1.15f, "crate_stencil", 1.2f).Solid(4f, -87.4f, 7f, -86.2f, 1.15f, "cargo_case", 1.2f).Solid(10.4f, -82.6f, 13.4f, -81.4f, 1.15f, "crate_metal", 1.2f)
            .Solid(15.6f, -87f, 21f, -85.8f, 1.15f, "crate_stencil", 1.2f).Solid(-21f, -95f, -19.8f, -92f, 1.15f, "crate_metal", 1.2f).Solid(19.8f, -94.6f, 21f, -91.6f, 1.15f, "cargo_case", 1.2f).Solid(-16.6f, -109.2f, -13.6f, -108f, 1.15f, "crate_stencil", 1.2f).Solid(13f, -109.4f, 16f, -108.2f, 1.15f, "crate_metal", 1.2f)
            .Solid(-3f, -113.4f, 3f, -112.2f, 1.1f, "machine_white", 1.2f).Solid(-23.9f, -118.6f, -22.7f, -112f, 2.2f, "shelf_stores", 2.2f).Solid(22.7f, -118.6f, 23.9f, -112f, 2.2f, "shelf_stores", 2.2f);
        // And two places to listen from, one each side: open to the glass, and to nobody who walks round the ring.
        hall.Solid(14.6f, -86.9f, 15.6f, -81.9f, 2.3f, "shelf_stores", 2.3f).Solid(-10.4f, -90f, -9.4f, -85f, 2.3f, "shelf_stores", 2.3f);
        MirrorRack(b, Assembly, 1, -14f, -98f);
        MirrorRack(b, Assembly, 2, 14f, -98f);
        LineBox(b, LineOut, Assembly, -82f, AssemblySouth, 2);

        // And what they go under at this end: a plate no higher than an ankle. It was a hood as high as a crouching rider's eyes, and they went
        // through the inside of it ("there's a box at the end that I clash with when reaching the conveyor end").
        b.Ghost("line.hood", Assembly, new Vector3(-13.02f, BeltTop, -82.1f), new Vector3(-10.98f, BeltTop + 0.13f, -80.9f), "metal_panel", 1f);
        b.Pad("line.look.s", Machining, new Vector3(-10.2f, 0f, -59f), FaceWest);
        b.Pad("line.look.n", Assembly, new Vector3(-10.2f, 0f, -77f), FaceWest);
        hall.Solid(-13.2f, -83.6f, -10.8f, -82.2f, 0.34f, "machine_white", 1.2f)
            .Hang(South, 4f, 3.2f, 3.6f, 6.8f, "sign_works_assembly").Hang(West, -106f, 20f, 8f, 8.7f, "pipes", 1.6f, 0.4f).Hang(East, -106f, 20f, 8f, 8.7f, "pipes", 1.6f, 0.4f).Beacon(-23.7f, 4f, -104f).Beacon(23.7f, 4f, -104f)
            .Show(-9.6f, -106f, 9.6f, -105.85f, 0f, 0.012f, "hazard_stripes", 0.6f).Show(-9.6f, -90.15f, 9.6f, -90f, 0f, 0.012f, "hazard_stripes", 0.6f).Show(-9.6f, -106f, -9.45f, -90f, 0f, 0.012f, "hazard_stripes", 0.6f).Show(9.45f, -106f, 9.6f, -90f, 0f, 0.012f, "hazard_stripes", 0.6f);

        // Two skylights, which is where the ropes come in later.
        hall.Show(-13.5f, -93.5f, -10.5f, -90.5f, AssemblyHigh - 0.06f, AssemblyHigh - 0.01f, "window_day_glow", 3f).Show(10.5f, -93.5f, 13.5f, -90.5f, AssemblyHigh - 0.06f, AssemblyHigh - 0.01f, "window_day_glow", 3f);
        new RoomFitter(b, Machining, "sky.").Show(-3f, -41f, 0f, -38f, MachiningHigh - 0.06f, MachiningHigh - 0.01f, "window_day_glow", 3f).Show(9f, -35f, 12f, -32f, MachiningHigh - 0.06f, MachiningHigh - 0.01f, "window_day_glow", 3f);
        b.Button("alarm.assembly", Assembly, new Vector3(23.97f, 1.3f, -82f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.assembly.west", Assembly, new Vector3(-23.97f, 1.3f, -104f), ButtonAction.Alarm, "button_hurt");
        Locker(b, Assembly, 22.6f, -79f, 23.9f, -76.6f);
    }

    /// <summary>
    /// What it is all for, in the middle of the hall and never named: a ring eight metres across, stood on edge in a cradle, each of its faces a
    /// mirror, and the top half of it still under a sheet.
    /// </summary>
    private static void BuildRing(LevelBuilder b)
    {
        const int faces = 20;
        const float outer = 4.2f, inner = 3.2f, up = 5f, half = 0.9f, z = -98f;
        for (int i = 0; i < faces; i++)
        {
            float a = MathF.Tau * i / faces, c = MathF.Tau * (i + 1) / faces, middle = (a + c) / 2f;
            Vector3 At(float angle, float reach, float along) => new(MathF.Sin(angle) * reach, up + MathF.Cos(angle) * reach, z + along);
            Vector3 outward = new(MathF.Sin(middle), MathF.Cos(middle), 0f);
            bool covered = MathF.Cos(middle) > 0.15f;
            string rim = covered ? "cloth_white" : "gun_steel";
            void Face(string part, Vector3 facing, string texture, params Vector3[] corners) => b.Panel(new PanelDef($"ring.{part}.{i}", Assembly, corners, facing, texture, 1.3f));

            Face("out", outward, rim, At(a, outer, -half), At(c, outer, -half), At(c, outer, half), At(a, outer, half));
            Face("in", -outward, covered ? "cloth_white" : "mirror_face", At(a, inner, -half), At(c, inner, -half), At(c, inner, half), At(a, inner, half));
            Face("north", -Vector3.UnitZ, rim, At(a, inner, -half), At(c, inner, -half), At(c, outer, -half), At(a, outer, -half));
            Face("south", Vector3.UnitZ, rim, At(a, inner, half), At(c, inner, half), At(c, outer, half), At(a, outer, half));
        }

        // The cradle is solid, and low enough to hear over the top of.
        RoomFitter cradle = new(b, Assembly, "cradle.");
        cradle.Solid(-4.6f, -99.4f, -2.2f, -96.6f, 1.5f, "plant_yellow", 1.5f).Solid(2.2f, -99.4f, 4.6f, -96.6f, 1.5f, "plant_yellow", 1.5f).Solid(-2.2f, -98.7f, 2.2f, -97.3f, 0.75f, "machine_white", 1.2f)
            .Show(-5.2f, -98.3f, -4.6f, -97.7f, 0f, 4.4f, "gun_steel", 1f).Show(4.6f, -98.3f, 5.2f, -97.7f, 0f, 4.4f, "gun_steel", 1f);
    }
}
