using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// AIRPORT, the tenth mission of Act Two (Gavin's own; R51): through customs as a passenger, three couriers to be found in a
/// crowd without anybody taking fright, and then the last of them to be chased through the back of the place and up the ramp
/// of a plane that is already moving.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. One way through, west to east. The public floor is at 0, with the airfield 5 m under its
/// windows; baggage, the loading bay and the field are at <see cref="FieldY"/>. The runway heads south from the apron.
/// </remarks>
public static partial class Airport
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "airport", StartPad = "bay.airport";

    /// <summary>How high the airfield is, against the public floor.</summary>
    public const float FieldY = -5f;

    /// <summary>Ids of the public rooms, in the order they are come to.</summary>
    public const string Forecourt = "forecourt", CheckIn = "checkin", CustomsNear = "customs.near", CustomsFar = "customs.far", CustomsOffice = "customs.office",
        HallWest = "departures.w", HallEast = "departures.e", ShopBooks = "shop.books", ShopHats = "shop.hats", Cafe = "cafe", LoungeNorth = "lounge.n", LoungeSouth = "lounge.s";

    /// <summary>Ids of the rooms behind them.</summary>
    public const string Lobby = "staff.lobby", BackWest = "back.w", Canteen = "canteen", LostProperty = "lost.property", BackEast = "back.e", Office = "back.office",
        BagsWest = "baggage.w", BagsEast = "baggage.e", Sorting = "sorting", Hold = "customs.hold", Loading = "loading", Apron = "apron", Runway = "runway";

    /// <summary>The doors that are worked by something other than a hand, as points in plan.</summary>
    public static readonly Vector2 ArchDoor = new(40.4f, 25.4f), HallDoor = new(50.15f, 26f), StaffDoor = new(94f, 44.15f), BayDoor = new(184.15f, 50f);

    /// <summary>Everywhere the public goes: where a gun is the end of the mission.</summary>
    public static IReadOnlyList<string> PublicRooms { get; } = [Forecourt, CheckIn, CustomsNear, CustomsFar, HallWest, HallEast, ShopBooks, ShopHats, Cafe, LoungeNorth, LoungeSouth];

    private static readonly RoomLook Public = new("terminal_wall", "terrazzo", "ceiling_panels");
    private static readonly RoomLook Carpeted = new("terminal_wall", "carpet_sea", "ceiling_panels");
    private static readonly RoomLook Behind = new("wall_tiles", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Works = new("works_wall", "concrete_floor", "shed_iron");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");
    private static readonly RoomLook Field = new("yard_wall", "tarmac", "sky");

    private static readonly DoorDef Steel = new(DoorKind.Slide, "door_metal", 0.6f, 0f);
    private static readonly DoorDef Plain = new(DoorKind.Swing, "door_panel", 0.6f, 0f);
    private static readonly DoorDef Glazed = new(DoorKind.Slide, "door_french", 0.6f, 0f);

    /// <summary>In the public halls: lit for people who have been up all night.</summary>
    private static RoomDef InPublic(RoomDef room) => room with
    {
        Ambient = new Vector3(0.55f, 0.55f, 0.53f), Fog = new FogDef(new Vector3(0.34f, 0.36f, 0.39f), 45f, 190f), TextureMetres = 3f, LightCell = 2.5f, Echo = 0.55f, Hum = 0.2f, SceneryInside = true,
    };

    /// <summary>In the staff's passages: fewer tubes, and older ones.</summary>
    private static RoomDef InBack(RoomDef room) => room with
    {
        Ambient = new Vector3(0.35f, 0.38f, 0.36f), Fog = new FogDef(new Vector3(0.08f, 0.09f, 0.09f), 20f, 80f), TextureMetres = 2.4f, LightCell = 1.5f, Hum = 0.35f, SceneryInside = true,
    };

    /// <summary>Under the terminal: pools of light over the belts, and the dark between them.</summary>
    private static RoomDef InWorks(RoomDef room) => room with
    {
        Ambient = new Vector3(0.31f, 0.32f, 0.34f), Fog = new FogDef(new Vector3(0.05f, 0.06f, 0.075f), 22f, 100f), TextureMetres = 3.4f, LightCell = 2f, Echo = 0.7f, Hum = 0.5f, SceneryInside = true,
    };

    /// <summary>On the field, before sunrise.</summary>
    private static RoomDef Outside(RoomDef room) => room with
    {
        OpenSky = true, Ambient = new Vector3(0.36f, 0.39f, 0.5f), Fog = new FogDef(new Vector3(0.17f, 0.17f, 0.25f), 70f, 560f), TextureMetres = 6f, LightCell = 6f,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildPublic(b);
        BuildBehind(b);
        BuildField(b);
        BuildPlane(b);
        BuildPeople(b);
        BuildThings(b);
        FurnishPublic(b);
        FurnishBehind(b);
        BuildSkyline(b);
        BuildLights(b);
        b.Mission = Mission();

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(new Vector3(0.02f, 0.035f, 0.1f), new Vector3(0.42f, 0.3f, 0.3f), FieldY - 0.12f, "tarmac", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>A stretch of window from the floor up: seen through and never gone through, with its pane in the wall's thickness.</summary>
    private static void Glazing(LevelBuilder b, string id, string inside, string outside, float x0, float z0, float x1, float z1, float head, Func<RoomDef, RoomDef> change)
    {
        b.Box(id, x0, z0, x1, z1, 0f, head, Frame, change);
        b.Hatch(inside, id, head);
        b.Hatch(id, outside, head);
        bool alongX = x1 - x0 > z1 - z0;
        float middleX = (x0 + x1) / 2f, middleZ = (z0 + z1) / 2f;
        b.Glass($"{id}.pane", id, alongX ? new Vector3(x0, 0f, middleZ - 0.02f) : new Vector3(middleX - 0.02f, 0f, z0), alongX ? new Vector3(x1, head, middleZ + 0.02f) : new Vector3(middleX + 0.02f, head, z1));

        // Uprights every four metres or so, and a rail at the height of a hand.
        float length = alongX ? x1 - x0 : z1 - z0;
        int bays = Math.Max(1, (int)MathF.Round(length / 4f));
        for (int i = 0; i <= bays; i++)
        {
            float at = length * i / bays;
            float x = alongX ? Math.Clamp(x0 + at, x0 + 0.06f, x1 - 0.06f) : middleX, z = alongX ? middleZ : Math.Clamp(z0 + at, z0 + 0.06f, z1 - 0.06f);
            b.Scenery($"{id}.post.{i}", id, new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, head, z + 0.06f), "metal_panel");
        }

        b.Scenery($"{id}.rail", id, alongX ? new Vector3(x0, 1f, middleZ - 0.05f) : new Vector3(middleX - 0.05f, 1f, z0), alongX ? new Vector3(x1, 1.08f, middleZ + 0.05f) : new Vector3(middleX + 0.05f, 1.08f, z1), "metal_panel");
    }

    private static void BuildPublic(LevelBuilder b)
    {
        // The road outside, and the hall where the tickets are.
        b.Box(Forecourt, 0f, 40f, 30f, 49f, 0f, 3.4f, Field with { Wall = "metal_panel" }, room => Outside(room) with { LightCell = 3f });
        b.Box(CheckIn, 0f, 14f, 30f, 39.7f, 0f, 6f, Public, InPublic);
        b.Doorway(Forecourt, CheckIn, new Vector2(15f, 39.85f), 3f, 2.6f, Frame);
        Glazing(b, "front.w", CheckIn, Forecourt, 1f, 39.7f, 12f, 40f, 4f, InPublic);
        Glazing(b, "front.e", CheckIn, Forecourt, 18f, 39.7f, 29f, 40f, 4f, InPublic);
        b.Pad(StartPad, Forecourt, new Vector3(15f, 0f, 46.6f), 0f);

        // Customs: the arch on the left as you come to it, the belt on the right, and the machine it goes through between the two halves.
        b.Box(CustomsNear, 30.3f, 18f, 40f, 34f, 0f, 3.6f, Carpeted, InPublic);
        b.Box(CustomsFar, 40.8f, 18f, 50f, 34f, 0f, 3.6f, Carpeted, InPublic);
        b.Box("customs.belt", 40f, 27f, 40.8f, 28.6f, 0f, 2f, Frame, InPublic);
        b.Box(CustomsOffice, 41f, 34.3f, 50f, 43f, 0f, 3f, Behind, InBack);
        b.Doorway(CheckIn, CustomsNear, new Vector2(30.15f, 25.4f), 3.4f, 2.8f, Frame);
        b.Doorway(CustomsNear, CustomsFar, ArchDoor, 1.3f, 2.2f, Frame, new DoorDef(DoorKind.Slide, "ticket_gate", 0.5f, 0f, Locked: true));
        b.Hatch(CustomsNear, "customs.belt", 2f);
        b.Hatch("customs.belt", CustomsFar, 2f);
        b.Doorway(CustomsFar, CustomsOffice, new Vector2(45.5f, 34.15f), 1.3f, 2.2f, Frame, Plain);

        // Departures: a long hall over the airfield, with shops along its south side.
        b.Box(HallWest, 50.3f, 8f, 75f, 44f, 0f, 7f, Public, InPublic);
        b.Box(HallEast, 75f, 8f, 100f, 44f, 0f, 7f, Public, InPublic);
        b.Link(HallWest, HallEast);
        b.Doorway(CustomsFar, HallWest, HallDoor, 2.4f, 2.6f, Frame, Glazed with { Locked = true });
        b.Box(ShopBooks, 52f, 44.3f, 63f, 53f, 0f, 3.2f, Carpeted, InPublic);
        b.Box(ShopHats, 64f, 44.3f, 75f, 53f, 0f, 3.2f, Carpeted, InPublic);
        b.Box(Cafe, 76f, 44.3f, 89f, 53f, 0f, 3.2f, Public with { Floor = "parquet" }, InPublic);
        b.Doorway(HallWest, ShopBooks, new Vector2(57.5f, 44.15f), 6f, 2.7f, Frame);
        b.Doorway(HallWest, ShopHats, new Vector2(69.5f, 44.15f), 6f, 2.7f, Frame);
        b.Doorway(HallEast, Cafe, new Vector2(82.5f, 44.15f), 8f, 2.7f, Frame);
        b.Box(LoungeNorth, 100.3f, 9f, 116f, 25f, 0f, 3.8f, Carpeted, InPublic);
        b.Box(LoungeSouth, 100.3f, 27f, 116f, 43f, 0f, 3.8f, Carpeted, InPublic);
        b.Doorway(HallEast, LoungeNorth, new Vector2(100.15f, 17f), 5f, 3f, Frame);
        b.Doorway(HallEast, LoungeSouth, new Vector2(100.15f, 35f), 5f, 3f, Frame);

        // What the hall looks out on.
        b.Box("field.view", 46f, -50f, 120f, 7.7f, FieldY, FieldY, Field, Outside);
        Glazing(b, "glass.w", HallWest, "field.view", 52f, 7.7f, 74f, 8f, 5f, InPublic);
        Glazing(b, "glass.e", HallEast, "field.view", 76f, 7.7f, 98f, 8f, 5f, InPublic);
        b.Box("glass.lounge.air", 101f, 7.7f, 115f, 8.7f, FieldY, FieldY, Field, Outside);
        b.Link("field.view", "glass.lounge.air");
        Glazing(b, "glass.lounge", LoungeNorth, "glass.lounge.air", 102f, 8.7f, 114f, 9f, 3.2f, InPublic);
    }

    private static void BuildBehind(LevelBuilder b)
    {
        // Behind the staff door: a passage shut half way by a grille, so that the way goes through the rooms beside it.
        const float head = 3.2f;
        b.Box(Lobby, 90f, 44.3f, 98f, 53f, 0f, head, Behind, InBack);
        b.Box(BackWest, 98.3f, 46f, 111f, 50f, 0f, head, Behind, InBack);
        b.Box(BackEast, 111f, 46f, 130f, 50f, 0f, head, Behind, InBack);
        b.Box(Canteen, 99f, 50.3f, 111f, 61f, 0f, head, Behind, InBack);
        b.Box(LostProperty, 111.3f, 50.3f, 126f, 61f, 0f, head, Behind, InBack);
        b.Box(Office, 116.3f, 36f, 129f, 45.7f, 0f, head, Behind, InBack);
        b.Doorway(HallEast, Lobby, StaffDoor, 1.6f, 2.3f, Frame, Plain with { Locked = true });
        b.Doorway(Lobby, BackWest, new Vector2(98.15f, 48f), 1.6f, 2.3f, Frame);
        b.Link(BackWest, BackEast, fence: true);
        b.Doorway(BackWest, Canteen, new Vector2(102f, 50.15f), 1.6f, 2.3f, Frame);
        b.Doorway(Canteen, LostProperty, new Vector2(111.15f, 57f), 1.6f, 2.3f, Frame);
        b.Doorway(LostProperty, BackEast, new Vector2(123f, 50.15f), 1.6f, 2.3f, Frame);
        b.Doorway(BackEast, Office, new Vector2(122f, 45.85f), 1.4f, 2.3f, Frame, Plain);

        // Down to the bags.
        const float y = FieldY;
        IReadOnlyList<string> down = b.Steps("stair", new Vector2(130f, 46f), Vector2.UnitX, Vector2.UnitY, 4f, 20, 0.3f, 0f, FieldY / 20f, head, Behind, InBack);
        b.Link(BackEast, down[0]);
        b.Box(BagsWest, 136f, 36f, 160f, 66f, y, y + 6f, Works, InWorks);
        b.Box(BagsEast, 160f, 36f, 184f, 66f, y, y + 6f, Works, InWorks);
        b.Link(down[^1], BagsWest);
        b.Link(BagsWest, BagsEast);
        b.Box(Sorting, 142f, 66.3f, 157f, 77f, y, y + 4f, Works, InWorks);
        b.Box(Hold, 164f, 26f, 176f, 35.7f, y, y + 3.4f, Works, InWorks);
        b.Doorway(BagsWest, Sorting, new Vector2(149.5f, 66.15f), 2.6f, 2.6f, Frame);
        b.Doorway(BagsEast, Hold, new Vector2(170f, 35.85f), 2f, 2.4f, Frame);
        b.Box(Loading, 184.3f, 38f, 204f, 62f, y, y + 6f, Works, InWorks);
        b.Doorway(BagsEast, Loading, BayDoor, 2.6f, 2.8f, Frame, Steel with { Locked = true });
    }

    private static void BuildField(LevelBuilder b)
    {
        b.Box(Apron, 204.3f, 24f, 250f, 70f, FieldY, FieldY, Field, room => Outside(room) with { LightCell = 5f });
        b.Box(Runway, 206f, 70f, 248f, RunwayEnd, FieldY, FieldY, Field, room => Outside(room) with { LightCell = 14f });
        b.Doorway(Loading, Apron, new Vector2(204.15f, 50f), 6f, 4.6f, Frame);
        b.Link(Apron, Runway);
    }

    /// <summary>How far south the runway goes: as far as a plane caught at the last moment is carried before it is all over.</summary>
    private const float RunwayEnd = 790f;
}
