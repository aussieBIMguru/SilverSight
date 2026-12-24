# R16: TRAIN

*Started 23 Dec 2026 · Milestone: M10, the second mission of the twelve (CAMPAIGN 2) · Unattended after eight staged questions ("Ask queries to iron out brief of train w recommendation first, then you go unattended on all this scope") · Status: Play-test*

## Goal

Mission 2 as a real level: a sleeper train at night, carrying the dossier west, with soldiers aboard at both ends asking for you by your berth. Built on Gavin's pick of option A from `ai/proposals/NEXT_LEVELS_OPTIONS.md` ("I like proposal A for train, but it does seem slightly short potentially, maybe extra carriages").

## Settled questions (23 Dec 2026)

| Question | Gavin's answer |
|---|---|
| How long? | **Fourteen carriages** (not the recommended twelve) |
| Does it really move? | It stands still and the land scrolls past |
| Ways along besides the corridor | Roof and footboard |
| How do you leave? | Either: the engine, or a jump |
| Uncoupling the rear | The rear drops away for good |
| Harming passengers | **His own rule:** "Minimize civilian casualties, so you get up to 5, 3 and then 0 on the three difficulties. Only if you kill them, enemy crossfire is what it is" |
| The Kettle | **Refills at any tap** (not the recommended three fills) |
| Starting loadout | Silenced pistol, knife, the Kettle |
| Music (said while building) | "train gets its own music theme... mid paced, DnB, somewhat upbeat, increases when you're under fire" |

## What was built

**The level** (`Train.cs`, `Train.People.cs`; bay and id `train`): 213 rooms. Engine at the west end.

| # | Carriage | What is in it |
|---|---|---|
| 1 | Engine | The cab: driver, fireman. **One way off** |
| 2 | Tender | Coal either side of a way through |
| 3 | Flat wagon | Crates that burst, a sentry, and a side step: **the other way off** |
| 4 | Mail van | Cage, sacks, a soldier. Its rear door is locked: the steward's key |
| 5 | Baggage car | Trunks that burst; the dead drop (shotgun, grenades); the one vest |
| 6 | Dining car | Four bays a side with tables, the galley and a tap, the steward and his key, two officers with the passenger list |
| 7 | Saloon | Three bays a side, a bar with a tap, a soldier |
| 8 | Sleeper 1 | Corridor and four berths; a soldier checking it; a communication cord |
| 9 | Sleeper 2 | **Start:** your berth, the third. A family next door |
| 10 | Sleeper 3 | Corridor and four berths |
| 11, 12 | Day coaches | Five bays a side; passengers in the seats; two soldiers searching forward; one on the roofs |
| 13 | Troop coach | Theirs: an officer and three men, and three more if the alarm goes |
| 14 | Guard's van | The guard at his desk, and the telegram |

- **Three ways along:** inside; over the roofs (a ladder at both ends of every covered carriage, a plank from roof to roof); and a footboard along the south side of carriages 8 to 12.
- **The release** is on the gangway behind the second day coach. Pulled, the troop coach and the guard's van are gone, with everyone in them. So the telegram has to be fetched first, past or over the troop coach.
- **Windows** beside every bay and in every berth and corridor: the snow, telegraph poles and firs go by at 24 m/s.
- **Mission:** keep the dossier; uncouple the rear; (Secret) find who sold your route; minimise civilian casualties (5, 3, 0); leave the train.

**Engine rules it needed**

| Rule | Where | Numbers (first guesses) |
|---|---|---|
| **Rooms left behind.** A room can be marked gone: bodies stop at it, rays leave the level there, it is not drawn, and anyone in it is taken away. | `LevelState.RoomGone`; collider, ray walk, portal view, scenery | |
| **Coupling.** A device that, worked once, marks the rooms it is linked to as gone. | `DeviceKind.Coupling` | `CouplingSeconds 2` |
| **Steam.** The Gadget button empties the kettle: the room you are in and those open to it within reach fill with steam; nobody sees into, out of or through it; it is drawn as close pale fog. | `GameSim.Train.cs`, `LevelState.Steam`, `Guards.Sense`, `LevelView` | `SteamSeconds 25`, `SteamMetres 11`, `KettleNoiseMetres 6` |
| **Taps** fill the kettle: one fill at a time. | `DeviceKind.Tap`, `ItemKind.Kettle` | `TapSeconds 1.2` |
| **A limit on civilians killed by you**, by difficulty. A guard's bullet is not counted. | `AvoidRule.CivilianDeaths`, `ObjectiveDef.Allowed`, `MissionStats.CiviliansKilled` | 5, 3, 0 |
| **Passing land.** Scenery flagged as passing slides along X and comes round again; the ground plane slides with it. Nothing in the sim knows. | `PassingDef`, `PropDef.Passing`, `GearView`, `SkyView` | `LandSpeed 24` |
| **Windows.** A fenced opening with a capped head onto a sliver of open air. | `Link(head:)`, `Train.Window` | sill 1.0, head 1.9, width 1.7 |
| **Sitting.** A seated pose; civilians placed on a seat stay seated and go back to it after a fright. | `Poses.SitPose`, `LevelBuilder.Seated` | |

**Also:** TRAIN's own theme (140 a minute, two-step with the rails' double click, rolling bass, electric piano, the motif on a plucked line; under fire it fills out with ghost snares, a growling bass, guitar and brass); a `carriage_panel` wall, a `window_pane`, and travelling clothes with no coat skirts; one radio line voiced; case 2 on the desk.

## Done when

- [x] The level builds with no trouble and the checker finds nothing wrong
- [x] The corridor, the roofs and the footboard each join up end to end
- [x] A bot walks from the berth to the release, pulls it, and the rear is gone for good
- [x] Steam hides you from a man looking straight at you, clears, and a tap fills the kettle again
- [x] The casualty limit is 5, 3 and 0, and a guard's bullet is not counted
- [x] Every man on a route walks it; nobody finds a player shut in their berth for a minute
- [x] It is case 2 on the desk
- [x] Played by Gavin (24 Dec 2026): notes below

## Progress log

**23 to 24 Dec 2026, one sitting, after BARRACKS' second batch of notes.**

- The first build was 2.8 m wide inside with benches. A frozen soldier or a standing passenger in a metre of aisle was a wall.
- **Gavin, watching the stills:** "cars with people should be a bit wider maybe with seating and people in the seats either side, some of your screenshots show people standing in boxes". Now 3.8 m inside, bays of double seats each side of a 1.2 m aisle, passengers sat in them.
- **"there arent any windows in those carriages next to the seats"**: added, onto the passing land.
- **"that guy sittings knees go through his coat"**: seated passengers wear travelling clothes with no skirts; the long coat is for people on their feet.
- **"can internal panelling be neater less timbery and aligned panels to windows, seating etc."**: everything inside is set out on one panel width, 0.85 m. A carriage and its gangway are 25 panels, a window two, bays four apart, a berth and its wall five, and the wall's pattern repeats every three. The wall is a wooden dado to sill height and cream panels above.
- An overlap rule caught the first gangways: two openings may not share a stretch of one edge, so a gangway is two rooms, doors north and ladders south.
- **24 Dec 2026, Gavin's second play** (branch `pt-train`): the clipping and the "made" rule. See Feedback rows 11 to 14.

## Not seen, not played, not heard

**Seen as stills:** your berth at the start, a sleeper's corridor with its windows, a roof with the land going by, a day coach with its bays, a seated passenger by a window, the footboard, a gangway door, the dining car from the galley.

**Not seen:** the land actually moving (stills only), steam, the rear dropping away, the saloon, mail van, baggage car, troop coach, guard's van, tender, flat wagon, cab, a ladder being climbed, the dossier pages.

**Not played by anyone:** all of it. In particular whether a corridor fight is a queue, whether the roof is too easy, whether 14 soldiers is right for fourteen carriages, and whether the telegram is worth the trip past the troop coach.

**Not heard:** the theme, calm or under fire; the kettle (it has a message and no sound of its own yet).

**Short of what was asked or agreed:**
- **You cannot fall off.** A roof's edge stops you. "Falling off kills you" was in the option text; it needs a floor that isn't there to fall to.
- **The rear vanishes, it does not recede.** One step it is there, the next it is not.
- **No sway, and no sound of wheels** beyond the hum every carriage has and the clicks in the theme.
- **The jump is a step you stand on,** not a jump at a passing water tower.
- **No hidden bug to find,** which CAMPAIGN lists for this mission.
- **The passengers' count is not shown** while you play: the objective fails when you pass the limit.
- **Guards cannot sit.** The officers stand over their table.

## Feedback

**Gavin's first play, 24 Dec 2026.** "the music was OK."

| # | What Gavin said | What was done |
|---|---|---|
| 1 | "the kettle i could not figure out... not an item to use, it feels like that's where it's meant to be" | The kettle is carried like a weapon: pick it by number, pull the trigger. It shows in the hand and its count is 1 or 0. The Gadget button still works. A kettle in the hand is not a weapon to anyone watching |
| 2 | "The roof felt a bit too easy, like there's one guard up there and no penalty"; "any means to disincentivise just running over full rooftops"; "how do guards avoid the gantry" | Four guards up there. Two signal gantries on the line: one goes over about every nine seconds, a warning comes a second and a half ahead, and it does 40 to anyone standing. The roof guards go down on a knee for each. Running on a roof is heard in the carriage beneath; creeping is not. With the passenger rule (7), a roof is also somewhere you have no business |
| 3 | "The carriage at the end was an odd finish... two people at the end then you're finished? Maybe you emergency brake"; "half open/closed, felt a bit broken" | The cab is a closed room with a doorway from the tender, a firebox and a window. A brake by its side door: pull it, the train slows to a stop in seven seconds, the side door unlocks, and the mission ends when you step down onto the snow. The flat wagon's step is gone |
| 4 | "slivers of carriage interior through gaps when looking down from the roof"; "you can still see gaps" | Roofs are as wide as the carriage outside; bellows roof and sides close the gap between carriages, leaving a hatch where the ladders come up |
| 5 | "The rear vanishing instantly looked odd, it should slowly move away" | It stays drawn and falls back along the line, slowly then at the land's speed, until the dark has it. The release is now inside the day coach by its rear door, so the door opens onto the night |
| 6 | "When people put hands up in chairs their legs sink back into it. When you knock them out they fall into the chairs" | A seated person cowers in the seat (bent forward, hands on head). Knocked out or killed, they go forward onto clear floor first |
| 7 | "the last carriage with the dude on a timber chair and timber table is a bit weird" | The guard's van is panelled and fitted as an office: built-in desk under a lookout window with a lamp, padded seat, pigeonholes, handbrake column, stove and flue, parcels and sacks |
| 8 | "maybe some carriages have guards who are sitting but stand and face and gun at you" | Soldiers can sit. Seven do: three in the troop coach, one in each day coach, the saloon and the dining car. They see and hear as usual and are on their feet the moment anything troubles them |
| 9 | "gun holstered you're just a civilian, and you can take a seat... prompt button to have you sit down when facing free seats" | With nothing in your hands (or the kettle) you pass for a passenger, by the uniform rule from BARRACKS: a soldier only wonders if you are within 2.5 m for 8 s, crouching, armed, or somewhere no passenger goes (vans, troop coach, engine, wagons, roofs, footboard). Facing a free seat, Use sits you down; sat, nobody looks twice however near. It ends for good when the alarm rings |
| 10 | "a smoked out carriage lets you walk through and past even standing guards unseen?" | Yes: nobody sees into, out of or through steam, at any distance. Left as it is; a "not within arm's reach" rule would make it useless in a 1.2 m aisle |

Not seen after this batch: the kettle in the hand, a gantry going over, a guard ducking, the brake stopping the land, the rear falling away, a seated cower, a soldier standing up, the view from a seat, the HUD's PASSENGER line. All are tested in the sim; none has been watched. Balance is a guess: 21 soldiers aboard now, against an easier way through.

**Gavin's second play, 24 Dec 2026.** His words: "Passengers on train still clip things, sleeping ones heads stick out into corridor walls. If not already the case secret and upward should fail if you get 'made' before decoupling the guard car i think, unless by someone on the roof. That or theres intercom systems guards can use like alarnms to warn the other cars for failure?"

| # | What Gavin said | Kind | What was found and done |
|---|---|---|---|
| 11 | "Passengers on train still clip things" | Bug | Three causes, all found by a new test that holds every drawn part of everyone sat or lying on the train clear of walls, seats, backs, tables and bunks, at rest, frightened and knocked out (`TrainBodyTests`; it listed several hundred faults before the fixes). (a) The seated cower had its lean the wrong way round: a torso leans forward on a negative pitch, and the pose had it positive, so everyone frightened in a seat threw themselves back through the seat's back. Seen in a still before and after. (b) Its elbows were held out sideways, through the wall beside a window seat. They are forward now. (c) Someone knocked out or killed in a seat was slid forward and laid flat on their back, and between two seats a body's length does not fit: they lay through the seat behind. They now slump where they sit, forearms on knees (new pose `sit_slump`). The same for a soldier struck in his seat; one who is shot is no longer stood up first and then dropped |
| 12 | "sleeping ones heads stick out into corridor walls" | Bug | A body lying down lies behind where its feet were. The sleepers faced the window, so head and shoulders lay through the corridor partition. They face the corridor now: head to the window, the whole of them on the bunk. The asleep pose was the fall's end pose, arms flung wider than a bunk; it has its own now, arms in, hands on the stomach. Frightened or knocked out in bed, they stay lying as they were (they used to kneel up in the bunk) |
| 13 | "secret and upward should fail if you get 'made' before decoupling the guard car... unless by someone on the roof" | Design change | It was not the case: being made cost nothing but the alarm. Now, on Secret Agent and Covert Agent, there is an objective "Don't be made inside the train before the rear is dropped". The moment any soldier inside the train sees you for what you are, it fails and the mission can no longer be completed. A man standing on a roof or a plank when he sees you does not break it; if he comes down and others find you, they do. It lifts when the rear is uncoupled. On Agent there is no such rule |
| 14 | "That or theres intercom systems guards can use like alarms to warn the other cars" | Design change, not taken | The alternative. Not built: the direct rule was the default asked for. If the direct rule plays as too harsh, this is the softer version: a man who makes you has to reach one of the three alarm buttons already aboard (dining car, first sleeper, first day coach) before it counts, which gives you the seconds to stop him |

**Decisions to log** (for DECISIONS; not numbered here):

- TRAIN, Secret Agent and up: made inside the train before the rear is dropped fails the mission; a roof man's sighting does not count; lifts at the uncoupling. New `AvoidRule.Made` with `ObjectiveDef.ExceptRooms`. Gavin's ask of 24 Dec 2026; the intercom variant is the alternative if it is too harsh. A first guess, not played.
- Anyone struck where they sit or lie stays there (slumped in the seat, or lying as they lay), in every level, in place of being slid off the seat and laid flat. `FigureState.DownClip`. Supersedes the "goes forward onto clear floor" of row 6.
- "Made" is a guard's certainty (`HasSpotted`), the same moment the cover is blown. A trespass warning, a searcher's doubt and a raised alarm that nobody's eyes caused are not it.

Seen in stills after this batch: a frightened passenger in a day-coach window seat, before (head back through the seat) and after (bent forward, hands by the head, clear of wall and seat back); a knocked-out passenger slumped in the same seat; a sleeper on her bunk, head to the window, hands on her stomach; the same berth's doorway from the corridor with nothing through the wall; the passenger at rest. Not seen: a soldier slumped in his seat, a sleeper knocked out, the new objective's line in the dossier (it is past page 1, and no launch argument turns the page) or on the HUD, the failure message in play. The rule has never been played: whether it is fair with four searchers checking faces is a guess.

Noticed and left alone, outside TRAIN: the kneeling poses used elsewhere (`cower`, `held`) have the same positive pitch on torso and head that the seated cower had, so they lean and look back, not forward, though their comments say "head bowed". Nobody has complained of them; they want a look.
## First hostile review (24 Dec 2026)

A fresh session that had not built the level took 88 stills and ran bots against it. Its findings, and what was done. "Broken" items each have a test that fails without the fix.

| # | Finding | What was done |
|---|---|---|
| 1 | **Stranded on the snow.** Brake first, step out, and the cab is 1.2 m above you with no way back and the rear still coupled | The brake still stops the train, but the side door stays locked until nothing else is left to do aboard, and says how much is ("THE DOOR STAYS SHUT: 1 STILL TO DO"). Three steps go down from the door to the snow, and a body can walk back up them. The "NOT YET" count at an exit no longer counts the exit itself |
| 2 | **Roof guards never left their first roof** | The cause was in the collider, not the level: the walls of a gangway a storey below (reached through the ladder hatch) were counted as walls at roof height, and stopped a man 0.2 m short of the plank. A room under open sky now has walls only as high as it says, for anyone a body's height above its floor. All four walk their whole beats |
| 3 | **A soldier in a 1.1 m corridor was a wall, and killed you** | Sleeper corridors are 1.4 m (the berths gave 0.3 m: `CorridorZ` −0.5, `BerthZ` −0.2; the panel grid runs along the train and is untouched). Men in a corridor keep to the window side. A guard who takes you for a passenger, or for one of his own in a uniform, gives way: you brush past him |
| 4 | **Running as a passenger got you investigated** | Under a cover that holds, in a room where you may be, your footsteps are nobody's business. Done in the cover rule, so BARRACKS' uniform and any guest cover get it too. A seated soldier no longer stands just because he can see a passenger; doubt gets him up |
| 5, 8, 9, 10 | **The cab was a doll's house from the snow; every carriage showed its inside from the north; the train floated; no windows from outside; the locomotive was a box** | Every carriage has a painted skin down both sides with its windows left open in it, the van a rear, the cab its own outside and a roof. Underframes, two bogies and eight wheels a carriage, rails and a bed of ballast. The locomotive has a smokebox, chimney, dome, running plates, six driving wheels with rods, a buffer beam and a headlamp. From the footboard every window is now a real window, both ways: a man out there can be seen from the seats |
| 6 | **Uncoupling after braking made the rear vanish** | What is left behind is drawn from the moment it is let go, at any distance including none |
| 7 | **The dining car's seated soldier stood up into a table** | A seated man gets up onto the nearest clear floor (forward, or out to the aisle), and his post is in the aisle beside his bay |
| 11 | Snow banks read as dark tarpaulins | Removed |
| 12 | Passengers and crew in orange overalls and hard hats | Travelling clothes for every passenger; dark coats on the footplate |
| 13 | Wrong textures: a console for a galley, packing crates for tables and bar, ship's doors on berths and the van's desk, rust for coal, concrete vans | Joinery for tables, bar, galley and desk; panelled berth doors; a coal texture; boarded vans; a carriage livery outside; a pigeonhole rack that is one |
| 14 | Sleepers nearly black | Berth ambient doubled and a warmer, wider lamp in each |
| 15 | Gangways read as concrete alleys | Dark plate all round and a hood over the half with the doors |
| 16 | Roofs bare | Five vents a roof, low and solid, off the guards' line, and a clerestory strip |
| 17 | The telegram did nothing | Secret's "find who sold your route" now needs both the officers' list and the telegram. The telegram is behind the release: drop the rear first and that objective fails, which the dossier now says |
| 18 | The list lay on the floor; pickups said "ITEM" | The list is on the officers' table; a paper is named when taken ("TAKEN: LIST") |
| 21 | Nobody reacted to the uncoupling or the brake | Both make a noise that carries 18 m |
| 26, 27 | The steward's key lay in the aisle; the fireman stood in the doorway | The key is at the end of his counter (not on him: taking it would mean striking a man who has done nothing); the fireman is at the firebox |
| Sparse | "No carriage has curtains, luggage racks or table lamps" | Cloths and lamps on the dining tables, a hatch and an urn at the galley; bottles, stools and flap tables in the saloon; upper bunks, pillows, blankets, a ladder, a case and a hook in every berth; luggage racks with cases in the day coaches and kit bags in the troop coach; a sorting table, pigeonholes and more sacks in the mail van; a second tier of cases and a shelf in the baggage car; a cage and more parcels in the guard's van; a firebox glow, gauges and pipes in the cab; a heap on the tender; a tarpaulin on the flat wagon. Passengers: 36 where there were 15 |
| Text | "Has been stopped" while moving; the cover sold as safe everywhere | "It was stopped at the last halt". Hask's note says where the cover ends, and that the mail van is locked and where the key is |

**Left as they are, on purpose or for want of a cheap right answer:**

- **19.** "DONE: KEEP THE DOSSIER" in the first second: you wake with it under your pillow.
- **20.** Starting with the pistol drawn was already fixed in the main tree: a mission with a passenger cover starts with hands empty.
- **22.** A man crouching on the roof is safe from the gantries and unheard below. That is the price of the roof, paid in speed. Whether it is enough is for play.
- **23.** The footboard is no longer unseen (the windows are real), but nobody patrols it.
- **24.** Berth to release is short at a run. Fetching the telegram first makes Secret and Covert longer; Agent is as short as it was.
- **25.** Passing the dining officers: they give way under the cover; without it they are in your way, as they should be.
- **No curtains,** no barman (the bar is against the wall), no window glass that breaks, and the outside is unlit: at night the skin, the wheels and the locomotive are shapes.
- **The engine has no light of its own** beyond a lamp-coloured box.

**Tests the review said claimed too much:** the brake test now ends the mission; roof guards are tested to both ends of their beats; the seated-soldier test covers all seven; the corridor and the run past a seated man are walked by a bot with the men live. Still thin: no test climbs a ladder, and none plays the mission from berth to snow in one run.
## Second hostile review (24 Dec 2026)

A second reviewer checked the first review's fixes (they held) and found four new broken things. Gavin then asked for essentials only, so the broken items are fixed and the rest is listed for him.

**Fixed, each with a test that fails without it**

| # | Finding | What was done |
|---|---|---|
| B1 | The first sleeper's forward door would not open: an alarm button sat on the door's leaf and took every press | A button with nothing to do (an alarm button while no alarm rings) no longer takes the Use press from a door, in every level. The button moved to the side wall. A test over every built level: no button on a door |
| B2 | From the gangway behind the second day coach, Use worked the release through the door's glass and dropped the rear with you on it | A device is worked only from its own room or one open to it within three rooms: not through a fence, a wall, or a shut door. A coupling refuses ("COME ABOARD FIRST") while you stand in anything it drops |
| B3 | The men in the dropped coaches went on thinking; an alarm brought reserves out in rooms that had gone, and they shot unseen | Every guard aboard what is dropped is out of play for good (`Guards.CarryAway`): no sensing, walking, firing, or answering an alarm. Those who could be seen are still drawn riding away in it |
| B4 | The tender's way through was plugged by a box added as "scenery" | The filler moved onto the coal's end. A test over every built level floods each room with a body's width and fails on any plugged way, scenery included. BARRACKS and VIENNA show a few places under it that nobody has judged yet: they are listed in the test's output, not failed (TODO) |
| | No test played the mission through | A bot walks berth to snow on each clearance by the inside, and once over the roofs, with every door, paper, key, lever, brake and step used. The soldiers are in their places but take no notice of the bot: it proves the way, not that it can be survived |

**Also done, because it was working and tested before the scope was cut**

- **The cover has a cost (W1).** The four men searching the train (`GuardDef.ChecksFaces`: two from the rear, one in the first sleeper, one in the saloon) look hard at any passenger on their feet within 6 m, and know them in about 2.4 s at Secret's pace (less if running, by the clearance's own notice scale otherwise). Sat down, or behind a shut berth door, you are left alone. Men off duty in their seats do not care. Measured by test on Agent: on your feet beside the day coach searcher's beat you are known; in a seat he passes within 2.5 m twice in 90 s and never challenges; a runner from the berth through two sleepers and a day coach is known by a searcher. This is a guard's own rule, beside the mission's cover options.
- **They come to your sleeper (W6):** the rear searcher's beat now runs through your corridor; a test has him there inside the first minute, and a shut berth door is enough.
- **The release and the brake are heard (W2):** the soldier sat 2 m from the lever gets up.
- **The telegram (W3):** on Secret and Covert the first pull with it still in the van only warns; the second drops it.
- **Small things:** the key says which key ("TAKEN: STEWARD KEY"); the radio line after the brake no longer says "off you get" while the door is shut; a crouched man is not warned about gantries; the dropped rear rolls back 7 m when uncoupled at a stand; three roof ventilators a roof, 1.15 m high, in place of five that hid nobody; a third lamp in every carriage and corridor; plank floors and boarded walls in the vans, iron plate in the cab; the telegram and the list lie on papers on a desk and a table; a red brake handle; four more soldiers in the troop coach, twelve more passengers, four of them asleep on bunks, an attendant, a man at the bar; par 360 s.

**Known, not done** (the reviewer's findings, with its measurements)

- **The cover on the forward half.** Past the dining car you are trespassing and every soldier knows it; the reviewer's Agent bot still ran the baggage car, mail van and flat wagon untouched ("each soldier spotted it and none hit it") and finished in 102 s. The searchers now cost a runner the passenger half; nothing new stops a sprint through the vans. Not re-measured.
- **The roof (W4).** A croucher is seen at 8 to 10 m and spotted in about 4 s on a patrolled roof; four lone men up there fall to a silenced pistol and are never found; the saloon's roof is a 31 m stretch nobody watches. The footboard (W5) is slower than the aisle and no safer. Whether the new ventilators hide a crouching man from along the roof was not measured.
- **W7, W8:** an Agent can run through the troop coach past its men for the telegram and lose 32 health; a roof guard firing down at the ladder killed a soldier inside the troop coach once.
- **Looks (U-list):** the cab door's leaf was missing in one of the reviewer's four stills from the snow and present in both of mine (cause not found); the locomotive from the front is a square block; the head lamp glows and casts no light, the tail lamp now glows red and casts none; no firebox glow spills; the dining soldier still steps sideways when he stands (he is in an aisle seat now, so less far); the papers are still drawn as the blue pick-up marker over their sheets; coach floors are kitchen tiles and end doors riveted steel; the driver and fireman are two alike.
- **Carriage table, not done:** regulator, reverser and tip-up seats in the cab; handrails and a lamp on the tender; drums and chains on the flat wagon; hanging bags and a stool in the mail van; tiered cases in the baggage car; plates, glasses and curtains in the dining car and saloon; coats on the piers; olive seats and a ration crate in the troop coach; a trolley and scuttle in the van; a tree line and telegraph wires going by; buffers; destination boards; boiler bands.
- **Tests that still claim more than they prove:** "ThreeWaysAlong" plans four carriages and counts ladders; "FromOutside_NothingOfTheInsideShows" asserts prop ids; the brake tests start in the cab. The new bot tests cover what those miss, with blind guards.
## Result
