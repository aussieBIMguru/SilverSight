using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the rooms: enough in each to say what it is and to hide behind.
public static partial class Mansion
{
    /// <summary>The bust by the study's bookcase, whose head is a switch.</summary>
    public const string Bust = "study.bust";

    /// <summary>Where the long table is, and the one chair that is lower than the rest.</summary>
    public static readonly Vector3 TableMiddle = new(27f, BaseY, 27.5f), LowChair = new(25.5f, BaseY, 29.2f);

    private static void Furnish(LevelBuilder b)
    {
        FurnishGround(b);
        FurnishUpstairs(b);
        FurnishBasement(b);
    }

    private static void Bed(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1, float headX)
    {
        b.Prop(id, room, new Vector3(x0, UpperY, z0), new Vector3(x1, UpperY + 0.55f, z1), "blanket", 1.2f);
        b.Prop(id + ".head", room, new Vector3(headX - 0.06f, UpperY, z0 - 0.05f), new Vector3(headX + 0.06f, UpperY + 1.2f, z1 + 0.05f), "wood_dark", 1.2f);
        float inwards = headX < (x0 + x1) / 2f ? 0.1f : -0.55f;
        b.Scenery(id + ".pillow", room, new Vector3(headX + inwards, UpperY + 0.55f, z0 + 0.25f), new Vector3(headX + inwards + 0.45f, UpperY + 0.68f, z1 - 0.25f), "cloth_white", 0.8f);
    }

    private static void FurnishGround(LevelBuilder b)
    {
        // The foyer: the round table everybody walks past, and two suits of armour that are only marble.
        b.Prop("foyer.table", Foyer, new Vector3(21.2f, 0f, 11.2f), new Vector3(22.8f, 0.8f, 12.8f), "wood_polished", 1.2f);
        b.Prop("foyer.flowers", Foyer, new Vector3(21.7f, 0.8f, 11.7f), new Vector3(22.3f, 1.5f, 12.3f), "foliage", 0.8f);
        b.Prop("foyer.plinth.w", Foyer, new Vector3(16.3f, 0f, 14.6f), new Vector3(17f, 1.9f, 15.3f), "marble_dark", 1f);
        b.Prop("foyer.plinth.e", Foyer, new Vector3(27f, 0f, 14.6f), new Vector3(27.7f, 1.9f, 15.3f), "marble_dark", 1f);
        b.Prop("vestibule.door", Vestibule, new Vector3(20.8f, 0f, 0.02f), new Vector3(23.2f, 2.8f, 0.12f), "door_ornate", 2.8f);
        b.Prop("ring.table.n", RingNorth, new Vector3(28f, 0f, 4.55f), new Vector3(30f, 0.85f, 5.1f), "wood_polished", 1f);
        b.Prop("ring.table.s", RingSouth, new Vector3(25f, 0f, 24.9f), new Vector3(27f, 0.85f, 25.45f), "wood_polished", 1f);

        // The study: a desk with the lamp on it, books on every wall, and by one stretch of them a bust.
        b.Prop("study.desk", Study, new Vector3(4.6f, 0f, 5.6f), new Vector3(7f, 0.85f, 6.8f), "wood_polished", 1.4f);
        b.Prop("study.lamp.shade", Study, new Vector3(5.65f, 0.85f, 6.05f), new Vector3(5.95f, 1.2f, 6.35f), "lamp_green_glow", 0.4f);
        foreach ((int n, float x0, float x1) in ((int, float, float)[])[(1, 0.5f, 2.2f), (2, 4.2f, 6.4f), (3, 8.4f, 11.2f)])
        {
            b.Prop($"study.books.n{n}", Study, new Vector3(x0, 0f, 0.05f), new Vector3(x1, 2.4f, 0.45f), "bookshelf", 1.2f);
        }

        b.Prop("study.books.w1", Study, new Vector3(0.05f, 0f, 0.6f), new Vector3(0.45f, 2.4f, 4.3f), "bookshelf", 1.2f);
        b.Prop("study.books.w2", Study, new Vector3(0.05f, 0f, 7.9f), new Vector3(0.45f, 2.4f, 11.6f), "bookshelf", 1.2f);
        b.Prop("study.plinth", Study, new Vector3(0.1f, 0f, 6.85f), new Vector3(0.6f, 1.15f, 7.35f), "marble_dark", 0.8f);
        b.Scenery("study.bust.neck", Study, new Vector3(0.27f, 1.15f, 7.02f), new Vector3(0.43f, 1.32f, 7.18f), "marble_wall", 0.5f);
        b.Scenery("study.bust.head", Study, new Vector3(0.22f, 1.32f, 6.96f), new Vector3(0.48f, 1.62f, 7.24f), "marble_wall", 0.5f);
        b.Prop("study.sofa", Study, new Vector3(9.4f, 0f, 2.6f), new Vector3(10.4f, 0.8f, 5f), "cloth_green", 1f);

        // The morning room, the greenhouse's benches, the gallery's walls and the kitchen.
        b.Prop("morning.sofa", Morning, new Vector3(4f, 0f, 15f), new Vector3(7f, 0.8f, 16f), "cloth_red", 1f);
        b.Prop("morning.table", Morning, new Vector3(4.6f, 0f, 17f), new Vector3(6.4f, 0.45f, 18f), "wood_polished", 1f);
        b.Prop("morning.piano", Morning, new Vector3(0.6f, 0f, 18.6f), new Vector3(2.2f, 1.1f, 20.8f), "cloth_black", 1f);
        for (int i = 0; i < 3; i++)
        {
            float x = 1.4f + i * 3.4f;
            b.Prop($"greenhouse.bench.{i + 1}", Greenhouse, new Vector3(x, 0f, 26.4f), new Vector3(x + 1.1f, 0.85f, 33f), "wood_dark", 1f);
            b.Scenery($"greenhouse.plants.{i + 1}", Greenhouse, new Vector3(x + 0.05f, 0.85f, 26.5f), new Vector3(x + 1.05f, 1.7f, 32.9f), i == 1 ? "fern" : "foliage", 1f);
        }

        string[] paintings = ["painting_landscape", "painting_portrait", "painting_still"];
        for (int i = 0; i < 6; i++)
        {
            float z = 1.6f + i * 2.3f;
            b.Scenery($"gallery.picture.{i + 1}", Gallery, new Vector3(43.93f, 1f, z), new Vector3(43.98f, 2.4f, z + 1.4f), paintings[i % 3], 1.4f);
        }

        b.Prop("gallery.wall", Gallery, new Vector3(37.8f, 0f, 3f), new Vector3(38.2f, 2.6f, 7.4f), "wall_damask", 2f);
        b.Scenery("gallery.wall.picture", Gallery, new Vector3(37.74f, 1f, 4.4f), new Vector3(37.79f, 2.3f, 6f), "painting_portrait", 1.4f);
        b.Prop("gallery.bench", Gallery, new Vector3(37.2f, 0f, 10f), new Vector3(38.8f, 0.45f, 10.6f), "cloth_red", 1f);
        b.Prop("kitchen.range", Kitchen, new Vector3(43.1f, 0f, 18f), new Vector3(43.9f, 0.95f, 24f), "range_front", 0.95f);
        b.Prop("kitchen.table", Kitchen, new Vector3(36.8f, 0f, 21f), new Vector3(39.2f, 0.9f, 26f), "wood_polished", 1.4f);
        b.Prop("salon.sofa.w", Salon, new Vector3(18f, 0f, 27.4f), new Vector3(19f, 0.8f, 30f), "cloth_red", 1f);
        b.Prop("salon.sofa.e", Salon, new Vector3(25f, 0f, 27.4f), new Vector3(26f, 0.8f, 30f), "cloth_red", 1f);
        b.Scenery("salon.rug", Salon, new Vector3(19.4f, 0f, 27f), new Vector3(24.6f, 0.02f, 30.6f), "rug", 2f);
    }

    private static void FurnishUpstairs(LevelBuilder b)
    {
        Bed(b, "bed.1", BedNorth, 0.2f, 3f, 2.3f, 4.6f, 0.12f);
        Bed(b, "bed.2", BedWest, 0.2f, 14f, 2.3f, 15.6f, 0.12f);
        Bed(b, "bed.master", Master, 27.4f, 26f, 29.4f, 28.2f, 27.32f);
        Bed(b, "bed.guest", Guest, 41.6f, 15f, 43.8f, 16.6f, 43.88f);
        b.Prop("bed.1.wardrobe", BedNorth, new Vector3(6f, UpperY, 0.1f), new Vector3(8f, UpperY + 2.1f, 0.8f), "wood_dark", 1.4f);
        b.Prop("bed.2.wardrobe", BedWest, new Vector3(6f, UpperY, 19.2f), new Vector3(8f, UpperY + 2.1f, 19.9f), "wood_dark", 1.4f);
        b.Prop("master.dresser", Master, new Vector3(13f, UpperY, 25.9f), new Vector3(15.4f, UpperY + 0.9f, 26.5f), "wood_polished", 1.2f);
        b.Prop("master.table", Master, new Vector3(30.2f, UpperY, 30.2f), new Vector3(31f, UpperY + 0.7f, 31f), "wood_polished", 0.8f);
        b.Prop("guest.table", Guest, new Vector3(42.4f, UpperY, 13.2f), new Vector3(43.2f, UpperY + 0.7f, 14f), "wood_polished", 0.8f);
        b.Prop("guest.desk", Guest, new Vector3(36f, UpperY, 12.4f), new Vector3(38f, UpperY + 0.8f, 13.1f), "wood_polished", 1.2f);

        // On the landing: something to get down behind on each side of it.
        b.Prop("landing.chest.n", UpperNorth, new Vector3(21f, UpperY, 4.55f), new Vector3(22.8f, UpperY + 1.2f, 5.25f), "wood_polished", 1.2f);
        b.Prop("landing.chest.e", UpperEast, new Vector3(31.25f, UpperY, 13f), new Vector3(31.95f, UpperY + 1.2f, 14.8f), "wood_polished", 1.2f);

        // The store and the linen room: shelves in rows, to go round.
        b.Prop("store.shelf.1", UpperStore, new Vector3(3f, UpperY, 23f), new Vector3(3.6f, UpperY + 2f, 28f), "shelf_goods", 2f);
        b.Prop("store.shelf.2", UpperStore, new Vector3(7f, UpperY, 25f), new Vector3(7.6f, UpperY + 2f, 30f), "shelf_goods", 2f);
        b.Prop("linen.shelf.1", Linen, new Vector3(36f, UpperY, 25f), new Vector3(36.6f, UpperY + 2f, 30f), "shelf_goods", 2f);
        b.Prop("linen.shelf.2", Linen, new Vector3(40f, UpperY, 23f), new Vector3(40.6f, UpperY + 2f, 28f), "shelf_goods", 2f);

        // The security room: a wall of screens, a desk before them, and the racks the alarms run on.
        b.Prop("security.screens", Security, new Vector3(35f, UpperY + 0.8f, 0.05f), new Vector3(41f, UpperY + 2.4f, 0.4f), "monitors", 1.6f);
        b.Prop("security.desk", Security, new Vector3(35f, UpperY, 0.05f), new Vector3(41f, UpperY + 0.8f, 1f), "console", 0.8f);
        b.Prop("security.rack.1", Security, new Vector3(43.1f, UpperY, 3f), new Vector3(43.9f, UpperY + 2f, 5f), "server_rack", 2f);
        b.Prop("security.rack.2", Security, new Vector3(43.1f, UpperY, 7f), new Vector3(43.9f, UpperY + 2f, 9f), "server_rack", 2f);
        b.Prop("security.table", Security, new Vector3(36.4f, UpperY, 6f), new Vector3(38.4f, UpperY + 0.75f, 7.2f), "bench_clutter", 1f);

        // The attic: what three generations could not throw away.
        (float X, float Z, float Wide, float Deep, float High, string Texture)[] things =
            [(4f, 26f, 1.6f, 1f, 0.9f, "luggage"), (10f, 28f, 1f, 1.8f, 1.6f, "wood_dark"), (12f, 20f, 2f, 1f, 1.2f, "crate_wood"), (19f, 26f, 1f, 2f, 1.7f, "cloth_white"), (24f, 21f, 1.6f, 1f, 1.1f, "luggage"), (31f, 24f, 1f, 2.4f, 1.8f, "cloth_white"), (38f, 18f, 2f, 1f, 1f, "crate_wood")];
        for (int i = 0; i < things.Length; i++)
        {
            (float x, float z, float wide, float deep, float high, string texture) = things[i];
            b.Prop($"attic.thing.{i + 1}", Attic, new Vector3(x, AtticY, z), new Vector3(x + wide, AtticY + high, z + deep), texture, 1.2f);
        }

        b.Prop("attic.tank", AtticNorth, new Vector3(29f, AtticY, 1f), new Vector3(31.4f, AtticY + 1.5f, 3.4f), "boiler_grey", 1.5f);
    }

    private static void FurnishBasement(LevelBuilder b)
    {
        for (int i = 0; i < 3; i++)
        {
            float z = 12.2f + i * 3f;
            b.Prop($"b.rack.{i + 1}", Cellar, new Vector3(3f, BaseY, z), new Vector3(9.6f, BaseY + 1.9f, z + 0.6f), "wine_rack", 1.6f);
        }

        (float X, float Z, float High)[] crates = [(1.4f, 24f, 1.2f), (3f, 28.4f, 1.8f), (6.6f, 25.6f, 1.2f), (9.4f, 29f, 1.2f), (10.4f, 24f, 1.8f)];
        for (int i = 0; i < crates.Length; i++)
        {
            (float x, float z, float high) = crates[i];
            b.Prop($"b.crate.{i + 1}", Crates, new Vector3(x, BaseY, z), new Vector3(x + 1.6f, BaseY + high, z + 1.4f), "crate_stencil", 1.4f);
        }

        // Operations: a map table, and consoles along the north wall.
        b.Prop("b.ops.consoles", Operations, new Vector3(19f, BaseY, 4.1f), new Vector3(29f, BaseY + 1.1f, 4.9f), "console", 1.1f);
        b.Prop("b.ops.screens", Operations, new Vector3(20f, BaseY + 1.3f, 4.02f), new Vector3(28f, BaseY + 2.7f, 4.12f), "monitors", 1.4f);
        b.Prop("b.ops.table", Operations, new Vector3(22.4f, BaseY, 8.2f), new Vector3(25.6f, BaseY + 0.9f, 10.2f), "plans_map", 2f);
        b.Prop("b.ops.tapes", Operations, new Vector3(30f, BaseY, 11f), new Vector3(30.9f, BaseY + 2f, 13.6f), "tape_drive", 1.4f);
        b.Prop("b.stores.1", Stores, new Vector3(20f, BaseY, 16f), new Vector3(20.8f, BaseY + 2f, 21f), "shelf_goods", 2f);
        b.Prop("b.stores.2", Stores, new Vector3(27f, BaseY, 15.6f), new Vector3(29f, BaseY + 1.3f, 17f), "crate_metal", 1.3f);
        b.Prop("b.quarters.bunks", Quarters, new Vector3(41.8f, BaseY, 6f), new Vector3(43.8f, BaseY + 1.8f, 12f), "blanket", 1.4f);
        b.Prop("b.quarters.table", Quarters, new Vector3(35.6f, BaseY, 12f), new Vector3(38f, BaseY + 0.8f, 13.4f), "wood_dark", 1f);
        b.Prop("b.quarters.lockers", Quarters, new Vector3(35f, BaseY, 22.3f), new Vector3(41f, BaseY + 1.9f, 22.9f), "lockers", 1.9f);

        // The long table, laid for eight: three chairs a side and one at each end, one of them lower than the rest.
        b.Prop("b.table", TableRoom, new Vector3(23.4f, BaseY, 26.7f), new Vector3(30.6f, BaseY + 0.78f, 28.3f), "wood_polished", 1.6f);
        List<(float X, float Z)> places = [(22.8f, 27.5f), (31.2f, 27.5f)];
        for (int i = 0; i < 3; i++)
        {
            places.Add((25.5f + i * 1.75f, 25.8f));
            places.Add((25.5f + i * 1.75f, LowChair.Z));
        }

        for (int i = 0; i < places.Count; i++)
        {
            (float x, float z) = places[i];
            float back = i == 3 ? 0.72f : 1.15f, seat = i == 3 ? 0.32f : 0.48f;
            b.Prop($"b.chair.{i + 1}", TableRoom, new Vector3(x - 0.26f, BaseY, z - 0.26f), new Vector3(x + 0.26f, BaseY + seat, z + 0.26f), "cloth_black", 0.6f);
            (Vector3 min, Vector3 max) = i < 2
                ? (new Vector3(i == 0 ? x - 0.3f : x + 0.22f, BaseY, z - 0.26f), new Vector3(i == 0 ? x - 0.22f : x + 0.3f, BaseY + back, z + 0.26f))
                : (new Vector3(x - 0.26f, BaseY, z < 27f ? z - 0.3f : z + 0.22f), new Vector3(x + 0.26f, BaseY + back, z < 27f ? z - 0.22f : z + 0.3f));
            b.Prop($"b.chair.{i + 1}.back", TableRoom, min, max, "cloth_black", 0.6f);
            Vector2 card = Vector2.Clamp(new Vector2(x, z), new Vector2(23.8f, 27.1f), new Vector2(30.2f, 27.9f));
            b.Scenery($"b.place.{i + 1}", TableRoom, new Vector3(card.X - 0.2f, BaseY + 0.78f, card.Y - 0.2f), new Vector3(card.X + 0.2f, BaseY + 0.8f, card.Y + 0.2f), "place_setting", 0.4f);
        }

        b.Prop("b.table.sideboard", TableRoom, new Vector3(33f, BaseY, 23.4f), new Vector3(36f, BaseY + 1f, 24f), "wood_polished", 1.2f);
    }
}
