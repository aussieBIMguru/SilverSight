# R66: CARRIER

*Briefed 1 Jan 2027 · Act Three, mission 1 · P1 unattended · Status: Building, P1 (the jet) done and waiting for Gavin to fly it · After [R65](R65_ACT_THREE_DESK.md), the dossier*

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
| P1 | The jet, in `--bay jet` | It can be flown off a deck, and into the sea | Done; Gavin is to fly it |
| P2 | Favours: comms, alarm, distraction; Mockingbird's recharge | In `--bay proving`, tested | |
| P3 | The ship: chain, lower decks, intel, Quill's hack | A bot can cross it unseen | |
| P4 | The flight deck: parked aircraft, the Meridian, covering Eagle, the jet | It plays from end to end at each clearance | |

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

## Not seen or heard by Claude

Stills were looked at of the jet outside, the climb in, the seat, the run, the green, the edge, the climb away and the fall. Nobody has seen it move: the shake, the lean, the canopy shutting, how long the run feels. Nobody has heard any of its sounds.
