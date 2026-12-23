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
## Result
