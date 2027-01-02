using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>A training outpost: graphite and blue light where it is for show, and plywood where it is for practice (COMMAND, R69). All our own.</summary>
internal static class CommandPainters
{
    private const int S = 64;

    /// <summary>A wall of wide graphite panels, each with a dark joint and a lit upper edge, and a thin blue line run round at the height of a hand.</summary>
    public static Canvas Wall()
    {
        Rgba graphite = C(0x4A525C), joint = C(0x22272E), edge = C(0x6A7480), line = C(0x4C9CD0);
        return new Canvas(S, S).Paint((x, y) =>
            x == 0 || y is 0 or 32 ? joint
            : x == 1 || y is 1 or 33 ? edge
            : y == 30 ? line
            : Worn(graphite, x, y, S, 32, 6901, 0.05f)).Quantise(Join(Ramp(graphite, 4, 0.92f, 1.08f), [joint, edge, line]));
    }

    /// <summary>Large dark floor tiles with a fine pale joint and a little shine.</summary>
    public static Canvas Floor()
    {
        Rgba tile = C(0x3A4048), joint = C(0x5C646E);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y % 32 == 0 ? joint
            : tile.Scaled(0.92f + 0.16f * Noise.Cloud(x, y, S, 32, 6902) + 0.04f * Noise.Grain(x, y, S, 6903))).Quantise(Join(Ramp(tile, 6, 0.9f, 1.14f), [joint]));
    }

    /// <summary>A ceiling of dark panels in a lighter frame, every fourth of them pierced with small holes.</summary>
    public static Canvas Ceiling()
    {
        Rgba panel = C(0x40464E), frame = C(0x666E78), hole = C(0x1C2026);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y % 32 == 0 ? frame
            : x < 32 && y < 32 && x % 4 == 2 && y % 4 == 2 ? hole
            : Worn(panel, x, y, S, 32, 6904, 0.05f)).Quantise(Join(Ramp(panel, 3, 0.94f, 1.06f), [frame, hole]));
    }

    /// <summary>The side of a desk or a counter: dark laminate under a pale top edge, with a seam and a kicked strip at the foot.</summary>
    public static Canvas Desk()
    {
        Rgba side = C(0x565F6A), top = C(0xA8B2BC), seam = C(0x2C3238), foot = C(0x30363E);
        return new Canvas(S, S).Paint((x, y) =>
            y < 4 ? top
            : y == 4 || x is 0 or 32 ? seam
            : y > 57 ? foot
            : Worn(side, x, y, S, 32, 6905, 0.05f)).Quantise(Join(Ramp(side, 4, 0.94f, 1.06f), [top, seam, foot]));
    }

    /// <summary>Plywood: pale boards with a long wandering grain, a knot here and there, and a screw at each corner of a sheet.</summary>
    public static Canvas Plywood()
    {
        Rgba pale = C(0xC4A476), grain = C(0xA88658), knot = C(0x7C5C38), joint = C(0x6C5232), screw = C(0x8C9094);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x == 0 || y == 0)
            {
                return joint;
            }

            if (x is 4 or 60 && y is 4 or 60)
            {
                return screw;
            }

            float run = Noise.Cloud(x / 4, y, S, 8, 6906);
            return Noise.Cloud(x, y, S, 16, 6907) > 0.86f ? knot : run > 0.58f ? grain : Worn(pale, x, y, S, 16, 6908, 0.06f);
        }).Quantise(Join(Ramp(pale, 4, 0.93f, 1.06f), [grain, knot, joint, screw]));
    }

    /// <summary>A gymnasium's mat: blue, stitched in squares.</summary>
    public static Canvas Mat()
    {
        Rgba blue = C(0x2E5C94), stitch = C(0x8CB0D4), dark = C(0x1E3E68);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y % 32 == 0 ? dark
            : (x % 32 == 2 && y % 4 < 2) || (y % 32 == 2 && x % 4 < 2) ? stitch
            : Worn(blue, x, y, S, 16, 6909, 0.08f)).Quantise(Join(Ramp(blue, 4, 0.9f, 1.1f), [stitch, dark]));
    }

    /// <summary>Rifles standing in a rack, four to a sheet: dark metal, brown stocks, held by two rails.</summary>
    public static Canvas GunRack()
    {
        Rgba back = C(0x343A42), rail = C(0x78828C), steel = C(0x16181C), shine = C(0x50565E), stock = C(0x6C4828);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 16;
            return y is 14 or 15 or 48 or 49 ? rail
                : across is 7 or 8 && y is > 5 and < 36 ? across == 7 ? shine : steel
                : across is >= 6 and <= 9 && y is >= 30 and < 44 ? steel
                : across is >= 5 and <= 9 && y is >= 44 and < 59 ? stock
                : Worn(back, x, y, S, 16, 6910, 0.06f);
        }).Quantise(Join(Ramp(back, 3, 0.94f, 1.06f), [rail, steel, shine, stock]));
    }

    /// <summary>Shelves of bright steel helmets, four across and four up, each with its own shadow.</summary>
    public static Canvas HelmetRack()
    {
        Rgba dark = C(0x23282E), shelf = C(0x6E7882), shell = C(0xB4BCC4), shine = C(0xE4EAEE), under = C(0x727A82);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float across = x % 16 - 7.5f, down = y % 16 - 11f;
            return y % 16 >= 14 ? shelf
                : down <= 0f && across * across / 30f + down * down / 50f < 1f ? across < -1f && down < -4f ? shine : across > 3f ? under : shell
                : y % 16 is 11 or 12 && MathF.Abs(across) < 6f ? under
                : dark;
        });
    }

    /// <summary>The mainframe: black glass over boards that are all alight, in columns of blue with an orange one among them.</summary>
    public static Canvas Mainframe()
    {
        Rgba black = C(0x12161C), frame = C(0x3C4650), blue = C(0x58B4F0), dim = C(0x1E4C70), orange = C(0xF09838);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 16 < 2 || y % 32 < 2)
            {
                return frame;
            }

            if (x % 4 == 1 || y % 3 == 0)
            {
                return black;
            }

            float lit = Noise.Hash(x / 4, y / 3, 6911);
            return lit > 0.94f ? orange : lit > 0.6f ? blue : lit > 0.3f ? dim : black;
        });
    }

    /// <summary>The plan they rehearse from: a works seen from above in white on blue, with arrows in at its doors and a red cross wherever somebody stands.</summary>
    public static Canvas RehearsalPlan()
    {
        Rgba blue = C(0x1E4066), line = C(0xC4D8E8), arrow = C(0xF0C040), cross = C(0xE04838);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(blue, x, y, S, 32, 6912, 0.05f));
        canvas.Rect(8, 14, 48, 1, line).Rect(8, 54, 49, 1, line).Rect(8, 14, 1, 40, line).Rect(56, 14, 1, 40, line).Rect(30, 14, 1, 14, line).Rect(30, 36, 1, 18, line).Rect(8, 34, 14, 1, line);
        RaidPainters.Word(canvas, "CLOSING", 18, 4, 1, line);
        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(13, 20), (21, 26), (14, 44), (23, 48), (38, 20), (48, 24), (37, 42), (47, 46), (50, 36)])
        {
            canvas.Rect(x, y, 1, 1, cross).Rect(x + 2, y, 1, 1, cross).Rect(x + 1, y + 1, 1, 1, cross).Rect(x, y + 2, 1, 1, cross).Rect(x + 2, y + 2, 1, 1, cross);
        }

        // In from the west, and up from the south.
        canvas.Rect(2, 30, 9, 1, arrow).Rect(9, 29, 1, 3, arrow).Rect(8, 28, 1, 5, arrow).Rect(42, 51, 1, 10, arrow).Rect(41, 52, 3, 1, arrow).Rect(40, 53, 5, 1, arrow);
        return canvas.Quantise(Join(Ramp(blue, 3, 0.94f, 1.06f), [line, arrow, cross]));
    }

    /// <summary>Somebody cut out of board to be shot at: a worker in overalls and a cap, hands up, with rings drawn on the chest and holes in it.</summary>
    public static Canvas TargetWorker()
    {
        Rgba board = C(0xC4A476), overalls = C(0x4C6C90), skin = C(0xD0A080), cap = C(0x3C5470), ring = C(0xE8E4D8), hole = C(0x241C14), line = C(0x38302A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(board, x, y, S, 16, 6913, 0.06f));

        // Arms up, body, legs, head.
        canvas.Rect(12, 8, 7, 22, overalls).Rect(45, 8, 7, 22, overalls).Rect(12, 3, 7, 6, skin).Rect(45, 3, 7, 6, skin).Rect(18, 22, 28, 24, overalls).Rect(20, 46, 10, 18, overalls).Rect(34, 46, 10, 18, overalls)
            .Rect(25, 8, 14, 13, skin).Rect(24, 5, 16, 5, cap).Rect(28, 13, 2, 2, line).Rect(34, 13, 2, 2, line).Rect(30, 18, 4, 1, line);
        for (int y = 24; y < 44; y++)
        {
            for (int x = 22; x < 42; x++)
            {
                float far = MathF.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 33.5f) * (y - 33.5f));
                if (far is < 1.6f or (> 4f and < 5.2f) or (> 8f and < 9.2f))
                {
                    canvas.Rect(x, y, 1, 1, ring);
                }
            }
        }

        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(29, 31), (34, 36), (27, 38), (36, 29), (22, 41), (33, 11), (50, 40)])
        {
            canvas.Rect(x, y, 2, 2, hole);
        }

        return canvas.Quantise(Join(Ramp(board, 3, 0.94f, 1.06f), [overalls, skin, cap, ring, hole, line]));
    }
}
