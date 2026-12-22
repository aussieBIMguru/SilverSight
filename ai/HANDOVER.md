# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **Current round:** [R1 Skeleton](rounds/R1_SKELETON.md), building. P0 and P1 done; P2 (loop and input) next.
- **State:** builds with 0 warnings, 7 tests pass, the smoke run is green. MonoGame on .NET 10 and custom `.fx` shaders both proven.
- **Next step:** carry on with Stage A of [`KICKOFF.md`](KICKOFF.md): finish R1.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy. Shaders build through the `dotnet-mgcb` local tool, restored automatically.
- **Order of work:** engine systems first (M0 to M6, see `ENGINE.md`), then the game.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Building; P0–P1 done |

## Working

- Window, device (HiDef) and the 426×240 low-res target, seen in the smoke picture.
- Custom shaders: `.fx` → `Content.mgcb` → `.xnb` beside the exe, loaded with `Content.Load<Effect>`.
- Crash reporting keeps the first error even if shutdown fails too.

## Not seen on screen

- Letterboxing in a resized window (the smoke picture is the low-res target, not the window).
- F5 from Visual Studio.

List here anything only tests have checked.

## Tune by feel

Nothing yet. List the setting, the file it's in, and what to look for.

## Known issues

None yet.

## Code map

```
src/SilverSight/          Program (crash log, exit code), LaunchOptions, GameHost (window, 60 Hz sim loop)
src/SilverSight.Engine/   Rendering/RetroTarget (426x240 target, scale-up, save PNG)
                          Content/Content.mgcb + Shaders/*.fx (built at compile time, D-41)
src/SilverSight.Game/     Scenes/StartScene (a placeholder turning crate, plus the P1 proof triangle)
src/SilverSight.Sim/      Core/FixedTimestep (from PolyGunner)
tests/SilverSight.Tests/  FixedTimestep, a check that Sim references no MonoGame, and content list vs files
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`.

## Launch arguments and debug keys

- `--smoke [file.png]`: run 30 frames, save the picture, exit with 0 (1 on a crash).
- Esc quits.
