using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A tower that says it sells insurance (RAID, R43): the goods lift and its folding gate, what is painted on
/// a parking deck, the firm's sign, a rack of machines and a list of guests. All original designs.
/// </summary>
internal static class RaidPainters
{
    private const int S = 64;

    /// <summary>The figures the decks are numbered with, five rows of three.</summary>
    private static readonly Dictionary<char, string[]> Figures = new()
    {
        ['1'] = [".#.", "##.", ".#.", ".#.", "###"], ['2'] = ["###", "..#", "###", "#..", "###"], ['0'] = ["###", "#.#", "#.#", "#.#", "###"],
        ['3'] = ["###", "..#", ".##", "..#", "###"], ['4'] = ["#.#", "#.#", "###", "..#", "..#"], [':'] = ["...", ".#.", "...", ".#.", "..."], ['?'] = ["###", "..#", ".#.", "...", ".#."],
        ['Z'] = ["###", "..#", ".#.", "#..", "###"], ['J'] = ["..#", "..#", "..#", "#.#", "###"], ['Q'] = ["###", "#.#", "#.#", "###", "..#"], ['X'] = ["#.#", "#.#", ".#.", "#.#", "#.#"],
    };

    /// <summary>
    /// A lift's folding safety gate, pulled across: upright steel bars with a lattice of flat strips riveted
    /// between them, and nothing behind it. Open enough to see and shoot through. Tiles both ways.
    /// </summary>
    public static Canvas LiftLattice()
    {
        Rgba bar = C(0x6A6E72), light = C(0xA0A6AA), strip = C(0x54585C), rivet = C(0xC0A050);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // One dot wide, as the uprights are: two were seven centimetres of steel, and there was no aiming past them.
                if ((x + y) % 32 < 1 || (x - y + S) % 32 < 1)
                {
                    canvas[x, y] = strip;
                }
            }
        }

        for (int x = 0; x < S; x += 16)
        {
            canvas.Rect(x, 0, 1, S, x % 32 == 0 ? light : bar);
            for (int y = 0; y < S; y += 16)
            {
                canvas.Rect(x, y, 1, 2, rivet);
            }
        }

        canvas.Rect(0, 0, S, 2, bar).Rect(0, S - 2, S, 2, bar);
        return canvas.Quantise([bar, light, strip, rivet]);
    }

    /// <summary>The inside of a goods lift: pressed panels in tired green enamel, two bumper rails scraped bare, a kick plate. Tiles across.</summary>
    public static Canvas LiftPanel()
    {
        Rgba enamel = C(0x7C8C7E), seam = C(0x4C584E), rail = C(0x5A4632), bare = C(0xA09078), plate = C(0x6C7074);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(enamel, x, y, S, 8, 4401, 0.06f));
        canvas.Rect(0, 0, 1, S, seam).Rect(32, 0, 1, S, seam).Rect(1, 0, 1, S, enamel.Scaled(1.2f)).Rect(33, 0, 1, S, enamel.Scaled(1.2f));
        foreach (int y in (int[])[34, 48])
        {
            canvas.Rect(0, y, S, 4, rail).Rect(0, y, S, 1, rail.Scaled(1.4f)).Rect(0, y + 4, S, 1, seam);
            for (int x = 0; x < S; x++)
            {
                if (Noise.Hash(x / 5, y, 4402) > 0.66f)
                {
                    canvas[x, y + 1] = bare;
                    canvas[x, y + 2] = bare;
                }
            }
        }

        canvas.Rect(0, 57, S, 7, plate).Rect(0, 57, S, 1, plate.Scaled(1.3f));
        return canvas.Quantise(Join(Ramp(enamel, 4, 0.8f, 1.2f), [seam, rail, rail.Scaled(1.4f), bare, plate, plate.Scaled(1.3f)]));
    }

    /// <summary>The firm's sign over its back door: cream letters on dull green enamel. The board is four times as wide as it is high, and is painted four times over, so that a box shows one whole wherever it starts.</summary>
    public static Canvas SignHarrow()
    {
        Rgba board = C(0x2E4238), cream = C(0xD8D0B0), lip = C(0x5A7062);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(board, x, y, S, 8, 4403, 0.05f));
        for (int top = 0; top < S; top += S / 4)
        {
            canvas.Rect(0, top, S, 1, lip).Rect(0, top + 15, S, 1, board.Scaled(0.5f)).Rect(4, top + 12, 56, 1, cream);
            Word(canvas, "HARROW MUTUAL", 6, top + 4, 1, cream);
        }

        return canvas.Quantise([board, board.Scaled(0.5f), board.Scaled(0.9f), lip, cream]);
    }

    /// <summary>A deck's name, stencilled on concrete in yellow, worn through in places.</summary>
    /// <param name="deck">Which deck: 1 or 2.</param>
    public static Canvas DeckName(int deck)
    {
        Rgba paint = C(0xC8A030), worn = C(0x94792C);
        Canvas canvas = new(32, 32, Rgba.Clear);
        Word(canvas, "P" + deck, 2, 6, 4, paint);
        return canvas.Change((x, y, was) => was.A == 0 || Noise.Hash(x / 2, y / 2, 4404 + deck) > 0.93f ? Rgba.Clear : Noise.Hash(x, y, 4405) > 0.75f ? worn : paint).Quantise([paint, worn]);
    }

    /// <summary>The edge of a parking bay: a white line, scuffed by tyres. Tiles both ways.</summary>
    public static Canvas BayLine()
    {
        Rgba white = C(0xB8B8AC), grey = C(0x86867E);
        return new Canvas(32, 32).Paint((x, y) => Noise.Hash(x / 3, y / 3, 4406) > 0.84f ? Rgba.Clear : Noise.Hash(x, y, 4407) > 0.6f ? grey : white).Quantise([white, grey]);
    }

    /// <summary>A rack of machines behind a smoked door: a shelf of lights over a shelf of vents, over and over. Tiles across.</summary>
    public static Canvas ServerRack()
    {
        Rgba frame = C(0x3A3E44), edge = C(0x5A6068), shelf = C(0x1C2024), vent = C(0x0E1012), green = C(0x58D878), amber = C(0xE0A030), red = C(0xD84838);
        Canvas canvas = new(S, S, frame);
        for (int column = 0; column < 2; column++)
        {
            int left = column * 32;
            canvas.Rect(left, 0, 1, S, edge).Rect(left + 31, 0, 1, S, C(0x24272B));
            for (int row = 0; row < 8; row++)
            {
                int y = 2 + row * 8;
                canvas.Rect(left + 3, y, 26, 6, shelf).Rect(left + 3, y, 26, 1, edge);
                if (row % 2 == 0)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float pick = Noise.Hash(i + column * 9, row, 4408);
                        canvas.Rect(left + 5 + i * 3, y + 3, 1, 1, pick > 0.9f ? red : pick > 0.7f ? amber : pick > 0.25f ? green : vent);
                    }
                }
                else
                {
                    canvas.Rect(left + 5, y + 2, 22, 1, vent).Rect(left + 5, y + 4, 22, 1, vent);
                }
            }
        }

        return canvas.Quantise([frame, edge, C(0x24272B), shelf, vent, green, amber, red]);
    }

    /// <summary>A typed list of guests, with one name already ticked in red.</summary>
    public static Canvas GuestList()
    {
        Rgba paper = C(0xDCD6C0), ink = C(0x3A3A40), rule = C(0xA8A290), tick = C(0xC03028);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(paper, x, y, 32, 8, 4409, 0.04f));
        canvas.Rect(8, 2, 16, 2, ink).Rect(3, 6, 26, 1, rule);
        for (int row = 0; row < 7; row++)
        {
            int y = 9 + row * 3;
            canvas.Rect(8, y, 7 + (int)(Noise.Hash(row, 1, 4410) * 5f), 1, ink).Rect(22, y, 4 + (int)(Noise.Hash(row, 2, 4410) * 4f), 1, ink);
        }

        canvas.Rect(3, 21, 1, 2, tick).Rect(4, 22, 1, 2, tick).Rect(5, 20, 1, 3, tick).Rect(6, 18, 1, 2, tick);
        return canvas.Quantise([paper, paper.Scaled(0.95f), ink, rule, tick]);
    }

    /// <summary>Writes a word in the shop signs' letters, each pixel of them <paramref name="size"/> pixels across.</summary>
    internal static void Word(Canvas canvas, string word, int left, int top, int size, Rgba ink)
    {
        for (int i = 0; i < word.Length; i++)
        {
            string[] rows = Figures.TryGetValue(word[i], out string[]? figure) ? figure : StreetsPainters.Letters[word[i]];
            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    if (rows[row][column] == '#')
                    {
                        canvas.Rect(left + (i * 4 + column) * size, top + row * size, size, size, ink);
                    }
                }
            }
        }
    }

    /// <summary>An office clock, round and white, at twenty to two: when the mission is. The corners are holes.</summary>
    public static Canvas WallClock()
    {
        const int size = 32;
        const float middle = 15.5f, rim = 15f, face = 12.6f, hour = 6f, minute = 10f;
        Rgba edge = C(0x2A2C30), dial = C(0xE4E0D0), ink = C(0x18181C);
        Canvas canvas = new(size, size, Rgba.Clear);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float far = MathF.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle));
                if (far <= rim)
                {
                    canvas[x, y] = far <= face ? dial : edge;
                }
            }
        }

        void Dot(float turn, float from, float to)
        {
            for (float at = from; at <= to; at += 0.5f)
            {
                canvas[(int)MathF.Round(middle + MathF.Sin(turn * MathF.Tau) * at), (int)MathF.Round(middle - MathF.Cos(turn * MathF.Tau) * at)] = ink;
            }
        }

        for (int mark = 0; mark < 12; mark++)
        {
            Dot(mark / 12f, 11f, mark % 3 == 0 ? 12f : 11f);
        }

        Dot((1f + 40f / 60f) / 12f, 0f, hour);
        Dot(40f / 60f, 0f, minute);
        return canvas.Rect(15, 15, 2, 2, ink);
    }

    /// <summary>Two staff lockers, floor to head in one repeat: green steel doors with slots at the top, a handle and a card. Tiles across.</summary>
    public static Canvas Lockers()
    {
        Rgba steel = C(0x4E6658), light = C(0x66806E), dark = C(0x22302A), handle = C(0xB0B4B0), card = C(0xD8D0B0);
        Canvas canvas = new Canvas(S, S).Paint((_, _) => steel);
        foreach (int x in (int[])[0, 32])
        {
            canvas.Rect(x, 0, 32, 1, dark).Rect(x, 62, 32, 2, dark).Rect(x, 0, 1, S, dark).Rect(x + 31, 0, 1, S, dark).Rect(x + 1, 1, 30, 1, light).Rect(x + 1, 1, 1, 61, light);
            for (int slot = 0; slot < 4; slot++)
            {
                canvas.Rect(x + 9, 6 + slot * 3, 14, 1, dark);
            }

            canvas.Rect(x + 11, 21, 10, 5, card).Rect(x + 25, 30, 2, 7, handle).Rect(x + 25, 37, 2, 1, dark);
        }

        return canvas.Quantise([steel, light, dark, handle, card]);
    }
}
