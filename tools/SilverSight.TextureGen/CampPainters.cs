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
}
