# R24: JUNGLE

*Started 24 Dec 2026 · Milestone M11 (mission 8 ◆) · Unattended · Status: Play-test*

## Goal

Case 8 on the desk is playable: up a river alone to the back of a camp, a charge on the inside of its gate, and then a fight across the camp beside six commandos, ending on the story's staged moment. A base level, as ARCHIVE was: walkable, completable on each clearance, peopled, tested. Balance is a guess.

## Settled questions

From [`proposals/SHIPYARD_JUNGLE_OPTIONS.md`](../proposals/SHIPYARD_JUNGLE_OPTIONS.md), "Settled with Gavin". His asking: "design the level afterwards as ill leave you unattended for a few hours at least".

| Question | Answer | By |
|---|---|---|
| Layout | "A: up the river, then the gate (Recommended)" | Gavin |
| Commandos | "Six who push with you (Recommended)": they advance when you do, shoot what they see and can die; losing them never fails the mission | Gavin |
| The betrayal | "Mission ends on it (Recommended)": no fight, no way out | Gavin |
| How far unattended | "Build SHIPYARD and JUNGLE (Recommended)" | Gavin |

`CAMPAIGN.md`'s objectives for mission 8 are his (◆) and are used as written: Agent, blow the gate and find the plans; Secret adds, free the scientists and plant a charge on the radio mast; Covert adds, destroy the anti-air guns.

## In scope

The level, its mission on three clearances, the engine rules it needs, its people and their looks, textures, theme, dossier, site photo, radio lines in the Chief's voice, tests.

## Out of scope

Balance. `STORY.md`, `CAMPAIGN.md`, `LOOKS.md`, HANDOVER, KICKOFF, BACKLOG and DECISIONS (not edited). The story dossier's page for this mission (see "Short of what was asked").

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Engine rules: a barrier only a blast shifts, fighters on the player's side, a staged end | Each has a test | Done |
| P1 | The land: river, falls, rock, palisade, camp, hill | Builds with no problems; the checker passes | Done |
| P2 | People, the mission, tests through both halves | The whole mission is done on each clearance by a scripted player | Done |
| P3 | Looks and sound: textures, outfits, theme, voices, dossier, photo | Seen in stills; clips made | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the session that merges this)

## What was built

**The place** (`--bay jungle`, case 8). 200 by 92 metres, at first light, in mist.

- **The river.** A landing at its mouth with a dugout, then three stretches of bed between rock banks: the lower gully with a log bridge over it and a gap up to the track; the falls, where the ground climbs 3 m either side of a rock (open water to the south, a roofed cave to the north); the upper gully, with the camp's water pipe and a drain through the rock into the camp.
- **The track.** From the west edge to the gate, through the trees: a checkpoint with a hut, a pole and a lantern, and a lorry.
- **The camp.** A palisade on three sides and the river's rock on the fourth. Inside: a gate with two towers and their sweeping lights, a command hut (the plans, an alarm button), a generator shed (the generator, a breaker, fuel), a bunkhouse (the men an alarm brings), cages of wire with three scientists, two gun pits under nets, a flagpole, lanterns with dark between, crates.
- **The hill.** East of the camp and 3 m above it: the radio mast, its guard's shelter, and a path down to a wicket in the palisade's east side.
- **Ways in:** the drain, or the hill and the wicket. The gate opens only to a charge set on its inside.

**The mission.**

| Clearance | Objectives |
|---|---|
| Agent | Blow the gate, from inside; find the plans; take the camp |
| Secret | adds: free the scientists; plant a charge on the radio mast |
| Covert | adds: destroy the anti-air guns |

Four charges are issued, with a silenced pistol, a knife and three grenades. The detonator is the Gadget button and sets off every charge waiting. A rifle is under a tarpaulin in the upper river.

**People.** Twenty soldiers on duty (river 3, track 3, hill 2, camp 8, gun crews 4), six more in the bunkhouse for an alarm, three scientists, six commandos.

**Also:** 24 textures, four outfits, its own theme, a birdsong effect, three radio lines in the Chief's voice, the site photo, a dossier with notes from Marsh and Quill.

## Engine rules added

All numbers are first guesses. Each has a test in `JungleRuleTests`.

| Rule | What it does |
|---|---|
| `LevelBuilder.Barrier` | A prop that bullets do nothing to and a blast takes away for good: the gate's leaves, the guns. `Destroy` objectives already knew how to ask for a prop gone. The level check and the walk-flood test let a barrier stand in an opening |
| `MissionDef.Allies` (`AlliesDef`), `FigureRole.Ally` | Fighters on the player's side. Nowhere until a named objective is done, then they come in and hold lines of pads in turn, taking the next when the player has come within 7 m of its middle, one line at a time with 4 s on each. Each shoots the nearest soldier he can see within 34 m (0.9 s a shot, 42% aimed true); a soldier with no sight of the player and an ally in view turns on the ally (1.4 s a shot, 14% true). Every shot is an ordinary ray. An ally holds his fire with the player, or anyone not a soldier, in his line. They take 180 where a soldier takes 100. What they do is not counted as the player's doing; what happens to them breaks no rule |
| `MissionDef.Finale` (`FinaleDef`), `ObjectiveKind.Finale` | A mission that ends on a staged moment. When everything else is done and nobody has been after the player for 3 s (or 25 s have gone by), every soldier left standing gives up; 4 s later nothing the player presses does anything and the allies' guns come round; at 7 s the line is said; at 12 s it is over and the mission is complete. With an objective failed it never begins |
| `MissionDef.RadioVoice` | The voice a mission's radio lines are said in, where it is not the usual handler's: here the Chief's, treated as a radio |

## Short of what was asked

- **The whole-mission runs are with the camp's soldiers absent.** They show both halves can be done on each clearance; they say nothing about whether it is hard. With the soldiers live, only the fight between the two sides has been tried (a minute of it: the commandos fired 280 times, nine soldiers went down, three commandos were left standing, with the player far away).
- **"Cover to cover" is lines of pads**, four of them, not cover they find for themselves. They stand in the open on their line.
- **The gun towers are lights, not guns.** A tower is four legs and a cab that is only looked at, with a sweeping spotlight; nobody stands in it. A man up a tower needs a room up a tower.
- **The log bridge is only looked at.** The track does not cross the river; the bridge carries a path nobody walks.
- **The cave behind the falls is a roofed lane**, not a cave: the same climb as the open side, with rock over it.
- **The river is not deep and has no current**, and nobody is slowed in it.
- **Foliage is boxes of cut-out leaf.** Tree crowns, ferns and vines are looked at and stop nothing, sight or bullet; only trunks, undergrowth clumps, boulders and crates are cover.
- **The ending has no picture of its own.** The level goes silent, birds, the soldiers' hands go up, the commandos turn and aim, the line is said, and the mission completes into the usual report. There is no fade on her voice, and the story's scene after it is not built.
- **The commandos' sergeant is not anybody**, and the story's fair clue (no unit badges, a sergeant who won't give his name) is only in how they are dressed and in Quill's slip.
- **THE STORY has no page for this mission.** The evidence (`jungle.manifest`, on the track by the lorry) is in the level and is named in `StoryBook.EvidenceItem`, but the written page for mission 8 is not, since mission 7's comes before it.
- **Nothing warns the player off raising the alarm before the gate.** CAMPAIGN has no such rule for this mission, so none was added.
- **"No kills", "Never seen" and "No alarm" are not offered as badges here.**

## Written by Claude, for Gavin to check

`STORY.md` gives this mission its turn, its clue and its last line. The rest is mine, in the voices STORY gives for act 2 (Hask's notes gone, the Chief warm, Marsh careful):

- The field order's three paragraphs, including "I am sending you because I trust you to come back."
- Marsh: "Mr Hask's desk has been cleared. I was not asked to do it and I was not told why. Do be careful whom you thank for things."
- Quill's slip, ending "The section's kit is not mine and I was not shown it."
- The radio: "That's the gate. They're coming in. Go forward and they'll go with you." and "You have them. Well done. Hold on there."
- The screen's words: "THE GATE IS DOWN: THE COMMANDOS ARE COMING IN", "THE CAMP HAS FALLEN".
- The briefing says the plans are for "the weapon the shipyard's crates were for", which leans on mission 7's turn.

## Progress log

- **P0 to P2** (commit `2ad1bcd`): the three rules, the level in four files (`Jungle.cs`, `.Camp.cs`, `.Dressing.cs`, `.People.cs`, 800 lines), `JungleTests`, `JunglePlayTests`, `JungleRuleTests`. 79 rooms, 734 props, 35 figures. Surprises: soldiers only made `Absent` seemed still to stand in a scripted player's way on their rounds (not run to ground), and the reserves came out of the bunkhouse when the gate went, so the tests take soldiers out by another road; a turned prop reaches outside its own box and has to be given room; and lines taken "when the player is nearer the next than the last" all fell at once in a camp this small, so they are taken one at a time.
- **P3**: textures, outfits, theme, birds, voices (3 new clips), dossier, photo, case 8, `RadioVoice`. `.\dev.ps1 check` green: 0 warnings, 1951 tests pass, one skipped by design, smoke OK.

## Seen and not seen

**Seen in stills:** the landing; the lower gully; the falls; the upper gully; the track with its trees and the checkpoint; the gate and its towers from the track; the camp from inside the gate and from the command hut's front; a gun pit under its net with its crew; the cages; the hill with the mast through the trees; the command hut's inside with the plans on the table; the dossier's first spread with the site photo; the desk with case 8.

**Not seen:** anything moving. The gate going. The commandos at all, in or out of the gate. The ending. The tower lights sweeping. The cave from inside. The drain. The generator shed and the bunkhouse inside. The scientists' faces. The manifest. The dossier's later pages.

**Not heard:** the theme, calm or tense. The birds. The three radio lines.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| R24 | How is the gate opened "for good"? | The leaves are props a blast takes away (`Barrier`), not a door. The objective is the leaves gone | Nothing new in doors, locks or routes; a `Destroy` objective already asks for a prop gone |
| R24 | How do the commandos and the soldiers fight? | The sim runs it: each side's nearest visible man, shots as ordinary rays through the guards' own shot list. A guard has no mind for allies; he holds on one only while he has no sight of the player | Small and beside the guard's thinking, not in it; a guard's whole mind is about the player |
| R24 | When do the commandos go forward? | By lines of pads, the next taken when the player comes within 7 m of it | "They go forward when you do"; they never lead |
| R24 | Can a commando be shot by the player, and does it matter? | He can. It breaks no rule and is counted nowhere | Gavin: losing them never fails the mission |
| R24 | What ends the mission? | A `Finale` objective, given when the gate goes, done when the staged moment has played. There is no way out | Gavin: "mission ends on it" |
| R24 | What if something has failed? | The staged end never begins, as a way out never counts with something failed | The same rule as every other mission |
| R24 | The towers | Lights with nobody in them | A man in a tower needs a room there; left for a second pass |
| R24 | Who is on the radio? | The Chief, in her own voice (`RadioVoice`) | STORY: from mission 7 she has the radio herself |
| R24 | Sight | 26 m for this mission's soldiers, and footsteps carry 0.8 as far | Mist and a river; the level is too bright for darkness to hide anyone |
| R24 | Badges | Never seen, No alarm and No kills are not offered | Nobody storms a camp unseen or quietly |
| R24 | A rule against the alarm before the gate? | None | CAMPAIGN ◆ has none for this mission |

## Feedback

### First play, 24 Dec 2026

Gavin: "how do i blow the charges in jungle, the level feels quite sparse, probably needs some longer leadup zones with soldiers to kill, some coming at you etc. actively, it feels too easy currently and i could place charge on gate and the 2 boilers but not the one inside and no way to detonate as well. the rescued scientists wait at the gate before its open so would get blown up too". Then: "maybe detonator is an item? having a macro key seems silly". And: "some odd trees and sparse texturing/static water texturing that looks a bit ugly" (to the backlog, for the hostile review of the next few levels).

| Point | What was wrong | What was done |
|---|---|---|
| No way to detonate | The detonator was the Gadget key (G) and only Quill's note said so | The detonator is a thing carried (`Arsenal.Detonator`): take it out like a gun and pull the trigger. Setting a charge says "CHARGE SET: TAKE OUT THE DETONATOR AND FIRE". With nothing set it says "NO CHARGE IS SET". The key does nothing while a detonator is carried |
| "not the one inside" | Not sure which was meant. The generator in its shed took no charge | A fifth charge is issued and the generator has a place for it (`Jungle.GeneratorCharge`). Nothing asks for it; it puts the tower lights out |
| Scientists at the gate | Freed, they ran to the shut gate and stood inside the blast | `MissionDef.SafeAfter = "gate"`: freed before the gate is down, they stay in the cage, and go when it is. The cage's gap is 3.2 m, not 2: one of them stuck on its post |
| Sparse, too easy | 19 soldiers on duty, 3 of them on the river | 9 more on duty: a pair at the lower bend, one in the cave behind the falls, a pair and one more in the upper bed, two on the track, one outside the wicket |
| Nobody comes at you | Soldiers only walked their rounds | Five parties (`MissionDef.Parties`, `GameSim.Parties.cs`), 17 men, who appear far off in the mist and come for you wherever you are: three down the lower river when you are well into it, three down the upper river past the falls, three down the track, then after the gate is blown four in by the wicket at 6 s and four from the hill at 40 s |

Tests: `APartyComesDownTheRiver_...`, `AScientistFreedBeforeTheGateIsDown_WaitsInTheCage_AndGoesWhenItIs`, `TheDetonator_IsCarried_SaysSoWithNothingSet_AndNeverRunsOut`; the whole-mission run now blows the gate with the detonator in hand and checks the old key does nothing. 2026 pass.

Seen in a still: the detonator in the hand at the landing, named on screen (`artifacts/jungle-detonator.png`).

Not seen or played: nobody has fought the parties or the extra men. How many, where they appear and when are first guesses, and the level may now be too hard or still too easy. A party appears 40 m or more off, in mist, but could be seen arriving on a clear line. The level was not made longer: the land is the same 200 by 92 m with more people on it.

Question left with Gavin: which charge was "the one inside"?

### Second play, 25 Dec 2026 (on Agent, after R29's pass)

Gavin: "Jungle; ideally at least one commando comes up to you before youj get captured and you face them, as otherwise you just cant see why the mission ends that way"

| Point | Sort | What was wrong | What was done |
|---|---|---|---|
| The ending cannot be seen | Design (◆, as he asked) | When the camp fell the commandos stayed on whichever fixed line they were on and turned their guns from there, often out of the player's sight; four seconds later the player was frozen looking at whatever they had been looking at | `FinaleDef.AlliesClose`, set for JUNGLE. When the camp falls each commando comes to the player from where he is and stops 2.3 m short. The staged moment's clock waits until one of them is within 3.4 m and in plain sight (25 s at most, or at once if none is left standing). Then, as before, four seconds on the controls go dead and the guns come up; and now the player is turned, at 140° a second, to face the nearest commando. The line and the end follow at the same intervals as before |

Test: `TheEnd_IsStaged_...` now starts with the nearest commando 19.7 m off, waits for him, and checks the end does not go on until he is there, that the player ends looking at him (within 12°) and he at the player.

Not seen or played: the walk up, the turn, the guns coming round. No still was taken: it is a moment in motion. Nothing spoken changed. The radio's last line is now a wrapped subtitle that stays long enough to read (see R26's feedback).

## Result

Open: waiting for Gavin to play it.
