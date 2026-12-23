using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A residence on the night of a reception: papered walls over a painted dado, parquet and marble, a red
/// carpet, plaster ceilings, and outside the house's stone, a gravel drive, a lawn and clipped hedges.
/// </summary>
internal static class PartyPainters
{
    private const int S = 64;

    /// <summary>
    /// A reception room's wall, floor to ceiling in one repeat: a cream panelled dado with a rail, a deep
    /// red paper with a small diamond figure, a gilt picture rail, a cream frieze and a cornice.
    /// </summary>
    public static Canvas WallDamask()
    {
        Rgba cream = C(0xCFC6A8), line = C(0x9A9076), paper = C(0x6A2428), figure = C(0x8A3A34), gilt = C(0xB89A48), shadow = C(0x4A181C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Row 0 is the ceiling, the last row the floor.
            int up = S - 1 - y;
            if (up < 2)
            {
                return line;
            }

            if (up < 20)
            {
                // The dado: a raised panel every sixteen pixels.
                int inPanel = x % 16, inRow = up - 2;
                bool edge = inPanel is 2 or 13 && inRow is >= 3 and <= 14 || inRow is 3 or 14 && inPanel is >= 2 and <= 13;
                return inPanel == 0 ? line : edge ? line : cream.Scaled(inPanel > 2 && inPanel < 13 && inRow > 3 && inRow < 14 ? 1.04f : 0.97f);
            }

            if (up < 22)
            {
                return up == 21 ? cream.Scaled(1.08f) : line;
            }

            if (up < 52)
            {
                // The paper: diamonds on an eight-pixel lattice, a dot in each.
                int dx = Math.Abs(x % 8 - 4), dy = Math.Abs((up - 22) % 8 - 4);
                bool onLattice = dx + dy == 4, dot = dx + dy == 0;
                return onLattice || dot ? figure : (x / 8 + (up - 22) / 8) % 2 == 0 ? paper : paper.Scaled(0.94f);
            }

            if (up < 54)
            {
                return up == 53 ? gilt : shadow;
            }

            return up > 60 ? line : cream.Scaled(up == 60 ? 1.08f : 1f);
        }).Quantise(Join(Ramp(cream, 4, 0.94f, 1.1f), Ramp(paper, 3, 0.9f, 1.05f), [line, figure, gilt, shadow]));
    }

    /// <summary>Parquet: short oak blocks laid in a basket weave, waxed.</summary>
    public static Canvas Parquet()
    {
        Rgba oak = C(0x8A6238), gap = C(0x4A3420);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Squares of sixteen, alternately of four blocks running across and four running down.
            bool across = (x / 16 + y / 16) % 2 == 0;
            int along = across ? x % 16 : y % 16, over = across ? y % 16 : x % 16;
            int block = over / 4;
            if (over % 4 == 0 || along == 0)
            {
                return gap;
            }

            float tone = 0.88f + 0.24f * Noise.Hash(x / 16 * 4 + block, y / 16, 301);
            float grain = 0.96f + 0.08f * Noise.Hash(across ? over : along, across ? y / 16 : x / 16, 302);
            return oak.Scaled(tone * grain);
        }).Quantise(Join(Ramp(oak, 7, 0.8f, 1.2f), [gap]));
    }

    /// <summary>A plaster ceiling: off-white, with a shallow moulded square every repeat.</summary>
    public static Canvas CeilingPlaster()
    {
        Rgba plaster = C(0xC8C2B0), groove = C(0x9E9886);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            Rgba colour = Worn(plaster, x, y, S, 16, 303, 0.04f);
            return edge is 3 or 8 ? groove : edge is 4 or 9 ? plaster.Scaled(1.06f) : colour;
        }).Quantise(Join(Ramp(plaster, 4, 0.94f, 1.08f), [groove]));
    }

    /// <summary>A marble floor: black and white squares set square, veined.</summary>
    public static Canvas FloorMarble()
    {
        Rgba white = C(0xC4C0B4), black = C(0x2A2A2E), vein = C(0x8E8C86), joint = C(0x5A5852);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return joint;
            }

            bool pale = (x / 32 + y / 32) % 2 == 0;
            float cloud = Noise.Cloud(x, y, S, 8, 304) * 0.5f + Noise.Stretched(x, y, S, 4, 32, 305) * 0.5f;
            bool veined = MathF.Abs(cloud - 0.5f) < 0.025f;
            return pale ? (veined ? vein : Worn(white, x, y, S, 16, 306, 0.05f)) : (veined ? vein.Scaled(0.6f) : Worn(black, x, y, S, 16, 307, 0.1f));
        }).Quantise(Join(Ramp(white, 3, 0.94f, 1.06f), Ramp(black, 3, 0.85f, 1.2f), [vein, vein.Scaled(0.6f), joint]));
    }

    /// <summary>A red carpet: deep pile with a small gold fleck worked through it.</summary>
    public static Canvas CarpetRed()
    {
        Rgba pile = C(0x6E1A20), fleck = C(0xA8843C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool figure = x % 16 == 8 && y % 16 == 8 || (x % 16 is 7 or 9 && y % 16 == 8) || (x % 16 == 8 && y % 16 is 7 or 9) || (x % 16 == 0 && y % 16 == 0);
            float nap = 0.92f + 0.16f * Noise.Grain(x, y, S, 308);
            return figure ? fleck : pile.Scaled(nap * (0.96f + 0.08f * Noise.Cloud(x, y, S, 16, 309)));
        }).Quantise(Join(Ramp(pile, 5, 0.86f, 1.14f), [fleck]));
    }

    /// <summary>The house's stone at night: dressed blocks in courses, pale, the joints dark.</summary>
    public static Canvas WallStone()
    {
        Rgba stone = C(0x8C8878), joint = C(0x4E4C44);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int course = y / 16, shifted = (x + (course % 2) * 16) % 32;
            if (y % 16 == 0 || shifted == 0)
            {
                return joint;
            }

            float block = 0.9f + 0.2f * Noise.Hash((x + (course % 2) * 16) / 32 % 2, course, 310);
            return Worn(stone, x, y, S, 8, 311, 0.08f).Scaled(block * (y % 16 == 1 ? 1.08f : 1f));
        }).Quantise(Join(Ramp(stone, 6, 0.8f, 1.2f), [joint]));
    }

    /// <summary>A gravel drive: small stones, buff and grey, raked.</summary>
    public static Canvas Gravel()
    {
        Rgba buff = C(0x7A7462), dark = C(0x4C483E), pale = C(0xA09A86);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Grain(x, y, S, 312), patch = Noise.Cloud(x, y, S, 16, 313);
            Rgba colour = buff.Scaled(0.9f + 0.2f * patch);
            return grain > 0.86f ? pale : grain < 0.16f ? dark : colour;
        }).Quantise(Join(Ramp(buff, 4, 0.88f, 1.12f), [dark, pale]));
    }

    /// <summary>A lawn at night: dark green, mown in faint stripes.</summary>
    public static Canvas Lawn()
    {
        Rgba grass = C(0x1E3A22), blade = C(0x2C5230), bare = C(0x162A1A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float stripe = x / 16 % 2 == 0 ? 1.06f : 0.94f;
            float grain = Noise.Grain(x, y, S, 314), patch = Noise.Cloud(x, y, S, 16, 315);
            Rgba colour = grass.Scaled(stripe * (0.9f + 0.2f * patch));
            return grain > 0.82f ? blade : grain < 0.1f ? bare : colour;
        }).Quantise(Join(Ramp(grass, 5, 0.82f, 1.18f), [blade, bare]));
    }

    /// <summary>Shelves of books: four shelves to a repeat, spines of uneven width in sober colours, a gilt line on some.</summary>
    public static Canvas Bookshelf()
    {
        Rgba wood = C(0x3A2618), shadow = C(0x1A120C), gilt = C(0xB89A48);
        Rgba[] spines = [C(0x5A1E22), C(0x243A2A), C(0x24304A), C(0x6A5A38), C(0x3A2A20)];
        return new Canvas(S, S).Paint((x, y) =>
        {
            int inShelf = y % 16;
            if (inShelf >= 14)
            {
                return inShelf == 14 ? wood.Scaled(1.2f) : wood;
            }

            // Books of two to five pixels' width, by a walk along the shelf that is the same every time.
            int shelf = y / 16, at = 0, book = 0, width = 2;
            while (at + (width = 2 + (int)(Noise.Hash(book, shelf, 330) * 3.99f)) <= x)
            {
                at += width;
                book++;
            }

            int height = 9 + (int)(Noise.Hash(book, shelf, 331) * 4.99f);
            if (inShelf < 14 - height)
            {
                return shadow;
            }

            Rgba spine = spines[(int)(Noise.Hash(book, shelf, 332) * 4.99f)];
            bool edge = x == at, band = inShelf is 5 or 11 && Noise.Hash(book, shelf, 333) > 0.5f;
            return edge ? spine.Scaled(0.7f) : band ? gilt : spine;
        }).Quantise(Join(spines, [.. spines.Select(spine => spine.Scaled(0.7f))], [wood, wood.Scaled(1.2f), shadow, gilt]));
    }

    /// <summary>A wine rack end on: a dark lattice with the foot of a bottle in most of its holes.</summary>
    public static Canvas WineRack()
    {
        Rgba wood = C(0x3A2A1C), hole = C(0x100C0A), glass = C(0x1E3A28), glint = C(0x5A8A68);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int cx = x % 8, cy = y % 8;
            if (cx == 0 || cy == 0)
            {
                return wood;
            }

            float dx = cx - 4f, dy = cy - 4f, far = dx * dx + dy * dy;
            bool bottle = Noise.Hash(x / 8, y / 8, 334) > 0.22f;
            return !bottle || far > 9.5f ? hole : cx == 3 && cy == 3 ? glint : glass;
        }).Quantise([wood, hole, glass, glint]);
    }

    /// <summary>
    /// A lit window seen from outside at night: warm panes between dark glazing bars, tiling both ways,
    /// so a slab of any size is a window of that size. Drawn at its own brightness, not by the lamps.
    /// </summary>
    public static Canvas WindowGlow()
    {
        Rgba pane = C(0xD8A858), bar = C(0x2A2018), dim = C(0xA87838);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int px = x % 16, py = y % 16;
            if (px < 2 || py < 2)
            {
                return bar;
            }

            return pane.Mixed(dim, Math.Clamp((py - 2) / 14f + (Noise.Hash(x / 16, y / 16, 335) - 0.5f) * 0.5f, 0f, 1f));
        }).Quantise(Join(Ramp(pane, 4, 0.76f, 1f), [bar]));
    }

    /// <summary>A clipped hedge: small leaves, close and dark, nothing showing through.</summary>
    public static Canvas Hedge()
    {
        Rgba leaf = C(0x1C3420), lit = C(0x2E5030), deep = C(0x0E1C12);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float clump = Noise.Cloud(x, y, S, 4, 316) * 0.6f + Noise.Grain(x, y, S, 317) * 0.4f;
            return clump > 0.62f ? lit : clump < 0.34f ? deep : leaf.Scaled(0.9f + 0.2f * Noise.Cloud(x, y, S, 16, 318));
        }).Quantise(Join(Ramp(leaf, 3, 0.88f, 1.12f), [lit, deep]));
    }
}
