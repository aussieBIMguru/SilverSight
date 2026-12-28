# R46: SUBWAY

*Written 28 Dec 2026 · Milestone M16, Act Two mission 5 ◆ · Status: Planned, **waiting for Gavin's answers on the layout** · After R44; R45's review comes later (D-350)*

## Goal

`--bay subway` is playable: down into a shut station, along two running lines between the trains, past the Meridian men who are looking for Quill too, to the door he is hiding behind.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What is it? | Quill went underground after SIEGE, was traced in RAID and has been silent since. Find him, between the trains (`ACT2_STORY.md` §4) | Gavin |
| What does a train do? | A rumble and a light, then get into a nook or be hit | Gavin |
| Men on ropes | They come down from above, out of vents and shafts. **The rule is made here so that later missions can use it**, such as QUARRY's helicopter drops | Gavin, 28 Dec |
| Objectives | Find Quill's base; restore power to the signals; never be seen by a patrol (`ACT2.md` §2) | Gavin's tasks; which clearance has which is Claude's default |

## For Gavin to answer

| # | Question | Recommended |
|---|---|---|
| 1 | The way through, below | As drafted |
| 2 | A live rail as well as trains? | Yes, on the second line only. It hurts badly and doesn't kill; the train does |
| 3 | Is there a fight at Quill's door? | A short one, about 45 s, while he undoes his locks. Not a full siege: SIEGE and WORKSHOP are that already |
| 4 | The night vision goggles again? | No. Tunnels with a lamp every so often, and a torch |
| 5 | Attended or unattended? | Unattended once 1 to 4 are answered |

## Defaults unless Gavin says otherwise ◇

- **The patrols** wear track workers' orange vests over their own black. Two or three real track workers are about as well. Harming one fails the mission.
- **Being hit by a train is death**, for guards as well as for you, so one can be used against them.
- **What the signals are for:** without them the only warnings are the sound, the wind and the light. With them, a lamp by every nook turns red when a train is due. The cabin is on the way at every clearance, but only Secret Agent and up must do it.
- **"Never be seen"** counts up to Quill's door. The fight there isn't held against you.
- **Kit:** the Crimson 8 and its silencer, two stun grenades, a torch.
- **Names, signs and the map on the wall** are our own, and like no real city's.

- **Where they drop:** twice before the door, and again at it. First from the street vent over the first platform, as a lesson seen from a distance; then from the shafts over the lost station. On Covert Agent, being seen by them counts as being seen by a patrol, so the first drop can be hidden from.

## The way through (draft)

Everything runs west to east. Two lines side by side, trains one way on each, and the way crosses from one to the other three times. A car's line in the engine is straight and along X (`RailCarDef`), so the lines are too.

| # | Place | What happens | What ends it |
|---|---|---|---|
| 1 | **The shut station's ticket hall** | In by a street grille. Boarded booths, stopped escalators, old posters. Quiet: one pair, seen before they see you | Down the escalators |
| 2 | **The first platform, and the first train** | Two men come down on ropes from a vent over the far end, ahead of you and in plain sight. The train goes through without stopping while you are safe on the platform. This is where you learn the rumble, the wind, the light and how long it takes | Off the platform's end, into the tunnel |
| 3 | **North line** | The first run: nooks on alternate sides, close together. A patrol uses them too | A cross passage |
| 4 | **The signal cabin** | Up a ladder over the junction, windows onto both lines. The signals' power, and the Meridian's own map of where they have already looked | The key to the far passage |
| 5 | **South line** | The other way, faster, nooks further apart, a live rail. A stalled works train to go through or round | A gap in the wall |
| 6 | **The lost station** | Closed for fifty years and on no map. The Meridian's search party has set up on its platforms, with trains going through between them. If it goes loud, more come down the old air shafts. The mission's big room, quiet or loud | The staff passage behind the tiles |
| 7 | **Quill's way in** | Old shelter tunnels: bunks, a kettle still warm, trip wires that are plainly sincere, notices to Pemberton | A tiled wall with no door in it |
| 8 | **The door** | Quill, through the wall: "One moment. There are eleven locks." Those who followed you arrive, some of them from the sewer vents overhead | He lets you in |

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
| P0 | Two lines, long trains, warnings, nooks, live rail and guards who mind them, in a test bay. The rope drop in the same bay, from a vent at 5 m and from a moving point at 15 m | Tests above pass; seen in stills; frame held | |
| P1 | The way through in grey | A scripted player walks it on every clearance, never struck; bench in budget | |
| P2 | People, objectives, the signals, the lost station | Every objective can be done and failed for a stated reason | |
| P3 | Quill's tunnels, the door, the end | The mission can be finished on every clearance | |
| P4 | Dressing, theme, voices, dossier, the desk | Five stills that say what it is without being told | |
| P5 | Hostile review, bots, balance | Findings dealt with | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] From any point on either line, a player who moves at the first warning reaches a nook
- [ ] No guard is struck by a train on their ordinary rounds
- [ ] LAIR's works car behaves exactly as it did
- [ ] A man on a rope can be shot, lands where he should, and never lands on the player, on another man or in front of a train; window ambushes behave exactly as they did
- [ ] A bot finishes on every clearance
- [ ] Seen on screen, or listed as not seen

## Progress log

## Feedback

## Result
