using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// Act Three's new people (R62; ai/ACT3.md): the twins, Haoran, and the three hired killers. First guesses, judged from stills.
internal static partial class PeoplePainters
{
    private static readonly Rgba TwinSkin = C(0xDDB490), RavenHair = C(0x1A181C), Plum = C(0x3E2238), Blond = C(0xC89A48), Mustard = C(0xC47A1E),
        Porcelain = C(0xE6CDBE), Platinum = C(0xDCD2B4), FurWhite = C(0xDADDE2), Ink = C(0x191B2A);

    /// <summary>The one face Yin and Yang share: a straight black fringe, and a dark red mouth.</summary>
    public static Canvas FaceTwin() => FaceWoman(TwinSkin, RavenHair, C(0x8E1F2C), fringe: true);

    /// <summary>Their hair, black.</summary>
    public static Canvas HairAllRaven() => HairAll(RavenHair, 6201);

    /// <summary>The sides, back and top of a black-haired head.</summary>
    public static Canvas HairRaven() => HeadSide(TwinSkin, RavenHair);

    /// <summary>Yin's tunic: black, edged and sashed in white.</summary>
    public static Canvas TunicYin() => Tunic(C(0x202126), C(0xE2E0DA), 6202);

    /// <summary>Yang's: the same the other way about.</summary>
    public static Canvas TunicYang() => Tunic(C(0xDAD8D0), C(0x1E1F24), 6203);

    /// <summary>Haoran: a broad face of fifty, black hair, a moustache, and gold-rimmed glasses.</summary>
    public static Canvas FaceHaoran()
    {
        Canvas face = Face(C(0xCFA27A), RavenHair, moustache: true, stubble: false, wideJaw: true);
        Rgba gold = C(0xD8B24A);
        foreach (int x in new[] { 7, 18 })
        {
            face.Rect(x, 15, 7, 1, gold).Rect(x, 19, 7, 1, gold).Rect(x, 15, 1, 5, gold).Rect(x + 6, 15, 1, 5, gold);
        }

        return face.Rect(14, 16, 4, 1, gold);
    }

    /// <summary>The front of his suit: plum, over a black shirt, with a gold tie.</summary>
    public static Canvas SuitPlum()
    {
        const int size = 64;
        Rgba lapel = Plum.Scaled(1.45f), fold = Plum.Scaled(0.55f), shirt = C(0x16151A), tie = C(0xC9A23C);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(Plum, x, y, size, 6204));
        for (int y = 0; y < 34; y++)
        {
            int half = Math.Max(1, 11 - y / 3);
            canvas.Rect(32 - half, y, half * 2, 1, shirt).Rect(32 - half - 5, y, 5, 1, lapel).Rect(32 + half, y, 5, 1, lapel);
        }

        canvas.Rect(29, 1, 6, 4, tie).Rect(30, 5, 4, 22, tie).Rect(30, 27, 4, 1, tie.Scaled(0.7f));
        canvas.Rect(32, 34, 1, size - 34, fold).Rect(29, 38, 3, 3, tie).Rect(8, 46, 13, 1, fold).Rect(43, 46, 13, 1, fold).Rect(46, 18, 7, 3, tie);
        return canvas.Quantise(Join(Ramp(Plum, 6, 0.55f, 1.5f), [shirt, tie, tie.Scaled(0.7f)]));
    }

    /// <summary>The cloth of it.</summary>
    public static Canvas ClothPlum() => Cloth(Plum, 6205);

    /// <summary>BlitzKrieg: a wide pink face, a full blond beard, and a grin in the middle of it.</summary>
    public static Canvas FaceBlitz()
    {
        Canvas face = Face(C(0xE0AE90), Blond, moustache: true, stubble: false, wideJaw: true);
        for (int y = 22; y < 32; y++)
        {
            int inset = y < 25 ? 2 : 1;
            for (int x = inset; x < 32 - inset; x++)
            {
                if (y > 23 || x is < 8 or > 23)
                {
                    face[x, y] = Blond.Scaled(0.78f + 0.36f * Noise.Hash(x, y, 6206));
                }
            }
        }

        Rgba teeth = C(0xF0ECE0), lip = C(0x7E3A30);
        Rgba skin = C(0xE0AE90), cheek = C(0xD88A78);
        face.Rect(10, 24, 12, 1, lip).Rect(11, 25, 10, 2, teeth).Rect(12, 27, 8, 1, lip).Rect(6, 20, 3, 2, cheek).Rect(23, 20, 3, 2, cheek);
        return face.Quantise(Join(Ramp(skin, 4, 0.6f, 1.12f), Ramp(Blond, 5, 0.76f, 1.16f), [teeth, lip, cheek, C(0xE8E4DC), C(0x1C1A18)]));
    }

    /// <summary>The sides, back and top of his head.</summary>
    public static Canvas HairBlond() => HeadSide(C(0xE0AE90), Blond);

    /// <summary>The front of his jacket: mustard, padded in bands, with a zip and a pale roll-neck above it. Nothing of any army's.</summary>
    public static Canvas JacketBlitz()
    {
        const int size = 64;
        Rgba fold = Mustard.Scaled(0.6f), lit = Mustard.Scaled(1.25f), wool = C(0xE4DCC6), zip = C(0xB8BCC4), strap = C(0x2A2420);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Worn(y % 12 == 11 ? fold : y % 12 < 3 ? lit : Mustard, x, y, size, 8, 6207, 0.08f));
        canvas.Rect(20, 0, 24, 8, wool).Rect(20, 3, 24, 1, wool.Scaled(0.8f)).Rect(20, 8, 24, 1, fold).Rect(31, 9, 2, size - 9, zip);

        // The straps of two slings, crossed: he carries one for each hand.
        for (int y = 8; y < size; y++)
        {
            int at = 6 + (y - 8) * 46 / (size - 8);
            canvas.Rect(at, y, 5, 1, strap).Rect(size - 5 - at, y, 5, 1, strap);
        }

        return canvas.Quantise(Join(Ramp(Mustard, 6, 0.55f, 1.3f), Ramp(wool, 2, 0.8f, 1f), [zip, strap]));
    }

    /// <summary>The cloth of it.</summary>
    public static Canvas ClothMustard() => Cloth(Mustard, 6208);

    /// <summary>Ice Queen: very pale, platinum hair drawn back, a bright red mouth.</summary>
    public static Canvas FaceIce() => FaceWoman(Porcelain, Platinum.Scaled(0.85f), C(0xC01828), fringe: false);

    /// <summary>Her hair.</summary>
    public static Canvas HairAllIce() => HairAll(Platinum, 6209);

    /// <summary>The sides, back and top of her head.</summary>
    public static Canvas HairIce() => HeadSide(Porcelain, Platinum);

    /// <summary>The front of her coat: white fur, a deep collar, and a pale blue belt.</summary>
    public static Canvas CoatIce()
    {
        const int size = 64;
        Rgba belt = C(0x6C9CC8), dress = C(0x2C4468);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Fur(x, y));
        for (int y = 0; y < 26; y++)
        {
            int half = Math.Max(1, 9 - y / 3);
            canvas.Rect(32 - half, y, half * 2, 1, y < 7 ? Porcelain : dress);
            canvas.Rect(32 - half - 2, y, 2, 1, FurWhite.Scaled(0.72f)).Rect(32 + half, y, 2, 1, FurWhite.Scaled(0.72f));
        }

        canvas.Rect(32, 26, 1, size - 26, FurWhite.Scaled(0.66f)).Rect(0, 46, size, 6, belt).Rect(28, 45, 8, 8, C(0xD8DCE4));
        return canvas.Quantise(Join(Ramp(FurWhite, 5, 0.66f, 1.1f), [belt, dress, Porcelain]));
    }

    /// <summary>The fur of it. Tiles both ways.</summary>
    public static Canvas FurIce() => new Canvas(64, 64).Paint((x, y) => Fur(x, y)).Quantise(Ramp(FurWhite, 5, 0.7f, 1.1f));

    /// <summary>Kurayami's mask: black lacquer, two slits, and one red line from the brow to the chin. Nobody has seen behind it.</summary>
    public static Canvas MaskKurayami()
    {
        Rgba lacquer = C(0x1C1A20), shine = C(0x5A5868), red = C(0xB01C24), slit = C(0x050506);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => lacquer.Scaled(MathF.Abs(x - 15.5f) > 11f ? 0.7f : y < 10 ? 1.5f : 1.15f));
        canvas.Rect(6, 15, 8, 2, slit).Rect(18, 15, 8, 2, slit).Rect(6, 14, 8, 1, shine).Rect(18, 14, 8, 1, shine);
        canvas.Rect(15, 0, 2, 32, red).Rect(8, 5, 5, 1, shine).Rect(10, 25, 12, 1, slit);
        return canvas.Quantise(Join(Ramp(lacquer, 4, 0.7f, 1.6f), [shine, red, slit]));
    }

    /// <summary>The front of what goes with it: ink blue wrapped across itself, and a red cord.</summary>
    public static Canvas WrapKurayami()
    {
        const int size = 64;
        Rgba edge = Ink.Scaled(1.9f), red = C(0xA01C24);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(Ink, x, y, size, 6210));
        for (int y = 0; y < 44; y++)
        {
            canvas.Rect(Math.Max(0, 44 - y * 30 / 44), y, 3, 1, edge).Rect(Math.Min(size - 3, 18 + y / 3), Math.Min(y, 18), 3, 1, edge);
        }

        canvas.Rect(0, 44, size, 7, Ink.Scaled(0.6f)).Rect(0, 46, size, 2, red).Rect(36, 46, 3, 12, red);
        return canvas.Quantise(Join(Ramp(Ink, 5, 0.6f, 1.3f), [edge, red]));
    }

    /// <summary>The cloth of it.</summary>
    public static Canvas ClothInk() => Cloth(Ink, 6211);

    /// <summary>The front of a helmet that stops a round: bright steel with a ridge down it, a dark rim and two rivets. Nothing else anybody wears shines.</summary>
    public static Canvas HelmetPlate()
    {
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Plate(x, y).Scaled(y < 6 ? 1.12f : 1f));
        canvas.Rect(15, 0, 2, 25, PlateSteel.Scaled(1.3f)).Rect(17, 0, 1, 25, PlateSteel.Scaled(0.7f));
        canvas.Rect(0, 25, 32, 7, C(0x2A2C32)).Rect(0, 25, 32, 1, PlateSteel.Scaled(1.3f)).Rect(5, 28, 2, 2, PlateSteel).Rect(25, 28, 2, 2, PlateSteel);
        return canvas.Quantise(Join(Ramp(PlateSteel, 6, 0.65f, 1.3f), [C(0x2A2C32)]));
    }

    /// <summary>The shell of it. Tiles both ways.</summary>
    public static Canvas HelmetShell() => new Canvas(32, 32).Paint(Plate).Quantise(Ramp(PlateSteel, 5, 0.8f, 1.2f));

    private static readonly Rgba PlateSteel = C(0xA9B4C0);

    private static Rgba Plate(int x, int y) => Worn(PlateSteel, x, y, 32, 8, 6214, 0.12f);

    /// <summary>A tunic buttoned to the throat and over to one side, with its edges and sash in another colour.</summary>
    private static Canvas Tunic(Rgba cloth, Rgba edge, int seed)
    {
        const int size = 64;
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, seed));
        canvas.Rect(22, 0, 20, 5, edge).Rect(31, 0, 2, 5, cloth);
        for (int y = 5; y < 20; y++)
        {
            canvas.Rect(32 + (y - 5), y, 2, 1, edge);
        }

        canvas.Rect(47, 20, 2, 24, edge);
        foreach (int y in new[] { 11, 20, 28, 36 })
        {
            canvas.Rect(y == 11 ? 36 : 43, y, 8, 2, edge);
        }

        canvas.Rect(0, 44, size, 9, edge).Rect(0, 48, size, 1, edge.Scaled(0.8f)).Rect(14, 53, 6, 11, edge);
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.75f, 1.2f), [edge, edge.Scaled(0.8f)]));
    }

    private static Rgba Fur(int x, int y) =>
        FurWhite.Scaled(0.78f + 0.2f * Noise.Stretched(x, y, 64, 4, 8, 6212) + 0.16f * Noise.Grain(x, y, 64, 6213));
}
