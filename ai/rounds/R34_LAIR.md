# R34: LAIR, hostile review and fixes

*25 Dec 2026 · Unattended · Reviews R30 (`R30_LAIR.md`) · Status: in progress*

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

*(Filled in as each is done.)*
