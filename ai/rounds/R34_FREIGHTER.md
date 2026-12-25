# R34: FREIGHTER, hostile review and fixes

*25 Dec 2026 · Unattended · Status: fixed, not played*

## Goal

Review FREIGHTER (mission 13, built in [`R33_FREIGHTER.md`](R33_FREIGHTER.md)) as a stranger would, and fix what is wrong with it, worst first. Gavin's bar: "ensure levels end up feeling/looking like their theme and somewhat decent", and of every level, "too broad/open so you can bypass a lot of them". Its own bar: it must read as a ship at sea in a storm from her own deck, and never as a building.

## The review

Twenty stills along the route at the light a player has, guards frozen (`artifacts/b-*.png`, not committed): the bows, the foredeck, the sea over the port rail, the well deck over the storm board, both holds, the hatch's head, the top of the stack, the gallery, the alleyway, the pantry, the master's cabin, the wheelhouse (dark and in a flash), the chart room, the boat deck, the ladder, the lee wing, the mess.

What a stranger would say of each:

| Still | Reads as | What is wrong |
|---|---|---|
| `b-01bow`, `b-02fore` | A ship's foredeck at night in rain | Good. The crew in sou'westers and capes are right |
| `b-03side`, `b-17wing` | The sea at night | The sea is flat and still but for its drift; the crests are small flat marks a long way off. Nothing moves up or down. Nothing breaks against her side |
| `b-04well` | A deck with a hatch | Dry. Nothing says it is awash: it looks like the easiest way aft, shut by a board a foot high |
| `b-05hold1`, `b-06hold2` | A ship's hold | Good, but each is one open room crossed in a straight line |
| `b-07cargo` | A red wall | The first sight out of the hatch is the side of a container a metre and a half off |
| `b-08top` | A cargo ship's house from her deck cargo | The best still of the level |
| `b-09gallery` | A steel wall with ports | Passable |
| `b-10alley`, `b-11pantry`, `b-12master`, `b-14chart` | An office corridor; a store room; a hotel room; a meeting room | **A building.** Cream and green walls, ceiling tiles, square lamps. Nothing in any of the four says ship: no pipes, no ports, no frames, no coamings, nothing lashed down |
| `b-13bridge`, `b-13bridgeflash` | A dark room with three blue panels | **The windows show nothing at all**, dark or in a flash: the glass is drawn as a nearly solid sheet. The wheel is a plank on a post |
| `b-15boatdeck` | A ship's side deck with a davit | The boat hanging outboard is a grey box |
| `b-16ladder` | A ladder down a ship's side to the sea | Good |

## The fault list, worst first

1. **It is short, and each stage is one room crossed in a line.** A scripted player with the crew absent finishes in 64 to 79 s (CAVES: 112 to 137). The deck cargo is the worst of it: from the hatch to the stair of crates is six metres, and the forward two-thirds of the cargo deck is never walked. The house is an alleyway with the key five metres off it. Nothing is done below the upper deck aft of the holds: a ship's engine room, the one place aboard a stranger would expect, is not there.
2. **Inside the house she is a building.** Four stills of five in the house and on the bridge could be an office.
3. **The bridge shows nothing through its windows**, in the dark or in lightning. The whole length of her should be seen from there.
4. **The sea does not sell a ship in a gale.** One flat sheet that never rises or falls; crests that are flat boards far off; no wash along her side; and the well deck, which the whole route is built round being awash, is dry.
5. **The two things that are lowered are not lowered.** The gangway is a plate that vanishes; the boat is in its davits and then on the water six metres further forward.
6. **Nothing has been fought.** The crew have been tried against a bot on the foredeck for seven seconds. Whether an average player can win any stage on Agent is not known.
7. **The boat is a box, the wheel is a plank.**
8. **Her officers wear the army's grey.**
9. Smaller: the boarding ladder is rigged from the start; the top of the deck cargo has a low wall and not a rail along its aft edge (the engine fault below).

**Bypass.** The six doors hold by the room graph (R33's test). What a stranger tries first is to hop the storm chain onto the well deck and run aft past both holds, or off the stack, or over a rail: tried with a walking bot that hops (`FreighterFightTests.NoRail_CanBeHoppedOver_ToGetRoundAStage`). Nothing can be skipped by route. What can be skipped is *fighting*: nothing but the bosun and the master has to be met, and every Use is three to five seconds.

**Against what was settled.** Over the bow, up the anchor chain, at night, in a storm: met. One way aft, foredeck, holds, deck cargo, superstructure, bridge: met. Thunder to shoot under: the rule is there; nothing in the level gives it a use. Lower her boat and leave her adrift: met in words, not in the picture (fault 5). Crewed by Varrick's people in oilskins: met on deck. Agent, Secret and Covert objectives: as settled.

**The fight, as built by R33** (`FreighterFightTests`, a bot that walks the way and stands and shoots, Agent, each stage alone at full health): the average bot got through every stage four times in four, losing most in the first hold (to 12 to 58 health) and on the deck cargo (41 to 83). So no stage is unfair; whether the whole ship is too much in one go was not known until the whole run below.

**The engine fault R33 found** (a railed room edge with any opening in it is drawn as a full-height wall, `RoomMeshBuilder.AddEdge`) is shared drawing code and is not changed here. It is still worked round, and is noted for whoever owns that file. A second way round it was found here: join the rest of such a side to open air through a rail (a fenced opening), so that no part of it is left as a plain railed stretch. The top of the deck cargo has rails on all four sides now.

A second limit met, also left alone: **one stretch of a room's side can hold only one opening**, so a window cannot stand over a door. The wheelhouse's middle window stands over the house's front door and opens onto the gallery only at its two ends; since what is seen through an opening is drawn whole, nothing is missing through it.

## What was done

| # | Fault | What was done | Before | After |
|---|---|---|---|---|
| 1 | Short; each stage a line | **The deck cargo is relaid** (`Freighter.Cargo.cs`): the stair of crates is in the fore port corner, 12 m forward of the hatch, and leads onto a row of containers along the port rail that is walked aft, sea under the left hand, onto the stack. **The holds are stowed in tiers** to the deckhead, each open at one side only, so each hold is crossed from side to side. **An engine room** (`Freighter.Engine.cs`) under the house: two casings at the alleyway's after end, down the port one to a catwalk at the height of the cylinder heads, forward to the platform where the master stands with the chief, aft along the starboard catwalk and up by the stair to the bridge. The key is on the master, so it is gone round. Scripted run, crew absent: **92, 95 and 107 s** (was 64, 67, 79). Fought by a bot that never pauses: 165 to 183 s | `b-07cargo`, `b-05hold1` | `a-07cargo`, `a-07row`, `a-05hold1`, `a-11engine`, `a-12plat` |
| 2 | A building inside | Steel deckheads in place of ceiling tiles; pipes under every deckhead; brass grab rails along the alleyway; brass ports with black wet glass (`ship_port`) in every room against her side; a lee board on the bunk, a chart on the master's desk, an urn and oilskins in the mess, a chart rack. A plank floor on the bridge | `b-10alley`, `b-12master`, `b-14chart` | `a-10alley`, `a-12master`, `a-14chart` |
| 3 | The bridge sees nothing | The panes are clear glass, each opens on its far side onto the gallery, and the gallery is joined through rails to a strip of deck in the gap and so to the deck cargo: everything forward is drawn through the windows. Lamps over both hatches. In a flash the whole length shows | `b-13bridge`, `b-13bridgeflash` | `a-13win`, `a-13winflash`, `a-14wheel` |
| 4 | The sea | **She rolls, by the sea** (`SeaSwayDef`): the sea's sheet and the sky lean 1.4° each way on a 9 s roll and the sea lifts 12 cm on a 6.3 s beat; the crests ride it. The camera is not touched. Each crest is two boards crossed. Wash lies along her plating on both sides and goes aft. Seas lift to the port rail and pass. **The well deck's floor is water** (`deck_awash`) that runs across it at 2.2 m/s | `b-03side`, `b-04well` | `a-03side`, `a-03sideb`, `a-04well`, `a-17wash`, `a-19wellabove` |
| 5 | Lowered things swap | A general rule: a change may move props over time (`SceneChangeDef.Moves`). **The gangway hangs hoisted** three metres over its place in a sling from a boom, and comes down in 4 s; its gate waits. **The boat goes down her falls** from the davits to the water in 6 s, now straight down beside the ladder's foot; the ladder's gate waits (`UnlockDef.AfterSeconds`) | — | `a-09gangway`, `a-16boat` (hung; the travel is not seen in a still) |
| 6 | Not fought | `FreighterFightTests`: each stage alone, and the whole ship against all 49. Whole ship, Agent, no cover, no vest: the average bot dies on the deck cargo or in the engine room (23 to 30 down); the good bot gets away two times in three with about 25 health. A third vest was put on the engine room's platform. One man fewer on the stack (two, not three), three more in the engine room: 37 on duty and six pairs | | |
| 7 | Boat a box, wheel a plank | The boat is white lapped planking under a dark strake, with gunwales, thwarts, a stepped bow and an engine box, the same in the davits as on the water. The wheel is an eight-spoked wheel with air between the spokes (`ship_wheel`), and the telegraph has a brass head | `b-15boatdeck` | `a-16boat`, `a-14wheel` |
| 8 | Army officers | Her five officers wear dark blue and a cap (the `registry` outfit) | | `a-12plat` |
| 9 | Low wall on the stack | Rails on all four sides (see the engine fault) | | `a-09gangway` |

## What was left, and why

- **Still shorter than CAVES** by the same measure (92 to 107 s against 112 to 137). The foredeck, the bridge and the boat deck have nothing new to do in them. What would add most is a second thing to do in the bridge stage; that is a design choice for Gavin.
- **The roll is the sea's and the sky's only.** Rain falls at the same lean, lamps do not swing, the deck does not tilt. It was judged enough to try, and cheap: two properties and a dozen lines. Not seen moving.
- **The boarding ladder is rigged from the start.** A ladder is rooms, and rooms cannot be brought in. Its gate is what is shut.
- **The gangway comes straight down on a fall; it does not swing.** Props turn about an upright line only.
- **While the gangway or the boat travels, the fall above it is missing** for those seconds: the paid-out length is brought in when it lands.
- **Thunder still has no set use** past the first lookouts. The settled answer asks for it to be there, and it is.
- **Crew below still wear a rig's orange overalls**, and no new outfit was drawn: `PoseClip.cs` is shared and another session is in it.
- **Lamps in the house are still square ceiling panels.**
- **A frozen sea.** When she stops, the crests, the wash and the seas at the rail stop with her, as R33 built it; the swell and the roll go on.
- **No site photo** for the dossier.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| FREIGHTER | Where is the master? | On the engine room's platform, with the chief; his cabin is empty | A key five metres off the alleyway made the house a corridor. Hask's lines about "the master's key" still hold |
| FREIGHTER | How is the engine room gone through? | In by the port casing and out by the starboard, round the engine; either can be used first | No way back along the same stair |
| FREIGHTER | Where is the way up onto the deck cargo? | The fore port corner, then aft along a row of containers | The forward two-thirds of the cargo deck was never walked |
| FREIGHTER | How does she roll? | The sea and sky lean; nothing walked on moves | The camera's up-vector is shared drawing code. First guesses: 1.4°, 9 s, 12 cm, 6.3 s, small enough that the sea never comes over the boat's boards (tested) |
| FREIGHTER | What do her officers wear? | The `registry` outfit's dark blue | Already made; a merchant officer's colour. ARCHIVE's night staff wear it too |
| FREIGHTER | How many aboard? | 37 on duty, six pairs | A bot that takes no cover finishes Agent two times in three at its best skill, and not at all at its average |
| Engine | `SceneChangeDef.Moves`, `Travel`, `TravelSeconds` | What a change moves travels first; hides, shows and message wait for it | General; a change with no moves is as it was |
| Engine | `UnlockDef.AfterSeconds` | A held door may wait after its objective | For something that has first to arrive |
| Engine | `SkyDef.SeaSway` (`SeaSwayDef`) | Null leaves every other level as it was | |

## Text written or changed, for Gavin to check

- Radio (Hask), new, with clips made by Piper: "He'll be below with the engines. The casing doors are aft: down the port one." (entering the alleyway); "Engine room. Their master is on the platform at the fore end, with the chief." (the port landing).
- On screen, changed: the winch now says "THE GANGWAY IS COMING DOWN" and, when it lands, "THE GANGWAY IS DOWN: ITS GATE IS OPEN" (was "THE GANGWAY IS DOWN"). The falls say "THE BOAT IS GOING DOWN ITS FALLS" and then, as before, "THE BOAT IS ON THE WATER: THE GATE TO THE LADDER IS OPEN".
- Not changed, and now a little out: the briefing's second paragraph lists the way aft without the engine room; R33's proposed story page says the master's orders are in the pantry (they still are).

## Engine rules added

Each general, each with a test in `FreighterRuleTests.cs`.

- **A change that takes time** (`SceneChangeDef.Moves`, `Travel`, `TravelSeconds`; `GameSim.Changes.cs`; `LevelState.PropShift`; one line in `GearView`).
- **A held door that waits** (`UnlockDef.AfterSeconds`; `GameSim.Unlocks.cs`).
- **A sea that leans and lifts** (`SeaSwayDef`, `SkyDef.SeaSway`; `SkyView`; one line in `GearView` so that what goes by rides it).

## Shared files touched

| File | What |
|---|---|
| `src/SilverSight.Game/Rendering/GearView.cs` | two lines: a loose prop's shift; a passing prop's lift |
| `src/SilverSight.Game/Rendering/SkyView.cs` | one field, and the dome's and the sea's world matrices when a level has a sway |
| `src/SilverSight.Sim/World/LevelDef.cs` | `SkyDef.SeaSway`, at the record's foot |
| `src/SilverSight.Sim/World/LevelState.cs` | `PropShift`, at the foot |
| `src/SilverSight.Sim/World/SceneChangeDef.cs`, `GameSim.Changes.cs` | R33's own rule, extended |
| `src/SilverSight.Sim/World/UnlockDef.cs`, `GameSim.Unlocks.cs` | `AfterSeconds` |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | four rows at the foot of FREIGHTER's block |
| `assets/levels/*.json` | regenerated |

New files: `Freighter.Cargo.cs`, `Freighter.Engine.cs`, `SeaSwayDef.cs`, `FreighterFightTests.cs`, four textures (`deck_awash`, `ship_wheel`, `boat_hull`, `ship_port`), two voice clips. `PoseClip.cs`, `RoomMeshBuilder.cs`, `Cases.cs`, the story files and the shared test lists: not touched.

For the merge: R33's "what the merge must wire" stands. Add to it that `Freighter.Vests` has three, and that the story page's report might say "through her holds, over her deck cargo and round her engines".

## Tests

- `FreighterFightTests` (new): every stage alone; the whole ship against everyone; no rail can be hopped.
- `FreighterRuleTests`: the gangway hangs hoisted and comes down on its fall (replaces the plate test); the sea leans and lifts and never comes over the boat; the well deck is awash; the bridge looks out over the whole length of her; what travels is only looked at.
- `FreighterTests`: the master is at the far end of the engine room from its doors; the engine room has two ways in; the row is a cut in the way; five officers in blue.
- `FreighterPlayTests`: the scripted run goes by the row, the engine room, and waits for the gangway and the boat.

## Seen and not seen

Seen in stills (`artifacts/a-*.png`): everything in the table. The five along the route: `a-07cargo` (out of the hatch: a lane between red and green containers, the stack's rail and the house beyond), `a-07row` (the row of containers with the sea alongside and the house ahead), `a-09gangway` (the gangway hanging in its sling over the gate, the house's front with its ports), `a-11engine` (a grating catwalk, a rail, cylinder heads with brass covers, pipes), `a-13winflash` (from the wheelhouse over the console: the deck cargo, the masts and the sea in a flash).

Not seen: anything moving (the roll, the gangway and the boat travelling, the wash and the well deck's water running); the boat on the water; the pantry and the wireless room after the changes; the second hold's tier; the starboard catwalk. Nothing was heard, the two new clips included. Nobody has played it.

