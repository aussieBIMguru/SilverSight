using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A missile silo under a volcano (COUNTDOWN): the silo's ribbed wall, the dark below a gantry, the
/// missile's skin and nose, gantry grating, the flame trench, the launch desks and their clock, the
/// computer hall's tape drives, the fuel tanks, a hazard door, and a hat on a hook. All original designs.
/// </summary>
internal static class SiloPainters
{
    private const int S = 64;

    /// <summary>The silo's wall: grey concrete in cast lifts, a steel rib every repeat, a yellow and black band low down.</summary>
    public static Canvas SiloWall()
    {
        Rgba concrete = C(0x5A5C5E), joint = C(0x3A3C3E), rib = C(0x2C3036), ribLit = C(0x70767E), yellow = C(0xC8A018), black = C(0x16161A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(concrete, x, y, S, 16, 3101, 0.1f));
        canvas.Rect(0, 20, S, 1, joint).Rect(0, 42, S, 1, joint).Rect(0, 0, 4, S, rib).Rect(4, 0, 1, S, ribLit);
        for (int x = 5; x < S; x++)
        {
            for (int y = 52; y < 58; y++)
            {
                canvas[x, y] = (x + y) / 6 % 2 == 0 ? yellow : black;
            }
        }

        return canvas.Quantise(Join(Ramp(concrete, 5, 0.8f, 1.14f), [joint, rib, ribLit, yellow, black]));
    }

    /// <summary>Nothing at all: every pixel a hole. For a floor or a ceiling that is not there, so what is beyond it is seen.</summary>
    public static Canvas Clear() => new(16, 16, Rgba.Clear);

    /// <summary>What is under a gantry and over it: the dark of the silo, with nothing in it to see.</summary>
    public static Canvas SiloVoid()
    {
        Rgba dark = C(0x060608), less = C(0x0A0A0E);
        return new Canvas(S, S).Paint((x, y) => Noise.Cloud(x, y, S, 16, 3102) > 0.6f ? less : dark).Quantise([dark, less]);
    }

    /// <summary>The missile's skin: white plate in riveted courses, with a black roll mark that comes round once a repeat.</summary>
    public static Canvas MissileSkin()
    {
        Rgba white = C(0xD8D8D0), seam = C(0x8A8A84), rivet = C(0xA8A8A0), black = C(0x18181C), red = C(0xA82018);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(white, x, y, S, 16, 3103, 0.05f));
        canvas.Rect(0, 0, S, 1, seam).Rect(0, 32, S, 1, seam).Rect(0, 0, 1, S, seam).Rect(32, 0, 1, 32, seam).Rect(16, 32, 1, 32, seam);
        for (int x = 4; x < S; x += 8)
        {
            canvas[x, 2] = rivet;
            canvas[x, 34] = rivet;
        }

        canvas.Rect(34, 4, 28, 24, black).Rect(0, 58, S, 3, red);
        return canvas.Quantise(Join(Ramp(white, 4, 0.9f, 1.06f), [seam, rivet, black, red]));
    }

    /// <summary>The missile's nose: red-orange, with a black band and a ring of bolts.</summary>
    public static Canvas MissileNose()
    {
        Rgba red = C(0xB83818), dark = C(0x7A2410), black = C(0x18181C), bolt = C(0xD0C8B8);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(red, x, y, S, 16, 3104, 0.08f));
        canvas.Rect(0, 52, S, 6, black).Rect(0, 0, 1, S, dark).Rect(32, 0, 1, S, dark);
        for (int x = 4; x < S; x += 8)
        {
            canvas[x, 48] = bolt;
        }

        return canvas.Quantise(Join(Ramp(red, 4, 0.82f, 1.12f), [dark, black, bolt]));
    }

    /// <summary>A gantry's deck: steel grating in a frame, a yellow edge on two sides.</summary>
    public static Canvas GantryGrate()
    {
        Rgba steel = C(0x4A5058), gap = C(0x14161A), frame = C(0x2E3238), yellow = C(0xB89418);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 4 == 0 || y % 8 == 0 ? Worn(steel, x, y, S, 8, 3105, 0.1f) : gap);
        canvas.Rect(0, 0, S, 2, frame).Rect(0, 0, 2, S, frame).Rect(0, 30, S, 2, frame).Rect(30, 0, 2, S, frame).Rect(0, 62, S, 2, yellow);
        return canvas.Quantise(Join(Ramp(steel, 4, 0.8f, 1.16f), [gap, frame, yellow]));
    }

    /// <summary>The flame trench's wall: concrete burnt black from the floor up, streaked where the fire has run.</summary>
    public static Canvas TrenchWall()
    {
        Rgba concrete = C(0x625C54), soot = C(0x1A1614), joint = C(0x3A3630);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float burnt = Math.Clamp((y - 14) / 40f + (Noise.Stretched(x, y, S, 4, 32, 3106) - 0.5f) * 0.7f, 0f, 1f);
            return Worn(concrete, x, y, S, 16, 3107, 0.1f).Mixed(soot, burnt);
        });
        canvas.Rect(0, 0, S, 1, joint).Rect(0, 0, 1, 30, joint);
        return canvas.Quantise(Join(Ramp(concrete, 5, 0.5f, 1.1f), [soot, joint]));
    }

    /// <summary>The flame trench's floor: scorched concrete with a steel drain down the middle of each slab.</summary>
    public static Canvas TrenchFloor()
    {
        Rgba concrete = C(0x3C3834), soot = C(0x141210), steel = C(0x4C5258), gap = C(0x0C0C0E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(concrete, x, y, S, 16, 3108, 0.14f).Mixed(soot, Noise.Cloud(x, y, S, 8, 3109) * 0.7f));
        for (int x = 0; x < S; x++)
        {
            for (int y = 28; y < 36; y++)
            {
                canvas[x, y] = x % 4 < 2 ? steel : gap;
            }
        }

        canvas.Rect(0, 0, S, 1, soot).Rect(0, 0, 1, S, soot);
        return canvas.Quantise(Join(Ramp(concrete, 5, 0.5f, 1.2f), [soot, steel, gap]));
    }

    /// <summary>A launch desk's face: grey steel with rows of lamps, amber, green and one red, and two round dials.</summary>
    public static Canvas LaunchDesk()
    {
        Rgba steel = C(0x565C60), dark = C(0x24282C), lit = C(0x8A9094), amber = C(0xE8A020), green = C(0x38C850), red = C(0xE83020), dial = C(0xD8D4C0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 3110, 0.05f));
        canvas.Panel(3, 3, 58, 30, dark, lit, C(0x101214)).Panel(3, 37, 58, 24, steel, lit, dark);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 9; column++)
            {
                int pick = (row * 5 + column * 3) % 7;
                canvas.Rect(7 + column * 6, 8 + row * 8, 3, 3, pick == 0 ? red : pick < 3 ? green : pick < 6 ? amber : C(0x403820));
            }
        }

        canvas.Disc(18, 49, 7, dial).Disc(46, 49, 7, dial).Rect(18, 44, 1, 6, dark).Rect(46, 49, 5, 1, dark);
        return canvas.Quantise(Join(Ramp(steel, 3, 0.9f, 1.1f), [dark, lit, amber, green, red, dial, C(0x403820), C(0x101214)]));
    }

    /// <summary>The count on the wall: a black board with tall red figures, a row of them, and a white rule under.</summary>
    public static Canvas LaunchClock()
    {
        Rgba board = C(0x0C0C0E), red = C(0xF02818), dim = C(0x4A1410), frame = C(0x3A3E44), white = C(0xC8C8C0);
        Canvas canvas = new Canvas(S, 32).Paint((_, _) => board);
        canvas.Rect(0, 0, S, 2, frame).Rect(0, 30, S, 2, frame).Rect(0, 0, 2, 32, frame).Rect(62, 0, 2, 32, frame);

        // Four seven-bar figures, a pair either side of two dots: bars lit to make 0 3 : 5 9.
        (int X, string Bars)[] figures = [(7, "abcdef"), (19, "abcdg"), (37, "acdfg"), (49, "abcdfg")];
        foreach ((int x, string bars) in figures)
        {
            foreach (char bar in "abcdefg")
            {
                Rgba ink = bars.Contains(bar) ? red : dim;
                _ = bar switch
                {
                    'a' => canvas.Rect(x + 1, 6, 6, 2, ink),
                    'b' => canvas.Rect(x + 7, 7, 2, 7, ink),
                    'c' => canvas.Rect(x + 7, 16, 2, 7, ink),
                    'd' => canvas.Rect(x + 1, 22, 6, 2, ink),
                    'e' => canvas.Rect(x - 1, 16, 2, 7, ink),
                    'f' => canvas.Rect(x - 1, 7, 2, 7, ink),
                    _ => canvas.Rect(x + 1, 14, 6, 2, ink),
                };
            }
        }

        canvas.Rect(31, 10, 2, 2, red).Rect(31, 18, 2, 2, red).Rect(6, 27, 52, 1, white);
        return canvas.Quantise([board, red, dim, frame, white]);
    }

    /// <summary>A tape drive's front, floor to head in one repeat: two reels behind glass over a panel of keys and lamps.</summary>
    public static Canvas TapeDrive()
    {
        Rgba cabinet = C(0x8A8E88), dark = C(0x2A2C30), glass = C(0x1C2630), reel = C(0xB8B4A8), hub = C(0x5A5C60), amber = C(0xE8A020), lit = C(0xAEB2AC);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(cabinet, x, y, S, 16, 3111, 0.04f));
        canvas.Rect(0, 0, 1, S, dark).Rect(S - 1, 0, 1, S, dark).Panel(5, 4, 54, 34, glass, dark, lit);
        canvas.Disc(20, 16, 9, reel).Disc(44, 16, 9, reel).Disc(20, 16, 3, hub).Disc(44, 16, 3, hub).Rect(20, 26, 24, 1, reel).Rect(28, 27, 8, 6, hub);
        canvas.Panel(5, 42, 54, 14, dark, lit, C(0x121416));
        for (int key = 0; key < 8; key++)
        {
            canvas.Rect(9 + key * 6, 46, 3, 3, key % 3 == 0 ? amber : lit);
        }

        canvas.Rect(0, 60, S, 4, dark);
        return canvas.Quantise(Join(Ramp(cabinet, 3, 0.92f, 1.08f), [dark, glass, reel, hub, amber, lit, C(0x121416)]));
    }

    /// <summary>A fuel tank's side: pale green steel in welded bands, a red diamond, a frost line near the foot.</summary>
    public static Canvas FuelTank()
    {
        Rgba paint = C(0x6E8A72), weld = C(0x4A5E4E), red = C(0xC82818), white = C(0xDCE4E0), dark = C(0x2A3230);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(paint, x, y, S, 16, 3112, 0.08f).Mixed(white, y > 50 ? (y - 50) / 20f : 0f));
        canvas.Rect(0, 0, S, 1, weld).Rect(0, 21, S, 1, weld).Rect(0, 42, S, 1, weld).Rect(0, 0, 1, S, dark);
        for (int i = 0; i < 7; i++)
        {
            canvas.Rect(32 - i, 26 + i, 2 * i + 1, 1, red).Rect(32 - i, 38 - i, 2 * i + 1, 1, red);
        }

        return canvas.Quantise(Join(Ramp(paint, 4, 0.82f, 1.14f), [weld, red, white, dark]));
    }

    /// <summary>A blast door in yellow and black: diagonal bars across a grey leaf, a wheel in the middle.</summary>
    public static Canvas HazardDoor()
    {
        Rgba steel = C(0x50565C), yellow = C(0xC8A018), black = C(0x16161A), lit = C(0x80868C), dark = C(0x26292E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 3113, 0.06f));
        for (int x = 0; x < S; x++)
        {
            for (int y = 0; y < 10; y++)
            {
                canvas[x, y] = (x + y) / 7 % 2 == 0 ? yellow : black;
                canvas[x, S - 1 - y] = (x + y) / 7 % 2 == 0 ? yellow : black;
            }
        }

        canvas.Rect(0, 0, 2, S, dark).Rect(S - 2, 0, 2, S, dark).Disc(32, 32, 9, dark).Disc(32, 32, 7, lit).Disc(32, 32, 3, dark);
        return canvas.Quantise(Join(Ramp(steel, 3, 0.9f, 1.1f), [yellow, black, lit, dark]));
    }

    /// <summary>A hat on a hook: a grey felt hat with a dark band, hung on a brass peg. Everything else is a hole.</summary>
    public static Canvas HatOnHook()
    {
        Rgba felt = C(0x7A7670), shade = C(0x56524E), band = C(0x1E1C1C), brass = C(0xB8922C);
        Canvas canvas = new(32, 32, Rgba.Clear);
        canvas.Rect(14, 2, 4, 3, brass).Rect(15, 5, 2, 4, brass);
        canvas.Rect(9, 8, 14, 9, felt).Rect(10, 7, 12, 1, felt).Rect(9, 14, 14, 3, band).Rect(9, 8, 2, 6, shade);
        canvas.Rect(3, 17, 26, 3, felt).Rect(3, 19, 26, 1, shade).Rect(5, 20, 22, 1, shade);
        return canvas.Quantise([felt, shade, band, brass]);
    }
}
