# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **Current round:** R3 Lighting and graphics (milestone M2) is next, unattended, as KICKOFF Stage B. Its round file isn't written yet.
- **Waiting for Gavin's play-test:** [R1 Skeleton](rounds/R1_SKELETON.md) and [R2 Rooms and movement](rounds/R2_ROOMS.md).
- **State:** builds with 0 warnings, 134 tests pass, smoke run green. You can walk round the Halcyon rig: block, drill hall (`move` bay) and open deck (`deck` bay).
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool, restored by the build. Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Built; play-test |
| R2 Rooms and movement | M1 | Built; play-test |

## Working

- **World (sim):** convex rooms joined by portals; doorways are small rooms, so walls have thickness; rooms stack. Find-room, ray cast through portals, portal flood for drawing, light at a point with shadow rays. Levels are written in C# with `LevelBuilder`; problems are listed, never thrown.
- **Player (sim):** run, walk, crouch, small jump, wall sliding, steps, ramps, ladders, standing on props, low openings need a crouch. Every number is in `PlayerTuning`.
- **Doors (sim):** slide, swing and lift; open on Use, hold, close unless someone is in the way.
- **Drawing:** room meshes built from the level on one world grid with baked lamp light; only rooms seen through portals are drawn, each with its own fog; sky dome and sea outdoors; doors drawn where the sim puts them.
- **Picture:** 426×240 or 320×240, three-point filter, per-pixel fog, 15-bit dither, soft scale-up. Fixed 60 Hz sim; scene at 60, 30 or 20 Hz.
- **The rig:** corridor, storeroom, control room, mess, stairwell, pump room (under the mess), drill hall, main deck with a helipad. 60 rooms counting steps, doorways and deck sectors.

## Not seen on screen

Smoke runs send no key presses, so anything that needs input is proven by tests only.

- Walking, jumping, crouching, climbing and the feel of all of it. A bot test walks the whole rig.
- Doors moving. Shut and fully open doors have been seen (`--doors-open`).
- F1 to F9 and F12 when pressed; the free camera in flight; mouse look; gamepad.
- The scene at 20 or 30 Hz in motion. F5 from Visual Studio.

## Tune by feel

All first guesses.

| Setting | Where | Look for |
|---|---|---|
| Run 5.5, walk 2.2, crouch 1.8 m/s; ground acceleration | `Sim/Player/PlayerTuning.cs` | Brisk, crisp starts and stops, no ice |
| Jump height 0.62 m, gravity 18, air control | same | A quick hop that clears the 0.6 m boxes in the `move` bay, not a float |
| Step height 0.4 m; step smoothing | same | Stairs feel like a ramp, no judder |
| Ladder speed, reach, jump-off | same | Easy to get on and off at both ends |
| Eye height (1.75 m tall, eye 0.13 m below the top) | same | Doorways and crates look the right size |
| Door open time, hold time; Use reach and cone | `Sim/Levels/HalcyonRig.cs`, `PlayerTuning` | Doors don't make you wait or shut in your face |
| Mouse sensitivity, stick speeds and curve, invert Y | `Game/Input/LookTuning.cs` | Direct, neither twitchy nor sluggish |
| Field of view 60° | `Game/Rendering/LevelView.cs` | Not fish-eyed, not tunnelled |
| Fog, ambient and lamp colours per room | `Sim/Levels/HalcyonRig*.cs` | Indoors murky at the far end; the deck hazy at its far rail |

## Known issues

- The concrete wall's dark band repeats 2 m up, and the deck plate shimmers in the distance. Both are for R3's textures.
- Rails are solid panels until textures can have holes (R3).
- FXC shader warnings don't fail the build; watch for `W:` lines (backlog).

## Code map

```
src/SilverSight/          Program (crash log, exit code), LaunchOptions, GameHost (window, loop, events, debug keys)
src/SilverSight.Engine/   Input/InputDevices
                          Rendering/RetroTarget, MeshBuilder + Mesh, WorldEffect (+ Fog, WorldLook), LineBatch,
                          CodeTexture, PixelFont, SceneRefreshClock
                          Content/Content.mgcb + Shaders/World.fx
src/SilverSight.Game/     Input/InputBindings, CommandReader, LookTuning
                          Rendering/LevelView, RoomMeshBuilder, DoorView, SkyView, CameraView, Conversions
                          Art/Textures (code painters, replaced in R3), TextureSet
                          Debug/DebugToggles, DebugOverlay, LevelOverlay, FrameStats
src/SilverSight.Sim/      GameSim (the whole sim in one object)
                          Core/FixedTimestep, SimEvent; Input/PlayerCommand
                          World/LevelDef (the format), Level (+ LevelGeometry, LevelQueries), LevelState,
                          LevelBuilder, BodyCollider, Doors, PortalView, LightSampler
                          Player/PlayerBody, PlayerTuning, Spectator (free camera)
                          Levels/HalcyonRig (+ .Bays)
tests/SilverSight.Tests/  One file per class above; Support/WalkerBot; Levels/HalcyonRigTests walks the rig
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise; `RasterizerState.CullClockwise`.

## Launch arguments

After `dotnet run --project src/SilverSight --`:

- `--bay <name>`: start in a test bay: `move`, `deck`, `store`, `pump`.
- `--view x,y,z,yaw,pitch`: start with the free camera there (metres, degrees).
- `--map`: start with room and portal lines on. `--doors-open`: every door starts open.
- `--4x3`: start at 320×240.
- `--smoke [file.png]`: run 30 frames with no input, save the low-res picture and `<file>_window.png`, exit 0 (1 on a crash).

## Controls and debug keys

- Mouse look, WASD, Shift walk, Left Ctrl crouch, Space jump, E use. Gamepad: sticks, A jump, B crouch, X use.
- F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 hide overlay · F8 free camera · F9 room and portal lines · F12 screenshot (`screenshots/` beside the exe). Esc quits.
