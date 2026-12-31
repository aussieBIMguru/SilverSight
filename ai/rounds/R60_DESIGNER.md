# R60: The level designer comes out

*Started 31 Dec 2026 · Unattended · Status: Closed*

## Goal

The game no longer carries a level designer nobody builds with. Everything else plays exactly as it did.

Gavin, 31 Dec 2026: "ive been considering phasing out the level builder, thoughts? is it worthwhile leavingin? is it unnecessary overhead to keep building up". To Claude's advice, that the designer should go and `LevelBuilder` stay: "I agree with your take on the level editor systems".

## Settled questions

| Question | Answer | By |
|---|---|---|
| Does the designer stay? | No (D-603) | Gavin ◆ |
| Does `LevelBuilder` stay? | Yes: every mission is written with it | Gavin ◆ |
| What of a level somebody made in version 1.0.0? | It is still read, and still lies on Act One's desk (D-607) | Claude ◇ |
| What of the checker the designer brought with it? | It stays: 25 or so of the missions' test files rest on it (D-608) | Claude ◇ |

## The questions the backlog asked first

- **Does any debug panel need Dear ImGui?** No. Only the designer's panels used it.
- **Does game code or a test use `LevelCheck` or `Polygons`?** The game uses neither. The missions' tests use `LevelCheck`; nothing outside the designer used `Polygons`.
- **Is `LevelJson` still wanted?** Yes, for `halcyon.json`, for levels of the player's own, and by the tests of several missions.

## What went

- The panels, the editor, the plan, the commands, the history and the snapping; `--edit`, `--pointer`, `--tool` and `--edit-play`; `dev.ps1 edit`; the drawer's line and its page; the example level; the guide (`ai/DESIGNER.md`).
- **Dear ImGui**: the package, its native library, our binding to it, unsafe code in the engine, and four licences.
- Six test files that tested only the designer.

All of it is in git at `d194140`.

## What stayed

- `LevelCheck` and `MachineCheck`, with the few lookups they borrowed from the designer's commands in a file of their own (`LevelThings`).
- `LevelFiles`, cut down to reading.
- `LevelJson` and `LevelBuilder`, untouched but for comments.

## Done when

- [x] Nothing in the code, the build, the installer or the public pages speaks of a designer the game has not got
- [x] 0 warnings, all tests pass
- [x] The drawer seen on screen, with and without the credits' line
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**One phase, 31 Dec 2026.** The checker's and the files' tests were written again without the designer's commands: levels made with `LevelBuilder`, files with `LevelJson`. The drawer's own test now walks its three lines. The drawer holds four lines at most, so the closer setting that five needed went too.

## Result

The drawer reads SHRED A FILE, SETTINGS, CREDITS (once earned), QUIT. The numbers are in the handover.

**Not done:** the installer hasn't been built since, so `publish.bat` is worth a run before 2.0.0: the check for `cimgui.dll` and the example level's own line are gone from it. `CLAUDE.md`'s first paragraph still says "and an in-engine level designer"; that file is Gavin's to change.
