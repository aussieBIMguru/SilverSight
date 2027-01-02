namespace SilverSight.Sim.Story;

// Act Two's story folder (ACT2_STORY.md): a book of its own, with its own progress, so that no line of it
// can be reached from the first act's. It opens knowing three things (Gavin, 27 Dec 2026): three years have
// gone by, there is a word, and Sparrow is missing. The rest fills in from missions and evidence.
//
// Two rules hold for every word here. The agent is EAGLET until the epilogue, and nothing before it says
// otherwise. And Hask may be evasive about Sparrow but never false: he "can't tell you".
public static partial class StoryBook
{
    /// <summary>What Act Two's missions say, in order; null for one not written yet, whose tab stays locked.</summary>
    private static readonly CaseWords?[] WrittenTwo =
    [
        new("SIEGE",
            "The Registry was held for three hours by men with no badges. It was taken back from the roof down and left by the front door.",
            "They were not robbing the place. They wanted one file, and they knew which floor. We have it.",
            "They knew the house. I should like to know who taught them it. H.", false,
            "Hask wanted Sparrow's file wiped first, before files that would hurt the Registry more.",
            "Their floor plan of the Registry, correct as of three years ago. It is in M. Ellery's hand.",
            "They found their way about very nicely. Somebody put the map down among the dead files. O.")
        {
            NotedAt = (0, "A voice on their radio, quiet and exact. He corrected his own captain's grammar."),
        },
        new("STREETS",
            "EAGLET left the Registry on foot at twenty to eight, was followed all the way, and left the city by air.",
            "The grey vans were theirs. They have been listening to our own radio channel for months.",
            "Hence my silence. I was slow to it. H.", false,
            "Hask stopped using the radio one street before anybody found out why.",
            "A van's logbook: every call the Registry has made since the spring, to the minute.",
            "Somebody has been taking very good notes of us. One would keep them within reach of the wheel. O.")
        {
            NotedAt = (0, "The maker's plate on the vans: a circle, cut by one line."),
        },
        new("RAID",
            "An insurance office with a vault. EAGLET went in under it, went up through it, and left by the roof.",
            "They mean to take the World Council. The plans were for that same night.",
            "Quill broke cover to work the lifts, and was traced. His channel is dead. H.", false,
            "A guest list in the vault, for the emergency session. One name was already ticked.",
            "A seating plan of the council chamber, with one chair ringed in pencil.",
            "Where they pored over their maps there was a plan of some chairs. One was spoken for. O.")
        {
            NotedAt = (0, "Etched in the glass by the vault: a circle, cut by one line."),
        },
        new("CHAMBERS",
            "The World Council was held for one evening. EAGLET put its lights out from below, and those on their knees ran for it in the dark.",
            "The man on the rostrum was hired. While the world watched him, somebody upstairs was copying papers.",
            "Every country's plans for an epidemic. I do not like it that they were worth all this. H.", false,
            "One of those set free wished EAGLET a good evening, as if he were leaving a party.",
            "The records room's sign-out sheet. The epidemic plans were asked for a week ago, in a neat hand nobody there knows.",
            "Whoever was at the files upstairs had signed for them first. How very polite. It will be on the desk. O.")
        {
            NotedAt = (0, "A mark on a cufflink, seen for a moment as they ran: a circle, cut by one line."),
        },
        new("SUBWAY",
            "EAGLET went down into a shut station, walked two running lines between the trains, and rang a doorbell.",
            "Quill was never hiding from the Meridian. He was hiding from whoever gave them the plans of the house.",
            "He means one of us, or somebody who was. I had hoped not to write that down. H.", false,
            "Quill asked, before the kettle was on, who else had been told where EAGLET was going.",
            "A drawing of Quill's workbench, to scale. Whoever made it had stood in front of it.",
            "They had a table set up between the trains, and a picture on it of somebody else's. O.")
        {
            NotedAt = (0, "Scratched in the plaster behind their generator: a circle, cut by one line."),
        },
        new("TRIAL",
            "Quill set EAGLET three tests under the city: a range, a net of beams, and Mr Pemberton. There was to have been a fourth.",
            "The Meridian came for Quill in the middle of it. He was held in his own office, behind his own mirror, and saved with his own guns.",
            "He is home. He has asked for his old bench, a new kettle, and a chair for Mr Pemberton. H.", false,
            "Quill has marked the paper. It says: careful, quick, kind to Pemberton. Sparrow's said two of those.",
            "Quill's visitors' book. Sparrow signed it eleven times, and always wrote the same thing under Purpose of Visit: tea.",
            "He keeps a book for guests, though he has no guests. One would look near the beams, where people wait. O.")
        {
            NotedAt = (0, "Painted on every one of Quill's targets, for something to aim at: a circle, cut by one line."),
        },
        new("QUARRY",
            "EAGLET went down an open quarry in the evening sun, copied what the relay at the bottom was pointed at, and came back up with helicopters overhead.",
            "It made the third line on the map. All three cross on one house, in its own park, with the gates shut.",
            "A house. All this time I had been picturing an office. H.", false,
            "Mr Pemberton worked out the relay by tapping. Quill put it into words, and was right nearly every time.",
            "The quarry's deed of sale. The buyer gave no name, only an address: a country house.",
            "Whoever bought it kept the blasting store stocked. People leave their papers where they feel safe. O.")
        {
            NotedAt = (0, "Chalked on the rock at the foot of the mast: a circle, cut by one line."),
        },
        new("MANSION",
            "EAGLET went into the house by the attic, came down through it in the dark, and found a stair behind a bookcase. There are eight places at the table underneath.",
            "In the study were reports on this Registry, from somebody inside it, writing from a long way off. They are not signed. There is a small drawing at the foot of each: a bird's footprint.",
            "I have the reports. I have said I will look into them, and I will. H.", false,
            "No dogs were harmed. Mr Pemberton asked twice. One of them has put on weight.",
            "A card from the long table. It has a title on it, and no name. It was at the lowest chair, and the chair was still warm.",
            "The cards at that table say more than the people would. Look at the lowest chair. O.")
        {
            NotedAt = (0, "Cut into the middle of the long table: a circle, cut by one line."),
        },
        new("UNDERWORKS",
            "Under the house there are caves, and in the caves they are building shelters: beds, stores, a kitchen garden. EAGLET fought from one end to the other.",
            "Their next target is an airport. The plans are for an airliner, to be taken in the air with everybody in it.",
            "Sparrow is with them. I have written that down, and I have looked at it for some time. H.", false,
            "The last door out was hidden in the rock. Quill did not open it. Nobody has said who did.",
            "A list of four hundred names, a bed to each. Every one has paid. None of them has been told what for.",
            "They have made up the beds already. Somebody will have a list of who sleeps where, and will keep it by the beds. O.")
        {
            NotedAt = (0, "Painted on the walls down there, a yard across: a circle, cut by one line."),
        },
        new("AIRPORT",
            "EAGLET went through customs with a suitcase nobody could see into, and found three couriers in a crowd. Two went quietly. The third ran, and EAGLET ran after him, down through the baggage and up the ramp of his plane.",
            "No airliner was taken that day. The plane he ran for was their own: it was on no board, and it had begun to roll.",
            "Eaglet is aboard. I am told the ramp shut. I have asked to be told more. H.", false,
            "Customs have written to thank the Registry. They have also asked how the scanner came to be broken.",
            "Forty tickets, bought in one morning for a flight that doesn't exist. Every seat is in the same row.",
            "Somebody had to keep the books on all those tickets, and books are kept in an office. O.")
        {
            NotedAt = (0, "On the tail of the plane, as big as a door: a circle, cut by one line."),
        },
        new("PLANE",
            "EAGLET worked forward from the hold to the flight deck, through three bays of men in black, while Quill worked the doors. The side one opened for a few seconds, and there were fewer of them after it.",
            "In the hold were three cold cases with no writing on them. Two were sealed. One had its lid off. There is a photograph. Nobody here can say what it is of.",
            "The last we heard was the flight deck door. Then nothing. I am still listening. H.", false,
            "The plane landed nowhere. We have rung everybody who owns a runway, and Quill has rung them twice.",
            "The plane's passenger list. It was typed the day before, and it has one name on it: EAGLET.",
            "Somebody travels in great comfort at the tail of that aeroplane. One would look among the bottles. O.")
        {
            NotedAt = (0, "On a steel bottle, packed in white: a circle, cut by one line."),
        },
        new("RETREAT",
            "This one is three years old. SPARROW was on leave, on an island, in a deck chair. The Meridian came by helicopter and by sea, and SPARROW crossed the island to our house there and let the staff out.",
            "They were waiting in the long room. They made an offer. There were guns, and it was accepted.",
            "There is a page gone from this folder. I took it out myself. I can't tell you what was on it. H.", false,
            "The page was cut out with scissors, very straight. They are Hask's scissors, and he has put them back.",
            "The house's visitors' log. The last entry is in green ink, in a very neat hand, and reads: a party of eight, expected.",
            "The house kept a log by its radios. One would look at who had written in it last. O.")
        {
            NotedAt = (0, "On the cufflink of a man who said only two words: a circle, cut by one line."),
        },
        new("ESCAPE",
            "EAGLET was held in a castle in the Alps, and left it in one night, in a blizzard, with every cell in the place standing open.",
            "On the way down EAGLET took a set of plans. They have an address on them: the place the haven is run from. We are going there, and not one at a time.",
            "I asked who opened the doors. EAGLET says the lock was faulty. I have written down faulty. H.", false,
            "There is a snowmobile in the Registry's yard. It has been signed for as evidence, and Quill has been told not to touch it.",
            "The castle's register of prisoners. EAGLET is in it twice: once under Arrivals, and once, for the next morning, under Departures.",
            "A place that keeps people keeps a list of them. One would look in the first warm room, on the desk nobody sits at. O.")
        {
            NotedAt = (0, "Over the fire in the great hall, where somebody's arms used to be: a circle, cut by one line."),
        },
        new("FORTRESS",
            "A villa on an island, with guns in its garden walls and a laboratory under its music room. EAGLET put out the lights, and we took the house.",
            "What they make there is a plague. It has been tried on prisoners. It goes by air to the haven, their main base, inside the Arctic Circle.",
            "We could not destroy it. We have shut it in and set a guard on it. I am told that is a victory. H.", false,
            "The tanks had blast shields, and all of them were down. Quill says nobody is so careless, unless they are expecting company.",
            "A standing order from the guard room, signed the day before we came: leave the shields down.",
            "Their guards are told things in writing, like anybody's. One would look where they put their feet up. O.")
        {
            NotedAt = (0, "Nowhere in the villa. On the first wall one sees underneath it: a circle, cut by one line."),
        },
        new("SURFACE",
            "The haven is a bunker on the ice, inside the Arctic Circle, as big as a village. EAGLET went down to it on a rope and put out three relays, one after another, with everything they had coming over the snow.",
            "There are planes on their runway. They came in full, and none of them has left. We think that this is where the Meridian mean to wait for the plague to finish.",
            "The doors are open. Nobody else can get there before EAGLET goes in. I have stopped looking at the clock. H.", false,
            "Three of their helicopters were sent up that day. Quill would like it noted that one worm opened the doors.",
            "A list of berths from an outpost's radio room. It has forty names on it in one hand, and two are crossed out.",
            "Somebody has to be told who is sleeping where. One would look by the radio, under the ice or as near to it as makes no difference. O.")
        {
            NotedAt = (0, "Cut into the ice of a wall, a long way under: a circle, cut by one line."),
        },
        new("HAVEN",
            "EAGLET went down through the whole of it and put Quill's compound in three missiles. They were fired all the same, with nothing in them but water, and Quill sent them out to sea. All but one, which came back to Haven.",
            "At the bottom EAGLET was held at gunpoint, and SPARROW was sent for to finish it. SPARROW shot the other two. They came up through the fire together, and left in somebody else's aeroplane.",
            "I sent Sparrow to them, three years ago. I could tell nobody. I am telling you now. H.", false,
            "The stamp on Sparrow's file has been crossed out in pencil. Hask did it with a ruler.",
            "A card from a pillow, printed. GOOD EVENING, it says. WELCOME HOME. There were four hundred of them.",
            "They had made up every bed in the place, and left a little something on one. How very like an hotel. O.")
        {
            NotedAt = (0, "Cut by hand in the rock behind the third missile, older than the paint round it: a circle, cut by one line."),
        },
    ];

    private static readonly Lazy<IReadOnlyList<StorySheet>> AllSheetsTwo = new(() =>
        [CoverTwo, Opening, EagletSheet, SparrowMissing, .. CaseSheets(WrittenTwo, "act2."), .. PeopleSheetsTwo(), Meridian]);

    /// <summary>Every sheet of an act's folder, in the order they are filed.</summary>
    /// <param name="act">The act, from 1.</param>
    public static IReadOnlyList<StorySheet> SheetsOf(int act) => act switch { 2 => AllSheetsTwo.Value, 3 => AllSheetsThree.Value, _ => AllSheets.Value };

    /// <summary>As <see cref="EvidenceItem(int)"/>, for a mission of any act.</summary>
    /// <param name="act">The act, from 1.</param>
    /// <param name="mission">The mission, from 1.</param>
    public static string? EvidenceItem(int act, int mission) => act == 1 ? EvidenceItem(mission) : act == 3 ? mission switch { 1 => Levels.Carrier.Receipt, 2 => Levels.Factory.Rota, 3 => Levels.Command.ClassPhoto, _ => null } : mission switch
    {
        1 => Levels.Siege.Plan,
        2 => Levels.Streets.Logbook,
        3 => Levels.Raid.Seating,
        4 => Levels.Chambers.SignOut,
        5 => Levels.Subway.BenchDrawing,
        6 => Levels.Trial.Ledger,
        7 => Levels.Quarry.Deed,
        8 => Levels.Mansion.PlaceCard,
        9 => Levels.Underworks.BedList,
        10 => Levels.Airport.Tickets,
        11 => Levels.Plane.PassengerList,
        12 => Levels.Retreat.HouseLog,
        13 => Levels.Escape.Register,
        14 => Levels.Fortress.StandingOrder,
        15 => Levels.Surface.Berths,
        16 => Levels.Haven.PillowCard,
        _ => null,
    };

    private static StorySheet CoverTwo => new("act2.cover", StoryPageKind.Cover)
    {
        Headings = [Typed("THE STORY SO FAR")],
        Texts =
        [
            Faded("Registry file. Not to leave the building."),
            Typed("Kept by O. Marsh for the field agent EAGLET."),
            Marsh("A new folder. The last one was full. O."),
        ],
    };

    private static StorySheet Opening => new("act2.opening", StoryPageKind.Unknown)
    {
        Headings = [Typed("WHERE THINGS STAND")],
        Texts =
        [
            Typed("It is three years since Varrick."),
            Typed("The Registry has one word for the people who paid him: MERIDIAN. It has no second word."),
            Typed("SPARROW is missing, and is feared taken by them.", new StoryGate(Until: 9)),
            Typed("SPARROW is not missing any more.", new StoryGate(After: 9, Until: 16)),
            Typed("SPARROW is home.", After(16)),
            Typed("You are EAGLET, the agent who came after."),
            Marsh("Read it while it's quiet. O.", new StoryGate(Until: 1)),
        ],
    };

    private static StorySheet EagletSheet => new("eaglet", StoryPageKind.Sparrow)
    {
        Headings = [Typed("PERSONNEL: EAGLET")],
        Portrait = "eaglet",
        Texts =
        [
            Typed("Codename: EAGLET"),
            Typed("Status: active", new StoryGate(Until: 11)),
            Typed("Status: missing in action", new StoryGate(After: 11, Until: 13)),
            Typed("Status: active. Escaped", After(13)),
            Typed("Name: withheld"),
            Typed("Handler: E. Hask, Chief"),
            Typed("Quick. Keen. Argues."),
            Bar("Retook the Registry, alone", After(1)),
        ],
    };

    private static StorySheet SparrowMissing => new("act2.sparrow", StoryPageKind.Sparrow)
    {
        Headings = [Typed("PERSONNEL: SPARROW")],
        Portrait = "sparrow",
        PortraitGate = Never,
        Stamps = [Typed("MISSING", new StoryGate(Until: 9)),Typed("DEFECTED", new StoryGate(After: 9, Until: 16))],
        Texts =
        [
            Typed("Codename: SPARROW"),
            Typed("Status: missing", new StoryGate(Until: 9)),
            Typed("Status: seen under the mansion, in a mask, on the other side", new StoryGate(After: 9, Until: 16)),
            Typed("Status: active. Three years among them, on the Chief's word and nobody else's", After(16)),
            Bar("Last known position: at their table", After(16)),
            Hask("Don't ask me where. I can't tell you. H."),
            Bar("File wiped at the Chief's order", new StoryGate(After: 1, Clearance: 1)),
        ],
    };

    /// <summary>Who is who in Act Two: three colleagues with cards, and a tab for somebody only heard so far.</summary>
    private static IEnumerable<StorySheet> PeopleSheetsTwo()
    {
        yield return new StorySheet("act2.hask", StoryPageKind.Person)
        {
            Headings = [Typed("E. HASK")],
            Portrait = "hask",
            Texts =
            [
                Typed("Chief of the Registry. Did not ask for the chair, and has not grown into it."),
                Typed("Your voice on the radio."),
                Typed("Held in his own office during the siege. Ran the rest of it from the roof.", After(1)),
            ],
        };

        yield return new StorySheet("act2.marsh", StoryPageKind.Person)
        {
            Headings = [Typed("O. MARSH")],
            Portrait = "marsh",
            Texts =
            [
                Typed("Secretary to the Chief, on her own terms. They run to two pages."),
                Typed("Held on the first floor during the siege. Has asked for the overtime.", After(1)),
                Marsh("Still accurate. O."),
            ],
        };

        yield return new StorySheet("act2.quill", StoryPageKind.Person)
        {
            Headings = [Typed("B. QUILL")],
            Portrait = "quill",
            Texts =
            [
                Typed("Equipment. Still cheerful, still brilliant, still not insured."),
                Typed("Held below stairs during the siege. Has since moved out, and left no address.", After(1)),
                Typed("On the air for one night. Not heard since.", new StoryGate(After: 3, Until: 5)),
                Typed("Found under the city, behind eleven locks. Says he will come out when he knows who drew the plans.", new StoryGate(After: 5, Until: 6)),
                Typed("Came home with EAGLET, and brought Mr Pemberton. Still means to know who drew the plans.", After(6)),
            ],
        };

        yield return new StorySheet("act2.voice", StoryPageKind.Person)
        {
            Gate = After(1),
            LockedHeading = "SUBJECT A",
            Headings = [Typed("THE VOICE")],
            Portrait = "voice",
            PortraitGate = Never,
            Texts =
            [
                Typed("Heard on a captured radio during the siege. Gave the orders."),
                Typed("Soft-spoken. Never hurried, never raised."),
                Bar("Name: Stroud", After(16)),
                Typed("Met once, at the bottom of Haven. He introduced himself first.", After(16)),
            ],
        };
    }

    private static StorySheet Meridian => new("act2.meridian", StoryPageKind.Unknown)
    {
        Headings = [Typed("THE MERIDIAN")],
        Texts =
        [
            Typed("A word in other people's letters. No names, no address."),
            Typed("Men in black, with no badges. They say little and never shout.", After(1)),
            Typed("Scratched inside our own book lift: a circle, cut by one line.", After(1)),
            Bar("They answer to one man. He was not at Haven.", After(16)),
        ],
    };
}
