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
| **A cover that running breaks, and how hard it is looked at.** | `MissionDef.CoverNoRunning`, `CoverScrutiny`, `DisguiseFault.Running` | scrutiny 2.4: within 6 m; challenged after 3.6 s on Agent, 2.1 s on Secret, 1.1 s on Covert (measured by the third review) |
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

## Third hostile review (25 Dec 2026)

A third fresh session, with bots that walk and hide from the real start, all police live. Its verdict: sound as a base (nothing sticks, nothing falls through, every clearance completes), with four things to do before handing over. Gavin then asked for essentials only, so those four and two small ones were done and the rest is listed below as known.

| # | Finding | What was done |
|---|---|---|
| 1 | The tests failed three runs in five: a build wrote static lists, and two test classes built at once | A build keeps what it finds with itself and publishes once at the end. Test: twenty-four builds at once, all the same |
| 2 | Number 14's curtains, pictures and rug not drawn | Already put right by SAFEHOUSE's fix (scenery under a roof is drawn with its room), merged after the reviewer's copy was taken. Seen in three stills |
| 3 | Crouched in a hide, the HUD said STAND UP in red | A crouch nobody sees is not a fault: the line reads OUT OF SIGHT. Seen by someone, it still says STAND UP. Shared with TRAIN, EMBASSY and BARRACKS; their other wording is unchanged |
| 4 | The bridge steps could be jumped up to an unseen wall | Iron railings 4.4 m high down the open side of each flight and across its foot. Test: a jumping bot from three sides gets no higher than a step |
| 11 | The watcher counted as police for the casualty rule | `ObjectiveDef.Except`: his death is not counted. Test |
| 12 | "Walk away" against "recover the key"; `NOT YET: 1 STILL TO DO` named nothing | The radio line is "Take what he was carrying, then walk away". With one thing left, the door says what it is (every level) |
| 14 | Lanterns floating above their posts | A thin neck joins each, as in BARRACKS, on the street and the far bank |

## Known, not done (for Gavin)

From the third review, with its measurements. These are balance and richness, left for after he has played it.

**Play**

- **Hiding is not yet the play.** Walking straight past a policeman is safe on Agent and Secret even at 1.5 m (his notice peaks at 0.41 and 0.60 against 0.78 to be challenged). Standing still is what gets you caught: at up to 3 m on Agent, 4.5 m on Secret, 5.5 m on Covert as he walks by. Within 6 m of one facing you and standing, you are challenged at 3.6, 2.1 and 1.1 s and shot at 6.2, 3.7 and 1.9 s. So the hides asked for are not needed, and keeping still as he passes is the dangerous thing. Suggested: count closeness only inside his clear cone, in the open, and scaled by how fast the gap is closing.
- **Being spotted is being shot,** with no challenge, though the briefing says the police are doing their job. Suggested: a shout and a few seconds first when your hands are empty (EMBASSY's trespass warning is the pattern).
- **Civilians do not help.** There is no crowd term: standing among them is standing alone. Being near the body does not matter either, though the radio says it does.
- **The door on Covert is a timing lock.** A clear seven seconds to reach it from the east never came in eight minutes; from the west 11% of the time, with waits of up to 104 s; from the fourth ladder's foot 23%. No hide looks at the door. A glance from the watcher gives `YOU WERE FOLLOWED`, and standing in the room ten seconds cures it. Suggested: a hedge against number 14's front at x 128 to 133, and the watcher's west pad moved to (141, 85.6).
- **The courtyards with the key are the golden path:** unseen on every clearance, 87 to 144 s. No policeman enters them. Suggested: a beat past the lane door at (85, 46).
- **No hide on the towpath east of x 68 (90 m) or in the wedge lane,** and a beat walks each. Both middle ladders land in the wedge lane. A careful bot on the towpath was cornered; in the wedge lane it backed off 84 times in 18 minutes and never got through.
- **One hedge is seen down its slot** from the west police post's door (the lane hedge at x 12 to 17): men coming out shot a crouched bot on Secret and Covert. One nook (lane 2, middle) has a beat's turn at its mouth.
- **The roofs:** no bot crossed the second cleanly (the man up there spotted it at 4.7 to 8.1 m). Half of each roof's edges have no parapet, because a face with a ladder is skipped whole. The first roof is unwatched.
- **The south-west quarter is on no beat and no route:** nobody came within 19 to 42 m of its streets in eight minutes.
- **Careful bots, for the record:** lit streets in unseen on Agent (132 s) and Secret (182 s, seen by the watcher on the step), dead on Covert; courtyards unseen on all three; towpath dead on all three; roofs in on Agent only.

**Looks**

- Laundry lines read as beams, courtyard washing as a shelf; the courtyard gate is drawn across two windows; the garage has blast doors; carts have no wheels, the café no chairs, vans read as containers; the nooks are eleven identical pairs of stone fins that no street has; ladders are hard to see; roofs are black with nothing to mark the edge; the watcher's coat reads as military.
- Bare stretches, with what the reviewer counted: the towpath (3 people, no lamp, 90 m); the south road (one man in 160 m); the west lane (nobody); the wedge lane; the square's east half; the courtyards (three or four things in 15 by 21 m); the far bank (no doors, nobody).
- All 44 civilians stand still. The canal is brim-full. The church is a flat-roofed box with a tower. No tram runs.

**Text and tests**

- Quill's note says "six paces" where the rule is six metres, "a doorway nook" for a buttress, and calls the roofs quiet though one has a man on it. The casualty objective shows all three limits, not yours.
- The hide test runs on Agent only and moves its policeman along a straight line; nobody walks the courtyards or the roofs to number 14 in a test; the unfollowed test removes the key and knocks the watcher out by hand.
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
- **The bridges are not ways across.** Each flight of steps is solid and is railed in over head height with a gate across its foot.
- **The west of the town is still a grid.**

## Feedback

### Play-test, 24 Dec 2026 (Gavin played it)

His words:

1. "Viennas/safe house: Some floating objects in rooms liek on the roof or in the 3 door compound in vienna"
2. "Vienna: Maybe we first meet an agent in the church and sit down next to them to get a code word to give to the cotnact, which we say to the contact before they are shot as a subobjective, and the dead drop saying where to meet them is in the 3 room compound? obj1: dead drop, obj2: rendevous with agent, obj3: meet with contact, obj4: safe house. Then secret/cover obj laidatop that. tHIS SHOULD HELP BUILD OUT THE LEVEL A BIT I THINK"
3. "The general addition of doodads and objects worked well, levels feel more vibrant"

| # | Sort | What happened |
|---|---|---|
| 1 | Bug | **Fixed, with a test that fails without it.** Cause: three things. The washing in each courtyard was one long sheet with no line and no posts. The lamp over the middle yard's cellar door was half a metre out from the wall with no bracket. And every shop window's glow, the tavern's, the police posts' blue lamps and five others were ordinary lamps, which draw a ceiling fitting: 26 small panels hung in the air in front of shop fronts. Now: a line from wall to wall in each yard with three sheets on it and gaps to walk through; the yard lamp is on the wall over a cellar door that is now drawn; number 14's door lamp is on its stone case; the glows are bare lights. VIENNA's roofs had nothing floating, by the check and by two stills; "on the roof" is most likely SAFEHOUSE's washing line. |
| 2 | Design change | **Done.** See below. |
| 3 | Praise | Recorded. Nothing to do. |

**The check (item 1).** `tests/SilverSight.Tests/Support/Floating.cs` and `World/FloatingThingsTests.cs`: every box, lamp fitting and thing to pick up must reach a floor, a wall, a ceiling, or something that does. It runs on all six levels and is asserted for VIENNA only; the others' lists are written to the test's output. What it found elsewhere, not gone through by anyone: BARRACKS 7 (the four tree-line strips, two gate leaves, the side key 1.3 m up), PLATFORM 8 (the boat on the water, the derrick light), SAFEHOUSE 18 (washing lines in two flats and on the roof, a music stand, four lamps), EMBASSY 25 (the cloakroom's racks, coats, shelf and hats), TRAIN 147 (wheels, bogies and rails under the floor, which stand on nothing the level has as a floor: mostly not real). Some of these are honest (a boat floats); each wants a look.

**The mission as it now runs (item 2).**

| | Objective | How |
|---|---|---|
| 1 | Collect the dead drop | The gate from the arcade street is now unlocked. The paper is under a stone at the foot of the well in the middle yard. Walking over it takes it. |
| 2 | Sit beside our man in the church | The church is now a room: a door from the square, sixteen pews, an altar, four lanterns, five people. Hask's man is in the sixth pew on the right, second from the aisle. Take the aisle seat beside him (the SIT DOWN prompt), stay 2.5 s, and he gives the word. |
| 3 | Meet the contact at the rail | He is nobody to you until the word is given: walking up to him no longer springs the shot. Without the word the screen says so, once. |
| 3a | Give him the word, and hear his answer | Facing him within 2.4 m with the word on you: GIVE THE WORD. He answers; 2.2 s later the shot. |
| 4 | Reach the safe house | As before. |

The rule on police casualties, the civilians rule, the key and "arrive with nobody following" sit on top as before.

- **The yards changed to carry it.** The door from the middle yard on into the third is now the locked one (lock on the middle yard's side; from the third yard it opens by hand). So without the dead man's key the first two yards are a dead end, and with it the three are still the way through to the lane.
- **Killing the contact or the agent yourself before the word has passed fails the mission**: nobody is left to give or take it. A new field on an objective, `NeedsAlive`.
- **Target time 180 s to 300 s.** A first guess. A bot at a run, police held still after the shot, has the drop at 13 s, the word at 36 s, is at the rail at 55 s and in number 14 at 90 s (written to the test output each run). Nobody has timed it at a walk.

**Engine, all additive:** `SeatDef.Gives/GivesSeconds/GivesMessage` and `LevelBuilder.Seat(SeatDef)`; `AmbushDef.Word/TalkMetres/TalkPrompt/Reply/TalkMessage/NoWordMessage/ShotAfterSeconds`; `ObjectiveDef.NeedsAlive`; `Devices.HandOver`; `GameSim.AmbushPrompt/AmbushSpoken` (the HUD shows the prompt). An ambush with no `Word` behaves as it did.

**Tests added:** nothing hangs in the air (VIENNA held to it); without the word nothing happens at the rail, and the prompt is there only facing him with the word; the seat beside the agent gives the word once after a moment and no other pew does; the agent dead before he has spoken fails the mission; the whole mission from the start pad to number 14 on Agent (police held still after the shot); the shot test now does the errands first, by walking; shooting the contact yourself fails the word. Tests about what comes after the shot take the level without the errands (`ViennaErrands.Without`).

**Seen as stills:** the nave from the door (runner, pews, stained windows, lanterns on chains), the altar with its candles and window, the pews from behind with people in them and the door, the church door from the square, the middle yard with the well, the drop's marker and the washing, the first yard, the street gate, both roofs.

**Not seen, not played:** the SIT DOWN and GIVE THE WORD prompts on screen, the word's line of text, the shot coming after the answer, a walk of the new order from start to finish by a person. The washing line itself is too thin to make out in a still. The agent's and contact's lines are text only: no voice.

**Known, and left:**
- The church is a room the police never enter: no beat goes in. After the shot it is 60 m from the quay, so it is not a free hide from the first lot, but nobody will look there.
- The word is given by the seat, not by the man: if he has run off in a fright the seat still gives it. If he is dead the mission has failed anyway.
- A player who goes to the church first is given the word, and the objective for it is ticked when the drop is collected. The drop cannot be skipped.
- The first yard's street gate is open to everyone now, so the first two yards are a place to stand out of the street. They are still out of bounds: being seen in one after the shot marks you.
- A test helper that walks a planned route (`ViennaErrands.WalkBy`) stuck on a buttress on the quay: the planner's straight leg across a wide piece of street passes through props that a guard steers round. Not a fault in play that anyone has seen; the walk home in the whole-mission test uses fixed points.

### Feedback, 25 Dec 2026: stretched windows

Gavin: "add on a check on all building textures in vienna, some have massive stretched windows".

**What was wrong.** Every wall and box in VIENNA already asked for a storey every 3.6 m. The fault was in the drawing: a box set at an angle is not baked into its room, and was drawn as one unit box stretched to size, so its texture was fitted once to each whole face. The upper floors of the three blocks that stand at an angle (`block.east`, `block.square.east`, `block.south`) each wore one storey's windows across 22 to 46 m of front and 7.4 m of height. The blocks that stand square were always right, which is why only some fronts were wrong. The church's upper walls had the same fault in stone: four blocks of masonry to a wall.

**What was done.**

- `TurnedBoxes` (new, in `SilverSight.Game/Rendering`) and `GearView`: a box set at an angle whose longest edge is more than two repeats of its texture is now tiled at its own metres, as the same box standing square always was. A smaller one keeps one repeat to a face, because windows, doors and crates set at an angle were placed by eye to look that way (the church's lancets are 2 by 6 m slabs and are unchanged).
- The stair head on the second roof wore `tenement` on a 2.2 m hut, a window under a metre across on each side. It is plain stone now.
- Test `HouseFrontTests`: every surface in VIENNA that wears a house front repeats it every 2.5 to 4.5 m both ways, as it is drawn; and the rule for big turned boxes is tested by the mesh it makes.

**Seen in stills**, before and after from the same three places: the alley between the east block and the courtyards (`artifacts/vienna-before-east.png`, `-after-east.png`), the south block from the street (`-before-south`, `-after-south`), the church's side (`-before-church`, `-after-church`). After: two rows of ordinary windows on each upper front; stone in courses.

**This is a shared rule, so other levels changed too.** Boxes set at an angle that are now tiled: JUNGLE 212 of 518 (leaves, vines, dark wood), BARRACKS 62 of 277 (bark, foliage, snow, and furniture in the turned huts: blankets, consoles, joinery, panels, pipes, rifle racks), VIENNA 102 of 163, CAVES 5 (crystal), TRAIN 3. None elsewhere. Looked at one still each of JUNGLE's landing, JUNGLE's track and BARRACKS' start: the canopies are leaves at a leaf's size where each was one stretched tile. The insides of BARRACKS' huts have not been looked at since.

**Other levels' offenders by the same test** (printed, not held): ARCHIVE's three `roof.stack` boxes wear `tenement` at 2.4 m on faces 1.1 and 1.6 m wide. No other level has a house front outside the band. The test finds house fronts by name (`facade`, `tenement`, `skyline`, `housefront`); a level that draws buildings under another name is not looked at.

**Not done.** The upper floors start their rows of windows from the eaves and the ground floor from the pavement, and 7.4 m is not quite two storeys of 3.6, so the string course between ground and first floor is about 0.2 m off on every block, square or turned. Seen from inside a turned block's footprint the underside of its upper floors shows windows; nowhere a player can stand.

### Decisions to log

| Where | Question | Taken | Why |
|---|---|---|---|
| Engine (GearView) | A turned box had its texture fitted once to a face. Tile all of them, or none? | Tile the big ones: longest edge over two repeats (`TurnedBoxes.FitUpToRepeats`) | Tiling all would cut the church's windows and every angled crate and door into pieces; tiling none leaves the blocks stretched |

- **VIENNA's order of work is the drop, the church, the word, the shot, number 14** (Gavin, 24 Dec 2026). The contact is not shot until he has been given the word; the wait after it is 2.2 s, a first guess.
- **The street gate of the courtyards is unlocked and the inner door is the locked one**, so the drop can be reached without the key and the key still buys the way through. The easiest thing to change later: one flag on each door.
- **Killing the agent or the contact before the word has passed fails the mission**, by a new `NeedsAlive` on an objective. Default taken unattended; the other choice was to let the mission go on without the sub-objective.
- **The word and the answer are invented lines** ("the ferry no longer runs on Sundays" / "then I shall walk"), shown as text. Easy to change.
- **A shop window's glow is a bare light.** A lamp that is not bare draws a ceiling fitting, and one drawn at a glow hangs in the air.
- **Things inside a turned room are props, not scenery**, even when only looked at: turned scenery is drawn with the outdoors and does not show inside a roofed room.

## Result