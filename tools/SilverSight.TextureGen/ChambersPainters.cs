using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// The council building of CHAMBERS (R44): a hall of slatted timber and gold, its desks, its great doors. The
/// emblem is our own, a round table with twelve places seen from above: no real body's badge is drawn anywhere.
/// </summary>
internal static class ChambersPainters
{
    private const int S = 64;

    /// <summary>Upright timber slats with dark between them. Tiles both ways.</summary>
    public static Canvas SlatTimber()
    {
        Rgba slat = C(0xA9793F), gap = C(0x2A1B10);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => (x % 8) switch
        {
            0 or 1 => gap,
            2 => slat.Scaled(1.22f),
            7 => slat.Scaled(0.72f),
            _ => Worn(slat.Scaled(0.94f + 0.12f * Noise.Hash(x / 8, 3, 4501)), x, y, S, 16, 4502, 0.07f),
        });
        return canvas.Quantise(Join(Ramp(slat, 6, 0.7f, 1.25f), [gap]));
    }

    /// <summary>A stair going down, and an arrow the same way: white on blue. Square, so it maps one to one onto a square sign.</summary>
    public static Canvas SignStairDown()
    {
        Rgba blue = C(0x1E4E8C), white = C(0xECECE0), edge = C(0x12325A);
        Canvas canvas = new Canvas(32, 32, blue);
        canvas.Rect(0, 0, 32, 2, edge).Rect(0, 30, 32, 2, edge).Rect(0, 0, 2, 32, edge).Rect(30, 0, 2, 32, edge);
        for (int i = 0; i < 5; i++)
        {
            // Each step a tread and the riser under it.
            canvas.Rect(4 + i * 4, 8 + i * 4, 5, 2, white).Rect(8 + i * 4, 8 + i * 4, 1, 5, white);
        }

        canvas.Rect(23, 5, 2, 8, white).Rect(20, 11, 8, 2, white).Rect(22, 13, 4, 2, white);
        return canvas.Quantise([blue, white, edge]);
    }

    /// <summary>The same sign for a stair going up: the steps climb to the right, and the arrow with them.</summary>
    public static Canvas SignStairUp()
    {
        Rgba blue = C(0x1E4E8C), white = C(0xECECE0), edge = C(0x12325A);
        Canvas canvas = new Canvas(32, 32, blue);
        canvas.Rect(0, 0, 32, 2, edge).Rect(0, 30, 32, 2, edge).Rect(0, 0, 2, 32, edge).Rect(30, 0, 2, 32, edge);
        for (int i = 0; i < 5; i++)
        {
            canvas.Rect(4 + i * 4, 25 - i * 4, 5, 2, white).Rect(4 + i * 4, 25 - i * 4, 1, 5, white);
        }

        canvas.Rect(8, 7, 2, 8, white).Rect(5, 7, 8, 2, white).Rect(7, 5, 4, 2, white);
        return canvas.Quantise([blue, white, edge]);
    }

    /// <summary>Beaten gold leaf, laid in squares that never quite match. Tiles both ways.</summary>
    public static Canvas GoldLeaf()
    {
        Rgba gold = C(0xD9A93A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float square = 0.92f + 0.14f * Noise.Hash(x / 16, y / 16, 4503);
            return Worn(gold.Scaled(square * (x % 16 == 0 || y % 16 == 0 ? 0.9f : 1f)), x, y, S, 8, 4504, 0.09f);
        });
        return canvas.Quantise(Ramp(gold, 8, 0.74f, 1.22f));
    }

    /// <summary>The council's emblem: a round table from above with twelve places at it and a star let into the middle, bronze on gold.</summary>
    public static Canvas EmblemCouncil()
    {
        const int size = 64;
        Rgba gold = C(0xD9A93A), bronze = C(0x7A5426), pale = C(0xF0DCA0), dark = C(0x4A3014);
        Canvas canvas = new Canvas(size, size, gold);
        canvas.Disc(32f, 32f, 31.5f, dark).Disc(32f, 32f, 30f, pale).Disc(32f, 32f, 28f, bronze);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * MathF.Tau / 12f;
            canvas.Disc(32f + MathF.Cos(angle) * 23.5f, 32f + MathF.Sin(angle) * 23.5f, 2.7f, pale);
        }

        canvas.Disc(32f, 32f, 18.5f, pale).Disc(32f, 32f, 17f, bronze);
        canvas.Change((x, y, was) =>
        {
            // A star of eight points: four long, four short.
            float dx = x + 0.5f - 32f, dy = y + 0.5f - 32f, away = MathF.Sqrt(dx * dx + dy * dy);
            float turn = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(dy, dx), MathF.PI / 4f)) / (MathF.PI / 8f);
            bool longPoint = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(dy, dx), MathF.PI / 2f)) < MathF.PI / 8f;
            float reach = (longPoint ? 15f : 9.5f) * (1f - turn) + 4f * turn;
            return away < reach ? pale : was;
        });
        return canvas.Quantise([gold, bronze, pale, dark]);
    }

    /// <summary>One great door in two leaves: carved timber panels, a sunburst across the head, long brass handles. Used on the hall's doors and on nothing else.</summary>
    public static Canvas DoorOrnate()
    {
        Rgba wood = C(0x8A4E22), deep = C(0x4A260E), light = C(0xB87838), brass = C(0xE0B848);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(wood, x, y, S, 16, 4505, 0.08f));
        for (int leaf = 0; leaf < 2; leaf++)
        {
            int x0 = leaf * 32;
            canvas.Rect(x0, 0, 1, S, deep).Rect(x0 + 31, 0, 1, S, deep);
            foreach ((int top, int high) in (ReadOnlySpan<(int, int)>)[(20, 17), (41, 18)])
            {
                canvas.Panel(x0 + 4, top, 24, high, wood, deep, light).Panel(x0 + 7, top + 3, 18, high - 6, wood.Scaled(0.88f), light, deep);
                canvas.Disc(x0 + 16f, top + high / 2f, 4.4f, light).Disc(x0 + 16f, top + high / 2f, 2.4f, deep);
            }
        }

        canvas.Change((x, y, was) =>
        {
            float dx = x + 0.5f - 32f, dy = 18f - y, away = MathF.Sqrt(dx * dx + dy * dy);
            return y >= 18 || away > 30f ? was : away < 6f ? brass : (int)(MathF.Atan2(dy, dx) / MathF.PI * 15f) % 2 == 0 ? light : deep;
        });
        canvas.Rect(0, 18, S, 1, deep).Rect(27, 24, 2, 26, brass).Rect(35, 24, 2, 26, brass).Rect(0, 61, S, 3, brass.Scaled(0.75f));
        return canvas.Quantise(Join(Ramp(wood, 5, 0.8f, 1.15f), [deep, light, brass, brass.Scaled(0.75f)]));
    }

    /// <summary>Green-black marble with pale veins: the rostrum. Tiles both ways.</summary>
    public static Canvas MarbleDark()
    {
        Rgba stone = C(0x24342C), vein = C(0x6E8A78);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float wander = Noise.Smooth(x, y, S, 16, 4506) * 18f;
            float line = MathF.Abs(MathF.Sin((x + y + wander) * MathF.Tau / 32f));
            return line < 0.07f ? vein : Worn(stone, x, y, S, 8, 4507, 0.2f);
        });
        return canvas.Quantise(Join(Ramp(stone, 5, 0.75f, 1.35f), [vein]));
    }

    /// <summary>Pale polished maple: the desks' fronts and the frames of the slatted walls. Tiles both ways.</summary>
    public static Canvas MaplePale()
    {
        Rgba wood = C(0xD2A55E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(wood.Scaled(0.95f + 0.1f * Noise.Hash(0, y / 3, 4508)), x, y, S, 32, 4509, 0.05f));
        return canvas.Quantise(Ramp(wood, 6, 0.82f, 1.14f));
    }

    /// <summary>A desk's top: green leather let into maple, a paper and a microphone at each place. Tiles across, a place to a repeat.</summary>
    public static Canvas DeskGreen()
    {
        Rgba wood = C(0xD2A55E), green = C(0x5E8A52), paper = C(0xE8E6DA), black = C(0x1C1C20);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y is < 8 or > 55 ? wood : Worn(green, x, y, S, 8, 4510, 0.07f));
        canvas.Rect(12, 24, 14, 20, paper).Rect(42, 14, 4, 12, black).Rect(40, 24, 8, 6, black);
        return canvas.Quantise(Join(Ramp(green, 4, 0.85f, 1.15f), [wood, paper, black]));
    }

    /// <summary>The interpreters' windows: a long strip of dark glass in black frames, with the hall caught in it. Tiles across.</summary>
    public static Canvas BoothGlass()
    {
        Rgba glass = C(0x10201E), frame = C(0x050607), shine = C(0x2C4A40), glint = C(0x6A8A6A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
            x % 32 < 2 || y < 4 || y > 59 ? frame : (x + y * 2 + (int)(Noise.Hash(x / 32, 1, 4511) * 40f)) % 48 is int band && band < 6 ? shine : band == 7 ? glint : glass);
        return canvas.Quantise([glass, frame, shine, glint]);
    }

    /// <summary>The hall's carpet: sea green, trodden. Tiles both ways.</summary>
    public static Canvas CarpetSea()
    {
        Rgba pile = C(0x3E7464);
        return new Canvas(S, S).Paint((x, y) => Worn(pile.Scaled(0.94f + 0.12f * Noise.Hash(x, y, 4512)), x, y, S, 16, 4513, 0.08f)).Quantise(Ramp(pile, 5, 0.8f, 1.18f));
    }
}