# R29: JUNGLE, reviewed and fixed

*25 Dec 2026 · Milestone M11 (mission 8 ◆) · Unattended · Status: Play-test*

## Goal

JUNGLE after a hostile look: one road through it, a river that is a river and falls that are falls, the edge of the land closed and wooded, and the whole of it at sunset. The general pass's list for this level is in [`R29_REVIEW.md`](R29_REVIEW.md); this is what was done about it.

## What Gavin said

- "its a bit weird being able to get to the other side of the door pre letting in the commandos, i think the level may need to be updated to be slightly more linear, possibly even some snipers or people on machine gun turrets or something to change it up, the water flowing down and better edges to the stage"
- "some odd trees and sparse texturing/static water texturing that looks a bit ugly"
- "the levels tend to feel a bit too broad/open so you can bypass a lot of them"
- "ensure levels end up feeling/looking like their theme and somewhat decent"
- "make sure to review the very edge of the jungle, the texture/wall have gaps in between and look weird"
- "the river rapids would ideally look mistier, like water kicking up vs a texture for the breakers"
- "maybe jungle is at sunset instead of daytime, helps obscure details a bit"

## What was done

| # | Fault | What was done | Before | After |
|---|---|---|---|---|
| 1 | The river is a trench of boxes with leafy cubes on top | The bed winds round four spurs of rock, so nobody sees along it. Rock stands out of both walls at every height; a canopy of leaf reaches over the water from either bank with the sky between; trees stand on the bank tops; lianas hang down the rock; trunks have fallen across overhead and into the water; reeds at the margins | `b-spawn`, `b-gully` | `f-spawn`, `f-river` |
| 2 | The falls are a ramp | The climb is half as long and twice as steep, with a pool at its foot. South of the rock the river comes down three ledges, and the way up goes round the end of each. Water falls sheer down the rock that parts the stream and down the south bank. The place is lit, the one bright spot on the river | `b-falls` | `f-falls`, `a-falls2` |
| 3 | The breakers were a texture | Mist: a general rule (`MistDef`, `LevelDef.Mists`, `EffectsView.Mist.cs`). Soft puffs rise, swell and thin at the foot of each fall and ledge, over the pool, and where the bed squeezes past each spur. No white-water paint is left on the bed; only a little foam lies under the two sheer falls | `a-falls` (painted spray) | `f-falls`, `f-rapid` |
| 4 | You can walk round the gate; river and track run side by side | One road. The forest north of the lower river is solid; the gap up to the track, the drain and the wicket are gone. The road is: river, falls, upper river, the hill (and the mast), round the camp by its north wall, and down on the gate from outside. The charge goes on the outside of the gate. Inside, a palisade across the middle of the camp with one gap makes it two halves | | (tests) |
| 5 | Nothing to change it up | A marksman on each gate tower, with the glint and the line from SHIPYARD. The towers now stand astride the palisade either side of the gateway. He fires on whoever is in the open before the gate inside 14 m, or further off in a lamp's light; close under the wall he cannot see you. A sandbagged strongpoint with two men holds the gap in the inner wall | | `f-gate` |
| 6 | The edge: "gaps in between" | The forest behind the edge was a row of cut-out trunks with sky between them. Now: a mass of leaf behind the edge wall with nothing showing through, as tall as the wall and half as much again at every height of ground, ragged leaf above it at two depths, and in front a line of trees, clumps and rocks. The edge wall itself is leaf, not near-black | `e0-west`, `e0-north`, `e0-rise`, `e0-east` | `f-edge`, `f-edge-north`, `d-edge-e` |
| 7 | Odd trees, brick-like bushes | Two kinds of tree. A palm's crown is fronds on three crossed planes (new texture); a broadleaf's is three shelves, each smaller and turned, with creeper hanging. Undergrowth was leaves on a grid and read as green brickwork: repainted as leaves lying every way | `b-spawn` | `a-hill`, `f-spawn` |
| 8 | The camp is a parade ground of plain mud | Duckboards, two tents, a fire, a wood pile, a water tank, a washing line, palms and clumps inside the wall, palms leaning over it from outside | | `f-camp`, `c-camp-e` |
| 9 | Daytime shows too much | Sunset: orange horizon to deep blue overhead, a warm haze close enough to hide the far edge, a dim warm ambient. The camp's lanterns and the towers' beams now do the lighting | `a-gate` | `f-gate`, `f-camp` |

Stills are in `artifacts/` of the `r29-jungle` worktree (`artifacts` is not committed).

**The five to judge it by**, at the new light: `f-spawn.png` (the landing), `f-river.png` (the lower river), `f-falls.png` (the falls), `f-gate.png` (the gate from outside), `f-camp.png` (inside the camp). And straight at the edge: `f-edge.png` (west, from the landing) and `f-edge-north.png`.

## The road now

1. **The landing** and the **lower river**: two spurs, a pair of soldiers between them, and a party that comes down from the pool when you are between the spurs.
2. **The falls**: up the ledges, or by the cave north of the rock.
3. **The upper river**: two more spurs, the rifle under its tarpaulin, a second party from upriver.
4. **The hill**: the path, the mast (Secret's charge), the east side of the camp.
5. **The north wall**: a road 8 m wide between palisade and forest, with cover, five men, and a party that comes round the north-west corner at you.
6. **Outside the gate**: the lorry (and the manifest), two men, the towers. Set the charge, get back behind the lorry, fire the detonator. The commandos come out of the trees beside you.
7. **The camp's west half**: the command hut and the plans, the generator.
8. **The gap** in the inner wall, its strongpoint, then the **east half**: the guns, the bunkhouse, the cages.

Soldiers on duty: 35 (was 29), two of them marksmen. In parties: 17, as before, with the three that used the track now on the north road, the four from the wicket now out of the bunkhouse's lee, and the four from the hill now round the north wall behind you.

## Tests

`JungleTests`: `ThereIsOneRoad_...` (shuts the falls, the east side, the north road, the gateway and the inner gap in turn and shows what lies beyond cannot be reached; the old ways in are not ground at all), `TheTowersMarksmen_...`, `TheFallsAndTheRapids_KickUpMist_...`, `ItIsSunset_AndAPartyComesRoundTheNorthWall_...`. `JunglePlayTests`: the one road walked end to end; the cave and the mast; a walker stopped by the gate; the whole mission at each clearance by the new road, the gate blown from outside. 2181 pass, 0 warnings, smoke OK.

## Left, and why

- **No machine-gun post.** A mounted gun done properly is a new kind of guard (a fast fixed fire, a crew, taking the gun yourself). The marksmen and the strongpoint are what there is.
- **The camp's stages are not locked.** The west half is before the east because the one gap is held, not because a door waits on anything.
- **The spurs are still rectangles**, with rock piled at their ends. The banks are still straight behind the rock that stands out of them.
- **The river does not fall as a moving sheet.** The sheer falls are a still picture of falling water with mist over it; only the bed runs.
- **The edge wall is one leaf pattern repeated.** It has no gaps and has trees in front; close to, the repeat shows.
- **It is dark.** That is the point of sunset, but the upper river under the canopy is close to black away from the falls.
- **1,550 boxes** in the level (it was 734). The smoke run and the stills show no trouble; nobody has measured the frame rate.
- **Commandos still stand in the open on fixed lines**, and now appear beside the player in the trees outside the gate.
- **Foliage still stops nothing** but the trunks, rocks and clumps.
- **Not seen moving or heard:** everything. Stills only. The mist has been seen in stills at three moments, not drifting.

## Engine rules added

- **Mist** (general): `World/MistDef.cs` (new), `LevelDef.Mists`, `Rendering/EffectsView.Mist.cs` (new). A level lists places; each keeps a fixed number of puffs in the air, placed from the sim's clock alone, drawn in three thicknesses with the smoke's picture. Nothing is kept between frames and nothing is made as it is drawn.

## Shared files touched

- `src/SilverSight.Sim/World/LevelDef.cs`: one property appended (`Mists`).
- `src/SilverSight.Game/Rendering/LevelView.cs`: one line after `DrawPuffs` (draws the mist).
- `src/SilverSight.Game/Rendering/EffectsView.cs`: one line in `Dispose`.
- `tools/SilverSight.TextureGen/TextureCatalog.cs`: three lines appended after JUNGLE's (`palm_frond`, `liana`, `river_foam`).
- `tests/SilverSight.Tests/World/SharedRulesTests.cs`: the party test stood at (59, 70), which is now inside a spur; moved to (66, 66), between the spurs, with the same meaning.
- `assets/levels/halcyon.json`, `custom/example.json`: regenerated.

JUNGLE's own: `Jungle.cs`, `Jungle.Camp.cs`, `Jungle.People.cs`, `Jungle.Dressing.cs`, `Jungle.River.cs` (new), `JunglePainters.cs` (undergrowth repainted, three textures added), `JungleTests.cs`, `JunglePlayTests.cs`, `JungleRuleTests.cs` (two walk targets moved off the lorry).

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| JUNGLE | How is it made one road? | River, falls, upper river, hill, north wall, gate from outside. The track west of the gate is solid forest: the commandos came up it and you did not | Gavin: weird to be inside before the commandos; levels too broad |
| JUNGLE | Where does the gate's charge go? | On the outside. The objective reads "Blow the gate" | Nobody is inside until it is down |
| JUNGLE ◆ | Were his objectives changed? | No. Gate, plans; scientists, mast; guns; and the ending are as they were. The mast is now on the way in, so its charge is set before the gate | He asked for the route to change, not the mission |
| JUNGLE | What changes it up? | Two marksmen on the gate towers and a strongpoint in the camp. No machine gun | A mounted gun is a new kind of guard |
| JUNGLE | What time is it? | Sunset: "1810 hours. Last light" | Gavin: "helps obscure details a bit" |
| Engine | How is spray shown? | Standing mist as a level's list of places (`MistDef`), not paint | Gavin: "like water kicking up vs a texture for the breakers" |
| JUNGLE | Parties | The track's party now comes round the north-west corner; the wicket's comes from the bunkhouse; the hill's comes round the north wall. Their wave constants keep their old names | The track and wicket are shut |

## Text written by Claude, for Gavin to check

- Dossier, place and time: "A river in the interior. Sunset" and "1810 hours. Last light".
- Briefing, second paragraph: "Go up the river bed alone and quietly: it is the one way they do not watch. Where the river ends, climb the hill, go round the camp by its north wall, and come down on the gate from outside. Set a charge on it and blow it."
- Briefing, third paragraph: "from first light" is now "from last light".
- Quill's note, added: "There are marksmen in the gate towers: they shoot at what their lamps find, so stay out of the light or put it out."
- Objective: "Blow the gate" (was "Blow the gate, from inside").
- On screen: "A PATROL IS COMING ROUND THE WALL", "THEY ARE COMING FROM THE BUNKHOUSE", "MORE OF THEM, ROUND BY THE NORTH WALL".

No spoken line changed: the radio's lines and the last line are as they were, so no clip needs remaking.

## Progress log

- P1: the land. Spurs, solid forest, drain and wicket shut, inner wall, towers astride the palisade. Charge moved outside.
- P2: dressing. River, canopy, falls, trees of two kinds, edges, approach, camp. Three textures and the undergrowth repainted.
- P3: sunset, mist, marksmen, parties moved. Tests and the play routes rewritten.
- P4: `.\dev.ps1 check` all green: 0 warnings, 2181 passed, 1 skipped, smoke OK.

## Result

Waiting for Gavin to play it.
