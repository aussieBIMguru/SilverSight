using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// The tunnels of SUBWAY (R46): its trains, its tiled stations, and the dark they run out of. The city, its
/// lines and its signs are our own: no real railway's colours, letters or maps.
/// </summary>
internal static class SubwayPainters
{
    private const int S = 64;

    /// <summary>A car's side from roof to wheels, once from top to bottom: brushed steel, a teal band, doors. Tiles across.</summary>
    public static Canvas SubwayCar()
    {
        Rgba steel = C(0x8E9498), roof = C(0x24262A), band = C(0x1F6E6A), dark = C(0x141518), seam = C(0x5A6064);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 6)
            {
                return roof;
            }

            if (y >= 55)
            {
                return x % 32 is >= 6 and < 16 ? dark.Scaled(2f) : dark;
            }

            Rgba skin = Worn(steel.Scaled(y % 4 == 0 ? 0.88f : 1f), x, y, S, 16, 4601, 0.08f);
            return x % 32 == 0 ? seam : y is >= 39 and < 44 ? band : skin;
        });

        // One pair of doors to a repeat, its two leaves meeting in the middle.
        canvas.Rect(23, 9, 1, 46, seam).Rect(32, 9, 1, 46, dark).Rect(41, 9, 1, 46, seam);
        return canvas.Quantise(Join(Ramp(steel, 6, 0.7f, 1.15f), [roof, band, dark, dark.Scaled(2f), seam]));
    }

    /// <summary>The lit band of a car's windows, once from top to bottom: warm light, straps, a few heads. Tiles across.</summary>
    public static Canvas SubwayWindows()
    {
        Rgba light = C(0xF2E6B8), frame = C(0x2A2C30), head = C(0x4A4438), pole = C(0xC8B888);
        Canvas canvas = new Canvas(S, 32).Paint((x, y) => x % 16 is 0 or 15 || y is < 3 or > 28 ? frame : light.Scaled(0.86f + 0.14f * (1f - y / 32f)));
        foreach (int x in (ReadOnlySpan<int>)[7, 40, 55])
        {
            // A round head on a neck, and shoulders that slope away from it, from the seat back up.
            canvas.Rect(x - 1, 11, 3, 1, head).Rect(x - 2, 12, 5, 5, head).Rect(x - 1, 17, 3, 2, head);
            canvas.Rect(x - 3, 19, 7, 1, head).Rect(x - 4, 20, 9, 1, head).Rect(x - 5, 21, 11, 8, head);
        }

        // One of them has a newspaper up.
        canvas.Rect(35, 18, 11, 8, pole).Rect(40, 18, 1, 8, frame).Rect(36, 20, 3, 1, frame).Rect(42, 20, 3, 1, frame).Rect(42, 22, 3, 1, frame);

        canvas.Rect(24, 3, 1, 26, pole);
        return canvas.Quantise(Join(Ramp(light, 4, 0.84f, 1f), [frame, head, pole]));
    }

    /// <summary>The front of a train: a flat steel face, a black window, a teal band and a dark door down the middle.</summary>
    public static Canvas SubwayFront()
    {
        Rgba steel = C(0x9AA0A4), roof = C(0x24262A), band = C(0x1F6E6A), dark = C(0x0C0D10), glass = C(0x1C2830), shine = C(0x4A6470);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y < 6 ? roof : y >= 55 ? dark : Worn(steel, x, y, S, 16, 4602, 0.08f));
        canvas.Rect(5, 12, 20, 18, glass).Rect(39, 12, 20, 18, glass).Rect(27, 9, 10, 46, steel.Scaled(0.7f)).Rect(29, 12, 6, 16, glass);
        canvas.Rect(0, 39, 26, 5, band).Rect(38, 39, 26, 5, band).Rect(0, 30, 26, 1, roof).Rect(38, 30, 26, 1, roof);
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(8 + i, 26 - i * 2, 2, 2, shine).Rect(42 + i, 26 - i * 2, 2, 2, shine);
        }

        return canvas.Quantise(Join(Ramp(steel, 5, 0.7f, 1.12f), [roof, band, dark, glass, shine]));
    }

    /// <summary>Where a tunnel goes on out of sight: all but black, a ring of brick just showing. Tiles both ways.</summary>
    public static Canvas TunnelDark()
    {
        Rgba black = C(0x050506), brick = C(0x0E0D0E);
        return new Canvas(S, S).Paint((x, y) => y % 8 == 0 || (x + y / 8 * 8) % 16 == 0 ? black : Noise.Hash((x + y / 8 * 8) / 16, y / 8, 4603) > 0.5f ? brick : black).Quantise([black, brick]);
    }

    /// <summary>A tunnel's wall: brick gone black with a century of soot, a cable run along it. Tiles both ways.</summary>
    public static Canvas TunnelBrick()
    {
        Rgba brick = C(0x4A3C34), mortar = C(0x2A2420), cable = C(0x121214), clip = C(0x54565A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, along = (x + row % 2 * 8) % S;
            return y % 8 == 0 || along % 16 == 0 ? mortar : Worn(brick.Scaled(0.8f + 0.4f * Noise.Hash(along / 16, row, 4604)), x, y, S, 16, 4605, 0.18f);
        });
        canvas.Rect(0, 18, S, 2, cable).Rect(0, 22, S, 3, cable).Rect(30, 16, 3, 11, clip);
        return canvas.Quantise(Join(Ramp(brick, 7, 0.6f, 1.3f), [mortar, cable, clip]));
    }

    /// <summary>A rail that carries the current, under its pale wooden guard: yellow, so it can be seen in time. Tiles across.</summary>
    public static Canvas LiveRail()
    {
        Rgba board = C(0xC8A83A), steel = C(0x8A8478), dark = C(0x2A2418), red = C(0xA82A1C);
        Canvas canvas = new Canvas(S, 32).Paint((x, y) => y < 12 ? Worn(board, x, y, S, 8, 4606, 0.12f) : y < 16 ? dark : Worn(steel, x, y, S, 8, 4607, 0.14f));
        for (int i = 0; i < 4; i++)
        {
            canvas.Rect(26 + i * 2, 1 + i * 2, 6, 2, red);
        }

        return canvas.Quantise(Join(Ramp(board, 4, 0.8f, 1.15f), Ramp(steel, 4, 0.8f, 1.15f), [dark, red]));
    }

    /// <summary>The way up a shaft from below: iron bars bent aside from a black hole.</summary>
    public static Canvas VentOpen()
    {
        Rgba frame = C(0x5A5650), rust = C(0x7A4A2A), black = C(0x030304), bar = C(0x3A3834);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 6 || y < 6 || x > 57 || y > 57 ? Worn(frame, x, y, S, 8, 4608, 0.2f) : black);
        foreach (int x in (ReadOnlySpan<int>)[12, 49])
        {
            canvas.Rect(x, 6, 3, 52, bar);
        }

        canvas.Rect(6, 6, 18, 3, bar).Rect(6, 55, 14, 3, rust).Rect(44, 6, 14, 3, rust);
        return canvas.Quantise(Join(Ramp(frame, 4, 0.75f, 1.2f), [rust, black, bar]));
    }
}
