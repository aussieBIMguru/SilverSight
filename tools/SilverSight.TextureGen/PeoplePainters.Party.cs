using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// People at a reception (EMBASSY): men in dark evening suits, a second dress, and waiters in white
// jackets. All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba EveningBlack = C(0x1C1C22);
    private static readonly Rgba DressRedCloth = C(0x7A1E26);

    /// <summary>Plain black cloth: an evening suit's sleeves, trousers and back.</summary>
    public static Canvas ClothBlack() => Cloth(EveningBlack, 320);

    /// <summary>Plain dark red silk: an evening dress's skirt and back.</summary>
    public static Canvas ClothRed() => Cloth(DressRedCloth, 321);

    /// <summary>
    /// The front of a dark evening suit, 64 pixels square: a white shirt front between satin lapels, a
    /// small dark tie at the collar, studs down the shirt, and one button at the waist.
    /// </summary>
    public static Canvas SuitEvening()
    {
        const int size = 64;
        Rgba cloth = EveningBlack, satin = cloth.Scaled(1.7f), fold = cloth.Scaled(0.7f), shirt = C(0xD8D6CC), stud = C(0x3A3A40), tie = C(0x101014);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 322));

        // A long V of shirt, the lapels shining either side of it.
        for (int y = 0; y < 40; y++)
        {
            int half = 10 - y / 4;
            canvas.Rect(32 - half, y, half * 2, 1, shirt.Scaled(y < 3 ? 0.86f : 1f));
            canvas.Rect(32 - half - 3, y, 3, 1, satin);
            canvas.Rect(32 + half, y, 3, 1, satin);
            canvas[32 - half - 4, y] = fold;
            canvas[32 + half + 3, y] = fold;
        }

        // The tie: two small wings and a knot.
        canvas.Rect(27, 3, 4, 3, tie).Rect(33, 3, 4, 3, tie).Rect(31, 4, 2, 2, tie);
        for (int y = 12; y < 36; y += 8)
        {
            canvas.Rect(31, y, 2, 2, stud);
        }

        canvas.Rect(32, 40, 1, size - 40, fold).Rect(29, 44, 3, 3, stud);
        canvas.Rect(8, 22, 12, 1, fold).Rect(44, 22, 12, 1, fold);
        canvas.Rect(46, 18, 7, 3, shirt.Scaled(0.92f));
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.7f, 1.7f), Ramp(shirt, 3, 0.86f, 1f), [stud, tie]));
    }

    /// <summary>
    /// The front of a waiter's white jacket, 64 pixels square: buttoned to the neck with a dark tie, two
    /// rows of brass buttons, and a folded cloth over the pocket.
    /// </summary>
    public static Canvas JacketWhite()
    {
        const int size = 64;
        Rgba cloth = CoatWhiteCloth, fold = cloth.Scaled(0.76f), lit = cloth.Scaled(1.08f), brass = C(0xB89A48), tie = C(0x1A1A20);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 323));
        for (int y = 0; y < 10; y++)
        {
            int half = 6 - y / 2;
            canvas.Rect(32 - half, y, half * 2, 1, lit);
            canvas[32 - half - 1, y] = fold;
            canvas[32 + half, y] = fold;
        }

        canvas.Rect(27, 2, 4, 3, tie).Rect(33, 2, 4, 3, tie).Rect(31, 3, 2, 2, tie);
        canvas.Rect(32, 10, 1, size - 10, fold);
        for (int y = 16; y < size - 8; y += 10)
        {
            canvas.Rect(24, y, 3, 3, brass).Rect(37, y, 3, 3, brass);
        }

        canvas.Rect(0, size - 6, size, 1, fold).Rect(44, 20, 9, 4, C(0x8A2A2A));
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.76f, 1.08f), [brass, tie, C(0x8A2A2A)]));
    }

    /// <summary>The bodice of a second evening dress, in dark red: the green one's cut, another colour.</summary>
    public static Canvas DressRed()
    {
        const int size = 64;
        Rgba cloth = DressRedCloth, fold = cloth.Scaled(0.68f), lit = cloth.Scaled(1.3f), sash = C(0x4A1016), pearl = C(0xD8D4C4);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 324));
        for (int x = 0; x < size; x++)
        {
            float across = (x - 31.5f) / 32f;
            int neckline = 7 + (int)(8f * (1f - MathF.Abs(across)));
            for (int y = 0; y < neckline; y++)
            {
                canvas[x, y] = Worn(Pale, x, y, size, 8, 325, 0.06f).Scaled(y < 2 ? 0.82f : 1f);
            }

            canvas[x, neckline] = lit;
        }

        // Wide straps, a row of pearls at the throat, and a sash.
        canvas.Rect(10, 0, 6, 12, cloth).Rect(48, 0, 6, 12, cloth).Rect(16, 0, 1, 11, fold).Rect(47, 0, 1, 11, fold);
        for (int x = 22; x < 42; x += 3)
        {
            canvas[x, 4 + Math.Abs(x - 31) / 5] = pearl;
        }

        canvas.Rect(32, 16, 1, size - 16, fold);
        canvas.Rect(0, size - 11, size, 7, sash).Rect(0, size - 11, size, 1, lit);
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.68f, 1.3f), Ramp(Pale, 3, 0.82f, 1.06f), [sash, pearl]));
    }
}
