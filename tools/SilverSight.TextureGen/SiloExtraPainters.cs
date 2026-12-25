using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// More of the missile silo (COUNTDOWN, R34): the roof that comes down in the flame trench, a blast
/// shield to stand behind, Varrick's red telephone with its dial, the stencilled number of each deck,
/// and the pump room's board of gauges. All original designs.
/// </summary>
internal static class SiloExtraPainters
{
    private const int S = 64;

    /// <summary>A piece of fallen roof: broken concrete, pale where it has sheared and black where it was burnt, with ends of rusty bar.</summary>
    public static Canvas TrenchRubble()
    {
        Rgba concrete = C(0x6A645C), sheared = C(0x9A9288), soot = C(0x1C1816), crack = C(0x2A2622), rust = C(0x8A4A22);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float broken = Noise.Cloud(x, y, S, 16, 3401);
            Rgba stone = broken > 0.58f ? sheared : concrete;
            return Worn(stone, x, y, S, 8, 3402, 0.16f).Mixed(soot, Math.Clamp((Noise.Cloud(x, y, S, 32, 3403) - 0.45f) * 2.2f, 0f, 0.85f));
        });
        for (int i = 0; i < S; i++)
        {
            // Two cracks that wander across, and wrap.
            canvas[i, (18 + (int)(Noise.Cloud(i, 0, S, 8, 3404) * 10f)) % S] = crack;
            canvas[(44 + (int)(Noise.Cloud(0, i, S, 8, 3405) * 9f)) % S, i] = crack;
        }

        canvas.Rect(10, 40, 7, 2, rust).Rect(38, 8, 2, 8, rust).Rect(52, 50, 6, 2, rust);
        return canvas.Quantise(Join(Ramp(concrete, 5, 0.45f, 1.2f), [sheared, soot, crack, rust]));
    }

    /// <summary>A blast shield, foot to head in one repeat: a grey steel plate with bolts round it, a slit to look through, and a yellow and black foot.</summary>
    public static Canvas BlastShield()
    {
        Rgba steel = C(0x5E666E), dark = C(0x24282E), lit = C(0x8C949C), slit = C(0x0A0C10), yellow = C(0xC8A018), black = C(0x16161A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 3406, 0.08f));
        canvas.Rect(0, 0, S, 2, lit).Rect(0, 0, 2, S, lit).Rect(S - 2, 0, 2, S, dark).Rect(8, 10, 48, 4, slit).Rect(8, 14, 48, 1, lit).Rect(0, 32, S, 1, dark);
        for (int i = 6; i < S; i += 10)
        {
            canvas.Rect(i, 4, 2, 2, lit).Rect(i, 46, 2, 2, lit);
            canvas.Rect(4, i, 2, 2, lit).Rect(S - 7, i, 2, 2, lit);
        }

        for (int x = 0; x < S; x++)
        {
            for (int y = 54; y < S; y++)
            {
                canvas[x, y] = (x + y) / 6 % 2 == 0 ? yellow : black;
            }
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.84f, 1.12f), [dark, lit, slit, yellow, black]));
    }

    /// <summary>
    /// A red telephone, seen from the front: the body, a black receiver across the top, and a white
    /// dial that is a circle cut by a single line.
    /// </summary>
    public static Canvas MeridianPhone()
    {
        Rgba red = C(0xB81C18), shade = C(0x7A1210), black = C(0x121214), white = C(0xE8E4D8), line = C(0x101010);
        Canvas canvas = new Canvas(S, 32).Paint((x, y) => Worn(red, x, y, S, 16, 3407, 0.06f));
        canvas.Rect(0, 26, S, 6, shade).Rect(0, 0, 2, 32, shade).Rect(S - 2, 0, 2, 32, shade);
        canvas.Rect(4, 2, 56, 5, black).Rect(4, 2, 9, 8, black).Rect(51, 2, 9, 8, black);
        canvas.Disc(32, 18, 9, white).Disc(32, 18, 7, red).Disc(32, 18, 6, white);
        canvas.Rect(20, 17, 25, 2, line);
        return canvas.Quantise(Join(Ramp(red, 3, 0.86f, 1.1f), [shade, black, white, line]));
    }

    /// <summary>A deck's number, stencilled in yellow on a black board with a yellow edge: 3, 2 or 1.</summary>
    public static Canvas DeckThree() => Deck("abcdg");

    /// <inheritdoc cref="DeckThree"/>
    public static Canvas DeckTwo() => Deck("abdeg");

    /// <inheritdoc cref="DeckThree"/>
    public static Canvas DeckOne() => Deck("bc");

    /// <summary>The way down to the pit: the same board, with an arrow pointing down.</summary>
    public static Canvas DeckDown()
    {
        Canvas canvas = Board(out Rgba yellow);
        canvas.Rect(13, 5, 6, 12, yellow);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(8 + i, 17 + i, 17 - 2 * i, 1, yellow);
        }

        return canvas.Quantise([C(0x121214), yellow]);
    }

    private static Canvas Board(out Rgba yellow)
    {
        yellow = C(0xD8B020);
        Canvas canvas = new Canvas(32, 32).Paint((_, _) => C(0x121214));
        return canvas.Rect(0, 0, 32, 2, yellow).Rect(0, 30, 32, 2, yellow).Rect(0, 0, 2, 32, yellow).Rect(30, 0, 2, 32, yellow);
    }

    private static Canvas Deck(string bars)
    {
        Canvas canvas = Board(out Rgba yellow);

        // One seven-bar figure with a break in each bar, as a stencil has.
        foreach (char bar in bars)
        {
            _ = bar switch
            {
                'a' => canvas.Rect(11, 5, 4, 3, yellow).Rect(17, 5, 4, 3, yellow),
                'b' => canvas.Rect(20, 6, 3, 4, yellow).Rect(20, 11, 3, 4, yellow),
                'c' => canvas.Rect(20, 17, 3, 4, yellow).Rect(20, 22, 3, 4, yellow),
                'd' => canvas.Rect(11, 24, 4, 3, yellow).Rect(17, 24, 4, 3, yellow),
                'e' => canvas.Rect(9, 17, 3, 4, yellow).Rect(9, 22, 3, 4, yellow),
                'f' => canvas.Rect(9, 6, 3, 4, yellow).Rect(9, 11, 3, 4, yellow),
                _ => canvas.Rect(11, 14, 4, 3, yellow).Rect(17, 14, 4, 3, yellow),
            };
        }

        return canvas.Quantise([C(0x121214), yellow]);
    }

    /// <summary>The pump room's board: a steel panel of round gauges over a row of red hand wheels.</summary>
    public static Canvas PumpGauges()
    {
        Rgba steel = C(0x4E5650), dark = C(0x20241F), lit = C(0x848C84), dial = C(0xD8D4C0), needle = C(0xC82818), wheel = C(0xA82018);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 3408, 0.07f));
        canvas.Rect(0, 0, S, 1, lit).Rect(0, 0, 1, S, lit).Rect(S - 1, 0, 1, S, dark).Rect(0, S - 1, S, 1, dark).Rect(0, 38, S, 1, dark);
        for (int i = 0; i < 3; i++)
        {
            int x = 12 + i * 20;
            canvas.Disc(x, 12, 8, dark).Disc(x, 12, 7, dial).Rect(x, 12 - 5 + i, 1, 5 - i, needle).Rect(x, 12, 2 + i, 1, needle);
            canvas.Disc(x, 28, 4, dark).Disc(x, 28, 3, dial);
            canvas.Disc(x, 50, 7, wheel).Disc(x, 50, 5, steel).Disc(x, 50, 2, wheel).Rect(x - 6, 50, 13, 1, wheel).Rect(x, 44, 1, 13, wheel);
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.84f, 1.12f), [dark, lit, dial, needle, wheel]));
    }
}
