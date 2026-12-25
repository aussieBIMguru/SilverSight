# R34: WORKSHOP, the hostile review and its fixes

*25 Dec 2026 · Follows [R32_WORKSHOP.md](R32_WORKSHOP.md) · Unattended · Status: for Gavin to play*

## Goal

Find what is wrong with WORKSHOP as a stranger would, then fix it, worst first. Gavin's bars: "ensure levels end up feeling/looking like their theme and somewhat decent"; SAFEHOUSE's siege was "mostly waiting", and this one must not be, nor be trivial.

## The review

Done before anything was changed.

**Stills** (in `artifacts/`, not committed, guards frozen): `r34-b-start`, `-shop`, `-yard`, `-arch`, `-stage`, `-cabin-out`, `-cabin-in`, `-gate`, `-lane`, `-loft`, `-range`. The arch, the shop and the yard read as an inventor's workshop under a railway in a wet city at night; nothing is black or burnt white. What did not read: the coal stage is a blank walled box in the corner of the yard (`r34-b-stage`); the signal cabin inside is boards and a stove on the ground (`r34-b-cabin-in`); the lane is a shut board gate (`r34-b-lane`).

**A bot against the live waves.** R32's play test kept its player alive and put a man down for every two seconds he had sight of it. A bot that shoots and is shot (`FighterBot`, as PRISON's) was run through R32's level as built, doing what R32's script did:

| Clearance | Bot | Result |
|---|---|---|
| Agent | average, three runs | Dead at 80, 89 and 92 s with 13 or 14 of 28 down, out of rounds |
| Agent | good | Dead at 127 s, 25 of 28 down, out of rounds |
| Secret Agent | average | Dead at 64 s, 10 down |
| Secret Agent | good | Dead at 78 s, 18 down |
| Covert Agent | good | Dead at 61 s, 9 down |
| Covert Agent | near-perfect | Won in 89 s |

So it was at once too short for whoever could win it and unwinnable for everyone else: waves of four to six at a time, one vest, no medicine, no cartridges. In no run did the Kettle or the Hook go off.

**Bypass.** Nothing to bypass by route (it is one yard). What could be skipped was most of the level: the loft, the range, the cabin (below Secret Agent), both bars and two of the four traps had no part in any run.

## Faults, worst first

1. **Unwinnable by anyone but the best, and over in a minute and a half for them.** Waves of four to six at once; nothing to mend with.
2. **Nobody goes for Quill**, so "keep Quill alive" is never at risk and nothing comes to the arch's doors: the Kettle, the Hook and both bars are never used in a real run.
3. **All four gadgets are taken in one pass in the first ten seconds**, so there is nothing to do between waves after the first.
4. **Marsh and the car stand in the lane from the start**; the mission ends at the car without Quill, and can cut Marsh off.
5. **No count of waves on screen.**
6. **A stray round kills Quill and fails the mission with nothing said.** Found in this pass: a shot meant for the player in the yard goes through the open doors and the length of the shop. Two bot runs in nine ended so.
7. **The Door-Knocker put down nobody** when sprung by a man still in the street: its ground reached outside the shut gate. Found with the live waves.
8. **The signal cabin** is one ground-level room with no window to see from.
9. **The hoist's load vanishes; the Nightingale has no beams.**
10. **No voice clips** for its lines.
11. **"Over the wall" is a stair to a gap in the wall**, and from the yard it reads as a blank box.

## What was done

| # | Done | Before | After |
|---|---|---|---|
| 1 | Thirty-six men in seventeen lots of two (two of three at the end), counted as six waves, each wave from sides the last was not. A medicine chest by the drawing desk, cartridge boxes in the range and the loft, three more vests (by the trunk, in the loft, in the cabin), two more rifles. The gaps close up when the men so far are all but down (1 s, then 3 s of warning) | bot table above | bot table below |
| 2 | From the fourth wave some lots go for Quill and not for you, by the range's door or the arch's own (said in the warning: "TWO GOING FOR QUILL: BY THE RANGE DOOR"). One of them left within 3 m of him for 8 s kills him; the screen says when the first gets there and counts it down ("THEY HAVE QUILL 0:06"); driven off, the clock runs back. Left quite alone, he is dead about 21 s after they set out. The last pair also come for him | | |
| 3 | The Door-Knocker and the Nightingale lie on their benches; Quill hands over the Kettle after the second wave and the Hook after the third, each with a line. So there is an errand before waves three and four, back at Quill, where the vest and the medicine are | | |
| 4 | The lane is seen through a barred gate and is empty. When Quill has packed the gate opens by itself, the car drives 44 m up the lane in 6 s and stops inside the gate, and Marsh gets out. The mission does not end at the car until Quill is there ("NOT WITHOUT QUILL: SEE HIM TO THE CAR") and Marsh has had her last word | `r34-b-lane` | `r34-a-lane` (the empty lane) |
| 5 | Top of the screen: "WAVE 3 OF 6 IN 0:07", then "LAST WAVE: THEY GIVE UP IN 0:21" | | |
| 6 | Their fire does nothing to Quill; yours still does (he takes four times what a man does, and a round in the head kills as it kills anyone) | | |
| 7 | The Door-Knocker's ground is inside the gate only. The Kettle scalds to kill at any clearance (160, was 70) and takes whoever is at the door with the man in it; the Hook's ground is the width of the doors and a little more | | |
| 8 | The cabin has a brick locking room below (rods, cells, a locker with a vest), a stair up its west wall, and the operating floor above with the frame, the register and the envelope, and two windows with sills: east over the south of the yard and the gate, north up the yard to the stage and the arch | `r34-b-cabin-in`, `-cabin-out` | `r34-a-cabin-up`, `-cabin-north`, `-cabin-base`, `-cabin-out` |
| 9 | The load falls (0.45 s, gathering speed) and bursts on the cobbles as a crate does. A set Nightingale shows three pale green beams across the foot of the stage until it goes; a spent trap's lamp goes out | | not seen: see below |
| 10 | Ten clips made with Piper (three radio, five Quill, two Marsh), no existing clip touched; `Voices.AllLines()` knows of them and of a leaver's line | | |
| 11 | Not done: see "Left" | `r34-b-stage` | |

## The bot, after

Thirty-eight in the level. "From inside" holds a few paces back from the arch's doors; "from the yard" stands in the yard facing whoever was last announced.

| Clearance | Bot | Result |
|---|---|---|
| Agent | good, from inside | Won, 202 s, full health, 6 down to traps, all four sprung |
| Agent | good, from the yard | Won, 194 s, full health |
| Secret Agent | good, from inside, two runs | Won, 214 and 215 s, full health |
| Covert Agent | near-perfect, from the yard | Won, 166 s, health 73, nobody inside the arch |
| Covert Agent | good | Dead at 50 s, 7 down |
| Agent | **average**, from inside, three runs | **Dead** at 177, 224 and 201 s with 19, 28 and 24 down |

**Said plainly: the average bot has not won at Agent in any run** (0 of 12 over this pass; it put down 10 to 37 of the 38). It stands in the open, holds the trigger down and never crouches or steps back from a doorway; PRISON's first fight was tuned until that bot won two in three, and this is not there. It gets twice as far as it did, and far enough to use every trap, both extra vests and the medicine. A rule that held each lot back while a pair was still up was tried and taken out again: it did not save the average bot and it cost the near-perfect one Covert Agent. What would: fewer men at Agent only, which needs an engine rule for who comes at which clearance, and is Gavin's call (he plays on Agent).

The scripted player (kept alive, a man down for each 2 s or 5 s in sight), which is what the idle test is on:

| Clearance | A fight takes | Siege | Whole mission | Fighting | Errands | **Nothing to do** | Longest stretch |
|---|---|---|---|---|---|---|---|
| Agent | 2 s | 160 s | 177 s | 40 s | 59 s | **61 s** | 6.6 s |
| Secret Agent | 2 s | 165 s | 182 s | 43 s | 69 s | **53 s** | 5.9 s |
| Covert Agent | 2 s | 176 s | 193 s | 46 s | 89 s | **41 s** | 5.8 s |
| Agent | 5 s | 208 s | 230 s | 88 s | 75 s | **46 s** | 6.6 s |
| Secret Agent | 5 s | 212 s | 235 s | 99 s | 71 s | **43 s** | 6.0 s |

- **Three to four minutes** (R32: 85 to 95 s). With nobody put down the siege is called off at 282 s.
- **Never more than 6.6 s at a stretch with nothing to do.** The test fails past 9 s.
- **In all, a fifth to two fifths of the siege** is still stood with nobody in sight: the three seconds of warning and the four or five it takes a pair to come into view, sixteen times. For the hand that puts a man down in two seconds it is 38% (the test fails past 40%); for the slower hand about 21% (fails past 25%). It is short gaps, not SAFEHOUSE's half minutes, but it is not nothing. Walking to face the lot just announced is counted as something to do. The good bot from inside the doors, which waits for them to come to it, stood idle for 80 s of 177.

## Left, and why

- **"Over the wall" is still a stair to a gap**, walled in, and reads as a box from the yard. Opening it means rebuilding the yard's north-west corner as open steps with rails, and every wave that comes that way walks it; not risked in this pass. The briefing already calls it "a coal stage where the wall is down".
- **The average bot at Agent**: above.
- **Men who have reached Quill stand about for eight seconds**; nobody is seen to lay a hand on him.
- **The car is a picture until it stops**: it does not light the lane as it comes, and has no engine sound. Its parts are stretched boxes in car paint.
- **Quill has a guard's voice** (voice d), as R32 noted.
- **The far end of the lane is a dark dead end** a player can walk down.
- The lathe, drill and hoist are still boxes; the vault is still square steps.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| WORKSHOP | How many, and how? | 36 in seventeen lots of two (the chief's three and a last three), six waves counted, and a last pair | Gavin: "parties in pairs, not threes"; "about forty is plenty for a long level". Four to six at once killed every bot but the best |
| WORKSHOP | When? | First lot at 24 s; 13 s between lots of a wave, 18 s between waves; brought forward to 3 s of warning 1 s after the men so far are down to one | The schedule is for a slow hand; a quick one never waits on it |
| WORKSHOP | Who tries for Quill? | Four lots of the seventeen, from wave four, and the last pair; each by a named door | So his life is at risk, with a warning, and the Kettle, the Hook and the bars have men come to them |
| WORKSHOP | How does Quill die? | 8 s of one of them within 3 m in plain sight; never by their gunfire | A clock the player can see, and not a stray round |
| WORKSHOP | When are the gadgets to hand? | Two at the start, the Kettle after wave two, the Hook after wave three, from Quill | Something to go back for between waves |
| WORKSHOP | Where does Marsh stand? | By the car's bonnet, in the part of the lane that ends the mission | Whoever comes to the car hears her; the end waits for her last word |
| WORKSHOP | Medicine and cartridges? | One chest in the shop, cartridges in the range and the loft, as SAFEHOUSE's house has | It had neither |
| Engine | A wave held back for room? | Tried (`SiegeDef.RoomSeconds`), removed | Did not help the bot it was for |
| Tests | R32's `WorkshopRun` | Replaced by `WorkshopFight`, which is the same walker with either a yardstick or a real bot | One script for both |

## Text written or changed, for Gavin to check

- Briefing, line 3, added: "... They will use both, and when that fails they will go for him and not for you."
- Quill's note: "Four, two finished. The Door-Knocker goes on the gate pier. The Nightingale goes at the foot of the coal stage: face the other way. Pemberton faced it. Come back to me for the Kettle, which hangs inside the range door, and for the Obliging Hook, which is for the hoist in the loft, and whatever is on the hoist is for whoever is under it."
- Marsh's note: "The cabin's register, upstairs, under Tuesday. ..." ("upstairs" added).
- Objective: "See Quill to the car in the lane" (was "Get to the car in the lane").
- Quill, six seconds after the gun: "Two things on the benches, each with a ticket saying where it goes. Two more when I have finished them. Do read the tickets."
- Quill, with the Kettle: "The Kettle. Hang it inside the range door, and do not stand in front of the spout. Pemberton stood."
- Quill, with the Hook: "The Hook, for the hoist in the loft. Whatever is on the hoist is for whoever is under it."
- Radio, on arriving: "They found the arch. A van in the street, more behind the wall. He wants four minutes." (an "and" taken out: spoken, it ran over the eight seconds a clip may be).
- Radio: "That's his trunk shut. Back gate, the pair of you. Marsh is bringing the car." (was "Marsh has the car.")
- Warnings, one before each lot: "A VAN IN THE STREET: TWO BY THE GATE"; "TWO MORE BY THE GATE"; "BOOTS ON THE COAL STAGE: TWO OVER THE WALL"; "TWO MORE OVER THE WALL"; "TWO BY THE GATE"; "TWO OVER THE WALL"; "TWO GOING FOR QUILL: BY THE RANGE DOOR"; "TWO GOING FOR QUILL: BY THE ARCH DOORS"; "THE LAST OF THEM: TWO OVER THE WALL"; "THEIR CHIEF AND TWO MORE, FOR QUILL: BY THE ARCH DOORS"; "THREE BY THE GATE". (R32's "THEY ARE AT THE GATE" calls are gone: one line a lot.)
- Count: "WAVE n OF 6 IN"; "LAST WAVE: THEY GIVE UP IN".
- Quill: "THEY HAVE GOT TO QUILL: GET THEM OFF HIM"; "THEY HAVE QUILL" (the clock); "THEY HAVE KILLED QUILL".
- The end: "QUILL HAS PACKED: THE BACK GATE IS OPEN"; "MARSH IS AT THE BACK GATE WITH THE CAR"; "TWO MORE AT THE GATE, FOR QUILL: SEE HIM TO THE CAR"; "NOT WITHOUT QUILL: SEE HIM TO THE CAR".

## Engine rules added

All general, each with a test in `WorkshopPlayTests` or `WorkshopRuleTests`.

- **Someone the attackers come for who is not the player** (`SnatchDef`, `LevelDef.Snatch`, `GameSim.Snatch.cs`, `Guards.Snatch.cs`): which waves, a place each goes by, how near and how long, what they can take, whether their fire spares them, the words. Its clock is shown by `GameSim.Waiting`.
- **Things that move once** (`MoverDef`, `LevelDef.Movers`, `GameSim.Movers.cs`, `LevelState.PropShift`): props drawn away from their place until an objective is done or a trap sprung, then slid to it (driven, or falling); hidden before, gone after, and figures who are not there until it stops. Only the picture moves.
- **A siege counts its waves on screen** (`SiegeDef.Counts`, `LastCount`, `GameSim.SiegeOverIn`), and may bring the next forward with more than one man up (`SiegeDef.EarlyWhenUp`). A wave may be sent somewhere other than the player (`WaveGoal`).
- **A handover can wait for a siege's waves** (`HandoverDef.AfterWaves`) and **can be the last word** (`HandoverDef.LastWord`: the way out waits for the second line).
- **The way out can wait for someone who is leaving** (`LeaverDef.WaitFor`).
- **A sprung trap's place is spent** (its device is `Broken`); a trap that makes beams shows them while set (`GearView`).

## Shared files touched

Additions only, nothing reordered.

| File | What |
|---|---|
| `Sim/World/LevelDef.cs` | `LevelDef.Snatch`, `Movers` (end of `LevelDef`); `SiegeDef.EarlyWhenUp`, `Counts`, `LastCount` (end of `SiegeDef`) |
| `Sim/World/LevelState.cs` | `PropShift` |
| `Sim/World/MissionDef.cs` | `HandoverDef.AfterWaves`, `LastWord` |
| `Sim/World/LeaverDef.cs` | `WaitFor` |
| `Sim/GameSim.cs` | two calls after `StepOverhead()` |
| `Sim/GameSim.Siege.cs` | `EarlyWhenUp` read; a wave's goal; `SiegeOverIn` |
| `Sim/GameSim.Countdown.cs` | the snatch clock and the siege's count in `Waiting` |
| `Sim/GameSim.Gadgets.cs` | `AfterWaves`, `LastWordToCome` |
| `Sim/GameSim.Leavers.cs` | `LeaverToWaitFor()` |
| `Sim/GameSim.Traps.cs` | a mover's prop is not taken away at once; a sprung spot is spent |
| `Sim/GameSim.Fight.cs` | a guard's round spares the person they came for (five lines) |
| `Sim/Missions/Mission.cs` | two branches in `Leave`: wait for a leaver, wait for a last word |
| `Game/Rendering/GearView.cs` | movers drawn where they are; a trap's beams; a spent trap's lamp |
| `Game/Rendering/RoomMeshBuilder.cs` | movers are not built into their room (two conditions) |
| `Game/Audio/Voices.cs` | two lines at the end of `AllLines`; a leaver's line in `AddSmallTalk` |
| `assets/levels/halcyon.json`, `custom/example.json` | regenerated |
| `assets/voices` | ten new clips |

Not touched: `Cases`, `StoryBook*`, `CaseLadder`, the shared lists of levels, any other level.

**For the merge:** item 4 of R32's "What the merge must wire" (voices) is done here. `STORY.md`/`CAMPAIGN.md` want the changed objective ("See Quill to the car"), and that Quill is now gone for by name. Likely conflicts are unions in the files above; `assets/levels` must be regenerated after.

## Tests

2543 pass, one skipped by design. WORKSHOP's are 45.

- New, `WorkshopFightTests`: a good bot wins at Agent and Secret Agent (four runs); a near-perfect bot wins at Covert Agent with nobody inside the arch; the average bot at Agent is measured and is not expected to win.
- New, `WorkshopPlayTests`: every trap is sprung by the live waves left to themselves; a lot that comes for Quill goes by its door and, left alone, kills him with a warning and a clock (both doors); men driven off in time kill nobody and the clock runs back. The scripted player rewritten: finishes at each clearance, 150 to 280 s, idle under a share of the siege and under 9 s at a stretch, Marsh's last word last.
- Changed, `WorkshopRuleTests`, `WorkshopTests`: six waves in seventeen lots and the count on screen; the lane empty until Quill has packed, the car's drive, the wait for Quill; the load falls; the cabin's two floors and three rails.

## Seen, and not seen

Seen by Claude in stills after the fixes: listed under "Result".

Not seen or heard: anything moving. The car coming up the lane, Marsh getting out, the load falling, the Nightingale's beams, the count at the top of the screen, a lot going for Quill and the clock over it: all tested by numbers, none watched. The ten clips were made and not listened to. Nobody has played it.

## Result

`.\dev.ps1 check` prints ALL GREEN with 0 warnings; 2543 tests pass and one is skipped by design. `artifacts/smoke.png` looked at (the rig's corridor, as it should be).

The five stills that are the proof, after the fixes:

1. `r34-a-start.png`: inside the doors, up the shop: the vault, the line shaft, benches and their lamps, Quill in his white coat. An inventor's workshop under an arch.
2. `r34-a-yard.png`: from the arch's mouth: wet cobbles, the lamp post, the iron gate with the van beyond, the signal cabin on the right with its window now an opening, houses over the wall.
3. `r34-a-arch.png`: back at the arch from the yard: the timber screen and its doors in a ring of stone, the hatch, the crate on the hoist, the viaduct above.
4. `r34-a-cabin-up.png` (and `-cabin-north`, `-cabin-out`, `-cabin-base`): the cabin's operating floor, looking out of the long window over its sill and rail at the gate and the yard; from outside, a brick base, boarded top, a real opening under the eaves. The locking room below: brick, rods along one wall, shelves of cells.
5. `r34-a-lane.png`: through the back gate's bars, the lane running off empty under its lamps: nobody there, no car.

The coal stage (`r34-b-stage.png`) is unchanged and is the one place that still does not say what it is.
