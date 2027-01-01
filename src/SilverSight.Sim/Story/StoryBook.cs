namespace SilverSight.Sim.Story;

/// <summary>How a line of the story dossier is written.</summary>
public enum StoryInk
{
    /// <summary>Typed, in ink: the Registry's own voice.</summary>
    Typed,
    /// <summary>Typed, faded: a label, or nothing much.</summary>
    Faded,
    /// <summary>Hask's pencil.</summary>
    Pencil,
    /// <summary>Marsh's yellow note, typed.</summary>
    Marsh,
    /// <summary>Blacked out: a bar as long as the words it hides. The words themselves are not kept.</summary>
    Redacted,
}

/// <summary>What a page of the story dossier is.</summary>
public enum StoryPageKind
{
    /// <summary>The front sheet: what the file is, and how much of it there is.</summary>
    Cover,
    /// <summary>Sparrow's own sheet.</summary>
    Sparrow,
    /// <summary>What happened on one mission.</summary>
    Account,
    /// <summary>What was noticed and found on one mission, or a hint to what was missed.</summary>
    Clues,
    /// <summary>One person: a picture and what is known.</summary>
    Person,
    /// <summary>Whoever is behind it all.</summary>
    Unknown,
    /// <summary>One contract killer's wanted page: a large picture, an outline until they are met.</summary>
    Wanted,
}

/// <summary>One piece of the story, with the condition for showing it.</summary>
/// <param name="Text">The words.</param>
/// <param name="Ink">How they are written.</param>
/// <param name="Gate">When they may be shown.</param>
/// <param name="Barred">True if a black bar stands in their place until then; false if there is nothing.</param>
public sealed record StoryText(string Text, StoryInk Ink = StoryInk.Typed, StoryGate Gate = default, bool Barred = false)
{
    /// <summary>A second condition, either of which will do; null for none.</summary>
    public StoryGate? Or { get; init; }

    /// <summary>Whether a file has got far enough to read this.</summary>
    public bool Open(StoryProgress progress) => Gate.Open(progress) || (Or is StoryGate other && other.Open(progress));
}

/// <summary>A page of the story as it is written down: everything it could ever say, each piece with its condition.</summary>
/// <param name="Id">A name for it, for tests and pictures.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Mission">The mission it belongs to, from 1; 0 for none.</param>
public sealed record StorySheet(string Id, StoryPageKind Kind, int Mission = 0)
{
    /// <summary>When the page can be read.</summary>
    public StoryGate Gate { get; init; }

    /// <summary>A second condition, either of which will do; null for none.</summary>
    public StoryGate? Or { get; init; }

    /// <summary>Whether a file has got far enough to read this page.</summary>
    public bool Open(StoryProgress progress) => Gate.Open(progress) || (Or is StoryGate other && other.Open(progress));

    /// <summary>
    /// What its tab says while it can't be read: the page is then in the file blank and stamped LOCKED, so
    /// a reader sees how much is left (Gavin: "locked tabs"). Null for a page that is simply not there
    /// until it can be read. It must give nothing away: a number, never a name.
    /// </summary>
    public string? LockedHeading { get; init; }

    /// <summary>Its headings: the last one whose condition holds is used.</summary>
    public IReadOnlyList<StoryText> Headings { get; init; } = [];

    /// <summary>Whose picture is clipped to it; null for none.</summary>
    public string? Portrait { get; init; }

    /// <summary>When the picture is a face and not an outline.</summary>
    public StoryGate PortraitGate { get; init; }

    /// <summary>Rubber stamps across it: the last one whose condition holds is used.</summary>
    public IReadOnlyList<StoryText> Stamps { get; init; } = [];

    /// <summary>Its lines, in order.</summary>
    public IReadOnlyList<StoryText> Texts { get; init; } = [];
}

/// <summary>One line of a page as a file may read it.</summary>
/// <param name="Text">The words; for a redacted line, filler of the same length.</param>
/// <param name="Ink">How it is written.</param>
public readonly record struct StoryLine(string Text, StoryInk Ink);

/// <summary>A page of the story as a file may read it now.</summary>
/// <param name="Id">The sheet's name.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Mission">The mission it belongs to, from 1; 0 for none.</param>
/// <param name="Heading">Its heading.</param>
/// <param name="Locked">True for a tab that can't be read yet: a heading, a stamp, and nothing else.</param>
/// <param name="Portrait">Whose picture is clipped to it; null for none, and always null on a locked tab.</param>
/// <param name="PortraitShown">True for a face; false for an outline.</param>
/// <param name="Stamp">A rubber stamp across it; empty for none.</param>
/// <param name="Lines">Its lines.</param>
public sealed record StoryPage(
    string Id, StoryPageKind Kind, int Mission, string Heading, bool Locked, string? Portrait, bool PortraitShown, string Stamp, IReadOnlyList<StoryLine> Lines);

/// <summary>
/// The story as a dossier that fills in (R22; Gavin, 24 Dec 2026: "its own dossier you can read as you
/// progress the game"). It is a list of sheets (<see cref="Sheets"/>), each line of which says when it may be
/// read, and one rule: <see cref="Pages"/> gives a file only what its conditions allow. A page not yet
/// earned is a locked tab that says nothing, and a bar never keeps the words under it.
/// </summary>
/// <remarks>The words are in <c>StoryBook.Cases.cs</c> and <c>StoryBook.People.cs</c>. The plot is <c>ai/STORY.md</c>'s.</remarks>
public static partial class StoryBook
{
    /// <summary>The letter a redacted line is made of. It is never drawn: only its count matters.</summary>
    public const char BarLetter = '#';

    /// <summary>The label over a mission's hidden evidence, and what stands under it when there is none on file and none to hint at.</summary>
    public const string EvidenceLabel = "EVIDENCE";

    /// <inheritdoc cref="EvidenceLabel"/>
    public const string NothingYet = "Nothing on file yet.";

    /// <summary>What is stamped on a tab that can't be read yet.</summary>
    public const string LockedStamp = "LOCKED";

    private static readonly Lazy<IReadOnlyList<StorySheet>> AllSheets = new(() => [Cover, SparrowSheet, .. CaseSheets(Written, string.Empty), .. PeopleSheets(), Behind]);

    /// <summary>Every sheet of the first act's folder, in the order they are filed.</summary>
    public static IReadOnlyList<StorySheet> Sheets => AllSheets.Value;

    /// <summary>
    /// The level item that is a mission's hidden evidence, by mission from 1; null for a mission that has
    /// none written yet. A level makes its evidence findable by holding a quest item of this name.
    /// </summary>
    public static string? EvidenceItem(int mission) => mission switch
    {
        1 => "barracks.letter",
        2 => "train.telegram",
        3 => "vienna.note",
        4 => Levels.Safehouse.VisitorsBook,
        5 => Levels.Embassy.GuestList,
        6 => Levels.Archive.CarbonSheet,
        8 => "jungle.manifest",
        9 => "prison.file",
        7 => "shipyard.matchbook",


        // Sixteen since 25 Dec 2026 (D-182): WORKSHOP is 10 and FREIGHTER 13, and what followed each moved on.
        10 => "workshop.docket",
        11 => "summit.letter",
        12 => "tower.cheque",
        13 => "freighter.orders",
        14 => "caves.slate",
        15 => "lair.letter",
        16 => "countdown.number",
        _ => null,
    };

    /// <summary>The pages a file has now, in order: those it may read, each with only the lines its progress allows, and a locked tab for each it may not.</summary>
    /// <param name="progress">How far the file has got through that act.</param>
    /// <param name="act">The act whose folder it is, from 1.</param>
    public static List<StoryPage> Pages(StoryProgress progress, int act = 1)
    {
        List<StoryPage> pages = [];
        foreach (StorySheet sheet in SheetsOf(act))
        {
            if (!sheet.Open(progress))
            {
                if (sheet.LockedHeading is string tab)
                {
                    pages.Add(new StoryPage(sheet.Id, sheet.Kind, sheet.Mission, tab, Locked: true, null, false, LockedStamp, []));
                }

                continue;
            }

            List<StoryLine> lines = [];
            foreach (StoryText text in sheet.Texts)
            {
                if (text.Open(progress))
                {
                    lines.Add(new StoryLine(text.Text, text.Ink));
                }
                else if (text.Barred)
                {
                    lines.Add(new StoryLine(new string(BarLetter, text.Text.Length), StoryInk.Redacted));
                }
            }

            if (sheet.Kind == StoryPageKind.Clues && lines.Count > 0 && lines[^1].Text == EvidenceLabel)
            {
                // Neither found nor there to be found yet: say so, and hint at nothing.
                lines.Add(new StoryLine(NothingYet, StoryInk.Faded));
            }

            if (sheet.Kind == StoryPageKind.Cover)
            {
                lines.Add(new StoryLine($"Cases closed: {progress.ClosedCount} of {StoryProgress.Missions}", StoryInk.Typed));
                lines.Add(new StoryLine($"Evidence on file: {progress.Evidence.Count}", StoryInk.Typed));
            }

            pages.Add(new StoryPage(
                sheet.Id, sheet.Kind, sheet.Mission, LastOpen(sheet.Headings, progress), Locked: false, sheet.Portrait,
                sheet.Portrait is not null && sheet.PortraitGate.Open(progress), LastOpen(sheet.Stamps, progress), lines));
        }

        return pages;
    }

    private static string LastOpen(IReadOnlyList<StoryText> choices, StoryProgress progress)
    {
        string chosen = string.Empty;
        foreach (StoryText choice in choices)
        {
            if (choice.Open(progress))
            {
                chosen = choice.Text;
            }
        }

        return chosen;
    }

    private static StoryGate After(int mission) => new(After: mission);

    private static StoryText Typed(string text, StoryGate gate = default) => new(text, StoryInk.Typed, gate);

    private static StoryText Faded(string text, StoryGate gate = default) => new(text, StoryInk.Faded, gate);

    private static StoryText Hask(string text, StoryGate gate = default) => new(text, StoryInk.Pencil, gate);

    private static StoryText Marsh(string text, StoryGate gate = default) => new(text, StoryInk.Marsh, gate);

    private static StoryText Bar(string text, StoryGate gate) => new(text, StoryInk.Typed, gate, Barred: true);
}
