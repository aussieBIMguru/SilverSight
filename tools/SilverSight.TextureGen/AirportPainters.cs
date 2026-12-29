using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>An airport before sunrise (AIRPORT): its signs and flight board, its belts and marked bags, and the grey plane that isn't on the board. All our own.</summary>
internal static class AirportPainters
{
    private const int S = 64;

    /// <summary>A sign's arrow for the way straight on: up.</summary>
    public const int Ahead = 2;

    /// <summary>A lit sign: black letters on yellow, or yellow on black, with an arrow if there is somewhere to go. The top 16 rows, four times over.</summary>
    /// <param name="word">What it says, in capitals: 13 letters at most with an arrow, 15 without.</param>
    /// <param name="arrow">−1 for an arrow to the left of the word, 1 to the right, <see cref="Ahead"/> for straight on, 0 for none.</param>
    /// <param name="dark">True for yellow on black.</param>
    public static Canvas Sign(string word, int arrow, bool dark)
    {
        Rgba yellow = C(0xE8B830), black = C(0x18181A), ground = dark ? black : yellow, ink = dark ? yellow : black, edge = C(0x4A4C50);
        Canvas canvas = new(S, S, ground);
        int wide = word.Length * 4 - 1 + (arrow == 0 ? 0 : 9), left = (S - wide) / 2, text = left + (arrow < 0 ? 9 : 0);
        for (int top = 0; top < S; top += 16)
        {
            canvas.Rect(0, top, S, 1, edge).Rect(0, top + 15, S, 1, edge);
            RaidPainters.Word(canvas, word, text, top + 5, 1, ink);
            if (arrow == Ahead)
            {
                int middle = left + wide - 4;
                canvas.Rect(middle, top + 4, 1, 8, ink);
                for (int i = 0; i < 3; i++)
                {
                    canvas.Rect(middle - i, top + 4 + i, 1 + i * 2, 1, ink);
                }
            }
            else if (arrow != 0)
            {
                int at = arrow < 0 ? left : left + wide - 7;
                canvas.Rect(at, top + 7, 7, 1, ink);
                for (int i = 0; i < 3; i++)
                {
                    int x = arrow < 0 ? at + i : at + 6 - i;
                    canvas.Rect(x, top + 7 - i, 1, 1 + i * 2, ink);
                }
            }
        }

        return canvas.Quantise([yellow, black, edge]);
    }

    /// <summary>The flight board: a heading, then rows of a time, a place nobody can quite read, a gate and a lamp. A few are late; one is only a row of dashes.</summary>
    public static Canvas FlightBoard()
    {
        Rgba board = C(0x101216), rule = C(0x24282E), pale = C(0xD8D4B8), amber = C(0xE8A82C), green = C(0x48B860), red = C(0xD04834);
        Canvas canvas = new(S, S, board);
        canvas.Rect(0, 0, S, 9, C(0x24282E));
        RaidPainters.Word(canvas, "DEPARTURES", 3, 2, 1, amber);
        for (int row = 0; row < 9; row++)
        {
            int y = 11 + row * 6;
            canvas.Rect(0, y + 4, S, 1, rule);
            if (row == 5)
            {
                for (int x = 3; x < 58; x += 5)
                {
                    canvas.Rect(x, y + 1, 3, 1, pale);
                }

                continue;
            }

            for (int digit = 0; digit < 4; digit++)
            {
                canvas.Rect(3 + digit * 3 + digit / 2, y, 2, 3, amber);
            }

            int length = 6 + (int)(Noise.Hash(row, 3, 5101) * 6f);
            for (int letter = 0; letter < length; letter++)
            {
                if (Noise.Hash(letter, row, 5102) > 0.12f)
                {
                    canvas.Rect(19 + letter * 3, y + (Noise.Hash(letter, row, 5103) > 0.7f ? 1 : 0), 2, Noise.Hash(letter, row, 5104) > 0.5f ? 3 : 2, pale);
                }
            }

            canvas.Rect(55, y, 2, 3, pale).Rect(60, y + 1, 2, 2, Noise.Hash(row, 9, 5105) > 0.6f ? red : green);
        }

        // A frame, as a wide board is several of these side by side.
        Rgba frame = C(0x5A5E64);
        canvas.Rect(0, 0, S, 1, frame).Rect(0, S - 1, S, 1, frame).Rect(0, 0, 1, S, frame).Rect(S - 1, 0, 1, S, frame);
        return canvas.Quantise([board, rule, pale, amber, green, red, frame]);
    }

    /// <summary>Behind a café's bar: a menu in chalk, a row of bottles, and two of cups.</summary>
    public static Canvas BarShelf()
    {
        Rgba wall = C(0x6C4A34), board = C(0xB08A5C), slate = C(0x20282A), chalk = C(0xD8D8CC), cup = C(0xE8E2D0), shade = C(0xB4AC98);
        Rgba[] glass = [C(0x3C6844), C(0x8A5A24), C(0x9CB4B4), C(0x7C2C2C)];
        Canvas canvas = new(S, S, wall);
        canvas.Rect(3, 3, 26, 27, board).Rect(4, 4, 24, 25, slate);
        for (int line = 0; line < 6; line++)
        {
            canvas.Rect(6, 7 + line * 4, 9 + (int)(Noise.Hash(line, 1, 5180) * 6f), 1, chalk).Rect(23, 7 + line * 4, 3, 1, chalk);
        }

        for (int bottle = 0; bottle < 6; bottle++)
        {
            int x = 33 + bottle * 5;
            canvas.Rect(x, 17, 3, 12, glass[(bottle * 3) % glass.Length]).Rect(x + 1, 12, 1, 5, glass[(bottle * 3) % glass.Length]).Rect(x, 21, 3, 3, chalk);
        }

        canvas.Rect(31, 29, 33, 2, board);
        for (int row = 0; row < 2; row++)
        {
            int floor = 45 + row * 16;
            canvas.Rect(0, floor, S, 2, board);
            for (int at = 0; at < 8; at++)
            {
                canvas.Rect(1 + at * 8, floor - 5, 5, 5, cup).Rect(6 + at * 8, floor - 4, 1, 3, cup).Rect(1 + at * 8, floor - 1, 5, 1, shade);
            }
        }

        return canvas.Quantise(Join(glass, [wall, board, slate, chalk, cup, shade]));
    }

    /// <summary>A belt: black rubber, ribbed across, scuffed down its middle.</summary>
    public static Canvas Belt()
    {
        Rgba rubber = C(0x26272A), rib = C(0x17181A), scuff = C(0x3C3D3F);
        return new Canvas(S, S).Paint((x, y) => x % 16 == 0 ? rib : x % 16 == 1 ? scuff : y is > 18 and < 46 && Noise.Stretched(x, y, S, 16, 2, 5110) > 0.66f ? scuff : rubber).Quantise([rubber, rib, scuff]);
    }

    /// <summary>A bag for the hold, in one of several colours: a hard shell, ridged, with a handle.</summary>
    public static Canvas Case(int shell)
    {
        Rgba face = C(shell), ridge = face.Scaled(0.72f), light = face.Scaled(1.25f), metal = C(0xA8AAAC), dark = C(0x1C1C1E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? ridge : x % 12 == 5 ? ridge : x % 12 == 6 ? light : face);
        canvas.Rect(0, 30, S, 3, dark).Rect(12, 28, 5, 7, metal).Rect(47, 28, 5, 7, metal).Rect(26, 26, 12, 3, dark);
        return canvas.Quantise([face, ridge, light, metal, dark]);
    }

    /// <summary>An airline's tag on a bag: white card, a bar code and a line of print. On theirs there is a small red ring too, with a line through it.</summary>
    public static Canvas BagTag(bool theirs)
    {
        Rgba card = C(0xDCDAD0), edge = C(0xA8A69C), ink = C(0x2A2C30), red = C(0xA83228);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? edge : card);
        for (int bar = 0; bar < 16; bar++)
        {
            canvas.Rect(7 + bar * 3, 42, Noise.Hash(bar, 2, 5190) > 0.5f ? 2 : 1, 15, ink);
        }

        canvas.Rect(7, 8, 18, 4, ink);
        if (!theirs)
        {
            canvas.Rect(7, 18, 34, 3, edge).Rect(7, 26, 26, 3, edge);
            return canvas.Quantise([card, edge, ink]);
        }

        canvas.Disc(43f, 22f, 13f, red).Disc(43f, 22f, 9f, card);
        for (int y = 5; y < 40; y++)
        {
            canvas.Rect(46 - (y - 5) / 5, y, 3, 1, red);
        }

        return canvas.Quantise([card, edge, ink, red]);
    }

    /// <summary>The plane's skin: flat grey paint over panels, a rivet line round each, streaked back from the seams.</summary>
    public static Canvas PlaneSkin()
    {
        Rgba grey = C(0x767C82), dark = C(0x5C6268), line = C(0x44494E), pale = C(0x8C9298);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return line;
            }

            bool rivet = (x % 32 == 3 || y % 32 == 3) && (x + y) % 5 == 0;
            return rivet ? pale : Noise.Stretched(x, y, S, 24, 4, 5120) > 0.62f ? dark : grey;
        }).Quantise([grey, dark, line, pale]);
    }

    /// <summary>Paint on a runway: white, worn through in the middle where the wheels come down.</summary>
    public static Canvas RunwayPaint()
    {
        Rgba white = C(0xB8BAB4), worn = C(0x84878A), gone = C(0x3A3E44);
        return new Canvas(S, S).Paint((x, y) => Noise.Grain(x, y, S, 5130) switch { > 0.9f => gone, > 0.66f => worn, _ => white }).Quantise([white, worn, gone]);
    }

    /// <summary>A notice for the wall by customs: no blades, no pistols, no bottles, each with a bar across it.</summary>
    public static Canvas NoticeCustoms()
    {
        Rgba paper = C(0xE0DED2), ink = C(0x202226), red = C(0xC83426), blue = C(0x2C4C78);
        Canvas canvas = new(S, S, paper);
        canvas.Rect(0, 0, S, 13, blue);
        RaidPainters.Word(canvas, "NOT IN HERE", 10, 4, 1, paper);
        foreach (int left in (int[])[4, 24, 44])
        {
            canvas.Disc(left + 8f, 28f, 9f, red).Disc(left + 8f, 28f, 7f, paper);
        }

        canvas.Rect(11, 23, 2, 8, ink).Rect(10, 31, 4, 1, ink).Rect(11, 32, 2, 3, ink);
        canvas.Rect(27, 26, 10, 3, ink).Rect(33, 29, 3, 5, ink);
        canvas.Rect(50, 26, 5, 9, ink).Rect(51, 22, 3, 4, ink);
        for (int i = 0; i < 12; i++)
        {
            foreach (int left in (int[])[6, 26, 46])
            {
                canvas.Rect(left + i, 22 + i, 2, 1, red);
            }
        }

        for (int line = 0; line < 4; line++)
        {
            canvas.Rect(8, 44 + line * 4, 48 - line * 7, 1, ink);
        }

        return canvas.Quantise([paper, ink, red, blue]);
    }

    /// <summary>A terminal's wall: big pale panels with a shadow in each joint and a grey-blue band at the height of a trolley.</summary>
    public static Canvas TerminalWall()
    {
        Rgba pale = C(0xB4B4AA), joint = C(0x84867F), light = C(0xCACABF), band = C(0x5C7288), scuff = C(0x9C9C92);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is >= 47 and < 52)
            {
                return x % 32 == 0 ? joint : band;
            }

            return x % 32 == 0 || y == 0 || y == 63 ? joint : x % 32 == 1 || y == 1 ? light : y > 57 && Noise.Stretched(x, y, S, 12, 2, 5150) > 0.72f ? scuff : pale;
        }).Quantise([pale, joint, light, band, scuff]);
    }

    /// <summary>A floor of polished chips: pale, speckled in three colours, with a thin metal strip round each slab.</summary>
    public static Canvas Terrazzo()
    {
        Rgba ground = C(0x9C9A8E), dark = C(0x6A6A64), warm = C(0xA8826C), white = C(0xBEBCB0), strip = C(0x787A78);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Grain(x, y, S, 5160);
            return x == 0 || y == 0 ? strip : grain switch { > 0.93f => dark, > 0.88f => warm, > 0.78f => white, _ => ground };
        }).Quantise([ground, dark, warm, white, strip]);
    }

    /// <summary>An airfield's hard ground, dry: close-grained and all one grey, so that acres of it show no pattern.</summary>
    public static Canvas Tarmac()
    {
        Rgba ground = C(0x4A4E56), dark = C(0x42464E), light = C(0x555A62);
        return new Canvas(S, S).Paint((x, y) => Noise.Grain(x, y, S, 5170) switch { > 0.8f => light, < 0.24f => dark, _ => ground }).Quantise([ground, dark, light]);
    }

    /// <summary>Four shelves of hats in a shop, in rows and colours: a crown, a band and a brim to each.</summary>
    public static Canvas HatShelf()
    {
        Rgba back = C(0x5A4A5E), board = C(0xC8B890), band = C(0x26222A);
        Rgba[] felt = [C(0xB8A888), C(0x46382E), C(0x6C7C8C), C(0x8C3C38), C(0x4E6650)];
        Canvas canvas = new(S, S, back);
        for (int row = 0; row < 4; row++)
        {
            int floor = 14 + row * 16;
            canvas.Rect(0, floor, S, 2, board);
            for (int hat = 0; hat < 4; hat++)
            {
                int x = 2 + hat * 16;
                Rgba colour = felt[(row + hat * 2) % felt.Length];
                canvas.Rect(x + 3, floor - 7, 6, 4, colour).Rect(x + 4, floor - 8, 4, 1, colour).Rect(x + 3, floor - 4, 6, 1, band).Rect(x, floor - 3, 12, 2, colour);
            }
        }

        return canvas.Quantise(Join(felt, [back, board, band]));
    }

    /// <summary>What people leave behind them: three shelves of hats, bags, umbrellas and one boot, each with a paper label.</summary>
    public static Canvas LostShelf()
    {
        Rgba back = C(0x3A3C3E), board = C(0x8A8C88), label = C(0xDCD6C0);
        Rgba[] cloth = [C(0x7A3A30), C(0x34506C), C(0x4C6448), C(0xA88A40), C(0x5A4636)];
        Canvas canvas = new(S, S, back);
        for (int row = 0; row < 3; row++)
        {
            int floor = 19 + row * 21;
            canvas.Rect(0, floor, S, 2, board);
            for (int place = 0; place < 5; place++)
            {
                int x = 2 + place * 12 + place / 2;
                Rgba colour = cloth[(row * 2 + place * 3) % cloth.Length];
                switch ((row * 5 + place * 7) % 4)
                {
                    case 0: canvas.Rect(x + 2, floor - 7, 6, 5, colour).Rect(x, floor - 2, 10, 2, colour); break;
                    case 1: canvas.Rect(x, floor - 9, 10, 9, colour).Rect(x + 3, floor - 11, 4, 1, label); break;
                    case 2: canvas.Rect(x + 4, floor - 15, 2, 15, colour).Rect(x + 3, floor - 13, 4, 8, colour).Rect(x + 4, floor - 2, 4, 1, colour); break;
                    default: canvas.Rect(x + 2, floor - 10, 4, 10, colour).Rect(x + 2, floor - 3, 8, 3, colour); break;
                }

                canvas.Rect(x + 6, floor - 4, 3, 2, label);
            }
        }

        canvas.Rect(0, 0, 1, S, board).Rect(63, 0, 1, S, board);
        return canvas.Quantise(Join(cloth, [back, board, label]));
    }

    /// <summary>A hall seen lit from far off at night: a long row of windows, most of them on.</summary>
    public static Canvas TerminalNight()
    {
        Rgba wall = C(0x1A2230), lit = C(0xE0D090), dim = C(0x8A7C50), off = C(0x101824);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool pane = x % 16 > 2 && y % 32 is > 8 and < 26;
            float on = Noise.Hash(x / 16, y / 32, 5140);
            return !pane ? wall : on > 0.4f ? lit : on > 0.2f ? dim : off;
        }).Quantise([wall, lit, dim, off]);
    }
}
