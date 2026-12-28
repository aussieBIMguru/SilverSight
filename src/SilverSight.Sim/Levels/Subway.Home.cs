using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Where Quill has been living: the old shelter behind the tiles, the little room between the two doors, and the
// workshop at the end of it, which is what the whole mission has been looking for.
public static partial class Subway
{
    /// <summary>The wires across the way in, with tins on them.</summary>
    private static readonly WireDef[] Tins = [new(WayIn, 35.4f, 0.3f), new(WayIn, 37.8f, 0.3f), new(WayIn, 40.2f, 0.3f)];

    private static void DressShelter(LevelBuilder b)
    {
        const float y = PlatformY;

        // Bunks three high down one side, with their mattresses; one has been slept in, and has a lamp by it.
        for (int i = 0; i < 4; i++)
        {
            float z = 44f + i * 3.2f;
            for (int tier = 0; tier < 3; tier++)
            {
                float at = 0.4f + tier * 0.85f;
                bool used = i == 1 && tier == 0;
                Solid(b, Bunks, $"bunk.{i}.{tier}", y, 209.6f, z, 210.9f, z + 2.1f, at, at + 0.06f, "iron_green", 1.2f);
                Show(b, Bunks, $"bunk.{i}.{tier}.mattress", y, 209.66f, z + 0.06f, 210.86f, z + 2.04f, at + 0.06f, at + 0.2f, used ? "blanket" : "cloth_khaki", 1.2f);
                Show(b, Bunks, $"bunk.{i}.{tier}.pillow", y, 209.8f, z + 0.1f, 210.7f, z + 0.5f, at + 0.2f, at + (used ? 0.36f : 0.28f), used ? "cloth_white" : "cloth_grey");
            }

            foreach (float corner in (float[])[z, z + 2.04f])
            {
                Show(b, Bunks, FormattableString.Invariant($"bunk.{i}.post.{corner:0.0}"), y, 209.56f, corner, 209.62f, corner + 0.06f, 0f, 2.3f, "iron_green");
            }
        }

        Show(b, Bunks, "bedside", y, 209.7f, 49.5f, 210.3f, 50f, 0f, 0.5f, "crate_wood", 0.6f);
        Show(b, Bunks, "bedside.lamp", y, 209.92f, 49.68f, 210.08f, 49.84f, 0.5f, 0.78f, "lamp_glow", 0.3f);
        Show(b, Bunks, "bedside.book", y, 209.76f, 49.6f, 209.9f, 49.85f, 0.5f, 0.56f, "cloth_red");
        b.Lamp("shelter.bedside", Bunks, new Vector3(209.4f, 1.1f, 49.4f), Warm, 4.5f);

        Table(b, Bunks, "desk", y, 197.2f, 54.6f, 200.4f, 56.2f, 0.78f);
        Show(b, Bunks, "desk.radio", y, 197.4f, 55.4f, 198.1f, 56f, 0.78f, 1.16f, "tape_drive", 0.7f);
        Show(b, Bunks, "desk.papers", y, 198.4f, 55f, 199f, 55.5f, 0.78f, 0.79f, "papers_loose", 0.6f);
        Show(b, Bunks, "desk.mug", y, 199.9f, 55.9f, 200f, 56f, 0.78f, 0.9f, "cloth_white");

        // The kettle everybody talks about: a brass body, a lid, a spout, a handle over the top, and steam.
        Solid(b, Bunks, "stove", y, 203f, 56f, 204.2f, 57f, 0f, 0.9f, "range_front", 0.92f);
        Show(b, Bunks, "kettle", y, 203.42f, 56.3f, 203.76f, 56.64f, 0.9f, 1.12f, "brass", 0.5f);
        Show(b, Bunks, "kettle.lid", y, 203.5f, 56.38f, 203.68f, 56.56f, 1.12f, 1.17f, "gun_black");
        Show(b, Bunks, "kettle.spout", y, 203.26f, 56.43f, 203.42f, 56.51f, 1.02f, 1.1f, "brass", 0.5f);
        Show(b, Bunks, "kettle.handle", y, 203.44f, 56.45f, 203.74f, 56.49f, 1.24f, 1.28f, "gun_black");
        Show(b, Bunks, "kettle.handle.w", y, 203.44f, 56.45f, 203.47f, 56.49f, 1.12f, 1.24f, "gun_black");
        Show(b, Bunks, "kettle.handle.e", y, 203.71f, 56.45f, 203.74f, 56.49f, 1.12f, 1.24f, "gun_black");

        // Socks, on a line, where they have been asked to be.
        Show(b, Bunks, "line", y, 198f, 47.99f, 208f, 48.01f, 2.3f, 2.32f, "cloth_white");
        for (int i = 0; i < 7; i++)
        {
            float x = 199f + i * 1.15f;
            string wool = i % 3 == 0 ? "cloth_red" : i % 3 == 1 ? "cloth_grey" : "cloth_khaki";
            Show(b, Bunks, $"sock.{i}", y, x, 47.98f, x + 0.12f, 48.03f, 1.94f, 2.3f, wool);
            Show(b, Bunks, $"sock.{i}.foot", y, x, 47.98f, x + 0.24f, 48.03f, 1.86f, 1.97f, wool);
        }

        Solid(b, Bunks, "shelves", y, 197f, 44f, 197.5f, 47.6f, 0f, 2.1f, "shelf_goods", 1.05f);
        Solid(b, Bunks, "chest", y, 204.4f, 49.4f, 206f, 50.4f, 0f, 0.7f, "cargo_case", 0.8f);
        Show(b, Bunks, "notice", y, 200.6f, 56.92f, 201.6f, 56.96f, 1.2f, 2.2f, "notice_kettle", 1f);
    }

    private static void DressHome(LevelBuilder b)
    {
        const float y = PlatformY;

        // Between the doors: a mat, a rack of tools, and eleven locks.
        Show(b, Lobby, "mat", y, 178f, 49.3f, 179.4f, 50.7f, 0f, 0.02f, "rug", 1.4f);
        Solid(b, Lobby, "shelf", y, 174.6f, 52.5f, 178.6f, 53f, 0f, 1.8f, "toolboard", 1.8f);
        for (int i = 0; i < 11; i++)
        {
            Show(b, Lobby, $"lock.{i}", y, 179.52f, 51.1f, 179.58f, 51.3f, 0.12f + i * 0.2f, 0.26f + i * 0.2f, i % 2 == 0 ? "brass" : "gun_steel");
        }

        Bench(b, Lobby, "bench", y, 175f, 47.1f, 2.4f);
        Show(b, Lobby, "boots", y, 177.7f, 47.3f, 178.2f, 47.6f, 0f, 0.3f, "cloth_black");

        // The front of the workshop. What he has been posting, stacked and tied; two chairs' worth of company; two coats.
        for (int i = 0; i < 9; i++)
        {
            // Brown paper, each tied both ways, and no two the same size.
            float x = 167.2f + i % 4 * 0.95f, z = 44.25f + i % 2 * 0.12f, low = i < 4 ? 0f : i < 7 ? 0.5f : 0.9f, high = low + (i < 4 ? 0.5f : 0.4f);
            float x0 = x + (i >= 4 ? 0.3f : 0f), x1 = x0 + 0.7f, z1 = z + 0.6f;
            Solid(b, Shop, $"parcel.{i}", y, x0, z, x1, z1, low, high, "cloth_khaki", 1.6f);
            Show(b, Shop, $"parcel.{i}.string", y, x0 + 0.32f, z - 0.01f, x0 + 0.36f, z1 + 0.01f, low, high + 0.01f, "cloth_white");
            Show(b, Shop, $"parcel.{i}.label", y, x0 + 0.08f, z1, x0 + 0.26f, z1 + 0.01f, low + 0.12f, low + 0.26f, "paper", 0.3f);
        }

        Show(b, Shop, "rug", y, 167.4f, 48.4f, 172f, 51.6f, 0f, 0.012f, "carpet_red", 2f);
        Table(b, Shop, "tea", y, 168.6f, 52.6f, 170f, 53.6f, 0.62f);
        Show(b, Shop, "tea.pot", y, 169.1f, 52.95f, 169.4f, 53.2f, 0.62f, 0.86f, "brass", 0.5f);
        Show(b, Shop, "tea.cup.1", y, 168.8f, 53.2f, 168.9f, 53.3f, 0.62f, 0.72f, "cloth_white");
        Show(b, Shop, "tea.cup.2", y, 169.7f, 52.9f, 169.8f, 53f, 0.62f, 0.72f, "cloth_white");
        Solid(b, Shop, "bench", y, 167f, 55f, 173f, 56f, 0f, 0.92f, "bench_clutter", 1.6f);
        Show(b, Shop, "tools", y, 167f, 55.94f, 173f, 55.98f, 1.1f, 2.5f, "toolboard", 1.4f);
        Solid(b, Shop, "books", y, 173.1f, 44.4f, 173.6f, 48.2f, 0f, 2.2f, "bookshelf", 1.1f);
        Show(b, Shop, "coats.rail", y, 173.5f, 52f, 173.56f, 54.6f, 1.9f, 1.98f, "wood_dark");
        Show(b, Shop, "coat.quill", y, 173.3f, 52.2f, 173.54f, 52.8f, 0.7f, 1.9f, "coat_rust", 1.2f);
        Show(b, Shop, "coat.pemberton", y, 173.3f, 53.2f, 173.54f, 53.9f, 0.5f, 1.9f, "coat_mac", 1.4f);

        // His own end: a bench under two hanging lamps, a wall of clocks that disagree, and things not finished yet.
        Solid(b, Den, "bench", y, 160.2f, 45f, 161.3f, 55f, 0f, 0.92f, "wood_dark", 1.6f);
        Show(b, Den, "bench.top", y, 160.15f, 44.95f, 161.36f, 55.05f, 0.92f, 0.97f, "wood_polished", 1.4f);
        for (int i = 0; i < 2; i++)
        {
            float z = 47f + i * 6f;
            Show(b, Den, $"hang.{i}.cord", y, 161.39f, z - 0.01f, 161.41f, z + 0.01f, 2.4f, 3.2f, "gun_black");
            Show(b, Den, $"hang.{i}.shade", y, 161.1f, z - 0.3f, 161.7f, z + 0.3f, 2.28f, 2.42f, "iron_green");
            Show(b, Den, $"hang.{i}.bulb", y, 161.3f, z - 0.1f, 161.5f, z + 0.1f, 2.2f, 2.28f, "lamp_glow", 0.3f);
        }

        for (int i = 0; i < 9; i++)
        {
            float size = 0.42f + i * 5 % 4 * 0.14f, z = 45.3f + i * 1.08f, low = 1.35f + i * 7 % 3 * 0.42f;
            Show(b, Den, $"clock.{i}", y, 160.01f, z, 160.07f, z + size, low, low + size, "wall_clock", size);
        }

        // A case with its lid up, a thing of brass and springs, a row of small drawers, a drawing with a stone on it.
        Show(b, Den, "work.case", y, 160.5f, 46.1f, 161f, 46.9f, 0.97f, 1.09f, "suit_evening", 0.8f);
        Show(b, Den, "work.case.lid", y, 160.44f, 46.1f, 160.5f, 46.9f, 0.97f, 1.45f, "suit_evening", 0.8f);
        Show(b, Den, "work.case.inside", y, 160.56f, 46.18f, 160.94f, 46.82f, 1.09f, 1.1f, "cloth_red");
        for (int i = 0; i < 4; i++)
        {
            Show(b, Den, $"work.engine.{i}", y, 160.5f + i * 0.04f, 48.5f + i * 0.18f, 160.9f - i * 0.05f, 48.62f + i * 0.18f, 0.97f, 1.4f - i * 0.09f, i % 2 == 0 ? "brass" : "gun_steel", 0.5f);
        }

        Show(b, Den, "work.shaft", y, 160.66f, 48.3f, 160.74f, 49.5f, 1.12f, 1.2f, "gun_silver");
        Show(b, Den, "work.drawers", y, 160.2f, 50.9f, 160.6f, 52.5f, 0.97f, 1.6f, "card_index", 0.8f);
        Show(b, Den, "work.drawing", y, 160.6f, 53.2f, 161.2f, 54.2f, 0.97f, 0.98f, "blueprint", 1f);
        Show(b, Den, "work.stone", y, 160.7f, 53.3f, 160.8f, 53.4f, 0.98f, 1.06f, "gun_black");
        Show(b, Den, "drawings", y, 160.4f, 55.94f, 163.4f, 55.98f, 0.9f, 2.4f, "blueprint", 1.5f);

        // The bed he hasn't been using, and the second kettle.
        Solid(b, Den, "bed", y, 162f, 44.2f, 164.2f, 45.2f, 0.3f, 0.42f, "iron_green", 1f);
        Show(b, Den, "bed.blanket", y, 162.05f, 44.24f, 163.7f, 45.16f, 0.42f, 0.56f, "blanket", 1.2f);
        Show(b, Den, "bed.pillow", y, 163.72f, 44.35f, 164.14f, 45.05f, 0.42f, 0.62f, "cloth_white");
        Show(b, Den, "bed.feet", y, 162.1f, 44.3f, 162.2f, 45.1f, 0f, 0.3f, "iron_green");
        Show(b, Den, "bed.head", y, 164.12f, 44.2f, 164.2f, 45.2f, 0f, 1f, "iron_green");
        Solid(b, Den, "stove", y, 164.4f, 55.1f, 165.4f, 56f, 0f, 0.9f, "range_front", 0.92f);
        Show(b, Den, "stove.kettle", y, 164.7f, 55.4f, 165f, 55.7f, 0.9f, 1.12f, "gun_steel");
        Show(b, Den, "rug", y, 162.4f, 48.4f, 165.4f, 51.6f, 0f, 0.012f, "carpet_red", 2f);
    }
}