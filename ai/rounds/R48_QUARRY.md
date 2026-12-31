# R48: QUARRY

*Written 28 Dec 2026 · Milestone M16, Act Two mission 7 ◆ · Unattended · Status: Closed · After R47*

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
| P4 | Two hostile reviews by agents that didn't build it: faults, then look, feel and fun. Write-up | Findings dealt with | Done |

## Risks

- **Drawing cost.** The whole pit can be seen from the rim. RAID's dock is already near the triangle budget, and this is larger. It is measured before anything is built on it.
- **Height.** Guards, sight and routes have to work across open drops between benches.
- **Fairness.** Men landing from above must never land behind the player with no warning.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] Bots get down unseen (measured on Covert Agent, a stretch at a time), and back out on every clearance
- [x] A helicopter can be brought down, and can be left alone
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

- **P0, the unknowns** (28 Dec 2026). `HelicopterDef`: called by an objective, flies in, hangs there until its men are down, leaves; a rocket brings it down with whoever is on its ropes, and an objective can ask for that. The Anvil launcher: a slow rocket that bursts on what it meets. `HelicopterTests` holds both. The bare pit (160 by 130 m, four steps of 6 m) draws 5,602 flat triangles from its worst view, of 20,000; its p99 is under 1 ms. A sloped piece of ground open along its side leaves a gap under it, so the ramps are cut into lengths with a bank. The last whole suite, before the pit was added: 3,989 of 3,992 passed, one skipped, two failing only because the saved example levels were out of step; those were made again and pass. **Not seen:** a helicopter or a rocket on screen. **Not heard:** the rotor, the launcher.
- **P1 to P3, the level** (28 Dec 2026). Four benches, a road, three ladders, dump trucks and rock for cover, the blasting store, the relay with its three switches (`HackDef`), two helicopters, the lorry on the west rim. `QuarryQuietTests`: a crouching bot on Covert Agent gets down each of five stretches unspotted in 9 to 15 of 24 tries. `QuarryFightTests`, 12 runs each: up the road with every sentry still alive, Agent 11, Secret 8, Covert 9; down it fighting, 12, 8, 12.
- **What measuring changed.** On Covert guards saw 36 m across an open pit: nobody could get down quietly, and 1 or 2 climbs in 12 got out. The dust now limits what any guard makes out to 22 m (`LevelDef.HazeMetres`). Two sentries were moved off the only way in, and the helicopters carry fewer men.
- **Found on the way:** standing the player somewhere lower (`PlayerBody.Place`) counted as a fall and could kill them; fixed, with a test. Bodies beyond 40 m are drawn plainer everywhere, which brings the pit inside the shapes budget: worst view 4,984 of 5,000, 8,692 flat of 20,000, p99 2.2 ms.
- **Whole suite:** 4,043 of 4,044 passed, one skipped. **Seen:** the pit, a helicopter hovering, men on its ropes, the store, the switches, the lorry. **Not seen:** a rocket in flight, one falling, a wreck. **Not heard:** anything.
- **P4, two hostile reviews** (28 Dec 2026), by agents that didn't build it.
  - *Faults, eleven found, ten dealt with.* The mission ended 55 m from the lorry; the alarm sent nobody; both rockets fired left Covert Agent unwinnable without a word; being caught early did not bring the fight early; a colour could be lost for good; lines about the launcher and the store said when untrue or never; a conveyor nobody could climb; rockets vanishing at the edge of the land. Each has a test but the last. Left: sentries can be picked off from beyond the dust (backlog).
  - *Look, feel and fun, fifteen found.* Dealt with: long shadows and a sun; a landmark on every bench; rock that is rock; dark glass; diggers, a second belt and trucks with wheels; a fenced relay with a dish and named switches; yellow vests; Hask's name on his lines; a ladder home; the second helicopter out of the sun, over the last stretch. The hack is four steps now, with Pemberton's taps heard and Quill making of them what he can. Left: the saw-toothed banks of the ramps; the launcher small on its bench.
- **Final numbers.** Suite: 4,074 of 4,075 passed, one skipped. Up the road, 12 runs each: Agent 10, Secret 7, Covert 8. Down it fighting: 11, 6, 12. Down unspotted on Covert: 10 to 12 of 24 a stretch. Bench: p99 2.5 ms; 13,862 flat triangles of 20,000; shapes 5,188 of 5,000 from the high bench, over by a little, as CHAMBERS is.
- **Seen:** every bench, the relay, the lorry, the sun, the first helicopter and its ropes, the launcher, a rocket in flight and its hit. **Not seen:** a wreck, the fall itself close to, the second helicopter, the end at the lorry. **Not heard:** anything: the rotor, the launcher, the taps, 20 or so new clips, the theme.

## Feedback

### Gavin, 28 Dec 2026, first play

His words, each with what was done. "OK the bones are generally fine for this one but it needs some work".

| # | He said | Kind | What was done |
|---|---|---|---|
| 1 | "its quite easy if you stealth down as you dont get many guards coming at you on the way down" | Tuning | Ten more men, seven of them on every clearance: some walk up the road towards you, two watch the ladders on the west side, which were the short way past everybody. Down unspotted on Covert: 7 to 12 of 24 a stretch (it was 10 to 12) |
| 2 | "Maybe some tunnels in the quarry you have to navigate for the charges to take down the relay?" | Design | The old workings: in from the middle bench by the danger board, a fork, a slope, a magazine with the charges, a dead end with a vest, out on the low bench. Destroying the relay is asked for on every clearance now, and only a planted charge does it |
| 3 | "Some tunnel entries that emit guards during the alarm/escape phase at regular points when youre in range of them?" | Design | Six mouths up the way out, and the workings' own. While the alarm is on and you are within 30 m, one man at a time, never from a mouth you are looking at |
| 4 | "The helicopters are a bit boxy, should be more like harriers" | Design | A model of its own: jet's nose, shoulder intakes, swept drooping wings, swept tail, under a rotor |
| 5 | "can we have them come over our way after dropping people and side face us with crew firing on us until we drop them. We can take out the pilot alternatively" | Design | They do. The pilot brings it down; the gunner is replaced twice, after 9 s, and with nobody left it goes |
| 6 | "The noise they make when going down is very dinky/doinky, needs to be more machine like, a rotor sputter and machine failure type noise" | Bug | The old sound was one wavering note. Now a bang, blades slowing out of true, an engine that catches and misses, grinding metal |
| 7 | "The trucks look a bit odd as a texture, can they be 3D'd up a bit or are we pushign it on face count already? If not juts clean them up a bit as their textures get a bit wacky" | Design | Both: round wheels, sloped cabs, trays and bonnets, a load of stone, a hooped canvas; and plain paint in place of the ribbed picture that was cut anywhere |
| 8 | "The rocket launcher needs an actual over the shoulder weapon look like our guns do, and a sighted aiming system with a lock on that homes the missile if we focus on it long enough" | Bug and design | Once picked up it was not drawn at all. Now a tube on the shoulder; its own sight; 1.4 s on a helicopter locks, and the rocket follows |
| 9 | "The ladders need the indicator at the top from the other side like one or two have that shows it from behind so we know where to climb down" | Design | All four: striped posts, handrails and a striped sill |
| 10 | "The sloped pieces jag with a square edge in stages vs being diagonally cut off vertically to align with the ramp edge" | Bug | Walls beside sloping ground are cut to the slope, on every level |
| 11 | "Maybe 5 rockets for 3 helicopters vs 2?" | Tuning | Five, and three |
| 12 | "oh and the launcher before pickup looks like a pistol not a launcher" | Bug | Drawn as itself. The test for it found TRIAL's cricket was never seen in the hand either: fixed |

**Numbers, old to new** (all first guesses until played): rockets 2 to 5; rocket speed 32 to 36 m/s; helicopters 2 to 3; men on ropes 3 and 3 (4 and 3 above Agent) to 3, 2 and 3. The door gun: nine rounds of 3, then 3.6 s of rest, the same on every clearance. Tunnel men: one to a mouth on Agent and two above, 30 s apart, two at most near you at once.

**What measuring changed.** The first try had the door gun at 6 a round, three men to a mouth every 9 s, and the first helicopter called by an alarm on the way down: no climb in 36. Being caught early now brings the tunnels' men and no helicopter (D-380). Three vests and three rifles lie along the way up, since nothing there gave ammunition.

**The bots were changed too**, so the numbers before and after are not quite like for like: they use the launcher on helicopters, change guns properly when one is dry (they had been swapping between an empty rifle and the launcher until shot), and nobody stops to duel beyond 26 m.
**A third hostile review** (28 Dec 2026), by an agent that didn't build it: thirteen findings, all fixed, each rule with a test. The worst:

- On Covert, driving all three helicopters off by their gunners left the mission unwinnable. The last one a mission needs now stays.
- The radio said "get out" with the relay still standing. It now says to bring it down, where the charges are, and only then the way out.
- One rocket from the store broke the relay, so the tunnels could be skipped.
- The ladders on the west side passed most of the new men. Two watch them now.
- Two tunnel men left behind kept every other tunnel quiet.
- The pilot could be shot through the hull, and half the hull could not be hit.
- Checking the last, its fight was found to be over the corner of the map and not the pit: a constant used before it was set.

**Final numbers.** Suite: 4,118 of 4,119 passed, one skipped. Up the road, 12 runs each: Agent 7 (11 without the launcher), Secret 5, Covert 8. Down it fighting: 11, 7, 12.

**Seen in stills:** the helicopters flying, fighting, falling and as wrecks; the launcher lying, in the hand, its sight locked; the trucks, the ladder heads, the ramps, the workings, two mouths. **Not seen:** anything moving, a man coming out of a mouth, the third helicopter, the end at the lorry. **Not heard:** anything: the failing engine, the lock tone, the door gun, nine new lines.

## Result

Playable: `--bay quarry`, or the desk; `--bay quarry --worked bearings` begins with the bearings copied. Down an open quarry in the last of the sun, a relay worked by Pemberton's tapping, brought down with charges from the old workings, and a fight back up under three helicopters that stay, with men coming out of the tunnels, to a lorry on the rim. Reusable: `HelicopterDef`, the Anvil and its lock, `MouthDef`, `HackDef`, `LevelDef.HazeMetres`.

**Passed by Gavin, 28 Dec 2026,** on the report of the changes: "hell yeah, thats what im talking about. Approved". He gave no word on single parts, such as the failing engine's sound.