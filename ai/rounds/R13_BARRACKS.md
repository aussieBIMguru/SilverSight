# R13: BARRACKS

*Started 23 Dec 2026 · Milestone: M8, the first mission of the twelve (CAMPAIGN 1 ◆) · Unattended after eight staged questions ("stage queries with recommendation first, as many as needed, then unattended build") · Status: Play-test*

## Goal

Mission 1 as a real level: a camp in the snow at night. In quietly, a disguise, the dossier, out by the gate or the wire. Built on Gavin's pick of option A from `ai/proposals/BARRACKS_OPTIONS.md`, with his notes: "make sure it doesn't feel too orthogonal and cramped", open space, "patrols outside that can't see you at a distance", "spotlights along pathways, less between buildings but darker", and a "militaristic theme but with the driving guitar/beat/drums".

## Settled questions (23 Dec 2026)

| Question | Gavin's answer |
|---|---|
| Does the safe always raise the alarm? | **Only if you miss the wire**, on every clearance (not the recommended option) |
| Where does the uniform come from? | Stolen from the wash house |
| The commandant | Asleep next door |
| Starting loadout | Silenced pistol and knife; no armour |
| Scale and start | Wide and spread out, start at the tree line |
| Sight at night outdoors | About 15 m in the dark, full range in light |
| One-word level names | Code only: id, bay and files. Screens keep longer titles |
| Next maps to draft | Both Night Train and Vienna |

Taken as defaults without asking (D-135): two-floor headquarters; one vest, in the duty room, none on Covert; lorries are cover and fuel, not vehicles; both ways out count.

## What was built

**The level** (`Barracks.cs`, `Barracks.People.cs`; bay and id `barracks`): 150 by 120 m of snow with the camp's wire 100 by 76 m inside it. 113 rooms.

- **Start** in the trees at the south-west, about 30 m of open snow from the cut in the wire, with firs to stand behind and the first dead drop (spare magazines) just outside the cut.
- **Inside the wire:** a motor pool (two lorries, fuel drums, the second dead drop: a rifle and grenades), a wash house (the uniform, the side-door key, one man at the trough), three sleeping huts, a mess, a radio hut (the clerk, the code book's terminal), a generator shed (the breaker for the three spotlights), a gatehouse, two watchtowers, and the headquarters.
- **The headquarters** is on two floors. Below: hall, duty room (the duty officer with the office card, the vest, an alarm box), a strong room (the safe's alarm box), corridor, back room with the locked side door, stair. Above: corridor, the commandant's office with the safe behind his books, and his bedroom, where he sleeps beside the unfinished letter.
- **Light:** twelve lamps along the road from the gate to the headquarters and round the parade ground to the mess and huts; nothing behind the buildings. Three spotlights sweep the cut, the north yard and the parade ground.
- **People:** ten sentries and officers out of doors on routes, two at the gate; soldiers in the motor pool, wash house, mess and headquarters; a cook and a clerk; the commandant and two soldiers asleep; six reinforcements who are nowhere until the alarm, then come out of two huts.
- **Mission:** get a uniform; take the dossier; (Secret) copy the code book, put out the three spotlights; (Covert) no alarm before the safe; get out beyond the wire by any side.

**Engine rules it needed**

| Rule | Where | Numbers (all first guesses) |
|---|---|---|
| **Disguise.** In a uniform a guard's notice only builds when you crouch, run, have a gun up, are somewhere soldiers may not go, or stand too close. Otherwise it drains. One man seeing through it is one man. The alarm ends it for good. | `Guards.Disguise.cs`, `Guards.Sense.cs` | `DisguiseCloseMetres 2.5`, `DisguiseCloseSeconds 8`, `DisguiseOddTimeScale 1.6`, `DisguiseOfficerScale 0.5`, `DisguiseCalmScale 2` |
| **Night sight outdoors.** Under open sky, full dark halves a guard's range (to 15 m) instead of quartering it. | `Guards.Sense.cs` | `OutdoorDarkScale 0.5` |
| **Sleepers.** A guard set asleep lies still and senses nothing. A shot within half its carrying distance, a blow or the alarm wakes him. | `Guards.Disguise.cs` | |
| **A wired safe.** A safe can name a breaker box; opened while that box has power, it raises the alarm. | `Devices.Screens.cs` | |
| **Fences.** An opening can be fenced: seen, shot and heard through, never walked through. Each room draws its side. | `PortalDef.Fence`; collider, route planner, lock check, mesh builder | |
| **Dead drops and the uniform** as things to pick up. | `ItemKind.Weapon`, `ItemKind.Uniform` | |
| **The yard.** Give it land and the blocks and fences on it; it writes the open-sky rooms and joins them. | `World/Yard.cs` | |
| Restricted rooms, per mission; rails of any height and texture; a guard's outfit by name. | `MissionDef.Restricted`, `RoomDef.RailHeight/RailTexture`, `LevelBuilder.Guard` | |

**Also:** eight textures (snow, trodden path, wire fence, tree line, timber wall, lit window, fur cap, greatcoat); five outfits (sentry, officer in a coat, soldier in grey, commandant, clerk); a HUD line "IN UNIFORM" with a bar that fills as a guard starts to wonder; a march version of the mission theme for military places (field-drum cadence, kettledrums, horns, over the same guitar and bass; brass on the pushes and the broken beat when the alarm is up); two radio lines voiced; the desk opens on case 1.

## Done when

- [x] The level builds with no trouble and the checker finds nothing wrong
- [x] Every room can be reached; a bot walks from the trees through the cut to the uniform, across the camp and up to the upper floor
- [x] Every man on a route walks it; nobody notices a man standing in the trees
- [x] Disguise, sleepers, the wired safe, fences, dead drops and the yard each have tests
- [x] It is case 1 on the desk and starts from there
- [ ] Played by anyone

## Progress log

**23 Dec 2026, one sitting.** Checked `ai/` first: nothing from another session.

- The level built clean first time, which made me distrust it; the bot walk and the patrol soak were added to prove the joins.
- **The wire first blocked sight and bullets.** A rail lets a ray out of the level, and a ray that has left sees nothing, so a sentry inside could not see a man outside and the spotlight on the cut could not catch him. Fences are now openings between two pieces of ground with a fence across them. A test that looked through the wire found it.
- First stills were black: moonlight was the rig's. Raised to (0.14, 0.16, 0.2), still under the guards' dark line, and the ground's light cell went from 4 m to 2 m so a lamp's pool has an edge.
- Standing too close was first a multiple of the usual notice time, which at two metres is a quarter of a second: eight seconds was over in one and a half. It is now a time of its own.
- Ten desk tests assumed the platform was the first thing to play. They now walk down to it; the one about what the desk opens on was rewritten for case 1.

## Not seen, not played, not heard

**Seen as stills:** the start (firs, the camp's lights), the wire with a spotlight's pool, the parade ground with the headquarters across it, the gate with its two sentries under a lamp, a hut's timber and snow roof, the motor pool, the wash house, the headquarters' hall, the office, the bedroom.

**Not seen:** the mess, radio hut, generator shed, gatehouse, strong room, stair; anyone in a greatcoat close up; the commandant asleep; the HUD's "IN UNIFORM" line and bar; the Barracks dossier pages (the jump-to-screen arguments open the platform's); the arrival card; anything moving.

**Not played by anyone:** all of it. In particular: whether a uniform feels fair, whether 15 m of night sight makes the approach too easy or the yard too hard, whether twenty-odd men are too many, the safe by ear with a man asleep next door, the fight out.

**Not heard:** the march, calm or tense.

**Short of what was asked:**
- **Every building is square to the axes.** The yard cannot cut ground round a building set at an angle. The camp is spread out and staggered, but it is still a grid. This is the main thing between it and "not too orthogonal".
- **The ground is flat.** No rise to the tree line, no drifts.
- **The commandant sleeps on every clearance.** "Awake at his desk on Covert" needs levels to vary people by clearance, which they can't yet. The same goes for guard numbers by clearance.
- **No site photograph** on the case folder or dossier: that picture is the level behind the menus, which is the rig.
- **The towers are not manned.** A rifleman up a tower needs a room up there.
- **Grenades and knives fly through the wire.**

## Feedback

**23 Dec 2026, Gavin's first play.** His words, then what happened.

| # | Gavin | Kind | What was done |
|---|---|---|---|
| 1 | "im confused as to how the disguise works and which building is the washhouse" | Bug (nothing told him) | The wash house has a painted board over its door (a tap and water) and a lamp on it; a path lamp that stood in front of the door was moved. The briefing says where it is: "first hut east of the motor pool, door on the far side". On taking the uniform the screen says PUT YOUR WEAPON AWAY if one is out. The HUD line now says what is wrong when something is: WEAPON OUT (H PUTS IT AWAY), OFF LIMITS HERE, STAND UP, TOO CLOSE. Sign and dossier seen in stills. |
| 2 | "how can you deal with him quietly if youre unarmed" | Design change | With weapons away, the strike button (F, middle mouse, right stick) is a blow with the empty hand: silent, nothing is drawn, and it knocks out a man who trusts the coat. Before, a strike needed a weapon in the hand, and a weapon in the hand is what gives the coat away. D-137. |
| 3 | "and yes dossier will need a note i think" | Design change | Hask's pencil note is now the rules: "In their coat you are one of them. Gun away. Don't crouch, don't stand close. Keep off the officers and the upper floor. If one stares, walk on." Quill's slip says an empty hand drops a man who trusts the coat. |
| 4 | "it seems every guard just knows im not one of them as soon as theyre remotely close to me, maybe let me run/normal pace, it doesnt seem to work" | Bug | **My mistake.** The rule counted running as odd, and the player's ordinary pace (5.8 m/s) is a run, so the coat failed the moment he moved in anyone's sight. Running no longer counts at all. The test that should have caught it walked at 2 m/s; it now moves at the player's real pace. D-137. |
| 5 | "theres an actual run pace button?!" | Question | No. The ordinary pace is the run; Left Shift (left stick click) walks. Neither matters to the uniform now. |

**Not seen by me after these:** the HUD lines, the blow, anything moving. The game was open on Gavin's machine while this was built, so the usual build folder was locked: tests ran from the test project and stills from a side build (`artifacts/altbin`). **The exe in the usual place is the old one until it is rebuilt with the game closed.**
**23 Dec 2026, second batch.** His words, then what happened.

| # | Gavin | Kind | What was done |
|---|---|---|---|
| 6 | "the line, dont read it, youre reading it sounds a bit weird" | Tuning | Now "You have it. Now get out of there." New clip. |
| 7 | "finding a body shouldnt trigger an alarm, it should force guards to patrol about more, but only alarm if they see you and want to trigger it" | Design change | A found body starts a search of six places (twice the usual) and puts everyone in earshot on alert. Nobody runs for the alarm because of a body. A guard who has seen you still can (officers do). The old rule is kept behind `GuardTuning.BodyRaisesAlarm`. D-138. **The old rig's Covert table was measured under the old rule and wants measuring again.** |
| 8 | "uniform should be more obviously a uniform object, can the guard in that room drop it maybe?" | Design change | The man in the wash house has it on him: it is nowhere until he is down, then lies beside him as a folded greatcoat with a fur cap on it. Guards can carry any item this way (`ItemDef.CarriedBy`). |
| 9 | "boxes should ideally blow up after 3 shots or so like gEye unless theyre hard boxes" | Design change | Wooden crates (`LevelBuilder.Crate`) burst at the third bullet with a small bang (radius 1.6 m, 18 damage, heard at 22 m: first guesses), or at once in a blast. Steel boxes never do. The camp's loose crates are crates; furniture made of the crate texture is not. |
| 10 | "the trees look odd, the texture of the tree is trees itself... should be a somewhat alphad out in static pattern green material" | Bug | A `foliage` material (dark greens with holes, snow on the clumps). A fir is a trunk and three tiers of it, each smaller and turned against the last. Seen in a still. |
| 11 | "change in height system, cabins at angles and objects at angles system is needed, implement it id say" | Design change | **Objects:** any prop can be turned about its middle (`PropDef.YawDegrees`); bodies, bullets, sight, routes and the level's checks all use the turned box. **Cabins:** `Yard.Angled` stands a building at an angle and fills the corners of its plot with triangles of ground. **Height:** `Yard.RiseAlongX/Z` makes the ground rise; rises add; every piece of ground is one tilted plane and they meet with no step. BARRACKS uses all three: six cabins at angles (wash house, three huts, radio hut, gatehouse), and the ground climbs 3 m to the southern trees, 2.5 m to the western and 1.5 m to the northern, so you start above the camp. D-139. Seen in stills. |
| 12 | "barracks seemd to have the same theme as platform, maybe vary it up a bit a slower/espionage/spier theme"; "each level is unique theme songs" | Design change | BARRACKS has its own: 96 a minute, a walking plucked bass, swung brushes, vibraphone, the motif on a trembling guitar answered by a muted horn, a field drum rolling quietly into every fourth bar. With the alarm up the same bars are played hard. The march variant is gone. **Not heard by me.** |
| 13 | "all missions in mission select and dossier should be one word. BARRACKS, PLATFORM, TEST RIG, TRAIN etc." | Design change | Done on the desk and in the dossier: Barracks, Train, Vienna, Safehouse, Embassy, Archive, Shipyard, Jungle, Blacksite, Observatory, Lair, Countdown, Platform, Test Rig. The longer name is in the place line. D-134 amended. `CAMPAIGN.md` still has the long names. |

**What sloping ground cannot do yet:** a building on a slope (the yard assumes level ground under one); a slope that is not a ramp across the whole land; terraces with a drop. **What angled buildings cannot do yet:** more than one room inside (the headquarters is still square); an angle under 10 degrees.
## Result
