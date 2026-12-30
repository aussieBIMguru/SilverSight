namespace SilverSight.Sim.Story;

// The story's words, mission by mission: what happened, what was noticed, what was found, and Marsh's
// hint for what was missed. Missions 1 to 6 are written in the Registry's official voice, as STORY.md
// has the folder for that stretch: typed, with Hask's pencil and Marsh's notes. The later missions have
// tabs and no words yet, but for TOWER (11).
public static partial class StoryBook
{
    /// <summary>What a mission's account and clues say. Lines are short: a page holds about fifteen of twenty-six letters.</summary>
    /// <param name="Title">Its one-word name.</param>
    /// <param name="Report">What happened, typed.</param>
    /// <param name="Finding">What it turned up, typed.</param>
    /// <param name="Margin">Hask's pencil, or Marsh's note where he cannot write.</param>
    /// <param name="MarginIsMarsh">True if the margin is Marsh's.</param>
    /// <param name="Noted">What a careful reader noticed: the fair clue.</param>
    /// <param name="Found">What the hidden evidence is, once it is on file.</param>
    /// <param name="Riddle">Marsh's hint to where it was, for a mission closed without it.</param>
    private sealed record CaseWords(
        string Title, string Report, string Finding, string Margin, bool MarginIsMarsh, string Noted, string Found, string Riddle)
    {
        /// <summary>A second thing noticed, only at a clearance: (the clearance, the words); null for none.</summary>
        public (int Clearance, string Text)? NotedAt { get; init; }
    }

    private static readonly CaseWords?[] Written =
    [
        new("BARRACKS",
            "Dossier taken from the commandant's safe and carried out of the camp.",
            "It is a private file, not a military one. He was hiding it from his own side.",
            "A man who hides paper from his own army expects to need it. H.", false,
            "The order asks for the dossier \"unopened\", and \"to my hand only\".",
            "The commandant's draft of a letter to one Anton Varrick. Never sent.",
            "A man writes his worst letters nearest his pillow. You were upstairs and didn't look. O."),
        new("TRAIN",
            "Dossier carried west by the night train. Soldiers boarded and asked for Sparrow by name.",
            "They had the seat number.",
            "Nobody guesses a seat number. H.", false,
            "Marsh: \"The Chief had me type your travel plans twice. One for the file.\"",
            "A telegram from the guard's van. It gives Sparrow's carriage and seat.",
            "A guard keeps his post where he keeps his tea: the van at the very back. O."),
        new("VIENNA",
            "Handover attempted on the canal quay. The contact was shot from across the water. The police were called on Sparrow.",
            "The man who fired tipped his hat. He knows Sparrow.",
            "His name is Corvane. I taught him. I taught you better. H.", false,
            "Hask chose the contact without telling the office. Only one person asked him where.",
            "The contact's half-finished note. It reads \"not the handler\".",
            "The dead keep their post in their pockets. It seems rude to look. Look. O."),
        new("SAFEHOUSE",
            "Number 14 held while the papers were burned. Sparrow left by the cellar.",
            "The address was known to five people.",
            "Five. I have counted twice, and I am one of them. H.", false,
            "The order to burn everything arrived before the attack did.",
            "The caretaker's visitor book.",
            "Caretakers write down everyone who calls. It is their only vice. O."),
        new("EMBASSY",
            "Varrick's ledger photographed at the residence during a reception.",
            "The ledger pays a source called WARDEN. WARDEN is on the Registry's own payroll.",
            "Then it is one of us. Say nothing in the building. H.", false,
            "WARDEN's payments fall on dates the staff newsletter lists under Leave.",
            "The guest list.",
            "Somebody at the door had a list of everyone who came. Doormen do not eat them. O."),
        new("ARCHIVE",
            "The WARDEN file read in the stacks, after hours and without authority.",
            "The file names Control Officer Hask. Behind it is a second folder: a blank label, and Sparrow's photograph.",
            "Two folders for one traitor. Somebody does like a spare. O.", true,
            "The ink on the WARDEN file is fresh.",
            "A carbon sheet, initialled.",
            "Typists keep the carbons. I should know. O.")
        {
            NotedAt = (1, "The duty log shows the file was signed out days ago, not years."),
        },

        // From here the folder is no longer Hask's to write in (STORY, "The dossier": his notes are
        // razored out, and Marsh's turn careful).
        new("SHIPYARD",
            "A tracker put on a freighter's deck cargo, on a quay, in a storm.",
            "Her crates hold missile parts. A man ran along the far jetty and was gone. The Chief worked the radio herself.",
            "Somebody has taken a razor to these margins. I shall keep mine short. O.", true,
            "She warned of a guard before any camera could have shown him.",
            "A matchbook: a time, and a crate number.",
            "A running man drops what is in his hand. Try under the last lamp. O."),
        // JUNGLE: written 31 Dec 2026, when a read-through found its page blank; for Gavin to read.
        new("JUNGLE",
            "Up a river bed to a camp. The gate was blown, and commandos came in by it. The plans were taken.",
            "The camp fell. Then the commandos turned their guns on Sparrow. The Chief, on the radio, said she was sorry.",
            "Nobody filed a report. I have pieced this together since. O.", true,
            "The commandos wore no unit badges, and their sergeant would not give his name.",
            "A crate manifest, from the lorry at the gate. It is marked \"return to sender\".",
            "Drivers leave their paperwork lying where they unload. Try behind the lorry, outside the gate. O."),

        // No folder went with this one (STORY, mission 9): the account is Marsh's alone, written after.
        new("PRISON",
            "No order was cut. Sparrow was held in a prison that is on nobody's books, staffed by hired men and women in black.",
            "Their file says Sparrow is WARDEN. The payments, the dates and the signatures all fit. Hask opened the last door.",
            "It is beautiful work. I typed none of it. O.", true,
            "The guards wore no badge and answered to no service. Somebody pays them out of her own pocket.",
            "Sparrow's own file, with a closing date already typed.",
            "They keep a file on everyone they keep. Yours was on the desk, not in the drawer. O."),
        // The official voice is gone by now (STORY, "The dossier": a school exercise book that Hask, Marsh
        // and Quill all write in). WORKSHOP (25 Dec 2026) is where the three of them come together; its
        // words are R32's, for Gavin to read.
        new("WORKSHOP",
            "Held Mr Quill's arch under the viaduct against the Chief's contractors until he had packed. Out by the lane.",
            "Ellery is not in London. She took the night train north on a warrant from her own office.",
            "I typed it. One way. I thought that odd, and then I thought of you. O.", true,
            "The envelope from the signal cabin holds the warrant's carbon: her signature, and no return half.",
            "The contractors' docket for the arch. It is dated two days before the jungle.",
            "Men paid by the job keep the paperwork on them. Do go through pockets. O."),

        // The margin is Hask's again.
        new("SUMMIT",
            "The uplink dish at the observatory blown. The Chief found in the dome.",
            "She had nothing left to sell. Varrick left her there. She gave a name: Calder & Voss Mineral Survey.",
            "She said one favour. I have known which for nine years. H.", false,
            "Your file has a week missing, nine years back. Nobody will say why.",
            "Her letter of resignation, never sent: dated the day after that week.",
            "A letter not sent is kept where it was written. Try her desk. O."),
        new("TOWER",
            "The offices of Calder & Voss Mineral Survey entered by the roof, at night. Sparrow left by the street.",
            "Calder & Voss surveys nothing. It buys fuel, cable and concrete, and ships all of it to one island with a mountain on it.",
            "A survey company with no surveyors. I have filed it under Fiction. O.", true,
            "The fuel goes out every month. Nothing has ever come back.",
            "A cancelled cheque from behind the chairman's picture. The payee's mark is a circle cut by a single line.",
            "Partners keep what could hang them where they can see it. Try behind the chairman's picture. O."),

        // FREIGHTER (25 Dec 2026): its words are R33's, for Gavin to read.
        new("FREIGHTER",
            "Boarded the Oriel Voss over her bows in a gale. Through her holds to the bridge. Engines stopped. Away in her boat.",
            "She carries the fuel. The launch cannot go until she arrives, and she will not arrive tonight.",
            "They will fetch it when the sea goes down. That is a day. Do not spend it. H.", false,
            "Two cases in the second hold, shipped as survey instruments. Photographed.",
            "The master's standing orders, in Varrick's hand. If boarded, sink her.",
            "A master who is told to drown his own crew keeps the order where he keeps the bottle. O."),
        new("CAVES",
            "Landed on the north beach. In by the sea cave with the tide behind, and up through the caverns to the base's back door.",
            "The base is supplied by sea, and the caverns are its cellar. The door was blown.",
            "I looked up the tide and typed the order myself. Nobody else has seen this page. O.", true,
            "The landing stage's manifest lists more rations than a garrison that size could eat.",
            "The shore watch's slate. The back door is opened from inside at each turn of the tide.",
            "Soldiers chalk up what they must not forget, and leave it where it glitters. O."),
        // LAIR: its words are R30's (shortened to fit the narrow page), for Gavin to read.
        new("LAIR",
            "In by the back door and through the mountain beside their monorail. Across the crater by car to Varrick's dining room.",
            "Corvane was beaten at Varrick's own table. The lift goes down to the silo.",
            "He was the tidier of you. I told him so, which was the mistake. H.", false,
            "Varrick dines off plates with a mark on them that is not his: a circle, cut by one line.",
            "A letter addressed to L. Corvane at a hotel in Vienna, in Hask's hand, never opened.",
            "A man who keeps a letter he will not read keeps it where he eats. O."),

        // COUNTDOWN: its words are R31's, for Gavin to read.
        new("COUNTDOWN",
            "Down the silo by its three gantries with the count running. The count was stopped. Varrick was in the pit, behind glass.",
            "He telephoned somebody for more time and was not given it. Then the guns in his own booth turned round.",
            "The boat has gone back where I found it. Nobody has asked. O.", true,
            "He was more frightened of the telephone than of Sparrow.",
            "The exchange's slip from his booth. The number he dialled is not a number any exchange admits to.",
            "A man who begs writes the number down first. Look beside his door, not behind his glass. O."),
    ];

    /// <summary>The sheets for the missions: an account and a page of clues each, the account's tab locked until the mission is closed.</summary>
    /// <param name="written">An act's words, a mission each.</param>
    /// <param name="prefix">What its sheets' names begin with, to tell one act's from another's.</param>
    private static IEnumerable<StorySheet> CaseSheets(CaseWords?[] written, string prefix)
    {
        for (int mission = 1; mission <= StoryProgress.Missions; mission++)
        {
            CaseWords? words = written[mission - 1];
            StoryGate closed = After(mission);
            string tab = $"CASE {mission:00}";
            yield return new StorySheet($"{prefix}case.{mission:00}.account", StoryPageKind.Account, mission)
            {
                Gate = closed,
                LockedHeading = tab,
                Headings = [Typed(words is null ? tab : $"{tab}: {words.Title}")],
                Stamps = [Typed("CLOSED")],
                Texts = words is null
                    ? [Faded("Not yet written up.")]
                    :
                    [
                        Typed(words.Report), Faded("FINDING"), Typed(words.Finding),
                        words.MarginIsMarsh ? Marsh(words.Margin) : Hask(words.Margin),
                    ],
            };

            if (words is null)
            {
                continue;
            }

            List<StoryText> clues = [Faded("NOTED"), Typed(words.Noted)];
            if (words.NotedAt is (int clearance, string more))
            {
                clues.Add(Typed(more, new StoryGate(After: mission, Clearance: clearance)));
            }

            clues.Add(Faded(EvidenceLabel));
            clues.Add(Typed(words.Found, new StoryGate(Evidence: mission)));
            clues.Add(Marsh(words.Riddle, new StoryGate(Missed: mission)));
            yield return new StorySheet($"{prefix}case.{mission:00}.clues", StoryPageKind.Clues, mission)
            {
                Gate = closed,
                Headings = [Typed($"{tab}: ON FILE")],
                Texts = clues,
            };
        }
    }
}
