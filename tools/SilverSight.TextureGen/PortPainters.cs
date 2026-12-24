using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// What makes SHIPYARD's quay a port and not a floor (R29): a yard gate, standing water, paint on the
/// concrete, the doors and boards of containers, tyres hung as fenders, a ship's boot-topping, and the
/// lights of things too far off to be anything else. All original designs. Those named <c>_glow</c> are
/// drawn at their own brightness.
/// </summary>
internal static class PortPainters
{
    private const int S = 64;

    /// <summary>A yard gate: a steel frame, a mid rail, wire mesh you see through, and a striped board across it.</summary>
    public static Canvas GateMesh()
    {
        Rgba steel = C(0x565C60), light = C(0x8A9296), wire = C(0x70787C), yellow = C(0xC8A020), black = C(0x1C1C1A);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if ((x + y) % 6 == 0 || (x - y + S) % 6 == 0)
                {
                    canvas[x, y] = wire;
                }
            }
        }

        canvas.Rect(0, 0, S, 4, steel).Rect(0, S - 4, S, 4, steel).Rect(0, 0, 4, S, steel).Rect(S - 4, 0, 4, S, steel).Rect(30, 0, 4, S, steel);
        canvas.Rect(0, 0, S, 1, light).Rect(0, 0, 1, S, light).Rect(30, 0, 1, S, light);
        for (int y = 26; y < 36; y++)
        {
            for (int x = 4; x < S - 4; x++)
            {
                canvas[x, y] = (x + y) / 6 % 2 == 0 ? yellow : black;
            }
        }

        return canvas.Quantise([steel, light, wire, yellow, black]);
    }

    /// <summary>Standing water on the quay: a dark pool with an uneven edge and the lamps' light lying on it in streaks.</summary>
    public static Canvas Puddle()
    {
        Rgba water = C(0x1E2630), deep = C(0x141A22), sheen = C(0x9AA8B8), warm = C(0xB08A4A);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 31.5f) / 30f, dy = (y - 31.5f) / 22f;
                float edge = 1f + (Noise.Grain(x / 6, y / 6, S / 6, 811) - 0.5f) * 0.6f;
                float far = dx * dx + dy * dy;
                if (far > edge)
                {
                    continue;
                }

                bool streak = y % 9 == 3 && Noise.Hash(x / 5, y / 9, 812) > 0.55f;
                canvas[x, y] = streak ? (Noise.Hash(y / 9, 3, 813) > 0.6f ? warm : sheen) : far > edge * 0.8f ? water : deep;
            }
        }

        return canvas.Quantise([water, deep, sheen, warm]);
    }

    /// <summary>Yellow paint on concrete, worn: the line along a quay's edge, a lane's dashes.</summary>
    public static Canvas QuayPaint()
    {
        Rgba paint = C(0xB8962A), worn = C(0x6E6C5C), chip = C(0x54585C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float wear = Noise.Grain(x / 3, y / 3, S / 3, 821);
            return wear > 0.82f ? chip : wear > 0.66f ? worn : Worn(paint, x, y, S, 8, 822, 0.1f);
        }).Quantise(Join(Ramp(paint, 4, 0.75f, 1.1f), [worn, chip]));
    }

    /// <summary>A berth number stencilled on the quay in white: two block figures and a bar under them, the concrete showing between.</summary>
    public static Canvas QuayNumber()
    {
        Rgba white = C(0xC8C8BC), worn = C(0x8E9088);
        Canvas canvas = new(S, S, Rgba.Clear);
        void Block(int x, int y, int w, int h)
        {
            for (int py = y; py < y + h; py++)
            {
                for (int px = x; px < x + w; px++)
                {
                    if (Noise.Hash(px / 2, py / 2, 831) < 0.85f)
                    {
                        canvas[px, py] = Noise.Hash(px, py, 832) > 0.7f ? worn : white;
                    }
                }
            }
        }

        // A "1" and a squared "4": enough to be read as figures.
        Block(10, 8, 7, 36);
        Block(26, 8, 7, 20);
        Block(26, 24, 26, 7);
        Block(42, 8, 7, 36);
        Block(8, 50, 48, 6);
        return canvas.Quantise([white, worn]);
    }

    /// <summary>The door end of a red container.</summary>
    public static Canvas ContainerDoorsRed() => ContainerDoors(C(0x7E2A22), 841);

    /// <summary>Of a blue one.</summary>
    public static Canvas ContainerDoorsBlue() => ContainerDoors(C(0x24467A), 842);

    /// <summary>Of a green one.</summary>
    public static Canvas ContainerDoorsGreen() => ContainerDoors(C(0x2E5E44), 843);

    /// <summary>Of a rusted one.</summary>
    public static Canvas ContainerDoorsRust() => ContainerDoors(C(0x6A4630), 844);

    /// <summary>
    /// A container's door end: two leaves, four locking bars from top to bottom with their handles, the
    /// frame round them, a white block of code figures on the right leaf and a warning diamond on the left.
    /// </summary>
    private static Canvas ContainerDoors(Rgba paint, int seed)
    {
        Rgba frame = paint.Scaled(0.5f), bar = C(0x8A8E90), dark = paint.Scaled(0.32f), white = C(0xD8D4C4), rust = C(0x5A3420), orange = C(0xC86A1E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float shade = y % 8 switch { 0 => 0.7f, 1 => 0.88f, 6 or 7 => 0.85f, _ => 1.05f };
            bool flaking = Noise.Grain(x / 2, y / 2, S / 2, seed) > 0.9f || (y > S - 16 && Noise.Hash(x / 2, 1, seed + 1) > 0.8f);
            return flaking ? rust.Scaled(shade) : Worn(paint, x, y, S, 16, seed + 2, 0.08f).Scaled(shade);
        });
        canvas.Rect(0, 0, S, 3, frame).Rect(0, S - 4, S, 4, frame).Rect(0, 0, 3, S, frame).Rect(S - 3, 0, 3, S, frame).Rect(31, 3, 2, S - 7, dark);
        foreach (int x in (int[])[10, 22, 41, 53])
        {
            canvas.Rect(x, 3, 2, S - 7, bar).Rect(x - 1, 5, 4, 2, dark).Rect(x - 1, S - 8, 4, 2, dark).Rect(x - 4, 38, 6, 2, bar);
        }

        canvas.Rect(44, 10, 8, 3, white).Rect(44, 15, 6, 2, white).Rect(44, 19, 8, 2, white).Rect(44, 23, 5, 2, white);
        for (int row = 0; row < 5; row++)
        {
            canvas.Rect(16 - row, 12 + row, row * 2 + 1, 1, orange).Rect(16 - row, 22 - row, row * 2 + 1, 1, orange);
        }

        return canvas.Quantise(Join(Ramp(paint, 6, 0.55f, 1.15f), Ramp(rust, 3, 0.6f, 1.15f), [frame, bar, dark, white, orange]));
    }

    /// <summary>A shipping line's board on a container's side: white, a dark stripe, a block of lettering.</summary>
    public static Canvas ShippingBoard()
    {
        Rgba white = C(0xC4C2B4), ink = C(0x1E2A3A), stripe = C(0x8A2A20), dirt = C(0x8E8C7E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Grain(x / 2, y / 2, S / 2, 851) > 0.88f ? dirt : Worn(white, x, y, S, 8, 852, 0.05f));
        canvas.Rect(0, 0, S, 2, ink).Rect(0, S - 2, S, 2, ink).Rect(0, 0, 2, S, ink).Rect(S - 2, 0, 2, S, ink);
        canvas.Rect(4, 44, S - 8, 8, stripe);
        int at = 6;
        foreach (int wide in (int[])[8, 6, 8, 5, 8, 7])
        {
            canvas.Rect(at, 12, wide, 22, ink);
            canvas.Rect(at + 2, 16, wide - 4, 6, white);
            at += wide + 2;
        }

        return canvas.Quantise(Join(Ramp(white, 3, 0.85f, 1.05f), [ink, stripe, dirt]));
    }

    /// <summary>A lorry tyre hung on a quay wall as a fender: black rubber, a grey worn tread, a dark middle.</summary>
    public static Canvas RubberTyre()
    {
        Rgba rubber = C(0x1E1E20), tread = C(0x3A3C40), hole = C(0x08080A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = (x % 32) - 15.5f, dy = (y % 32) - 15.5f, far = MathF.Sqrt(dx * dx + dy * dy);
            return far < 6f ? hole : far < 14f ? ((int)(MathF.Atan2(dy, dx) * 6f + 20f) % 2 == 0 ? tread : rubber) : rubber;
        }).Quantise([rubber, tread, hole]);
    }

    /// <summary>A freighter's boot-topping: red oxide along the waterline, weed and salt on it, white draught marks.</summary>
    public static Canvas ShipBoot()
    {
        Rgba oxide = C(0x5A2620), weed = C(0x2A3A2A), salt = C(0x8A8478), mark = C(0xC0BCAE);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            bool weeded = y > 40 && Noise.Grain(x / 2, y / 3, S / 2, 861) > 0.45f;
            bool salted = y is > 30 and < 42 && Noise.Hash(x, y / 2, 862) > 0.8f;
            return weeded ? weed : salted ? salt : Worn(oxide, x, y, S, 8, 863, 0.1f);
        });
        for (int i = 0; i < 4; i++)
        {
            canvas.Rect(6, 4 + i * 9, 5, 2, mark).Rect(6, 4 + i * 9, 2, 5, mark);
        }

        return canvas.Quantise(Join(Ramp(oxide, 4, 0.7f, 1.15f), [weed, salt, mark]));
    }

    /// <summary>The far side of a harbour at night: black, and the lamps of a town in a ragged line with fewer above.</summary>
    public static Canvas TownFarGlow()
    {
        Rgba night = C(0x0C0E12), roof = C(0x14161C), warm = C(0xD8A858), white = C(0xD8DCE0), red = C(0xC83A28);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Roofs: a skyline that rises and falls in blocks; nothing above it.
            int skyline = 14 + (int)(Noise.Hash(x / 5, 0, 871) * 22f);
            if (y < skyline)
            {
                return Rgba.Clear;
            }

            float chance = y > S - 12 ? 0.9f : 0.955f;
            float roll = Noise.Hash(x, y, 872);
            return roll > chance ? (Noise.Hash(x, y, 873) > 0.85f ? white : Noise.Hash(x, y, 874) > 0.95f ? red : warm) : y == skyline ? roof : night;
        }).Quantise([night, roof, warm, white, red]);
    }

    /// <summary>A ship lying off at night: nothing of her but two rows of lit ports and a lamp or two.</summary>
    public static Canvas ShipLightsGlow()
    {
        Rgba hull = C(0x0A0B0E), warm = C(0xE0B060), white = C(0xE4E8EA);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool port = y % 16 is 6 or 7 && x % 8 is 3 or 4 && Noise.Hash(x / 8, y / 16, 881) > 0.3f;
            bool lamp = y % 32 == 20 && x % 32 == 17;
            return lamp ? white : port ? warm : hull;
        }).Quantise([hull, warm, white]);
    }

    /// <summary>A lamp's own face, white: a floodlight, a masthead light.</summary>
    public static Canvas LampWhiteGlow() => LampFace(C(0xF0F0E0), C(0xB8B49C));

    /// <summary>The same, red: a crane's warning lamp, a port light.</summary>
    public static Canvas LampRedGlow() => LampFace(C(0xF04030), C(0x9A2018));

    /// <summary>The same, green: a starboard light, a channel buoy.</summary>
    public static Canvas LampGreenGlow() => LampFace(C(0x40E070), C(0x208A40));

    private static Canvas LampFace(Rgba bright, Rgba rim) =>
        new Canvas(S, S).Paint((x, y) => x < 6 || y < 6 || x >= S - 6 || y >= S - 6 ? rim : bright).Quantise([bright, rim]);

    /// <summary>A wheelhouse's windows from outside at night: a row of tall panes, dim green-white, between dark mullions.</summary>
    public static Canvas WheelhouseGlow()
    {
        Rgba pane = C(0x9AB8A0), dim = C(0x5A7A66), frame = C(0x14181A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int px = x % 16;
            if (px < 3 || y < 8 || y >= S - 10)
            {
                return frame;
            }

            return y > 34 ? dim : pane;
        }).Quantise([pane, dim, frame]);
    }
}
