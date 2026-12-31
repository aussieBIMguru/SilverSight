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
        EndingScript? script = flow.EndingNow;
        float black = script?.BlackAt(flow.Clock) ?? 1f;
        if (black > 0f)
        {
            canvas.Rect(0, EndingBandPixels, canvas.Width, canvas.Height - 2 * EndingBandPixels, Color.Black * black);
        }
        else if (script!.StaticAt(flow.Clock))
        {
            DrawStatic(canvas, (int)(flow.Clock * StaticPicturesASecond));
        }
        else if (script.CaptionAt(flow.Clock) is EndingCaption caption)
        {
            DrawCaption(canvas, caption);
        }
    }

    /// <summary>How many different pictures of static there are in a second.</summary>
    public const float StaticPicturesASecond = 24f;

    /// <summary>
    /// A television between two programmes: grain, darker lines, and one bright bar rolling down it. The same number always draws the same picture,
    /// and it is grey on grey rather than black and white, so that it is not a flash.
    /// </summary>
    private static void DrawStatic(HudCanvas canvas, int picture)
    {
        const int wide = 6, deep = 3;
        int top = EndingBandPixels, tall = canvas.Height - 2 * EndingBandPixels;
        uint noise = (uint)picture * 2654435761u + 77u;
        canvas.Rect(0, top, canvas.Width, tall, new Color(58, 60, 64));
        for (int y = 0; y < tall; y += deep)
        {
            for (int x = 0; x < canvas.Width; x += wide)
            {
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                int light = (int)(noise >> 24);
                if (light > 90)
                {
                    int grey = 40 + light / 2;
                    canvas.Rect(x + (int)(noise & 3), top + y, wide - (int)(noise >> 8 & 3), Math.Min(deep, tall - y), new Color(grey, grey, grey + 4));
                }
            }
        }

        int bar = picture * 31 % (tall + 30) - 30, from = Math.Max(0, bar), to = Math.Min(tall, bar + 30);
        if (to > from)
        {
            canvas.Rect(0, top + from, canvas.Width, to - from, new Color(190, 194, 200) * 0.4f);
        }
    }

    /// <summary>A news programme's own words: a red tab, and a dark bar under it, at the top left where neither the subtitle nor anybody's face is.</summary>
    private static void DrawCaption(HudCanvas canvas, EndingCaption caption)
    {
        const int left = 14, top = EndingBandPixels + 10;
        int tab = HudCanvas.TextWidth(caption.Tab.Length) + 12, line = HudCanvas.TextWidth(caption.Text.Length) + 12;
        canvas.Rect(left, top, tab, 13, new Color(166, 28, 30));
        canvas.Typed(caption.Tab, left + 6, top + 3, Color.White);
        canvas.Rect(left, top + 13, line, 14, new Color(16, 22, 38) * 0.88f);
        canvas.Typed(caption.Text, left + 6, top + 17, new Color(226, 230, 236));
    }

    /// <summary>
    /// The closing credits (R37): the reel, and at the end of it the name as the title has it, with nothing
    /// to press; and over either, the question of skipping them.
    /// </summary>
    private static void DrawEndCredits(HudCanvas canvas, ScreenFlow flow)
    {
        CreditsReel reel = CreditsReel.Of(flow.CreditsAct);
        ReelPart part = reel.At(flow.Clock, out float beats);
        if (CreditsReel.IsName(part.Scene))
        {
            float into = beats * part.BeatSeconds, left = reel.Seconds - flow.Clock;
            DrawTitle(canvas, into, prompt: false);
            float line = Math.Clamp((into - 2f) / 0.6f, 0f, 1f);
            string last = flow.CreditsAct == 1 && flow.ShowsActTwo ? CreditsReel.ActTwoLine : reel.LastLine;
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
