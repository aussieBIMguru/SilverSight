# SilverSight

A late-90s-style first-person spy shooter in C# / .NET 10 / MonoGame, with its own engine and an in-engine level designer. Owner: Gavin Nicholls.

## Start of every session

1. Read `ai/HANDOVER.md` (where things stand) and the current round file it names in `ai/rounds/`.
2. Read the parts of `ai/BRIEF.md` and `ai/ENGINE.md` the round touches.
3. If documents disagree: Gavin's latest message, then the round file, then `ai/DECISIONS.md`, then the engine design, then the brief.

## Documents

| File | Holds | Rule |
|---|---|---|
| `README.md` | The public page: the game, its inspiration, how it was made | No twists; keep the version and pictures current |
| `THIRD-PARTY-NOTICES.md`, `licenses/` | What others made, and their licences | Update with every package, voice or tool added |
| `ai/BRIEF.md` | What we're making | Change only when the design changes |
| `ai/ENGINE.md` | How the engine is put together, and how each system is proven | Update when a system's design changes |
| `ai/STORY.md` | Plot, cast, clues, dossier writing, endings, music | Agreed with Gavin; ask before changing the plot |
| `ai/CAMPAIGN.md` | Mission objectives, difficulty, unlocking, level kits | Gavin's own missions are marked ◆; ask before changing those |
| `ai/ACT2.md`, `ai/ACT2_STORY.md` | Act Two: what it is, its objectives and what must be built; its plot | ◆ is Gavin's, ask before changing it; ◇ is a default. A mission's detail moves to its round file once that is written |
| `ai/KICKOFF.md` | The order of the rounds, and how to start each | Update the table when a round closes or the order changes |
| `ai/HANDOVER.md` | Where things stand now | Rewrite in place; keep it under about 200 lines |
| `ai/DECISIONS.md` | Judgement calls | Add rows; never rewrite old ones, supersede them |
| `ai/BACKLOG.md` | Ideas, bugs and feedback not in a round | Anything Gavin mentions that isn't being done now goes here |
| `ai/rounds/R<n>_<NAME>.md` | One round: brief, plan, progress log, result | Becomes history once closed |
| `ai/workflows/` | Steps for starting, closing and play-testing a round | Read the matching file and follow it |

## Rounds

A round is one chunk of work with a clear end, usually one milestone from the brief.

1. **Start** ("start R2", "carry on"): follow `ai/workflows/ROUND_START.md`. Write the round file from `ai/rounds/_TEMPLATE.md`. Settle open questions with Gavin, each with a default.
2. **Build** in phases. After each phase: build, test, update the round's progress log, commit.
3. **Close** ("wrap up"): follow `ai/workflows/ROUND_END.md`. Check the "done when" list, update the handover, move leftovers to the backlog.
4. **Play-test** (Gavin gives feedback): follow `ai/workflows/PLAYTEST.md`. Fixes go in the same round file under "Feedback".

**Attended or unattended:** each round file says which.
- *Attended:* ask when a choice is genuinely Gavin's.
- *Unattended:* don't stop to ask. Take the default or whatever is easiest to change later, log it in DECISIONS, and carry on. If something fights you for too long, stub it with `TODO(R<n>)`, note it, and move on.

## Definition of done, for every phase

- `dotnet build` gives 0 warnings and `dotnet test` passes.
- Anything visual has been run and looked at, or is listed as **not seen on screen**.
- New behaviour has a test. A fixed bug has a test that fails without the fix.
- The progress log is current, so work survives a lost session.
- Committed locally on `develop`. **Never push.**

## Architecture rules

- **Engine before game.** Until milestone M5 is signed off, build no missions, story or menus. Prove each system in its test bay on the Halcyon rig.
- `SilverSight.Sim` has **no MonoGame reference**. All game rules live there: pure, seeded and testable. It uses `System.Numerics`.
- `Engine` knows nothing about the game. `Game` turns sim state into pictures and sound. The exe wires things up.
- The sim requests sounds and effects through queues; it never touches a device.
- Rooms and portals are the single source for drawing, collision, navigation, sight and hearing. Don't add a parallel structure.
- The sim steps at a fixed 60 Hz. No wall-clock time and no unseeded random numbers in it.
- Every feel number has a name and lives in a tuning record or data file. New ones are first guesses until played; say so.
- Hit zones follow the drawn, animated body parts.
- A file heading past about 500 lines should be split by concern.
- No per-frame allocations in sim or draw loops where it's easy to avoid.

## Code style

- Readable, organised and suited to the domain; robust over clever.
- XML doc comments on types and public members; a short comment wherever the reason isn't obvious.
- Nullable reference types on. File-scoped namespaces. Private fields `_camelCase`.
- Explicit types; `var` only when `new()` or a cast makes the type obvious.
- LINQ where the cost is fine, not in per-frame code.
- No exceptions reaching the player: return results, log, and fall back.

## Hard rules

- **No third-party IP**, even as placeholders, file names or comments: characters, agencies, weapon names, level layouts, music, sounds, fonts. Aim for the feel and make our own content.
- New packages must be MIT, BSD, Ms-PL or similarly permissive, and pinned in `Directory.Packages.props`.
- Edit files with the edit tool, never PowerShell `Get-Content` / `Set-Content`, which damages UTF-8.
- Apart from `dev.ps1 smoke`, don't take window focus or send real key presses unless Gavin says so or the round is marked unattended. Prefer launch arguments that open straight to a view, and capture only the game's own window.
- PolyGunner, in the folder beside this repository, is a reference to copy pure code from. Never change it.
- This repository is public. No personal paths, emails or keys in any file, and no plot twists in `README.md`, `CONTRIBUTING.md` or `docs/`.

## Commands

```powershell
.\dev.ps1 doctor    # which tools and SDKs are installed
.\dev.ps1 build     # warnings are errors
.\dev.ps1 test
.\dev.ps1 run
.\dev.ps1 smoke     # runs for a moment and saves artifacts/smoke.png
.\dev.ps1 check     # build + test + smoke: run before every commit
.\dev.ps1 textures  # redraw assets/textures/generated and the contact sheet; never touches custom/
.\publish.bat         # a release: tests, installer and SHA-256 in artifacts/release (needs Inno Setup 6)
```

- After a smoke run, **open `artifacts/smoke.png` and look at it**. A clean exit doesn't mean the picture is right.
- A smoke run opens a window for about a second and may take focus. That's fine in normal work.
- If PowerShell refuses to run scripts, use `dotnet build`, `dotnet test` and `dotnet run --project src/SilverSight` instead and tell Gavin. Don't change the execution policy yourself.

- If `git` isn't on PATH, use GitHub Desktop's copy: `%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`.
- If a newly added package "doesn't exist" at compile time after a clean restore, delete that project's `obj` folder.
