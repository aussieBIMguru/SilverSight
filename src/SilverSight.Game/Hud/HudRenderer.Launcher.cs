using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Hud;

// The launcher's sight (QUARRY; Gavin, 28 Dec 2026: "a sighted aiming system with a lock on that homes the missile if we
// focus on it long enough"): a wide window, a ring to hold a thing in, and a bracket that closes round it.
public sealed partial class HudRenderer
{
    /// <summary>How wide the bracket stands when it first has hold of something and when it is locked, in low-res pixels from its middle.</summary>
    public const float BracketOpen = 30f, BracketShut = 11f;

    /// <summary>The ring in the middle of the sight, as a share of the picture's height: about what the sim calls near enough at its first zoom.</summary>
    private const float RingShare = 0.143f;

    private static readonly Color SightInk = new(120, 226, 130), LockInk = new(255, 74, 48);

    private void DrawLauncherSight(HudCanvas canvas, in HudState state)
    {
        // The window: the picture in a frame with cut corners.
        int w = canvas.Width, h = canvas.Height, side = w * 9 / 100, lip = h * 7 / 100, cut = h * 12 / 100;
        for (int y = 0; y < h; y++)
        {
            int edge = Math.Min(y, h - 1 - y);
            int blind = edge < lip ? w / 2 : side + Math.Max(0, cut - (edge - lip));
            canvas.Rect(0, y, blind, 1, Color.Black);
            canvas.Rect(w - blind, y, blind, 1, Color.Black);
        }

        int cx = w / 2, cy = h / 2, ring = (int)(h * RingShare), gap = ring / 3;
        bool locked = state.LockShare >= 1f;
        Color ink = locked ? LockInk : SightInk;

        // A ring, in dots, and four ticks towards it.
        for (int i = 0; i < 48; i++)
        {
            float turn = i * MathF.Tau / 48f;
            canvas.Rect(cx + (int)MathF.Round(MathF.Cos(turn) * ring), cy + (int)MathF.Round(MathF.Sin(turn) * ring), 1, 1, ink);
        }

        canvas.Rect(cx - ring - gap, cy, gap, 1, ink);
        canvas.Rect(cx + ring + 1, cy, gap, 1, ink);
        canvas.Rect(cx, cy - ring - gap, 1, gap, ink);
        canvas.Rect(cx, cy + ring + 1, 1, gap, ink);
        canvas.Rect(cx, cy, 1, 1, ink);

        int line = h - lip - PixelFont.LineHeight - 4;
        if (state.LockShare <= 0f)
        {
            Say(canvas, state.Magazine > 0 ? "HOLD IT IN THE RING" : state.Reserve > 0 ? "RELOADING" : "NO ROCKETS LEFT", cx, line, SightInk * 0.8f);
            return;
        }

        // The bracket, on the thing itself: it closes as the sight takes hold.
        Vector2 at = CrosshairPixel(state with { CrosshairTangents = state.LockTangents }, w, h);
        int reach = (int)MathHelper.Lerp(BracketOpen, BracketShut, state.LockShare), arm = Math.Max(4, reach / 3), bx = (int)at.X, by = (int)at.Y;
        if (!locked || state.Calm || (int)(state.Seconds * 10f) % 2 == 0)
        {
            foreach (int sx in (int[])[-1, 1])
            {
                foreach (int sy in (int[])[-1, 1])
                {
                    int x = bx + sx * reach, y = by + sy * reach;
                    canvas.Rect(sx < 0 ? x : x - arm + 1, y, arm, 1, ink);
                    canvas.Rect(x, sy < 0 ? y : y - arm + 1, 1, arm, ink);
                }
            }
        }

        // How far it has got, how far off the thing is, and when to fire.
        const int bar = 40;
        canvas.Rect(cx - bar / 2 - 1, line - 7, bar + 2, 4, Shadow);
        canvas.Rect(cx - bar / 2, line - 6, (int)(bar * state.LockShare), 2, ink);
        _text.Clear().Append(locked ? "LOCKED  " : "LOCKING  ").Append((int)state.LockMetres).Append(" M");
        canvas.Text(_text, cx - _text.Length * PixelFont.Advance / 2, line, ink);
    }

    private void Say(HudCanvas canvas, string words, int cx, int y, Color ink)
    {
        _text.Clear().Append(words);
        canvas.Text(_text, cx - _text.Length * PixelFont.Advance / 2, y, ink);
    }
}