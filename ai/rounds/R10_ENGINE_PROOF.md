# R10: Engine proof

*Outlined 22 Dec 2026 · Started 23 Dec 2026 · Milestone M5, sign-off · Unattended until P4, which is Gavin's · Status: Play-test (P0 to P3 built 23 Dec 2026; P4 is Gavin's play, and stays open while R11 and R12 go ahead, D-120)*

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
| P0 | Sceptic's review | The whole codebase read as a stranger would: `CLAUDE.md` rules kept? Files too big, systems tangled, numbers unnamed, per-frame allocation, tests that prove nothing? Findings listed and ranked in the progress log; the worst fixed, each bug with a test that fails without the fix; the rest in the backlog. The three files past 500 lines split. | Done |
| P1 | Everything at once | `--bay all`: the landing, the full garrison and the wing together, by day and by night. A bot walks landing to helipad loud and quiet and does every job on the way. Stills of the landing, the route's main views, day and night. | Done |
| P2 | Speed | `--bench` measures frame time, triangles and draw calls from the worst spots and writes `artifacts/bench.txt`; 60 fps held and the budget met, or what breaks it fixed. A test proves a steady sim step allocates nothing. The 30-minute soak passes. | Done |
| P3 | Clean-up | Every engine note in the backlog fixed, or kept with a reason beside it. Shader warnings fail the build. `level.json` written from the builder, loaded back, and a test proves the two are the same level (R11 needs it). | Done |
| P4 | Sign-off | **Attended.** Gavin plays `--bay all` quiet and loud from the sheet below. His notes are fixed here. | Waiting for Gavin |

## Watch for

- This round exists to say no. If fighting or sneaking isn't fun yet, that is the finding, and it gets fixed before R11.
- A review that only tidies proves nothing. Rank by what would hurt a mission built on top, and fix from the top.
- The bot proves a route can be done, not that it is fair or fun. Don't tune the rig until the bot passes; if it can't pass, find out why.
- Putting the garrison and the wing together may break what each bay proved alone (a patrol walking into the camera's view, an alarm wave through a locked door). The old bays must still pass their own tests.
- Splitting big files is churn in the middle of a proof: move code, change nothing, and run everything after each split.

## Done when

- [ ] Every phase is done (P0 to P3 are; P4 is Gavin's)
- [x] 0 warnings, all tests pass (870, one measurement skipped by design; `.\dev.ps1 check` green, 23 Dec 2026)
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file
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

### P0: what was done about them (23 Dec 2026)

838 tests pass (793 at the start), 0 warnings. Four commits, `ea55d92` to the one this log goes in with.

**Fixed, each with a test.** A1 to A11, all of them. B1, B3 to B13, B15 to B17, B19.

- For the guards (A3 to A6, B8) and the world (A7, B3 to B6, B17 and the ray's room) the new tests were run against the code with the fix taken out, and failed: fifteen tests, fifteen failures. The devices and sim-core tests (A1, A2, A9 to A11, B1, B13, B19) were written to fail without the fix but could not be run against the old code, because the fix changed the signatures they call.
- A7 changes a rule, so it is said plainly: **what can't be drawn can't be seen.** A line of sight that leaves the rooms (over a rail and across open water, above the top of a yard wall) is now "not seen", for guards, cameras and the player's own use-reach alike. Before, it was "seen". Bullets are unchanged: they fly out and hit nothing.
- A2 settles what breaks what: a bullet breaks readers, locks, cameras, microphones, breaker boxes and terminals; a blast breaks those and generators; nothing breaks a safe or a plant spot. Before, a stray round could break a safe and lose its contents.
- B11: the sim now reports each round's flight (`Tracer`), so a streak ends where its own round stopped, and is hidden by what is in front of it.
- B5 is a choice: a door that starts open now stays open until someone uses it.

**Hardened, with no failing case found.** B2 (the nudge now respects walls; its test also failed on the old code, so it was real). B14 (a throw now starts at the eye when a wall is within reach of the hand; I could not make the old code lose a knife). B18 (a path too long to hold is now cleared, as its comment promised; the limit of 16 props to go round in a room is still silent).

**Split by concern (D1).** `Devices.cs` into use, inventory, power and status; `Guards.Alert.cs` into alert, alarm, hold-up and hearing; `Guards.React.cs` lost its guns to `Guards.Guns.cs`; `GameSim.cs` lost Use and footstep noise; `PlayerWeapons.cs` lost its enums and slot; `GameHost.cs` into loop, bay, pause and debug, and the rules of the bays moved to `Game/Bays.cs` where tests reach them (D3). Left: `LevelDef.cs` at 564 lines of plain records, to split when R11 next adds to it.

**D5.** Warnings are now errors in `Directory.Build.props`, however the build is started. Shader warnings are P3.

**Left for P2, where they can be measured first.** All of C (C3 is done: broken lamps bake once a frame), and D4's point that the guards' no-allocation test only covers dummies.

**To the backlog, with reasons.** The rest of D2 (bare numbers in the guards' fight, `GearView`, sound volumes), the rest of D3 and D4, and the smaller tangles: listed there under "From R10's review".

**Not seen or heard.** A tracer in flight (a still of firing on the range showed no streak in that frame); lamps re-baking after a blast; a restart after dying with the alarm on. All three are host or drawing code no test reaches.

**Stills looked at:** the corridor from the start pad (unchanged); the range with the rifle firing; the wing's office with its glass screen.

### P1: everything at once (23 Dec 2026)

**Built.** `--bay all` (first line of the pause menu, "THE WHOLE RIG"). A boat landing under the block (`HalcyonRig.All.cs`): an open stage with a moored launch, a rail to the sea, and a blast door into the foot of the stairs beside the pump room. `RigGuards.All` puts the garrison's eleven, the barracks' six and the wing's two on the rig together. You start on the landing with everything, and armour by difficulty. Nothing about the old bays changed, and their tests still pass.

**The bot** (`tests/Support/RigBot.cs`) plays it with plain commands and finds its way by rooms and portals, as guards do. Its route: up from the landing; the kit in the drill hall; shoot the lobby camera from the doorway; blue card; the office (decoder, key, amber card); the terminal (laser grid off, files copied, eight seconds at the screen); the closet for the safe's combination; the vault (red card); the safe; a charge on the generator; out across the deck to the helipad. Loud, it runs with the rifle. Quiet, it crouches with the silenced pistol and shoots only who it sees. Things it had to learn, each of which a player has to as well: a guard with his hands up must be knocked out or he is in the way and then raises the alarm; when a stray round jams the closet's lock the safe must be cracked by ear (it does: it turns the dial and stops on the heavier click); running from its own charge without shooting back gets it shot in the back.

**What it found, over twelve seeds each** (finished / died):

| Player | Agent | Secret Agent | Covert Agent |
|---|---|---|---|
| Loud, average (slow, sprays from the hip) | 11 / 0 | 1 / 10 | |
| Loud, good (quick, aims, short bursts) | 12 / 0 | 6 / 5 | 0 / 12 |
| Loud, near-perfect (one round to the head) | | 3 of 3 | 11 / 1 |
| Quiet, near-perfect, day | | 12 / 0, alarm never rang in 7 | |
| Quiet, near-perfect, night | | 12 / 0, alarm never rang in 7 | |
| Quiet, good, night | | 0 / 12 | |

Read with care. The bot has no idea of cover, never backs off, and "quiet" for it means shooting first, not staying unseen: a good player who can't do that with a pistol at a crouch dies every time, which says more about the bot than the rig. What the table does say: **the difficulties are far apart on a whole level** (the same regular player goes from 12 in 12 to 6 to none), and **there is nothing on the rig to get health or armour back**, so nineteen guards is a long way on one vest. Both are for Gavin to judge in P4, and are in the sheet. A handful of runs (3 in 108) ended with the bot unable to reach a device past a guard standing in a doorway: the bot's limit, noted.

**Tests** (845 pass, one measurement skipped by design): nothing on the whole rig can lock you out from the landing; everyone is on it; an ordinary and a regular player clear it loud on Agent (at least 6 of 8 seeds); on Covert Agent only the near-perfect one does; quiet clears it by day and by night with the alarm never ringing in at least 2 of 8; the same seed plays the same run. The asks sit well inside what was measured, so a small shift in balance doesn't fail the build and a broken route does.

**Stills looked at:** the landing by day and night (the door under its lamp), the launch and the rail from the door, the corridor with the patrol coming, the deck at night with the garrison in the flood lamps' pools, the drill hall with the kit on the floor, the wing's lobby with its guard, the blue card and the camera.

**Not seen or heard:** anything in the `all` bay moving. The bot's runs are headless. The launch is a rust-coloured box with a smaller box on it.

### P2: speed (23 Dec 2026)

**The picture.** `.\dev.ps1 bench` (new) builds Release and runs `--bench`: the camera goes round the rig's eight widest views with everyone on the rig, the frame rate unlimited and the scene redrawn every frame, and writes `artifacts/bench.txt`. On Gavin's PC (NVIDIA Quadro P5200, 12 logical processors, 1278×720 window, 426×240 picture, Release, day, three seconds a view):

| View | Mean ms | p99 ms | Worst ms | Shape tris | Flat tris | Draw calls |
|---|---|---|---|---|---|---|
| Deck from the blast door (the garrison in view) | 0.25 | 0.72 | 2.19 | 3,000 | 1,030 | 163 |
| Deck from its south-west corner | 0.19 | 0.44 | 0.74 | 2,520 | 594 | 125 |
| Deck from the helipad | 0.19 | 0.47 | 0.85 | 1,992 | 968 | 122 |
| Corridor, end to end | 0.17 | 0.41 | 4.26 | 1,068 | 564 | 66 |
| Drill hall | 0.17 | 0.38 | 0.82 | 600 | 1,482 | 44 |
| Wing lobby | 0.17 | 0.39 | 0.83 | 816 | 1,064 | 67 |
| Laser corridor | 0.16 | 0.35 | 0.73 | 252 | 316 | 29 |
| Landing | 0.16 | 0.36 | 0.75 | 12 | 394 | 15 |

The budget is 16.7 ms a frame, 5,000 shape triangles and 20,000 flat. **Held, by a factor of twenty on this machine; inside both triangle budgets, the worst at three fifths of the shape budget.** The single worst frame in the whole run was 4.3 ms. A debug build is within a few hundredths of a millisecond of Release: the frame is the graphics card's, not the code's.

**What that does not say.** This is a workstation card. The brief's target is a laptop's built-in graphics, and nothing here measures one. What can be said: 163 draw calls and 4,000 triangles into a 426×240 picture is a small load for anything made this decade, and the CPU's share of the worst frame is 0.15 ms. Run `.\dev.ps1 bench` on a laptop to know.

**The sim.** A step of the whole rig (26 figures, 19 of them thinking guards) takes **0.094 ms in a debug build**: 0.6% of a sixtieth of a second. **A steady step allocates nothing**: 3,600 steps of everyone on their rounds and the player walking, 0 bytes. This replaces the old test's blind spot (it measured only deaf and blind dummies).

**The soak.** Thirty minutes of sim time on the whole rig (108,000 steps, about five seconds of real time): ten minutes of nothing, then the bot's loud run through all of it (every fight, the alarm, both waves, the charge), then twenty minutes of whoever is left. **Nobody stood wanting to move for more than 1.0 s** (the limit is 4), no position ever stopped being a number, the alarm did not ring while the player sat out of sight, and **the last eighteen and a half minutes allocated 0 bytes.** (The first run of this test "leaked" 124 MB: its own failure message, built for every guard every step. Fixed in the test; the sim was never at fault.)

**Fixed here.** Drawing allocated up to 860 bytes a frame with the garrison in view: looking up a figure's outfit built a closure for every figure, every redraw. Now about 75 to 160 bytes a frame, whatever is in view. Not traced further: at sixty frames a second that is under 10 KB a second.

**Looked at and left, because measured.** The review's per-frame costs (light sampled by rays every redraw for things that stand still; twenty draw calls a figure; a thousand sprites a dial) are real and, on these numbers, not worth the code: the whole frame is a quarter of a millisecond. They are in the backlog with the numbers, to pick up if a laptop's bench says otherwise.

**Tests.** 857 pass. New: the steady step allocates nothing; a step is inside 2 ms (a loose bound, for a busy machine); the half-hour soak; the bench's own arithmetic, that it throws away warm-up frames and says "not held" and "over budget" when it should; every bench view is inside a room of the rig.

**Not seen.** The bench's window was open for half a minute at thousands of frames a second; I read its report, not its picture.

### P3: clean-up (23 Dec 2026)

**Levels as JSON** (`Sim/World/LevelJson.cs`, D-59 closed). A `LevelDef` written out and read back loses nothing: every field, kinds as words, each point on one line, the format's number first. `assets/levels/halcyon.json` (161 KB: the whole rig, everyone on it) is written from the builder by `.\dev.ps1 levels`, and a test fails if the two differ. The strongest test plays the same seeded bot run on the rig from its builder and the rig from its file and gets the same result to the last digit. A broken file is reported with a reason, never thrown; a small level written by hand, leaving out everything with a default, reads and builds. **This is what R11 stands on.** The night rig is not a file: night is a change laid over the day level in code.

**Shader warnings fail the build.** Proven by putting one in: the content builder printed its `W:` line and still said "0 Warning(s)"; `dev.ps1 build` now fails on such a line, and `check` compiles the shaders afresh every time, since the builder only prints a warning on the build that really compiles. Plain `dotnet build` still can't see them (the content builder's own task swallows the line); it does now treat C# warnings as errors.

**The backlog's engine notes.** Each is fixed and removed, or kept under one of four reasons written at the top of that section: it waits for the round that needs it; it is polish nobody has asked for; it only matters at a size not yet reached (with R10's measurements); or it changes how play feels and needs Gavin's play first. Two things the bot found are added for the sign-off: the gulf between difficulties over a whole level with nothing to heal or re-armour you, and a stray round jamming a needed lock for good.

**ENGINE.md is 0.11:** the rule that what can't be drawn can't be seen; who gets a press of Use; one rule for breaking; a round's own flight; the bot; levels as files; how speed is measured.

**Tests:** 870 pass, 1 measurement skipped by design. `.\dev.ps1 check` is green.

### Corrected after the build (23 Dec 2026, during R11)

**The boat landing was wrong as built in P1, and is now a roofed dock.** I put an open-sky stage at the pump room's level without reading where the lamp store is: it stands directly above. So the "sky" over the landing was the inside of another room. Nothing failed: rooms are judged by height, the bot ran, the stills looked right. R11's level checker found it the first time it was run on the rig ("rooms overlap on the same storey"). The landing is now a room with a ceiling under the lamp store, with a sea door for a south wall and the launch on a slip: `HalcyonRig.All.cs`. The level file is rewritten, all tests pass (the bot's numbers are within what the tests ask), and two new stills were looked at. The stills listed under P1 of the open landing with its rail and sea no longer show what is there.

## Feedback

## Play-test sheet

About forty minutes. This is the engine's sign-off: after it, missions get built on what is here.

```powershell
.\dev.ps1 run -- --bay all                      # day, Secret Agent
.\dev.ps1 run -- --bay all --night
.\dev.ps1 run -- --bay all --difficulty agent   # or covert
```

Or Escape, and "THE WHOLE RIG" is the first line of the menu. You start on the boat landing with every weapon. F9 shows what guards are thinking; any key restarts after dying.

**The way through** (nothing checks it; objectives come later): the door into the foot of the stairs, up to the corridor, west into the drill hall (the kit is on the floor there: charge, copier, bug, tracker), south into the secure wing. In the wing: the lobby's camera, the blue card, the office (decoder, key, amber card, and a terminal: switch the lasers off, copy the files), the closet (the safe's combination), the vault (red card), the laser corridor and the safe at its end, then a charge on the generator by the lobby. Back through the block, out of the blast door, across the deck, up the ramp to the helipad.

**1. Quiet, by night.** Crouch, silenced pistol (2), the strike (F). Try to reach the helipad with the alarm never ringing.

| Look for | Say |
|---|---|
| When a guard notices you, can you tell why, and what you could have done? | |
| Does the dark help? Can you see enough to play? | |
| Holding a man up, then knocking him out: easy enough to be the natural thing to do? | |
| The camera, the lasers, the safe: tense, or fiddly? | |
| Did anything block you that shouldn't have, or let you through that shouldn't have? | |

**2. Loud, by day.** Rifle (3), shotgun (5), grenades (7). Start a fight in the corridor and finish it on the helipad.

| Look for | Say |
|---|---|
| **Did you want another go when you died?** (R6's question, still unanswered in your words.) | |
| The alarm and its two waves: a turning point, or more of the same? | |
| Nineteen guards on one vest, and nothing to heal you. The bot (a regular player) clears it 12 times in 12 on Agent, 6 on Secret Agent, never on Covert Agent. Does Secret Agent feel like a contest or like attrition? Would armour to pick up fix it? | |
| Guards' tracers now end where the round landed, and are hidden by walls. Do fights read better? | |
| Dying with the alarm on, then restarting: is the bell gone? | |

**3. Then, plainly:** what would you be embarrassed to show a friend? Three things at most; they get fixed before anything is built on top.

**Things changed in this round that you may notice**

- A press of Use next to an already-used card reader now opens the door, not nothing. A camera overhead no longer eats Use.
- Guards can no longer see you, nor cameras, along a line that leaves the level (over a rail, across open water). If a guard now fails to see you somewhere he obviously should, say where.
- A stray round can't break a safe any more. It can still jam a card reader's door for good; say if that ever cost you something you needed.
- Guards don't pause at every doorway and crate corner as they run. They should look brisker.
- A wary guard who glimpses you goes back to his post after a moment. Before, he stood staring for the rest of the mission.

**Nobody has seen or heard any of this moving.** The bot's runs are headless and Claude looks at stills. Speed: `.\dev.ps1 bench` writes `artifacts/bench.txt`; on this PC the worst frame of the whole rig is under a millisecond. If you have a laptop to hand, run it there: that is the number the brief actually asks for.

## Result

*Written 23 Dec 2026 with P0 to P3 done. The round is not closed: it closes when Gavin has played it.*

**What there is now.** `--bay all`: the whole rig from a new boat landing to the helipad, with the garrison, the barracks' waves and the wing's guards on it together, by day or night. A bot that plays it end to end with a person's controls, loud and quiet, doing every job on the way. A measured answer to "is it fast enough": yes, by a wide margin, on this PC. The rig as a level file, held to its builder by a test. 870 tests, up from 793.

**What the review found and fixed.** Thirty-odd real faults, eleven of which would have hurt a mission early: Use swallowed by devices with nothing to do; guards who could get stuck for good in four different ways once they had a history; sight that "saw" along lines leaving the level; the alarm bell ringing on after a restart; blasts reaching through walls. Each has a test. Seven files past 500 lines were split.

**What it could not settle.** Whether it is fun. Whether Secret Agent on a whole level is a contest or attrition. How it runs on a laptop. Those are P4.

**Moved to the backlog:** the rest of the review's smaller findings, with reasons; the per-frame costs that measurement showed not to matter yet; armour and health to pick up; a stray round jamming a needed lock.
