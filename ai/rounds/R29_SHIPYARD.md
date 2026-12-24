# R29: SHIPYARD's own review and fixes

*25 Dec 2026 · Unattended · Status: done, waiting for Gavin to play it*

## Goal

The general pass of R29 (`R29_REVIEW.md`) listed SHIPYARD's own faults. This pass fixes them, worst first. The bar Gavin set for it: "ensure levels end up feeling/looking like their theme and somewhat decent". The test taken for that: five stills along the route, and of each, would a stranger say "a container port at night in a storm" without being told.

His words it starts from: "the levels tend to feel a bit too broad/open so you can bypass a lot of them vs a run/gun style approach". And of SHIPYARD in particular (R23, Feedback): "i generally sniped without drawing any attention regardless".

## Faults taken, and what was done

| # | Fault (general pass) | Done | Before | After |
|---|---|---|---|---|
| Bypass | The whole quay could be skipped; no nest had to be cleared below Covert | The quay is now three fenced yards and the gangway's strip. A wire fence runs across it at X = 89.8, 147.8 and 200.8; it is seen and shot through, so each nest covers what it did. Each fence has one gate, and its pass is on the man in the nest over that yard: the west crane's marksman (first gate), the harbour office's searchlight man (second), the east crane's marksman (the gangway's). Put him down, climb to where he fell, take the pass. The shed's roof is walled across at the first two fences and its east ladder is moved inside the third | n/a | `r29-sy-3-gate`, `a2-gate1` |
| 1 | A wide, flat, empty slab of one paving texture | The cranes' rails the length of the apron, a yellow line along the water's edge, berth numbers, dashes on the road, 26 pools of standing water, a container set down under each crane with a second on it, a yard tractor and trailer with a container aboard, 16 more pallets, drums and crates, ballast under the sidings, two signals, a water crane, two yard lamps | `b-apron` | `r29-sy-2-yard`, `a1-apron` |
| 2 | Black sky, nothing beyond the level, the freighter a white box | The sky is no longer black: storm overhead, the town's glow low down. Across the harbour: the town's lamps, a breakwater and its light, two ships lying off with lit ports, four channel buoys. Behind the sheds: a gasholder, two chimneys with warning lamps, a grain silo, a depot. The freighter has red boot-topping, a wheelhouse with lit windows, a mainmast, two derrick booms, a masthead and a port light | `b-spawn`, `b-ship`, `b-sea` | `r29-sy-1-spawn`, `r29-sy-6-deck`, `a1-sea` |
| 3 | The lanes are dark red planks with nothing in them, too dark to read | Every container has a door end (four colours) and the outer rows a shipping line's board. And the whole yard is drawn about twice as bright (see below) | `b-rows`, `b-lane` | `a1-lane`, `r29-sy-4-eastrows`, `a1-road` |
| 4 | The first view is a parapet and a dark blur | The start is 3.4 m nearer the roof's east edge, so the first thing seen is the quay: both rows, the west crane, the harbour and the far shore | `b-spawn` | `r29-sy-1-spawn` |
| 5 | The harbour beside the quay is a flat sheet with a hard edge | The quay now has a wall down to the water, weed along its foot, tyres hung as fenders and piles standing off it | `b-sea` | `a1-sea` |

### The yard is brighter, and its dark is still dark

The level was nearly black because its ground has to count as "dark" for the sneaking, and dark was a fixed brightness. `SensesDef` has two new numbers, `DarkBelow` and `LitAbove` (0 leaves the usual). SHIPYARD's open air is now lit at 0.34, not 0.18, and its two numbers moved up by the same amount (0.36 and 0.61), so a lamp hides and shows you exactly as it did. A test holds a lane as dark and the ground under an apron lamp as lit.

### People

Four more on the ground (15, from 11): one on the east apron, and one near each gate. The two apron patrols and the rail yard's officer no longer walk through a fence line.

## The five stills (the proof asked for)

All in `C:\Users\Gavin\AppData\Local\Temp\claude\s\752312738086\scratchpad\wt\r29-shipyard\artifacts\`, guards frozen:

1. `r29-sy-1-spawn.png`: the start, on the warehouse roof.
2. `r29-sy-2-yard.png`: the first yard, under the west crane.
3. `r29-sy-3-gate.png`: just through the first gate, the rail yard and apron.
4. `r29-sy-4-eastrows.png`: the east rows and the east crane (the set piece: the crane, the shed's light, her bridge).
5. `r29-sy-6-deck.png`: aboard, at the gangway's head.

Also looked at: `r29-sy-8-flash.png` (the same yard in a lightning flash), `r29-sy-5-ship.png` (the freighter through the last fence), `r29-sy-7-gangwaystrip.png`, `r29-sy-3-railyard.png`, `a1-sea.png`, `a1-lane.png`, `a1-road.png`, `a2-gate1.png`, `a2-bridge.png`, and the six `b-*.png` taken before anything was changed.

My own verdict on the five: 1, 2, 4 and 5 read as a container port in a storm at a glance. 3 does (a tractor and trailer with a container, wagons, lamps, the harbour). The plainest place left is the middle of the rail yard looked at from its west end (`r29-sy-3-railyard.png`): goods vans, a lamp, the office and a chimney, which reads as a dock's goods yard more than as a container port.

## Not seen, not heard, not played

- Nothing was seen moving. The harbour's running water (the general pass) has still not been watched.
- Nobody has played it. The whole-mission run by a scripted player passes at all three clearances, with the five nests live and the men on the ground taken out, as before.
- The three new radio lines have not been heard.
- The gates' doors are a wire texture on a sliding door; in stills they show a reddish tint from the gate's lamp. Not seen opening.

## Short of what was asked, and what was left

- **It is a forced sequence, not a run-and-gun level.** The gates force each yard and its nest; inside a yard you may still sneak in the dark or shoot. No parties come at you (JUNGLE's rule would do it); it stays the sniping level Gavin asked for in R23.
- **The bridge's marksman and the shed's searchlight man are not gated.** Nothing needs their passes; they are in the way of the last yard and the gangway, and Covert still asks for the searchlight men.
- **A pass means a kill.** There is no way through a gate without putting its nest down. That is the point, but it means Agent now has three men to kill where it had none.
- **Far things are boxes.** The town is a painted strip, the ships lying off are four boxes each, the gasholder is a cube.
- **Scenery standing on the ground you are on is solid** (found, not changed): the flat paint and puddles are 1 to 2 cm steps, which bodies and the walking tests cross without trouble.
- Still from R23: the quay is 204 m, the silencer is a second rifle, Hask walks, there is no thunder counter on screen.
- Checker warnings that remain are the kerbs on roofs, which are meant.

## Tests

- `ShipyardTests.TheQuayIsThreeYardsInALine_EachShutByAGate_WhosePassIsOnTheManInTheNestOverIt`: what can be reached with each gate opened in turn; any one gate shut and the ship cannot be reached; each pass is on a nest in the yard before its gate; dark is dark and lit is lit.
- `ShipyardPlayTests.EachYardHasItsWaysAcross_AndNoneOfThemPassesAFence_UntilItsGateIsOpened` (was "three ways east"): the apron, the lanes, the road and the shed's roof each stop at the first fence; the other two fences stop a walk; no ladder lands beyond the last; with a pass, all three gates are gone through to the gangway's head.
- The whole-mission run now climbs both cranes and the office roof for the passes and goes through the three gates.
- 2220 pass, 1 skipped; `.\dev.ps1 check` all green.

## Decisions to log

| Round | Question | Decision | Why |
|---|---|---|---|
| R29 | How is SHIPYARD made a line? | Three wire fences across the quay, one gate in each, its pass on the nest over that yard | "It wants gates: stretches that cannot be crossed until the nest over them is down" (general pass); a fence keeps every sight line the nests were built on |
| R29 | Who carries which pass? | West crane: first gate. Office searchlight: second. East crane: the gangway | Each is the nest that watches the ground before its own gate, and each is somewhere you climb to |
| R29 | The high road | Kept, in three pieces: a fire wall across the shed's roof at the first two fences, a ladder in each yard, none beyond the last fence | Gavin asked for it in R23; as one road it went round every gate |
| R29 | How is a night level made visible without ending the sneaking? | `SensesDef.DarkBelow` and `LitAbove`: a mission may say what brightness counts as dark. SHIPYARD's air and its two numbers go up together | The level was near black; any level may use it |
| R29 | The low rail by the water against the high fence | The last 1.2 m of the quay, and its last 0.8 m by the ship, are ground of their own with a low rail | A piece of ground has one rail height; a fence coming down to the water would have been waist high |
| R29 | The three cue lines that named the next nest | Now name the pass. The old three clips are deleted | The player has to be told the pass is up there |
| R29 | Two of the four goods vans | Are flat wagons with a container aboard | So the sidings belong to a port |

## Text written by Claude, for Gavin to check

- Briefing, second paragraph: "You go in by boat at the west end and up onto the warehouse roof. The quay is three fenced yards, and each gate wants a pass. The passes are on the men who watch from above: the marksman in the west crane has the first, the searchlight man on the harbour office the second, the marksman in the east crane the one for her gangway. They see what is lit. Put each down, go up for his pass, and go on east. A third marksman is on her bridge and a second searchlight on the long shed."
- Ellery, as the west crane's man goes down: "West crane is clear. He has the first gate's pass. Go up."
- As the office's searchlight man goes down: "That light is out. He has the second gate's pass."
- As the east crane's man goes down: "East crane clear. Gangway pass is his. Rifle on her bridge."
- The briefing's third and fourth paragraphs are unchanged, and the third still says "Clear them" nowhere; the old second paragraph's "or keep to the dark and the lanes" and "The shed's roof is a way along the north side" are gone.

## Shared files touched

- `src/SilverSight.Sim/World/MissionDef.cs`: two properties appended to `SensesDef`.
- `src/SilverSight.Sim/GameSim.cs`: two lines where a mission's senses are laid over the guards' tuning.
- `tools/SilverSight.TextureGen/TextureCatalog.cs`: 17 lines appended to SHIPYARD's own block.
- `assets/levels/halcyon.json`, `assets/levels/custom/example.json`: regenerated.
- New: `tools/SilverSight.TextureGen/PortPainters.cs`, 17 textures in `assets/textures/generated`, `src/SilverSight.Sim/Levels/Shipyard.Port.cs`, three voice clips (three old ones deleted).

## Progress log

- Read the general pass and R23; took six stills of the level as it was.
- Fences, piers, gates, readers, passes on the nests; the roof's fire walls and ladders; patrols kept inside their yards; four more men.
- `SensesDef.DarkBelow` / `LitAbove`; the yard's air and thresholds raised together.
- `PortPainters` (17 textures) and `Shipyard.Port.cs`: the apron, the containers, the quay's wall, the harbour, the town, the freighter, the rail yard.
- Tests rewritten for the line; the whole-mission run goes by the passes and the gates.
- Three cue lines changed and their clips made with Piper (472 of 472).
- Check green; five stills taken and looked at.
