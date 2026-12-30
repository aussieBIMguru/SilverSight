# R56: SURFACE

*Written 30 Dec 2026 · Milestone M17, Act Two mission 15 ◆ · Unattended · Status: Closed, passed by Gavin · After R55*

## Goal

`--bay surface` is playable: down a rope from a helicopter into a running fight on open Arctic ice, three outposts to break into in any order and a relay to put out in each, helicopters that come back harder every time until the last has to be shot down through the ice, and the doors of the bunker on the horizon opening at the end.

## Gavin's brief, 30 Dec 2026, in his words

- "surface is a forward run on the base from a helicopter drop at the start, you begin from a helicopter, then rapel down to kick offthe mission, guards are coming at you from the start, wearing arctic jackets and furs when outside"
- "the base is visible on the horizon, effectively a large bunker, which is locked by default"
- "there are three command posts around it at a distance across a large undulating snowscape. we have to break into each which generally has a cordidor and some rooms off of it, and a comms relay at the end of each, we want to disrupt comms first before brekaing in. These stations also control securuity/locks of the bunker, so set the overall mission goal"
- "one of the three stations overlooks a runway beyond, where we note planes have landed but dont appear to be departing - Eaglet, it looks like Haven is where Meridian will wait out the virus. We don't yet know where they are targetting, but this is looking like high stakes already"
- "Each outpost has guard ws we fight through, and each time we come back to the central area there are more guards to deal with, and a helicopter each time as well, the final helicopter serves as a boss of sorts, with fuel tanks either side that after enough damage take it out and it crashes through the ice dramatically, then sinks and expodlodes underater kicking up a water geyser. No atlas, tactical this time, we can also take out the pilot alternatively but its a much tigher shot. There's various debris and boxes out on the main area we can use as cover during encounters out here"
- "At the last ouypost we install the Quillworm to hack the main doors and disable the final relay"
- "There are also a few snowmobile guards in phase 2 and 3 where we can either hit the mobile a fair few times, or the driver alternatively which makes it drive off straight ahead until it crashes at the edge of the arena or the centre. There's passengers on the back shooting"
- "Secret agent the last 2 chopperas act as a boss encounter, covert all 3, agent only the final one, otherwise they just drop rapel guards when its not and fly off"
- "Secret and covert also force you to survive more guards at the end as Quill's worm does its work on the bunker entry, whereas on agent after the copter goes down thats sufficient"

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which order are the outposts taken in? | Any. Guards, snowmobiles and helicopters go by how many are done; the QuillWorm goes in at whichever is last; the runway is always seen from the same one | Gavin, 30 Dec 2026 |
| Secret Agent | The last two helicopters, the last stand, and photograph the planes on the runway | Gavin, 30 Dec 2026 |
| Covert Agent | All three helicopters, the last stand, and blow up the helicopters' fuel dump | Gavin, 30 Dec 2026 |
| Time and weather | Polar twilight: low blue and orange light, a green aurora, light snow, the bunker's lamps on the horizon | Gavin, 30 Dec 2026 |
| How is it run? | Unattended to the end, then two reviews, one of the code and one as played, with fixes | Gavin, 30 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **"No atlas"** is read as no rocket launcher: helicopters come down to ordinary guns, by their tanks or their pilot.
- **Covert Agent also photographs the runway:** each clearance keeps the ones below it, as everywhere.
- **The mission ends** at the bunker's open doors. On Agent they open once the last helicopter is down; on Secret and Covert after the last stand.
- **A helicopter that isn't a boss** lets its men down and leaves, and can't be shot down.
- ~~One vest~~ **Two vests,** in the west and east outposts (D-521). **No checkpoint.**
- Hidden evidence and the Meridian's mark, one of each.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** the start on a rope; a helicopter with tanks that goes through the ice; snowmobiles with a driver and a gunner; waves that go by how many outposts are done | Each has a test | Done |
| P1 | The ground: the snowfield, three outposts, the bunker, the runway | A walk to everything; inside the drawing budget | Done; over the triangle budget in three views, inside the time in all (D-526) |
| P2 | People, objectives, radio | Bots finish at each clearance; every objective met, in more than one order | Done |
| P3 | Dressing, sky, sound, theme, voices, the desk | Stills looked at | Done; nothing heard |
| P4 | Two hostile reviews, fixes, write-up | Findings dealt with | Done, and a third of the late code |

## Risks

- **Open ground with no cover** is how helicopters and snowmobiles kill unfairly. Cover every few strides, and the fight comes to the player.
- **Any order** means every count, line and wave has to work in six orders, and the bots must play more than one.
- **Long sight lines over the whole field:** watch the drawing budget.
- **A boss that can wander off, hide or be stuck** would hold the mission for good.
- **SUMMIT and ESCAPE** are snow too: this is wide, open and lit by the sky.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass (5,195, and one skipped by design)
- [x] It can be done from start to end on each clearance, and in every order of outposts (by bots)
- [x] No stage can be skipped, and none can stick, as far as bots and three reviews could find
- [x] Each boss can be brought down by its tanks and by its pilot
- [x] A snowmobile can be stopped by the machine and by its driver
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen
- [x] HANDOVER, DECISIONS, BACKLOG, ACT2 and ACT2_STORY are current

## Progress log

- **30 Dec 2026.** Planned from Gavin's brief and four answers.
- **30 Dec 2026, P0: the unknowns.** Each is a rule any level can use, with its tests in `SurfaceRulesTests`:
  - A start in a helicopter and down a rope (`RopeInDef`, `GameSim.RopeIn.cs`). A press of Use, Jump or Fire hurries it.
  - Fuel tanks and a pilot's mark on a helicopter (`HelicopterDef.TankHealth`, `PilotMark`, `GunScale`, `FightsFrom`), and ice it goes through (`IceSiteDef`, `GameSim.Ice.cs`): the hole, the sinking, the blast underneath and the geyser.
  - Snowmobiles with a driver and a man who shoots (`SledDef`, `GameSim.Sleds.cs`, `.SledWay.cs`, `Guards.Ride.cs`): stopped by the machine, or by the driver, when it goes straight on until it hits something.
  - Everything that comes can go by how many of an objective's devices are done (`AfterCount`), and the last of a set of devices has words of its own (`LastSays`): the QuillWorm.
- **30 Dec 2026, P1 and P2: the ground, the people, the mission.** Six builder files, `Levels/Surface*.cs`. Bots do everything in all six orders, and fight it through in one life at all three clearances (`SurfaceWholeTests`). What the bots found:
  - The great doors shut themselves again after four seconds. They stay open now.
  - Men and bots got in among the broken ice and never out. Each hole is a closed ring, and guards here count solid things first when they look for a way round (D-524).
  - With no launcher, rifles ran dry under a helicopter: cartridge boxes by the doors (D-522), and a second vest (D-521).
- **30 Dec 2026, P3: how it looks and sounds.** Aurora (`SkyDef.Aurora`, `AuroraView`), light snow, peaks, dressed roofs, parked planes with the Meridian's mark; the theme (`Music.Surface.cs`); 19 voice clips; the desk, the folder's page and the photograph. What the first pictures showed:
  - **The ride in started off the edge of the land,** where the player can't be carried, so they stood on the snow for three seconds. It now sweeps in over the field with its open door to the bunker, and the level check refuses such a start.
  - The men's navy coats came out black in this light. The cloth is painted lighter.
  - Indoors was too dark, and the relays' signs were cut off.
- **30 Dec 2026, P4: two hostile reviews, and Gavin's own play.** What they found and what was done is under "Feedback". The silos, hunting snowmobiles, and the planes' and missiles' models were made here.

## Feedback

**Gavin, 30 Dec 2026, while the reviews' fixes were being made** ◆

- "sorry a narrative update, can each relay end be a circular room with a hatch that biparts at the top and bottom with a gantry around it, they stay closed until station 2, when they all open at top/bottom and the topof a missile pokes its head out from below. theyre repurosed shafts that are circularly set as launch silos below, we will be working our way down/up and across these in the final mission in haven"
- "like the missiles move up after the hatch opens with a PA notice of launch silos opened, missile launch in 5 minus 15 minutes and counting. Hask comes over the PA, 'christ Eaglet, we're going to have to disarm these missiles'"

**Gavin, 30 Dec 2026, having played it as it was before those fixes** ◆

- "it actually played out quite well.Snowmobiules should try to close in on your as they sort of hang out in zones currently and onyl aggro if you get close. Can we do two snowmobiles in wave 2 vs 1. The general map is fine otherwise so far. The planes might need a bit of work"

How it is read ◇: wave 2 is the field after the first outpost, as in the brief's "phase 2 and 3".

How the silos are read ◇: "5 minus" is "T minus". The second relay to go out opens every shaft, whichever outpost it is in, so the player always sees one open in front of them. The count is said and not shown, and running out of it does not fail SURFACE.

| Gavin's words | What was done | Known by |
|---|---|---|
| "each relay end be a circular room with a hatch that biparts at the top and bottom with a gantry around it" | An eight-sided room at the end of each outpost, with a railed gantry round the shaft, and doors in two halves above and below | Seen, shut and open; tests |
| "they stay closed until station 2, when they all open … the topof a missile pokes its head out" | The second relay to go out opens all three. The doors go first and the missile comes up after, to a shudder | Seen; tests in every order |
| "with a PA notice", then Hask | Over the loudspeakers, and Hask straight after it, whatever else was waiting to be said | A test |
| "Snowmobiules should try to close in on your" | They hunt you over the whole field: at you, past you, round again. Each comes close at least four times in 100 seconds, from five places on the field, and none stands still | Tests |
| "two snowmobiles in wave 2 vs 1" | Two after the first outpost, and two more after the second | A test |
| "The planes might need a bit of work" | Drawn afresh: round bodies, swept T-tails, high wings, four covered engines, snow on the wings | Seen, from the window and beside them |

**Gavin, having played the finished mission** ◆: "holy crap that was amazing, yep its all good, all things check out. no checkpoint needed, covert will be hard but thats ok its what its for". Nothing to change.

### The reviews

One read the code, one judged it as played by its bots, stills and script. What they found, and what was done:

- **Snowmobiles** jumped to the start of their round when the gunner was shot on the way in; a blast beside a hole took the hole away; Agent was told to survive a stand it doesn't have. Mended.
- **Gavin's Haven line** was split up, or its second half lost. Its halves now follow one another wherever you are, after a line about the planes that every clearance hears at the window.
- **Lines** praised a helicopter going "through the ice" while it was in the air, and let you in at shut doors. They wait for the thing itself.
- **The outposts** were three alike in blue container steel, every door marked 13. Each has a colour, a number, a snowed roof and a dish; the quarters are plain panel; the helicopters are in arctic paint.
- **The mission ended on the doorstep.** It ends well inside.
- **"Watch it"** was on screen in five fight pictures of six: once in 25 seconds now, on every level.
- **The last helicopter** took too long for how little it showed: its tanks take 340 and not 460.

Found while mending those: a wrecked snowmobile could hold you for good against a snowdrift, or shut you in an outpost by lying in its door. It lets you by now.

A third review read only the code written after Gavin's own play. All seven of its findings are mended:

- **Gavin's Haven line** could be missed by walking straight through to the relay, and the launch notice could cut it off half way. It now begins for anybody who crosses the gallery, and the notice lets Hask finish (D-541).
- **The hunting snowmobiles** still hung about: one circled off away from you for ever, and one with its nose in a corner stood for up to four seconds. In a test from five places on the field, one machine never came by in 100 seconds. Now each comes by at least four times, and none stands still.
- **They drove their noses into walls** along the edges of the field, and through wrecks. They keep clear of both.
- **A wreck** was left standing on open water. It goes down with the ice (D-542).

## Result

SURFACE is playable from start to end: `--bay surface`, or the desk. `--worked relay.one,relay.two` begins with the silos open.

- **Bots that never take cover** finish it in one life 18 times in 24 (average, Agent), 9 in 24 (good, Secret) and 20 in 24 (near-perfect, Covert). None is ever stuck, in any of the six orders.
- **Drawing:** over both triangle budgets; at worst 4.8 ms of the 16.7 a frame has (D-526, D-540).
- **Looked at in stills:** the ride in, the field and lake, the three outposts, the silos shut and open, the missile, the planes from the window and from beside them, the control room, a helicopter, a snowmobile chase from a distance.
- **Not seen:** anything moving; a snowmobile close up; the hole in the ice after a helicopter goes through; a parka close up.
- **Not heard:** any of it: the theme, the voices, the geyser.
- **Every feel number is a first guess.**

Worth judging by feel:

1. The snowmobiles: do four of them coming at you frighten, or only annoy?
2. The last helicopter, and the crash through the ice.
3. The silos opening, and whether the notice and Hask land.
4. The ride in and the rope.
5. Secret Agent, which is the hardest for the bots.
