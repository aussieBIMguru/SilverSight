using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>What FORTRESS is made of (R55): dressed sandstone for its walls and terraces, and underneath, a clean white floor and the tanks. All original.</summary>
internal static class FortressStone
{
    private const int S = 64;

    private static readonly Rgba Sand = C(0xCDB184), Joint = C(0x8C744E);

    /// <summary>Dressed blocks in even courses, each a shade of its own, with thin joints. Tiles both ways.</summary>
    public static Canvas Blocks() => new Canvas(S, S).Paint((x, y) =>
    {
        int row = y / 16, along = (x + row % 2 * 16) % S, block = along / 32;
        if (y % 16 == 15 || along % 32 == 31)
        {
            return Joint;
        }

        float shade = 0.9f + 0.18f * Noise.Hash(block, row, 5521);
        return Worn(Sand, x, y, S, 8, 5522, 0.07f).Scaled(y % 16 == 0 || along % 32 == 0 ? shade * 1.14f : shade);
    }).Quantise(Join(Ramp(Sand, 6, 0.8f, 1.2f), [Joint]));

    /// <summary>Square flags of the same stone, laid true. Tiles both ways.</summary>
    public static Canvas Flags() => new Canvas(S, S).Paint((x, y) =>
    {
        if (x % 32 == 31 || y % 32 == 31)
        {
            return Joint.Scaled(1.1f);
        }

        float shade = 0.88f + 0.14f * Noise.Hash(x / 32, y / 32, 5523);
        return Worn(Sand, x, y, S, 16, 5524, 0.06f).Scaled(shade);
    }).Quantise(Join(Ramp(Sand, 5, 0.78f, 1.1f), [Joint.Scaled(1.1f)]));

    /// <summary>Large white tiles with a thin grey joint and a little shine: nothing is ever dropped on this. Tiles both ways.</summary>
    public static Canvas LabFloor()
    {
        Rgba white = C(0xDCE4E6), joint = C(0xA4B0B4), shine = C(0xF2F8FA);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 32, down = y % 32;
            return across == 31 || down == 31 ? joint : across - down is > 8 and < 13 && across is > 14 and < 26 ? shine : white.Scaled((x / 32 + y / 32) % 2 == 0 ? 1f : 0.95f);
        }).Quantise([white, white.Scaled(0.95f), joint, shine]);
    }

    /// <summary>Smooth white wall panels, one to a tile, with a hairline joint, a soft sheen across them and a thin cyan line low down. Tiles both ways.</summary>
    public static Canvas LabPanel()
    {
        Rgba white = C(0xE2E9EB), sheen = C(0xF4F9FB), shade = C(0xD2DBDE), joint = C(0xA9B6BA), line = C(0x5CC4D4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x == S - 1 || y == S - 1)
            {
                return joint;
            }

            int slant = (x + y) % S;
            return y is 50 or 51 ? line : x == 0 || slant is > 14 and < 24 ? sheen : x == S - 2 ? shade : white;
        }).Quantise([white, sheen, shade, joint, line]);
    }

    /// <summary>A plain white ceiling with one long flush light in every panel. Tiles both ways.</summary>
    public static Canvas LabCeiling()
    {
        Rgba white = C(0xD6DEE1), edge = C(0xB0BCC0), frame = C(0x96A4A9), lit = C(0xFAFFFF);
        return new Canvas(S, S).Paint((x, y) =>
            x == S - 1 || y == S - 1 ? edge
            : x is < 10 or > 52 || y is < 25 or > 37 ? white
            : x is 10 or 52 || y is 25 or 37 ? frame : lit).Quantise([white, edge, frame, lit]);
    }

    /// <summary>A tank, from any side: cyan and lit from within, brighter up the middle, with bubbles in it and a steel band at each edge.</summary>
    public static Canvas Tank()
    {
        Rgba deep = C(0x0890A8), mid = C(0x20C4DC), bright = C(0x78F0FC), core = C(0xD4FFFF), band = C(0x50626A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float middle = 1f - MathF.Abs(x - 31.5f) / 32f + (Noise.Cloud(x, y, S, 16, 5525) - 0.5f) * 0.4f;
            return middle > 0.82f ? bright : middle > 0.42f ? mid : deep;
        });
        for (int i = 0; i < 26; i++)
        {
            canvas.Disc(8f + Noise.Hash(i, 1, 5526) * 48f, Noise.Hash(i, 2, 5527) * S, 1f + Noise.Hash(i, 3, 5528) * 1.8f, core);
        }

        canvas.Rect(0, 0, 3, S, band).Rect(S - 3, 0, 3, S, band);
        return canvas.Quantise([deep, mid, bright, core, band]);
    }
}
