using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;

namespace SilverSight.Game.Hud;

// A favour asked of the player (COMMAND, R69): who wants what, a bar of the time left, and which way the panel is. Where the partner's bar goes.
public sealed partial class HudRenderer
{
    /// <summary>How far round the panel may be, in radians, and still be straight ahead; and how many seconds are few enough to go red. First guesses.</summary>
    public const float AskAhead = 0.35f, AskLateSeconds = 10f;

    /// <summary>Which way a panel is, as an arrow to one side or the other of how far it is: at neither when it is ahead.</summary>
    /// <param name="turn">How far round it is, to the right above zero, in radians.</param>
    public static (bool Left, bool Right) AskArrows(float turn) => (turn < -AskAhead, turn > AskAhead);

    private void DrawAsk(HudCanvas canvas, in HudState state)
    {
        bool late = state.Ask.SecondsLeft <= AskLateSeconds;
        DrawTask(canvas, state.Asker!, state.Ask.Wants, late, state.Ask.Share, null, between: ": ");

        (bool left, bool right) = AskArrows(state.AskTurn);
        _text.Clear().Append(left ? "< " : "  ").Append("PANEL ").Append((int)MathF.Round(state.AskMetres)).Append(" M").Append(right ? " >" : "  ");
        int x = (canvas.Width - _text.Length * PixelFont.Advance) / 2, y = Margin + PixelFont.LineHeight + 2 + PixelFont.GlyphHeight + 4 + PromptBarPixels + 5;
        canvas.Rect(x - 3, y - 2, _text.Length * PixelFont.Advance + 5, PixelFont.GlyphHeight + 4, Shadow);
        canvas.Text(_text, x, y, late ? HitColour : Ink);
    }
}
