# R8: Terminals, safes, gadgets and the laser grid

*Outlined 22 Dec 2026 · Built 23 Dec 2026 · Milestone M5, part 2 of 3 · Unattended · Status: Closed 23 Dec 2026 (played; fixes done; "ok for now"; see `SIGNOFF_R5_R9.md`)*

Checked against the code at the start: R7's `Devices` already had the hold-to-use prompt, links and inventory, so everything here hangs off it. Decisions D-104 to D-108.

## Goal

Crack a safe with guards nearby, hack a terminal, plant a bug, blow up a generator, and get through a short laser grid.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which devices, and how do they behave? | ENGINE §8 | Gavin and Claude (D-37, D-38) |
| What does the laser grid do? | Touching a beam raises the alarm and never hurts. Gaps are passed by timing, walking, crouching or stepping over, not by jumping. | Gavin and Claude (D-39, D-40) |

## In scope

Terminals and their screens; the data copier; the safe; bug and tracker; charges, timed and remote, with explosions; generators and power circuits; laser beams and patterns; quest items and a plain inventory list. Bay `devices`, second half.

## Out of scope

The full Archive corridor (built with its mission); story gadgets; the wrist computer (M7).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Terminals | A small screen you lean into, with a short menu: watch a camera, open a door, cut lights, stop the alarm, copy files. You can hear behind you but not see. Any hit throws you out of it. | Done |
| P1 | The safe | Turn the dial with the mouse and stop on the clicks: three numbers, about 10 seconds with a steady hand. A code found elsewhere opens it at once. Progress is kept if you let go. | Done |
| P2 | Planting | Bug, tracker, copier and charge on marked spots. Being seen doing it alerts guards. | Done |
| P3 | Explosions and power | Charges and fuel drums: damage by distance, blocked by walls; light, smoke, scorch, sound, chain reactions. A dead generator takes its whole circuit with it. | Done, except smoke (backlog) |
| P4 | Lasers | One beam, then groups that hold still, sweep or switch, as data on the sim clock, with a warning before each change. A three-part test corridor. The bot gets through it. | Done |
| P5 | Wrap-up | The whole bay wired together, pictures, documents, play-test sheet. | Done |

## Watch for

- The safe is a test of nerves, not patience. If it bores Gavin after three goes, shorten it.
- Destroying something an objective needs must say so at once. Raise the event now, even though objectives arrive in M7.
- Beams must be visible in the light and the dark, and at 426×240.
- Explosions near many props and guards are the worst frame in the game. Measure one.

## Done when

- [x] Every phase is done (smoke from explosions moved to the backlog)
- [x] 0 warnings, all tests pass (728)
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

## Progress log

- **23 Dec, P0 to P4 (sim).** Level format: terminals with menus, safes, plant spots, generators, laser beams, fuel drums, the new item kinds. `Devices.Screens` (terminal, safe, inventory list), `Devices.Plant` (planting, fuses, detonator, blasts reaching devices), `Devices.Lasers`, `GameSim.Blast`. Guards react to a blast (`Guards.OnBlast`). 33 tests: `GadgetTests`, `BlastAndLaserTests`, including a cautious bot that gets through the rig's corridor and a runner who doesn't.
- **23 Dec, P5.** The wing's second half: generator room off the lobby (generator, charge spot, two drums), kit by the start pad, terminal and two spots in the office, tracker spot in the vault, laser corridor west of the vault with the safe at its end, combination slip in the closet. Drawing in `GearView` (terminal, safe with turning dial, spots, drums, beams), scorch and view jolt, HUD panels (`HudRenderer.Screens`), six sounds. `--hud-demo terminal|safe|inventory`. Beams respaced to 1.2 m after the bot showed 0.9 m left no room to stand up between a low and a high one.

## Feedback

## Play-test sheet

Launch: `.\dev.ps1 run -- --bay devices` (add `--guards 0` to try things in peace). Walk over the four items by the start pad first. Hold **I** to see what you carry.

| Try | Judge |
|---|---|
| Office terminal: hold E, then W/S and E. Try each line. | Can you read it at this resolution? Is leaving with Space natural? Does the one-line camera report do, or do you want the picture? |
| Copy files at the terminal (hold E on the last line), with the guard about. | Is eight seconds tense or dull? |
| Plant the copier and the bug by the terminal, the tracker in the vault. | Can you find the blinking marks? Is 1.5 s to plant right? Being seen should give you away at once: fair? |
| Charge on the generator (six-second fuse). Stand back. | Does the blast feel big enough: sound, flash, jolt? Do the drums chain? Everything electric should die, with a message that it was needed. |
| Shoot a drum from the lobby. | Same. |
| Laser corridor beyond the vault: step over (walk, Shift), duck under, time the moving one, time the pair. | Can you see every beam, day and night? Is it fun the third time? Is stepping over at a walk clear without being told? |
| Run through the beams. | Alarm, no damage. |
| The safe at the end: hold E, move the mouse slowly, stop on the fuller click, three times. | Tense or fiddly? Can you hear the click against the ticks? About ten seconds? |
| Find the combination slip in the closet, then use the safe. | Opens at once. |
| Switch the laser grid off at the terminal. | The quiet way round the corridor. |

## Result

Built unattended in one sitting. 728 tests. Seen as stills: the terminal panel, the safe dial, the inventory panel, the corridor's beams, the generator room. **Not seen:** anything moving (the dial turning, beams sweeping and flickering, an explosion's flash, scorch and jolt, planted gadgets blinking). **Not heard:** all six new sounds. Not measured: the frame cost of an explosion (the outline asked for it; it needs a live run).
