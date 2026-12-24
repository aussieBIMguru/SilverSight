using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;

namespace SilverSight.Game.Screens;

/// <summary>
/// The paper kit (R14 P1): the few parts every screen outside a mission is made of. A desk under a lamp,
/// a sheet, a folder, a card, a stamp, a black bar, typed and pencilled words. Cold war office: manila,
/// typewriter, pencil, red stamps. Nothing here knows which screen it is on.
/// </summary>
public static class Paper
{
    /// <summary>Pixels from one typed line to the next.</summary>
    public const int LinePitch = PixelFont.GlyphHeight + 2;

    /// <summary>Typewriter ink, and the same faded.</summary>
    public static readonly Color Ink = new(36, 32, 30);

    /// <inheritdoc cref="Ink"/>
    public static readonly Color Faded = new(104, 96, 86);

    /// <summary>Pencil.</summary>
    public static readonly Color Graphite = new(92, 92, 102);

    /// <summary>Stamp inks.</summary>
    public static readonly Color StampRed = new(176, 42, 36);

    /// <inheritdoc cref="StampRed"/>
    public static readonly Color StampBlue = new(44, 66, 128);

    /// <summary>Paper, card and folder.</summary>
    public static readonly Color Sheet = new(226, 217, 192);

    /// <inheritdoc cref="Sheet"/>
    public static readonly Color Card = new(234, 228, 208);

    /// <inheritdoc cref="Sheet"/>
    public static readonly Color Manila = new(198, 162, 100);

    /// <inheritdoc cref="Sheet"/>
    public static readonly Color ManilaLit = new(218, 184, 122);

    /// <inheritdoc cref="Sheet"/>
    public static readonly Color ManilaDark = new(158, 124, 72);

    /// <summary>Words written on the desk itself: what the keys do.</summary>
    public static readonly Color OnDesk = new(150, 134, 112);

    private static readonly Color Wood = new(46, 33, 25);
    private static readonly Color WoodGrain = new(38, 27, 20);
    private static readonly Color Highlighter = new(236, 204, 84);

    /// <summary>How many letters fit across a width in pixels.</summary>
    public static int Letters(int pixels) => Math.Max(4, pixels / PixelFont.Advance);

    /// <summary>The desk: dark wood, its grain, and the pool of one lamp over the middle.</summary>
    public static void Desk(HudCanvas canvas)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, Wood);
        for (int y = 5; y < canvas.Height; y += 11)
        {
            canvas.Rect(0, y + (y * 7 % 3), canvas.Width, 1, WoodGrain);
        }

        // The lamp: warm light that falls away from the middle of the desk, in a few steps.
        Vector2 middle = new(canvas.Width / 2f, canvas.Height * 0.46f);
        for (int ring = 4; ring >= 1; ring--)
        {
            canvas.TurnedRect(middle, new Vector2(canvas.Width * 0.3f * ring, canvas.Height * 0.32f * ring), 0f, new Color(255, 214, 150) * 0.035f);
        }
    }

    /// <summary>A sheet of paper lying on the desk: its shadow, the sheet, a lit top edge.</summary>
    public static void Page(HudCanvas canvas, Rectangle at, Color paper)
    {
        canvas.Rect(at.X + 2, at.Y + 3, at.Width, at.Height, Color.Black * 0.4f);
        canvas.Rect(at.X, at.Y, at.Width, at.Height, paper);
        canvas.Rect(at.X, at.Y, at.Width, 1, Color.White * 0.25f);
        canvas.Rect(at.X, at.Bottom - 1, at.Width, 1, Color.Black * 0.12f);
        canvas.Rect(at.Right - 1, at.Y, 1, at.Height, Color.Black * 0.1f);
    }

    /// <summary>A manila folder: the body, with a tab standing up from its top edge.</summary>
    public static void Folder(HudCanvas canvas, Rectangle at, int tabLeft, int tabWidth, bool lit = false)
    {
        Color body = lit ? ManilaLit : Manila;
        canvas.Rect(at.X + 2, at.Y + 3, at.Width, at.Height, Color.Black * 0.4f);
        canvas.Rect(at.X + tabLeft, at.Y - 7, tabWidth, 8, body);
        canvas.Rect(at.X + tabLeft, at.Y - 7, tabWidth, 1, Color.White * 0.2f);
        canvas.Rect(at.X, at.Y, at.Width, at.Height, body);
        canvas.Rect(at.X, at.Y, at.Width, 1, Color.White * 0.2f);
        canvas.Rect(at.X, at.Bottom - 2, at.Width, 2, ManilaDark);
    }

    /// <summary>Typed words: real lower case, typewriter ink.</summary>
    public static void Type(HudCanvas canvas, string text, int x, int y, Color? ink = null, int scale = 1) =>
        canvas.Typed(text, x, y, ink ?? Ink, slanted: false, scale);

    /// <summary>Pencilled words: slanted, in graphite.</summary>
    public static void Pencil(HudCanvas canvas, string text, int x, int y, Color? colour = null) =>
        canvas.Typed(text, x, y, colour ?? Graphite, slanted: true);

    /// <summary>Typed lines one under another. Returns the y below the last.</summary>
    public static int Block(HudCanvas canvas, IReadOnlyList<string> lines, int x, int y, int most = int.MaxValue, Color? ink = null)
    {
        for (int i = 0; i < lines.Count && i < most; i++)
        {
            Type(canvas, lines[i], x, y, ink);
            y += LinePitch;
        }

        return y;
    }

    /// <summary>Wraps text to a page's width, keeping its own capitals.</summary>
    public static List<string> Wrap(string text, int letters, string indent = "")
    {
        List<string> lines = [];
        WristComputer.Wrap(text, lines, letters, indent);
        return lines;
    }

    /// <summary>A black bar the length of some letters: redaction.</summary>
    public static void Bar(HudCanvas canvas, int x, int y, int letters) =>
        canvas.Rect(x - 1, y - 1, letters * PixelFont.Advance + 1, PixelFont.GlyphHeight + 2, new Color(14, 13, 13));

    /// <summary>
    /// A rubber stamp: capitals in a ruled box, a little askew, in one ink. The ink is thin: the paper shows
    /// through it.
    /// </summary>
    public static void Stamp(HudCanvas canvas, string text, Vector2 middle, float radians, Color ink, int scale = 1)
    {
        Color thin = ink * 0.82f;
        float halfWidth = HudCanvas.TextWidth(text.Length, scale) / 2f + 4f * scale, halfHeight = PixelFont.GlyphHeight * scale / 2f + 3f * scale;
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        Vector2 Turned(float x, float y) => middle + new Vector2(x * cos - y * sin, x * sin + y * cos);
        Vector2 a = Turned(-halfWidth, -halfHeight), b = Turned(halfWidth, -halfHeight), c = Turned(halfWidth, halfHeight), d = Turned(-halfWidth, halfHeight);
        canvas.Line(a, b, scale, thin);
        canvas.Line(b, c, scale, thin);
        canvas.Line(c, d, scale, thin);
        canvas.Line(d, a, scale, thin);
        canvas.TurnedText(text, middle, radians, thin, scale);
    }

    /// <summary>A paperclip over the top edge of something, at a point.</summary>
    public static void Clip(HudCanvas canvas, int x, int y)
    {
        Color steel = new(150, 156, 164);
        canvas.Rect(x, y - 4, 1, 11, steel);
        canvas.Rect(x + 4, y - 4, 1, 9, steel);
        canvas.Rect(x, y - 5, 5, 1, steel);
        canvas.Rect(x + 2, y - 2, 1, 7, steel);
        canvas.Rect(x + 2, y + 5, 3, 1, steel);
    }

    /// <summary>A highlighter stroke behind a line: what is picked on a typed page.</summary>
    public static void Pick(HudCanvas canvas, int x, int y, int letters) =>
        canvas.Rect(x - 2, y - 1, letters * PixelFont.Advance + 3, PixelFont.GlyphHeight + 2, Highlighter * 0.7f);

    /// <summary>A photograph: a white border, the picture or a grey blank, and a clip at its top.</summary>
    public static Rectangle PhotoFrame(HudCanvas canvas, Rectangle at)
    {
        canvas.Rect(at.X + 1, at.Y + 2, at.Width, at.Height, Color.Black * 0.3f);
        canvas.Rect(at.X, at.Y, at.Width, at.Height, new Color(238, 236, 228));
        Rectangle picture = new(at.X + 3, at.Y + 3, at.Width - 6, at.Height - 6);
        canvas.Rect(picture.X, picture.Y, picture.Width, picture.Height, new Color(58, 62, 66));
        return picture;
    }

    /// <summary>What the keys do, along the foot of the desk.</summary>
    public static void Keys(HudCanvas canvas, string keys) =>
        canvas.Typed(keys, Math.Max(4, (canvas.Width - HudCanvas.TextWidth(keys.Length)) / 2), canvas.Height - 10, OnDesk);

    /// <summary>A note written on the desk in pale pencil, centred: why something can't be done, or what just happened.</summary>
    public static void Note(HudCanvas canvas, string note, int y)
    {
        if (note.Length > 0)
        {
            canvas.Typed(note, Math.Max(4, (canvas.Width - HudCanvas.TextWidth(note.Length)) / 2), y, new Color(226, 206, 150), slanted: true);
        }
    }
}
