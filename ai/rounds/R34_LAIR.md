# R34: LAIR, hostile review and fixes

*25 Dec 2026 · Unattended · Reviews R30 (`R30_LAIR.md`) · Status: fixed, not played*

## Goal

Find what is wrong with LAIR as a stranger would, then fix it, worst first. Gavin's bar: "ensure levels end up feeling/looking like their theme and somewhat decent"; and of every level, "the levels tend to feel a bit too broad/open so you can bypass a lot of them". It is his own mission and the last but one: every still should say a villain's base inside a volcano, and the walk to Corvane should be a hard fight of several minutes.

## The review

### What was looked at

Twenty stills along the whole route, guards frozen, on Agent, at the light a player has (`artifacts/b-01-start.png` to `b-20-cell.png`, not committed), and R30's own `still-ride-south.png`.

| Still | What a stranger sees |
|---|---|
| `b-01-start` | A steel room with a teal band and a dark doorway. Reads as a base; nothing says volcano |
| `b-02-ledge`, `b-05-platform` | A square dark corridor in ropy rock, a strip of orange behind a rail on the right. The left half of the picture (the monorail's bed, its beam) is black |
| `b-03-slab` | Lava, a rail, a slab: reads. The wall over it is black |
| `b-04-sidecave` | Two men in the dark. The cave is not seen at all |
| `b-06-railrock` | The rail through the rock: a black square tunnel, one lamp |
| `b-07-carstood` | The works car at the tubes' platform: yellow, reads well. It is the only thing that does |
| `b-08-hall`, `b-10-pit`, `b-11-control` | The works: machines with gauges, the pit in teal light. These read as a villain's works. The control room is a bare floor with one desk island |
| `b-09-hallplat` | The works' platform from the hall: a black hole in a concrete wall |
| `b-12-corridor`, `b-13-mess`, `b-14-cinema` | A hotel corridor, a canteen with black boxes for tables, a cinema. Nothing says the mountain is round them |
| `b-15-station`, `b-19-dining` | The marble station and the dining room: both good |
| `b-16-ride-south` | **Muddled.** Three small windows in a brown wall, each with a glazing bar and scratches; beyond them another brown wall with its own barred windows; a strip of lava at the sill. Corvane is a few dark pixels behind three sheets of glass |
| `b-17-ride-north` | The same windows; a strip of lava at the sill (it is the floor of the sliver of "air" outside, drawn in the lava texture at window height), a black pillar. No lake, no rim, no sky |
| `b-18-ride-fwd` | The inside of the car: a plain panelled box |

### What a bot found

R30 measured the duel alone, fresh, and nothing before it. `LairFightTests` (new) sends a bot from the back door with everyone on duty: it walks the route, stops to shoot whoever is in view and near enough to be worth it, takes the cards off the men who had them, rides across and fights Corvane with whatever it has left.

| Clearance, player | Reached the car | Beat Corvane | Notes |
|---|---|---|---|
| Agent, average | 0 of 6 | 0 | Dead in the tubes in 15 to 45 s, four times of six on the first ledge. No vest before the pump hall, 118 m in |
| Secret, good | 1 of 4 | 1 | Three dead inside 35 s. The one who lived finished the walk in 150 s |
| Covert, near-perfect | 2 of 4 | 0 of 2 | Reached him with 18 and 58 health (no vests on Covert) and was dead in 4 and 5 s |
| Agent, good, a vest at the start (tried) | 4 of 4 | 4 | **Each duel lasted 3 to 6 s** |

So: the whole of a stretch's garrison comes to the first shot and the first fight is the whole stretch at once, with no armour; the duel, which R30 measured at 5 to 30 s, is three seconds for anyone who can hold a rifle on him; and on Covert Agent it cannot be won by the player the campaign says should win it, because R30's twelve wins in twelve were fought at full health.

Also seen in the bot's runs: the works car kills one or two of the garrison in most runs (they take the rail's bed as a short way to you), and a strafing player on the second slab goes into the lava.

### What can be bypassed

- Nothing by route: each gate is a cut and the rail is no way round one (R30's test, which holds).
- With the Tie Clip on the blue door the whole of the tubes can be run along the rail's bed in about 13 s, before the first car at 16 s. That is what the clip and the bare length of rail are for, and it costs the clip. Left.
- **The duel.** Three seconds of rifle fire from the doorway.
- The technicians' doors open to a hand, so "locked in a side room" asks nothing.

## The faults, worst first

1. **The ride does not read.** The set piece Gavin asked for ("his car runs alongside yours across the crater and he makes his offer from it") is small barred windows in a brown wall, a strip of lava at the sill, and a man who cannot be made out. No lake below, no rim, no sky.
2. **The duel is not a duel.** Three seconds. He stands in view on a gallery when you come in, runs across open floor firing, and has four of his fourteen places out in the room: "always moving, never in the open" is not met. He shows no flinch. On Covert Agent nobody arrives able to fight him.
3. **The tubes are a black box with an orange floor.** The ledge, the beam, the bed and the roof do not read; the side cave is not seen at all; nothing is the shape of a tube.
4. **The first fight is the whole of the tubes at once, with no armour**, and an average player on Agent does not get out of them. The vests are 118 m and 182 m in.
5. **The works car is not cover and cannot be heard.** It fills its bed, so nobody can stand behind it; it stands five seconds; it passes through rock behind a painted shutter; it has no sound, and its warning is a line of text only to someone already on the rail.
6. **The technicians are not locked in and are not seen to leave.** Any hand opens the door; freed, each stands a moment and vanishes.
7. **Corvane's way out is a picture of a door.** He walks to it and is gone.
8. **Nothing is heard of the lava or the ride.**
9. **The house guard are in dark suits** where `LOOKS.md` gives the lair's guards a teal uniform and an open helmet.
10. **The quarters and the control room say base, not volcano**: nothing of the mountain shows in them, the mess's tables are black boxes, the control room is a bare floor.
11. The works' and quarters' platforms are black holes in a wall from the room side.

## What was done

Stills are in `artifacts/` in this worktree (not committed): `b-*` before, `a-*`, `r1-*`, `c*`, `t*`, `q*`, `d1-*` after.

| # | Fault | What was done | Before | After |
|---|---|---|---|---|
| 1 | The ride does not read | One long window down each side of each car (sill 0.9 m, head 2.25 m, two slim posts) in place of three small barred ones. Only your car draws glass, and that glass is a chrome line at foot and head: you looked at him through four panes. His car runs 1.4 m from yours (was 2.4), is lit by two lamps and has pale walls, and he stands at his glass opposite the middle of your car: a man in a black suit and hat against a lit wall. The strip of lava at the sill was the floor of the "air" outside the window; that is now a steel sill a hand deep and beyond it nothing but the drop. The crater's two flat walls (120 m high, 150 m off, which filled the windows to the head) are a ring of 70 rock masses 235 m off or more, each its own height and angle, with a lower ring of scree inside them; the sky over it is night, cold and dark, where it was the same red as the haze. Rocks in the lake stay below the cars and no nearer than 24 m | `b-16-ride-south`, `b-17-ride-north` | `a-4-ride-south`, `a-5-ride-north` |
| 2 | The duel is not a duel | Rebuilt. He fires from ten places, none out on the floor: the three boxes of each gallery, at a marble balustrade (was a wire rail), and the two arches of each aisle, inside the jamb. Behind each is a place he waits out of sight. He steps out, fires, steps back, and goes to another by ways that do not cross the open floor: along the back of a gallery (the walled lengths are now only a passage along the outer wall), and round behind the lift by a new servants' passage with a baize door into each aisle and a back stair up to each gallery. A hit makes him flinch (0.28 s, at most every 1.4 s), holds his fire 0.7 s and sends him back out of sight at once, so he cannot be emptied into. He shows himself longer, and fires slower, at a lower clearance. Beaten out of sight, he comes out to his cover to be seen. Measured below | `b-19-dining` | `d1-dining`, `a-6-dining` |
| 3 | The tubes are a black box | New `Lair.Rock.cs`: the roof's corners filled in two steps in lengths of their own depth, ribs up the rail's wall, stone hanging from the roofs, six cracks in the walls that still glow, and a small teal marker lamp at the foot of the rail's wall every 8 m in all three stretches. The rock's own light is 0.28, 0.19, 0.145 (was 0.17, 0.125, 0.105) and its haze starts at 16 m (was 9). The garrison's eyes are set so that the tubes are as dark to them as before (`SensesDef.DarkBelow`, `LitAbove`) | `b-02-ledge`, `b-04-sidecave`, `b-05-platform`, `b-06-railrock` | `a-1-ledge`, `t2-sidecave`, `t3-railrock`, `t4-platform` |
| 4 | The first fight is everyone at once, with no armour | Tubes 10 on duty → 8; works 13 → 11; 32 on duty and 8 in parties, 40 in all. Vests 2 → 5: behind the back door, by the lockers through the blue door, the pump hall, the armoury, and on the landing outside the dining room, where a rifle is left too (at every clearance). Measured below | | |
| 5 | The works car is not cover and cannot be heard | A far platform across the rail at each of the three stops, with sandbags, a crate, a lamp and one of that stretch's people on it: they fire across the rail, and the standing car is between them and you (and between you and the hall, if you have crossed). The car is 8 m long (was 6) and stands 8 s (was 5), at 20 m/s (was 16). It sounds a horn as it sets off, hisses as it pulls up, and hums as it runs, louder as it nears. Anyone on the rail or in a room that opens onto it has "WORKS CAR 0:04" counted down at the top of the screen for the six seconds before it reaches them. The shutters at the ends of each stretch go up as it comes and down behind it, with the dark of a tunnel behind each | `b-07-carstood`, `b-09-hallplat` | `a-2-carstood`, `c2-far-works` |
| 6 | The technicians are not locked in and vanish | Each door has a padlock on the outside. The key to it is on one of that stretch's people (the works' two rooms share one key), or a round knocks the lock off ("LOCK SHOT OFF: THE DOOR IS FREE"). Freed, each gets up, goes out of their own door and to an emergency shaft off that stretch a few paces away (an alcove with a hatch and a green lamp), and is gone there | `b-20-cell` | `a-9-cell`, `t2-sidecave` (the green lamp) |
| 7 | Corvane's way out is a picture of a door | The baize doors are real. Let go, he walks out by the nearest and round behind the lift, and is gone only once he is there and nobody is looking | | |
| 8 | Nothing is heard of the lava or the ride | Lava seethes within 14 m of it; the ride rumbles with its speed and jolts as it sets off and arrives (`SoundDirector.Lair.cs`) | | |
| 9 | The house guard are in dark suits | `house_guard` is the lair's teal tunic and an open helmet with a teal band, and `house_guard_woman` the same on the woman's body: three of the twelve are women, as `LOOKS.md` has it. The works staff stay in grey boiler suits and hard hats: that is Gavin's answer of 25 Dec, which is later than `LOOKS.md` | `b-12-corridor` | `q3-corridor` |
| 10 | The quarters and control room say base, not volcano | The mess has a long window behind the servery onto a cavern with lava in it; its tables have cloths; the control room has a second desk, the reactor's board along its back wall and the line's diagram | `b-13-mess`, `b-11-control` | `q1-mess`, `q2-control` |
| 11 | The platforms are black holes from the room | Each now shows a lit dock across the rail (5) | `b-09-hallplat` | `c2-far-works`, `c3-car-works` |

### The fights, measured after

`LairFightTests`: the whole mission, everyone on duty, a bot that walks the route, shoots whoever is in view and near enough, takes the cards, picks up the vests on its way, rides across and fights Corvane with what is left.

| Clearance, player | Fought through and beat Corvane | The walk took | Was |
|---|---|---|---|
| Agent, average | 2 of 8 (3 reached him) | 280 to 490 s | 0 of 6 |
| Agent, good | 4 of 4 | 180 to 270 s | not tried |
| Secret, good | 3 of 4 | 205 to 245 s | 1 of 4 |
| Covert, near-perfect | 2 of 4 | about 150 s | 0 of 4 |

`LairPlayTests`: the duel alone, fresh, twelve fights each. Agent average 11 of 12; Secret good 10, average 5; Covert near-perfect 12, good 8. A duel that is won lasts 14 to 223 s, 60 s on average (was 3 to 6 s).

The bot stands in the open to shoot and never uses the cover, so a row it wins a person should. Its numbers swing a great deal with small changes: the average bot on Agent was none in eight, one, two and four in eight on four builds of this pass that differed only in lamps and two men. Take the table as "can be done", not as odds.

## What was left, and why

- **Agent may still be too hard for an average player in the tubes and the works.** Two in eight for a bot that stands in the open. It wants Gavin's play before any more men are taken out: with 40 in all it is already at his number.
- **The duel is lenient at the top.** A good bot beats him 8 times in 12 on Covert Agent when fresh, where the campaign's rule wants only a near-perfect one to. It was left because on Covert nobody reaches him fresh: the two near-perfect bots that got there had 20 to 60 health. His numbers (`DuelDef`) are first guesses and are the place to turn it.
- **The garrison still all come to the first shot in a stretch.** It is how every level's guards behave; fewer of them and more armour is what was done about it here.
- **The works car kills one or two of the garrison in most fights**: they take the rail's bed as the short way to you. It reads as their own bad luck; a rule to keep them off the bed when the car is due was not written.
- **A strafing player can go off a slab into the lava.** Left as built and as the radio warns; the slabs are 2.4 and 2.6 m wide.
- **The tubes' roof is rock stepped over a box**, not a round bore, and the rail's bare length through the rock is still square in section, with ribs and two glowing cracks.
- **The mess's window shows lit rock and lava close to**, not a view: it reads as a window onto the mountain's inside and no more.
- **The far walls of the crater stand still** while the lake's rocks and the pylons go by. At their distance it reads; a rim that slid would pop where the scenery comes round.
- **The pose for the cuffs, and everything in motion.** See "not seen".
- **Nothing on screen says the choice is there**, as settled.
- **The corridor of the quarters is still a hotel corridor.**

## Seen and not seen

The final five, looked at by Claude:

- `a-1-ledge`: the first ledge: ropy rock over the whole picture, the yellow line, the rail's bed and beam on the left with a teal marker, lava behind its rail on the right, two of the works staff ahead.
- `a-2-carstood`: the works car stood at the tubes' platform, yellow and teal with its chevrons, filling the bed beside the ledge; the lava behind its rail; rock overhead. The far platform is behind the car and is not in the picture, which is the point of it.
- `a-3-hall`: the pump hall: machines with gauges, the crane beam, a man in a hard hat, and on the left the platform's opening with the lit dock across the rail.
- `a-4-ride-south`: Corvane, in a black suit and hat, hands at his sides, at the glass of a lit cream and teal car a pace and a half from yours, between your window's two posts.
- `a-5-ride-north`: the lake of lava from the window, a black rock standing out of it, the rim's broken skyline in red rock all across, and dark blue night above it.

Also seen: `d1-dining`/`a-6-dining` (the dining room with marble balustrades to the galleries' boxes), `t2-sidecave` (the side cave: rock, a crate, two men, a glowing crack, the green lamp of the way out), `t3-railrock` (the rail through the rock, with ribs and a crack that glows), `c2-far-works` (the works' far platform through the hall's opening), `q1-mess` (the mess with the window behind its servery), `q3-corridor` (a house guard in teal and a pale helmet), `q2-control` (the control room with its second desk), `a-9-cell` (a technician's door in the side cave's wall with the padlock beside it: the wall there is still very dark), `a-8-service` (the servants' passage behind the lift: bare, narrow and dim; its light was lifted a little after that still and it was not taken again).

Not seen or heard:

- **Nothing moving, and nobody has played it.** Corvane stepping out and back, his flinch, his walk round behind the lift, his way out; the car arriving, its shutters; a technician going to the shaft; the crater going by.
- **No sound has been heard**: the horn, the brakes, the car's hum, the lava, the ride. All are first guesses on the synth.
- **The count "WORKS CAR 0:04" on screen** is tested as a value and was not looked at.
- The back stairs from inside; the far platforms close to; the landing's vest and rifle; the pit, the cinema and the station after the pass (they were not changed).

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| LAIR | What is "never in the open"? | He fires only from behind a balustrade or inside an arch, waits behind each out of sight, and never crosses the dining room's floor or the stair feet: a place he cannot reach without doing so is not gone to | Gavin's words. Cover that hides a man wholly is cover he cannot shoot from, so each place has two spots |
| LAIR | How does he get about? | A servants' passage round behind the lift, a baize door into each aisle, a back stair to each gallery | There has to be somewhere that is not the open. A player who follows him in has him in a passage two metres wide |
| LAIR | What does a hit do to him? | A short flinch, his fire held, and back out of sight; never lamed, never disarmed | He showed nothing until the last hit, and a man who stands to be emptied into is three seconds' work |
| LAIR | Does the duel change with clearance? | He stands 1.2 s longer and waits 1.7 s longer between shots for each second a guard of that clearance takes to react | An average player needs longer to find him, and takes his rounds standing |
| LAIR | His numbers | Health unchanged (three guards'). Hit chance 1.8 times a guard's (was 2), damage 0.85 (was 1.5), a round every 0.2 s plus the above, run 5.2 m/s | Measured with the bots until the order was average on Agent, good on Secret, near-perfect on Covert through the whole mission |
| LAIR | How many, and how much armour? | 32 on duty and 8 in parties; five vests, one behind the back door and one on the last landing | Gavin's forty. The first vest was 118 m and twenty men in |
| LAIR | The works car as cover | Far platforms across the rail, manned; the car 8 m and 8 s | "Cover while it stands at a platform" needs someone on the other side of it |
| LAIR | The technicians' doors | A padlock outside; the key on one of that stretch's people, or shoot it off | "Each locked in a side room." Both of the ways the task named |
| LAIR | Where does a freed technician go? | Out of their door to an emergency shaft off that stretch | Seen to leave; not sent back through blast doors and along a rail with a car on it |
| LAIR | The garrison's colours | House guard in `lair_teal` and open helmets, men and women; works staff grey, as Gavin said on 25 Dec | `LOOKS.md` is clear for the guards; Gavin's later answer is clear for the staff |
| LAIR | Lighter tubes and the garrison's sight | `SensesDef.DarkBelow` 0.3 and `LitAbove` 0.58 for this mission | The lighter rock alone took the average bot from four in eight to none: guards see further the lighter you are |
| Engine | A padlock | `DeviceDef.ShotOpens`: a key lock that a round or a blast opens instead of sealing | General; the default is unchanged |
| Engine | Which safe room does a freed hostage make for? | `MissionDef.NearestSafeRoom`: the least walk, where a mission asks; the first there is a way to otherwise | General; the default is unchanged |
| Engine | A car on a line | `RailCarDef.Shutters`, `ShutterMetres`, `DueLabel`, `DueSeconds`; events `RailCarHorn`, `RailCarStopped`; `GameSim.RailCarDue` feeds the count at the top of the screen | General |
| Engine | A duel's ground | `DuelDef.Backs`, `Open`, `Ways`, `FlinchEverySeconds`, `StandPerReaction`, `GapPerReaction`. A duel with none of the first three behaves as before but for the flinch | General |

## Text written or changed by Claude, for Gavin to check

- On screen: "WORKS CAR" (with a count), "LOCK SHOT OFF: THE DOOR IS FREE".
- No line of the briefing, the radio or Corvane was changed, and no clip was made or changed. **Two lines are now a little off and were left for Gavin**: the briefing's "Varrick has four launch technicians locked up" is truer than it was; Quill's note does not mention the vests or the padlocks; and Corvane's "His letter is on the sideboard" is still said of a letter that is on a small table at the far end of the north aisle (as R30 built it).

## Engine rules added

Listed under "Decisions to log" (Engine rows). Each has a test: the padlock, the nearest safe room and the way out in `ATechnician_IsLockedIn_...`; the shutters, the horn, the brakes and the count in `TheWorksCar_KillsOnTheRail_...`; the duel's ground and flinch in `TheDuel_HeTakesThreeGuardsWorth_...`.

## Shared files touched

Additions only, nothing reordered.

| File | What |
|---|---|
| `src/SilverSight.Sim/World/LevelDef.Gear.cs` | `DeviceDef.ShotOpens` at the end of the record |
| `src/SilverSight.Sim/Gear/Devices.Power.cs` | One `if` in `Break`, and the constant `LockShotOff` |
| `src/SilverSight.Sim/World/MissionDef.cs` | `MissionDef.NearestSafeRoom` at the end of the record |
| `src/SilverSight.Sim/Actors/People.Walk.cs` | `Leave`: the nearest safe room where asked |
| `src/SilverSight.Sim/Core/SimEvent.cs` | `RailCarHorn`, `RailCarStopped`, `RideMoved` at the end of the enum |
| `src/SilverSight.Sim/GameSim.Countdown.cs` | Five lines: the car's count |
| `src/SilverSight.Sim/World/RailCarDef.cs`, `RideDef.cs`, `GameSim.Hazards.cs`, `GameSim.Ride.cs`, `GameSim.Duel.cs`, `Actors/Guards.Duel.cs` | LAIR's own rule files from R30: extended (the last rewritten) |
| `src/SilverSight.Sim/Bodies/PoseClip.cs` | `HouseGuard` redefined, `HouseGuardWoman` added and listed in `All` |
| `src/SilverSight.Game/Audio/SoundDirector.cs` | Four lines: `LoadLair`, `HushLair`, `ApplyLairEvents`, `UpdateLair` |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | Four rows at the end: `car_glass`, `uniform_teal`, `cloth_lair_teal`, `helmet_lair` |
| `tools/SilverSight.TextureGen/LairPainters.cs` | LAIR's own: `armoured_glass` repainted (no wire), the four new painters |
| `assets/textures/generated`, `assets/levels/halcyon.json`, `assets/levels/custom/example.json` | Regenerated |

New files: `Sim/Levels/Lair.Service.cs`, `Lair.Cells.cs`, `Lair.Rock.cs`; `Game/Audio/SoundDirector.Lair.cs`; tests `LairFightTests.cs`, `LairFighter.cs`, `LairDuelBot.cs`. `GameSim.DuelSpared` and its meaning are unchanged. `PersonnelFile`, `ScreenFlow`, the host, `Cases`, `StoryBook*` and the other three new levels were not touched.

For the merge: `LOOKS.md` wants `house_guard`, `house_guard_woman` noted as built; `DECISIONS.md` the table above; `BACKLOG.md` "What was left".

## Tests

- New: `LairFightTests.TheWalkToCorvane_FoughtByABot_WithEveryoneOnDuty` (four rows).
- Rewritten: `TheDuel_HeTakesThreeGuardsWorth_AHeadShotIsNotTheEnd_AndBeatenHeYields` (a minute of him: shows himself six times or more at three places or more, in no open room between them, in the floor's view no more than 3 s of it, goes by the servants' passage, and beaten he comes out to his cover); `ATechnician_IsLockedIn_TheKeyIsOnSomeoneInThatStretch_OrTheLockIsShotOff_AndFreedTheyAreSeenToGo`.
- Extended: the works car's (far platforms, shutters, horn, brakes, count), the garrison's (32, teal), the mission's (five vests), the whole-mission runs (padlocks, keys), the duel's table (a bot that aims at whatever of him shows).
- `.\dev.ps1 check`: ALL GREEN, 0 warnings, 2656 passed, 1 skipped, smoke OK; `artifacts/smoke.png` is the rig's corridor as ever.

## Result

Fixed, not played. Waiting for Gavin.
