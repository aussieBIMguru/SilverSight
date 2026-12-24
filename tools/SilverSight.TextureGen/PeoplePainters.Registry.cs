using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// The Registry at night (ARCHIVE): the night staff's dark blue, and Marsh in her own teal with red
// hair. All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba RegistryBlue = C(0x2A3A5C);
    private static readonly Rgba MarshTeal = C(0x1F6E72);
    private static readonly Rgba RedHair = C(0x8E3A1C);

    /// <summary>The front of the night staff's tunic: dark blue, a belt, silver buttons, a collar and tie.</summary>
    public static Canvas UniformBlue() => Uniform(RegistryBlue, C(0x14181E), C(0xC4C8CC), tie: true);

    /// <summary>The front of their cap.</summary>
    public static Canvas CapBlue() => CapFront(RegistryBlue, 331);

    /// <summary>Plain dark blue cloth for sleeves, trousers and backs.</summary>
    public static Canvas ClothBlue() => Cloth(RegistryBlue, 332);

    /// <summary>Plain teal cloth: Marsh's skirt, sleeves and back.</summary>
    public static Canvas ClothTeal() => Cloth(MarshTeal, 333);

    /// <summary>The side of a red-haired head.</summary>
    public static Canvas HairRed() => HeadSide(Pale, RedHair);

    /// <summary>Red hair with no neck showing: the back of a bob.</summary>
    public static Canvas HairAllRed() => HairAll(RedHair, 334);

    /// <summary>Marsh's face: pale, red hair with a fringe, a red mouth.</summary>
    public static Canvas FaceMarsh() => FaceWoman(Pale, RedHair, C(0xA8303A), fringe: true);

    /// <summary>
    /// The front of Marsh's blouse, 64 pixels square: teal, a soft cream collar open at the throat, a row
    /// of small pearl buttons, a narrow dark belt at the waist.
    /// </summary>
    public static Canvas BlouseTeal()
    {
        const int size = 64;
        Rgba cloth = MarshTeal, fold = cloth.Scaled(0.7f), lit = cloth.Scaled(1.25f), collar = C(0xE0DACA), pearl = C(0xECE8DC), belt = C(0x16282A);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 335));
        for (int y = 0; y < 12; y++)
        {
            int half = 7 - y / 2;
            canvas.Rect(32 - half, y, half * 2, 1, Worn(Pale, 32, y, size, 8, 336, 0.05f));
            canvas.Rect(32 - half - 5, y, 5, 1, collar.Scaled(y < 2 ? 0.88f : 1f));
            canvas.Rect(32 + half, y, 5, 1, collar.Scaled(y < 2 ? 0.88f : 1f));
        }

        canvas.Rect(32, 12, 1, size - 12, fold);
        for (int y = 16; y < size - 12; y += 8)
        {
            canvas.Rect(31, y, 2, 2, pearl);
        }

        canvas.Rect(10, 24, 10, 1, fold).Rect(44, 24, 10, 1, fold).Rect(12, 25, 6, 1, lit).Rect(46, 25, 6, 1, lit);
        canvas.Rect(0, size - 9, size, 5, belt).Rect(29, size - 10, 6, 7, C(0xB8A060));
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.7f, 1.25f), Ramp(Pale, 3, 0.86f, 1.06f), [collar, collar.Scaled(0.88f), pearl, belt, C(0xB8A060)]));
    }
}