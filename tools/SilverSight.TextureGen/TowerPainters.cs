using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A city office tower at night (TOWER): curtain glazing, oak panelling, office plaster and carpet, a
/// marble hall, a dealing room's price board, a lift's doors, and the street outside. All original designs.
/// </summary>
internal static class TowerPainters
{
    private const int S = 64;

    /// <summary>
    /// One bay of curtain glazing, floor to ceiling: thin steel mullions at the sides, a transom a third
    /// of the way up, and clear glass with a faint streak of reflection. It repeats across.
    /// </summary>
    public static Canvas GlassWall()
    {
        Rgba steel = C(0x3A3E46), lit = C(0x646A74), glint = C(0x7C8C9C);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(0, 0, 2, S, steel).Rect(S - 2, 0, 2, S, steel).Rect(0, 0, S, 2, steel).Rect(0, S - 3, S, 3, steel);
        canvas.Rect(0, 42, S, 2, steel).Rect(2, 2, 1, S - 5, lit).Rect(2, 44, S - 4, 1, lit);
        for (int i = 0; i < 14; i++)
        {
            canvas[12 + i, 30 - i] = glint;
            canvas[44 + i / 2, 24 - i] = glint;
        }

        return canvas.Quantise([steel, lit, glint]);
    }

    /// <summary>
    /// Oak panelling from skirting to cornice in one repeat, two panels across: a tall field over a dado
    /// rail and a short one under it, each with a raised moulding.
    /// </summary>
    public static Canvas WallPanelled()
    {
        Rgba oak = C(0x4E3420), dark = C(0x2A1A0E), lit = C(0x6E4C2E), rail = C(0x38240F);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(oak, x, y, S, 8, 701, 0.08f).Scaled(0.94f + 0.12f * Noise.Stretched(x, y, S, 2, 32, 702)));
        canvas.Rect(0, 0, S, 3, rail).Rect(0, 3, S, 1, lit).Rect(0, 40, S, 3, rail).Rect(0, 43, S, 1, dark).Rect(0, S - 5, S, 5, dark).Rect(0, S - 6, S, 1, lit);
        for (int column = 0; column < 2; column++)
        {
            int px = column * 32;
            canvas.Rect(px, 0, 1, S, dark).Rect(px + 31, 0, 1, S, dark);
            canvas.Rect(px + 5, 8, 22, 1, dark).Rect(px + 5, 35, 22, 1, lit).Rect(px + 5, 8, 1, 28, dark).Rect(px + 26, 8, 1, 28, lit);
            canvas.Rect(px + 5, 47, 22, 1, dark).Rect(px + 5, 55, 22, 1, lit).Rect(px + 5, 47, 1, 9, dark).Rect(px + 26, 47, 1, 9, lit);
        }

        return canvas.Quantise(Join(Ramp(oak, 5, 0.7f, 1.25f), [dark, lit, rail]));
    }

    /// <summary>An office wall, floor to ceiling in one repeat: pale plaster in panels, a picture rail, a dark skirting.</summary>
    public static Canvas WallOffice()
    {
        Rgba plaster = C(0x9A9A92), joint = C(0x7C7C76), skirting = C(0x34363A), rail = C(0x6A6A66);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(plaster, x, y, S, 16, 703, 0.04f));
        canvas.Rect(0, 0, S, 2, rail).Rect(0, 10, S, 1, joint).Rect(0, S - 6, S, 6, skirting).Rect(0, S - 7, S, 1, joint);
        canvas.Rect(0, 0, 1, S - 6, joint).Rect(32, 0, 1, S - 6, joint);
        return canvas.Quantise(Join(Ramp(plaster, 3, 0.93f, 1.06f), [joint, skirting, rail]));
    }

    /// <summary>Office carpet: hard grey-blue loop pile in a small square tile.</summary>
    public static Canvas CarpetGrey()
    {
        Rgba pile = C(0x3C4450), seam = C(0x2C323C);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y % 32 == 0 ? seam : Worn(pile, x, y, S, 2, 704, 0.12f)).Quantise(Join(Ramp(pile, 4, 0.82f, 1.16f), [seam]));
    }

    /// <summary>A hall's wall in pale marble: big slabs with thin joints and a grey vein through each.</summary>
    public static Canvas MarbleWall()
    {
        Rgba stone = C(0xB8B2A2), vein = C(0xA29C8E), joint = C(0x7E7A70);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return joint;
            }

            float cloud = Noise.Cloud(x, y, S, 8, 705) * 0.5f + Noise.Stretched(x, y, S, 32, 4, 706) * 0.5f;
            return MathF.Abs(cloud - 0.5f) < 0.012f ? vein : Worn(stone, x, y, S, 16, 707, 0.05f);
        }).Quantise(Join(Ramp(stone, 4, 0.9f, 1.08f), [vein, joint]));
    }

    /// <summary>
    /// A dealing room's price board: black, with rows of small amber and green figures and a red one here
    /// and there, in ruled columns.
    /// </summary>
    public static Canvas TickerBoard()
    {
        Rgba board = C(0x0C0E10), rule = C(0x1E2226), amber = C(0xE0A030), green = C(0x40C060), red = C(0xD04030);
        Canvas canvas = new(S, S, board);
        for (int row = 0; row < 8; row++)
        {
            canvas.Rect(0, row * 8, S, 1, rule);
            for (int column = 0; column < 4; column++)
            {
                int px = column * 16, py = row * 8;
                canvas.Rect(px, py, 1, 8, rule);
                float pick = Noise.Hash(column, row, 708);
                Rgba ink = pick > 0.85f ? red : pick > 0.45f ? amber : green;
                for (int digit = 0; digit < 4; digit++)
                {
                    if (Noise.Hash(column * 4 + digit, row, 709) > 0.2f)
                    {
                        canvas.Rect(px + 3 + digit * 3, py + 3, 2, 3, ink);
                    }
                }
            }
        }

        return canvas.Quantise([board, rule, amber, green, red]);
    }

    /// <summary>A lift's doors: two leaves of brushed steel with a dark seam between and a kick plate.</summary>
    public static Canvas LiftDoor()
    {
        Rgba steel = C(0x7A8088), seam = C(0x1C1E22), kick = C(0x4C5058), shine = C(0xA4AAB2);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => steel.Scaled(0.92f + 0.16f * Noise.Stretched(x, y, S, 1, 32, 710)));
        canvas.Rect(31, 0, 2, S, seam).Rect(0, 0, 2, S, seam).Rect(S - 2, 0, 2, S, seam).Rect(0, 0, S, 2, seam);
        canvas.Rect(2, S - 8, S - 4, 8, kick).Rect(10, 4, 1, S - 14, shine).Rect(42, 4, 1, S - 14, shine).Rect(31, S - 8, 2, 8, seam);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.85f, 1.15f), [seam, kick, shine]));
    }

    /// <summary>A city street at night: black asphalt, wet in patches, with grit in it.</summary>
    public static Canvas Asphalt()
    {
        Rgba tar = C(0x1E2024), grit = C(0x3A3C40), wet = C(0x2C3440);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float pool = Noise.Cloud(x, y, S, 16, 711);
            return Noise.Grain(x, y, S, 712) > 0.93f ? grit : pool > 0.62f ? wet : Worn(tar, x, y, S, 4, 713, 0.1f);
        }).Quantise(Join(Ramp(tar, 4, 0.85f, 1.15f), [grit, wet]));
    }

    /// <summary>A car's paint: a dark colour with a line of street light along it and a sill shadow. Repeats across.</summary>
    public static Canvas CarPaint()
    {
        Rgba paint = C(0x1E2C3E), shine = C(0x5A7088), shade = C(0x0E141C), trim = C(0x8C9098);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => paint.Scaled(1.1f - 0.3f * y / S));
        canvas.Rect(0, 10, S, 2, shine).Rect(0, 12, S, 1, paint.Scaled(1.3f)).Rect(0, 40, S, 1, trim).Rect(0, S - 10, S, 10, shade);
        return canvas.Quantise(Join(Ramp(paint, 6, 0.75f, 1.3f), [shine, shade, trim]));
    }

    /// <summary>
    /// An office tower across the street at night, seen from a window: a dark curtain wall in bays, a
    /// third of its floors still lit, some warm and some the cold white of strip lights. Tiles both ways.
    /// </summary>
    public static Canvas TowerLit()
    {
        Rgba wall = C(0x161A24), pier = C(0x0E1118), pane = C(0x0A0C12), warm = C(0xE0BC62), cold = C(0xB8D0E0), dim = C(0x6A5C34);
        Canvas canvas = new(S, S, wall);
        for (int row = 0; row < 8; row++)
        {
            bool floorLit = Noise.Hash(0, row, 714) > 0.55f;
            for (int column = 0; column < 8; column++)
            {
                int px = column * 8, py = row * 8;
                float pick = Noise.Hash(column, row, 715);
                Rgba window = floorLit && pick > 0.25f ? (Noise.Hash(row, 3, 716) > 0.5f ? cold : warm) : pick > 0.9f ? warm : pick > 0.82f ? dim : pane;
                canvas.Rect(px, py, 1, 8, pier).Rect(px, py, 8, 2, pier).Rect(px + 1, py + 2, 7, 5, window);
            }
        }

        return canvas.Quantise([wall, pier, pane, warm, cold, dim]);
    }
}