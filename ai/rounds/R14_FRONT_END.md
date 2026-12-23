# R14: Front end

*Briefed 23 Dec 2026 · Milestone M9 (the screens; music and radio are briefed separately) · Attended · Status: Planned*

**Don't start this yet.** Gavin chose to keep it as R14: after the engine sign-off (R10), the designer (R11) and the mission loop (R12). Ignore it in earlier rounds. Every number here is a first guess until played.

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
| P0 | Flow and progress | The whole flow above runs with plain placeholder screens, in and out of a stand-in mission. Unlocking and saving tested, damaged files included. | |
| P1 | Paper kit | New type and paper parts; one sample page looked at in both sizes and shown to Gavin **before** the rest is drawn | |
| P2 | Death and restart | Redaction, form, all three ways on; the under-2-seconds restart measured by a test | |
| P3 | Credits, spy, title | As timed above; stills at each beat; Gavin watches it | |
| P4 | File, clearance and case select | Cabinet, shredder, passes, desk, all three folder states, stamp and seal | |
| P5 | Dossier and launch | Mission 1's full dossier, bars, mashing and Start both tested, photo into live view | |
| P6 | Polish | Sounds, gamepad, 4:3, flash setting | |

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

## Feedback

## Result
