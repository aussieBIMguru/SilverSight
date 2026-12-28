# R46: SUBWAY

*Written 28 Dec 2026 · Milestone M16, Act Two mission 5 ◆ · Unattended · Status: **Passed by Gavin**; one sound fix for him to hear · After R44; R45's review comes later (D-350)*

## Goal

`--bay subway` is playable: down into a shut station, along two running lines between the trains, past the Meridian men who are looking for Quill too, to the door he is hiding behind.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What is it? | Quill went underground after SIEGE, was traced in RAID and has been silent since. Find him, between the trains (`ACT2_STORY.md` §4) | Gavin |
| What does a train do? | A rumble and a light, then get into a nook or be hit | Gavin |
| Men on ropes | They come down from above, out of vents and shafts. **The rule is made here so that later missions can use it**, such as QUARRY's helicopter drops | Gavin, 28 Dec |
| Objectives | Find Quill's base; restore power to the signals; never be seen by a patrol (`ACT2.md` §2) | Gavin's tasks; which clearance has which is Claude's default |
| The way through | More stations and less tunnel than first drafted | Gavin, 28 Dec |
| A live rail? | On the south line only. It hurts badly and doesn't kill | Gavin, 28 Dec |
| A fight at Quill's door? | A short one, about 45 s, while he undoes his locks | Gavin, 28 Dec |
| How do you see? | Night vision for you; "bad guys have torches when needed" | Gavin, 28 Dec |

## Defaults unless Gavin says otherwise ◇

- **The patrols** wear track workers' orange vests over their own black. Two or three real track workers are about as well. Harming one fails the mission.
- **Being hit by a train is death**, for guards as well as for you, so one can be used against them.
- **What the signals are for:** without them the only warnings are the sound, the wind and the light. With them, a lamp by every nook turns red when a train is due. The cabin is on the way at every clearance, but only Secret Agent and up must do it.
- **"Never be seen"** counts up to Quill's door. The fight there isn't held against you.
- **Kit:** the Crimson 8 and its silencer, two stun grenades, the goggles on G. A train's headlamps white them out.
- **Names, signs and the map on the wall** are our own, and like no real city's.

- **Where they drop:** twice before the door, and again at it. First from the street vent over the first platform, as a lesson seen from a distance; then from the shafts over the lost station. On Covert Agent, being seen by them counts as being seen by a patrol, so the first drop can be hidden from.

## The way through

Everything runs west to east. Two lines side by side, trains one way on each. **Three stations with short tunnels between them** (Gavin), so most of it is rooms and the trains are what divides them. A car's line in the engine is straight and along X (`RailCarDef`), so the lines are too.

| # | Place | What happens | What ends it |
|---|---|---|---|
| 1 | **First station: shut** | In by a street grille to the ticket hall: boarded booths, old posters, one pair seen before they see you. Down the stopped escalators to the platform. Two men come down ropes from a vent over the far end, in plain sight. The first train goes through while you are safe on the platform | Off the platform's end |
| 2 | **North line** | A short run between trains. Nooks on alternate sides, close together. A patrol uses them too | The next platform |
| 3 | **Second station: the junction** | Where the lines meet: two platforms, a footbridge, staff rooms, and the signal cabin up a ladder with windows on both lines. The signals' power, and the Meridian's own map of where they have looked | Over to the south line |
| 4 | **South line** | A short run, faster trains, a live rail, a stalled works train to go through or round | A gap in the wall |
| 5 | **Third station: the lost one** | Closed for fifty years and on no map. The search party has set up on its platforms, with trains going through between them. If it goes loud, more come down the old air shafts. The mission's big room | The staff passage behind the tiles |
| 6 | **Quill's way in** | Old shelter tunnels: bunks, a kettle still warm, trip wires that are plainly sincere, notices to Pemberton. Short | A tiled wall with no door in it |
| 7 | **The door** | Quill, through the wall: "One moment. There are eleven locks." About 45 s. Those who followed you arrive, some from the sewer vents overhead | He lets you in |

- **Turn** (`ACT2_STORY.md`): he wasn't hiding from the Meridian. He was hiding from whoever gave them the plans of the house.
- **C**, **E** and **S**, the voice lines and the dossier: drafted when the layout is settled.
- Stroud isn't heard here: he has had two missions running.

## Rules it needs

| Rule | What | Starts from |
|---|---|---|
| **Two lines** | More than one car in a level, each on its own clock, several carriages long | `RailCarDef`, `GameSim.Hazards.cs`: one car today |
| **The warning** | Rumble, then wind and dust, then headlamps growing on the walls, 4 s or more before it arrives. Felt before it is read | The car's horn, its message and its count at the top of the screen |
| **Nooks** | Clear of the train by a margin that can be seen. A test stands a player in every one | |
| **Guards and trains** | Patrols step into the nooks when one is due, and don't walk to their deaths in a chase | New. LAIR's car kills some of its own garrison (`BACKLOG.md`) |
| **Signals** | A lamp by each nook, driven by the same clock as the train | New |
| **Down a rope from above** | Two to four men slide straight down from a point overhead, any height from 4 m to 20 m, one after another on one or more ropes. Grit falls and the grille clangs first; then the rope, then boots. They can be shot on the way down, and fall. They land ready, step clear and join the fight or the patrol. **Where the rope hangs from is only a point**, which may move: a vent here, a helicopter in QUARRY. A dark vent is drawn on the ceiling, since the engine can't open a hole in one | `BreachDef`, `Guards.Breach.cs`: the ropes, the warning and the trigger are there, but today it is a 2.6 m drop and a swing through a window |
| **Live rail** | A strip that hurts on touch and can be stepped or jumped over | `DeadlyFloorDef` works by whole rooms |

## Risks, first

1. Guards who live beside trains without looking stupid. Built and tested in a bay before any level.
2. Dying to a train you couldn't have known about. No nook further than the warning allows, proved by a test that runs the line at every moment of the clock.
3. A long straight tunnel with a train in it, against the drawing budget.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Two lines, long trains, warnings, nooks, live rail and guards who mind them, in a test bay. The rope drop in the same bay, from a vent at 5 m and from a moving point at 15 m | Tests above pass; seen in stills; frame held | **Done**; frame measured with the level in P1 |
| P1 | The way through in grey | A scripted player walks it on every clearance, never struck; bench in budget | **Done** |
| P2 | People, objectives, the signals, the lost station | Every objective can be done and failed for a stated reason | **Done** |
| P3 | Quill's tunnels, the door, the end | The mission can be finished on every clearance | **Done** |
| P4 | Dressing, theme, voices, dossier, the desk | Five stills that say what it is without being told | **Done** |
| P5 | Hostile review, bots, balance. The review covers look, feel and fun as well as faults (Gavin, 28 Dec) | Findings dealt with | **Done**; what was left is in the backlog |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] From any point on either line, a player who moves at the first warning reaches a nook (tested from every two metres)
- [x] No guard is struck by a train on their ordinary rounds
- [x] LAIR's works car behaves exactly as it did
- [x] A man on a rope can be shot, lands where he should, and never lands on the player, on another man or in front of a train; window ambushes behave exactly as they did
- [x] A bot finishes on every clearance
- [x] Seen on screen, or listed as not seen

## Progress log

**P0, the rules (28 Dec 2026).** `--bay tracks`: a platform between two lines, nooks, a live rail, a vent and a tall shaft.

- **Trains** (`TrainDef`, `GameSim.Trains.cs`). Where one is comes straight from the clock, so the sim, the picture, the guards and the tests agree. It kills whoever it reaches, and nobody sees or shoots through it as it passes. Its headlamps light the tunnel, show you up to guards, and can be seen as two points far beyond where the level stops. LAIR's car is untouched.
- **Guards** (`Guards.Trains.cs`). On the line with a train due they run for the nearest nook; safe, they don't step out in front of it. One walked the line for five simulated minutes and was never struck, nor were men chasing the player across it from six seeds. First version: one was struck, because a new order could replace his way to the nook.
- **Ropes from overhead** (`DropDef`, `GameSim.Drops.cs`, `Guards.Drop.cs`). Clang and grit, rope, men. Tested from 4, 8 and 15 m and from something moving at 2 m/s. They stop short of anyone under them, for a second and a half at most, and fall if shot. The window ambush is untouched.
- **Live rail** (`LiveRailDef`). 35 damage a touch, once a second, armour no help, always leaves 5.
- Every number is a first guess. The sounds haven't been heard by anyone.

**P1 to P4, the mission (28 Dec 2026).** `--bay subway`: Lantern Row, Cutlers Cross and Orchard End, and Quill's shelter off the last.

- **The way through** is as the table above, with staff rooms and a signal cabin between the junction's platforms where a footbridge was planned (D-354). A scripted player does every objective on every clearance.
- **The platform's edge was a trap.** At half a metre the test of running from a train found people meeting it as a wall. It is 0.38 m now: anyone can step off the line onto a platform (D-355).
- **Nobody is struck on their rounds** in four simulated minutes on Agent and Covert. From every two metres of both lines, a player who sets off a second after the warning is clear in time.
- **Quill talks through his door** as the locks are undone, over a count on screen. `UnlockDef.Label` shows the count and `RadioCueDef.AfterSeconds` times the lines.
- **The search party** wear orange vests and sleeves over black. The three real track workers wear yellow hats and carry nothing.
- **Fought through** by a bot that never hides. The counts first written here (8, 9 and 4) were wrong: the test counted runs that hadn't finished. See P5. The first room's men carry pistols, after rifles there killed an average player one time in three.
- **Theme:** C minor at 142, with wheels over rail joints under everything. Nobody has heard it.
- **Seen on screen:** every room, trains coming and passing, the first rope drop, Quill. **Not seen:** the fight at the door in motion.

**P5, two hostile reviews (28 Dec 2026)**, by agents that hadn't built it.

- **Faults: 13 found, 12 fixed.** Among them: radio lines that had stopped being true were still said; harming Quill counted as harming a track worker; guards rolled in front of trains; the fight test passed runs that never finished. Left: `GameSim.cs` is 527 lines.
- **Look, feel and fun: 6.5 out of 10, and about 8 with its first five points done,** which they are. Best: standing in a nook as the lit windows go by. Worst: from the door to the end.
  - *The end:* Quill now stands in a home, with a red rug, two lamps and too many clocks. Once you are in and nothing else is left to do, the outer door shuts, is barred and is beaten on for the seven seconds the inner one takes. After 20 s they break through.
  - *Trains:* headlamps white out the goggles; the passengers have round heads and one has a newspaper.
  - *Signals:* a glowing bar over every nook, and the cabin's board lights up when they work.
  - *Places:* tins on string that rattle, a handprint in the dust, sandbags, new posters and notices, phone boxes.
- **Found by the new test:** the men after you kept opening Quill's door as it shut, since guards open locked doors. It is barred now.
- **Fought through:** 11 of 16 on Agent, 10 of 16 on Secret, 4 of 12 on Covert, finishing every time it counts. **Crossed unseen on Covert,** by stretch, out of 24: ticket hall 12, first platform 11, north line 8, junction 15, south platform 5, south line 9, lost station 5.
- **Bench:** every view inside 60 a second and both budgets. The heaviest is the lost station: 3,744 shapes, 6,170 flat triangles.
- **Tests:** 3,849 run, 3,848 pass, 1 skipped by design.

## Words Claude wrote, for Gavin to change

- *Hask, on the radio:* "Quill has gone to ground under you. The Meridian think so too. Get there first." · "White paint means a nook. When you feel the wind, be in one." · "They have the staff rooms. Somebody in there is marking a map." · "They run faster here. There's a siding halfway. They can't reach you there." · "Shut for fifty years, and on no map. Look for hollow tiles, at the far end." · "Is that kettle warm? Then we have the right tunnel." · "A wall with a doorbell. That's Quill. Ring it, and get behind something."
- *Quill, through the door:* "One moment! There are eleven locks." · "That's three. Mind the vents, they come straight down." · "Six. Is somebody shooting? Do tell them I'm out." · "Nine. Pemberton, hold the lamp still." · "In, in, in! Wipe your feet." · "I wasn't hiding from them, you know. I was hiding from whoever gave them the plans of the house."
- The briefing, the kit note, the notices on the walls and the dossier page: `Subway.Mission.cs`, `StoryBook.ActTwo.cs`.
- **Hidden evidence:** a drawing of Quill's own bench, on the search party's table in the lost station.

## Feedback

**28 Dec 2026, Gavin's first play:** "great, that feels about right", but "i couldnt hear a few of the lines near the end from the good guys just subtitles".

- **Fixed.** All six of Quill's lines through the door were silent. The clips were there, but on a mission whose radio is somebody else's the game looks through a list of other voices, and his wasn't in it (`Voices.OtherRadios`). `RadioClipTests` now holds every radio line of every mission in both acts to a clip that exists; before the fix it named those six and no others. **Not heard by Claude.**

- **"lost in field if hit by train says gunfire, it should say Train"** (28 Dec). Fixed. The form only knew blast and gunfire, so every other death was called gunfire. The sim now names what killed you (`DeathCauses`): train, works car, lava, fire, fall, drowning, crushed, gantry, blast or gunfire.

- **"the body/head/arm shots overflow the report, maybe we pictogram them?"** (28 Dec). Done, on every mission's report: three small men with the part that was hit in red and the count beside each (`HitFigures`). A test holds the report to the width of its form.

## Result

SUBWAY can be played from start to finish on all three clearances: `--bay subway`, or the fifth case on Act Two's desk in a Debug build. Men on ropes from overhead work from anything, moving or not, so QUARRY can use them. A scripted player does every objective, and a bot fights the whole way; no one bot does both.

**Seen in stills:** every room, trains, the first rope drop, the goggles whited out, the signals, the start of the fight at the door. **Not seen by Claude:** the rest of that fight, the door shutting and being beaten on, or a man shot on a rope. **Not heard:** the theme, the voices, any of the new sounds.
