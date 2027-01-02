namespace SilverSight.Sim.Story;

// Act Three's story folder (ACT3.md; R65): what the two of them have with them. It opens knowing only what they
// know on the day they leave: the world has been told a lie about the Registry, and by whom it was told it.
//
// Rules for every word here. Nothing that a mission has still to find out is hinted at before it: not what is
// being built, nor who the grey-haired man is, nor who is going to be lost. Neither agent is ever "he" or "she"
// (Gavin may write it; the game doesn't), and nor is Kurayami. A mission's own words go in with its round.
public static partial class StoryBook
{
    /// <summary>The missions that bring something in to this folder: the one whose papers hold the contract, and those the three contract killers are first met in.</summary>
    private const int ContractFound = 1, BlitzKriegMet = 5, IceQueenMet = 6, KurayamiMet = 10;

    /// <summary>What Act Three's missions say, in order; null for one not written yet, whose tab stays locked until it is closed.</summary>
    private static readonly CaseWords?[] WrittenThree =
    [
        new("CARRIER",
            "SPARROW went up an anchor chain and through a warship, and every sailor aboard woke up in the morning. EAGLE opened one door, in a little under a minute.",
            "The jet was paid for with a government's cheque, and not the one that owns the ship. Somebody shipped mirrors by the hundred, to a factory. And there is a contract out on the two of them, with three names to it.",
            "There was a tracker in the jet. There isn't now! Nobody can see where you go. I can't either. Please telephone. B.Q.", false,
            "The Meridian were there in minutes. They had been close by, and waiting for the tracker to stop.",
            "A receipt for parking: one aircraft, three months, paid in cash, no questions. It had been through the wash.",
            "An officer with something to hide sent his jacket to be cleaned. They always forget the pockets. O.")
        {
            NotedAt = (0, "The mirrors on the shipping list are all one shape, and none of them is flat."),
        },
        new("FACTORY",
            "SPARROW went into a works in the Chilean desert with the morning's parts, in a crate. EAGLE went into the building next door, after the computer.",
            "It makes mirrors, and every one of them points at the same place. Nobody there was told where. When the last was finished somebody had the works closed, and everybody in it. We got out as many as we could.",
            "I have the prototype on my bench. It weighs nothing. I know what I think, and I'm not saying it until I'm sure. B.Q.", false,
            "The woman on the telephone is Evelyn Voss. There was a Voss in Calder & Voss. She keeps the Meridian's books, and she meets a supplier in Shanghai on Friday.",
            "Next week's shift rota, with every name on it crossed out. It was pinned up the day before.",
            "They bought the staff a cake for Friday as well. I rang the baker. O.")
        {
            NotedAt = (0, "The ring in the far hall was eight metres across. The order was for more than one."),
        },
        new("COMMAND",
            "EAGLE went through the building next door by its air vents, and came out of one of them on top of a class. SPARROW was next door at the time, and asked for a few things.",
            "It is a school. They take forty at a time, and teach them to clear a building of the people who work in it. The one they practised on is the works. HASK wants it kept until we can prove the whole of it, in public, and we are nowhere near that.",
            "I've started on the mainframe. There is a great deal of it, and none of it is labelled. I shall need more biscuits. B.Q.", false,
            "The plywood was worn. They had been practising on those workers since before most of them were hired.",
            "A class photograph. Forty of them, smiling. The same wall every year, and never the same faces.",
            "They took their own things off to put the helmets on, and had to leave them somewhere. O.")
        {
            NotedAt = (0, "They had a box to tick for each worker. Somebody had drawn the boxes with a ruler."),
        },
        .. new CaseWords?[StoryProgress.Missions - 3],
    ];

    private static readonly Lazy<IReadOnlyList<StorySheet>> AllSheetsThree = new(() =>
        [CoverThree, OpeningThree, SparrowHome, EaglePage, .. CaseSheets(WrittenThree, "act3."), .. WantedSheets(), .. PeopleSheetsThree()]);

    private static StorySheet CoverThree => new("act3.cover", StoryPageKind.Cover)
    {
        Headings = [Typed("THE STORY SO FAR")],
        Texts =
        [
            Faded("Registry file. Not to leave the building."),
            Marsh("It has left the building. So have you two. Keep it dry. O."),
        ],
    };

    private static StorySheet OpeningThree => new("act3.opening", StoryPageKind.Unknown)
    {
        Headings = [Typed("HOW THINGS ARE")],
        Texts =
        [
            Typed("Haven is gone. The Meridian are not."),
            Typed("A councillor told the whole world that it was us: plague, missiles and all. He had film."),
            Typed("So the police of everywhere want us both."),
            Typed("One goes in. The other is on the radio, and can be asked for favours."),
            Hask("Officially I have no idea where you are. Kindly keep it that way. H.", new StoryGate(Until: ContractFound)),
            Typed("We have a jet. Nobody can follow it.", After(ContractFound)),
        ],
    };

    private static StorySheet SparrowHome => new("act3.sparrow", StoryPageKind.Sparrow)
    {
        Headings = [Typed("PERSONNEL: SPARROW")],
        Portrait = "sparrow",
        PortraitGate = Never,
        Stamps = [Typed("WANTED")],
        Texts =
        [
            Typed("Codename: SPARROW"),
            Typed("Status: at large"),
            Typed("Three years at their table. Knows how they think, and wishes otherwise."),
            Typed("Quiet. Leaves a room as it was, less one or two people."),
            Typed("As a partner: lights go out, doors open, nobody knows why."),
        ],
    };

    private static StorySheet EaglePage => new("act3.eagle", StoryPageKind.Sparrow)
    {
        Headings = [Typed("PERSONNEL: EAGLE")],
        Portrait = "eagle",
        Stamps = [Typed("WANTED")],
        Texts =
        [
            Typed("Codename: EAGLE"),
            Typed("Formerly: EAGLET"),
            Typed("Status: at large"),
            Typed("Quick. Keen. Still argues."),
            Typed("As a partner: everybody knows why."),
        ],
    };

    /// <summary>
    /// The contract killers, a page to each (Gavin, 1 Jan 2027: blank outlines at first). Nobody knows that there are
    /// any until the contract is found; then there are three outlines, and each is filled in by the mission that meets them.
    /// </summary>
    private static IEnumerable<StorySheet> WantedSheets()
    {
        yield return Wanted("blitzkrieg", "ONE", BlitzKriegMet, "BLITZKRIEG",
            "German. Vast. Armoured. Thinks espionage is overrated.",
            "If half the building is gone, you know he was in your building. O.");
        yield return Wanted("ice_queen", "TWO", IceQueenMet, "ICE QUEEN",
            "Russian. White fur, red lips. Charming, to begin with.",
            "I have owned that coat. It is not as warm as it looks. O.");
        yield return Wanted("kurayami", "THREE", KurayamiMet, "KURAYAMI",
            "Japanese. The name is darkness. Never seen unmasked.",
            "We have one photograph. It is of an empty corridor. O.");
    }

    // One page each, so the words are few: the picture takes the top half and Marsh the foot.
    private static StorySheet Wanted(string id, string number, int met, string name, string who, string marsh) => new("act3.wanted." + id, StoryPageKind.Wanted)
    {
        Gate = After(ContractFound),
        LockedHeading = "SUBJECT " + number,
        Headings = [Typed("CONTRACT, " + number), Typed(name, After(met))],
        Portrait = id,
        PortraitGate = After(met),
        Texts =
        [
            Typed("Hired to find the two of us. Paid half in advance.", new StoryGate(Until: met)),
            Bar(who, After(met)),
            Marsh(marsh, After(met)),
        ],
    };

    /// <summary>Who is on our side: fewer than there were.</summary>
    private static IEnumerable<StorySheet> PeopleSheetsThree()
    {
        yield return new StorySheet("act3.hask", StoryPageKind.Person)
        {
            Headings = [Typed("E. HASK")],
            Portrait = "hask",
            Texts =
            [
                Typed("Chief of the Registry, for as long as there is one."),
                Typed("Still at his desk, telling people in good suits that he can't tell them."),
            ],
        };

        yield return new StorySheet("act3.marsh", StoryPageKind.Person)
        {
            Headings = [Typed("O. MARSH")],
            Portrait = "marsh",
            Texts =
            [
                Typed("Secretary to the Chief. Typed this, and packed it."),
                Marsh("There are sandwiches under the map. O."),
            ],
        };

        yield return new StorySheet("act3.quill", StoryPageKind.Person)
        {
            Headings = [Typed("B. QUILL")],
            Portrait = "quill",
            Texts =
            [
                Typed("Equipment. Will do a favour too, if it has a wire in it."),
                Typed("Mr Pemberton has a new arm and has said three words. Quill has written them down."),
            ],
        };
    }
}
