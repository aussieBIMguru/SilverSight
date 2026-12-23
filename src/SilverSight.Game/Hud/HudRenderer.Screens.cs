using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Gear;

namespace SilverSight.Game.Hud;

// The panels R8 added: a terminal's menu, a safe's dial, and the list of what is carried.
public sealed partial class HudRenderer
{
    /// <summary>Pixels from one line of a panel to the next.</summary>
    public const int LinePitch = PixelFont.GlyphHeight + 5;

    /// <summary>The dial's radius as a share of the view's height.</summary>
    public const float SafeDialShare = 0.26f;

    private static readonly Color ScreenBack = new(4, 14, 8);
    private static readonly Color ScreenInk = new(90, 232, 128);
    private static readonly Color ScreenDim = new(40, 110, 62);
    private static readonly Color DialFace = new(26, 28, 32);
    private static readonly Color DialMark = new(190, 194, 186);

    /// <summary>
    /// Where a mark on the safe's dial is drawn, as a direction from its middle: the mark under the pointer
    /// is straight up, and the dial turns as its number rises.
    /// </summary>
    /// <param name="mark">The mark, 0 to 39.</param>
    /// <param name="dial">Where the dial stands.</param>
    public static Vector2 DialDirection(int mark, float dial)
    {
        float angle = (mark - dial) / Devices.DialMarks * MathHelper.TwoPi;
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
    }

    private void DrawScreen(HudCanvas canvas, in HudState state)
    {
        switch (state.Screen)
        {
            case HudScreen.Terminal:
                DrawTerminal(canvas, state);
                break;
            case HudScreen.Safe:
                DrawSafe(canvas, state);
                break;
            case HudScreen.Inventory:
                DrawInventory(canvas, state);
                break;
            case HudScreen.Pause:
                DrawPause(canvas, state);
                break;
            case HudScreen.Wrist:
                DrawWrist(canvas, state);
                break;
            case HudScreen.Results:
                DrawResults(canvas, state);
                break;
            case HudScreen.Front:
                DrawFront(canvas, state);
                break;
        }
    }

    /// <summary>Pixels from one line of the pause menu to the next: tighter than a terminal's, to fit them all.</summary>
    public const int PauseLinePitch = PixelFont.GlyphHeight + 4;

    /// <summary>The pause menu: the view dimmed, a panel in the middle, one line picked out.</summary>
    private void DrawPause(HudCanvas canvas, in HudState state)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(0, 0, 0, 170));
        IReadOnlyList<string>? lines = state.ScreenLines;
        int count = lines?.Count ?? 0;
        int widest = 0;
        for (int i = 0; i < count; i++)
        {
            widest = Math.Max(widest, lines![i].Length);
        }

        int width = (widest + 3) * PixelFont.Advance + 16;
        int height = (count + 1) * PauseLinePitch + 18;
        int left = (canvas.Width - width) / 2, top = Math.Max(2, (canvas.Height - height - PauseLinePitch) / 2);
        canvas.Rect(left, top, width, height, new Color(8, 10, 12, 230));
        Frame(canvas, left, top, width, height, Ink * 0.5f);

        int x = left + 8, y = top + 7;
        Line(canvas, "PAUSED", x, y, HealthColour);
        y += PauseLinePitch + 4;
        for (int i = 0; i < count; i++)
        {
            bool picked = i == state.ScreenSelected;
            if (picked)
            {
                canvas.Rect(x - 3, y - 2, width - 10, PixelFont.GlyphHeight + 3, Ink * 0.22f);
                Line(canvas, ">", x, y, Ink);
            }

            Line(canvas, lines![i], x + PixelFont.Advance * 2, y, picked ? Ink : Ink * 0.6f);
            y += PauseLinePitch;
        }

        Centred(canvas, "W S: MOVE   ENTER: CHOOSE   ESC: BACK", top + height + 3, Ink * 0.6f);
    }

    /// <summary>A terminal: the whole view goes to its screen. Green on black, one line picked out.</summary>
    private void DrawTerminal(HudCanvas canvas, in HudState state)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.Black);
        int left = canvas.Width / 8, top = canvas.Height / 8;
        int width = canvas.Width - left * 2, height = canvas.Height - top * 2;
        canvas.Rect(left, top, width, height, ScreenBack);
        Frame(canvas, left, top, width, height, ScreenDim);

        int x = left + 12, y = top + 10;
        Line(canvas, "TERMINAL", x, y, ScreenDim);
        y += LinePitch + 4;
        IReadOnlyList<string>? lines = state.ScreenLines;
        for (int i = 0; lines is not null && i < lines.Count; i++)
        {
            bool picked = i == state.ScreenSelected;
            if (picked)
            {
                canvas.Rect(x - 4, y - 2, width - 16, PixelFont.GlyphHeight + 4, ScreenDim * 0.6f);
                Line(canvas, ">", x, y, ScreenInk);
            }

            Line(canvas, lines[i], x + PixelFont.Advance * 2, y, picked ? ScreenInk : ScreenDim);
            y += LinePitch;
        }

        int bottom = top + height - 10 - PixelFont.GlyphHeight;
        if (state.ScreenProgress > 0f && state.ScreenProgress < 1f)
        {
            int bar = width - 24;
            canvas.Rect(x, bottom - 8, bar, 4, ScreenDim * 0.5f);
            canvas.Rect(x, bottom - 8, (int)(bar * state.ScreenProgress), 4, ScreenInk);
        }

        if (state.ScreenNote is not null)
        {
            Line(canvas, state.ScreenNote, x, bottom, ScreenInk);
        }

        Line(canvas, "JUMP: LEAVE", x, top + height + 4, ScreenDim);
    }

    /// <summary>
    /// A safe: its dial, large, in the middle of a dimmed view. Forty marks, every fifth one longer and
    /// numbered; a fixed pointer at the top; a lamp below for each number set.
    /// </summary>
    private void DrawSafe(HudCanvas canvas, in HudState state)
    {
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(0, 0, 0, 150));
        Vector2 middle = new(canvas.Width / 2f, canvas.Height * 0.46f);
        float radius = canvas.Height * SafeDialShare;
        canvas.TurnedRect(middle, new Vector2(radius * 2.15f), 0f, DialFace);
        canvas.TurnedRect(middle, new Vector2(radius * 2.15f), MathHelper.PiOver4, DialFace);

        for (int mark = 0; mark < Devices.DialMarks; mark++)
        {
            Vector2 out_ = DialDirection(mark, state.Dial);
            bool major = mark % 5 == 0;
            float length = major ? radius * 0.2f : radius * 0.1f;
            float angle = MathF.Atan2(out_.Y, out_.X) + MathHelper.PiOver2;
            canvas.TurnedRect(middle + out_ * (radius - length / 2f), new Vector2(major ? 2f : 1f, length), angle, DialMark);

            // Numbers only on the top half, where they are the right way up enough to read.
            if (major && out_.Y < -0.2f)
            {
                _text.Clear().Append(mark);
                Vector2 at = middle + out_ * (radius * 0.66f);
                canvas.Text(_text, (int)(at.X - _text.Length * PixelFont.Advance / 2f), (int)(at.Y - PixelFont.GlyphHeight / 2f), DialMark);
            }
        }

        // The pointer: fixed, above the dial.
        canvas.Rect((int)middle.X - 1, (int)(middle.Y - radius - 9), 3, 8, CrosshairColour);
        canvas.TurnedRect(middle, new Vector2(radius * 0.36f), MathHelper.PiOver4 + state.Dial / Devices.DialMarks * MathHelper.TwoPi, new Color(52, 54, 60));

        int lampY = (int)(middle.Y + radius + 12);
        for (int i = 0; i < state.DialNumbers; i++)
        {
            int lampX = (int)middle.X + (i * 2 - state.DialNumbers + 1) * 8 - 3;
            canvas.Rect(lampX - 1, lampY - 1, 8, 8, Shadow);
            canvas.Rect(lampX, lampY, 6, 6, i < state.DialStage ? ScreenInk : Unlit);
        }

        Centred(canvas, "TURN SLOWLY. STOP ON THE CLICK.", lampY + 14, Ink * 0.8f);
        Centred(canvas, "JUMP: LEAVE", lampY + 14 + LinePitch, Ink * 0.5f);
    }

    /// <summary>What is carried: a short list down the left side, shown while the button is held.</summary>
    private void DrawInventory(HudCanvas canvas, in HudState state)
    {
        IReadOnlyList<string>? lines = state.ScreenLines;
        int count = lines?.Count ?? 0;
        int widest = "CARRYING".Length;
        for (int i = 0; i < count; i++)
        {
            widest = Math.Max(widest, lines![i].Length);
        }

        int width = widest * PixelFont.Advance + 14, height = (Math.Max(count, 1) + 1) * LinePitch + 12;
        int left = Margin, top = (canvas.Height - height) / 2;
        canvas.Rect(left, top, width, height, new Color(0, 0, 0, 170));
        Frame(canvas, left, top, width, height, Ink * 0.4f);
        int x = left + 7, y = top + 7;
        Line(canvas, "CARRYING", x, y, Ink * 0.6f);
        y += LinePitch;
        if (count == 0)
        {
            Line(canvas, "NOTHING", x, y, Ink * 0.5f);
        }

        for (int i = 0; i < count; i++)
        {
            Line(canvas, lines![i], x, y, Ink);
            y += LinePitch;
        }
    }

    private void Line(HudCanvas canvas, string text, int x, int y, Color colour)
    {
        _text.Clear().Append(text);
        canvas.Text(_text, x, y, colour);
    }

    private void Centred(HudCanvas canvas, string text, int y, Color colour)
    {
        _text.Clear().Append(text);
        int x = (canvas.Width - _text.Length * PixelFont.Advance) / 2;
        canvas.Text(_text, x + 1, y + 1, Shadow);
        canvas.Text(_text, x, y, colour);
    }

    private static void Frame(HudCanvas canvas, int x, int y, int width, int height, Color colour)
    {
        canvas.Rect(x, y, width, 1, colour);
        canvas.Rect(x, y + height - 1, width, 1, colour);
        canvas.Rect(x, y, 1, height, colour);
        canvas.Rect(x + width - 1, y, 1, height, colour);
    }
}
