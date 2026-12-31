using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The house as it is seen from the park: a stone front in even bays, a portico under the balcony, and a slate roof with
// a pavilion in the middle, dormers and chimneys (Gavin, 29 Dec 2026: "more stately from outside with an articulated roof").
// All of it is only looked at, and lies in the thickness of the walls or above anywhere that can be stood.
public static partial class Mansion
{
    /// <summary>The roof's heights: its foot behind the parapet, the top of the steep slopes, and the middle pavilion's.</summary>
    private const float SlateFoot = 10.6f, SlateTop = 13.6f, PavilionTop = 16f;

    private static void BuildFront(LevelBuilder b)
    {
        const float back = 31.72f, front = 31.98f, top = 10.3f, eaves = 3f;
        int count = 0;
        void Stone(string room, float x0, float x1, float y0, float y1, float z0 = back, float z1 = front, string texture = "wall_ashlar", float metres = 2.4f) =>
            b.Scenery($"front.{++count}", room, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        Stone(TerraceWest, 12f, 18f, eaves, top);
        Stone(TerraceEast, 26f, 44.3f, eaves, top);
        Stone(Terrace, 18f, 26f, eaves, UpperY, 33.32f, 33.58f);
        Stone(Balcony, 18f, 26f, UpperY + 3f, top);
        Stone(Leads, 0f, 5f, LeadsY + 3f, top);
        Stone(Leads, 8f, 12f, LeadsY + 3f, top);
        Stone(Leads, 5f, 8f, AtticY + 2.5f, top);

        // The two ends of the house, seen over the hedges.
        Stone(TerraceEast, 44.3f, 44.5f, 0f, top, 0f, 32f);
        Stone(GardenNorthWest, -0.3f, -0.05f, eaves, top, 0f, 32f);

        // Bands of dressed stone right across: one at the upper floor, one at the attic, and the cornice with its brackets.
        foreach ((float x0, float x1, string room) in ((float, float, string)[])[(12f, 18f, TerraceWest), (26f, 44.4f, TerraceEast)])
        {
            Stone(room, x0, x1, 3.55f, 3.85f, 31.98f, 32.1f, "marble_wall");
            Stone(room, x0, x1, 7.35f, 7.55f, 31.98f, 32.08f, "marble_wall");
        }

        Stone(TerraceEast, -0.4f, 44.5f, top, SlateFoot, 31.5f, 32.3f, "marble_wall");
        for (float x = 4.8f; x < 37.6f; x += 1.2f)
        {
            Stone(TerraceEast, x, x + 0.3f, top - 0.3f, top, 31.98f, 32.24f, "marble_wall");
        }

        // Corner stones, long and short by turns.
        foreach ((float x, string room) in ((float, string)[])[(12f, TerraceWest), (17.4f, TerraceWest), (26f, TerraceEast), (43.7f, TerraceEast)])
        {
            for (int i = 0; i < 10; i++)
            {
                float wide = i % 2 == 0 ? 0.6f : 0.4f, y = 0.1f + i * 1.02f;
                Stone(room, x == 17.4f || x == 43.7f ? x + 0.6f - wide : x, x == 17.4f || x == 43.7f ? x + 0.6f : x + wide, y, y + 0.9f, 31.98f, 32.05f, "marble_wall");
            }
        }

        // Windows in even bays, each with a sill and a hood. A few have somebody still up behind them.
        (float X, float Y, bool Lit)[] windows =
        [
            (13.6f, UpperY + 0.7f, false), (16.6f, UpperY + 0.7f, true), (28.2f, UpperY + 0.7f, false), (31.4f, UpperY + 0.7f, false), (34.6f, UpperY + 0.7f, false), (37.8f, UpperY + 0.7f, false), (41f, UpperY + 0.7f, false),
            (28.2f, 0.7f, false), (31.4f, 0.7f, false), (34.6f, 0.7f, true), (37.8f, 0.7f, false), (41f, 0.7f, true),
            (13.6f, 8f, false), (16.6f, 8f, false), (28.2f, 8f, false), (31.4f, 8f, true), (34.6f, 8f, false), (1.6f, 5.1f, false), (9.6f, 5.1f, false),
        ];
        foreach ((float x, float y, bool lit) in windows)
        {
            string room = x < 12f ? Leads : x < 18f ? TerraceWest : TerraceEast;
            float high = y is > 7.6f ? 1.4f : 2.1f;
            Stone(room, x - 0.65f, x + 0.65f, y, y + high, 31.99f, 32.05f, lit ? "sash_window_glow" : "sash_window", high);
            Stone(room, x - 0.8f, x + 0.8f, y - 0.14f, y, 31.98f, 32.18f, "marble_wall");
            if (high > 2f)
            {
                Stone(room, x - 0.85f, x + 0.85f, y + high + 0.02f, y + high + 0.18f, 31.98f, 32.2f, "marble_wall");
            }
        }

        // The portico: four pillars from the terrace to the balcony over it.
        foreach (float x in (float[])[18.4f, 20.6f, 23.4f, 25.6f])
        {
            b.Prop($"front.pillar.{x:0}", Terrace, new Vector3(x - 0.25f, 0f, 33.7f), new Vector3(x + 0.25f, 3f, 34.2f), "marble_wall", 1.6f);
            Stone(Terrace, x - 0.36f, x + 0.36f, 2.75f, 3.05f, 33.6f, 34.3f, "marble_wall");
        }

        Stone(Terrace, 17.9f, 26.1f, 3.02f, 3.4f, 33.5f, 34.35f, "marble_wall");
    }

    /// <summary>
    /// The roof: steep slate slopes behind the parapet, stepped back behind the two marksmen, a taller pavilion with a stone gable and a clock in the
    /// middle, dormers between, and chimneys. The flat top of it can't be seen from anywhere the player goes, and is not there.
    /// </summary>
    private static void BuildRoof(LevelBuilder b)
    {
        int count = 0;
        void Face(string texture, float metres, Vector3 facing, params Vector3[] corners) => b.Panel(new PanelDef($"roof.{++count}", TerraceEast, corners, facing, texture, metres));
        void Slates(Vector3 facing, params Vector3[] corners) => Face("roof_slate", 2f, facing, corners);
        void Box(float x0, float z0, float x1, float z1, float y0, float y1, string texture, float metres = 1.5f) => b.Scenery($"roof.{++count}", TerraceEast, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        // The main slope with a cheek at each end, the two wings behind the marksmen, and the ends of the house.
        const float west = 4.4f, east = 37.6f, eaves = 31.5f, set = 1.7f, wing = 27.8f;
        Vector3 south = new(0f, 0.5f, 1f);
        Slates(south, new(west, SlateFoot, eaves), new(east, SlateFoot, eaves), new(east - set, SlateTop, eaves - set), new(west + set, SlateTop, eaves - set));
        Slates(new Vector3(-1f, 0.5f, 0f), new(west, SlateFoot, eaves), new(west + set, SlateTop, eaves - set), new(west + set, SlateTop, 20f), new(west, SlateFoot, 20f));
        Slates(new Vector3(1f, 0.5f, 0f), new(east, SlateFoot, eaves), new(east - set, SlateTop, eaves - set), new(east - set, SlateTop, 20f), new(east, SlateFoot, 20f));
        Slates(south, new(-0.3f, SlateFoot, wing), new(west + set, SlateFoot, wing), new(west + set, SlateTop, wing - set), new(-0.3f + set, SlateTop, wing - set));
        Slates(south, new(east - set, SlateFoot, wing), new(44.4f, SlateFoot, wing), new(44.4f - set, SlateTop, wing - set), new(east - set, SlateTop, wing - set));
        Slates(new Vector3(-1f, 0.5f, 0f), new(-0.3f, SlateFoot, wing), new(-0.3f + set, SlateTop, wing - set), new(-0.3f + set, SlateTop, 2f), new(-0.3f, SlateFoot, 0f));
        Slates(new Vector3(1f, 0.5f, 0f), new(44.4f, SlateFoot, wing), new(44.4f - set, SlateTop, wing - set), new(44.4f - set, SlateTop, 2f), new(44.4f, SlateFoot, 0f));

        // Lead along the ridges.
        Box(west + set - 0.1f, eaves - set - 0.15f, east - set + 0.1f, eaves - set + 0.1f, SlateTop - 0.08f, SlateTop + 0.14f, "roof_felt");
        Box(-0.3f + set, wing - set - 0.15f, west + set, wing - set + 0.1f, SlateTop - 0.08f, SlateTop + 0.14f, "roof_felt");
        Box(east - set, wing - set - 0.15f, 44.4f - set, wing - set + 0.1f, SlateTop - 0.08f, SlateTop + 0.14f, "roof_felt");

        // The pavilion over the balcony: a gable with a clock in it, and a tall roof with a flat crown and a flagstaff.
        const float left = 17.2f, right = 26.8f, middle = (left + right) / 2f, gable = 32.1f, crown = 2.2f;
        Vector3 out1 = Vector3.UnitZ;
        Face("wall_ashlar", 2.4f, out1, new(left, SlateFoot, gable), new(right, SlateFoot, gable), new(middle, 13.4f, gable));
        foreach (float side in (float[])[left - 0.3f, right + 0.3f])
        {
            // The two raking edges of the gable, a hand's breadth proud of it, with their undersides.
            Vector3 foot = new(side, SlateFoot, gable + 0.25f), peak = new(middle, 13.75f, gable + 0.25f), thick = new(0f, 0.32f, 0f), deep = new(0f, 0f, -0.3f);
            Face("marble_wall", 1.2f, out1, foot, peak, peak - thick, foot + new Vector3(side < middle ? 0.5f : -0.5f, 0f, 0f));
            Face("marble_wall", 1.2f, new Vector3(side < middle ? -0.5f : 0.5f, 1f, 0f), foot, peak, peak + deep, foot + deep);
        }

        b.Panel(new PanelDef("roof.clock", TerraceEast, Disc(new Vector3(middle, 11.75f, gable + 0.03f), 0.75f, 16), out1, "wall_clock", 1.5f) { Centred = true });
        Slates(south, new(left, SlateFoot, gable - 0.1f), new(right, SlateFoot, gable - 0.1f), new(right - crown, PavilionTop, gable - crown), new(left + crown, PavilionTop, gable - crown));
        Slates(new Vector3(-1f, 0.5f, 0f), new(left, SlateFoot, gable - 0.1f), new(left + crown, PavilionTop, gable - crown), new(left + crown, PavilionTop, 26f), new(left, SlateFoot, 24f));
        Slates(new Vector3(1f, 0.5f, 0f), new(right, SlateFoot, gable - 0.1f), new(right - crown, PavilionTop, gable - crown), new(right - crown, PavilionTop, 26f), new(right, SlateFoot, 24f));
        Box(left + crown - 0.15f, gable - crown - 0.2f, right - crown + 0.15f, gable - crown + 0.12f, PavilionTop - 0.05f, PavilionTop + 0.22f, "marble_wall");
        for (float x = left + crown; x < right - crown; x += 0.5f)
        {
            Box(x + 0.2f, gable - crown - 0.05f, x + 0.26f, gable - crown, PavilionTop + 0.22f, PavilionTop + 0.7f, "gun_black", 0.4f);
        }

        Box(middle - 0.05f, 28.4f, middle + 0.05f, 28.5f, PavilionTop, 20f, "ceiling_plaster", 1f);

        // Dormers: a window in a stone front, slate cheeks and a little gable of its own.
        foreach ((float x, bool lit) in ((float, bool)[])[(7.6f, false), (11.2f, false), (14.8f, true), (29.2f, false), (32.8f, false), (36f, false)])
        {
            const float half = 0.75f, z1 = 31.3f, z0 = 29.6f, foot = 10.9f, head = 12.7f, peak = 13.4f;
            Box(x - half, z0, x + half, z1, foot, head, "wall_ashlar");
            Box(x - 0.45f, z1, x + 0.45f, z1 + 0.05f, foot + 0.2f, head - 0.15f, lit ? "sash_window_glow" : "sash_window", 1.45f);
            Face("marble_wall", 1f, out1, new(x - half - 0.15f, head, z1 + 0.08f), new(x + half + 0.15f, head, z1 + 0.08f), new(x, peak, z1 + 0.08f));
            Slates(new Vector3(-0.6f, 1f, 0f), new(x - half - 0.15f, head, z1 + 0.08f), new(x, peak, z1 + 0.08f), new(x, peak, z0), new(x - half - 0.15f, head, z0));
            Slates(new Vector3(0.6f, 1f, 0f), new(x + half + 0.15f, head, z1 + 0.08f), new(x, peak, z1 + 0.08f), new(x, peak, z0), new(x + half + 0.15f, head, z0));
        }

        // Chimneys in pairs, each with a cap and its pots.
        foreach ((float x, float z) in ((float, float)[])[(9f, 28.4f), (15.4f, 28.4f), (28f, 28.4f), (34.6f, 28.4f), (1.6f, 22f), (41f, 22f)])
        {
            Box(x, z, x + 1.5f, z + 0.8f, SlateFoot, 16.4f, "arch_brick", 1.6f);
            Box(x - 0.1f, z - 0.1f, x + 1.6f, z + 0.9f, 16.4f, 16.65f, "marble_wall");
            for (int i = 0; i < 3; i++)
            {
                Box(x + 0.12f + i * 0.47f, z + 0.25f, x + 0.42f + i * 0.47f, z + 0.55f, 16.65f, 17.25f, "hull_rust", 0.6f);
            }
        }
    }

    private static Vector3[] Disc(Vector3 middle, float radius, int sides) =>
        [.. Enumerable.Range(0, sides).Select(i => middle + new Vector3(MathF.Cos(i * MathF.Tau / sides), MathF.Sin(i * MathF.Tau / sides), 0f) * radius)];
}