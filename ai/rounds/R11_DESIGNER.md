# R11: Level designer

*Outlined 22 Dec 2026 · Started 23 Dec 2026 · Milestone M6 · Unattended · Status: Play-test (built 23 Dec 2026; nobody has used it with a hand yet)*

Started straight after R10's build, **before Gavin has signed off the engine**, on his instruction (D-120). The outline was checked against the code on 23 Dec 2026; what changed is under "Settled questions".

## Goal

Draw a small level from nothing, put guards and a locked door in it, and press F5 to play it. Then rebuild parts of the rig in it.

## Settled questions

Unattended, so each of Claude's is a default Gavin can overrule (D-121).

| Question | Answer | By |
|---|---|---|
| What must it do? | BRIEF §13 | Gavin and Claude |
| What is it built with? | Dear ImGui through `ImGui.NET` (MIT), inside the game's exe. Our own MonoGame binding for it lives in the Engine; the panels in the exe. | Claude (BRIEF §3) |
| What is the document? | A `LevelDef`, the same records the game loads and R10 writes as JSON. No second format. Undo is a stack of whole `LevelDef`s: the records are never changed in place, so a snapshot is one reference. | Claude (BRIEF §13) |
| How do rooms join? | **Rooms are the spaces; walls are the gaps between them.** Two rooms that touch along an edge, and whose heights overlap, are open to each other: the designer makes that portal itself and remakes it whenever either room moves. To put a wall between two rooms, leave a wall's thickness between them, as a real wall has; a doorway or a window is then a small room across the gap, made by the door tool. This is how the rig is already built, and how someone who draws buildings thinks. | Claude |
| What shape can be drawn? | Any simple outline. A concave one is cut into convex rooms on the spot (D-50), which join by the rule above. | Claude (ENGINE §3) |
| Where do levels live? | `assets/levels/halcyon.json` is written from the C# builder and never edited by hand (a test holds it). The designer's own levels are in `assets/levels/custom/<name>.json`, which no tool but the designer writes: the same split as textures. `--edit <name>` opens one or starts it; `--level <name>` plays one. Saving keeps the last file as `.bak`; an autosave is written beside it. | Claude |
| What is "the bot's route"? | The route planner's own path from the start pad to the cursor, and every guard's patrol, drawn on the plan: what a guard or a bot would walk. A bot that plays a designed level end to end needs objectives, which are R12. | Claude |
| How is it proven, when Claude can't use a mouse? | The editing is a pure layer in the sim project with a test for every command: what a click does is one call. Parts of the rig are rebuilt by those calls alone, from nothing, and compared with the builder's. The window is proven by stills: the editor opened on the rig, each panel, the plan and the 3D view. **Dragging, clicking and typing in the window are not tested by anyone until Gavin does.** | Claude |

## In scope

Plan and 3D views; rooms, joins, doorways, doors, steps, props, lamps, pads; guards, patrols, devices, items, links; validation; undo; save, load, backup, autosave; play from the cursor; routes on the plan.

## Out of scope

Objectives and difficulty settings (R12), sharing missions, texture painting, a bot that plays a designed level, moving lights' and lasers' finer settings beyond typed numbers.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | ImGui in the window | Panels draw over the game with mouse and keyboard, in a new `--edit` mode. A still shows them. **If ImGui.NET won't run with this MonoGame, stop and say so.** | Done |
| P1 | The document | Editing as a pure layer in the sim project: commands on a `LevelDef`, joins remade, concave outlines cut, snapping, undo and redo by snapshot, stable ids. Fully tested with no window. | Done |
| P2 | Check and files | The validator (BRIEF §7's list) with each problem pointing at the thing at fault. Save, load, backup and autosave, never losing work. `--level` plays a file. | Done |
| P3 | Plan view | The level drawn in plan, floor by floor; pan, zoom, grid; pick a room, corner, wall or thing; tools to draw a room, move things, make a doorway, place each kind of thing. The picking and tool logic is pure and tested; the drawing is seen in a still. | Done |
| P4 | 3D view and properties | The game's own picture of the document beside the plan, rebuilt after each change; fly; a properties panel with numbers to type for whatever is selected; textures and lamps. | Done; flying not tried |
| P5 | People, wiring and play | Guards and patrol routes, devices and their links drawn as lines; sight and sound overlays; the validation list that jumps to each problem; F5 plays from the cursor with unsaved changes and Esc comes back; routes on the plan. | Done, **except the sound overlay** (backlog); sight is a plain cone, not what walls hide |
| P6 | Prove it | Two parts of the rig rebuilt from nothing by commands alone and compared with the builder's. A one-page guide for Gavin. Wrap-up. | Done |

## Watch for

- **Gavin works in Revit all day.** He will expect snapping, clear selection, numbers he can type, and undo that never lies. Plan view is where this succeeds or fails.
- Never lose work: save safely with a backup, and autosave.
- Test projection and picking at real window sizes, not only in unit tests.
- Nothing here can be clicked by its author. Keep every decision a click makes in the pure layer, where a test can make it; keep the ImGui code so thin there is nothing in it to get wrong but layout.
- The rig's own file must stay the builder's. The designer must not be able to save over it.

## Done when

- [x] Every phase is done (P5 without the sound overlay, which is in the backlog)
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

## Progress log

**Start, 23 Dec 2026.** Baseline: 0 warnings, 870 tests pass (one measurement skipped by design), `.\dev.ps1 check` green, tree clean at `a1d5e89`.

**P0, 23 Dec 2026: ImGui in the window. Go.** `ImGui.NET` 1.91.6.1 (MIT) is pinned and restores. `Engine/Ui/ImGuiLayer.cs` is our own binding: it feeds Dear ImGui the mouse, keys and typed text and draws its vertex lists with the graphics device (the Engine's one use of unsafe code, to copy them out of native memory). `--edit` opens the game with a panel over its own picture, the mouse free and the sim's debug overlay hidden. **Seen as a still:** a panel with a title bar, text, a text box, a number box with its plus and minus, and a button, drawn sharp over the deck. **Not tested by anyone:** the mouse and keyboard reaching the panels (a smoke run reads no devices); that is the first thing Gavin's play will show.

**P1, 23 Dec 2026: the document.** `Sim/Design/`, with no window anywhere near it:

- `LevelEdit`: every change as a pure function from one `LevelDef` to the next, returning the new level or the old one and a reason. Rooms: add (a concave outline is cut into convex rooms), change, move a corner, move a wall, move a whole room with its contents, delete. Doorways and windows as small rooms across a wall, with the door between two halves. Steps. Every kind of thing in a room: add (it finds its own room and its own name), change, move (it changes room as it crosses), delete (its name comes out of patrols, links and chats). Rename a room everywhere. Patrols and links.
- `LevelEdit.Relink`: the joins, remade after every change to rooms. A door stays with the join between the same two rooms.
- `Polygons`: tidy an outline, test it, cut it into convex pieces (ears clipped, then neighbours joined back where still convex).
- `LevelDocument`: the level and its history. Undo and redo by whole level; a drag is one step however many places it passed through, and can be called off; dirty since last save.
- `Snap`: corner first, then a wall's thickness off a wall, then the wall, then the grid.

**The join rule holds on the rig.** `Relink` run on the rig's hundred rooms gives exactly the portals its builder made by hand: every doorway, stair, ramp and ledge, same ends, same sill and head, same door. So D-121's rule is not a simplification of how the rig is built; it is how the rig is built.

37 new tests, 907 in all. Nothing here has a picture: there is nothing to see yet.

**P2, 23 Dec 2026: check and files.**

- `Sim/Design/LevelCheck.cs`: the validator. Rooms overlapping on one storey; things outside their rooms or naming rooms that are gone; readers and locks with no door, locks whose key is nowhere, links and terminal lines to things that aren't there; guards sent to pads that aren't there, or along a patrol no man fits through; no start pad; an item nobody can reach (a key behind its own door) as an error, a room nobody can reach as a warning; two things with one name; and everything the level itself reports as it is built. Each problem is in plain words, says what to do, and points at the thing at fault with a place to look. It never throws.
- **It earned its keep at once: it found a mistake in the rig.** R10's boat landing was open to the sky directly under the lamp store. Fixed there (the landing is now a roofed dock); see the correction in R10's file.
- `Game/Design/LevelFiles.cs`: `assets/levels/custom/<name>.json`. A save is written whole to a temporary file, read back, and only then takes the old file's place, which is kept as `.bak`. An autosave sits beside the saved level without touching it, and is offered when it is newer. Names are letters, digits, hyphens and underscores, so a name can't point outside the folder. Every failure is a message, never an exception.
- `--level <name>` plays a designed level from its `start` pad; if it can't be read, the rig is played and the reason printed.

21 new tests, 928 in all. The rig has no errors from its own checker.

**P3 to P5, 23 Dec 2026: the designer itself.** Built as one piece, because a plan with no picture beside it and no properties couldn't be judged.

- `Game/Design/PlanView.cs`: the plan's camera (pan, zoom about the pointer, fit), which storey is showing, and what is under the pointer: things first, then corners, then walls, then a room's floor.
- `Game/Design/EditorState.cs` (+ `.Tools`): **every decision a click makes.** Seventeen tools: select and move (a corner, a wall square to itself, a room by its floor with all in it, a thing), room, outline, doorway, steps, crate, pad, lamp, guard, device, item, alarm button, laser beam, searchlight, ladder, patrol, link. A drag is shown as it goes and is one step of undo; a drag through somewhere impossible stays at the last place that was possible; Escape puts it back. No ImGui anywhere in it.
- `SilverSight/Design/DesignerUi.cs` (+ `.Menu`, `.Plan`, `.Properties`, `.Properties.Things`): the panels. Tools and their settings on the left; the plan in the middle (grid at the snap step, rooms, joins green, doors amber, locked doors red, rails yellow, every kind of thing with its own mark, patrols, links, a guard's cone of sight, the way from the start to the pointer); the game's picture top right (Tab swaps it with the plan); properties with numbers to type for whatever is picked; the list of problems, each a click away from the thing at fault; a status line with the pointer's place, what it snapped to, and the last thing done or refused.
- `GameHost.Edit.cs` (+ `.Files`): the window's part. The level is rebuilt into the game's own picture whenever it changes (at most every 0.15 s during a drag). Hold the right button over the picture to fly. New, open, save, save as, the backup, an autosave every minute, opening a newer autosave as a change that undo takes back. **F5** plays the level as it stands from the pointer, with unsaved changes; **Esc** comes back and nothing that happened there has changed the level.
- `Game/Design/ExampleLevel.cs`: a small gatehouse (a yard open to the sky, a guardroom, a corridor, a locked vault with its card and reader, a patrolling guard, a camera and the breaker that turns it off), **made by pointer events alone**, in the order the guide gives. It is `assets/levels/custom/example.json`; a test holds the file to the recipe, and another plays it for twenty seconds.
- `.\dev.ps1 edit [name]`.

**A way to see a click without touching the mouse.** A smoke run reads no devices, so `--pointer x1,y1,x2,y2` gives the panels a pretend pointer that presses and drags, `--tool name` starts with a tool in hand, and `--edit-play [back]` does what F5 and Escape do. Stills of each were looked at.

**That found two faults a hand would have hit in the first minute:**

1. *Snapping was off altogether.* `new SnapSettings()` on a record struct is all zeros, whatever defaults its constructor declares. The first pointer test drew a room at 0.02 m, not 0. Now `SnapSettings.Standard`.
2. *Picking anything stopped the program.* Dear ImGui refuses "return true on Enter" for a number box, with a native assertion: a grey dialog, and the window frozen behind it. The properties panel asked for it on every number. Found by picking a crate with the pretend pointer and reading the dialog's text out of the hung process. Number boxes now keep what is typed until the box is left. Every kind of thing was then picked in turn; none stops it.

Also from looking: a thing put down right against a wall landed outside the room (the snap pulled it onto the wall's far side; it now goes where the pointer really is); a room opened to the sky was dark (ticking the box now gives it daylight, unless its light was set by hand); room names sat under the lamps (now in the corner).

**P6, 23 Dec 2026: proof.** `RigRemadeTests`: the secure wing and the lamp store are each made again from an empty level by the designer's own commands, in a person's order (draw each room, name it, set its properties; hang each door on the join that is already there because the rooms touch; put down every pad, crate, lamp, beam, searchlight, item, button, device and guard; link the devices one click at a time; send the guards on their patrols). What comes out has the same rooms to the last number, the same ways through with the same doors, and the same things in the same rooms as the builder's, and stands up as a level on its own. The guide is [`ai/DESIGNER.md`](../DESIGNER.md).

Five source files had grown past 500 lines and were split by concern.

19 new tests since P2, 947 in all (one measurement skipped by design); `.\dev.ps1 check` green; `artifacts/smoke.png` looked at (the corridor, unchanged).

## Feedback

## Play-test sheet

`.\dev.ps1 edit example` to look round one that is made; `.\dev.ps1 edit first` to make your own. The guide is `ai/DESIGNER.md`, one page. About thirty minutes.

**Nobody has used this with a hand.** The first five minutes are the test of whether the mouse, the wheel and the keyboard reach it at all.

| # | Try | Tell me |
|---|---|---|
| 1 | Open the example. Wheel to zoom, middle or right drag to pan, F to fit. | Does it move the way your hand expects from Revit? Which button did you reach for to pan? |
| 2 | Hold the right button over the 3D view and fly with W A S D. Press Tab. | Does it fly? Is the small view big enough to be worth having? |
| 3 | Click a room, a wall, a corner, a crate, the guard. | Is it clear what is picked? Did you ever pick the wrong thing? |
| 4 | Drag a corner, a wall, a crate, a whole room. Ctrl+Z each. | Does it snap where you meant? Does undo ever lie? |
| 5 | Type a new ceiling height and press Enter. Use the plus and minus. | Does the number take? Did the 3D view follow? |
| 6 | **The ten-minute level** (guide, "A level in ten minutes"), on a new level, without asking me anything. | How long did it take? Where did you stop and wonder? |
| 7 | Draw a second room a wall's thickness off the first, then cut a door. | Does "a wall is a gap" make sense once you've done it, or does it fight how you think? |
| 8 | Draw an L-shaped room with Outline. | Is being cut into two pieces a surprise or a nuisance? |
| 9 | Break something on purpose: delete the start pad; put the card in the vault. | Does the Problems list say it in words you'd act on? Does clicking it take you there? |
| 10 | F5 with the pointer in a room. Play. Esc. | Did you land where you pointed? Did you come back to the level as you left it? |
| 11 | Save, close, open again. Change something, close without saving, open again. | Was anything lost? (Closing from the File menu autosaves a named level, and the newer autosave is opened next time, with undo going back to the save. The window's own X does not autosave.) |
| 12 | **What did you reach for that wasn't there?** | Everything. This is the question that sets the next work on it. |

If a grey "Assertion failed" box ever appears, the panel asked Dear ImGui for something it refuses: tell me what you had just clicked.

## Result

**Built on 23 Dec 2026; waiting for Gavin to use it.** A level can be drawn from nothing, given a locked door, its card, a guard on patrol and lamps, checked, played with F5 and saved, and two parts of the rig have been made again by the same commands and match. That is the round's goal, as far as tests and stills can show it.

**What tests and stills can't show is whether it is any good to use,** and that is the point of a designer. Not tried by anyone: typing, shortcuts, menus, the wheel, panning, flying, and all of it in motion.

**Left out:** the sound overlay (how far a shot carries, drawn on the plan); sight drawn as what a guard can really see rather than a plain cone; painting one wall; copy and paste; picking several things; turning a room or a crate. All in the backlog.

**Decisions:** D-121 (the document and the join rule), D-122 (how the designer was built and proven).
