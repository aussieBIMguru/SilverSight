# R43: RAID

*Written 27 Dec 2026, rewritten 28 Dec 2026 to Gavin's new flow · Milestone M15, Act Two mission 3 ◆ · Unattended · Status: Building · After R42*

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

First guesses, Secret Agent: dock 4, decks 6, stops 7 and 7 (four more each if warned), floors 10 to 13: 4, 7, 5, 4, roof 3; four through the glass. Meridian agents in grey suits above; operatives without balaclavas below. Technicians, unarmed, on 11: civilians.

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
| P5 | **Hostile review of RAID and of STREETS** (Gavin, 28 Dec): reviewers who did not build them, told to break them | Every finding is fixed with a test, or answered here with the reason it isn't | |

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] Lift control can be reached by a bot without a call getting out
- [ ] Each file, and the computer, is in a room nothing else needs you to enter
- [ ] The beams can be crossed back unaided without touching one
- [ ] The edge can't be gone over before the plans are taken
- [ ] Seen on screen, or listed as not seen
- [ ] RAID and STREETS have both had a hostile review, and what it found is dealt with
- [ ] Ready for Gavin to play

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

*Running the tests:* all of them take about a minute if the level tests are run from a Release build, in two parts, beside the rest in Debug, with `xUnit.MaxParallelThreads=4` each. The same tests, all of them.

## Feedback

## Result
