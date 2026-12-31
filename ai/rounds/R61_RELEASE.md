# R61: Release 2.0.0

*Started 31 Dec 2026 · Unattended · Status: Closed, 31 Dec 2026*

## Goal

Act Two goes out. A tested installer for 2.0.0 lies on disk, and every open item is either done or put off on purpose. Pushing and publishing are Gavin's.

## Settled questions

All by Gavin, 31 Dec 2026, asked in four batches.

| Question | Answer |
|---|---|
| UNDERWORKS, AIRPORT, RETREAT, FORTRESS and HAVEN were changed after he last played them | Accepted as they are |
| Act Two's ending and credits | Passed |
| RESCUE | "that plays very well"; its time to beat goes from 7:00 to 6:00 |
| Act One's times to beat | Keep the guesses |
| Gameplay faults to fix | A stray shot that jams a reader for good; whose blast it was |
| Gameplay faults to leave | Fights across water; guards in crowded rooms |
| Sound and screen faults to fix | Babbling clips; thunder indoors; subtitles and messages; the folder's layout |
| The gamepad | As it is, untested, and the README says so |
| Changing keys | The screen is put off |
| The United Nations | Renamed: the World Council |
| Names | A sweep of names, text and levels. No search for the game's own name |
| Laptops | The README says what it was tested on |
| The start-up that hangs | Look into it |
| Unbuilt ideas | None in 2.0.0, Act Three included |
| Stroud's scene in HAVEN | Can be skipped once it has been seen |
| Signing | Unsigned again |
| Old branches and work folders | "Assuming they are merged/commited after we can get rid of all of them" |
| README | Full refresh, no twists |
| When Act Two opens | Once COUNTDOWN is closed, as now |
| The licence | PolyForm Noncommercial 1.0.0 from 2.0.0 on; what was published before stays MIT |

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The fixes | Each has a test | Done; see the table |
| P1 | The World Council, and the sweep of names | The council renamed; a list for Gavin | Done; the list is below |
| P2 | The hang | Explained, or closed with what was tried | Closed, not reproduced |
| P3 | The backlog cut down, old branches gone | What is left is short and marked "later" | Done but for one branch |
| P4 | README and pictures, Act Two on, version 2.0.0 | Read through; pictures looked at | Done |
| P5 | The installer | Built, and the published game run from outside the repository | Done; the installer itself not run |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (5,479)
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**P0, the fixes**

| Fault | What was done |
|---|---|
| A stray shot jams a reader for good | Every reader and lock with a door in the campaign is steel, or opens when shot. A test goes through every level |
| Whose blast it was | Already right in the code: the backlog's note was out of date. It has a test now |
| Babbling clips | The voice maker tries several takes and keeps one about as long as its words. Three shouts were given a few more words (D-615) |
| Thunder indoors | Muffled and quieter under a roof (D-616) |
| Subtitles | A dark band behind them. That they cleared MISSION FAILED was already done in R51 |
| The folder's layout | Words keep clear of the small photograph; the last objective goes over to the page that used to be empty |
| Stroud's scene | Asked twice, it goes on to its last words, once it has been sat through (D-614). Tested in the sim, not seen as a moving picture |
| RESCUE's time | 6:00 |

**P1, the names.** The World Council in briefings, news, captions and story folder, and the newsreader's line said again. A sweep of names, text, levels and the notes for the music, from memory and with no web search, found no copied dialogue, no tune it knew, and nobody else's character or place.

**P2, the hang.** 41 starts in a row, of six kinds, all clean, the slowest 14.7 s. At one in ten, a run like that would come up about once in 75 tries. Closed; how to look if it comes back is in the handover.

**P3.** 63 work folders and 62 branches went, each checked to be in `develop` first. The backlog went from 447 lines to about 110.

**P4.** Four new pictures: STREETS, SURFACE, MANSION and AIRPORT.

**P5.** `SilverSight-Setup-2.0.0.exe`, 113.7 MB. The published game was started from another folder: title, both desks, BARRACKS, SURFACE and the news. 1.0.0's installer is kept in `artifacts\release-1.0.0`.

## Feedback

**31 Dec 2026,** before 2.0.0 went out: "a bug in A1M15 Lair, the charges have a huge counter 166666:40, we havent shipped v2.0.0 yet so can integrate the fix"

- **Bug, fixed.** The pumps' charges are not meant to go off in LAIR, so their fuse is ten million seconds, and the screen counted it down like any other. Such a fuse has a name now (`DeviceDef.NotThisMission`) and is never counted. Covert Agent only, as the pumps are. No other level has a fuse like it. The scripted player on Covert Agent checks it at each pump; that failed before the fix.

**31 Dec 2026,** also before 2.0.0 went out: "is there evidence to be found in missions 4, 5 and 6 of act 1", then "yes, be sure act 2 has evidence in each mission too"

- **Bug, fixed.** SAFEHOUSE, EMBASSY and ARCHIVE never had their evidence (left over from R22), so Act One's scene for all sixteen could not be earned. They have it now (D-629): the visitors' book on the table in the caretaker's front room, the guest list beside the visitors' book in the embassy's hall, and the carbon on the middle desk of the typing pool. Looked at on screen.
- **Act Two** has all sixteen already. A test now goes through every mission of both acts; another walks up to each of the three and takes it.
- **The installer in `artifacts\release` is from before this,** and must be built again.

## Result: for Gavin to decide

**Answered the same day (D-619):** 1 stays; 4 is the KLT-VARGA 74 now; 2 and 3 stay, as homage; 6 is deleted; 7 is mended. 5 was left as it is. The README has action from Act Two in place of the train carriage, the jungle and the freighter's deck: SURFACE's helicopter, QUARRY's ropes, a train through SUBWAY and a rope in UNDERWORKS' caverns. The installer was built again after this. **Gavin is playing both acts through on Secret Agent.**

1. **CRIMSON 8.** These notes say in public that its look came from another game's pistol (`ACT2.md`, D-220). A name that isn't a colour and a number, and two notes reworded, would settle it.
2. **The health and armour dials.** Orange on the left and blue on the right, as in the game they pay homage to. Two other colours would make them ours.
3. **"Agent" and "Secret Agent"** match the same game's first two difficulties, in order.
4. **KOLT-VARGA 74.** "Kolt" sounds like a real gun maker's name. VARGA 74 would do.
5. **The notes in `ai/`** name or hint at other works in a few places outside the homage: "007-style" (R37, D-209's neighbours, `KICKOFF.md`), a request about the soundtrack (R15), and a line in R51 saying that AIRPORT's brief used another game's mission as shorthand.

And two that aren't about names:

6. **`review-embassy-2`** holds 921 lines of throwaway tests, never committed. Can it go?
7. **`CLAUDE.md`** still says "and an in-engine level designer" on its first line.
