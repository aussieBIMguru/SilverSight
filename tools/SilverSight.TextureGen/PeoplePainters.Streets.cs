using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// People in the street (STREETS, R42). The commuters are in colours and the agents are the only ones in
// near-black, with a white collar: that is what has to be told apart at twenty metres in the rain.
internal static partial class PeoplePainters
{
    private static readonly Rgba AgentCoat = C(0x17191D), MacCoat = C(0xB09A70), RustCoat = C(0x8A4A30), SkyCoat = C(0x4C74A0), BerryCoat = C(0x9A3048);

    public static Canvas CoatAgent() => Overcoat(AgentCoat, C(0xDCDCD4), C(0x101012), 4301);

    public static Canvas CoatMac() => Overcoat(MacCoat, C(0xC8D0D8), C(0x7A2C2C), 4302);

    public static Canvas CoatRust() => Overcoat(RustCoat, C(0xD8CCB0), C(0x3A4A38), 4303);

    public static Canvas CoatSky() => Overcoat(SkyCoat, C(0xE0DCD0), null, 4304);

    public static Canvas CoatBerry() => Overcoat(BerryCoat, C(0xD0C8B8), null, 4305);

    public static Canvas ClothAgent() => Cloth(AgentCoat, 4306);

    public static Canvas ClothMac() => Cloth(MacCoat, 4307);

    public static Canvas ClothRust() => Cloth(RustCoat, 4308);

    public static Canvas ClothSky() => Cloth(SkyCoat, 4309);

    public static Canvas ClothBerry() => Cloth(BerryCoat, 4310);

    /// <summary>A clean-shaven man with a pale curl of wire from his ear to his collar.</summary>
    public static Canvas FaceAgent()
    {
        Canvas face = Face(Pale, DarkHair, moustache: false, stubble: false, wideJaw: false);
        Rgba wire = C(0xE8E4DC);
        face.Rect(29, 13, 2, 3, wire);
        for (int y = 16; y < 32; y++)
        {
            face.Rect(y % 4 < 2 ? 29 : 30, y, 1, 1, wire);
        }

        return face;
    }

    /// <summary>The front of an overcoat: wide lapels over a shirt, with a tie or without, and one row of buttons.</summary>
    private static Canvas Overcoat(Rgba cloth, Rgba shirt, Rgba? tie, int seed)
    {
        const int size = 32;
        Rgba fold = cloth.Scaled(0.65f), lapel = cloth.Scaled(1.35f), button = cloth.Scaled(0.45f);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Worn(cloth, x, y, size, 8, seed, 0.1f));
        for (int y = 0; y < 14; y++)
        {
            int half = Math.Max(1, 6 - y / 2);
            canvas.Rect(16 - half, y, half * 2, 1, shirt).Rect(16 - half - 2, y, 2, 1, lapel).Rect(16 + half, y, 2, 1, lapel);
            if (tie is Rgba colour)
            {
                canvas.Rect(15, y, 2, 1, colour);
            }
        }

        canvas.Rect(16, 14, 1, size - 14, fold);
        foreach (int y in (int[])[16, 22, 28])
        {
            canvas.Rect(13, y, 2, 2, button);
        }

        canvas.Rect(4, 21, 6, 1, fold).Rect(22, 21, 6, 1, fold);
        return canvas.Quantise(Join(Ramp(cloth, 4, 0.8f, 1.15f), tie is Rgba worn ? [fold, lapel, button, shirt, worn] : [fold, lapel, button, shirt]));
    }
}