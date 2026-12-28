using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// What hangs on SUBWAY's walls (R46): its stations' names, posters nobody has changed in fifty years, a map of
/// lines that go nowhere real, its ticket machines, and the notices of the man who lives behind the tiles.
/// </summary>
internal static class SubwaySigns
{
    private const int S = 64;

    /// <summary>A station's name in white on a dark enamel band. Four to a texture, one above another, so that a strip of it shows one whole.</summary>
    /// <param name="name">The name, in capitals; no more than 15 letters.</param>
    /// <param name="enamel">The colour of the band.</param>
    /// <param name="old">True for one that has been under dust and rust since it was shut.</param>
    public static Canvas StationName(string name, int enamel, bool old)
    {
        Rgba board = C(enamel), white = old ? C(0xB4AC98) : C(0xE8E6DC), rust = C(0x6A4028), edge = board.Scaled(0.55f);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(board, x, y % 16, S, 8, 4620, old ? 0.2f : 0.05f));
        int left = (S - name.Length * 4 + 1) / 2;
        for (int top = 0; top < S; top += 16)
        {
            canvas.Rect(0, top, S, 1, white).Rect(0, top + 15, S, 1, edge).Rect(0, top + 14, S, 1, white);
            RaidPainters.Word(canvas, name, left, top + 5, 1, white);
        }

        if (old)
        {
            canvas.Change((x, y, was) => Noise.Hash(x / 3, y % 16 / 2, 4621) > 0.93f ? rust : was);
        }

        return canvas.Quantise(Join(Ramp(board, 4, 0.7f, 1.2f), [white, rust, edge]));
    }

    /// <summary>The lines of a railway in no real city: four colours over a pale ground, with rings where they cross.</summary>
    public static Canvas SubwayMap()
    {
        Rgba ground = C(0xD8D4C0), frame = C(0x3A3C40), river = C(0xA8C0CC), ring = C(0x202226), hole = C(0xF0EEE4);
        Rgba[] inks = [C(0xB03028), C(0x1F6E6A), C(0xC89028), C(0x4A4E8A)];
        Canvas canvas = new Canvas(S, S, ground);
        for (int x = 0; x < S; x++)
        {
            canvas.Rect(x, 46 - x / 6 + (x / 9 % 2), 1, 5, river);
        }

        canvas.Rect(5, 22, 54, 2, inks[0]).Rect(5, 36, 40, 2, inks[1]).Rect(44, 24, 2, 14, inks[1]).Rect(20, 8, 2, 42, inks[2]).Rect(20, 50, 30, 2, inks[2]);
        for (int i = 0; i < 40; i++)
        {
            canvas.Rect(12 + i, 12 + i, 2, 2, inks[3]);
        }

        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(20, 22), (20, 36), (44, 22), (22, 23), (37, 36), (20, 12), (56, 22), (6, 36), (48, 50), (32, 22), (8, 22), (50, 50)])
        {
            canvas.Rect(x - 1, y - 1, 4, 4, ring).Rect(x, y, 2, 2, hole);
        }

        canvas.Rect(0, 0, S, 3, frame).Rect(0, 61, S, 3, frame).Rect(0, 0, 3, S, frame).Rect(61, 0, 3, S, frame);
        return canvas.Quantise(Join(inks, [ground, frame, river, ring, hole]));
    }

    /// <summary>A poster for the seaside: sun, sea, a striped tent.</summary>
    public static Canvas PosterSeaside()
    {
        Rgba sky = C(0x86A8A0), sea = C(0x3C6A78), sand = C(0xC8AC74), sun = C(0xD89844), tent = C(0xA84434), pale = C(0xDCD2B4);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Aged(y < 28 ? sky : y < 40 ? sea : sand, x, y));
        canvas.Disc(45f, 17f, 7f, sun);
        for (int y = 0; y < 16; y++)
        {
            for (int x = -y / 2 - 2; x <= y / 2 + 2; x++)
            {
                canvas.Rect(20 + x, 32 + y, 1, 1, (x + 20) / 3 % 2 == 0 ? tent : pale);
            }
        }

        return Framed(canvas, "THE SEA AT LAST", [sky, sea, sand, sun, tent, pale]);
    }

    /// <summary>A poster for tea: a cup, and steam.</summary>
    public static Canvas PosterTea()
    {
        Rgba ground = C(0x8A4A34), cup = C(0xDCD2B4), tea = C(0x5A2C18), steam = C(0xB08470), leaf = C(0x5A6A3C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Aged(ground, x, y));
        canvas.Rect(19, 28, 24, 13, cup).Rect(22, 41, 18, 3, cup).Rect(21, 29, 20, 2, tea).Rect(43, 30, 4, 2, cup).Rect(46, 32, 2, 5, cup).Rect(43, 37, 4, 2, cup).Rect(15, 45, 32, 2, leaf);
        for (int y = 12; y < 26; y++)
        {
            int sway = y / 4 % 2;
            canvas.Rect(25 + sway, y, 2, 1, steam).Rect(33 - sway, y, 2, 1, steam);
        }

        return Framed(canvas, "STRONG AND HOT", [ground, cup, tea, steam, leaf]);
    }

    /// <summary>A poster for the zoo: a long-necked animal looking over the top of its own fence.</summary>
    public static Canvas PosterZoo()
    {
        Rgba ground = C(0xB89C54), beast = C(0x7A4A24), spot = C(0x4A2C18), fence = C(0x3C5A44), eye = C(0xE8E0C8);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Aged(ground, x, y));
        canvas.Rect(30, 14, 6, 34, beast).Rect(30, 9, 14, 7, beast).Rect(31, 6, 2, 3, beast).Rect(35, 6, 2, 3, beast).Rect(37, 11, 2, 2, eye);
        for (int i = 0; i < 7; i++)
        {
            canvas.Rect(30 + i * 5 % 4, 17 + i * 4, 2, 2, spot);
        }

        for (int x = 6; x < 60; x += 7)
        {
            canvas.Rect(x, 36, 3, 14, fence);
        }

        canvas.Rect(4, 40, 56, 2, fence);
        return Framed(canvas, "SEE THE ANIMALS", [ground, beast, spot, fence, eye]);
    }

    /// <summary>A ticket machine's face, one to each half of the texture: a slot, a dial of prices, a tray.</summary>
    public static Canvas TicketMachine()
    {
        Rgba green = C(0x2E5048), light = C(0x5A8074), dark = C(0x14201E), steel = C(0x9AA0A0), glass = C(0xC8B878);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(green, x % 32, y, 32, 8, 4622, 0.12f));
        for (int at = 0; at < S; at += 32)
        {
            canvas.Rect(at, 0, 1, S, light).Rect(at + 31, 0, 1, S, dark).Rect(at + 4, 5, 24, 12, glass).Rect(at + 4, 17, 24, 1, dark);
            for (int i = 0; i < 6; i++)
            {
                canvas.Rect(at + 5 + i % 3 * 8, 21 + i / 3 * 6, 6, 4, steel);
            }

            canvas.Rect(at + 13, 35, 6, 2, dark).Rect(at + 6, 43, 20, 8, dark).Rect(at + 6, 51, 20, 1, light);
        }

        canvas.Rect(0, 59, S, 5, dark);
        return canvas.Quantise(Join(Ramp(green, 4, 0.8f, 1.2f), [light, dark, steel, glass]));
    }

    /// <summary>The side of a ticket gate: brushed steel in panels, each with a pale arrow. Tiles across.</summary>
    public static Canvas TicketGate()
    {
        Rgba steel = C(0x7C8286), dark = C(0x2A2E32), arrow = C(0xC8D0C0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y < 4 ? dark : y > 57 ? dark : Worn(steel.Scaled(y % 4 == 0 ? 0.9f : 1f), x, y, S, 16, 4623, 0.08f));
        canvas.Rect(0, 4, 1, 54, dark).Rect(14, 24, 22, 6, arrow);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(36 + i, 18 + i, 1, 18 - i * 2, arrow);
        }

        return canvas.Quantise(Join(Ramp(steel, 5, 0.75f, 1.15f), [dark, arrow]));
    }

    /// <summary>A few tiles grey with the dust of fifty years, and somebody's hand wiped clean across them: what gives the loose panel away.</summary>
    public static Canvas Handprint()
    {
        Rgba clean = C(0xE4E8E0), dust = C(0x8C8E84), grout = C(0x66685F);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => y % 16 == 0 || (x + y / 16 * 8) % 16 == 0 ? grout : Worn(dust, x, y, 32, 8, 4624, 0.12f));
        canvas.Disc(16f, 20f, 6f, clean).Rect(10, 7, 2, 11, clean).Rect(13, 4, 2, 13, clean).Rect(16, 3, 2, 13, clean).Rect(19, 5, 2, 12, clean).Rect(22, 14, 3, 6, clean).Rect(21, 18, 3, 4, clean);
        return canvas.Quantise(Join(Ramp(dust, 4, 0.8f, 1.2f), [clean, grout]));
    }

    /// <summary>A poster for a band on Sundays: a horn, and notes coming out of it.</summary>
    public static Canvas PosterBand()
    {
        Rgba ground = C(0x2E4A5A), brass = C(0xD0A040), dark = C(0x8A6420), note = C(0xDCD2B4);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Aged(ground, x, y));
        canvas.Rect(12, 32, 24, 3, brass).Rect(12, 40, 24, 3, brass).Rect(10, 33, 3, 9, brass).Rect(20, 28, 2, 6, dark).Rect(25, 28, 2, 6, dark).Rect(30, 28, 2, 6, dark);
        for (int i = 0; i < 12; i++)
        {
            canvas.Rect(36 + i, 33 - i, 1, 2 + i * 2, i > 9 ? dark : brass);
        }

        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(16, 16), (27, 11), (39, 14)])
        {
            canvas.Rect(x, y, 1, 8, note).Rect(x - 3, y + 7, 4, 3, note).Rect(x, y, 4, 2, note);
        }

        return Framed(canvas, "BRASS ON SUNDAY", [ground, brass, dark, note]);
    }

    /// <summary>A poster about umbrellas left on trains: one, open, on nobody's arm.</summary>
    public static Canvas PosterUmbrella()
    {
        Rgba ground = C(0x6E7A4A), cloth = C(0x22262E), rib = C(0x4A505C), wood = C(0x9A6A38), rain = C(0xA8B080);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Aged((x * 3 + y * 5) % 37 < 2 ? rain : ground, x, y));
        for (int y = 0; y < 16; y++)
        {
            int half = (int)MathF.Sqrt(400f - (20 - y) * (20 - y)) + 2;
            canvas.Rect(32 - half, 12 + y, half * 2, 1, cloth);
        }

        canvas.Rect(31, 9, 2, 38, wood).Rect(26, 46, 7, 2, wood).Rect(26, 43, 2, 4, wood).Rect(20, 16, 1, 12, rib).Rect(43, 16, 1, 12, rib);
        return Framed(canvas, "LOST SOMETHING", [ground, cloth, rib, wood, rain]);
    }

    /// <summary>The brass plate of a doorbell, with its button.</summary>
    public static Canvas BrassBell()
    {
        Rgba brass = C(0xB08C3C), dark = C(0x4A3818), light = C(0xE4C878), ivory = C(0xE8E0C8);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(brass, x, y, 32, 8, 4625, 0.1f));
        canvas.Rect(0, 0, 32, 1, light).Rect(0, 31, 32, 1, dark).Rect(0, 0, 1, 32, light).Rect(31, 0, 1, 32, dark);
        canvas.Disc(16f, 16f, 8f, dark).Disc(16f, 16f, 6f, light).Disc(16f, 16f, 4f, ivory);
        return canvas.Quantise(Join(Ramp(brass, 4, 0.8f, 1.2f), [dark, light, ivory]));
    }

    /// <summary>One of Quill's notices: a card pinned at its corners, in a neat hand gone impatient.</summary>
    /// <param name="lines">What it says, in capitals, 15 letters to a line at the most.</param>
    public static Canvas Notice(params string[] lines)
    {
        Rgba card = C(0xE4DCC0), ink = C(0x2A2C50), pin = C(0xA83428), edge = C(0x9C9478);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(card, x, y, S, 16, 4626, 0.05f));
        canvas.Rect(0, 0, S, 1, edge).Rect(0, 63, S, 1, edge).Rect(0, 0, 1, S, edge).Rect(63, 0, 1, S, edge);
        canvas.Rect(2, 2, 2, 2, pin).Rect(60, 2, 2, 2, pin);
        int step = Math.Min(12, 54 / lines.Length), top = 32 - step * lines.Length / 2 + 2;
        for (int i = 0; i < lines.Length; i++)
        {
            RaidPainters.Word(canvas, lines[i], (S - lines[i].Length * 4 + 1) / 2, top + i * step, 1, ink);
        }

        return canvas.Quantise(Join(Ramp(card, 3, 0.94f, 1.05f), [ink, pin, edge]));
    }

    /// <summary>The front of a track worker's orange vest worn over a black uniform: what the search party has put on.</summary>
    public static Canvas VestOrange() => Vest(0xD8641C);

    /// <summary>The same in another colour.</summary>
    public static Canvas Vest(int colour)
    {
        Rgba vest = C(colour), fold = vest.Scaled(0.7f), black = C(0x202226), band = C(0xD8D8C0), belt = C(0x101114), brass = C(0x8A8A84);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            // Open down the front and cut away at the neck, with the uniform showing between.
            int off = Math.Abs(x - 32), gap = y < 20 ? 12 - y / 3 : 5;
            return off <= gap || y > 52 ? Worn(black, x, y, S, 8, 4627, 0.1f) : off == gap + 1 ? fold : Worn(vest, x, y, S, 8, 4628, 0.08f);
        });
        canvas.Rect(9, 0, 5, 52, band).Rect(50, 0, 5, 52, band).Rect(0, 32, 26, 5, band).Rect(38, 32, 26, 5, band);
        canvas.Rect(0, 53, S, 6, belt).Rect(28, 53, 8, 6, brass);
        return canvas.Quantise(Join(Ramp(vest, 4, 0.8f, 1.15f), [fold, black, black.Scaled(1.3f), band, belt, brass]));
    }

    private static Rgba Aged(Rgba ink, int x, int y) => ink.Scaled(0.82f + 0.24f * Noise.Hash(x / 5, y / 5, 4629));

    /// <summary>Puts a poster's words on a pale strip along its foot, and a frame round the lot.</summary>
    private static Canvas Framed(Canvas canvas, string words, Rgba[] inks)
    {
        Rgba frame = C(0x3A3228), strip = C(0xD0C6A6), ink = C(0x2A241C);
        canvas.Rect(0, 52, S, 10, strip);
        RaidPainters.Word(canvas, words, (S - words.Length * 4 + 1) / 2, 55, 1, ink);
        canvas.Rect(0, 0, S, 2, frame).Rect(0, 62, S, 2, frame).Rect(0, 0, 2, S, frame).Rect(62, 0, 2, S, frame);
        return canvas.Quantise(Join([.. inks.SelectMany(each => Ramp(each, 2, 0.84f, 1.02f))], [frame, strip, ink]));
    }
}
