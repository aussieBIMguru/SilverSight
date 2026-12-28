using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// What UNDERWORKS needed that nothing else had (R50): a shelter being built by people who mean to be the only ones in
/// it, Sparrow's mask, and a bag. All our own.
/// </summary>
internal static class UnderworksPainters
{
    private const int S = 64;

    /// <summary>The mask from the front: a plain grey shell, one dark visor straight across it, a seam down the chin and no mouth.</summary>
    public static Canvas Mask()
    {
        Rgba shell = C(0x8A929C), visor = C(0x0E1218), shine = C(0x4C6A86), seam = C(0x4A5058);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Shell(x, y).Scaled(MathF.Abs(x - 15.5f) > 10f ? 0.8f : y < 8 ? 1.12f : 1f));
        canvas.Rect(4, 12, 24, 1, seam).Rect(4, 13, 24, 5, visor).Rect(4, 18, 24, 1, shell.Scaled(1.2f)).Rect(7, 14, 7, 1, shine).Rect(19, 14, 3, 1, shine);
        canvas.Rect(15, 22, 1, 8, seam).Rect(9, 24, 1, 4, seam).Rect(22, 24, 1, 4, seam);
        return canvas.Quantise(Join(Ramp(shell, 5, 0.72f, 1.22f), [visor, shine, seam]));
    }

    /// <summary>The same grey shell, for what stands out from it.</summary>
    public static Canvas MaskPlain() => new Canvas(32, 32).Paint(Shell).Quantise(Ramp(C(0x8A929C), 4, 0.85f, 1.15f));

    /// <summary>The front of Sparrow's coat: slate, buttoned over to one side, a high collar, a belt and no badge.</summary>
    public static Canvas Coat()
    {
        Rgba cloth = C(0x3C4654), seam = C(0x1C222A), lit = C(0x5C6878), button = C(0x98A0A8), belt = C(0x16181C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Woven(cloth, x, y, 5001));
        canvas.Rect(20, 0, 24, 9, cloth.Scaled(1.25f)).Rect(20, 9, 24, 1, seam).Rect(31, 0, 2, 9, seam);
        canvas.Rect(38, 9, 1, S - 9, seam).Rect(39, 9, 1, S - 9, lit);
        for (int y = 15; y < 46; y += 9)
        {
            canvas.Rect(42, y, 3, 3, button).Rect(42, y + 3, 3, 1, seam);
        }

        canvas.Rect(0, 49, S, 6, belt).Rect(28, 48, 9, 8, button).Rect(30, 50, 5, 4, belt);
        return canvas.Quantise(Join(Ramp(cloth, 4, 0.8f, 1.25f), [seam, lit, button, belt]));
    }

    /// <summary>Slate cloth. Tiles both ways.</summary>
    public static Canvas Slate() => new Canvas(S, S).Paint((x, y) => Woven(C(0x3C4654), x, y, 5003)).Quantise(Ramp(C(0x3C4654), 4, 0.8f, 1.2f));

    /// <summary>A coarse sack, in folds. Tiles both ways.</summary>
    public static Canvas Sack()
    {
        Rgba jute = C(0x9A8258), gap = C(0x5C4A2E);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float fold = 0.86f + 0.24f * Noise.Stretched(x, y, 32, 4, 16, 5005);
            return x % 3 == 0 && y % 3 == 0 ? gap : jute.Scaled(fold * ((x + y) % 2 == 0 ? 1.06f : 0.94f));
        }).Quantise(Join(Ramp(jute, 5, 0.75f, 1.18f), [gap]));
    }

    /// <summary>
    /// A shelter's wall: pale painted concrete, darker below the waist, with a line between in the Meridian's blue.
    /// Tiles along; a repeat is the height of the room, near enough.
    /// </summary>
    public static Canvas ShelterWall()
    {
        Rgba pale = C(0xB2B6A6), low = C(0x7A8878), line = C(0x24407A), joint = C(0x5C6458);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float drip = Noise.Stretched(x, y, S, 2, 32, 5007);
            return y is 36 or 37 ? line : x == 0 ? joint : Worn(y < 36 ? pale : low, x, y, S, 16, 5008, 0.1f).Scaled(drip > 0.82f ? 0.88f : 1f);
        }).Quantise(Join(Ramp(pale, 4, 0.82f, 1.08f), Ramp(low, 4, 0.82f, 1.1f), [line, joint]));
    }

    /// <summary>
    /// The caves' wall: pale limestone in long level beds that sag and swell, dark in the partings, water-stained in streaks.
    /// Pale on purpose: men in black hang in front of it, and on the first act's basalt nobody could see them. Tiles both ways.
    /// </summary>
    public static Canvas Limestone()
    {
        Rgba stone = C(0x8E8878), pale = C(0xA8A28E), shade = C(0x6A665C), parting = C(0x3E3C38), stain = C(0x7C6648);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Four beds to a repeat, their edges moved up and down by a cloud as wide as the tile; a joint here and there down through one.
            float sag = (Noise.Cloud(x, y, S, 32, 5021) - 0.5f) * 16f + (Noise.Cloud(x, y, S, 8, 5022) - 0.5f) * 5f;
            float bed = ((y + sag) % 16f + 16f) % 16f;
            if (bed < 1.4f || MathF.Abs(Noise.Cloud(x, y, S, 16, 5023) - 0.36f) < 0.009f)
            {
                return parting;
            }

            float face = Noise.Cloud(x, y, S, 8, 5024) * 0.6f + Noise.Cloud(x, y, S, 4, 5025) * 0.4f;
            bool run = Noise.Stretched(x, y, S, 4, 32, 5026) > 0.76f;
            return bed < 3.6f ? pale : bed > 13.4f || face < 0.38f ? shade : run ? stain : face > 0.62f ? pale : stone;
        }).Quantise([stone, pale, shade, parting, stain]);
    }

    /// <summary>The caves' floor: the same stone, trodden, with grit in the hollows. Tiles both ways.</summary>
    public static Canvas LimestoneFloor()
    {
        Rgba stone = C(0x7A7466), pale = C(0x8E8876), grit = C(0x5E5A50), hollow = C(0x4A4842);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float low = Noise.Cloud(x, y, S, 16, 5031), grain = Noise.Cloud(x, y, S, 4, 5032);
            return low < 0.3f ? (grain > 0.55f ? grit : hollow) : low < 0.42f ? grit : grain > 0.66f ? pale : grain < 0.3f ? grit : stone;
        }).Quantise([stone, pale, grit, hollow]);
    }

    /// <summary>A shelter's floor: grey sheet laid in two shades of square. Tiles both ways.</summary>
    public static Canvas ShelterFloor()
    {
        Rgba one = C(0x687068), two = C(0x565E58), joint = C(0x363C38);
        return new Canvas(S, S).Paint((x, y) => x % 32 == 0 || y % 32 == 0 ? joint : Worn((x / 32 + y / 32) % 2 == 0 ? one : two, x, y, S, 8, 5009, 0.12f))
            .Quantise(Join(Ramp(one, 4, 0.85f, 1.12f), Ramp(two, 3, 0.85f, 1.1f), [joint]));
    }

    /// <summary>
    /// The Meridian's mark as they paint it for themselves: a thin circle cut from top to bottom by one leaning line, as it
    /// is scratched everywhere else, in brass on near-black. Never a level bar across a ring: that is somebody else's sign.
    /// </summary>
    public static Canvas Symbol()
    {
        Rgba ground = C(0x1E2624), mark = C(0xC8A45A), edge = C(0x58604C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = x - 31.5f, dy = y - 31.5f, away = MathF.Sqrt(dx * dx + dy * dy);
            bool ring = away is > 18.5f and < 21.5f, line = MathF.Abs(dy) < 26f && MathF.Abs(dx + dy * 0.24f) < 1.6f;
            return ring || line ? mark : x is 0 or S - 1 || y is 0 or S - 1 ? edge : ground;
        }).Quantise([ground, mark, edge]);
    }

    /// <summary>Green leaves in rows under a lamp, for the growing room: what grows on a rack. Tiles along.</summary>
    public static Canvas Seedlings()
    {
        Rgba leaf = C(0x4E8A3A), pale = C(0x86BE58), deep = C(0x274E24), tray = C(0xC8CCC4), soil = C(0x3A2C20);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y % 32, plant = x / 8;
            float tall = 9f + 12f * Noise.Hash(plant, y / 32, 5011), across = MathF.Abs(x % 8 - 3.5f);
            return row > 28 ? tray : row > 25 ? soil : 26 - row < tall && across < 1f + (26 - row) % 6 * 0.6f ? (x + y) % 3 == 0 ? pale : leaf : 26 - row < tall + 2f ? deep : Rgba.Clear;
        }).Quantise([leaf, pale, deep, tray, soil]);
    }

    /// <summary>A poster for people who have paid to be underground: a family of circles at a table, a sun that is a lamp, and one word.</summary>
    public static Canvas PosterHaven()
    {
        Rgba paper = C(0xDCD4BC), blue = C(0x24407A), sun = C(0xE0A030), red = C(0xA84030), dark = C(0x2A2E38);
        Canvas canvas = new(S, S, paper);
        canvas.Rect(0, 0, S, 2, blue).Rect(0, S - 2, S, 2, blue).Rect(0, 0, 2, S, blue).Rect(S - 2, 0, 2, S, blue);
        canvas.Disc(32f, 14f, 8f, sun).Rect(10, 36, 44, 3, dark).Rect(14, 39, 2, 8, dark).Rect(48, 39, 2, 8, dark);
        canvas.Disc(18f, 26f, 4f, blue).Rect(14, 30, 8, 6, blue).Disc(32f, 27f, 4f, red).Rect(28, 31, 8, 5, red).Disc(46f, 28f, 3f, blue).Rect(43, 31, 6, 5, blue);
        Letters(canvas, "HAVEN", 11, 50, blue, 2);
        return canvas.Quantise([paper, blue, sun, red, dark]);
    }

    /// <summary>What was on the server, pinned up: an airport from above, an airliner, and a line from one to nowhere.</summary>
    public static Canvas PlansAirport()
    {
        Rgba paper = C(0x24447C), line = C(0xB8CCE4), faint = C(0x5474A8), red = C(0xD8503C);
        Canvas canvas = new(S, S, paper);
        for (int i = 0; i < S; i += 8)
        {
            canvas.Rect(i, 0, 1, S, paper.Scaled(1.18f)).Rect(0, i, S, 1, paper.Scaled(1.18f));
        }

        // Two runways that cross, a terminal with three piers.
        for (int i = 0; i < 46; i++)
        {
            canvas.Rect(6 + i, 52 - i / 3, 1, 3, faint).Rect(14 + i / 4, 12 + i, 3, 1, faint);
        }

        canvas.Rect(34, 38, 18, 4, line).Rect(36, 42, 2, 6, line).Rect(42, 42, 2, 6, line).Rect(48, 42, 2, 6, line);

        // The airliner, from above, and where it goes.
        canvas.Rect(39, 8, 3, 18, line).Rect(30, 15, 21, 3, line).Rect(36, 24, 9, 2, line);
        for (int i = 0; i < 9; i += 2)
        {
            canvas.Rect(44 + i, 12 - i, 1, 1, red);
        }

        canvas.Disc(40f, 17f, 3f, red).Disc(40f, 17f, 1.8f, paper);
        return canvas.Quantise([paper, paper.Scaled(1.18f), line, faint, red]);
    }

    /// <summary>The front of a radio relay: a grey cabinet, two dials, a row of valves and a red lamp.</summary>
    public static Canvas Relay()
    {
        Rgba grey = C(0x59626A), lit = C(0x868F98), dark = C(0x1A1E22), dial = C(0xD8D0B0), red = C(0xE03828), amber = C(0xE8A840);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(grey, x, y, S, 16, 5013, 0.08f));
        canvas.Panel(4, 4, 56, 56, grey, lit, dark).Panel(8, 8, 22, 18, dark, dark, lit).Panel(34, 8, 22, 18, dark, dark, lit);
        canvas.Disc(19f, 17f, 7f, dial).Disc(45f, 17f, 7f, dial).Rect(19, 11, 1, 6, dark).Rect(45, 17, 5, 1, dark);
        for (int x = 10; x < 54; x += 9)
        {
            canvas.Rect(x, 32, 5, 9, amber).Rect(x, 41, 5, 2, dark);
        }

        canvas.Rect(8, 48, 32, 2, dark).Rect(8, 52, 32, 2, dark).Disc(50f, 51f, 4f, red);
        return canvas.Quantise(Join(Ramp(grey, 3, 0.9f, 1.1f), [lit, dark, dial, red, amber]));
    }

    private static Rgba Shell(int x, int y) => Worn(C(0x8A929C), x, y, 32, 8, 5015, 0.07f);

    private static Rgba Woven(Rgba cloth, int x, int y, int seed) => cloth.Scaled((((x + y) & 1) == 0 ? 1.07f : 0.93f) * (0.92f + 0.16f * Noise.Cloud(x, y, S, 16, seed)));

    // A few letters, three dots by five, at a size: enough for the one word there is.
    private static void Letters(Canvas canvas, string word, int left, int top, Rgba colour, int size)
    {
        foreach (char letter in word)
        {
            string dots = letter switch
            {
                'H' => "101101111101101",
                'A' => "010101111101101",
                'V' => "101101101101010",
                'E' => "111100110100111",
                _ => "101111111111101",
            };
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] == '1')
                {
                    canvas.Rect(left + i % 3 * size, top + i / 3 * size, size, size, colour);
                }
            }

            left += 4 * size + 1;
        }
    }
}
