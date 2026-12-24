# R29: SUMMIT, hostile review and fixes

*25 Dec 2026 · Mission 10 · Unattended · Branch `r29-summit` · Status: waiting for Gavin to play it*

## Goal

Take SUMMIT's fault list from the general pass ([`R29_REVIEW.md`](R29_REVIEW.md)) and fix it, worst first, to Gavin's bar for this pass: "ensure levels end up feeling/looking like their theme and somewhat decent". The test set for it: would a stranger, shown a still, say "a road up a snowy mountain to an observatory" without being told?

The settled answers stand ([`proposals/BLACKSITE_OBSERVATORY_SETTLED.md`](../proposals/BLACKSITE_OBSERVATORY_SETTLED.md)): run and gun with whiteouts; marksmen on the dome; squads that come down; breakers; no machine-gun posts; Ellery's ending and her lines unchanged.

## The five stills that are the proof

All in `artifacts/` of the `r29-summit` worktree, taken from the final build.

| # | Still | What it shows |
|---|---|---|
| 1 | `r29-summit-1-station.png` | The first view: the cable-car station. A red car with lit windows in its dock, the big wheel overhead on its axle, the winding engine |
| 2 | `r29-summit-2-road.png` | The third leg: packed road, ploughed bank, the guard rail and the drop on the right, the rock face on the left, a snow shed ahead, peaks in the haze |
| 3 | `r29-summit-3-shed.png` | Inside the first snow shed: concrete roof, posts down the valley side, rock on the mountain side |
| 4 | `r29-summit-4-dish.png` | The terrace: a round white dish on its mount with its horn on struts, the rock rising behind |
| 5 | `r29-summit-5-dome.png` | The summit: a white panelled dome with its slit, on a square concrete base with a rail round its roof and lit windows |

Others looked at and kept: `-6-cable` (the second car hanging out over the drop on its ropes, from the forecourt), `-7-tunnel` (the tunnel's mouth in the rock), `-8-gate` (the first gate: a concrete wall, a striped steel door, rock both sides and the first leg's rail above), `-9-dome-front` (the dome from its door, with the galleries), `-10-over-tunnel`, `-11-inside-dome`.

Before, for comparison: the general pass's `r29-sm-lega`, `-sm-legb`, `-sm-terrace`, `-sm-top`, `-sm-spawn` (in the `r29g` worktree's `artifacts/`).

## Faults taken, and what was done

| # | Fault (general pass) | What was done |
|---|---|---|
| 1 | **There is no mountain**: grey slabs between grey walls, no drop, no view | The land was laid again. Six bands across it, each its own `Yard`, each 4 m above the last. Where two meet, the upper looks down on the lower over a guard rail and the lower sees a rock face. The whole west side, the north of the station and the south of the summit are rails with the mountain falling away under them in ledges to cloud 34 m down. East, the flank goes on up in broken steps. Six peaks stand across the valley, far enough to be shapes in the haze. Fog now ends at 110 m between whiteouts (was 48), so the leg below and the peaks are seen |
| 2 | **Snow is a strip down the middle of bare concrete** | Everything out of doors is snow: a new bright `snow_fresh` for ground as it fell, `snow_path` only where the road is ploughed, a new `rock_snow` (rock with snow on every ledge) for every face. Every rock top, roof, crate, vehicle and sandbag wall has snow on it. Ploughed banks run along both sides of each leg. The light was the other half of it: at an ambient of 0.2 snow drew as dark grey. The level's ambient is now 0.53, and the line the guards count as dark is raised for this mission to sit just over it (`SensesDef.DarkBelow` / `LitAbove`), so the breakers and the marksmen still work as they did |
| 3 | **The dome is a stepped pyramid of boxes; the dish a slab on a mast** | The dome is a twelve-sided drum and a cap of six rings of flat white panels closing in as a dome's does, with a dark slit up the north side and over the top, on a square base. Inside it is eight-sided, with a telescope on a fork climbing towards the slit. The dish is a disc drawn in rows, its face to where you come from, a darker back, a yoke, a horn on three struts |
| 4 | The station is an empty room | A red car hung in its dock under the rope, a twelve-sided bull wheel on an axle from the winding engine, a dock with a striped edge, a board, a stove. Outside: a pylon at the edge, two ropes going down into the cloud in lengths, a second car on its way up, a far pylon standing out of the cloud |
| 5 | Too short and too easy to run: 88 s empty | Three legs, not two, each 90 m, with a hairpin at alternate ends: the way from the station to her desk is about 480 m (was about 250). A scripted player with nobody there, taking the three cards as it goes, finishes the whole mission in 142 s at a run. Two snow sheds and the tunnel. **A shut gate ends each of the first three stages**, opened by a card that is on someone in that stage: the sergeant by the gatehouse (blue), the road's sergeant by the second gate (amber), the officer in the staff block (red). A whiteout can no longer carry a runner past a stage. Six parties come down, one to each leg, the terrace and the summit, and one when the dish goes |
| 6 | Ellery before the dish | The dome's door is shut to everyone until the dish is down (`MissionDef.Unlocks`). Her last three are held behind it until then, so they do not open it from inside to come and look; when it lets go they are at their posts and wary. The briefing and the radio both say so |

**Bypass, as asked of every level:** nothing can be skipped (a test shuts each of the five climbs in turn and the dome cannot be reached), and nothing can now be run past either: three card gates and the dome's door each need something done in the stage before them.

## Engine rules added (shared files, small)

- **`MissionDef.Unlocks` / `UnlockDef`** (new `World/UnlockDef.cs`, new `GameSim.Unlocks.cs`, one line in `GameSim.Step`, one property in `MissionDef`): a door locked with no reader lets go when an objective is done, with a message, and can call out a wave held behind it. `LockCheck` counts such a door as openable.
- **`SensesDef.DarkBelow` / `LitAbove`** (two properties in `MissionDef.cs`, two lines in `GameSim`'s constructor): a mission can move the line between dark and lit. Default 0 leaves every other level as it was (a test holds `GuardTuning.Default.DarkBelow` at 0.2).
- **`LevelView`**: at the full of a whiteout the outdoor fog is now the whiteout's own colour (was 85% of the way to it), so far scenery vanishes into it and does not stand as grey shapes.
- **Textures** (three lines appended to `TextureCatalog`, new `SummitPainters.cs`): `rock_snow`, `snow_fresh`, `dome_white`.

## What was left, and why

- **Snow falls inside the snow sheds.** The sheds' roofs are scenery over open-sky ground; a real roof would make each shed a room of its own. Not done.
- **A whiteout shows one black box per floodlight.** The lamp housings are not fogged by it. It was there before this pass; it is in the shared view and was left.
- **The flank and the peaks are stepped blocks.** In the haze they read as rock; close to, the first step above the east wall is plainly a block with snow on it.
- **The banks of snow are walked through**, being only looked at. The rail side of a leg is not somewhere one walks.
- **The telescope is five boxes in a rising line**, not a tube at an angle.
- **The dome's base and the gates are plain concrete.** Windows and a rail were added to the base; no more.
- **The gates' walls show as a narrow post on the band above**, where the wall meets its edge. The checker has no warnings left (R26 left five).
- **Nobody has played it.** The fight was not tried by a bot. 51 contractors are on duty, 3 held in the dome and 19 more in parties (it was 33 and 16), over a road twice as long. Whether three card gates make it a slog is for Gavin's hands.
- **Hand Warmers and the telescope's engraved signature** (STORY) are still not in, as R26 said.
- Two old radio clips were deleted and two made (below); 472 of 472 clips exist.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| SUMMIT | How is a mountain made of rooms? | One `Yard` per band, joined by fenced openings where they step and open ones at the hairpins | A step with a rail on it is already what `LevelBuilder.Link` makes of two floors at different heights; nothing new was needed |
| SUMMIT | What stops the road being sprinted in a whiteout? | A card gate at the end of each of the first three stages, the card on a sergeant in that stage | Gavin's brief for the pass: "a closed gate per stage opened by something in that stage". Cards were chosen over a winch or terminal because guards pass a card door by themselves, so the parties still come down through them |
| SUMMIT | How is the dome kept shut until the dish is down? | `MissionDef.Unlocks`, with her last men held in reserve behind it | A locked door that guards may open is no lock: the first shot outside would have brought them out |
| SUMMIT | How bright is snow at dusk? | Ambient 0.53, with this mission's dark line moved to 0.56 and lit to 0.8 | Snow at the usual dark line (0.2) is dark grey. The marksmen and breakers needed "dark" to mean "no floodlight on you", not "hard to see" |
| SUMMIT | Whose are the lines changed? | Two radio cues and the briefing's second paragraph, by Claude | The breaker moved to the gate wall, and the gates and the dome's lock had to be told |

## Text written or changed by Claude, for Gavin to check

- Briefing, second paragraph: "There is one road from the cable car to the dome and no other way: the mountain on one hand and the drop on the other, three gates across it, and their people behind whatever is on it, with more coming down as you go up. Each gate wants a card, and whoever has that stretch of road has it on him. Put a charge on the dish's mount on the terrace and that is the uplink done. The dome's door is on the same circuit: it will not open until the dish is down."
- Radio, in the forecourt (was "...The breaker for its lights is on the rock by the ramp."): "One road, and you are at the bottom of it. The gate wants a card: their sergeant will have it."
- Radio, on reaching the terrace (was "The dish is the uplink. A charge on its mount, and stand well back."): "The dish is the uplink, and it holds the dome shut. A charge on its mount."
- Screen, when the dish goes: "THE DOME'S DOOR HAS LOST ITS POWER".
- Screen, party calls changed or new: "MORE OF THEM, FROM THE NEXT LEG", "MORE OF THEM, THROUGH THE GATE".

## Tests

17 in `SummitTests`, `SummitRuleTests`, `SummitPlayTests` (was 14). New: each stage ends at a gate shut until its card is used, and the card is on someone in that stage; the dome's door is shut to everyone and her last men held until the dish is down; the mountain falls away (a rail along every drop, each leg looks down on the last and is not walked off, the snow is bright and still the dark as the guards count it). The whole-mission run now takes the three cards from where their holders fell and opens the three gates, and checks the dome lets go when the dish does. `.\dev.ps1 check`: 0 warnings, 2180 passed, 1 skipped, smoke OK.

## Shared files touched

`GameSim.cs` (one call, two lines in the constructor), `MissionDef.cs` (one property, two in `SensesDef`), `Gear/LockCheck.cs` (one block), `Rendering/LevelView.cs` (one number), `TextureCatalog.cs` (three lines appended after `cap_black`), `assets/levels/*.json` (regenerated), `assets/voices` (two clips removed, two added), `assets/textures/generated` (three new).

## Progress log

- Read the general pass, R26's short list, the settled answers. Looked at the general pass's stills.
- Land laid again as six bands; rock, gates, rails, joins. Buildings, dish, lights, dome, dressing, mountain, people and mission written to the new plan. Level builds and passes the checker.
- Textures; first stills; snow too dark; `SensesDef` dark line; peaks and flank made irregular; station made a station.
- Tests rewritten and added; banks found to be in the way (scenery filed under its own ground is solid) and filed elsewhere; floodlight poles found to be blocking their own beams and moved behind the lamps.
- Voices made; whiteout colour; the tunnel's rock and gate walls taken to their band's edge after the shared "nothing plugs a room" test objected to the plugs.
- Check green. Final stills taken and looked at.
