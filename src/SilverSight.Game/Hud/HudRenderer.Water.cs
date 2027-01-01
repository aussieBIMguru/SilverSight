using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;

namespace SilverSight.Game.Hud;

// The breath a swimmer has left (R64): a bar at the top of the screen, there only while it is not a full one.
public sealed partial class HudRenderer
{
    private const int BreathBarWidth = 110, BreathBarHeight = 5;

    private static readonly Color BreathColour = new(96, 196, 224);

    private void DrawBreath(HudCanvas canvas, float share)
    {
        // Red for its last ten seconds, when it has been said to be running out.
        bool low = share <= GameSim.AirLowSeconds / GameSim.AirFullSeconds;
        _text.Clear().Append("AIR");
        int width = _text.Length * PixelFont.Advance + 4 + BreathBarWidth, left = (canvas.Width - width) / 2, bar = left + width - BreathBarWidth;
        int top = Margin + (PixelFont.GlyphHeight - BreathBarHeight) / 2;
        canvas.Text(_text, left + 1, Margin + 1, Shadow);
        canvas.Text(_text, left, Margin, low ? HealthLow : Ink);
        canvas.Rect(bar - 1, top - 1, BreathBarWidth + 2, BreathBarHeight + 2, Shadow);
        canvas.Rect(bar, top, (int)MathF.Ceiling(BreathBarWidth * Math.Clamp(share, 0f, 1f)), BreathBarHeight, low ? HealthLow : BreathColour);
    }
}
