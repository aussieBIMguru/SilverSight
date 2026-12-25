# R36: COUNTDOWN (stream B)

*25 to 26 Dec 2026 · Mission 16 · Unattended · Branch `r36-countdown` · Status: waiting for the merge and for Gavin to play it*

The work was begun by one session and finished by another. What the first left uncommitted is `cbb2d92`.

## Gavin's points

| # | His words | What was done |
|---|---|---|
| 1 | "the countdown timers seemed generally wrong and out of alignment with the actual timer" | They were a picture that read 03:59. All eleven boards are now lit digits read from the clock itself: the launch while it runs (red), what it was stopped at (green), then the base's own destruction (red). Boards, the top of the screen and what is said aloud share one rule for whole seconds (`Countdown.WholeOf`), and the spoken times are made from the clock's own number |
| 2 | "On agent the timer wasn't even close to being a threat, I ended with like 6 minutes on the clock" | New numbers and a cap on what can be banked: see "The count" |
| 3 | "the guards that are behind the slow blast doors just hang out there and can get shot" | Nobody of the next stage exists until the gate is up far enough to get under (four fifths). Then the stage's men are at their posts below, out of sight, and the pair sets out from the stair's foot. The pair by the lift, behind you, still comes in the wait |
| 4 | "When the final countdown happens it should be more dramatic..." | See "The way out" |
| 5 | "not have a floor drop, maybe a gas ... or machine guns that turn on him and fire, showing someone took him out" | The guns. Two remote guns hang in the booth's front corners from the start and follow you about the pit through the glass, never firing. After his last line they swing round to him, hold a moment, and shoot him down over about a second and a half; the glass stars and holds. The floor drop is gone, and so are its rule, its pieces and its tests |

**To take the gas instead:** `VarrickEnd` in `src/SilverSight.Sim/Levels/Countdown.People.cs`, one constant (`ReckoningMeans.Guns` to `ReckoningMeans.Gas`). The scene, the words on screen and the radio's line follow from it; its clip is made; a test plays it. The guns then stay as they are and never turn. (Of that ending only the numbers are tested: no still was taken of it, and he has no choking pose.)

### The count

First guesses, from the bot (`CountdownFightTests`).

| | Was | Now: start, each terminal, most it can show |
|---|---|---|
| Agent | 3:00, +3:00, no limit | 1:30, +1:10, 1:40 |
| Secret Agent | 2:45, +2:30 | 2:10, +1:05, 1:35 |
| Covert Agent | 2:15, +2:00 | 2:00, +1:00, 1:25 |

Secret and Covert start with more because they have the computer hall to wipe first (about half a minute there and back).

Gavin's six minutes on Agent make him about 1.8 times as slow as the good bot. Slowness is counted on everything but waiting for the two gates, whose 14 seconds are the same for everybody.

| Agent, three runs of the good bot | Stopped at | Left | Somebody 1.8 times as slow: least it shows | 2 times | 2.5 times |
|---|---|---|---|---|---|
| 1 | 99 s | 62 s | 40 s | about 34 s | 18 s |
| 2 | 93 s | 61 s | 41 s | about 36 s | 23 s |
| 3 (a bad day) | 119 s | 53 s | 26 s | about 12 s | runs out |

- **The multiple a test holds:** on Agent, a player **twice** as slow as any of the bot's runs, and **two and a half times** as slow as its usual one, still stops the count. R34's was four times, which is why it was no threat.
- The average bot stops the count on Agent in all three goes, 134 to 139 s in, with 45 to 51 s left and never under 36; it then dies in the fight in the pit.
- Secret: stopped with 51 to 54 s left; somebody 1.8 times as slow has 12 to 32 s at the tightest. The bot finishes two goes in three.
- Covert was not fought by the bot this round; the scripted walk with nobody there has 62 s in hand. R34 found no bot gets past gantry two.
- **Ellery's code** still adds two minutes, as her line says, and is not held to the cap. Against the shorter count that is the whole first leg and most of the second: with her alive only the last gantry is against the clock. If that is too kind, the number is `ElleryAdds`, but her recorded line says two minutes.

### The way out

- **A breath, then the alarm.** Six seconds after he is dead (so the radio can say its line), the base's own voice says "Attention. Self destruct in eighty five seconds. Leave the base." A two-note alarm, lower than the alarm bell, sounds until the end; seven red beacons turn in the pit, the duct and the trench. The whole place shudders at uneven intervals.
- **A clock that kills,** at every clearance: Agent 85 s, Secret 70 s, Covert 60 s, on the screen (DESTRUCT) and on the boards. The good bot, running past anyone further than 22 m, is out 33, 37 and 49 s after Varrick's end on Agent, with 58, 54 and 42 s left; 1.8 times as slow leaves 32, 24 and 3 s; three times as slow is dead.
- **The trench is 96 m** (was 48): a fallen slab to jump, or a gap past its end that burns; a fall that plugs the trench, with a side duct round it; a burning stretch passed by the right-hand wall; then the ramp, the jetty, the boat and the dawn.
- **Twelve slabs of roof** (was six), some behind you and some ahead, with dust. **Seventeen explosions**: three overhead in the pit as it begins, then one after another down the trench, each going off when you are five metres past it, or by the clock if you are not. Running, you are not hurt; standing by one costs up to 40.
- **Seven men** (was four): two beyond the fire, three below the ramp, two on the jetty.
- **The view shakes** with each explosion, landing slab, shudder and hit, less with distance. The existing "flashes" option in the pause menu turns it off as well; no new option was needed.

Old floor-drop engine rule `CollapseDef` was used by nothing else and was taken out.

## Text written by Claude, for Gavin to check

Said aloud, clips made, by the base's own voice (the women's speaker, slow and low):

- "Launch in one minute." / "Launch in thirty seconds." / "Launch in ten seconds." (these replace "LAUNCH: 60 SECONDS" and the rest on screen; the warning at two minutes is gone, since the count never shows that much without Ellery)
- "Attention. Self destruct in eighty five seconds. Leave the base." (and "seventy seconds", "one minute")
- "This base will destroy itself in one minute." / "in thirty seconds." / "in ten seconds."

Said by Marsh over the radio, clips made:

- "His own guns, and not our doing. The trench, east. Run." (was "He is gone, and the floor with him. The trench, east. Run.")
- For the gas, if taken: "Gas, and not our doing. The trench, east. Run."

On screen only:

- "THE GUNS IN HIS BOOTH ARE TURNING ROUND"; "SHOT BY HIS OWN GUNS: THAT WAS NOT HIS ORDER"
- "THE BASE IS GOING UP: GET TO THE BOAT"; "DESTRUCT" beside the time
- "THE ROOF IS DOWN ACROSS THE TRENCH: A DUCT ON THE LEFT"; "THE FLOOR IS BURNING: KEEP TO THE RIGHT-HAND WALL"
- For the gas: "GAS IS COMING INTO HIS BOOTH"; "GASSED BEHIND HIS OWN GLASS: THAT WAS NOT HIS ORDER"
- Gone: "THE MOUNTAIN IS GOING: NINETY SECONDS TO THE BOAT", "THE FLOOR OF THE BOOTH HAS GONE, AND VARRICK WITH IT"

**For STORY.md and CAMPAIGN.md, which this stream may not edit:** STORY says "the silo floor goes, and he goes with it". It should now say the base's own guns turn on him.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| COUNTDOWN | How does Varrick end? | The base's own guns turn on him; the gas is one constant away | Gavin offered both; STORY stamps his file WRITTEN OFF |
| COUNTDOWN | Does a clock kill? | The base's own does, at every clearance. The launch count still does not. **Supersedes R31's "neither clock kills" and Covert's second count** | Gavin: "timers to suit for that sequence" |
| COUNTDOWN | The count's numbers | As above, with a cap. **Supersedes R34's** | Gavin finished Agent with six minutes left |
| COUNTDOWN | Who is behind a rising gate? | Nobody, until it is up | Gavin |
| COUNTDOWN | Ellery's two minutes | Kept, over the cap | Her line says two minutes and is recorded |
| Engine | How does a clock speak? | From a pattern with the time put in from the clock | A written line can be wrong; this cannot |

## Engine rules added

All general, off unless a level asks, each with a test.

- `ClockBoardDef`, `GameSim.BoardShows`: a board that shows a named clock. `ClockWords`: a count in words.
- `ClockDef`: `MostSeconds` (the cap), `Kills`, `AfterSeconds`, `StartSay`, `WarnSay`; `ClockAddDef.OverMost`. A warning at or above the start is not said.
- `UnlockDef.WaveWhenUp`, `PartyDef.DoorUp`: men who come when a door is up.
- `TurretDef`: a gun on a mount that watches, turns to a target and fires. `ReckoningDef`: somebody's staged end, by guns or gas; panes that star and hold.
- `DestructDef`, `BurstDef`, `FireDef`: a place coming apart, explosions that chase, floor that burns.
- `ViewShake`: the jolt to the view, driven only by the sim's events. `SetPieceView` draws boards, guns and flames.
- `Voices.BaseVoice` (`x`): a place's own automatic voice.
- Launch arguments for pictures: `--at x,y,z,yaw,pitch` stands the player anywhere; `--worked id,id` has devices already dealt with, so any moment of a mission can be photographed.

## Shared files touched

`Core/SimEvent.cs` (`FloorCollapsed` removed; `DestructBegan`, `Rumble`, `GasVented`, `PaneStarred` at the end), `GameSim.cs` (three calls in place of one), `MissionDef.cs` (`Collapse` removed; four at the end), `UnlockDef.cs`, `AlliesDef.cs`, `ClockDef.cs`, `TannoyDef.cs`, `GameSim.Parties.cs`, `GameSim.Unlocks.cs`, `GameSim.LaunchClock.cs`, `GameSim.Tannoy.cs`, `GameSim.Countdown.cs`; `Audio/SoundDirector.cs`, `Audio/Voices.cs`, `Hud/HudRenderer.cs` (one line), `Rendering/GamePresenter.cs`, `EffectsView.cs`, `EffectsView.Puffs.cs` (`MaxFire` 24 to 64), `LevelView.cs`; `LaunchOptions.cs`, `GameHost.Bay.cs`; `assets/voices` (11 added, none changed). In tests, `Support/FighterBot.cs` (`NearestMetres`).

## Tests

New: `CountdownEscapeTests` (the boards at each stage of a clock's life; nobody behind a rising gate, or appearing in sight; the guns; the gas; the clock that kills; the trench; the explosions), `SetPieceRuleTests`. `CountdownBot` holds every board, the screen and every spoken count against the clock at every step of a fought run.

Old tests whose expectations changed, each because Gavin's notes changed the behaviour: the count's numbers and the four-times rule; the second count (now every clearance, and it kills); Varrick's end; who is there when a gate lets go; the roof (twelve pieces, behind as well as ahead); the garrison's size (44, was 41); the trench's rooms and route. Two were changed only in how they are set up: Varrick's lines are heard with Ellery's two minutes, since the count is too short without; and the player is kept alive by hand where the lift's pair now has longer with them. The bot now runs past distant men once the base is going, and does not stand facing somebody with nothing left to fire.

## Seen, and not seen

Stills looked at (`artifacts/r36-*`, not committed): a board reading 01:50 beside the screen's LAUNCH 1:50; a stopped board, green; gantry three's gate nearly up with bare stair behind it; the booth before, with both guns pointing out; the guns on Varrick, firing; the glass starred after, and Varrick dead on the floor from the vestibule; the trench's mouth with the slab, a beacon and a board reading 01:12 beside DESTRUCT 1:12; the way into the duct; the duct; the burning floor with two men beyond it and daylight at the far end; a slab down on the ramp with an explosion beyond it; the last length; the jetty and the boat. The stretch beyond the slab was too dark and was given a lamp.

**Never seen moving:** the guns turning, the shake, the slabs and dust falling, the explosions one after another, the beacons turning. **Never heard:** every new clip, the alarm, the shudders. **Not looked at:** the gas.

## Left

- Once he falls, Varrick lies behind his desk: from in front of the glass he is out of sight. From the vestibule beside it he is in plain view.
- From across a long stretch of trench a board's digits blur at the game's resolution.
- The picture `launch_clock` is now used by nothing; it was left in the texture list so as not to touch that shared file.
- Failing the last run means the whole mission again: there are no checkpoints. If 85 seconds proves cruel on Agent, `EscapeSeconds` is the number.
- `Countdown.cs` and `LaunchOptions.cs` are over 500 lines, as they were before this.

## Progress log

- Snapshot of the first session's work committed; read; built; old tests brought up to it.
- Found and fixed on the way: the three spoken destruct times shared one clip's name, so Secret would have heard Agent's time; the clock's death said nothing, because the blast killed first; the guns swung to the body even in the gas ending; two places where fallen roof could have plugged the trench; Varrick died too fast to see.
- The count and the way out set from the bot; clips made; stills taken.
- `.\dev.ps1 check`: ALL GREEN, 2,852 passed, 1 skipped (`MeasureTheWholeTable`, as before). Smoke picture looked at: the rig's corridor, as usual.
