using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// What dresses the residence's rooms: brass for chandeliers and candlesticks, three pictures in gilt
/// frames, a panelled door and a glazed one, and the house's own flag. All invented: the pictures are of
/// nowhere and nobody, and the flag is no country's.
/// </summary>
internal static class DressingPainters
{
    private const int S = 64;

    private static readonly Rgba Gilt = C(0xB89A48), GiltDark = C(0x6E5A26), GiltLit = C(0xE0C878);

    /// <summary>Polished brass: warm, with soft bright bands as if turned on a lathe.</summary>
    public static Canvas Brass()
    {
        Rgba brass = C(0xA88838);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            float band = y % 8 is 2 or 3 ? 1.35f : y % 8 == 7 ? 0.7f : 1f;
            return Worn(brass, x, y, 32, 8, 340, 0.08f).Scaled(band);
        }).Quantise(Ramp(brass, 6, 0.66f, 1.4f));
    }

    /// <summary>Polished dark wood for furniture: a long straight grain with a soft shine, no joints.</summary>
    public static Canvas WoodPolished()
    {
        Rgba wood = C(0x4E2E1C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Stretched(x, y, S, 32, 3, 346), figure = Noise.Cloud(x, y, S, 16, 347);
            return wood.Scaled(0.84f + 0.3f * grain + 0.1f * (figure - 0.5f));
        }).Quantise(Ramp(wood, 7, 0.78f, 1.22f));
    }

    /// <summary>Puts a gilt frame five pixels wide round a picture.</summary>
    private static Canvas Framed(Canvas canvas)
    {
        canvas.Change((x, y, colour) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            return edge >= 5 ? colour : edge is 0 or 4 ? GiltDark : edge == 2 ? GiltLit : Gilt;
        });
        return canvas;
    }

    /// <summary>A landscape: a dusk sky over two ranges of hills, a lake, and one dark tree.</summary>
    public static Canvas PaintingLandscape()
    {
        Rgba sky = C(0x7A8AA0), glow = C(0xC8A070), far = C(0x4A5A6A), near = C(0x2E4030), water = C(0x5A7088), tree = C(0x18241A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float ridgeFar = 30f + 5f * MathF.Sin(x * 0.16f) + 3f * MathF.Sin(x * 0.41f + 1f);
            float ridgeNear = 42f + 4f * MathF.Sin(x * 0.11f + 2f) + 2f * MathF.Sin(x * 0.5f);
            if (y > ridgeNear)
            {
                return y > 50 && x > 18 && x < 52 ? water.Scaled(0.9f + 0.2f * Noise.Hash(x, y / 2, 341)) : near;
            }

            return y > ridgeFar ? far : sky.Mixed(glow, Math.Clamp((y - 8f) / 22f, 0f, 1f));
        });
        canvas.Rect(13, 30, 2, 18, tree).Disc(14f, 28f, 6f, tree).Disc(10f, 32f, 4f, tree);
        return Framed(canvas).Quantise(Join(Ramp(sky, 3, 0.9f, 1.1f), [glow, far, near, water, water.Scaled(1.1f), tree, Gilt, GiltDark, GiltLit]));
    }

    /// <summary>A portrait of nobody: a figure in dark clothes with a pale sash against a brown ground.</summary>
    public static Canvas PaintingPortrait()
    {
        Rgba ground = C(0x3A2A20), coat = C(0x1E2230), skin = C(0xB08A6A), sash = C(0x8A2A2A), hair = C(0x5A5048);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(ground, x, y, S, 16, 342, 0.12f));
        canvas.Disc(32f, 52f, 19f, coat).Rect(13, 52, 38, 12, coat);
        canvas.Disc(32f, 24f, 8.5f, skin).Rect(28, 30, 8, 6, skin.Scaled(0.85f));
        canvas.Disc(32f, 18f, 8f, hair).Rect(25, 20, 14, 3, skin);
        for (int i = 0; i < 26; i++)
        {
            canvas.Rect(22 + i, 36 + i, 5, 1, sash);
        }

        canvas.Rect(29, 24, 2, 1, hair).Rect(34, 24, 2, 1, hair).Rect(31, 28, 3, 1, skin.Scaled(0.7f));
        return Framed(canvas).Quantise(Join(Ramp(ground, 3, 0.85f, 1.15f), [coat, skin, skin.Scaled(0.85f), skin.Scaled(0.7f), sash, hair, Gilt, GiltDark, GiltLit]));
    }

    /// <summary>A still life: a bowl of fruit and a bottle on a cloth, against the dark.</summary>
    public static Canvas PaintingStill()
    {
        Rgba ground = C(0x221C18), cloth = C(0x8A8470), bowl = C(0x5A6A78), red = C(0xA03A2A), yellow = C(0xC0A040), green = C(0x2A4A30);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 44 ? cloth.Scaled(0.9f + 0.15f * Noise.Hash(x / 6, 0, 343)) : ground);
        canvas.Rect(44, 16, 6, 28, green).Rect(45, 10, 4, 7, green).Rect(46, 18, 1, 20, green.Scaled(1.8f));
        canvas.Disc(26f, 36f, 7f, red).Disc(34f, 34f, 6f, yellow).Disc(20f, 35f, 5f, yellow).Disc(29f, 30f, 5f, red.Scaled(0.8f));
        canvas.Rect(12, 38, 30, 7, bowl).Rect(16, 45, 22, 2, bowl.Scaled(0.7f)).Rect(12, 38, 30, 1, bowl.Scaled(1.3f));
        return Framed(canvas).Quantise(Join(Ramp(cloth, 3, 0.9f, 1.05f), [ground, bowl, bowl.Scaled(0.7f), bowl.Scaled(1.3f), red, red.Scaled(0.8f), yellow, green, green.Scaled(1.8f), Gilt, GiltDark, GiltLit]));
    }

    /// <summary>A panelled door of dark polished wood: six raised panels and a brass knob.</summary>
    public static Canvas DoorPanel()
    {
        Rgba wood = C(0x4A2C1C), groove = C(0x24140C), lit = C(0x6A4428);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(wood, x / 2 * 2, y, S, 16, 344, 0.1f));
        foreach ((int px, int py, int w, int h) in new[] { (6, 5, 22, 14), (36, 5, 22, 14), (6, 23, 22, 18), (36, 23, 22, 18), (6, 45, 22, 14), (36, 45, 22, 14) })
        {
            canvas.Panel(px, py, w, h, wood.Scaled(1.06f), groove, lit);
        }

        canvas.Rect(0, 0, S, 1, groove).Rect(0, 0, 1, S, groove).Rect(S - 1, 0, 1, S, groove).Rect(31, 0, 2, S, groove);
        canvas.Disc(54f, 33f, 2.6f, Gilt).Disc(53.5f, 32.5f, 1f, GiltLit);
        return canvas.Quantise(Join(Ramp(wood, 6, 0.8f, 1.2f), [groove, lit, Gilt, GiltLit]));
    }

    /// <summary>A glazed garden door: white-painted bars, eight panes with the night behind them, a brass handle.</summary>
    public static Canvas DoorFrench()
    {
        Rgba paint = C(0xC8C4B4), shade = C(0x8E8A7C), night = C(0x141C2A), glint = C(0x3A4A60);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            int px = (x - 6) % 26, py = (y - 5) % 14;
            bool pane = x >= 6 && x < 58 && y >= 5 && y < 47 && px is >= 2 and < 24 && py is >= 2 and < 12 && (x < 30 || x >= 34);
            if (!pane)
            {
                return x is 31 or 32 ? shade : paint;
            }

            return (x + y) % 23 < 2 ? glint : night;
        });
        canvas.Panel(6, 49, 22, 11, paint, shade, paint.Scaled(1.06f)).Panel(36, 49, 22, 11, paint, shade, paint.Scaled(1.06f));
        canvas.Rect(34, 30, 2, 6, Gilt);
        return canvas.Quantise([paint, paint.Scaled(1.06f), shade, night, glint, Gilt]);
    }

    /// <summary>
    /// The house's flag, which is no country's: a dark red field, a gold ring in the middle, and a gold
    /// bar above and below it.
    /// </summary>
    public static Canvas FlagHouse()
    {
        Rgba field = C(0x6A1A22);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => field.Scaled(0.88f + 0.24f * Noise.Stretched(x, y, S, 8, 32, 345)));
        canvas.Rect(8, 10, 48, 4, Gilt).Rect(8, 50, 48, 4, Gilt).Disc(32f, 32f, 11f, Gilt);
        canvas.Disc(32f, 32f, 7f, field);
        return canvas.Quantise(Join(Ramp(field, 4, 0.86f, 1.14f), [Gilt]));
    }
}
