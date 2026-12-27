using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Screens;

// The ending (R36): what is laid over each of its three scenes, and the closing credits. The scenes
// themselves are sets, drawn as any level is; the words over them are the game's own subtitles, which the
// window draws with the HUD's renderer.
public static partial class PaperScreens
{
    /// <summary>How deep the black bands above and below an ending's scene are, in the picture's own pixels.</summary>
    public const int EndingBandPixels = 18;

    /// <summary>Seconds the name at the end of the closing credits takes to go to black.</summary>
    public const float EndCreditsFadeSeconds = 1.2f;

    /// <summary>Over a scene of the ending: a band of black above and below, and the black it comes out of and goes into.</summary>
    private static void DrawEnding(HudCanvas canvas, ScreenFlow flow)
    {
        canvas.Rect(0, 0, canvas.Width, EndingBandPixels, Color.Black);
        canvas.Rect(0, canvas.Height - EndingBandPixels, canvas.Width, EndingBandPixels, Color.Black);
        float black = flow.EndingNow?.BlackAt(flow.Clock) ?? 1f;
        if (black > 0f)
        {
            canvas.Rect(0, EndingBandPixels, canvas.Width, canvas.Height - 2 * EndingBandPixels, Color.Black * black);
        }
    }

    /// <summary>
    /// The closing credits (R37): the reel, and at the end of it the name as the title has it, with nothing
    /// to press; and over either, the question of skipping them.
    /// </summary>
    private static void DrawEndCredits(HudCanvas canvas, ScreenFlow flow)
    {
        ReelPart part = CreditsReel.At(flow.Clock, out float beats);
        if (part.Scene == ReelScene.Name)
        {
            float into = beats * CreditsReel.BeatSeconds, left = CreditsReel.Seconds - flow.Clock;
            DrawTitle(canvas, into, prompt: false);
            float line = Math.Clamp((into - 2f) / 0.6f, 0f, 1f);
            string last = flow.ShowsActTwo ? CreditsReel.ActTwoLine : CreditsReel.LastLine;
            int x = (canvas.Width - HudCanvas.TextWidth(last.Length)) / 2;
            canvas.Typed(last, x, canvas.Height / 2 + 36, Silver * (0.8f * line));
            if (left < EndCreditsFadeSeconds)
            {
                canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.Black * (1f - MathF.Max(0f, left) / EndCreditsFadeSeconds));
            }
        }
        else
        {
            ReelPainter.Draw(canvas, part, beats, Calm);
        }

        if (flow.SkipAsked)
        {
            // A typed slip over the foot of the picture, legible on any of the reel's colours.
            const string question = "Skip the credits?", keys = "Enter: skip   Any other key: keep watching";
            int width = keys.Length * PixelFont.Advance + 20;
            Rectangle slip = new((canvas.Width - width) / 2, canvas.Height - 44, width, 36);
            Paper.Page(canvas, slip, Paper.Sheet);
            Paper.Type(canvas, question, slip.X + 10, slip.Y + 8);
            Paper.Type(canvas, keys, slip.X + 10, slip.Y + 21, Paper.StampRed);
        }
    }
}
