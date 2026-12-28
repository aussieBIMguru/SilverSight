# R47: TRIAL

*Written 28 Dec 2026 · Milestone M16, Act Two mission 6 ◆ · Unattended · Status: Building · After R46*

## Goal

`--bay trial` is playable: three of Quill's trials, then a rescue. Short and light-hearted.

## Gavin's brief (28 Dec 2026) ◆

Quill has been translating Meridian papers on the move since SIEGE and RAID. We are proving to him that he is in safe hands, and that Eaglet is every bit as reliable as Sparrow, so that he comes back to the agency.

| # | Trial | Rule | What Quill says (Gavin's sense, to be made more Quill's own) |
|---|---|---|---|
| 1 | **Gunplay** | Target dummies come up and go down again, and fall when shot in the head. Down 10, 11 or 12, or it starts again | Begins: a bit of target practice, eyes on the prize. Failed: butterfingers, or trigger fingers? Passed: so you can aim that thing. Next! |
| 2 | **Agility** | A laser grid. Break one beam and it is back to the start | Begins: Sparrow was heavy on the trigger and light on the feet, and you must be both. Broken: unacceptable, and this time mean it. Passed: not one broken |
| 3 | **Gadgets** | Past Pemberton and a camera with the Clockwork Cricket and a jammer | Seen: Pemberton assures me he saw you, so on his word, again. Passed: gadgets come naturally to the Eaglet as well as the Sparrow; many more where those came from |
| 4 | **Save me!** | On the way to the last, unspecified task the Meridian take Quill and Pemberton. Quill changes his mind about the task and decides that living matters more. Timed | Saved: you have proved yourself in the lab as well as the field. Back to the agency, and bring the fight to the Meridian |

- **Pemberton hurt or killed fails the mission at every clearance:** "Pemberton is mine to test with, not yours. I can't trust you, Eaglet. Sorry." Cut to failure. The objective: "Don't harm Pemberton. That's Quill's job."
- **Covert Agent is a single run without errors.** The lines for failing may differ.
- His rooms can hold easter eggs.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Pemberton | Seen, never heard: the one-armed man, patched and singed. Quill always reports what he says | Gavin, 28 Dec |
| Where is the rescue? | Back through the three trials the other way, lights down, the beams now ours to use, targets still popping up among real men | Gavin, 28 Dec |
| Clocks | Only the rescue is timed, and running out fails. Sparrow's time is on a board: a time to beat, not an objective | Gavin, 28 Dec |
| How is it run? | Unattended to the end | Gavin, 28 Dec |
| How does the rescue end? | "maybe we could save quill using drone guns that we activate and see through 1 way glass?": a green button behind Quill's one-way mirror wakes his own two guns, which fire on whoever you look at; then the door opens (D-363) | Gavin, 28 Dec |
| Reviewed? | "hostile review after too please" | Gavin, 28 Dec |

## Defaults unless Gavin says otherwise ◇

- **Place:** the shelter tunnels behind Quill's den in SUBWAY. A line on through three rooms to a door marked with a question mark, and back.
- **Targets:** 14 are shown a round on every clearance, needing 10, 11 or 12. Only the head counts. Boards painted by Quill. Magazines are free.
- **The grid:** break a beam and it goes dark; walk back to the mat and it lights again. Nothing in it hurts, and no beam is at foot level (D-323).
- **Gadgets:** the Cricket and the Blinker are on a tray by the door. Seen by Pemberton or by the camera, the exit shuts until you are back at the door.
- **Rescue clock:** 120, 100 and 85 s. First guesses. Bots take 50 to 65 s (it was 150, 120 and 100, which nobody could have run out of).
- **Covert:** one mistake in any trial ends the mission, with a line of its own.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The rules: stations that start, fail, reset and pass; pop-up targets; the grid's mat; Pemberton's eyes; the beams turned on the enemy | Each has a test | Done |
| P1 | The rooms and the way through, people, objectives, the rescue | A scripted player finishes on every clearance, and each way to fail is tested | Done |
| P2 | Dressing, easter eggs, Pemberton's look, theme, voices, the desk | Stills looked at | |
| P3 | Two hostile reviews by agents that didn't build it; balance; write-up | Findings dealt with | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] A bot finishes on every clearance
- [ ] Failing each trial resets it on Agent and Secret Agent, and ends the mission on Covert Agent
- [ ] Hurting Pemberton ends the mission on every clearance
- [ ] Every line has a clip that is found
- [ ] Seen on screen, or listed as not seen

## Progress log

- **P0, the rules.** `CourseDef` and its stations (range, beams, a man who watches), `GameSim.Course.cs`; painted boards the sim swings about their feet, with their own ray test (`GameSim.Boards.cs`, `PropDef.Swung`); a guard who only tells (`GuardDef.Watcher`); the rescue (`CourseRescueDef`): beams that let the player by and put men down, boards that keep coming up; guns worked by looking through one-way glass (`GunneryDef`, `PropDef.OneWay`).
- **P1, the place.** `Trial*.cs`: eleven rooms in a ring, so that the last test is back beside the start. Tests: each trial passed, failed and begun again at each clearance; Pemberton and Quill hurt; the clock run out; both buttons; the Pemberton room done with what is on the tray.
- **Found by the bots:** switching the guns on also woke a captor who is only there on a harder clearance, and he stood there unseen (fixed, with a test). The red button was in the grid, where the men saw you before you got to it; it is outside the door now. The parlour couldn't be crossed fairly: it has an aisle of bookcases, a long dresser and a folding screen now.
- **Bots, rescue only:** saved 12 times in 12 at each clearance (average on Agent, good on Secret, near-perfect on Covert).

## Feedback

## Result
