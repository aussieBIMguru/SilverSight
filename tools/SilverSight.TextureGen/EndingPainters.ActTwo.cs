using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// Act Two's ending (R59): what is behind a newsreader, what is written under a face, a metal arm, a card with a name on it and the stroke
// through half of that name, the morning in a hangar door, and the last three files. All original designs.
internal static partial class EndingPainters
{
    // The world, a cell at a time: rough on purpose, as a map behind somebody's head is.
    private static readonly string[] World =
    [
        "..........1111.........1111.....",
        ".1111111.11111....111.111111111.",
        ".11111111.111...1.1111111111111.",
        "..1111111......11.111111111111..",
        "...111111......1111111111111.1..",
        "...11111.......111.1111111111...",
        "....111.......1111111.1111.1....",
        ".....111......11111111.11.11....",
        "......1111.....111111..1..1.1...",
        "......11111.....1111.......111..",
        ".......1111.....111.1.......1...",
        ".......111......111.......1111..",
        ".......11........1........11.11.",
        ".......1......................1.",
    ];

    /// <summary>A map of the world in two blues, with lines across it and a red ring round the top of it.</summary>
    public static Canvas NewsBackdrop()
    {
        Rgba sea = C(0x142440), land = C(0x34588C), line = C(0x1E3458), mark = C(0xC03A32);
        Canvas canvas = new(S, S, sea);
        for (int i = 0; i < S; i += 8)
        {
            canvas.Rect(i, 0, 1, S, line).Rect(0, i, S, 1, line);
        }

        for (int row = 0; row < World.Length; row++)
        {
            for (int column = 0; column < World[row].Length; column++)
            {
                if (World[row][column] == '1')
                {
                    canvas.Rect(column * 2, 5 + row * 4, 2, 4, land);
                }
            }
        }

        // Taller than it is wide, since the map is hung much wider than it is tall.
        canvas.Rect(29, 1, 6, 1, mark).Rect(29, 12, 6, 1, mark).Rect(28, 2, 1, 10, mark).Rect(35, 2, 1, 10, mark).Rect(31, 5, 2, 4, mark);
        return canvas;
    }

    /// <summary>The picture at the reader's shoulder: a column of smoke standing on the ice, under a dark sky.</summary>
    public static Canvas NewsIce()
    {
        Rgba high = C(0x1C2C48), low = C(0x7088A4), ice = C(0xC8D6E2), crack = C(0x8AA0B6), smoke = C(0x3A3E48), lit = C(0xC87848);
        Canvas canvas = new Canvas(S, S).Paint((_, y) => high.Mixed(low, Math.Clamp(MathF.Floor(y / 6f) / 7f, 0f, 1f)));
        canvas.Rect(0, 44, S, 20, ice).Rect(0, 43, S, 1, crack).Rect(8, 50, 16, 1, crack).Rect(34, 54, 22, 1, crack).Rect(18, 59, 12, 1, crack);
        for (int puff = 0; puff < 9; puff++)
        {
            canvas.Disc(33 + (puff % 3 - 1) * 2, 42 - puff * 3.5f, 3f + puff * 0.8f, smoke);
        }

        canvas.Rect(29, 40, 9, 4, lit);
        return canvas.Quantise(Join([high, high.Mixed(low, 0.33f), high.Mixed(low, 0.66f), low], [ice, crack, smoke, lit]));
    }

    /// <summary>What is written under each face: a red band with WANTED on it.</summary>
    public static Canvas NewsWanted()
    {
        // The band is hung twelve times as wide as it is tall, so the word is drawn thin and stood in the middle.
        Rgba red = C(0xA82420), pale = C(0xF0E8E0);
        Canvas canvas = new(S, S, red);
        canvas.Rect(0, 0, S, 4, pale).Rect(0, S - 4, S, 4, pale);
        TallWord(canvas, "WANTED", (S - WidthOf("WANTED", 1)) / 2, 14, 1, 7, pale);
        return canvas;
    }

    /// <summary>A question, for a face nobody has a picture of. Clear round it.</summary>
    public static Canvas Question()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        TallWord(canvas, "?", 17, 7, 10, 10, C(0xE8EEF4));
        return canvas;
    }

    /// <summary>A made arm: brushed steel in plates, with dark joints and a line of rivets.</summary>
    public static Canvas MetalArm()
    {
        Rgba steel = C(0x9AA2AC), lit = C(0xD4DAE0), joint = C(0x343840), rivet = C(0xC09A50);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(steel, x, y, 32, 8, 5901, 0.08f).Scaled(1.12f - x % 16 * 0.02f));
        for (int y = 0; y < 32; y += 16)
        {
            canvas.Rect(0, y, 32, 2, joint).Rect(0, y + 2, 32, 1, lit).Rect(0, y + 9, 32, 1, joint);
            for (int x = 3; x < 32; x += 8)
            {
                canvas.Rect(x, y + 5, 2, 2, rivet);
            }
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.74f, 1.16f), [lit, joint, rivet]));
    }

    private const int CardNameX = 9, CardNameY = 40;

    /// <summary>One of the agency's cards: a dark band across its head, a photograph that is blacked out, lines of type, and the name EAGLET.</summary>
    public static Canvas CardEaglet()
    {
        Rgba card = C(0xE6E2D2), band = C(0x2C3440), photo = C(0x14120F), type = C(0x8A8678);
        Canvas canvas = new(S, S, card);
        canvas.Rect(0, 0, S, 9, band).Rect(6, 14, 15, 21, photo).Rect(26, 15, 30, 2, type).Rect(26, 21, 22, 2, type).Rect(26, 27, 27, 2, type).Rect(6, 38, S - 12, 1, type);
        canvas.Rect(0, S - 1, S, 1, type).Rect(0, 0, 1, S, type).Rect(S - 1, 0, 1, S, type);
        TallWord(canvas, "EAGLET", CardNameX, CardNameY, 2, 4, Ink);
        return canvas;
    }

    /// <summary>A pen's stroke, by itself, through the last letter of the name on <see cref="CardEaglet"/>: what is left of it says EAGLE.</summary>
    public static Canvas CardStroke()
    {
        // The T is six wide, and the sixth of letters that are eight apart.
        const int from = CardNameX + 5 * 8 - 3, wide = 12;
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int x = 0; x < wide; x++)
        {
            canvas.Rect(from + x, CardNameY + 14 - x, 1, x is 0 or wide - 1 ? 3 : 5, StampRed);
        }

        return canvas;
    }

    /// <summary>First light, in bars, over a flat dark skyline: what stands in an open hangar door.</summary>
    public static Canvas Dawn()
    {
        Rgba[] sky = [C(0x2C3A5C), C(0x4C4C70), C(0x7C5A74), C(0xB06C64), C(0xDC8A54), C(0xF4AE5C), C(0xFFD08A)];
        Rgba land = C(0x181A24);
        Canvas canvas = new Canvas(S, S).Paint((_, y) => sky[Math.Min(sky.Length - 1, y / 8)]);
        canvas.Rect(0, 55, S, 9, land).Rect(6, 52, 9, 3, land).Rect(44, 50, 2, 5, land).Rect(42, 53, 14, 2, land);
        return canvas;
    }

    /// <summary>The last act's two files: what was HAVEN's, and what comes next.</summary>
    public static Canvas FileHaven() => File("HAVEN", shadowed: false);

    /// <inheritdoc cref="FileHaven"/>
    public static Canvas FileHelios() => File("HELIOS", shadowed: false);

    /// <summary>A rubber stamp's mark, as WRITTEN OFF's is: CLOSED.</summary>
    public static Canvas StampClosed() => Stamped(canvas => Word(canvas, "CLOSED", (S - WidthOf("CLOSED", 2)) / 2, 27, 2, StampRed), 5902);

    /// <summary>And DECOMMISSIONED, which is a long word for a small box, so its letters are tall and thin.</summary>
    public static Canvas StampDecommissioned() => Stamped(canvas => TallWord(canvas, "DECOMMISSIONED", (S - WidthOf("DECOMMISSIONED", 1)) / 2, 24, 1, 3, StampRed), 5903);

    /// <summary>
    /// A photograph from the night at the United Nations: a grey-haired man being shown out by the arm, and beside him whoever has hold of it,
    /// blacked out as Sparrow and Eaglet always are.
    /// </summary>
    public static Canvas PhotoRescue()
    {
        Rgba border = C(0xF0ECE0), wall = C(0x86725A), gold = C(0xB49A5C), hair = C(0xB4B4B2), skin = C(0xCCA688), suit = C(0x3A3E4A), shirt = C(0xE0DED6), black = C(0x100E0C);
        Canvas canvas = new(S, S, border);
        canvas.Rect(4, 4, 56, 48, wall).Rect(10, 4, 10, 48, gold).Rect(42, 4, 6, 48, gold);
        canvas.Rect(14, 28, 18, 24, suit).Rect(21, 28, 4, 9, shirt).Rect(18, 14, 10, 13, skin).Rect(17, 11, 12, 5, hair).Rect(17, 14, 2, 6, hair).Rect(27, 14, 2, 6, hair);
        canvas.Rect(36, 26, 20, 26, black).Rect(40, 9, 12, 17, black).Rect(27, 35, 12, 5, black);
        canvas.Rect(8, 56, 26, 2, C(0x5A564C));
        return canvas;
    }

    /// <summary>A stamp's mark: a word in a ruled box with the ink thin in places, and clear everywhere else.</summary>
    private static Canvas Stamped(Action<Canvas> word, int seed)
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(1, 18, S - 2, 2, StampRed).Rect(1, 44, S - 2, 2, StampRed).Rect(1, 18, 2, 28, StampRed).Rect(S - 3, 18, 2, 28, StampRed);
        word(canvas);
        return canvas.Change((x, y, pixel) => pixel.A > 0 && Noise.Hash(x, y, seed) > 0.95f ? Rgba.Clear : pixel);
    }
}
