# R48: QUARRY

*Written 28 Dec 2026 · Milestone M16, Act Two mission 7 ◆ · Unattended · Status: Building · After R47*

## Goal

`--bay quarry` is playable: down an open quarry unseen, the relay's bearings at the bottom, and a fight back up it with men roping down from helicopters.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Can the helicopters be shot down? | Yes, but only with something heavy found in the quarry. Bringing one down is the Covert objective | Gavin, 28 Dec 2026 |
| Light and weather | Late sun and dust: low orange sun, long shadows | Gavin, 28 Dec 2026 |
| The way down | Quiet: sentries, with diggers and conveyor belts for cover. Copying the bearings sets off the alarm, and the climb out is the fight | Gavin, 28 Dec 2026 |
| The way out | On foot to the rim, and a pickup there | Gavin, 28 Dec 2026 |
| How is it run? | Unattended to the end, with the hostile reviews | Gavin, 28 Dec 2026 |
| The radio | "quill and your handler are on the radio at various times depending on the context of whats going on, pemberton guides the hack/relay etc." | Gavin, 28 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **Who says what:** Hask, as the handler, has the mission: the way in, the sentries, the alarm, the helicopters, the pickup. Quill has the things: the launcher, the relay. Each line is captioned with its speaker's name.
- **Pemberton guides the hack without a word** (D-362, seen and never heard): he taps on the microphone, and Quill says what he means, not always correctly. Gavin, 28 Dec 2026: he "only speaks in the epilogue of the campaign" (D-371).
- **Shape:** four benches, each about 6 m below the last, joined by a haul road that winds down and by ladders and a conveyor that cut the corner. The relay is in a fenced compound on the quarry floor.
- **Objectives:** reach the relay and copy its bearings, then get out (all); destroy the relay (Secret); bring down a helicopter (Covert).
- **Caught on the way down:** the alarm brings the fight early; nothing fails.
- **The heavy weapon:** a shoulder launcher of our own making, with two rounds, in the blasting store halfway up. On Agent and Secret it is there to be used too.
- **Helicopters:** two on the way up, the second only once the first has gone. Rifle fire drives neither off. One shot down falls on empty ground, never on the way out.
- **Flashbangs** are issued from here on, as ACT2 section 3 has it.
- **The turn:** with these bearings, three lines cross on one house. That leads to MANSION.

## Out of scope

Driving anything. Flying anything.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** helicopters that come in, hover, drop men and leave; the launcher; one shot down. And one big open pit measured against the drawing budget | Each has a test; a bare pit is inside the budget in every view | Done |
| P1 | The quarry: benches, road, ladders, conveyor, compound; sentries on the way down; objectives | A bot gets down unseen, and copies the bearings, at each clearance | Done |
| P2 | The way up: the alarm, the drops, the pickup | Bots get out at each clearance; every objective can be met and failed | Done |
| P3 | Sun, dust, rock and plant; theme; voices; the desk | Stills looked at | Done |
| P4 | Two hostile reviews by agents that didn't build it: faults, then look, feel and fun. Write-up | Findings dealt with | |

## Risks

- **Drawing cost.** The whole pit can be seen from the rim. RAID's dock is already near the triangle budget, and this is larger. It is measured before anything is built on it.
- **Height.** Guards, sight and routes have to work across open drops between benches.
- **Fairness.** Men landing from above must never land behind the player with no warning.

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] Bots get down unseen, and back out, on every clearance
- [ ] A helicopter can be brought down, and can be left alone
- [ ] Every line has a clip that is found
- [ ] Seen on screen, or listed as not seen

## Progress log

- **P0, the unknowns** (28 Dec 2026). `HelicopterDef`: called by an objective, flies in, hangs there until its men are down, leaves; a rocket brings it down with whoever is on its ropes, and an objective can ask for that. The Anvil launcher: a slow rocket that bursts on what it meets. `HelicopterTests` holds both. The bare pit (160 by 130 m, four steps of 6 m) draws 5,602 flat triangles from its worst view, of 20,000; its p99 is under 1 ms. A sloped piece of ground open along its side leaves a gap under it, so the ramps are cut into lengths with a bank. The last whole suite, before the pit was added: 3,989 of 3,992 passed, one skipped, two failing only because the saved example levels were out of step; those were made again and pass. **Not seen:** a helicopter or a rocket on screen. **Not heard:** the rotor, the launcher.
- **P1 to P3, the level** (28 Dec 2026). Four benches, a road, three ladders, dump trucks and rock for cover, the blasting store, the relay with its three switches (`HackDef`), two helicopters, the lorry on the west rim. `QuarryQuietTests`: a crouching bot on Covert Agent gets down each of five stretches unspotted in 9 to 15 of 24 tries. `QuarryFightTests`, 12 runs each: up the road with every sentry still alive, Agent 11, Secret 8, Covert 9; down it fighting, 12, 8, 12.
- **What measuring changed.** On Covert guards saw 36 m across an open pit: nobody could get down quietly, and 1 or 2 climbs in 12 got out. The dust now limits what any guard makes out to 22 m (`LevelDef.HazeMetres`). Two sentries were moved off the only way in, and the helicopters carry fewer men.
- **Found on the way:** standing the player somewhere lower (`PlayerBody.Place`) counted as a fall and could kill them; fixed, with a test. Bodies beyond 40 m are drawn plainer everywhere, which brings the pit inside the shapes budget: worst view 4,984 of 5,000, 8,692 flat of 20,000, p99 2.2 ms.
- **Whole suite:** 4,043 of 4,044 passed, one skipped. **Seen:** the pit, a helicopter hovering, men on its ropes, the store, the switches, the lorry. **Not seen:** a rocket in flight, one falling, a wreck. **Not heard:** anything.

## Feedback

## Result