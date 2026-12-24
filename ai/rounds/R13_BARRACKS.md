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
### First hostile review (24 Dec 2026)

A fresh session that had not built the level took 91 stills and ran a probe, at Gavin's asking ("antagonistically review each level"; "does this look convincing for this setting"; "does this look sparse"). Fifteen findings. BARRACKS is Gavin's own mission, so nothing below changes an objective, a route, where the uniform, the safe, the key or the dead drops are, or which rooms are off limits.

| # | Finding | What was done |
|---|---|---|
| 1 | **Broken.** Every path lamp cast a square shadow 2.7 m across at its own foot: standing against a lamp post on the lit road read as dark (0.17, under the guards' 0.2) | The post stops at 3.3 m and the lamp burns at 3.8 with a shade over it. A test samples a pace and three paces from every lamp, and seven places that should be dark. VIENNA's street lamps had the same fault (post to 3.5 under a lamp at 3.6) and were shortened too |
| 2 | **Broken.** `sentry.gate.b` wedged within ten seconds in a strip of ground 1.1 m wide between the north-east tower and the generator shed | The towers are no longer blocks on the ground (see 6), so the strip is gone. A test now needs every man with a route to reach every post on it, in seven minutes; the old test passed if he moved a metre and a half |
| 3 | **Broken.** The mission completed 3.6 m short of the gate: the road was one piece of ground from inside the gate to the edge of the land | The ground is split along the wire at the gateway (`Yard.SplitAlongX`). The test checks every way out by its whole extent, and that the ground inside the gate is not one |
| 4 | No building had a window | Windows on every building: lit where someone is up (the mess, the duty room, the office, the back room, the wash house, the radio hut, the gatehouse, one in the sleepers' hut), dark elsewhere. A `window_dark` texture |
| 5 | Lamp light stopped dead at 3.4 m on the headquarters: its upper storey, every roof and the towers were lit as the far corner of the map | Each is filed under the ground beside it |
| 6 | The watchtowers were a plank column with a block on top | Four legs you can see between, braces, a platform, a cab with waist-high walls and corner posts, an overhanging roof, a ladder; a housing over each spotlight |
| 7 | No road and no gate; lamp posts in the roadway and in front of doors | A trodden road from the gate to the headquarters door; gate posts; the two wire leaves standing open outside; a raised barrier pole; a sentry box; a brazier with its glow. Lamps moved to the verge: none in the road, none before a door |
| 8 | The motor pool was a sealed room; the lorries read as crate stacks | Vehicle doors run back either side of the way in; each lorry has a chassis, six wheels, a cab with a windscreen, a bed at axle height under its tilt. You can see under them |
| 9 | Interiors were bare | Huts: bunks in two tiers with issue blankets and head boards, a stove with its flue, footlockers; the first hut has its sixth bunk. Mess: benches, a serving counter, an urn, a board. Wash house: pipes over the trough, three stalls, five lockers where there was one box. Radio hut: a chair, a cabinet, a mast outside. Generator: a stack, a danger sign, drums behind. Gatehouse: a stove, a bench, a cabinet. Headquarters: benches, a board and a runner in the hall; cabinets in both corridors; a lamp on the stair; desks, chairs and cabinets in the back room; the duty officer's chair and key board; boxes in the strong room; in the office a chair, a guest's chair, a side table with a lamp, a carpet, a picture, and books on the shelves that are books; in the bedroom a wardrobe, a chair and a mat. Desks and tables are joinery, not crates. The letter is on his table. The side key hangs on a nail by the lockers |
| 10 | Open ground was empty | A flag on the pole; whitewashed stones round the parade ground; wood piles behind the huts; eighteen more firs, in threes along the north and east sides, with bark on their trunks |
| 11 | **Open question for Gavin.** After the uniform there is no route choice: light does not matter in the coat, the front door is free (its sentry stands 2.86 m off, outside the 2.5 m "too close" line, and the hall is not off limits), so the side key is redundant; and the huts, the mess and the north and west sides hold nothing | **Not changed**, but for one thing that was a mistake: the second road lamp lit the side door, and has moved to the far verge. The reviewer's suggestions: make the hall off limits so the side door is the soldier's way in; put the key, the vest or ammunition in a hut or the mess so there is a reason to go there |
| 12 | The tree line's tops were a see-through hatch up close, and its snow showed at night as rows of dashes | Tops are solid; the snow is dimmer and only on some boughs |
| 13 | "NOT YET" could appear in the first minute, by stepping back into the trees | Not said until something has been done (`Mission.AnythingDone`) |
| 14 | Text: the rifle "under the second lorry"; "keep off the upper floor", which is where the objective is; no word of the side door | Quill: "between the lorries in the motor pool". Hask: "Upstairs is theirs alone: go up when no one is looking." The briefing says the side door is locked and its key hangs in the wash house |
| 15 | Small things | The stale comment is rewritten and `Barracks.cs` is split into five files; fir trunks are bark; crates are off the road and off the sentry's line; doors are panelled, not a ship's door with a porthole |

**Left as they were:** the alarm's reserves are still nowhere until it rings, not asleep in huts 1 and 2 (it would change two tests and how the waves come out; cheap it is not). The towers have no man in them. The strong room's door is still not locked. The two bunks the sleepers lie in have no upper tier, so they can get up.
### Second hostile review (24 Dec 2026)

A second fresh session checked the first round's fixes (all held but the ones marked partly) and found one new fault. Objectives, routes, pick-ups and restricted rooms were not touched. First-review finding 11 (no route choice once in uniform) is still an open question for Gavin.

| # | Finding | What was done |
|---|---|---|
| 1 | **Broken:** woken sleepers were shoved into the wall behind their beds and never moved; the commandant never came through his door | Fixed in the engine, not by nudging three beds. A woken man is stood on the nearest clear floor, a body's width from walls and furniture (`Guards.GetOutOfBed`), and then goes to look: to where the alarm was raised, or to the shot that woke him. Test: all three wake on clear floor, all three are more than 4 m from their beds a minute later, and the commandant is out of his bedroom |
| 2 | The twelve path lamps hovered half a metre above their posts | A thin neck joins post and shade. It is filed where it casts no shadow: a post to one side was tried and laid a dark stripe across the road |
| 3 | A ceiling fitting drawn in mid-air over the brazier and by the commandant's cot | A lamp can be bare (`LampDef.Bare`, `LevelBuilder.BareLamp`): no fitting is drawn. The brazier's glow comes out of orange coals; the bedside light is a shaded lamp on his table; each tower has a lantern |
| 4 | The stair was a black block | A lamp half-way up |
| 5 | Windows outside only; two office windows painted over the bookcase and the safe | Every window that has a room behind it shows inside as dark glass. The office's windows are in its south wall only |
| 6 | The motor pool made no sense as a garage | Its way in is 3.2 m by 2.8 m (a lorry is 2.3 by 2.5) with two leaves that would shut it; both lorries stand nose to the doors; tyres, a jack and a tool board; a third lorry outside |
| 7 | The flagpole could be walked through; the "white" stones were dark | The pole is a thing on the ground. Each stone is filed under the ground it lies on, in white |
| 8 | More than half the ground outside the wire was not a way out | Every piece of ground wholly beyond the wire is. The ground is split along all four sides of the wire (`Yard.SplitAlongZ` added). Test: 4 m grid over the whole land |
| 9 | Under-populated where it should be fullest | Sleeping shapes under the blankets in huts 1 and 2 and their lamps turned low; a lantern in each tower; stove pipes through five roofs; trodden paths between the doors men use; a table, benches and mugs in hut 3; rifle racks; a staff car on the verge. **Not done:** the alarm's six men still appear standing in their huts; nobody is in the towers |
| 10 | The generator was a control console | An engine block on a bed with a panel, an exhaust up through the roof under its stack, a drum, a cable run to the breaker |
| 11 | The "lit road" had dark stretches | Two lamps added: half-way along the gate road and on the verge of the road to the headquarters' door. Both roads are now measured every two metres. The way from the cut to the wash house is dark on purpose and the test says so |
| 12 | Sparse rooms | Office: cabinets, a portrait, a map, a second lamp. Duty room: a bench. Back room: shelves and a second lamp. Radio hut: a table, a stool, papers. Headquarters: nine more dark windows outside. Gate: a lintel and a board. Sentry box: open to the road. **Not done:** wires from the generator, pitched roofs |
| 13 | Nits on screen | A garrison flag of our own design (a white fir on green); the first dead drop lies under a corner of tarpaulin; a danger plate over the safe's wire box; par time 270 s, not 660 |
| 14 | Text and comments | "Keep clear of the officers"; the rifle is "on the floor beside the lorries"; stale and misplaced comments put right |
| 15 | Tests that claimed more than they proved | Added: the sleepers (above); every one of the alarm's six leaves his hut; every place beyond the wire is a way out and can be reached; the lit roads between the lamps; the side door's lock and key. **Not done:** a whole run with live guards from the trees to the safe and out |

**Seen in stills after this pass:** listed in the session's report. **Not seen:** anyone getting out of bed, the alarm's men arriving, a lorry's windscreen from the front (they face the door wall).

### Play-test, 24 Dec 2026 (after the reviews)

Gavin's words, each as he wrote it:

| # | He said | Kind | What was done |
|---|---|---|---|
| 1 | "Barracks: some objects overlap windows internally on walls" | Bug | Two causes, both fixed. **The duty room's key board hung across its west window**: it is on the wall over the desk's end now. **The sleeping huts' windows were behind the upper bunks** (at -3.8 and 3.8 along the hut; the bunks stand -5.5 to -3.5 and 1.3 to 3.3): they are in the wall between the first two bunks and past the third (`HutWindowsAlong`, -2.8 and 4.4), inside and out. A third thing turned up on the way: a window on the inside of a hut, the wash house, the radio hut or the gatehouse was only ever drawn with the sky in view (door open), because turned scenery was. It is drawn with its room now, as square scenery already was (`GearView`). New test `WindowsClearTests`: no prop, scenery, device, button or item within half a metre of a pane's wall covers any of the pane, in BARRACKS and PLATFORM. It failed on the key board and on sixteen upper bunks and their blankets; PLATFORM had no hits |
| 2 | "The general addition of doodads and objects worked well, levels feel more vibrant" | Praise | Nothing to do. Recorded |
| 3 | Asked whether to restrict the hall so the side door matters (first review, finding 11): "Restrict the side door like we had before?" | Design change | No earlier build restricted the hall or the side door (checked this file, DECISIONS and the history: the restricted list has been the same since the level was first committed), so this was taken as a yes to the question as asked. **The front hall is off limits in the coat** (`hq.hall` joins the restricted rooms). **The hall man stands 1.4 m inside the front door, facing it, and no longer walks** (`Barracks.HallPostX`; he used to spend about four seconds in twenty-five in the hall). Come in by the front and you walk into his face in a room no soldier should be in: he sees through the coat (test: spotted inside four seconds). Come in by the side door, the back room and the corridor and you cross the hall's east end to the duty room's door behind his back; walked (Left Shift), he hears nothing (test: his notice stays at 0); run, he hears feet where nobody should be and turns round (test). The briefing and Hask's note say so: "A man in his front hall watches the door, and the hall is no place for a soldier: go in by the side door, behind him, and tread softly." The corridor, back room, duty room and stair foot are still free to a soldier. Tests: `BarracksSideDoorTests` (four) |

**Decisions to log** (for the main session to number):

- *BARRACKS, how the side door is made to matter.* The front hall is restricted and the hall man is a fixed post facing the front door, 1.4 m inside it. Why: Gavin, "Restrict the side door like we had before?", answering the first review's finding that the side-door key was worth nothing once in uniform. No earlier restriction was found to restore, so this is the smallest change that makes the front the hard way and the side the quiet one without moving a room, a door, the key or an objective. His post distance (`HallPostX = 97.4`) is a first guess: more than a walking step's carry (3 m) from the way behind him, less than a running step's (8 m). The corridor now has no walker downstairs.
- *Engine, turned scenery indoors.* Drawn whenever its own room is in view, as well as whenever the sky is. Why: the inside windows of every angled cabin were invisible with the door shut.

**Seen in stills (this pass):** the hall from the corridor's doorway, the man's back and the front door beyond him; hut 1's north and south walls from inside with the door shut, a pane between the first two bunks and one past the third, clear of both (the same view before the change showed no panes at all); the duty room's west wall, key board over the desk and the window clear, and its north wall; the wash house's two panes from inside, one over the trough and one beside the door; the mess's three walls, the back room's two, the corridor's end and the stair foot's window (nothing across any of them). **Not seen:** the hall man turning at a run behind him; the front door from outside with him behind it; huts 2 and 3, the radio hut and the gatehouse from inside (the test covers them); the huts are very dark, and their stills were brightened to be read; the briefing page with its longer third paragraph (another session is fixing briefs that run off the page).

**Known, not done:** nobody downstairs walks the corridor now. If the headquarters feels empty there, a second man with a corridor beat is the fix. A whole run with live guards is still unwritten.

## Result
