# R19: EMBASSY

*Started 24 Dec 2026 · Milestone: M10, mission 5 of the twelve (CAMPAIGN 5) · Unattended, built on its own branch (`r19-embassy`) alongside VIENNA and SAFEHOUSE · Status: Play-test*

## Goal

Mission 5 as a base level: an embassy's residence on the night of a reception. You are a guest with a camera and a bug. Photograph the ledger in the study safe upstairs and leave.

## Settled questions (24 Dec 2026)

From `ai/proposals/NEXT_THREE_OPTIONS.md` and what Gavin said while it was being built.

| Question | Gavin's answer |
|---|---|
| Layout | A, the residence: party downstairs, private rooms upstairs, kitchen and cellar below |
| Cover | Guest downstairs, intruder upstairs and below stairs; a waiter's jacket makes the service areas safe |
| What you carry | Nothing in; a silenced pistol hidden in the cloakroom. Loud is allowed |
| Guests and staff | The TRAIN limit: 5, 3, 0 killed by you |
| Music | "a waltz/DnB beat like track that can shift into a higher octane flavour if under fire" |
| Site photo | One establishing still, saved as `assets/photos/embassy.png` |
| Finish | "You are only finished once the level plays and looks well"; every room must read as what it is, and not look sparse or under-populated |

## What was built

**The level** (`Embassy.cs` and five partial files; bay and id `embassy`): 135 rooms, 481 props, 13 guards and 6 more on the alarm, 70 guests and staff, 43 seats.

| Where | What is there |
|---|---|
| The drive | Start. Five cars, two chauffeurs, a doorman under the portico, a couple just arrived, the gate with two guards. **One way out** |
| Hall | Marble floor, chandelier, the grand stair straight ahead, security by the door and at the stair's foot |
| Cloakroom | Counter, attendant, racks and hats. **The pistol** behind the last rack |
| Smoking room | Fire, armchairs, a card game, bookcase. **The safe's combination** on the drinks cabinet |
| Dining room | A long table laid, two chandeliers, sideboard, guests seated, a waiter on a round to the kitchen |
| Pantry | Between hall and dining room. **The back stair** goes up from it |
| Ballroom | About 30 people: groups, two couples dancing, a four-piece band, a bar and barman, a buffet, chairs along the wall you can sit on |
| Terrace, garden | Tables, a railed edge with flower beds and two flights of steps, fountain, hedges to duck behind, statue, pavilion. **The trellis** up to a balcony |
| Service corridor, kitchen | **The waiter's jacket** by the linen cupboard. Ranges, a hood, worktops, five staff. Doors to the garden and down to the cellar |
| Wine cellar, lane | Racks, cases, **the box the cameras run from**. The staff door to a sunk lane. **The other way out** |
| Gallery | The length of the house upstairs: pictures, a camera, a man walking it |
| Study | Desk, books, **the safe and the ledger**, a camera |
| Office | The ambassador's desk and **telephone**, the house's flag, a camera, his own man sat by the door |
| Guest rooms | Two. The east one has the balcony the trellis reaches |

- **Three ways up:** the grand stair (lit, a man at its foot whose round takes him away from it); the back stair off the pantry; the trellis from the terrace.
- **Mission:** photograph the ledger; (Secret) bug the telephone; kill no more than 5, 3, 0 guests and staff; (Covert) never be challenged; leave by the gate or the lane.

**Engine rules it needed**

| Rule | Where | Numbers (first guesses) |
|---|---|---|
| **A camera.** Carried as kit, and held like the kettle: the trigger is the shutter. It photographs a marked spot in front of it. Use held at the spot does the same. | `ItemKind.Camera`, `Arsenal.Camera`, `Devices.Photograph`, `GameSim.Cover.cs` | 24 frames; 2.5 s by Use; reach 2.2 m |
| **Something kept behind something.** A spot can name a safe or lock that must be open before it can be worked. The ledger stays in the safe. | `DeviceDef.Behind` | |
| **The cover has a name.** GUEST here, PASSENGER on the train; a uniform found in the level has one too (WAITER). | `MissionDef.CoverName`, `UniformName`, HUD | |
| **A second list of places out of bounds,** used from the moment a uniform goes on. | `MissionDef.UniformRestricted` | |
| **Never be challenged.** Broken the first time a guard who can see you is suspicious enough to come over, or spots you. | `AvoidRule.Challenged`, `Guards.Challenged` | |
| **In a cover that holds, your footsteps are nobody's business.** While disguised with nothing odd about you, guards are not told of your feet. | `GameSim.Noise.cs` | |
| **Civilians with somewhere to be.** A civilian can walk a round of pads and stand a while at each. | `FigureDef.Round`, `People.Round.cs`, `LevelBuilder.Stroller` | 1.25 m/s; 7 to 11 s a stop |
| **Lit windows.** Scenery in a texture named `*_glow` is drawn at its own brightness. | `LevelView`, `RoomMeshBuilder.GlowSuffix` | |

**Also:** 25 textures (papered wall, parquet, marble, carpet, plaster, stone, gravel, lawn, hedge, bookshelf, wine rack, lit window, brass, polished wood, three pictures, two doors, a flag that is no country's, evening suit, red dress, waiter's jacket and their cloths); five outfits (guest, guest_dark, evening_dress_red, waiter, security); the theme; one radio line voiced; case 5 on the desk; `assets/photos/embassy.png`.

**The theme** (`Music.Embassy.cs`): a waltz at 174 beats a minute, which is also a breakbeat's pace. Calm: bass on the one, plucked chords on the two and three, vibraphone tune, strings, and under it a rolling sub-bass and ticking hats. Under fire: kick and snare breaking every bar, sixteenth hats, a growling bass, brass on the two and three, the tune an octave up on a lead. Sixty-four bars; the tune opens with the game's motif stretched into three.

## Done when

- [x] The level builds with no trouble and the checker finds nothing wrong
- [x] The three ways up each join up; a bot climbs the trellis
- [x] Hands empty downstairs nobody challenges you, on Agent and on Covert, and a chair can be taken
- [x] Upstairs you are challenged; that fails Covert's rule and no other
- [x] The jacket makes the kitchen safe and leaves upstairs barred
- [x] The combination opens the safe; the ledger is photographed, by Use and by the shutter; the telephone is bugged
- [x] The limit is 5, 3 and 0
- [x] A bot plays the whole mission twice: front door, grand stair, gate; and ballroom, trellis, back stair, kitchen, cellar, lane
- [x] Every man on a round walks it; a guest standing on the drive is left alone
- [x] It is case 5 on the desk
- [ ] Played by anyone

## Progress log

**24 Dec 2026, one sitting.**

- First build walked and passed its checks with existing textures. Stills showed a blank stone wall for a house, rooms too dark to read upstairs, bookcases that were crates and a ballroom lost in grey fog.
- **Look pass 1:** a face for the house (lit windows on both storeys, portico, floodlights), new wall, floor and ceiling textures, warmer indoor fog, brighter night.
- **Look pass 2, after Gavin's "does it look sparse":** chandeliers, pictures, a bar, the band's corner, a laid table, kitchen hood and pots, wine racks, desks in use, a flag, five cars, a statue and a pavilion; 40 more people; the terrace given a railed edge with steps.
- Chandeliers hung under their lamps threw the rooms into shadow: the lamps now hang below them.
- Furniture in the door texture looked like doors: a polished wood texture replaced it.
- **A bot's entrance on Covert failed "never be challenged" before reaching the ballroom.** The cause was general, not this level's: a disguised player's footsteps still drew every guard in earshot. Fixed in the engine (see the table), which also applies to BARRACKS and TRAIN.
- Four civilians were given rounds to walk so the party moves.
- **Play-test, 24 Dec 2026:** small talk, the trellis made visible, and a second climb by ivy to a new west balcony. See "Feedback". Check green: 0 warnings, 1605 tests, smoke OK.

## Not seen, not played, not heard

**Seen as stills (about 45, in three passes):** the drive from four places, hall from the door and from the landing, cloakroom, smoking room, dining room, ballroom from both ends, pantry and back stair, service corridor, kitchen, wine cellar, lane, gallery, study, office, a guest room, the balcony's view of the garden, terrace, garden; the HUD's GUEST label with the camera in hand; the dossier's first page; the desk.

**Not seen:** anything moving (the strollers, the guards' rounds, a door opening); the trellis from close to; the cellar stair; the photograph being taken; the WAITER label; the red dress and the waiter's jacket close up; steam, obviously.

**Not played by anyone.** A bot walks it with the guards sent away; nobody has tried to get up a stair past a live guard. Whether three ways up is one too many, whether 13 guards is heavy enough, and whether the cameras are fair are all unknown.

**Not heard:** the theme, calm or tense. Measured only: calm and tense are one length, neither clips, tense is more than 1.25 times as loud.

**Short of what was asked or agreed:**
- **Guests do not react to you** except to a gun. Nobody notices a guest coming down the private stair.
- **The safe shows no ledger.** It opens; the prompt changes to PHOTOGRAPH; nothing is drawn inside it.
- **The windows are one-way.** Lit from outside; from inside there are curtains where they would be.
- **Seated women:** none. A long dress and the sitting pose do not go together yet, so every seated guest is a man.
- **Only four people walk about.** The rest stand in their groups.
- **No dance.** The two couples face each other and stand.
- **The waiter's jacket** is drawn as the folded greatcoat BARRACKS uses for any uniform.
- **The camera in the hand** is a small black box over a sleeve; no flash, no click of its own.
- **Loud is allowed but untried:** no bot fights here.
- **The level JSON** (`assets/levels`) is not regenerated on this branch, as asked: two tests that compare it fail until `dev.ps1 levels` is run after the merge.

## Decisions to log

1. EMBASSY's layout within Gavin's choice of A: the order of rooms, the back stair leaving from the pantry rather than the kitchen, the trellis reaching a guest room's balcony, the lane sunk a storey below the garden. (Claude)
2. The pantry is not out of bounds to a guest (it is the way to the dining room); the back stair itself is.
3. The combination is on the smoking room's drinks cabinet; the pistol behind the cloakroom's last rack; the jacket in the service corridor, which a guest has to trespass a few steps to reach.
4. The camera is both kit and a held tool, so the loadout is not empty: an empty loadout means "everything" to the bays.
5. "Never be challenged" is stricter than "never be seen": it breaks at suspicion, not certainty.
6. **Footsteps mean nothing while a cover holds** and nothing about you is odd. This changes BARRACKS and TRAIN as well. Without it no cover among people could work on Covert.
7. Plain-clothes security are officers (pistols, and twice as quick to doubt a cover); the uniformed guard outdoors are soldiers.
8. Glowing windows are a naming rule (`*_glow`), not a new field.
9. Civilians can walk rounds: a general rule, used here for two waiters and two guests.
10. No dinner-jacket silhouette anywhere: guests wear a dark suit with a white shirt front, as figures in the level only.

## Shared files touched

| File | Change |
|---|---|
| `Bays.cs` | One line: the `embassy` bay builds `Embassy` |
| `Screens/Cases.cs` | Case 5 has its level: four lines |
| `Audio/Music.Level.cs`, `SoundDirector.cs` | `ThemeOf` knows `embassy`; its two loops are loaded |
| `Audio/Voices.cs` | EMBASSY's radio lines are among those voiced |
| `Art/GunModels.cs` | A `camera` model |
| `Hud/HudState.cs`, `HudRenderer.cs` | `CoverLabel`; the disguise line is the label plus the fault |
| `Rendering/LevelView.cs`, `RoomMeshBuilder.cs` | Glow scenery is not baked |
| `World/LevelDef.cs` | `FigureDef.Round` |
| `World/LevelDef.Gear.cs` | `ItemKind.Camera`, `DeviceDef.Behind` |
| `World/MissionDef.cs` | `CoverName`, `UniformName`, `UniformRestricted`, `AvoidRule.Challenged` |
| `World/LevelBuilder.cs` | `Stroller` |
| `Missions/Mission.cs`, `Mission.Judge.cs` | The challenged rule |
| `Actors/Guards.Disguise.cs` | `Challenged` |
| `Actors/People.cs` | Two fields and one branch for rounds |
| `Gear/Devices.Inventory.cs`, `Devices.Plant.cs` | The camera |
| `Weapons/WeaponDefinition.cs` | `Arsenal.Camera` |
| `Bodies/PoseClip.cs` | Five outfits |
| `GameSim.cs`, `GameSim.Noise.cs` | Tool dispatch, the uniform's list, footsteps under cover |
| `TextureCatalog.cs`, `TextureGenTests.cs` | 25 entries; the count's upper bound raised to 160 |

## First hostile review (24 Dec 2026)

A fresh session that did not build the level reviewed it with guards and cameras live (66 stills, a probe that walked each route thirty times). Its verdict: "not acceptable as it stands... the mission does not work as a cover mission". What was done, on branch `fix-embassy-1`:

| # | Finding | What was done |
|---|---|---|
| 1 | Security shoots a guest dead for standing near them (challenged in 1.6 s on Covert, dead in 8) | **A cover among strangers is now its own rule** (`MissionDef.CrowdCover`, set here and on TRAIN). Nearness alone never builds a guard's doubt. Somewhere you may not be, unarmed, a guard first says so ("This part is private. Back the way you came, please."), holds his fire for `TrespassWarnSeconds` 6, and lets it drop if you go; only if you stay in front of him is he certain. Each man warns once. BARRACKS' uniform keeps the old rule: a soldier among soldiers can be known as a stranger up close. Tested at five spots on Covert for 90 s each |
| 2 | Any alarm ends the cover for good | Under a crowd cover an alarm ends it only once someone has **seen you for what you are**. A camera's alarm sends men upstairs; a guest on the drive is still a guest. Tested |
| 3 | The gallery camera cannot be passed; nothing says cameras or the breaker exist | The camera is at the office end looking west: a narrow eye (16 degrees) that sweeps wall to wall in 9 s and reaches 12.5 m. The stair head, the guest rooms' doors, the passage and the study's door are all outside it; the office's gallery door is inside it and has to be timed, or reached by the back landing. The briefing and Quill's note say there are cameras and that the box is in the wine cellar. Tested with the cameras live |
| 4 | Agent is a 33-second unarmed sprint | The study is **locked**; its key is on the desk in the office (the door opens by hand from inside). The safe takes 6 s with the combination and the ledger 7 s to photograph; one press of the shutter no longer does it ("MANY PAGES: HOLD USE"). Par is 200 s, from the measured runs below. A sprint test asserts the old dash no longer finishes |
| 5 | Covert looks impossible with the telephone | The ambassador's man sits at a wireless with his back to both office doors. Proven: see the windows below |
| 6 | Covert routes 0 of 30 clean | The passage is no longer walked (its man now stands at the head of the grand stair, watching it); the terrace man's east post is 4.4 m short of the trellis and he turns his back on it; the garden man no longer comes to the kitchen door; the gallery is lit at the office end and dark at the study's; the gallery man looks at the office door, not back down the gallery, when he stands at its east end |
| 7 | The jacket is unobtainable and worth nothing | It hangs two steps inside the service door off the ballroom. In it the kitchen, corridor, cellar, **back stair and back landing** are yours (the proposal's "service stair, staff only"). The kitchen is now on security's round: a guest there is told to leave, a waiter is not looked at. A guest can no longer stroll to the breaker |
| 8 | The safe wall is too dark | A picture light over the safe and a brass surround. **Still nothing drawn inside the open safe** |
| 9, 10 | Back stair, cellar stair and cellar black | A bulkhead lamp on each stair; cellar lamps at head height in the aisles; cellar ambient raised |
| 11 | The kitchen reads as a bunker canteen | White tiled walls (`wall_tiles`), an iron range (`range_front`), a wooden table, a dresser, laid places; filing cabinets (`filing_cabinet`) in the office and study; plaster, not concrete, in the corridor and pantry; no ammunition-crate texture left in the house |
| 12 | Two guests inside each other at the bar | Moved |
| 13 | Lamps hang in mid-air | The gate's lantern hangs from an iron arch between the piers; the smoking room's stands on a table; the drive and garden lamps are on standards |
| 14 | The trellis is a steel ladder; the balcony has no front rail | A `trellis` texture and a climber behind it; rails either side of the gap |
| 15 | The grand stair's dado climbs in saw-teeth | Plain plaster on the stair's walls |
| 16 | Guests cower where they stand; reserves appear in view on top of the exit | Frightened people **run for a refuge** (`MissionDef.FleeTo`: the drive's corners, the far garden, the ends of the dining and smoking rooms) and go down there; 30 of 31 standing in the ballroom leave it. Seated people still cower in their chairs. Reserves wait in a lodge by the gate and a shed off the lane, each behind a shut door, neither of them the way out |
| 17 | The band is not a band | A dais; a grand piano with keys and a raised lid; a bass and a cello; music stands |
| 18 | Four walkers among seventy | Eleven now: two waiters circling the ballroom, a couple to the terrace and back, a man between the smoking room and the bar, a pacing chauffeur, a maid; six more standing in the garden and on the drive |
| 19 | Sparse rooms | Study (fireplace, globe, map table, rug, pictures), office (rug, sofa, low table, curtains, his man's wireless), passage (runner, chairs, pictures), guest rooms (curtains, rugs, bedside lamps, chairs), pantry (china, plates), corridor (notices, bells, mop), cloakroom (coats on rails, a ticket board), gate (leaves, sentry box), drive (lamp standards), garden (water in the fountain, path lanterns), lane (wheels and a windscreen on the van, a bicycle), ballroom (pilasters), east face (windows), a roof |
| 20 | The combination says only "COMBINATION"; the pistol is in plain view; "DEAD DROP" | "COMBINATION 22-9-35: THE STUDY SAFE"; the pistol is in the corner behind the last two racks with cases under the coats (no line of sight from the door or the counter: tested); "TAKEN: HALDEN S" |
| 21 | Sitting is never useful | True now that nearness is harmless. Hask's note no longer promises it. Seats remain, for the look of it |
| 22 | Leaving after an alarm is the reserves' spawn | Fixed with 16 |
| 23 | No locked doors | The study's |
| 24 | The back stair leaves from the pantry, not the kitchen | **Kept in the pantry,** and made the waiter's way up, which is what the proposal's stair was for. Moving it to the kitchen meant rebuilding the east end of the ground floor |
| 25 | Text | "Close the safe" gone; the jacket says "WAITER'S JACKET: THE STAFF'S ROOMS ARE YOURS"; "THEY KNOW YOUR FACE NOW" only when someone does; Quill's and Hask's notes true to the level. "TAKEN: LEDGER PHOTOGRAPHS" after "PHOTOGRAPHED" is left |
| 26 | Standing rules | The house flag is redesigned (teal, a cream band at the hoist, a gold eight-pointed star): the gold ring on red could be misread across a room. The site photo was retaken with no figure in evening dress in the foreground |
| 27 | Tests that sent the guards away | `EmbassyLiveTests` (13) and `EmbassyCovertTests` (2) run with everyone and everything live |
| 28 | Nits | The tub is out of the archway; panelled and baize doors, no portholes; plates are plates. **No rope on the stair posts:** a rope would close the stair |

**Covert, proven** (`EmbassyCovertTests`: a scripted player, nothing frozen, moved or sent away; ledger, telephone, nobody hurt, never challenged, out by the gate):

| Way up | Time | The windows it uses |
|---|---|---|
| Back stair, as a waiter | 140 s | The jacket: when the service man is in the kitchen (about 8 s in every round). The office: any time, behind his man's back, crouched. The gallery: leave the passage when the gallery man has passed it going east (he needs 7 s to his post and stands 4 s looking at the office door: about 11 s, and the study's end is dark). Out of the study: when he has passed the stair head going east again |
| Trellis | 147 s | After the breaker, out by the kitchen's garden door. Up when the terrace man is walking west and the garden man is more than 16 m off (waited 0 to 40 s). Out of the guest room behind the gallery man, as above; round by the passage and the back landing to the office |

Both runs cut the cameras first. Without that the office's own camera has to be timed, which no test does. The grand stair is the watched way and no clean run of it is claimed.

**Engine files touched, and what changed for each level's cover:**
- `MissionDef.cs`: `CrowdCover`, `FleeTo`, `UniformTaken`.
- `Guards.Disguise.cs`, `Guards.Alert.cs`, `Guards.Sense.cs`, `Guards.HoldUp.cs`, `GuardState.cs`, `GuardTuning.cs`, `GuardLines.cs`: the crowd rule, the warning, the cover surviving an unseen alarm.
  - **EMBASSY and TRAIN** (`CrowdCover`): nearness never gives you away; trespass is warned once per man; an alarm ends the cover only after someone has spotted you.
  - **BARRACKS** (no flag): exactly as before. Within 2.5 m for 8 s is noticed; no warning; any alarm ends it.
- `People.cs`, `People.Walk.cs`, new `People.Flee.cs`: fleeing.
- `GearView.cs` (Game): a uniform that is not a soldier's is drawn as a white jacket hung at shoulder height. The folded coat and fur cap on the corridor floor read as a head lying there.
- `Devices.cs`, `Devices.Plant.cs`, `Devices.Inventory.cs`: `UseSeconds` honoured by a safe opened with its combination and by a photograph; pick-up messages.
- `Voices.cs`: the three warning lines are voiced.
- `TrainTests.cs`: one assertion changed (a passenger stood beside a soldier is no longer spotted; one with a pistol out is).

**Stills after the fixes (51, each looked at):** gate, drive from three places, front, hall twice, cloakroom twice, smoking room twice, dining room, pantry, ballroom four times, corridor twice, kitchen twice, lobby, cellar twice, lane, shed, back stair, back landing, grand stair from above and below, gallery from both ends, study three times, office twice, passage, both guest rooms, balcony, trellis, terrace, garden twice, south and east faces, the roof from above, lodge.

- Reads well: the front by night with its lit windows and porch, the hall, the dining table with its places laid, the ballroom (full, band on its dais), the tiled kitchen, the cellar racks, the terrace and garden, the study and office.
- Fixed from the stills: the jacket on the corridor floor (now hung, white, re-shot); the site photograph (retaken from the drive at an angle: the house fills it, the only figures are small and in the middle distance, no lamp in the air).
- Still weak, left: upstairs rooms are dim away from their lamps (kept: the dark is what the Covert route uses, but the guest rooms and passage could take one more lamp each); the gallery's west end is near black by design; the roof from above is one plain dark slab; the east face is a plain wall with few windows; the lodge and shed are bare boxes with a bench; four of the stills were badly aimed (inside the stair-head man, nose against the coats, a cabinet top, the shed's door) and show little.
- The flag was only checked as a texture and as a small banner over the porch.

**Not seen after this pass:** anything moving: a warning given, guests running, a wave leaving the lodge, the camera's sweep. **Not played by anyone.**

**Left undone:** nothing is drawn inside the open safe; no rope or sign on the grand stair; the back stair still starts in the pantry; guests react only to a gun or a shot, not to a waiter where a guest should be or to running; sitting does nothing (the notes no longer promise it); the office camera's timing has no test; no clean Covert run of the grand stair.
## Feedback

### Play-test, 24 Dec 2026 (Gavin)

His words, each point as he wrote it:

1. "Embassy: not sure if worth having some guests randomly say lines to you if youre near them, like the cloakroom guy, random npc lines for idle chit chat here and there etc."
2. "The general addition of doodads and objects worked well, levels feel more vibrant"
3. "ALSO ITD BE COOL TO HAVE VINES YOU CAN CLIMB OUTSIDE EMBASSY TO CLIMB UP TO THAT LEVEL MAYBE AS ANOTHER ROUTE"

| # | Kind | What happened |
|---|---|---|
| 1 | New idea, asked for now | **Small talk**, as a general rule any level can use (`MissionDef.SmallTalk`, `People.Talk.cs`). Someone with lines says one when you have stood within 2.4 m of them for 0.7 s, in their room, walking or still, hands empty, not crouched, cover unbroken and nothing odd about you, no alarm, and no guard looking for anyone. The same person not again for 40 s; nobody else for 9 s; never the line they or anyone said last. One shot or one fright anywhere ends it for the evening. The choice is seeded from the sim's seed. Shown and heard the way a guard's talk is: the subtitle line, and a clip in one of the four guard voices for a man. **32 lines** in ten groups: guests (men, women), people sitting, the smoking room, the dining room, the ambassador, the waiters, the cloakroom attendant, the band, and the kitchen (said only to someone in the waiter's jacket). Three are worth hearing: the smoking room's about the brandy, the attendant's about what is left behind the coats, and the waiters' and a guest's about the upper floor being private. The cloakroom man had no line before this; he has four now. |
| 2 | Praise | Recorded. Nothing changed. |
| 3 | Design change | **There was already a trellis** from the terrace to the east balcony, and it could not be seen: green laths on a dark hedge slab against a stone wall at night (still: a black rectangle). Two things done. **It can now be seen:** the laths are painted white and the slab behind is a new cut-out `ivy` texture. **A second climb:** old ivy at the terrace's west end goes up to a new balcony on the west guest room, whose door is across the gallery from the study's. Its foot is under the terrace lantern and beside where the terrace man turns at the west end of his round; its head is out of bounds to a guest and to a waiter. The dossier's second paragraph names both. |

**Tests added:** `EmbassyTalkTests` (4: the attendant speaks, waits, never repeats; a group speaks one at a time with the gap; nobody talks to someone crouched, trespassing, brushing past, after an alarm or after a shot; the same seed says the same things and every man's line has a clip named for his voice). `EmbassyTests.TheIvy_IsClimbedFromTheTerraceToTheWestBalcony_AndComesInOppositeTheStudy` (a guest at the foot, an intruder at the head, up, in, across to the gallery, and down again; a guard's route to the balcony exists). `EmbassyCovertTests.Covert_ByTheIvy_...` (the whole mission on Covert with everyone live, by the ivy, never challenged). The three older whole-mission runs still pass.

**Found on the way, and fixed:** foliage drawn above the balcony's floor stood in the way of anyone topping out (scenery is solid): both growths now stop at the floor. A balcony over a garden door made the way up the wall and the way through it one opening: the west balcony sits between the two doors.

**Seen as stills:** the trellis before (a black slab) and after (white lattice and leaves); the ivy from the terrace, with the balcony and its glazed door above; the balcony from on it, with the gap in its rail; the west guest room's new door between its curtains.

**Not seen, not heard, not played:**
- No line has been heard or seen on screen as a subtitle. The clips were made (77 new files, about 6 MB) and none was listened to.
- **The men's lines are in the guards' voices**, treated for a steel room; a guest may sound like a sentry. **Women's lines have no clip:** there is no woman's voice, so they are the wordless murmur with the words on screen.
- Nobody has climbed either growth by hand. No prompt says a wall can be climbed; you walk into it, as with any ladder.
- The ivy by lamplight is still dim: readable in the stills, not striking.

**Known, not done:**
- **Climbing is not odd in itself.** A guard who watches a guest go up the ivy does nothing until the guest is on the balcony, which is out of bounds. Making the climb itself a fault needs the cover rules to know about ladders.
- People do not turn to face you when they speak.
- The numbers (2.4 m, 0.7 s, 40 s, 9 s, 3 m/s) are first guesses.
- The house now has **four** ways up. Whether that is one too many was already an open question at three.

### Decisions to log (play-test)

11. Small talk is a mission's list of who says what, not a field on each person: one place to read it, and no change to how a figure is saved. (Claude)
12. A civilian's line goes out on the guards' spoken-line queue under a number below zero (`People.SpeakerOf`), so the HUD and the sound play it with no new path. (Claude)
13. One shot or one fright ends small talk for the rest of the mission, not for a while: a party that has heard a gun does not go back to the sturgeon. (Claude)
14. Gavin asked for climbable vines not knowing the trellis was there. Read as two faults: the trellis was invisible, and one outside climb at the east end is not "vines outside the embassy". Both answered; the trellis kept. (Claude)
15. The ivy comes up at the study's end of the gallery, the dark end. The key is still in the office at the other end, so it shortens the way out more than the way in. (Claude)

### Shared files touched (play-test)

| File | Change |
|---|---|
| `World/MissionDef.cs` | One property, `SmallTalk`, after `FleeTo` |
| `World/SmallTalkDef.cs` | New |
| `Actors/People.cs` | Three fields on `Person`; a `talkSeed` parameter; four one-line calls |
| `Actors/People.Talk.cs` | New |
| `GameSim.cs` | One line: `People` is given a seed |
| `Audio/Voices.cs` | `AddSmallTalk`, called once from `AllLines` |
| `TextureCatalog.cs`, `PartyPainters.Service.cs` | `ivy`; the trellis's laths white |
| `assets/levels` | Regenerated (`halcyon.json`, `custom/example.json` gain the empty list) |
| `assets/voices` | 77 new clips |

## Result
