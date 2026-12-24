# R5: Guards that notice and react

*Planned 22 Dec 2026 with Gavin · Milestone M4, part 1 of 2 · Unattended · Status: Closed 23 Dec 2026 (played; "ok for now"; see `SIGNOFF_R5_R9.md`)*

R4 is closed. This plan was written alongside it, so check it against the code first (hit zones, noise, figures, the strike) and correct this file where they differ. Gavin, starting the round: "start R5 and go straight on to R6 when it's closed. I'm away, so this is unattended" (D-91).

## Goal

Sneak round the rig, day or night, past guards who patrol, chat, hear you, see you and come looking, and who react to being shot in a way that's a pleasure to watch. Or do it the quiet way: hold them up, knock them out, kill nobody. **They don't shoot back yet.** That's R6.

## Settled questions

| Question | Answer | By |
|---|---|---|
| How fast do they spot you? | It builds up: faster close, slower in shadow or when you crouch | Gavin |
| How do you know they're suspicious? | Body and voice only. No icons, on any difficulty. | Gavin |
| How much does darkness help? | A real help, not invisibility: about half the sight range | Gavin |
| Gunshots they hear? | The nearest two or three come to look, weapons up; the rest stay put, alert | Gavin |
| Finding a body? | He checks it, then runs for the alarm. Bodies stay for the whole mission. | Gavin |
| Moving bodies? | No | Gavin |
| Losing you? | They search, then patrol warier for the rest of the mission | Gavin |
| Idle life? | Patrols and posts, small habits, chatting in pairs with text you can overhear. Nobody sleeps on duty. | Gavin |
| Holding a guard up? | Sneak up on one who hasn't noticed you and aim at him. Hands up, gun dropped. **Then knock him out: the default, pacifist route** (D-81). | Gavin |
| Which reactions first? | Clutching the part hit; stagger and spin; hat off; a leg shot drops him to a knee; **a shot gun hand can make him drop the gun and go to fetch it** | Gavin |
| Deaths? | About ten hand-made falls, picked by where he was hit. No physics ragdolls. | Gavin |
| Guard types? | Soldier (Kolt-Varga 74) and officer (Wren 9, calls others). Sniper and heavy go to the backlog. | Gavin |
| Night? | The rig gets a day and a night setting | Gavin |
| One round or two? | Two, each played before the next | Claude, default |

Log the ones that outlast the round in DECISIONS when the round starts.

## In scope

Guards as moving, solid bodies; reactions and deaths; routes; sight, hearing, bodies found; patrol, investigate, search, run for the alarm button; surrender and the knock-out on real guards; idle habits and chat; the night rig; bays `dummy` and `guards` (quiet half); debug overlays.

## Out of scope

Shooting at the player, player death, alarm waves, lean, grenades, disguise, cameras and other devices.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Night rig | A second set of sky, fog, ambient and lamp settings, chosen with `--night` and a debug key. Night has pools of lamp light with real dark between them. Pictures of both. | Done |
| P1 | Guards are bodies | They block the player and each other, stop rays, and carry the gun they're drawn with. Clips blend, and a proper walk and run cycle has feet that don't slide. Fixed storage; no allocation per step. Tests. | Done; motion not seen |
| P2 | Reactions and deaths | Everything in the tables below, in the `dummy` bay, on guards that only stand there. Tests for which reaction follows which hit. Contact sheets of every clip, looked at. | Done; motion not seen |
| P3 | Getting about | Routes through portals, round props, up stairs, through doors they open themselves. They pass each other in a doorway without jamming. A soak test walks 12 guards for 10 simulated minutes with none stuck. | Done |
| P4 | Senses | Sight and hearing as below. Tests: walls and shut doors block sight; dark halves range; crouching slows it; a silenced shot next door goes unheard and a rifle doesn't. | Done |
| P5 | Decisions | Patrol, idle, chat, suspicious, investigate, search, find a body or a sleeper, surrender, run for the alarm, warier afterwards. A test for every arrow, and no state without a way out. | Done; not seen |
| P6 | Wrap-up | The `guards` bay plays through quietly. Handover, backlog, decisions, ENGINE §7 and BRIEF §8 match what was built; play-test sheet. | Done. The bay is played through by tests, not by hand |

## Design

All numbers are first guesses for Secret Agent. Name each one in a tuning record.

### Sight

Each guard has a **notice** meter from 0 to 1. It fills while he can see any of your head, chest or legs (one ray each), and drains slowly when he can't.

| Seen at | Time to fill, lit and standing |
|---|---:|
| 3 m or less | 0.25 s |
| 8 m | 0.7 s |
| 15 m | 1.4 s |
| 25 m | 2.5 s |
| Over 30 m | Never |

- **In the dark:** range halves and filling takes twice as long. Use the sim's light at your chest, moving lights included, on a smooth scale, not a switch.
- **Crouching** × 1.6 time. **Running** × 0.7. **Edge of vision** (beyond 45° each side, out to 80°) × 2.
- **Already alert:** × 0.4, and the cone opens to 100° each side.
- **Agent** × 1.7 time, **Covert Agent** × 0.5.
- Only one or two of the three rays clear means it fills in proportion, so peeking helps.

### What he does as it fills

| Notice | You see and hear |
|---|---|
| 0.35 | Stops, head turns your way. "Hm?" |
| 0.7 | Turns fully, gun half raised, walks towards where he saw you. "Who's there?" |
| 1.0 | Spotted. Shouts. In this round he then follows and keeps his gun on you. |

It must be possible to read all this from across a room with the sound off.

### Hearing

- Uses R4's loudness through portals. Nothing else.
- **Footsteps:** running carries about 8 m, walking 3 m, crouching nothing.
- **A shot:** of the guards who hear it, the nearest three at most go to the sound, weapons up. The others turn towards it and stay alert at their posts. Three more don't follow until those have reported or gone quiet.
- They go to **where the sound was**, not to where you are now.

### Finding things

- **A body:** he shouts, goes to it, kneels for 2 seconds, then runs for the nearest alarm button. Kill or drop him before he gets there and it doesn't go off.
- **A colleague shot in front of him:** straight to spotted if he can see you, otherwise he searches.
- **A lamp shot out:** those nearby look, and one comes to check.

In this round the alarm button rings, lights the beacon and puts everyone on alert. The waves come in R6.

### Holding him up, and the knock-out

- **Hands up:** his notice is below 1, you're within 5 m, and your aim is on him for half a second. He freezes, the gun drops, his hands go up. "All right. All right."
- **Then strike him** (R4's strike): out for the mission, nobody heard it. Walk up behind an unaware guard and strike, and it's the same.
- **Keep watching a man with his hands up.** Look away for 4 seconds or go beyond 10 m and he runs for the alarm. (From R6, some go for the gun instead.)
- **Striking a guard who has noticed you** only hurts: 25 damage and a stagger.
- **A sleeper who is found** counts as a body: shout, check, run for the alarm. He doesn't wake.
- A guard struck from behind needs a proper fall of his own, not the "down" pose: at least two.
- It has to be the easy, natural choice. If holding someone up is fiddly, widen the numbers.

### Losing you and searching

Out of sight for 4 seconds: he goes to the last place he saw you, checks two or three nearby rooms and corners, about 25 seconds in all, then gives up with a line. For the rest of the mission he patrols with his gun ready and starts at notice 0.15.

### Idle life

- **Habits:** smoke, stretch, warm hands, scratch his neck, look out to sea. Every 8 to 20 seconds at a post, never two of the same in a row. Being in the middle of one slows noticing slightly, which rewards patience.
- **Pairs** stop and talk. Within about 8 m you see the text at the bottom of the screen, with garbled voices. Six short exchanges to start, dry in tone: the food, the cold, whose turn it is, the officer. Nothing that needs the story.

### Reactions

| Hit | What he does | Lasts |
|---|---|---:|
| **Head** | Dies | |
| **Hat** | It flies off in an arc and stays where it lands. He ducks and looks up, unhurt. | 0.6 s |
| **Chest** | Rocks back, hand to the wound | 0.6 s |
| **Stomach** | Doubles over, both arms in | 0.9 s |
| **Off arm** | Grabs it | 0.6 s |
| **Gun arm or hand** | Grabs it; **35% chance he drops the gun** | 0.7 s |
| **Leg** | Down on one knee; he can still use his gun. Up after 4 s, with a limp from then on. | 4 s |
| **Behind** | Arches his back, half turns | 0.7 s |
| **Big hit** (Longacre, later shotgun) | Spins or is thrown back a step | 1.0 s |

- Direction matters: he is knocked away from the shot.
- **No lock:** a small reaction can't restart for 0.6 s, so automatic fire doesn't freeze him for ever. A bigger one always interrupts a smaller one.
- Every reaction has at least two versions, so two guards hit alike don't look alike.

**The dropped gun.** It lands 1 to 2 m away and stays there. He looks at it, looks at you, and goes for it: about 1.2 seconds to pick up. If you're nearer to it, or you take it, or he can't reach it, he runs for the alarm. **You can pick it up,** as with any guard's gun.

**Deaths,** about ten: straight back; forward onto his face; crumple; spin and fall; knees, pause, then down; clutch the stomach and fold; slide down a wall if one is right behind him; over backwards from a head shot; a slow one reaching for his radio; and thrown off his feet by a big hit. Pick by zone and direction, and don't repeat the last one. If there's a wall or a drop in the way, choose one that fits.

### Debug

Sight cones, notice meters, state names, routes and noise ripples on a debug key; `--freeze-guards`; `--guards 0` for an empty rig.

## Watch for

- **Bodies last all mission,** so a dead guard must cost almost nothing: no thinking, no blending, light sampled once.
- Guards behave the same on screen or off. Those far away may think less often, but may not cheat.
- Three rays per guard adds up. Spread them over several steps and test 12 awake guards against the frame budget.
- Going round props is the hard part of P3. Rooms are convex but the crates in them aren't part of that. A few corner points per prop, found at load, is probably enough.
- A strike with nothing in hand (weapon holstered) should work too (backlog).
- Barks are text and synth voices. No real words are spoken.

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (600)
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

## Progress log

**22 Dec 2026, P0:** the night rig.
- `Levels/HalcyonRig.Night.cs`: `RigTime` and `HalcyonRig.Build(RigTime, ...)`. Night is the day rig put through one function: dark sky and fog, moonlight for ambient outdoors, indoor ambient at 45%, the searchlight turned down, and six floodlights on the deck (two on the block wall, four on posts at the rails). Every number is in `NightTuning`, first guesses.
- `--night` on the command line; **N** swaps day and night while running (the sim restarts where you stand, so doors, lamps and guns go back to how they began).
- Tests: same rooms and pads as by day; a pool under a floodlight is over three times brighter than mid-deck or the far corner; indoors is dimmer between lamps but a lamp still lights its patch.
- **Pictures looked at:** the deck from the block door and from above at night (pools at the posts, the cargo and mid-deck dark, lamp fittings glowing), the corridor at night, the same high view by day. The first try was too dark to read at all; floodlights went from radius 9.5 to 12 and about twice as bright.
- **Not seen:** the N key pressed.
- 495 tests pass.

**22 Dec 2026, P1 (with the core of P3):** guards are bodies, and find their way.
- **Checked against R4's code first.** `Figures` held posed targets at fixed places with a pose that was a pure function of time. That stays for posed figures (the range's targets are unchanged). A figure now also has a live position, facing and room, and once anything plays a clip on it, an animator: one clip at a time, blended from however it was held, with an optional pose for the arms laid on top (`Figures.Animate.cs`).
- **A guard is a figure with a `GuardDef`** (`LevelDef.cs`: soldier or officer, a route of pad ids, `Dummy` for one who senses nothing). No second list of characters. `Actors/Guards*.cs` owns what they do; `GuardState` is fixed storage; `GuardTuning` holds every number in the design tables.
- **Routes** (`World/Routes.cs`) use the rooms and portals themselves: shortest chain of portals, then inside each convex room a way round its props by their corners. A portal is crossed only if the guard fits: tall enough, no more than a step up, no drop over 0.45 m (so no ladders, vents or jumping off the helipad).
- **Moving** (`Guards.Move.cs`): along the path; opens a shut door from 1.7 m and waits at 0.95 m; kept out of walls and props by the same collider as the player; feet follow steps. Two guards each give half when they meet, with a push to the right so they don't stand nose to nose; one who gets nowhere for 1.2 s plans again and squeezes past for 1.5 s.
- **Gaits** (`Bodies/GuardClips.cs`): walk, run and limp cycles of four keys. The clip runs at the rate that matches the ground covered. **Found by test:** with the usual easing between keys the planted foot slid 10 cm a step; gait clips now blend at an even rate (`PoseClip.Eased = false`) and it stays within 1 cm.
- **Solid:** the player is moved out of anyone on their feet and can't shove them. Doors don't shut on guards. A guard carries his gun in his right hand: rifle for a soldier, pistol for an officer (`FigureView.BuildHeldGun`).
- **A body costs nothing:** once the fall has played out a figure is `Settled`: never posed again, and the view keeps the light it had until a lamp breaks.
- **The `dummy` bay:** a new room north of the storeroom with six guards in a row, one against a wall, and one who paces behind them round a crate. `--bay dummy`.
- Tests (`GuardBodyTests`, 14): walks and stops; runs; planted foot; a stride per loop; round a crate; opens sliding and swing doors; two meet in a doorway and both get through; no way up a ledge or through a low duct; the player can't walk through one until he is down; a shot hits him where he is now; a dead guard settles; 600 steps of 12 guards allocate nothing.
- **Pictures looked at:** the row from the door (rifles and pistols in hand, barrels down); the pacer in profile mid-stride, and coming round the crate.
- **Not seen:** any of it moving.
- 509 tests pass.

**22 Dec 2026, P2:** reactions and falls.
- `Bodies/ReactionClips.cs`: nine reactions in two versions each (hat off, chest, stomach, off arm, gun arm, leg, behind, big hit, struck), ten falls (back, front, crumple, spin, knees then down, fold, slide down a wall, head shot, reaching for the radio, thrown), and two for a man knocked out. Each is a few hand-made poses.
- `Actors/Guards.React.cs`: `OnShot` picks by the part struck, the height on the torso (stomach below 0.2 m), and whether the shot came from the front, side or behind. He is knocked 12 cm away from the shot, 60 cm by a heavy round. A small reaction can't restart for 0.6 s; a heavier one always interrupts. A leg hit puts down the knee of that leg for 4 s, then he limps for good.
- **Falls** are offered in order of fit for the hit and picked 3:2:1, never the one the last man did, and never one that needs more floor than there is (rays from his chest, front and back). A wall within 0.75 m behind a man shot from the front: he slides down it.
- **The dropped gun:** a gun-arm hit has a 35% chance to send it 1 to 2 m off, inside his room. A guard who falls lets go of his at his feet. Guns lie where they land and are drawn there. Walking over one takes a magazine for the same gun (taking the gun as a new weapon waits for pickups, R9). Going to fetch it is P5.
- **The strike on a real guard** (`OnStruck`): knocks out anyone who hasn't spotted you, or has his hands up; struck from behind he pitches forward, otherwise his legs go. A guard who has spotted you takes 25 and staggers.
- **Corrected against the plan:** "big hit" is judged on the round (60 or more to a torso), not on the damage after the zone, or every pistol head shot would throw him across the room.
- `--clips a,b,c --clip-at 0.5` holds the guards, in order, in one moment of a named clip; `--freeze-guards`; `--guards n`.
- Tests (`GuardReactionTests`, 30): each part brings its reaction; back and heavy hits; a reaction lasts its time; automatic fire can't freeze him; knock-back; knee then limp; the gun dropped, staying put, and picked up by the player; falls by zone and side over six seeds; thrown only with room; the wall; no two alike in a row; every fall ends on the floor and not under it; two versions of every reaction with feet near the floor; the blow by awareness.
- **Found by test:** two floor poses were wrong: face down, an arm swung "forward" went 21 cm through the floor; sat against the wall, a foot was 31 cm under it.
- **Pictures looked at:** three sheets of reactions and four of falls (ended and half-way), on the row in the dummy bay. They read as people: doubled over, on a knee, arched, flat on back and face, on a side, sat against the wall.
- **Not seen:** any of them in motion, which is what will decide whether they are a pleasure to watch. No sound for a flinch or a dropped gun yet.
- 539 tests pass.

**22 Dec 2026, P3:** getting about. The planner and mover were written with P1; this phase put a garrison on the rig and soaked it.
- `Levels/HalcyonRig.Guards.cs`: `BuildGarrison`: eleven guards with posts and patrols (corridor; two in the control room, one of whom wanders to the mess; the mess; stairs and pump room; drill hall floor and gantry; two round the deck in opposite directions; one at the rail; one at the cargo; the officer on the helipad), twenty posts, two alarm buttons. `--bay guards` starts in the storeroom.
- `GarrisonSoakTests`: every route on the rig can be planned; and the whole garrison walks for ten simulated minutes (36,000 steps): nobody stands wanting to move for 4 s, every patrol covers over 150 m, nobody plans again more than 6 times, and between them they have been down to the pump room, into the mess and up to the gantry.
- **Found by the soak:** the drill hall's guard stood at the foot of the steps for ever (481 re-plans). His feet took the floor under his centre, which was still the hall's when his toes met the second step, so that step was always too high. His feet now rest on the highest floor under his body that is within a step (`FloorUnder`).
- **Picture looked at:** the deck from above after 40 s, four guards about their rounds.
- The alarm buttons use the red `button_hurt` texture for now (backlog: its own).
- 541 tests pass.

**22 Dec 2026, P4 and P5:** senses and decisions, built together because neither can be tested without the other.
- `Guards.Sense.cs`. **Sight:** a notice meter per guard, filled by the round's table read as one curve, with every factor in the design as a named number in `GuardTuning`. One ray a step, going round head, chest and legs, so three rays cost one. The light on your chest (lamps, and any searchlight on you at that moment) is sampled six times a second and works on a smooth scale: in full dark he sees half as far and takes twice as long. **Hearing:** the same routes through portals and doors as the player's ears (`SoundPaths`). Footsteps four times a second; a burst of fire counts as one noise. **Bodies:** each guard looks for anyone on the floor three times a second. **Witnesses:** a man who sees another shot down has spotted you if he can see you, and goes looking if he can't.
- `Guards.Think.cs` (calm: post, patrol, habits, chat) and `Guards.Alert.cs` (curious, investigate, spotted, search, body, alarm, hands up, fetch the gun). `GuardLines.cs` holds the text: three lines for each moment and six short exchanges.
- **Corrected against the plan, or decided where it was silent** (D-92 to D-95):
  - Once curious, he turns to look, so "the edge of his vision" only slows the first third of the meter.
  - Footsteps alone bring him to look but never spot you: only his eyes take the meter past 0.78.
  - A guard who is "spotted" in this round comes to 5 m and holds his aim. Nothing else: no shot, no alarm. That is R6.
  - A shout (spotting you, or finding a body) is heard by other guards 22 m off through the same sound routes; the nearest three not already busy come.
  - The player can shut the alarm off at a button but can't raise it.
  - Habits: five (smoke, stretch, warm hands, scratch, look out to sea), with the left hand, since the right holds the gun.
- **Found by test:**
  - A guard who had spotted you and lost you went round in circles between "spotted" and "search" for ever: being sure you are about was enough to "spot" you again. Now only a fresh sighting does.
  - Being made suspicious at exactly 0.7 never led anywhere: the slow drain took him under the line before he acted. Anything that makes him suspicious outright sets 0.78.
  - A guard left in "chat" with no partner had no way out. He has one now.
- Tests: `GuardSenseTests` (19) time each row of the sight table and each factor; walls, shut doors, open doorways; only a head showing; the drain; running, walking and creeping; a silenced shot next door against a rifle; the nearest three; a dummy; a searchlight in the dark. `GuardMindTests` (32) take each arrow: the three thresholds with their lines; a glimpse that comes to nothing; following; losing you, searching, giving up, warier after; hands up, and its three failures; the knock-out; looking away and walking off; fetching the gun, and running for the alarm when he can't; a body, the alarm, and stopping him first; a witness; chat and its interruption; habits; a way back to his post from every state; the alarm and shutting it off; a lamp shot out.
- **Not seen or heard yet:** all of it. Text on screen, voices, the alarm's ring and beacons, and the debug overlay are P6.
- 592 tests pass.

**22 Dec 2026, P6:** what you see and hear of it, and the wrap-up.
- **Speech on screen** (`HudState`, `HudRenderer`): what a guard says appears low in the middle, in quotes, only if it would carry to you by the routes sound takes: talk from 8 m, a shout from about 30. A shout is drawn brighter and isn't pushed off by talk. The pixel font gained `?`, `!` and `'`.
- **Sound:** six new ones (29 now): two murmuring voices and a shout made of short buzzes at wandering pitch, a grunt, a gun clattering on the floor, the alarm bell. The bell rings from the button that raised it, every 0.95 s, until it is shut off.
- **Alarm beacons:** `MovingLightDef.OnAlarm`. Two red ones, in the corridor and over the deck, turn only while the alarm is on, and they count as light on you.
- **F9** now also draws each guard's cone, notice bar with its three marks, path and interest, coloured by what he is doing (`Debug/GuardOverlay`).
- **The garrison is only in the `guards` bay** (D-97), so the range, the lamp store and the rest are as they were.
- Two tests on the real rig: wait in the storeroom for three minutes and nobody knows you are there, while the two in the control room have their talk; fire a rifle there and one to three come, open the door, and find you.
- **Pictures looked at:** two guards coming down the corridor in the `guards` bay; the deck at night with the garrison on it; the HUD demo with a line of speech; the F9 lines over the corridor (busy, but each guard's cone and colour can be made out).
- **Not seen:** any guard change state on screen; the beacons lit; speech appearing in play. **Not heard:** every new sound.
- ENGINE 0.8 (§7 as built). D-92 to D-98. Backlog brought up to date. Swept for leftover markers: none. No third-party names: the guards' lines, habits and falls are ours.
- 600 tests pass.

## Feedback

## Play-test sheet

### Opening it

| Bay | Command | What is there |
|---|---|---|
| `guards` | `dotnet run --project src/SilverSight -- --bay guards` | The storeroom, door shut. Outside: eleven guards on the rig. Somewhere to get to: the helipad, at the far end of the deck. |
| `guards`, night | add `--night` | The same after dark. **N** swaps day and night while running (it restarts the bay). |
| `dummy` | `... -- --bay dummy` | A row of six who see and hear nothing, one against a wall, and one pacing behind them. For shooting, striking and watching. |

Controls as before, plus **F strike**. Guards don't shoot in this round, so nothing can hurt you.

**F9** shows what each guard is thinking: his cone, a bar over his head (marks at 0.35, 0.7 and 1), where he is going. Green calm, yellow curious, orange investigating or searching, red spotted, blue hands up, purple running for the alarm or his gun. Try it off first: the round's aim is that you can tell without it.

### The five questions

1. **Can you get from the storeroom to the helipad without killing anyone, and was that the way you wanted to play it?**
2. **Which reactions and falls are fun, and which look wrong?** In the `dummy` bay: one shot each to chest, stomach, each arm, a leg, the back, the hat; then kill them from the front, the side and behind; the Longacre on one; the one against the wall.
3. **Does being spotted feel fair, by day and by night?** Walk at a guard from 25 m. Crouch. Use the dark between the deck's floodlights.
4. **Can you tell what a guard is thinking from across a room with the sound off?**
5. **Is the dropped gun as good as it sounds?** Shoot a rifle out of a hand (about one hit in three on the gun arm) and stand still; then do it again and get to the gun first.

### Things to try, and the number behind each

| # | Try | Should feel like | Setting (`Sim/Actors/GuardTuning.cs` unless said) |
|---|---|---|---|
| 1 | Creep up behind one, crouched, and press F | Silent all the way; he drops | `MeleeReach` in `GameSim`; crouching makes no noise |
| 2 | Aim at one from behind within 5 m for half a second | Hands up, gun down, "All right. All right." | `HoldUpMetres`, `HoldUpSeconds`, `HoldUpAimDegrees` |
| 3 | Then turn your back for four seconds | He runs for the alarm | `UnwatchedSeconds`, `UnwatchedMetres`, `WatchedDegrees` |
| 4 | Let one see you far off, then step behind something | "Hm?", he looks; it drains; he goes back to his round | `CuriousAt`, `NoticeDrainPerSecond` |
| 5 | Let one get suspicious | "Who's there?", gun half up, he walks to where you were | `SuspiciousAt`, `WarySpeed` |
| 6 | Be spotted, then lose him | He shouts and follows; four seconds out of sight and he searches about 25 s, then is wary for good | `FollowMetres`, `LoseSeconds`, `SearchSeconds`, `SearchPlaces`, `WaryNotice` |
| 7 | Run past a door, then walk past it | Running turns heads at 8 m; walking only at 3 m | `RunStepMetres`, `WalkStepMetres`, `StepNoticePerSecond` |
| 8 | Fire the rifle indoors; then the silenced pistol | Three come to the rifle, the rest stiffen; nobody hears the other through a door | `MaxResponders`; each gun's `NoiseMetres` |
| 9 | Leave a body where a patrol passes | "Man down!", he kneels two seconds, runs to a button; bell and red beacons | `BodySightMetres`, `CheckBodySeconds`, `RunSpeed` |
| 10 | Stop him before he reaches the button; or press E at the button once it rings | No alarm; or it shuts off | |
| 11 | Shoot out a lamp near a guard | The nearest comes to check | in `Guards.Alert.cs`, `OnLampBroken` |
| 12 | Wait near the control room door | Two of them talk, a line each; then one wanders off to the mess | `ChatMetres`, `OverhearMetres`, `ChatLineSeconds`, `ChatAgainSeconds` |
| 13 | Watch a guard at a post for a minute | A smoke, a stretch, a look out to sea | `HabitGapMin`, `HabitGapMax` |
| 14 | Hit one in the leg and watch him afterwards | Down on a knee four seconds, then a limp for good | `KneeSeconds`, `LimpSpeed` |
| 15 | The sight table itself | Fair | `NoticeAtMetres`, `NoticeSeconds`, `DarkScale`, `CrouchTimeScale`, `EdgeTimeScale`, `AlertTimeScale` |

Pictures of every reaction and fall, frozen: `--bay dummy --clips death_back,death_front,death_crumple,death_spin,death_knees,death_wall,death_fold --clip-at 0.5`. The names are in `Sim/Bodies/ReactionClips.cs`.

### What Claude could not check

- **Anything moving.** Every clip, gait, reaction and fall has been looked at as stills only. Whether a hit is a pleasure to watch is exactly what stills can't say.
- **Anything heard.** Voices, grunts, the clatter, the bell.
- **The bay played by hand.** Tests walk the garrison for ten minutes, wait unseen for three, and bring guards with a shot; nobody has sneaked through it.

## Result

**Built 22 Dec 2026, not yet played.** R6 starts next without waiting, on Gavin's instruction (D-91); this sheet is still the way to judge the quiet half on its own.

Guards walk routes through the rig's own rooms and portals, open doors, pass each other, and are solid. They notice by a meter that fills as the round's table says, hear through portals and doors, find bodies, and see each other fall. They patrol, stand posts with small habits, talk in pairs, get curious, come to look, spot you and follow, search and give up warier, check a body and run for the alarm, put their hands up to a gun at their back, and go after a gun shot out of their hand. A hit brings one of nine reactions in two versions; a kill, one of ten falls chosen to fit; a blow, a knock-out with a fall of its own. The rig has a night, a garrison of eleven, and a room of dummies. 600 tests.

**Not in this round, as planned:** shooting at you, your death, alarm waves, lean, grenades (R6); cameras and devices (R7, R8).

**Left rough** (all in the backlog): routes don't go round people; searching is crude; guards see through each other; the gun in a guard's hand is four boxes; one line of speech at a time.
