using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// The contractors of the prison with no name (PRISON; LOOKS.md, mission 9): black, a cap, no badge.
// All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba ContractorBlack = C(0x24262C);

    /// <summary>The front of a contractor's jacket: black, a dark belt, dull steel buttons, no tie.</summary>
    public static Canvas UniformBlack() => Uniform(ContractorBlack, C(0x101114), C(0x70747C), tie: false);

    /// <summary>The front of their cap, 32 pixels square: cloth and a darker band, and no badge at all.</summary>
    public static Canvas CapBlack()
    {
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Weave(ContractorBlack, x, y, 32, 341));
        canvas.Rect(0, 22, 32, 10, ContractorBlack.Scaled(0.6f)).Rect(0, 22, 32, 1, ContractorBlack.Scaled(0.45f));
        return canvas.Quantise(Ramp(ContractorBlack, 6, 0.45f, 1.2f));
    }
}
