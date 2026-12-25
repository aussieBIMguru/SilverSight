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
}
