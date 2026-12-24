# R22: The story dossier

*Started 24 Dec 2026 · Milestone M9 (part) · Unattended · Status: Play-test*

## Goal

Gavin can open a folder on the desk called THE STORY, flick through it and close it. It fills in as missions are closed and evidence is brought back.

## Gavin's words

From his notes after playing ARCHIVE, 24 Dec 2026:

- "I think we also need a dossier/overall story that unfolds in its own dossier you can read as you progress the game, including various clues to what youve found, hints where it is if you havent in levels youve already been to, summaries of who is who with pictures of them, including heavily redacted summary of sparrow that might open up here and there as game progresses. Meridian section that ghenerally is ??? until you unveil more about them much later"
- "Let's hide the daytime demo rig level for now and put THE STORY under there in its own dossier you can view, flick through, close etc. and it builds as you play further in"

## Settled questions

| Question | Answer | By |
|---|---|---|
| How much should the story dossier show of missions you have not reached yet? | "Locked tabs": every mission and person has a tab from the start, blank and stamped LOCKED, so you can see how much is left | Gavin |

## In scope

- The first rig off the desk; THE STORY in its place.
- A pure model of what a file may read, in `SilverSight.Sim`.
- The folder: a front sheet, Sparrow's sheet, a spread per mission, who is who, and whoever is behind it.
- What was brought back from a mission, kept in the save file.

## Out of scope

- The plot. `STORY.md` is untouched.
- Level files: missions 4 to 6 have no evidence item in them yet (see "Short of what was asked").
- The mission dossier's own change of voice by act (razored notes, the exercise book). That is M9 proper.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The model: sheets, gates, pages, locked tabs | No page holds anything written for later, at any stage | Done |
| P1 | The save file keeps what was found; the desk has the folder | A closed case's quest items round-trip; an old card loads | Done |
| P2 | Layout and drawing | Every word on a page at every stage and two widths; stills looked at | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the main session)

## How it works

- `Sim/Story/StoryBook` is a list of sheets. Each heading, stamp and line carries a gate (`StoryGate`): a mission closed, a clearance, evidence found, or evidence missed. `StoryBook.Pages(progress)` gives a file only what its gates allow. A sheet not yet earned is a tab with a number or a letter and the stamp LOCKED. A redacted line keeps only its length.
- `StoryProgress` is worked out from the save file by `Cases.StoryProgressOf`: the best clearance of each of the twelve, which evidence is on file, and whether a level has its evidence to find at all.
- A mission's evidence is a quest item in its level with the name `StoryBook.EvidenceItem` gives. When a case is closed, every quest item held is kept on the card (`CaseRecord.Found`), only ever added to.
- `Game/Screens/StoryLayout` wraps and places the pages two to a spread with the mission dossier's margins. A closed mission takes a spread: what happened on the left, what is on file on the right.
- `--screen story` opens it. `--screen story3` is its third spread. `--screen story2@6e` is the second spread as a file with six missions closed and their evidence found would see it (`@6` without).

## What it shows

| Section | New file | As the game goes on |
|---|---|---|
| Front sheet | What the file is; 0 of 12 | Counts of cases closed and evidence on file |
| Sparrow | Codename and status; ten bars | A bar lifts after missions 1, 2, 3, 4, 5, 6, 9 and 10, and one for mission 9's evidence. The name never does. The photograph is always blacked out |
| Missions 1 to 12 | Twelve tabs, LOCKED | A closed mission has its account (typed, with Hask's pencil or Marsh's note) and its file: the fair clue, then the evidence, or Marsh's hint, or "Nothing on file yet" |
| Who is who | Hask, Ellery, Marsh, Quill with photographs; SUBJECT A and SUBJECT B locked | Lines are added by progress. Corvane opens after mission 3. Varrick opens after mission 5, or early with mission 1's letter, without a photograph |
| ? ? ? | "Nothing on file." and three bars | Hask's pencil after mission 5. The heading and the bars only after mission 12 |

## Written by Claude, for Gavin to check

`STORY.md` gives each mission a turn, a clue and an item, and one sample line a voice. Everything below is new wording in that spirit. It is all in `StoryBook.Cases.cs` and `StoryBook.People.cs`.

- **Accounts, missions 1 to 6:** the typed report and finding are STORY's turn restated. The margins are mine:
  - 1 Hask: "A man who hides paper from his own army expects to need it. H."
  - 2 Hask: "Nobody guesses a seat number. H."
  - 3 Hask: "His name is Corvane. I taught him. I taught you better. H."
  - 4 Hask: "Five. I have counted twice, and I am one of them. H."
  - 5 Hask: "Then it is one of us. Say nothing in the building. H."
  - 6 Marsh (Hask is the one named, so he does not write here): "Two folders for one traitor. Somebody does like a spare. O."
- **Marsh's hints for evidence missed:** all six are mine.
  - 1: "A man writes his worst letters nearest his pillow. You were upstairs and didn't look. O."
  - 2: "A guard keeps his post where he keeps his tea: the van at the very back. O."
  - 3: "The dead keep their post in their pockets. It seems rude to look. Look. O."
  - 4: "Caretakers write down everyone who calls. It is their only vice. O."
  - 5: "Somebody at the door had a list of everyone who came. Doormen do not eat them. O."
  - 6: "Typists keep the carbons. I should know. O."
- **Clue 5** leaves Ellery's name out: "WARDEN's payments fall on dates the staff newsletter lists under Leave."
- **Clue 6 at Secret Agent** is mine: "The duty log shows the file was signed out days ago, not years." STORY says only that the log shows who signed it out.
- **Who is who:** every summary line. Quill's "not insured", Marsh's "I wrote this card myself. It is accurate. O.", Hask's pencil on Corvane (from STORY's own description of him).
- **Sparrow's sheet:** all twelve fields and which mission lifts each.
- **The last page:** Hask's pencil after mission 5, "Varrick's ledger has money coming in as well as going out. From whom? H."
- **Front sheet:** Marsh's "It fills in as you go. So do you. O."
- **Written for later and never seen yet:** Ellery's lines after missions 7, 8 and 10, Sparrow's after 9 and 10, and the last page after 12. They are few and taken straight from STORY; the test holds them back.
- **The six faces** are a few flat colours each. Marsh's is `LOOKS.md`'s red hair and her own colour; the rest are guesses.

## Short of what was asked

- **Pictures are drawn, not rendered from the game's figures.** A head and shoulders in a few colours at forty pixels. Rendering a figure to a photograph needs a way to take one; site photos are files made by hand from stills.
- **Missions 4, 5 and 6 have no evidence in their levels**, so their pages say "Nothing on file yet." and give no hint. The names the story expects are `safehouse.visitors`, `embassy.guestlist` and `archive.carbon`: a quest item of that name in the level turns the page on, hint and all. Level files were out of this round's reach.
- **Evidence counts only if the case is closed while holding it.** Dying with it, or abandoning, keeps nothing.
- **PLATFORM has no page.** It is outside the story (STORY §9: a bonus).
- **The Meridian's symbol** is not counted or shown, as STORY says it is not until the end.
- **Eleven to fourteen spreads** is a long flick through twelve locked tabs. Several tabs to a page would be shorter.
- **At 4:3** Sparrow's sheet runs on to a second page.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| R22 | Where does the story live in the code? | A pure model in `Sim/Story` (sheets with gates), a layout in `Game/Screens`, progress worked out from the save file | Testable without a window; the no-spoiler rule is one function |
| R22 | What does a locked tab say? | "CASE nn" or "SUBJECT A/B" and the stamp. No title, no name, no picture | Gavin: "locked tabs"; the desk shows a sealed case's number only |
| R22 | What counts as "found"? | Every quest item held when a case is closed is kept on the card; the story reads one named item per mission from it | The sim already has quest items; no new kind of thing |
| R22 | When is a hint owed? | Mission closed, its evidence not on file, and its level has the item | A hint to something that is not there would be a lie |
| R22 | When does the name "Meridian" appear? | Only after mission 12. Until then the page is "? ? ?" | STORY: never named aloud until the end |
| R22 | What of the first rig? | Off the desk; still `Cases.OldRig`, still `--bay all`, still in tests | Gavin: "hide the daytime demo rig level for now" |
| R22 | Whose photographs are shown from the start? | The four colleagues. Sparrow's is always black. Corvane's after 3, Varrick's after 5 | They are staff; STORY has Sparrow never seen |
| R22 | Does Varrick's card open early? | Yes, with mission 1's letter: a name and one line, no photograph | A reward for finding it that spoils nothing the letter does not |

## Progress log

- **P0 to P2, 24 Dec 2026.** Built in one pass. 97 new tests (`StoryBookTests` and `StoryScreenTests`, most of them one test run at every stage); 1829 in all; `.\dev.ps1 check` green. `ScreenFlow.Completed` takes what was found; `GameHost` passes the sim's quest items. Surprise: the first no-spoiler word list failed on "trained", which contains "train"; the test now matches whole words.

## Seen and not seen

- **Seen in stills (426×240):** the desk with "The Story" under Platform; a new file's front sheet and Sparrow's sheet; locked tabs; mission 1 closed without its letter (Marsh's hint) and with it; ARCHIVE's spread at Secret; locked tabs 11 and 12; Hask with UNDER REVIEW beside Ellery; Marsh and Quill; Corvane and Varrick; the last page with Hask's pencil and three bars; the front sheet with six closed.
- **Not seen:** the story's own big folder picked on the desk; a page turning; anything at 4:3; the folder after a mission really played.
- **Not heard:** the dossier music under it.

## Feedback

## Result
