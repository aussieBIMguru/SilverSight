# R23: SHIPYARD

*Started 24 Dec 2026 · Milestone M11 (mission 7) · Unattended · Status: Play-test*

## Goal

Case 7 on the desk is playable: a quay at night in a storm, started on a warehouse roof with a loud rifle, worked east nest by nest to a freighter, a tracker planted on her, and out by boat. A base level, as ARCHIVE was: walkable, completable, peopled, tested. Balance is a guess.

## Settled questions

From [`proposals/SHIPYARD_JUNGLE_OPTIONS.md`](../proposals/SHIPYARD_JUNGLE_OPTIONS.md). His words first: "design some very basic proposed layouts and ask staged queries, its more of a sniping level with snipers around as well. Clear out the nests approach of a level and patrolling guards".

| Question | Answer | By |
|---|---|---|
| Layout | "A: the long quay (Recommended)" | Gavin |
| How enemy snipers work | "Both kinds": some nests are snipers (a glint and a sighting beam before the shot), some are spotters with spotlights who send the patrols | Gavin |
| What you carry | "loud rifle silencer to find, time to thunder rolls after lightning strikes, prdictable timing that way, fun mechanic" | Gavin |
| Ellery on the radio | "Calls each nest (Recommended)": she names the next nest, warns of patrols, and once warns you too early | Gavin |
| How far to go unattended | "Build SHIPYARD and JUNGLE (Recommended)" | Gavin |

## In scope

The level, its mission on three clearances, the engine rules it needs, its people and their look, textures, theme, dossier, site photo, the story's page for mission 7, tests.

## Out of scope

Balance. Anything in `STORY.md`, `CAMPAIGN.md` or `LOOKS.md` (not edited). HANDOVER, KICKOFF, BACKLOG and DECISIONS (left to the main session, as asked).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P1 | The quay, the freighter, people, dressing, mission; nests, the storm, radio cues in the sim | Builds with no problems; each rule has a test | Done (`d3fd35b`) |
| P2 | Rain, lightning, glint and line, sounds, theme, Ellery's voice, case 7, the story's page, a scripted player | A scripted player completes it on each clearance | Done (`1ad2fcb`) |
| P3 | Stills, lighter ground, site photo, this file | Seen on screen or listed as not seen; `dev.ps1 check` green | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (1926 passed, 1 skipped by design; `dev.ps1 check` ALL GREEN)
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the main session, as asked)

## What was built

**The place.** `--bay shipyard`, or case 7 on the desk. 127 rooms, 244 portals, about 260 props, 25 lamps, 16 guards and one man who is not one.

- **The quay,** 204 m by 56 m, water along its south side and its east end. Its open ground is written by `Yard`; everything on it is a block.
- **West:** the warehouse, with your start on its roof (9 m up), a ladder down its south face to the apron and one down its east face to the lane behind.
- **North side:** one long transit shed, 156 m. Its roof (6 m up) is the high road: a ladder at each end and one in the middle, ventilators to be behind.
- **Middle:** container rows, four rows of three stacks, one or two high, with lanes between; then the rail yard, open, with four goods vans on two tracks; then the same rows again.
- **The apron,** along the water: a lamp post every 26 m with dark between, bollards, pallets, a fork-lift. On it stand the two cranes (a cab 13 m up, a ladder up the north face of each) and the harbour office between them (two rooms, a flat roof 3 m up, a ladder on its east end).
- **East end:** the freighter, moored bow north, with a gangway of twelve steps up to her deck; hatches, deck cargo, her house aft with a ladder up to the top of her bridge. The strip of water between quay and hull is two low rooms nobody can get into, fenced on both sides, so that eyes and shots pass between ship and shore.
- **Two pontoons** under the quay, down a stair at each end, each with a boat: the ways out.
- **Two containers stand open:** the south-east one of the west rows (the dead drop) and one in the east rows (the cargo).
- **A far jetty** across the water to the south-east, which nothing reaches.

**Three ways east.** The apron (lit pools the nests watch); the lanes and the road behind the rows (patrols and cameras; no nest can see in); the shed's roof (dark, with one spotter at its east end).

**The nests.** Five men who stay where they are and watch a long way out.

| Nest | Where | What he does |
|---|---|---|
| Marksman | West crane's cab | Has the west apron |
| Spotter | Harbour office roof | Searchlight over the apron and rail yard west of the office |
| Marksman | East crane's cab | Has the apron past the office |
| Spotter | East end of the shed's roof | Searchlight over the road, the east lanes and the ground by the gangway |
| Marksman | Top of the freighter's bridge | Has the east end and the gangway |

**On the ground:** eleven in black oilskin capes and yellow sou'westers. Two on the apron, one in each cross lane, one on each stretch of road, an officer round the rail yard, one at the gangway, one at the camera screens in the office, two aboard.

**The mission.**

| Clearance | Objectives |
|---|---|
| Agent | Plant the Barnacle on the freighter's deck cargo; leave by either boat |
| Secret Agent | adds: photograph what is in the open crate in the second rows; put out the yard's three cameras (their breaker is in the office's back room) |
| Covert Agent | adds: drop both searchlight men; let no shot of yours be heard before they are down |

- You carry the Longacre (loud: heard 55 m), the silenced pistol, a knife, one tracker and the camera.
- The silenced Longacre is on the floor of the open container at the south-east corner of the west rows.
- Five rounds lie in each crane's cab.
- Hask's matchbook (`shipyard.matchbook`, the story's evidence for mission 7) lies under the last lamp before the east stair.
- Ellery is on the radio in her own voice. Ten cues: two at the start, one as each nest goes down, a warning of the rail yard's patrol as you step into it (the one that comes before she could have known), one for the east lanes, one for the man on the jetty.
- A man in a long coat hurries up and down the far jetty. He is gone from the moment you set foot on the gangway.

## Engine rules added

All general, all first guesses, each with a test.

| Rule | What it does |
|---|---|
| `GuardDef.Nest` (`NestDef`) | A marksman watches 90 m out, 60° either side of the way he was faced. He sees you if you are within 16 m, or lit, or held by a spotlight, or have fired an unhidden loud shot in the last 2.5 s; and only along a line that stays inside the rooms. Seeing you, he aims for 1.5 s (a glint and a line, for the view), fires for 55 scaled by the clearance, and works the bolt for 4 s. Losing you, his aim drains twice as fast as it built. A shot at you also brings the patrols within 55 m to where you stood. |
| Spotters | A spotter works a named spotlight. While its beam holds you he sends the patrols within 55 m to you, and again every 6 s. When he goes down his light goes dark. |
| `LevelDef.Storm` (`StormDef`) | Lightning at 9 s and then every 16, 21, 14 and 19 s, round and round, the same on every run. Thunder starts 3 s after each flash and rolls for 3.5 s. A shot fired while it rolls is heard 0 m: by nobody. |
| `AvoidRule.Heard` | Broken when a shot of yours makes a noise with anyone set against you inside its reach. |
| `MissionDef.Cues` (`RadioCueDef`) | A radio line said once: on standing in a room or a rectangle, or when someone goes down. Never two within 4 s. A cue can also take someone out of the level (the man on the jetty). |
| `MissionDef.Handler` | Who is on the radio: "ellery" plays the lines in the Chief's voice. |
| `Arsenal.LongacreQuiet` | The same rifle with its silencer on: heard 6 m, no flash, ten spare rounds. |
| Rain | `MissionDef.Senses` for this mission: guards see 24 m, and a footstep carries eight tenths as far. |

## Seen and heard

**Seen in stills** (all in the worktree's `artifacts/`, uncommitted):

- The start view from the roof, in rain, with Ellery's first line under it.
- Down the quay from the roof's south-east corner: rows, the west crane, apron lamps, the sea. This is the site photo.
- The apron from the ground: a lamp's pool, a pallet, the rail along the water.
- The west crane from below (tower, jib, counterweight, hook) and its cab from inside, the marksman at the kerb.
- The harbour office's roof with its spotter; the office's front room with the screens and the man at them.
- The shed's roof; the top of the freighter's bridge with the funnel and the marksman; the freighter from the quay.
- The rail yard with the goods vans; a lane between the rows; the open cargo container with the stencilled crates.
- The far jetty across the water with its lamp and the man on it.
- A marksman's line on you, from the lamp bay (`--bay shipyard.lamp`), and the same a moment later with SNIPER on the screen and the view jolted.
- The dossier's first spread (order and site photo) and case 07 on the desk.

**Not seen or heard:**

- Anything moving: the rain falling, lightning, a searchlight sweeping, a patrol answering a spotter, Hask walking.
- The glint itself: in the one still the line showed as a thin pale stroke, not red, and the star at the scope was off the top of the picture.
- The theme, the rain, the thunder, the crack of the flash, and all twelve of Ellery's clips.
- The dossier's other three spreads; the story's page for mission 7; the silenced rifle or the camera in the hand.
- The pontoons, the east stair, the back room of the office, the drop container's inside, the shed's east-end spotter from near.
- Nobody has played it.

## Short of what was asked

- **The quay is 204 m, not 300.** At 300 the dressing would have been thin and the walk long.
- **The gantry walk is the long shed's roof,** on the north side, not a walk along the crane rail; and the cranes are not joined to it. A room you can stand in has to sit on something solid: a walkway over open ground cannot be seen out of or shot from (see "Decisions to log", 1).
- **Nothing is seen over a block.** A marksman 13 m up cannot see into a lane behind a stack one container high, where a real one could. You can: what is drawn can be shot, so the player fires over the rows at men who cannot fire back. It makes the lanes safe from the nests, which is the level's shape, and it is not true to life.
- **The silencer is a second rifle** found with it fitted, not a part that goes on the one you carry.
- **Nothing on screen counts the thunder.** You hear the crack and the roll and see the flash; there is no mark for "now".
- **The whole-mission run has the nests live and no patrols.** A man only marked as away still hears and comes, so they are taken out of the level for it. It clears every nest with the rifle, takes no hit and is heard by nobody, in 88 to 102 s at a run. It says nothing about the patrols.
- **Spotters and marksmen are deaf and blind up close** except through the nest rule: a spotter can be walked up to.
- **Hask walks; he does not run.**
- **The freighter has no inside:** no holds, no wheelhouse. Her bridge is a roof.
- **The cranes are towers painted as lattice,** not lattice you can see through.
- **Being aimed at by a marksman probably does not count as being seen** for the "Never seen" badge: nothing in the nest rule marks it. Not tested.
- **Rain is streaks round the eye.** Nothing is wet, nothing splashes, and it falls the same under the shed's eaves.

## Known, not done

- The apron is deadly on purpose (every lamp past the office is the bridge's), but nobody has found out whether that is fun or a wall.
- With two marksmen able to see one lit place they fire together. Range was cut from 130 m to 90 m so that mostly one does.
- The east crane's cab and the bridge are each cleared in the test from one worked-out spot. Others may be blocked by the kerb round the cab: a round from close under a crane hits the kerb.
- On Covert a body shot does not drop a man (guards have more health there); the scripted player aims for the head.
- Agent can ignore every nest and go by the lanes. That may be right.

## Progress log

- **P1 (`d3fd35b`).** Sim: `NestDef`, `StormDef`, `RadioCueDef` in `World/NestDef.cs`; `GameSim.Nests.cs`, `GameSim.Storm.cs`; one line each in `GameSim.cs`, `GameSim.Weapons.cs`, `Mission.Judge.cs`; fields on `GuardDef`, `LevelDef`, `MissionDef`; two event kinds; the quiet Longacre. Level: `Shipyard.cs`, `.Ship.cs`, `.People.cs`, `.Dressing.cs`. Fifteen textures, the `rain_cape` outfit. Surprises: a door and a roof's edge cannot share a wall (the office's roof stops short of its north face); a walkway over open ground was not possible (decision 1); a room as long as the apron makes "said on entering a room" useless, so cues take a rectangle.
- **P2 (`1ad2fcb`).** Game: `GamePresenter.Weather.cs`, `SoundDirector.Storm.cs`, `Music.Shipyard.cs`; small edits to `SoundDirector.cs`, `Voices.cs`, `Music.Level.cs`, `Bays.cs`, `Cases.cs`, `DossierLayout.cs`, `Program.cs`. Twelve clips made with Piper (the public-domain model already in the notices). Story: words for mission 7 and its evidence item. Tests: `ShipyardTests`, `ShipyardRuleTests`, `ShipyardPlayTests`, `ShipyardRun`; SHIPYARD added to the floating, solid-things, badge, dossier and window tests. Surprise: the scripted player kept dying to patrols it had "sent away".
- **P3.** Looked at twenty-odd stills. The ground was near black: the quay's concrete and the sheds' iron were made lighter and the night's ambient raised a little (still under the guards' dark line). The open containers got a ceiling lamp and plain iron walls. Site photo retaken. 1926 tests pass; `dev.ps1 check` ALL GREEN.

## Decisions to log

For the main session to number. All by Claude, unattended, on 24 Dec 2026.

| # | Question | Decision | Why |
|---|---|---|---|
| 1 | How is the high road built? | As the roof of a long transit shed on the north side. Every place you can stand above the quay is a room on top of a solid block, joined to the ground all round it so sight and shot pass, with a kerb and ladders | A room over open ground shares no edge with the ground, so nothing could be seen from it; and a ray that leaves the rooms sees nothing (R10's rule) |
| 2 | Can a nest see over a stack? | No. Can you shoot over one? Yes (`RoundsLeave` is off) | The first is the engine's rule. The second is so that in a sniping level what you can see you can hit. It favours the player |
| 3 | The marksmen's numbers | Range 90 m, arc 60° either side, sees within 16 m or lit (darkness under 0.55) or spotlit or 2.5 s after an unhidden loud shot; 1.5 s of aim, 55 damage scaled by the clearance, 4 s between shots | Gavin: "a glint and a sighting beam before the shot". First guesses |
| 4 | The storm's numbers | First flash at 9 s, then 16, 21, 14, 19 s round and round; thunder 3 s after, for 3.5 s; a shot under it heard 0 m | Gavin: "predictable timing that way". A count of three is easy to hold |
| 5 | What is the silencer? | A second Longacre with it fitted, heard 6 m, in the open container at the south-east of the west rows | No engine for fitting a part to a gun; a weapon left in the level already works |
| 6 | Covert's "drop the spotters unheard" | Two objectives: both spotters dead; and no shot of yours heard until they are (`AvoidRule.Heard`) | CAMPAIGN's words, as two things the sim can judge |
| 7 | Ellery on the radio | `MissionDef.Handler = "ellery"`; a second radio voice (the Chief's speaker, radio treatment); ten cues, each 60 letters or fewer to fit the screen | His answer. STORY's fair clue is the cue that warns of the rail yard's patrol as you step in |
| 8 | Hask on the dock | A man on a jetty across the water that nothing reaches, gone when you step on the gangway; his matchbook under the last lamp | STORY: "Hask on the dock, running". Unreachable keeps the plot where it is |
| 9 | Her note in the dossier | A note from "ellery" is written where Hask's pencil was, upright in ink (`DossierInk.Hand`) | STORY: his notes are razored out and she adds her own. Touches `DossierLayout`, which JUNGLE may want too |
| 10 | The story's words for mission 7 | Written by Claude from STORY's lines for the mission: account, finding, Marsh's short margin, the fair clue, the evidence and its hint | **For Gavin to check.** `STORY.md` is untouched |
| 11 | The theme | Twelve quavers to the bar at 66, E minor, foghorn, ship's bell, bowed bass and a muted horn; hunted, a galloping pair of drums and a struck plate | His note that the themes were growing alike: no other is in compound time or in E, and none has these voices |
| 12 | A second bay | `--bay shipyard.lamp` starts under a lamp in the west crane's arc | For pictures and for trying a marksman by hand |
| 13 | How dark is it? | Ambient 0.16, 0.175, 0.215: under the guards' dark line (0.2), so dark ground hides you; the concrete and iron painted lighter so it can still be seen | The first stills were black |

## Text written by Claude, for Gavin to check

- The typed order (four paragraphs), and the three notes: Ellery's ("Control Officer Hask is not available..."), Marsh's ("Take a waterproof..."), Quill's (which keeps STORY's "Keep away from pacemakers, compasses and Pemberton").
- Ellery's twelve radio lines (`Shipyard.People.cs`, `Cues` and the two objectives' `Radio`).
- The story dossier's mission 7 (`StoryBook.Cases.cs`): the account, the finding, Marsh's margin ("Somebody has taken a razor to these margins. I shall keep mine short. O."), the clue, the evidence, and the hint ("A running man drops what is in his hand. Try under the last lamp. O.").

## Feedback

### First play, 24 Dec 2026

Gavin: "rain is way too loud, needs to be like at least half as loud"; "the lightning/thunder wasnt easy to see or hear, we need the sky to light up w lightning as well, and a rumbling thunder sound to last 1s or so where we can safely shoot"; "i generally sniped without drawing any attention regardless it seemed"; "the menu is weird, two shipyards, and then lots of jungle/shipyard after".

| Point | What was wrong | What was done |
|---|---|---|
| Rain too loud | `RainVolume` 0.34 | 0.14 |
| Lightning hard to see | A flash lit only the ground near you, for 0.35 s | The sky and the far murk now take the lightning's colour, in two strokes over 0.6 s (`StormDef.FlashStrength`, `LevelView.SkyFlash`). With flashing turned down it is one soft glow |
| Thunder hard to hear, window too long | A 3.5 s roll made mostly of very low notes | The window is 1.5 s (`StormDef.ThunderSeconds`). The sound is a bright clap, then a mid rumble that holds for the window and stops with it |
| Sniping drew no attention | A rifle was heard 55 m on a 204 m quay, and a marksman only turned to a shot inside his own arc and 90 m | A loud shot outside the thunder is heard 140 m (`StormDef.LoudShotMetres`, set in `Shipyard.LoudShotMetres`), every marksman with a line to you inside 170 m turns to it whichever way he faced (`NestDef.ShotRangeMetres`) for 4 s, long enough for one round back, and you are told "YOUR SHOT WAS HEARD" |
| Two Shipyards on the desk | The merge of R23 and R24 kept both sides' rows in `Cases.Campaign`: 14 rows, which also put every case after 7 on the wrong rung of the ladder | The two spare rows are gone; a test holds the list to twelve cases numbered 1 to 12 |

Tests: `ALoudShotInTheOpen_IsHeardTheLengthOfTheQuay_AndTurnsTheNestsThatWereNotLooking`, `TheCampaign_IsTwelveCases_NumberedOneToTwelve_EachOnce`, and the storm test now covers the two strokes and the shorter roll. 2022 pass.

Seen in stills: the sky lit on the first stroke and dimmer on the second, from the warehouse roof (`artifacts/shipyard-flash-8.5.png`, `-8.9.png`).

Not seen or heard: the new thunder and the quieter rain have not been heard by anyone. The flash has not been seen moving. Nobody has played against the louder shot; 140 m, 170 m and 4 s are first guesses.

### Second play, 24 Dec 2026

Gavin: "rain still 2x too loud and cant hear thunder at all".

- **Thunder was silent, and always had been.** One of its voices had a negative `Sweep`. The sweep is a ratio raised to a power, so a negative one gave no number at all, and that wiped every sample the voice touched: the whole roll. The first fix kept the fault. `Synth` now plays anything not above zero as no sweep, the thunder's voice is 0.6, and a test holds the roll loud for the whole of its window.
- **The same fault was in other sounds:** drum hits in the ARCHIVE, JUNGLE and SHIPYARD music, and two notes of the birds. Each was a gap where the hit should be. All are now real downward sweeps, so those three tracks will sound a little different: the drums are there.
- **Rain.** What was heard as rain was three hisses at once: rain, wind and sea. Only the rain had been turned down. Where it rains the wind and sea are now at 0.35 of themselves (`StormAirScale`) and the rain is 0.1: about 0.32 in all, from 0.76.
- `--dump-sounds` now writes the storm's sounds too.

Not heard: none of this has been listened to. The thunder is measured as loud for 1.5 s; whether it sounds like thunder is for Gavin's ear.

A save made while the desk had 14 rows may show cases 9 on as sealed or open wrongly until case 7 or 8 is finished again; the ids on file are unchanged.

## Result

Not closed: waiting for Gavin to play it.
