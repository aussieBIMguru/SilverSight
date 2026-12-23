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

### P0: the review's findings (23 Dec 2026)

Four fresh readers took a slice each (world and player; guards and bodies; weapons, devices and the sim core; drawing, sound and the host). They read; they ran nothing. Each finding is checked against the code before it is fixed, and marked here: **fixed** (with its test), **backlog**, or **not so** (with why). Unmarked means not yet looked at.

No reader found a determinism break, a wall clock, an unseeded random, or shared static state. Layering holds. GPU objects are disposed on every path looked at.

**A. Would hurt a mission first**

| # | Where | What |
|---|---|---|
| A1 | `Devices.Step` | A device with nothing to do still swallows Use: an "UNLOCKED" reader stops Use reaching its own door; a camera within 6 m with no jammer carried blocks every door and button ahead. |
| A2 | `Devices.OnBulletHit` / `OnBlast` | Two ways to break a device that disagree. A bullet breaks plant spots, safes and generators (a shot plant spot can never be planted; a shot safe loses its item for good), raises no "needed thing destroyed", and doesn't cut a generator's links. |
| A3 | `Guards` (curious) | A wary guard who goes curious never leaves it: the way out asks for notice under 0.14 and a wary guard's never drains below 0.15. |
| A4 | `Guards` (responders) | A guard who dies while responding still counts as responding. Kill the three who come to a shot and nobody ever answers a shot or shout again. |
| A5 | `Guards` (dropped gun) | Take a held-up guard's gun and he decides about it afresh every step: turns on the spot for ever, never spots you, never gives up. |
| A6 | `Guards` (grenade) | Running from a grenade replaces his path; "path done" then counts as arrived, so he raises the alarm, picks up a gun or checks a body from metres away. |
| A7 | `Level.RayCast` / `HasLineOfSight` | A ray that leaves the level (over a rail, above an open-sky wall, from no room, past 64 rooms) reads as "nothing in the way". Sight fails open: the costly direction for a stealth game. |
| A8 | `GameHost.RestartBay` | Sound and HUD keep the old sim's state across a restart: die with the alarm on and the bell rings for ever in the new bay. |
| A9 | `GameSim.Step` (screens) | A button held while leaving a terminal or safe reads as a fresh press: knocked out of a copy by a hit, the gun fires; with Use held you sit straight back down. |
| A10 | `Devices.Step` | A job done with Use still held is done again: a breaker flips every 0.6 s, a collected copier is replanted. |
| A11 | `GameSim.Blast` | Devices, glass and fuel drums are reached by distance alone: a charge destroys a needed terminal, or sets off a drum, through a solid wall. |

**B. Real, smaller**

| # | Where | What |
|---|---|---|
| B1 | `GameSim.RayHitsPlayer` | A guard pressed against you fires from inside your cylinder and can't hit your body. |
| B2 | `PlayerBody.Nudge` | Pushes the player with no collision: against a wall with a figure overlapping, out of the level, and then frozen. Not confirmed. |
| B3 | `SoundPaths` | Buffers capped at 256 rooms but indexed by room unchecked: an exception in a big level. |
| B4 | `BodyCollider` | Centre exactly on a prop's face normalises a zero vector: the position becomes NaN for good. |
| B5 | `Doors` | A `StartsOpen` door starts closing on the first step. |
| B6 | `LightSampler`, `MovingLights` | Light rays treat glass as solid, and a broken pane still casts its shadow. |
| B7 | `Guards` (officer) | An officer whose nearest alarm button can't be reached spots you afresh every step and never fires. |
| B8 | `Guards.Move` | On the step he reaches a path point his speed is set to nothing: a stutter at every doorway and crate corner. Not seen. |
| B9 | `Guards.RaiseOthers` | "The nearest few" are taken in level order, not by distance. |
| B10 | `Guards` (alarm) | After raising the alarm he searches round the button, not where the trouble was. |
| B11 | `GamePresenter` (tracers) | A tracer is drawn to "the next bullet hit", which may be a guard's; guards' tracers are a fixed 14 m and drawn through walls. |
| B12 | `GameHost` (death) | Restart counts the mouse button held, not pressed: die firing and the bay restarts at once. No pad button restarts. |
| B13 | `Devices` (terminal) | Copy progress and the hold to sit down share one number: get up mid-copy and it is wiped. |
| B14 | `GameSim.Thrown` | A knife or grenade thrown while pressed to a wall can start outside the level. |
| B15 | `GameSim.FireShot` | At the spread cap a shot is tighter than the cap by one shot's bloom. |
| B16 | Bit masks | Spotlights shot out, and bodies seen, are 64-bit masks by index: wrong past 64. |
| B17 | `Level` | A portal's sill and head are not checked against its rooms; only the builder gets them right. Matters once JSON or the designer writes portals. |
| B18 | `Routes.Plan` | Returns false with a truncated path past 96 points; props past 16 ignored silently. |
| B19 | `GunById`, Hurt button | Guards' guns looked up among the core four only; dying at a Hurt button raises no death event. |

**C. Cost per frame or step**

| # | Where | What |
|---|---|---|
| C1 | `GearView`, `LevelView`, `FigureView` | Light sampled by rays every redraw for every device, drum, button, thrown thing and loose gun, all of which stand still. |
| C2 | `FigureView` | About twenty draw calls a figure: likely the largest CPU cost with a garrison in view. Measure in P2. |
| C3 | `LevelView` | Each broken lamp re-bakes its rooms at once; three lamps in one blast bake the same rooms three times. |
| C4 | `HudRenderer` | Each dial is about a thousand one-pixel sprites a frame. |
| C5 | Small allocations | `foreach` over interface lists in `LevelView`, `GearView`, `Poses.Find`; a delegate a step in `CommandReader`; strings per shot in `Sounds`; prompt strings built every step in `Devices`. |

**D. Rules and tests**

| # | What |
|---|---|
| D1 | Past 500 lines: `Devices.cs` 675, `Guards.Alert.cs` 684, `GameHost.cs` 655, `LevelDef.cs` 565, `Guards.React.cs` 550, `PlayerWeapons.cs` 535, `GameSim.cs` 527. |
| D2 | Bare feel numbers in logic: a list in each slice (guards' fight and alert timings most of all; `GearView` sizes; sound volumes). |
| D3 | Game decisions in the exe where no test or bot sees them: who is on the rig per bay, which bays give armour, the restart rule. |
| D4 | Tests that can't fail or promise more than they check: "every state has a way back" starts every guard cold; the guards' no-allocation test uses only dummies; the glass test proves only a head shot; two assertions that can't fail. `RoutePlanner` has no test of its own. Nothing drives the presenter's or the sound director's event handling. |
| D5 | Warnings are errors only through `dev.ps1`, not plain `dotnet build`; shader warnings pass. |

## Feedback

## Play-test sheet

One page: play it quiet, play it loud, then say what you would be embarrassed to show a friend. Written in P4.

## Result
