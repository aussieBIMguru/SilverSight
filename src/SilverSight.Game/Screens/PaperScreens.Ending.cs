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

    /// <summary>Seconds each of the closing credits' cards takes to come out of black, and the title after them.</summary>
    public const float EndCreditsFadeSeconds = 0.5f;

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
    /// The closing credits: the opening's two index cards, one at a time, and then the name as the title
    /// has it, with nothing to press.
    /// </summary>
    private static void DrawEndCredits(HudCanvas canvas, float clock)
    {
        float card = ScreenFlow.EndCreditsCardSeconds, into;
        if (clock < card * 2f)
        {
            // The opening's cards are the first and second halves of its own few seconds.
            bool second = clock >= card;
            DrawCredits(canvas, second ? ScreenFlow.CreditsSeconds : 0f);
            into = second ? clock - card : clock;
        }
        else
        {
            into = clock - card * 2f;
            DrawTitle(canvas, into, prompt: false);
        }

        if (into < EndCreditsFadeSeconds)
        {
            canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.Black * (1f - into / EndCreditsFadeSeconds));
        }
    }
}
