using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>What MANSION needed that nothing else had: a dog's coat, and a biscuit. All our own.</summary>
internal static class MansionPainters
{
    private const int S = 64;

    /// <summary>A short coat: fine hairs all lying the one way, in a few close shades.</summary>
    /// <param name="colour">The coat's colour.</param>
    /// <param name="seed">Which piece of it.</param>
    public static Canvas Coat(int colour, int seed)
    {
        Rgba coat = C(colour), deep = coat.Scaled(0.72f), tip = coat.Scaled(1.22f);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float hair = Noise.Stretched(x, y, S, 2, 16, seed), patch = Noise.Cloud(x, y, S, 16, seed + 1);
            return hair > 0.78f ? tip : hair < 0.2f ? deep : coat.Scaled(0.9f + 0.2f * patch);
        }).Quantise(Join(Ramp(coat, 4, 0.88f, 1.1f), [deep, tip]));
    }

    /// <summary>A baked biscuit: golden, darker at the edges, pricked with a fork.</summary>
    public static Canvas Biscuit()
    {
        Rgba baked = C(0xC08C4C), edge = C(0x8A5C2C), hole = C(0x5E3C1C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 5 || y < 5 || x > 58 || y > 58)
            {
                return edge;
            }

            return x % 16 is 7 or 8 or 9 && y % 16 is 7 or 8 or 9 ? hole : baked.Scaled(0.9f + 0.2f * Noise.Cloud(x, y, S, 8, 4911));
        }).Quantise(Join(Ramp(baked, 4, 0.9f, 1.1f), [edge, hole]));
    }
}
