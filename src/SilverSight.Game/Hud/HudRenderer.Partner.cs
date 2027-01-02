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

    /// <summary>What is said of something plugged in (CARRIER), after the name of whoever is working through it.</summary>
    /// <param name="stage">How it is getting on.</param>
    /// <param name="underFire">Whether it is a hack to be fought over (COMMAND): being seen is no matter, and leaving is.</param>
    public static string PlugWords(PlugStage stage, bool underFire) => stage switch
    {
        PlugStage.Running => underFire ? ": COPYING. HOLD THE ROOM" : ": WORKING. KEEP OUT OF SIGHT",
        PlugStage.TooFar => underFire ? ": GET BACK TO IT" : ": STAY CLOSER",
        PlugStage.Pulled => ": UNPLUGGED",
        _ => string.Empty,
    };

    private void DrawPlug(HudCanvas canvas, in HudState state)
    {
        if (state.Plug is not null && PlugWords(state.PlugStage, state.PlugUnderFire) is { Length: > 0 } words)
        {
            DrawTask(canvas, state.Plug, words, state.PlugStage != PlugStage.Running, state.PlugProgress, null);
        }
    }

    private void DrawPartner(HudCanvas canvas, in HudState state) =>
        DrawTask(canvas, state.Partner!, PartnerWords(state.PartnerDoes), state.PartnerDoes is PartnerDoing.HeldUp or PartnerDoing.WaitsForGuns, state.PartnerProgress, state.PartnerHealth);

    private void DrawTask(HudCanvas canvas, string who, string words, bool held, float progress, float? left0To1, string between = "")
    {
        _text.Clear().Append(who).Append(between).Append(words);
        int x = (canvas.Width - _text.Length * PixelFont.Advance) / 2, y = Margin + PixelFont.LineHeight + 2;

        // On a dark plate: it is read over white walls, lit windows and leaves, in the middle of a fight.
        canvas.Rect(x - 3, y - 2, _text.Length * PixelFont.Advance + 5, PixelFont.GlyphHeight + 4, Shadow);
        canvas.Text(_text, x + 1, y + 1, Shadow);
        canvas.Text(_text, x, y, held ? HitColour : Ink);

        int left = (canvas.Width - PartnerBarWidth) / 2, top = y + PixelFont.GlyphHeight + 4;
        canvas.Rect(left - 1, top - 1, PartnerBarWidth + 2, PromptBarPixels + 2, Shadow);
        canvas.Rect(left, top, (int)(PartnerBarWidth * Math.Clamp(progress, 0f, 1f)), PromptBarPixels, held ? HealthLow : GoColour);
        if (left0To1 is float health)
        {
            int under = top + PromptBarPixels + 3;
            canvas.Rect(left - 1, under - 1, PartnerBarWidth + 2, PartnerHealthPixels + 2, Shadow);
            canvas.Rect(left, under, (int)MathF.Ceiling(PartnerBarWidth * health), PartnerHealthPixels, health <= 0.3f ? HealthLow : HealthColour);
        }
    }
}
