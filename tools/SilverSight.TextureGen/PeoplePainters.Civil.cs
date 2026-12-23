using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// People who aren't guards (LOOKS.md): the rig's crew, staff in white coats, a guest in an evening dress,
// and the women's faces and hair. All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba Orange = C(0xC8642A);
    private static readonly Rgba HatYellow = C(0xD8B030);
    private static readonly Rgba CoatWhiteCloth = C(0xD4D4CC);
    private static readonly Rgba DressGreenCloth = C(0x1E5A46);

    /// <summary>A woman with dark hair, a fringe and a narrow chin.</summary>
    public static Canvas FaceWomanA() => FaceWoman(Tan, DarkHair, C(0xA83A3A), fringe: true);

    /// <summary>A woman with brown hair drawn back from a high forehead.</summary>
    public static Canvas FaceWomanB() => FaceWoman(Pale, BrownHair, C(0x9A4A44), fringe: false);

    /// <summary>Dark hair with no neck showing: for a knot or a bob.</summary>
    public static Canvas HairAllDark() => HairAll(DarkHair, 63);

    /// <summary>Brown hair with no neck showing.</summary>
    public static Canvas HairAllBrown() => HairAll(BrownHair, 64);

    /// <summary>Plain orange cloth: overalls' sleeves, legs and back.</summary>
    public static Canvas ClothOrange() => Cloth(Orange, 65);

    /// <summary>A hard hat's shell.</summary>
    public static Canvas ClothYellow() =>
        new Canvas(32, 32).Paint((x, y) => Worn(HatYellow, x, y, 32, 8, 66, 0.1f)).Quantise(Ramp(HatYellow, 4, 0.8f, 1.15f));

    /// <summary>Plain white cloth: a lab coat's sleeves, skirts and back.</summary>
    public static Canvas ClothWhite() => Cloth(CoatWhiteCloth, 67);

    /// <summary>Plain dark green silk: an evening dress's skirt and back.</summary>
    public static Canvas ClothGreen() => Cloth(DressGreenCloth, 68);

    /// <summary>
    /// The front of a pair of overalls, 64 pixels square: a zip down the middle, one chest pocket, a pale
    /// reflective band across the chest, and a name tape.
    /// </summary>
    public static Canvas OverallsOrange()
    {
        const int size = 64;
        Rgba fold = Orange.Scaled(0.7f), lit = Orange.Scaled(1.18f), band = C(0xD8D4B0), zip = C(0x8A8A84), shirt = C(0x3A3E44);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(Orange, x, y, size, 69));

        // An open collar over a dark shirt.
        for (int y = 0; y < 9; y++)
        {
            int half = 6 - y / 2;
            canvas.Rect(32 - half, y, half * 2, 1, shirt);
            canvas[32 - half - 1, y] = lit;
            canvas[32 + half, y] = fold;
        }

        // The zip and its pull; the band; a pocket; a name tape.
        canvas.Rect(31, 9, 2, size - 9, zip).Rect(33, 9, 1, size - 9, fold).Rect(30, 10, 4, 3, zip.Scaled(1.3f));
        canvas.Rect(0, 30, 31, 5, band).Rect(34, 30, 30, 5, band).Rect(0, 35, size, 1, fold);
        canvas.Panel(40, 14, 15, 13, Orange, fold, lit);
        canvas.Rect(40, 14, 15, 4, Orange.Scaled(1.08f)).Rect(40, 18, 15, 1, fold);
        canvas.Rect(9, 17, 14, 4, C(0xE4E0D0)).Rect(11, 18, 9, 1, shirt);
        canvas.Rect(0, 2, 12, 1, fold).Rect(size - 12, 2, 12, 1, fold);

        return canvas.Quantise(Join(Ramp(Orange, 5, 0.7f, 1.18f), Ramp(zip, 2, 1f, 1.3f), [band, shirt, C(0xE4E0D0)]));
    }

    /// <summary>The front of a hard hat, 32 pixels square: the shell, a ridge up the middle, a brim, and a small black mark.</summary>
    public static Canvas HatHard()
    {
        Rgba dark = HatYellow.Scaled(0.7f), lit = HatYellow.Scaled(1.15f), mark = C(0x22201C);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(HatYellow, x, y, 32, 8, 70, 0.1f));
        canvas.Rect(14, 0, 4, 22, lit).Rect(18, 0, 1, 22, dark).Rect(13, 0, 1, 22, dark);
        canvas.Rect(0, 24, 32, 8, dark).Rect(0, 24, 32, 1, lit);
        canvas.Rect(12, 12, 8, 6, mark).Rect(14, 14, 4, 2, C(0xE4E0D0));
        return canvas.Quantise(Join(Ramp(HatYellow, 5, 0.7f, 1.15f), [mark, C(0xE4E0D0)]));
    }

    /// <summary>
    /// The front of a white coat, 64 pixels square: lapels over a shirt and tie-less collar, three buttons,
    /// a breast pocket with pens in it.
    /// </summary>
    public static Canvas CoatWhite()
    {
        const int size = 64;
        Rgba cloth = CoatWhiteCloth, fold = cloth.Scaled(0.74f), lit = cloth.Scaled(1.1f), shirt = C(0x7890A8), button = C(0x8C8C86);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 71));

        // A deep V of blue shirt between wide lapels.
        for (int y = 0; y < 26; y++)
        {
            int half = 9 - y / 3;
            canvas.Rect(32 - half, y, half * 2, 1, shirt.Scaled(y < 3 ? 0.8f : 1f));
            canvas.Rect(32 - half - 2, y, 2, 1, fold);
            canvas.Rect(32 + half, y, 2, 1, fold);
        }

        canvas.Rect(32, 26, 1, size - 26, fold);
        for (int y = 30; y < size - 6; y += 11)
        {
            canvas.Rect(28, y, 3, 3, button);
        }

        // The pocket, with a red pen and a blue one.
        canvas.Panel(41, 16, 14, 13, cloth, fold, lit);
        canvas.Rect(44, 12, 2, 6, C(0xB03A30)).Rect(48, 13, 2, 5, C(0x3A5AA0));
        canvas.Rect(0, 2, 12, 1, fold).Rect(size - 12, 2, 12, 1, fold);

        return canvas.Quantise(Join(Ramp(cloth, 5, 0.74f, 1.1f), Ramp(shirt, 2, 0.8f, 1f), [button, C(0xB03A30), C(0x3A5AA0)]));
    }

    /// <summary>
    /// The bodice of an evening dress, 64 pixels square: bare shoulders and a wide neckline, two straps, a
    /// seam down the middle and a narrow sash at the waist, with a small brooch.
    /// </summary>
    public static Canvas DressGreen()
    {
        const int size = 64;
        Rgba cloth = DressGreenCloth, fold = cloth.Scaled(0.68f), lit = cloth.Scaled(1.3f), sash = C(0x123A2E), gold = C(0xC8B048);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 72));

        // Skin above a curved neckline.
        for (int x = 0; x < size; x++)
        {
            float across = (x - 31.5f) / 32f;
            int neckline = 8 + (int)(10f * (1f - across * across));
            for (int y = 0; y < neckline; y++)
            {
                canvas[x, y] = Worn(Tan, x, y, size, 8, 73, 0.06f).Scaled(y < 2 ? 0.82f : 1f);
            }

            canvas[x, neckline] = lit;
        }

        // Straps, the seam, the sash and its brooch.
        canvas.Rect(12, 0, 4, 13, cloth).Rect(48, 0, 4, 13, cloth).Rect(16, 0, 1, 12, fold).Rect(47, 0, 1, 12, fold);
        canvas.Rect(32, 19, 1, size - 19, fold).Rect(31, 19, 1, size - 19, lit);
        canvas.Rect(0, size - 10, size, 6, sash).Rect(0, size - 10, size, 1, lit);
        canvas.Rect(29, size - 11, 6, 8, gold).Rect(31, size - 9, 2, 4, gold.Scaled(0.55f));

        return canvas.Quantise(Join(Ramp(cloth, 5, 0.68f, 1.3f), Ramp(Tan, 3, 0.82f, 1.06f), Ramp(gold, 2, 0.55f, 1f), [sash]));
    }

    /// <summary>
    /// A woman's face, 32 pixels square, on the same plan as the guards' so it sits on the same head: finer
    /// brows, lashes over the eyes, a smaller nose shadow, fuller lips in colour, and a narrow chin.
    /// </summary>
    private static Canvas FaceWoman(Rgba skin, Rgba hair, Rgba lip, bool fringe)
    {
        const int size = 32;
        Rgba shade = skin.Scaled(0.8f), deep = skin.Scaled(0.62f), lit = skin.Scaled(1.1f);
        Rgba white = C(0xE8E4DC), pupil = C(0x1C1A18);
        Canvas canvas = new(size, size, skin);

        // The cheeks fall away sooner than a man's, to a narrow chin.
        canvas.Change((x, y, colour) =>
        {
            int fromSide = Math.Min(x, size - 1 - x);
            int jaw = Math.Max(2, (y - 16) / 2 + 2);
            if (y > 12 && fromSide < jaw)
            {
                return deep;
            }

            return y > 12 && fromSide < jaw + 2 ? shade : colour;
        });

        // Hair: a full fringe to the brows, or drawn back to a high hairline; longer at the temples.
        for (int x = 0; x < size; x++)
        {
            int fromSide = Math.Min(x, size - 1 - x);
            int top = fringe ? 10 + (int)(Noise.Hash(x, 0, 74) * 2f) : 4 + (int)(Noise.Hash(x, 0, 75) * 2f);
            int edge = top + (fromSide < 5 ? (fringe ? 8 : 12) - fromSide * 2 : 0);
            canvas.Rect(x, 0, 1, edge, hair.Scaled(0.9f + 0.3f * Noise.Hash(x, 1, 76)));
        }

        if (!fringe)
        {
            canvas.Rect(10, 7, 12, 2, lit);
        }

        // Brows, lashes and eyes.
        canvas.Rect(8, 14, 5, 1, hair).Rect(19, 14, 5, 1, hair);
        canvas.Rect(8, 16, 5, 1, pupil).Rect(19, 16, 5, 1, pupil);
        canvas.Rect(8, 17, 5, 2, white).Rect(19, 17, 5, 2, white);
        canvas.Rect(10, 17, 2, 2, pupil).Rect(21, 17, 2, 2, pupil);

        // A small nose, lips, and a lit chin.
        canvas.Rect(15, 17, 2, 5, lit).Rect(17, 20, 1, 2, shade).Rect(15, 22, 3, 1, shade);
        canvas.Rect(13, 25, 6, 1, lip).Rect(12, 26, 8, 1, lip.Scaled(0.85f)).Rect(14, 27, 4, 1, shade);
        canvas.Rect(13, 29, 6, 1, lit).Rect(10, 31, 12, 1, deep);

        return canvas.Quantise(Join(Ramp(skin, 5, 0.62f, 1.1f), Ramp(hair, 3, 0.9f, 1.2f), [white, pupil, lip, lip.Scaled(0.85f)]));
    }

    /// <summary>Hair and nothing else, in strands that run down. Tiles both ways.</summary>
    private static Canvas HairAll(Rgba hair, int seed) =>
        new Canvas(32, 32).Paint((x, y) => hair.Scaled(0.82f + 0.4f * Noise.Stretched(x, y, 32, 4, 32, seed)))
            .Quantise(Ramp(hair, 4, 0.82f, 1.22f));
}
