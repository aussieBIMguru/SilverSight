using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A big city on a wet morning in the late nineties (STREETS, R42): one storey each of its kinds of
/// building, a row of shop fronts, its road and pavement in the rain, and its buses. Every name over a
/// door says what the shop sells and nothing else. All original designs.
/// </summary>
internal static partial class StreetsPainters
{
    private const int S = 64;

    /// <summary>Capitals three pixels wide and five high, for the boards over the shops and any other sign.</summary>
    internal static readonly Dictionary<char, string[]> Letters = new()
    {
        ['A'] = ["###", "#.#", "###", "#.#", "#.#"], ['B'] = ["##.", "#.#", "##.", "#.#", "##."], ['C'] = ["###", "#..", "#..", "#..", "###"],
        ['D'] = ["##.", "#.#", "#.#", "#.#", "##."], ['E'] = ["###", "#..", "##.", "#..", "###"], ['F'] = ["###", "#..", "##.", "#..", "#.."],
        ['G'] = ["###", "#..", "#.#", "#.#", "###"], ['H'] = ["#.#", "#.#", "###", "#.#", "#.#"], ['I'] = ["###", ".#.", ".#.", ".#.", "###"],
        ['K'] = ["#.#", "#.#", "##.", "#.#", "#.#"], ['L'] = ["#..", "#..", "#..", "#..", "###"], ['M'] = ["#.#", "###", "###", "#.#", "#.#"],
        ['N'] = ["##.", "#.#", "#.#", "#.#", "#.#"], ['O'] = ["###", "#.#", "#.#", "#.#", "###"], ['P'] = ["###", "#.#", "###", "#..", "#.."],
        ['R'] = ["##.", "#.#", "##.", "#.#", "#.#"], ['S'] = ["###", "#..", "###", "..#", "###"], ['T'] = ["###", ".#.", ".#.", ".#.", ".#."],
        ['U'] = ["#.#", "#.#", "#.#", "#.#", "###"], ['V'] = ["#.#", "#.#", "#.#", "#.#", ".#."], ['W'] = ["#.#", "#.#", "###", "###", "#.#"],
        [' '] = ["...", "...", "...", "...", "..."], ['Y'] = ["#.#", "#.#", ".#.", ".#.", ".#."],
    };

    /// <summary>What stands in a shop's window.</summary>
    internal enum Goods
    {
        /// <summary>Rows of small upright things on shelves: books, records.</summary>
        Rows,
        /// <summary>Round things on trays: bread, flowers.</summary>
        Rounds,
        /// <summary>Two figures in clothes.</summary>
        Dummies,
        /// <summary>Boxes with lit faces: television sets.</summary>
        Screens,
        /// <summary>Nothing: a roller shutter, down.</summary>
        Shutter,
    }

    /// <summary>One shop, pavement to string course: a painted board with a word on it, a lit window, a stall riser and a glazed door at the right.</summary>
    public static Canvas Shop(string word, int board, int ink, Goods goods, int seed)
    {
        Rgba paint = C(board), letters = C(ink), frame = paint.Scaled(0.6f), pier = C(0x5C5A56), lit = C(0xE8D6A4), back = C(0xA08A5C), glass = C(0x2A343C), dark = C(0x14161A);
        Rgba shutter = C(0x7C8084);
        Rgba[] wares = [C(0x8A2C2C), C(0x2C4A7A), C(0xD0B040), C(0x3C6A44), C(0xD8D4C8), C(0x5A3A2A)];
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(pier, x, y, S, 8, seed, 0.1f));

        // The board, a lip over it and its shadow under.
        canvas.Rect(2, 3, 60, 13, paint).Rect(2, 2, 60, 1, paint.Scaled(1.4f)).Rect(2, 16, 60, 1, dark);
        const int scale = 2;
        int width = word.Length * 4 * scale - scale;
        bool small = width > 56;
        int size = small ? 1 : scale;
        width = word.Length * 4 * size - size;
        int left = 32 - width / 2, top = small ? 7 : 5;
        for (int i = 0; i < word.Length; i++)
        {
            string[] rows = Letters[word[i]];
            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    if (rows[row][column] == '#')
                    {
                        canvas.Rect(left + (i * 4 + column) * size, top + row * size, size, size, letters);
                    }
                }
            }
        }

        // Window and door in one frame.
        canvas.Rect(3, 18, 58, 46, frame);
        if (goods == Goods.Shutter)
        {
            for (int y = 19; y < 62; y++)
            {
                canvas.Rect(4, y, 56, 1, shutter.Scaled(y % 3 == 0 ? 0.62f : y % 3 == 1 ? 1.06f : 0.92f));
            }

            return canvas.Rect(4, 60, 56, 2, dark).Quantise(Join(Ramp(pier, 3, 0.8f, 1.1f), Ramp(shutter, 3, 0.62f, 1.06f), [paint, paint.Scaled(1.4f), letters, frame, dark]));
        }

        for (int y = 19; y < 52; y++)
        {
            canvas.Rect(5, y, 37, 1, lit.Mixed(back, (y - 19) / 40f));
        }

        for (int i = 0; i < 10; i++)
        {
            Rgba ware = wares[(int)(Noise.Hash(i, 1, seed) * wares.Length) % wares.Length];
            int x = 6 + i % 5 * 7;
            switch (goods)
            {
                case Goods.Rows:
                    for (int n = 0; n < 6; n++)
                    {
                        canvas.Rect(x + n, 27 + i / 5 * 12, 1, 9 - (int)(Noise.Hash(i, n, seed) * 3f), wares[(int)(Noise.Hash(n, i, seed + 1) * wares.Length) % wares.Length]);
                    }

                    canvas.Rect(5, 37 + i / 5 * 12, 37, 1, frame);
                    break;
                case Goods.Rounds:
                    canvas.Disc(x + 3f, 33f + i / 5 * 11, 2.8f, ware).Rect(5, 37 + i / 5 * 11, 37, 1, frame);
                    break;
                case Goods.Screens:
                    canvas.Rect(x, 27 + i / 5 * 12, 6, 7, dark).Rect(x + 1, 28 + i / 5 * 12, 4, 4, i % 3 == 0 ? C(0x8CC0D8) : C(0x5A84B0)).Rect(5, 35 + i / 5 * 12, 37, 1, frame);
                    break;
                case Goods.Dummies when i < 3:
                    canvas.Disc(12f + i * 11, 26f, 2.4f, C(0xD8C4A8)).Rect(9 + i * 11, 29, 7, 13, ware).Rect(10 + i * 11, 42, 5, 9, ware.Scaled(0.6f));
                    break;
            }
        }

        // Reflections of the street, the riser, and the door with a card hung in it.
        for (int n = 0; n < 12; n++)
        {
            canvas.Rect(10 + n, 46 - n * 2, 2, 1, lit.Scaled(1.1f)).Rect(24 + n, 48 - n * 2, 1, 1, lit.Scaled(1.1f));
        }

        canvas.Rect(4, 52, 39, 10, paint.Scaled(0.8f)).Rect(6, 54, 35, 6, paint);
        canvas.Rect(45, 19, 15, 44, paint.Scaled(0.85f)).Rect(47, 21, 11, 28, glass).Rect(49, 28, 7, 4, C(0xE4E0D4)).Rect(56, 50, 2, 4, C(0xC8A858));
        return canvas.Quantise(Join(Ramp(pier, 2, 0.85f, 1.05f), Ramp(lit, 2, 0.75f, 1.05f), wares, [paint, paint.Scaled(1.4f), letters, frame, glass, dark]));
    }

    /// <summary>One storey of dark brick with a white sash window either side of a pier, a stone sill under each. Tiles both ways.</summary>
    public static Canvas FrontBrick()
    {
        Rgba brick = C(0x6E4236), mortar = C(0x4A3530), stone = C(0x9C988E), sash = C(0xC0BEB6), glass = C(0x26303A), lamp = C(0xC8A860);
        return Storey((x, up) => up % 4 == 0 || (x + up / 4 % 2 * 4) % 8 == 0 ? mortar : Worn(brick, x, up, S, 8, 4201, 0.14f), stone, sash, glass, lamp, 4202, 2, 12)
            .Quantise(Join(Ramp(brick, 4, 0.8f, 1.15f), [mortar, stone, stone.Scaled(0.7f), sash, glass, glass.Scaled(1.5f), lamp]));
    }

    /// <summary>One storey of grey ashlar, streaked with rain, with two tall windows. Tiles both ways.</summary>
    public static Canvas FrontStone()
    {
        Rgba stone = C(0x7E7E7A), joint = C(0x5C5C5A), dressed = C(0xA4A49E), sash = C(0x3A3E42), glass = C(0x2A343E), lamp = C(0xD0B06A);
        return Storey((x, up) => up % 8 == 0 || (x + up / 8 % 2 * 8) % 16 == 0 ? joint : Worn(stone, x, up, S, 16, 4211, 0.1f).Scaled(Noise.Stretched(x, up, S, 4, 32, 4212) > 0.66f ? 0.82f : 1f), dressed, sash, glass, lamp, 4213, 2, 14)
            .Quantise(Join(Ramp(stone, 4, 0.75f, 1.1f), [joint, dressed, dressed.Scaled(0.7f), sash, glass, glass.Scaled(1.5f), lamp]));
    }

    /// <summary>One storey of a slab of flats: stained concrete, a strip of windows from side to side, a panel under them. Tiles both ways.</summary>
    public static Canvas FrontSlab()
    {
        Rgba concrete = C(0x86857F), panel = C(0x5A6A70), glass = C(0x28323A), frame = C(0xA8A8A2), curtain = C(0x8E8672), lamp = C(0xD2B470);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y, bay = x / 16;
            float pick = Noise.Hash(bay, 0, 4221);
            return up < 8 ? Worn(concrete, x, y, S, 8, 4222, 0.12f).Scaled(up == 0 ? 0.6f : 1f)
                : up < 24 ? (x % 32 == 0 ? frame.Scaled(0.7f) : panel.Scaled(Noise.Stretched(x, y, S, 4, 32, 4223) > 0.6f ? 0.85f : 1f))
                : up < 54 ? (x % 16 is 0 or 1 || up is 24 or 53 ? frame : up == 44 ? frame : pick < 0.25f ? lamp.Scaled(up > 44 ? 1f : 0.9f) : pick < 0.55f && up > 34 ? curtain : glass.Scaled((x + up) % 13 == 0 ? 1.5f : 1f))
                : Worn(concrete, x, y, S, 8, 4222, 0.12f).Scaled(Noise.Stretched(x, y, S, 4, 32, 4224) > 0.64f ? 0.8f : 1f);
        }).Quantise(Join(Ramp(concrete, 4, 0.65f, 1.1f), [panel, panel.Scaled(0.85f), glass, glass.Scaled(1.5f), frame, frame.Scaled(0.7f), curtain, lamp, lamp.Scaled(0.9f)]));
    }

    /// <summary>One storey of an office tower: dark glass in a grid of thin mullions, the odd light on. Tiles both ways.</summary>
    public static Canvas FrontOffice()
    {
        Rgba glass = C(0x36444E), sky = C(0x5A6A74), mullion = C(0x20262A), band = C(0x4A5258), lamp = C(0xC8C098);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y, pane = x / 8;
            return up < 12 ? (up is 0 or 11 ? mullion : band.Scaled(x % 8 == 0 ? 0.8f : 1f))
                : x % 8 == 0 ? mullion
                : Noise.Hash(pane, 1, 4231) < 0.2f && up < 60 ? lamp.Scaled(up > 50 ? 1.1f : 0.85f)
                : glass.Mixed(sky, up / 90f + Noise.Hash(pane, 2, 4232) * 0.3f);
        }).Quantise(Join(Ramp(glass, 3, 0.9f, 1.3f), [sky, mullion, band, band.Scaled(0.8f), lamp.Scaled(1.1f), lamp.Scaled(0.85f)]));
    }

    /// <summary>The ground floor where there is no shop: rusticated grey stone, a barred window and a black door.</summary>
    public static Canvas FrontBase()
    {
        Rgba stone = C(0x66645F), joint = C(0x3E3C3A), glass = C(0x20282E), bar = C(0x14161A), door = C(0x1E2428), brass = C(0xB89850);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y % 10 == 0 ? joint : (x + y / 10 % 2 * 10) % 20 == 0 ? joint : Worn(stone, x, y, S, 8, 4241, 0.12f).Scaled(y > 54 ? 0.75f : 1f));
        canvas.Rect(8, 18, 20, 26, stone.Scaled(1.25f)).Rect(10, 20, 16, 22, glass);
        for (int x = 11; x < 26; x += 3)
        {
            canvas.Rect(x, 20, 1, 22, bar);
        }

        canvas.Rect(38, 14, 20, 50, stone.Scaled(1.25f)).Rect(41, 17, 14, 47, door).Rect(43, 20, 10, 16, door.Scaled(1.5f)).Rect(43, 40, 10, 18, door.Scaled(1.5f)).Rect(52, 38, 2, 2, brass);
        return canvas.Quantise(Join(Ramp(stone, 5, 0.7f, 1.25f), [joint, glass, bar, door, door.Scaled(1.5f), brass]));
    }

    /// <summary>A road in the rain: near-black tarmac with long pale smears where it holds the sky. Tiles both ways.</summary>
    public static Canvas TarmacWet()
    {
        Rgba tar = C(0x2C2F33), sheen = C(0x565E66), bright = C(0x78828A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float wet = Noise.Stretched(x, y, S, 16, 8, 4251) * 0.65f + Noise.Cloud(x, y, S, 8, 4252) * 0.35f;
            return wet > 0.68f && (x + y) % 2 == 0 ? bright : wet > 0.58f ? sheen : Worn(tar, x, y, S, 4, 4253, 0.18f);
        }).Quantise(Join(Ramp(tar, 4, 0.8f, 1.25f), [sheen, bright]));
    }

    /// <summary>Paving slabs in the rain, staggered, a few holding water. Tiles both ways.</summary>
    public static Canvas PavingWet()
    {
        Rgba slab = C(0x6C6E6E), joint = C(0x3C3E40), pool = C(0x8A949C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 16, shifted = (x + row % 2 * 16) % S;
            bool onJoint = y % 16 == 0 || shifted % 32 == 0;
            float wet = Noise.Cloud(x, y, S, 16, 4261);
            return onJoint ? joint : wet > 0.68f ? pool : Worn(slab, x, y, S, 8, 4262, 0.1f).Scaled(0.88f + 0.2f * Noise.Hash(shifted / 32, row, 4263));
        }).Quantise(Join(Ramp(slab, 5, 0.8f, 1.15f), [joint, pool]));
    }

    /// <summary>The side of a double-decker, road to upper deck: a black skirt and a wheel, red below the windows, a cream band, lit windows on both decks. Tiles along.</summary>
    public static Canvas BusSide()
    {
        Rgba red = C(0x8E2420), cream = C(0xC8BEA0), glass = C(0x2A343C), frame = C(0x4A1614), skirt = C(0x18191B), lit = C(0xD8CC98), hub = C(0x6A6E72);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y;
            float wx = x - 32, wy = up - 6;
            float wheel = wx * wx + wy * wy;
            return wheel < 9 ? hub : wheel < 49 ? skirt : up < 4 ? skirt : up < 18 ? red.Scaled(up == 17 ? 1.2f : 1f)
                : up < 32 ? (x % 16 < 2 || up is 18 or 31 ? frame : up > 27 ? lit : glass.Scaled((x + up) % 15 < 2 ? 1.6f : 1f))
                : up < 36 ? cream : up < 44 ? red
                : up < 58 ? (x % 16 < 2 || up is 44 or 57 ? frame : up > 53 ? lit : glass.Scaled((x + up) % 15 < 2 ? 1.6f : 1f))
                : red.Scaled(0.9f);
        }).Quantise([red, red.Scaled(1.2f), red.Scaled(0.9f), cream, glass, glass.Scaled(1.6f), frame, skirt, lit, hub]);
    }

    /// <summary>Red paint in the rain: a bus's roof, a telephone box's frame. Tiles both ways.</summary>
    public static Canvas BusRed()
    {
        Rgba red = C(0x86221E);
        return new Canvas(32, 32).Paint((x, y) => Worn(red, x, y, 32, 8, 4271, 0.1f)).Quantise(Ramp(red, 4, 0.85f, 1.15f));
    }

    /// <summary>The side of a plain grey van: ribs, a seam along the middle, a small maker's plate low down, dirt along the bottom. Tiles along.</summary>
    public static Canvas VanSide()
    {
        Rgba grey = C(0x5E666C), seam = C(0x363C40), dirt = C(0x3E3A34), plate = C(0xA8A49A), mark = C(0x24282A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 55 && Noise.Cloud(x, y, S, 8, 4281) > 0.4f ? dirt : x % 16 == 0 ? seam : y == 30 ? seam : Worn(grey, x, y, S, 8, 4282, 0.07f).Scaled(x % 16 == 1 ? 1.2f : 1f));

        // The plate: a circle cut by a line.
        canvas.Rect(36, 44, 9, 8, plate).Disc(40.5f, 48f, 2.6f, mark).Disc(40.5f, 48f, 1.6f, plate).Rect(37, 47, 7, 1, mark);
        return canvas.Quantise(Join(Ramp(grey, 4, 0.85f, 1.2f), [seam, dirt, plate, mark]));
    }

    /// <summary>A van's cab from any side: dark glass above, grey below, a lamp at each edge. Tiles along.</summary>
    public static Canvas VanCab()
    {
        Rgba grey = C(0x5E666C), glass = C(0x20282E), shine = C(0x46525A), black = C(0x16181A), lamp = C(0xD0C8A0);
        return new Canvas(S, S).Paint((x, y) => y < 4 ? grey : y < 28 ? (x < 4 || x >= 60 ? grey : (x + y) % 23 < 3 ? shine : glass) : y is > 40 and < 48 && (x is > 4 and < 13 || x is > 50 and < 59) ? lamp : y > 54 ? black : grey.Scaled(y == 28 ? 1.2f : 1f))
            .Quantise([grey, grey.Scaled(1.2f), glass, shine, black, lamp]);
    }

    /// <summary>Brown seat cloth in ribs. Tiles.</summary>
    public static Canvas VanSeat()
    {
        Rgba cloth = C(0x4A3A2C), rib = C(0x2C2219);
        return new Canvas(S, S).Paint((x, y) => x % 8 == 0 ? rib : Worn(cloth, x, y, S, 8, 4290, 0.08f)).Quantise(Join(Ramp(cloth, 4, 0.85f, 1.15f), [rib]));
    }

    /// <summary>What is under a van, and what is left of one: black frame and dirt. Tiles.</summary>
    public static Canvas VanUnder()
    {
        Rgba dark = C(0x16181A);
        return new Canvas(S, S).Paint((x, y) => Worn(dark, x, y, S, 8, 4291, 0.2f).Scaled(x % 32 < 3 ? 1.5f : 1f)).Quantise(Ramp(dark, 5, 0.7f, 1.6f));
    }

    /// <summary>One wheel, clear round it.</summary>
    public static Canvas CarWheel()
    {
        Rgba tyre = C(0x18191A), wall = C(0x2A2C2E), hub = C(0x8A8E8C), hole = C(0x4A4E50);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Disc(31.5f, 31.5f, 31f, tyre).Disc(31.5f, 31.5f, 25f, wall).Disc(31.5f, 31.5f, 16f, hub).Disc(31.5f, 31.5f, 4f, hole);
        return canvas.Quantise([tyre, wall, hub, hole]);
    }

    /// <summary>An awning in broad stripes, dull with rain.</summary>
    public static Canvas Awning(int colour)
    {
        Rgba stripe = C(colour), pale = C(0xB4AE9E);
        return new Canvas(32, 32).Paint((x, y) => (x / 8 % 2 == 0 ? stripe : pale).Scaled(y > 27 ? 0.75f : 1f)).Quantise([stripe, stripe.Scaled(0.75f), pale, pale.Scaled(0.75f)]);
    }

    /// <summary>A storey: a wall, a string course at its foot, and tall sash windows, one of them lit.</summary>
    private static Canvas Storey(Func<int, int, Rgba> wall, Rgba stone, Rgba sash, Rgba glass, Rgba lamp, int seed, int windows, int width)
    {
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y, bay = S / windows, inBay = x % bay, from = (bay - width) / 2;
            if (up < 3)
            {
                return up == 0 ? stone.Scaled(0.7f) : stone;
            }

            if (inBay < from - 2 || inBay >= from + width + 2 || up < 14 || up >= 54)
            {
                return wall(x, up);
            }

            bool opening = inBay >= from && inBay < from + width && up >= 17 && up < 51;
            if (!opening)
            {
                return up < 17 || up >= 51 ? stone : wall(x, up);
            }

            bool bar = inBay == from || inBay == from + width - 1 || inBay == from + width / 2 || up is 17 or 34 or 50;
            return bar ? sash : Noise.Hash(x / bay, 3, seed) < 0.35f ? lamp : glass.Scaled((inBay + up) % 11 == 0 ? 1.5f : 1f);
        });
    }
}
