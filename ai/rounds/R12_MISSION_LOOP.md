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
| P0 | Looks: the plan, then the second body | `LOOKS.md` covers every mission. A woman's body and a dress draw, with hit zones that follow them; a still shows her beside a guard. | |
| P1 | Objectives and stats | `MissionDef` in the level; every kind completes and fails by test at each difficulty; waits-for and lasts-until; the exit; time, accuracy, hit split, kills and knock-outs counted apart. | |
| P2 | Hostages and civilians | BRIEF §9's states, the captor's clock, freeing by hold-to-use, following, running for the exit; civilians who cower and run. Tests for every change of state. | |
| P3 | Wrist computer and results | Pause shows objectives, briefing, kit and state; the end shows results or what failed. Stills of each. | |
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

## Feedback

## Play-test sheet

## Result
