# R42: STREETS

*Written 27 Dec 2026 · Milestone M15, Act Two mission 2 ◆ · Unattended · Status: Closed (built, played and passed by Gavin, 28 Dec 2026) · After R41*

## Goal

`--bay streets` is playable: a run through a waking city with Meridian agents behind you, three vans to blow up, and a helicopter on a roof at the end.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Shape | A street network with twists and turns, generally linear | Gavin |
| People | Innocent bystanders about; Meridian agents in pursuit | Gavin |
| Shops | A few minor ones you can go into for supplies | Gavin |
| Side objectives | Few civilian casualties; charge and detonate three Meridian comms vans | Gavin |
| End | A helipad on a nearby building, helicopter waiting | Gavin |
| Gadget | Stun grenade, knocks out without killing | Gavin |
| Assets | City and Vienna types where they suit | Gavin |
| Route? | The drafted one, made longer with a park | Gavin |
| What makes the crowd run? | The first shot or blast, not the sight of a gun | Gavin |
| When? | Straight after SIEGE: out of the Registry's door at about eight in the morning | Claude, default |
| Which city? | The Registry's own, never named | Claude, default |
| Do the pursuers run out? | Each stage has a set number, in pairs, four alive at most; standing about brings the next pair sooner; clear them and you get a breather. **On Covert they never stop** until you move on or blow up the van | Gavin, 28 Dec 2026 |
| When does the chase start? | A quiet first street: two men fold their papers and follow. It breaks loose in the arcade, or earlier if you shoot or they get close | Gavin, 28 Dec 2026 |
| The morning? | Sun after the storm: low golden light down the streets, wet road, puddles, steam | Gavin, 28 Dec 2026 |
| How hard? | About the same as SIEGE on each clearance | Gavin, 28 Dec 2026 |
| On the desk? | Yes, as it is built: the desk is there since R45's first part | Claude, default |

## The way through

Agreed with Gavin in words, 27 Dec 2026; he has not seen a map. About 330 m of route, six stages, each ending at something that must be got past.

| Stage | Place | What happens | What ends it |
|---|---|---|---|
| 1 | **Registry Street** | Quiet. Commuters, a tram stop, a news stand. Two men in long coats fold their papers | A side street is roped off: through the arcade |
| 2 | **The arcade and market** | Covered, crowded. First pursuit from behind. **Shop: a chemist** (armour). **Van 1** in the delivery yard | The yard gate, opened from the van's side |
| 3 | **Tram square** | The widest place: trams and stalls for cover, agents from two streets. **Shop: a hardware store** (ammunition, a way through its back). **Van 2** across the exit | Through the hardware store, or round the van |
| 4 | **The park** | Railings, hedges, a bandstand, a pond, a duck-feeder who takes no notice until he has to. Open ground after streets: hedges hide you crouched (VIENNA's hedges), agents come in by both far gates | The keeper's gate, padlocked: its key is in the bandstand, or shoot the lock |
| 5 | **Back lanes** | Tight, two storeys, bins, washing. The place for a stun grenade. **Shop: a café** whose kitchen skips one corner. **Van 3** under a railway bridge | A fire door |
| 6 | **The building** | A lift that is out, a stair of four short floors with a pair coming down it; on the third landing **a window ambush, two men**, off ropes from the roof; then the roof | The helicopter |

- **Vans are on the route,** so blowing them up costs time and noise and not a detour. Each takes a charge (`DeviceKind.PlantSpot`) and the detonator. Clear the bystanders first: a blast harms whoever is in it, and it is yours.
- **Blowing up a van helps:** no more parties are called to that stage.

## Rules it needs

| Rule | What |
|---|---|
| **A crowd that runs** | On a shot or a blast, bystanders within 25 m run to the nearest way off (`FleeTo`), others crouch. A street empties within about 8 s and stays empty. 24 to 30 in the level, about ten in sight |
| **Pursuers along a line** | Agents enter from a street you have left, or a side street ahead, always out of sight. Two at a time, four alive at most. Stand still for 20 s and a pair arrives |
| **Telling them apart** | Agents wear long coats and earpieces, walk against the crowd, and never run until they've seen you. Must be readable at 20 m at 426×240. If it isn't, change the coat, not the numbers |
| **Harm** | A bystander killed or shot by you counts. Stunned doesn't. Shot by an agent doesn't. The limit is 2, 2 and 0, and the first one brings Hask's sharp word |

**Risk: drawing cost.** An open street with thirty figures at twenty draw calls each. Turn the streets, and break the park with hedges and trees, so no line of sight is longer than about 70 m, and measure with `.\dev.ps1 bench` in P0, before any dressing.

## Mission

Loadout: `crimson8` (no silencer yet), `krieg` with what SIEGE would leave, `stun_grenade` ×4, three charges and the detonator. Objectives in [`ACT2.md`](../ACT2.md) §2. No alarm: the police stay out of it.

**Hidden evidence:** the logbook, on the seat of van 2. Taken before you blow it up, or lost.

## Looks and sound

The park: wet grass, plane trees, a green iron bandstand. Late-90s city morning: low sun down the streets, wet road, steam from a grating, shop signs of our own invention, a tram. Shop fronts, tram, tarmac, kerbs, awnings, phone boxes, helipad paint and a helicopter are new. **Theme:** Eaglet's riff on the run: a breakbeat, a walking double bass and a clean, choppy guitar in a major key while nobody has seen you; the same riff driven and faster, in the minor, once they have.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Streets and park as plain boxes with thirty figures; a plan drawn and shown to Gavin, without waiting for an answer | The frame is held, the park included | Done |
| P1 | The crowd | It runs, hides and stays gone; tested | Done |
| P2 | Pursuit, vans, shops, the building | A scripted player finishes on each clearance | Done |
| P3 | Dressing, theme, lines, dossier | Five stills that say "city, rush hour" | Done |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] No agent ever appears in the player's sight; no stage can be skipped
- [x] A bot that harms nobody can finish on Covert
- [x] Seen on screen, or listed as not seen

**Default kept:** the shops cost nothing, and the shopkeeper hides.

## Progress log

**P0, the ground (28 Dec 2026).** Five open places, each a yard of its own, joined only by doors and gates, so no stage can be got round (tested, stage by stage). Every place has side streets that turn a corner and stop, for the agents to come from. Thirty-one people out. The longest look in the open is under 72 m (tested). It walks from the Registry's door to the helipad by both ways round the square and the lanes. Bench, Release: the worst view averages 0.47 ms of a 16.7 ms frame, and every view is inside both triangle budgets. The plan is drawn by a test from the level itself: `artifacts/streets-plan.svg`. Stills of twelve views looked at: plain boxes.

**The city (28 Dec 2026), from Gavin's feedback below.** `Streets.City.cs`: every block carries houses of three to seven storeys (two to four over the lanes and the yard), more city behind, fourteen towers of 12 to 22 storeys, and shops and pavements along the streets, with ten kinds of shop front. Overcast, raining, no lightning. The tram square is now a crossroads round a city block, with double-deckers. Cut as finely as a floor for its light, the city was 330,000 triangles a view; rooms can now say how coarsely their scenery is cut (`RoomDef.SceneryCell`), and the worst view is 17,232 flat triangles against a budget of 20,000. All of it is Release figures.

**P1, the crowd (28 Dec 2026).** `CrowdDef` and `People.Crowd.cs`: on a shot or blast within 25 m people run to the nearest way off that is not past the shooting; one in five drops first and runs after 2.5 s. The street, market, crossroads and lanes are empty within 12 s and stay so; the park, 75 m across, within 18 s. That is slower than the "about 8 s" in the rules above: by 8 s at least half have gone, and the last are at the way off. The sight of a gun moves nobody. All tested.

**P2, the pursuit (28 Dec 2026).** `PursuitDef`, `GameSim.Pursuit.cs`, `Guards.Pursuit.cs`, `Streets.Agents.cs`. Two men follow at a walk with no guns out, 8 to 10 m behind, until you reach the arcade, shoot, or come within 3 m of one. Then pairs, a set number at each stage, four up at most. Every other pair, beginning with the first, comes from ahead if there is anywhere hidden ahead to come from. **Nobody is ever placed where the player could see them:** tested for 90 s at each of eight places, turning all the while; with nowhere hidden they wait. The fallen are used again once out of sight, so Covert never runs dry. A van blown up ends that stage's pairs. Three vans, the logbook on van 2's seat (lost with it), the padlocked keeper's gate, a vest at the chemist's, rounds in the hardware shop and the café, a pair on the first stair, one man on the second (two on Covert), and two through the office windows. Hask's lines are written and not yet voiced.

How hard, out of 24 runs by the bot that fought SIEGE (it holds its fire when a bystander is in the way):

| Player, clearance | STREETS | SIEGE, same day |
|---|---|---|
| Average, Agent | 24 | 23 |
| Good, Secret Agent | 12 | 8 |
| Near-perfect, Covert | 13 | 10 (R41 measured 25 in 48) |

Before pairs could come from ahead it was 24, 15 and 17: the bot simply outran everybody. **On Agent it still mostly does:** six are sent and few ever catch it, so a person who runs will see little of the chase on that clearance. Runs take 90 to 150 s; the bot never stops to look. In 72 runs one bystander was hurt.

**P3, the dressing (28 Dec 2026).** `Streets.Dressing.cs`: lamp posts, phone boxes, crossings, arcade shop fronts, stalls, café tables, plane trees, the bandstand and pond, a railway bridge, washing, parked cars, the lift, the helicopter. Agents are the only people in long black coats; commuters wear short macs and colours. Two bystanders went, to hold the triangle budget, so there are 29. **Theme** (`Music.Streets.cs`): the riff at half speed in E major with a walking bass and clean chops while nobody has seen you, and at full speed in E minor once they have; clear them and it calms. **On the desk:** Act Two's second case, with an order, two notes, a photograph, story pages and the van's logbook as evidence. Orders can now name who signed them (`MissionDef.SignedBy`): the first picture of this one had Ellery's name on it, and in Act Two it is Hask's. Hask's six lines are voiced; the opening one was too long for a clip and became two.

Bench, Release: worst view 4,660 shapes of 5,000 and 19,028 flat triangles of 20,000; slowest mean 0.54 ms. The fights again, dressed, out of 24: Agent 24, Secret Agent 13, Covert 10 (SIEGE 23, 8, 10).

## Feedback

**28 Dec 2026, Gavin, on the first stills (P0's boxes):** "that cityscape is looking very very low density and height, it should feel like a streetscape and suburban landscape, towers and shop frontages etc. maybe we let it keep raining and makeit overcast, it looks too happy". So: **overcast, and still raining**, in place of the low sun he chose at the start (D-280); fronts of several storeys, towers behind them, shop fronts at street level (D-281). Done straight after P0, before the crowd.

**28 Dec 2026, Gavin, later:** "having it on a city grid is ok too, dont need to do awkward viennan piazzas etc., assume we're setting this where the agency is, somewhere in the UK like london etc, maybe its undisclosed". The square became a crossroads on a grid, in a British city that is never named (D-282).

**28 Dec 2026, Gavin, having played it:** "its a little bit too easy/dull on agent and secret, maybe a few more pursuit agents or something to spice it up somewhat, hrm. The level and layout itself is OK, maybe some more agents in the building at the end as you head up/through that dont have to spawn in. The window breakers are a nice touch though"

- *Too easy and dull on Agent and Secret (tuning).* Men sent, Agent / Secret, old → new: street 0/2 → 2/4, market 2/4 → 4/6, crossroads 4/6 → 6/8, park 4/6 → 6/8, lanes 2/4 → 4/6. Up at once on Agent 2 → 4. Seconds between pairs 16/14 → 10/8. Breather 8/8 → 6/5. Covert's pursuit is as it was.
- *More men in the building who don't spawn in (design, small).* Four on Agent, eight on Secret and Covert, there from the start: the hall, the stairs, the office, the roof and by the helicopter (`Streets.Posted`). `GuardDef.AnswersWithin` (12 m) keeps them there: without it the last van going up outside drew them all out to the lane, and a test holds that it does not.
- *Layout OK; the window ambush a nice touch.* Left alone.

The bot, 24 runs each, before → after:

| Player, clearance | Out | Seconds fighting | Men put down |
|---|---|---|---|
| Average, Agent | 24 → 23 | 5 → 23 | 6 → 17 |
| Good, Secret Agent | 13 → 6 | 17 → 22 | 11 → 20 |
| Near-perfect, Covert | 10 → 15 | 30 → 36 | 21 → 28 |

Covert has eight more men and the bot did no worse there, for reasons not looked into; the swing is within what 24 runs can show. The posted men were looked at in stills; the busier chase has not been watched moving.

**28 Dec 2026, Gavin, second play:** "ok a few things, definitely better: any dead ends should end in a door of some sort so they dont look so odd. I understand their purpose as enemy spawn. Can we have a basic assessment of the missions so far to remove any badges that arent suited to them, e.g. never seen doesnt work in mission 1 or 2. Can we make it theres always 3 agents on the helipad waiting for you"

- *Dead ends (design, small).* 28 shut doors and yard gates, one wherever a street, lane or passage stops, and one on the wall you see down each (`Streets.DeadEnds.cs`). None opens. Tested: each is on a wall and faces open ground, and every blind place an agent comes from has one in sight.
- *Badges (design).* "Mission 1 or 2" was taken as Act Two's, SIEGE and STREETS. All eighteen missions and the bonus gone through, from their data and round files, not by playing them:

| Mission | Taken away | Why |
|---|---|---|
| SIEGE, STREETS | Never seen, No kills | A house taken by force; a chase that starts whatever you do |
| TOWER | Never seen, No kills | **A fault:** taking the money always rings the alarm, so Never seen, and with it SilverSight, could not be earned |
| ARCHIVE | No kills | Killing anyone fails the mission, so it was given away |
| The rest | Nothing | JUNGLE to SUMMIT, PRISON, WORKSHOP and CAVES to COUNTDOWN were trimmed as they were built; SAFEHOUSE by its siege. BARRACKS, TRAIN, VIENNA, EMBASSY, SHIPYARD and PLATFORM are quiet missions and keep theirs |

- *Three on the helipad (design, small).* `Streets.PadMen`, on every clearance, by the helicopter from the start, and a fight in the office below does not draw them off (tested). The pad's edge, where the mission ends, moved in to the painted circle, so you have to get to them; two housings on the roof give cover. Posted men are now six on Agent, nine above.

The bot after it, out of 24: Agent 17 (was 23), Secret Agent 5 (was 6), Covert 19 (was 15). All of Agent's losses are on the last stair and the roof. It takes no vest, uses no cover and throws nothing. Covert's rise is chance: its losses fell in the park and the exit street, where nothing on Covert had changed. Bench: held, in budget, 19,568 flat triangles of 20,000.

Looked at in stills: the doors at fifteen dead ends, and the helipad.

**28 Dec 2026, Gavin, third play:** "fantastic that feels better, comfortably passed agent/secret with good amount of resistance and action, covert got me but felt about right. Close out and commit, we return to raid tomorrow"

- Passed. **A mark for RAID and after:** this is what felt right to him, with the bot out 17 times in 24 on Agent (average), 5 on Secret Agent (good) and 19 on Covert (near-perfect). He passed Agent and Secret comfortably, so the bot is a poorer player than he is.

## Result

STREETS is built, from the Registry's door to the helicopter, on all three clearances, and is on the desk (`--bay streets`). Gavin has played it three times and passed it; what he said and what was done are above.

**Looked at in stills:** all six stages dressed, the vans, agents standing, a bystander down, the blood-red edge of being shot, the desk, all four spreads of the folder, the story pages.

**Not seen on screen:** the crowd running, agents following or giving chase, a van going up, the window ambush here, the stun grenade among bystanders. All are tested, none watched. The bench measures views without a full chase, so four agents and several bodies in the widest view may go over the shapes budget.

**Heard by Gavin, not by Claude:** the theme and Hask's six clips: "the radio and theme sounded fine and suited the level" (28 Dec 2026).

**Not made:** steam from a grating, papers that fold (the first two men just stand and then follow), and hotel notepaper for the folder. In the backlog.

**Words Claude wrote, for Gavin to read:** the order, Quill's and Marsh's notes, Hask's radio lines (`Streets.Mission.cs`), the story pages (`StoryBook.ActTwo.cs`).

**To judge by feel:** whether agents are told from commuters at a glance; whether the chase now presses on Agent and Secret; whether Covert's endless pairs are tense or tiresome; whether the quiet first street is long enough.

**After it was passed (R43, 28 Dec 2026):** a hostile review found eleven faults, all fixed: what they were is in [R43](R43_RAID.md), P5. The one that changes play: hurting a third bystander now fails the mission, not only killing one (D-311). The bots get out as often as before (17, 5, 18 in 24).
