using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Achievements;

namespace SilverSight.Game.Screens;

// The achievements (R68): their folder on the desk, and the folder open, one wide sheet at a time.
public static partial class PaperScreens
{
    private const int FeatRowHigh = 30, FeatWordsLeft = 34;

    private static readonly Color FeatFrame = new(206, 196, 168), FeatUnearned = new(156, 147, 122);

    /// <summary>How many letters of what one is for fit on a line of its page.</summary>
    /// <param name="canvasWidth">The picture's width.</param>
    public static int FeatLetters(int canvasWidth) => Paper.Letters(FeatSheetWidth(canvasWidth) - FeatWordsLeft - 8);

    private static int FeatSheetWidth(int canvasWidth) => Math.Min(canvasWidth, 364) - 20;

    /// <summary>The folder where a case's would be: how many there are, and the last few earned.</summary>
    private static void DrawFeatsFolder(HudCanvas canvas, ScreenFlow flow, Rectangle at)
    {
        Paper.Folder(canvas, at, 10, 62, lit: true);
        Paper.Type(canvas, "REGISTRY", at.X + 16, at.Y - 5, Paper.Ink);
        int x = at.X + 12, y = at.Y + 12;
        Paper.Type(canvas, "Achievements", x, y + 20, Paper.Ink, 2);
        Paper.Pencil(canvas, "Some serious, some not.", x, y + 40);

        (int earned, int of) = flow.FeatsOfAct(flow.Act);
        string act = flow.Act switch { 1 => "In Act One", 2 => "In Act Two", _ => "In Act Three" };
        Paper.Type(canvas, act, x, y + 62, Paper.Faded);
        Paper.Type(canvas, $"{earned} of {of}", x + 90, y + 62);
        Paper.Type(canvas, "Altogether", x, y + 62 + Paper.LinePitch + 2, Paper.Faded);
        Paper.Type(canvas, $"{flow.FeatsInAll.Earned} of {flow.FeatsInAll.Of}", x + 90, y + 62 + Paper.LinePitch + 2);

        // The latest, as stuck to the inside of the cover.
        string[] held = flow.File.Feats ?? [];
        const int shown = 6;
        for (int i = 0; i < Math.Min(shown, held.Length); i++)
        {
            FeatIcon(canvas, held[held.Length - 1 - i], x + i * 26, y + 96, earned: true, known: true);
        }

        if (held.Length > 0)
        {
            Paper.Pencil(canvas, "The latest.", x, y + 120);
        }

        Paper.Pencil(canvas, "Enter: read them", x, at.Bottom - 20);
    }

    /// <summary>The folder open: a sheet of six, each with its picture, its name, where it is earned, and what for.</summary>
    private static void DrawFeats(HudCanvas canvas, ScreenFlow flow)
    {
        Under(canvas, flow);
        int width = FeatSheetWidth(canvas.Width), at = Math.Clamp(flow.Spread, 0, flow.FeatPages.Count - 1);
        Rectangle sheet = new((canvas.Width - width) / 2, 14, width, 204);
        const string name = "Achievements";
        Paper.Folder(canvas, new Rectangle(sheet.X - 5, 10, width + 10, 212), 12, name.Length * PixelFont.Advance + 12);
        Paper.Type(canvas, name, sheet.X + 13, 5, Paper.Ink);
        Paper.Page(canvas, sheet, Paper.Sheet);

        FeatPage page = flow.FeatPages[at];
        string count = $"{flow.FeatsInAll.Earned} of {flow.FeatsInAll.Of} earned";
        Paper.Type(canvas, page.Heading, sheet.X + 8, sheet.Y + 6);
        Paper.Type(canvas, count, sheet.Right - 8 - count.Length * PixelFont.Advance, sheet.Y + 6, Paper.Faded);
        canvas.Rect(sheet.X + 8, sheet.Y + 16, width - 16, 1, Paper.Faded);

        for (int i = 0; i < page.Lines.Count; i++)
        {
            FeatRow(canvas, page.Lines[i], sheet, sheet.Y + 21 + i * FeatRowHigh, FeatLetters(canvas.Width));
        }

        if (flow.SincePageTurn < PageTurnSeconds)
        {
            // A single sheet, so it slides away to the side it was turned to.
            float turned = flow.SincePageTurn / PageTurnSeconds;
            int leaf = (int)(width * (1f - turned));
            Rectangle going = new(flow.PageTurnedForward ? sheet.X : sheet.Right - leaf, sheet.Y, leaf, sheet.Height);
            canvas.Rect(going.X, going.Y, going.Width, going.Height, new Color(212, 203, 178));
        }

        string mark = $"{at + 1}/{flow.FeatPages.Count}";
        Paper.Pencil(canvas, mark, sheet.Right - 6 - mark.Length * PixelFont.Advance, sheet.Bottom - 11);
        Paper.Keys(canvas, at == flow.FeatPages.Count - 1 ? "Enter: close   A D: pages   Esc: cases" : "Enter: next page   A D: pages   Esc: cases");
    }

    private static void FeatRow(HudCanvas canvas, in FeatLine line, Rectangle sheet, int y, int letters)
    {
        int x = sheet.X + FeatWordsLeft;
        FeatIcon(canvas, line.One.Id, sheet.X + 8, y, line.Earned, line.Named);
        if (line.Named)
        {
            Paper.Type(canvas, line.One.Name, x, y + 1, line.Earned ? Paper.Ink : Paper.Faded);
        }
        else
        {
            Paper.Bar(canvas, x, y + 1, Math.Min(18, line.One.Name.Length));
        }

        if (line.Where is string where)
        {
            Paper.Type(canvas, where, sheet.Right - 8 - where.Length * PixelFont.Advance, y + 1, line.Earned ? Paper.StampRed : Paper.Faded);
        }

        if (!line.Told)
        {
            Paper.Pencil(canvas, line.Where is null ? "Its case is still sealed." : line.One.Level is null ? "Nobody is saying, until Act One is closed." : "Nobody is saying, until the case is closed.", x, y + 10);
            return;
        }

        int below = y + 10;
        foreach (string words in Paper.Wrap(line.One.For + ".", letters))
        {
            Paper.Type(canvas, words, x, below, line.Earned ? Paper.Ink : Paper.Faded);
            below += Paper.LinePitch;
        }
    }

    /// <summary>One picture in its frame: in its colours if it is earned, pale if it isn't, and a question mark if it would give something away.</summary>
    private static void FeatIcon(HudCanvas canvas, string id, int x, int y, bool earned, bool known)
    {
        canvas.Rect(x, y, 20, 20, earned ? Paper.Card : FeatFrame);
        canvas.Rect(x, y + 19, 20, 1, Color.Black * 0.15f);
        if (known)
        {
            AchievementIcons.Draw(canvas, id, x + 2, y + 2, earned);
        }
        else
        {
            Paper.Type(canvas, "?", x + 5, y + 3, FeatUnearned, 2);
        }
    }
}
