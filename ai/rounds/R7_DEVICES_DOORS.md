# R7: Doors, keys and watching eyes

*Outlined 22 Dec 2026 · Milestone M5, part 1 of 3 · Unattended · Status: Outlined*

**This is an outline, written before the rounds ahead of it were built.** Start by checking it against the code, the handover and Gavin's latest feedback. Correct it, fill in the numbers, then build.

## Goal

Find a keycard, open what it opens, and get past cameras, microphones and spotlights by at least two different ways each.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which devices, and how do they behave? | The table and rules in ENGINE §8 | Gavin and Claude (D-37, D-38) |
| Doors with windows, and glass? | In: see through, shoot through, breaks | Gavin (R3 play-test) |
| How do you use things? | Hold Use, in real time; the world never pauses | Claude, default |

## In scope

The device system itself; key items, cards, readers and the decoder; locked and one-way doors; vision panels and breaking glass; cameras and the jammer; microphones; spotlights and breaker boxes; the alarm button and box as real devices; how guards notice what you did. Bay `devices`, first half.

## Out of scope

Terminals, safes, planted items, charges, laser grid (R8).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The device shape | State, need, use time, noise, links, as data in `LevelDef`. Hold to use, with one prompt and a progress bar. The wall buttons of the `hud` bay become devices. A link works between any two devices. Tests. | |
| P1 | Glass and doors | Glass that blends, takes a bullet, breaks and stops blocking sight. A door with a vision panel guards can see through. Locked, one-way and blast doors. | |
| P2 | Keys and cards | Metal keys; blue, amber and red cards, where a higher one opens lower readers; readers; the decoder, slower and beeping; a shot reader jams its door. Guards carry cards and drop them. | |
| P3 | Watching eyes | Cameras that sweep, show a light and raise the alarm after a short sighting; jam, shoot, or cut the power. Microphones that hear with the guards' hearing. Spotlights tied to R3's moving lights: shoot the lamp or cut the power. | |
| P4 | Guards notice | Open doors, dead cameras and dark spotlights draw a guard to check. Tests: each trace is noticed, and quiet methods leave less. | |
| P5 | Wrap-up | The bay, pictures, documents, play-test sheet. | |

## Watch for

- **Nothing can lock you out.** Every key can be reached before its door, and a test proves it for the whole rig.
- One prompt on screen at a time, and it says what will happen.
- Links are drawn by the designer later (R11), so keep them as plain data with stable ids.
- Glass blends, so it must be drawn after everything solid and still take fog and light.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

## Feedback

## Play-test sheet

Must cover: is it always clear what you can use; do cameras feel fair; did you find two ways past each thing.

## Result
