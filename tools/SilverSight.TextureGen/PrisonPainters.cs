using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// PRISON's own surfaces (R29), so that its three floors are three places: the cells in gloss green over
/// damp concrete, the offices in cream over board with brown lino, the quarters in painted brick, and a
/// loading bay floor with its lanes marked. Walls are painted full height, top to bottom, for a three
/// metre storey: they tile across only.
/// </summary>
internal static class PrisonPainters
{
    private const int S = 64;

    /// <summary>The cell block's wall: stained grey above, institutional green gloss below, a black line between, and damp running down it.</summary>
    public static Canvas BlockWall()
    {
        Rgba upper = C(0x8E9082), gloss = C(0x3E5A48), line = C(0x1C2220), damp = C(0x4A4E44);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is 30 or 31)
            {
                return line;
            }

            // Streaks of damp: columns chosen by noise, longer down the wall.
            float streak = Noise.Hash(x / 2, 0, 71);
            bool wet = streak > 0.9f && y > 4 && y < 30 + (int)(streak * 30f);
            Rgba colour = y < 30 ? Worn(upper, x, y, S, 16, 72, 0.18f) : Worn(gloss, x, y, S, 16, 73, 0.12f);
            if (y > 31 && y < 34)
            {
                colour = colour.Scaled(1.25f);
            }

            if (y >= S - 3)
            {
                colour = colour.Scaled(0.6f);
            }

            return wet ? colour.Mixed(damp, 0.38f) : colour;
        }).Quantise(Join(Ramp(upper, 5, 0.7f, 1.15f), Ramp(gloss, 5, 0.6f, 1.3f), [line, damp]));
    }

    /// <summary>The cell block's floor: dark concrete that is never quite dry, with a sheen in the low places.</summary>
    public static Canvas BlockFloor()
    {
        Rgba concrete = C(0x4E524E), sheen = C(0x7C8C92), joint = C(0x2A2C2C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return joint;
            }

            float pool = Noise.Cloud(x, y, S, 16, 74);
            Rgba colour = Worn(concrete, x, y, S, 8, 75, 0.16f);
            return pool > 0.66f ? colour.Mixed(sheen, MathF.Min(0.7f, (pool - 0.66f) * 4f)) : colour;
        }).Quantise(Join(Ramp(concrete, 5, 0.7f, 1.2f), Ramp(sheen, 4, 0.7f, 1.05f), [joint]));
    }

    /// <summary>A cell's door: a steel frame, upright bars with the dark between them, a cross rail and a lock box.</summary>
    public static Canvas CellBars()
    {
        Rgba steel = C(0x6C7074), dark = C(0x0E1012), plate = C(0x8A8C84), rust = C(0x6A4630);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            bool frame = x < 4 || x >= S - 4 || y < 4 || y >= S - 3;
            bool bar = x % 8 is 3 or 4;
            bool rail = y is >= 30 and < 34;
            if (frame || bar || rail)
            {
                Rgba metal = Worn(steel, x, y, S, 8, 76, 0.14f);
                metal = x % 8 == 3 && !frame && !rail ? metal.Scaled(1.2f) : metal;
                return Noise.Grain(x, y, S, 77) > 0.95f ? rust : metal;
            }

            return dark;
        });
        canvas.Panel(46, 26, 12, 12, plate, plate.Scaled(1.2f), plate.Scaled(0.6f));
        canvas.Rect(51, 31, 2, 3, dark);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.7f, 1.25f), Ramp(plate, 3, 0.6f, 1.2f), [dark, rust]));
    }

    /// <summary>The offices' wall: cream plaster above a rail, dark boarding below it, and a skirting.</summary>
    public static Canvas OfficeWall()
    {
        Rgba plaster = C(0xC8BE9E), board = C(0x5E4630), rail = C(0x3A2A1E), groove = C(0x2E2018);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is >= 36 and < 39)
            {
                return y == 36 ? rail.Scaled(1.4f) : rail;
            }

            if (y >= S - 4)
            {
                return y == S - 4 ? rail.Scaled(1.3f) : rail.Scaled(0.8f);
            }

            if (y < 36)
            {
                Rgba wall = Worn(plaster, x, y, S, 16, 78, 0.08f);
                return y < 3 ? wall.Scaled(0.86f) : wall;
            }

            return x % 8 == 0 ? groove : Worn(board, x, y, S, 8, 79, 0.14f).Scaled(x % 8 == 1 ? 1.15f : 1f);
        }).Quantise(Join(Ramp(plaster, 5, 0.8f, 1.08f), Ramp(board, 5, 0.75f, 1.2f), [rail, groove]));
    }

    /// <summary>Brown lino in squares of two tones, scuffed down the middle.</summary>
    public static Canvas Lino()
    {
        Rgba ochre = C(0x8E7448), brown = C(0x5C4630), joint = C(0x34281C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int tx = x % 16, ty = y % 16;
            if (tx == 0 || ty == 0)
            {
                return joint;
            }

            Rgba tile = (x / 16 + y / 16) % 2 == 0 ? ochre : brown;
            return Worn(tile, x, y, S, 16, 80, 0.16f);
        }).Quantise(Join(Ramp(ochre, 5, 0.75f, 1.15f), Ramp(brown, 5, 0.75f, 1.15f), [joint]));
    }

    /// <summary>The quarters' wall: brick painted white above and oxblood below, the courses showing through the paint.</summary>
    public static Canvas QuartersWall()
    {
        Rgba white = C(0xB8B4A4), red = C(0x6A2C26), mortar = C(0x56524A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int course = y / 8, bx = (x + (course % 2) * 8) % 16;
            bool joint = y % 8 == 0 || bx == 0;
            Rgba paint = y < 40 ? white : red;
            if (y is 40 or 41)
            {
                return C(0x24201C);
            }

            Rgba colour = Worn(paint, x, y, S, 16, 81, 0.1f);
            return joint ? colour.Mixed(mortar, 0.45f) : y % 8 == 1 ? colour.Scaled(1.08f) : colour;
        }).Quantise(Join(Ramp(white, 5, 0.75f, 1.1f), Ramp(red, 5, 0.7f, 1.2f), [mortar, C(0x24201C)]));
    }

    /// <summary>The loading bay's floor: oil-stained concrete with a yellow lane line and a worn hatched edge.</summary>
    public static Canvas BayFloor()
    {
        Rgba concrete = C(0x70726C), yellow = C(0xC8A428), oil = C(0x2E2E2C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            Rgba colour = Worn(concrete, x, y, S, 8, 82, 0.14f);
            float stain = Noise.Cloud(x, y, S, 32, 83);
            if (stain > 0.68f)
            {
                colour = colour.Mixed(oil, MathF.Min(0.7f, (stain - 0.68f) * 5f));
            }

            // The line is worn through in places: paint on a floor that lorries turn on.
            bool line = y is >= 2 and < 6 && Noise.Grain(x, y, S, 84) < 0.82f;
            return line ? yellow.Scaled(0.85f + 0.3f * Noise.Grain(x, y, S, 85)) : colour;
        }).Quantise(Join(Ramp(concrete, 6, 0.6f, 1.15f), Ramp(yellow, 3, 0.8f, 1.1f), [oil]));
    }

    /// <summary>The outside of the place: windowless grey panels under snow on every ledge, and one stencilled number.</summary>
    public static Canvas OuterWall()
    {
        Rgba panel = C(0x5A5E60), seam = C(0x2C2E30), snow = C(0xD8DEE4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0)
            {
                return seam;
            }

            if (y % 32 is 0 or 1)
            {
                return y % 32 == 0 ? snow : snow.Scaled(0.85f);
            }

            if (y % 32 == 2)
            {
                return seam;
            }

            Rgba colour = Worn(panel, x, y, S, 16, 86, 0.14f);
            return Noise.Hash(x / 2, 0, 87) > 0.85f && y % 32 < 14 ? colour.Scaled(0.8f) : colour;
        }).Quantise(Join(Ramp(panel, 6, 0.65f, 1.15f), Ramp(snow, 2, 0.85f, 1f), [seam]));
    }
}
