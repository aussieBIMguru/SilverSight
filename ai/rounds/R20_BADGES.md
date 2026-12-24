# R20: Badges, and the desk's pages

*Started 24 Dec 2026 · Milestone M6 · Unattended · Status: Play-test*

## Goal

Every word of a dossier and of the wrist computer's briefing can be read, with nothing running off a page
or a note. A case keeps the badges it has been finished with (never seen, no kills and so on), shows the
ones still up for grabs, and gives a SilverSight badge for all of them in one run.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Do badges have to be earned together? | No. Any run counts; all on offer in one run is the SilverSight badge as well | Gavin, 24 Dec 2026 |
| Which badges does a mission show? | Only those that can be earned on that level | Gavin, 24 Dec 2026 |
| Kept per clearance? | No: one set a case, earned at any clearance (default taken) | Claude |

## In scope

- Dossier: orders, notes and objectives laid out into as many spreads as they need.
- Sticky notes that fit their page.
- Wrist computer: a long page in sheets.
- Badges: the rules in the sim, kept in the personnel file, shown on the report, the dossier and the desk.

## Out of scope

- Level and mission changes (five sibling sessions have those).
- Proving by play that each badge can be earned on each level.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Dossier layout and wrist sheets | Every word of every built case is on a page at every clearance and both page widths; tests | Done |
| P1 | Badges | Offered, earned, kept, shown; tests | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the merging session, as asked)

## Progress log

**P0, the pages.** `DossierLayout` (Game, no drawing) now decides where every line, signature and note of
a dossier goes, and `PaperScreens` draws what it says. The order runs down the left page, on under the
photograph, and over to further spreads headed "FIELD ORDER, continued". The signature is never split
across a turn. Hask's pencil follows it: under the photograph on the first spread, and on over the leaf if it must. A note is first tried at its usual
width, then at the page's full width (`SlipWidestMargin`), then moved to the next page with room, and
only if a whole empty page is too small is it cut in two. The equipment list stops at `IssuedRows` and
says how many it left out. Objectives run on in the same way, and the stamp's page is always the right
page of the last spread. `ScreenFlow.SpreadCount` replaces the fixed three; A and D turn both ways on
every spread, the corner says "2/4", and the keys line says so.

What was wrong before: the order's overflow was drawn under the photograph with no limit, so it ran off
the foot of the right page; Hask's lines were silently dropped where they met the foot; a note was as
tall as its words needed whether or not the page was; objectives past the foot were dropped.

The wrist computer cut a long page to 13 lines and "...". It now cuts it into sheets of
`SheetRows` (13) with a last row "SHEET 1 / 3     W S: MORE", and W and S, which did nothing off the menu
page, turn them.

The font has one size, so "shrink within a floor" was not open; a note grows sideways to the page instead.

**P1, badges.** `Badges` in the sim: `OnOffer(level)` works out what a level offers from its own data,
`Met` judges one badge from `MissionStats`, `Earned` gives a finished run's. Five plain ones and the set:

| Badge | Earned by | Offered where |
|---|---|---|
| Never seen | No guard spotted you for certain, and no alarm | Not a siege (no Hold objective) |
| No kills | Nobody killed; knock-outs are fine | Not a siege, and nobody who must be killed by you (someone the mission's staged shot kills does not count: VIENNA's contact) |
| No alarm | The alarm never rang | Not a siege, and the level has an alarm button |
| None harmed | No civilian or hostage hurt | The level has a civilian or a hostage |
| On time | The time to beat was beaten | The mission has a time to beat |
| SilverSight | All of the above that are on offer, in one run | Two or more are on offer |

Only an objective asked at every clearance rules a badge out, since a case's badges are not kept apart by clearance. `MissionDef.BadgesNotOffered` rules one out by name where the data can't show why. No level sets it yet.
The file keeps a case's badges as names in `CaseRecord.Badges`; a file without the field loads with none.
The host passes `Badges.Earned` to `ScreenFlow.Completed`, which adds them and notes which are new.

Shown: the after-action report lists the badges on offer under the figures, the ones earned this run in
red, new ones marked "new" (the three remarks at the foot of the old report gave way to them, and the
CLOSED stamp moved up beside the figures); the dossier's last page lists them under the stamp's box,
held ones in ink; a folder on the desk shows the marks alone along its foot. The marks are drawn with
the canvas's own rectangles and lines, not painted textures: nine pixels square is too small to be worth
a file each.

Tests added: 29 (`BadgeTests` 12, `DossierLayoutTests` 17, counting each level of a theory), and one changed
(`PlaytestFeedbackTests`: the dossier's page count is no longer three).

`.\dev.ps1 check`: 0 warnings, 1625 passed, 1 skipped, smoke OK. `.\dev.ps1 levels` was run for the new
`MissionDef` field: `halcyon.json` and `custom/example.json` changed.

## Decisions to log

For the merging session to number in `ai/DECISIONS.md`:

| Decision | Why | Easy to change? |
|---|---|---|
| Badges are kept one set a case, not per clearance | He asked for them "against missions"; the rules do not change with clearance; three sets a case would triple what is shown | Yes: `CaseRecord.Badges` would become one list per clearance |
| Badges are only ever added | "You don't have to do them all together": a worse run later should not take one away | Yes |
| "Never seen" also needs no alarm | It is what the report's "NEVER SEEN." line always meant: a camera that catches you rings the alarm | Yes: `Badges.Met` |
| What a level offers is worked out from its data, with `BadgesNotOffered` for exceptions | One rule for campaign and designer levels alike, and no list to forget to update | Yes |
| A siege offers no stealth badges; a level without an alarm button offers no "no alarm"; one without bystanders no "none harmed" | "Exclude those that aren't on levels" | Yes |
| The SilverSight badge needs two or more plain ones on offer | One badge alone is not a set | Yes |
| Badge marks are drawn, not texture files | 9 px; no asset pipeline needed | Yes |
| A dossier has as many spreads as its words need | "Cant scroll down or go next page" | - |
| A note too big for its place is widened, then moved, then cut | The font has one size, so it cannot shrink | Yes: `DossierLayout.Equipment` |
| The wrist computer's W and S turn sheets on pages other than the menu | They did nothing there before | Yes |

## Feedback

Gavin, 24 Dec 2026, after playing the five missions:

| # | His words | Kind | What was done |
|---|---|---|---|
| 1 | "Sticky notes on brieifng pages overflowing pages" | Bug | A note is placed by `DossierLayout`, which never lets one past the foot of its page: wider, then the next page, then cut. Tested over every built case, three clearances, two page widths |
| 2 | "Mission brief notes overlfowing and cant scroll down or go next page to read the rest after ..." | Bug | Two places. The dossier's order now turns over to more spreads. The wrist computer's briefing, which is where the "..." was, is in sheets turned with W and S |
| 3 | "I like the never seen, no kills etc., can they be recorded as achievements or 'badges' against missions. You dont have to do them all together, but if you do you also get SilverSight badge on it, some misions probably not possible so exclude those that arent on levels, just show the ones that are up for grabs" | New idea, asked for now | Built: see P1 |

## Result

What each built case offers today, by the rules above (the sibling sessions' changes to the levels may
move these):

| Case | Spreads (wide picture) | Badges on offer |
|---|---|---|
| BARRACKS | 4 | Never seen, No kills, No alarm, None harmed, On time, SilverSight |
| TRAIN | 5 | as its data gives; not looked at on its last page |
| VIENNA | 3 | Never seen, No kills, None harmed, On time, SilverSight (no alarm button, so no "No alarm") |
| SAFEHOUSE | 5 | a siege: nothing for stealth or bloodlessness |
| EMBASSY | 4 | not looked at on its last page |
| PLATFORM | 3 | not looked at on its last page |

### Seen on screen (stills, 426 by 240 picture)

- BARRACKS: all four spreads. The order runs on under the photograph, the signature sits under its last
  line, Hask's pencil turns over to "FIELD ORDER, continued", the two notes sit inside their pages, the
  last page lists six badges under the stamp's box.
- TRAIN: spreads 1 and 2 (the order and Hask's long note, turned over).
- VIENNA: spreads 1, 2 and 3. Spread 3 was seen before "No kills" was put back on offer there.
- SAFEHOUSE: spread 2. EMBASSY: spread 1.
- PLATFORM: spread 2. Marsh's yellow note, which did not fit under the eight rows of equipment, is on
  the right page under Quill's slip. This is the overflow Gavin saw.
- The desk with BARRACKS picked: six pale marks along the folder's foot.
- The after-action report for BARRACKS with two badges earned, one marked "new", the rest pale.

### Not seen on screen

- The wrist computer's sheets, and W and S turning them.
- A 4:3 picture (pages 154 wide). The tests lay every case out at that width.
- A closed folder on the desk with its marks, and any mark in the SilverSight steel.
- A badge actually earned by playing a mission to the end.
- The last pages of TRAIN, SAFEHOUSE, EMBASSY and PLATFORM.
- The site-and-kit and objectives pages of a dossier with more than one objectives spread (no built case has one).

### Known, not done

- Nobody has shown by play that each badge on offer can be earned on its level. "Never seen" in VIENNA
  after the staged shot, and in TRAIN and EMBASSY under a crowd cover, are the ones to try first. If one
  cannot be, add it to that mission's `BadgesNotOffered`.
- A dossier whose order is one line too long for its first spread turns over to a nearly empty spread
  (BARRACKS' second holds four lines of pencil). Shorter orders or a smaller photograph would save it.
- The in-mission results panel (not the paper report) still ends with the old remarks and shows no badges.
- `PaperScreens.Cases.cs` is still past 500 lines; the dossier's own drawing could move out with the layout.

### To play-test

Open each case's folder and turn every page with A and D. Pause in a mission, turn to BRIEFING, and
press S. Finish BARRACKS without killing anyone and look at the report, then at the folder on the desk.
