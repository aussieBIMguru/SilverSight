# R45: Act Two on the desk, and Part 1 reviewed

*Written 27 Dec 2026 · Milestone M15 · Status: **P0 and P1 done early for SIEGE, with Gavin (27 Dec 2026)**; P2, the review, waits until Gavin has played STREETS to CHAMBERS*

## Goal

SIEGE to CHAMBERS are played from the desk as Act Two's first four cases, with their own dossiers and story pages, and each has been picked apart by a reviewer that didn't build it. Players of 1.0.0 see nothing yet.

## Settled questions

| Question | Answer | By |
|---|---|---|
| How are the acts shown? | Act Two is a tab on the dossier to the right of Act One's, with room for an Act Three. Going left or right takes you between acts | Gavin, 27 Dec 2026 |
| When does Act Two open? | Once Act One is beaten; the credits say "ACT 2 UNLOCKED" where they said tokens were pending | Gavin |
| At which clearance? | COUNTDOWN closed at any; SIEGE is then open at all three | Claude, default |
| How is it kept from the public until it's finished? | One constant, `Cases.ActTwoReady`, false in a release build; `--act-two` shows it. The credits' last line hangs on the same constant | Claude, default |
| How are ids made? | `act2.<name>`, never a number | Claude, default |
| What does SIEGE's order look like? | A half-burnt sheet, unsigned, that still gives the whole situation; notes from Quill and Marsh | Gavin, 27 Dec 2026 |
| What does the journal know at the start? | Three years on, one word (Meridian), Sparrow missing and feared taken, and you are Eaglet. The rest is locked | Gavin, 27 Dec 2026 |
| SIEGE's site photograph | The roof in the storm | Gavin, 27 Dec 2026 |
| Who sees it before it's finished? | Only a copy run from the repository | Gavin, 27 Dec 2026 |

## In scope

- **Acts.** `Cases.ActTwo` beside `Cases.Campaign`: sixteen entries, four built and twelve sealed. `StateOf`, `CampaignBest` and `CampaignFinished` take an act. `MissionOf` and `LevelOf` each name every level in a switch: fold them into one table before adding sixteen more lines to both.
- **The tabs** (Gavin). ACT ONE and, once COUNTDOWN is closed, ACT TWO to its right; left and right go between them, and a third fits beside them without the row being laid out again. No tab says ACT THREE until there is one ◇. Left and right already turn an open dossier's pages, so the acts change on the list of cases, and at an open book's first and last page ◇. The card shows a count for each act.
- **The story folder.** A second book for Act Two with its own `StoryProgress`: sixteen tabs, twelve locked. No line of it can be reached from Act One's folder.
- **The bonus.** FLEDGLING's folder, sealed until BUNKER is closed.
- **Dossiers** for the four in Act Two's hands (`ACT2_STORY.md` §3), each with a site photograph.
- **Badges, results and evidence** for the four.
- **The review:** one pass over the four for shared faults, then one each, as R29 and R34 did.

## Out of scope

Missions 5 on; the epilogue and second reel; changing the public README.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Acts, ids, ladder, saves | A 1.0.0 save opens unchanged, with Act Two hidden and shown | Done, 27 Dec |
| P1 | Drawer, folders, story book, dossiers | Seen in stills on a blank, a half-done and a finished save | Done for SIEGE, 27 Dec, and STREETS, 28 Dec. The next three bring their own (below) |
| P2 | The review and its fixes | `rounds/R45_<LEVEL>.md` for each | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] With the constant false, no screen, launch name aside, says there is an Act Two
- [ ] A save with COUNTDOWN closed at Agent opens SIEGE at Agent, Secret and Covert
- [ ] Gavin's notes on the four are done

## Progress log

**27 Dec 2026, P0 and P1 for SIEGE, brought forward at Gavin's asking before STREETS.**

- `Cases.Acts.cs`: `ActTwo` (SIEGE built, fifteen placeholders), `Fledgling`, `StoryTwo`, and `ActTwoReady`, which is true in a Debug build and false in a Release one. The two switches over levels are one table, `Cases.Levels`.
- `ScreenFlow.Acts.cs`: the tab comes with COUNTDOWN closed. The desk opens on the first act with something still to do at that clearance. Left and right change act on the list, and at either end of an open story folder. **Not** at the ends of a mission's dossier: the last page there is the stamp's, and a turn past it that changed act would be a surprise.
- `StoryBook.ActTwo.cs`: the second folder. Two of its lines, on the wiped file, show only once SIEGE is closed at Secret Agent, since Agent has no such objective.
- `MissionDef.Agent` and `.Burnt`; the burnt foot is `PaperScreens.BurntFoot`, and no word goes below `DossierLayout.BurntFoot`. SIEGE's order was cut to fit one page, so that it breaks off at the burn.
- Fixed on the way: Enter on PLATFORM's sealed folder asked you to close "CASE -1".
- **To open the screens for a picture:** `--screen act2.cases`, `act2.dossier`, `act2.story`, `act2.story2@1e`, `act2.clearance`, `act2.report`.
- **A new mission on the desk needs four things:** its `Level` in `Cases.ActTwo` and its line in `Cases.Levels`; its words in `StoryBook.WrittenTwo` and its item in `StoryBook.EvidenceItem`; `Agent = "EAGLET"`; and `assets/photos/<level>.png`.

**For Gavin to read or judge:** the journal's words and the shortened order (Claude wrote both); Eaglet's small portrait, eyes barred out, brown hair and slate coat (a first guess); the fifteen placeholder titles' places, seen only once a folder unseals.

**Not seen on screen:** the desk of a save that really has Act One closed (the pictures pretend it, the tests play it); any of it moving. The credits' last line was seen in both builds: "ACT 2 UNLOCKED" in Debug, the old line in Release.
- **Checked:** 0 warnings in Debug and Release; the whole suite, 3192 tests, 3190 passed and one skipped by design. The one failure was `halcyon.json` lacking the two new mission fields; it was written again and its tests pass.

## Feedback

## Result
