# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **Current round:** [R2 Rooms and movement](rounds/R2_ROOMS.md), **building**, unattended (KICKOFF Stage B). R1 is built and still waits for Gavin's play-test.
- **State:** builds with 0 warnings, 58 tests pass, smoke run green. A free camera flies round a textured, fogged, lamp-lit storeroom and corridor with the late-90s picture.
- **Next step:** Gavin looks at the room (and tries F5 in Visual Studio). Then Stage B of [`KICKOFF.md`](KICKOFF.md): the sceptical ENGINE review, then R2 and R3, unattended.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool, restored automatically by the build.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Built; play-test |

## Working

- MonoGame WindowsDX 3.8.6.1 on `net10.0-windows`, HiDef profile (D-42). Shaders in `Engine/Content`, built at compile time (D-41).
- Fixed 60 Hz sim; the scene redraws at 60, 30 or 20 Hz; the overlay draws every frame.
- Input: keyboard, mouse and gamepad → `PlayerCommand` (plain data). Mouse look reaches the camera every frame, not every step.
- World shader: texture × vertex colour, three-point filter, per-pixel fog, 15-bit ordered dither.
- Baked lamp light (no shadows), one lamp set per area (D-45). Textures and font drawn in code.
- 426×240 or 320×240, letterboxed, soft scale-up (D-46).
- Smoke runs ignore live input and save the low-res picture and the whole window (D-44).

## Not seen on screen

- Flying round, mouse look, gamepad, and what F1 to F7 and F12 do when pressed. No key presses were allowed; each piece is unit-tested.
- F5 from Visual Studio.
- The scene at 20 or 30 Hz in motion.

## Tune by feel

All first guesses.

| Setting | Where | Look for |
|---|---|---|
| Mouse sensitivity, stick turn speeds, stick curve, invert Y | `Game/Input/LookTuning.cs` | Turning feels direct, neither twitchy nor sluggish |
| Fly speeds (run 6, walk 2, climb 4 m/s) | `Sim/Player/Spectator.cs` (`SpectatorTuning`) | Crossing the room takes a couple of seconds |
| Fog colour and distances | `Game/Scenes/RoomScene.cs` (`RoomFog`) | The corridor end is murky, not hidden |
| Lamp colours, radii, ambient | `Game/Scenes/RoomScene.cs` | Room cool and even; corridor warm; corners darker |
| Soft scale-up | `Engine/Rendering/RetroTarget.cs` (`SoftScale`) | Slightly soft like a TV, not blurry |

## Known issues

- Wall textures are anchored at the top of each face, so the skirting band sits at waist height (backlog, R2).
- FXC shader warnings don't fail the build; watch for `W:` lines (backlog).

## Code map

```
src/SilverSight/          Program (crash log, exit code), LaunchOptions, GameHost (window, loop, debug keys)
src/SilverSight.Engine/   Input/InputDevices (poll, mouse capture)
                          Rendering/RetroTarget (low-res target, resize, wireframe, scale-up, PNGs)
                          Rendering/MeshBuilder + Mesh, WorldEffect (+ Fog, WorldLook), CodeTexture,
                          Lamp + LampLight, PixelFont, SceneRefreshClock
                          Content/Content.mgcb + Shaders/World.fx
src/SilverSight.Game/     Input/InputBindings, CommandReader, LookTuning
                          Rendering/CameraView; Art/Textures; Scenes/RoomScene
                          Debug/DebugToggles, DebugOverlay, FrameStats
src/SilverSight.Sim/      Core/FixedTimestep; Input/PlayerCommand; Player/Spectator
tests/SilverSight.Tests/  One file per class above, plus ArchitectureTests and ContentTests
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`.

Conventions: +Y up, metres. Yaw 0 faces −Z, positive yaw turns left. Quads are listed top-left, bottom-left, bottom-right, top-right as seen from the front (counter-clockwise); `RasterizerState.CullClockwise`.

## Launch arguments

- `--smoke [file.png]`: run 30 frames with no input, save the low-res picture and `<file>_window.png`, exit 0 (1 on a crash).
- `--view x,y,z,yaw,pitch`: start the camera there (metres, degrees). Inside the corridor looking back: `--view 0.4,1.6,-11,180,-5`.
- `--4x3`: start at 320×240.

## Controls and debug keys

- Mouse look (captured while the window is focused), WASD fly, Space up, Left Ctrl down, Shift slow. Gamepad: sticks, A up, B down.
- F1 picture size · F2 scene redraw rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 hide overlay · F12 screenshot (`screenshots/` beside the exe).
- Esc quits.
