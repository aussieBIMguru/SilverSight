# R56: SURFACE

*Written 30 Dec 2026 · Milestone M17, Act Two mission 15 ◆ · Unattended · Status: Building · After R55*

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
| P4 | Two hostile reviews, fixes, write-up | Findings dealt with | |

## Risks

- **Open ground with no cover** is how helicopters and snowmobiles kill unfairly. Cover every few strides, and the fight comes to the player.
- **Any order** means every count, line and wave has to work in six orders, and the bots must play more than one.
- **Long sight lines over the whole field:** watch the drawing budget.
- **A boss that can wander off, hide or be stuck** would hold the mission for good.
- **SUMMIT and ESCAPE** are snow too: this is wide, open and lit by the sky.

## Done when

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] It can be done from start to end on each clearance, and in every order of outposts (by bots)
- [ ] No stage can be skipped, and none can stick
- [ ] Each boss can be brought down by its tanks and by its pilot
- [ ] A snowmobile can be stopped by the machine and by its driver
- [ ] Every line has a clip that is found
- [ ] Seen on screen, or listed as not seen
- [ ] HANDOVER, DECISIONS, BACKLOG, ACT2 and ACT2_STORY are current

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

## Feedback

## Result
