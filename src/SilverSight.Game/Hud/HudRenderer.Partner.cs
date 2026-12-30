using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim;

namespace SilverSight.Game.Hud;

// Somebody the player is covering (HAVEN, R57): who they are and what they are at, a bar of how far they have got, and under it, on the
// one clearance where anything hurts them, how much more of it they can take. Top middle, under where a count goes.
public sealed partial class HudRenderer
{
    /// <summary>How wide the bar is, and how thick the one under it, in low-res pixels.</summary>
    public const int PartnerBarWidth = 96, PartnerHealthPixels = 2;

    /// <summary>What is said of somebody being covered, after their name.</summary>
    public static string PartnerWords(PartnerDoing doing) => doing switch
    {
        PartnerDoing.WaitsForGuns => ": BREAK THE GUNS FIRST",
        PartnerDoing.OnTheWay => ": GOING TO THE PANEL",
        PartnerDoing.Working => ": OPENING THE DOOR",
        PartnerDoing.HeldUp => ": HELD UP",
        _ => string.Empty,
    };

    private void DrawPartner(HudCanvas canvas, in HudState state)
    {
        bool held = state.PartnerDoes is PartnerDoing.HeldUp or PartnerDoing.WaitsForGuns;
        _text.Clear().Append(state.Partner).Append(PartnerWords(state.PartnerDoes));
        int x = (canvas.Width - _text.Length * PixelFont.Advance) / 2, y = Margin + PixelFont.LineHeight + 2;

        // On a dark plate: it is read over white walls, lit windows and leaves, in the middle of a fight.
        canvas.Rect(x - 3, y - 2, _text.Length * PixelFont.Advance + 5, PixelFont.GlyphHeight + 4, Shadow);
        canvas.Text(_text, x + 1, y + 1, Shadow);
        canvas.Text(_text, x, y, held ? HitColour : Ink);

        int left = (canvas.Width - PartnerBarWidth) / 2, top = y + PixelFont.GlyphHeight + 4;
        canvas.Rect(left - 1, top - 1, PartnerBarWidth + 2, PromptBarPixels + 2, Shadow);
        canvas.Rect(left, top, (int)(PartnerBarWidth * Math.Clamp(state.PartnerProgress, 0f, 1f)), PromptBarPixels, held ? HealthLow : GoColour);
        if (state.PartnerHealth is float health)
        {
            int under = top + PromptBarPixels + 3;
            canvas.Rect(left - 1, under - 1, PartnerBarWidth + 2, PartnerHealthPixels + 2, Shadow);
            canvas.Rect(left, under, (int)MathF.Ceiling(PartnerBarWidth * health), PartnerHealthPixels, health <= 0.3f ? HealthLow : HealthColour);
        }
    }
}
