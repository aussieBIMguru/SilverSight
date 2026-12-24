# R29: PRISON, the hostile review's fixes

*25 Dec 2026 · Follows [R29_REVIEW.md](R29_REVIEW.md) (the general pass) and [R25_PRISON.md](R25_PRISON.md) · Unattended · Status: for Gavin to play*

## Goal

Take PRISON's fault list from the general pass and fix it, worst first, until the level reads as a secret prison and its three floors read as three places. Gavin's bar: "ensure levels end up feeling/looking like their theme and somewhat decent".

## Faults taken, and what was done

| # | Fault | What was done | Before | After |
|---|---|---|---|---|
| 1 | Three floors of the same corridor | Each floor has its own walls, floor, ceiling and light. Cells: green gloss over stained grey with damp running down it, a wet floor, pipes, drains, barred doors, green light. Middle: cream over dark boarding, brown lino, a hung ceiling, hard white light, desks, cabinets, glass. Top: brick painted white over oxblood, boards, warm light, lockers, a laid mess. Eight new textures | `r29p-before-block`, `-middle`, `-top` | `r29p-block`, `r29p-middle`, `r29p-top` |
| 2 | The first view is black | The cell is lit from over the shelf, and you start in the corner by the door looking at it | `r29-pr-spawn` (general pass) | `r29p-cell` |
| 3 | The end is a blank wall | A walled yard under floodlights with drifts, a sentry box and a lorry; its gate standing open; a road beyond between banks of snow and trees; a paler sky; snow falling | `r29-pr-road` (general pass) | `r29p-yard`, `r29p-building` |
| 4 | The shutter's clock read 1:15 for a minute's wait | The clock now counts to the moment there is room to get under a rising door, not to the top of its travel. It reads 1:00 and reaches 0:00 when you can go | | |
| 5 | The bay has almost no cover | Three concrete barriers near the shutter facing the way they come, a lorry backed in, a workbench, tyres; five lamps where there were two | `r29p-before-bay` | `r29p-bay`, `r29p-bay2` |
| 6 | Too hard at the start | The store's man is asleep and one of the two beyond the gate has moved up to the landing. The same bot fight: average now wins 2 of 3 (was 1 of 3), good 3 of 3 | | |
| R25 | The meal guard was already in the cell | They start in the block by a trolley, open your door, come in and set the meal down with their back to the room. Tested on Agent and Covert: they do not see you in the corner | | `r29p-celldoor` |
| R25 | The other prisoner said nothing | They speak when you come into their cell: where your things are, and that they will run when the shutter starts. Two new clips | | |

Rooms also opened up so that it is not all doors off a corridor: the day room is an open bay of fixed steel tables off the cell block (`r29p-dayroom`), intake is a hall with a counter under glass (`r29p-intake`), the mess is open to the top corridor (`r29p-mess`), and the office has three desks and a glass screen (`r29p-office`).

## The five stills that are the proof

Would a stranger say "a secret prison", and are the three floors three places?

1. The cell: `artifacts/r29p-cell.png`. Green gloss walls, a vent, a steel shelf, a cot. Yes.
2. The cell block: `artifacts/r29p-block.png`. A long green corridor, pipes, barred doors, the day room's tables. Yes.
3. The middle floor: `artifacts/r29p-middle.png`. Cream and boarding, lino, a notice board, cabinets. An office floor; unlike the block.
4. The loading bay: `artifacts/r29p-bay.png` (and `r29p-bay2.png` looking back). Iron walls, lane lines, crates, a lorry, the striped shutter. Yes.
5. Outside: `artifacts/r29p-yard.png`. Grey panels with snow on the ledges, wire gates open, a road and trees, snow in the air. Yes.

The top floor is `artifacts/r29p-top.png`: painted brick and lockers, unlike either floor below.

## What was left, and why

- The plan is unchanged: each floor is still one corridor with rooms off it. It was kept so that the gates, the route and the tests hold; the rooms were opened to it instead. A floor with a different shape (a two-storey cell hall, say) is the next step if this is not enough.
- A cell's front is a wall with a barred door in it, not a wall of bars.
- Nothing forces you to stay in the bay for the hold. The parties come to wherever you are, and the shutter is the only way out, so it was left.
- Hask still does not open the last door, and "stamped on the cell lock" is still not in.
- Dark wood (the counters and mess tables) draws nearly black under these lamps.
- The trees on the road are a trunk with a box of leaves on it.
- The whole-mission runs still have only the three card carriers in them.
- Nothing has been seen moving or heard: the guard coming in, the snow, the two new clips.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| Engine | What does a rising door's clock count to? | To the moment there is room under it (`DoorRules.BlocksBodiesBelow`), in `GameSim.Countdown.cs` | PRISON's shutter read 1:15 for a wait the level calls a minute. One shared line; `SharedRulesTests` changed to match |
| PRISON | How to make the first fight fairer | One man asleep, one moved upstairs; nobody removed | Keeps 33 on duty; the bot's numbers are in the play test |
| PRISON | Snow outside | `LevelDef.Blizzard` with a first whiteout ten million seconds off: SUMMIT's falling snow without its whiteouts | No new rule needed |
| PRISON | Where you start | In the corner beside the cell door, out of the meal guard's arc as they come in | They must be able to walk in without seeing you; tested at Covert |

## Text for Gavin to check

- The other prisoner: "You are the one they call Warden. Your things are in the property store, the floor above." then "Start the shutter and I will run for it. Do not wait for me." (spoken in guard voice d).

## Shared files touched

- `src/SilverSight.Sim/GameSim.Countdown.cs` (three lines) and `tests/SilverSight.Tests/World/SharedRulesTests.cs` (three lines).
- `tools/SilverSight.TextureGen/TextureCatalog.cs` (eight lines appended after `cap_black`); new `PrisonPainters.cs`.
- `assets/levels/halcyon.json` and `custom/example.json` regenerated; eight new textures; two new voice clips; the contact sheet.

## Tests

New: `TheMealGuard_OpensTheCellDoor_ComesIn_AndTurnsTheirBack_WithoutSeeingWhoIsInTheCorner` (Agent and Covert), `EachFloorIsItsOwnPlace_TheBayHasWallsToHoldFrom_AndOutsideIsAYardAGateAndARoadInFallingSnow`, `TheOtherPrisoner_SpeaksWhenYouComeIn_AndSaysWhereYourThingsAre`. Changed: the first-fight bot test now asks for 4 wins in 6; the shutter's clock test.