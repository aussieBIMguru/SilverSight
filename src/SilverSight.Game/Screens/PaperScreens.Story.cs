using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;
using SilverSight.Sim.Story;

namespace SilverSight.Game.Screens;

// The story so far (R22): its folder on the desk, and the folder open. It is the mission dossier's paper
// with other things on it: staff photographs, locked tabs, bars that lift.
public static partial class PaperScreens
{
    /// <summary>How somebody looks in a staff photograph: a few flat colours, enough to tell six people apart at forty pixels.</summary>
    /// <param name="Hair">Hair colour.</param>
    /// <param name="Coat">What they wear.</param>
    /// <param name="Shirt">The triangle at the collar.</param>
    /// <param name="Long">True for hair to the shoulders.</param>
    /// <param name="Hat">True for a brimmed hat.</param>
    /// <param name="Glasses">True for spectacles.</param>
    /// <param name="Moustache">True for a moustache.</param>
    private readonly record struct Likeness(Color Hair, Color Coat, Color Shirt, bool Long = false, bool Hat = false, bool Glasses = false, bool Moustache = false);

    /// <summary>
    /// The six faces. Marsh's is LOOKS.md's (red hair, her own colour of blouse); the rest are first
    /// guesses from STORY.md's one line each, for Gavin to check.
    /// </summary>
    private static readonly Dictionary<string, Likeness> Likenesses = new()
    {
        ["hask"] = new(new Color(150, 150, 150), new Color(104, 86, 62), new Color(214, 208, 190), Moustache: true),
        ["ellery"] = new(new Color(176, 170, 156), new Color(44, 54, 84), new Color(226, 224, 216), Long: true),
        ["marsh"] = new(new Color(168, 62, 36), new Color(42, 118, 116), new Color(42, 118, 116), Long: true),
        ["quill"] = new(new Color(70, 52, 40), new Color(226, 226, 218), new Color(60, 122, 78), Glasses: true),
        ["corvane"] = new(new Color(40, 38, 40), new Color(58, 56, 62), new Color(212, 210, 204), Hat: true),
        // Nobody has settled how Eaglet looks but that the eyes are barred out: a first guess, for Gavin to check.
        ["eaglet"] = new(new Color(92, 66, 44), new Color(52, 60, 72), new Color(206, 206, 200)),
        ["varrick"] = new(new Color(26, 24, 26), new Color(34, 34, 40), new Color(150, 36, 34)),
    };

    private static readonly Color Skin = new(214, 178, 150);
    private static readonly Color Backdrop = new(112, 118, 124);

    /// <summary>The story's folder on the desk, where a case's folder would be: what it is, and how much of it there is to read.</summary>
    private static void DrawStoryFolder(HudCanvas canvas, ScreenFlow flow, Rectangle at)
    {
        Paper.Folder(canvas, at, 10, 62, lit: true);
        Paper.Type(canvas, "REGISTRY", at.X + 16, at.Y - 5, Paper.Ink);
        int x = at.X + 12, y = at.Y + 12;
        Paper.Type(canvas, "The Story", x, y + 20, Paper.Ink, 2);
        Paper.Pencil(canvas, "What is known so far.", x, y + 40);

        StoryProgress progress = flow.StoryProgress;
        Paper.Type(canvas, "Cases closed", x, y + 66, Paper.Faded);
        Paper.Type(canvas, $"{progress.ClosedCount} of {StoryProgress.Missions}", x + 90, y + 66);
        Paper.Type(canvas, "Evidence on file", x, y + 66 + Paper.LinePitch + 2, Paper.Faded);
        Paper.Type(canvas, $"{progress.Evidence.Count}", x + 102, y + 66 + Paper.LinePitch + 2);

        Paper.Stamp(canvas, "NOT TO LEAVE THE BUILDING", new Vector2(at.Center.X, at.Y + 128), -0.07f, Paper.StampRed * 0.8f);
        Paper.Pencil(canvas, "Enter: read it", x, at.Bottom - 20);
    }

    /// <summary>The story dossier open: two pages a spread, laid out by <see cref="StoryLayout"/>.</summary>
    private static void DrawStory(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        int pageWidth = DossierLayout.PageWidthFor(canvas.Width), middle = canvas.Width / 2;
        Rectangle leftPage = new(middle - pageWidth - 2, 14, pageWidth, DossierLayout.PageHeight), rightPage = new(middle + 2, 14, pageWidth, DossierLayout.PageHeight);
        const string name = "The Story";
        Paper.Folder(canvas, new Rectangle(leftPage.X - 5, 10, pageWidth * 2 + 14, 212), 12, name.Length * PixelFont.Advance + 12);
        Paper.Type(canvas, name, leftPage.X + 13, 5, Paper.Ink);
        Paper.Page(canvas, leftPage, Paper.Sheet);
        Paper.Page(canvas, rightPage, Paper.Sheet);

        StoryLayout layout = flow.Story;
        int at = Math.Clamp(flow.Spread, 0, layout.Spreads.Count - 1);
        DrawStorySide(canvas, layout.Spreads[at].Left, leftPage);
        DrawStorySide(canvas, layout.Spreads[at].Right, rightPage);
        if (flow.SincePageTurn < PageTurnSeconds)
        {
            float turned = flow.SincePageTurn / PageTurnSeconds, lean = MathF.Cos(MathF.PI * (flow.PageTurnedForward ? turned : 1f - turned));
            int leaf = (int)(pageWidth * MathF.Abs(lean));
            Rectangle standing = lean >= 0f ? new Rectangle(middle, rightPage.Y, leaf, rightPage.Height) : new Rectangle(middle - leaf, leftPage.Y, leaf, leftPage.Height);
            canvas.Rect(standing.X + 2, standing.Y + 3, standing.Width, standing.Height, Color.Black * 0.3f);
            canvas.Rect(standing.X, standing.Y, standing.Width, standing.Height, new Color(212, 203, 178));
        }

        string mark = $"{at + 1}/{layout.Spreads.Count}";
        Paper.Pencil(canvas, mark, rightPage.Right - 6 - mark.Length * PixelFont.Advance, rightPage.Bottom - 12);
        // Once the last case is closed the ending can be seen again from here (R36).
        string ending = flow.EndingEarned && flow.Act == 1 ? "   Tab: the ending" : string.Empty;
        Paper.Keys(canvas, (at == layout.Spreads.Count - 1 ? "Enter: close   A D: pages   Esc: cases" : "Enter: next page   A D: pages   Esc: cases") + ending);
    }

    private static void DrawStorySide(HudCanvas canvas, StorySide side, Rectangle page)
    {
        int left = page.X + DossierLayout.TextLeft, top = page.Y + DossierLayout.Top;
        if (side.Heading.Length > 0)
        {
            // Sparrow's small photograph sits in the corner the rule would run into.
            int rule = side.Portrait is not null && side.PortraitAt.Y < DossierLayout.HeadedTop ? side.PortraitAt.X - DossierLayout.TextLeft - 4 : page.Width - 2 * DossierLayout.TextLeft;
            Paper.Type(canvas, side.Heading, left, top, side.Locked ? Paper.Faded : Paper.Ink);
            canvas.Rect(left, top + 10, rule, 1, Paper.Faded);
        }

        if (side.Locked)
        {
            // A tab with nothing under it: rules where the words will go, and the stamp.
            for (int row = 0; row < 9; row++)
            {
                canvas.Rect(left, top + 30 + row * 16, page.Width - 2 * DossierLayout.TextLeft, 1, Paper.Faded * 0.3f);
            }

            Paper.Stamp(canvas, side.Stamp, new Vector2(page.Center.X, page.Y + 100), -0.14f, Paper.StampBlue * 0.85f, scale: 2);
            return;
        }

        if (side.Portrait is string who)
        {
            Rectangle at = new(page.X + side.PortraitAt.X, page.Y + side.PortraitAt.Y, side.PortraitAt.Width, side.PortraitAt.Height);
            DrawPortrait(canvas, at, who, side.PortraitShown);
            if (side.Kind == StoryPageKind.Person)
            {
                Paper.Clip(canvas, at.X + 10, at.Y - 2);
                Paper.Type(canvas, side.PortraitShown ? "On file" : "No photograph", at.Right + 8, at.Y + 6, Paper.Faded);
            }
        }

        foreach (DossierLine line in side.Lines)
        {
            int x = page.X + line.X, y = page.Y + line.Y;
            switch (line.Ink)
            {
                case DossierInk.Pencil:
                    Paper.Pencil(canvas, line.Text, x, y);
                    break;
                case DossierInk.Redacted:
                    Paper.Bar(canvas, x, y, line.Text.Length);
                    break;
                default:
                    Paper.Type(canvas, line.Text, x, y, line.Ink == DossierInk.Faded ? Paper.Faded : Paper.Ink);
                    break;
            }
        }

        foreach (DossierSlip slip in side.Slips)
        {
            Slip(canvas, slip.Lines, new Rectangle(page.X + slip.At.X, page.Y + slip.At.Y, slip.At.Width, slip.At.Height), StickyYellow, Paper.Ink, pencil: false, singed: false);
        }

        if (side.Stamp.Length > 0)
        {
            // Over a person's photograph, or in a mission's lower corner.
            bool person = side.Kind == StoryPageKind.Person;
            Vector2 middle = person
                ? new Vector2(page.X + side.PortraitAt.Right + 44, page.Y + side.PortraitAt.Y + 30)
                : new Vector2(page.Right - 34, page.Bottom - 22);
            Paper.Stamp(canvas, side.Stamp, middle, -0.12f, Paper.StampRed * (person ? 1f : 0.7f));
        }
    }

    /// <summary>
    /// A staff photograph: a white border and a head and shoulders in a few flat colours. Sparrow's is
    /// blacked out, as it is everywhere. Someone with a file and no photograph yet is an outline.
    /// </summary>
    private static void DrawPortrait(HudCanvas canvas, Rectangle at, string who, bool shown)
    {
        Rectangle picture = Paper.PhotoFrame(canvas, at);
        if (who == "sparrow")
        {
            canvas.Rect(picture.X, picture.Y, picture.Width, picture.Height, new Color(14, 13, 13));
            return;
        }

        canvas.Rect(picture.X, picture.Y, picture.Width, picture.Height, Backdrop);
        Likeness look = shown && Likenesses.TryGetValue(who, out Likeness known) ? known : new Likeness(new Color(40, 42, 46), new Color(40, 42, 46), new Color(40, 42, 46));
        Color skin = shown ? Skin : new Color(40, 42, 46);
        int cx = picture.Center.X, headTop = picture.Y + picture.Height / 5, headWidth = picture.Width * 2 / 5, headHeight = picture.Height * 2 / 5;
        int shoulders = picture.Bottom - picture.Height / 4;

        // Shoulders, the collar, the neck, the head.
        canvas.Rect(picture.X + 3, shoulders, picture.Width - 6, picture.Bottom - shoulders, look.Coat);
        canvas.Rect(picture.X + 6, shoulders - 2, picture.Width - 12, 2, look.Coat);
        canvas.Rect(cx - 3, shoulders - 1, 6, 5, look.Shirt);
        canvas.Rect(cx - 2, headTop + headHeight - 1, 4, shoulders - headTop - headHeight + 1, skin);
        canvas.Rect(cx - headWidth / 2, headTop, headWidth, headHeight, skin);

        // Hair, long or short; a hat over it.
        canvas.Rect(cx - headWidth / 2 - 1, headTop - 2, headWidth + 2, 5, look.Hair);
        if (look.Long)
        {
            canvas.Rect(cx - headWidth / 2 - 2, headTop, 3, headHeight + 4, look.Hair);
            canvas.Rect(cx + headWidth / 2 - 1, headTop, 3, headHeight + 4, look.Hair);
        }

        if (look.Hat)
        {
            canvas.Rect(cx - headWidth / 2 - 1, headTop - 6, headWidth + 2, 6, look.Coat);
            canvas.Rect(cx - headWidth / 2 - 5, headTop - 1, headWidth + 10, 2, look.Coat);
        }

        if (!shown)
        {
            return;
        }

        // Two eyes, and what goes round or under them.
        Color dark = new(30, 28, 28);
        int eyes = headTop + headHeight * 2 / 5;
        canvas.Rect(cx - 4, eyes, 2, 2, dark);
        canvas.Rect(cx + 2, eyes, 2, 2, dark);
        if (look.Glasses)
        {
            canvas.Rect(cx - 6, eyes - 1, 5, 1, dark);
            canvas.Rect(cx + 1, eyes - 1, 5, 1, dark);
            canvas.Rect(cx - 6, eyes + 2, 5, 1, dark);
            canvas.Rect(cx + 1, eyes + 2, 5, 1, dark);
        }

        if (look.Moustache)
        {
            canvas.Rect(cx - 3, eyes + 6, 6, 2, look.Hair);
        }

        if (who == "eaglet")
        {
            // The bar over the eyes, as the Registry prints a man it will not name.
            canvas.Rect(cx - headWidth / 2 - 2, eyes - 1, headWidth + 4, 4, new Color(14, 13, 13));
        }

        // Printed, not painted: washed a little towards grey.
        canvas.Rect(picture.X, picture.Y, picture.Width, picture.Height, new Color(120, 124, 130) * 0.22f);
    }
}
