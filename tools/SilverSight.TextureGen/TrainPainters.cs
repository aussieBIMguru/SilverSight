using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A night express from outside and in: the painted side of a carriage, coal in the tender, and a
/// traveller's case (TRAIN).
/// </summary>
internal static class TrainPainters
{
    private const int S = 64;

    /// <summary>
    /// The outside of a carriage: dark bottle-green panels with a thin cream line at the waist and a row
    /// of rivets under the roof, a little road dirt along the foot.
    /// </summary>
    public static Canvas Livery()
    {
        Rgba green = C(0x1E3A30), line = C(0xB8AC84), rivet = C(0x32564A), dirt = C(0x2A2C26), seam = C(0x142820);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y;
            if (x % 32 == 0)
            {
                return seam;
            }

            if (up is 30 or 31)
            {
                return line;
            }

            if (up > 58 && x % 8 == 4 && up % 2 == 0)
            {
                return rivet;
            }

            Rgba paint = Worn(green, x, y, S, 8, 151, 0.07f);
            return up < 7 && Noise.Grain(x, y, S, 152) > 0.35f + up * 0.07f ? dirt : paint;
        }).Quantise(Join(Ramp(green, 4, 0.9f, 1.1f), [line, rivet, dirt, seam]));
    }

    /// <summary>Coal in a heap: black lumps with a hard edge of shine on each, and dust between.</summary>
    public static Canvas Coal()
    {
        Rgba coal = C(0x121214), dust = C(0x08080A), shine = C(0x3C4048);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float lump = Noise.Cloud(x, y, S, 8, 153), fine = Noise.Grain(x, y, S, 154);
            float above = Noise.Cloud(x, (y + S - 1) % S, S, 8, 153);
            if (lump < 0.38f)
            {
                return dust;
            }

            // The top edge of a lump catches what light there is.
            return above < 0.38f && fine > 0.4f ? shine : coal.Scaled(0.8f + fine * 0.5f);
        }).Quantise(Join(Ramp(coal, 3, 0.8f, 1.3f), [dust, shine]));
    }

    /// <summary>A traveller's case: brown leather, two straps round it, brass corners and a lock plate.</summary>
    public static Canvas Luggage()
    {
        Rgba leather = C(0x5A3A22), strap = C(0x2E1C10), brass = C(0xA88A40), edge = C(0x3C2616);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            int rim = Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y));
            bool corner = (x < 5 || x > 26) && (y < 5 || y > 26);
            if (corner)
            {
                return brass;
            }

            if (rim < 1)
            {
                return edge;
            }

            if (x is >= 7 and <= 9 or >= 22 and <= 24)
            {
                return y % 6 == 2 ? brass : strap;
            }

            if (x is >= 14 and <= 17 && y is >= 13 and <= 16)
            {
                return brass;
            }

            return Worn(leather, x, y, 32, 4, 155, 0.12f);
        }).Quantise(Join(Ramp(leather, 4, 0.85f, 1.12f), [strap, brass, edge]));
    }
}
