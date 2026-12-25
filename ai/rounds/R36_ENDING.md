# R36 stream C: the ending

*25 Dec 2026 · branch `r36-ending` · unattended · Status: building (see "Left")*

STORY §5's three scenes, then the credits, then the desk, after COUNTDOWN (`case.countdown`) is closed.

## How it is built

- **Three real sets**, each a small level nobody plays: `Sim/Levels/Ending.cs` (the boat), `Ending.Office.cs` (the office, the corridor, the plain room), `Ending.Room.cs` (the long table). `Ending.Build(scene, facts)`; bays `ending.escape`, `ending.office`, `ending.room` with `+ellery`, `+corvane`, `+evidence` marks (`Ending.BayOf`, `TryParse`; `Bays.BuildRig` knows them, so `--bay ending.room+evidence --view ...` works for composing a shot).
- **A script per scene**, pure data and a function of the seconds since it began: `Game/Screens/EndingScript.cs` (camera keys with cuts, lines, cues that show, hide, slide and light things, what falls astern, the music's name). `Apply(sim, t)` puts the set as it should be at `t`; `CameraAt(t)`; `LineAt(t)`; `Heard(before, after)`.
- **The flow**: `FlowScreen.Ending` and `FlowScreen.EndCredits` (`ScreenFlow.Ending.cs`). Closing the last case: report, any key, the three scenes, credits, desk with the CLOSED stamp. A key moves on one scene, but not in a scene's first second (`EndingSkipLockSeconds`). Seen again from the story folder with Tab once earned (`EndingEarned`).
- **The window**: `GameHost.Ending.cs` builds the set, steps it, places the free camera from the script each frame, plays cues and clips. Words are the game's own subtitle (`HudRenderer`, a `HudState` with only `Subtitle`). `PaperScreens.Ending.cs` draws the black bands, the fades and the closing credits (the opening's two cards, then the name with nothing to press).
- **Launch arguments**: `--screen ending.escape|ending.office|ending.room|ending.credits` (with `--time s` for a moment of it), `--ending ellery,corvane,evidence` (any of the three, or `none`) to pretend what was done; `--ending ...` alone plays the whole ending.

## STORY's table, row by row

| Row | What is built |
|---|---|
| Took Ellery alive | Office scene's last shot: the plain room with Ellery (`chief` outfit) sat writing (`sit_write`), her pages beside her; Hask says the line with "Meridian" in it |
| Didn't | The plain room's chair is empty and the pad blank; nothing is said there, and no line anywhere has the word; her birthday card stands in the out-tray on the desk (`tray.card`, texture `birthday_card`) |
| Spared Corvane | A postcard on the blotter (`desk.postcard`, `postcard_vienna`); Hask's clip is `sit_read` (he reads, and reads again); nobody speaks over the desk shot |
| Didn't | The matchbook on the blotter instead (`desk.matchbook`) |
| All 16 evidence | Room scene: a lamp comes on his face (`light.face`, a moving light the script lights), the file slid over is `file_sparrow` and is opened (`file.next.open`, `file.next.page`) |
| Fewer | The lamp never lights, the file's label is in shadow (`file_plain`) and is never opened |

Also STORY §6: "a one-armed man waves in the final office scene": Pemberton in the corridor outside the open door (`pemberton` outfit, `Outfit.EmptySleeve`, clip `wave`).

## Words written, for Gavin to check

- Marsh (STORY's own, word for word): "Do come home. Somebody has to sign for the damage, and I've put your name down."
- Hask (STORY §5's sentences, given to him): "The summit goes ahead. Everyone is pleased and nobody is certain."
- **Hask, Claude's:** "I have asked twice for another chair. I am told it goes with the office."
- **Hask, Claude's, only if Ellery is alive:** "Maud is writing it all down for me. They have a name now, Sparrow. Meridian."
- Subtitles name the speaker: "MARSH: ...", "HASK: ...".
- Closing credits: the opening's two cards unchanged (PRODUCED WITH: CLAUDE CODE; AUTHOR: GAVIN NICHOLLS), then SILVERSIGHT. Nothing new.

## Decisions to log

- **"Her chair is empty" is read as the chair in the plain room**, not the office chair, since scene 2 has Hask in Ellery's old chair in every version. If Gavin meant the office chair, the dead-Ellery version should have Hask standing: one place to change (`Ending.BuildOffice`).
- The scenes run 20 s, 25 to 27 s and 25 to 33 s: over STORY's "10 to 20 seconds" for the last two. All skippable.
- Marsh's radio voice is a new voice id `mr` (her cast, the radio's treatment); Hask in the room is `h` (the radio's cast, untreated). No existing clip changed; four new clips in `assets/voices`.
- Music: escape = the motif slowly on a horn, resolving to D major (new, `Music.EndingEscape`); office = the dossier's loop, which is STORY §8's "clean and warm ... the last office scene"; room = STORY's "four notes on a piano, unresolved" (D A G E over a low B flat and F; `Music.EndingRoom`, and `EndingRoomLong` with a fourth statement for the longer evidence version); credits = the title theme and chord. Mastered with `Music.Master` to `EndingEscapeLevel` and `EndingRoomLevel`. **Unheard.**
- The ending plays every time the last case is closed, not only the first.

## Engine rules added (general, off by default)

- `Outfit.EmptySleeve`: nothing drawn below the left elbow. Only looked at; hit blocks unchanged.
- `EndingClips` (found through `StoryClips.Find`): `sit_table`, `sit_read`, `sit_desk`, `sit_write`, `wave`.
- Outfits at the end of the list: `hask`, `meridian`, `pemberton`.

## Shared files touched

`Voices.cs` (two voice ids, one cast line, ending lines added at the end of `AllLines`), `TextureCatalog.cs` (13 textures at the end), `PoseClip.cs` (three outfits at the end, `EmptySleeve`), `StoryClips.cs` (one line in `Find`), `Bays.cs` (one line), `FigureView.cs` (the empty sleeve), `ScreenFlow.cs` (two enum values, `Advance`, the report's key, the story's Tab, `JumpTo`), `FlowSounds.cs`, `PaperScreens.cs` (two cases, `DrawTitle`'s prompt), `PaperScreens.Story.cs` (the key hint), `GameHost.cs` (two lines), `GameHost.Flow.cs`, `LaunchOptions.cs`. Not touched: `Cases.cs`, `ScreenFlow.Views.cs`, `PaperScreens.Cases.cs`, any `Lair*` or `Countdown*`.

## Stills looked at (first pass, before tuning)

- `artifacts/end-escape-a.png` (t 4.5): the volcano astern over the sea at dawn with Marsh's subtitle. Reads, but the volcano is a regular stepped pyramid and the boat is hardly in frame.
- `end-escape-b.png` (t 17): the bow and the sea ahead under the screen's frame; **the sun is a striped square** (wrong texture).
- `end-office-a.png` (t 3): Hask behind the desk, window behind him, bookcases, a man in a white coat in the doorway, the subtitle. Reads; a little dark.
- `end-room-a.png` (t 4): **almost black; does not read.**

## Left (in order)

1. Tune the room's light so it reads (figures as shapes, table, file, stamp, cufflink); look at stills at t 10.5, 13, 23 and with `--ending evidence` at 18 and 21. The cuff and cufflink were placed by sums and must be lined up with his left wrist by eye.
2. Escape: a less regular volcano, a sun of our own (new texture), the eye further aft so the wheel and the stern show.
3. Office: a little brighter; look at the desk shot (t 14.5 to 18.5) in both versions and the plain room (t 20+) in both; check which way up the postcard, card and files lie.
4. A still of the credits (`--screen ending.credits --time 2`, `6`, `10`).
5. Tests: one per row of the table (level and script differ as above); the flow (last case goes report, ending, credits, desk; skip lock; other cases unchanged; Tab from the story only when earned; `FactsOf` from a file); `Ending.TryParse` round trip; the sets build with no problems; `EmptySleeve` leaves out two parts; the music's length and level.
6. `.\dev.ps1 check` all green, look at `artifacts/smoke.png`, commit.

## Never seen or heard

Nothing has been seen moving: every camera move, the slide, the stamp landing, the wave. No music and no clip has been heard.
