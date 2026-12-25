# R36 stream C: the ending

*25 Dec 2026 · branch `r36-ending` · unattended · Status: done, to be merged and played*

STORY §5's three scenes, then the credits, then the desk, after COUNTDOWN (`case.countdown`) is closed. Before this round, closing the last case put the player back at the desk.

## How it is built

- **Three real sets**, each a small level nobody plays: `Sim/Levels/Ending.cs` (the boat), `Ending.Office.cs` (the office, the corridor, the plain room), `Ending.Room.cs` (the long table). `Ending.Build(scene, facts)`; bays `ending.escape`, `ending.office`, `ending.room` with `+ellery`, `+corvane`, `+evidence` marks (`Ending.BayOf`, `TryParse`; `Bays.BuildRig` knows them, so `--bay ending.room+evidence --view ...` works for composing a shot).
- **A script per scene**, pure data and a function of the seconds since it began: `Game/Screens/EndingScript.cs` (camera keys with cuts, lines, cues that show, hide, slide and light things, what falls astern, the music's name).
- **The flow**: `FlowScreen.Ending` and `FlowScreen.EndCredits` (`ScreenFlow.Ending.cs`). Closing the last case: report, any key, the three scenes, credits, desk with the CLOSED stamp. A key moves on one scene, but not in a scene's first second (`EndingSkipLockSeconds`). Seen again from the story folder with Tab once earned (`EndingEarned`).
- **The window**: `GameHost.Ending.cs` builds the set, steps it, places the free camera from the script each frame, plays cues and clips. Words are the game's own subtitle. `PaperScreens.Ending.cs` draws the black bands, the fades and the closing credits (the opening's two cards, then the name with nothing to press).
- **Launch arguments**: `--screen ending.escape|ending.office|ending.room|ending.credits` (with `--time s` for a moment of it), `--ending ellery,corvane,evidence` (any of the three, or `none`) to pretend what was done; `--ending ...` alone plays the whole ending.

## STORY's table, row by row

| Row | What is built |
|---|---|
| Took Ellery alive | Office scene's last shot: the plain room with Ellery sat writing, her pages beside her; Hask says the line with "Meridian" in it |
| Didn't | The plain room's chair is empty and the pad blank; nothing is said there, and no line anywhere has the word; her birthday card stands in the out-tray on the desk |
| Spared Corvane | A postcard of Vienna on the blotter; Hask bends over it and reads, and reads again; not a word is different for it |
| Didn't | The matchbook on the blotter instead |
| All 16 evidence | Room scene: a lamp comes on his face, the file slid over is marked SPARROW, and he opens it |
| Fewer | The lamp never lights, the file's label is in shadow, and it is never opened |

Also STORY §6, "a one-armed man waves in the final office scene": Pemberton, in the corridor outside the open door.

## Words written, for Gavin to check

- Marsh (STORY's own, word for word): "Do come home. Somebody has to sign for the damage, and I've put your name down."
- Hask (STORY §5's sentences, given to him to say): "The summit goes ahead. Everyone is pleased and nobody is certain."
- **Hask, Claude's:** "I have asked twice for another chair. I am told it goes with the office."
- **Hask, Claude's, only if Ellery is alive:** "Maud is writing it all down for me. They have a name now, Sparrow. Meridian."
- Subtitles name the speaker: "MARSH: ...", "HASK: ...". On the story folder's key line, once earned: "Tab: the ending".
- Closing credits: the opening's two cards unchanged (PRODUCED WITH: CLAUDE CODE; AUTHOR: GAVIN NICHOLLS), then SILVERSIGHT. Nothing new.

All four lines have clips.

## Decisions to log

- **"Her chair is empty" is read as the chair in the plain room**, not the office chair, since scene 2 has Hask in Ellery's old chair in every version. If Gavin meant the office chair, the dead-Ellery version should have Hask standing: one place to change (`Ending.BuildOffice`).
- The scenes run 20 s, about 25 to 27 s, and 25 to 33 s: over STORY's "10 to 20 seconds" for the last two. All skippable.
- Marsh's radio voice is a new voice id `mr` (her cast, the radio's treatment); Hask in the room is `h` (the radio's cast, untreated). No existing clip changed; four new clips in `assets/voices`.
- Music: escape = the motif slowly on a horn, resolving to D major (new); office = the dossier's loop, which is STORY §8's "clean and warm ... the last office scene"; room = STORY's "four notes on a piano, unresolved" (D A G E over a low B flat and F), with a fourth statement for the longer evidence version; credits = the title theme and chord. Mastered with `Music.Master` to `EndingEscapeLevel` and `EndingRoomLevel`.
- The ending plays every time the last case is closed, not only the first.

## Engine rules added (general, off by default)

- `Outfit.EmptySleeve`: nothing drawn below the left elbow. Only looked at; hit blocks unchanged.
- `EndingClips` (found through `StoryClips.Find`): `sit_table`, `sit_read`, `sit_desk`, `sit_write`, `wave`.
- Outfits at the end of the list: `hask`, `meridian`, `pemberton`.

## An engine bug found and left alone (for the backlog)

**Staged scenery is drawn twice.** `LevelBuilder.Staged` promises a prop "drawn by itself and not as part of its room, so it can go", and `GearView` does draw it, but `RoomMeshBuilder.BuildScenery` bakes it into the room's scenery as well: it leaves out turned, passing and moving props and not ones with `Breaks`. The two copies flicker through each other in stripes, and by the code the baked one stays when the prop is gone or moved. FREIGHTER uses `Staged` for its gangway and its boat's falls, so the "gone" ones probably still show there; that was read in the code and not looked at in the level. Likely fix: `&& prop.Breaks == 0` in `BuildScenery`, with a test. The ending's sets do not use `Staged`.

## Shared files touched

`Voices.cs` (two voice ids, one cast line, ending lines added at the end of `AllLines`), `TextureCatalog.cs` (14 textures at the end), `PoseClip.cs` (three outfits at the end, `EmptySleeve`), `StoryClips.cs` (one line in `Find`), `Bays.cs` (one line), `FigureView.cs` (the empty sleeve), `ScreenFlow.cs` (two enum values, `Advance`, the report's key, the story's Tab, `JumpTo`), `FlowSounds.cs`, `PaperScreens.cs` (two cases, `DrawTitle`'s prompt), `PaperScreens.Story.cs` (the key hint), `GameHost.cs` (two lines), `GameHost.Flow.cs`, `LaunchOptions.cs`. Not touched: `Cases.cs`, `ScreenFlow.Views.cs`, `PaperScreens.Cases.cs`, any `Lair*` or `Countdown*`.

After the merge: the ending and PLATFORM's seal both hang on the last case being closed (`ScreenFlow.EndingEarned` here, `Cases.CampaignFinished` on `develop`). They agree; one could use the other.

## Tests

`Screens/EndingTests.cs` (a test for each row of the table, both ways; every version of every set builds and the camera never leaves it; the facts read from a file, with fifteen of sixteen not enough; the empty sleeve; the lines have voices; sounds once each; the music's length and level) and `Screens/EndingFlowTests.cs` (report, scenes, credits, desk; the one-second lock; every other case unchanged; Tab from the story only once earned; the launch names). No older test was changed.

A fault in the first build, now fixed and tested: with less than all the evidence, the opened file with SPARROW at its head lay on the table through the whole room scene.

## Stills looked at

| Scene | What it shows |
|---|---|
| Escape, 3 to 4.5 s | The boat's stern with a lifebelt and a crate, the sea, a coned volcano with a thread of lava and leaning smoke against a dawn sky, Marsh's subtitle |
| Escape, 12 s | Half way round the turn: open sea, one post of the wheel's screen. An empty moment of a second or two |
| Escape, 17 s | The bow through the screen's frame, the sun just clear of the sea |
| Office, 4 s (both of Corvane's versions) | The whole office by day: Hask at the desk in the red chair, the window over roofs, Pemberton with his arm up in the lit doorway, the subtitle |
| Office, 15 to 16 s | The desk: matchbook on the blotter and only papers in the tray (Ellery alive); postcard under Hask's eyes and the card with the bird in the tray (Ellery dead, Corvane spared) |
| Office, 18.5 to 21 s | The plain room: Ellery writing, her pages beside her, Hask's line; or the empty chair and blank pad with no words |
| Room, 2.5 to 5 s | Down the table under the hanging lamps: eight people as black shapes against dim panelling, one at the far end |
| Room, 7 to 12 s | VARRICK's file, then WRITTEN OFF on it, then the other file beside it with its name in shadow; his hand and cufflink at the table's edge |
| Room with all evidence, 14 to 21.5 s | The file marked SPARROW; his face lit, grey-haired; the file open at a page with a blacked-out photograph |
| Room, last shot (both versions) | The cuff and the link: a circle cut by an upright line |
| Credits, 2, 6 and 11 s | The two cards, and the title without "PRESS ANY KEY" |

## Checked

`.\dev.ps1 check` all green: 2,919 tests passed, 1 skipped (the skipped one is not from this stream). The whole ending with everything done was left to run in its window for 108 seconds, long enough for the three scenes and the credits: it was still running and answering at the end, with no errors printed. Nobody watched it.

## Never seen or heard

Nothing has been watched moving: every camera move, the slide, the stamp landing, the wave, the lamp coming on, the fades. No music and no clip has been heard. Every time in the scripts is a first guess.

## Left

- STORY §3 says that after the end the results screen counts the Meridian's symbols you walked past, and that every dossier page is unlocked with Ellery's signatures circled in pencil. Neither was in this stream's task, and neither was built here.
- The endings' files are in `assets/textures/generated`; the levels are built in code and are not in `assets/levels`, as nobody plays or edits them.
