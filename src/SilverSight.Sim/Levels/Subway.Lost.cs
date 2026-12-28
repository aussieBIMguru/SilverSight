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
        // They stand as high as the panel and in the same courses, so that it is the hand that gives it away and not the wall.
        Show(b, LostSouth, "tiles.w", y, 164f, 32.94f, 204.3f, 32.99f, 0f, 2.3f, "wall_tiles", 2.3f);
        Show(b, LostSouth, "tiles.e", y, 205.7f, 32.94f, 210f, 32.99f, 0f, 2.3f, "wall_tiles", 2.3f);
        Show(b, LostSouth, "handprint", y, 205.9f, 32.92f, 206.5f, 32.93f, 1f, 1.6f, "handprint", 0.6f);

        // The search party's camp: stores, a table of drills and drawings, tarpaulins, a generator, and lamps on stands.
        Table(b, LostSouth, "table", y, 185.6f, 30.4f, 188.4f, 31.6f);
        Show(b, LostSouth, "table.map", y, 187.2f, 30.5f, 188.3f, 31.5f, 0.8f, 0.81f, "plans_map", 1f);
        b.Crate("camp.crate.1", LostSouth, new Vector3(178.8f, y, 31f), new Vector3(180.4f, y + 1f, 32.4f));
        b.Crate("camp.crate.2", LostSouth, new Vector3(191.2f, y, 31.4f), new Vector3(192.6f, y + 1.3f, 32.8f));
        b.Crate("camp.crate.3", LostSouth, new Vector3(196.6f, y, 24.6f), new Vector3(197.9f, y + 1.2f, 25.9f));
        Solid(b, LostSouth, "generator", y, 169.6f, 31.2f, 172f, 32.6f, 0f, 1.2f, "engine", 1.2f);
        Show(b, LostSouth, "scratch", y, 170.6f, 32.92f, 171f, 32.935f, 1.25f, 1.65f, "symbol_scratched", 0.4f);
        Sacks(b, LostSouth, "sacks", y, 200.4f, 24.4f, 202.2f, 25f, 0.95f);
        b.Crate("camp.crate.4", LostNorth, new Vector3(173.4f, y, 9f), new Vector3(174.8f, y + 1.3f, 10.4f));
        b.Crate("camp.crate.5", LostNorth, new Vector3(188.6f, y, 17.2f), new Vector3(190f, y + 1.2f, 18.4f));
        Sacks(b, LostNorth, "sacks", y, 180.4f, 17.4f, 182.4f, 18f, 0.95f);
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
        for (int i = 0; i < Tins.Length; i++)
        {
            float z = Tins[i].Z;
            Show(b, WayIn, $"wire.{i}", y, 203f, z, 207f, z + 0.02f, 0.2f, 0.22f, "gun_steel");
            for (int tin = 0; tin < 3; tin++)
            {
                float x = 203.7f + tin * 1.2f;
                Show(b, WayIn, $"tin.{i}.{tin}", y, x, z - 0.05f, x + 0.1f, z + 0.07f, 0.06f, 0.2f, tin == 1 ? "cloth_red" : "gun_silver");
            }
        }

        Show(b, WayIn, "notice", y, 203.02f, 34.4f, 203.06f, 35.4f, 1.1f, 2.1f, "notice_wires", 1f);
        Show(b, WayIn, "notice.2", y, 206.94f, 39.6f, 206.98f, 40.6f, 1.1f, 2.1f, "notice_pemberton", 1f);

        DressShelter(b);
        DressHome(b);

        // The hall with the wall that opens: posts, crates and sandbags to be behind, and two dark holes overhead.
        Vent(b, DoorHall, DoorVents[0].X, DoorVents[0].Y, DoorHallTop);
        Vent(b, DoorHall, DoorVents[1].X, DoorVents[1].Y, DoorHallTop);
        foreach (float x in (float[])[184f, 191.4f])
        {
            Post(b, DoorHall, y, x, 48f, DoorHallTop, "wall_tiles", 0.45f);
            Post(b, DoorHall, y, x, 52.4f, DoorHallTop, "wall_tiles", 0.45f);
        }

        Sacks(b, DoorHall, "sacks.1", y, 182.2f, 51.8f, 182.9f, 54.2f, 0.95f);
        Sacks(b, DoorHall, "sacks.2", y, 182.2f, 45.6f, 182.9f, 47.6f, 0.95f);

        // The wall the door is in, tiled in the door's own courses.
        Show(b, DoorHall, "wall.n", y, 180.01f, 43f, 180.04f, 49.25f, 0f, 2.4f, "wall_tiles", 2.4f);
        Show(b, DoorHall, "wall.s", y, 180.01f, 50.75f, 180.04f, 57f, 0f, 2.4f, "wall_tiles", 2.4f);
        Solid(b, DoorHall, "tank", y, 187f, 55f, 189f, 57f, 0f, 2.2f, "fuel_tank", 2f);
        b.Crate("door.crate.1", DoorHall, new Vector3(187.4f, y, 49.4f), new Vector3(188.6f, y + 1.2f, 50.6f), shots: 12);
        b.Crate("door.crate.2", DoorHall, new Vector3(181f, y, 55.4f), new Vector3(182.2f, y + 1.2f, 56.6f));
        Show(b, DoorHall, "bell.plate", y, 180.02f, 48.15f, 180.07f, 48.65f, 1.15f, 1.65f, "brass_bell", 0.5f);
        Show(b, DoorHall, "notice", y, 180.02f, 46.6f, 180.06f, 47.6f, 1.1f, 2.1f, "notice_bell", 1f);
    }
}
