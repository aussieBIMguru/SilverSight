using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>What MANSION needed that nothing else had: a dog's coat, a biscuit, and what a great house is built and kept with. All our own.</summary>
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

    /// <summary>Roof slates: eight rows of them, each lying over the joints of the row below.</summary>
    public static Canvas Slate()
    {
        Rgba slate = C(0x515A6C), gap = C(0x262B36), edge = C(0x76809A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, along = (x + row % 2 * 4) % S, one = along / 8;
            return y % 8 == 7 || along % 8 == 0 ? gap : y % 8 == 6 ? edge : slate.Scaled(0.82f + 0.36f * Noise.Hash(one, row, 4921));
        }).Quantise(Join(Ramp(slate, 5, 0.82f, 1.18f), [gap, edge]));
    }

    /// <summary>Dressed stone in large smooth blocks with a sunk joint: what a house is faced with that means to be looked at.</summary>
    public static Canvas Ashlar()
    {
        Rgba stone = C(0xB4AA92), joint = C(0x7C735F), lip = C(0xCCC3AC);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 16, along = (x + row % 2 * 16) % S;
            return y % 16 == 15 || along % 32 == 0 ? joint : y % 16 == 0 || along % 32 == 1 ? lip : stone.Scaled(0.93f + 0.07f * Noise.Hash(along / 32, row, 4923) + 0.07f * Noise.Cloud(x, y, S, 8, 4924));
        }).Quantise(Join(Ramp(stone, 5, 0.92f, 1.08f), [joint, lip]));
    }

    /// <summary>A tall sash window: twelve panes in white bars, two sashes, a stone surround.</summary>
    /// <param name="lit">True for one with a lamp behind it.</param>
    public static Canvas Sash(bool lit)
    {
        Rgba bar = C(0xDCD8CA), shade = C(0x9A968A), pane = lit ? C(0xE8B860) : C(0x18202E), glint = lit ? C(0xF6D890) : C(0x3A4A60);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 4 || x > 59 || y < 3 || y > 60)
            {
                return x == 3 || y == 2 ? shade : bar;
            }

            bool upright = (x - 4) % 19 is 17 or 18, across = (y - 3) % 14 is 12 or 13, meet = y is 30 or 31 or 32;
            return meet ? y == 32 ? shade : bar : upright || across ? bar : (x + y) % 23 < 3 ? glint : pane.Scaled(0.92f + 0.14f * Noise.Cloud(x, y, S, 8, 4925));
        }).Quantise(Join(Ramp(pane, 3, 0.92f, 1.06f), [bar, shade, glint]));
    }

    /// <summary>Turned stone balusters under a polished handrail, open between.</summary>
    public static Canvas Balustrade()
    {
        Rgba stone = C(0xCDC6B4), dark = C(0x8C8676), wood = C(0x6A3A20), shine = C(0xA0663C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 7)
            {
                return y == 1 ? shine : wood;
            }

            if (y > 57)
            {
                return y == 58 ? stone : dark;
            }

            // Four to a repeat, each fat low down and thin at the neck.
            int from = Math.Abs(x % 16 - 8);
            float half = y < 12 || y > 53 ? 4.5f : y < 26 ? 1.6f + (y - 12) * 0.09f : 2.9f + 2.2f * MathF.Sin((y - 26) / 27f * MathF.PI);
            return from > half ? Rgba.Clear : x % 16 < 7 ? stone : dark;
        }).Quantise([stone, dark, wood, shine]);
    }

    /// <summary>Shelves of plates stood on edge, cups on hooks and a tureen or two. Tiles.</summary>
    public static Canvas China()
    {
        Rgba white = C(0xE2DED0), blue = C(0x4A68A0), shade = C(0xA09C90), wood = C(0x6E4A2C), back = C(0x2E2118);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 32, down = y % 32, one = x / 16;
            if (down > 28)
            {
                return wood;
            }

            float dx = x % 16 - 7.5f, dy = down - 20f, from = MathF.Sqrt(dx * dx + dy * dy);
            if (Noise.Hash(one, row, 4927) > 0.25f)
            {
                return from < 3.5f ? white : from < 4.6f ? blue : from < 7.4f ? white : down < 8 && MathF.Abs(dx) < 3f && down > 2 ? shade : back;
            }

            return down is > 15 and < 28 && MathF.Abs(dx) < 6f ? down == 19 ? blue : white : down is > 12 and < 16 && MathF.Abs(dx) < 3f ? shade : back;
        }).Quantise([white, blue, shade, wood, back]);
    }

    /// <summary>What shows of a floor that is wired: the joints of the tiles barely alight, and a contact in the middle of each. Clear between.</summary>
    public static Canvas LiveFloor()
    {
        Rgba joint = C(0x360A08), faint = C(0x1E0606);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 32, down = y % 32;
            bool line = across == 0 || down == 0, beside = (across is 1 or 31 || down is 1 or 31) && (x + y) % 2 == 0;
            bool contact = Math.Abs(across - 16) + Math.Abs(down - 16) <= 1;
            return line || contact ? joint : beside ? faint : Rgba.Clear;
        }).Quantise([joint, faint]);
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
