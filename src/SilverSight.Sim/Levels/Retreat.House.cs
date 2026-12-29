using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The house behind the water: a steel door in a cave, a lobby, a signals room somebody has been through, a store with the people
// who kept the place held in it, three rooms full of men who have made themselves at home, one with nobody in it at all, and the long
// room where you are expected.
public static partial class Retreat
{
    /// <summary>The rooms of the house, and the two dark bays and the back room his men wait in.</summary>
    public const string Lobby = "house.lobby", Signals = "house.signals", Stores = "house.stores", Hall = "house.hall", BayNorth = "house.bay.north", BaySouth = "house.bay.south", BackRoom = "house.back";

    /// <summary>The rooms on the way to it: the mess, the bunks, the plant that lights the place, and a quiet one with carpet.</summary>
    public const string Mess = "house.mess", Bunks = "house.bunks", Plant = "house.plant", Anteroom = "house.anteroom";

    /// <summary>The door in from the passage; the door out of the lobby, locked until the rest is done; the door to the long room; and where you stand in it.</summary>
    public static readonly Vector2 HouseDoor = new(366.6f, 44f), MessDoor = new(376.5f, 44f), HallDoor = new(409.5f, 44f), Stand = new(416f, 44f);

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
        b.Box(Mess, 377f, 38f, 389f, 50f, HouseY, HouseTop, Kept, Indoors);
        b.Box(Bunks, 390f, 47f, 403f, 58f, HouseY, HouseTop, Kept, Indoors);
        b.Box(Plant, 390f, 33f, 403f, 46f, HouseY, HallTop, Bare, room => Indoors(room) with { Ambient = new Vector3(0.18f, 0.17f, 0.16f), Hum = 0.9f });
        b.Box(Anteroom, 404f, 34f, 409f, 46f, HouseY, HouseTop, Long with { Floor = "carpet_red" }, Indoors);
        b.Box(Hall, 410f, 34f, 428f, 54f, HouseY, HallTop, Long, room => Indoors(room) with { Ambient = new Vector3(0.4f, 0.37f, 0.32f) });
        b.Box(BayNorth, 413f, 26f, 425f, 33f, HouseY, HouseTop, Bare, Unlit);
        b.Box(BaySouth, 413f, 55f, 425f, 62f, HouseY, HouseTop, Bare, Unlit);
        b.Box(BackRoom, 429f, 39f, 436f, 49f, HouseY, HouseTop, Bare, Unlit);

        DoorDef steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f), panel = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.7f);
        string passage = s.At(PassageEnd - 0.4f, 44f, "the house's door");
        if (b.Doorway(passage, Lobby, HouseDoor, 1.4f, 2.2f, Frame, steel).Count == 0)
        {
            s.Trouble.Add("The house has no way in.");
        }

        b.Doorway(Lobby, Signals, new Vector2(371.6f, 50.5f), 1.2f, 2.1f, Frame, Wooden);
        b.Doorway(Lobby, Stores, new Vector2(371.6f, 37.5f), 1.2f, 2.1f, Frame, Wooden);
        b.Doorway(Lobby, Mess, MessDoor, 1.4f, 2.2f, Frame, steel with { Locked = true });
        b.Doorway(Mess, Bunks, new Vector2(389.5f, 48.5f), 1.3f, 2.1f, Frame, Wooden);
        b.Doorway(Bunks, Plant, new Vector2(400f, 46.5f), 1.3f, 2.1f, Frame, steel);
        b.Doorway(Plant, Anteroom, new Vector2(403.5f, 36f), 1.3f, 2.1f, Frame, steel);
        b.Doorway(Anteroom, Hall, HallDoor, 1.4f, 2.2f, Frame, panel);
        b.Doorway(Hall, BayNorth, new Vector2(419f, 33.5f), 4.4f, 2.6f, Frame);
        b.Doorway(Hall, BaySouth, new Vector2(419f, 54.5f), 4.4f, 2.6f, Frame);
        b.Doorway(Hall, BackRoom, new Vector2(428.5f, 44f), 2.8f, 2.6f, Frame);

        FurnishHouse(b);
        FurnishQuarters(b);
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
        b.Prop("hall.table", Hall, new Vector3(412f, y, 34.5f), new Vector3(416f, y + 0.78f, 35.8f), "wood_polished", 1.6f);
        b.Prop("hall.sideboard", Hall, new Vector3(422.4f, y, 52.9f), new Vector3(426f, y + 1f, 53.7f), "wood_polished", 1.6f);
        b.Scenery("hall.map", Hall, new Vector3(427.92f, y + 1.1f, 36f), new Vector3(427.96f, y + 2.9f, 39.6f), "shipping_board", 3.6f);
        b.Scenery("hall.picture", Hall, new Vector3(427.92f, y + 1.2f, 49f), new Vector3(427.96f, y + 2.5f, 51f), "painting_landscape", 2f);
        b.Scenery("hall.rug", Hall, new Vector3(413.4f, y + 0.005f, 41f), new Vector3(421.4f, y + 0.02f, 47f), "rug", 3f);
        b.Lamp("hall.lamp.near", Hall, new Vector3(416.6f, HallTop - 0.1f, 44f), WarmLamp * 2f, 11f, breakable: false);
        b.Lamp("hall.lamp.far", Hall, new Vector3(423f, HallTop - 0.1f, 44f), WarmLamp, 9f, breakable: false);
    }

    /// <summary>
    /// The rooms between the people and the long room (Gavin: "currently its a bit jarring going right from hostages to the
    /// confrontation"). Each has something to get behind just inside its door. The last has nobody in it: a breath before the end.
    /// </summary>
    private static void FurnishQuarters(LevelBuilder b)
    {
        const float y = HouseY;

        // The mess: a table over on its side facing the door, another still laid, and the galley along the far wall.
        b.Prop("mess.table.over", Mess, new Vector3(379.6f, y, 45.1f), new Vector3(379.9f, y + 1f, 47.5f), "wood_polished", 1.2f);
        b.Prop("mess.table", Mess, new Vector3(382.4f, y, 42f), new Vector3(385f, y + 0.78f, 43.2f), "wood_polished", 1.4f);
        b.Scenery("mess.plates", Mess, new Vector3(382.7f, y + 0.785f, 42.2f), new Vector3(384.7f, y + 0.8f, 43f), "place_setting", 0.7f);
        b.Prop("mess.bench.north", Mess, new Vector3(382.5f, y, 41.1f), new Vector3(384.9f, y + 0.44f, 41.5f), "wood_polished", 1f);
        b.Prop("mess.bench.south", Mess, new Vector3(382.9f, y, 43.9f), new Vector3(385.2f, y + 0.44f, 44.3f), "wood_polished", 1f, 9f);
        b.Prop("mess.galley", Mess, new Vector3(388.2f, y, 38.4f), new Vector3(388.95f, y + 1f, 44.6f), "galley_front", 1.4f);
        b.Prop("mess.cupboard", Mess, new Vector3(378f, y, 38.05f), new Vector3(379.8f, y + 1.9f, 38.5f), "china_cupboard", 1.9f);
        b.Scenery("mess.notice", Mess, new Vector3(383f, y + 1.2f, 49.93f), new Vector3(384.6f, y + 2.1f, 49.97f), "notice_board", 1.6f);
        b.Lamp("mess.lamp", Mess, new Vector3(383.4f, HouseTop - 0.1f, 43f), WarmLamp, 9f);

        // The bunks: two rows with an aisle between them and the wall, their kit thrown on the floor and somebody else's kicked under.
        int bunk = 0;
        foreach ((float x, float z) in ((float, float)[])[(392.8f, 51.6f), (396.2f, 51.6f), (399.6f, 51.6f), (393.6f, 55.8f), (400.6f, 55.8f)])
        {
            string id = $"bunks.bed.{++bunk}";
            // Too high to step on to: half a metre was not, and the upper one then stopped whoever had.
            b.Prop(id, Bunks, new Vector3(x, y, z), new Vector3(x + 0.95f, y + 0.66f, z + 2f), "blanket", 1f);
            b.Prop(id + ".upper", Bunks, new Vector3(x, y + 1.25f, z), new Vector3(x + 0.95f, y + 1.5f, z + 2f), "blanket", 1f);
            foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (0.89f, 0f), (0f, 1.94f), (0.89f, 1.94f)])
            {
                b.Scenery($"{id}.post.{dx}.{dz}", Bunks, new Vector3(x + dx, y, z + dz), new Vector3(x + dx + 0.06f, y + 1.8f, z + dz + 0.06f), "gun_steel");
            }
        }

        b.Prop("bunks.lockers", Bunks, new Vector3(394.2f, y, 47.05f), new Vector3(396.4f, y + 1.9f, 47.6f), "lockers", 1.9f);
        b.Prop("bunks.kit", Bunks, new Vector3(392.2f, y, 49.9f), new Vector3(393.3f, y + 0.9f, 50.7f), "crate_stencil", 1f, 12f);
        b.Scenery("bunks.papers", Bunks, new Vector3(397f, y + 0.005f, 48.4f), new Vector3(399f, y + 0.02f, 50.2f), "papers_loose", 2f);
        b.Lamp("bunks.lamp.west", Bunks, new Vector3(393.4f, HouseTop - 0.1f, 49.6f), WarmLamp * 0.8f, 7f);
        b.Lamp("bunks.lamp.east", Bunks, new Vector3(400f, HouseTop - 0.1f, 50f), WarmLamp * 0.7f, 7f);

        // The plant: two big sets running, a tank to come round, and pipes.
        b.Prop("plant.set.north", Plant, new Vector3(393f, y, 36f), new Vector3(395.8f, y + 1.7f, 38f), "engine", 2f);
        b.Prop("plant.set.south", Plant, new Vector3(393f, y, 41f), new Vector3(395.8f, y + 1.7f, 43f), "engine", 2f);
        b.Prop("plant.tank", Plant, new Vector3(399f, y, 39f), new Vector3(400.6f, y + 1.9f, 41f), "boiler_grey", 1.9f);
        b.Prop("plant.drums", Plant, new Vector3(397.6f, y, 43.8f), new Vector3(398.8f, y + 1.1f, 44.8f), "crate_metal", 1.1f);
        b.Prop("plant.board", Plant, new Vector3(390.05f, y, 41f), new Vector3(390.5f, y + 1.9f, 44f), "junction_box", 1.6f);
        b.Scenery("plant.pipes", Plant, new Vector3(390.05f, y + 2.7f, 33.05f), new Vector3(402.95f, y + 3.3f, 33.3f), "pipes", 1.2f);
        b.Scenery("plant.flue.north", Plant, new Vector3(394.2f, y + 1.7f, 36.8f), new Vector3(394.6f, HallTop, 37.2f), "boiler_grey", 1f);
        b.Scenery("plant.flue.south", Plant, new Vector3(394.2f, y + 1.7f, 41.8f), new Vector3(394.6f, HallTop, 42.2f), "boiler_grey", 1f);
        b.Lamp("plant.lamp.west", Plant, new Vector3(394.4f, HallTop - 0.1f, 39.5f), new Vector3(1.1f, 1.05f, 0.8f), 9f);
        b.Lamp("plant.lamp.east", Plant, new Vector3(401f, HallTop - 0.1f, 42f), new Vector3(1.1f, 1.05f, 0.8f), 8f);

        // Carpet, two chairs, a picture, and nobody.
        b.Prop("ante.chair.1", Anteroom, new Vector3(404.1f, y, 40f), new Vector3(404.8f, y + 0.95f, 40.7f), "seat_red", 0.9f);
        b.Prop("ante.chair.2", Anteroom, new Vector3(404.1f, y, 42.2f), new Vector3(404.8f, y + 0.95f, 42.9f), "seat_red", 0.9f);
        b.Prop("ante.table", Anteroom, new Vector3(404.1f, y, 41f), new Vector3(404.7f, y + 0.6f, 41.9f), "wood_polished", 1f);
        b.Prop("ante.clock", Anteroom, new Vector3(406.2f, y, 45.5f), new Vector3(406.8f, y + 2.1f, 45.95f), "wood_polished", 1.4f);
        b.Scenery("ante.clock.face", Anteroom, new Vector3(406.28f, y + 1.45f, 45.46f), new Vector3(406.72f, y + 1.89f, 45.5f), "wall_clock", 0.44f);
        b.Scenery("ante.picture", Anteroom, new Vector3(404.02f, y + 1.3f, 40.4f), new Vector3(404.06f, y + 2.2f, 42.4f), "painting_landscape", 2f);
        b.Lamp("ante.lamp.north", Anteroom, new Vector3(406.5f, HouseTop - 0.1f, 37.4f), WarmLamp * 0.6f, 5f, breakable: false);
        b.Lamp("ante.lamp.south", Anteroom, new Vector3(407.4f, HouseTop - 0.1f, 43.6f), WarmLamp, 6f, breakable: false);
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
