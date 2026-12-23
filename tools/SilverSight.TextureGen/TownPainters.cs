using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// An old town: the front of a tenement, the setts of its street, the felt of its roof, and the insides of
/// its flats: papered walls, panelled doors and plain dark joinery (SAFEHOUSE).
/// </summary>
internal static class TownPainters
{
    private const int S = 64;

    /// <summary>
    /// One bay of a tenement's front, one storey high: stucco, a tall window in a stone surround with a
    /// blind half down, and a string course along the foot. Tiled at a storey's height it makes a whole
    /// street front, floor above floor.
    /// </summary>
    public static Canvas Tenement() => TenementFront(window: true);

    /// <summary>
    /// The same front with no window painted in it: plain stucco over a string course. For the wall the
    /// real windows are in, where painted ones a stride to one side of each real one looked wrong, and
    /// for the walls of a stairwell.
    /// </summary>
    public static Canvas Stucco() => TenementFront(window: false);

    /// <summary>Coal in a heap: black lumps with a dull shine on their upper faces.</summary>
    public static Canvas Coal()
    {
        Rgba black = C(0x101014), lump = C(0x1E1E24), shine = C(0x4A4C56);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float cloud = Noise.Cloud(x, y, S, 6, 131) * 0.6f + Noise.Grain(x, y, S, 132) * 0.4f;
            bool edge = Noise.Cloud(x, (y + 2) % S, S, 6, 131) * 0.6f + Noise.Grain(x, (y + 2) % S, S, 132) * 0.4f < cloud - 0.06f;
            return edge && cloud > 0.5f ? shine : cloud > 0.48f ? lump : black;
        }).Quantise([black, lump, shine]);
    }

    /// <summary>An enamel plate for a landing: white, a black rim, and the floor's number (0 is the ground floor, shown as a G).</summary>
    public static Canvas FloorPlate(int floor)
    {
        Rgba plate = C(0xE8E4D8), ink = C(0x1A1A1E);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y)) < 2 ? ink : plate);

        // Seven strokes, as on a clock: top, upper left, upper right, middle, lower left, lower right, bottom.
        bool[] strokes = floor switch
        {
            1 => [false, false, true, false, false, true, false],
            2 => [true, false, true, true, true, false, true],
            3 => [true, false, true, true, false, true, true],
            _ => [true, true, false, false, true, true, true],
        };
        (int X, int Y, int W, int H)[] where = [(10, 6, 12, 3), (10, 6, 3, 11), (19, 6, 3, 11), (10, 14, 12, 3), (10, 15, 3, 11), (19, 15, 3, 11), (10, 23, 12, 3)];
        for (int i = 0; i < strokes.Length; i++)
        {
            if (strokes[i])
            {
                canvas.Rect(where[i].X, where[i].Y, where[i].W, where[i].H, ink);
            }
        }

        if (floor == 0)
        {
            // A G: the C made above, with a bar in from the right at the middle.
            canvas.Rect(16, 14, 6, 3, ink);
        }

        return canvas.Quantise([plate, ink]);
    }

    private static Canvas TenementFront(bool window)
    {
        Rgba stucco = C(0x8E8474), stone = C(0xB0A894), shadow = C(0x5A5448), glass = C(0x1C262E), blind = C(0x8C7A58), bar = C(0x3A342C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y;
            if (up < 4)
            {
                // The string course, with its shadow under it.
                return up == 0 ? shadow : stone.Scaled(up == 3 ? 1.08f : 1f);
            }

            bool inSurround = window && x >= 17 && x < 47 && up >= 12 && up < 56;
            bool inWindow = window && x >= 20 && x < 44 && up >= 15 && up < 53;
            if (inWindow)
            {
                if (x is 31 or 32 || up is 33 or 34)
                {
                    return bar;
                }

                return up >= 40 ? blind.Scaled(up % 4 == 0 ? 0.85f : 1f) : glass.Scaled(1f + ((x + up) % 11 == 0 ? 0.5f : 0f));
            }

            if (inSurround)
            {
                // A sill that stands proud, and a keystone over the middle.
                return up < 15 ? stone.Scaled(up == 12 ? 0.75f : 1.05f) : up >= 53 && x >= 29 && x < 35 ? stone.Scaled(1.1f) : stone;
            }

            return Worn(stucco, x, y, S, 8, 131, 0.1f).Scaled(Noise.Cloud(x, y, S, 16, 132) > 0.7f ? 0.93f : 1f);
        }).Quantise(Join(Ramp(stucco, 5, 0.85f, 1.1f), Ramp(stone, 3, 0.75f, 1.1f), [shadow, glass, glass.Scaled(1.5f), blind, blind.Scaled(0.85f), bar]));
    }

    /// <summary>Granite setts: small squared stones in courses, each a little different, dark joints between.</summary>
    public static Canvas Cobbles()
    {
        Rgba sett = C(0x6A6860), joint = C(0x34322E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, shifted = (x + (row % 2) * 4) % S, column = shifted / 8;
            bool onJoint = y % 8 == 0 || shifted % 8 == 0;
            return onJoint ? joint : sett.Scaled(0.82f + Noise.Hash(column, row, 133) * 0.36f).Scaled(Noise.Grain(x, y, S, 134) > 0.9f ? 0.9f : 1f);
        }).Quantise(Join(Ramp(sett, 6, 0.75f, 1.2f), [joint]));
    }

    /// <summary>Roofing felt: near black, laid in lapped strips, patched.</summary>
    public static Canvas RoofFelt()
    {
        Rgba felt = C(0x2E3034), lap = C(0x1C1E20), patch = C(0x3C3E40);
        return new Canvas(S, S).Paint((x, y) =>
            y % 16 == 0 ? lap : Noise.Cloud(x, y, S, 16, 135) > 0.74f ? patch : Worn(felt, x, y, S, 4, 136, 0.14f))
            .Quantise(Join(Ramp(felt, 4, 0.8f, 1.2f), [lap, patch]));
    }

    /// <summary>
    /// The wall of a flat, floor to ceiling in one repeat: a skirting, a painted dado to the height of a
    /// window sill with a rail on it, striped paper above to a picture rail, and a plain frieze. Nothing
    /// in it is a ship's or a train's.
    /// </summary>
    public static Canvas Wallpaper()
    {
        Rgba dado = C(0x5E6A5C), rail = C(0x3A3228), paper = C(0xB8AA8C), stripe = C(0xA09070), frieze = C(0xC8C0AC), skirting = C(0x2E261E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int up = S - 1 - y;
            if (up < 3)
            {
                return skirting;
            }

            if (up < 22)
            {
                return Worn(dado, x, y, S, 16, 137, 0.05f);
            }

            if (up < 24)
            {
                return up == 23 ? rail.Scaled(1.4f) : rail;
            }

            if (up < 50)
            {
                // Stripes eight to a repeat, with a small sprig on every other one.
                bool onStripe = x % 8 is 0 or 1;
                bool sprig = x % 16 == 5 && up % 8 is 3 or 4;
                return onStripe ? stripe : sprig ? stripe.Scaled(0.85f) : paper;
            }

            return up < 52 ? rail : up > 61 ? rail.Scaled(1.3f) : frieze;
        }).Quantise(Join(Ramp(dado, 3, 0.92f, 1.06f), [rail, rail.Scaled(1.3f), rail.Scaled(1.4f), paper, stripe, stripe.Scaled(0.85f), frieze, skirting]));
    }

    /// <summary>A house door: four sunk panels, painted a dark green, with a brass knob and a keyhole plate.</summary>
    public static Canvas DoorPanel()
    {
        Rgba paint = C(0x2E4A3C), dark = C(0x1C2E26), light = C(0x4A6A58), brass = C(0xC4A050);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(paint, x, y, S, 16, 138, 0.06f));
        canvas.Rect(0, 0, 2, S, dark).Rect(S - 2, 0, 2, S, dark).Rect(0, 0, S, 2, dark).Rect(0, S - 2, S, 2, dark);
        foreach ((int x, int y, int width, int height) in (ReadOnlySpan<(int, int, int, int)>)[(8, 6, 20, 22), (36, 6, 20, 22), (8, 34, 20, 24), (36, 34, 20, 24)])
        {
            canvas.Panel(x, y, width, height, paint.Scaled(0.9f), dark, light);
        }

        canvas.Disc(52.5f, 31f, 2.4f, brass).Rect(51, 35, 3, 5, brass.Scaled(0.7f));
        return canvas.Quantise(Join(Ramp(paint, 5, 0.6f, 1.3f), [dark, light, brass, brass.Scaled(0.7f)]));
    }

    /// <summary>A worn rug: a dark red field with a border and a lozenge in the middle.</summary>
    public static Canvas Rug()
    {
        Rgba field = C(0x6A2A24), border = C(0x2A2A3A), gold = C(0xA88A4A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            if (edge < 5)
            {
                return edge is 1 or 3 ? gold : border;
            }

            int lozenge = Math.Abs(x - 32) + Math.Abs(y - 32);
            return lozenge is 14 or 15 or 22 ? gold : lozenge < 14 ? border : Worn(field, x, y, S, 4, 141, 0.12f);
        }).Quantise(Join(Ramp(field, 4, 0.8f, 1.15f), [border, gold]));
    }

    /// <summary>A picture in a gilt frame: hills under a pale sky, gone brown with age.</summary>
    public static Canvas Picture()
    {
        Rgba gilt = C(0x9A7A3A), sky = C(0x9AA08C), hill = C(0x4A5238), far = C(0x6E7458), dark = C(0x2A2418);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            if (edge < 6)
            {
                return edge is 0 or 5 ? dark : gilt.Scaled(edge == 2 ? 1.25f : 1f);
            }

            float ridge = 34f + 6f * MathF.Sin(x * 0.2f) + 3f * MathF.Sin(x * 0.53f);
            float nearRidge = 46f + 4f * MathF.Sin(x * 0.31f + 1f);
            return y > nearRidge ? hill : y > ridge ? far : sky.Scaled(1f - (y - 6) * 0.004f);
        }).Quantise(Join(Ramp(gilt, 3, 0.8f, 1.25f), Ramp(sky, 3, 0.85f, 1f), [hill, far, dark]));
    }

    /// <summary>A bank of letter boxes: four brass-flapped doors with a number plate on each.</summary>
    public static Canvas Mailboxes()
    {
        Rgba box = C(0x3E4A44), dark = C(0x1E2622), brass = C(0xB89A4A), plate = C(0xD0C8B0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(box, x, y, S, 8, 142, 0.08f));
        for (int i = 0; i < 4; i++)
        {
            int x = i % 2 * 32, y = i / 2 * 32;
            canvas.Rect(x, y, 32, 1, dark).Rect(x, y, 1, 32, dark).Rect(x + 31, y, 1, 32, dark).Rect(x, y + 31, 32, 1, dark);
            canvas.Rect(x + 6, y + 8, 20, 4, brass).Rect(x + 6, y + 8, 20, 1, brass.Scaled(1.25f)).Rect(x + 12, y + 18, 8, 6, plate).Rect(x + 15, y + 26, 2, 3, dark);
        }

        return canvas.Quantise(Join(Ramp(box, 3, 0.9f, 1.1f), [dark, brass, brass.Scaled(1.25f), plate]));
    }

    /// <summary>Plain dark joinery for furniture: one board, a long grain, a polish on it.</summary>
    public static Canvas Joinery()
    {
        Rgba wood = C(0x4E3220);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, S, 32, 2, 139) * 0.7f + Noise.Stretched(x, y, S, 64, 8, 140) * 0.3f;
            return wood.Scaled(0.8f + grain * 0.4f);
        }).Quantise(Ramp(wood, 6, 0.75f, 1.25f));
    }
}
