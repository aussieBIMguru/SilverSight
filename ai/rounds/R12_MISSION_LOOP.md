# R12: Mission loop

*Started 23 Dec 2026 · Milestone M7 · Unattended · Status: Play-test (built 23 Dec 2026; nobody has played it)*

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
| P4 | The rig's mission | Objectives for the three difficulties and crew held hostage on the `all` bay; the bot plays it at three skills; the numbers are in this file. The designer can set looks, roles and objectives. | Done |
| P5 | Wrap-up | Play-test sheet, handover, backlog. | Done |

## Watch for

- **Engine before game** was the rule until M5 was signed off, and it has not been. This round is the mission *loop* on the test rig, not a mission: no story, no campaign level.
- Hostages are what the brief says sets the game apart. A hostage who blocks a doorway or wanders into fire will be hated at once.
- The sim stays seeded and allocation-free in steady play: objectives are checked every step.
- A new body must not break the rule that hit zones follow what is drawn.
- `STORY.md` and Gavin's ◆ missions are not changed here. `LOOKS.md` only plans who wears what.

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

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

**P4, 23 Dec 2026: the rig's mission.**

- `Sim/Levels/HalcyonRig.Mission.cs`: the `all` bay is now a mission, "Halcyon Platform". Two of the crew are held in the mess (one with the mess guard as his captor), the rig's doctor is in the control room, and the helipad is the way out. Only the `all` bay has it; the other bays are still just places.

| Objective | Agent | Secret Agent | Covert Agent |
|---|---|---|---|
| Copy the shipping files | ✔ | ✔ | ✔ |
| Get the crew to the helipad | ✔ | ✔ | ✔ |
| Harm none of the crew | ✔ | ✔ | ✔ |
| Take the ledger from the vault safe | | ✔ | ✔ |
| Destroy the wing's generator | | ✔ | ✔ |
| Raise no alarm before the files are copied | | | ✔ |
| Reach the helipad | ✔ | ✔ | ✔ |

- **The bot plays it.** `RigBot` gained two jobs: on the way out it goes by the mess and frees whoever is still held, then waits on the helipad for them. It does the whole route whatever the difficulty asks for.
- **What it found, twice, before anyone could play it:** freed crew stopped their usual few paces behind the player, so with the player standing on the helipad they waited on the ramp below it and were never counted safe; and two followers stood in exactly the same spot. Now a follower comes all the way in when the player is at the way out, followers keep apart from each other, and someone who is safe walks on clear of the way in. Each has a test.
- **The designer** can now set what a figure wears (any outfit), whether they are a posed figure, a civilian or a hostage, who holds a hostage and whether they follow; and, with nothing picked, the level's mission: title, time to beat, briefing, and each objective's wording, kind, targets, starting difficulty, what it waits for, and for a rule what it forbids and until when. The checker reports an objective about something the level hasn't got, a rescue with no hostages, hostages with nowhere to be safe, a captor who isn't a guard, and an outfit that doesn't exist. **Seen as stills:** the mission panel on the rig, and a hostage picked with the pretend pointer. Nobody has typed in it.
- `LevelDef.cs` was split (it had been over the size rule since R10): what can be carried and used is now `LevelDef.Gear.cs`.

**Measured, 23 Dec 2026: the bot on the rig's mission, twelve seeds each, by day.** "Mission" is every objective for that difficulty and the helipad; "route" is only reaching the helipad with the route's jobs done.

| Style | Skill | Difficulty | Mission | Route | Died | Crew out | Seconds | What failed |
|---|---|---|---|---|---|---|---|---|
| Loud | average | Agent | 8 | 11 | 0 | 20 of 24 | 113 | crew ×2, harm ×1 |
| Loud | good | Agent | 10 | 12 | 0 | 22 of 24 | 100 | crew ×2 |
| Loud | near-perfect | Agent | 9 | 12 | 0 | 21 of 24 | 77 | crew ×3 |
| Loud | average | Secret | 1 | 1 | 10 | 2 of 24 | 54 | crew ×2 |
| Loud | good | Secret | 8 | 8 | 2 | 16 of 24 | 98 | |
| Loud | near-perfect | Secret | 6 | 11 | 0 | 17 of 24 | 73 | crew ×5 |
| Loud | good | Covert | 0 | 0 | 12 | 0 | 35 | quiet ×8, crew ×1 |
| Loud | near-perfect | Covert | 0 | 12 | 0 | 23 of 24 | 76 | quiet ×12, crew ×1 |
| Quiet | near-perfect | Secret | 12 | 12 | 0 | 24 of 24 | 125 | |
| Quiet | near-perfect | Covert | 10 | 12 | 0 | 23 of 24 | 128 | quiet ×1, crew ×1, harm ×1 |

What it says, against CAMPAIGN's rule (average usually wins on Agent, good sometimes on Secret Agent, only near-perfect on Covert Agent):

- **The rule holds as measured:** average on Agent 8 of 12; good on Secret Agent 8 of 12; on Covert Agent only the near-perfect player wins, and only by going quietly (10 of 12). Nothing was tuned to get there.
- **Covert Agent can't be won loud at all,** because of the alarm rule. That is the intent, and it reads clearly in the table: the best loud player reaches the helipad every time and fails the mission every time.
- **Going in loud costs the crew.** When the alarm rings the captor turns on his hostage, and by the time a loud player gets back to the mess it is over: that is nearly every "crew" failure. A better shot loses *more* hostages on Secret Agent (5 of 12 runs) than a worse one, because he survives long enough to raise the alarm. The clock is doing what BRIEF §9 asks; whether six and four seconds are the right lengths needs a hand on the mouse.
- **The gulf R10 found is still there:** an average player dies 10 times in 12 on Secret Agent, before reaching the wing. Nothing in R12 changes the fight.
- **A whole mission takes the bot about two minutes.** A person will take several times that, but the rig is small for a mission; the time to beat (8 minutes) is a guess.
- The bot does every job on the route even on Agent, where two of them aren't asked for, and it frees the crew last. A person choosing their own order may find it easier or harder.

- **A fault from R11, found while writing the guide:** dying while playing a level from the designer started the rig, not that level, and "play it again" from the results would have done the same. Both now start the designed level again. This is window code and has **no test**; it has not been tried.

16 new tests, 1054 in all; `.\dev.ps1 check` green; `artifacts/smoke.png` looked at (the corridor, unchanged).

## Feedback

## Play-test sheet

`.\dev.ps1 run -- --bay all` (add `--difficulty agent` or `covert`; the middle one is the default). About forty minutes. This is on top of R10's sheet, which is still open: R10 asks whether the fight and the sneaking are any good; this asks whether having something to *do* is.

**Nobody has played this.** The bot has, and can only say that it can be done.

| # | Try | Tell me |
|---|---|---|
| 1 | Press Esc on the dock. Turn the pages with A and D. | Does the wrist computer tell you what you need at a glance? Is anything missing from it? Is "5 to do" the number you'd expect? |
| 2 | Play it on Agent however you like. | Did you always know what to do next without the wrist computer? Did the lines that appear when an objective is done say enough, and stay long enough? |
| 3 | Go to the mess quietly and free the crew (hold E beside each). | Does 1.5 seconds feel right? Is it clear which one you are freeing? |
| 4 | Walk about with them behind you. Go through doors. Stop suddenly. Turn round and walk back through them. | Do they ever get in the way? Do they keep up? Does walking *through* them look wrong? |
| 5 | Fire a shot with them following. | Do they drop quickly enough? Is 3.5 seconds on the floor too long when you want to move? Did you find you could hurry them with E? |
| 6 | Let the mess guard see you, then try to save his hostage. | **The captor's clock.** Did you understand what was happening? Is the shout enough warning? Is four seconds (six on Agent) a real chance, or over before you can act? |
| 7 | Reach the helipad with things left undone, then with everything done. | Is "not yet: 2 still to do" enough? Is the results page what you want to see? What is missing from it? |
| 8 | Fail something (raise the alarm on Covert; shoot one of the crew) and carry on. | Is it right that the mission goes on? Would you rather be told to start again? |
| 9 | Covert Agent: "raise no alarm before the files are copied". | Is that a fair thing to ask on this rig? Did the radio line when the rule lifts make you feel let off the leash? |
| 10 | Look at the people: `--bay deck` for the line-up; the crew kneeling in the mess; the doctor in the control room. | Do they read as not-guards at once? Is the woman's build right beside the men's? Is the dress good enough to people an embassy with? Does the kneel look like a kneel? |
| 11 | `.\dev.ps1 edit` on a level of your own: give a figure a role and an outfit; with nothing picked, add two objectives; F5. | Could you make a small mission without asking me anything? |
| 12 | **What would make this feel like a mission and not a checklist?** | Everything. |

**Feel numbers, all first guesses:** `People` (freeing 1.5 s; the count 4 s and 6 s; follow gap 2.2 m, catch-up 6 m; walk 2.4, run 4.4 m/s; fright at 14 m for a shot and 8 m for a gun; 3.5 s on the floor); the woman's widths and the skirts in `Skeleton.Create`; the time to beat in `HalcyonRig.Mission.cs`.

## Result

**Built on 23 Dec 2026; waiting for Gavin to play it.** The rig is a mission with a briefing, objectives that grow with the difficulty, crew to rescue, a wrist computer, a way out and a results page; and the people on it are no longer all one man. A bot completes it at every difficulty, and the campaign's balance rule holds as measured.

**Three things only a person can say:** whether hostages are a pleasure or a chore (the brief says they are what sets the game apart); whether the captor's clock is fair; whether a list of objectives feels like a mission.

**Not seen or heard by anyone:** anyone following, cowering, being freed or shot; the kneel and the cower in motion; four of the wrist computer's six pages; the results page over a real finished mission; a skirt on someone walking. No sound was added: objectives done and failed and the radio line are words on the screen only, and the captor's shout is whatever the guards' voice already does with a shouted line.

**Left out, in the backlog:** the rest of BRIEF §9's hostage behaviour (stopping when you hold up, hiding behind you, civilians who run or help, a HUD icon); the forearm as a modelled arm; sounds and a handler's portrait for mission lines; the other thirty outfits in `LOOKS.md`; whose blast it was.

**Decisions:** D-123.
