# R43: RAID

*Written 27 Dec 2026, rewritten 28 Dec 2026 to Gavin's new flow · Milestone M15, Act Two mission 3 ◆ · Unattended · Status: Closed, played by Gavin · After R42*

## Goal

`--bay raid` is playable: into a Meridian operations base by its loading dock, down to the lift controls, up in a lift somebody else is fighting for, through three floors to a vault, and off the roof by parachute with their plans.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Assets | Like TOWER's | Gavin |
| What for | Their plans to attack the United Nations | Gavin |
| Way in | The loading dock, then down one or two basement levels of parking decks, past patrols with torches, quietly or not | Gavin, 28 Dec |
| What is down there | The lift control room, where you install a **QuillWorm** that takes over the lifts. Quill is on the radio and confirms it | Gavin, 28 Dec |
| The lift | The one next to the control room opens and goes up. A rival hacker fights Quill for it; Quill warns you that the door is about to open | Gavin, 28 Dec |
| Stops 1 and 2 | You are caged in the lift for about 30 s a floor against guards in the room outside, who have several ways in and cover to duck behind | Gavin, 28 Dec |
| Stop 3 | Your way out, at about level 10: towers and city at night through the windows | Gavin, 28 Dec |
| To the vault | By the stairs, about three floors, fighting | Gavin, 28 Dec |
| The vault | Laser grids and a safe to crack. Quill drops the lasers briefly, then loses them: you cross back without him | Gavin, 28 Dec |
| The way out | Fight up to the roof; parachute off the top | Gavin |
| How is the lift made? | Identical cars, each facing a different room, and you are moved between them while the doors are shut | Gavin, 28 Dec |
| Quill, who is in hiding until SUBWAY? | He breaks cover on a channel of his own and won't say where he is. The rival traces him, and he goes silent near the end: that is why SUBWAY looks for him | Gavin, 28 Dec |
| Side objectives | All kept. Secret Agent: copy the intel from a computer in a dead-end room, and sabotage the servers. Covert: reach lift control undetected, and find the four files | Gavin, 28 Dec |
| What is "undetected"? | No radio call gets out. A guard who has spotted you needs about 3 s to make it; drop him first and nothing is lost. If it gets out, Covert fails that goal and, on every clearance, more men wait at the lift's stops | Gavin, 28 Dec |
| How tall? | Out at 10, up through 11 to 12 with the vault, then 13 and the roof | Gavin, 28 Dec |
| Gadget | A smoke bomb that fills one room | Gavin |
| What holds you in the lift? | The doors are forced open behind a lattice safety gate that stays shut: bullets pass, bodies don't. Solid panels either side of it to duck behind | Claude, default |
| Does killing everybody end a stop sooner? | No. The clock is Quill's | Claude, default |
| What if you touch a beam? | The alarm, and a party at once. It never hurts and never fails the mission | Claude, default |
| Is the rival heard? | No voice and no name: Quill talks about them | Claude, default |

## The way through

| Stage | Place | What is there | What ends it | Dead ends |
|---|---|---|---|---|
| 1 | **Loading dock** | Lorries, crates, a shutter half up, men unloading | The ramp down | File 1: the dispatcher's office |
| 2 | **Parking decks P1 and P2** | Dark bays, cars, pillars; patrols with torches | The door to lift control | |
| 3 | **Lift control** | Winding gear, relay cabinets. Install the QuillWorm: hold Use | The lift beside it opens | |
| 4 | **Stop 1: barrack floor** | Bunks, lockers; men caught off guard, or ready if the call got out. About 30 s | Quill gets the lift back | |
| 5 | **Stop 2: stores** | Shelving, cages; ways in from both sides. About 30 s | The same | |
| 6 | **Floor 10: offices** | Out of the lift. Glass, and the city at night | East stair | **The computer** (copier), off a corridor |
| 7 | **Floor 11: operations and servers** | Wall maps, a pit of desks: the room for the smoke bomb. **Three server racks** | West stair | File 2: the cable room. File 3: the projection booth |
| 8 | **Floor 12: armoury and vault** | Flashbangs, armour, rounds. Then beams and the safe. **Take the plans** | East stair, opened by having them | File 4: behind the range's targets |
| 9 | **Floor 13: directors' floor** | Carpet, the Meridian's mark on the wall. **The window ambush:** four men, three on Agent | West stair | |
| 10 | **Roof** | A held door, a run to a gap in the parapet | The jump | |

The computer and the files are never in a room something else sends you to.

## Rules it needs

| Rule | What | Starts from |
|---|---|---|
| **The lift** | A list of stops: a car, its door, how long it stays, what is said. Moving between cars keeps place in plan, view and speed, and happens only with every door shut. Whoever or whatever else is in the car is left behind | `RideDef`, for the shutting in and the messages |
| **The call** | A guard who knows the player in the rooms below makes a radio call; it takes about 3 s, he can be heard making it, and being put down or stunned stops it | `ReceptionDef`, for the two sets of men |
| **The vault's beams** | Off when Quill says so, for a set time, with a warning; back on and staying on once the safe is open. They can be crossed by stepping, ducking and waiting | `LaserDef`, breaker's `RestoreSeconds` |
| **The jump** | Beyond the gap is a room of air that is the way out, so going over ends the mission. Railed until everything else is done, and the screen says what is left. Then a skippable scene of about 6 s: the drop, the canopy, the lit streets | The ending's scripted camera |

Reuses TOWER's alternating stairs and parties, ARCHIVE's `Recorder` for the racks and the QuillWorm, the copier, the safe, and R40's window ambush.

## Fairness

- Quill says a door is about to open at least 3 s before it does.
- Nobody at a stop can come into the car, and no grenade is thrown into it: there is nowhere to go.
- The beams are off long enough to cross at a walk, and can be crossed back without running.

## People

First guesses, Secret Agent: dock 4, decks 6, stops 7 and 7 (four more each if warned), floors 10 to 13: 4, 7, 5, 4, roof 3; four through the glass. Meridian agents in grey suits above; shadow operatives below (balaclavas, D-318). Technicians, unarmed, on 11: civilians.

**The mark for difficulty** is STREETS as passed: the bot out 17 times in 24 on Agent (average), 5 on Secret Agent (good), 19 on Covert (near-perfect).

## Mission

Loadout: `crimson8` with its silencer, `krieg`, `smoke_bomb` ×1, `stun_grenade` ×1, the QuillWorm; the copier from Secret Agent. **Hidden evidence:** the seating plan with a ringed chair, under the glass of the operations table.

**The turn is in the vault:** the plans are for tonight. Hask, on the roof: "Tonight? They might have had the manners to give us a week."

**Quill's silence** comes on the way to the roof: he has been found, says so lightly, and the channel goes dead. Hask will not say more than that.

## Looks and sound

Outside: a dull insurance office. Below: concrete, sodium lamps, painted bay numbers. Inside: somebody's war room. New: parked cars in bays, the lift car and its lattice gate, lift machinery, server cabinets, wall maps with lamps, the vault, the Meridian's mark. **Theme:** a machine pulse with Eaglet's riff palm-muted over it, holding back; full in the lift, held again on 10, and wide open from the vault to the edge of the roof.

## Phases

The unknowns come first.

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The lift, in plain boxes: control room, four cars, the two caged stops | A test rides it: never seen to jump, never out of the car early, always arrives | Done |
| P1 | The whole building as boxes: dock, decks, 10 to 13, roof | One way up proved, stage by stage | Done |
| P2 | The call, the vault's beams, objectives, people, parties, window ambush | A scripted player finishes on each clearance; fights measured | Done |
| P3 | The jump and its scene | The edge can't be gone over before the plans are taken | Done |
| P4 | Dressing, theme, voices, dossier, desk | Five stills that aren't mistaken for TOWER | Done |
| P5 | **Hostile review of RAID and of STREETS** (Gavin, 28 Dec): reviewers who did not build them, told to break them | Every finding is fixed with a test, or answered here with the reason it isn't | Done |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] Lift control can be reached by a bot without a call getting out
- [x] Each file, and the computer, is in a room nothing else needs you to enter
- [x] The beams can be crossed back unaided without touching one
- [x] The edge can't be gone over before the plans are taken
- [x] Seen on screen, or listed as not seen
- [x] RAID and STREETS have both had a hostile review, and what it found is dealt with
- [x] Ready for Gavin to play

## Progress log

**28 Dec 2026.** Gavin gave a new flow and answered four questions; the drafted route (six floors on foot) is replaced. It is in git. Later the same day, Gavin asked for a hostile review of this mission and STREETS before playing: P5.

**P0 and P1, 28 Dec.** The lift is a rule (`LiftDef`, `GameSim.Lift.cs`): four cars that never move, and the player carried between them with every door shut. Eight players pressing things at random rode it and none got out early or saw a jump; the cars are proved alike to the last lamp. From getting in to getting out is 92 s, 30 s of it at each stop. The building stands in plain boxes from the yard to the air off the roof, fourteen "you can't get round this" checks pass, and a bot walks from the yard to the safe in 185 s with nobody about. No people, beams or dressing yet.

Seen on screen as bare boxes: the dock, the lower deck, lift control, stop 1 from the car, floor 10, the roof. For P4: floor 10 is too dark, and the roof's lamps hang from nothing.

**P2, 28 Dec.** The mission can be done by hand on all three clearances, extras included. The radio call (`CallDef`), the vault's beams (`BeamsDef`), a gate that waits for everything else, and the lift's word about a file left below are rules in the sim. Men, furniture, parties and the window ambush are in.

- **Fights, the bot out of 24:** Agent (average) 14, Secret Agent (good) 10, Covert (near-perfect) 11. STREETS was 17, 5, 19. The bot uses no cover except in the lift, and throws nothing.
- **Undetected on Covert:** a bot that walks, waits for patrols and shoots only a man at his radio gets the worm in with no call out 5 times in 12. That took a screen of cases inside the shutter, a hidden lane behind the lorries, and shorter rounds.
- **The lift needed cover.** The panels beside the doors don't hide you from a man off to one side, so every car has a waist-high trolley of cases. Behind it the bot loses next to nothing.
- **Fewer men than the first guesses,** mostly at the stops (5 on Secret Agent, 7 if warned), and vests and rifles either side of the lift, because nothing can be picked up from the cage.

Seen on screen: the dock, both decks with torches, control, the car, floors 10 to 13, the roof. Not seen: the stops with the doors open and men in them. For P4: everything from 10 up is too dark.

**P3, 28 Dec.** The jump is played in the level and not on a separate set (`JumpDef`, `GameSim.Jump.cs`): over the edge, 1.7 s of falling, the canopy, a swing round to the north and a glide down a lit avenue, 7.5 s in all. Fire, Use or Jump ends it after the first second, though not the press that was already down. Nothing can hurt you on the way, and no gun or HUD is drawn. `--at 40.7,50.4,12,270,0 --worked control.worm,vault.safe --forward --time 4` pictures any moment of it. Seen as stills; not seen moving.

**P4, 28 Dec.** Lit, dressed, and given its theme, voices, sounds, folder, photograph and place on Act Two's desk.

- **Looks:** eight new textures (the folding gate, the lift's panels, the firm's sign, deck numbers, bay lines, server racks, the guest list). Floors 10 to 13 and the roof are much brighter. The clue (a guest list with one name ticked) lies on the vault's table; the Meridian's mark is etched in the glass beside the way to it.
- **Theme:** `Music.Raid.cs`, B minor at 126, a five-note cell in sixteenths over a kick on every beat. At the full in the lift, held again on 10, and full for good once the plans are taken (`MissionDef.FullMusicFrom`). **Measured, not heard.**
- **Voices:** 31 new clips. Quill on the radio has the voice from WORKSHOP; the last word on the roof is Hask's. **Not heard.**
- **Floating things:** RAID is now held to the test for them, which found the avenue's cars had no wheels and its lamps did not reach their posts. Both fixed.
- **Fights, the bot out of 24:** Agent 13, Secret Agent 11, Covert 9 (14, 10, 11 before the lights went up). Agent had dropped to 11, so one man on 11 is not there on Agent and there is a vest at the head of the first stair. The decks went back to nearly dark: lit, lift control was reached unheard 3 times in 12 and not 5.

Seen on screen as stills: the yard, dock, both decks, car, first stop with its doors open and men firing through the gate, the second stop's room, 10 to 13, the men who come through the boardroom windows (once in), the roof, the avenue, the folder. **Not seen:** the second stop with men in it, the windows breaking, anything moving.

**P5, 28 Dec: the hostile reviews.** Two reviewers who had built neither level were told to break them. Every finding was checked against the code first. Tests: `RaidReviewTests`, `RaidSneakTests`, `StreetsReviewTests`.

*RAID, eighteen findings:*

| # | Found | Done |
|---|---|---|
| 1, 2 | **Blocker.** Pressing Use on the lift's open doors shut them for good, ending the mission; at a stop it shut the fight out | Nobody works those doors by hand, and they are held open while it waits |
| 3 | Crouching behind the trolley made both stops harmless | The cover can be shot away, and men come to the gate to look (D-313) |
| 4 | On Covert a call that gets out loses the mission early, and it plays on | The game's rule, kept; the reason is now said. **For Gavin** (D-316) |
| 5 | "Undetected" was only proven by shooting every man at his radio | Rounds redrawn; a bot that never fires does it 10 times in 12 (D-314) |
| 6, 7, 8 | Quill talked about the beams for ever and from any floor, over the turn in the vault, and after being taken | D-317 |
| 9 | Not at STREETS' mark for difficulty | Fewer men at the stops; still not at it (D-315) |
| 10, 11 | Two messages hid better ones: "over the edge" in the vault, and why Covert failed | First removed; second says "the call got out" |
| 12, 13, 14 | Bullet marks, bodies and smoke vanished between cars; so could a man beside you | They go up with you; the lift won't leave with a man on his feet aboard |
| 15 | A tripped beam rang the alarm for ever | It stops after 45 s |
| 16 | Balaclavas where the plan said none | The plan was wrong (D-318) |
| 17, 18 | The dock's first view nearly black; server consoles floating, and four racks for "three servers" | A lamp by the way in; stands; three racks |

*STREETS, eleven findings:*

| Found | Done |
|---|---|
| An agent's grenade that hurt a bystander counted as yours, and could blow up a van | D-312 |
| At the helipad with vans still standing, nothing was said | It says what is left |
| "Harm no more than two" only counted deaths | Counts people hurt (D-311) |
| A van's place for a charge, and the hint about its logbook, stayed after it had gone | Both go with it, with a word if the book was lost |
| The padlock hint came to somebody holding the key; "walk" and "two men" after the shooting had begun | Said only while they are true |
| The men on the pad ignored gunfire on their own roof | They answer it, and still not the office below |
| The fire door was cut through a painted window; the chemist sold books | A stone surround; bottles and boxes |
| Story lines were replaced before they could be read | The gap goes by the length of the line, on every mission |
| Tests did not say who did the harm or why a run failed | They do |

- **My own fault, caught by a test:** the first fix for the beams brought them back while you stood in the vault's doorway.
- **Bench:** the city was cut as fine as a lit floor, 108,000 flat triangles against a budget of 20,000. Now 16,320 at most, inside both budgets; the worst p99 frame is 1.1 ms of 16.7.
- **Fights, the bot out of 24:** RAID 15 (Agent), 12 (Secret Agent), 11 (Covert, which now starts by sneaking in; of the 19 who got in, one died in the lift). STREETS 17, 5, 18: it was 17, 5, 19.
- **3530 tests: 3529 pass, one is skipped by design;** 0 warnings.

Seen as stills: the dock, racks, the lift's cases, the roof and city; the fire door and the chemist. **Not seen:** men at the gate looking in, cases bursting, marks carried between cars.

*Running the tests:* all of them take about a minute if the level tests are run from a Release build, in two parts, beside the rest in Debug, with `xUnit.MaxParallelThreads=4` each. The same tests, all of them.

## Feedback

**28 Dec 2026, Gavin, after playing it on Agent and Secret Agent:** "geneerally fine, but" the five points below, and "otherwise worked well".

| In his words | Kind | Done |
|---|---|---|
| "The mission feels a bit ligjt on guards on upper floors on agent, secret was OK" | Tuning | Five men who stood there only from Secret Agent up are there on Agent too: one on ten, two on eleven, one on twelve, one on thirteen. 10 → 15 on floors ten to thirteen; Secret Agent keeps its 18 |
| "the files are just called 2, 3 etc. Should be Intel, Data file #X or similar syntax" | Bug | DATA FILE #1 to #4; the copy from the computer is INTEL. A thing is called by the end of its id; a test now holds every level to a name with letters in it |
| "The level itself felt a bit light on decorations vs others so far" | Tuning | Several rooms had nothing on their walls at all, both lift stops among them. Every room dressed (`Raid.Details.cs`): chairs, telephones, coats, lockers, maps, clocks, plants, places laid in the boardroom. Two new textures, `wall_clock` and `lockers`. Nothing solid was added at the lift stops |
| "The laser puzzle was challenging, the low level lasers were hard to jump over, the others were OK" | Bug | A beam touched you when it passed up to 27 cm under your feet, so a running jump cleared a low one from a strip 70 cm long. Now what passes under your feet is cleared: 130 cm. The beams haven't moved. **It is so on every level** (D-319) |
| "Too much body armor too close together. First and last one are OK but the ones in between were overkill I think" | Tuning | The three between are gone: the tenth floor's two and the eleventh's. Lift control and the armoury keep theirs (D-320) |

- **Fights, the bot out of 24:** Agent 16 (it was 15), Secret Agent 10 (12), Covert 13 (11).
- **Bench:** the dressing first put the dock at 25,800 flat triangles of a budget of 20,000. What is only looked at is now cut coarser for its light: 19,452 at most, and the dock is the one to watch.
- Stills of every room dressed looked at. **Not seen:** anything moving.
**28 Dec 2026, Gavin, after the five:** "great, better." And two more:

| In his words | Kind | Done |
|---|---|---|
| "Can we just lose foot level laser beams, theyre too hard to get right in first person. The others are fine, maybe spced out a bit more ideally" | Design change | The two at 30 cm are gone. The one that rides up and down came down to 30 cm too: now it stops at 80, and is ducked when it is high. Four beams, 1.8 m apart, where there were six about 1.25 m apart. The radio said "Over, under, and wait your turn": now "Duck, and wait your turn", with a new clip (D-322) |
| "can you make the rappel ropes stop at the roof from above vs dangling above, like theyre fixed off the side" | Bug | Every rope was drawn 9 m up whatever the building. Now each hangs from a steel arm on the outside wall, 20 cm under the roof's edge (`BreachDef.RopesFrom`; under the roof itself on SIEGE, which has only a railing). SIEGE and STREETS had the same fault and the same fix |

- **TOWER and PLATFORM** had beams at foot level too. Asked, Gavin said "foot level beams should be out generally": TOWER's strongroom now has two beams, PLATFORM's vault and the test rig's corridor four each, all to duck or wait for, and the designer strings new ones higher (D-323).
- **Fights, the bot out of 24:** 15 (Agent), 9 (Secret Agent), 15 (Covert). Secret Agent's test now plays 24 and asks for 7; it played 12 and asked for 4, and got 3 by the luck of which 12.
- Looked at as stills: the beams, RAID's ropes from the roof, STREETS' and SIEGE's from theirs. **Not seen:** the men coming down them, as moving pictures. **Not heard:** the new line.

**28 Dec 2026, Gavin, on what a failure does:**

| In his words | Kind | Done |
|---|---|---|
| "generally you keep playing if you fail" | Decision | RAID on Covert stays as it is: the call gets out, the screen says so, you play on (D-324) |
| "on countdown if the countdown lands you get a taunt as it launches and fail the mission after" | Design change | As the missile climbs Varrick says "There she goes, Sparrow! Do wave. By morning every government on earth will be my customer." 9.5 s after zero the mission ends, on the casualty form headed FAILURE REPORT and stamped MISSION FAILED. He used to go on with his ordinary lines, and so did the mission (D-325; `ClockDef.Taunt`, `EndsAfterSeconds`) |

- Looked at as stills: TOWER's and PLATFORM's beams, the form. **Not seen:** COUNTDOWN's last seconds as moving pictures. **Not heard:** the taunt (5.8 s).
## Result

RAID is built from the loading dock to the parachute, on all three clearances, with its theme, voices, folder and place on the desk (`--bay raid`). It and STREETS have been through a hostile review, and what was found is dealt with above.

**Not seen on screen:** the second stop with men in it, the boardroom windows breaking, the cases in the lift being shot away, anything moving. **Not heard:** the theme, 31 new voice clips, the lift and the jump.

**Words Claude wrote:** the briefing, both notes, all of Quill's and Hask's lines (`Raid.Mission.cs`), and the three things the men say into their radios.

**To judge by feel:** the two stops in the lift (30 s each, and cover that wears out); whether the decks can be sneaked by a person; the beams on the way back; how hard it is, Covert above all; the jump.

**Settled since:** on Covert, a call that gets out is played on from, as now (D-316, D-324).