# R14: Front end

*Briefed 23 Dec 2026 · Started 23 Dec 2026 · Milestone M9 (the screens; music and radio are briefed separately) · Attended · Status: Building (P0 done; **stopped before P1, which is shown to Gavin first**)*

**Started on Gavin's word, 23 Dec 2026** (D-124), after R11 and R12 were built and before the engine sign-off: "can you now move onto giving the game its core engine maybe? or add the title and file/mission management system". Every number here is a first guess until played.

## Goal

Start the game and it feels like a real one: credits, the spy, the title, pick a file, pick a case, read and sign the orders, play, die, and be back in within two seconds or back at the desk.

## The idea

**Everything outside a mission is Registry paperwork.** No floating menus: every choice is something on a desk that you open, sign, stamp or shred. Cold war office: manila, carbon paper, typewriter, pencil, red stamps, black bars, one lamp.

**Redaction is the signature move**, used in three places:

1. The credits are index cards with every other line blacked out.
2. Black bars hide the objectives above your clearance.
3. **When you die, you are redacted.** Bars slam across the view until nothing is left.

**Reading, not waiting.** The papers are there to be read; animation never holds the player up. Mashing the confirm button gets through everything, and Start skips the lot into the mission.

## The flow

```
credits → the spy → title → file select → clearance → case select → dossier → mission
                                                          ↑                      │
   complete → after-action report ────────────────────────┤                      │
   abandon  → (stamped WITHDRAWN) ────────────────────────┤ ←── pause ───────────┤
   die      → redacted → casualty form ─ cases ───────────┘                      │
                                       ├ restart → same mission, at once ←───────┘
                                       └ quit    → title
```

Esc goes back one step on every menu screen. Any key skips any sequence. No input is ever locked for more than 0.5 s.

## Settled questions

Gavin answered these on 23 Dec 2026, in three sets. Log them in DECISIONS when the round starts.

| Question | Answer |
|---|---|
| Credits | "Produced with Claude Code", then author Gavin Nicholls, very briefly: two redacted index cards |
| The spy | Walks across, turns, shoots at the viewer. **A pure black silhouette**, so `STORY.md`'s "never seen" holds |
| Whose view | A surveillance camera; the shot cracks its lens |
| Where | A snowy street at night, one lamp |
| Length | About 10 s for credits and spy together |
| Title | Forms out of the cracked lens |
| The Meridian's symbol in the title | Yes, hidden, never pointed out |
| How often | Every launch, skippable |
| File select | Personnel cards in a drawer; three files; deleting shreds the card after a confirm |
| **Difficulty** | **Chosen before case select.** "have to beat missions in order to unlock next for that difficulty level" |
| Does a harder win count on easier levels? | Yes |
| Case select | Folder tabs and one big folder; sealed cases show a number only |
| Dossier | Three spreads. "make orders easy to skip through", "more about reading vs long animations", "player can just mash through or start skips it all into the mission" |
| Objectives above your clearance | Listed but blacked out |
| Into the mission | A quick stamp, then the photo goes live |
| Death | You get redacted, then a casualty form with restart picked |
| Abandon | Case select, same folder, `WITHDRAWN`, no penalty |

**This changes `CAMPAIGN.md`:** it says choosing a clearance inside the folder lifts the bars. Clearance now comes first, and its bars are already lifted when the folder opens. Update "The dossier" there, and BRIEF §11's screen order, in P0.

**Claude's defaults, easy to change:** Start on a keyboard is Tab. Marsh leaves a note on about one casualty form in three, never twice running.

## Screens

All drawn at 426×240 and 320×240. Keep anything that must be read inside the middle 320 pixels, or give 4:3 its own layout.

### 1. Credits (3 s)

Two microfilm slides, 1.5 s each, with a projector clunk between them. Each is a typed index card on black, with every line but one blacked out:

- `PRODUCED WITH: CLAUDE CODE`
- `AUTHOR: GAVIN NICHOLLS`

With the spy's 7 s that makes 10. Type only, no logos.

### 2. The spy (about 7 s)

**We are the ones watching.** The picture is a long-lens surveillance camera across a street at night: cold blue-grey film, grain, snow, one lamp, a long concrete wall. There is a thin ring in the middle of the viewfinder with one vertical line through it, and a frame counter in the corner.

| Time | What happens |
|---|---|
| 0.0 | Sparrow walks in from the left, unhurried. The camera pans to follow, slightly late. Footsteps. |
| 1.5, 3.0 | Shutter clicks: the picture freezes for 0.15 s and the counter goes up. The figure is solid black against the lit wall; no features, ever. |
| 4.2 | A third click. Sparrow stops. |
| 4.5 | The camera zooms in, nosy. |
| 5.2 | Sparrow turns to face us. |
| 5.6 | The gun comes up, straight down the lens. Hold. |
| 6.2 | One silenced shot. Flash; the lens cracks from the middle of the ring; the picture goes white, then black. The cracks and the ring stay. |

Real figure, real clips, in the engine, drawn in flat black: a small set, a long coat whose outline reads at a glance, and a new turn-and-aim clip. This is not a pre-made film.

**Keep it ours (hard rule).** The walk, turn and shot is Gavin's ask. Do not use a view down a gun barrel, a white dot crossing the screen, blood running down the picture, a dinner jacket outline, or any music that leans on a spy theme.

### 3. Title

The letters of **SILVERSIGHT** come out of the dark round the ring that is already there: chunky stencil capitals in cold silver, a slow glint along the cracks. The ring ends up round **the second I, in SIGHT**, so the I is the front post of a gun sight. That also makes a circle cut by a line: the Meridian's symbol. Say so nowhere in the game.

- `PRESS ANY KEY` blinks after 1 s. The theme starts here (a hook only, if music isn't built).
- The intro plays at every launch, and any key goes straight to the title. Coming back to the title from the game does not replay it.

### 4. File select

An open filing cabinet drawer with three personnel cards.

- **Used:** blacked-out photo, `SPARROW`, cases closed out of 12, evidence found out of 12, field time, highest clearance.
- **Empty:** a blank form, `NEW FILE`.
- **Delete is a shredder.** Confirm first, with "no" picked; then the card goes through in strips.
- Settings and quit sit on the drawer's label.

### 5. Clearance

Three passes side by side on the desk: **Agent**, **Secret Agent**, **Covert Agent**. Each says who it's for in one line and shows how far you've got on it (`CASES CLOSED 3/12`). It opens on the one last used.

All three can be picked from the start: Case 1 is open on each. **Each clearance has its own ladder:** beating a mission opens the next one at that clearance, and at any easier one.

### 6. Case select

The desk from above, under a lamp. Twelve folder tabs down the left, the picked folder large on the right. The chosen clearance is stamped in the corner, and everything shown is for that clearance.

| Folder | Shows |
|---|---|
| **Closed** | Name, place, a red `CLOSED` stamp, best time |
| **Open** | Name, place, clipped photo, `OPEN` |
| **Sealed** | Case number only; the name is a black bar, with a wax seal |

It opens on the newest open case, or the one you just left. After finishing a mission, the stamp lands and the next seal breaks while you watch (1 s, skippable). Later acts change the folders as `STORY.md` §3 says: the data must allow it, only Mission 1's needs drawing.

### 7. The dossier

The folder opens flat into three spreads.

| Spread | Left page | Right page |
|---|---|---|
| **Orders** | Typed field order, signed by Ellery | Site photo on a paperclip, Hask's pencil in the margin, Marsh's yellow note |
| **Site and kit** | Plan of the site | Equipment list and Quill's green slip |
| **Objectives** | This clearance's objectives; harder ones listed but blacked out | Clearance, best time, and an `ISSUED` box |

- **Confirm turns the page; on the last one it starts the mission.** Left and right turn either way.
- **Start goes straight into the mission from any spread, and from case select too.**
- A page turn takes 0.15 s and never blocks the next press. All text is there at once: nothing types itself out, nothing slides in.
- `STORY.md` rules hold: a page fits on one screen, one joke a page at most, and the goal is clear from the objectives alone.

### 8. Into the mission (under 1.5 s)

`ISSUED` thumps onto the page → the site photo grows to fill the screen as its black-and-white grain clears into colour, and **it's the live mission**, because the photo was taken from the mission's opening camera → you have control. Place and time (`BARRACKS. 02:10. SNOW.`) are typed at lower left **while you play**, not before.

Load the mission while the dossier is being read. If it isn't ready, the photo holds; there is no loading bar. Pressing Start skips the stamp and photo as well.

### 9. Pause and leaving

Pause is R12's wrist computer. This round only needs its three ways out: **resume**, **restart** (at once, no briefing), **abandon** (confirm, then case select with a `WITHDRAWN` stamp, no penalty). The debug bay menu (D-118) stays, behind a debug key or `--bay`.

### 10. Death

| Time | What happens |
|---|---|
| 0.0 | The killing hit. The view falls and tips back, as now. |
| 0.6 | The picture freezes into a black-and-white surveillance frame, with the ring from the intro. Someone was watching. |
| 0.7 | Black bars slam across in broken rows, one after another, each with a thud. |
| 1.4 | All black but one word, `SPARROW`. Then a bar takes that too. |
| 1.7 | The casualty form slides up. |

**Casualty form:** typed. Case, clearance, time in the field, cause (`GUNFIRE`, `BLAST`, `FALL`), objectives done, and the frozen frame clipped to the corner. A stamp lands: `LOST IN THE FIELD`. Then three lines:

1. **RE-OPEN THE CASE** (picked): same mission, same clearance, straight in, no dossier
2. **RETURN TO CASES**: case select, same folder
3. **QUIT TO TITLE**

**Speed matters most here.** From 0.5 s after dying, any key jumps to the form; a second press restarts. Dying to playing again takes under 2 s for someone in a hurry. This replaces "YOU ARE DOWN - PRESS ANY KEY" in missions; test bays keep it.

**Failing without dying** (an innocent killed, being caught; see the backlog's rules of engagement) uses the same form without the redaction, stamped `RECALLED`, with the reason typed.

### 11. After-action report

R12 owns the numbers. This round gives them the same form: time, accuracy, kills and knock-outs apart, alarms, evidence, target time, then `CLOSED`. Continue → case select.

## What the code needs

| Need | Notes from the code as it stands |
|---|---|
| **A screen flow** | `GameHost` is about 650 lines and always has a sim. Add an `IScreen` stack or state machine in `Game/Screens/` and move mission running out of the host. The rules for what leads where are plain data with no drawing, so they can be tested. |
| **Drawing** | `HudCanvas` has rectangles, turned rectangles and text. It needs filled polygons, turned pictures and text (stamps), clipping (page turns, shredding), and drawing a saved scene (photo, death frame). |
| **Type** | `PixelFont` is capitals only; lower case is drawn as capitals. Add real lower case, a slanted pencil style, and the missing marks (`"`, `&`, `#`, `;`). Our own glyphs only. |
| **Paper kit** | Page, folder, card, photo, clip, stamp, sticky note, black bar: one small set of parts that every screen uses |
| **Dossier data** | JSON per mission, in layers (typed, pencil, sticky, green ink), each with a rule for when it shows (`STORY.md` §7). Text wraps to its page; a test fails if a page overflows. |
| **Progress** | Three files in the user's app data folder; `schemaVersion`, written atomically with a `.bak`. A damaged file falls back to the backup and says so; it never crashes. Best clearance beaten is kept per mission; the three ladders are worked out from it. That rule belongs in `Sim`, tested. |
| **The spy** | A coat outfit drawn flat black, a turn-and-aim clip, and a cutscene camera (pan, zoom, freeze) |
| **Sounds** | Projector clunk, shutter, silenced shot, glass crack, paper, stamp, bar thud, shredder |
| **Launch arguments** | `--screen credits\|spy\|title\|files\|clearance\|cases\|dossier\|death\|report` with `--time`, so a smoke run can picture any moment. `--bay` still skips the lot. Add `--no-intro`. |

Keyboard, mouse and gamepad all work on every screen. A setting turns off flashes and shake (the shot, the death bars).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Flow and progress | The whole flow above runs with plain placeholder screens, in and out of a stand-in mission. Unlocking and saving tested, damaged files included. | Done; Gavin played it ("that played alright actually") |
| P1 | Paper kit | New type and paper parts; one sample page looked at in both sizes and shown to Gavin **before** the rest is drawn | Done, and every screen given a first pass in it (see the log); waits on Gavin's eye |
| P2 | Death and restart | Redaction, form, all three ways on; the under-2-seconds restart measured by a test | Built: freeze to a watched frame at 0.6 s, bars, form. `RECALLED` and `FALL` not built: the game has no way to fail without dying yet. Restart not timed in the window |
| P3 | Credits, spy, title | As timed above; stills at each beat; Gavin watches it | Built: the spy is the game's own skeleton and walk, flat black, through a lens that pans, zooms and freezes. Stills at four beats; not watched moving |
| P4 | File, clearance and case select | Cabinet, shredder, passes, desk, all three folder states, stamp and seal | Built, with the stamp landing, the next seal breaking and the card shredding. None of the motion seen |
| P5 | Dossier and launch | Mission 1's full dossier, bars, mashing and Start both tested, photo into live view | Built bar the zoom: notes from three hands, Ellery's signature, the site's photograph, a page turn, `ISSUED` on the way in. The photo does not grow into the view |
| P6 | Polish | Sounds, gamepad, 4:3, flash setting | Sounds and music in; a settings sheet (flashes and shake, spoken voices, music); pad buttons work the menus. 4:3 looked at for cases and dossier only |

P2 comes early because it's the screen seen most.

## Out of scope

Music, radio, settings and rebinding screens (the rest of M9), wrist computer and results figures (R12), dossiers for Missions 2 to 12, the exercise-book and prison versions of the folder.

## Watch for

- **Style over speed.** If it's pretty the first time and annoying the tenth, it's wrong. Time every path in presses and seconds.
- **Readability.** At 426 pixels a dossier page holds about 28 letters a line and 20 lines. Cut words, not letter size.
- The death frame must be the real last view, not a stock picture.
- The bars must never cover the death dials before you've seen what hit you.

## Done when

- [ ] Every phase is done
- [ ] Case select to playing in one press of Start, or four of confirm; death to playing in under 2 s
- [ ] No animation ever delays a press
- [ ] A new player reaches Mission 1 without being told how
- [ ] Every path in the flow is walked by a test, and none is a dead end
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current; BRIEF §11 points here

## Progress log

**A false start, 23 Dec 2026.** Claude began this as an invented "R13: the shell" without having read this file, which another session had written that morning. Its plan had four files, difficulty chosen inside the briefing and no death flow. Gavin asked whether the spec had been seen; it hadn't. The plan was scrapped before anything was committed, and `ROUND_START` now begins by checking `ai/` for files this session didn't write.

**P0, 23 Dec 2026: flow and progress.** Baseline: 1054 tests, tree clean at `ebd0dc9`.

- `Sim/Missions/CaseLadder.cs`: the unlocking rule, where the spec asks for it. All that is kept for a case is the hardest clearance it has been closed at; the three ladders are worked out from that.
- `Game/Screens/PersonnelFile.cs`: a save file, and `FileCabinet`: three of them in `%LOCALAPPDATA%\SilverSight\files`. Written whole, read back, then swapped in, the last kept as `.bak`. **A damaged file falls back to its backup and says so; one beyond saving says that, can't be opened, and can be shredded.** Saving over a damaged file never makes the damage the backup.
- `Game/Screens/Cases.cs`: the desk. The campaign's twelve by name, none built; **the rig as a stand-in case outside the twelve, always open** (Claude's default); any designer level that has a mission.
- `Game/Screens/ScreenFlow.cs` (+ `.Views`): the whole flow as rules with no drawing: credits (3 s) → the spy (7 s) → title → files → clearance → cases → dossier (three spreads) → mission; complete → report → cases; die → casualty form (re-open picked) → mission, cases or title; abandon → cases, stamped `WITHDRAWN`. Esc goes back a step on every menu. Any key skips the intro. **Tab is Start:** straight into the mission from the cases or any spread. The only time a press is not listened to is the first half second after dying.
- **Placeholders, as P0 asks:** every screen is a heading, a list, a note and a line of keys in the HUD's green. Redaction is already there in its plainest form: sealed cases and objectives above your clearance are black bars. **The spy is three lines of text.** Nothing is paper yet.
- **In the window** (`GameHost.Flow.cs`): the game opens on the flow unless asked for a bay, a level, the designer or a picture. A mission begun from the cases ends on the flow's report or casualty form; the test bays keep their own "press any key". Abandon is on the wrist computer's menu page, asked twice. `--screen credits|spy|title|files|clearance|cases|dossier|death|report` (with `--time` for a moment of a sequence) and `--no-intro`; in a smoke run the save files are a scratch set, never the player's.
- **The level designer is on the drawer** (Gavin, 23 Dec 2026: "the editor should be accessible via main menu, going via ps1 commands is super awkward"): Personnel → Level designer → a new level, any level there is, or the rig to look at. Closing the designer comes back to the drawer.
- CAMPAIGN's "The dossier" and BRIEF §11's screen order now say clearance comes first, as this file asks.

**Measured against "Done when":** case select to playing is one press of Start or four of Confirm (a test). Death to playing again is two presses after the half-second lock: about 0.6 s for someone in a hurry (a test of the rule; **not timed in the window**). Every path in the flow diagram is walked by a test.

**Seen as stills:** title, cases (bars on the sealed ones), a dossier page, the casualty form. The form came up with nothing picked when jumped to for its picture; fixed, with a test. **Not tried by anyone:** every key press in the window; a mission actually started from the desk, finished, died in or abandoned; the designer opened from the drawer and closed again.

**Not done from "What the code needs", on purpose or not yet:** mission running has not been moved out of `GameHost` (the flow is a tested state machine beside it, as the spec allows; the host is still the size it was plus this); no new drawing, type, paper kit, dossier data, sounds or spy: those are P1 on. Evidence found, on a personnel card, waits for evidence to exist. The cause of death is "gunfire" unless a blast went off in the last 0.6 s; falls aren't told apart.

24 new tests, 1078 in all.

**P1 and a first pass at every screen, 23 Dec 2026.** Gavin played P0 ("that played alright actually") and asked for the menus, title and dossier to look like the brief: "its a generic menu currently, not like the brief goals". Checked `ai/` first: nothing new from another session. P1's gate was one sample page shown before the rest; **Claude took his message as the word to go past it** and drew every screen once in the kit, so what he judges is the whole look in place and not one page. Nothing here is final and all of it is cheap to redraw.

- **Type** (`Engine/Rendering/PixelFont`): real lower case, and `" & # ; _ *`. Our own glyphs. The HUD stays in capitals; only paper asks for mixed case. **Pencil is a slant of the top two rows only:** a deeper slant broke p, y and g at 5 by 7, seen in a still. It reads as pencil mostly by its colour.
- **Drawing** (`HudCanvas`): typed and slanted text, turned text, lines, rings, and another picture drawn as a photograph. **Not added: filled polygons and clipping.** Nothing drawn so far needed them.
- **The kit** (`Game/Screens/Paper.cs`): desk under a lamp, sheet, folder with a tab, typed and pencilled words, black bar, stamp (ruled box, askew, thin ink), paperclip, photograph, highlighter for the pick. No sticky note yet.
- **The screens** (`Game/Screens/PaperScreens.cs`, `.Cases.cs`), drawn from `ScreenFlow`, whose rules and tests are unchanged (it only gained things to read):
  - Credits: two ruled index cards on black, three lines barred and one typed.
  - Title: the name in cold silver on black over the cracked lens, the ring round the second I, `PRESS ANY KEY` blinking after a second.
  - Files: a steel drawer with three personnel cards (blank: NEW FILE; used: blacked-out photograph, SPARROW, cases closed, field time, clearance; unreadable: stamped DAMAGED); shred, level designer and quit as labels on the drawer; the shred question on a slip with "No" picked.
  - Clearance: three passes with a coloured band, who each is for in pencil, cases closed on each.
  - Cases: folder tabs down the left (sealed ones a number and a bar), the picked folder large on the right: sealed with a wax seal, open with a clipped photograph, closed with a red stamp and best time; `WITHDRAWN` stamped after abandoning; the clearance stamped in its corner.
  - Dossier: the folder open flat, two pages. Orders (the mission's briefing, typed, run on under the photograph); the plan of the site drawn from the level's own rooms; objectives, those above your clearance barred line for line, with the clearance, best time and the ISSUED box.
  - Death: bars slam across the falling view in broken rows from 0.7 s, then black and SPARROW, then the casualty form with the real last view clipped to it and `LOST IN THE FIELD`. After-action report on the same form with `CLOSED`.
  - Level designer's list: a clipboard.
- **Everything readable is inside the middle 320 pixels.** Cases and dossier looked at in 4:3 as well.

**Seen as stills, both by Claude:** credits, title, files, clearance, cases (16:9 and 4:3), dossier orders (16:9 and 4:3), casualty form, report, one moment of the spy. **Not seen:** a used or damaged personnel card, the shred slip, a closed or withdrawn folder, the second and third dossier spreads, the designer's list, the redaction bars in motion, the title's fade and blink, anything moving at all.

**Known to be short of the spec:**
- **The spy is a flat stand-in** (a block figure on a grey street, with square lamp glow) and looks it. The spec wants a real figure seen by a camera; that is P3 and wants the engine's own people.
- The lamp on the desk barely shows. No folder or site photographs exist: grey blanks that say so.
- The dossier has no layers (Hask's pencil, Marsh's note, Quill's slip), no signature, and its equipment page says only "As issued". The spec's dossier data file is P5.
- Nothing animates: no page turn, stamp landing, seal breaking, shredder, ISSUED stamp or photo growing into the view. None of it would delay a press when it comes.
- `RECALLED` is not used: failing without dying still ends on the form stamped as a death. No Marsh note on the form.
- No sounds. No setting for flashes. The old green `HudRenderer.DrawFront` is still in the code, unused by the flow.

4 new tests (lower case and marks; the drawer's cards; an open folder has orders and a plan; the rig's dossier wraps to a page), 1082 in all. One dossier still timed out once in nine runs and never again; not explained.

**Items 1 to 5, 23 Dec 2026** (Gavin: "You can do 1-5 and ill give you the layouts for the barracks and new rig during this"). Checked `ai/` first: nothing from another session.

1. **The spy** (`PaperScreens.Spy.cs`). The figure is `Skeleton.For(Man, Knee)` posed by the game's own `walk` clip, then `Stand`, then turned to us and blended into `Aim`, each block filled flat black (`HudCanvas.FillHull`, new, with `Disc`). The coat is cut a little fuller than the body, with a collar and a hat's brim, so the outline reads. The lens starts ahead of him and pans back to meet him, pushes in at 4.5 s, and freezes for 0.15 s at each click; grain, snow, a dark-cornered lens, footprints. The shot is a flash at his hands and the picture going white. Nothing of the hard rule is in it: no barrel, no dot, no blood, no dinner jacket. **Seen at four beats as stills; never moving.** There is no new turn-and-aim clip: two existing poses are blended, which is cheaper and may be enough.
2. **Death.** At 0.6 s the world stops (the window steps the sim no more) and the view is washed to grey, lined like a monitor, with the intro's ring and a frame number on it and a shutter's click; then the bars, then the form. The wash is a grey veil, not a true black and white: the HUD can't take the colour out of what is under it. **Not seen.**
3. **Motion on the desk.** A page turn is a leaf standing up from the spine for 0.15 s over pages that have already changed. Back from a finished mission the `CLOSED` stamp lands a size too big and settles, and half a second later the next case's seal flies off its tab. A shredded card goes down in twelve strips. `ISSUED` is on the black as the place comes up. Each is drawn from a clock the flow keeps (`SincePageTurn`, `JustClosed`, `LastShredded`) and none holds a key. **None seen moving.**
4. **Dossier content.** Ellery's signature under the order's last line, on whichever page that falls. The site's photograph is real for the stand-in: the view behind the menus, which is the rig, washed towards grey; it is also on the open folder at case select. Equipment says "Body armour: none issued". Seen.
5. **Polish.** `SETTINGS` on the drawer's label opens a typed sheet: flashes and shake, spoken voices, music; kept in `settings.json` beside the save files, for every file alike. Flashes off drops the whole-view red wash, the view's jolt, the shutter's blink and most of the shot's white; the edge flash that says where a hit came from stays. Voices off brings the murmur back. Seen as a still; switching not tried by hand.

**Gavin's standing words from the same message, logged as D-130:** levels begin with health only, no body armour (already so: nothing changed); the old rig stays as a demo and test level; the level designer is shelved for now (it stays on the drawer and is not worked on); layouts for Barracks and a new rig are coming from him, with loadouts and dead drops.

3 new tests, 1137 in all.

## Feedback

**First play of the paper front end, 23 Dec 2026.** Gavin's words, each with what it was and what happened. 31 new tests in the round so far; 1113 in all, 0 warnings.

| # | Gavin said | Kind | What happened |
|---|---|---|---|
| 1 | "when he takes a shot at the screen it is centre then offset on the word, can it remain where it is after instead, or he takes a few shots and the one that sticks becomes the one to the side" | Bug | **Fixed, the first way.** The lens's ring and its cracks are now in one place for the spy and the title alike: round the second I (`PaperScreens.TitleRing`). Nothing jumps. The several-shots version wasn't built. Seen as a still of the spy; the change-over itself not seen moving. |
| 2 | "the general menu screen is good, but halcyon platform etc doesnt fit at top of dossier" | Bug | **Fixed.** The folder's tab is as wide as the case's name. Seen. |
| 3 | "we also want to begin adding those smaller briefing areas from the other team members as the brief notes" | Design, asked for now | **Begun.** A mission can carry notes (`MissionDef.Notes`, a `DossierNote` each: who, and what). Hask is pencil under the photograph on the orders spread; Marsh is a yellow note under the equipment list; Quill is a green slip with singed corners opposite it. The rig has one of each, in STORY's voices and with no plot in them. **Marsh is on the second spread, not the first as the spec has it:** on a 4:3 screen the orders run onto the facing page and there is no room left there. Seen in both sizes. Not built: Ellery's signature, notes that depend on what you have done, a field for them in the level designer. |
| 4 | "lose plan of the site, looks messy" | Design | **Gone.** The second spread is the equipment signed out, and the two notes. |
| 5 | "the zoom in the photo to the level isnt implemented, its just a straight up start level, at least do a cross fade and a scene set such as location, date/time and level name fade over before you begin" | Design | **The fade and the scene set are in; the zoom is not.** The mission comes up out of black over about a second and a half, with the case's name, the place and the hour at the lower left for five seconds (`PaperScreens.DrawArrival`; `MissionDef.Place` and `.When`). **It plays over the mission and never holds a key back**, as the spec asks; say if you would rather it held you. It is a fade through black, not a true cross fade from the dossier's picture. **Not seen on screen.** |
| 6 | "the scientist in the mission bends over weirdly and doesnt sit neatly" | Bug | **Fixed.** The cower was a deep squat with the thighs past level, which folded the coat. It is now down on both knees, sat back on the heels as the hostages are, hands up by the head. Seen in a still (`--bay all --frighten`). Going down into it and getting up again not seen. |
| 7 | "when youve failed the mission it should show over the bottom left continuously with suggestion to abort" | Design | **Done.** `MISSION FAILED` in red with `ESC, THEN ABANDON THE CASE` under it, at the lower left for as long as you play on, above the message line. A test. **Not seen on screen.** |
| 8 | "we need noises for hitting enemies, and you getting hit as well, slight flash when hit so we know like in GE64, maybe minor knockback like in there too" | Design and tuning | **Done, all first guesses.** Your round landing on somebody is heard at your own ear (`hit_mark`). Being hit is a body punch (`hit_taken`), one of three cries, the whole view reddening for a moment (`HudRenderer.WholeViewFlash` 0.22) before the edge flash that was already there, a jolt of the view (`GamePresenter.HitJolt` 0.55), and a knock away from the shot (`PlayerTuning.HitShoveSpeed` 2 m/s, about 4 cm). **The knock was 4 m/s (16 cm) at first and broke the fairness tests:** guards hit a standing player a fifth less often because he was no longer where they aimed. So most of the knock is the view's jolt. None of it felt or heard. |
| 9 | "we need a range of noises for when guards take a hit, and when they die, as well as get knocked out. Maybe we eventually replace these with actual voice clips generated via the third party lib polygunner uses as well?" | Design; the second half an idea | **A range is in:** four grunts, four death cries, three knock-out groans, never the same twice running, each man pitched a little differently and a woman higher. Dummies and practice targets have no voice. They are synth buzzes shaped like cries, not voices. **Voice clips are in the backlog** with what PolyGunner does: eSpeak NG makes the speech (a GPL program run by hand, its output free to ship) and a vocoder of our own turns it into a robot. Whether that suits people rather than a ship's computer is the open question. Not heard. |
| 10 | "itd be nice to have a leading theme that lasts the duration of the intro, a loop theme on the general menu/brief screen and noises as you move about like pages turning or stamps being made etc." | Design | **Done, as first guesses nobody has heard.** `Game/Audio/Music.cs` holds two tunes written as notes for the game's own synth: a ten-second theme in D minor under the credits and the spy that stops short of the shot, a chord the title lands on, and a quiet walking-bass loop at the desk. `FlowSounds` gives every press its noise by what it changed: a drawer, a card sliding, a page, a stamp on going in, the shredder, a buzz for a case that isn't built. The projector, three shutters, the silenced shot, the lens, the bars and the form's stamp sound at their moments. **Plain on purpose and unlike any film's or game's theme.** If the tunes are wrong they are a few lines of notes each. |
| 11 | "can grenades and small explosions of things actually make an explosion/smoke effect" | Design | **Done.** Every explosion throws out fire that swells and is gone in half a second and smoke that rises and thins over three, sized by the blast: an alarm button's pop is small, a fuel drum is not (`EffectsView.Puffs.cs`). Flat pictures facing the eye, as the period did it. The fireball seen in a still (`--bay all --blast`); the smoke barely, and neither moving. No test: it needs a graphics device. |
| 12 | "i do wish being in darkness was a bit more stealthy, currently guards generally spot you even if you take out lights" | Tuning, with a cause | **Two numbers were wrong for it.** Full dark only halved a guard's sight, to 15 m, which is most rooms end to end; and a room with every lamp shot out still glows at up to 0.2, which counted as only two thirds dark. `GuardTuning.DarkScale` 0.5 → 0.25 (he sees 7.5 m and takes four times as long); `DarkBelow` 0.1 → 0.2 and `LitAbove` 0.4 → 0.45, so a room with its lamps out is dark. Tests rewritten to the new numbers, one added. Not played. An alert guard is still quick: say if the dark should blunt that too. |
| 13 | "more sfx for things like using items" and "general noises for hacking, copying files, etc." | Design | **Done.** A card, a key, a gadget and papers each sound different to pick up; a card reader, a key lock, a terminal, a breaker or generator and a safe each sound different to use; the decoder chirps; a jammed camera warbles into static; a terminal's menu ticks as you move through it; data chatters down the wire while files copy and three pips say it is done (`Sounds.Gear.cs`). Not heard. |
| 14 | "voice clip attempts vs just generic noises, more lines that get read out that are louder or quieter depending on distance" | Design | **Done: 123 clips made** (Gavin: "download a copy and go for it"; D-128), 3 MB in `assets/voices`. Not heard by anyone: they are a speech program's voice, treated, and may well sound like one. Every guard line in two voices and every radio line (123 in all) has a clip name; the game plays the clip from where the man stands, so it is louder near and quieter far, and muffled through a door, as his murmur was. Made with eSpeak NG 1.52.0, downloaded and unpacked to a temp folder, not installed (`tools/voicegen/README.md`). One command remakes them all. |
| 15 | "a level theme and level theme that is more intense when alarms and intense moments happen" | Design | **Done.** Two versions of one theme, the same length and tempo, playing in step: a sparse one while nobody knows you are there, and one with the bass doubled, a drum and horn stabs. It tightens in under a second when the alarm rings or a guard on his feet has spotted you, and lets go over about six seconds once nobody has (`SoundDirector.Hunted`, `TenseRise`, `TenseFall`). One theme for every level for now. Not heard. |
| 16 | "we also want mission complete and mission failed wipeouts" | Design | **Done for complete and for withdrawing; death keeps its black bars.** A folder shuts over the last view from both sides, a stamp comes down on it (`CASE CLOSED` in red, `WITHDRAWN` in blue), and the folder drops away to show the report or the desk. 1.35 s, and it never holds a key back. The shut folder with its stamp seen in a still; the rest not seen moving. |
| 17 | "dont just randomly write sparow in the redact effect at the end" | Bug | **Gone.** The bars finish on black and stay black until the form. |
| 18 | "a dossier viewing soundtrack" | Design | **Done.** A slower, emptier loop with a wall clock ticking in it plays while a dossier is open; the desk's loop gives way to it and comes back. Not heard. |
| 19 | "wow theyre super loud and sound very robotic, like no inflection or tonality to them" (the voice clips) | Tuning, and a limit | **Loudness fixed by measuring; the robot only softened.** The first clips were driven hard and brought to full level: about 0.3 loud for plain talk, more than a pistol shot (0.27). They are now made to a set loudness (`Voices.TalkLevel` 0.1, `ShoutLevel` 0.2, `RadioLevel` 0.12), a little under the murmurs they replace. For tone: the drive that flattened them is cut to a third, the speech program is asked for its widest pitch range and marked-up emphasis on shouts, and it speaks slower. **It is still a formant synthesiser and will still sound like one.** A natural voice needs a different kind of program (a neural one such as Piper, MIT, offline); that is a new download and Gavin's call. Not heard. |
| 20 | "sure the voices need to be mit and get third party acknowledged at bare min" and "we'll need some degree of variation amongst clips so its not just one voice saying everything" | Design | **Remade with Piper, a neural speech program (MIT), in place of eSpeak NG.** Three speakers whose voice data is public domain give five voices: four for guards, taken in turn so men talking together differ, and one for the radio; each guard is also pitched a shade apart from the next. 245 clips, 7.7 MB. **`THIRD-PARTY-NOTICES.md` is new** and names the program, the three models, their maker and their licences. Models that are non-commercial or share-alike were read and refused. **The three speakers are American:** no British male voice is MIT or freer; three are CC BY 4.0 (attribution only), which the notices file would already cover, if he will have them. Not heard by anyone. |

**Found on the way:** about one smoke run in ten never finishes and has to be stopped, with no error and no dialog. It happened three times today, on different screens, and never twice running. Not explained, and not known to be new: Gavin was using the PC at the time.

**New for pictures:** `--screen dossier2` and `dossier3`; `--frighten`; `--blast`; `--screen report --time 0.15` catches the wipe. 1133 tests after the second batch (rows 12 to 18).

## Result
