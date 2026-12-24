# R29: TOWER, the hostile review's fix pass

*25 Dec 2026 · Unattended · Status: done, unplayed · Branch `r29-tower`*

## Goal

Take the general pass's fault list for TOWER (`R29_REVIEW.md`) and fix it, worst first, until five stills along the route each read as "a city office tower at night" to someone who has not been told. Gavin's bar: "ensure levels end up feeling/looking like their theme and somewhat decent".

## The faults, and what was done

| # | Fault (general pass) | What was done |
|---|---|---|
| 1 | Every floor a few small dim boxes; no trading floor or lobby reads | The floor plate is 46 m by 22 (was 34 by 14). The trading floor is one hall, 27.7 m by 17.5, with eight pillars, four rows of dealing desks, four standing price boards, a glass box for the chief dealer, and a gallery along the back four steps up behind a rail. The lobby is a marble hall 33 m by 22 and 6.6 m high (the lobby now takes two storeys, so every floor above is one higher), with pillars, a reception desk, planters and benches |
| 2 | No windows where it matters | Every floor above the lobby is glass from knee to over the head along its street side (24 to 34 m of it a floor) and its back rooms are glazed too. The lobby's front is glass 5 m high onto the street. Six lit towers stand across the street and behind, near enough to fill a window |
| 3 | The loud half has nothing to hide behind | Pillars and price boards 2.3 m and more (standing cover), a low wall along the gallery, filing banks, the lobby's pillars, planters and desk; in the street, parked cars, two vans and lamp posts |
| 4 | The lifts do nothing at the trip | A lift car stands open and lit on every floor, with a green lamp over it. When the alarm first rings the doors shut and bar, and a red lamp comes on over each (`DoorDef.ShutsOnAlarm`, `GameSim.Lockdown.cs`). A car with the player in it is left open |
| 5 | The roof is bare | The pad you were put down on, painted, with corner lamps; a motor room, tanks, plant, ducts, a mast with a beacon; a lit sign and a green lamp at the stair head |
| 6 | Street, front and stairs never seen | Seen (stills below). The street is new: pavements, a canopy with the firm's name over two sliding doors either side of a revolving one, four street lamps, five cars, two vans, lit shop windows opposite |
| Bypass | "The quiet half can be skipped by simply shooting" | An alarm at any time now brings the armed response up: three out of the executive pantry, then three out of the sorting room (alarm waves 1 and 2). Loud at the top costs on every clearance |
| Textures | No new textures; it looked like EMBASSY | Ten: `glass_wall`, `wall_panelled`, `wall_office`, `carpet_grey`, `marble_wall`, `ticker_board`, `lift_door`, `asphalt`, `car_paint`, `tower_lit` |
| Text | "top four floors"; the cheque "from the partners' safe" | Both fixed (see the text list) |

The floors, top to bottom:

- **Roof:** the pad at the east end, plant between you and the stair head at the west.
- **Penthouse, the chairman's flat:** living room with a piano and a bar behind it, dining room laid for ten, his study, his bedroom. Wallpaper and parquet.
- **Executive floor:** waiting room, six secretaries' desks, the boardroom behind them, the two partners' office. Oak panelling.
- **Records floor:** reading room, six bays of stacks in two blocks, the guard room and a sorting room behind, the strongroom (no glass).
- **Trading floor:** lift lobby, the hall and its gallery, east lobby.
- **Lobby:** lift hall, the great hall, the night desk's office behind the lifts. Out by either street door.

Still one way down: the two stairs take turns, and each floor is crossed through its rooms in a row. The test that removes each flight in turn still holds.

## Proof: the stills

All in `C:\Users\Gavin\AppData\Local\Temp\claude\s\752312738086\scratchpad\wt\r29-tower\artifacts\`. The city is seen through glass in 2, 2b, 3, 4 and 5.

| Still | Where | What it shows |
|---|---|---|
| `r29-tower-1-roof.png` | The roof, from the pad | Pad stripes, plant, the stair head's lamp, lit towers all round |
| `r29-tower-2-penthouse.png` | The chairman's living room | Sofas on a rug, a guard, a wall of glass with the lit tower opposite |
| `r29-tower-2b-executive.png` | The partners' office | Panelling, two desks, the glass wall and the city |
| `r29-tower-3-records.png` | The reading room | Glass down the street side with the tower opposite close, the door to the stacks |
| `r29-tower-4-trading.png` | The trading hall from its gallery | Pillars, desks with screens, a price board, the glass box, the front glass beyond |
| `r29-tower-5-lobby.png` | The lobby from behind the desk | Tall hall, pillars, the glass front with the street and the canopy lamps through it |
| `r29-tower-6-street.png` | The street, looking at the entrance | Canopy, glass doors, the lit hall inside, lit floors above, a van |

Earlier looks kept beside them: `t1-*` (first build, too dark), `t2-*` (the lift open on the records floor, the stair, the gallery, the street along its length), `t3-*`.

Before: `r29-tw-*` from the general pass.

## Not seen, not played

- Nobody has played it. Nothing has been seen moving: the lift doors shutting, the red lamps, the glass breaking, the parties coming up.
- Not looked at in a still: the bar, the boardroom, the bedroom, the stacks, the strongroom, the guard room, the night desk's office, the east lobby, the lobby's lift hall.
- The whole-mission runs still have the guards sent away. The fight itself is untried: 21 of the firm's guards on duty, 6 on the alarm, 15 in the four parties.

## Left, and why

- **The lift goes nowhere.** It is a car to look into, not a way between floors: a working lift would be a way to skip floors.
- **The revolving door** is two panes of glass crossed under a brass ring. It can be shot out and walked through.
- **The gallery's headroom** is 2.3 m (the floor's 3 m less its 0.72 m rise).
- **The marble's veins** are still busy close up.
- **Cover in the top half** is furniture at desk height, on purpose: it is the quiet half.
- **Five checker warnings**: props standing in front of glass (a rack, a desk, the gallery's wall across its own rail). None is in a way through.
- **Armed response still wear Registry blue** (`tower_response`); PRISON's contractor black was not on this branch's brief to change.
- **The radio lines are unchanged**, so no clip had to be remade. One still says "The street door is at the far end", which is still true of the hall.

## Engine rule added (shared files)

- `DoorDef.ShutsOnAlarm` (an init property on the record, in `World/LevelDef.cs`).
- `GameSim.Lockdown.cs` (new) and one line in `GameSim.Step` (`StepLockdown();` after `StepParties`).
- `tools/SilverSight.TextureGen/TowerPainters.cs` (new) and ten lines appended to `TextureCatalog.cs`.
- `Sim/Story/StoryBook.Cases.cs`: one line (the evidence).

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| TOWER | How big? | 46 by 22 m a floor, the lobby two storeys | The review: "a few small dim boxes" |
| TOWER | How is the lobby made tall under the trading floor? | The lobby takes two storeys; `FloorY` puts everything above it one higher, and the stair to it has 36 steps | Simpler than a podium outside the tower's plan |
| TOWER | Do the lifts work? | No: they stand open and shut at the alarm | A lift that moved would skip floors; Gavin asked for one way down |
| Engine | How do doors shut at an alarm? | `DoorDef.ShutsOnAlarm`: shut and barred when the alarm first rings, but for one with the player in the dead end behind it | Any level can use it; nobody is shut in |
| TOWER | What makes quiet worth it at the top? | The alarm's two waves are armed response who come up to you | The review's bypass note |
| TOWER | A mezzanine? | A gallery 0.72 m up along the hall's back, by four steps at each end | Rooms are one floor each; a true second level over the hall would need a floor between at 3 m |

## Text written or changed, for Gavin to check

- Briefing 1: "Calder & Voss Mineral Survey has a tower in the city to itself and has never surveyed anything. It pays for an island. Its books will say which."
- Briefing 2: "You go in from the roof. The top floor is the chairman's flat and the one below it is the partners': a few of the firm's own guards, and the cleaners, who are nobody's enemy. The records are a floor below that, in a strongroom. The combination will be somewhere a partner can find it."
- Briefing 3: "Opening that safe will be noticed. The lifts lock the moment it is, so the way out is the stairs, and they will be coming up them. The stairs change ends at every floor: to go down you cross the building, the dealing floor and the front hall last."
- The story's evidence line for mission 11: "A cancelled cheque from behind the chairman's picture. The payee's mark is a circle cut by a single line."

## Tests

- New: `EveryFloorIsGlassToTheCity_TheTradingFloorIsOneHall_AndTheLobbyIsTallBehindAGlassFront`, `TheLifts_StandOpenUntilTheAlarm_ThenShutForGood_AndNobodyIsShutIn`, `AnAlarmAtTheTop_BringsTheArmedResponseUp_SoGoingLoudEarlyCosts`.
- Changed: the whole-mission run's route at each clearance (it now also checks the lock-down), the safe's place, the stair helper for the long lobby flight.
- `.\dev.ps1 check`: 0 warnings, 2201 passed, 1 skipped, smoke OK.

## Progress log

- Read the review, R27 and the settled answers. Rebuilt the plan, the glass, the hall, the gallery, the lobby, the street; added the lift rule and the textures.
- First stills too dark: raised the ambient light indoors and out, added the near towers and a lit-tower texture.
- Acceptance stills taken and looked at; check green; committed.
