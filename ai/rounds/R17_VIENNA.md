# R17: VIENNA

*Started 24 Dec 2026 · Milestone: M10, mission 3 of twelve (CAMPAIGN 3 ◆, Gavin's own) · Unattended after four staged questions, as one of three base levels built in one sitting · Status: Base level built, waiting for Gavin to play*

## Goal

Mission 3 as a base level: a canal quay and old streets at dusk, a meeting that goes wrong, and a way to the safe house with the police out looking. "Base" means walkable end to end, objectives that complete, people placed, its own theme, tests. Not balanced.

## Settled questions (24 Dec 2026)

| Question | Gavin's answer |
|---|---|
| Layout | A: the quay and the old town |
| Police | "MINIMIZE CASUALTIES. Ideally they search for you vs know where you are so you get chances to evade/knock out etc. Maybe places to hide like low bushes you can duck behind or dark alleys or nooks you can hide in as they go past" |
| Start and the meeting | Holstered silenced pistol; the contact dies; the man across the water cannot be reached |
| Covert's "nobody following" | The door opens when nobody has you in sight or is searching |
| Music | "Vienna tense stealth" |

## What was built

**The level** (`Vienna.cs` and `Vienna.Roofs.cs`, `.Streets.cs`, `.Skyline.cs`, `.Dressing.cs`, `.Landmarks.cs`, `.People.cs`; bay and id `vienna`): 160 by 120 m, 72 rooms, 56 figures.

- **The canal** along the north edge behind a low rail, coming out of a dark arch and going into another. Seven boats. Lamps on the far bank. Two footbridges, each coming down a flight of steps onto the quay; their feet are chained off.
- **The quay**: a café, benches and lamps at its west end where you start and meet; dark east of that.
- **The town**: nine blocks with streets between. Three blocks and the church stand at an angle. Two kinds of house front, so the west and south differ from the north and east.
- **Four ways to number 14**, which is in the south-east corner:
  1. *Lit:* the arcade street south from the quay, the church square, the lane past the door.
  2. *Dark:* along the towpath to the east road, or down the alley and the lanes.
  3. *The courtyards:* three yards behind a row of houses, locked from the street. The dead man's key opens the gate, the alley door and a new door south into the lane, by trying the door itself or its lock. From inside they open by hand.
  4. *The roofs:* a fire ladder up from the alley onto the first block on the east side, down into the wedge lane, up the next block and down into number 14's street. Parapets on the closed edges, chimney stacks and a tank to keep behind. A policeman is sent up onto the second roof.
- **Places to hide that are measured to hide:** eleven nooks between pairs of buttresses (2.3 m deep, 0.9 m wide) and eight hedges standing 0.9 m off a wall with a slot behind. Crouched in any of them, a policeman walking past at 2, 3 or 4.5 m, either way, in the dark, does not notice. Carts and bins hard against walls hide you from one side only. A thing in the open hides nothing.
- **Nobody is against you until the shot.** Then eleven police come out of four posts (rooms beyond the map's edge on the west lane, the south road and twice on the east road, each behind a shut door under a blue lamp) in three lots, at 3, 12 and 25 seconds. Five in the first lot, two of them from the post nearest number 14. There is no alarm to raise.
- **One of the crowd.** After the shot you pass for anyone while you walk with empty hands. What gives you away: **running** (hold Walk), a gun out, crouching where you can be seen, being in a courtyard or on a roof, and **being within about six metres of a policeman for about three seconds** (half that for the inspector and the watcher). The HUD says which.
- **A watcher** in a long coat has been outside number 14 from the start, and is nobody until the shot.
- **Landmarks:** the church (arched windows lit from inside, a west door up two steps, a tower with a belfry and a spire); market stalls on the square's south side; a tram stop on the east road; and one thing in each dark street: a tavern, a laundry's lines, a pump, a garage, a chemist's green lamp, letter boxes under an amber one.

**Mission:** meet the contact; reach the safe house; kill no more than 5, 3 or 0 police. Secret adds: harm no civilians; recover the contact's key. Covert adds: arrive with nobody following.

**Engine rules it needed**

| Rule | Where | Numbers (first guesses) |
|---|---|---|
| **A staged shot.** Come near one figure and another shoots them dead; the shooter is absent until he fires and leaves after; men are called out in turns. Not your kill. If you kill the victim yourself the men still come. | `AmbushDef`, `GameSim.Ambush.cs` | trigger 3.5 m, shooter leaves at 4.5 s |
| **Called out, not alarmed.** Reserves appear and walk their routes, wary, without knowing where you are. Nobody senses the player before the shot. | `Guards.CallOut`, `Guards.Unsuspecting` | waves 3, 4, 5 |
| **A limit on guards killed by you**, by clearance. Knocking out is not killing. | `AvoidRule.GuardDeaths` | 5, 3, 0 |
| **Not followed.** While anyone sees you or is looking, or has within the last twelve seconds, standing at the way out does not end the mission. It cannot be failed, only lost or dealt with. | `AvoidRule.Followed`, `Guards.Hunting`, `Mission.Leave`, `Mission.UnfollowedSeconds` | 12 s |
| **A cover that running breaks, and how hard it is looked at.** | `MissionDef.CoverNoRunning`, `CoverScrutiny`, `DisguiseFault.Running` | scrutiny 2.4: 6 m, 3.3 s |
| **Falling hurts.** A drop is free up to a height and costs for each metre beyond it. A level can opt out. | `GameSim.Fall.cs`, `PlayerTuning.SafeDropMetres`, `FallDamagePerMetre`, `LevelDef.NoFallDamage` | 4.5 m free, 14 a metre: an 11.3 m roof costs 95 |
| **A key in your pocket opens its door** when you try the door, not only its lock. | `Devices.UnlockWithKeyHeld` | |
| **A walled yard is seen from above.** | `RoomDef.SeenFromAbove`, `PortalView` | |
| **A route's crossing point slides until a body fits** beside it in both rooms. | `RoutePlanner.CrossingPoint` | |
| **A fence of any height** on yard ground; **the ground says when it cannot cut a turn.** | `Yard.FenceHeight`, `Yard.Angled` | rail 1.1 m; 10 to 80 degrees |
| **Locked doors have a latch on the side without the lock.** | `Devices.LatchOnThisSide` | |

**Also:** `cobbles`, `facade_town`, `sign_14`, `church_window` and `wood_dark` textures; police and plain-clothes outfits; VIENNA's theme; one radio line voiced; case 3 on the desk; a site photo.

## Done when

- [x] The level builds with no trouble and the checker finds nothing wrong
- [x] Nobody is hostile before the meeting, the watcher included
- [x] Coming up to the contact gets him shot from across the water; it is not your kill; his key and note are on him
- [x] The police come out of posts behind shut doors, in three lots with no alarm, and each walks his beat for eight minutes without sticking
- [x] A sprint by each street route meets the police
- [x] Every ladder's foot is on a beat, a man walks the roof over number 14, and the towpath's east end is watched
- [x] Every nook and hedge hides a crouching man from a policeman walking by either way
- [x] Walking you are one of the crowd; running, or close to a policeman, you are not
- [x] Stepping off a roof all but kills; a level can say falls do no harm
- [x] The key opens the gate itself; the yards let you out south; without the key they are shut
- [x] The police limit is 5, 3 and 0, and a knock-out is not counted
- [x] Inside number 14 ends it; on Covert only once nobody has been after you for twelve seconds
- [x] It is case 3 on the desk
- [ ] Played by anyone

## Measured (a bot, straight down the middle of each route, no hiding)

| Route | Sprinting, Agent | Sprinting, Secret | Sprinting, Covert | Walking, Agent |
|---|---|---|---|---|
| Lit streets | 32 s, seen, 87 health left, in | 33 s, 26 left, at the door | 33 s, 40 left, at the door but followed | 93 s, seen, 33 left, in |
| Towpath and east road | 37 s, seen, 22 left, in | dead at 32 s | dead at 25 s | 97 s, seen, 41 left, in |
| Lanes and the wedge | 74 s, seen, 83 left, in | 78 s, 2 left | dead at 62 s | dead at 98 s |

On Agent a runner still gets in, seen and shot at. That is the easiest clearance doing what it is for; on the other two a run is nearly always fatal. A walk that takes no care is seen on every route. **No bot plays it carefully** (stopping in nooks as a beat passes): that is for a person.

## Second hostile review (24 Dec 2026)

| # | Finding | What was done |
|---|---|---|
| 1 | A sprint beats the level: 30 s, six of ten police never met | Calls at 3, 12 and 25 s, not 7, 40 and 80. Two of the first lot start at the post beside number 14's lane. Running breaks your cover. Table above |
| 2 | One route (towpath, wedge, ladder 3, roof 2) meets nobody | A man stands the towpath's east end and walks it; two walk the wedge lane past the ladders' feet; one walks the roof over number 14 |
| 3 | The courtyards show as a bright lake from the roofs | Two causes. The yards were not drawn from above: they are now (`SeenFromAbove`). And the ground under the sky was the canal's water: it is cobbles |
| 4 | Police materialise in sight | They wait in four posts behind shut doors; no likely standing place has a line to any of them. **Not so for the man on the roof:** he comes out beside its stair head, in view of anyone already up there |
| 5 | A dark square at the foot of every lamp post | The lamp hangs 0.9 m clear of a shorter post. Far-bank lamps the same, and the one for the man with the rifle is beside where he stands |
| 6 | Half the hides do not hide | Nooks deepened and narrowed; hedges stood off walls with a slot behind; carts and bins moved hard against walls; loose bushes in the streets removed. Every nook and hedge is tested both ways at three distances. Quill's note says what is true |
| 7 | Roofs too safe and unfinished; an 11 m drop is free | Falling damage. Parapets on the closed edges, felt, six chimneys and a tank each, a lit skylight, a stair head. A policeman on the second roof. **The first roof is still unwatched from below** |
| 8 | The courtyards lead nowhere useful | A third door, south from the east yard into the lane. The key works on the doors themselves |
| 9 | Police shoot a man standing still among 27 civilians | The crowd cover above. **Not done:** "anyone who saw you at the body knows you". A policeman more than six metres off takes you for anyone, even standing over the body |
| 10 | Lamp posts between the tram rails | Posts at the west kerb; rails and wire moved east; a tram stop with a shelter, a bench and three people |
| 11 | Portholes in doors, the waiter in overalls, vans as cubes, a crate for a boat, a grey block for a fountain, pale monolith buttresses | Panelled doors; a waiter's jacket; vans with a cab, a windscreen and wheels; boats on the water on both sides; water in the fountain; buttresses in stone |
| 12 | "Not followed" cured by standing in the room | Twelve seconds unseen and unsought before the room counts |
| 13 | The canal ends against house fronts, level with the quay | Arches at both ends. **Still brim-full** |
| First review's 6, 7, 8, 9 | Courtyard wall like a retaining wall; bridges into house fronts; church like a hall; number 14 a room of boxes | The yards are the backs of houses with upper floors on four sides, back doors, letter boxes, washing and two people. Footbridges that land on the quay by steps. A church with arched windows, steps and a belfry. Number 14 papered, with a parquet floor, curtains, a rug, pictures and a bookcase, and a stone case round its door |
| Bare stretches | Middle and east quay, wedge lane, square | Bollards along the rail, a fisherman, a couple, things in the wedge lane and a man; three more lamps and four stalls in the square |
| Layout | West of x = 100 is still boxes on a grid | **Not changed.** A second house front and a landmark in each dark street tell the streets apart; the blocks stand where they stood |

## Not seen, not played, not heard

**Seen as stills (this pass):** listed in the commit's report: every street, both bridges, the three yards, both roofs, the square from its corners, the church, the tram stop, number 14 outside and in, and high views.

**Not seen:** the shot, the man across the water, police coming out of a post or walking, anyone in a nook as a beat goes by, a fall, the HUD's ONE OF THE CROWD line.

**Not played by anyone.** In particular: whether six metres and three seconds is tense or maddening in streets six to nine metres wide; whether holding Walk for two minutes is a pleasure; whether the watcher can be passed on Covert.

**Not heard:** the theme, either half.

**Short of what was asked or agreed:**
- **You are not known for having been at the body** (review item 9).
- **The first roof has nobody looking at it.**
- **The roofs are two blocks, not a run of them:** you come down to cross one lane between them.
- **The canal is brim-full**, and its bridges are not ways across.
- **The man across the water does not tip his hat.**
- **Civilians cower; they do not run.** The crowd stands still.
- **Police are soldiers in a grey tunic and cap.**
- **No tram runs.** There are rails, a wire and a stop.
- **The lower steps of each bridge's flight can be walked through:** only the upper part is solid.
- **The west of the town is still a grid.**

## Feedback

## Result