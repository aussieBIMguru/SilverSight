using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The house behind the water: a steel door in a cave, a lobby, a signals room somebody has been through, a store with the people
// who kept the place held in it, and the long room where you are expected.
public static partial class Retreat
{
    /// <summary>The rooms of the house, and the two dark bays and the back room his men wait in.</summary>
    public const string Lobby = "house.lobby", Signals = "house.signals", Stores = "house.stores", Hall = "house.hall", BayNorth = "house.bay.north", BaySouth = "house.bay.south", BackRoom = "house.back";

    /// <summary>The door in from the passage, the door to the long room, and where you stand in it.</summary>
    public static readonly Vector2 HouseDoor = new(366.6f, 44f), HallDoor = new(376.5f, 44f), Stand = new(383f, 44f);

    /// <summary>The hidden evidence: a page of the house's own log, in a hand that isn't the keeper's.</summary>
    public const string HouseLog = "retreat.house_log";

    /// <summary>What lies on the table in their camp: the order for the landing, which nobody needs and somebody might read.</summary>
    public const string LandingOrder = "retreat.landing_order";

    /// <summary>The start of the ids of the props that are your own arm.</summary>
    public const string OwnArm = "own.arm.";

    private const float HouseY = ValleyY, HouseTop = ValleyY + 3.2f, HallTop = ValleyY + 4.4f;

    private static readonly RoomLook Kept = new("concrete_wall", "floor_planks", "ceiling_panels"), Long = new("wall_panelled", "parquet", "ceiling_plaster"), Bare = new("concrete_wall", "concrete_floor", "concrete_wall");

    private static void BuildHouse(Site s)
    {
        LevelBuilder b = s.Builder;
        static RoomDef Indoors(RoomDef room) => room with { Ambient = new Vector3(0.26f, 0.25f, 0.23f), TextureMetres = 2f, LightCell = 1f, Hum = 0.3f };
        static RoomDef Unlit(RoomDef room) => room with { Ambient = new Vector3(0.05f, 0.05f, 0.055f), TextureMetres = 2f, LightCell = 1f };
        b.Box(Lobby, 367.2f, 38f, 376f, 50f, HouseY, HouseTop, Kept, Indoors);
        b.Box(Signals, 367.2f, 51f, 376f, 60f, HouseY, HouseTop, Kept, Indoors);
        b.Box(Stores, 367.2f, 28f, 376f, 37f, HouseY, HouseTop, Bare, Indoors);
        b.Box(Hall, 377f, 34f, 395f, 54f, HouseY, HallTop, Long, room => Indoors(room) with { Ambient = new Vector3(0.4f, 0.37f, 0.32f) });
        b.Box(BayNorth, 380f, 26f, 392f, 33f, HouseY, HouseTop, Bare, Unlit);
        b.Box(BaySouth, 380f, 55f, 392f, 62f, HouseY, HouseTop, Bare, Unlit);
        b.Box(BackRoom, 396f, 39f, 403f, 49f, HouseY, HouseTop, Bare, Unlit);

        DoorDef steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f), panel = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.7f);
        string passage = s.At(PassageEnd - 0.4f, 44f, "the house's door");
        if (b.Doorway(passage, Lobby, HouseDoor, 1.4f, 2.2f, Frame, steel).Count == 0)
        {
            s.Trouble.Add("The house has no way in.");
        }

        b.Doorway(Lobby, Signals, new Vector2(371.6f, 50.5f), 1.2f, 2.1f, Frame, Wooden);
        b.Doorway(Lobby, Stores, new Vector2(371.6f, 37.5f), 1.2f, 2.1f, Frame, Wooden);
        b.Doorway(Lobby, Hall, HallDoor, 1.4f, 2.2f, Frame, panel with { Locked = true });
        b.Doorway(Hall, BayNorth, new Vector2(386f, 33.5f), 4.4f, 2.6f, Frame);
        b.Doorway(Hall, BaySouth, new Vector2(386f, 54.5f), 4.4f, 2.6f, Frame);
        b.Doorway(Hall, BackRoom, new Vector2(395.5f, 44f), 2.8f, 2.6f, Frame);

        FurnishHouse(b);
        BuildArm(b);
    }

    private static void FurnishHouse(LevelBuilder b)
    {
        const float y = HouseY;

        // The lobby: a desk pushed over, coats on the floor, a lamp still burning.
        b.Prop("lobby.desk", Lobby, new Vector3(373.6f, y, 39f), new Vector3(375.4f, y + 0.8f, 41.4f), "desk_green", 1.6f);
        b.Scenery("lobby.papers", Lobby, new Vector3(369.4f, y + 0.005f, 40f), new Vector3(372.2f, y + 0.02f, 42f), "papers_loose", 2f);
        b.Prop("lobby.chair", Lobby, new Vector3(371.2f, y, 39f), new Vector3(371.8f, y + 0.4f, 39.9f), "wood_dark", 0.8f, 32f);
        b.Prop("lobby.lockers", Lobby, new Vector3(367.3f, y, 48.4f), new Vector3(369.6f, y + 1.9f, 49f), "lockers", 1.9f);
        b.Scenery("lobby.boards", Lobby, new Vector3(375.94f, y + 1.1f, 47f), new Vector3(375.98f, y + 2.1f, 48.6f), "notice_board", 1.6f);
        b.Lamp("lobby.lamp", Lobby, new Vector3(371.6f, HouseTop - 0.1f, 44f), WarmLamp, 9f);

        // Signals: every set in it broken, and one page of the log missed.
        b.Prop("signals.bench", Signals, new Vector3(367.3f, y, 58.8f), new Vector3(375.9f, y + 0.8f, 59.9f), "wood_dark", 1.4f);
        b.Prop("signals.set.1", Signals, new Vector3(368f, y + 0.8f, 59.1f), new Vector3(370f, y + 1.7f, 59.9f), "console", 1.4f);
        b.Prop("signals.set.2", Signals, new Vector3(371f, y + 0.8f, 59.1f), new Vector3(372.6f, y + 1.5f, 59.9f), "monitors_dark", 1.4f);
        b.Prop("signals.set.3", Signals, new Vector3(373.4f, y, 55.4f), new Vector3(374.8f, y + 0.7f, 56.4f), "console", 1.4f, 24f);
        b.Scenery("signals.wires", Signals, new Vector3(370.4f, y + 0.005f, 55f), new Vector3(372.8f, y + 0.02f, 57.4f), "rubble", 2f);
        b.Scenery("signals.map", Signals, new Vector3(367.22f, y + 0.9f, 53f), new Vector3(367.26f, y + 2.3f, 55.4f), "map_routes", 2.4f);
        b.Item(HouseLog, Signals, new Vector3(374.4f, y + 0.84f, 58.7f), ItemKind.Quest);
        b.Lamp("signals.lamp", Signals, new Vector3(371.6f, HouseTop - 0.1f, 55f), WarmLamp * 0.7f, 7f);

        // Stores: shelves either side, and three people on the floor between them.
        b.Prop("stores.shelf.west", Stores, new Vector3(367.3f, y, 28.4f), new Vector3(367.9f, y + 2f, 34f), "shelf_goods", 2f);
        b.Prop("stores.shelf.east", Stores, new Vector3(375.3f, y, 28.4f), new Vector3(375.9f, y + 2f, 34f), "shelf_goods", 2f);
        b.Crate("stores.crate", Stores, new Vector3(368.4f, y, 28.4f), new Vector3(369.4f, y + 1f, 29.4f));
        b.Lamp("stores.lamp", Stores, new Vector3(371.6f, HouseTop - 0.1f, 32f), WarmLamp * 0.8f, 8f);

        // The long room: a table drawn back to the wall to make space, a map of somewhere, two lamps that light whoever stands in the middle.
        b.Prop("hall.table", Hall, new Vector3(379f, y, 34.5f), new Vector3(383f, y + 0.78f, 35.8f), "wood_polished", 1.6f);
        b.Prop("hall.sideboard", Hall, new Vector3(389.4f, y, 52.9f), new Vector3(393f, y + 1f, 53.7f), "wood_polished", 1.6f);
        b.Scenery("hall.map", Hall, new Vector3(394.92f, y + 1.1f, 36f), new Vector3(394.96f, y + 2.9f, 39.6f), "shipping_board", 3.6f);
        b.Scenery("hall.picture", Hall, new Vector3(394.92f, y + 1.2f, 49f), new Vector3(394.96f, y + 2.5f, 51f), "painting_landscape", 2f);
        b.Scenery("hall.rug", Hall, new Vector3(380.4f, y + 0.005f, 41f), new Vector3(388.4f, y + 0.02f, 47f), "rug", 3f);
        b.Lamp("hall.lamp.near", Hall, new Vector3(383.6f, HallTop - 0.1f, 44f), WarmLamp * 2f, 11f, breakable: false);
        b.Lamp("hall.lamp.far", Hall, new Vector3(390f, HallTop - 0.1f, 44f), WarmLamp, 9f, breakable: false);
    }

    /// <summary>
    /// Your own arm, as it is when the two hands meet: a sleeve rolled to the elbow, a forearm, a hand. Boxes, as a gun's are. It
    /// lies along X, out from your right side to where his hand is held.
    /// </summary>
    private static void BuildArm(LevelBuilder b)
    {
        float y = HouseY + 1.17f, z = Stand.Y + 0.06f, x = Stand.X;
        b.Staged(OwnArm + "sleeve", Hall, new Vector3(x + 0.12f, y - 0.07f, z - 0.065f), new Vector3(x + 0.32f, y + 0.07f, z + 0.065f), "cloth_sky", 0.4f);
        b.Staged(OwnArm + "forearm", Hall, new Vector3(x + 0.32f, y - 0.045f, z - 0.045f), new Vector3(x + 0.62f, y + 0.045f, z + 0.045f), "skin", 0.4f);
        b.Staged(OwnArm + "hand", Hall, new Vector3(x + 0.62f, y - 0.05f, z - 0.04f), new Vector3(x + 0.78f, y + 0.05f, z + 0.03f), "skin", 0.4f);
        b.Staged(OwnArm + "thumb", Hall, new Vector3(x + 0.64f, y + 0.04f, z - 0.05f), new Vector3(x + 0.72f, y + 0.075f, z - 0.01f), "skin", 0.4f);
    }
}
