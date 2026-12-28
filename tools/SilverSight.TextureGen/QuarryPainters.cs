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

    /// <summary>The side of something heavy and yellow: pressed ribs, chipped paint, and dust thrown up from below.</summary>
    public static Canvas PlantYellow()
    {
        Rgba paint = C(0xC8922A), rib = C(0x94681C), rust = C(0x6A3E22), dust = C(0x9C8462);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float worn = Noise.Cloud(x, y, S, 8, 4821), grain = Noise.Grain(x, y, S, 4822);
            if (y > 46 && grain < (y - 46) / 20f)
            {
                return dust;
            }

            return worn > 0.78f ? rust : x % 16 < 2 || y < 3 ? rib : x % 16 == 2 ? paint.Scaled(1.18f) : paint.Scaled(0.92f + 0.14f * worn);
        }).Quantise(Join(Ramp(paint, 4, 0.86f, 1.18f), [rib, rust, dust]));
    }
}
