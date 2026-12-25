# R30: LAIR

*Started 25 Dec 2026 · Milestone M11 (mission 15 ◆) · Unattended · Status: Built; waiting for the merge, a hostile review and Gavin's play*

## Goal

Build LAIR, Gavin's own mission: in through the mountain beside the monorail to Varrick's dining room, and the duel with Corvane. A base level, playable from the back door CAVES ends at to the lift down to the silo, by `--bay lair`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section LAIR, with the rules for all four builds at its foot. The map is `proposals/lair_option_a_line.png`. In short:

| Question | Answer | By |
|---|---|---|
| Layout | The line (lava tubes, the works, the living quarters), a card and a blast door ending each; then a short monorail ride across the open crater to the dining room | Gavin |
| Corvane | He talks from his own car on the ride; the duel is the dining room and its two galleries. Three times a guard's health, always moving, no helpers | Gavin |
| Garrison | Varrick's own people: grey boiler suits and hard hats; stewards and a house guard in the quarters | Gavin |
| The works car | Runs the line every 40 s: cover when it stands, death on the rail | Gavin |
| The Tie Clip | One blast door without its card, once: blue or amber, never red | Gavin |
| Technicians | One in the tubes, two in the works, one in the quarters, each locked in a side room | Gavin |

Objectives: Agent: find a red card; beat Corvane. Secret adds: free the launch technicians. Covert adds: plant charges on the reactor pumps (four, in a pit under the works).

Story (`STORY.md`, mission 15): his offer of his fee to walk away, for Hask's sake; beaten, he drops the gun and straightens his cuffs; lower your weapon and he goes, shoot and he doesn't; either way the objective counts. Evidence: Corvane's unopened letter from Hask. The Meridian's symbol is on Varrick's dinner plates. Whether he was spared must be readable after the mission (COUNTDOWN and the ending use it): expose it on the sim and say in "what the merge must wire" how it should be saved.

## In scope

The level, its people and mission; lava that kills; the works car; the ride; Corvane; the choice; the Tie Clip; its theme, radio lines, textures, outfits; tests; stills.

## Out of scope

The desk's row, the story folder's page, renumbering, saving the choice to the personnel file: the merge. COUNTDOWN.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The place: three stretches, the gates, the lava, walked end to end | A walker goes from the back door to the ride's platform; a test shows no stretch can be skipped | Done |
| P1 | The works car and the ride | The car runs on its clock and kills on the rail; the ride carries the player across the crater with Corvane alongside, speaking | Done |
| P2 | Corvane: the duel and the choice | A bot can beat him; spared and shot both end the mission; the offer is heard unless you fire first | Done |
| P3 | People, parties, objectives at each clearance, the Tie Clip | A scripted player finishes it on all three | Done |
| P4 | The look: textures, light, outfits, theme, five stills | Each still reads as a villain's base inside a volcano | Done; see "Seen and not seen" |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [x] Five stills looked at; what was not seen is listed
- [x] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## What was built

**The place** (`Lair.cs`, `Lair.Works.cs`, `Lair.Crater.cs`, `Lair.Dressing.cs`, `Lair.People.cs`). 288 m west to east, all at one height but for the monorail's bed (0.3 m down), the lava (2.4 m down), the reactor pit (5 m down) and the dining room's galleries (3.4 m up). 164 rooms. The monorail's bed runs along the north side, three metres wide, through all three stretches; each stretch has its own length of it, shut off from the next by the rock its blast door is in, so the line is no way round a door.

1. **The lava tubes** (76 m). The lit steel room behind CAVES's back door; a ledge beside the rail with the lava channel on its other side, railed; thirty metres on the ledge ends in rock and the way goes over a slab to the side cave (the foreman with the blue card, a technician's room), along a passage and back over a second slab to the tubes' platform and the **blue door**. The slabs have no rail. The rail itself runs straight through the rock: fourteen metres with nowhere to step off, for anyone who will chance the car.
2. **The works** (80 m). A lobby; the pump hall, eight metres high, six machines to fight among, the works' platform in its north wall; a pipe gallery along the south with a technician's room and the stair down to **the reactor pit** (four pumps, a charge's place on each); the control room (the chief with the amber card, the other technician's room off it); a corridor and the **amber door**.
3. **The living quarters** (74 m). A lobby; a carpeted corridor with two bunk rooms, a linen store (the last technician) and the armoury (a vest, a shotgun); the mess, with the quarters' platform in its north wall; the cinema, dark but for a newsreel, where the house guard's captain has the red card; a landing and the **red door**.
4. **The crater.** A marble station; the car; Corvane's car alongside; and at the far side a landing, **Varrick's dining room** (a table laid for twelve, four pillars, an aisle down each side behind arches, a gallery over each aisle in boxes, a stair up to each) and **the lift**.

**Who is there.** 36 on duty (10 in the tubes, 13 in the works, 13 in the quarters), 8 more in four parties of two who come along the line as you get on, four technicians, and Corvane. Nobody rings an alarm: there is none.

**The mission.**

| | |
|---|---|
| Agent | Find a red card and open the way to the monorail; beat Corvane; take the lift |
| Secret adds | Free the four launch technicians |
| Covert adds | Plant a charge on each of the four reactor pumps |

Loadout: the Kolt, the Halden, the Harrow, four grenades. Kit: four charges (on a clock longer than the mission; no detonator) and the Tie Clip. Two vests to find (none on Covert).

**The works car.** One car, 6 m long. Each pass it comes on at one end, runs at 16 m/s to the tubes' platform, the works' and the quarters', stands 5 s at each, and goes off at the far end; forty seconds after a pass began the next begins, the other way. The first comes 16 s into the mission. Moving, it kills whoever it reaches on the bed (the player, or one of theirs). Standing, it is a solid thing on the bed. The screen says "THE WORKS CAR IS COMING: GET OFF THE RAIL" to a player on the bed with the car on the line or three seconds off.

**The ride.** Step into the car; its door shuts behind and locks; 36 seconds across the crater; the far door opens. Corvane is at his window in the other car from three seconds out and makes his offer in four lines. A shot from you ends it ("Ah. That is an answer as well. At table, then."); his glass stops the round. Everyone left behind is out of the mission.

**The duel.** He is on the north gallery when the car stops, and the fight begins when you step into the room. He has three times a guard's health (on Agent 240, Secret 300, Covert 375), a pistol, and no helpers. He does not flinch, goes from one of fourteen places to another (boxes in the galleries, pillars, arches, the far end), never stands longer than 2.6 s, fires a round about every half second whenever he has you in view, standing or running, and is twice as good a shot as a guard. A bullet in the head hurts him four times over and does not kill. When he has taken all of it he lets the gun fall and stands straightening his cuffs: **"Beat Corvane" is done there and then, and the lift unlocks.** Put your weapon away where he can see it for 1.2 s and he says his piece and walks out by the service door (spared). Shoot him and he dies of one round (not spared). Walk to the lift and leave him standing: spared.

## Engine rules added

All general; any level can use them. Each has a test in `LairRuleTests.cs`.

- **Floors that kill** (`DeadlyFloorDef`, `LevelDef.DeadlyFloors`, `GameSim.Hazards.cs`): whoever's feet come down on a listed room's floor is dead, player or not, and it is nobody's kill.
- **A car on a line** (`RailCarDef`, `LevelDef.RailCar`, `GameSim.Hazards.cs`): where it is is a pure function of the clock (`RailCarDef.At`). Standing, a prop the size of it is in the level at that stop and nowhere else. Moving, it is scenery the sim shifts (`LevelState.PropShift`, drawn by `GearView`), and it kills by reach.
- **A ride** (`RideDef`, `MissionDef.Ride`, `GameSim.Ride.cs`): a car that stands still while the level's `PassingDef` runs; doors, a speaker with timed lines, a shot that cuts them short, everyone not aboard left behind. `LockCheck` counts the door it opens.
- **A duel** (`DuelDef`, `MissionDef.Duel`, `GameSim.Duel.cs`, `Actors/Guards.Duel.cs`, `ObjectiveKind.Duel`): described above. `FigureState.HeadProof` is what stops a head shot being the end of him.
- **A bypass** (`BypassDef`, `MissionDef.Bypass`, `GameSim.Bypass.cs`): the Tie Clip. Facing a reader you have no card for, the Gadget button sets it; three seconds later it goes off (2.6 m, 70 at its middle), the lock is blown and the door opens. Once. It will not set on a reader above amber, and says so.
- **Stage bays**: `--bay lair.works`, `lair.quarters`, `lair.ride` start part-way along (the last stood in the car, which leaves at once). The mission cannot be finished from one.
- Outfits `lair_worker`, `lair_foreman`, `steward`, `house_guard`, `technician`, `technician_woman`, `corvane`. Fifteen textures (`LairPainters.cs`): lava, lava rock, the rail's bed, the beam, the works car, Varrick's car, his wall and floor, the pit's wall, a pump, the crater's wall, armoured glass, a dinner plate, a cinema screen, a boiler suit.
- A theme of its own (`Music.Lair.cs`): seven beats in the bar, on C sharp, the motif a semitone down on a music box (STORY: Corvane is "too perfect, like a music box") over a piston, steam and a motor's drone; hunted, the same with a string figure in three against the seven, struck iron and brass.

## Measured

- A scripted player finishes the whole mission at a run with the garrison absent: Agent 116 s, Secret Agent 139 s, Covert Agent 152 s (`LairPlayTests`).
- The duel alone, fought by the fighting bot stood in the open, twelve fights each with a different seed (`TheDuel_IsWonByWhoItShouldBe_AtEachClearance`):

| Clearance | Player | Vest | Won |
|---|---|---|---|
| Agent | average | yes | 12 of 12, costing 16 to 113 of 200 |
| Secret Agent | average | yes | 9 of 12 |
| Secret Agent | good | yes | 12 of 12 |
| Covert Agent | good | none to find | 3 of 12 |
| Covert Agent | near-perfect | none to find | 12 of 12 |

That is CAMPAIGN's rule (average wins on Agent, good on Secret, near-perfect on Covert) for the duel. The bot's fights last 5 to 30 seconds; a person will be slower. **The fights on the way to him have not been played by anybody or by a bot.**

## Seen and not seen

Seen in stills by Claude (`artifacts/`, not committed):

- `lair-1.png`: the start: the steel room with Varrick's teal band, the tube dark beyond its doorway.
- `lair-a.png`, `lair-b.png`, `lair-3.png`: the lava tubes: ropy rock, the yellow line at the bed's edge, the lava channel glowing behind its rail, two of the works staff in hard hats, a slab.
- `lair-4.png`, `lair-5.png`, `lair-6.png`: the pump hall (machines with gauges, a crane beam, a man in a boiler suit), the reactor pit (pumps, teal light, a grating floor), the control room (consoles, a wall of screens).
- `lair-d.png`, `lair-7.png`, `lair-8.png`: the mess with stewards in white, the cinema with a newsreel and two watching it, the marble station with a red carpet to the car's door.
- `lair-e.png`, `lair-11.png`: the dining room: pillars, the long table and its chairs, the galleries' boxes over the arches.
- `still-car-stood.png` (21.5 s in): the works car stood at the tubes' platform, yellow with dark windows, on the bed beside the ledge; a man by the sandbags; the lava behind its rail.
- `still-station.png`: the station after the last changes: the cream and teal end of the car in the dark of its tunnel, a red lamp either side of its door, the carpet up to it.
- `still-ride-south.png`, `still-ride-north.png` (16 s into the ride, from `--bay lair.ride`): through the south windows the other car's cream side and a dark figure at its middle window, the lake below; through the north windows the crater's ribbed red wall, the lake, and one spire going by.
- `still-ride-arriving.png` (37.5 s): the far door open on the landing's marble, the rock face dark outside the forward windows.
- `still-dining.png`, `still-corvane.png` (after the ride): the dining room from inside its door; Corvane stood on the north gallery in a black suit and a dark hat.
- `still-sidecave.png`: the side cave: dark, two men and their sandbags under one lamp.

Not seen or heard:

- **Nothing has been seen moving and nobody has played it.** The crater going by, Corvane running between his places, a man in the lava.
- **The works car in motion.** Three stills were aimed at it and none caught it: it is known to the sim's tests (where it is, whom it strikes, that its drawn self is shifted to it) and has never been on screen except standing.
- **The ride's south view is busy**: the other car's side fills the windows and Corvane is a small dark shape in one of them. Whether he reads as a man speaking to you has to be judged in motion.
- **The cuffs.** The pose a beaten Corvane holds is written from the skeleton's angles and has never been looked at.
- **The theme and the eighteen clips** (ten of the radio's, eight of Corvane's) have not been listened to.
- The Tie Clip going off; a party arriving; a technician being freed; the lift's door.

## Short of what was asked

- **"Never in the open."** He stands only at his fourteen places, each beside a pillar, in a gallery's box or inside an arch, but he runs between them across open floor, and fires as he runs. Cover that hides him wholly would be cover he cannot shoot from; he picks places he can see you from.
- **The car as cover.** It fills the bed, so it is cover only for someone on the bed beyond its end, or for sight along the rail. It is not something you stand behind on the platform. And it leaves in five seconds.
- **The car goes through rock.** Between stretches the sim's car passes through the wall the blast door is in; a striped shutter is drawn at each mouth and does not open. In motion that may look wrong at the mouths.
- **The car makes no sound.** There is a line on screen and nothing to hear: no hum, no horn. Nor does the lava or the ride have a sound of its own.
- **The technicians are bolted in, not locked in.** Their doors open to a hand from outside. Freed, each walks to the middle of the room, stands a moment and is gone (by the duct on the wall): the engine's rule for a hostage who is safe where they are.
- **The crater is seen only from the car's windows**, which stands still: the land goes by, the far walls and the two beams do not. Before the car leaves, the rock face it came out of is all that stands behind it; nothing is drawn of the mountain above.
- **The far walls of the crater are flat colour** at their distance in the haze.
- **Corvane on the ride cannot be hurt.** His glass stops every round; a grenade cannot reach him.
- **He leaves by a baize door that is a picture of one**: he walks to it and is gone.
- **Nothing on screen says the choice is there**, as settled. A player who never thinks to holster and walks to the lift has spared him.
- **Hits on him show no flinch**: he does not react to being hit until the last one.
- **No evidence of the offer once made**: `RideOfferHeard` is on the sim and nothing uses it.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| LAIR | Where is the rail, and can you walk it? | A bed three metres wide along the north side, a step down from the ledge, open to the ledge in the tubes and at each platform | "Death on the rail when it comes" wants a rail you can be on. In the tubes it is also the short way past the side cave |
| LAIR | Can the rail get you round a blast door? | No: each stretch's bed is shut off from the next by rock | "One way through." A test shuts each gate in turn |
| LAIR | What is the car's clock? | A pass every 40 s, alternately east and west; three stops of 5 s; 16 m/s | Gavin's 40 s, read as "it comes through every forty seconds" |
| LAIR | Lava: railed or open? | Railed along the ledges; open only at the two slabs you must cross | Falling in while backing away in a fight would be a cheap death on Agent |
| LAIR | What does a freed technician do? | Is safe in their own room, and gone | Nothing to escort through three blast doors; no way to fail it by a stray round later |
| LAIR | How is the ride done? | The car stands still between two stations that are both there; the land goes by (TRAIN's rule); the rock face goes by too and comes round to stand ahead of the car | Rooms do not move. Everything outside is scenery and may lie inside no room |
| LAIR | Can he be killed on the ride? | No: his glass stops a round | A boss with a head would be over at the first window |
| LAIR | What ends the offer? | Any shot of yours on the ride | "Nobody shoots unless you do" |
| LAIR | When is he beaten? | When he has taken three guards' worth, or lost his gun | The gun cannot in fact leave his hand while he fights (he does not flinch); it is a second way in case something else disarms him |
| LAIR | What spares him? | Weapon holstered for 1.2 s within 40 m and in plain sight; or simply leaving. Spared means alive | "Lower your weapon and he goes, shoot and he doesn't" |
| LAIR | Does the lift wait for the choice? | No: it unlocks when he is beaten | "Either way the objective counts" |
| LAIR | How good is he? | Twice a guard's chance to hit (never over 0.8), one and a half times the damage, a round every half second | Measured with the bot until an average player won on Agent and only a near-perfect one on Covert |
| LAIR | The Tie Clip's key | The Gadget button, facing the reader | No detonator is issued, so the key is free; a clip is not a thing you hold |
| LAIR | The pumps' charges | On a clock longer than the mission; no detonator | They are for when the place goes, which is COUNTDOWN's |
| LAIR | Is there an alarm? | No buttons, no cameras | The parties are the answer to you; a rule that fails on an alarm is hard to keep |
| LAIR | Stewards | The pistol and an officer's nerve, in the waiter's white jacket | "Stewards ... in the quarters" |
| LAIR | Who is on the radio? | The usual voice | As CAVES |
| Engine | Two openings one over another on a room's edge | Not allowed: the galleries' boxes and the arches under them take turns along the wall | `Level` refuses overlapping openings whatever their heights |
| Engine | A man cutting a corner back onto a stair | The dining room's flights keep to the outer wall with solid between them and the room | Corvane came down, turned for the room, and walked back up the bottom step |

## Text written by Claude, for Gavin to check

**Place and time:** "Under the volcano" · "0340 hours. The back door is down"

**Briefing**

1. "You are inside. From the back door there is one way through the mountain, and it runs beside their monorail: lava tubes they never finished, then the works, then where they live. Each ends at a blast door, and each door wants a card. Whoever has that stretch has its card on him."
2. "A works car runs the line every forty seconds. While it stands at a platform it is something to get behind. When it is moving, be off the rail. The tubes have lava in them, railed off but for two slabs across it. Do not test either."
3. "The red card opens a platform, and a car from there crosses the crater to Varrick's dining room. Corvane is his dinner guest. He will want to talk first; he always did. Then go through him to the lift."
4. "At Secret Agent clearance and above: Varrick has four launch technicians locked up, one in the tubes, two in the works, one in the quarters. Without them nothing flies. Let them out. At Covert Agent clearance: there are four reactor pumps in a pit under the works. Put a charge on each."

**Notes**

- Marsh: "Edmund wrote to him once. I posted it myself, to a hotel in Vienna, and I have always wondered whether it was read. If you find it, do not open it either. O."
- Quill: "A Kolt, a Halden, a Harrow, four grenades. Four charges for the pumps: they are on a long clock and will keep. And the tie clip. It opens one blast door that you have no card for, blue or amber, once: face the reader and use it. It will not shift the red one; that door was built by somebody who had met me. Pemberton wore the prototype to a wedding. I'd stand further back than you're thinking."

**Objectives:** "Find a red card and open the way to the monorail" · "Free the four launch technicians" · "Plant a charge on each of the four reactor pumps" · "Beat Corvane" · "Take the lift down to the silo"

**Radio, as you come to places:** "You are in. The monorail runs beside you. Be off the rail when the car comes." / "Lava under those slabs. One step off the side and that is that." / "A blast door. It wants a blue card, and somebody on this stretch has one." / "The works. Their reactor pumps are in a pit under this floor." / "Living quarters. The stewards carry pistols. The red card is the one you want." / "That car crosses the crater to his dining room. Corvane will be at the far end of it."

**Radio, as things are done:** "That is the platform. Get into the car." / "All four are out. Nobody is left who can launch it for him." / "Four charges on four pumps. When this place goes, it will go properly." / "It is done. What you do with him now is yours. The lift is behind him."

**Corvane, on the ride** (at 5, 13, 21 and 29 seconds):

1. "Good evening, Sparrow. Forgive the glass. I did not want this to be a short conversation."
2. "Mr Varrick pays me a great deal to stand in his dining room tonight. Take it. All of it. Go home."
3. "Not for your sake. For Edmund's. He taught us both, and he ought to keep one of us."
4. "No? Then I shall see you at table. It is laid for twelve, and we shall not be disturbed."

If you fire: "Ah. That is an answer as well. At table, then."

**Corvane, in the dining room:** as it begins, "Do mind the plates. They are his, and he counts them." · beaten, "Enough. You were always the better pupil. He never told me so either." · let go, "Thank you. His letter is on the sideboard. I never opened it. I knew what it would ask."

**On screen:** "THE WORKS CAR IS COMING: GET OFF THE RAIL" · "STRUCK BY THE WORKS CAR" · "THE LAVA HAS YOU" · "THE CAR IS AWAY: ACROSS THE CRATER" · "THE FAR SIDE: VARRICK'S DINING ROOM" · "THE LIFT IS UNLOCKED" · "NO CARD FOR THIS DOOR: THE TIE CLIP WOULD BLOW IT (GADGET)" · "TIE CLIP SET: STAND WELL BACK" · "THE LOCK IS BLOWN" · "THE TIE CLIP WILL NOT MOVE THIS DOOR: IT WANTS ITS RED CARD" · "MORE OF THEM, FROM THE PLATFORM" · "MORE OF THEM, OUT OF THE CONTROL ROOM" · "MORE OF THEM, DOWN THE CORRIDOR" · "THE HOUSE GUARD ARE COMING THROUGH THE CINEMA". (A freed technician gets the engine's own "HOSTAGE FREED" and "HOSTAGE SAFE" lines.)

**The story's page for mission 15** (not in the story book; the merge puts it there). In the form of `StoryBook.Cases.cs`:

| Field | Words |
|---|---|
| Title | LAIR |
| Report | "In by the back door and through the mountain beside their monorail: the tubes, the works, the quarters. Across the crater by car to Varrick's dining room. Corvane was there." |
| Finding | "The base is built and manned and the launch is hours off. Corvane was beaten at Varrick's own table. The lift goes down to the silo." |
| Margin (Hask) | "He was the tidier of you. I told him so, which was the mistake. H." |
| Noted | "Varrick dines off plates with a mark on them that is not his: a circle, cut by one line." |
| Found (the evidence) | "A letter addressed to L. Corvane at a hotel in Vienna, in Hask's hand, never opened." |
| Riddle (Marsh, if missed) | "A man who keeps a letter he will not read keeps it where he eats. O." |

The evidence is the quest item `lair.letter` (`Lair.Letter`), on a small table at the far end of the dining room's north aisle.

## Shared files touched

Every change is an addition; nothing was reordered or reformatted.

| File | What |
|---|---|
| `src/SilverSight.Sim/GameSim.cs` | One line: `StepHazardsAndRides(input, stepSeconds);` after `StepRadioCues();` |
| `src/SilverSight.Sim/World/LevelDef.cs` | `LevelDef.RailCar`, `LevelDef.DeadlyFloors` at the end of the record |
| `src/SilverSight.Sim/World/MissionDef.cs` | `ObjectiveKind.Duel` at the end of the enum; `MissionDef.Ride`, `.Duel`, `.Bypass` at the end of the record |
| `src/SilverSight.Sim/World/LevelState.cs` | `PropShift` (an array, and its line in the constructor) |
| `src/SilverSight.Sim/Missions/Mission.Judge.cs` | `case ObjectiveKind.Duel` |
| `src/SilverSight.Sim/Actors/Figures.cs` | `FigureState.HeadProof`, and `&& !state.HeadProof` in `ApplyHit`'s head-shot test |
| `src/SilverSight.Sim/Actors/Guards.cs` | One `else if` in `Step`: the duellist's own step |
| `src/SilverSight.Sim/Actors/Guards.Fight.cs` | Two lines in `Fire`: the duellist's hit chance and damage |
| `src/SilverSight.Sim/Gear/LockCheck.cs` | A block: the door a ride opens counts as open once its car can be reached |
| `src/SilverSight.Sim/Bodies/PoseClip.cs` | Seven outfits after `GarrisonOfficer`, and a line in `Outfit.All` |
| `src/SilverSight.Game/Bays.cs` | One line in `BuildRig` |
| `src/SilverSight.Game/Rendering/GearView.cs` | One line: a loose prop is drawn at its `PropShift` |
| `src/SilverSight.Game/Audio/Music.Level.cs` | One line in `ThemeOf` |
| `src/SilverSight.Game/Audio/SoundDirector.cs` | Two `LoadLoop` lines |
| `src/SilverSight.Game/Audio/Voices.cs` | `CorvaneVoice`, its rows in `CastOf` and `OfFigure`, two lines in `AllLines`, and `AddRideAndDuel` |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | Fifteen rows at the end |
| `tests/.../World/FloatingThingsTests.cs`, `SolidThingsTests.cs`, `HouseFrontTests.cs` | `Lair.Bay` added to each list |
| `assets/levels/halcyon.json`, `assets/levels/custom/example.json` | Regenerated (`.\dev.ps1 levels`) for the new fields |

New files: `Sim/World/RailCarDef.cs`, `RideDef.cs`; `Sim/GameSim.Hazards.cs`, `.Ride.cs`, `.Duel.cs`, `.Bypass.cs`; `Sim/Actors/Guards.Duel.cs`; `Sim/Levels/Lair*.cs` (five); `Game/Audio/Music.Lair.cs`; `tools/SilverSight.TextureGen/LairPainters.cs`; `tests/.../Levels/LairTests.cs`, `LairRuleTests.cs`, `LairPlayTests.cs`, `LairRun.cs`; fifteen textures in `assets/textures/generated`; eighteen clips in `assets/voices`.

## What the merge must wire

LAIR is playable by bay and nothing else.

1. **`Cases.Campaign`**: a row for case 15 with `Level = Lair.Bay`, and the `LairLevel` lazy with its two lines in `Cases.MissionOf` and `Cases.LevelOf`, as CAVES has.
2. **`StoryBook.EvidenceItem`**: `15 => "lair.letter"`. **`StoryBook.Cases.cs`**: the page above in slot 15, with the margin Hask's.
3. **The choice.** `GameSim.DuelSpared` is true if Corvane was beaten and is alive when asked; read it at the moment the mission completes (`SimEventKind.MissionComplete`) and save it in the personnel file as a new field, say `CorvaneSpared` (a `bool?`: null until LAIR has been finished on that file; a later play replaces it). COUNTDOWN (R31) wants it as an input for the open door and the hat; the ending wants it for the postcard. `GameSim.DuelLetGo` says whether he was let go by a lowered weapon and not merely left; `GameSim.RideOfferHeard` and `RideShotFired` say whether the offer was heard out. Nothing saves or uses those three yet.
4. **Test lists that look the level up in `Cases.Campaign`**: add `Lair.Bay` to `BuiltLevels` in `BadgeTests.cs` and `DossierLayoutTests.cs` once row 15 has its level.
5. **`LOOKS.md`**: the seven outfits; and it gives the lair's guards a teal of their own, which these are not (they are grey, with Varrick's teal as a tab on the breast and a band on his walls).
6. **`STORY.md` / `CAMPAIGN.md`**: the mission is 15 now; its objectives' words are above. `CAMPAIGN.md`'s balance rule is met for the duel only.
7. **`DECISIONS.md`**: the table above. **`BACKLOG.md`**: "Short of what was asked".
8. **Likely conflicts**, all unions of added lines: `Bays.cs`, `Music.Level.cs`, `SoundDirector.cs`, `Voices.cs`, `PoseClip.cs` (outfits and `All`), `LevelDef.cs`, `MissionDef.cs` (the enum's end and the record's end), `GameSim.cs` (the list of steps), `LevelState.cs`, `TextureCatalog.cs`, `LockCheck.cs`, the three world test lists, and `assets/levels/*.json` (regenerate with `.\dev.ps1 levels` after merging; do not merge by hand). If another level also added an `ObjectiveKind`, keep both and both `case`s in `Mission.Judge.cs`.
9. **Clips**: the eighteen are in `assets/voices`; `--make-voices` keeps them. They were made with the Piper build and models in another session's scratch folder; `THIRD-PARTY-NOTICES.md` already names the models (Corvane's voice is the second guard's speaker, slower and lower).

## Progress log

- 25 Dec 2026, P0: the engine rules (deadly floors, the rail car, the ride, the duel, the bypass) written and compiling; the level laid out in five files; fourteen textures; seven outfits; `--bay lair`. Three tests: it builds and passes the checker, every gate is a cut, a walker goes from the back door to the platform (49 s). Five first stills looked at. Committed.
- P1, P2: ten rule tests. The dining room's galleries re-cut as boxes and walled lengths in turn over two arches a side, because an edge of a room holds one opening at a place whatever its height. `LockCheck` taught the ride's door. Committed.
- P3: the whole mission by a scripted player on all three clearances. Corvane was a punching bag (beaten in 7 s for nothing): he no longer flinches, fires his own rounds standing or running, picks places he can see you from by the walk to them, and is a better shot than a guard. He was also walking back up the stair he had just come down: the flights now keep to the outer wall. Measured with the bot (table above). Committed.
- The theme, Corvane's voice, eighteen clips, the garrison live for three minutes (everyone reaches every post; nobody sees the player at the start, which was moved out of the doorway's line), the world tests' lists, `assets/levels` regenerated. `.\dev.ps1 check` ALL GREEN, 2404 tests. Committed.
- P4: Varrick's car has a skin of its own (cream and teal); the car's end stands in each station's wall with the dark of the tunnel round it; the mouth the cars leave by is dark behind the rock face (it showed the sky's red through the mountain); the crater's haze starts further off; the tubes a little lighter; three stage bays. Nine more stills looked at ("Seen and not seen"). `.\dev.ps1 check` ALL GREEN, 2407 tests pass and one is skipped by design; `artifacts/smoke.png` (the old rig's corridor, as ever, and right) looked at. Committed.

## Feedback

The hostile review and its fixes are in [`R34_LAIR.md`](R34_LAIR.md): several things above (the duel, the car, the numbers on duty, the vests, the technicians) are no longer as written here.

## Result

Open: built, waiting for the merge, a hostile review, and Gavin's play.
