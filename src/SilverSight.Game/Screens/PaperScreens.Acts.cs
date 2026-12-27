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
