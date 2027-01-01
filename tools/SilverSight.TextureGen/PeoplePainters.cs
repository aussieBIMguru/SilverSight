using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>Guards: pixel-drawn faces, caps, uniforms, cloth, skin and boots. All invented; nobody real.</summary>
/// <remarks>Crew, staff and civilians are in <c>PeoplePainters.Civil.cs</c>.</remarks>
internal static partial class PeoplePainters
{
    private static readonly Rgba Olive = C(0x5E6A40);
    private static readonly Rgba Grey = C(0x5C6672);
    private static readonly Rgba Tan = C(0xC8946C);
    private static readonly Rgba Pale = C(0xD8AC8C);

    private static readonly Rgba DarkHair = C(0x2E2218);
    private static readonly Rgba BrownHair = C(0x6A4A2A);

    /// <summary>A lean guard with dark hair and brows, and stubble.</summary>
    public static Canvas FaceGuardA() => Face(Tan, DarkHair, moustache: false, stubble: true, wideJaw: false);

    /// <summary>A heavier guard with brown hair and a moustache.</summary>
    public static Canvas FaceGuardB() => Face(Pale, BrownHair, moustache: true, stubble: false, wideJaw: true);

    /// <summary>The sides, back and top of a dark-haired head: cropped hair down to a bare neck.</summary>
    public static Canvas HairDark() => HeadSide(Tan, DarkHair);

    /// <summary>The same for a brown-haired head.</summary>
    public static Canvas HairBrown() => HeadSide(Pale, BrownHair);

    /// <summary>The front of an olive cap.</summary>
    public static Canvas CapOlive() => CapFront(Olive, 48);

    /// <summary>The front of a grey cap.</summary>
    public static Canvas CapGrey() => CapFront(Grey, 49);

    /// <summary>The front of an olive field jacket.</summary>
    public static Canvas UniformOlive() => Uniform(Olive, C(0x2C2A24), C(0xB8A050), tie: false);

    /// <summary>The front of a grey officer's tunic with a tie and a ribbon bar.</summary>
    public static Canvas UniformGrey() => Uniform(Grey, C(0x1E2024), C(0xC8C8C0), tie: true);

    /// <summary>Plain olive cloth for sleeves, trousers and backs.</summary>
    public static Canvas ClothOlive() => Cloth(Olive, 40);

    /// <summary>Plain grey cloth.</summary>
    public static Canvas ClothGrey() => Cloth(Grey, 41);

    /// <summary>Skin for hands and necks.</summary>
    public static Canvas Skin() => SkinOf(Tan);

    /// <summary>Skin of a colour, for a nose and hands that belong to the face.</summary>
    private static Canvas SkinOf(Rgba skin) =>
        new Canvas(32, 32).Paint((x, y) => Worn(skin, x, y, 32, 8, 42, 0.08f)).Quantise(Ramp(skin, 3, 0.9f, 1.08f));

    /// <summary>Black boot leather with a dull shine and a sole line.</summary>
    public static Canvas Boot()
    {
        Rgba leather = C(0x26221E);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float shine = y % 32 is >= 6 and < 10 ? 1.9f : 1f;
            Rgba colour = Worn(leather, x, y, 32, 8, 43, 0.2f).Scaled(shine);
            return y % 32 >= 29 ? C(0x12100E) : colour;
        }).Quantise(Join(Ramp(leather, 4, 0.8f, 2f), [C(0x12100E)]));
    }

    /// <summary>
    /// A face, 32 pixels square, seen from the front: the cap's band and peak across the top, then brows,
    /// eyes, nose, mouth and chin, shaded as if lit from above.
    /// </summary>
    private static Canvas Face(Rgba skin, Rgba hair, bool moustache, bool stubble, bool wideJaw)
    {
        const int size = 32;
        Rgba shade = skin.Scaled(0.78f), deep = skin.Scaled(0.58f), lit = skin.Scaled(1.12f);
        Rgba white = C(0xE8E4DC), pupil = C(0x1C1A18), lip = skin.Mixed(C(0x8A3A30), 0.55f);
        Canvas canvas = new(size, size, skin);

        // Cheeks fall away to the sides; the jaw narrows unless it is a wide one.
        canvas.Change((x, y, colour) =>
        {
            int fromSide = Math.Min(x, size - 1 - x);
            int jaw = wideJaw ? 2 : Math.Max(2, (y - 20) / 2 + 2);
            if (y > 12 && fromSide < jaw)
            {
                return deep;
            }

            return y > 12 && fromSide < jaw + 2 ? shade : colour;
        });

        // Hair: a cropped fringe with an uneven edge, coming down at the temples, and a lit forehead under
        // it. A cap, when worn, is its own part and covers the top third of this.
        for (int x = 0; x < size; x++)
        {
            int fromSide = Math.Min(x, size - 1 - x);
            int fringe = 5 + (fromSide < 4 ? 6 - fromSide : 0) + (int)(Noise.Hash(x, 0, 60) * 2f);
            canvas.Rect(x, 0, 1, fringe, hair.Scaled(0.9f + 0.3f * Noise.Hash(x, 1, 61)));
        }

        canvas.Rect(9, 9, 14, 2, lit);

        // Brows and eyes.
        canvas.Rect(7, 14, 7, wideJaw ? 1 : 2, hair).Rect(18, 14, 7, wideJaw ? 1 : 2, hair);
        canvas.Rect(8, 16, 5, 2, white).Rect(19, 16, 5, 2, white);
        canvas.Rect(10, 16, 2, 2, pupil).Rect(21, 16, 2, 2, pupil);
        canvas.Rect(8, 18, 5, 1, shade).Rect(19, 18, 5, 1, shade);

        // Nose: a lit bridge, a shadow down one side and under the tip.
        canvas.Rect(15, 15, 2, 7, lit).Rect(17, 16, 1, 6, shade).Rect(14, 22, 4, 1, deep);

        // Mouth and chin.
        if (moustache)
        {
            canvas.Rect(11, 23, 10, 2, hair).Rect(10, 24, 2, 1, hair).Rect(20, 24, 2, 1, hair);
        }

        canvas.Rect(12, 25, 8, 1, lip).Rect(13, 26, 6, 1, shade);
        canvas.Rect(12, 29, 8, 1, lit).Rect(8, 31, 16, 1, deep);

        if (stubble)
        {
            canvas.Change((x, y, colour) =>
                y >= 22 && (x + y) % 2 == 0 && colour == skin ? skin.Mixed(hair, 0.3f) : colour);
        }

        return canvas.Quantise(Join(Ramp(skin, 5, 0.58f, 1.12f), Ramp(hair, 3, 0.9f, 1.2f), [white, pupil, lip, skin.Mixed(hair, 0.3f)]));
    }

    /// <summary>
    /// The front of a cap, 32 pixels square: cloth, a darker band along the bottom, and a brass badge in the
    /// middle. The rest of the cap is plain cloth.
    /// </summary>
    private static Canvas CapFront(Rgba cloth, int seed)
    {
        Rgba brass = C(0xC8B048);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Weave(cloth, x, y, 32, seed));
        canvas.Rect(0, 22, 32, 10, cloth.Scaled(0.6f)).Rect(0, 22, 32, 1, cloth.Scaled(0.45f));
        canvas.Rect(13, 6, 6, 9, brass).Rect(14, 5, 4, 1, brass).Rect(14, 15, 4, 1, brass);
        canvas.Rect(15, 8, 2, 5, brass.Scaled(0.55f)).Rect(13, 6, 6, 1, brass.Scaled(1.25f));
        return canvas.Quantise(Join(Ramp(cloth, 6, 0.45f, 1.2f), Ramp(brass, 3, 0.55f, 1.25f)));
    }

    /// <summary>Cropped hair with a ragged lower edge, then bare neck. Tiles round the head.</summary>
    private static Canvas HeadSide(Rgba skin, Rgba hair) =>
        new Canvas(32, 32).Paint((x, y) =>
        {
            int hairline = 21 + (int)(Noise.Hash(x % 32, 0, 62) * 3f);
            if (y < hairline)
            {
                return hair.Scaled(0.85f + 0.4f * Noise.Grain(x, y, 32, 45));
            }

            return y == hairline ? skin.Scaled(0.7f) : Worn(skin, x, y, 32, 8, 46, 0.08f);
        }).Quantise(Join(Ramp(hair, 4, 0.85f, 1.25f), Ramp(skin, 3, 0.7f, 1.08f)));

    /// <summary>
    /// The front of a jacket, 64 pixels square: collar, a row of buttons, two flapped chest pockets, and a
    /// belt with a buckle along the bottom.
    /// </summary>
    private static Canvas Uniform(Rgba cloth, Rgba belt, Rgba metal, bool tie)
    {
        const int size = 64;
        Rgba fold = cloth.Scaled(0.7f), lit = cloth.Scaled(1.2f), shirt = C(0xC8C4B4);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 47));

        // Collar: a V of shirt (and tie) between two lapels.
        for (int y = 0; y < 14; y++)
        {
            int half = 7 - y / 2;
            canvas.Rect(32 - half, y, half * 2, 1, shirt);
            canvas[32 - half - 1, y] = lit;
            canvas[32 + half, y] = fold;
            if (tie)
            {
                canvas.Rect(31, y, 2, 1, C(0x3A1E1E));
            }
        }

        // The front edge and its buttons.
        canvas.Rect(32, 14, 1, size - 24, fold);
        for (int y = 18; y < size - 12; y += 9)
        {
            canvas.Rect(29, y, 2, 2, metal);
            canvas[30, y + 2] = fold;
        }

        // Chest pockets with pointed flaps.
        foreach (int x in new[] { 8, 39 })
        {
            canvas.Panel(x, 20, 17, 16, cloth, fold, lit);
            canvas.Rect(x, 20, 17, 5, cloth.Scaled(1.08f)).Rect(x, 25, 17, 1, fold);
            canvas.Rect(x + 8, 23, 2, 2, metal);
        }

        if (tie)
        {
            // A ribbon bar over the left pocket.
            canvas.Rect(40, 15, 4, 3, C(0xB03A30)).Rect(44, 15, 4, 3, C(0xD8C050)).Rect(48, 15, 4, 3, C(0x3A5AA0));
        }

        // Shoulder seams, and the belt.
        canvas.Rect(0, 2, 12, 1, fold).Rect(size - 12, 2, 12, 1, fold);
        canvas.Rect(0, size - 9, size, 7, belt).Rect(0, size - 9, size, 1, belt.Scaled(1.8f));
        canvas.Panel(27, size - 10, 10, 9, metal, metal.Scaled(1.2f), metal.Scaled(0.6f));

        return canvas.Quantise(Join(
            Ramp(cloth, 5, 0.7f, 1.2f), Ramp(belt, 2, 1f, 1.8f), Ramp(metal, 3, 0.6f, 1.2f),
            [shirt, C(0x3A1E1E), C(0xB03A30), C(0xD8C050), C(0x3A5AA0)]));
    }

    /// <summary>Plain cloth: a fine weave with soft folds.</summary>
    private static Canvas Cloth(Rgba cloth, int seed) =>
        new Canvas(32, 32).Paint((x, y) => Weave(cloth, x, y, 32, seed)).Quantise(Ramp(cloth, 5, 0.7f, 1.2f));

    private static Rgba Weave(Rgba cloth, int x, int y, int size, int seed)
    {
        // Long soft folds, broken up by the weave so they don't snap into hard-edged patches.
        float fold = Noise.Stretched(x, y, size, 16, 32, seed);
        float thread = (x + y) % 2 == 0 ? 1.05f : 0.95f;
        return cloth.Scaled((0.9f + fold * 0.2f) * thread);
    }
}
