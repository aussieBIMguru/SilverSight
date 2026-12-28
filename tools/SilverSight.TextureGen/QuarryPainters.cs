using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>An open quarry in the last of the sun (QUARRY): cut sandstone, lit, plain and in shade; the dust under it; and yellow plant. All our own.</summary>
internal static class QuarryPainters
{
    private const int S = 64;

    /// <summary>A cut face: beds of stone lying level, a line where each was split from the next, and the upright grooves the drills left.</summary>
    /// <param name="stone">The stone's colour in this light.</param>
    /// <param name="seed">Which piece of it.</param>
    public static Canvas CutRock(int stone, int seed)
    {
        Rgba face = C(stone), split = face.Scaled(0.5f), groove = face.Scaled(0.76f), pale = face.Scaled(1.2f);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int bed = (y + (int)(Noise.Cloud(x, 0, S, 16, seed) * 5f)) % 16;
            float block = Noise.Hash((y + 3) / 16, x / 16 + (y / 16 % 2), seed + 1);
            if (bed == 0)
            {
                return split;
            }

            if (x % 11 == 4 && Noise.Stretched(x, y, S, 8, 32, seed + 2) > 0.42f)
            {
                return groove;
            }

            Rgba colour = face.Scaled(0.88f + 0.2f * block + 0.18f * (Noise.Cloud(x, y, S, 8, seed + 3) - 0.5f));
            return bed == 1 && Noise.Grain(x, y, S, seed + 4) > 0.45f ? pale : colour;
        }).Quantise(Join(Ramp(face, 5, 0.8f, 1.14f), [split, groove, pale]));
    }

    /// <summary>Packed dust and chippings, paler where wheels have run.</summary>
    /// <param name="light">How brightly it lies: 1 in the sun, less in a shadow.</param>
    public static Canvas Ground(float light)
    {
        Rgba dust = C(0x9C8462).Scaled(light), dark = C(0x7A6648).Scaled(light), chip = C(0xB8A27C).Scaled(light);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Grain(x, y, S, 4811), patch = Noise.Cloud(x, y, S, 16, 4812);
            return grain > 0.93f ? chip : grain < 0.07f ? dark : dust.Scaled(0.88f + 0.24f * patch);
        }).Quantise(Join(Ramp(dust, 5, 0.86f, 1.12f), [dark, chip]));
    }

    /// <summary>A window with nothing to be seen through it: near black, with the evening across one corner.</summary>
    public static Canvas DarkGlass()
    {
        Rgba glass = C(0x1C2028), sheen = C(0x6A5038), frame = C(0x0C0C0E);
        return new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? frame : (x + y) % 64 is > 40 and < 50 ? sheen : glass).Quantise([glass, sheen, frame]);
    }

    /// <summary>A painted plate, bright enough to be named over a radio.</summary>
    public static Canvas SwitchPlate(int colour)
    {
        Rgba paint = C(colour), edge = paint.Scaled(0.6f);
        return new Canvas(S, S).Paint((x, y) => x < 3 || y < 3 || x > 60 || y > 60 ? edge : paint).Quantise([paint, edge]);
    }

    /// <summary>
    /// Painted plate: one colour, a little faded in patches and scuffed here and there, and nothing in it that a side of
    /// any size would cut through (until 28 Dec 2026 it had ribs and a band of dust, which fell anywhere).
    /// </summary>
    public static Canvas Painted(int colour, int seed)
    {
        Rgba paint = C(colour), scuff = paint.Scaled(0.62f);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float worn = Noise.Cloud(x, y, S, 16, seed), grain = Noise.Grain(x, y, S, seed + 1);
            return worn > 0.7f && grain > 0.86f ? scuff : paint.Scaled(0.93f + 0.14f * worn);
        }).Quantise(Join(Ramp(paint, 4, 0.9f, 1.08f), [scuff]));
    }

    /// <summary>A helicopter's skin: two dull greens in soft patches, with the lines where its plates meet.</summary>
    public static Canvas HeliSkin()
    {
        Rgba green = C(0x4A5444), dark = C(0x363E36), line = C(0x262C28), pale = C(0x5E6A58);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return line;
            }

            return (x % 32 == 2 || y % 32 == 2) && (x + y) % 6 == 0 ? pale : Noise.Cloud(x, y, S, 32, 4831) > 0.55f ? dark : green;
        }).Quantise([green, dark, line, pale]);
    }

    /// <summary>Rubber: near black, with the blocks of a tread across it.</summary>
    public static Canvas TyreWall()
    {
        Rgba rubber = C(0x24221F), gap = C(0x141312), dust = C(0x4A4136);
        return new Canvas(S, S).Paint((x, y) => y % 16 < 3 ? gap : Noise.Grain(x, y, S, 4841) > 0.9f ? dust : rubber).Quantise([rubber, gap, dust]);
    }

    /// <summary>The middle of a wheel: a dished steel disc with eight bolts round its hub.</summary>
    public static Canvas WheelHub()
    {
        Rgba rim = C(0x6A6458), dish = C(0x4C473E), hub = C(0x7E786A), bolt = C(0x25221E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = x - 31.5f, dy = y - 31.5f, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) / MathF.Tau * 8f;
            float off = MathF.Abs(turn - MathF.Round(turn));
            return r > 26f ? rim : r is > 13f and < 19f && off < 0.17f ? bolt : r < 10f ? hub : dish;
        }).Quantise([rim, dish, hub, bolt]);
    }
}