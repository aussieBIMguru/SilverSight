using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.World;

namespace SilverSight.Game.Hud;

// The favours a partner has left (R63): a count at the top right, and a wheel of them while one is being chosen. Its middle is left
// open, because what the favour is for is there to be seen.
public sealed partial class HudRenderer
{
    private const float WheelInside = 30f, WheelOutside = 78f, WheelGap = 0.03f;

    /// <summary>How many flat pieces each favour's part of the ring is drawn in.</summary>
    private const int WheelPieces = 3;

    private static readonly Color WheelBack = new(0, 0, 0, 165), WheelPicked = new Color(40, 110, 50) * 0.8f;

    private void DrawFavours(HudCanvas canvas, in HudState state, int count)
    {
        _text.Clear().Append("FAVOURS ").Append(count);
        int right = canvas.Width - Margin, x = right - _text.Length * PixelFont.Advance;
        canvas.Text(_text, x + 1, Margin + 1, Shadow);
        canvas.Text(_text, x, Margin, Ink * (state.FavourReady && count > 0 ? 0.85f : 0.4f));
        if (state.FavourRunning is { } running)
        {
            _text.Clear().Append(RunningName(running.Kind)).Append(' ').Append((int)MathF.Ceiling(running.SecondsLeft));
            x = right - _text.Length * PixelFont.Advance;
            canvas.Text(_text, x + 1, Margin + LinePitch + 1, Shadow);
            canvas.Text(_text, x, Margin + LinePitch, GoColour);
        }

        if (state.FavourWheel is not { Count: > 0 } wheel)
        {
            return;
        }

        Vector2 middle = new(canvas.Width / 2, canvas.Height / 2);
        float each = MathHelper.TwoPi / wheel.Count;
        for (int i = 0; i < wheel.Count; i++)
        {
            bool picked = i == state.FavourPicked, can = state.FavourRefusals[i] is null;
            DrawWheelPart(canvas, middle, i * each, each, picked ? WheelPicked : WheelBack);
            Color ink = Ink * (can ? 1f : 0.3f);
            DrawFavourSign(canvas, wheel[i], middle + Clockwise(i * each) * ((WheelInside + WheelOutside) / 2f), ink);
        }

        int below = (int)(middle.Y + WheelOutside) + 6;
        string name = state.FavourPicked >= 0 ? GameSim.NameOf(wheel[state.FavourPicked]) : "WHICH FAVOUR?";
        DrawWheelLine(canvas, name, (int)middle.X, below, state.FavourPicked >= 0 && state.FavourRefusals[state.FavourPicked] is null ? GoColour : Ink);
        if (state.FavourPicked >= 0 && state.FavourRefusals[state.FavourPicked] is string why)
        {
            DrawWheelLine(canvas, why, (int)middle.X, below + LinePitch, Ink * 0.7f);
        }
    }

    /// <summary>The Overloader, under the favours and whichever of them is at work: bright while its button would do something (HOTEL).</summary>
    private void DrawOverloader(HudCanvas canvas, string line, bool ready)
    {
        _text.Clear().Append(line);
        int x = canvas.Width - Margin - _text.Length * PixelFont.Advance, y = Margin + LinePitch * 2;
        canvas.Text(_text, x + 1, y + 1, Shadow);
        canvas.Text(_text, x, y, ready ? GoColour : Ink * 0.6f);
    }

    /// <summary>What a favour at work is called, beside the seconds it has left.</summary>
    private static string RunningName(Favour favour) => favour switch
    {
        Favour.Camera => "CAMERA BLIND",
        Favour.Lights => "LIGHTS OUT",
        Favour.Lock => "DOOR LOCKED",
        Favour.DroneGun => "GUN TURNED",
        Favour.Comms => "RADIOS JAMMED",
        Favour.Alarm => "ALARMS SILENT",
        Favour.Distraction => "LOOKING AWAY",
        Favour.Line => "LINE STOPPED",
        Favour.DeadAlarms => "ALARMS JAMMED",
        _ => "SMOKE",
    };

    private void DrawWheelLine(HudCanvas canvas, string text, int middle, int top, Color colour)
    {
        _text.Clear().Append(text);
        int width = _text.Length * PixelFont.Advance, left = middle - width / 2;
        canvas.Rect(left - 3, top - 2, width + 5, PixelFont.GlyphHeight + 4, WheelBack);
        canvas.Text(_text, left, top, colour);
    }

    /// <summary>The way to a place on the wheel, so far clockwise from its top.</summary>
    private static Vector2 Clockwise(float angle) => new(MathF.Sin(angle), -MathF.Cos(angle));

    /// <summary>One favour's part of the ring, with a little space either side of it.</summary>
    private static void DrawWheelPart(HudCanvas canvas, Vector2 middle, float at, float wide, Color colour)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        float from = at - wide / 2f + WheelGap, step = (wide - WheelGap * 2f) / WheelPieces;
        for (int i = 0; i < WheelPieces; i++)
        {
            Vector2 a = Clockwise(from + step * i), b = Clockwise(from + step * (i + 1));
            (corners[0], corners[1], corners[2], corners[3]) = (middle + a * WheelInside, middle + a * WheelOutside, middle + b * WheelOutside, middle + b * WheelInside);
            canvas.FillHull(corners, colour);
        }
    }

    /// <summary>A small picture of each, about fifteen pixels across.</summary>
    private static void DrawFavourSign(HudCanvas canvas, Favour favour, Vector2 at, Color ink)
    {
        int x = (int)at.X, y = (int)at.Y;
        switch (favour)
        {
            case Favour.Shot:
                DrawSights(canvas, at, 5f, ink);
                break;

            case Favour.ThreeShots:
                DrawSights(canvas, at + new Vector2(0f, -5f), 3f, ink);
                DrawSights(canvas, at + new Vector2(-6f, 5f), 3f, ink);
                DrawSights(canvas, at + new Vector2(6f, 5f), 3f, ink);
                break;

            case Favour.Camera:
                // A camera on its bracket, struck through.
                canvas.Rect(x - 6, y - 3, 9, 6, ink);
                canvas.Rect(x + 4, y - 2, 3, 4, ink);
                canvas.Rect(x - 3, y + 3, 2, 4, ink);
                canvas.Line(at + new Vector2(-8f, 7f), at + new Vector2(8f, -7f), 1.5f, ink);
                break;

            case Favour.Lights:
                // A bulb, struck through.
                canvas.Ring(at + new Vector2(0f, -2f), 5f, 1f, ink);
                canvas.Rect(x - 2, y + 4, 4, 3, ink);
                canvas.Line(at + new Vector2(-8f, 7f), at + new Vector2(8f, -7f), 1.5f, ink);
                break;

            case Favour.Lock:
                canvas.Ring(at + new Vector2(0f, -3f), 4f, 1.5f, ink);
                canvas.Rect(x - 6, y - 2, 12, 9, ink);
                break;

            case Favour.Telephone:
                // The handset over its cradle.
                canvas.Rect(x - 7, y - 6, 14, 3, ink);
                canvas.Rect(x - 7, y - 4, 4, 3, ink);
                canvas.Rect(x + 3, y - 4, 4, 3, ink);
                canvas.Rect(x - 5, y + 1, 10, 5, ink);
                canvas.Rect(x - 2, y - 1, 4, 2, ink);
                break;

            case Favour.DroneGun:
                // Two barrels on a stand, and the way round.
                canvas.Rect(x - 2, y - 4, 9, 2, ink);
                canvas.Rect(x - 2, y, 9, 2, ink);
                canvas.Rect(x - 7, y - 5, 6, 8, ink);
                canvas.Rect(x - 5, y + 3, 2, 4, ink);
                break;

            case Favour.Smoke:
                canvas.Disc(at + new Vector2(-4f, 2f), 4f, ink);
                canvas.Disc(at + new Vector2(3f, 3f), 4f, ink);
                canvas.Disc(at + new Vector2(0f, -3f), 4f, ink);
                break;

            case Favour.Comms:
                // A handset with its aerial up, struck through.
                canvas.Rect(x - 4, y - 3, 8, 11, ink);
                canvas.Rect(x + 2, y - 8, 2, 5, ink);
                canvas.Line(at + new Vector2(-8f, 7f), at + new Vector2(8f, -7f), 1.5f, ink);
                break;

            case Favour.Line:
                // A belt round its two rollers, with a box on it, struck through.
                canvas.Ring(at + new Vector2(-5f, 4f), 3f, 1f, ink);
                canvas.Ring(at + new Vector2(5f, 4f), 3f, 1f, ink);
                canvas.Rect(x - 5, y, 11, 1, ink);
                canvas.Rect(x - 5, y + 7, 11, 1, ink);
                canvas.Rect(x - 3, y - 6, 6, 5, ink);
                canvas.Line(at + new Vector2(-8f, 7f), at + new Vector2(8f, -7f), 1.5f, ink);
                break;

            case Favour.Alarm or Favour.DeadAlarms:
                // A bell, struck through.
                canvas.Disc(at + new Vector2(0f, -2f), 5f, ink);
                canvas.Rect(x - 7, y + 2, 14, 2, ink);
                canvas.Rect(x - 1, y + 5, 3, 2, ink);
                canvas.Line(at + new Vector2(-8f, 7f), at + new Vector2(8f, -7f), 1.5f, ink);
                break;

            case Favour.Switchboard:
                // A box on the wall, and what comes out of it.
                canvas.Ring(at, 8f, 1f, ink * 0.5f);
                canvas.Line(at + new Vector2(3f, -7f), at + new Vector2(-3f, 1f), 1.5f, ink);
                canvas.Line(at + new Vector2(-3f, 1f), at + new Vector2(3f, -1f), 1.5f, ink);
                canvas.Line(at + new Vector2(3f, -1f), at + new Vector2(-3f, 7f), 1.5f, ink);
                break;

            case Favour.Distraction:
                // Something dropped, and the noise of it going out.
                canvas.Disc(at, 2.5f, ink);
                canvas.Ring(at, 5f, 1f, ink);
                canvas.Ring(at, 8f, 1f, ink);
                break;

            default:
                // A burst.
                for (int i = 0; i < 4; i++)
                {
                    Vector2 way = Clockwise(i * MathHelper.PiOver4) * (i % 2 == 0 ? 8f : 6f);
                    canvas.Line(at - way, at + way, 1.5f, ink);
                }

                break;
        }
    }

    private static void DrawSights(HudCanvas canvas, Vector2 at, float radius, Color ink)
    {
        canvas.Ring(at, radius, 1f, ink);
        canvas.Line(at - new Vector2(radius + 2f, 0f), at + new Vector2(radius + 2f, 0f), 1f, ink);
        canvas.Line(at - new Vector2(0f, radius + 2f), at + new Vector2(0f, radius + 2f), 1f, ink);
    }
}
