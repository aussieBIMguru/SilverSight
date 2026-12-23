# R12: Mission loop

*Started 23 Dec 2026 · Milestone M7 · Unattended · Status: Building*

Started straight after R11's build, **before Gavin has signed off the engine or used the designer**, on his instruction (D-120). If his play of R10 or R11 changes the ground, parts of this are redone.

## Goal

The rig becomes a mission: a briefing, a list of objectives that differs by difficulty, crew held hostage, a wrist computer to check it all on, an exit, and a results page. And the people on it stop all being the same man.

## Settled questions

Unattended, so each of Claude's is a default Gavin can overrule (D-123).

| Question | Answer | By |
|---|---|---|
| What must it do? | BRIEF §9, §10 and §11's wrist computer and results; CAMPAIGN's difficulty table | Gavin and Claude |
| Where does a mission live? | In the level: `LevelDef.Mission`, so one file is one mission and the designer and `--level` need nothing new. BRIEF §7's folder of several files can come when briefings grow pictures. | Claude |
| What is an objective? | Data: a kind, what it is about (a room, an item, a device, a group, a figure), the lowest difficulty it applies to, and optionally another objective it waits for or lasts until. The sim works out done and failed each step from its own state; nothing is scripted. | Claude (BRIEF §10) |
| Which kinds? | All eleven of BRIEF §10. Each has a test that completes it and, where it can fail, one that fails it, at each difficulty. | Claude |
| Rules of engagement (Gavin, 23 Dec: fail on innocents, on any kill, on being caught; licence to kill by radio) | They are **Avoid** objectives with a rule (harm no civilian, kill nobody, no alarm, never seen) that can last **until** another objective is done; when it lifts, a radio line says so. "Licence to kill" is a kill-nobody rule that lasts until you reach a place. | Claude, from Gavin's idea |
| Does failing end the mission? | No (BRIEF §10): you can carry on, and the exit tells you what is left or what was lost. Dying does. | BRIEF |
| The wrist computer | The pause screen becomes it: pages for objectives, briefing, what you carry, your state, and the test bays and settings the pause menu holds now. Drawn on the HUD's own picture as a forearm and a chunky screen; the view dropping to a modelled arm is left for the polish round. | Claude |
| Hostages | BRIEF §9's states. On the rig: crew held in two places, one pair with a captor. Each is set to follow or to run for the exit. | Claude |
| Civilians | People who never fight: they cower or run when they see a gun or hear a shot. Harming one counts. "Some help if you don't point a gun at them" is left for the missions that need it. | Claude |
| More looks (Gavin, 23 Dec: "not everyone is a dude"; "plan the looks to suit and cover all of those levels") | **Planned first**, in [`LOOKS.md`](../LOOKS.md): one table of bodies, outfits, faces and hats covering all twelve missions and the rig. Built in this round: the second body (a woman), the dress as its own shaped part, and the outfits the rig's mission uses. The rest are drawn as their missions are built, from the table. | Gavin; plan by Claude |
| How is balance checked? | CAMPAIGN's rule: the bot plays the rig's mission at three skills; average usually wins on Agent, good sometimes on Secret Agent, near-perfect only on Covert Agent. Measured and reported; **what the numbers say goes to Gavin, they are not tuned to pass.** | CAMPAIGN |

## In scope

Mission data and objectives; stats and results; hostages and civilians; the second body and new outfits; the wrist computer; the rig's mission at three difficulties; the bot playing it; the designer able to set a figure's look and role and a level's objectives.

## Out of scope

The dossier, title and menus (R14). Saved progress and unlocking. Music. Handler portraits. Civilians who help. Target-time cheats. Any campaign mission.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Looks: the plan, then the second body | `LOOKS.md` covers every mission. A woman's body and a dress draw, with hit zones that follow them; a still shows her beside a guard. | Done |
| P1 | Objectives and stats | `MissionDef` in the level; every kind completes and fails by test at each difficulty; waits-for and lasts-until; the exit; time, accuracy, hit split, kills and knock-outs counted apart. | Done (Rescue comes with P2) |
| P2 | Hostages and civilians | BRIEF §9's states, the captor's clock, freeing by hold-to-use, following, running for the exit; civilians who cower and run. Tests for every change of state. | Done; civilians cower but don't run |
| P3 | Wrist computer and results | Pause shows objectives, briefing, kit and state; the end shows results or what failed. Stills of each. | Done; two of six pages seen |
| P4 | The rig's mission | Objectives for the three difficulties and crew held hostage on the `all` bay; the bot plays it at three skills; the numbers are in this file. The designer can set looks, roles and objectives. | |
| P5 | Wrap-up | Play-test sheet, handover, backlog. | |

## Watch for

- **Engine before game** was the rule until M5 was signed off, and it has not been. This round is the mission *loop* on the test rig, not a mission: no story, no campaign level.
- Hostages are what the brief says sets the game apart. A hostage who blocks a doorway or wanders into fire will be hated at once.
- The sim stays seeded and allocation-free in steady play: objectives are checked every step.
- A new body must not break the rule that hit zones follow what is drawn.
- `STORY.md` and Gavin's ◆ missions are not changed here. `LOOKS.md` only plans who wears what.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

**Start, 23 Dec 2026.** Baseline: 0 warnings, 947 tests pass (one measurement skipped by design), `.\dev.ps1 check` green, tree clean at `bc18eb7`.

**P0, 23 Dec 2026: the looks plan, the second body, the skirt.**

- [`LOOKS.md`](../LOOKS.md): who appears in each of the twelve missions and on the rig, and what they wear: two bodies, about thirty-five outfits, twelve hats, twelve faces. Nearly all still to be drawn; three questions for Gavin at its foot.
- **A second body.** `Skeleton.For(build, skirt)`: a woman has the same joints at the same heights as a man, so every pose and clip fits her unchanged, and is narrower everywhere. All widths are first guesses.
- **The skirt is a part of the body**, like the hat: `BodyPart.Skirt`, hanging from the hips, knee-length or long. It is drawn in the outfit's cloth and **hit where it is drawn**, as a limb. A build without one has nothing there to draw or hit. It swings half-way with the mean of the two thighs, so a kneel doesn't leave the knees through the cloth and a stride leaves it hanging straight. A long coat's skirts are the same part, on either body.
- **Outfits say more:** which body, the skirt, bare or coloured arms and legs, a hat's own shell, and long hair as a shaped piece (a knot, or a bob). Five new ones: `crew`, `crew_woman` (orange overalls, hard hat), `coat_woman`, `coat_man` (white coat to the knee), `evening_dress` (long, green, bare arms). Twelve new textures, all painted in code.
- Each figure is hit on its own build (`Figures.SkeletonOf`).
- **Seen as stills** (`--bay deck`): the four of them lined up on the deck beside the officer. They read apart from the guards at once by colour and outline. The white coat's skirts were too wide, like an apron, and were narrowed after looking; **not looked at again since.** Not seen: any of them moving, kneeling or falling, and so whether legs come through a skirt.
- The woman is as tall as the men, which is what lets one set of poses serve; if that looks wrong in play, a shorter build needs its clips' hip heights scaled.

43 more test cases, 990 in all: 7 new ones for bodies and skirts, and the texture checks now running over twelve more textures. `.\dev.ps1 check` green.

**P1, 23 Dec 2026: objectives and stats.**

- `Sim/World/MissionDef.cs`: a mission is data in the level (`LevelDef.Mission`): a title, a briefing, and objectives. An objective is a kind, the ids of what it is about, the easiest difficulty it applies on, and optionally an objective it waits **after** or a rule lasts **until**, and a radio line.
- `Sim/Missions/Mission.cs` (+ `.Judge`): the sim looks at each open objective once a step and works out done or failed from its own state. It changes nothing in the world. All eleven kinds of BRIEF §10 except Rescue, which waits for hostages (P2): Reach, Collect, Use, Open, Disable, Destroy, Protect, Avoid, Eliminate, Capture, Escape.
- **Rules of engagement** (Gavin's idea) are Avoid objectives: no alarm, never seen, kill nobody, harm no civilian, touch nobody. A rule can last until another objective is done, and then lifts with a word on the radio: that is "licence to kill".
- A failed objective doesn't end the mission; the way out says "the mission has failed", or how many are still to do, once each time you reach it. With everything done it ends the mission.
- `MissionStats`: time, shots (one per pull of the trigger), hits and where they landed, kills and knock-outs apart (someone knocked out and then killed is one kill), alarms, civilians harmed, whether you were seen.
- **Who killed him?** The sim's "figure down" doesn't say. The mission watches every figure's health itself, and a guard's round that strikes a figure is noted, so a guard shot by another guard is not your kill. **A blast is always counted as yours**, whoever threw it: blasts carry no owner. Practice targets and the drill hall's dummies count for nothing.
- Three new events (objective done, objective failed, mission complete) for the HUD and sound to pick up.
- Steady play still allocates nothing with six objectives being watched (a test).

Found by the tests, before it could be played: a mission made only of rules completed itself in the first step (nothing was left to do); and a rule that lasts until the last objective was settled silently by the mission ending, so its radio line was never said. Both fixed; things to do are now judged before rules.

26 new tests, 1016 in all.

**P2, 23 Dec 2026: hostages and civilians.**

- `Sim/Actors/People.cs` (+ `.Walk`): everyone who is neither a guard nor a practice target. A figure is one by its `Role` in the level; a hostage may name the guard who holds them and whether, once freed, they follow or leave alone.
- **Hostage:** held (kneeling, hands behind) → freed by holding Use beside them for 1.5 s → following a few paces behind, running to catch up, or making for the way out alone → safe in an exit room. A shot within 14 m drops them to the floor with their arms over their head; 3.5 s of quiet, or Use beside them, gets them up.
- **The captor is a clock.** When he has seen you for certain, or the alarm rings, he shouts, turns on his hostage and counts: 4 s, 6 s on Agent. He does nothing else while he counts, so it is a real window. Knock him out, kill him or get his hands up and she lives; he doesn't start again. If the count ends he shoots, and **it is his kill, not yours**.
- **A follower never blocks you:** the player walks through her. She is still solid to guards and holds doors open.
- **Civilian:** carries on until a gun is pointed their way within 8 m in plain sight, or a shot goes off near; then cowers. Harming one is counted, and breaks the rule against it.
- Help with the aim never pulls onto a hostage or a civilian; bullets still hit them.
- They walk by the guards' own rooms, portals and route planner, open unlocked doors, climb steps, and wait at a locked door for you.
- The Rescue objective: done when enough are safe, failed when too many are dead for that.
- Two new poses, `held` and `cower`. **First guesses, never seen.**

**Left out of BRIEF §9, for the backlog:** stopping when you hold up; hiding behind you in a fight; civilians who run, or who help if you don't point a gun at them; a status icon on the HUD; a limit on losses set per mission (the Rescue count does that job).

14 new tests, 1030 in all. A follower on the move allocates nothing.

**P3, 23 Dec 2026: the wrist computer and the results.**

- `Game/Hud/WristComputer.cs`: pausing (Esc, or Start on a pad) now opens it. Five pages turned with A and D: **objectives** (each marked open, done or failed; one that waits isn't listed until it is given), **briefing**, **kit**, **status** (health, armour, the clock, the count so far), and **menu**, which is the pause menu as it was: resume, start again, the test bays, difficulty, time of day, quit. It opens on the objectives when there are any, on the menu when there are none.
- Drawn as a thick-cased screen on a forearm, green on black, with health and armour as two columns of blocks. **The view does not drop to a modelled arm:** that is left for polish.
- `MissionReport`: when the mission is complete the sim stands still under a results page: difficulty, time against the time to beat, shots, accuracy, hits by head, body and limb, kills, knock-outs, alarms, hostages; and a remark for nobody killed, never seen, target time beaten. Enter plays it again.
- A hostage's "free" prompt shows on the HUD where a device's would.
- `--wrist <page>` opens paused on a page, for a picture.
- **Seen as stills,** with made-up state: the objectives page and the results page. Both read clearly. **Not seen:** the other four pages, turning them, or either page over a real finished mission.
- Found by a test: the line saying the mission had failed was wider than the screen. Shortened.

8 new tests, 1038 in all.

## Feedback

## Play-test sheet

## Result
