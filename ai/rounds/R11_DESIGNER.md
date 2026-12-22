# R11: Level designer

*Outlined 22 Dec 2026 · Milestone M6 · Unattended · Status: Outlined*

**This is an outline, written before the rounds ahead of it were built.** Start by checking it against the code, the handover and Gavin's latest feedback. Correct it, fill in the numbers, then build.

## Goal

Draw a small level from nothing, put guards and a locked door in it, and press F5 to play it. Then rebuild the rig in it.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What must it do? | BRIEF §13 | Gavin and Claude |
| What is it built with? | Dear ImGui through `ImGui.NET`, inside the game's exe | Claude (BRIEF §3) |

## In scope

Plan and 3D views; rooms, portals, doors, props, lamps, pads; guards, patrols, devices and links; validation; undo; save and load; play from the cursor; the bot's route.

## Out of scope

Objectives and difficulty settings (added with M7), sharing missions, texture painting.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | ImGui in the window | Panels draw over the game with mouse and keyboard, in a new `--edit` mode. **If ImGui.NET won't run with this MonoGame, stop and say so.** | |
| P1 | The document | Editing as a pure layer in the sim project: commands, snapping, undo by whole-level snapshot, stable ids. Fully tested with no window. | |
| P2 | Plan view | Draw a room's outline, drag corners and walls, split into convex rooms, join rooms, place portals and doors, one floor at a time. | |
| P3 | 3D view | Fly, pick, set heights, slopes, textures and lamps. Changes re-bake quickly enough to feel live. | |
| P4 | People and wiring | Guards, patrols, pads, devices; links drawn as lines; sight cones and sound shown as overlays. | |
| P5 | Check and play | Validation list that jumps to each problem; F5 plays from the cursor with unsaved changes, Esc comes back; the bot's route on the plan. | |
| P6 | Prove it | Rebuild two parts of the rig from nothing in the designer and compare. Wrap-up, with a one-page guide for Gavin. | |

## Watch for

- **Gavin works in Revit all day.** He will expect snapping, clear selection, numbers he can type, and undo that never lies. Plan view is where this succeeds or fails.
- Never lose work: save safely with a backup, and autosave.
- Test projection and picking at real window sizes, not only in unit tests.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

## Feedback

## Play-test sheet

Must cover: could you build a three-room level in ten minutes without help; what did you reach for that wasn't there.

## Result
