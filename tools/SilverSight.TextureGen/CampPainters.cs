using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A camp in the snow (BARRACKS): the bark of its firs, the spines of the books in the commandant's
/// office, and an issue blanket.
/// </summary>
internal static class CampPainters
{
    private const int S = 64;

    /// <summary>Fir bark at night: dark ridges running up the trunk, broken and a little paler on their edges.</summary>
    public static Canvas Bark()
    {
        Rgba bark = C(0x2A211C), ridge = C(0x3A2E26), deep = C(0x17120F);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Ridges wander: each column of four is shifted by a slow cloud down the trunk.
            int shifted = (x + (int)(Noise.Cloud(0, y, S, 16, 141) * 6f)) % S;
            int inRidge = shifted % 8;
            bool broken = Noise.Grain(shifted / 8 * 8, y / 6 * 6, S, 142) > 0.72f;
            return inRidge == 0 || broken ? deep : inRidge is 3 or 4 ? ridge : bark;
        }).Quantise([bark, ridge, deep]);
    }

    /// <summary>
    /// A shelf of books: four shelves to the tile, each a row of spines of different widths, heights and
    /// faded colours, a dark board under them.
    /// </summary>
    public static Canvas Books()
    {
        Rgba board = C(0x2E221A), shade = C(0x16110D);
        Rgba[] spines = [C(0x6A2E26), C(0x2E4A3A), C(0x34405E), C(0x7A6238)];
        return new Canvas(S, S).Paint((x, y) =>
        {
            int shelf = y / 16, inShelf = y % 16;
            if (inShelf >= 14)
            {
                return board;
            }

            // Spines three or four across, by a hash of where they start.
            int start = x / 4 * 4, book = start / 4 + shelf * 17;
            float pick = Noise.Hash(book, shelf, 143);
            int width = pick > 0.6f ? 4 : 3, top = 1 + (int)(Noise.Hash(book, shelf, 144) * 4f);
            if (inShelf < top || x - start >= width)
            {
                return shade;
            }

            Rgba spine = spines[(int)(pick * spines.Length) % spines.Length];
            return inShelf is 4 or 5 && pick > 0.3f ? spine.Scaled(1.35f) : spine.Scaled(x == start ? 0.8f : 1f);
        }).Quantise(Join(spines, [.. spines.Select(spine => spine.Scaled(1.35f)), .. spines.Select(spine => spine.Scaled(0.8f)), board, shade]));
    }

    /// <summary>A window with nobody up behind it: a dark frame, four panes of black glass, a streak of the night on each.</summary>
    public static Canvas WindowDark()
    {
        Rgba frame = C(0x2A2420), glass = C(0x0C1216), streak = C(0x26323A);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y));
            if (edge < 3 || x is 15 or 16 || y is 15 or 16)
            {
                return frame;
            }

            return (x + y * 2) % 13 == 0 && y % 16 < 9 ? streak : glass;
        }).Quantise([frame, glass, streak]);
    }

    /// <summary>An issue blanket: grey wool with two darker stripes near one end.</summary>
    public static Canvas Blanket()
    {
        Rgba wool = C(0x5A5E5C), stripe = C(0x3A3E40);
        return new Canvas(S, S).Paint((x, y) =>
            y is (>= 8 and < 12) or (>= 16 and < 20) ? stripe : Worn(wool, x, y, S, 4, 145, 0.08f)).Quantise(Join(Ramp(wool, 4, 0.9f, 1.1f), [stripe]));
    }

    /// <summary>The tread of a lorry's tyre: black rubber cut in chevrons, with a seam round it.</summary>
    public static Canvas Tyre()
    {
        Rgba rubber = C(0x1A1A1C), tread = C(0x2E2E32), seam = C(0x0E0E10);
        return new Canvas(S, S).Paint((x, y) =>
            y % 16 == 0 ? seam : (x + y) % 8 < 2 || (x - y + S) % 8 < 2 ? tread : rubber).Quantise([rubber, tread, seam]);
    }

    /// <summary>A workshop's tool board: planks painted pale, and on them the dark shapes of a saw, two spanners, a hammer and a row of small tools.</summary>
    public static Canvas ToolBoard()
    {
        Rgba board = C(0x6E6250), gap = C(0x3A3228), steel = C(0x22262A), handle = C(0x4A3020);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 16 == 0 || Math.Min(y, S - 1 - y) < 2 ? gap : Worn(board, x, y, S, 8, 151, 0.06f));
        canvas.Rect(5, 10, 22, 8, steel).Rect(27, 12, 7, 5, handle);
        canvas.Rect(40, 8, 3, 20, steel).Rect(38, 6, 7, 4, steel).Rect(50, 8, 3, 20, steel).Rect(48, 26, 7, 4, steel);
        canvas.Rect(8, 30, 4, 22, handle).Rect(4, 28, 12, 6, steel);
        for (int tool = 0; tool < 6; tool++)
        {
            canvas.Rect(24 + tool * 6, 38, 2, 14 - tool, steel).Rect(23 + tool * 6, 52 - tool, 4, 5, handle);
        }

        return canvas.Quantise(Join(Ramp(board, 3, 0.94f, 1.06f), [gap, steel, handle]));
    }

    /// <summary>The side of a generating set: a grey-green engine block with cooling fins, bolt heads along its edges and a round cover.</summary>
    public static Canvas Engine()
    {
        Rgba block = C(0x3A4640), fin = C(0x262E2A), bolt = C(0x6A7670), cover = C(0x4C5A52);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            if (edge is 3 && (x % 8 == 4 || y % 8 == 4))
            {
                return bolt;
            }

            return x < 30 && y is > 10 and < 54 && y % 4 == 0 ? fin : Worn(block, x, y, S, 8, 152, 0.07f);
        });
        canvas.Disc(46f, 32f, 12f, cover).Disc(46f, 32f, 3f, fin);
        return canvas.Quantise(Join(Ramp(block, 3, 0.93f, 1.07f), [fin, bolt, cover]));
    }

    /// <summary>
    /// The garrison's flag, of our own making: a dark green field with a pale band along the foot and a
    /// white fir in three tiers on it. It is nobody's flag.
    /// </summary>
    public static Canvas FlagGarrison()
    {
        Rgba field = C(0x1E3A28), band = C(0xB8B4A0), fir = C(0xE4E2D6);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y >= 52)
            {
                return band;
            }

            // Three tiers, each wider than the one above, and a short trunk.
            int away = Math.Abs(x - 32);
            bool tree = (y is >= 8 and < 20 && away <= (y - 8) / 2 + 1)
                || (y is >= 18 and < 32 && away <= (y - 18) / 2 + 4)
                || (y is >= 30 and < 44 && away <= (y - 30) / 2 + 7)
                || (y is >= 44 and < 50 && away <= 2);
            return tree ? fir : field;
        }).Quantise([field, band, fir]);
    }
}
