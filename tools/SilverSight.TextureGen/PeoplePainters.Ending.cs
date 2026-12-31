using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// The grey-haired man of the ending's last scene (R36): an older face, and grey hair cut short.
internal static partial class PeoplePainters
{
    private static readonly Rgba GreyHair = C(0xA8A8A6);
    private static readonly Rgba Sallow = C(0xCCA688);

    /// <summary>A lean older man with grey hair and brows, clean shaven.</summary>
    public static Canvas FaceGrey() => Face(Sallow, GreyHair, moustache: false, stubble: false, wideJaw: false);

    /// <summary>The sides, back and top of his head.</summary>
    public static Canvas HairGrey() => HeadSide(Sallow, GreyHair);

    /// <summary>
    /// A face and hair in shadow, for the two whose faces nobody is shown (R59): near enough black, with only the edge of a cheek and a brow
    /// a shade lighter, so that there is a head there and nobody to know it by.
    /// </summary>
    public static Canvas FaceShade()
    {
        Rgba dark = C(0x17151A), edge = C(0x231F24);
        return new Canvas(32, 32).Paint((x, y) => (y is 11 or 12 && x is > 6 and < 26) || (x is 5 or 26 && y > 14) || (y is 24 && x is > 11 and < 21) ? edge : dark);
    }

    /// <inheritdoc cref="FaceShade"/>
    public static Canvas HairShade() => new Canvas(32, 32).Paint((x, y) => (x * 7 + y * 3) % 11 == 0 ? C(0x1C191E) : C(0x100E12));
}
