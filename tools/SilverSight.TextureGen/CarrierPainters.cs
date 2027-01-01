using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>An aircraft carrier at night (CARRIER, R66): painted steel inside and out, her deck, her chain, what is on her scopes, and her aircraft's skin. All our own.</summary>
internal static class CarrierPainters
{
    private const int S = 64;

    private static readonly Rgba Haze = C(0x6A737C), Seam = C(0x4C545C), Light = C(0x7E8891), Rust = C(0x6A4A34), Black = C(0x15191C), White = C(0xC8CCC4);

    /// <summary>A passage's wall: cream over green, with a dark line between them, a welded seam every half, and rivets along it.</summary>
    public static Canvas Bulkhead()
    {
        Rgba cream = C(0xA8A68E), green = C(0x5C6E62), line = C(0x2C3430), seam = C(0x7E7C68), low = C(0x46564C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool upper = y < 32;
            if (y is 32 or 33)
            {
                return line;
            }

            if (x % 32 == 0)
            {
                return upper ? seam : low;
            }

            if (x % 32 == 3 && y % 8 == 4)
            {
                return upper ? seam : low;
            }

            // Scuffed along the foot, where boots go by.
            return y > 57 && Noise.Grain(x, y, S, 6602) > 0.7f ? low : Worn(upper ? cream : green, x, y, S, 16, 6601, 0.08f);
        }).Quantise(Join(Ramp(cream, 4, 0.88f, 1.08f), Ramp(green, 4, 0.86f, 1.1f), [line, seam, low]));
    }

    /// <summary>What is underfoot in a passage: dark red lino in broad squares, polished down the middle of each.</summary>
    public static Canvas Lino()
    {
        Rgba red = C(0x6A3A34), dark = C(0x4A2824), shine = C(0x7E4A42);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return dark;
            }

            return Noise.Cloud(x, y, S, 16, 6604) > 0.68f ? shine : Worn(red, x, y, S, 16, 6603, 0.1f);
        }).Quantise(Join(Ramp(red, 4, 0.86f, 1.1f), [dark, shine]));
    }

    /// <summary>What is overhead: grey plating with a run of pipes across it and a tray of cables beside them.</summary>
    public static Canvas Overhead()
    {
        Rgba plate = C(0x5E6460), pipe = C(0x8A8E82), shade = C(0x383C3A), cable = C(0x23272A), band = C(0x9A7A3A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = y % S;
            if (across is >= 8 and < 15)
            {
                return x % 32 is 4 or 5 ? band : across == 8 ? pipe.Scaled(1.15f) : across == 14 ? shade : pipe;
            }

            if (across is >= 18 and < 23)
            {
                return x % 32 == 20 ? shade : across == 18 ? pipe.Scaled(1.05f) : across == 22 ? shade : pipe.Scaled(0.85f);
            }

            if (across is >= 40 and < 50)
            {
                return x % 16 == 0 ? pipe : (across + x / 20) % 3 == 0 ? shade : cable;
            }

            return x % 32 == 0 ? shade : Worn(plate, x, y, S, 16, 6605, 0.1f);
        }).Quantise(Join(Ramp(plate, 4, 0.85f, 1.1f), Ramp(pipe, 4, 0.8f, 1.15f), [shade, cable, band]));
    }

    /// <summary>Her paint outside: haze grey over plates of two lengths, with a little rust wept from a seam.</summary>
    public static Canvas HazeGrey() => new Canvas(S, S).Paint((x, y) =>
    {
        int row = y / 32, along = (x + row * 20) % S;
        if (y % 32 == 0 || along == 0)
        {
            return Seam;
        }

        if (y % 32 == 1 || along == 1)
        {
            return Light;
        }

        // It runs down from the seam over it, and no further than a few hands.
        return y % 32 < 14 && Noise.Grain(x, row * 32, S, 6607) > 0.93f - (y % 32) * 0.002f ? Haze.Mixed(Rust, 0.45f) : Worn(Haze, x, y, S, 16, 6606, 0.07f);
    }).Quantise(Join(Ramp(Haze, 4, 0.9f, 1.08f), [Seam, Light, Haze.Mixed(Rust, 0.45f)]));

    /// <summary>The flight deck: rough and nearly black, in broad sheets, with pads to chain things down to and the rubber of a good many landings.</summary>
    public static Canvas FlightDeck()
    {
        Rgba deck = C(0x3A3E42), seam = C(0x2A2D30), grit = C(0x4C5156), rubber = C(0x26282A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float far = MathF.Sqrt((x - 32) * (x - 32) + (y - 32) * (y - 32));
            if (far < 2.6f)
            {
                return seam;
            }

            if (far < 3.6f)
            {
                return grit;
            }

            if (x == 0 || y % 32 == 16)
            {
                return seam;
            }

            return Noise.Grain(x, y, S, 6609) > 0.9f ? grit : Noise.Cloud(x, y / 4, S, 16, 6610) > 0.7f ? rubber : Worn(deck, x, y, S, 8, 6608, 0.12f);
        }).Quantise(Join(Ramp(deck, 4, 0.85f, 1.12f), [seam, grit, rubber]));
    }

    /// <summary>Wet black iron, lit along its top: what each link of the chain is made of.</summary>
    public static Canvas ChainSteel()
    {
        Rgba iron = C(0x7A7468), wet = C(0xC2C8C4), rust = C(0x8A5A36);
        return new Canvas(S, S).Paint((x, y) => Noise.Cloud(x, y, S, 16, 6612) > 0.68f ? wet : Noise.Cloud(x, y, S, 8, 6613) > 0.66f ? rust : Worn(iron, x, y, S, 8, 6611, 0.2f))
            .Quantise(Join(Ramp(iron, 4, 0.75f, 1.2f), [wet, rust]));
    }

    /// <summary>The number on her bow and her tower, white with a black shadow on her own grey: 62.</summary>
    public static Canvas HullNumber()
    {
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(Haze, x, y, S, 16, 6606, 0.07f));

        // Each digit as the strokes of it: left, top, wide, high.
        (int X, int Y, int W, int H)[] six = [(0, 0, 6, 40), (6, 0, 16, 6), (6, 17, 16, 6), (6, 34, 16, 6), (16, 23, 6, 11)], two = [(0, 0, 22, 6), (16, 6, 6, 11), (0, 17, 22, 6), (0, 23, 6, 11), (0, 34, 22, 6)];
        foreach ((int shift, Rgba ink) in ((int, Rgba)[])[(2, Black), (0, White)])
        {
            foreach ((int x, int y, int w, int h) in six)
            {
                canvas.Rect(7 + x + shift, 12 + y + shift, w, h, ink);
            }

            foreach ((int x, int y, int w, int h) in two)
            {
                canvas.Rect(35 + x + shift, 12 + y + shift, w, h, ink);
            }
        }

        return canvas.Quantise(Join(Ramp(Haze, 4, 0.9f, 1.08f), [Black, White]));
    }

    /// <summary>A Navy aircraft's skin: two pale greys that meet in a soft line, with panels and the odd hatch.</summary>
    public static Canvas NavySkin()
    {
        Rgba pale = C(0x868E96), darker = C(0x747C85), line = C(0x5A626A), hatch = C(0x686F78);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y == 20 || y == 52)
            {
                return line;
            }

            if (x is >= 40 and < 52 && y is >= 28 and < 38)
            {
                return x is 40 or 51 || y is 28 or 37 ? line : hatch;
            }

            return Worn(Noise.Cloud(x, y, S, 32, 6615) > 0.5f ? pale : darker, x, y, S, 16, 6614, 0.06f);
        }).Quantise(Join(Ramp(pale, 3, 0.95f, 1.05f), Ramp(darker, 3, 0.95f, 1.05f), [line, hatch]));
    }

    /// <summary>A scope: rings, a cross, a sweep with its tail, and a few marks nobody in the room has explained yet.</summary>
    public static Canvas Radar()
    {
        Rgba dark = C(0x06140E), ring = C(0x1E6A44), bright = C(0x4CD880), rim = C(0x2A3034);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float across = x - 31.5f, down = y - 31.5f, far = MathF.Sqrt(across * across + down * down);
            if (far > 30f)
            {
                return rim;
            }

            float turn = MathF.Atan2(-down, across), behind = (turn - 0.9f + MathF.Tau * 2f) % MathF.Tau;
            return behind < 0.05f ? bright
                : MathF.Abs(far - 10f) < 0.55f || MathF.Abs(far - 20f) < 0.55f || MathF.Abs(far - 29.2f) < 0.6f || MathF.Abs(across) < 0.6f || MathF.Abs(down) < 0.6f ? ring
                : behind < 0.8f ? dark.Mixed(ring, 0.7f * (1f - behind / 0.8f))
                : dark;
        }).Rect(41, 15, 3, 3, bright).Rect(19, 24, 2, 2, bright).Rect(24, 45, 3, 2, bright).Quantise([dark, ring, bright, rim, dark.Mixed(ring, 0.25f), dark.Mixed(ring, 0.5f)]);
    }

    /// <summary>A plan of one deck on a board: the hull from above, pointed at the bow, its passage and its rooms, and a red mark for where it hangs.</summary>
    public static Canvas DeckPlan()
    {
        Rgba paper = C(0xC4C2AE), ink = C(0x2E4454), fill = C(0x9CAAA6), red = C(0xB03A2C), frame = C(0x3A3E40);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 2 || y < 2 || x > 61 || y > 61)
            {
                return frame;
            }

            // The hull is as wide as it gets by a quarter of the way down.
            int half = y < 8 || y > 54 ? -1 : Math.Min(13, 2 + (y - 8) * 11 / 12), off = Math.Abs(x - 32);
            if (off > half || half < 0)
            {
                // A key down the side: rows of no words in particular.
                return x is > 49 and < 59 && y is > 12 and < 50 && y % 5 == 0 ? ink : paper;
            }

            return off == half || y is 8 or 54 || off == 2 || (off > 2 && y % 9 == 2) ? ink : off < 2 ? paper : fill;
        }).Rect(37, 30, 4, 4, red).Quantise([paper, ink, fill, red, frame]);
    }

    /// <summary>One of the ship's own signs: an enamel plate screwed to the steel, with a word in white on a band of colour and what it has to say under it.</summary>
    /// <param name="band">The colour of the band: blue for what must be done, red for what mustn't, green for where you are.</param>
    /// <param name="head">The word on the band, in capitals; no more than 7 letters, since it is twice the size of the rest.</param>
    /// <param name="lines">What it says, in capitals, 14 letters to a line at the most.</param>
    public static Canvas Plate(int band, string head, params string[] lines)
    {
        Rgba enamel = C(0xC6C8C0), colour = C(band), ink = C(0x1E2830), edge = C(0x4A5258), screw = C(0x8A8F92), white = C(0xECECE4);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(enamel, x, y, S, 16, 6620, 0.05f));
        canvas.Rect(2, 2, S - 4, 20, colour);
        RaidPainters.Word(canvas, head, (S - head.Length * 8 + 2) / 2, 7, 2, white);
        for (int i = 0; i < lines.Length; i++)
        {
            RaidPainters.Word(canvas, lines[i], (S - lines[i].Length * 4 + 1) / 2, 43 - lines.Length * 5 + i * 10, 1, ink);
        }

        canvas.Rect(0, 0, S, 2, edge).Rect(0, 62, S, 2, edge).Rect(0, 0, 2, S, edge).Rect(62, 0, 2, S, edge);
        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(4, 25), (58, 25), (4, 58), (58, 58)])
        {
            canvas.Rect(x, y, 2, 2, screw);
        }

        return canvas.Quantise(Join(Ramp(enamel, 3, 0.94f, 1.04f), [colour, ink, edge, screw, white]));
    }

    /// <summary>A chart for telling one aircraft from another in a hurry: three of them in black, from underneath, each with a line of print. None is anybody's in particular.</summary>
    public static Canvas AircraftChart()
    {
        Rgba paper = C(0xC8C4AC), ink = C(0x20262A), head = C(0x2E4A5E), print = C(0x7A786A);
        Canvas canvas = new(S, S, paper);
        canvas.Rect(0, 0, S, 11, head);
        RaidPainters.Word(canvas, "KNOW THEM", 14, 3, 1, paper);

        // Swept wings, straight wings with two engines, and one that is all rotor.
        canvas.Rect(15, 15, 2, 20, ink);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(16 - i, 20 + i, 1, 4, ink).Rect(15 + i, 20 + i, 1, 4, ink);
        }

        canvas.Rect(12, 33, 8, 2, ink);
        canvas.Rect(46, 15, 3, 20, ink).Rect(35, 21, 25, 3, ink).Rect(39, 18, 2, 7, ink).Rect(54, 18, 2, 7, ink).Rect(42, 32, 11, 2, ink);
        canvas.Rect(29, 42, 6, 9, ink).Rect(31, 50, 2, 9, ink).Rect(29, 57, 6, 1, ink);
        for (int i = -9; i <= 9; i++)
        {
            canvas.Rect(32 + i, 46 + i / 2, 1, 1, ink).Rect(32 + i, 46 - i / 2, 1, 1, ink);
        }

        canvas.Rect(7, 38, 18, 1, print).Rect(38, 38, 18, 1, print).Rect(5, 47, 14, 1, print).Rect(5, 50, 10, 1, print).Rect(46, 47, 13, 1, print).Rect(46, 50, 9, 1, print);
        return canvas.Rect(0, 62, S, 2, head).Rect(0, 0, 1, S, head).Rect(63, 0, 1, S, head).Quantise([paper, ink, head, print]);
    }

    /// <summary>A poster of the ship herself, bow on, with the sun coming up behind her.</summary>
    public static Canvas PosterShip()
    {
        Rgba sky = C(0xC88A54), sun = C(0xE8C478), sea = C(0x2C4A5C), hull = C(0x59636C), dark = C(0x2A3238), strip = C(0xD0C6A6), frame = C(0x30363A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y < 38 ? sky.Scaled(0.86f + y / 38f * 0.22f) : sea.Scaled(y % 4 == 0 ? 1.15f : 1f));
        canvas.Disc(21f, 29f, 10f, sun).Rect(0, 38, S, 1, sea.Scaled(1.3f));

        // A flat deck wider than what is under it, a bow that narrows to the water, and a tower to one side.
        canvas.Rect(9, 24, 46, 3, dark).Rect(41, 13, 8, 11, hull).Rect(44, 7, 2, 6, dark).Rect(42, 16, 6, 2, dark);
        for (int y = 0; y < 17; y++)
        {
            int half = 15 - y * 13 / 17;
            canvas.Rect(32 - half, 27 + y, half, 1, hull).Rect(32, 27 + y, half, 1, dark.Mixed(hull, 0.5f));
        }

        canvas.Rect(27, 43, 11, 2, C(0xB8C4C4)).Rect(0, 52, S, 10, strip);
        RaidPainters.Word(canvas, "FIVE MORE WEEKS", 2, 55, 1, dark);
        canvas.Rect(0, 0, S, 2, frame).Rect(0, 62, S, 2, frame).Rect(0, 0, 2, S, frame).Rect(62, 0, 2, S, frame);
        return canvas.Quantise(Join(Ramp(sky, 4, 0.86f, 1.08f), [sun, sea, sea.Scaled(1.15f), sea.Scaled(1.3f), hull, dark, dark.Mixed(hull, 0.5f), strip, frame, C(0xB8C4C4)]));
    }

    /// <summary>A canteen plate from above: thick white china with a blue line inside the rim, and nobody's mark on it. Clear outside the rim.</summary>
    public static Canvas PlainPlate()
    {
        Rgba china = C(0xE6E6DE), edge = C(0xA4A8A6), line = C(0x3C5A82), well = C(0xD4D6CE);
        return new Canvas(32, 32, Rgba.Clear).Disc(16f, 16f, 15.4f, edge).Disc(16f, 16f, 14.4f, china).Disc(16f, 16f, 12.6f, line).Disc(16f, 16f, 11.8f, china).Disc(16f, 16f, 9f, well).Disc(16f, 16f, 8f, china);
    }

    /// <summary>The same plates from the side, in a pile: eight to a texture, each a pale rim with its own shadow under it.</summary>
    public static Canvas PlateEdges()
    {
        Rgba rim = C(0xE6E6DE), under = C(0xB4B8B4), gap = C(0x5C6468);
        return new Canvas(32, 32).Paint((x, y) => (y % 4) switch { 0 or 1 => rim, 2 => under, _ => gap });
    }
}
