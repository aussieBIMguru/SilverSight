using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>The Meridian's jet (CARRIER, R66): its dull black skin and what is lit inside it. All our own.</summary>
internal static class JetPainters
{
    private const int S = 64;

    private static readonly Rgba Face = C(0x1E2428), Edge = C(0x3A4248), Glass = C(0x07120E), Green = C(0x4CD880), Dim = C(0x1E6A44), White = C(0xDCDCC8), Amber = C(0xE8A83C), Red = C(0xD04030);

    /// <summary>Dull slabs, each a shade off its neighbour, with saw-toothed seams between them so that no long edge runs square to anything.</summary>
    public static Canvas Skin()
    {
        Rgba[] slabs = [C(0x5A6068), C(0x535960), C(0x60666E)];
        Rgba seam = C(0x363B41), light = C(0x6E757E);
        int Tooth(int along) => Math.Abs((along % 16) - 8) / 2;
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = (x + Tooth(y)) % 32, down = (y + Tooth(x + 8)) % S;
            if (across == 0 || down == 0)
            {
                return seam;
            }

            if (across == 1 || down == 1)
            {
                return light;
            }

            int slab = (x + Tooth(y)) % S / 32;
            return Worn(slabs[slab], x, y, S, 16, 6610, 0.07f);
        }).Quantise([.. slabs, seam, light]);
    }

    /// <summary>What one of the two looks at: a map and a list on two green screens, three small dials under them, and a row of lamps.</summary>
    public static Canvas Board()
    {
        Canvas canvas = Panel();
        foreach (int left in (int[])[4, 34])
        {
            canvas.Rect(left, 5, 26, 30, Edge).Rect(left + 1, 6, 24, 28, Glass);
        }

        // The map: rings about a middle, and the way ahead.
        canvas.Change((x, y, was) =>
        {
            if (was != Glass || x > 30)
            {
                return was;
            }

            float far = MathF.Sqrt((x - 17) * (x - 17) + (y - 27) * (y - 27));
            return MathF.Abs(far - 9f) < 0.5f || MathF.Abs(far - 17f) < 0.5f ? Dim : x == 17 && y < 27 ? Green : was;
        }).Rect(15, 27, 5, 1, White).Rect(17, 25, 1, 5, White).Rect(23, 13, 2, 2, Amber);

        // The list: lines of no words in particular.
        foreach ((int row, int wide, Rgba ink) in ((int, int, Rgba)[])[(9, 14, Green), (13, 19, Dim), (17, 11, Dim), (21, 17, Green), (25, 9, Dim), (29, 15, Amber)])
        {
            canvas.Rect(37, row, wide, 2, ink);
        }

        for (int i = 0; i < 3; i++)
        {
            int x = 12 + i * 20;
            canvas.Disc(x, 46f, 7f, Edge).Disc(x, 46f, 6f, Glass).Rect(x, 41, 1, 6, White).Rect(x - 4, 49, 9, 1, Dim);
        }

        for (int i = 0; i < 8; i++)
        {
            canvas.Rect(5 + i * 7, 57, 4, 3, i == 5 ? Amber : Dim);
        }

        return canvas.Quantise([Face, Edge, Glass, Green, Dim, White, Amber]);
    }

    /// <summary>Between them: a pair of tall bars, one to an engine, over a block of warning lamps.</summary>
    public static Canvas Engines()
    {
        Canvas canvas = Panel();
        foreach (int left in (int[])[9, 37])
        {
            canvas.Rect(left, 5, 18, 34, Edge).Rect(left + 1, 6, 16, 32, Glass).Rect(left + 5, 16, 6, 21, Green).Rect(left + 3, 11, 10, 1, Red);
            for (int mark = 0; mark < 7; mark++)
            {
                canvas.Rect(left + 13, 8 + mark * 4, 3, 1, White);
            }
        }

        for (int i = 0; i < 8; i++)
        {
            canvas.Rect(7 + i % 4 * 13, 44 + i / 4 * 8, 10, 5, i switch { 1 => Amber, 6 => Green, _ => Dim });
        }

        return canvas.Quantise([Face, Edge, Glass, Green, Dim, White, Amber, Red]);
    }

    private static Canvas Panel() => new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? Edge : Face);
}
