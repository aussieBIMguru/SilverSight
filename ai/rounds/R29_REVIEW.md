# R29: hostile review of six levels, the general pass

*24 Dec 2026 · Unattended · Status: general pass done; six level passes to follow*

## Goal

Gavin agreed the review as one general pass across SHIPYARD, JUNGLE, PRISON, SUMMIT, TOWER and CAVES for faults they share, then one review and fix pass for each level. This file is the general pass: what is shared was fixed here, and what is one level's own is listed for that level's pass.

His words that it starts from: JUNGLE has "some odd trees and sparse texturing/static water texturing that looks a bit ugly" and wants "the water flowing down and better edges to the stage"; and of all of them, "the levels tend to feel a bit too broad/open so you can bypass a lot of them".

## What was looked at

Forty-seven stills, all in `artifacts/` (not committed), guards frozen, taken from this worktree's build.

- SHIPYARD: `r29-sy-spawn`, `-sy-apron`, `-sy-sea`, `-sy-rows`, `-sy-ship`, `-sy-west`, and `r29-after-sy-apron` after the fixes.
- JUNGLE: `r29-jg-spawn`, `-jg-gully`, `-jg-falls`, `-jg-upper`, `-jg-camp`, `-jg-track`, `-jg-edge`, `-jg-hill`, and `r29-after-jg-falls`.
- PRISON: `r29-pr-spawn`, `-pr-block`, `-pr-middle`, `-pr-top`, `-pr-bay`, `-pr-road`.
- SUMMIT: `r29-sm-spawn`, `-sm-lega`, `-sm-legb`, `-sm-terrace`, `-sm-dish`, `-sm-top`.
- TOWER: `r29-tw-spawn`, `-tw-pent2`, `-tw-exec2`, `-tw-trade`, `-tw-lobby`. Six more (`-tw-pent`, `-tw-exec`, `-tw-rec`, `-tw-rec2`, `-tw-street`, `-tw-street2`) were taken from inside a wall and show nothing.
- CAVES: `r29-cv-beach`, `-cv-edge`, `-cv-cave`, `-cv-gallery`, `-cv-chasm`, `-cv-crystal`, `-cv-door`, and `r29-after-cv-edge`.

Not seen: anything moving. Running water is a thing of motion and a still cannot show it; the rule is tested by numbers and has not been watched. TOWER's street, records floor and stairs. No sound was heard.

## Shared faults, and what was done

| Fault | Seen in | Done |
|---|---|---|
| Water never moves | JUNGLE's river and falls, SHIPYARD's harbour, CAVES' sea and tide | A texture can be slid across a mesh (`TexScroll` in `World.fx`, `WorldEffect.SetScroll`, `WaterFlow.Scroll`). `RoomDef.FloorFlow` makes a room's floor run; `SkyDef.SeaFlow` the sea; a tide's sheet drifts by itself. In use: JUNGLE's river runs west at 0.7 m/s and 3.2 m/s over the falls; SHIPYARD's harbour and CAVES' sea run |
| The sea is the brightest thing at night | SHIPYARD (`r29-sy-sea`: teal to a hard horizon under a black sky), CAVES (`r29-cv-edge`) | `SkyDef.SeaTint`, the light on the sea. Set for SHIPYARD and CAVES; white (as before) everywhere else, so PLATFORM is unchanged |
| A hold has no clock | PRISON's shutter, CAVES' fuse on the back door, any charge on a fuse | `GameSim.Waiting`: read off a slow door on its way up or a burning fuse, and shown top middle as "SHUTTER 1:02" or "CHARGE 0:31", red in its last ten seconds. No level asks for it |
| Parties step out of thin air | Any `PartyDef` whose men are placed within sight of where the player triggers them | A party waits while the place it would appear is within 40 m, in view and in a clear line, for 8 s at most (`GameSim.PartyInView`) |

Tests: `SharedRulesTests` (five). 2169 pass.

### Looked at and not done here

- **Stage edges.** Every outdoor level ends in a flat wall of one texture with fog in front of it. No one helper serves a quay, a jungle, a mountain and a beach; each is listed under its level below.
- **Trees.** Only JUNGLE has them. They are a trunk with slab canopies, which reads well enough in the mist (`r29-jg-track`); what looks odd is the leafy cubes stood on top of the rock walls (`r29-jg-spawn`, `-jg-upper`). JUNGLE's pass.
- **Sparse texturing.** Real, but it is a different texture and a different surface in each level. Listed per level.
- **Two radio-voice fields** (D-162, `MissionDef.Handler` and `RadioVoice`). Folding them renames clips that are already made, and needs the speech program. Left.
- **`Voices.cs` duplicate lines.** Looked: there are none now.
- **JUNGLE's stations for the commandos, checker warnings.** Each level's own.

## Decisions to log

| Round | Question | Decision | Why |
|---|---|---|---|
| R29 | How does water run? | The texture slides in the shader; the mesh stays put. A room says which way its floor runs | One rule serves a river, a fall, a harbour, a tide and the sea, and costs nothing when unused |
| R29 | How is a hold's clock asked for? | It is not: the screen reads slow doors and burning fuses itself | PRISON and CAVES got one without being touched |
| R29 | How long may a party wait to be out of sight? | 8 s, and only inside 40 m | Long enough to turn away; short enough that staring is not a way to stop them coming |
| R29 | SHIPYARD's sea light, flows, JUNGLE's river speeds | First guesses, set here so the rules are in use | Each level's pass may change them |

## The six levels: each one's own faults

Most damaging first. Each ends with what can be bypassed.

### SHIPYARD

Gavin: "i generally sniped without drawing any attention regardless"; rain too loud; thunder not seen or heard (all three fixed in R23's Feedback). Short of what was asked: the quay is 204 m not 300, the high road is a shed roof, the silencer is a second rifle, Hask walks.

1. **It is a wide, flat, empty slab.** `r29-sy-apron` (46, 52): a 60 m deep quay of one paving texture with a crate every thirty metres. Nothing makes the apron a place: no bollards, tracks, puddles, stacked pallets, parked machines.
2. **The sky is black and there is nothing beyond the level.** `r29-sy-spawn`, `-sy-ship`: no far shore, no lit town, no other ships, no horizon glow. The freighter is a white box with dots (`r29-sy-ship`, from 185, 44).
3. **The container lanes are dark red planks with nothing in them** (`r29-sy-rows`, 100, 24): no numbers, no doors, no variety of colour, and too dark to read.
4. The first view (`r29-sy-spawn`) is a parapet and a dark blur; the cranes do not read as cranes from the start.
5. The harbour water beside the quay is still a flat sheet with a hard edge at the wall: no wash, no piles, no wet line.

**Bypass.** The whole quay. On Agent only the tracker is asked for: the shed roof along the north and the dark lanes take you to the ship past every nest and patrol, and none of the five nests has to be cleared below Covert. The level is broad (204 by 60 m, open) and the nests are a set of optional targets, not a road. It wants gates: stretches that cannot be crossed until the nest over them is down.

### JUNGLE

Gavin: "its a bit weird being able to get to the other side of the door pre letting in the commandos"; wants it "slightly more linear, possibly even some snipers or people on machine gun turrets"; "the water flowing down and better edges to the stage"; "some odd trees and sparse texturing". Short: the commandos stand in the open on fixed lines, the towers are lights with nobody in them, foliage stops nothing, the ending has no picture.

1. **The river is a trench of boxes.** `r29-jg-spawn`, `-jg-gully`, `-jg-upper`: straight rock walls with flat tops and leafy cubes stood on them, a flat dark floor. It runs now, but it has no banks, no reeds, no fallen trunks across it, no boulders in it, no bend.
2. **The falls are a ramp.** `r29-jg-falls` (80, 74): a sloped strip of texture between two square rocks. It wants a drop, white water at its foot, spray, wet rock.
3. **You can walk round the gate.** Three ways into the camp (drain, hill and wicket, cave) all reach the inside of the gate before it is blown, which is what Gavin called weird. One way in, and the gate as the only way the second half begins.
4. The river and the track run side by side from the landing to the camp: whichever is taken, the other's soldiers are never met.
5. The edges are a palisade or a wall with mist in front (`r29-jg-edge`, `-jg-hill`): passable in mist, but the bushes are cubes of brick-like leaf.
6. The camp (`r29-jg-camp`) is the best of it, and is sparse: a parade ground of plain mud.

**Bypass.** Half of everything before the gate (river or track, not both), and the gate itself. Broad: 200 by 92 m with two parallel roads.

### PRISON

Not played. Short: the meal guard is already in the cell with the door open, nothing keeps you in the bay for the hold, the other prisoner is silent, Hask does not open the last door, "stamped on the cell lock" is not in.

1. **Three floors of the same corridor.** `r29-pr-block`, `-pr-middle`, `-pr-top`: the same concrete, the same lamp, the same blue doors on all three. Nothing says cells, then offices, then quarters. Each floor needs its own walls, floor, light colour and furniture.
2. **The first view is black.** `r29-pr-spawn`: the cell is too dark to see the door, the bunk or the brick.
3. **The end is a blank wall.** `r29-pr-road` (66, -1): the mission ends "out into the snow" facing a concrete wall under one lamp. No snow, no road, no gate, no night sky worth the name.
4. The shutter takes 75 s to open though the level says a minute (`Prison.ShutterSeconds` is 60): the count on screen now shows it. Say which is meant.
5. The loading bay (`r29-pr-bay`) is the one room with character; it has almost no cover for a hold against twelve.
6. A bot on Agent: "average" won 1 of 3 on the cells' floor alone. With 33 on duty and 21 more coming it is likely too hard at the start, when you have one taken rifle.

**Bypass.** None found: the card gates hold. It is the most linear of the six. The fault is the other way: nothing to choose, and nowhere to breathe.

### SUMMIT

Not played. Short: the road is about 250 m and a bot runs it in 88 s, one snow shed, the gates are open frames, the dome is a square room, Ellery can be reached before the dish.

1. **There is no mountain.** `r29-sm-lega`, `-sm-legb`, `-sm-terrace`: flat grey slabs between flat grey walls. No drop beside the road, no rock, no peaks beyond, no view down to where you started. It could be a car park in fog.
2. **Snow is a strip down the middle.** The same stills: the road's centre is white and everything else is bare grey concrete in a blizzard. Walls, roofs, sheds and crates want snow on top.
3. **The dome is a stepped pyramid of boxes** (`r29-sm-top`, 37, 114) and the dish a slab on a mast. The one thing the level is named for does not read.
4. The station you start in (`r29-sm-spawn`) is an empty room: no cable car, no cable, no wheel.
5. Too short and too easy to run: 88 s empty. Each leg wants a reason to stop, which the marksmen and breakers only give on the last terrace.
6. Ellery before the dish: the mission then stands waiting. Shut the dome until the dish is down.

**Bypass.** Nothing can be skipped, but everything can be run past: nothing blocks the road but men, and a whiteout every half minute hides you from all of them.

### TOWER

Not played. Short: the lifts are doors drawn on a wall, no new textures, cover is desks at 0.78 m, the street and stairs were never seen.

1. **Every floor is a few small dim boxes.** `r29-tw-pent2`, `-tw-exec2`, `-tw-trade`, `-tw-lobby`: 34 by 14 m cut into three rooms a floor. A trading floor is one big room of desks; a lobby is tall and has a front. Neither reads.
2. **No windows where it matters.** The skyline is the best thing in the level (`r29-tw-spawn`, the roof) and from inside it is all but gone: one dark pane in `-tw-exec2`. An office tower at night is glass and the city.
3. **The loud half has nothing to hide behind** and no room to fight in: 15 armed men come up stairs into rooms ten metres across.
4. The lifts do nothing at the trip. The moment the level turns is a line of text.
5. The roof is bare slabs (`r29-tw-spawn`): no plant, no helicopter that dropped you, no door that says way down.
6. The street, the building's front and the stairs have never been looked at by anyone. Look first.

**Bypass.** None by route: the stairs alternate ends. But the quiet half can be skipped by simply shooting: nothing on the top floors makes quiet worth it below Covert.

### CAVES

Not played. Short: the bridges are causeways you cannot fall from, the walls are stepped boxes, the tide kills by drowning not by shutting the way, the torch is on a key, the garrison wear grey.

1. **The first screen is black.** `r29-cv-beach`: you land with the torch off and see the HUD and nothing else. `-cv-cave`, `-cv-gallery`, `-cv-door` are the same with a smudge of lamp. Start with the torch on, and give every stage enough of its own light to show its shape with it off.
2. **Nothing reads as a cave.** `r29-cv-chasm`, `-cv-crystal`: where anything shows, it is flat walls at right angles. No stalactites, no sloping roof, no rubble, no narrowing.
3. **Under the torch near things burn white** (the round file's own note), so on is too bright and off is nothing. The torch's strength and fall-off want another go.
4. The beach (`r29-cv-edge`): black sand to a line and then the sea. No boat you came in, no surf line, no rocks, no cliff seen from the water.
5. The chasm cannot be fallen into, so the one dramatic place in the level is a corridor with ropes.
6. The hold at the door is a 45 s fuse with two parties: now counted on screen. Whether two parties in a black room is a fight or a guess has not been tried.

**Bypass.** None by route: twelve stages in a line, four dead-end side caves. With the torch off you are all but invisible (sight is cut to `DarkSightMetres`), so the whole level may be walked through in the dark past everyone. Try it.

## Result

Shared fixes are in and tested. The six lists above are for the six level passes; nothing in them has been started.
