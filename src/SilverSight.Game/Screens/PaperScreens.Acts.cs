using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// What the desk gained with a second act: a tab for each act over the list of cases, a count for each on
// the cards, and SIEGE's orders, which somebody pulled out of a fire.
public static partial class PaperScreens
{
    /// <summary>An act's tab over the list: how wide, how far from one to the next, and how tall. Three fit beside the picked folder's own tab.</summary>
    private const int ActTabWidth = 50, ActTabPitch = 53, ActTabHeight = 10;

    private static readonly string[] ActNames = ["ACT ONE", "ACT TWO", "ACT THREE"];

    /// <summary>The acts' tabs, the one on the desk lit and standing on the list. Nothing while there is only one act to know of.</summary>
    private static void DrawActTabs(HudCanvas canvas, ScreenFlow flow, int left)
    {
        for (int act = 1; act <= flow.Acts && flow.Acts > 1; act++)
        {
            bool here = act == flow.Act;
            int x = left + 4 + (act - 1) * ActTabPitch, y = here ? 1 : 2;
            canvas.Rect(x + 1, y + 1, ActTabWidth, ActTabHeight, Color.Black * 0.35f);
            canvas.Rect(x, y, ActTabWidth, ActTabHeight, here ? Paper.ManilaLit : Paper.ManilaDark);
            canvas.Rect(x, y, ActTabWidth, 1, Color.White * 0.2f);
            Paper.Type(canvas, ActNames[act - 1], x + 4, y + 2, here ? Paper.Ink : Paper.Faded);
        }
    }

    /// <summary>How many cases a file has closed: one act's, or both once there are two.</summary>
    private static void ClosedCounts(HudCanvas canvas, ScreenFlow flow, PersonnelFile file, int clearance, int x, int y)
    {
        string Count(int act, string between) => $"{CaseLadder.ClosedAt(Cases.CampaignBest(file, act), clearance)}{between}{Cases.CasesOf(act).Count}";
        bool two = flow.PretendsActTwo || (flow.ShowsActTwo && Cases.CampaignFinished(file));
        Paper.Type(canvas, two ? "Closed, by act" : "Cases closed", x, y, Paper.Faded);
        Paper.Type(canvas, two ? $"{Count(1, "/")}, {Count(2, "/")}" : Count(1, " of "), x, y + Paper.LinePitch);
    }

    /// <summary>
    /// ESCAPE's first page: no paper, but the wall of the cell, with the words scratched in it pale over a dark edge, and the days
    /// counted off along the foot of it.
    /// </summary>
    private static void StonePage(HudCanvas canvas, DossierSide side, Rectangle page)
    {
        const int course = 34, block = 58, days = 9;
        Color joint = new(44, 44, 50), pale = new(206, 206, 198), edge = new(36, 36, 42);
        canvas.Rect(page.X, page.Y, page.Width, page.Height, new Color(88, 88, 96));
        for (int row = 0; row * course < page.Height; row++)
        {
            int y = page.Y + row * course, high = Math.Min(course, page.Bottom - y);
            for (int x = page.X - row % 2 * block / 2; x < page.Right; x += block)
            {
                // Each stone a little lighter or darker than the next, and the same every time.
                int left = Math.Max(x, page.X), wide = Math.Min(x + block, page.Right) - left;
                canvas.Rect(left, y, wide, high, (row * 7 + (x - page.X) / 29) % 3 == 0 ? Color.White * 0.05f : Color.Black * 0.06f);
                canvas.Rect(left, y, 1, high, joint);
            }

            canvas.Rect(page.X, y, page.Width, 1, joint);
        }

        void Scratch(string text, int x, int y)
        {
            canvas.Typed(text, x + 1, y + 1, edge);
            canvas.Typed(text, x, y, pale);
        }

        Scratch(side.Heading, page.X + DossierLayout.TextLeft, page.Y + DossierLayout.Top);
        foreach (DossierLine line in side.Lines)
        {
            Scratch(line.Text, page.X + line.X, page.Y + line.Y);
        }

        // Four strokes and one across them.
        for (int day = 0; day < days; day++)
        {
            int x = page.X + 12 + day / 5 * 32 + day % 5 * 5, y = page.Bottom - 30;
            (Vector2 from, Vector2 to) = day % 5 == 4 ? (new Vector2(x - 22, y + 11), new Vector2(x - 1, y + 3)) : (new Vector2(x, y), new Vector2(x + 1, y + 14));
            canvas.Line(from + Vector2.One, to + Vector2.One, 1f, edge);
            canvas.Line(from, to, 1f, pale);
        }
    }

    /// <summary>
    /// The burnt foot of a sheet: a ragged edge, char along it and brown above that, and the folder showing
    /// where the paper is gone. It climbs towards the outer corner. The words stop above it (<see cref="DossierLayout.BurntFoot"/>).
    /// </summary>
    private static void BurntFoot(HudCanvas canvas, Rectangle page)
    {
        const int step = 2, least = 7, most = 26, charred = 3, brown = 4;
        for (int x = 0; x < page.Width; x += step)
        {
            float out1 = 1f - x / (float)page.Width;
            float ragged = MathF.Sin(x * 0.31f) * 2.2f + MathF.Sin(x * 0.83f + 1.7f) * 1.6f + MathF.Sin(x * 0.09f + 0.6f) * 2.6f;
            int gone = Math.Clamp((int)(least + 16f * out1 * out1 + ragged), 2, most), top = page.Bottom - gone, wide = Math.Min(step, page.Width - x);
            canvas.Rect(page.X + x, top, wide, gone, Paper.Manila);
            canvas.Rect(page.X + x, top - charred, wide, charred, new Color(24, 18, 14));
            canvas.Rect(page.X + x, top - charred - brown, wide, brown, new Color(122, 86, 48) * 0.75f);
            canvas.Rect(page.X + x, top - charred - 2 * brown, wide, brown, new Color(166, 130, 82) * 0.4f);
        }
    }
}
