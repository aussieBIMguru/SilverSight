using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The city itself, all of it only looked at (Gavin, 28 Dec 2026: "it should feel like a streetscape and
// suburban landscape, towers and shop frontages"): shop fronts and pavements along every street, three to
// seven storeys over them in lots of different heights and kinds, more city behind that, and towers over it all.
public static partial class Streets
{
    /// <summary>A storey of a front, in metres: one repeat of its texture.</summary>
    public const float StoreyMetres = 3.6f;

    /// <summary>The largest piece a front is cut into for its light, in metres: there are no lamps up there.</summary>
    private const float CityCell = 24f;

    private const float LotMetres = 10.8f, ShopWidth = 3.6f, ShopThick = 0.05f, PavementWide = 1.9f, PavementTop = 0.025f, UnderEaves = 5.8f;

    private static readonly string[] CityFronts = ["housefront_brick", "housefront_stone", "housefront_slab", "housefront_brick", "housefront_stone", "housefront_office"];
    private static readonly string[] LaneFronts = ["housefront_brick", "tenement", "housefront_brick", "housefront_slab"];

    private static readonly string[] Shops =
    [
        "shop_books", "shop_bread", "shop_tailor", "shop_records", "shop_travel", "shop_shut", "shop_shoes", "shop_tv", "shop_flowers", "shop_hats",
    ];

    /// <summary>The towers over the roofs: the middle of each in plan, its width and depth, its storeys and what it wears.</summary>
    private static readonly (float X, float Z, float Width, float Depth, int Storeys, string Front)[] Towers =
    [
        (-34f, 2f, 18f, 18f, 15, "housefront_slab"), (-22f, -44f, 22f, 14f, 19, "housefront_office"), (34f, -48f, 16f, 16f, 13, "housefront_slab"), (82f, -36f, 20f, 18f, 22, "housefront_office"),
        (112f, 6f, 16f, 22f, 16, "housefront_slab"), (150f, 44f, 20f, 20f, 20, "housefront_office"), (164f, 104f, 18f, 18f, 14, "housefront_slab"), (156f, 160f, 24f, 14f, 18, "housefront_slab"),
        (108f, 210f, 18f, 18f, 21, "housefront_office"), (62f, 214f, 22f, 14f, 14, "housefront_slab"), (14f, 196f, 16f, 16f, 17, "housefront_slab"), (-30f, 150f, 18f, 20f, 19, "housefront_office"),
        (-36f, 92f, 20f, 14f, 14, "housefront_slab"), (24f, 64f, 14f, 14f, 12, "housefront_slab"),
    ];

    /// <summary>A rectangle in plan.</summary>
    private readonly record struct Plot(float X0, float Z0, float X1, float Z1)
    {
        public bool Touches(Plot other) => X0 < other.X1 - 0.01f && X1 > other.X0 + 0.01f && Z0 < other.Z1 - 0.01f && Z1 > other.Z0 + 0.01f;
    }

    /// <summary>The five open places and the building with the helipad: nothing of the city behind stands on them.</summary>
    private static readonly Plot[] Kept =
    [
        new(0f, -14f, 62f, 38f), new(66.3f, 44f, 92f, 68f), new(46f, 68.3f, 132f, 124f), new(56f, 124.3f, 130f, 180f), new(-2f, 112f, 55.7f, 168f), new(4f, 92f, 22.4f, 111.7f),
    ];

    private static void BuildCity(City c)
    {
        string sky = c.At(6f, 9f);
        int lot = 0;
        void House(Plot plot, float from, int storeys, string front)
        {
            float top = from + storeys * StoreyMetres;
            string id = $"city.{++lot}";
            c.Builder.Scenery(id, sky, new Vector3(plot.X0, from, plot.Z0), new Vector3(plot.X1, top, plot.Z1), front, StoreyMetres);
            c.Builder.Scenery(id + ".roof", sky, new Vector3(plot.X0 - 0.3f, top, plot.Z0 - 0.3f), new Vector3(plot.X1 + 0.3f, top + 0.35f, plot.Z1 + 0.3f), "roof_felt", 3f);
        }

        // Over each block: lots along its edges, each its own height and front, flush with the wall below.
        void Over(Block block, int least, int most, string[] fronts)
        {
            int across = Math.Max(1, (int)MathF.Round((block.X1 - block.X0) / LotMetres)), down = Math.Max(1, (int)MathF.Round((block.Z1 - block.Z0) / LotMetres));
            float width = (block.X1 - block.X0) / across, depth = (block.Z1 - block.Z0) / down;
            for (int i = 0; i < across; i++)
            {
                for (int j = 0; j < down; j++)
                {
                    float x = block.X0 + i * width, z = block.Z0 + j * depth;
                    int storeys = least + (int)(Chance(lot, 1) * (most - least + 1));
                    House(new Plot(x, z, x + width, z + depth), WallTop, storeys, fronts[(int)(Chance(lot, 2) * fronts.Length)]);
                }
            }
        }

        foreach (Block block in StreetBlocks)
        {
            Over(block, 3, 6, CityFronts);
        }

        foreach (Block block in SquareBlocks)
        {
            Over(block, 3, 7, CityFronts);
        }

        foreach (Block block in DeliveryBlocks)
        {
            Over(block, 2, 4, LaneFronts);
        }

        foreach (Block block in ParkBlocks)
        {
            Over(block, 3, 7, CityFronts);
        }

        foreach (Block block in LaneBlocks)
        {
            Over(block, 2, 4, LaneFronts);
        }

        // The rest of the city, in rough lots, wherever none of the places you walk is. It starts over the
        // market's roof: what is under that is hidden by what stands in front.
        for (float x = -46f; x < 170f; x += 13f)
        {
            for (float z = -58f; z < 222f; z += 13f)
            {
                Plot plot = new(x, z, x + 13f, z + 13f);
                if (Kept.Any(plot.Touches))
                {
                    continue;
                }

                House(plot, UnderEaves, 1 + (int)(Chance(lot, 1) * 5f), CityFronts[(int)(Chance(lot, 2) * CityFronts.Length)]);
            }
        }

        // A thin row where the edge of a place has nothing behind it but a gap too small for a lot.
        foreach (Plot plot in (Plot[])
        [
            new(62f, -14f, 72f, 38f), new(-10f, -14f, 0f, 38f), new(92f, 40.5f, 102f, 68f), new(66.3f, 28f, 77.6f, 44f), new(132f, 68.3f, 142f, 124f), new(130f, 124.3f, 140f, 180f),
            new(-12f, 112f, -2f, 168f), new(-2f, 168f, 55.7f, 178f), new(0f, -24f, 62f, -14f), new(56f, 180f, 130f, 190f),
        ])
        {
            Over(new Block(plot.X0, plot.Z0, plot.X1, plot.Z1), 3, 6, CityFronts);
        }

        foreach ((float x, float z, float width, float depth, int storeys, string front) in Towers)
        {
            House(new Plot(x - width / 2f, z - depth / 2f, x + width / 2f, z + depth / 2f), 0f, storeys, front);
        }

        // The buses' upper decks, over the lower ones you can walk round.
        foreach (Block bus in (Block[])[.. Buses, new Block(33f, 6f, 43f, 8.6f)])
        {
            c.Builder.Scenery($"bus.top.{bus.X0:0}", sky, new Vector3(bus.X0 + 0.02f, WallTop, bus.Z0 + 0.02f), new Vector3(bus.X1 - 0.02f, WallTop + 0.6f, bus.Z1 - 0.02f), "bus_red", 2f);
        }

        BuildFrontages(c);
    }

    /// <summary>Shops and pavements, along every side of a block that has open ground in front of it.</summary>
    private static void BuildFrontages(City c)
    {
        int shop = 0, slab = 0;
        void Along(Block block, bool shops)
        {
            Side(block.X0, block.X1, block.Z0, true, -1f);
            Side(block.X0, block.X1, block.Z1, true, 1f);
            Side(block.Z0, block.Z1, block.X0, false, -1f);
            Side(block.Z0, block.Z1, block.X1, false, 1f);

            // One side: from and to along it, where its face is, which way that runs, and which way the street lies.
            void Side(float from, float to, float face, bool alongX, float outwards)
            {
                bool Open(float at) => (alongX ? c.At(at, face + outwards * 0.5f) : c.At(face + outwards * 0.5f, at)).Length > 0;
                for (float start = from; start < to - 1f;)
                {
                    if (!Open(start + 0.5f))
                    {
                        start += 1f;
                        continue;
                    }

                    float end = start;
                    while (end < to && Open(MathF.Min(end + 0.5f, to - 0.1f)))
                    {
                        end = MathF.Min(end + 1f, to);
                    }

                    Lay(start, end);
                    start = end + 1f;
                }

                void Lay(float start, float end)
                {
                    c.Flat($"pavement.{++slab}", alongX, start, end, face, face + outwards * PavementWide, 0f, PavementTop, "paving_wet", 2.4f);
                    int count = shops ? (int)((end - start) / ShopWidth) : 0;
                    float wide = count > 0 ? (end - start) / count : 0f;
                    for (int i = 0; i < count; i++)
                    {
                        float near = start + i * wide, far = near + wide;
                        if (c.DoorBetween(alongX, near, far, face))
                        {
                            continue;
                        }

                        string kind = Shops[++shop % Shops.Length];
                        c.Flat($"shop.{shop}", alongX, near, far, face, face + outwards * ShopThick, 0f, WallTop, kind, StoreyMetres);
                        if (Chance(shop, 5) < 0.45f)
                        {
                            c.Flat($"shop.{shop}.awning", alongX, near + 0.2f, far - 0.2f, face, face + outwards * 1.1f, 2.72f, 2.84f, shop % 2 == 0 ? "awning_red" : "awning_green", 1.2f);
                        }
                    }
                }
            }
        }

        foreach (Block block in StreetBlocks)
        {
            Along(block, shops: true);
        }

        foreach (Block block in SquareBlocks)
        {
            Along(block, shops: true);
        }

        foreach (Block block in LaneBlocks)
        {
            Along(block, shops: false);
        }
    }

    /// <summary>A number from 0 to 1 that is always the same for the same thing.</summary>
    private static float Chance(int index, int salt)
    {
        uint h = (uint)(index * 374761393 + salt * 668265263 + 42);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
    }
}
