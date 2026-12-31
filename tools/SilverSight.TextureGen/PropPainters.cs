using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>Things in rooms: doors, crates, drums, consoles and signs.</summary>
internal static class PropPainters
{
    private const int S = 64;

    /// <summary>A grey steel door: two sunk panels, a kick plate, a pull handle and a number plate.</summary>
    public static Canvas DoorMetal()
    {
        Rgba steel = C(0x7E8A94), light = C(0xA8B4BC), dark = C(0x4A545C), plate = C(0xC8B45A), handle = C(0x2C3034);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 22, 0.12f));
        canvas.Panel(0, 0, S, S, steel, light, dark);
        canvas.Paint((x, y) => x is > 0 and < S - 1 && y is > 0 and < S - 1 ? Worn(steel, x, y, S, 16, 22, 0.12f) : canvas[x, y]);
        canvas.Panel(8, 6, 48, 20, steel.Scaled(0.92f), dark, light);
        canvas.Panel(8, 30, 48, 18, steel.Scaled(0.92f), dark, light);
        canvas.Rect(2, 52, S - 4, 10, dark).Rect(2, 52, S - 4, 1, light);
        canvas.Rect(50, 26, 3, 9, handle).Rect(49, 26, 1, 9, light);
        canvas.Rect(14, 10, 14, 6, plate).Rect(16, 12, 10, 1, handle).Rect(16, 14, 6, 1, handle);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.58f, 1.33f), [plate, handle]));
    }

    /// <summary>A heavy blast door: thick plate, warning bands top and bottom, a centre seam and big bolts.</summary>
    public static Canvas DoorBlast()
    {
        Rgba plate = C(0x5A6258), light = C(0x8A9488), dark = C(0x2E342E), yellow = C(0xD2AA2A), black = C(0x222226);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(plate, x, y, S, 16, 23, 0.15f));
        foreach (int top in new[] { 2, S - 12 })
        {
            for (int y = top; y < top + 10; y++)
            {
                for (int x = 2; x < S - 2; x++)
                {
                    canvas[x, y] = (x + y) % 12 < 6 ? yellow : black;
                }
            }
        }

        canvas.Rect(31, 12, 1, S - 24, dark).Rect(32, 12, 1, S - 24, light);
        for (int y = 18; y < S - 14; y += 10)
        {
            foreach (int x in new[] { 6, 26, 37, 57 })
            {
                canvas.Rect(x, y, 2, 2, light);
                canvas[x + 1, y + 2] = dark;
                canvas[x + 2, y + 1] = dark;
            }
        }

        canvas.Rect(0, 0, S, 1, light).Rect(0, 0, 1, S, light).Rect(0, S - 1, S, 1, dark).Rect(S - 1, 0, 1, S, dark);
        return canvas.Quantise(Join(Ramp(plate, 5, 0.5f, 1.55f), [yellow, black]));
    }

    /// <summary>A cabin door: wood veneer with a round porthole and a brass push plate.</summary>
    public static Canvas DoorWood()
    {
        Rgba wood = C(0x8A5E34), dark = C(0x4E3018), brass = C(0xC4A050), glass = C(0x243C46), ring = C(0x9A9488);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, S, 2, 32, 24) * 0.7f + Noise.Stretched(x, y, S, 8, 64, 25) * 0.3f;
            return wood.Scaled(0.75f + grain * 0.5f);
        });
        canvas.Rect(0, 0, 2, S, dark).Rect(S - 2, 0, 2, S, dark).Rect(0, 0, S, 2, dark).Rect(0, S - 2, S, 2, dark);
        canvas.Disc(32f, 18f, 10f, ring).Disc(32f, 18f, 8f, glass).Disc(29f, 15f, 2f, glass.Scaled(2.2f));
        canvas.Rect(48, 32, 6, 12, brass).Rect(48, 32, 6, 1, brass.Scaled(1.25f)).Rect(48, 43, 6, 1, brass.Scaled(0.6f));
        return canvas.Quantise(Join(Ramp(wood, 5, 0.6f, 1.25f), Ramp(brass, 3, 0.6f, 1.25f), [glass, glass.Scaled(2.2f), ring]));
    }

    /// <summary>A wooden crate side: a frame, a diagonal brace and grainy planks.</summary>
    public static Canvas CrateWood()
    {
        Rgba plank = C(0xA87C46), frame = C(0x7A5630), gap = C(0x46301A), nail = C(0x2C2A28);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, S, 16, 2, 26);
            bool onFrame = x < 7 || y < 7 || x >= S - 7 || y >= S - 7;
            bool onBrace = Math.Abs(x - y) < 5;
            if (!onFrame && !onBrace && y % 13 == 6)
            {
                return gap;
            }

            return (onFrame || onBrace ? frame : plank).Scaled(0.8f + grain * 0.4f);
        });
        canvas.Rect(7, 7, S - 14, 1, gap).Rect(7, 7, 1, S - 14, gap);
        foreach ((int x, int y) in new[] { (3, 3), (S - 4, 3), (3, S - 4), (S - 4, S - 4) })
        {
            canvas[x, y] = nail;
        }

        return canvas.Quantise(Join(Ramp(plank, 4, 0.75f, 1.2f), Ramp(frame, 4, 0.75f, 1.2f), [gap, nail]));
    }

    /// <summary>An olive steel case: pressed ribs, two latches and a yellow stencil block.</summary>
    public static Canvas CrateMetal()
    {
        Rgba olive = C(0x5C6842), light = C(0x8A9666), dark = C(0x333C24), latch = C(0x9A9C96), stencil = C(0xC8B048);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(olive, x, y, S, 16, 27, 0.15f));
        for (int x = 8; x < S; x += 12)
        {
            canvas.Rect(x, 6, 1, S - 12, light).Rect(x + 1, 6, 2, S - 12, olive).Rect(x + 3, 6, 1, S - 12, dark);
        }

        canvas.Rect(0, 0, S, 2, light).Rect(0, 0, 2, S, light).Rect(0, S - 2, S, 2, dark).Rect(S - 2, 0, 2, S, dark);
        canvas.Rect(0, 20, S, 1, dark).Rect(0, 21, S, 1, light);
        foreach (int x in new[] { 14, 44 })
        {
            canvas.Rect(x, 16, 6, 9, latch).Rect(x, 16, 6, 1, latch.Scaled(1.3f)).Rect(x + 2, 19, 2, 3, dark);
        }

        canvas.Rect(22, 34, 20, 3, stencil).Rect(22, 40, 14, 3, stencil).Rect(22, 46, 18, 3, stencil);
        return canvas.Quantise(Join(Ramp(olive, 5, 0.55f, 1.5f), Ramp(latch, 2, 1f, 1.3f), [stencil]));
    }

    /// <summary>The side of a fuel drum: red-orange with two rolled hoops, a white band and dents.</summary>
    public static Canvas Drum()
    {
        Rgba red = C(0xA8432A), band = C(0xD8D4C4), dark = C(0x5A2416), mark = C(0x26262A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float dent = Noise.Cloud(x, y, S, 16, 28);
            return red.Scaled(0.8f + dent * 0.4f);
        });
        foreach (int y in new[] { 0, 20, 42 })
        {
            canvas.Rect(0, y, S, 1, red.Scaled(1.45f)).Rect(0, y + 1, S, 2, red.Scaled(1.15f)).Rect(0, y + 3, S, 1, dark);
        }

        canvas.Rect(0, 26, S, 12, band);
        for (int x = 4; x < S; x += 16)
        {
            // A plain flame mark of our own: a diamond with a notch.
            for (int i = 0; i < 5; i++)
            {
                canvas.Rect(x + 4 - i, 27 + i, i * 2 + 1, 1, mark);
                canvas.Rect(x + 4 - i, 36 - i, i * 2 + 1, 1, mark);
            }

            canvas.Rect(x + 4, 30, 1, 4, band);
        }

        return canvas.Quantise(Join(Ramp(red, 5, 0.55f, 1.45f), [band, mark]));
    }

    /// <summary>A control desk: dark casing with a row of dials, banks of lamps and a small green screen.</summary>
    public static Canvas Console()
    {
        Rgba casing = C(0x3C424A), light = C(0x6A727C), dark = C(0x1E2226), green = C(0x4CD470), amber = C(0xE0A040), red = C(0xD04838), screen = C(0x12301C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(casing, x, y, S, 16, 29, 0.1f));
        canvas.Rect(0, 0, S, 1, light).Rect(0, 30, S, 1, dark).Rect(0, 31, S, 1, light);

        // Top half: three dials and a screen.
        for (int i = 0; i < 3; i++)
        {
            float cx = 8f + i * 12f;
            canvas.Disc(cx, 12f, 4.5f, dark).Disc(cx, 12f, 3.5f, C(0xC8C8B8));
            canvas.Rect((int)cx - 1 + i, 9 + i, 1, 3, red);
        }

        canvas.Panel(42, 5, 19, 15, screen, dark, light);
        for (int y = 7; y < 18; y += 2)
        {
            canvas.Rect(44, y, 6 + (int)(Noise.Hash(y, 0, 30) * 9f), 1, green);
        }

        // Bottom half: lamps in a grid, mostly dark, some lit.
        for (int y = 36; y < 60; y += 6)
        {
            for (int x = 5; x < S - 4; x += 6)
            {
                float pick = Noise.Hash(x, y, 31);
                Rgba lamp = pick < 0.45f ? dark : pick < 0.7f ? green : pick < 0.9f ? amber : red;
                canvas.Rect(x, y, 3, 3, lamp);
                canvas[x, y] = lamp == dark ? light : lamp.Scaled(1.3f);
            }
        }

        return canvas.Quantise(Join(Ramp(casing, 4, 0.5f, 1.75f), [green, green.Scaled(1.3f), amber, amber.Scaled(1.3f), red, red.Scaled(1.3f), screen, C(0xC8C8B8)]));
    }

    /// <summary>A warning sign of our own: a yellow diamond with a black edge and a struck bar.</summary>
    public static Canvas SignDanger()
    {
        Rgba yellow = C(0xE0B828), black = C(0x202024), back = C(0x8A8E92);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            int fromCentre = Math.Abs(x - 16) + Math.Abs(y - 16);
            if (fromCentre > 15)
            {
                return back;
            }

            if (fromCentre > 12)
            {
                return black;
            }

            bool bar = Math.Abs(x - 16) < 2 && y is >= 8 and < 19;
            bool dot = Math.Abs(x - 16) < 2 && y is >= 21 and < 24;
            return bar || dot ? black : yellow;
        }).Quantise([yellow, black, back]);
    }

    /// <summary>The same sign for a way out on the left.</summary>
    public static Canvas SignExitLeft()
    {
        Canvas right = SignExit();
        return new Canvas(right.Width, right.Height).Paint((x, y) => right[right.Width - 1 - x, y]);
    }

    /// <summary>A way-out sign of our own: a white arrow to the right and a doorway, on green.</summary>
    public static Canvas SignExit()
    {
        Rgba green = C(0x1E8C4E), white = C(0xECECE0), edge = C(0x125A32);
        // Square, like every texture that goes on a box, so it maps one to one onto a square sign.
        Canvas canvas = new Canvas(32, 32, green);
        canvas.Rect(0, 0, 32, 2, edge).Rect(0, 30, 32, 2, edge).Rect(0, 0, 2, 32, edge).Rect(30, 0, 2, 32, edge);
        canvas.Rect(4, 14, 9, 4, white);
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(13 + i, 10 + i, 1, 12 - i * 2, white);
        }

        canvas.Rect(21, 7, 8, 18, white).Rect(23, 9, 4, 16, green).Rect(25, 16, 1, 2, white);
        return canvas.Quantise([green, white, edge]);
    }
}
