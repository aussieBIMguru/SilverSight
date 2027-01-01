using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Hud;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

// The desk of cases, a folder opened into its three spreads, and the two forms a mission ends on.
public static partial class PaperScreens
{
    /// <summary>The most folder tabs shown down the left at once; a longer desk scrolls round the pick.</summary>
    private const int TabRows = 14;

    /// <summary>
    /// Case select: the desk from above. Folder tabs down the left, the picked folder large on the right,
    /// the clearance stamped in its corner. A sealed case shows its number only.
    /// </summary>
    private static void DrawCases(HudCanvas canvas, ScreenFlow flow, Texture2D? scene)
    {
        if (flow.Act == 3)
        {
            DrawThirdDesk(canvas, flow, scene);
            return;
        }

        // A case just closed: its stamp lands, and a beat later the next one's seal breaks.
        int justClosed = flow.JustClosed is string closedId && flow.Clock < ClosingSeconds ? IndexOfCase(flow.Desk, closedId) : -1;
        Paper.Desk(canvas);
        int left = Left(canvas);
        IReadOnlyList<CaseEntry> desk = flow.Desk;
        DrawActTabs(canvas, flow, left);
        int first = Math.Clamp(flow.Picked - TabRows / 2, 0, Math.Max(0, desk.Count - TabRows));
        for (int i = first; i < Math.Min(desk.Count, first + TabRows); i++)
        {
            CaseEntry entry = desk[i];
            CaseState state = Cases.StateOf(entry, flow.Clearance, flow.File);
            bool picked = i == flow.Picked;
            int y = 12 + (i - first) * 14, width = picked ? 114 : 104;
            bool breaking = justClosed >= 0 && i == justClosed + 1 && state != CaseState.Sealed;
            if (breaking && flow.Clock < 0.55f)
            {
                // Still sealed for the first half second.
                state = CaseState.Sealed;
            }
            canvas.Rect(left + 5, y + 2, width, 12, Color.Black * 0.35f);
            canvas.Rect(left + 4, y, width, 12, picked ? Paper.ManilaLit : state == CaseState.Sealed ? Paper.ManilaDark : Paper.Manila);
            canvas.Rect(left + 4, y, width, 1, Color.White * 0.2f);
            Paper.Type(canvas, NumberOf(entry), left + 8, y + 3, Paper.Ink);
            if (state == CaseState.Sealed)
            {
                Paper.Bar(canvas, left + 26, y + 3, 9 + i * 5 % 4);
            }
            else
            {
                string title = entry.Title.Length > 14 ? entry.Title[..14] : entry.Title;
                Paper.Type(canvas, title, left + 26, y + 3, picked ? Paper.Ink : Paper.Faded);
            }

            if (breaking && flow.Clock >= 0.55f)
            {
                // The seal's pieces fly off the tab.
                float out1 = (flow.Clock - 0.55f) / (ClosingSeconds - 0.55f);
                for (int piece = 0; piece < 6; piece++)
                {
                    float angle = piece * 1.05f + 0.3f;
                    canvas.Rect(left + 60 + (int)(MathF.Cos(angle) * out1 * 34f), y + 5 + (int)(MathF.Sin(angle) * out1 * 20f + out1 * out1 * 14f), 3, 3, new Color(138, 30, 26) * (1f - out1));
                }
            }

            // A small red corner on a closed case: its stamp, seen from the edge.
            if (state == CaseState.Closed)
            {
                canvas.Rect(left + width - 2, y + 2, 4, 8, Paper.StampRed);
            }
        }

        if (desk.Count > 0)
        {
            Rectangle big = new(left + 126, 20, ReadWidth - 134, 186);
            if (desk[flow.Picked].Source == CaseSource.Story)
            {
                DrawStoryFolder(canvas, flow, big);
            }
            else if (desk[flow.Picked].Source == CaseSource.Feats)
            {
                DrawFeatsFolder(canvas, flow, big);
            }
            else
            {
                DrawBigFolder(canvas, flow, desk[flow.Picked], big, scene, justClosed == flow.Picked);
            }
        }

        Paper.Note(canvas, flow.Note, 216);
        Paper.Keys(canvas, desk.Count > 0 && desk[flow.Picked].IsToRead ? (flow.Acts > 1 ? "Enter: read   A D: acts   Esc: clearance" : "Enter: read   Esc: clearance")
            : flow.Acts > 1 ? "Enter: open   Tab: go in   A D: acts   Esc: back" : "Enter: open   Tab: straight in   Esc: clearance");
    }

    private static int IndexOfCase(IReadOnlyList<CaseEntry> desk, string id)
    {
        for (int i = 0; i < desk.Count; i++)
        {
            if (desk[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Each level's site photograph, by level name; the host loads them. A level not in it has none yet.</summary>
    public static IReadOnlyDictionary<string, Texture2D>? Photos { get; set; }

    /// <summary>
    /// The site's photograph, where there is one: the level's own picture from <see cref="Photos"/>, washed
    /// towards grey as a print would be. It used to be whatever stood behind the menus, which was the
    /// wrong place as soon as there was more than one (Gavin, 24 Dec 2026: "the one for PLATFORM looks
    /// like BARRACKS"). Returns false if there is none to show.
    /// </summary>
    private static bool SitePhoto(HudCanvas canvas, CaseEntry entry, Texture2D? scene, Rectangle picture)
    {
        string? level = entry.Source == CaseSource.StandIn ? entry.Id : entry.Level;
        if (level is null || Photos is null || !Photos.TryGetValue(level, out Texture2D? photo))
        {
            return false;
        }

        scene = photo;
        canvas.Photo(scene, picture, new Color(176, 180, 186));
        canvas.Rect(picture.X, picture.Y, picture.Width, picture.Height, new Color(120, 124, 130) * 0.38f);
        return true;
    }

    private static string NumberOf(CaseEntry entry) => entry.Number > 0 ? $"{entry.Number:00}" : entry.Bonus || entry.Source == CaseSource.StandIn ? "--" : entry.IsToRead ? "::" : "++";

    /// <summary>The picked folder: closed with its stamp and best time, open with its photograph, or sealed with a number only.</summary>
    /// <summary>What a sealed bonus folder says under its seal.</summary>
    public const string BonusSealedLine = "UNTIL THE LAST CASE IS CLOSED";

    private static void DrawBigFolder(HudCanvas canvas, ScreenFlow flow, CaseEntry entry, Rectangle at, Texture2D? scene, bool stamping)
    {
        CaseState state = Cases.StateOf(entry, flow.Clearance, flow.File);
        Paper.Folder(canvas, at, 10, 62, lit: true);
        int x = at.X + 12, y = at.Y + 12;
        Paper.Type(canvas, entry.Number > 0 ? $"CASE {entry.Number:00}" : entry.Bonus || entry.Source == CaseSource.StandIn ? "BONUS" : "LOCAL", at.X + 16, at.Y - 5, Paper.Ink);

        // The clearance everything here is for, stamped in the corner.
        Paper.Stamp(canvas, ClearanceNames[flow.Clearance].ToUpperInvariant(), new Vector2(at.Right - 52, at.Y + 16), 0.06f, Paper.StampBlue);

        if (state == CaseState.Sealed)
        {
            // A number, a bar where the name would be, and a wax seal.
            Paper.Bar(canvas, x, y + 22, 18);
            Paper.Bar(canvas, x, y + 36, 12);
            Vector2 seal = new(at.Center.X, at.Y + 110);
            canvas.TurnedRect(seal, new Vector2(30f), 0.3f, new Color(120, 24, 22));
            canvas.TurnedRect(seal, new Vector2(30f), 1.1f, new Color(138, 30, 26));
            canvas.Ring(seal, 9f, 1.5f, new Color(86, 14, 14));
            canvas.Line(seal - new Vector2(0f, 12f), seal + new Vector2(0f, 12f), 1.5f, new Color(86, 14, 14));
            Paper.Type(canvas, "SEALED", at.Center.X - 18, at.Bottom - 24, Paper.Ink);
            if (entry.Bonus)
            {
                // A bonus file says how its seal is broken; a case in the campaign is simply next in turn.
                Paper.Type(canvas, BonusSealedLine, at.Center.X - BonusSealedLine.Length * 3, at.Bottom - 13, Paper.Ink);
            }

            return;
        }

        // The name large if it fits, and where it is.
        bool large = entry.Title.Length * PixelFont.Advance * 2 <= at.Width - 24;
        Paper.Type(canvas, entry.Title, x, y + 20, Paper.Ink, large ? 2 : 1);
        int below = y + 20 + (large ? 20 : 12);
        foreach (string line in Paper.Wrap(entry.Place + ".", Paper.Letters(at.Width - 24)))
        {
            Paper.Pencil(canvas, line, x, below);
            below += Paper.LinePitch;
        }

        float best = flow.File.BestSeconds(entry.Id, flow.Clearance);
        if (state == CaseState.Closed)
        {
            // Just closed: the stamp isn't there for a moment, then lands a size too big and settles.
            if (!stamping || flow.Clock >= 0.15f)
            {
                Paper.Stamp(canvas, "CLOSED", new Vector2(at.Center.X, at.Y + 112), -0.16f, Paper.StampRed, scale: stamping && flow.Clock < 0.22f ? 4 : 3);
            }

            Paper.Type(canvas, best > 0f ? $"Best time {MissionReport.Clock(best)}" : "Closed at a higher clearance", x, at.Bottom - 22, Paper.Ink);
            BadgeMarks(canvas, flow.BadgesFor(entry), flow.File, entry.Id, x, at.Bottom - 38);
            return;
        }

        // Open: a photograph on a clip, and what stands in the way of playing it, if anything.
        Rectangle photo = Paper.PhotoFrame(canvas, new Rectangle(x, at.Y + 78, 92, 62));
        Paper.Clip(canvas, photo.X + 12, photo.Y - 2);
        if (!SitePhoto(canvas, entry, scene, photo))
        {
            Paper.Pencil(canvas, "no photo yet", photo.X + 6, photo.Center.Y - 3, new Color(150, 154, 160));
        }

        Paper.Type(canvas, "OPEN", x + 104, at.Y + 84, Paper.Ink, 2);
        if (!entry.Built)
        {
            Paper.Pencil(canvas, "Not built yet.", x + 104, at.Y + 106, Paper.StampRed);
        }

        // What this case has earned so far, of what it offers: the marks only. Their names are in the dossier.
        BadgeMarks(canvas, flow.BadgesFor(entry), flow.File, entry.Id, x, at.Bottom - 16);
        if (entry.Id == flow.Withdrawn)
        {
            Paper.Stamp(canvas, "WITHDRAWN", new Vector2(at.Center.X + 20, at.Bottom - 34), -0.1f, Paper.StampBlue, scale: 2);
        }
    }

    private static readonly Color StickyYellow = new(238, 216, 112);
    private static readonly Color QuillGreen = new(30, 104, 62);
    private static readonly Color QuillSlip = new(214, 224, 200);

    /// <summary>
    /// The dossier: the folder open flat, two pages a spread. Orders, with Hask's pencil under the photograph;
    /// equipment, with Marsh's note and Quill's slip; objectives. All the words are there at once: nothing
    /// types itself out and nothing slides in.
    /// </summary>
    private static void DrawDossier(HudCanvas canvas, ScreenFlow flow, Texture2D? scene)
    {
        Under(canvas, flow);
        CaseEntry entry = flow.Case!;
        MissionDef? mission = flow.Mission;
        int pageWidth = Math.Min(172, (Math.Min(canvas.Width, 364) - 12) / 2), middle = canvas.Width / 2;
        Rectangle leftPage = new(middle - pageWidth - 2, 14, pageWidth, 204), rightPage = new(middle + 2, 14, pageWidth, 204);

        // The tab is as wide as the case's name needs, up to the folder's own width.
        int folderWidth = pageWidth * 2 + 14;
        string name = entry.Title.Length > Paper.Letters(folderWidth - 40) ? entry.Title[..Paper.Letters(folderWidth - 40)] : entry.Title;
        Paper.Folder(canvas, new Rectangle(leftPage.X - 5, 10, folderWidth, 212), 12, name.Length * PixelFont.Advance + 12);
        Paper.Type(canvas, name, leftPage.X + 13, 5, Paper.Ink);
        Paper.Page(canvas, leftPage, Paper.Sheet);
        Paper.Page(canvas, rightPage, Paper.Sheet);
        DossierLayout layout = flow.Dossier;
        int spreadAt = Math.Min(flow.Spread, layout.Spreads.Count - 1);
        DossierSpread spread = layout.Spreads[spreadAt];
        DrawSide(canvas, flow, entry, spread.Left, leftPage, scene);
        DrawSide(canvas, flow, entry, spread.Right, rightPage, scene);
        // A page turning: a leaf standing up from the spine for a moment. It is drawn over pages that have
        // already changed, so it holds nothing up.
        if (flow.SincePageTurn < PageTurnSeconds)
        {
            float turned = flow.SincePageTurn / PageTurnSeconds, lean = MathF.Cos(MathF.PI * (flow.PageTurnedForward ? turned : 1f - turned));
            int leaf = (int)(pageWidth * MathF.Abs(lean)), spine = canvas.Width / 2;
            Rectangle standing = lean >= 0f ? new Rectangle(spine, rightPage.Y, leaf, rightPage.Height) : new Rectangle(spine - leaf, leftPage.Y, leaf, leftPage.Height);
            canvas.Rect(standing.X + 2, standing.Y + 3, standing.Width, standing.Height, Color.Black * 0.3f);
            canvas.Rect(standing.X, standing.Y, standing.Width, standing.Height, new Color(212, 203, 178));
            canvas.Rect(lean >= 0f ? standing.Right - 1 : standing.X, standing.Y, 1, standing.Height, Color.Black * 0.25f);
        }

        string mark = $"{spreadAt + 1}/{layout.Spreads.Count}";
        Paper.Pencil(canvas, mark, rightPage.Right - 6 - mark.Length * PixelFont.Advance, rightPage.Bottom - 12);
        Paper.Keys(canvas, spreadAt == layout.Spreads.Count - 1 ? "Enter: issue and go   A D: pages   Esc: cases" : "Enter: next page   A D: pages   Tab: straight in   Esc: cases");
    }

    /// <summary>One page of the dossier, as the layout placed it: heading, photograph, lines, signature, notes; and on the last page, the stamp's box.</summary>
    private static void DrawSide(HudCanvas canvas, ScreenFlow flow, CaseEntry entry, DossierSide side, Rectangle page, Texture2D? scene)
    {
        if (side.Stone)
        {
            StonePage(canvas, side, page);
            return;
        }

        if (side.Heading.Length > 0)
        {
            Paper.Type(canvas, side.Heading, page.X + DossierLayout.TextLeft, page.Y + DossierLayout.Top);
            canvas.Rect(page.X + DossierLayout.TextLeft, page.Y + DossierLayout.Top + 10, page.Width - 2 * DossierLayout.TextLeft, 1, Paper.Faded);
        }

        if (side.Burnt)
        {
            BurntFoot(canvas, page);
        }

        if (side.Ruled)
        {
            NotebookRules(canvas, page);
        }

        if (side.Photo)
        {
            Rectangle photo = Paper.PhotoFrame(canvas, new Rectangle(page.X + DossierLayout.TextLeft + 6, page.Y + DossierLayout.Top + 4, page.Width - 30, DossierLayout.PhotoHeight));
            if (!SitePhoto(canvas, entry, scene, photo))
            {
                Paper.Pencil(canvas, "site photo to come", photo.X + 6, photo.Center.Y - 3, new Color(150, 154, 160));
            }

            Paper.Clip(canvas, photo.X + 14, photo.Y - 2);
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
                case DossierInk.Eagle:
                    canvas.Typed(line.Text, x, y, EagleBlue, slanted: true);
                    break;
                case DossierInk.Sparrow:
                    canvas.Typed(line.Text, x, y, SparrowBlack);
                    break;
                case DossierInk.Heading:
                    // A section's heading: small capitals in faded type, with a short rule under them.
                    Paper.Type(canvas, line.Text, x, y, Paper.Faded);
                    canvas.Rect(x, y + PixelFont.GlyphHeight + 1, line.Text.Length * PixelFont.Advance, 1, Paper.Faded * 0.6f);
                    break;
                default:
                    Paper.Type(canvas, line.Text, x, y, line.Ink == DossierInk.Faded ? Paper.Faded : Paper.Ink);
                    break;
            }
        }

        if (side.SignatureY >= 0)
        {
            Signature(canvas, flow.Mission, page.X + DossierLayout.TextLeft, page.Y + side.SignatureY);
        }

        foreach (DossierSlip slip in side.Slips)
        {
            Rectangle at = new(page.X + slip.At.X, page.Y + slip.At.Y, slip.At.Width, slip.At.Height);
            Slip(canvas, slip.Lines, at, slip.Quill ? QuillSlip : StickyYellow, slip.Quill ? QuillGreen : Paper.Ink, pencil: slip.Quill, singed: slip.Quill, slip.Heading);
        }

        if (side.Kind != DossierSideKind.Stamp)
        {
            return;
        }

        int rx = page.X + DossierLayout.TextLeft, top = page.Y + DossierLayout.Top;
        Paper.Type(canvas, "Clearance", rx, top, Paper.Faded);
        Paper.Type(canvas, ClearanceNames[flow.Clearance], rx, top + Paper.LinePitch);
        float best = flow.File.BestSeconds(entry.Id, flow.Clearance);
        Paper.Type(canvas, "Best time", rx + 84, top, Paper.Faded);
        Paper.Type(canvas, best > 0f ? MissionReport.Clock(best) : "none", rx + 84, top + Paper.LinePitch);

        // The box the stamp goes in. Confirm on this page issues the case.
        Rectangle box = new(rx + 8, top + 30, page.Width - 30, 46);
        canvas.Rect(box.X, box.Y, box.Width, 1, Paper.Faded);
        canvas.Rect(box.X, box.Bottom, box.Width, 1, Paper.Faded);
        canvas.Rect(box.X, box.Y, 1, box.Height, Paper.Faded);
        canvas.Rect(box.Right, box.Y, 1, box.Height + 1, Paper.Faded);
        Paper.Pencil(canvas, "stamp here", box.X + 6, box.Bottom - 12, new Color(160, 156, 148));
        Paper.Stamp(canvas, "ISSUED", new Vector2(box.Center.X, box.Center.Y - 3), -0.08f, Paper.StampRed * 0.35f, scale: 2);

        // What can be earned here, and what has been.
        if (flow.BadgesOnOffer.Count > 0)
        {
            int y = top + 90;
            Paper.Type(canvas, "COMMENDATIONS", rx, y);
            canvas.Rect(rx, y + 10, page.Width - 2 * DossierLayout.TextLeft, 1, Paper.Faded);
            BadgeList(canvas, flow.BadgesOnOffer, held: null, fresh: null, flow.File, entry.Id, rx, y + 16, page.Width - 2 * DossierLayout.TextLeft);
        }
    }

    /// <summary>Whoever signed it, and their office, under an order. Returns the y below it.</summary>
    private static int Signature(HudCanvas canvas, MissionDef? mission, int x, int y)
    {
        Color blueBlack = new(34, 44, 92);
        canvas.Typed(mission?.SignedBy ?? MissionDef.Ellery, x + 8, y, blueBlack, slanted: true);
        canvas.Line(new Vector2(x + 4, y + 10), new Vector2(x + 66, y + 8), 1f, blueBlack);
        Paper.Type(canvas, mission?.SignedAs ?? MissionDef.ElleryOffice, x + 8, y + 13, Paper.Faded);
        return y + 22;
    }

    /// <summary>
    /// A small piece of paper stuck or clipped to a page, where the layout put it: Marsh's yellow note,
    /// Quill's green slip with its corners singed.
    /// </summary>
    private static void Slip(HudCanvas canvas, IReadOnlyList<string> lines, Rectangle at, Color paper, Color ink, bool pencil, bool singed, string heading = "")
    {
        int headed = heading.Length > 0 ? Paper.LinePitch + 1 : 0;
        int x = at.X, y = at.Y, width = at.Width, height = at.Height;
        canvas.Rect(x + 1, y + 2, width, height, Color.Black * 0.25f);
        canvas.Rect(x, y, width, height, paper);
        canvas.Rect(x, y, width, 3, Color.Black * 0.06f);
        if (singed)
        {
            // Burnt away at two corners, with a brown edge to the burn.
            Color scorch = new(92, 62, 36);
            canvas.Rect(x + width - 6, y, 6, 4, scorch);
            canvas.Rect(x + width - 3, y, 3, 7, scorch);
            canvas.Rect(x + width - 3, y, 3, 3, Paper.Sheet);
            canvas.Rect(x, y + height - 4, 5, 4, scorch);
            canvas.Rect(x, y + height - 2, 2, 2, Paper.Sheet);
        }

        if (headed > 0)
        {
            // Whose it is, typed small along the top, with a rule under it.
            canvas.Typed(heading, x + DossierLayout.SlipInset, y + DossierLayout.SlipInset, ink * 0.6f);
            canvas.Rect(x + DossierLayout.SlipInset, y + DossierLayout.SlipInset + PixelFont.GlyphHeight + 1, heading.Length * PixelFont.Advance, 1, ink * 0.35f);
        }

        for (int i = 0; i < lines.Count; i++)
        {
            canvas.Typed(lines[i], x + DossierLayout.SlipInset, y + DossierLayout.SlipInset + 1 + headed + i * Paper.LinePitch, ink, slanted: pencil);
        }
    }
    /// <summary>
    /// Arriving: the picture comes up out of black, and the case's name, the place and the hour are typed
    /// at the lower left for a few seconds. Drawn over the mission, which is already being played: it never
    /// holds a key back.
    /// </summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="title">The case's name.</param>
    /// <param name="place">Where it is; may be empty.</param>
    /// <param name="when">The hour; may be empty.</param>
    /// <param name="clock">Seconds since the mission began.</param>
    public static void DrawArrival(HudCanvas canvas, string title, string place, string when, float clock)
    {
        if (clock >= ArrivalSeconds)
        {
            return;
        }

        // Black, then the scene through it.
        float black = 1f - Math.Clamp((clock - ArrivalBlackSeconds) / ArrivalFadeSeconds, 0f, 1f);
        if (black > 0f)
        {
            canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.Black * black);

            // The dossier's last stamp, still on the eye as the place comes up.
            if (clock < ArrivalBlackSeconds + 0.35f)
            {
                Paper.Stamp(canvas, "ISSUED", new Vector2(canvas.Width / 2f, canvas.Height / 2f - 10f), -0.08f, Paper.StampRed * black, clock < 0.06f ? 5 : 4);
            }
        }

        // The words come up at once, a line after a line, and go together at the end.
        float leaving = Math.Clamp((ArrivalSeconds - clock) / 0.6f, 0f, 1f);
        int x = Left(canvas) + 10, y = canvas.Height - 62;
        Color ink = new(226, 222, 206);
        float first = Math.Clamp(clock / 0.3f, 0f, 1f) * leaving;
        canvas.Typed(title, x + 1, y + 1, Color.Black * first, scale: 2);
        canvas.Typed(title, x, y, ink * first, scale: 2);
        canvas.Rect(x, y + 17, HudCanvas.TextWidth(title.Length, 2), 1, ink * (0.5f * first));
        float second = Math.Clamp((clock - 0.5f) / 0.3f, 0f, 1f) * leaving, third = Math.Clamp((clock - 0.9f) / 0.3f, 0f, 1f) * leaving;
        canvas.Typed(place, x + 1, y + 23, Color.Black * second);
        canvas.Typed(place, x, y + 22, ink * second);
        canvas.Typed(when, x + 1, y + 33, Color.Black * third);
        canvas.Typed(when, x, y + 32, ink * (0.85f * third));
    }

    /// <summary>Arriving: seconds of black, seconds the scene takes to come through it, and seconds the words stay in all. First guesses.</summary>
    public const float ArrivalBlackSeconds = 0.35f;

    /// <inheritdoc cref="ArrivalBlackSeconds"/>
    public const float ArrivalFadeSeconds = 1.3f;

    /// <inheritdoc cref="ArrivalBlackSeconds"/>
    public const float ArrivalSeconds = 5f;
    /// <summary>
    /// The redaction: black bars slam across the last view in broken rows until nothing is left but one
    /// word, and then that goes too. Drawn over the mission's own picture while the view is still falling.
    /// </summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="clock">Seconds since dying.</param>
    public static void DrawRedaction(HudCanvas canvas, float clock)
    {
        // Not before 0.7 s: the dials have shown what hit you by then.
        const float starts = 0.7f, full = 1.4f, rowHeight = 12f;
        if (clock < DeathFreezeSeconds)
        {
            return;
        }

        // 0.6: the view stops dead and turns into a frame of someone's film. Someone was watching. The
        // colour is washed out of it, it is lined like a monitor, and the ring from the intro is on it.
        canvas.Rect(0, 0, canvas.Width, canvas.Height, new Color(96, 100, 108) * 0.58f);
        for (int line = 0; line < canvas.Height; line += 2)
        {
            canvas.Rect(0, line, canvas.Width, 1, Color.Black * 0.16f);
        }

        DrawLens(canvas, TitleRing(canvas), LensRadius, cracked: false, 0.9f);
        canvas.Typed("FR 0005", Left(canvas) + ReadWidth - 64, canvas.Height - 16, new Color(200, 208, 220));
        if (!Calm && clock < DeathFreezeSeconds + 0.07f)
        {
            canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.White * 0.5f);
        }

        if (clock < starts)
        {
            return;
        }

        int rows = (int)MathF.Ceiling(canvas.Height / rowHeight);
        float each = (full - starts) / rows;
        int middleRow = rows / 2;
        for (int row = 0; row < rows; row++)
        {
            // Rows come in out of order, the middle one last.
            int order = row == middleRow ? rows - 1 : (row * 7 + 3) % (rows - 1);
            float since = clock - starts - order * each;
            if (since < 0f)
            {
                continue;
            }

            // Each bar is in pieces, with a gap that closes a moment after it lands.
            int y = (int)(row * rowHeight);
            int gapAt = (row * 53 + 17) % Math.Max(1, canvas.Width - 40), gap = since < 0.12f ? 26 : 0;
            canvas.Rect(0, y, gapAt, (int)rowHeight - 1, Color.Black);
            canvas.Rect(gapAt + gap, y, canvas.Width - gapAt - gap, (int)rowHeight - 1, Color.Black);
        }

        // Then nothing at all, until the form. (A name used to be typed here for a moment; Gavin: "dont just
        // randomly write sparrow in the redact effect at the end".)
        if (clock >= full)
        {
            canvas.Rect(0, 0, canvas.Width, canvas.Height, Color.Black);
        }
    }

    /// <summary>Seconds after dying at which the view freezes into a watched frame. The window stops the world then.</summary>
    public const float DeathFreezeSeconds = 0.6f;

    /// <summary>A wipe's length in seconds, when its folder is shut, when the stamp lands, and when the folder starts to drop away.</summary>
    public const float WipeSeconds = 1.35f;

    /// <inheritdoc cref="WipeSeconds"/>
    public const float WipeShutAt = 0.3f;

    /// <inheritdoc cref="WipeSeconds"/>
    public const float WipeStampAt = 0.42f;

    /// <inheritdoc cref="WipeSeconds"/>
    public const float WipeOpensAt = 1f;

    /// <summary>
    /// The wipe that ends a mission (Gavin: "mission complete and mission failed wipeouts"): the last view,
    /// a folder shutting over it from both sides, a stamp coming down on the folder, and the folder dropping
    /// away to show the page underneath. Drawn over whatever screen is up; it never holds a key back.
    /// </summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="stamp">What the stamp says: the case is closed, or withdrawn.</param>
    /// <param name="ink">The stamp's ink.</param>
    /// <param name="clock">Seconds since the mission ended.</param>
    /// <param name="scene">The last view; null leaves the page under it showing until the folder shuts.</param>
    public static void DrawWipe(HudCanvas canvas, string stamp, Color ink, float clock, Texture2D? scene)
    {
        if (clock < 0f || clock >= WipeSeconds)
        {
            return;
        }

        int width = canvas.Width, height = canvas.Height;
        if (clock < WipeShutAt)
        {
            // The view you left, losing its colour, and the two halves of a folder coming in over it.
            if (scene is not null)
            {
                canvas.Photo(scene, new Rectangle(0, 0, width, height), Color.Lerp(Color.White, new Color(150, 150, 156), clock / WipeShutAt));
            }

            float shut = clock / WipeShutAt;
            int cover = (int)(width / 2f * (1f - (1f - shut) * (1f - shut)));
            canvas.Rect(0, 0, cover, height, Paper.Manila);
            canvas.Rect(cover - 2, 0, 2, height, Paper.ManilaDark);
            canvas.Rect(width - cover, 0, cover, height, Paper.Manila);
            canvas.Rect(width - cover, 0, 2, height, Paper.ManilaDark);
            return;
        }

        // Shut: the folder's front. After a while it drops off the bottom of the screen.
        float dropping = Math.Clamp((clock - WipeOpensAt) / (WipeSeconds - WipeOpensAt), 0f, 1f);
        int down = (int)(height * dropping * dropping);
        canvas.Rect(0, down, width, height, Paper.Manila);
        canvas.Rect(0, down, width, 2, Color.White * 0.2f);
        canvas.Rect(width / 2 - 1, down, 2, height, Paper.ManilaDark * 0.5f);
        if (clock >= WipeStampAt)
        {
            // It lands big and settles: one frame oversized.
            int scale = clock < WipeStampAt + 0.06f ? 5 : 4;
            Paper.Stamp(canvas, stamp, new Vector2(width / 2f, height / 2f + down), -0.12f, ink, scale);
        }
    }

    /// <summary>The casualty form: typed, the last view clipped to its corner, stamped, and three lines to choose from.</summary>
    private static void DrawCasualty(HudCanvas canvas, ScreenFlow flow, Texture2D? scene)
    {
        Paper.Desk(canvas);
        Rectangle form = new(canvas.Width / 2 - 124, 10, 248, 206);
        Paper.Page(canvas, form, Paper.Sheet);
        int x = form.X + 12, y = form.Y + 10;
        Paper.Type(canvas, flow.FailedAlive ? "FAILURE REPORT" : "CASUALTY FORM", x, y);
        Paper.Type(canvas, "Registry form 7", form.Right - 104, y, Paper.Faded);
        canvas.Rect(x, y + 11, form.Width - 24, 1, Paper.Ink);

        (string cause, float seconds, int done, int of) = flow.Casualty;
        (string Label, string Value)[] fields =
        [
            ("Case", flow.Case?.Title ?? string.Empty), ("Clearance", ClearanceNames[flow.Clearance]), ("Time in the field", MissionReport.Clock(seconds)),
            ("Cause", cause), ("Objectives done", $"{done} of {of}"),
        ];
        y += 20;
        foreach ((string label, string value) in fields)
        {
            Paper.Type(canvas, label, x, y, Paper.Faded);
            Paper.Type(canvas, value, x + 110, y);
            canvas.Rect(x + 108, y + 9, 76, 1, Paper.Faded * 0.5f);
            y += 13;
        }

        // The last thing Sparrow saw, as a surveillance frame, clipped to the corner.
        Rectangle photo = Paper.PhotoFrame(canvas, new Rectangle(form.Right - 86, form.Y + 96, 76, 48));
        if (scene is not null)
        {
            canvas.Photo(scene, photo, new Color(150, 156, 164));
        }

        Paper.Clip(canvas, photo.X + 30, photo.Y - 5);
        Paper.Stamp(canvas, flow.FailedAlive ? "MISSION FAILED" : "LOST IN THE FIELD", new Vector2(form.X + 92, form.Y + 122), -0.09f, Paper.StampRed, scale: 1);

        // Three ways on, the first picked.
        string[] choices = ["Re-open the case", "Return to cases", "Quit to title"];
        y = form.Bottom - 50;
        canvas.Rect(x, y - 6, form.Width - 24, 1, Paper.Faded);
        for (int i = 0; i < choices.Length; i++)
        {
            if (flow.Picked == i)
            {
                Paper.Pick(canvas, x + 12, y, choices[i].Length);
            }

            Paper.Type(canvas, $"{i + 1}.", x - 2, y, Paper.Faded);
            Paper.Type(canvas, choices[i], x + 12, y);
            y += 13;
        }

        Paper.Keys(canvas, "Enter: choose   W S: move");
    }

    /// <summary>The most rows of figures an after-action report with badges under them has room for.</summary>
    public const int ReportFigureRows = 10;

    /// <summary>Where a line's value starts, in pixels from its label.</summary>
    public const int ReportValueAt = 16 * PixelFont.Advance;

    // The report's lines, with its hits drawn as figures: they take two rows.
    private static void Figures(HudCanvas canvas, ScreenFlow flow, int lines, int rows, int x, int y)
    {
        for (int i = 0; i < lines && i < flow.Report.Count && rows > 0; i++)
        {
            if (flow.Hits is HitCount hits && flow.Report[i].StartsWith(MissionReport.HitsLabel, StringComparison.Ordinal))
            {
                Paper.Type(canvas, MissionReport.HitsLabel, x, y + (HitFigures.FigureHeight - PixelFont.GlyphHeight) / 2);
                HitFigures.Draw(canvas, hits, x + ReportValueAt, y);
                y += HitFigures.Rows * Paper.LinePitch;
                rows -= HitFigures.Rows;
                continue;
            }

            Paper.Type(canvas, flow.Report[i], x, y);
            y += Paper.LinePitch;
            rows--;
        }
    }

    // Closed; or, where the mission ends some other way (PLANE), what it says of that, small enough to go on the form.
    private static void ReportStamp(HudCanvas canvas, ScreenFlow flow, Vector2 at, int scale)
    {
        string? end = flow.Case is CaseEntry entry ? Cases.MissionOf(entry, null)?.EndStamp : null;
        Paper.Stamp(canvas, end ?? "CLOSED", end is null ? at : at with { X = MathF.Min(at.X, canvas.Width / 2f + 62f) }, -0.14f, Paper.StampRed, end is null ? scale : 1);
    }

    /// <summary>The after-action report: the mission loop's figures on the same form, the badges the run earned, and the stamp.</summary>
    private static void DrawReport(HudCanvas canvas, ScreenFlow flow)
    {
        Paper.Desk(canvas);
        Rectangle form = new(canvas.Width / 2 - 124, 10, 248, 206);
        Paper.Page(canvas, form, Paper.Sheet);
        int x = form.X + 12, y = form.Y + 10;
        Paper.Type(canvas, "AFTER-ACTION REPORT", x, y);
        canvas.Rect(x, y + 11, form.Width - 24, 1, Paper.Ink);
        Paper.Type(canvas, flow.Case?.Title ?? string.Empty, x, y + 18);
        Paper.Type(canvas, ClearanceNames[flow.Clearance], x + 130, y + 18, Paper.Faded);
        IReadOnlyList<BadgeKind> offered = flow.BadgesOnOffer;
        if (offered.Count == 0 || flow.Case is null)
        {
            Figures(canvas, flow, flow.Report.Count, (form.Height - 70) / Paper.LinePitch, x, y + 36);
            ReportStamp(canvas, flow, new Vector2(form.Right - 78, form.Bottom - 42), scale: 3);
            Paper.Keys(canvas, "Any key: back to the cases");
            return;
        }

        // With badges to show, the figures keep the top of the form and the remarks that only repeated
        // them (nobody killed, never seen) give way to the badges themselves.
        int figures = 0;
        while (figures < flow.Report.Count && flow.Report[figures].Length > 0)
        {
            figures++;
        }

        Figures(canvas, flow, figures, ReportFigureRows, x, y + 36);
        ReportStamp(canvas, flow, new Vector2(form.Right - 54, form.Y + 121), scale: 2);
        int badgesAt = form.Y + 46 + ReportFigureRows * Paper.LinePitch + 6;
        Paper.Type(canvas, "COMMENDATIONS", x, badgesAt);
        canvas.Rect(x, badgesAt + 10, form.Width - 24, 1, Paper.Faded);
        BadgeList(canvas, offered, flow.BadgesThisRun, flow.BadgesNew, flow.File, flow.Case.Id, x, badgesAt + 16, form.Width - 24);
        Paper.Keys(canvas, "Any key: back to the cases");
    }
}
