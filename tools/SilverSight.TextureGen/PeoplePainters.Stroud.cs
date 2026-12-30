using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// Stroud, seen for the first and last time in HAVEN (R57; Gavin: "Immaculate, sixties").
internal static partial class PeoplePainters
{
    private static readonly Rgba Pallid = C(0xD2B9A6), Silver = C(0xC4C8CE), Charcoal = C(0x34363C);

    /// <summary>A thin pale face of sixty or so: a high forehead with silver hair combed straight back off it, hollow cheeks, pale eyes under straight brows, and a mouth that is a line.</summary>
    public static Canvas FaceStroud()
    {
        const int size = 32;
        Rgba shade = Pallid.Scaled(0.8f), deep = Pallid.Scaled(0.6f), lit = Pallid.Scaled(1.1f), brow = C(0x8E9196), white = C(0xE6E4E0), iris = C(0x6E8898), pupil = C(0x16181C);
        Canvas canvas = new(size, size, Pallid);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // A long jaw, and the cheeks sunk under the bone.
                int fromSide = Math.Min(x, size - 1 - x), jaw = y < 14 ? 1 : 1 + (y - 14) * 7 / 18;
                bool hollow = y is > 19 and < 27 && fromSide < jaw + 5 - Math.Abs(y - 23) / 2;
                canvas[x, y] = fromSide < jaw ? deep : hollow || fromSide < jaw + 2 ? shade : Pallid;
            }
        }

        // Combed back: only a narrow line of it from the front, higher at the temples than in the middle.
        for (int x = 0; x < size; x++)
        {
            int fromMiddle = Math.Abs(x * 2 - (size - 1)) / 2, line = fromMiddle < 5 ? 4 : fromMiddle < 11 ? 2 : 3 + (fromMiddle - 10) * 2;
            canvas.Rect(x, 0, 1, line, Silver.Scaled(0.82f + 0.3f * Noise.Hash(x, 1, 5711)));
        }

        canvas.Rect(10, 6, 12, 3, lit).Rect(10, 10, 12, 1, shade);
        canvas.Rect(7, 14, 7, 1, brow).Rect(18, 14, 7, 1, brow);
        canvas.Rect(8, 16, 5, 1, white).Rect(19, 16, 5, 1, white).Rect(8, 15, 5, 1, shade).Rect(19, 15, 5, 1, shade);
        canvas.Rect(10, 16, 2, 1, iris).Rect(20, 16, 2, 1, iris);
        canvas[10, 16] = pupil;
        canvas[21, 16] = pupil;
        canvas.Rect(8, 17, 5, 1, deep).Rect(19, 17, 5, 1, deep);
        canvas.Rect(15, 14, 2, 8, lit).Rect(17, 15, 1, 7, shade).Rect(14, 22, 4, 1, deep);
        canvas.Rect(12, 25, 8, 1, C(0x8C5F58)).Rect(11, 24, 1, 2, shade).Rect(20, 24, 1, 2, shade).Rect(14, 27, 4, 1, shade);
        return canvas.Quantise(Join(Ramp(Pallid, 5, 0.6f, 1.1f), Ramp(Silver, 3, 0.8f, 1.12f), [brow, white, iris, pupil, C(0x8C5F58)]));
    }

    /// <summary>The sides, back and top of his head.</summary>
    public static Canvas HairSilver() => HeadSide(Pallid, Silver);

    /// <summary>The front of his suit, 64 pixels square: narrow lapels over a buttoned waistcoat, a white collar, a dark tie with a pin in it, and a folded handkerchief.</summary>
    public static Canvas SuitCharcoal()
    {
        const int size = 64;
        Rgba lapel = Charcoal.Scaled(1.35f), fold = Charcoal.Scaled(0.6f), vest = Charcoal.Scaled(1.16f), shirt = C(0xE4E4E0), tie = C(0x4A1E26), pin = C(0xC9A95A), button = C(0x17181B);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(Charcoal, x, y, size, 5712));

        // The waistcoat fills the opening of the jacket, and the shirt the opening of that.
        for (int y = 0; y < 46; y++)
        {
            int half = Math.Max(1, 12 - y / 4);
            canvas.Rect(32 - half, y, half * 2, 1, vest).Rect(32 - half - 4, y, 4, 1, lapel).Rect(32 + half, y, 4, 1, lapel);
            canvas[Math.Max(0, 32 - half - 5), y] = fold;
            canvas[Math.Min(size - 1, 32 + half + 4), y] = fold;
        }

        for (int y = 0; y < 16; y++)
        {
            int half = 7 - y * 6 / 16;
            canvas.Rect(32 - half, y, half * 2, 1, shirt);
        }

        canvas.Rect(30, 1, 4, 3, tie).Rect(31, 4, 2, 13, tie).Rect(31, 9, 2, 1, pin).Rect(31, 17, 2, 28, fold);
        for (int y = 20; y < 44; y += 6)
        {
            canvas.Rect(31, y, 2, 2, button);
        }

        canvas.Rect(32, 46, 1, size - 46, fold).Rect(29, 49, 3, 3, button);
        canvas.Rect(8, 48, 12, 1, fold).Rect(44, 48, 12, 1, fold).Rect(46, 20, 8, 1, fold).Rect(47, 17, 6, 3, shirt);
        return canvas.Quantise(Join(Ramp(Charcoal, 6, 0.6f, 1.4f), Ramp(shirt, 2, 0.88f, 1f), [tie, pin, button]));
    }

    /// <summary>The cloth of it.</summary>
    public static Canvas ClothCharcoal() => Cloth(Charcoal, 5713);
}
