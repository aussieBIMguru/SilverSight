# R7: Doors, keys and watching eyes

*Outlined 22 Dec 2026 · Milestone M5, part 1 of 3 · Unattended · Status: Closed 23 Dec 2026 (played; fixes done; "ok for now"; see `SIGNOFF_R5_R9.md`)*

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
| P0 | The device shape | State, need, use time, noise, links, as data in `LevelDef`. Hold to use, with one prompt and a progress bar. The wall buttons of the `hud` bay become devices. A link works between any two devices. Tests. | Done, except the buttons, which stay buttons (see the top of this file) |
| P1 | Glass and doors | Glass that blends, takes a bullet, breaks and stops blocking sight. A door with a vision panel guards can see through. Locked, one-way and blast doors. | Done |
| P2 | Keys and cards | Metal keys; blue, amber and red cards, where a higher one opens lower readers; readers; the decoder, slower and beeping; a shot reader jams its door. Guards carry cards and drop them. | Done |
| P3 | Watching eyes | Cameras that sweep, show a light and raise the alarm after a short sighting; jam, shoot, or cut the power. Microphones that hear with the guards' hearing. Spotlights tied to R3's moving lights: shoot the lamp or cut the power. | Done |
| P4 | Guards notice | Open doors, dead cameras and dark spotlights draw a guard to check. Tests: each trace is noticed, and quiet methods leave less. | Done for cameras, spotlights, readers and glass. **Not open doors** (backlog) |
| P5 | Wrap-up | The bay, pictures, documents, play-test sheet. | Done |

## Watch for

- **Nothing can lock you out.** Every key can be reached before its door, and a test proves it for the whole rig.
- One prompt on screen at a time, and it says what will happen.
- Links are drawn by the designer later (R11), so keep them as plain data with stable ids.
- Glass blends, so it must be drawn after everything solid and still take fog and light.

## Done when

- [x] Every phase is done (with the two exceptions noted in the table)
- [x] 0 warnings, all tests pass (680)
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

## Progress log

**23 Dec 2026, P0 to P4:** the sim.
- **Doors** (`DoorDef`): `Locked` (Use says "Locked" until a reader, lock or switch frees it), `OneWay` (opens for you only from its room A side), `Window` (a vision panel at head height). Lock state lives in `LevelState.DoorLocked`.
- **Rays know about glass** (`LevelQueries`): a line of sight passes through a pane and through a door's panel; a bullet passes through the panel but stops at a pane and breaks it, after which it is gone for rays, bodies and the eye (`LevelState.PropGone`). `LevelBuilder.Glass` makes a pane.
- **`Sim/Gear/Devices`**: what you carry (best card, keys, decoder, jammer) and every device's state. Walk over an item to take it. Look at a device within reach and the prompt says what Use will do; hold Use and the job runs in real time. A reader being decoded keeps its progress if you let go; short jobs start again.
- **Readers and locks:** a card of the reader's level or higher, 0.35 s; the decoder on any reader, 6 s, beeping, and a guard within 6 m hears it; a metal key in its own lock, 1 s. A reader that is shot jams its door shut for good. A guard who goes down leaves the card he carried.
- **Cameras** (`Devices.Watch`): sweep on the sim clock; see with one ray a step like a guard; 0.9 s of all of you raises the alarm, from where you stand, and tells the waves where to run; half the range in the dark; forget a glimpse. Jam with the jammer from up to 6 m for 30 s, shoot it, or cut its power.
- **Microphones** hear by the same sound routes as guards and send the nearest free guard to where the noise was, then keep quiet for 8 s. Go quietly, or cut the wire.
- **Spotlights** are moving lights flagged `Spotlight`: in the beam, every guard who can see you has spotted you. Shoot the lamp, or cut the power.
- **Breaker boxes** switch whatever they name; what was shot, or cut by hand, stays as it is.
- **Traces** (`Guards.Traces`): a shot camera, reader or lamp, broken glass, and anything a breaker has put out are remembered (16 at most). A calm guard who comes within 12 m and sight of one decides once, half the time, to go and look; if it was shot he searches properly. The jammer, a card and the decoder leave nothing.
- Tests: `DeviceTests` (16), `WatchingEyesTests` (12).
- **Found by test:** nothing in the sim; several of my own test set-ups (a camera that could see over a screen I thought hid the player; a guard within earshot of a run I thought was out of it).

**23 Dec 2026, P5:** the bay, what you see and hear, and the wrap-up.
- **The secure wing** (`Levels/HalcyonRig.Wing.cs`), south of the drill hall: a lobby under a sweeping camera; an office behind a blue door with a vision panel, with a microphone, the decoder, the closet's key, and the amber card behind a glass screen you can walk round or shoot; a dark vault behind an amber door with a spotlight turning over the red card; a locked closet with the breaker for the camera and the spotlight; a back door out of the office with no handle on the lobby side; an alarm button. `--bay devices` adds two guards, one walking office to lobby with a blue card on him and one in the vault with an amber.
- **`LockCheck`** walks a level from a pad with empty pockets, picking up and unlocking as it goes, and lists any room or item it can't reach. It passes for the rig from three pads, and a test feeds it a card left behind its own door.
- **On screen:** devices are a box or two in a telling colour (a reader in its card's colour, turning green once used; a camera whose lamp goes green, amber, red, and blinks blue when jammed); items turn slowly a hand's breadth off the floor; glass is a faint sheen added over what is behind it; a windowed door has a real hole. The prompt sits just below the middle of the view with a bar while a job runs.
- **Sound:** four new (33 now): a pip for the decoder and for a device working, a low buzz for "no", a pick-up, and breaking glass.
- Tests: `WingTests` (10): nothing locks you out; the lobby camera sees someone in the lobby, and doesn't when jammed, shot or unpowered, with 0, 1 and 2 traces left; the wing's guard walks through the locked door and it is still locked to you; the vault's spotlight catches you and the breaker puts it out.
- **Pictures looked at:** the lobby's east wall with the closet door, its brass lock and the camera's green lamp; the office with its guard, the glass screen and the amber card behind it, the windowed door and the blast door; the HUD demo with "Decode lock" and its bar.
- **Not seen:** anything being used, a camera sweeping or changing colour, glass breaking, a guard going to check a trace. **Not heard:** the four new sounds.
- ENGINE 0.10 (§8 as built). D-102, D-103. Backlog and handover brought up to date.
- 680 tests pass (the four new sounds each get the standing per-sound checks).

## Feedback

## Play-test sheet

### Opening it

`dotnet run --project src/SilverSight -- --bay devices` (add `--night` if you like; the vault is dark either way). You start in the drill hall, facing the wing's outer door. Guards shoot. **Hold E** on anything with a prompt.

A plan of it: the **lobby** is straight ahead (camera on the far wall; alarm button, key lock and closet door on the left; blue reader on the right). The **office** is through the blue door on the right. The **vault** is through the amber door at the far side of the office.

### The three questions

1. **Is it always clear what you can use, and what it will do?**
2. **Do the cameras feel fair?** Could you tell where it was looking and how close you were to being seen?
3. **Did you find two ways past each thing?**

### What there is to try

| Thing | Ways past it | Setting (`Sim/Gear/Devices.cs` unless said) |
|---|---|---|
| **The lobby camera** | Take the jammer by the door and hold E on the camera (silent, 30 s). Shoot it (loud; a guard may come). Open the closet and throw the breaker. Or time its sweep. | `CameraSeconds`, `JamSeconds`, `JammerReachMetres`; the camera's sweep and range in `HalcyonRig.Wing.cs` |
| **The blue door** | The blue card on the lobby floor. Knock out the patrolling guard and take his. Slip through behind him. Later, the decoder. | `CardSeconds` |
| **The office microphone** | Walk slowly or crouch. Or stand under it and hold E to cut the wire. | `MicrophoneQuietSeconds`, `CutWireSeconds`; footstep reach in `GuardTuning` |
| **The glass screen** | Walk round its west end. Or shoot it. | |
| **The amber door** | The amber card behind the screen. The decoder (6 s, beeping). The vault guard has one too, but he is on the other side. | `DecoderSeconds`, `BeepMetres` |
| **The vault spotlight** | Time it. Shoot the lamp. Throw the breaker in the closet (needs the key from the office). | `CaughtStrength` |
| **The closet** | The key in the office. | `KeySeconds` |
| **The back door** | From the office side only. | |
| **The alarm button** | A guard who finds trouble runs to it. Shoot it first, or press E on it once it rings. | |

Also: shoot a reader and see the door jam; watch through a door's vision panel, and have a guard see you through one; leave a dead camera and wait to see if the patrol notices.

### What Claude could not check

Everything in motion and everything heard, as before. Every rule above is held by a test; none has been watched.

## Result

**Built 23 Dec 2026, not yet played.** R8 starts next without waiting (D-99).

Doors can be locked, one-way and windowed. Glass lets sight through, stops you, and breaks. You carry cards, keys, a decoder and a jammer, and use readers, locks, cameras, microphones and breaker boxes by holding Use, with one prompt that says what will happen. Cameras, microphones and spotlights each have at least two ways past, and the loud ways leave traces that guards may check. A new wing on the rig shows all of it, and a check proves nothing in it can lock you out. 676 tests.

**Not done from the outline:** the `hud` bay's buttons were left as buttons; an open door is not yet a trace; guards don't need clearance for a locked door.
