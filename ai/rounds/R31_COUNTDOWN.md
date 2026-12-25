# R31: COUNTDOWN

*Started 25 Dec 2026 · Milestone M11 (mission 16 ◆) · Unattended · Status: Building*

## Goal

Build COUNTDOWN, Gavin's own last mission: down the silo round the missile against the clock, Varrick in the blast pit, and out by the flame trench to the boat. A base level, playable by `--bay countdown`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section COUNTDOWN, with the rules for all four builds at its foot. The map is `proposals/countdown_option_a_down.png`. In short:

| Question | Answer | By |
|---|---|---|
| Layout | Down the silo: control room, three gantries each with a launch terminal, the blast pit, the flame trench to the sea | Gavin |
| The clock | Each terminal buys time: a short clock to the first, each one worked adds the time to the next, the third stops the count. Out of time: the missile goes, the mission fails, and the screen says why | Gavin |
| First guesses | Agent 4:00 and +3:00 a terminal; Secret Agent 3:00 and +2:30; Covert Agent 2:30 and +2:00 | Claude |
| Varrick | Behind armoured glass with a microphone, never quiet; his last guards fight. Four junction boxes round the pit work his shutters: break them and the booth opens. Then the telephone, and the floor goes, and he with it | Gavin |
| The escape | The flame trench to the boat as the roof comes in. Covert Agent: 90 s on a second clock. Agent and Secret: no clock | Gavin |
| Ellery alive | Her code adds two minutes, once, said on the radio near the start: "Come home." | Gavin |
| Corvane spared | The blast door across the west service stair stands open, with a hat on a hook beside it | Gavin |
| The wipe (Secret) | 20 s at a terminal in the computer hall off the control room, while the clock runs | Gavin |

Objectives: Agent: stop the launch; beat Varrick. Secret adds: wipe the launch computers. Covert adds: escape before the lair blows.

Story (`STORY.md`, mission 16): beaten, Varrick is on the telephone begging somebody for more time; the line goes dead; he looks more frightened of that than of you. Evidence: the number he dialled. The symbol is on the telephone. Both gifts must work without the earlier missions having been played: take them as two switches on the mission (off by default; a launch argument or a test turns them on) and say in "what the merge must wire" how the saved choices should set them.

## In scope

The level, its people and mission; a clock that fails the mission and is added to; the shutters; the floor going; the second clock; the two gifts as switches; its theme, radio and Varrick's lines, textures; tests; stills.

## Out of scope

The desk's row, the story folder's page, the ending's scenes, reading the saved choices: the merge. LAIR.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The place: the silo and the missile, one way down, walked end to end | A walker goes from the lift to the boat; a test shows no gantry can be skipped | |
| P1 | The clock: start, add at each terminal, stop at the third, fail when it runs out | Tests at each clearance; the count is on screen | |
| P2 | Varrick: the booth, the shutters, his lines, the telephone, the floor | Breaking four boxes opens it; the staged end plays | |
| P3 | The escape, Covert's clock, the gifts, the wipe, people and parties | A scripted player finishes it on all three, with and without each gift | |
| P4 | The look: textures, light, theme, five stills | Each still reads as a missile silo under a volcano | |

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [ ] Five stills looked at; what was not seen is listed
- [ ] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## Progress log

## Feedback

## Result
