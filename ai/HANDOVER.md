# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **Current round:** [R4 Weapons and HUD](rounds/R4_WEAPONS.md), **building**, unattended (KICKOFF Stage C). If this line is still here, resume from its progress log.
- KICKOFF Stage B is finished: the ENGINE review, R2 and R3 are built.
- **Play-tested by Gavin on 22 Dec 2026** (R2 and R3; notes and fixes in [R3](rounds/R3_LIGHT.md) under Feedback). Movement, jump, stairs, ladder and doors were right; run speed went up a touch; the guards were reshaped. He hasn't yet seen the reshaped guards.
- **Next:** "follow Stage C" for R4: weapons and HUD. More feedback goes through `ai/workflows/PLAYTEST.md`.
- **State:** builds with 0 warnings, 311 tests pass, smoke run green.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool, restored by the build. Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.
- **Found on the way:** the stock `.gitignore` ignored every `Debug/` folder, so R1's `Game/Debug` sources had never been committed. Fixed; they are in now.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Built; play-test |
| R2 Rooms and movement | M1 | Played once; fixes done |
| R3 Lighting and graphics | M2 | Played once; fixes done, guards to be looked at again |

## Working

- **World (sim):** convex rooms joined by portals; doorways are small rooms, so walls have thickness; rooms stack. Find-room, ray cast through portals, portal flood for drawing. Levels are written in C# with `LevelBuilder`; problems are listed, never thrown.
- **Player (sim):** run, walk, crouch, small jump, wall sliding, steps, ramps, ladders, standing on props; low openings need a crouch. Every number is in `PlayerTuning`.
- **Doors (sim):** slide, swing and lift; open on Use, hold, close unless someone is in the way.
- **Light (sim):** one "light at this point" function with shadow rays; lamps break; searchlights and beacons move on the sim clock.
- **Bodies (sim):** a 16-part skeleton (the hat is its own part), each part a block with a tapered, eight-sided shape inside it; named poses, blending, clips.
- **Drawing:** room meshes built on one world grid with baked light; only rooms seen through portals are drawn, each with its own fog; sky dome with clouds, and sea; doors; posed figures with faces and uniforms; up to 4 live lights per room in the shader.
- **Textures:** 39 PNGs from `tools/SilverSight.TextureGen`, loaded at startup; a file in `assets/textures/custom` replaces the one of the same name in `generated`.
- **Picture:** 426×240 or 320×240, three-point filter with mipmaps, cut-outs, per-pixel fog, 15-bit dither, soft scale-up. Fixed 60 Hz sim; scene at 60, 30 or 20 Hz.
- **The rig:** corridor, storeroom, control room, mess, stairwell, pump room (under the mess), drill hall, main deck with a helipad, and the lamp store. Bays: `move`, `deck`, `light`.

## Repainting a texture

1. Copy the PNG from `assets/textures/generated` to `assets/textures/custom`, keeping its name.
2. Paint it. Keep it 32 or 64 pixels square with few colours. Fully transparent pixels are holes.
3. Run the game. Yours is used. `.\dev.ps1 textures` redraws only `generated` and the contact sheet (`artifacts/textures_contact.png`); it never touches `custom`.

To change a generated texture instead, edit its painter in `tools/SilverSight.TextureGen` and run `.\dev.ps1 textures`: a test fails if the files and painters differ.

## Not seen on screen

Smoke runs send no key presses, so anything that needs input or time is proven by tests and by stills only.

- Walking, jumping, crouching, climbing, and the feel of all of it. A bot test walks the whole rig.
- Doors moving; the searchlight sweeping; the beacon turning; the walk clip playing; a lamp going out; a flash fading. Each has been seen as a still at a chosen moment (`--time`, `--break`, `--flash`, `--doors-open`).
- F1 to F12 when pressed; the free camera in flight; mouse look; gamepad.
- The scene at 20 or 30 Hz in motion. F5 from Visual Studio.

Seen: a file in `custom/` replacing a generated texture (a striped stand-in for the floor tiles showed in the corridor and was then removed).

## Tune by feel

All first guesses.

| Setting | Where | Look for |
|---|---|---|
| Run 5.8 (was 5.5; Gavin found it a touch slow), walk 2.2, crouch 1.8 m/s; ground acceleration | `Sim/Player/PlayerTuning.cs` | Brisk, crisp starts and stops, no ice |
| How sculpted the guards are: taper per part, corner cut, nose, cap | `Sim/Bodies/Skeleton.cs`, `Game/Rendering/PartShapes.cs`, `FigureView.cs` | People, not stacks of boxes |
| Jump height 0.62 m, gravity 18, air control | same | A quick hop that clears the 0.6 m boxes in the `move` bay, not a float |
| Step height 0.4 m; step smoothing | same | Stairs feel like a ramp, no judder |
| Ladder speed, reach, jump-off | same | Easy to get on and off at both ends |
| Eye height (1.75 m tall, eye 0.13 m below the top) | same | Doorways, crates and guards look the right size |
| Door open and hold times; Use reach and cone | `Sim/Levels/HalcyonRig*.cs`, `PlayerTuning` | Doors don't make you wait or shut in your face |
| Mouse sensitivity, stick speeds and curve, invert Y | `Game/Input/LookTuning.cs` | Direct, neither twitchy nor sluggish |
| Field of view 60° | `Game/Rendering/LevelView.cs` | Not fish-eyed, not tunnelled |
| Fog, ambient, lamp colours and reach per room | `Sim/Levels/HalcyonRig*.cs` | Indoors murky at the far end; the deck hazy at its far rail; the dark room really dark |
| Searchlight and beacon: speed, cone, strength | `Sim/Levels/HalcyonRig.Light.cs` | A patch you'd want to dodge; a beacon that reads as an alarm |
| Flash length 0.09 s, colour, reach 7 m | `Game/Rendering/DynamicLights.cs`, `GameHost` | A blink that lights the room, not a strobe |
| Distant texture sharpness (`MipBias` −0.5) | `Engine/Content/Shaders/World.fx` | Far floors calm, not blurred to mud |
| Poses and the walk | `Sim/Bodies/PoseClip.cs` | Guards stand, aim and kneel like people |
| The look of each texture | `tools/SilverSight.TextureGen/*Painters.cs`, or repaint | The place reads as a rig |

## Known issues

- Figures are drawn only: you can walk through them, and they don't stop rays (R4, M4).
- Moving lights cast no shadows inside the rooms they reach.
- A shadow smaller than a room's light cell (1 m; 2 m on the deck) doesn't show.
- FXC shader warnings don't fail the build; watch for `W:` lines (backlog).

## Code map

```
src/SilverSight/          Program (crash log, exit code), LaunchOptions, GameHost (window, loop, events, debug keys)
src/SilverSight.Engine/   Input/InputDevices
                          Rendering/RetroTarget, MeshBuilder + Mesh, WorldEffect (+ Fog, WorldLook, ShaderLight),
                          MipChain, LineBatch, CodeTexture, PixelFont, SceneRefreshClock
                          Content/Content.mgcb + Shaders/World.fx
src/SilverSight.Game/     Input/InputBindings, CommandReader, LookTuning
                          Rendering/LevelView, RoomMeshBuilder, DoorView, FigureView, PartShapes, SkyView, DynamicLights,
                          CameraView, Conversions
                          Art/TextureFiles (finds and loads PNGs), TextureSet
                          Debug/DebugToggles, DebugOverlay, LevelOverlay, FrameStats
src/SilverSight.Sim/      GameSim (the whole sim in one object)
                          Core/FixedTimestep, SimEvent; Input/PlayerCommand
                          World/LevelDef (the format), Level (+ LevelParts, LevelGeometry, LevelQueries), LevelState,
                          LevelBuilder, BodyCollider, Doors, PortalView, LightSampler, MovingLights
                          Player/PlayerBody, PlayerTuning, Spectator (free camera)
                          Bodies/Skeleton, Pose, PoseClip (+ Poses, Outfit)
                          Levels/HalcyonRig (+ .Bays, .Light)
tools/SilverSight.TextureGen/  Canvas, Noise, Png, TileCheck, ContactSheet, TextureCatalog, *Painters, Program
assets/textures/          generated/ (the tool's) and custom/ (Gavin's; wins)
tests/SilverSight.Tests/  One file per class above; Support/WalkerBot; Levels/HalcyonRigTests walks the rig;
                          Art/TextureGenTests checks every texture and that the files match the painters
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise; `RasterizerState.CullClockwise`. A character faces its own −Z; positive pitch swings a hanging limb forward.

## Launch arguments

After `dotnet run --project src/SilverSight --`:

- `--bay <name>`: start in a test bay: `move`, `deck`, `light` (also `store`, `pump`).
- `--view x,y,z,yaw,pitch`: start with the free camera there (metres, degrees).
- `--map`: room and portal lines on. `--doors-open`: every door starts open.
- `--break id,id`: break lamps first, e.g. `--break light.hall.1,light.hall.2,light.hall.3`.
- `--flash`: keep a flash burning ahead of the camera. `--time seconds`: run the sim clock on before the first frame.
- `--4x3`: start at 320×240.
- `--smoke [file.png]`: run 30 frames with no input, save the low-res picture and `<file>_window.png`, exit 0 (1 on a crash).

## Controls and debug keys

- Mouse look, WASD, Shift walk, Left Ctrl crouch, Space jump, E use. Gamepad: sticks, A jump, B crouch, X use.
- F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 hide overlay · F8 free camera · F9 room and portal lines · F10 break the nearest lamp · F11 flash · F12 screenshot (`screenshots/` beside the exe). Esc quits.

## Commands

`.\dev.ps1 check` before every commit (build, test, smoke; then open `artifacts/smoke.png`). `.\dev.ps1 textures` after changing a painter.
