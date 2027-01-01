# R66: CARRIER

*Briefed 1 Jan 2027 · Act Three, mission 1 · Unattended · Status: Built, reviewed and played twice ("pretty perfect") · After [R65](R65_ACT_THREE_DESK.md), the dossier*

**◆** is Gavin's. **◇** is a default he can overrule.

## Goal

The first mission of Act Three: Sparrow crosses an aircraft carrier unseen, holds the deck with Eagle, and flies the jet off it. The jet is the pair's base from then on, one the Meridian can't track.

## Gavin's brief ◆ (1 Jan 2027, spelling tidied)

> Set at night, Sparrow (who we play as) and Eagle are infiltrating a US aircraft carrier to steal a stealth fighter we've traced to this location. We're generally in stealth mode until the end, when Meridian helicopters and soldiers board during our escape run.
>
> We have to use hush darts/stealth and knockouts generally through the mission, with the minimise casualties target still there. We begin by climbing the anchor chain, which gets us into the room it winches out of, into the underworks of the carrier, with corridors and larger rooms to get through stealthily. We also have Mockingbird on a recharge so can use that when needed. No stealth sabotage yet.
>
> Eagle currently can turn out lights for us, run comms interference on soldiers so we can do a loud takedown if needed without them reaching others, and create a distraction to get guards to look away from us temporarily to help us do a knockout. The wheel will be custom per level. Eagle should radio in to tell us he's on hand to help, but he's generally gone elsewhere for the mission: he's seeking out the access codes to the hangar whilst we make our way through to collect various intel on the current state of Meridian.
>
> Quill tunes in for the hacking phase to assist remotely.
>
> Eventually our paths converge and Eagle has the codes to the hangar up on board. We get to the surface of the carrier, where there's various F-18 type planes and an open runway stretch, and the hangar down the end, but Meridian arrives with balaclavan types, and helicopters drop soldiers onto the deck progressively as we make our way down the runway area to the hangar. We have to briefly cover Eagle on the doors, but we eventually break in, get into the stealth bomber and fly/take off down the runway. We're at the wheel once we get in as well, and use E to start the jet, push forward to accelerate, and have to time the takeoff moment with a speed gauge letting us know the sweet spot before we go off the edge of the runway. We can fail if we screw up the takeoff, slightly tighter timing on Secret/Covert.
>
> We can raise an alarm in Agent, but on Secret/Covert that's not allowed until we're on deck. Eagle can also call in a favour to disable an alarm or a camera temporarily. Make the favour count suit difficulty and mission count.
>
> Our goal is a mobile base of operations Meridian can't track.

## Settled questions ◆ (1 Jan 2027)

| # | Question | Answer |
|---|---|---|
| 1 | What does Sparrow shoot the Meridian with on deck? | Darts until then; Eagle hands over a rifle when they meet. Bullets for the Meridian, darts for the crew |
| 2 | What do the crew do in the deck fight? | Fight the Meridian or take cover, and leave the two alone. Killing one still counts |
| 3 | What is an alarm on Secret and Covert? | A raised one fails the mission. Being seen doesn't: there are seconds to stop whoever is running for it or calling it in |
| 4 | After a failed takeoff | The whole mission again, so the takeoff must be hard to fail: "dont make it easy to fail its just for fun mainly" |
| 5 | Whose jet is it, and why do the Meridian come? | Theirs, hidden among the Navy's. Quill's hack finds and kills the tracker in it, which is why it can't be followed, and what brings them |
| 6 | What is the intel? | Three: the jet's papers (who paid), a shipping list for mirrors (to FACTORY), a contract on both agents (the three killers) |
| 7 | Favours | Lights, comms, distraction, alarm, camera. 5 on Agent, 4 on Secret Agent, 3 on Covert Agent, 20 s apart. The wheel closes once Eagle is beside you |
| 8 | Mockingbird | Back after 45 s. Each guard still falls for it only once |

### The level itself ◆ (1 Jan 2027, the second set)

| # | Question | Answer |
|---|---|---|
| 9 | How long, and in what parts? | About 15 minutes: ten of stealth below in three areas (chain room and engineering; crew quarters and mess; operations and the computer room), then five on the flight deck |
| 10 | The opening | A short climb up the chain in the player's own hands, about 30 s, pausing for a searchlight, then in through the chain's opening |
| 11 | The crew | Armed watchmen on patrol, and unarmed sailors asleep, eating and working who run for an alarm. All can be darted; none may be killed |
| 12 | Quill's hack | Plug it in, then stay unseen nearby for about 40 s while a patrol comes through. Found, it pauses until it is put back. No fight |
| 13 | Routes | Two ways through each area, a main passage and a quieter one; the three pieces of intel are off the main path |
| 14 | The deck fight | Two helicopters, three groups, behind parked aircraft; then about 40 s covering Eagle at the hangar's doors. Fewer on Agent, more on Covert |
| 15 | Eagle on the deck | Driven back, never killed: work on the doors stops until the attackers are cleared |
| 16 | The jet | "great mechanically its perfect, its a bt reough around the edges": the model and the cockpit are to be polished first. The ship was "plain" too, which is mended as the level is built |

After it is built, a hostile review, unattended, as for every mission.

## What is new to build

- **Driving the jet** (riskiest, so first): start, throttle, speed gauge, lift off or the sea. *Built, P1.*
- Favours: comms interference, an alarm silenced, and a distraction that turns heads without emptying the room.
- An opening climb up the chain; a flight deck at night fast enough to draw; parked aircraft of our own design.
- Mockingbird's recharge.

Already there: darts, lights, cameras, carrying, lockers, helicopters that drop men, covering a partner at a door, the crew who mustn't die.

**Its folder is written already** as a draft (R65, `Levels/Carrier.cs`): Eagle's note, Sparrow's answer, and objectives with no targets. The level takes it over, and `Cases.Drafts` loses its line.

## Out of scope

Rigged panels (Gavin: "No stealth sabotage yet"). The dossier (R65).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P1 | The jet, in `--bay jet` | It can be flown off a deck, and into the sea | Done; flown and passed by Gavin |
| P1a | The jet and its cockpit, polished | Looked at from outside and from the seat | Done |
| P2 | Favours: comms, alarm, distraction; Mockingbird's recharge | In `--bay proving`, tested | Done |
| P3 | The ship: chain, lower decks, intel, Quill's hack | A bot can cross it unseen | Done |
| P4 | The flight deck: parked aircraft, the Meridian, covering Eagle, the jet | It plays from end to end at each clearance | Done |
| P5 | Hostile review, and what it finds mended | Every finding is fixed or written down | Done |

## P1: the jet ◇

To try it: `.\dev.ps1 run -- --bay jet`, with `--difficulty agent`, `secret` or `covert`.

1. Walk to the cockpit on the jet's left side. **Use** climbs in; **Use** again starts the engines.
2. Hold **forward** to accelerate. Left and right steer a little; it can't go over the side.
3. When the gauge at the top turns green, pull **back**, or press **Jump**. The thin line under the gauge is the deck that is left.

| First guesses | Agent | Secret Agent | Covert Agent |
|---|---:|---:|---:|
| It flies from, as the gauge shows it | 109 kt | 122 kt | 130 kt |
| Seconds of green before the edge, flat out | 2.6 | 1.9 | 1.5 |
| Seconds past the edge in which pulling up still saves it | 0.8 | 0.5 | 0.3 |

- **Hard to fail,** as Gavin asked. Pulling up too soon says so and costs a little speed, and there is still deck enough to go again at every clearance. Easing off the throttle first doesn't lose the green.
- **Failing it** is going off the end too slowly, or never pulling up: the jet goes into the sea and the bay begins again, as the mission will.
- The jet is our own design: a flat black dart for two, side by side. The seat beside the player is empty here, and is Eagle's.

## Progress log

- **Story notes** (`862d551`): Haoran built COMPLEX's data centre, and the long table is in DEPTHS (D-692, D-693).
- **P1, the jet.** `JetDef`, `GameSim.Jet.cs`, `JetBay`, `JetView`, `HudRenderer.Jet.cs`, `SoundDirector.Jet.cs`. Two things came of testing and looking. Letting go of the throttle to pull back dropped the speed just under the green and was called too soon, so the green now holds for a little below where it began. And the first jet was blue, on a rusty deck, with its dials below the bottom of the view. Judgement calls are D-694 to D-698. 0 warnings; 5,913 tests pass and one is skipped by design.

- **P1a, the jet polished.** A hull of angled plates, with wheels, intakes, a framed canopy and a lining; and a cockpit with lit screens, a stick and throttles that the hands move (`JetView.Model.cs`, `JetPainters.cs`, `GameSim.JetStick`).
- **P2, three favours** (`Guards.Jammed.cs`). Jammed radios: for 20 s a shout or a shot brings nobody from another room. A silenced alarm: one that is ringing stops, and none can be raised for 30 s. A noise: everybody within 16 m turns to it for 8 s and nobody leaves his post. The time left is shown under the count. A test found that turning to a noise swung a man's side vision onto the player and he noticed them at once, so a man staring at one is now six times slower to notice what is beside him. Mockingbird comes back after 45 s. Judgement calls are D-700 to D-703.

- **P3 and P4, the ship and her deck** (`Levels/Carrier*.cs`; rules in `GameSim.Plug.cs`, `GameSim.Truce.cs`, `Guards.Truce.cs`). A player made of code (`CarrierWholeTests`) plays all of it in one life, from the boat to the air, with everybody awake. What playing it found:
  - It ran upright through the whole ship, because it let go of the crouch for as long as it had darts. Crouched, and asking for the alarm to be silenced when somebody ran for a button, it got through Covert Agent unseen.
  - **Somebody who had broken a rule was left standing beside the jet** with no way to finish. They can fly now, and are told at the end of it.
  - **Sailors with no guns walked up and walled the player in.** They stop where they are.
  - The engine room's alarm button was an arm's length from the watchman on the landing. It is at the other end of the hall.
  - Eagle's rifle ran dry with nothing to fill it: there are two more on the deck.
  - **The deck was two blank walls 40 m high**, which hid the tower and the hangar's roof. Both can be seen, with galleries, lit ports, a funnel, domes and aerials.
  - Those at dinner hung half a metre over the bench.

| Played by code, 12 lives each | Agent, an average player | Secret Agent, a good one | Covert Agent, a nearly perfect one |
|---|---:|---:|---:|
| Finished | 11 | 8 | 8 |
| Lost to the alarm | 0 | 2 | 4 |
| Killed | 1 | 2 | 0 |
| Minutes | 6 to 8 | 7 to 10 | 8 to 9½ |

Code knows the way and never stops to look, so the 15 minutes asked for is not proven: Gavin's first play will say.

To try it: `.\dev.ps1 run -- --bay carrier`, or from the desk with `--act-three`. To start part way: `carrier.engines`, `carrier.quarters`, `carrier.command`, `carrier.island`, `carrier.hangar`. Begun part way, what came before is still to do.

## First hostile review (1 Jan 2027)

Two reviewers read the level and its rules: one as a player, one as a programmer. Neither could run it.

| Found | Done |
|---|---|
| **The climb was six seconds, and the lookout saw a player in the dark seven metres off,** so stopping for the light didn't help | The chain is climbed at half a ladder's speed, the light swings slower, and the lookout sees only what it is on. By test, whoever stops for it always gets up, in 15 to 21 s; about half of those who don't are caught |
| A jump or a step to the side off the chain was a fatal fall | The player holds on until the top or the foot |
| Each spare dart pistol held one dart | Six come with each |
| Sailors stood two steps from the alarm in the chain room and in operations: nothing could stop them | Both buttons are across the room. The lookout takes 4 s to go for his |
| Quill's hack could be sat out in the duct, where nobody can come | It runs only while the player is in the computer room |
| Eagle set to work at the hangar with the player forty metres away | The last stretch of deck is 18 m long, and is what has to be reached |
| On Agent an alarm cost nothing, and rang for ever | Three watchmen turn out for it, and it gives up after 50 s |
| The last two lots could appear in plain sight | They come from behind the deck houses. A test looks for them from five places by the doors |
| What the papers say was heard only on a clearance that asked for them, though the dossier speaks of them always | Said when they are picked up; whoever walks past them is told by Quill |
| Two directions over the radio were wrong, and a sign by the way up pointed down | Reworded, and a new sign |
| Calling a favour was explained after the climb, where the first one is wanted | Said in the boat |
| Eagle spoke over the radio while standing beside the player | In the room's voice |
| Once the crew had stood down, they still counted as out looking, and the alarm could ring again | They hear and answer nothing, and no alarm is raised |
| A sailor cowering on the floor could pull Quill's lead out | He can't |
| The patrol walked past bodies | It finds them (`GuardDef.OnRounds`) |
| Eagle could shoot a watchman in the step the crew changed sides | The crew change sides first |
| The jet could clip the crates by the hangar | Moved out of its path, and the test is as wide as the path |
| Eagle's seat in the jet was never given back to the graphics card | It is |

**Left as it is, on purpose:** the Meridian don't shoot back at the crew (D-712), and a broken rule doesn't end the mission there and then (D-713).

Played by code after it: 12 of 12 on Agent, 9 of 12 on Secret Agent, 7 of 12 on Covert Agent, where the last rush at the doors is the hardest part. Aim on Covert Agent was eased to get there (0.45 of the usual, from 0.5).

## Feedback (1 Jan 2027, Gavin's first play of the level)

"OK genreally decent. Main comments:"

| In Gavin's words | Kind | What was done |
|---|---|---|
| "Feel like shoudl be mixture of awake/asleep people in crew quarters to sneak by" | Design change | Five asleep (seven from Secret Agent); one at a lamp-lit card table with their back to the way through, and a second facing it on Covert Agent; one who can't sleep walks between locker and bunk (D-715) |
| "Some guards are facing doors from the get go makimng it hard to look into roooms safely in some cases, whivch makes gong alarmless quite hard" | Bug | A test looks from nineteen doorways at whoever is awake within 18 m. It named four: the watchman in the cross passage, the cook, the operations officer and the admiral's officer. All face away now, and the rounds in the engine room and on the catwalk no longer begin by the way in (D-716) |
| "When i disabled lights in some rooms we got big slowdown, e.g.in the server room, slowdown when they went off and on" | Bug | Any change of lights had all 148 of the ship's rooms lit afresh. Only those the light reaches are now, and that work gives way to the game's (D-721). Measured with the lights put out and back on: 8 and 11 late frames before, the worst 46 ms. Now 3 and 5 in the server room, the worst 27 to 31 ms, and only one or two of those as the lights come back; the others fall at odd times and are not the lights'. Power cuts in the older missions gain from it too |
| "The deck felt a bit quiet" | Tuning | Three calls over the ship's loudspeakers, the full music from the moment the deck is reached, and four more of the crew out there (D-720) |
| "Eagle just appears out of thin air in the front room vs coming into the room" | Bug | Eagle waits in a new signals room behind, and comes in by its door as the player comes in. A test sees that they are never in sight when they appear (D-717) |
| "Meridian felt quite weak, two choppers and not many guards up the sides" | Tuning | Three helicopters, from two. A new lot comes up both sides at once. 22, 29 and 36 men in all by clearance, from 13, 17 and 21 (D-718) |
| "The hangar defence they were spawned a long way away so it wasnt very difficult" | Tuning | They came from about seventy metres off. Now the third helicopter drops its men in front of the doors, and two more lots come round blast screens to either side: 12 to 40 m from Eagle, by test. A second vest lies there (D-718, D-719) |
| "some of the rooms feel ever so slightly plain as well, cna we have another review of the rooms to see, e.g. engine roomand bunk areas, laundry room with floating sheets etc." | Design change | Every room below and the two in the tower dressed again (`Carrier.Dressing.cs`). Sheets hang on a line from hooks overhead, pegged, in threes. Bunks have steel frames, rungs, pillows, kit boxes, clothes and pictures. The engine hall has boilers with fire in them, gauges, valves, steam pipes, ducts, switchboards and a workbench |

**Found on the way,** by playing it with code:

- Whoever stepped off the ladder on to the engine room floor was seen nearly every time by the watchman's round. It stays between the turbines now, and a switchboard by the door from the chain room gives something to look out from behind.
- The shower curtains were solid and nearly shut, so the spare darts in the first stall could hardly be got at. Drawn back.
- A sailor who had seen the player coming could be beaten to death with the pistol, which breaks "spare the crew". One blow puts out anybody unarmed, and the last blow a guard can take puts him out and doesn't kill, in every mission (D-722).

Played by code after it, 12 lives each: 12 finished on Agent, 9 on Secret Agent, 10 on Covert Agent, in 7 to 9½ minutes. First guesses all: the counts, where each lot starts, and how far down the deck each comes.

### Second play (1 Jan 2027)

"amazing work cluade, pretty perfect. very small nitpicks:"

| In Gavin's words | Kind | What was done |
|---|---|---|
| "Maybe less darts to begin with, forced to usde them somewhat tactically and find spares at least, begin with 1 in chamber 9 spare maybe? or maybe less... 1 in chamber, 4 spare? Packs give you 3 more each?" | Tuning | 1 and 4, from 1 and 17. Packs hold 3, from 6, and there are four, from two: the engine room's stores, the first shower, the galley and the pilots' room (D-723). `LoadoutItem.Spare` sets it for this mission alone |
| "the plates have meridian logos on them, lol" | Bug | They were the dinner plates from the Meridian's own table. A plain one with a blue line, here and in two other places that aren't theirs: AIRPORT's canteen and RETREAT's cabin |
| "the stacked plates at dishwasher are weird, looks like plates on a box texture" | Bug | They were a box. Round piles now, with each plate's edge, in the galley, on the mess counter, and in a rack in place of a cupboard that had plates (the Meridian's again) printed on its front. The mess tables were printed with plates a metre wide; they have real ones, with knives and forks |
| "there are signs from quills lab around the ship, and one to come see the zoo, lol" | Bug | They came from TRIAL and SUBWAY. Ten signs of the ship's own, an aircraft chart and a poster. A test keeps the others off |

**Found on the way:** the crates that dressed the stores left no way past the end of the shelves. Moved, with a test.

Played by code, 12 lives each: 11 on Agent, 7 on Secret Agent, 8 on Covert Agent, in 6½ to 9 minutes. At first it finished 1 to 4 on the harder two, because it shot whoever it saw. It was taught to leave alone anybody with their back turned, hit them from behind, and fetch the packs. The guards were not changed.

## Not seen or heard by Claude

Of CARRIER, stills were looked at of every room, the deck, the tower, the aircraft, the hangar, the climb, the plug's bar and the clothes. Not seen: Eagle beside the player in the jet, the hangar with its doors run back, the helicopters coming in, anybody moving. Not heard: Eagle's voice, the music, anything. Since Gavin's play, stills of every room again, the signals room, the card table, the deck houses and the screens. Not seen: Eagle walking in, the third helicopter. Not heard: the loudspeaker's three new lines.

Of the favours, a still of the wheel was seen with all twelve signs on it. Not seen: the countdown while one runs, or a head turning. Not heard: any of their sounds.

Stills were looked at of the jet outside, the climb in, the seat, the run, the green, the edge, the climb away and the fall. Nobody has seen it move: the shake, the lean, the canopy shutting, how long the run feels. Nobody has heard any of its sounds.
