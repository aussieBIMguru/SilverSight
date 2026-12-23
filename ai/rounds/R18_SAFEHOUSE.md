# R18: SAFEHOUSE

*Built 24 Dec 2026 · Milestone: M10, mission 4 of the twelve (CAMPAIGN 4) · Unattended, in a worktree on branch `r18-safehouse`, alongside VIENNA and EMBASSY · Status: base level, waiting for Gavin to play it*

## Goal

Mission 4 as a base level: number 14, an old tenement at dawn, held against three waves while the papers burn. "Base" means the whole layout walks, the objectives can be completed, everyone is placed, it has its own theme and tests. It is not balanced.

## Settled with Gavin (24 Dec 2026, `ai/proposals/NEXT_THREE_OPTIONS.md`)

| Question | Answer |
|---|---|
| Layout | His own: "progressively make way up/around through and alternate between two stairwells to force you across the apartments... or one stair but you need a reason to not just go up/down one stairwell" |
| Bars and charges | Fixed spots, you choose which: three charges carried; a barred door holds about 20 seconds |
| Arms and the end of the hold | Silenced pistol, plus a rifle and a shotgun kept in the house; hold until the papers are burnt and the third wave has come, then out by the cellar |
| Attackers | Corvane's hired men in plain clothes; no rule against killing them |
| Music (said after the brief) | "SAFEHOUSE SHOULD BE UPBEAT ACTION" |
| Later, to all three levels | A site photo; a look-and-feel pass; "does this look convincing for this setting" and "does this look sparse" |

## What was built

**The house** (`Safehouse.cs`, `Safehouse.People.cs`; bay and id `safehouse`; case 4 on the desk): 208 rooms, 24 m along the street by 12 m deep.

| Level | What is there |
|---|---|
| Roof | Tarred felt, a parapet, two chimney stacks with pots, a water tank, a skylight, a pigeon loft, an aerial. The west stair comes up onto it |
| 3rd floor | Flats 5 and 6. **The papers:** a tin trunk and the stove, in the west front room |
| 2nd floor | Flats 3 and 4. The one vest |
| 1st floor | Flats 1 and 2. **The caretaker**, in the back room of flat 2 |
| Ground | The hall (you start here, inside the street door), the back passage and yard door, two store rooms. **The house guns** in the east back room |
| Cellar | The foot of the west stair, the coal, the boiler, and the grating to **the culvert: the way out** |
| Outside | A walled street with a van, a car, a cart, a kiosk and lamps; a yard with washing, bins and a wash house |

- **The stairs take turns.** West: cellar to ground, 1st to 2nd, 3rd to roof. East: ground to 1st, 2nd to 3rd. Everywhere else a stairwell is a landing with a window. To change floor you cross the building, and the only way across is front room, back room, the door knocked through the party wall, back room, front room. Street door to the stove is 140 m through every flat on the way.
- **Eleven doors have bars** (the street and yard doors; on each floor of flats the two landing doors and the party-wall door) and **eight places take a charge** (beside each landing door on the stair side, one in the ground floor back room, one in the cellar). You carry three charges.
- **Three waves:** six from the street at 60 s; four from the yard and three from the cellar at 140 s; five over the roofs at 220 s. A warning ten seconds before each. A minute after the last sets out, or sooner if all are down, the attack is called off.
- **Mission:** burn the papers; hold the house; (Secret) save the caretaker; (Covert) lose none of the three floors; leave by the cellar.

**Engine rules it needed.** All numbers are first guesses.

| Rule | Where | Numbers |
|---|---|---|
| **A bar on a door.** Use drops it or lifts it. A barred door opens for nobody; an attacker who reaches it stands at it, and his time there adds up until the bar breaks and the door is thrown open. A broken bar is gone. | `DeviceKind.DoorBar`, `LevelState.DoorBarred`/`BarForced`, `Devices.Siege.cs`, `GameSim.Siege.cs`, one line each in `Guards.Move.cs`, `People.Walk.cs`, `Devices.MayOpen` | `BarSeconds 0.8`, `BarHoldSeconds 20`, `BarForceMetres 1.9`, a thump every 1.1 s |
| **A trip charge.** A charge on a spot marked `Trip` waits, and goes off when any hostile comes within reach on the same floor. The detonator still works. | `DeviceDef.Trip`, `Devices.Plant.cs`, `Guards.AnyoneNear` | `TripMetres 2.2`; the blast is the existing charge's (6 m, 220) |
| **A stove.** Hold Use for its time and the papers are burnt. | `DeviceKind.Stove` | `BurnSeconds 10` here |
| **A siege.** Waves on a clock, not for an alarm: each wave is every guard held in reserve under a wave number from 3 up; released, they run for the player, and are sent again every few seconds if they lose the trail. Over a set time after the last wave, or when all are down. | `SiegeDef` on `LevelDef`, `GameSim.Siege.cs`, `Guards.Siege.cs` (`SendWave`, `PressOn`, `AttackersUp`) | waves at 60, 140, 220 s; over 60 s later; `PressOnSeconds 4`; `WaveWarningSeconds 10` |
| **A floor lost.** Each floor names the rooms at its heart (here the two back rooms). An attacker left standing there for long enough loses the floor. | `SiegeDef.Floors`, `GameSim.FloorsLost`, `AvoidRule.LoseGround` | `FloorLostSeconds 10` |
| **Hold as an objective.** Done when the siege is over. | `ObjectiveKind.Hold` | |
| A path may be longer. | `RoutePath.MaxPoints` | 96 to 192: five flights of sixteen steps did not fit |

**Also**

- **Its own theme** (`Music.Safehouse.cs`): 156 a minute, a kick on every beat with the hat open between, a bass pumping octaves in quavers, brass stabs pushed ahead of the bar, the game's motif on a lead. With men in the house: driven guitar on every quaver, snare runs, the tune an octave up. Under a siege the sound director now keeps part of the tense theme in between waves, more after each (`SiegeTension 0.7`), so it steps up wave by wave.
- **Nine textures** (`TownPainters.cs`): `tenement` (one bay of a front, one storey high: tiled at a storey it makes a street), `cobbles`, `roof_felt`, `wallpaper`, `door_panel`, `joinery`, `rug`, `picture`, `mailboxes`.
- **Two outfits:** `hired` (an overcoat, bare-headed) and `hired_hat` (the same with a cap, for each wave's leader).
- **Two radio lines** voiced. **A site photo:** `assets/photos/safehouse.png`, the house from across the street. Not wired into the dossier (the main session does that).
- The bar is drawn: a timber stood in its bracket, across the door when dropped, shuddering as it is forced. The stove's fire door glows, and roars once the papers are in.

## Done when

- [x] The level builds with no trouble and the checker and lock checker find nothing wrong
- [x] The stairs alternate: the way from the street door to the stove goes through both back rooms of every floor
- [x] A bot walks from the street door, by the guns, to the stove, burns the papers, goes out onto the roof, and down to the culvert; with nobody left to come, that completes the mission
- [x] A barred street door holds the first wave outside for about twenty seconds, then breaks; a bar can be lifted again
- [x] A charge set by a landing door waits for someone to come through, and takes him with it
- [x] Three waves come on the clock from the three places, and left alone they climb the house and find you on the top floor
- [x] A floor is lost after ten seconds; only Covert minds
- [x] The culvert is no way out until the papers are burnt and the last wave has come
- [x] Case 4 on the desk; its own theme
- [ ] Played by anyone

## Progress log

**24 Dec 2026, one sitting.**

- Engine rules first, then the house as boxes. The first tests found: a path of 96 points could not get from the roof to the cellar; `Hold` needed leave to have no target; a dresser stood in a window.
- Bars were first put a metre from their doors. Anyone facing the door to open it would have been offered the bar instead, so every bar and charge spot now stands 1.6 m along the wall from its door.
- **First look:** the doors and tables had portholes in them (the wooden door texture is a ship's), the street was a concrete pit, and the stairwells were black. Made the town textures, lit the flights, and the street became a street.
- **Second look, after "does it look convincing, does it look sparse":** every flat got chairs, an armchair, a bookcase, a wardrobe, a sink, a kitchen table, rugs, pictures, a shelf over the range and curtains in a cloth that is different on each floor (green, orange, grey). The hall got letter boxes, a mat, a bench and the house rules. Landings got a window, a radiator and a fire bucket. The yard got washing on a line, a cart and a coal hatch; the roof got chimney pots, a skylight, a pigeon loft and an aerial; the street got a car, a kiosk, bollards, crates, wheels on the van; the cellar got pipes, racks, a bench and a tank, and enough light to read.
- First wave moved from 50 s to 60 s. A warning before each wave was added.

## Looked at

About forty stills over three passes. The last set, on the finished level: the hall; the ground floor back room with the guns; the east stair from the ground floor; flat 1's front room; the caretaker in flat 2's back room; a landing door with its bar; a 2nd floor landing with its charge spot, door and flight; a 2nd floor front room; the study with the stove lit; a 3rd floor landing with its window and radiator; the roof, two ways; the coal cellar; the boiler room; the culvert door; the street from both ends; the yard; the first wave coming through the street door, and gathered in the street.

What they showed, as it stands: flats read as flats (papered walls with a dado, panelled green doors, rugs, curtains, furniture in every room); landings as landings; the street as a street of tenements at first light; the roof as a roof with the town's roofline round it.

## Not seen, not played, not heard

- **Not seen:** anything moving. A bar across a door, or one being forced. A charge going off. The stove being fed. The roof wave or the cellar wave arriving. The house seen from its own windows with men in the street (the windows look onto painted fronts, see below).
- **Not played by anyone.** A bot walks it; nothing fights it. Whether it can be held, or is too easy to hold, is not known.
- **Not heard:** the theme, calm or tense, or the thump of a door being forced (it uses the "refused" sound for now).

## Short of what was asked, and what an unkind reviewer would say

- **Barring every door may be too strong.** Eleven bars at twenty seconds each, and the attackers have only the one way through. A player who bars everything keeps the first wave on the stairs for most of the siege, and then has to come down through all of them. It might be a good plan or a dull one; it needs playing. A cheap fix if it is dull: more men at a door break it faster.
- **You cannot shoot into the street or the yard from a window.** The windows open onto a sliver of air and a painted front, not onto the street room. "Shooting down at them from upstairs" is the thing a siege wants most and it is not here.
- **The attackers do not fall back.** When the siege ends the message says so, but whoever is alive goes on hunting you. The way out is a fight unless you killed them all.
- **The caretaker is only to be kept alive.** He stands in his back room and cowers. Nobody is told to shoot him; he dies of crossfire, grenades or your own charges. He does not come with you.
- **The cellar way out is never shut.** "Then the cellar way out opens" is done as the mission refusing to end there until the hold is over, not as a grating that unlocks.
- **No difference in numbers between clearances.** Eighteen men on all three. The clearance changes their aim, their health and yours as usual.
- **The men in reserve are invisible, not absent.** Walk out into the street before the first wave and they appear round you.
- **The stairwells are plain** beside the flats: concrete and tiles, no banisters, no well to look down.
- **Everything is a box.** Beds, settees, the van. No chimney smoke, no light from the fire but its glow.
- **The dawn "sun" in the windows** is a lamp hung in the window opening; it shows through the glass as a bright bar.
- **Two flats a floor are mirror images**, and every floor has the same furniture in a different cloth.

## Decisions to log (for the main session)

1. **SAFEHOUSE's layout, where Gavin's answer leaves it open.** His: two stairwells that alternate. Claude's: which flights exist (west C–G, 1–2, 3–roof; east G–1, 2–3); the chain of four rooms a floor; the papers on the 3rd floor west front, so the last climb crosses the whole top floor and the roof wave comes down onto them; the guns in the ground floor back room on the way to the east stair; you start inside the street door.
2. **How a siege fits the engine.** Waves are the existing reserves under wave numbers 3 and up, released by a clock in the sim (`SiegeDef`) instead of by the alarm, so alarm waves 1 and 2 are untouched. `Hold` is a new objective kind and `LoseGround` a new rule; nothing is scripted.
3. **A barred door is state, not a lock.** `DoorBarred` beside `DoorLocked`: guards pass locked doors (they "carry what they need"), so a bar had to be its own thing. Forcing is time spent standing at it.
4. **The numbers,** all first guesses: waves at 60/140/220 s of 6, 4+3 and 5 men; bar 20 s; trip 2.2 m; burn 10 s; floor lost at 10 s; three charges, eight spots, eleven bars.
5. **The caretaker is Protect, not Rescue,** and stays in his flat ("he will not leave it", in Marsh's note).
6. **`RoutePath.MaxPoints` 96 to 192.**
7. **The dossier's notes** (Hask, Marsh, Quill) and the briefing are new writing; the caretaker is named Herr Adler in Marsh's note. Nothing in `STORY.md` was changed.

## Shared files touched (for the merge)

| File | Change |
|---|---|
| `Sim/World/LevelDef.cs` | `LevelDef.Siege` after `Passing`; new records `SiegeDef`, `SiegeFloor` at the end |
| `Sim/World/LevelDef.Gear.cs` | `DeviceKind.DoorBar`, `Stove` after `Brake`; `DeviceDef.Trip` after `FuseSeconds` |
| `Sim/World/LevelState.cs` | `DoorBarred`, `BarForced` |
| `Sim/World/MissionDef.cs` | `ObjectiveKind.Hold` after `Escape`; `AvoidRule.LoseGround` after `CivilianDeaths` |
| `Sim/World/Routes.cs` | `MaxPoints` 192 |
| `Sim/Missions/Mission.Judge.cs` | one line for `LoseGround`, one case for `Hold` |
| `Sim/Design/LevelCheck.cs` | `Hold` needs no target |
| `Sim/Gear/Devices.cs` | `MayOpen` says BARRED; two cases each in `WhatUseDoes` and `Work` |
| `Sim/Gear/Devices.Plant.cs` | the trip, and its message |
| `Sim/Actors/Guards.Move.cs`, `People.Walk.cs` | nobody opens a barred door |
| `Sim/GameSim.cs` | one line: `StepSiege` |
| `Sim/Bodies/PoseClip.cs` | outfits `Hired`, `HiredHat`, and the `All` list |
| `Game/Bays.cs`, `Screens/Cases.cs` | the bay; case 4 built |
| `Game/Audio/Music.Level.cs`, `SoundDirector.cs`, `Voices.cs` | `ThemeOf`; the two loops loaded and the siege's floor on tension; the level's radio lines |
| `Game/Rendering/GearView.cs` | the bar and the stove drawn |
| `tools/TextureGen/TextureCatalog.cs` | nine entries |

`assets/levels/*.json` were regenerated locally to run the suite and are **not** committed: `ExampleLevelTests` fails on this branch until `dev.ps1 levels` is run after the merge.

## Feedback

## Result
