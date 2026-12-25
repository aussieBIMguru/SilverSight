# R36: The last two missions and the ending

*Started 25 Dec 2026 · After R35 · Unattended · Status: Play-test*

## Goal

Gavin played the whole game on Secret Agent after R35 ("the music, items and guns were great") and said to work on the open items. At the end: LAIR's ride and duel and COUNTDOWN's descent and escape play as he asked, and the game has its ending.

## Settled questions

| Question | Answer | By |
|---|---|---|
| R35's music, pickups and guns | "Great". R35 is closed | Gavin |
| LAIR: the ride | Corvane's lines must play and be heard. You are turned to face him while he talks. He does not vanish at the end: his car pulls ahead, or he is seen going into the room ahead of you. The large scenery must move so the ride reads from the sides | Gavin |
| LAIR: the duel | Too easy and basic. "Maybe he spawns minions then comes out and shoots at you then retreats in a few rounds" | Gavin |
| COUNTDOWN: the boards and the clock | The boards were wrong and out of step with the real clock. On Agent the clock was no threat (about six minutes left at the end) | Gavin |
| COUNTDOWN: the men behind the blast doors | They "just hang out there and can get shot": bring them in at the stair's foot once you head in, or when the door is almost up | Gavin |
| COUNTDOWN: the escape | "More dramatic, with an alarm and self destruct alert, shaking, explosions as you head out as slabs drop, maybe a twice as long escape corridor and timers to suit" | Gavin |
| COUNTDOWN: Varrick's end | Not a floor drop. He offered gas, or "machine guns that turn on him and fire, showing someone took him out". **Default taken: the guns**, because STORY's last scene stamps his file WRITTEN OFF and his telephone has just gone dead: it is Meridian that does it. One place to change if he prefers the gas | Gavin's options; the choice is Claude's default |
| The ending | STORY §5's three scenes (the escape, the office, the room), with the details that change by what you did | STORY, agreed earlier |
| Attended? | Unattended, as the last rounds | Claude's default |

## In scope

Three streams, each in its own worktree, merged here.

- **A, LAIR** (branch `r36-lair`).
- **B, COUNTDOWN** (branch `r36-countdown`).
- **C, the ending** (branch `r36-ending`).

## Out of scope

For a later round, in the backlog: how guards' alertness works; whether a head shot kills outright a guard who knows he is under attack; guards who find a man they have just seen shot looking for the shooter and not crowding the body.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Round file, backlog, worktrees, three streams started | Committed | Done |
| A | LAIR's ride and duel | Merged, check green, stills | Done |
| B | COUNTDOWN's boards, clock, doors, escape and Varrick's end | Merged, check green, stills | Done |
| C | The ending's three scenes | Merged, check green, stills | Done |
| P9 | Merge, check, handover | `.\dev.ps1 check` green | |

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **P0** (25 Dec 2026): this file; worktrees `wt\r36-lair`, `wt\r36-countdown`, `wt\r36-ending` under the session's scratchpad.
- **PLATFORM as a bonus** (asked while the three streams were building; D-199): `Cases.StateOf` seals the rig until `Cases.CampaignFinished`; the folder is headed BONUS and says "UNTIL THE LAST CASE IS CLOSED"; the order's date line reads "Your first order, years ago". The menu tests that play the platform start from a file that has closed the last case. 2832 tests, check green. Seen: the sealed bonus folder on a blank save (`artifacts/r36-desk-bonus.png`). Not seen: the folder open on a finished save.
- **Handed from Fable to Opus** (25 Dec 2026, night, Gavin's weekly limit): resumed agents keep the model they started with, so the three were stopped and three fresh Opus ones took over the same worktrees.
- **C, the ending** (merged `2502ce2`, 2920 tests, suite green): see [R36_ENDING](R36_ENDING.md). Closing COUNTDOWN goes report, escape, office, room, credits, desk; Tab in the story folder plays it again; `--ending ellery,corvane,evidence` or `--ending none` plays it from a launch. Seen in stills only; nothing heard.
- **FREIGHTER's last door** (Gavin: "glitches out and goes sky high"): the ladder's gate joins two outdoor rooms, whose opening counts as 60 m high, and `DoorView` built its leaf to fill it. A gate in the open air is now drawn 2.2 m tall (`DoorView.LeafHeight`). With it, scenery a mission takes away (`LevelBuilder.Staged`) is no longer also baked into its room, which had left the hoisted gangway and the hung boat showing after they were lowered. `StagedAndGateTests`; the gate seen before and after (`artifacts/r36-gate-before.png`, `-after.png`), the lowered boat not looked at.
- **B, COUNTDOWN** (merged 26 Dec 2026, suite green in three parts): see [R36_COUNTDOWN](R36_COUNTDOWN.md). Boards show the real clock; a much tighter count; nobody behind a rising gate; the escape twice as long with a self-destruct clock that kills; Varrick shot by his own booth's guns. Seen in stills only; nothing heard; Covert not fought by the bot.
- **A, LAIR** (merged 26 Dec 2026): see [R36_LAIR](R36_LAIR.md). Built and tested in a separate worktree, because Gavin was playing from Visual Studio and held the build folder; the smoke run was left out for the same reason. The rain was added to what drops under speech.

## Feedback

## Result
