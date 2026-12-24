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

## First hostile review (24 Dec 2026)

A fresh session that had not built the level reviewed it and found 28 things; verdict "not acceptable as it stands". What was done about each, by a second session in its own worktree (`fix-safehouse-1`):

| # | Finding | What was done |
|---|---|---|
| 1 | **Upstairs bars barred the wrong doors.** A device found its door by plan position alone, and the floors stand one above another: the nine bars upstairs barred doors on the ground floor and in the cellar, one of them on the way out | `Devices.DoorNear` takes the device's height and, between doors at one place in plan, picks the one on its own floor. Every device in every built level was checked: only SAFEHOUSE's nine changed. A test checks each bar bars a door of its own room, on its own floor |
| 2 | **A quarter of each wave wedged at the head of a stair flight,** five men in one spot | Three causes, all found by running it. (a) The turn at the top was 0.6 m deep: landings are now 6.0 deep, the turn 1.2. (b) A route went in by one opening and out by the next in the same wall along a straight line through the end of the banister: the planner now steps into the room between two openings in one wall. (c) A crowd pushed the front man half a metre in a step, through a shut door: the push is now at most 0.1 m a step. A test runs all three waves undefended: all eighteen reach the top floor, and no two stay within 0.2 m of each other |
| 3 | The gun rack was inside a bed | The ground floor's east flat is now the caretaker's store and a gun room with no bed. A test checks no two solid things in the house overlap |
| 4, 6 | Lamp fittings hung in window openings and stuck out of stair walls | Window lamps are above and outside the opening; flight lamps are on the flight's ceiling |
| 5 | Street and yard were a blank plain from any window or the roof | The street and yard are now drawn from any window and from the roof, with what is in them. **They cannot be shot into from a window:** windows on four floors would each need an opening on the same stretch of the street's one edge, and a room's edge takes one opening per stretch. Said in Short, below |
| 7 | Stairwells were bunkers, all alike | A banister between each flight and its gallery (seen and shot through); a number plate on every landing; a dado in the floor's colour; stucco walls and plaster ceilings; something of the tenants' on each landing |
| 8 | Seven flats were one flat | Each is a household: the hall and passage; the caretaker's store and gun room; a family (table for five, cot, washing); the caretaker's; a student's (books, desk, mattress); a widow's (piano, portraits, plants); the office's study; a flat shut up under dust sheets |
| 9 | Bins and buckets in the explosive drum's texture | Plain steel |
| 10 | Curtains read as posts; the flue as a totem; a chair in front of the stove | Drapes and pelmets; plain iron flue; the chair is gone |
| 11 | The culvert was a dead-end box | It runs on 10 m to a grating with the canal beyond, water down one side, a kerb, a pipe; the door into it is a real grating you can see through |
| 12 | Coal was two black boxes | A stepped heap in a coal texture under a chute, with spill, sacks and a shovel |
| 13 | Street lamps in the carriageway; no kerb; no number; painted windows that missed the real ones | Pavements; lamps at the kerb on arms; number 14 by the door; the house's own front is plain stucco with a stone surround and glass at each real window, lit where someone is up |
| 14 | Six identical greatcoats arriving as one clump | Four different looks in turn, leaders in a cap; two stand in the street from the start; the rest start strung out in their waiting places |
| 15, 16 | Holding was standing at one door, and mostly waiting | Waves at 40, 105 and 170 s (were 60, 140, 220); the next wave is brought forward when no more than one attacker is left standing; the siege ends with the last man. Cartridges on three floors and medical boxes on two give reasons to move. **Still true that most of them come at you through one door on the top floor: see Short** |
| 17 | "Lose none of the floors" unreadable and unfair | The rule is in Hask's note; a warning at 40% ("THEY HOLD THE SECOND FLOOR: DRIVE THEM OUT"); the count waits while you are on that floor; 14 s, was 10 |
| 18 | The caretaker cost nothing to save | He sits in his chair by his range in a caretaker's flat. **He is still at no real risk: attackers do not go for civilians. Not fixed** |
| 19 | Bars forced from either side, through walls | Forced only from the side without the bar, by a man who can see the door. The clock that ends the siege stops while any door is barred, so barring everything delays them and cannot run them out of time |
| 20 | The house could be held from the street or the culvert | The siege's clock stops while you are in the street, the yard, the culvert or the waiting places, and says so |
| 21 | Attackers appeared in plain view | Each wave waits out of sight: a carriage arch off the street, a passage off the yard, the culvert beyond the house, behind the next roof's chimney stack |
| 22 | "THEY ARE FALLING BACK" was false | Gone. "THAT WAS THE LAST OF THEM" when all are down; "THEY HAVE NO MORE TO SEND" if the time runs out |
| 23 | Par time at the floor | 300 s; with the early waves a clean run is well under it |
| 24 | No ammunition or health | Cartridge boxes in the gun room, the caretaker's and the study; medical boxes in the hall and the widow's kitchen |
| 25 | A trip charge could go off in your hands | Two seconds to arm |
| 26 | The way to the cellar unmarked | An arrow board over the hall's stair door, on the ground landing and at the cellar door |
| 27 | Text: "west side", "the stairs take turns" | Rewritten: "the flat on the left of the stairs as you come up"; "each climbs one floor and stops" |
| 28 | The hall did not read as one | Tiled floor, letter boxes on the wall, a bench, coat stand, umbrellas, a console table, a pram, a runner |

Also found on the way: **scenery listed under a room with a roof was only drawn when the sky was in view**, so indoors a rug or a picture was not there at all. It is now drawn with its room, in the room's light (`LevelView`). This changes every level that hangs scenery indoors: VIENNA's safe house and EMBASSY gain what was already placed.

Engine files touched by the fixes: `Gear/Devices.cs`, `Devices.Screens.cs`, `LockCheck.cs` (door by height); `Gear/Devices.Plant.cs`, `Devices.Siege.cs` (arming delay, which side a bar is on); `GameSim.Siege.cs`, `Actors/Guards.Siege.cs` (the siege's rules); `World/LevelDef.cs` (`SiegeDef.Warnings`, `Away`); `World/Routes.cs` (the turn between two openings in one wall); `Actors/Guards.Move.cs` (the push limit); `Game/Rendering/LevelView.cs` (indoor scenery).
### Still short after the review's fixes

- **You cannot shoot into the street or the yard from a window,** nor they at you. They are seen from every window and from the roof; a bullet through the pane goes nowhere.
- **Most of each wave still reaches you through one doorway** on whatever floor you stand on. The house funnels; nothing was done to give them a second way in to a flat.
- **The caretaker and the three tenants are at no risk** but from your own charges: attackers do not go for civilians.
- **Men waiting on the next roof, in the arch, the passage and the culvert appear when their wave is sent.** Walk into one of those places before then and they appear round you.
- **Not seen:** a bar dropped or forced, a charge going off, a floor's warning, the waves in the yard and cellar arriving. Seen as stills after the fixes: 46, covering every floor, both stairs, each flat, cellar, culvert, roof, street, yard, the street's wave leaving the arch, and the view down from a window and from the roof.
- **Not played, not heard.** The wave times (40, 105, 170 s, brought forward when one man is left) and every other number are guesses.
## Feedback

### Gavin, after playing (24 Dec 2026)

His words, each sorted and answered. Branch `pt-safehouse`.

| # | His words | Kind | What happened |
|---|---|---|---|
| 1 | "Viennas/safe house: Some floating objects in rooms liek on the roof or in the 3 door compound in vienna" | Bug | SAFEHOUSE's half done here; VIENNA's is another session's. A new test, `NothingInTheHouseFloats`, asks that everything drawn is held up by a floor, a ceiling, a wall or another held thing. It found 19, all fixed (list below). |
| 2 | "Safe house: almost feels OK, maybe there are guards in some rooms ready for you as you head upward, and a few guards lower down in fixed positions that spawn once youre heading down as well as the general flow of guards as well that get delayed by you" | Design change | Done: four men already inside on the climb, four left behind for the way down, the three waves as before. Details below. |
| 3 | "The general addition of doodads and objects worked well, levels feel more vibrant" | Praise | Recorded. Nothing was taken out. |
| 4 | (On "a shot that leaves the building now simply disappears there; should that apply in every level?") "OK doesnt really matter i think" | Answer | No change. `RoundsLeave` stays a SAFEHOUSE setting. |

**1. What floated, and what holds it now.**

- The roof's washing line and its sheet hung in the air: it now runs between two posts.
- The ground floor passage's line and the family's kitchen line stopped short of the walls: both run wall to wall, with the washing under them.
- The student's music stand was a board in mid-air: it has a leg.
- The widow's dressing mirror hung 10 cm over her table and 16 cm off the wall: it stands on the table against the wall.
- Lamp fittings in mid-air: the culvert's two, the boiler room's green one (all now on the ceiling), the yard's (now on the house wall), the student's and the study's desk lights, the stove's glow and every range's glow (now lights with no fitting drawn: the desk lamp, stove and range are the fitting).

**2. The men inside and the men left behind.** All numbers are first guesses until played.

- *Inside from the start* (`Safehouse.Insiders`, four): first floor west front room, second floor east back room, third floor east front room and the room behind the study. Each is on the crossing the climb has to make on that floor and faces the door you open. They are ordinary men on duty, not a wave: they hold their rooms until they sense you, and a floor is not lost for their standing on it. The briefing now says some got in over the roofs in the night.
- *Left behind* (`Safehouse.LateMen`, four; `SiegeDef.LateWave`): the store and the back passage on the ground floor, the coal cellar and the boiler room by the culvert. Nowhere until the siege is over; then each takes his place facing the way you will come, but only while you cannot see the place and are at least 7 m from it (`SiegeDef.LateClearMetres`). The first to appear brings "SOME OF THEM STAYED BELOW: MIND THE WAY DOWN".
- *Found on the way:* with men down on the stairs, the waves' attackers stopped to look at the bodies and then searched; eight of eighteen never reached the study before the siege was called off. A siege attacker no longer stops for a fallen man (`Guards.Sense.cs`), with a test that fails without it.

**Measured** (`TheWholeMission_WithLiveAttackers_...`, a scripted player who walks the mission, stands when seen, and puts down each man two seconds after he gets sight; it is kept alive, so this measures how busy the mission is, not whether it can be won):

| | Up and burn | Hold | Down | Whole |
|---|---|---|---|---|
| Before, Agent | 33 s, 0 s fighting, 0 met | 169 s, 22.8 s, 18 met | 42 s, 0 s, 0 met | 246 s, 22.8 s fighting |
| After, Agent | 39 s, 8.1 s, 4 met | 143 s, 17.7 s, 18 met | 49 s, 8.1 s, 4 met | 234 s, 33.8 s fighting |
| After, Secret | 39 s, 8.1 s, 4 met | 143 s, 18.2 s, 18 met | 49 s, 8.1 s, 4 met | 234 s, 34.3 s fighting |

The climb and the way out are no longer empty. The hold is still mostly waiting: that is the waves' clock (40, 105, 170 s), which this did not touch.

**Tests added** (`SafehousePlaytestTests`, with `SafehouseFightRun` as the scripted player): nothing floats; the men inside are there, on clear floor, facing and able to see their doors, and lose nobody a floor; the men left behind are absent until the siege is over, then at their places; one does not appear while his place is in view, and does once you have gone; a wave's attacker does not stop over a fallen man; the whole mission with live attackers completes, meets the men inside on the way up and the men left behind on the way down, and none of them appears in view. Four older tests now count only the waves' men where they meant the waves.

**Seen in stills:** the roof line on its posts with the sheet; the second floor man standing in the widow's back room facing the party door; the family's kitchen line and the passage line wall to wall; the boiler room's lamp on the ceiling; the student's room with the stand on its leg and no fitting hanging by the desk.

**Not seen:** anyone moving or shooting; a man left behind taking his place (he is absent in a still); the yard lamp and the culvert lamps in their new places; the dressing mirror. Nothing heard. Not played.

**Known:** the men inside are not scaled by clearance (four on every one, with only the pistol until you reach the gun room); the men left behind wait for the siege to end, so a player who goes down early meets none; they do not come looking, so one whose place you never pass is never met.

### Decisions to log (play-test, for the main session to number)

1. **The men inside are ordinary guards, not a siege wave.** Gavin asked for "guards in some rooms ready for you". As wave men they would have counted towards a lost floor from the first second and been sent hunting by the siege; as men on duty they hold their rooms. Claude's choice of where: one room on each floor's crossing, facing the door.
2. **"Once you're heading down" is read as "once the siege is over".** That is when the radio sends you to the cellar. Each man appears only out of sight and 7 m clear. Easy to change to a floor-by-floor trigger later.
3. **A new wave number for them (`SiegeDef.LateWave` = 20)** rather than a new guard field, so the level format gains one constant, a distance and a line of text and nothing else.
4. **Siege attackers ignore bodies.** They are storming a house; stopping to check a fallen man stalled half of two waves.
5. **The briefing gained a clause** ("some got in over the roofs in the night: expect them in the flats as you climb"). No radio line changed, so no voice clip needs making.

## Result

## Second hostile review (25 Dec 2026)

A fresh session that did not build it: 117 stills, nine sim runs with scripted defenders. Its verdict was "not acceptable as it stands". On Gavin's instruction to wrap up, only what was broken was fixed; the rest is listed below it as known.

| Finding | What was done |
|---|---|
| **Bar a door and step through as it shuts:** you are outside a barred door, the men inside can neither force nor lift it, and the siege never ends | A bar drops only across a shut door, and only from its own room (`SHUT THE DOOR FIRST` otherwise). A man on a bar's own side lifts it after 1.5 s (`THEY HAVE LIFTED A BAR`). Only a bar that is being forced stops the clock that ends the siege. Tested on all eleven bars, and with every door barred: the siege ends |
| **A charge blasts through the wall it is fixed to:** a man in the flat with the door shut set it off and died; the caretaker lost 45 through two walls every time | A blast's ray that starts by going into the wall, floor or shut door the charge is on is stopped there (`GameSim.Blast.cs`, for every blast, grenades included). A trip charge is tripped only by someone with a clear line to it. Tested: the man behind the wall and the caretaker are untouched, the man on the landing is not |
| **One-way shooting from windows:** you could kill men in the street who could not see you | Neither way now. In this level a round that leaves the rooms (out of a window, over the parapet) is gone (`LevelDef.RoundsLeave`). The first review's "cannot be shot into from a window" is now true. It is a level setting because other levels may have been played with the old behaviour: see the open question below |
| **The two men in the street were scenery** | They are sentries: if either has a clear sight of you within 30 m, or is hurt, the first wave comes at once (`THEY HAVE SEEN YOU`) |
| House guns said `DEAD DROP` | They say `TAKEN:` and the gun's name (fixed by EMBASSY's pick-up messages; now tested here) |
| The widow stood inside her armchair, in an evening dress at dawn | Moved clear, in a day coat; a test checks nobody on their feet stands inside a solid thing |

**Open question for Gavin:** should a round that leaves the rooms be gone in every level? Today, outside this level, a shot over a rail can hit someone in a room that is not joined to yours, who cannot see you or shoot back (PLATFORM's deck down onto the gantries, for one). It reads as a free kill; changing it changes how levels he has played behave.

### Known, not done

Measured by the reviewer; none of this is fixed.

- **The siege is mostly waiting, not upbeat action.** Scripted defender holding from the study with the rifle:

  | Run | Siege over | Shooting | Nobody in sight | Health left | Rifle left |
  |---|---|---|---|---|---|
  | Agent, guns only | 197 s | 24 s | 128 s | 92 | 27+30 |
  | Secret, guns only | 196 s | 26 s | 124 s | 4 | 15+30 |
  | Secret, guns only, second seed | died at 186 s | 20 s | 121 s | 0 | 10+60 |
  | Covert, guns only | 200 s | 32 s | 123 s | 9 | 18+0 |
  | Agent, bars and charges | 255 s | 12 s | 184 s | 87 | 13+90 |
  | Secret, bars and charges | 229 s | 16 s | 153 s | 100 | 13+60 |
  | Covert, bars and charges | 249 s | 19 s | 170 s | 100 | 7+60 |

  Nothing reaches the top floor before about 87 s, then nothing again until about 160 s, when the second wave and the roof wave arrive together. Burning the papers (climb plus burn: 45 s) is done before the first attacker is through the street door, so it never has to be bought. Guns only is a coin toss on Secret; bars and charges make Covert trivial. The pistol, the shotgun and all five supply boxes went unused. The reviewer's fix: someone arriving every 20 to 30 s, and a burn longer than the climb. (These bots stand still; a moving player would see more.)
- **The roof wave stalls if you are below the second floor:** nobody is sent on after the siege is called off 45 s after the last wave, so with the player in the gun room or the cellar all five stopped on the stairs.
- **A floor is lost behind your own bar:** men forcing a barred party door stand in the back room and count. Warned at 62.6 s, lost at 71.0 s, the bar broke at 77.6 s. The warning also fires three to five times a run for men passing through, and eight seconds is not enough to climb four floors to answer it.
- **Attackers stand in one another on Covert** (pairs sharing a spot in the stove room for up to 6 s; the test for this runs Agent only) **and shoot each other** (nine of eighteen down in one run with the player idle on the roof).
- **Tenants count for nothing, and the caretaker is never attacked.** Killing all four says nothing on Agent; only the caretaker fails anything, on Secret and Covert. Marsh's note asks you to keep them alive.
- **Waves can be seen appearing:** the cellar's men through the boiler room grating, the roof's from much of the roof. The next roof is not on the list of places that stop the clock.
- **Trip charges:** on each floor one of the two landing charges is approached from inside the flat, so with the wall now stopping it, it will not trip for men coming that way. Attackers do not avoid charges.
- **Looks:** the street is closed at both ends; the car is a steel box; number 14 has no door surround, cornice or pipes. The street door's bar hangs under the hall portrait. The house guns are two blue cubes on the floor. Stairs are concrete with a steel rail and bare landings. The cellar is modern concrete, the coal a stepped pyramid, the boiler door white. The roof's stairhead is a slab over a hole. Every room has the same modern ceiling panel. Two of the attackers' four looks read as uniform, and all carry rifles. Four civilians in 208 rooms, all standing still.
- **Text:** "the flat on the left of the stairs as you come up" is wrong from the east stair (the study is the far flat, over the street door). "THEY HOLD THE SECOND FLOOR: DRIVE THEM OUT" for men running through.
- **Tests that still claim more than they prove:** the wave-climb test runs Agent with the player on the top floor only; the floor tests place frozen men; the bot walk removes every attacker; nothing fights.

Not seen on screen in either review: a bar dropped or forced, a charge going off, the yard, cellar and roof waves on the move. Nothing heard.
