# R10: Engine proof

*Outlined 22 Dec 2026 · Started 23 Dec 2026 · Milestone M5, sign-off · Unattended until P4, which is Gavin's · Status: Building*

The outline was checked against the code, the handover and Gavin's play of R5 to R9 on 23 Dec 2026. What changed is under "Settled questions".

## Goal

Everything built so far, working together on one rig, at full speed. **Gavin signs off the feel, and the engine stage ends.**

At the end Gavin can start `--bay all`, land at the foot of the rig, and work his way to the helipad by whatever mix of sneaking and shooting he likes, with every guard, door, device and weapon in play at once.

## Settled questions

Unattended, so each is a default Gavin can overrule (D-119).

| Question | Answer | By |
|---|---|---|
| Is R10 clear to start? | Yes. KICKOFF asked that Gavin had played R7 to R9; he has played R5 to R9 and said "ok for now". Their leftovers were already in the backlog, so their files are marked Closed without a separate pass. | Gavin's sign-off; Claude |
| The rig has no boat landing. | Build one: a low open stage in the notch south of the stairwell, with a door into the foot of the stairs by the pump room. It is level content, not an engine feature, and it makes the pump room and the stairs part of the way in. | Claude |
| There is no mission system. What is "an infiltration"? | A route with things to do on it, not objectives: land, come up through the block, cross the drill hall to the wing, take the ledger from the safe and the files from the terminal, put a charge on the generator, cross the block again, cross the deck, stand on the helipad. Nothing checks it but the bot and Gavin. Objectives are M7. | Claude |
| Who is on the rig in the `all` bay? | The garrison of eleven, the two wing guards with their cards, and the six in the barracks. The kit is found on the way, not laid out at the start. You carry everything (D-115). | Claude |
| What does "the bot clears the rig" mean? | A test bot walks the whole route with plain commands. **Loud:** it fights whoever it sees; the good bot must finish on Agent and Secret Agent in most seeds. **Quiet:** crouched, silenced, by the dark way; it must reach the helipad with the alarm never raised in at least some seeds, by day and by night. The numbers are set once measured and written here. | Claude |
| What is the speed target, and on what? | 60 frames a second in the worst view of the `all` bay, measured on Gavin's PC by a new `--bench` run that writes a file; the budget is 5,000 silhouette and 20,000 flat triangles a frame (ENGINE §4). A laptop's built-in graphics can't be measured from here: said so, not claimed. The sim: no allocation in a steady step, and a full step well under 1 ms. | Claude |
| How long is the soak? | 30 minutes of sim time (108,000 steps) in the `all` bay with the bot wandering: no exception, no guard wanting to move and stuck for 4 s, memory flat. | Claude |
| Are new features allowed? | No. Tooling that lets the engine be seen or measured (`--bench`, a scripted walk for pictures) is not a feature. | Outline |

## In scope

The `all` bay and its landing; a full code review and the worst of what it finds; performance, measured; the backlog's engine notes, each fixed or kept with a reason; levels as JSON with a test that they match the builder; a bot that clears the rig; Gavin's sign-off.

## Out of scope

New features. Objectives, results, menus, story. If something is missing, it goes in the backlog with a reason.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Sceptic's review | The whole codebase read as a stranger would: `CLAUDE.md` rules kept? Files too big, systems tangled, numbers unnamed, per-frame allocation, tests that prove nothing? Findings listed and ranked in the progress log; the worst fixed, each bug with a test that fails without the fix; the rest in the backlog. The three files past 500 lines split. | |
| P1 | Everything at once | `--bay all`: the landing, the full garrison and the wing together, by day and by night. A bot walks landing to helipad loud and quiet and does every job on the way. Stills of the landing, the route's main views, day and night. | |
| P2 | Speed | `--bench` measures frame time, triangles and draw calls from the worst spots and writes `artifacts/bench.txt`; 60 fps held and the budget met, or what breaks it fixed. A test proves a steady sim step allocates nothing. The 30-minute soak passes. | |
| P3 | Clean-up | Every engine note in the backlog fixed, or kept with a reason beside it. Shader warnings fail the build. `level.json` written from the builder, loaded back, and a test proves the two are the same level (R11 needs it). | |
| P4 | Sign-off | **Attended.** Gavin plays `--bay all` quiet and loud from the sheet below. His notes are fixed here. | |

## Watch for

- This round exists to say no. If fighting or sneaking isn't fun yet, that is the finding, and it gets fixed before R11.
- A review that only tidies proves nothing. Rank by what would hurt a mission built on top, and fix from the top.
- The bot proves a route can be done, not that it is fair or fun. Don't tune the rig until the bot passes; if it can't pass, find out why.
- Putting the garrison and the wing together may break what each bay proved alone (a patrol walking into the camera's view, an alarm wave through a locked door). The old bays must still pass their own tests.
- Splitting big files is churn in the middle of a proof: move code, change nothing, and run everything after each split.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file
- [ ] **Gavin has signed off the feel**

## Progress log

**Start, 23 Dec 2026.** Baseline before any change: 0 warnings, 793 tests pass, smoke run green and its picture looked at (the corridor from the start pad). Working tree clean at `b4e0849`. Outline corrected as above; R5 to R9 marked Closed.

## Feedback

## Play-test sheet

One page: play it quiet, play it loud, then say what you would be embarrassed to show a friend. Written in P4.

## Result
