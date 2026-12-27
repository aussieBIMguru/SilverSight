# R45: Act Two on the desk, and Part 1 reviewed

*Written 27 Dec 2026 · Milestone M15 · Unattended · Status: Planned · After Gavin has played SIEGE to COUNTER by bay*

## Goal

SIEGE to COUNTER are played from the desk as Act Two's first four cases, with their own dossiers and story pages, and each has been picked apart by a reviewer that didn't build it. Players of 1.0.0 see nothing yet.

## Settled questions

| Question | Answer | By |
|---|---|---|
| When does Act Two open? | Once Act One is beaten; the credits say "ACT 2 UNLOCKED" where they said tokens were pending | Gavin |
| At which clearance? | COUNTDOWN closed at any; SIEGE is then open at all three | Claude, default |
| How is it kept from the public until it's finished? | One constant, `Cases.ActTwoReady`, false in a release build; `--act-two` shows it. The credits' last line hangs on the same constant | Claude, default |
| How are ids made? | `act2.<name>`, never a number | Claude, default |

## In scope

- **Acts.** `Cases.ActTwo` beside `Cases.Campaign`: sixteen entries, four built and twelve sealed. `StateOf`, `CampaignBest` and `CampaignFinished` take an act. `MissionOf` and `LevelOf` each name every level in a switch: fold them into one table before adding sixteen more lines to both.
- **The drawer.** ACT ONE and ACT TWO once COUNTDOWN is closed. The card shows a count for each.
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
| P0 | Acts, ids, ladder, saves | A 1.0.0 save opens unchanged, with Act Two hidden and shown | |
| P1 | Drawer, folders, story book, dossiers | Seen in stills on a blank, a half-done and a finished save | |
| P2 | The review and its fixes | `rounds/R45_<LEVEL>.md` for each | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] With the constant false, no screen, launch name aside, says there is an Act Two
- [ ] A save with COUNTDOWN closed at Agent opens SIEGE at Agent, Secret and Covert
- [ ] Gavin's notes on the four are done

## Progress log

## Feedback

## Result
