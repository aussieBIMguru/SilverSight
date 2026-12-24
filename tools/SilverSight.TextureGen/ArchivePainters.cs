using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// The Registry's own furniture (ARCHIVE): ranks of card drawers, shelves of box files, and the brass
/// plate over the public counter. All original designs.
/// </summary>
internal static class ArchivePainters
{
    private const int S = 64;

    /// <summary>
    /// The front of a card cabinet: four drawers across and eight down in oak, each with a brass pull
    /// and a label. It tiles both ways, so a rank of them is any length and any height.
    /// </summary>
    public static Canvas CardIndex()
    {
        Rgba oak = C(0x6A4A2A), seam = C(0x2E1E10), lit = C(0x8A6438), brass = C(0xC0A050), card = C(0xDCD6C0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(oak, x, y, S, 16, 371, 0.07f));
        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                int px = column * 16, py = row * 8;
                canvas.Rect(px, py, 16, 1, seam).Rect(px, py, 1, 8, seam).Rect(px + 1, py + 1, 14, 1, lit);
                canvas.Rect(px + 4, py + 2, 8, 2, card).Rect(px + 6, py + 5, 4, 2, brass).Rect(px + 6, py + 6, 4, 1, brass.Scaled(0.7f));
            }
        }

        return canvas.Quantise(Join(Ramp(oak, 5, 0.6f, 1.3f), [seam, brass, brass.Scaled(0.7f), card]));
    }

    /// <summary>
    /// A ventilation grille: a pressed steel frame with a screw at each corner and nine louvres, each a
    /// lit lip over a dark slot. What the book lift's hatches are faced with.
    /// </summary>
    public static Canvas VentGrille()
    {
        Rgba steel = C(0x6A7076), lit = C(0x9AA2A8), dark = C(0x24272A), slot = C(0x0C0D0E), screw = C(0x3A3E42);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 381, 0.05f));
        canvas.Rect(0, 0, S, 2, lit).Rect(0, 0, 2, S, lit).Rect(0, S - 2, S, 2, dark).Rect(S - 2, 0, 2, S, dark);
        canvas.Rect(6, 6, S - 12, S - 12, dark);
        for (int louvre = 0; louvre < 9; louvre++)
        {
            int y = 8 + louvre * 5 + (louvre > 4 ? 3 : 0);
            canvas.Rect(8, y, S - 16, 1, lit).Rect(8, y + 1, S - 16, 1, steel).Rect(8, y + 2, S - 16, 2, slot);
        }

        foreach ((int x, int y) in ((int, int)[])[(3, 3), (S - 5, 3), (3, S - 5), (S - 5, S - 5)])
        {
            canvas.Rect(x, y, 2, 2, screw);
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.7f, 1.2f), [lit, dark, slot, screw]));
    }

    /// <summary>
    /// A tall building across the roofs at night: dark stone in bays, most windows black and a few lit
    /// yellow, some blinds half down. Tiles both ways, so a tower is any size.
    /// </summary>
    public static Canvas TowerNight()
    {
        Rgba stone = C(0x1C1E26), pier = C(0x14151B), pane = C(0x0A0B10), glow = C(0xD8B45A), dim = C(0x7A6432), sill = C(0x2A2C36);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(stone, x, y, S, 16, 382, 0.05f));
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                int px = column * 16, py = row * 16;
                canvas.Rect(px, py, 2, 16, pier);
                float pick = Noise.Hash(column, row, 383);
                Rgba window = pick > 0.86f ? glow : pick > 0.76f ? dim : pane;
                canvas.Rect(px + 5, py + 3, 8, 9, window).Rect(px + 4, py + 12, 10, 1, sill);
                if (pick > 0.76f && Noise.Hash(column, row, 384) > 0.5f)
                {
                    canvas.Rect(px + 5, py + 3, 8, 4, window.Scaled(0.55f));
                }

                canvas.Rect(px + 8, py + 3, 1, 9, pier);
            }
        }

        return canvas.Quantise(Join(Ramp(stone, 4, 0.6f, 1.3f), [pier, pane, glow, dim, sill, glow.Scaled(0.55f), dim.Scaled(0.55f)]));
    }

    /// <summary>
    /// A wall of surveillance monitors: three across and three down in a steel rack, each a grey-green
    /// picture of a corridor or a door, with scan lines, and one showing nothing but snow.
    /// </summary>
    public static Canvas Monitors()
    {
        Rgba rack = C(0x2A2C30), edge = C(0x4A4E54), tube = C(0x5E7A6A), dark = C(0x26342C), light = C(0x9CC0A8), lamp = C(0xC03020);
        Canvas canvas = new(S, S, rack);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                int px = 2 + column * 21, py = 2 + row * 21;
                canvas.Rect(px - 1, py - 1, 20, 19, edge).Rect(px, py, 18, 15, dark);
                int kind = (row * 3 + column) % 4;
                for (int y = 0; y < 15; y++)
                {
                    for (int x = 0; x < 18; x++)
                    {
                        bool on = kind switch
                        {
                            0 => Math.Abs(x - 9) < 2 + y / 3,
                            1 => x > 5 && x < 12 && y > 3,
                            2 => Noise.Hash(x + column * 31, y + row * 17, 385) > 0.5f,
                            _ => y > 9 || (x > 12 && y > 4),
                        };
                        if (on)
                        {
                            canvas.Rect(px + x, py + y, 1, 1, y % 2 == 0 ? tube : light.Mixed(tube, 0.6f));
                        }
                    }
                }

                canvas.Rect(px + 15, py + 16, 2, 1, lamp);
            }
        }

        return canvas.Quantise([rack, edge, tube, dark, light, lamp, light.Mixed(tube, 0.6f)]);
    }

    /// <summary>
    /// A shelf of box files seen spine-on: three shelves to the tile, the boxes in buff, grey and a
    /// faded green, each with a white label and a finger hole. Tiles both ways.
    /// </summary>
    public static Canvas BoxFiles()
    {
        Rgba board = C(0x3A3A40), shadow = C(0x18181C), label = C(0xE0DCCC), hole = C(0x101012);
        Rgba[] boxes = [C(0x9A8A64), C(0x6E7478), C(0x5E7260), C(0x8A7A5A), C(0x7A6A54)];
        Canvas canvas = new(S, S, shadow);
        for (int shelf = 0; shelf < 3; shelf++)
        {
            int top = shelf * 21 + (shelf == 2 ? 1 : 0);
            canvas.Rect(0, top + 19, S, 2, board);
            int x = 0, n = shelf * 7;
            while (x < S)
            {
                int width = 5 + (int)(Noise.Hash(n, shelf, 372) * 3f);
                width = Math.Min(width, S - x);
                Rgba box = boxes[(int)(Noise.Hash(n, shelf, 373) * boxes.Length) % boxes.Length];
                int height = 16 + (int)(Noise.Hash(n, shelf, 374) * 3f);
                canvas.Rect(x, top + 19 - height, width, height, box).Rect(x, top + 19 - height, 1, height, box.Scaled(0.7f));
                if (width >= 5)
                {
                    canvas.Rect(x + 1, top + 19 - height + 3, width - 2, 5, label).Rect(x + width / 2, top + 14, 1, 2, hole);
                }

                x += width;
                n++;
            }
        }

        List<Rgba> palette = [shadow, board, label, hole];
        foreach (Rgba box in boxes)
        {
            palette.Add(box);
            palette.Add(box.Scaled(0.7f));
        }

        return canvas.Quantise([.. palette]);
    }

    /// <summary>
    /// The plate over the counter: brass, with a line of engraved marks that are no alphabet's and a
    /// small device of a sparrow's wing between two rules.
    /// </summary>
    public static Canvas SignRegistry()
    {
        Rgba brass = C(0xB89848), dark = C(0x4A3A14), lit = C(0xDCC070);
        Canvas canvas = new Canvas(64, 16).Paint((x, y) => Worn(brass, x, y, 64, 8, 375, 0.05f));
        canvas.Rect(0, 0, 64, 1, lit).Rect(0, 15, 64, 1, dark).Rect(0, 0, 1, 16, lit).Rect(63, 0, 1, 16, dark);
        canvas.Rect(4, 3, 56, 1, dark).Rect(4, 12, 56, 1, dark);
        for (int i = 0; i < 6; i++)
        {
            int x = 6 + i * 7 + (i > 2 ? 12 : 0);
            canvas.Rect(x, 5, 1, 6, dark).Rect(x, 5, 4, 1, dark).Rect(x + (i % 3), 8, 3, 1, dark);
            if (i % 2 == 0)
            {
                canvas.Rect(x + 4, 5, 1, 6, dark);
            }
        }

        canvas.Rect(29, 6, 5, 1, dark).Rect(30, 7, 4, 1, dark).Rect(31, 8, 3, 1, dark).Rect(32, 9, 2, 1, dark);
        return canvas.Quantise(Join(Ramp(brass, 5, 0.7f, 1.2f), [dark, lit]));
    }
}