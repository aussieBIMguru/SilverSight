using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// The Registry after an attack (SIEGE, R41): fallen plaster and lath, a door barred with planks, scorch
/// marks, loose papers, a burnt sheet, screens with nothing on them, and a plan of the house drawn in
/// ink. All original designs.
/// </summary>
internal static class SiegePainters
{
    private const int S = 64;

    /// <summary>A fall of masonry: broken brick, slabs of pale plaster and splintered lath, dust in the joints. Tiles both ways.</summary>
    public static Canvas Rubble()
    {
        Rgba brick = C(0x7A4434), plaster = C(0xB4AC9C), stone = C(0x77726A), gap = C(0x1E1A18), lath = C(0x8A6A42);
        Canvas canvas = new(S, S, gap);

        // Lumps, laid big to small so that the small ones sit on top, each lit along its upper edge.
        for (int i = 0; i < 46; i++)
        {
            int width = Math.Max(4, 17 - i / 4 + (int)(Noise.Hash(i, 3, 4101) * 5f)), height = Math.Max(3, width * 2 / 3);
            int x = (int)(Noise.Hash(i, 1, 4102) * S), y = (int)(Noise.Hash(i, 2, 4103) * S);
            float pick = Noise.Hash(i, 4, 4104);
            Rgba lump = pick < 0.4f ? brick : pick < 0.72f ? plaster : stone;
            canvas.Rect(x, y, width, height, lump).Rect(x, y, width, 1, lump.Scaled(1.22f)).Rect(x, y + height - 1, width, 1, lump.Scaled(0.6f)).Rect(x + width - 1, y, 1, height, lump.Scaled(0.6f));
        }

        foreach ((int x, int y, int run) in ((int, int, int)[])[(6, 12, 18), (34, 40, 22), (48, 8, 13), (14, 52, 16)])
        {
            for (int n = 0; n < run; n++)
            {
                canvas.Rect(x + n, y + n / 3, 1, 2, lath);
            }
        }

        canvas.Change((x, y, colour) => colour.Scaled(0.88f + 0.24f * Noise.Grain(x, y, S, 4105)));
        return canvas.Quantise(Join(Ramp(brick, 3, 0.6f, 1.2f), Ramp(plaster, 3, 0.62f, 1.2f), Ramp(stone, 3, 0.6f, 1.2f), [gap, lath]));
    }

    /// <summary>A panelled door shut for good: three planks nailed across it at angles and an iron bar over all.</summary>
    public static Canvas DoorBarred()
    {
        Rgba door = C(0x4A3626), sunk = C(0x35261A), plank = C(0x9A7A4E), nail = C(0x1C1A18), iron = C(0x5A6068), ironLit = C(0x8A929A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(door, x, y, S, 16, 4111, 0.1f));
        foreach ((int x, int y, int w, int h) in ((int, int, int, int)[])[(7, 5, 21, 22), (36, 5, 21, 22), (7, 34, 21, 25), (36, 34, 21, 25)])
        {
            canvas.Panel(x, y, w, h, sunk, sunk.Scaled(0.7f), door.Scaled(1.2f));
        }

        foreach ((int top, float slope) in ((int, float)[])[(11, 0.12f), (27, -0.16f), (47, 0.08f)])
        {
            for (int x = 1; x < S - 1; x++)
            {
                int y = top + (int)((x - 32) * slope);
                canvas.Rect(x, y, 1, 6, plank.Scaled(0.88f + 0.2f * Noise.Hash(x / 5, top, 4112))).Rect(x, y, 1, 1, plank.Scaled(1.2f)).Rect(x, y + 6, 1, 1, nail);
            }

            foreach (int x in (int[])[4, 58])
            {
                canvas.Rect(x, top + 2 + (int)((x - 32) * slope), 2, 2, nail);
            }
        }

        canvas.Rect(0, 38, S, 4, iron).Rect(0, 38, S, 1, ironLit).Rect(0, 42, S, 1, nail).Rect(2, 36, 6, 8, iron).Rect(S - 8, 36, 6, 8, iron);
        return canvas.Quantise(Join(Ramp(door, 4, 0.55f, 1.2f), Ramp(plank, 3, 0.85f, 1.2f), [nail, iron, ironLit]));
    }

    /// <summary>A scorch mark on a wall or a floor: black in the middle, ragged and brown at the edge, nothing beyond.</summary>
    public static Canvas Scorch()
    {
        Rgba black = C(0x0E0C0B), soot = C(0x241E1A), brown = C(0x4A3A2C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
            float out_ = MathF.Sqrt(dx * dx + dy * dy) + (Noise.Cloud(x, y, S, 8, 4121) - 0.5f) * 0.55f;
            return out_ < 0.45f ? black : out_ < 0.64f ? soot : out_ < 0.78f && (x + y) % 2 == 0 ? brown : Rgba.Clear;
        }).Quantise([black, soot, brown]);
    }

    /// <summary>Sheets of typed paper dropped all over a floor, a few face down, holes between them. Tiles both ways.</summary>
    public static Canvas PapersLoose()
    {
        Rgba sheet = C(0xD8D2C0), back = C(0xB4AE9C), edge = C(0x7A7466), type = C(0x4A463E);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int i = 0; i < 11; i++)
        {
            bool flat = Noise.Hash(i, 1, 4131) > 0.5f, down = Noise.Hash(i, 2, 4132) > 0.7f;
            int width = flat ? 14 : 10, height = flat ? 10 : 14, x = (int)(Noise.Hash(i, 3, 4133) * S), y = (int)(Noise.Hash(i, 4, 4134) * S);
            canvas.Rect(x, y, width, height, down ? back : sheet).Rect(x, y + height - 1, width, 1, edge).Rect(x + width - 1, y, 1, height, edge);
            for (int line = 2; line < height - 2 && !down; line += 2)
            {
                canvas.Rect(x + 2, y + line, 3 + (int)(Noise.Hash(i, line, 4135) * (width - 6)), 1, type);
            }
        }

        return canvas.Quantise([sheet, back, edge, type]);
    }

    /// <summary>A typed sheet with its lower corner burnt away: brown, then black, then gone.</summary>
    public static Canvas PaperBurnt()
    {
        Rgba sheet = C(0xD6CDB4), type = C(0x45403A), brown = C(0x7A5630), black = C(0x16120F);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (y % 6 is 2 or 3 && y > 8 && x > 7 && x < 40 + (int)(Noise.Hash(y / 6, 0, 4141) * 16f) && Noise.Hash(x / 3, y / 6, 4142) > 0.18f)
            {
                return type;
            }

            return Worn(sheet, x, y, S, 16, 4143, 0.05f);
        });
        canvas.Change((x, y, colour) =>
        {
            float burnt = (x + y * 1.4f) / S + (Noise.Cloud(x, y, S, 8, 4144) - 0.5f) * 0.5f;
            return burnt > 1.62f ? Rgba.Clear : burnt > 1.52f ? black : burnt > 1.4f ? brown : colour;
        });
        return canvas.Quantise(Join(Ramp(sheet, 3, 0.93f, 1.05f), [type, brown, black]));
    }

    /// <summary>A circle cut by one line, scratched into paint with something sharp: thin, uneven, bright where the metal shows. Nothing beyond it.</summary>
    public static Canvas SymbolScratched()
    {
        Rgba bright = C(0xA8A69C), dull = C(0x6E6C66);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float dx = x - 15.5f, dy = y - 15.5f, wobble = (Noise.Hash(x / 3, y / 3, 4161) - 0.5f) * 1.2f;
            bool ring = MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - 10.5f + wobble) < 0.8f, line = MathF.Abs(dx + dy * 0.35f + wobble * 0.6f) < 0.75f && MathF.Abs(dy) < 14.5f;
            return !ring && !line ? Rgba.Clear : Noise.Hash(x, y, 4162) > 0.35f ? bright : dull;
        }).Quantise([bright, dull]);
    }

    /// <summary>The surveillance room's wall of screens with the power off them: the same rack, nine blank tubes. Tiles both ways.</summary>
    public static Canvas MonitorsDark()
    {
        Rgba rack = C(0x2A2C30), edge = C(0x4A4E54), tube = C(0x14181A), shine = C(0x2C3438);
        Canvas canvas = new(S, S, rack);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                int px = 2 + column * 21, py = 2 + row * 21;
                canvas.Rect(px - 1, py - 1, 20, 19, edge).Rect(px, py, 18, 15, tube).Rect(px + 2, py + 2, 5, 1, shine).Rect(px + 2, py + 3, 1, 3, shine);
            }
        }

        return canvas.Quantise([rack, edge, tube, shine]);
    }

    /// <summary>A plan of a house in brown ink on squared paper: three rooms and a passage, a stair, one room ringed in red.</summary>
    public static Canvas FloorPlan()
    {
        Rgba paper = C(0xDAD4BE), square = C(0xC2C6BC), ink = C(0x3A2A1C), red = C(0xB02A20);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 6 == 0 || y % 6 == 0 ? square : paper);
        canvas.Rect(6, 10, 52, 1, ink).Rect(6, 50, 52, 1, ink).Rect(6, 10, 1, 41, ink).Rect(57, 10, 1, 41, ink);
        canvas.Rect(6, 33, 52, 1, ink).Rect(6, 39, 52, 1, ink).Rect(23, 10, 1, 24, ink).Rect(40, 10, 1, 24, ink);
        canvas.Rect(12, 33, 4, 1, paper).Rect(29, 33, 4, 1, paper).Rect(46, 33, 4, 1, paper).Rect(23, 20, 1, 4, paper);
        for (int step = 0; step < 7; step++)
        {
            canvas.Rect(10 + step * 3, 41, 1, 8, ink);
        }

        for (int turn = 0; turn < 90; turn++)
        {
            float angle = turn * MathF.Tau / 90f;
            canvas[31 + (int)(MathF.Cos(angle) * 7f), 22 + (int)(MathF.Sin(angle) * 8f)] = red;
        }

        canvas.Rect(42, 55, 12, 1, ink).Rect(42, 57, 9, 1, ink);
        return canvas.Quantise([paper, square, ink, red]);
    }
}

// The Meridian's shadow operatives (SIEGE; ACT2_STORY: "Black, balaclavas, no badges"). All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba ShadowBlack = C(0x1E2026);

    /// <summary>A knitted balaclava from the front: black, two pale eyes in one slit, and no mouth.</summary>
    public static Canvas FaceBalaclava()
    {
        Rgba skin = Pale, white = C(0xE8E4DC), pupil = C(0x1C1A18), seam = C(0x0C0D10);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Knit(x, y));
        canvas.Rect(5, 13, 22, 1, seam).Rect(5, 14, 22, 5, skin.Scaled(0.8f)).Rect(5, 19, 22, 1, seam).Rect(5, 14, 22, 1, skin.Scaled(0.6f));
        canvas.Rect(8, 16, 5, 2, white).Rect(19, 16, 5, 2, white).Rect(10, 16, 2, 2, pupil).Rect(21, 16, 2, 2, pupil);
        return canvas.Quantise(Join(Ramp(ShadowBlack, 5, 0.6f, 1.6f), [skin.Scaled(0.8f), skin.Scaled(0.6f), white, pupil, seam]));
    }

    /// <summary>The knitted black of the balaclava, for the rest of the head, the nose under it, and gloves. Tiles both ways.</summary>
    public static Canvas Balaclava() => new Canvas(32, 32).Paint(Knit).Quantise(Ramp(ShadowBlack, 5, 0.6f, 1.6f));

    /// <summary>The front of an operative's smock: black, a zip to the neck, a flat vest with pouches, no badge.</summary>
    public static Canvas ShadowSmock() => ShadowChest(plates: false);

    /// <summary>The same with plates over it, for the elite: three grey slabs in a carrier.</summary>
    public static Canvas ShadowPlates() => ShadowChest(plates: true);

    /// <summary>The front of the elite's helmet: a matt shell and a dark visor pushed down to the brow.</summary>
    public static Canvas HelmetVisor()
    {
        Rgba shell = C(0x363A42), rim = C(0x101216), visor = C(0x7A2A20), shine = C(0xC8583C);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(shell, x, y, 32, 8, 4151, 0.08f).Scaled(y < 7 ? 1.15f : 1f));
        canvas.Rect(0, 14, 32, 13, rim).Rect(2, 16, 28, 9, visor).Rect(4, 17, 14, 2, shine).Rect(20, 17, 3, 1, shine);
        return canvas.Quantise(Join(Ramp(shell, 4, 0.85f, 1.2f), [rim, visor, shine]));
    }

    private static Rgba Knit(int x, int y) => ShadowBlack.Scaled((x % 4 < 2 ? 1.12f : 0.8f) + (y % 2 == 0 ? 0.14f : 0f) + 0.12f * Noise.Grain(x, y, 32, 4152));

    private static Canvas ShadowChest(bool plates)
    {
        const int size = 64;
        Rgba webbing = C(0x31353C), lit = C(0x4C525C), seam = C(0x0C0D10), plate = C(0x5A616B), plateLit = C(0x7E8690);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(ShadowBlack, x, y, size, 4153));
        canvas.Rect(22, 0, 20, 5, webbing).Rect(22, 5, 20, 1, seam).Rect(31, 5, 2, size - 5, lit);
        canvas.Rect(9, 0, 5, 14, webbing).Rect(50, 0, 5, 14, webbing);
        if (plates)
        {
            canvas.Panel(8, 12, 48, 19, plate, plateLit, seam).Panel(8, 33, 23, 12, plate, plateLit, seam).Panel(33, 33, 23, 12, plate, plateLit, seam);
        }
        else
        {
            canvas.Panel(6, 14, 52, 30, webbing, lit, seam);
            foreach (int x in (int[])[9, 22, 35, 48])
            {
                canvas.Panel(x, 27, 9, 14, ShadowBlack.Scaled(1.3f), lit, seam).Rect(x, 31, 9, 1, seam);
            }
        }

        canvas.Rect(0, 48, size, 6, seam).Rect(28, 48, 8, 6, plate);
        return canvas.Quantise(Join(Ramp(ShadowBlack, 4, 0.7f, 1.35f), [webbing, lit, seam, plate, plateLit]));
    }
}
