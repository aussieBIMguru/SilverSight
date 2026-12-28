using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

/// <summary>Where a run's shots landed: heads, bodies and limbs.</summary>
public readonly record struct HitCount(int Head, int Body, int Limb)
{
    /// <summary>Those of a finished mission.</summary>
    public static HitCount Of(MissionStats stats) => new(stats.HeadHits, stats.BodyHits, stats.LimbHits);
}

/// <summary>
/// The after-action report's hits as three little men, each with the part that was hit inked red and the
/// count beside him. In words they ran off the form (Gavin, 28 Dec 2026: "the body/head/arm shots overflow
/// the report, maybe we pictogram them?").
/// </summary>
public static class HitFigures
{
    /// <summary>How big one man is, and the pixels between him and his count and between one count and the next man.</summary>
    public const int FigureWidth = 12, FigureHeight = 17, CountGap = 4, NextGap = 9;

    /// <summary>The rows of type the men take up.</summary>
    public const int Rows = 2;

    /// <summary>How wide the three are with their counts, in pixels.</summary>
    public static int Width(HitCount hits) =>
        3 * (FigureWidth + CountGap) + 2 * NextGap + HudCanvas.TextWidth($"{hits.Head}".Length) + HudCanvas.TextWidth($"{hits.Body}".Length) + HudCanvas.TextWidth($"{hits.Limb}".Length);

    /// <summary>Draws the three, from a corner.</summary>
    public static void Draw(HudCanvas canvas, HitCount hits, int x, int y)
    {
        for (int zone = 0; zone < 3; zone++)
        {
            Man(canvas, x, y, zone);
            string count = $"{(zone == 0 ? hits.Head : zone == 1 ? hits.Body : hits.Limb)}";
            Paper.Type(canvas, count, x + FigureWidth + CountGap, y + (FigureHeight - PixelFont.GlyphHeight) / 2);
            x += FigureWidth + CountGap + HudCanvas.TextWidth(count.Length) + NextGap;
        }
    }

    // One man, as on a range target: a head, a body, two arms and two legs, with a pixel of paper between them.
    private static void Man(HudCanvas canvas, int x, int y, int zone)
    {
        Color plain = Paper.Faded * 0.55f;
        Color head = zone == 0 ? Paper.StampRed : plain, body = zone == 1 ? Paper.StampRed : plain, limb = zone == 2 ? Paper.StampRed : plain;
        canvas.Rect(x + 4, y, 4, 4, head);
        canvas.Rect(x + 3, y + 5, 6, 6, body);
        canvas.Rect(x, y + 5, 2, 6, limb);
        canvas.Rect(x + 10, y + 5, 2, 6, limb);
        canvas.Rect(x + 3, y + 12, 2, 5, limb);
        canvas.Rect(x + 7, y + 12, 2, 5, limb);
    }
}
