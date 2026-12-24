using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// A quay in the rain (SHIPYARD): the yard guards' black oilskin capes and yellow sou'westers. All invented.
internal static partial class PeoplePainters
{
    private static readonly Rgba Oilskin = C(0x1C1E22);
    private static readonly Rgba SouwesterYellow = C(0xC8A428);

    /// <summary>Wet black oilskin for a cape's skirts, sleeves and back.</summary>
    public static Canvas ClothOilskin() => Cloth(Oilskin, 481);

    /// <summary>The front of a sou'wester: yellow oilskin over the brow.</summary>
    public static Canvas Souwester() => CapFront(SouwesterYellow, 482);

    /// <summary>
    /// The front of an oilskin cape, 64 pixels square: black, buttoned to the throat with a storm flap,
    /// and streaked with the lighter runs of water coming off it.
    /// </summary>
    public static Canvas CapeOilskin()
    {
        const int size = 64;
        Rgba cloth = Oilskin, fold = cloth.Scaled(0.6f), wet = C(0x4A5058), toggle = C(0x8A7A4A), collar = cloth.Scaled(1.35f);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Noise.Hash(x, y / 9, 483) > 0.9f ? wet : Worn(cloth, x, y, size, 8, 484, 0.08f));
        canvas.Rect(0, 0, size, 6, collar).Rect(0, 6, size, 1, fold);
        canvas.Rect(29, 7, 6, size - 7, cloth.Scaled(1.2f)).Rect(28, 7, 1, size - 7, fold).Rect(35, 7, 1, size - 7, fold);
        for (int y = 14; y < size - 6; y += 12)
        {
            canvas.Rect(30, y, 4, 2, toggle);
        }

        return canvas.Quantise(Join(Ramp(cloth, 5, 0.6f, 1.4f), [wet, toggle]));
    }
}
