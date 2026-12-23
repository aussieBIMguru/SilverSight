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

## Feedback

## Result
