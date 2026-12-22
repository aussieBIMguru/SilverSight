# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **Current round:** [R1 Skeleton](rounds/R1_SKELETON.md), P0 is written but not proven.
- **State:** a starter solution, written in a cloud session that couldn't build it. **It has never been compiled or run.** Expect to fix small things on the first build.
- **Next step:** Stage A of [`KICKOFF.md`](KICKOFF.md), which covers R1 to R4.
- **Order of work:** engine systems first (M0 to M6, see `ENGINE.md`), then the game.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Planned; P0 code in place |

## Working

Nothing yet.

## Not seen on screen

- Everything. The crate, the low-res target, the letterboxing and the smoke picture are all unproven.

List here anything only tests have checked.

## Tune by feel

Nothing yet. List the setting, the file it's in, and what to look for.

## Known issues

None yet.

## Code map

```
src/SilverSight/          Program (crash log, exit code), LaunchOptions, GameHost (window, 60 Hz sim loop)
src/SilverSight.Engine/   Rendering/RetroTarget (426x240 target, scale-up, save PNG)
src/SilverSight.Game/     Scenes/StartScene (a placeholder turning crate in fog)
src/SilverSight.Sim/      Core/FixedTimestep (from PolyGunner)
tests/SilverSight.Tests/  FixedTimestep, and a check that Sim references no MonoGame
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`.

## Launch arguments and debug keys

- `--smoke [file.png]`: run 30 frames, save the picture, exit with 0 (1 on a crash).
- Esc quits.
