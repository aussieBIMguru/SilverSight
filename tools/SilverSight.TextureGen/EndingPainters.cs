using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// The ending's three scenes (R36): a window with the morning in it, what lies on the Chief's desk (a
/// birthday card, a postcard, a matchbook), the files on the long table, the stamp's mark, and a
/// cufflink. All original designs.
/// </summary>
internal static partial class EndingPainters
{
    private const int S = 64;

    private static readonly Rgba Manila = C(0xC6A264), ManilaDark = C(0x9E7C48), Ink = C(0x24201E), Sheet = C(0xE2D9C0), StampRed = C(0xB02A24);

    // Capitals three pixels wide and five high: only the letters the files and the stamp need.
    private static readonly Dictionary<char, string[]> Letters = new()
    {
        ['A'] = ["010", "101", "111", "101", "101"],
        ['C'] = ["011", "100", "100", "100", "011"],
        ['D'] = ["110", "101", "101", "101", "110"],
        ['E'] = ["111", "100", "110", "100", "111"],
        ['F'] = ["111", "100", "110", "100", "100"],
        ['G'] = ["011", "100", "101", "101", "011"],
        ['H'] = ["101", "101", "111", "101", "101"],
        ['I'] = ["111", "010", "010", "010", "111"],
        ['K'] = ["101", "101", "110", "101", "101"],
        ['L'] = ["100", "100", "100", "100", "111"],
        ['M'] = ["101", "111", "111", "101", "101"],
        ['N'] = ["111", "101", "101", "101", "101"],
        ['O'] = ["111", "101", "101", "101", "111"],
        ['P'] = ["111", "101", "111", "100", "100"],
        ['R'] = ["110", "101", "110", "101", "101"],
        ['S'] = ["011", "100", "010", "001", "110"],
        ['T'] = ["111", "010", "010", "010", "010"],
        ['V'] = ["101", "101", "101", "101", "010"],
        ['W'] = ["101", "101", "101", "111", "101"],
        ['?'] = ["111", "001", "011", "000", "010"],
    };

    /// <summary>How wide a word is drawn, in pixels, at a scale.</summary>
    private static int WidthOf(string word, int scale) => (word.Length * 4 - 1) * scale;

    /// <summary>Draws a word in the capitals above, its top left corner at a place.</summary>
    private static void Word(Canvas canvas, string word, int x, int y, int scale, Rgba ink) => TallWord(canvas, word, x, y, scale, scale, ink);

    /// <summary>The same, each letter as many pixels to a cell across and down as it is told.</summary>
    private static void TallWord(Canvas canvas, string word, int x, int y, int across, int down, Rgba ink)
    {
        foreach (char letter in word)
        {
            if (Letters.TryGetValue(letter, out string[]? rows))
            {
                for (int row = 0; row < 5; row++)
                {
                    for (int column = 0; column < 3; column++)
                    {
                        if (rows[row][column] == '1')
                        {
                            canvas.Rect(x + column * across, y + row * down, across, down, ink);
                        }
                    }
                }
            }

            x += 4 * across;
        }
    }

    /// <summary>
    /// A tall sash window with the morning in it: a pale sky going to gold at the foot, roofs and
    /// chimneys across the bottom, and the white bars of the sash.
    /// </summary>
    public static Canvas WindowDay()
    {
        Rgba high = C(0xA8C0D8), low = C(0xF0D8A8), roof = C(0x4A4650), roofLit = C(0x6E6468), bar = C(0xE8E4D8), frame = C(0x5A4630);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => high.Mixed(low, Math.Clamp((y - 6) / 44f, 0f, 1f)));
        int[] roofs = [50, 46, 46, 52, 52, 44, 44, 44, 49, 49, 53, 53, 47, 47, 47, 51];
        for (int x = 0; x < S; x++)
        {
            int top = roofs[x / 4];
            canvas.Rect(x, top, 1, S - top, roof);
            canvas[x, top] = roofLit;
        }

        canvas.Rect(9, 38, 3, 8, roof).Rect(30, 36, 3, 8, roof).Rect(49, 41, 2, 6, roof);
        canvas.Rect(0, 0, S, 3, frame).Rect(0, S - 3, S, 3, frame).Rect(0, 0, 3, S, frame).Rect(S - 3, 0, 3, S, frame);
        canvas.Rect(31, 3, 2, S - 6, bar).Rect(3, 31, S - 6, 2, bar).Rect(3, 16, S - 6, 1, bar).Rect(3, 47, S - 6, 1, bar);
        return canvas.Quantise(Join(Ramp(high, 3, 0.94f, 1.04f), Ramp(low, 3, 0.94f, 1.02f), [high.Mixed(low, 0.33f), high.Mixed(low, 0.66f), roof, roofLit, bar, frame]));
    }

    /// <summary>The sun low over the sea: a pale disc with a warmer rim, and nothing round it.</summary>
    public static Canvas Sun()
    {
        Rgba rim = C(0xFFC070), pale = C(0xFFE8B0), white = C(0xFFF8E0);
        return new Canvas(S, S, Rgba.Clear).Disc(32, 32, 31f, rim).Disc(32, 32, 28f, pale).Disc(32, 32, 22f, white);
    }

    /// <summary>
    /// A birthday card, stood up: cream, a red border, a small brown bird on a twig and a candle's
    /// flame over it. Nobody's design but ours.
    /// </summary>
    public static Canvas BirthdayCard()
    {
        Rgba cream = C(0xF0E8D0), red = C(0xB03830), bird = C(0x7A5234), breast = C(0xC89868), twig = C(0x4A3A28), flame = C(0xE8B030), eye = C(0x18140E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(cream, x, y, S, 16, 3601, 0.04f));
        canvas.Rect(3, 3, S - 6, 1, red).Rect(3, S - 4, S - 6, 1, red).Rect(3, 3, 1, S - 6, red).Rect(S - 4, 3, 1, S - 6, red);

        // The bird: a round body, a head, a tail and a beak, on a twig.
        canvas.Disc(30, 36, 9f, bird).Disc(32, 39, 6f, breast).Disc(39, 27, 5.5f, bird);
        canvas.Rect(15, 30, 8, 3, bird).Rect(12, 28, 5, 2, bird).Rect(44, 27, 4, 2, flame).Rect(40, 25, 2, 2, eye);
        canvas.Rect(12, 46, 40, 2, twig).Rect(27, 44, 2, 3, twig).Rect(33, 44, 2, 3, twig);

        // A candle over it, and a line of writing underneath.
        canvas.Rect(31, 11, 2, 7, red).Disc(32, 8.5f, 2.2f, flame);
        canvas.Rect(16, 53, 32, 1, twig).Rect(22, 57, 20, 1, twig);
        return canvas.Quantise(Join(Ramp(cream, 3, 0.95f, 1.03f), [red, bird, breast, twig, flame, eye]));
    }

    /// <summary>
    /// A picture postcard: a pale evening sky, a church's green spire among roofs, a quay wall and the
    /// water of a canal under it, with a white border and a stamp in the corner.
    /// </summary>
    public static Canvas PostcardVienna()
    {
        Rgba border = C(0xECE6D4), sky = C(0xD8C8B0), skyHigh = C(0x9AB0C8), roof = C(0x8A4A3A), wall = C(0xD0B890), spire = C(0x4E8A72), quay = C(0x6A6660), water = C(0x4A6A80), light = C(0xB8D0DC), stamp = C(0x2E4A8A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => skyHigh.Mixed(sky, Math.Clamp(y / 30f, 0f, 1f)));
        canvas.Rect(0, 30, S, 12, wall).Rect(0, 26, 22, 4, roof).Rect(26, 24, 18, 6, roof).Rect(48, 27, 16, 3, roof);
        for (int x = 4; x < S; x += 7)
        {
            canvas.Rect(x, 33, 2, 4, quay);
        }

        // The church: a tower with a pointed green top.
        canvas.Rect(34, 14, 6, 16, wall);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(37 - i / 3, 5 + i, 1 + 2 * (i / 3), 1, spire);
        }

        canvas.Rect(0, 42, S, 4, quay).Rect(0, 46, S, 18, water);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(4 + i * 7 % 50, 49 + i * 5 % 12, 6, 1, light);
        }

        canvas.Rect(0, 0, S, 3, border).Rect(0, S - 3, S, 3, border).Rect(0, 0, 3, S, border).Rect(S - 3, 0, 3, S, border);
        canvas.Rect(50, 5, 9, 9, border).Rect(51, 6, 7, 7, stamp);
        return canvas.Quantise([border, sky, skyHigh, skyHigh.Mixed(sky, 0.5f), roof, wall, spire, quay, water, light, stamp]);
    }

    /// <summary>A book of matches: a dark red cover with a gold anchor on it, and the striking strip along one edge.</summary>
    public static Canvas Matchbook()
    {
        Rgba cover = C(0x7A1E1C), gold = C(0xD8B048), strip = C(0x2A2420), edge = C(0x4A1210);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(cover, x, y, 32, 8, 3602, 0.08f));
        canvas.Rect(0, 26, 32, 6, strip).Rect(0, 25, 32, 1, edge).Rect(0, 0, 32, 1, edge);

        // An anchor: a ring, a shank, a stock and two flukes.
        canvas.Disc(16, 6, 2.6f, gold).Disc(16, 6, 1.2f, cover).Rect(15, 8, 2, 13, gold).Rect(11, 11, 10, 2, gold);
        canvas.Rect(9, 17, 2, 3, gold).Rect(21, 17, 2, 3, gold).Rect(10, 20, 12, 2, gold);
        return canvas.Quantise(Join(Ramp(cover, 3, 0.9f, 1.1f), [gold, strip, edge]));
    }

    /// <summary>A closed file with its name typed on the label: VARRICK.</summary>
    public static Canvas FileVarrick() => File("VARRICK", shadowed: false);

    /// <summary>The file slid over at the end, when every piece of evidence was found: SPARROW.</summary>
    public static Canvas FileSparrow() => File("SPARROW", shadowed: false);

    /// <summary>The same file when it was not: the label is there and nothing on it can be read.</summary>
    public static Canvas FilePlain() => File(string.Empty, shadowed: true);

    /// <summary>
    /// A manila file seen from above: the cover, a tab along one edge, and a white label with a name on
    /// it in capitals; or the label in shadow, with only a smear where the name is.
    /// </summary>
    private static Canvas File(string name, bool shadowed)
    {
        Rgba label = shadowed ? C(0x6A5A40) : Sheet, smear = C(0x4E4230);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(shadowed ? Manila.Scaled(0.72f) : Manila, x, y, S, 16, 3603, 0.06f));
        canvas.Rect(0, 0, S, 2, ManilaDark).Rect(0, S - 2, S, 2, ManilaDark).Rect(0, 0, 2, S, ManilaDark).Rect(S - 2, 0, 2, S, ManilaDark);

        // The label is at the head of the cover, so a stamp can land under it and both be read.
        canvas.Rect(3, 6, S - 6, 16, label).Rect(3, 6, S - 6, 1, ManilaDark).Rect(3, 21, S - 6, 1, ManilaDark);
        if (shadowed)
        {
            canvas.Rect(9, 11, 40, 5, smear);
        }
        else
        {
            Word(canvas, name, (S - WidthOf(name, 2)) / 2, 9, 2, Ink);
        }

        // A reference number's worth of small type at the foot, and a clip.
        canvas.Rect(8, 54, 20, 1, ManilaDark).Rect(8, 58, 30, 1, ManilaDark).Rect(50, 0, 6, 5, C(0x8A9096));
        return canvas.Quantise(Join(Ramp(Manila, 4, 0.66f, 1.06f), [ManilaDark, label, smear, Ink, C(0x8A9096)]));
    }

    /// <summary>The inside of a file's cover, turned back: bare manila with a pocket's edge.</summary>
    public static Canvas FileInside()
    {
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(Manila.Scaled(0.9f), x, y, S, 16, 3604, 0.05f));
        canvas.Rect(0, 0, S, 2, ManilaDark).Rect(0, S - 2, S, 2, ManilaDark).Rect(0, 0, 2, S, ManilaDark).Rect(S - 2, 0, 2, S, ManilaDark).Rect(6, 44, S - 12, 1, ManilaDark);
        return canvas.Quantise(Join(Ramp(Manila, 4, 0.66f, 1.06f), [ManilaDark]));
    }

    /// <summary>
    /// The first page of the file marked SPARROW: a typed sheet with the name at its head and a
    /// photograph clipped to it that is blacked out, as Sparrow's always is.
    /// </summary>
    public static Canvas FilePage()
    {
        Rgba photo = C(0x14120F), white = C(0xF4F0E4);
        Canvas canvas = new Canvas(S, S).Paint((_, _) => Sheet);
        Word(canvas, "SPARROW", 5, 5, 1, Ink);
        canvas.Rect(5, 12, 30, 1, Ink).Rect(40, 4, 19, 23, white).Rect(42, 6, 15, 19, photo).Rect(46, 2, 4, 5, C(0x8A9096));
        for (int line = 0; line < 9; line++)
        {
            int width = 28 + (int)(Noise.Hash(line, 0, 3605) * 24f);
            canvas.Rect(5, 17 + line * 5, line < 2 ? Math.Min(width, 32) : width, 1, Ink.Mixed(Sheet, 0.3f));
        }

        return canvas.Quantise([Sheet, Ink, Ink.Mixed(Sheet, 0.3f), photo, white, C(0x8A9096)]);
    }

    /// <summary>
    /// A rubber stamp's mark, by itself, with nothing round it: WRITTEN OFF in red capitals in a ruled
    /// box, the ink thin in places. Clear everywhere else, so it lies on whatever is under it.
    /// </summary>
    public static Canvas StampWrittenOff()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(2, 12, S - 4, 2, StampRed).Rect(2, 50, S - 4, 2, StampRed).Rect(2, 12, 2, 40, StampRed).Rect(S - 4, 12, 2, 40, StampRed);
        Word(canvas, "WRITTEN", (S - WidthOf("WRITTEN", 2)) / 2, 18, 2, StampRed);
        Word(canvas, "OFF", (S - WidthOf("OFF", 2)) / 2, 34, 2, StampRed);

        // Thin ink: a few specks of the paper show through.
        return canvas.Change((x, y, pixel) => pixel.A > 0 && Noise.Hash(x, y, 3606) > 0.93f ? Rgba.Clear : pixel);
    }

    /// <summary>
    /// A cufflink: a square of silver with a circle cut into it and one line through the circle and past
    /// it at both ends (STORY: the Meridian's symbol, as the title's lens and the load mark draw it).
    /// </summary>
    public static Canvas Cufflink()
    {
        Rgba silver = C(0xC6CED8), lit = C(0xF0F4F8), shade = C(0x7E8894), cut = C(0x1A1C22);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => silver.Scaled(1.06f - (x + y) / 64f * 0.16f));
        canvas.Rect(0, 0, 32, 2, lit).Rect(0, 0, 2, 32, lit).Rect(0, 30, 32, 2, shade).Rect(30, 0, 2, 32, shade);
        canvas.Disc(16, 16, 9.5f, cut).Disc(16, 16, 7.5f, silver).Rect(15, 3, 2, 26, cut);
        return canvas.Quantise(Join(Ramp(silver, 4, 0.9f, 1.08f), [lit, shade, cut]));
    }
}
