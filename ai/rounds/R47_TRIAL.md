# R47: TRIAL

*Written 28 Dec 2026 · Milestone M16, Act Two mission 6 ◆ · Unattended · Status: Closed · After R46*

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
| P2 | Dressing, easter eggs, Pemberton's look, theme, voices, the desk | Stills looked at | Done |
| P3 | Two hostile reviews by agents that didn't build it; balance; write-up | Findings dealt with | Done |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [ ] A bot finishes on every clearance (each part does; never the whole in one go)
- [x] Failing each trial resets it on Agent and Secret Agent, and ends the mission on Covert Agent
- [x] Hurting Pemberton ends the mission on every clearance
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0, the rules.** `CourseDef` and its stations (range, beams, a man who watches), `GameSim.Course.cs`; painted boards the sim swings about their feet, with their own ray test (`GameSim.Boards.cs`, `PropDef.Swung`); a guard who only tells (`GuardDef.Watcher`); the rescue (`CourseRescueDef`): beams that let the player by and put men down, boards that keep coming up; guns worked by looking through one-way glass (`GunneryDef`, `PropDef.OneWay`).
- **P1, the place.** `Trial*.cs`: eleven rooms in a ring, so that the last test is back beside the start. Tests: each trial passed, failed and begun again at each clearance; Pemberton and Quill hurt; the clock run out; both buttons; the Pemberton room done with what is on the tray.
- **Found by the bots:** switching the guns on also woke a captor who is only there on a harder clearance, and he stood there unseen (fixed, with a test). The red button was in the grid, where the men saw you before you got to it; it is outside the door now. The parlour couldn't be crossed fairly: it has an aisle of bookcases, a long dresser and a folding screen now.
- **Bots, rescue only:** saved 12 times in 12 at each clearance (average on Agent, good on Secret, near-perfect on Covert).
- **P2, dressing.** Eleven clocks, the coats, the board of times, the X-ray, the wedding, lost property, a spare plywood man; lit signs over both buttons and by the camera; Pemberton's coat scorched and patched. Theme `trial` (118 bpm, a music box). Quill's lines voiced.
- **P3, two hostile reviews** by agents who didn't build it (28 Dec 2026), 26 findings; `TrialReviewTests` holds the ones that can be tested.
  - *Faults, all eleven fixed:* shut in beyond Pemberton's door after failing in it; a captor's stray round blamed on the player (guards' rounds now spare the two of them, D-367); a blow at Quill or Pemberton cost nothing; the player could be killed after winning; Quill's last words cut off on Covert and at the end; the wrong objective failed; the camera's catch put down to Pemberton; two seconds free of the beams after failing; the last board left standing; the camera could be shot out.
  - *Look and feel, nearly all done:* the red button explained too late; the green one invisible (sign, prompt, more light); notices and pictures cropped or unreadable; "RADIO:" for a man Eaglet knows; Pemberton too like Quill; targets small and dim; the first target up before Quill had finished; nothing made of the board of times; the way out of the hall. Their best idea is in: **Pemberton waves** when he sees you, and again when he is freed.
  - *Not done:* the bookcase inside the parlour's door still fills the view. A gap in it would let Pemberton see whoever came in, so it has a notice instead.

## Feedback

- Gavin, after playing it: "ok that mission was friggin hilarious, loved it". Passed. He gave no word on single parts: the clock, the targets, Covert, the theme or the voices.

## Result

Built 28 Dec 2026, unattended, and ready for Gavin to play: `--bay trial`, or the desk. To begin at the rescue: `--bay trial --worked range,beams,parlour,last`.

Bots doing the rescue alone get through 12, 11 and 11 times in 12 (average on Agent, good on Secret, near-perfect on Covert), mostly in 50 to 65 s of the 120, 100 and 85 they have. No bot plays the mission from start to finish in one go: each test and the rescue are proved apart.

**Not seen on screen:** anything moving; the beams putting a man down; the wave; Quill's closing lines. **Not heard by Claude:** the theme and the voices.