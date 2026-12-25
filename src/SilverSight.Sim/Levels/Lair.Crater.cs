using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Beyond the red door: the platform, the car that crosses the crater with Corvane's alongside, and at
// the far side Varrick's dining room with its two galleries, and the lift.
//
// The car does not move. It stands between the platform (west of it) and the dining room's landing
// (east of it), with a door at each end and windows down both sides; the crater is what is seen from
// the windows, and for the length of the ride it goes by (PassingDef; GameSim.Ride.cs). The rock the
// car leaves is scenery that goes by with the rest and comes round, at the end, as the rock it arrives at.
public static partial class Lair
{
    /// <summary>The platform, the car, the car alongside, and the landing at the far side.</summary>
    public const string RidePlatform = "ride.platform", RideCar = "ride.car", RideOther = "ride.other", RideArrive = "ride.arrive";

    /// <summary>The dining room, the galleries over its two sides, the aisles under them, and the lift.</summary>
    public const string Dining = "dining", GalleryNorth = "gallery.n", GallerySouth = "gallery.s", AisleNorth = "under.n", AisleSouth = "under.s", Lift = "lift";

    /// <summary>
    /// Where each gallery is cut into its five lengths, west to east. The first, third and fifth are open
    /// to the room over a balustrade; under the second and fourth are the arches into the aisle.
    /// </summary>
    public static IReadOnlyList<float> GalleryCuts { get; } = [StairX1, 267.1f, 270.1f, 274.1f, 277.1f, DiningX1];

    /// <summary>The id of one length of a gallery, 0 at its west end.</summary>
    public static string GalleryPart(string gallery, int part) => $"{gallery}.{part + 1}";

    /// <summary>The car's two doors and the lift's, as points in plan on their doorways.</summary>
    public static readonly Vector2 CarDoorIn = new(240.3f, 9f), CarDoorOut = new(249.3f, 9f), LiftDoor = new(284.3f, 8f);

    /// <summary>How long the ride lasts, how long it takes to get up to speed, and how fast the crater goes by at full speed.</summary>
    public const float RideSeconds = 36f, RideRampSeconds = 4f, RideSpeed = 20f;

    /// <summary>How far the car is carried: the crater's width.</summary>
    public const float CraterMetres = RideSpeed * (RideSeconds - RideRampSeconds);

    /// <summary>
    /// The stretch the crater's scenery comes round in: longer than the ride by the nine metres that put
    /// the rock face the car left behind it (in the gap between the platform and the car) in front of it
    /// at the end (in the gap between the car and the landing).
    /// </summary>
    /// <remarks>
    /// R36: nothing in the crater comes round any more. The whole of it is laid out once, from the rock
    /// the cars leave to the rock they arrive at, rim and all, and slides by as one piece
    /// (<see cref="RockAheadMetres"/>); the stretch below is only long enough that none of it ever
    /// reaches an end. (Gavin: "the larger scenery pieces didn't move in Lair, so the illusion of
    /// movement didn't quite work from the sides". The rim stood still, and a rim that came round popped.)
    /// </remarks>
    public const float PassingFrom = -900f, PassingSpan = 2600f;

    /// <summary>
    /// How far the gap ahead of the car (before the landing) is from the gap behind it (after the
    /// platform): the rock face the cars leave stands in the one, the face they arrive at ends in the other.
    /// </summary>
    public const float RockComesRound = 9f;

    /// <summary>How far ahead of the rock face the cars leave the face they arrive at starts, in metres: the crater's width and the car's length.</summary>
    public const float RockAheadMetres = CraterMetres + RockComesRound;

    /// <summary>The platform Corvane's car comes in at, beside the landing and railed off from it; and his way from it into the dining room, as a point in plan on its doorway.</summary>
    public const string RideHis = "ride.his";

    /// <inheritdoc cref="RideHis"/>
    public static readonly Vector2 HisCarDoor = new(249.3f, HisCarDoorZ), HisDoor = new(256.15f, 13.35f);

    private const float HisCarDoorZ = 14f;

    /// <summary>How the crater's passing scenery is lit: by the lake under it. (The usual is a night sky's blue.)</summary>
    public static readonly Vector3 CraterLight = new(0.46f, 0.2f, 0.11f);

    /// <summary>The height of the lava lake at the bottom of the crater.</summary>
    public const float LakeY = -34f;

    /// <summary>
    /// The sill and head of the cars' windows, and where one starts and ends along the car: one long
    /// window down each side (R34; they were three small ones a side, and nothing could be made out).
    /// </summary>
    public const float WindowSill = 0.9f, WindowHead = 2.25f, WindowX0 = 241.2f, WindowX1 = 248.4f;

    /// <summary>Where the slim posts stand in each long window, along the car.</summary>
    public static IReadOnlyList<float> WindowPosts { get; } = [243.6f, 246f];

    /// <summary>How far apart the two cars run, side to side, in metres: near enough to see a man's face.</summary>
    public const float CarGap = 1.4f;

    /// <summary>Where Corvane stands in his car on the ride, in plan: at his glass, opposite the middle of yours.</summary>
    public static readonly Vector2 CorvaneRidesAt = new(244.8f, OtherZ0 + 0.5f);

    private const float CarX0 = 240.6f, CarX1 = 249f, CarZ0 = 7.2f, CarZ1 = 10.8f, OtherZ0 = CarZ1 + CarGap, OtherZ1 = OtherZ0 + 3.6f, CarHead = 2.6f, SillDepth = 0.15f;
    private const float DiningX0 = 256.3f, DiningX1 = 284f, DiningZ0 = 1.5f, DiningZ1 = 14.5f, DiningHead = 7.2f, StripDepth = 3.5f, StairX0 = 258f, StairX1 = 263.1f, StairWidth = 2f;

    private static readonly RoomLook Station = new("marble_wall", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook CarLook = new("carriage_panel", "carpet_grey", "carriage_panel");
    private static readonly RoomLook OtherLook = new("lair_wall", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Air = new("gun_steel", "gun_steel", "gun_steel");
    private static readonly RoomLook GapLook = new("crater_wall", "lava", "crater_wall");
    private static readonly RoomLook DiningLook = new("wall_damask", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook AisleLook = new("wall_panelled", "parquet", "wood_dark");
    private static readonly RoomLook GalleryLook = new("wall_damask", "parquet", "ceiling_plaster");
    private static readonly RoomLook MarbleFrame = new("door_frame", "floor_marble", "door_frame");

    // The sky over the crater is night, cold and dark, so that the rim stands against it; the haze in the
    // crater itself is the lake's red. (R34: both were the same red, and the rim was lost in the sky.)
    private static readonly Vector3 CraterZenith = new(0.015f, 0.02f, 0.05f), CraterSky = new(0.07f, 0.06f, 0.11f), CraterHaze = new(0.42f, 0.14f, 0.05f);
    private static readonly FogDef CraterFog = new(CraterHaze, 110f, 620f);

    /// <summary>A height no pane of glass is drawn at: for the far side of an opening that has its glass already.</summary>
    private const float NoPane = 0.001f;
    private static readonly Vector3 Chandelier = new(1.3f, 1.1f, 0.78f);

    private static readonly DoorDef CarIn = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.7f, HoldSeconds: 2.5f);
    private static readonly DoorDef CarOut = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.7f, HoldSeconds: 0f, Locked: true);
    private static readonly DoorDef LiftDoors = new(DoorKind.Slide, "lift_door", OpenSeconds: 0.9f, HoldSeconds: 0f, Locked: true);

    /// <summary>The station and the dining room's landing: marble, and brighter than anything before them.</summary>
    private static RoomDef InStation(RoomDef room) => room with { Ambient = new Vector3(0.2f, 0.19f, 0.17f), Fog = Indoors, TextureMetres = 3f, Hum = 0.2f };

    /// <summary>Inside a car: its own lamps, and the crater's red through the glass.</summary>
    private static RoomDef InCar(RoomDef room) => room with
    {
        Ambient = new Vector3(0.2f, 0.15f, 0.12f), Fog = CraterFog, TextureMetres = CarHead, Hum = 0.6f,
        RailTexture = "car_glass", RailHeight = WindowHead - WindowSill,
    };

    /// <summary>Inside his car: every lamp lit, pale walls, so that a man in a dark suit stands out against them from across the gap.</summary>
    private static RoomDef InOtherCar(RoomDef room) => room with
    {
        Ambient = new Vector3(0.62f, 0.56f, 0.46f), Fog = CraterFog, TextureMetres = CarHead, RailHeight = NoPane,
    };

    /// <summary>The open crater outside a window: no roof, nothing to stand on.</summary>
    private static RoomDef Outside(RoomDef room) => room with
    {
        OpenSky = true, Ambient = new Vector3(0.4f, 0.16f, 0.08f), Fog = CraterFog, LightCell = 2f, RailHeight = NoPane,
    };

    /// <summary>Varrick's own rooms: chandeliers, and no expense.</summary>
    private static RoomDef InDining(RoomDef room) => room with { Ambient = new Vector3(0.19f, 0.16f, 0.13f), Fog = Indoors, LightCell = 2f, TextureMetres = 3.5f, Echo = 0.7f };

    private static void BuildCrater(LevelBuilder b)
    {
        string platform = RidePlatform;
        b.Lamp("ride.platform.lamp.w", platform, new Vector3(233.5f, 3.85f, 9f), Chandelier, 10f);
        b.Lamp("ride.platform.lamp.e", platform, new Vector3(237.6f, 3.85f, 9f), Chandelier, 10f);

        // The two cars. Yours has a door at each end; his has none you will ever use.
        string car = b.Box(RideCar, CarX0, CarZ0, CarX1, CarZ1, FloorY, CarHead, CarLook, InCar);
        string other = b.Box(RideOther, CarX0, OtherZ0, CarX1, OtherZ1, FloorY, CarHead, OtherLook, InOtherCar);
        b.Doorway(platform, car, CarDoorIn, 1.6f, 2.2f, Frame, CarIn);
        string arrive = b.Box(RideArrive, 249.6f, 4.3f, 256f, OtherZ0, FloorY, 4f, Station, InStation);
        b.Doorway(car, arrive, CarDoorOut, 1.6f, 2.2f, Frame, CarOut);

        // His platform (R36): his car has a door at its far end onto a platform of its own beside the
        // landing, with a rail between the two and its own way into the corner of the dining room. He
        // gets out as the cars come in and is seen to walk in ahead of you. (He used to be gone from
        // his car and there on a gallery.)
        string his = b.Box(RideHis, 249.6f, OtherZ0, 256f, OtherZ1, FloorY, 4f, Station, InStation);
        b.Link(arrive, his, fence: true);
        b.Doorway(other, his, HisCarDoor, 1.4f, 2.2f, Frame, CarIn);
        b.Lamp("ride.his.lamp", his, new Vector3(252.8f, 3.85f, OtherZ0 + 1.8f), Chandelier, 9f);
        b.Lamp("ride.car.lamp", car, new Vector3(244.8f, CarHead - 0.12f, 9f), new Vector3(1.05f, 0.9f, 0.7f), 7f);
        b.Lamp("ride.other.lamp.w", other, new Vector3(242.8f, CarHead - 0.12f, OtherZ0 + 1.6f), new Vector3(1.5f, 1.35f, 1.1f), 7f);
        b.Lamp("ride.other.lamp.e", other, new Vector3(246.8f, CarHead - 0.12f, OtherZ0 + 1.6f), new Vector3(1.5f, 1.35f, 1.1f), 7f);
        b.Lamp("ride.arrive.lamp", arrive, new Vector3(252.8f, 3.85f, 9f), Chandelier, 10f);

        // One long window down each side of each car. Outside yours is a steel sill a hand deep, and
        // beyond the sill nothing: the lake is thirty metres down. (The sill is a room, because a
        // window's foot is the higher of the two floors it joins; the air beyond it is a room whose
        // floor is the lake's own.) Only your car draws glass: looking through four panes at a man
        // was the muddle.
        string north = b.Box("ride.air.n", WindowX0, CarZ0 - SillDepth, WindowX1, CarZ0, WindowSill, WindowSill, Air, Outside);
        b.Link(car, north, fence: true, head: WindowHead);
        string near = b.Box("ride.air.s", WindowX0, CarZ1, WindowX1, CarZ1 + SillDepth, WindowSill, WindowSill, Air, Outside);
        string gap = b.Box("ride.gap", WindowX0, CarZ1 + SillDepth, WindowX1, OtherZ0 - SillDepth, LakeY - 0.06f, LakeY - 0.06f, GapLook, room => Outside(room) with
        {
            Ambient = new Vector3(1.2f, 1.05f, 0.95f), TextureMetres = 12f, FloorFlow = new Vector2(0.5f, 0.2f),
        });
        string far = b.Box("ride.air.o", WindowX0, OtherZ0 - SillDepth, WindowX1, OtherZ0, WindowSill, WindowSill, Air, Outside);
        b.Link(car, near, fence: true, head: WindowHead);
        b.Link(near, gap, fence: true, head: WindowHead);
        b.Link(gap, far, fence: true, head: WindowHead);
        b.Link(far, other, fence: true, head: WindowHead);

        // His glass is not yours: it stops a round. (Nothing on the ride can be settled with a gun.)
        b.Prop("ride.other.pane", other, new Vector3(WindowX0, WindowSill, OtherZ0), new Vector3(WindowX1, WindowHead, OtherZ0 + 0.05f), "armoured_glass", WindowHead - WindowSill);

        // The posts in your own windows, and the brass rail along each sill.
        for (int i = 0; i < WindowPosts.Count; i++)
        {
            float x = WindowPosts[i];
            b.Prop($"ride.car.post.n.{i + 1}", car, new Vector3(x - 0.05f, WindowSill, CarZ0), new Vector3(x + 0.05f, WindowHead, CarZ0 + 0.08f), "gun_steel", 1f);
            b.Prop($"ride.car.post.s.{i + 1}", car, new Vector3(x - 0.05f, WindowSill, CarZ1 - 0.08f), new Vector3(x + 0.05f, WindowHead, CarZ1), "gun_steel", 1f);
        }

        BuildCraterScenery(b, north, other);
        BuildDiningRoom(b, arrive);
    }

    /// <summary>
    /// What is seen from the car: his car's outside, the beams both ride on, the rock the line leaves and
    /// arrives at, the crater's far walls, and the spires that stand out of the lake and go by.
    /// </summary>
    private static void BuildCraterScenery(LevelBuilder b, string air, string other)
    {
        // His car from outside: the side towards you, with its windows left open in it, its roof, its floor.
        const float skin = 0.06f;
        float z = OtherZ0 - skin;
        b.Scenery("ride.other.skin.low", other, new Vector3(CarX0, -0.5f, z), new Vector3(CarX1, WindowSill, OtherZ0), "lair_car", CarHead + 0.7f);
        b.Scenery("ride.other.skin.high", other, new Vector3(CarX0, WindowHead, z), new Vector3(CarX1, CarHead + 0.2f, OtherZ0), "lair_car", CarHead + 0.7f);
        b.Scenery("ride.other.skin.pier.w", other, new Vector3(CarX0, WindowSill, z), new Vector3(WindowX0, WindowHead, OtherZ0), "lair_car", CarHead + 0.7f);
        b.Scenery("ride.other.skin.pier.e", other, new Vector3(WindowX1, WindowSill, z), new Vector3(CarX1, WindowHead, OtherZ0), "lair_car", CarHead + 0.7f);
        b.Scenery("ride.other.roof", other, new Vector3(CarX0 - 0.1f, CarHead, OtherZ0 - 0.1f), new Vector3(CarX1 + 0.1f, CarHead + 0.2f, OtherZ1 + 0.1f), "hull_plate", 2f);
        b.Scenery("ride.other.under", other, new Vector3(CarX0, -0.5f, OtherZ0), new Vector3(CarX1, 0f, OtherZ1), "hull_plate", 2f);

        // The two beams, the same all the way across, so they need not move.
        float farBeam = (OtherZ0 + OtherZ1) / 2f;
        b.Scenery("crater.beam.near", air, new Vector3(PassingFrom - 200f, -1.1f, 8.4f), new Vector3(PassingFrom + PassingSpan + 200f, -0.5f, 9.6f), "monorail_beam", 2f);
        b.Scenery("crater.beam.far", air, new Vector3(PassingFrom - 200f, -1.1f, farBeam - 0.6f), new Vector3(PassingFrom + PassingSpan + 200f, -0.5f, farBeam + 0.6f), "monorail_beam", 2f);

        // The rock the cars come out of: a face all round the two beams' mouth, standing in the gap
        // between the platform and the car so that it is inside no room. It goes by with the crater, and
        // has come round to stand in the gap ahead of the car by the time it stops. (Everything out
        // here is drawn whenever the sky is in view, wherever it is: nothing may lie inside a room.)
        // (R36: there are two of them now, the one left and the one arrived at, a crater apart; the one
        // used to come round, and popped into the haze ahead as it did.)
        const float rockX0 = 240.15f, rockX1 = 240.45f, top = 70f;
        const float darkX0 = 240.03f, darkX1 = 240.12f, doorZ0 = 8.2f, doorZ1 = 9.8f, doorHead = 2.2f, hisZ0 = HisCarDoorZ - 0.7f, hisZ1 = HisCarDoorZ + 0.7f;
        foreach ((string end, float by) in new[] { (string.Empty, 0f), (".ahead", RockAheadMetres) })
        {
            b.Passing($"crater.rock.north{end}", air, new Vector3(rockX0 + by, LakeY, -90f), new Vector3(rockX1 + by, top, CarZ0 - 1.4f), "crater_wall", 18f);
            b.Passing($"crater.rock.south{end}", air, new Vector3(rockX0 + by, LakeY, OtherZ1 + 0.6f), new Vector3(rockX1 + by, top, 110f), "crater_wall", 18f);
            b.Passing($"crater.rock.over{end}", air, new Vector3(rockX0 + by, CarHead + 0.6f, CarZ0 - 1.4f), new Vector3(rockX1 + by, top, OtherZ1 + 0.6f), "crater_wall", 18f);
            b.Passing($"crater.rock.under{end}", air, new Vector3(rockX0 + by, LakeY, CarZ0 - 1.4f), new Vector3(rockX1 + by, -1.2f, OtherZ1 + 0.6f), "crater_wall", 18f);

            // And the dark of the mouth itself, behind that face: all of it but the cars' own doorways,
            // which are rooms. (Without it the mouth showed the sky's red through the mountain.) His
            // car has a door only at the end it arrives by.
            bool his = by > 0f;
            b.Passing($"crater.mouth.north{end}", air, new Vector3(darkX0 + by, -1.2f, CarZ0 - 1.4f), new Vector3(darkX1 + by, CarHead + 0.6f, doorZ0), "gun_black", 2f);
            b.Passing($"crater.mouth.south{end}", air, new Vector3(darkX0 + by, -1.2f, doorZ1), new Vector3(darkX1 + by, CarHead + 0.6f, his ? hisZ0 : OtherZ1 + 0.6f), "gun_black", 2f);
            b.Passing($"crater.mouth.over{end}", air, new Vector3(darkX0 + by, doorHead, doorZ0), new Vector3(darkX1 + by, CarHead + 0.6f, doorZ1), "gun_black", 2f);
            b.Passing($"crater.mouth.under{end}", air, new Vector3(darkX0 + by, -1.2f, doorZ0), new Vector3(darkX1 + by, FloorY, doorZ1), "gun_black", 2f);
            if (his)
            {
                b.Passing("crater.mouth.his.south", air, new Vector3(darkX0 + by, -1.2f, hisZ1), new Vector3(darkX1 + by, CarHead + 0.6f, OtherZ1 + 0.6f), "gun_black", 2f);
                b.Passing("crater.mouth.his.over", air, new Vector3(darkX0 + by, doorHead, hisZ0), new Vector3(darkX1 + by, CarHead + 0.6f, hisZ1), "gun_black", 2f);
                b.Passing("crater.mouth.his.under", air, new Vector3(darkX0 + by, -1.2f, hisZ0), new Vector3(darkX1 + by, FloorY, hisZ1), "gun_black", 2f);
            }
        }

        BuildRim(b, air);

        // What goes by: pylons under the far beam, rocks standing out of the lake, gantries with lamps on.
        for (int i = 0; i < 16; i++)
        {
            float x = 262f + i * 40f;
            b.Passing($"crater.pylon.{i + 1}", air, new Vector3(x, LakeY, farBeam - 0.5f), new Vector3(x + 1.6f, -1.1f, farBeam + 0.5f), "monorail_beam", 3f);
            b.Passing($"crater.pylon.arm.{i + 1}", air, new Vector3(x - 0.4f, -1.9f, 8.2f), new Vector3(x + 2f, -1.1f, farBeam + 0.8f), "hull_plate", 2f);
        }

        for (int i = 0; i < 22; i++)
        {
            // Rocks in the lake, seen from above as islands of black in it: most stay below the cars,
            // so the lake, the rim and the sky are never shut out; one in five stands up past them.
            bool northSide = i % 2 == 0, tall = i % 5 == 2;
            float x = 268f + i * 28.6f + Chance(i, 1) * 14f, away = SpireKeepsOff + Chance(i, 2) * (i % 3 == 0 ? 20f : 90f);
            float width = 4f + Chance(i, 3) * 12f, height = tall ? 40f + Chance(i, 4) * 22f : 6f + Chance(i, 4) * 20f;
            float near = northSide ? CarZ0 - away : OtherZ1 + away;
            b.Passing($"crater.spire.{i + 1}", air, new Vector3(x, LakeY, northSide ? near - width : near), new Vector3(x + width, LakeY + height, northSide ? near : near + width), "lava_rock", 6f, Chance(i, 5) * 40f - 20f);
        }

        for (int i = 0; i < 6; i++)
        {
            // Lamps on masts beside the near beam: red, and by you in a blink.
            float x = 300f + i * 104f;
            b.Passing($"crater.mast.{i + 1}", air, new Vector3(x, -1.1f, 5.2f), new Vector3(x + 0.25f, 3.4f, 5.45f), "gun_steel", 1f);
            b.Passing($"crater.mast.lamp.{i + 1}", air, new Vector3(x - 0.15f, 3.4f, 5.05f), new Vector3(x + 0.4f, 3.9f, 5.6f), "lamp_red_glow", 0.5f);
        }
    }

    /// <summary>
    /// The dining room: a long room laid for twelve, an aisle down each side under a gallery, a stair up
    /// to each gallery at the end you come in by, and the lift in the far wall.
    /// </summary>
    private static void BuildDiningRoom(LevelBuilder b, string arrive)
    {
        string dining = b.Box(Dining, DiningX0, DiningZ0, DiningX1, DiningZ1, FloorY, DiningHead, DiningLook, InDining);
        b.Doorway(arrive, dining, new Vector2(256.15f, 9f), 2.6f, 2.9f, MarbleFrame);
        b.Doorway(RideHis, dining, HisDoor, 1.5f, 2.4f, MarbleFrame);

        foreach ((string side, float z0, string gallery, string aisle) in new[] { ("n", DiningZ0 - StripDepth, GalleryNorth, AisleNorth), ("s", DiningZ1, GallerySouth, AisleSouth) })
        {
            float z1 = z0 + StripDepth, middle = (z0 + z1) / 2f;
            bool north = side == "n";

            // The foot of the stair, open to the room; the flight; and the gallery it comes up into.
            string foot = b.Box($"stair.{side}.foot", DiningX0, z0, StairX0, z1, FloorY, DiningHead, AisleLook, InDining);
            b.Link(dining, foot);

            // The flight keeps to the outer wall, with solid between it and the room: a man coming down
            // and turning for the room cannot cut the corner back onto the bottom step.
            float flightZ = north ? z0 : z1 - StairWidth;
            IReadOnlyList<string> up = b.Steps($"stair.{side}", new Vector2(StairX0, flightZ), Vector2.UnitX, Vector2.UnitY, width: StairWidth, count: 17, tread: 0.3f, baseY: FloorY, rise: 0.2f, ceilingY: DiningHead, AisleLook, InDining);
            b.Link(foot, up[0]);

            // The gallery, in five lengths: the first, third and fifth are boxes that look down into the
            // room over a balustrade; the second and fourth are walled, over the arches below. (An edge
            // of a room holds one opening at any place along it, whatever its height: so the boxes above
            // and the arches below take turns along the wall.)
            string before = up[^1];
            for (int i = 0; i + 1 < GalleryCuts.Count; i++)
            {
                // A walled length is only a passage along the outer wall: whoever goes from box to box
                // goes along the back of the gallery, and not along its front in view of the room (R34).
                bool box = i % 2 == 0;
                float partZ0 = box || north ? z0 : z1 - GalleryPassage, partZ1 = box || !north ? z1 : z0 + GalleryPassage;
                string length = b.Box(GalleryPart(gallery, i), GalleryCuts[i], partZ0, GalleryCuts[i + 1], partZ1, GalleryY, DiningHead, GalleryLook, room => InDining(room) with { RailHeight = NoPane });
                b.Link(before, length);
                if (i % 2 == 0)
                {
                    b.Link(length, dining, fence: true);
                    b.Lamp($"gallery.{side}.lamp.{i + 1}", length, new Vector3((GalleryCuts[i] + GalleryCuts[i + 1]) / 2f, DiningHead - 0.15f, middle), Chandelier * 0.7f, 8f);

                    // A box's front is a marble balustrade, solid: a man stood back from it is not seen
                    // from the floor at all, and a man at it shows from the chest up (R34: it was a wire
                    // rail, and Corvane was in plain view the whole length of both galleries).
                    float front = north ? z1 - BalustradeDepth : z0;
                    b.Prop($"gallery.{side}.balustrade.{i + 1}", length, new Vector3(GalleryCuts[i], GalleryY, front), new Vector3(GalleryCuts[i + 1], GalleryY + BalustradeHeight, front + BalustradeDepth), "marble_wall", 2f);
                }

                before = length;
            }

            string galleryEnd = before;

            // The aisle under it: a panelled passage behind the wall, with an arch into the room under
            // each walled length of the gallery.
            string under = north
                ? b.Box(aisle, StairX1, z0, DiningX1, z1 - Wall, FloorY, GalleryY - 0.3f, AisleLook, InDining)
                : b.Box(aisle, StairX1, z0 + Wall, DiningX1, z1, FloorY, GalleryY - 0.3f, AisleLook, InDining);
            float archZ = north ? z1 - Wall / 2f : z0 + Wall / 2f;
            b.Doorway(dining, under, new Vector2((GalleryCuts[1] + GalleryCuts[2]) / 2f, archZ), 2.6f, 2.8f, MarbleFrame);
            b.Doorway(under, dining, new Vector2((GalleryCuts[3] + GalleryCuts[4]) / 2f, archZ), 2.6f, 2.8f, MarbleFrame);
            b.Lamp($"under.{side}.lamp.w", under, new Vector3(268.6f, GalleryY - 0.45f, middle), Chandelier * 0.5f, 6f);
            b.Lamp($"under.{side}.lamp.e", under, new Vector3(279f, GalleryY - 0.45f, middle), Chandelier * 0.5f, 6f);
            b.Lamp($"stair.{side}.lamp", up[8], new Vector3(260.55f, DiningHead - 0.15f, flightZ + StairWidth / 2f), Chandelier * 0.6f, 8f);
            BuildServiceWay(b, side, north, under, galleryEnd);
        }

        // The servants' passage round behind the lift joins the two sides.
        BuildServiceBack(b);

        b.Lamp("dining.lamp.w", dining, new Vector3(262f, DiningHead - 0.15f, 8f), Chandelier * 1.2f, 14f);
        b.Lamp("dining.lamp.m", dining, new Vector3(270f, DiningHead - 0.15f, 8f), Chandelier * 1.2f, 14f);
        b.Lamp("dining.lamp.e", dining, new Vector3(278f, DiningHead - 0.15f, 8f), Chandelier * 1.2f, 14f);

        // The lift: shut until Corvane is beaten.
        string lift = b.Box(Lift, DiningX1 + GateWall, 6f, 288f, 10f, FloorY, 2.8f, Steel, InBase);
        b.Doorway(dining, lift, LiftDoor, 1.8f, 2.3f, MarbleFrame, LiftDoors);
        b.Lamp("lift.lamp", lift, new Vector3(286.3f, 2.65f, 8f), StripLamp, 5f);
    }

    /// <summary>The nearest a rock in the lake comes to either car, in metres: none shuts out the view.</summary>
    public const float SpireKeepsOff = 24f;

    /// <summary>How far off the crater's rim stands from the line, and the lowest and highest its top comes above the cars.</summary>
    public const float RimMetres = 235f, RimLow = 26f, RimHigh = 84f;

    /// <summary>
    /// The crater's rim (R34): a ring of rock masses all round the line, each its own height, width and
    /// angle, so that its top is a broken skyline against the night; and inside it a lower ring of
    /// scree, nearer the lake and redder for it. (It was two flat walls 120 m high and 150 m off, which
    /// filled the windows to their heads: no sky showed.)
    /// </summary>
    /// <remarks>
    /// R36: it goes by. R34 left it standing ("too big to seem to move"), and from the side windows the
    /// ride did not read as movement. It is laid once along the whole crossing, from behind the rock the
    /// cars leave to beyond the rock they arrive at, and slides at the car's speed with everything else:
    /// being a long way off, it crosses the window slowly while the rocks in the lake cross it fast.
    /// </remarks>
    private static void BuildRim(LevelBuilder b, string air)
    {
        // Where the crossing starts and ends, in the level's own X before anything has moved: the two rock faces.
        const float westX = 240f, eastX = westX + RockAheadMetres, middleZ = 9f, beyond = 300f;
        const int along = 26;
        int block = 0;
        void Mass(float x, float z, float width, float depth, float top, float yaw)
        {
            // One repeat of the texture from the lake to the top: its red is at its foot, once.
            b.Passing($"crater.rim.{++block}", air, new Vector3(x - width / 2f, LakeY, z - depth / 2f), new Vector3(x + width / 2f, top, z + depth / 2f), "crater_wall", top - LakeY, yaw);
        }

        // North and south: what the windows look at.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < along; i++)
            {
                float x = westX - beyond + i * ((eastX - westX + beyond * 2f) / (along - 1)) + (Chance(i, 11 + side) - 0.5f) * 24f;
                float off = RimMetres + Chance(i, 13 + side) * 60f;
                Mass(x, middleZ + side * off, 70f + Chance(i, 15 + side) * 40f, 40f, RimLow + Chance(i, 17 + side) * (RimHigh - RimLow), (Chance(i, 19 + side) - 0.5f) * 28f);

                // The scree inside it: lower than the cars, so the lake is seen to have a shore.
                float nearer = RimMetres - 70f + Chance(i, 21 + side) * 30f;
                Mass(x + 20f, middleZ + side * nearer, 60f + Chance(i, 23 + side) * 30f, 50f, -22f + Chance(i, 25 + side) * 26f, (Chance(i, 27 + side) - 0.5f) * 36f);
            }
        }

        // East and west: the ends of the crater, far enough to be all but lost in the haze, so that the
        // lake never runs out to a bare horizon and the rock the cars arrive at comes up out of something.
        for (int end = -1; end <= 1; end += 2)
        {
            for (int i = 0; i < 9; i++)
            {
                float z = middleZ - 320f + i * 80f + (Chance(i, 31 + end) - 0.5f) * 30f;
                // (Behind each rock face and to both sides of it: the faces are two hundred metres wide.)
                Mass((end < 0 ? westX : eastX) + end * (30f + Chance(i, 33 + end) * 40f), z, 40f, 90f + Chance(i, 35 + end) * 30f, RimLow + Chance(i, 37 + end) * (RimHigh - RimLow), (Chance(i, 39 + end) - 0.5f) * 24f);
            }
        }
    }

    /// <summary>A number from 0 to 1 that depends only on what it is asked: the crater is the same every time it is built.</summary>
    private static float Chance(int i, int salt)
    {
        uint hash = (uint)(i * 73856093) ^ (uint)(salt * 19349663) ^ 0x5F3759DFu;
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        return (hash & 0xFFFFFF) / 16777216f;
    }
}
