using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// An oil rig's small things (PLATFORM, second hostile review): the flare's flame, a lifebelt that is a
/// ring and not an orange square, the rig's name on a board, and the two boards a crew pins things to.
/// </summary>
internal static class RigPainters
{
    private const int S = 64;

    /// <summary>
    /// A gas flare: a tongue of flame cut out against nothing, white at its root, yellow, then orange
    /// and ragged at the top. Drawn at its own brightness, as a lamp's glass is.
    /// </summary>
    public static Canvas FlameGlow()
    {
        Rgba white = C(0xFFF2C8), yellow = C(0xFFC848), orange = C(0xF08020), red = C(0xB03810);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            // Row 0 is the tip. The flame widens down to two thirds of the way and narrows to its root.
            float down = y / (float)(S - 1);
            float half = (down < 0.7f ? down / 0.7f : 1f - (down - 0.7f) / 0.3f * 0.55f) * 22f;
            float lean = MathF.Sin(down * 5f) * (1f - down) * 7f;
            for (int x = 0; x < S; x++)
            {
                float away = MathF.Abs(x - 32f - lean) + Noise.Grain(x, y, S, 401) * 5f * (1f - down);
                if (away > half)
                {
                    continue;
                }

                float heat = (1f - away / MathF.Max(half, 1f)) * (0.35f + down * 0.65f);
                canvas[x, y] = heat > 0.72f ? white : heat > 0.48f ? yellow : heat > 0.22f ? orange : red;
            }
        }

        return canvas.Quantise([white, yellow, orange, red]);
    }

    /// <summary>A lifebelt on a wall: an orange ring with four white bands, and nothing in the middle of it.</summary>
    public static Canvas Lifebelt()
    {
        Rgba orange = C(0xE05A18), band = C(0xE8E4D8), shade = C(0xA03C10), rope = C(0x6A6458);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f, r = MathF.Sqrt(dx * dx + dy * dy);
                if (r is < 15f or > 30f)
                {
                    // A grab line looped round the outside.
                    if (r is > 30f and < 31.5f && (x + y) % 3 != 0)
                    {
                        canvas[x, y] = rope;
                    }

                    continue;
                }

                // Bands at the four quarters.
                bool banded = MathF.Abs(MathF.Abs(dx) - MathF.Abs(dy)) < 5f;
                canvas[x, y] = banded ? band : r > 27f || r < 17.5f ? shade : orange;
            }
        }

        return canvas.Quantise([orange, band, shade, rope]);
    }

    // A five by seven face for the seven letters of the rig's name.
    private static readonly Dictionary<char, string[]> Letters = new()
    {
        ['H'] = ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['A'] = [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['L'] = ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
        ['C'] = [".####", "#....", "#....", "#....", "#....", "#....", ".####"],
        ['Y'] = ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
        ['O'] = [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ['N'] = ["#...#", "##..#", "#.#.#", "#.#.#", "#..##", "#...#", "#...#"],
    };

    /// <summary>The platform's name board: HALCYON in white on dark blue, a white line above and below, rust at the bolts.</summary>
    public static Canvas SignHalcyon()
    {
        Rgba board = C(0x1C2C48), ink = C(0xE8E4D8), rust = C(0x7A4A30), edge = C(0x101A2C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y)) < 2 ? edge : board);
        canvas.Rect(5, 18, 54, 2, ink).Rect(5, 44, 54, 2, ink);
        const string name = "HALCYON";
        for (int i = 0; i < name.Length; i++)
        {
            string[] face = Letters[name[i]];
            for (int row = 0; row < face.Length; row++)
            {
                for (int column = 0; column < 5; column++)
                {
                    if (face[row][column] == '#')
                    {
                        // Two rows of pixels to a row of the face: letters five wide and fourteen tall.
                        canvas.Rect(5 + i * 8 + column, 24 + row * 2, 1, 2, ink);
                    }
                }
            }
        }

        foreach ((int x, int y) in new[] { (4, 4), (59, 4), (4, 59), (59, 59) })
        {
            canvas.Rect(x - 1, y - 1, 2, 2, rust);
        }

        return canvas.Quantise([board, ink, rust, edge]);
    }

    /// <summary>A crew's notice board: cork in a wooden frame, with sheets of paper pinned to it, one of them a roster of ruled lines.</summary>
    public static Canvas NoticeBoard()
    {
        Rgba cork = C(0x9A7448), frame = C(0x4A3424), paper = C(0xE4E0D0), line = C(0x6A6A70), pin = C(0xB02818), yellow = C(0xD8C058);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
            Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y)) < 3 ? frame : Worn(cork, x, y, S, 4, 411, 0.14f));
        (int X, int Y, int W, int H, Rgba Sheet)[] sheets = [(7, 7, 22, 28, paper), (33, 6, 24, 16, yellow), (34, 26, 22, 30, paper), (8, 40, 20, 16, paper)];
        foreach ((int x, int y, int w, int h, Rgba sheet) in sheets)
        {
            canvas.Rect(x, y, w, h, sheet);
            for (int row = y + 4; row < y + h - 2; row += 3)
            {
                canvas.Rect(x + 2, row, w - 4 - (row * 7 % 5), 1, line);
            }

            canvas.Rect(x + w / 2, y + 1, 2, 2, pin);
        }

        return canvas.Quantise(Join(Ramp(cork, 3, 0.86f, 1.1f), [frame, paper, line, pin, yellow]));
    }

    /// <summary>A key board: a dark painted board with four rows of hooks, most with a key and a numbered tag on them.</summary>
    public static Canvas KeyBoard()
    {
        Rgba board = C(0x2A3A30), frame = C(0x161E1A), hook = C(0x9A9488), key = C(0xC8B060), tag = C(0xD8D4C4);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y)) < 3 ? frame : board);
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 6; column++)
            {
                int x = 8 + column * 9, y = 8 + row * 14;
                canvas.Rect(x, y, 3, 1, hook);

                // One hook in five hangs empty: somebody has the key.
                if ((row * 6 + column) % 5 == 3)
                {
                    continue;
                }

                canvas.Rect(x + 1, y + 1, 1, 5, key).Rect(x, y + 5, 3, 2, key).Rect(x + 3, y + 3, 3, 4, tag);
            }
        }

        return canvas.Quantise([board, frame, hook, key, tag]);
    }
}
