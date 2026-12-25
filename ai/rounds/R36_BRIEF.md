# Common brief for R36 streams (SilverSight)

SilverSight is a late-90s-style first-person spy shooter in C# / .NET 10 / MonoGame with its own engine. The owner (Gavin) has played the whole game and given notes; you are doing one stream of round R36. Work unattended: do not ask questions; take the sensible default, write it down, carry on. If something fights you too long, stub it with `TODO(R36)`, note it, move on.

## Where and how
- Work ONLY in your own git worktree (named in your task). Never touch `C:\Users\Gavin\Documents\GitHub\SilverSight` itself, nor `C:\Users\Gavin\Documents\GitHub\PolyGunner`.
- Read first, in your worktree: `CLAUDE.md` (binding rules), `ai/rounds/R36_FINALE.md` (this round and the owner's words), `ai/HANDOVER.md`, the parts of `ai/STORY.md`, `ai/CAMPAIGN.md` and `ai/ENGINE.md` your stream touches, and the earlier round files for your level (named in your task).
- git is not on PATH: use `C:\Users\Gavin\AppData\Local\GitHubDesktop\app-4.0.1\resources\app\git\cmd\git.exe`. Commit with a message from a file (`git commit -F file`); a double-quoted `-m` fails silently here. Check `git log` after. Never push. Commit after each fix so nothing is lost if you are cut off; you will be resumed.
- PowerShell 5.1: no `&&`; do not add `2>&1` to dotnet. Commands: `.\dev.ps1 build`, `.\dev.ps1 test`, `.\dev.ps1 check`, `.\dev.ps1 levels` (regenerates `assets/levels/*.json` after any level or definition change; the level-file tests fail until you do), `.\dev.ps1 textures` (after adding a texture). Do not change the execution policy.
- Edit files with the edit tool only, never Get-Content/Set-Content/Add-Content or .NET file writes on source files.
- Stills: `dotnet run --project src/SilverSight/SilverSight.csproj -c Debug --no-build --no-launch-profile -- --bay <name> --freeze-guards --view x,y,z,yaw,pitch --smoke artifacts/<file>.png` (yaw 0 looks along +Z, 180 along −Z; `--time <seconds>` runs the sim on first; `--screen <name>` for a paper screen). The round is unattended, so a window may open briefly. LOOK at every still you take; say what it shows; retake any that is dark, empty or muddled.

## Rules that bind
- `SilverSight.Sim` has no MonoGame reference; all game rules live there, deterministic at 60 Hz, seeded, no wall clock. The sim asks for sounds and effects through events; `Game` turns state into pictures and sound.
- Rooms and portals are the single source for drawing, collision, navigation, sight and hearing.
- Every feel number has a name and a doc comment and is a first guess until played: say so.
- New behaviour has a test; a fixed bug has a test that fails without the fix. `dotnet build` 0 warnings; all tests pass.
- A new engine rule must be general (usable by any level), off by default so no other level changes, and tested. A file heading past about 500 lines is split by concern. No per-frame allocations in sim or draw loops.
- NO third-party IP anywhere (names, quotes, layouts, music, comments, file names). No new packages.
- Do not change the plot. STORY.md is the owner's. If the owner's note needs new words (a line of speech, a message on screen), write them in the established voice of that character and list every one in your notes for him to check.
- Voice clips: spoken lines need a clip. A local copy of the Piper speech tool is at `C:\Users\Gavin\AppData\Local\Temp\claude\s\752312738086\scratchpad\piper\piper\piper.exe` (read-only; never modify that folder); `--make-voices` in the exe makes missing clips into `assets/voices`. Never change an existing clip. If you cannot make a clip, say which lines lack one.
- You cannot hear, and you see only stills. Say plainly what was never seen moving and never heard.

## Recent changes you must know (R35)
- New guns: `krieg`, `krieg_s`, `opus_magnum` (`Weapons/Arsenal.Krieg.cs`). LAIR and COUNTDOWN issue the Krieg, not the rifle. Ammunition is shared by kind (`AmmoKind`). Officers in LAIR and COUNTDOWN carry the magnum (`LevelDef.Armed(...)`).
- Pickups are drawn by `PickupView`; pickup reach is longer (`Devices.CanTake`).
- Briefings have a common shape (`ai/rounds/R35_DESK.md`); route hints are on-screen lines (`RadioCueDef.Seen`). Do not put route hints back into briefings.
- The score: `Music.Score`, `Music.Band.cs`; music is mastered to named levels (`Music.Master`).
- The pause menu has options for music and sound volume; debug tools need `--debug`.

## Other sessions
Two other sessions are working at the same time in their own worktrees on the other two streams (LAIR, COUNTDOWN, the ending). Keep out of their files. Shared files (`GameSim.cs`, `MissionDef.cs`, `LevelDef.cs`, `LevelState.cs`, `SimEvent.cs`, `SoundDirector.cs`, `Sounds*.cs`, `TextureCatalog.cs`, `Voices.cs`, `HudState.cs`, `HudRenderer.cs`): add at the end of a list or in a new partial file where you can, so the merge is a union of added lines. Do not edit `ai/STORY.md`, `CAMPAIGN.md`, `HANDOVER.md`, `KICKOFF.md`, `DECISIONS.md`, `BACKLOG.md`: write what should go in them into your notes.

## Finish
- Write your notes file (named in your task) in your worktree: each of the owner's points and what was done about it; before and after; engine rules added; shared files touched; text written for the owner to check; decisions to log; tests; what was seen in stills, what was never seen or heard; what was left and why.
- `.\dev.ps1 check` must print ALL GREEN; open `artifacts/smoke.png` and look at it. Everything committed on your branch.
- Final report: branch and last commit, test count, each owner's point and its outcome, what each still showed, what was left, shared files touched.
