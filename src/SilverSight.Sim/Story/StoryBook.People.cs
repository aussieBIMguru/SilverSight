namespace SilverSight.Sim.Story;

// The story's words about people: the front sheet, Sparrow's own sheet with its bars, who is who, and
// whoever is behind it all. Staff have cards from the first day. Anyone not yet met is a locked tab with
// a letter for a name.
public static partial class StoryBook
{
    /// <summary>
    /// A gate nothing in the game can open: for a face that is never shown. Never for a bar: a player hunts for whatever
    /// lifts one (Gavin, 31 Dec 2026), so every bar can be lifted.
    /// </summary>
    private static StoryGate Never => new(After: StoryProgress.Missions + 1);

    /// <summary>SUMMIT's place in the story, where Ellery says what the favour was: 11 since WORKSHOP went in at 10 (D-182).</summary>
    private const int Summit = 11;

    private static StorySheet Cover => new("cover", StoryPageKind.Cover)
    {
        Headings = [Typed("THE STORY SO FAR")],
        Texts =
        [
            Faded("Registry file. Not to leave the building."),
            Typed("Kept by O. Marsh for the field agent SPARROW."),
            Marsh("It fills in as you go. So do you. O."),
        ],
    };

    private static StorySheet SparrowSheet => new("sparrow", StoryPageKind.Sparrow)
    {
        Headings = [Typed("PERSONNEL: SPARROW")],
        Portrait = "sparrow",
        PortraitGate = Never,
        Texts =
        [
            Typed("Codename: SPARROW"),
            Typed("Status: active"),
            Typed("Name: withheld even here"),
            Bar("Handler: E. Hask", After(1)),
            Bar("Travel plans: typed twice", After(2)),
            Bar("Hask's pupil. One of two.", After(3)),
            Bar("Safe house: 14. Five knew.", After(4)),
            Bar("Absent 7 days, 9 years ago", After(5)),
            Bar("Reason: wounded, flown out", After(Summit)),
            Bar("Second folder: this photo", After(6)),
            Bar("Charge: Sparrow is WARDEN", After(9)),
            Bar("Closing date: typed", new StoryGate(Evidence: 9)),
        ],
    };

    /// <summary>Who is who: four colleagues with cards from the start, and two tabs that stay locked until their owners are met.</summary>
    private static IEnumerable<StorySheet> PeopleSheets()
    {
        yield return new StorySheet("hask", StoryPageKind.Person)
        {
            Headings = [Typed("E. HASK")],
            Portrait = "hask",
            // Until JUNGLE, where it comes out whose work the file was (STORY, "The dossier": stamped for missions 7 and 8).
            Stamps = [Typed("UNDER REVIEW", new StoryGate(After: 6, Until: 8))],
            Texts =
            [
                Typed("Control Officer. Sparrow's handler, and the one who trained Sparrow."),
                Typed("Grumbles about everything except danger."),
                Typed("Also trained L. Corvane. Does not discuss it.", After(3)),
                Typed("Named in the WARDEN file.", After(6)),
                Typed("The file was forged. The review is closed.", After(8)),
                Typed("Has the Section Chief's chair, and dislikes it.", After(StoryProgress.Missions)),
            ],
        };

        yield return new StorySheet("ellery", StoryPageKind.Person)
        {
            Headings = [Typed("M. ELLERY")],
            Portrait = "ellery",
            Texts =
            [
                Typed("Section Chief. Every order carries her signature."),
                Typed("Calm, kind, exact. Remembers birthdays."),
                Typed("Took over Sparrow's radio herself.", After(7)),
                Hask("She is WARDEN. H.", After(8)),
                Typed("One favour, nine years ago, to save an agent. The agent was Sparrow.", After(Summit)),
            ],
        };

        yield return new StorySheet("marsh", StoryPageKind.Person)
        {
            Headings = [Typed("O. MARSH")],
            Portrait = "marsh",
            Texts =
            [
                Typed("Secretary to the Section Chief. Types every order, and reads them."),
                Typed("Always gets the last word."),
                Typed("Working late on the night of the Archive. Saw nothing, she says.", After(6)),
                Marsh("I wrote this card myself. It is accurate. O."),
            ],
        };

        yield return new StorySheet("quill", StoryPageKind.Person)
        {
            Headings = [Typed("B. QUILL")],
            Portrait = "quill",
            Texts =
            [
                Typed("Equipment. Cheerful, brilliant, and not insured."),
                Typed("Issued the Travelling Kettle.", After(2)),
                Typed("Ask him about Pemberton. Better, don't."),
            ],
        };

        yield return new StorySheet("corvane", StoryPageKind.Person)
        {
            Gate = After(3),
            LockedHeading = "SUBJECT A",
            Headings = [Typed("L. CORVANE")],
            Portrait = "corvane",
            PortraitGate = After(3),
            Texts =
            [
                Typed("Shot the Vienna contact from across the canal, and tipped his hat."),
                Typed("Hask's other pupil. Polite, tidy, expensive."),
                Hask("He thinks loyalty is a rate of pay. H."),
            ],
        };

        yield return new StorySheet("varrick", StoryPageKind.Person)
        {
            Gate = After(5),
            Or = new StoryGate(Evidence: 1),
            LockedHeading = "SUBJECT B",
            Headings = [Typed("A. VARRICK")],
            Portrait = "varrick",
            PortraitGate = After(5),
            Texts =
            [
                Typed("Addressed in the barracks commandant's unsent letter.", new StoryGate(Evidence: 1)),
                Typed("Shipping, satellites, charity galas.", After(5)),
                Typed("Keeps a ledger. It pays a source inside the Registry: WARDEN.", After(5)),
            ],
        };
    }

    private static StorySheet Behind => new("behind", StoryPageKind.Unknown)
    {
        Headings = [Typed("? ? ?"), Typed("THE MERIDIAN", After(StoryProgress.Missions))],
        Texts =
        [
            Faded("Nothing on file.", new StoryGate(Until: 5)),
            Hask("Varrick's ledger has money coming in as well as going out. From whom? H.", After(5)),
            Bar("Financiers who fund both sides of everything.", After(StoryProgress.Missions)),
            Bar("They gave Varrick his money. They collect people.", After(StoryProgress.Missions)),
            Bar("Their mark: a circle cut by a single line.", After(StoryProgress.Missions)),
        ],
    };
}
