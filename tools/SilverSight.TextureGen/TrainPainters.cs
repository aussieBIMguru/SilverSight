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

    /// <summary>A van's floor: worn deal planks laid along it, dark in the joints, scuffed pale down the middle of each.</summary>
    public static Canvas FloorPlanks()
    {
        Rgba plank = C(0x5A4A38), joint = C(0x241C14), scuff = C(0x74644E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int board = y / 8;
            if (y % 8 == 0 || (x + board * 23) % 64 == 0)
            {
                return joint;
            }

            Rgba wood = Worn(plank, x / 2 * 2, board * 8, S, 8, 161, 0.1f);
            return y % 8 is 3 or 4 && Noise.Grain(x, y, S, 162) > 0.62f ? scuff : wood;
        }).Quantise(Join(Ramp(plank, 4, 0.86f, 1.12f), [joint, scuff]));
    }

    /// <summary>
    /// The inside of a goods van: upright tongue-and-groove boards painted a dull brown-red, a darker
    /// rail at waist height, the paint rubbed thin below it.
    /// </summary>
    public static Canvas VanBoards()
    {
        Rgba paint = C(0x5C3A30), groove = C(0x2C1C18), rail = C(0x3A2620), bare = C(0x6E5A48);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y;
            if (up is >= 22 and <= 25)
            {
                return up == 25 ? bare : rail;
            }

            if (x % 8 == 0)
            {
                return groove;
            }

            Rgba board = Worn(paint, x / 8 * 8, up / 16 * 16, S, 8, 163, 0.08f);
            return up < 22 && Noise.Grain(x, y, S, 164) > 0.8f ? bare : board;
        }).Quantise(Join(Ramp(paint, 4, 0.88f, 1.1f), [groove, rail, bare]));
    }

    /// <summary>A locomotive's cab from inside: black iron plate in riveted sheets, soot in the corners, a dull shine where hands go.</summary>
    public static Canvas CabPlate()
    {
        Rgba iron = C(0x26282C), seam = C(0x101214), rivet = C(0x44484E), soot = C(0x18181A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool onSeam = x % 32 == 0 || y % 32 == 0;
            if (onSeam)
            {
                return seam;
            }

            bool nearSeam = x % 32 is 3 or 29 || y % 32 is 3 or 29;
            if (nearSeam && (x + y) % 8 == 0)
            {
                return rivet;
            }

            return Noise.Cloud(x, y, S, 8, 165) > 0.62f ? soot : Worn(iron, x, y, S, 8, 166, 0.08f);
        }).Quantise(Join(Ramp(iron, 3, 0.9f, 1.1f), [seam, rivet, soot]));
    }

    /// <summary>A tail lamp's red glass, lit: it glows by itself.</summary>
    public static Canvas TailGlow()
    {
        Rgba red = C(0xE02818), core = C(0xFF7850), rim = C(0x501008);
        return new Canvas(16, 16).Paint((x, y) =>
        {
            float away = MathF.Sqrt((x - 7.5f) * (x - 7.5f) + (y - 7.5f) * (y - 7.5f));
            return away > 7f ? rim : away < 3f ? core : red;
        }).Quantise([red, core, rim]);
    }

    /// <summary>A sheet of paper with lines of typing on it and a stamp in one corner.</summary>
    public static Canvas Paper()
    {
        Rgba sheet = C(0xE6E0CC), ink = C(0x34343C), stamp = C(0x8A2A22), edge = C(0xB8B09A);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            if (Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y)) < 1)
            {
                return edge;
            }

            if (x is >= 21 and <= 27 && y is >= 3 and <= 8)
            {
                return (x + y) % 2 == 0 ? stamp : sheet;
            }

            return y % 4 == 2 && y > 9 && x is >= 4 and <= 27 && Noise.Grain(x, y, 32, 167) > 0.3f ? ink : sheet;
        }).Quantise([sheet, ink, stamp, edge]);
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
