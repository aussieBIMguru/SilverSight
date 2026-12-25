using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// WORKSHOP's own surfaces (R32): the sooty engineering brick of a railway arch and the brick of its
/// vault, a city yard's wall painted from the cobbles to its coping, wet setts, a bench top covered in
/// somebody's unfinished work, a drawing, machine enamel, a signal cabin's levers and its outside, an
/// iron gate, and the lit side of a passing carriage. All our own designs.
/// </summary>
internal static class WorkshopPainters
{
    private const int S = 64;

    /// <summary>Brick in courses of eight pixels, every other course set half a brick along. Returns true on a joint.</summary>
    private static bool Joint(int x, int y, int brick, int course)
    {
        int row = y / course;
        return y % course == 0 || (x + (row % 2 == 0 ? 0 : brick / 2)) % brick == 0;
    }

    /// <summary>The arch's brick: blue-black engineering brick, sooted, with the odd purple one and pale lime in the joints.</summary>
    public static Canvas ArchBrick()
    {
        Rgba brick = C(0x4A4650), purple = C(0x5E4450), mortar = C(0x7A7468), soot = C(0x1C1A1E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (Joint(x, y, 16, 8))
            {
                return Worn(mortar, x, y, S, 16, 301, 0.2f).Scaled(0.8f);
            }

            int row = y / 8, column = (x + (row % 2 == 0 ? 0 : 8)) % S / 16;
            Rgba face = Noise.Hash(column, row, 302) > 0.78f ? purple : brick;
            face = Worn(face, x, y, S, 16, 303, 0.2f).Scaled(0.85f + 0.3f * Noise.Hash(column, row, 304));
            return Noise.Cloud(x, y, S, 16, 305) > 0.62f ? face.Mixed(soot, 0.45f) : face;
        }).Quantise(Join(Ramp(brick, 6, 0.55f, 1.25f), Ramp(purple, 3, 0.7f, 1.15f), Ramp(mortar, 3, 0.6f, 0.95f), [soot]));
    }

    /// <summary>The vault overhead: the same brick laid on edge in rings, with a darker rib every half tile and soot thick on all of it.</summary>
    public static Canvas ArchVault()
    {
        Rgba brick = C(0x3E3A42), mortar = C(0x5C584E), soot = C(0x141216), rib = C(0x2A262C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y % 32 < 3)
            {
                return Worn(rib, x, y, S, 8, 311, 0.2f);
            }

            if (x % 8 == 0 || (y + (x / 8 % 2 == 0 ? 0 : 8)) % 16 == 3)
            {
                return mortar.Scaled(0.75f);
            }

            Rgba face = Worn(brick, x, y, S, 16, 312, 0.22f);
            return Noise.Cloud(x, y, S, 32, 313) > 0.5f ? face.Mixed(soot, 0.5f) : face;
        }).Quantise(Join(Ramp(brick, 6, 0.5f, 1.25f), Ramp(mortar, 3, 0.55f, 0.9f), [soot, rib]));
    }

    /// <summary>
    /// A yard wall painted full height: yellow stock brick gone grey, a stone coping along the top, soot
    /// streaks down from it, and green damp rising from the cobbles. It tiles across only.
    /// </summary>
    public static Canvas YardWall()
    {
        Rgba brick = C(0x7A6A52), dark = C(0x4E4438), mortar = C(0x8C8474), coping = C(0x9A968C), damp = C(0x3E4A3A), soot = C(0x24201E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 4)
            {
                return y == 3 ? coping.Scaled(0.6f) : Worn(coping, x, y, S, 16, 321, 0.12f);
            }

            Rgba colour;
            if (Joint(x, y - 4, 8, 4))
            {
                colour = mortar.Scaled(0.7f);
            }
            else
            {
                int row = (y - 4) / 4, column = (x + (row % 2 == 0 ? 0 : 4)) % S / 8;
                colour = Worn(Noise.Hash(column, row, 322) > 0.7f ? dark : brick, x, y, S, 16, 323, 0.18f).Scaled(0.85f + 0.25f * Noise.Hash(column, row, 324));
            }

            // Soot runs down from the coping in streaks; damp climbs a little way up from the ground.
            float streak = Noise.Hash(x / 3, 0, 325);
            if (streak > 0.72f && y < 6 + (int)(streak * 40f))
            {
                colour = colour.Mixed(soot, 0.5f);
            }

            float rise = 6f + 6f * Noise.Cloud(x, 0, S, 16, 326);
            return y > S - rise ? colour.Mixed(damp, 0.55f) : colour;
        }).Quantise(Join(Ramp(brick, 5, 0.55f, 1.15f), Ramp(dark, 3, 0.6f, 1.1f), Ramp(coping, 3, 0.6f, 1.05f), [mortar.Scaled(0.7f), damp, soot, damp.Scaled(0.7f)]));
    }

    /// <summary>Granite setts in the rain: square stones in courses, black joints, and a sheen where the water lies.</summary>
    public static Canvas CobblesWet()
    {
        Rgba stone = C(0x4C4C50), joint = C(0x121214), sheen = C(0x8E92A0), warm = C(0xA88A5A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, shifted = x + (row % 2 == 0 ? 0 : 4);
            if (y % 8 == 0 || shifted % 8 == 0)
            {
                return joint;
            }

            int column = shifted % S / 8;
            Rgba face = Worn(stone, x, y, S, 8, 331, 0.14f).Scaled(0.8f + 0.35f * Noise.Hash(column, row, 332));

            // The top left of each stone catches the light: a wet highlight, warmer where a lamp is in it.
            bool lit = y % 8 is 1 or 2 && shifted % 8 is 1 or 2 or 3;
            float pool = Noise.Cloud(x, y, S, 16, 333);
            if (pool > 0.6f)
            {
                face = face.Mixed(sheen, MathF.Min(0.6f, (pool - 0.6f) * 3f));
            }

            return lit ? face.Mixed(Noise.Hash(column, row, 334) > 0.8f ? warm : sheen, 0.45f) : face;
        }).Quantise(Join(Ramp(stone, 6, 0.6f, 1.3f), Ramp(sheen, 4, 0.6f, 1.05f), [joint, warm, warm.Scaled(0.7f)]));
    }

    /// <summary>A bench top from above: scarred timber with a drawing, coils of wire, a row of tools and brass parts lying on it.</summary>
    public static Canvas BenchClutter()
    {
        Rgba wood = C(0x5A4430), paper = C(0xC8C2A8), ink = C(0x2A3A5A), brass = C(0xB8923E), steel = C(0x8A8E92), wire = C(0x7A2A20), dark = C(0x1E1814);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y % 16 == 0 ? dark : Worn(wood, x, y, S, 8, 341, 0.2f).Scaled(x % 7 == 0 ? 0.9f : 1f));
        canvas.Rect(4, 5, 22, 16, paper);
        canvas.Rect(6, 8, 18, 1, ink).Rect(6, 12, 12, 1, ink).Rect(9, 15, 14, 1, ink).Rect(20, 7, 1, 12, ink);
        canvas.Disc(42f, 12f, 6.5f, wire).Disc(42f, 12f, 4.5f, wood.Scaled(0.8f)).Disc(42f, 12f, 3.5f, wire).Disc(42f, 12f, 1.5f, wood.Scaled(0.8f));
        for (int i = 0; i < 5; i++)
        {
            canvas.Rect(6 + i * 6, 28, 2, 14, steel).Rect(5 + i * 6, 40, 4, 6, i % 2 == 0 ? wire : wood.Scaled(1.3f));
        }

        canvas.Disc(48f, 36f, 5f, brass).Disc(48f, 36f, 2f, dark).Rect(54, 30, 6, 3, brass).Rect(40, 46, 14, 2, steel);
        canvas.Rect(8, 52, 16, 7, paper).Rect(10, 54, 10, 1, ink).Rect(10, 56, 12, 1, ink);
        canvas.Disc(36f, 55f, 3f, brass).Disc(44f, 56f, 2f, steel).Disc(52f, 54f, 2.5f, brass).Rect(56, 50, 3, 9, steel);
        return canvas.Quantise(Join(Ramp(wood, 5, 0.6f, 1.3f), [paper, ink, brass, brass.Scaled(0.7f), steel, steel.Scaled(0.7f), wire, dark]));
    }

    /// <summary>A drawing: white line on blue, a machine in elevation with dimension lines and a title block.</summary>
    public static Canvas Blueprint()
    {
        Rgba blue = C(0x24427A), line = C(0xD8E2F0), faint = C(0x5C7AB0), edge = C(0x16264A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
            x < 2 || y < 2 || x >= S - 2 || y >= S - 2 ? edge : x % 8 == 0 || y % 8 == 0 ? faint.Mixed(blue, 0.55f) : Worn(blue, x, y, S, 16, 351, 0.08f));
        canvas.Rect(10, 14, 30, 1, line).Rect(10, 34, 30, 1, line).Rect(10, 14, 1, 21, line).Rect(40, 14, 1, 21, line);
        canvas.Disc(25f, 24f, 7f, line).Disc(25f, 24f, 6f, blue).Disc(25f, 24f, 1.5f, line);
        canvas.Rect(40, 20, 12, 1, line).Rect(52, 16, 1, 10, line).Rect(46, 16, 7, 1, line).Rect(46, 25, 7, 1, line);
        canvas.Rect(8, 40, 34, 1, faint).Rect(8, 38, 1, 5, faint).Rect(41, 38, 1, 5, faint);
        canvas.Rect(40, 48, 20, 12, edge).Rect(42, 50, 14, 1, line).Rect(42, 53, 10, 1, faint).Rect(42, 56, 12, 1, faint);
        canvas.Rect(8, 48, 18, 1, faint).Rect(8, 52, 24, 1, faint).Rect(8, 56, 14, 1, faint);
        return canvas.Quantise(Join(Ramp(blue, 4, 0.8f, 1.15f), [line, faint, faint.Mixed(blue, 0.55f), edge]));
    }

    /// <summary>Machine enamel: dark green cast iron, chipped to the metal at its edges, oil stains, a row of bolt heads.</summary>
    public static Canvas LatheIron()
    {
        Rgba enamel = C(0x2E4A3A), metal = C(0x8A8E90), oil = C(0x14181A), bolt = C(0x5A6062);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y % 32 is 4 or 5 && x % 16 is 7 or 8)
            {
                return y % 32 == 4 ? bolt.Scaled(1.3f) : bolt;
            }

            Rgba colour = Worn(enamel, x, y, S, 16, 361, 0.16f);
            if (y % 32 < 2)
            {
                colour = Noise.Grain(x, y, S, 362) > 0.55f ? metal : colour.Scaled(1.25f);
            }

            return Noise.Cloud(x, y, S, 16, 363) > 0.7f ? colour.Mixed(oil, 0.5f) : colour;
        }).Quantise(Join(Ramp(enamel, 6, 0.6f, 1.3f), Ramp(metal, 2, 0.8f, 1.05f), [oil, bolt, bolt.Scaled(1.3f)]));
    }

    /// <summary>
    /// A signal cabin's frame: polished steel levers standing in a row out of a black quadrant, each
    /// painted its own colour (red, yellow, blue, black, white) with a brass plate under it.
    /// </summary>
    public static Canvas LeverFrame()
    {
        Rgba iron = C(0x1C1E22), steel = C(0xB4B8BC), brass = C(0xB8923E), red = C(0xB02A22), yellow = C(0xD0A82A), blue = C(0x2A4E9A), white = C(0xD8D8D0), floor = C(0x4A3A2A);
        Rgba[] paints = [red, red, yellow, blue, iron.Scaled(1.6f), red, white, blue];
        return new Canvas(S, S).Paint((x, y) =>
        {
            int lever = x / 8, within = x % 8;
            if (y >= 44)
            {
                // The quadrant plate, with a slot for each lever and a brass number plate.
                bool plate = y is >= 52 and < 58 && within is >= 2 and < 6;
                return plate ? (y == 54 && within is 3 or 4 ? iron : brass) : within == 0 ? iron.Scaled(0.6f) : Worn(iron, x, y, S, 8, 371, 0.2f);
            }

            if (within is 3 or 4)
            {
                // The handle is bright steel at the top, the lever's colour below it.
                Rgba colour = y < 12 ? steel : paints[lever % paints.Length];
                return within == 3 ? colour.Scaled(1.15f) : colour.Scaled(0.85f);
            }

            return Worn(floor, x, y, S, 16, 372, 0.12f).Scaled(0.55f);
        }).Quantise([iron, iron.Scaled(0.6f), iron.Scaled(1.6f), steel, steel.Scaled(0.85f), brass, red, red.Scaled(0.85f), yellow, blue, blue.Scaled(0.85f), white, floor.Scaled(0.55f), floor.Scaled(0.45f), floor.Scaled(0.65f), yellow.Scaled(0.85f)]);
    }

    /// <summary>
    /// The signal cabin's outside, painted full height: brick below with one barred window, then a band
    /// of lit glazing in white frames under the eaves, and boarding in cream and green between. Across only.
    /// </summary>
    public static Canvas CabinBoard()
    {
        Rgba brick = C(0x6A4A3C), mortar = C(0x8A8070), cream = C(0xB8AE8A), green = C(0x2E4A38), glass = C(0xE0B868), frame = C(0xD0CCBC), dark = C(0x1A1614), board = C(0xE8E4D8);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 3)
            {
                return green.Scaled(0.7f);
            }

            if (y < 20)
            {
                // The glazing: panes four pixels wide between white bars, warm from the lamp inside.
                bool bar = x % 8 == 0 || y is 3 or 11 or 19;
                return bar ? frame : glass.Scaled(0.75f + 0.25f * Noise.Cloud(x, y, S, 16, 381));
            }

            if (y < 26)
            {
                // The name board: white letters' worth of dashes on black, in the middle of each tile.
                bool boardHere = x is >= 12 and < 52 && y is >= 21 and < 25;
                return boardHere ? (y is 22 or 23 && x % 4 != 0 && x is > 14 and < 50 ? board : dark) : green;
            }

            if (y < 30)
            {
                return x % 4 == 0 ? cream.Scaled(0.8f) : cream;
            }

            return Joint(x, y - 30, 8, 4) ? mortar.Scaled(0.75f) : Worn(brick, x, y, S, 16, 382, 0.18f).Scaled(y > S - 5 ? 0.7f : 1f);
        }).Quantise(Join(Ramp(brick, 4, 0.6f, 1.15f), Ramp(glass, 3, 0.75f, 1f), [mortar.Scaled(0.75f), cream, cream.Scaled(0.8f), green, green.Scaled(0.7f), frame, dark, board]));
    }

    /// <summary>
    /// An iron yard gate: upright bars with spear heads, two rails, a lock plate, and in the middle a
    /// cast boss. Between the bars is nothing. The boss is a ring with one bar across it.
    /// </summary>
    public static Canvas GateIron()
    {
        Rgba iron = C(0x2A2C30), rust = C(0x6A4028), plate = C(0x44484C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            bool frame = x < 3 || x >= S - 3 || y >= S - 3;
            bool bar = x % 8 is 3 or 4 && y >= 4;
            bool tip = x % 8 is 2 or 5 && y is >= 4 and < 8;
            bool rail = y is (>= 12 and < 15) or (>= 46 and < 49);
            if (!(frame || bar || tip || rail))
            {
                return Rgba.Clear;
            }

            Rgba metal = Worn(iron, x, y, S, 8, 391, 0.2f);
            return Noise.Grain(x, y, S, 392) > 0.93f ? rust : x % 8 == 3 ? metal.Scaled(1.3f) : metal;
        });

        // The boss: the estate's mark, as it is cast on every gate they own.
        canvas.Disc(31.5f, 30f, 8f, plate).Disc(31.5f, 30f, 6f, iron.Scaled(0.7f)).Disc(31.5f, 30f, 4.5f, plate);
        canvas.Disc(31.5f, 30f, 3.2f, iron.Scaled(0.7f)).Rect(25, 29, 14, 2, plate.Scaled(1.4f));
        canvas.Panel(52, 26, 8, 10, plate, plate.Scaled(1.3f), plate.Scaled(0.6f)).Rect(55, 30, 2, 3, iron.Scaled(0.5f));
        return canvas.Quantise(Join(Ramp(iron, 5, 0.5f, 1.3f), Ramp(plate, 4, 0.6f, 1.4f), [rust]));
    }

    /// <summary>The side of a passing carriage at night: dark maroon panels and a row of lit windows, some with a blind half down.</summary>
    public static Canvas TrainSide()
    {
        Rgba body = C(0x3A1E22), roof = C(0x1C1C20), glass = C(0xE8C878), blind = C(0x8A6A3A), line = C(0xA8904A), under = C(0x0E0E10);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 8)
            {
                return Worn(roof, x, y, S, 16, 401, 0.15f);
            }

            if (y >= 52)
            {
                return x % 16 < 6 && y >= 56 ? under.Scaled(2.2f) : under;
            }

            bool window = y is >= 16 and < 34 && x % 16 is >= 3 and < 13;
            if (window)
            {
                bool drawn = Noise.Hash(x / 16, 0, 402) > 0.6f && y < 24;
                return drawn ? blind : glass.Scaled(0.8f + 0.2f * Noise.Hash(x / 16, 1, 403));
            }

            if (y is 12 or 40)
            {
                return line;
            }

            return Worn(body, x, y, S, 16, 404, 0.14f).Scaled(x % 16 == 0 ? 0.7f : 1f);
        }).Quantise(Join(Ramp(body, 5, 0.6f, 1.25f), Ramp(glass, 3, 0.8f, 1f), [roof, roof.Scaled(0.8f), roof.Scaled(1.2f), blind, line, under, under.Scaled(2.2f)]));
    }
}
