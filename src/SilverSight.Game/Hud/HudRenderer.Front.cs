using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Hud;

// The screens outside a mission, as placeholders (R14 P0): a heading, a list, a note and a line of keys, in
// the HUD's own screen colours. The paper they are meant to be (cards, folders, stamps, black bars) is R14's
// later phases; this is what the flow is proven with first.
public sealed partial class HudRenderer
{
    /// <summary>Pixels from one line of a placeholder screen to the next.</summary>
    public const int FrontLinePitch = PixelFont.GlyphHeight + 5;

    private void DrawFront(HudCanvas canvas, in HudState state)
    {
        // Whatever is behind stays, darkened.
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(0, 0, 0, 200));
        IReadOnlyList<string>? lines = state.ScreenLines;
        int count = lines?.Count ?? 0;
        string title = state.ScreenTitle ?? string.Empty;

        if (count == 0)
        {
            // The title: the name large, a rule under it, and what to press.
            const int scale = 4;
            int width = HudCanvas.TextWidth(title.Length, scale);
            int x = (canvas.Width - width) / 2, y = canvas.Height / 2 - 34;
            _text.Clear().Append(title);
            canvas.Text(_text, x + 2, y + 2, Shadow, scale);
            canvas.Text(_text, x, y, ScreenInk, scale);
            canvas.Rect(x, y + PixelFont.GlyphHeight * scale + 6, width, 2, ScreenDim);
            Centred(canvas, state.ScreenNote ?? string.Empty, y + PixelFont.GlyphHeight * scale + 18, ScreenDim);
            return;
        }

        int left = Math.Max(8, (canvas.Width - 52 * PixelFont.Advance) / 2), top = 14;
        _text.Clear().Append(title);
        canvas.Text(_text, left, top, ScreenInk, scale: 2);
        canvas.Rect(left, top + PixelFont.GlyphHeight * 2 + 4, canvas.Width - left * 2, 1, ScreenDim);

        int lineY = top + PixelFont.GlyphHeight * 2 + 12;
        for (int i = 0; i < count; i++)
        {
            string line = lines![i];
            bool picked = i == state.ScreenSelected;
            if (picked)
            {
                canvas.Rect(left - 4, lineY - 2, canvas.Width - left * 2 + 8, PixelFont.GlyphHeight + 4, ScreenDim * 0.55f);
                Line(canvas, ">", left, lineY, ScreenInk);
            }

            // What can't be chosen yet is dimmer; in a list, so is whatever isn't picked.
            bool faint = line.EndsWith("SEALED", StringComparison.Ordinal) || line.EndsWith("NOT BUILT", StringComparison.Ordinal);
            Color ink = picked ? ScreenInk : faint ? ScreenDim * 0.75f : state.ScreenSelected >= 0 ? ScreenDim : ScreenInk;
            DrawBarred(canvas, line, left + PixelFont.Advance * 2, lineY, ink);
            lineY += FrontLinePitch;
        }

        if (!string.IsNullOrEmpty(state.ScreenNote))
        {
            Line(canvas, state.ScreenNote, left, canvas.Height - 38, MarkDone);
        }

        Line(canvas, state.ScreenKeys ?? string.Empty, left, canvas.Height - 20, Ink * 0.6f);
    }

    /// <summary>
    /// Draws a line in which a run of three or more equals signs is a black bar: redaction, in its plainest
    /// form. The letters either side are drawn as letters.
    /// </summary>
    private void DrawBarred(HudCanvas canvas, string line, int x, int y, Color ink)
    {
        int from = line.IndexOf("===", StringComparison.Ordinal);
        if (from < 0)
        {
            Line(canvas, line, x, y, ink);
            return;
        }

        int to = from;
        while (to < line.Length && line[to] == '=')
        {
            to++;
        }

        Line(canvas, line[..from], x, y, ink);
        canvas.Rect(x + from * PixelFont.Advance, y - 1, (to - from) * PixelFont.Advance - 1, PixelFont.GlyphHeight + 2, new Color(0, 0, 0));
        canvas.Rect(x + from * PixelFont.Advance, y - 1, (to - from) * PixelFont.Advance - 1, 1, ScreenDim * 0.5f);
        if (to < line.Length)
        {
            DrawBarred(canvas, new string(' ', to) + line[to..], x, y, ink);
        }
    }
}
