using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// Badges (R20): the small marks a case is finished with, on the dossier's last page, the folder on the
// desk and the after-action report.
public static partial class PaperScreens
{
    /// <summary>A badge's mark is this many pixels square; a row of a list of them is this tall.</summary>
    public const int BadgeMark = 9;

    /// <inheritdoc cref="BadgeMark"/>
    public const int BadgeRow = 11;

    /// <summary>A badge not yet held: its outline only, pale. And the steel the SilverSight badge is struck in.</summary>
    private static readonly Color BadgePale = new(168, 160, 142);

    /// <inheritdoc cref="BadgePale"/>
    private static readonly Color BadgeSteel = new(58, 74, 98);

    /// <summary>
    /// One badge's mark, nine pixels square from its top left corner: an eye struck through, a round struck
    /// through, a bell struck through, a figure, a clock face, and the sight's ring and hairs.
    /// </summary>
    public static void DrawBadge(HudCanvas canvas, BadgeKind badge, int x, int y, bool held)
    {
        Color ink = !held ? BadgePale : badge == BadgeKind.SilverSight ? BadgeSteel : Paper.StampRed;
        Vector2 middle = new(x + 4.5f, y + 4.5f);
        bool struck = false;
        switch (badge)
        {
            case BadgeKind.NeverSeen:
                canvas.Line(new Vector2(x, y + 4.5f), new Vector2(x + 4.5f, y + 1.5f), 1f, ink);
                canvas.Line(new Vector2(x + 4.5f, y + 1.5f), new Vector2(x + 9, y + 4.5f), 1f, ink);
                canvas.Line(new Vector2(x, y + 4.5f), new Vector2(x + 4.5f, y + 7.5f), 1f, ink);
                canvas.Line(new Vector2(x + 4.5f, y + 7.5f), new Vector2(x + 9, y + 4.5f), 1f, ink);
                canvas.Rect(x + 4, y + 4, 2, 2, ink);
                struck = true;
                break;

            case BadgeKind.NoKills:
                canvas.Rect(x + 4, y, 2, 1, ink);
                canvas.Rect(x + 3, y + 1, 4, 2, ink);
                canvas.Rect(x + 3, y + 4, 4, 5, ink);
                struck = true;
                break;

            case BadgeKind.NoAlarm:
                canvas.Rect(x + 4, y, 1, 1, ink);
                canvas.Rect(x + 3, y + 1, 3, 2, ink);
                canvas.Rect(x + 2, y + 3, 5, 3, ink);
                canvas.Rect(x + 1, y + 6, 7, 1, ink);
                canvas.Rect(x + 4, y + 8, 1, 1, ink);
                struck = true;
                break;

            case BadgeKind.NoneHarmed:
                canvas.Rect(x + 3, y, 3, 3, ink);
                canvas.Rect(x + 2, y + 4, 5, 3, ink);
                canvas.Rect(x + 2, y + 7, 2, 2, ink);
                canvas.Rect(x + 5, y + 7, 2, 2, ink);
                break;

            case BadgeKind.OnTime:
                canvas.Ring(middle, 4f, 1f, ink);
                canvas.Rect(x + 4, y + 2, 1, 3, ink);
                canvas.Rect(x + 4, y + 4, 3, 1, ink);
                break;

            default:
                canvas.Ring(middle, 4f, 1f, ink);
                canvas.Rect(x, y + 4, 3, 1, ink);
                canvas.Rect(x + 6, y + 4, 3, 1, ink);
                canvas.Rect(x + 4, y, 1, 3, ink);
                canvas.Rect(x + 4, y + 6, 1, 3, ink);
                canvas.Rect(x + 4, y + 4, 1, 1, ink);
                break;
        }

        if (struck)
        {
            canvas.Line(new Vector2(x + 0.5f, y + 8.5f), new Vector2(x + 8.5f, y + 0.5f), 1f, held ? Paper.Ink : BadgePale);
        }
    }

    /// <summary>The marks alone, in a row: how a folder on the desk shows what its case has earned. Returns the x after the last.</summary>
    private static int BadgeMarks(HudCanvas canvas, IReadOnlyList<BadgeKind> offered, PersonnelFile file, string caseId, int x, int y)
    {
        foreach (BadgeKind badge in offered)
        {
            DrawBadge(canvas, badge, x, y, file.HasBadge(caseId, badge));
            x += BadgeMark + 3;
        }

        return x;
    }

    /// <summary>
    /// The badges on offer as a list, each with its name: two to a row where the width allows, the
    /// SilverSight badge on a row of its own under them. One is shown as held if it is in
    /// <paramref name="held"/>, or, where that is null, if the file has it for the case; one in
    /// <paramref name="fresh"/> is marked as new. Returns the y below the list.
    /// </summary>
    private static int BadgeList(HudCanvas canvas, IReadOnlyList<BadgeKind> offered, IReadOnlyList<BadgeKind>? held, IReadOnlyList<BadgeKind>? fresh, PersonnelFile file, string caseId, int x, int y, int width)
    {
        const int nameLetters = 11;
        int cell = BadgeMark + 3 + nameLetters * PixelFont.Advance + (fresh is null ? 0 : 4 * PixelFont.Advance);
        int columns = width >= 2 * cell ? 2 : 1, column = 0;
        foreach (BadgeKind badge in offered)
        {
            bool has = held is not null ? held.Contains(badge) : file.HasBadge(caseId, badge);
            if (badge == BadgeKind.SilverSight && column > 0)
            {
                (column, y) = (0, y + BadgeRow);
            }

            int at = x + column * (width / columns);
            DrawBadge(canvas, badge, at, y - 1, has);
            string name = Badges.NameOf(badge);
            Paper.Type(canvas, name, at + BadgeMark + 3, y, has ? Paper.Ink : BadgePale);
            int after = at + BadgeMark + 3 + name.Length * PixelFont.Advance + 4;
            if (fresh is not null && fresh.Contains(badge))
            {
                Paper.Pencil(canvas, "new", after, y, Paper.StampRed);
            }
            else if (badge == BadgeKind.SilverSight && fresh is null && after + 11 * PixelFont.Advance <= x + width)
            {
                Paper.Pencil(canvas, "all at once", after, y, BadgePale);
            }

            column++;
            if (column >= columns)
            {
                (column, y) = (0, y + BadgeRow);
            }
        }

        return column > 0 ? y + BadgeRow : y;
    }
}
