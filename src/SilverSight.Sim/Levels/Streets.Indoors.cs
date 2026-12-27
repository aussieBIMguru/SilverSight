using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is under a roof along the way: the arcade and the chemist off it, the covered market, the hardware
// shop you can go out of the back of, and the café whose kitchen misses out a corner of the lanes.
public static partial class Streets
{
    private const float ArcadeTop = 4.6f, MarketTop = 5.6f, ShopTop = 3.1f;

    private static readonly RoomLook ArcadeLook = new("joinery", "floor_marble", "glass_wall");
    private static readonly RoomLook MarketLook = new("prison_brick", "concrete_floor", "shed_iron");
    private static readonly RoomLook ShopLook = new("wall_tiles", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook StoreLook = new("wagon_wood", "floor_planks", "ceiling_plaster");
    private static readonly RoomLook BackLook = new("wall_office", "concrete_floor", "ceiling_plaster");

    private static void BuildIndoors(City c)
    {
        LevelBuilder b = c.Builder;
        string Inside(string id, float x0, float z0, float x1, float z1, float top, RoomLook look, Vector3? light = null) =>
            b.Box(id, x0, z0, x1, z1, 0f, top, look, room => room with { Ambient = light ?? Indoors, LightCell = 1.5f, SceneryCell = StoreyMetres, TextureMetres = 2.4f });

        // The arcade: in off the street, a glass roof, shop fronts both sides, and out into the market.
        Inside(Arcade, 48f, 18.3f, 54f, 44f, ArcadeTop, ArcadeLook, new Vector3(0.5f, 0.45f, 0.38f));
        c.Way(null, Arcade, 51f, 18.15f, true, 4.4f, 3.2f);
        Inside(Chemist, 54.3f, 28f, 61f, 35f, ShopTop, ShopLook);
        c.Way(Arcade, Chemist, 54.15f, 31.5f, false, 1.4f, 2.2f, Wooden);
        b.Prop("arcade.bench.1", Arcade, new Vector3(50.5f, 0f, 26f), new Vector3(51.5f, 0.45f, 28f), "joinery", 1f);
        b.Prop("arcade.bench.2", Arcade, new Vector3(50.5f, 0f, 37f), new Vector3(51.5f, 0.45f, 39f), "joinery", 1f);
        b.Prop("chemist.counter", Chemist, new Vector3(58.4f, 0f, 28.6f), new Vector3(59.2f, 1.05f, 33f), "joinery", 1.05f);

        // The market hall, with rows of stalls, a passage west and one south that each turn a corner.
        Inside(Market, 36f, 44.3f, 66f, 62f, MarketTop, MarketLook, new Vector3(0.42f, 0.38f, 0.33f));
        c.Way(Arcade, Market, 51f, 44.15f, true, 4.4f, 3.2f);
        Inside("market.west", 24f, 51f, 35.7f, 55f, ShopTop, BackLook);
        Inside("market.west.end", 24f, 55.3f, 28f, 62f, ShopTop, BackLook);
        c.Way("market.west", Market, 35.85f, 53f, false, 2.4f, 2.4f);
        c.Way("market.west", "market.west.end", 26f, 55.15f, true, 2.4f, 2.4f);
        Inside("market.south", 42f, 62.3f, 46f, 67.5f, ShopTop, BackLook);
        Inside("market.south.end", 46.3f, 63.6f, 53f, 67.5f, ShopTop, BackLook);
        c.Way(Market, "market.south", 44f, 62.15f, true, 2.4f, 2.4f);
        c.Way("market.south", "market.south.end", 46.15f, 65.5f, false, 2.4f, 2.4f);
        (float X, float Z)[] stalls = [(39f, 48f), (45f, 48f), (57f, 48f), (39f, 52f), (46f, 53f), (54f, 52.4f), (60f, 53f), (40f, 57.4f), (51f, 57.6f), (58f, 58f)];
        for (int i = 0; i < stalls.Length; i++)
        {
            (float x, float z) = stalls[i];
            b.Prop($"market.stall.{i + 1}", Market, new Vector3(x, 0f, z), new Vector3(x + 3f, 1.05f, z + 1.3f), "crate_wood", 1.2f);
        }

        // Out to the delivery yard; and the loading bay north of the yard, which turns a corner too.
        c.Way(Market, null, 66.15f, 58f, false, 2.6f, 2.8f);
        Inside("bay.in", 78f, 36f, 84f, 43.7f, ShopTop + 0.4f, MarketLook);
        Inside("bay.end", 84.3f, 36f, 91f, 40f, ShopTop + 0.4f, MarketLook);
        c.Way("bay.in", null, 81f, 43.85f, true, 3f, 2.8f);
        c.Way("bay.in", "bay.end", 84.15f, 38f, false, 2.4f, 2.4f);

        // The hardware shop: in from the square, out of its back into the street the van blocks.
        Inside(Hardware, 82.4f, 102.3f, 97.6f, 113.5f, ShopTop, StoreLook);
        Inside(HardwareBack, 82.4f, 113.8f, 97.6f, 121f, ShopTop, StoreLook);
        c.Way(null, Hardware, 87f, 102.15f, true, 1.5f, 2.2f, Wooden);
        c.Way(Hardware, HardwareBack, 85f, 113.65f, true, 1.3f, 2.2f, Wooden);
        c.Way(HardwareBack, null, 97.8f, 118f, false, 1.3f, 2.2f, Iron);
        b.Prop("hardware.shelf.1", Hardware, new Vector3(89f, 0f, 104.5f), new Vector3(89.6f, 2f, 111f), "bookshelf", 2f);
        b.Prop("hardware.shelf.2", Hardware, new Vector3(92.4f, 0f, 104.5f), new Vector3(93f, 2f, 111f), "bookshelf", 2f);
        b.Prop("hardware.counter", Hardware, new Vector3(82.6f, 0f, 107f), new Vector3(85.6f, 1.05f, 107.8f), "joinery", 1.05f);

        // The café on the corner of the lanes: in at the front, out by the kitchen.
        Inside(Cafe, 39f, 150f, 47f, 156.7f, ShopTop, ShopLook, new Vector3(0.42f, 0.37f, 0.3f));
        Inside(Kitchen, 39f, 141.8f, 47f, 149.7f, ShopTop, ShopLook);
        c.Way(Cafe, null, 41f, 156.85f, true, 1.3f, 2.2f, Wooden);
        c.Way(Kitchen, Cafe, 45f, 149.85f, true, 1.2f, 2.2f, Wooden);
        c.Way(null, Kitchen, 42f, 141.65f, true, 1.2f, 2.2f, Iron);
        b.Prop("cafe.counter", Cafe, new Vector3(39.6f, 0f, 151.2f), new Vector3(43.6f, 1.05f, 151.9f), "joinery", 1.05f);
        b.Prop("kitchen.range", Kitchen, new Vector3(39.1f, 0f, 144f), new Vector3(39.9f, 0.95f, 148.5f), "range_front", 0.95f);
        b.Prop("kitchen.table", Kitchen, new Vector3(42.4f, 0f, 145f), new Vector3(43.8f, 0.9f, 147.6f), "crate_metal", 0.9f);

        // One lamp to a room, on the ceiling.
        (string Room, float X, float Y, float Z, float Radius)[] lamps =
        [
            (Arcade, 51f, ArcadeTop, 24f, 7f), (Arcade, 51f, ArcadeTop, 38f, 7f), (Chemist, 57f, ShopTop, 31.5f, 6f), (Market, 43f, MarketTop, 53f, 9f), (Market, 59f, MarketTop, 53f, 9f),
            (Hardware, 91f, ShopTop, 107.8f, 7f), (HardwareBack, 90f, ShopTop, 117.4f, 6f), (Cafe, 43f, ShopTop, 153.6f, 6f), (Kitchen, 43f, ShopTop, 145.6f, 6f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            (string room, float x, float y, float z, float radius) = lamps[i];
            b.Lamp($"lamp.in.{i + 1}", room, new Vector3(x, y - 0.12f, z), ShopLamp, radius);
        }
    }
}
