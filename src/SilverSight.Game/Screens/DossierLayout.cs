using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

/// <summary>How a line of a dossier page is written.</summary>
public enum DossierInk
{
    /// <summary>Typed, in ink.</summary>
    Typed,
    /// <summary>Typed, faded.</summary>
    Faded,
    /// <summary>Pencilled, slanted.</summary>
    Pencil,
    /// <summary>Blacked out: a bar as long as the words.</summary>
    Redacted,
    /// <summary>Written in ink by hand, upright: the Chief's own note where Hask's pencil used to be.</summary>
    Hand,
    /// <summary>A small heading over a section of the briefing: SITUATION, or who the section is from (R35).</summary>
    Heading,
    /// <summary>Eagle's hand: blue ballpoint, in a hurry (R65).</summary>
    Eagle,
    /// <summary>Sparrow's hand: black ink, upright, no waste (R65).</summary>
    Sparrow,
}

/// <summary>What a page of the dossier is for.</summary>
public enum DossierSideKind
{
    /// <summary>The field order's words.</summary>
    Orders,
    /// <summary>What is signed out, and the notes stuck to it.</summary>
    Equipment,
    /// <summary>The objectives.</summary>
    Objectives,
    /// <summary>The last page: clearance, best time, badges, and the box the stamp goes in.</summary>
    Stamp,
}

/// <summary>One line of words on a dossier page, placed. Positions are from the page's top left corner.</summary>
/// <param name="Text">The words.</param>
/// <param name="X">Left edge.</param>
/// <param name="Y">Top edge.</param>
/// <param name="Ink">How it is written.</param>
public readonly record struct DossierLine(string Text, int X, int Y, DossierInk Ink);

/// <summary>A note stuck to a dossier page, placed: Marsh's yellow one or Quill's green slip.</summary>
/// <param name="At">The note, from the page's top left corner.</param>
/// <param name="Lines">Its words, wrapped to fit it.</param>
/// <param name="Quill">True for Quill's slip; false for Marsh's note.</param>
public sealed record DossierSlip(Rectangle At, IReadOnlyList<string> Lines, bool Quill)
{
    /// <summary>Who it is from, as a small heading along its top; empty for none (the second half of a note cut across two pages).</summary>
    public string Heading { get; init; } = string.Empty;

    /// <summary>Pixels the heading takes from the top of the note: a line, or nothing.</summary>
    public int HeadingHeight => Heading.Length > 0 ? Paper.LinePitch + 1 : 0;

    /// <summary>The rectangle the words cover, from the page's top left corner: under the heading, if there is one.</summary>
    public Rectangle Words
    {
        get
        {
            int longest = 0;
            foreach (string line in Lines)
            {
                longest = Math.Max(longest, line.Length);
            }

            return new Rectangle(At.X + DossierLayout.SlipInset, At.Y + DossierLayout.SlipInset + 1 + HeadingHeight, longest * PixelFont.Advance, Math.Max(0, Lines.Count * Paper.LinePitch - 2));
        }
    }
}

/// <summary>One page of the dossier: its heading, its lines and its notes, all placed.</summary>
public sealed class DossierSide(DossierSideKind kind, string heading)
{
    /// <summary>What the page is for.</summary>
    public DossierSideKind Kind { get; } = kind;

    /// <summary>The heading typed across its top with a rule under it; empty for none.</summary>
    public string Heading { get; } = heading;

    /// <summary>Its lines.</summary>
    public List<DossierLine> Lines { get; } = [];

    /// <summary>Its notes.</summary>
    public List<DossierSlip> Slips { get; } = [];

    /// <summary>True where the site's photograph is clipped to the top of the page.</summary>
    public bool Photo { get; init; }

    /// <summary>True for a sheet pulled out of a fire: its foot is burnt away.</summary>
    public bool Burnt { get; init; }

    /// <summary>True for a page that is a stone wall with the words scratched in it.</summary>
    public bool Stone { get; init; }

    /// <summary>True for a page torn out of a notebook: ruled, with a margin.</summary>
    public bool Ruled { get; init; }

    /// <summary>The top of the section chief's signature, or −1 where she has not signed.</summary>
    public int SignatureY { get; set; } = -1;
}

/// <summary>Two facing pages.</summary>
/// <param name="Left">The left page.</param>
/// <param name="Right">The right page.</param>
public sealed record DossierSpread(DossierSide Left, DossierSide Right);

/// <summary>
/// Where every word of a dossier goes (R20). The order, the notes and the objectives are laid out into as
/// many spreads as they need, so nothing runs off a page and nothing is cut short: a long order turns
/// over, a note that will not fit under the equipment list is made wider or moved to the next page. It
/// draws nothing; <see cref="PaperScreens"/> draws what it says, and the flow counts its spreads.
/// </summary>
/// <remarks>
/// Before this, an order's overflow ran straight off the foot of the right page, Hask's pencil was dropped
/// where it met the foot, and a note was as tall as its words whether or not the page was (Gavin, 24 Dec
/// 2026: "sticky notes on briefing pages overflowing pages").
/// </remarks>
public sealed class DossierLayout
{
    /// <summary>A page's height, the left edge of its words and the top of them, in pixels.</summary>
    public const int PageHeight = 204;

    /// <inheritdoc cref="PageHeight"/>
    public const int TextLeft = 7;

    /// <inheritdoc cref="PageHeight"/>
    public const int Top = 8;

    /// <summary>Where words start under a page's heading.</summary>
    public const int HeadedTop = Top + 16;

    /// <summary>The lowest a word may reach on a left page, and on a right one, which keeps its corner for the page number.</summary>
    public const int LeftFoot = 196;

    /// <inheritdoc cref="LeftFoot"/>
    public const int RightFoot = 188;

    /// <summary>The lowest a word may reach on a sheet whose foot is burnt away.</summary>
    public const int BurntFoot = 164;

    /// <summary>The photograph's height on the first right page, and where words start under it.</summary>
    public const int PhotoHeight = 58;

    /// <inheritdoc cref="PhotoHeight"/>
    public const int UnderPhoto = Top + 4 + PhotoHeight + 8;

    /// <summary>The signature's height with the office under it.</summary>
    public const int SignatureHeight = 22;

    /// <summary>Pixels between a note's edge and its words, and between one note and the next.</summary>
    public const int SlipInset = 5;

    /// <inheritdoc cref="SlipInset"/>
    public const int SlipGap = 8;

    /// <summary>Pixels a page's margins take from a note at its widest: it is never wider than the page less this.</summary>
    public const int SlipWidestMargin = 14;

    /// <summary>The most rows of the equipment list; more than this and the last row says how many are left out.</summary>
    public const int IssuedRows = 12;

    private readonly List<DossierSpread> _spreads = [];

    /// <summary>The spreads, in the order they are turned through. Never fewer than three.</summary>
    public IReadOnlyList<DossierSpread> Spreads => _spreads;

    /// <summary>The width of a page this was laid out for.</summary>
    public int PageWidth { get; }

    /// <summary>How wide a page is on a picture of a given width: 172 pixels, less on a narrow one.</summary>
    public static int PageWidthFor(int canvasWidth) => Math.Min(172, (Math.Min(canvasWidth, 364) - 12) / 2);

    /// <summary>Lays a mission's dossier out.</summary>
    /// <param name="mission">The mission; null for a case with none.</param>
    /// <param name="clearance">The clearance it is opened at: objectives above it are blacked out.</param>
    /// <param name="pageWidth">A page's width in pixels.</param>
    /// <param name="issued">The equipment list's rows: how many, and what.</param>
    public DossierLayout(MissionDef? mission, int clearance, int pageWidth, IReadOnlyList<(string Count, string Thing)> issued)
    {
        PageWidth = pageWidth;
        List<DossierSide> sides = [];
        Orders(mission, sides);
        Pair(sides, DossierSideKind.Orders);
        sides.Clear();
        Equipment(mission, issued, sides);
        Pair(sides, DossierSideKind.Equipment);
        sides.Clear();
        Objectives(mission, clearance, sides);
        Pair(sides, DossierSideKind.Objectives);
    }

    private int Letters => Paper.Letters(PageWidth - 2 * TextLeft);

    /// <summary>Turns a run of pages into spreads, with a blank page at the end if they are odd.</summary>
    private void Pair(List<DossierSide> sides, DossierSideKind kind)
    {
        if (sides.Count % 2 == 1)
        {
            sides.Add(new DossierSide(kind, string.Empty));
        }

        for (int i = 0; i < sides.Count; i += 2)
        {
            _spreads.Add(new DossierSpread(sides[i], sides[i + 1]));
        }
    }

    private static int FootOf(int side) => side % 2 == 0 ? LeftFoot : RightFoot;

    /// <summary>
    /// The order: typed down the left page, on under the photograph, and over to as many more pages as it
    /// needs. Her signature under its last line; Hask's pencil after that.
    /// </summary>
    private void Orders(MissionDef? mission, List<DossierSide> sides)
    {
        int at = 0, y = HeadedTop;

        // In Act Three it is a note from whichever of the two isn't going in, in their own hand (R65).
        string? by = mission?.OrdersFrom;
        int StartOf(int side) => side % 2 == 0 ? HeadedTop : side == 1 ? UnderPhoto : Top;
        DossierSide Side(int side)
        {
            while (sides.Count <= side)
            {
                int index = sides.Count;
                string first = mission?.Scratched == true ? ScratchedHeading : mission?.NoOrder == true ? NoOrderHeading : by is null ? "FIELD ORDER" : $"TO {mission!.Agent}, FROM {by.ToUpperInvariant()}";
                string heading = index % 2 == 1 ? string.Empty : index == 0 ? first : by is null ? "FIELD ORDER, continued" : "OVERLEAF";
                sides.Add(new DossierSide(DossierSideKind.Orders, heading) { Photo = index == 1, Burnt = index == 0 && mission?.Burnt == true, Stone = index == 0 && mission?.Scratched == true, Ruled = index == 0 && by is not null });
            }

            return sides[side];
        }

        void Turn()
        {
            at++;
            y = StartOf(at);
        }

        void Line(string text, DossierInk ink)
        {
            if (text.Length == 0)
            {
                // A gap between paragraphs: not kept at the top of a page.
                y += y == StartOf(at) ? 0 : Paper.LinePitch;
                return;
            }

            if (y + PixelFont.GlyphHeight > (Side(at).Burnt ? BurntFoot : FootOf(at)))
            {
                Turn();
            }

            Side(at).Lines.Add(new DossierLine(text, TextLeft, y, ink));
            y += Paper.LinePitch;
        }

        // A heading is never left alone at the foot of a page: it turns over with the line under it.
        void Head(string text)
        {
            y += y == StartOf(at) ? 0 : 2;
            if (y + Paper.LinePitch + PixelFont.GlyphHeight > FootOf(at))
            {
                Turn();
            }

            Side(at).Lines.Add(new DossierLine(text, TextLeft, y, DossierInk.Heading));
            y += Paper.LinePitch + 1;
        }

        Side(1);
        bool any = false;
        if ((mission?.Briefing.Length ?? 0) > 0 && mission?.Scratched != true && by is null)
        {
            // Where things stand, before anyone has their say (Gavin, 25 Dec 2026: "an overview of where
            // the mission is at currently, then sections from each guide from there").
            Head(SituationHeading);
        }

        foreach (string paragraph in mission?.Briefing ?? [])
        {
            foreach (string line in Paper.Wrap(paragraph, Letters))
            {
                Line(line, by is null ? DossierInk.Typed : HandOf(by));
                any = true;
            }

            Line(string.Empty, DossierInk.Typed);
        }

        if (!any)
        {
            Line("No orders on file.", DossierInk.Typed);
        }
        else if (mission?.NoOrder != true)
        {
            // Signed under the last line, on whichever page that is; whole, never across a turn.
            int top = y == StartOf(at) ? y : y - 6;
            if (top + SignatureHeight > FootOf(at))
            {
                Turn();
                top = y;
            }

            Side(at).SignatureY = top;
            y = top + SignatureHeight + 6;
        }

        bool pencilled = false;
        string lastFrom = string.Empty;
        foreach (DossierNote note in mission?.Notes ?? [])
        {
            // Hask's pencil; or the Chief's own hand in ink. Each under a small heading that says whose
            // it is; and in Act Three whichever agent is answering the other. Marsh's and Quill's are stuck to
            // the equipment pages.
            if (HandOf(note.From) is not (DossierInk.Hand or DossierInk.Pencil or DossierInk.Eagle or DossierInk.Sparrow))
            {
                continue;
            }

            if (!pencilled && at == 0)
            {
                // On the first spread they write under the photograph, not under her signature.
                Turn();
            }

            pencilled = true;
            if (!string.Equals(lastFrom, note.From, StringComparison.OrdinalIgnoreCase))
            {
                Head(SectionName(note.From));
                lastFrom = note.From;
            }

            foreach (string line in Paper.Wrap(note.Text, Letters))
            {
                if (y + PixelFont.GlyphHeight > FootOf(at))
                {
                    Turn();
                }

                Side(at).Lines.Add(new DossierLine(line, TextLeft, y, HandOf(note.From)));
                y += Paper.LinePitch;
            }

            y += 4;
        }
    }

    /// <summary>
    /// What is signed out, with Marsh's notes stuck under the list and Quill's slips opposite. A note that
    /// will not fit where it belongs is made as wide as the page; if that is not enough it goes to the
    /// next page with room; and one too long for a whole page is cut across two.
    /// </summary>
    private void Equipment(MissionDef? mission, IReadOnlyList<(string Count, string Thing)> issued, List<DossierSide> sides)
    {
        List<int> cursors = [];
        int StartOf(int side) => side % 2 == 0 ? HeadedTop : Top + 6;
        DossierSide Side(int side)
        {
            while (sides.Count <= side)
            {
                int index = sides.Count;
                sides.Add(new DossierSide(DossierSideKind.Equipment, index % 2 == 1 ? string.Empty : index == 0 ? "EQUIPMENT ISSUED" : "EQUIPMENT ISSUED, notes"));
                cursors.Add(StartOf(index));
            }

            return sides[side];
        }

        DossierSide list = Side(0);
        Side(1);
        int y = HeadedTop, shown = issued.Count > IssuedRows ? IssuedRows - 1 : issued.Count;
        for (int i = 0; i < shown; i++)
        {
            string thing = issued[i].Thing.Length > Letters - 3 ? issued[i].Thing[..(Letters - 3)] : issued[i].Thing;
            list.Lines.Add(new DossierLine(issued[i].Count, TextLeft, y, DossierInk.Faded));
            list.Lines.Add(new DossierLine(thing, TextLeft + 14, y, DossierInk.Typed));
            y += Paper.LinePitch + 1;
        }

        if (shown < issued.Count)
        {
            list.Lines.Add(new DossierLine($"and {issued.Count - shown} more", TextLeft + 14, y, DossierInk.Faded));
            y += Paper.LinePitch + 1;
        }

        list.Lines.Add(new DossierLine("Body armour: none issued", TextLeft, y + 4, DossierInk.Typed));
        list.Lines.Add(new DossierLine($"Signed out to: {mission?.Agent ?? "SPARROW"}", TextLeft, y + 18, DossierInk.Faded));
        cursors[0] = y + 38;

        void Stick(string text, bool quill, int from)
        {
            // Headed with whose it is; the second half of one cut across two pages is not headed again.
            string heading = SectionName(quill ? "quill" : "marsh");
            int usual = PageWidth - (quill ? 22 : 26), widest = PageWidth - SlipWidestMargin;
            for (int side = from; ; side++)
            {
                DossierSide page = Side(side);
                int room = FootOf(side) - cursors[side], head = heading.Length > 0 ? Paper.LinePitch + 1 : 0;
                foreach (int width in (int[])[usual, widest])
                {
                    List<string> lines = Paper.Wrap(text, Paper.Letters(width - 2 * SlipInset));
                    int height = lines.Count * Paper.LinePitch + 2 * SlipInset + head;
                    if (height <= room)
                    {
                        page.Slips.Add(new DossierSlip(new Rectangle((PageWidth - width) / 2, cursors[side], width, height), lines, quill) { Heading = heading });
                        cursors[side] += height + SlipGap;
                        return;
                    }
                }

                if (cursors[side] == StartOf(side))
                {
                    // A whole empty page is not enough for it: as much as fits here, the rest overleaf.
                    List<string> lines = Paper.Wrap(text, Paper.Letters(widest - 2 * SlipInset));
                    int fit = Math.Max(1, (room - 2 * SlipInset - head) / Paper.LinePitch);
                    page.Slips.Add(new DossierSlip(new Rectangle(SlipWidestMargin / 2, cursors[side], widest, fit * Paper.LinePitch + 2 * SlipInset + head), lines.GetRange(0, fit), quill) { Heading = heading });
                    cursors[side] = FootOf(side);
                    text = string.Join(' ', lines.Skip(fit));
                    heading = string.Empty;
                }
            }
        }

        foreach (DossierNote note in mission?.Notes ?? [])
        {
            if (string.Equals(note.From, "quill", StringComparison.OrdinalIgnoreCase))
            {
                Stick(note.Text, quill: true, from: 1);
            }
        }

        foreach (DossierNote note in mission?.Notes ?? [])
        {
            if (string.Equals(note.From, "marsh", StringComparison.OrdinalIgnoreCase))
            {
                Stick(note.Text, quill: false, from: 0);
            }
        }
    }

    /// <summary>
    /// Every objective, those above this clearance blacked out line for line. They run on to more pages
    /// if they must; the last spread always has the stamp's page on its right.
    /// </summary>
    private void Objectives(MissionDef? mission, int clearance, List<DossierSide> sides)
    {
        int at = 0, y = HeadedTop;
        (int Side, int Line) last = (0, 0);
        DossierSide Side(int side)
        {
            while (sides.Count <= side)
            {
                int index = sides.Count;
                sides.Add(new DossierSide(DossierSideKind.Objectives, index % 2 == 1 ? string.Empty : index == 0 ? "OBJECTIVES" : "OBJECTIVES, continued"));
            }

            return sides[side];
        }

        Side(0);
        foreach (ObjectiveDef objective in mission?.Objectives ?? [])
        {
            if (objective.NotInFolder)
            {
                continue;
            }

            bool cleared = Mission.RankOf(objective.From) <= clearance;
            List<string> wrapped = Paper.Wrap(objective.Text, Letters - 2);
            int start = at % 2 == 0 ? HeadedTop : Top;

            // Kept together where it can be: an order is not split across a turn for the sake of a line.
            if (y > start && y + wrapped.Count * Paper.LinePitch - 2 > FootOf(at))
            {
                at++;
                y = at % 2 == 0 ? HeadedTop : Top;
            }

            last = (at, Side(at).Lines.Count);
            Side(at).Lines.Add(new DossierLine("-", TextLeft, y, DossierInk.Typed));
            foreach (string line in wrapped)
            {
                if (y + PixelFont.GlyphHeight > FootOf(at))
                {
                    at++;
                    y = at % 2 == 0 ? HeadedTop : Top;
                }

                Side(at).Lines.Add(new DossierLine(line, TextLeft + 12, y, cleared ? DossierInk.Typed : DossierInk.Redacted));
                y += Paper.LinePitch;
            }

            y += 3;
        }

        // The stamp's page is the right page of the last spread. Where the objectives just filled theirs, the last of them goes over
        // with it: a page headed "continued" with nothing on it looked like something left out.
        if (sides.Count % 2 == 0)
        {
            DossierSide full = sides[^1], over = Side(sides.Count);
            if (last.Side == sides.Count - 2)
            {
                int up = full.Lines[last.Line].Y - HeadedTop;
                foreach (DossierLine line in full.Lines.Skip(last.Line))
                {
                    over.Lines.Add(line with { Y = line.Y - up });
                }

                full.Lines.RemoveRange(last.Line, full.Lines.Count - last.Line);
            }
        }

        sides.Add(new DossierSide(DossierSideKind.Stamp, string.Empty));
    }

    /// <summary>What somebody writes in on the orders' own pages, by name; typed for anyone whose words are stuck on elsewhere.</summary>
    public static DossierInk HandOf(string from) => from.ToLowerInvariant() switch
    {
        "ellery" => DossierInk.Hand,
        "hask" => DossierInk.Pencil,
        "eagle" => DossierInk.Eagle,
        "sparrow" => DossierInk.Sparrow,
        _ => DossierInk.Typed,
    };

    /// <summary>What heads the first part of every briefing: where things stand now, and what the job is for.</summary>
    public const string SituationHeading = "SITUATION";

    /// <summary>
    /// What a section of a briefing is headed with, by who it is from (<see cref="DossierNote.From"/>):
    /// the people who brief Sparrow, as STORY has them. Anyone else is headed with their name as given.
    /// </summary>
    public static string SectionName(string from) => from.ToLowerInvariant() switch
    {
        "ellery" => "THE CHIEF",
        "hask" => "HASK, CONTROL",
        "quill" => "QUILL, EQUIPMENT",
        "marsh" => "MARSH",
        "sparrow" => "SPARROW, UNDERNEATH",
        "eagle" => "EAGLE, UNDERNEATH",
        _ => from.ToUpperInvariant(),
    };

    /// <summary>What heads the first page of a mission nobody ordered, and its equipment list's one row.</summary>
    public const string NoOrderHeading = "NO ORDER ON FILE", ScratchedHeading = "ON THE CELL WALL", NothingIssued = "NOTHING";

    /// <summary>
    /// What a mission signs out to you: its weapons with how many, then its gadgets. A mission that issues
    /// nothing in particular (a test level) shows the standard four.
    /// </summary>
    /// <param name="mission">The mission; null for a case with none.</param>
    /// <param name="clearance">The clearance it is opened at: what is left in the level at that clearance is not signed out. Null for everything it could issue.</param>
    public static List<(string Count, string Thing)> Issued(MissionDef? mission, int? clearance = null)
    {
        if (mission?.StartsUnarmed == true)
        {
            // Nothing was signed out: what you had was taken from you (PRISON).
            return [("0", NothingIssued)];
        }

        List<(string, string)> issued = [];
        foreach (LoadoutItem item in mission?.Loadout ?? [])
        {
            if ((clearance is null || item.Upto is null || clearance <= Mission.RankOf(item.Upto)) && SilverSight.Sim.Weapons.Arsenal.Find(item.Weapon) is SilverSight.Sim.Weapons.WeaponDefinition weapon)
            {
                issued.Add((item.Count > 0 ? $"{item.Count}" : "1", weapon.Name));
            }
        }

        foreach (ItemKind gadget in mission?.Kit ?? [])
        {
            issued.Add(("1", SilverSight.Sim.Gear.Devices.NameOf(gadget, CardLevel.None)));
        }

        if (issued.Count == 0 && mission?.Loadout.Length > 0)
        {
            // All of it is to be found once there (RESCUE on Covert Agent).
            return [("0", NothingIssued)];
        }

        if (issued.Count == 0)
        {
            foreach (SilverSight.Sim.Weapons.WeaponDefinition weapon in SilverSight.Sim.Weapons.Arsenal.CoreFour)
            {
                issued.Add(("1", weapon.Name));
            }
        }

        return issued;
    }
}