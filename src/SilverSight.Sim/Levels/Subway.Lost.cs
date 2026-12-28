using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the lost station and in Quill's tunnels. The station is a hall of arches with the search
// party's camp along it; the tunnels are an old shelter somebody has been living in.
public static partial class Subway
{
    private static void DressLost(LevelBuilder b)
    {
        const float y = PlatformY;

        // Two rows of great square piers, tiled to the shoulder, and a rib of iron over each pair.
        foreach (float x in (float[])[168.5f, 177f, 185.5f, 194f, 202.5f])
        {
            Pier(LostNorth, x, 11.8f);
            Pier(LostNorth, x, 18f);
            Pier(LostSouth, x, 25.6f);
            Pier(LostSouth, x + 4f, 30.6f);
        }

        Edge(b, LostNorth, "edge", 164f, 210f, SouthZ0, false);
        Edge(b, LostSouth, "edge", 164f, 210f, SouthZ1, true);
        Vent(b, LostNorth, ShaftNorth.X, ShaftNorth.Y, LostTop, 0.8f);
        Vent(b, LostSouth, ShaftSouth.X, ShaftSouth.Y, LostTop, 0.8f);
        foreach (float x in (float[])[172f, 189f])
        {
            Show(b, LostNorth, FormattableString.Invariant($"name.{x:0}"), y, x, 8.02f, x + 4.2f, 8.08f, 2f, 3.05f, "sign_lost", 4.2f);
            Show(b, LostSouth, FormattableString.Invariant($"name.{x:0}"), y, x, 32.92f, x + 4.2f, 32.98f, 2f, 3.05f, "sign_lost", 4.2f);
        }

        Posters(b, LostNorth, y, 8.03f, true, [181f, 201f]);
        Posters(b, LostSouth, y, 32.97f, false, [168f, 197f]);

        // Tiles over the lower wall of the south side, one panel of which is not quite like the rest.
        Show(b, LostSouth, "tiles.w", y, 164f, 32.94f, 204.2f, 32.99f, 0f, 1.6f, "wall_tiles", 1.6f);
        Show(b, LostSouth, "tiles.e", y, 205.8f, 32.94f, 210f, 32.99f, 0f, 1.6f, "wall_tiles", 1.6f);
        Show(b, LostSouth, "handprint", y, 205.9f, 32.92f, 206.5f, 32.93f, 1f, 1.6f, "handprint", 0.6f);

        // The search party's camp: stores, a table of drills and drawings, tarpaulins, a generator, and lamps on stands.
        Solid(b, LostSouth, "table", y, 185.6f, 30.4f, 188.4f, 31.6f, 0.72f, 0.8f, "wood_dark", 1.6f);
        Show(b, LostSouth, "table.legs", y, 185.8f, 30.6f, 188.2f, 31.4f, 0f, 0.72f, "gun_black");
        Show(b, LostSouth, "table.map", y, 187.2f, 30.5f, 188.3f, 31.5f, 0.8f, 0.81f, "plans_map", 1f);
        b.Crate("camp.crate.1", LostSouth, new Vector3(178.8f, y, 31f), new Vector3(180.4f, y + 1f, 32.4f));
        b.Crate("camp.crate.2", LostSouth, new Vector3(191.2f, y, 31.4f), new Vector3(192.6f, y + 1.3f, 32.8f));
        b.Crate("camp.crate.3", LostSouth, new Vector3(196.6f, y, 24.6f), new Vector3(197.9f, y + 1.2f, 25.9f));
        Solid(b, LostSouth, "generator", y, 169.6f, 31.2f, 172f, 32.6f, 0f, 1.2f, "engine", 1.2f);
        Show(b, LostSouth, "scratch", y, 170.6f, 32.92f, 171f, 32.935f, 1.25f, 1.65f, "symbol_scratched", 0.4f);
        Solid(b, LostSouth, "sacks", y, 200.4f, 24.4f, 202.2f, 25f, 0f, 0.95f, "sandbags", 1.2f);
        b.Crate("camp.crate.4", LostNorth, new Vector3(173.4f, y, 9f), new Vector3(174.8f, y + 1.3f, 10.4f));
        b.Crate("camp.crate.5", LostNorth, new Vector3(188.6f, y, 17.2f), new Vector3(190f, y + 1.2f, 18.4f));
        Solid(b, LostNorth, "sacks", y, 180.4f, 17.4f, 182.4f, 18f, 0f, 0.95f, "sandbags", 1.2f);
        Solid(b, LostNorth, "tarpaulin", y, 203.6f, 8.6f, 206.4f, 10.4f, 0f, 1.15f, "hatch_tarp", 1.6f);
        Bench(b, LostNorth, "bench", y, 194.6f, 8.2f);
        foreach ((string room, float x, float z) in (ReadOnlySpan<(string, float, float)>)[(LostSouth, 181f, 28.4f), (LostSouth, 199f, 29f), (LostNorth, 177f, 13f), (LostNorth, 197f, 15f)])
        {
            string id = FormattableString.Invariant($"stand.{x:0}");
            Solid(b, room, id, y, x - 0.06f, z - 0.06f, x + 0.06f, z + 0.06f, 0f, 2.3f, "cloth_black");
            Show(b, room, id + ".foot", y, x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f, 0f, 0.06f, "cloth_black");
            Show(b, room, id + ".head", y, x - 0.26f, z - 0.16f, x + 0.26f, z + 0.16f, 2.3f, 2.42f, "lamp_glow");
        }

        void Pier(string room, float x, float z)
        {
            const float half = 0.55f;
            string id = FormattableString.Invariant($"pier.{x:0}.{z:0}");
            Solid(b, room, id, y, x - half, z - half, x + half, z + half, 0f, 2.6f, "wall_tiles", 1.6f);
            Solid(b, room, id + ".up", y, x - half + 0.08f, z - half + 0.08f, x + half - 0.08f, z + half - 0.08f, 2.6f, LostTop, "arch_brick", 3f);
            Show(b, room, id + ".cap", y, x - half - 0.08f, z - half - 0.08f, x + half + 0.08f, z + half + 0.08f, 2.5f, 2.72f, "marble_dark");
        }
    }

    private static void DressQuills(LevelBuilder b)
    {
        const float y = PlatformY;

        // The way in: wires with tins on them, set for somebody who watches their feet, and a word about them.
        for (int i = 0; i < 3; i++)
        {
            float z = 35.4f + i * 2.4f;
            Show(b, WayIn, $"wire.{i}", y, 203f, z, 207f, z + 0.02f, 0.2f, 0.22f, "gun_steel");
            for (int tin = 0; tin < 3; tin++)
            {
                float x = 203.7f + tin * 1.2f;
                Show(b, WayIn, $"tin.{i}.{tin}", y, x, z - 0.05f, x + 0.1f, z + 0.07f, 0.06f, 0.2f, tin == 1 ? "cloth_red" : "gun_silver");
            }
        }

        Show(b, WayIn, "notice", y, 203.02f, 34.4f, 203.06f, 35.4f, 1.1f, 2.1f, "notice_wires", 1f);
        Show(b, WayIn, "notice.2", y, 206.94f, 39.6f, 206.98f, 40.6f, 1.1f, 2.1f, "notice_pemberton", 1f);

        // The shelter: bunks three high down one side, one of them slept in; a desk, a stove, a kettle.
        for (int i = 0; i < 4; i++)
        {
            float z = 44f + i * 3.2f;
            for (int tier = 0; tier < 3; tier++)
            {
                Solid(b, Bunks, $"bunk.{i}.{tier}", y, 209.6f, z, 210.9f, z + 2.1f, 0.4f + tier * 0.85f, 0.5f + tier * 0.85f, i == 1 && tier == 0 ? "blanket" : "cloth_khaki", 1.2f);
            }

            foreach (float corner in (float[])[z, z + 2.04f])
            {
                Show(b, Bunks, FormattableString.Invariant($"bunk.{i}.post.{corner:0.0}"), y, 209.56f, corner, 209.62f, corner + 0.06f, 0f, 2.3f, "iron_green");
            }
        }

        Solid(b, Bunks, "desk", y, 197.2f, 54.6f, 200.4f, 56.2f, 0f, 0.78f, "bench_clutter", 1.6f);
        Solid(b, Bunks, "stove", y, 203f, 56f, 204.2f, 57f, 0f, 0.9f, "range_front", 0.92f);
        Show(b, Bunks, "kettle", y, 203.4f, 56.3f, 203.75f, 56.65f, 0.9f, 1.18f, "brass");
        Solid(b, Bunks, "shelves", y, 197f, 44f, 197.5f, 47.6f, 0f, 2.1f, "shelf_goods", 1.05f);
        Solid(b, Bunks, "chest", y, 204.4f, 48.4f, 206f, 49.4f, 0f, 0.7f, "cargo_case", 0.8f);
        Show(b, Bunks, "notice", y, 200.6f, 56.92f, 201.6f, 56.96f, 1.2f, 2.2f, "notice_kettle", 1f);

        // The hall with the wall that opens: posts, crates and sandbags to be behind, and two dark holes overhead.
        Vent(b, DoorHall, DoorVents[0].X, DoorVents[0].Y, DoorHallTop);
        Vent(b, DoorHall, DoorVents[1].X, DoorVents[1].Y, DoorHallTop);
        foreach (float x in (float[])[184f, 191.4f])
        {
            Post(b, DoorHall, y, x, 48f, DoorHallTop, "wall_tiles", 0.45f);
            Post(b, DoorHall, y, x, 52.4f, DoorHallTop, "wall_tiles", 0.45f);
        }

        Solid(b, DoorHall, "sacks.1", y, 182.2f, 51.8f, 182.9f, 54.2f, 0f, 1f, "sandbags", 1.2f);
        Solid(b, DoorHall, "sacks.2", y, 182.2f, 45.6f, 182.9f, 47.6f, 0f, 1f, "sandbags", 1.2f);
        Solid(b, DoorHall, "tank", y, 187f, 55f, 189f, 57f, 0f, 2.2f, "fuel_tank", 2f);
        b.Crate("door.crate.1", DoorHall, new Vector3(187.4f, y, 49.4f), new Vector3(188.6f, y + 1.2f, 50.6f), shots: 12);
        b.Crate("door.crate.2", DoorHall, new Vector3(181f, y, 55.4f), new Vector3(182.2f, y + 1.2f, 56.6f));
        Show(b, DoorHall, "bell.plate", y, 180f, 48.15f, 180.05f, 48.65f, 1.15f, 1.65f, "brass_bell", 0.5f);
        Show(b, DoorHall, "notice", y, 180f, 46.6f, 180.04f, 47.6f, 1.1f, 2.1f, "notice_bell", 1f);

        // Inside: a mat, a hatstand's worth of coats, and beyond the second door a workshop in a tunnel.
        Show(b, Lobby, "mat", y, 178f, 49.3f, 179.4f, 50.7f, 0f, 0.02f, "rug", 1.4f);
        Solid(b, Lobby, "shelf", y, 174.6f, 52.5f, 178.6f, 53f, 0f, 1.8f, "toolboard", 1.8f);
        for (int i = 0; i < 11; i++)
        {
            Show(b, Lobby, $"lock.{i}", y, 179.52f, 51.1f, 179.58f, 51.3f, 0.12f + i * 0.2f, 0.26f + i * 0.2f, i % 2 == 0 ? "brass" : "gun_steel");
        }

        Solid(b, Den, "bench", y, 160.2f, 45f, 161.4f, 55f, 0f, 0.92f, "bench_clutter", 1.6f);
        Solid(b, Den, "bench.2", y, 164f, 55f, 171f, 56f, 0f, 0.92f, "bench_clutter", 1.6f);
        Show(b, Den, "tools", y, 164f, 55.94f, 171f, 55.98f, 1.1f, 2.5f, "toolboard", 1.4f);
        Solid(b, Den, "books", y, 164f, 44f, 172f, 44.4f, 0f, 2.2f, "bookshelf", 1.1f);
        Show(b, Den, "rug", y, 164.6f, 48f, 169f, 52f, 0f, 0.012f, "rug", 2f);
        Bench(b, Den, "stool", y, 162.8f, 49.75f, 1.2f);
    }
}
