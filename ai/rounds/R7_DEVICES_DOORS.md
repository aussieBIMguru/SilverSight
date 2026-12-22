# R7: Doors, keys and watching eyes

*Outlined 22 Dec 2026 · Milestone M5, part 1 of 3 · Unattended · Status: Building (started 23 Dec 2026)*

Started straight after R6, with R5 and R6 not yet played, on Gavin's instruction (D-99).

**Checked against the code first** (23 Dec 2026), and the outline corrected:
- The alarm button already exists as a wall button a guard can press and a bullet can break (R5, R6). It stays one; "alarm box" is the same thing.
- The `hud` bay's wall buttons stay as instant buttons. They share Use and the one prompt with devices, which is what matters to the player; turning them into `DeviceDef` rows would change nothing on screen. Left as is, noted in the backlog.
- Spotlights are R3's moving lights with a flag (`MovingLightDef.Spotlight`), not a new kind of device.
- Guards pass locked doors freely: they carry what they need. "Guards open doors they have the right to" would need each guard's clearance; backlog.
- A link is plain data with stable ids, as the outline asks: a reader names its door by a point on the doorway; a breaker names devices and lights by id.

**Numbers, all first guesses** (`Sim/Gear/Devices.cs`): card 0.35 s; key 1 s; decoder 6 s, a beep every 0.8 s heard 6 m off; breaker 0.6 s; cut a wire 1.5 s; jam 0.8 s from up to 6 m, lasting 30 s; a camera raises the alarm after 0.9 s of seeing all of you, sees 14 m and half that in the dark, and forgets at half the rate it noticed; a guard who sees a trace checks it half the time.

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
