# SilverSight: Handover

*Updated 22 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **R4 (weapons and HUD) is built.** **Stopped there on purpose: no guards.** Nothing is in progress.
- **R4 was play-tested by Gavin on 22 Dec 2026.** Guns "felt great". Three things came back and are done (R4, under Feedback): the scope felt locked to a grid (look is now slowed by the zoom); the guns sounded "too pew pew" (recipes rebuilt); and he asked for a melee strike that knocks out, on every gun (built). **He hasn't yet tried any of the three fixes**, nor the reshaped guards from R3.
- **Next:** a second look at those, through `ai/workflows/PLAYTEST.md`. Then **[R5](rounds/R5_GUARDS_NOTICE.md)**. [`KICKOFF.md`](KICKOFF.md) now lists every round and how to start it; the old stages A to C are finished.
- **Planning added the same day, in a separate session:** the story ([`STORY.md`](STORY.md)), R5 and R6 in full, R7 to R11 in outline (D-84 to D-90). Documents only, no code.
- **Second listen, same day:** guns "sound ok"; the unsilenced pistol was a bit weak (made louder, with a mid-range layer) and the knock-out wanted a meatier whack with volume (it has its own sound now). Neither heard back yet.
- **Bug fixed, same day:** bullet holes on doors were hidden inside the leaf and stayed in the air when it opened. They now belong to the door and move with it (`--bay door` to see).
- **State:** builds with 0 warnings, 491 tests pass, smoke run green.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool, restored by the build. Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Built; never played on its own (R2 replaced its scene) |
| R2 Rooms and movement | M1 | Played once; fixes done |
| R3 Lighting and graphics | M2 | Played once; fixes done. Gavin hasn't yet seen the reshaped guards |
| R4 Weapons and HUD | M3 | Played once; fixes done, to be tried again |
| R5 Guards that notice and react | M4 | Planned, next |
| R6 to R11 | M4 to M6 | Planned; see `KICKOFF.md` |

## Working

- **World (sim):** convex rooms joined by portals; doorways are small rooms; rooms stack. Find-room, ray cast, portal flood, light at a point, how far a sound carries through portals and doors.
- **Player (sim):** run, walk, crouch, jump, steps, ramps, ladders; precision aim with a free crosshair and zoom; health and armour.
- **Guns (sim):** the core four on one state machine: raise, fire, reload at the click, switch, holster, strike; spread; noise. A shot is a ray; the nearest of wall, prop, door or body part wins. Look slows with the zoom.
- **Figures (sim):** posed characters with hit zones on their parts. Zone damage, red marks, hats shot off, a "down" pose at 0 health or when knocked out by a strike. Not guards: no reactions, movement or senses.
- **Drawing:** the level through its portals with baked and live light; figures; the gun and hands; bullet marks by surface; tracers; muzzle flash.
- **HUD:** its own low-res picture every frame: ammo, crosshair when aiming, two dials (continuous sliced arcs) when hit, one message line, hit direction, scope.
- **Sound:** 23 synthesised effects, placed by position and muffled through shut doors.
- **Textures:** 53 PNGs from `tools/SilverSight.TextureGen`; a file in `assets/textures/custom` wins.
- **The rig:** block, pump room, drill hall, deck and helipad, lamp store, firing range. Bays: `move`, `deck`, `light`, `range`, `hud`.

## Repainting a texture

Copy the PNG from `assets/textures/generated` to `assets/textures/custom` with the same name, paint it (32 or 64 pixels, few colours, fully transparent pixels are holes), and run. `.\dev.ps1 textures` redraws only `generated` and the contact sheet; it never touches `custom`. To change a generated one, edit its painter and run `.\dev.ps1 textures`; a test fails if files and painters differ.

## Not seen or heard

Smoke runs send no key presses, so anything that needs input or time is proven by tests and by stills set up from the command line.

- **Sound: Claude has heard nothing.** Gavin has heard the rebuilt guns and passed them as "ok"; he has not yet heard the louder pistol or the knock-out's new whack. Tests measure length, level, brightness, low end, and that no gun has a falling tone. `--dump-sounds` writes WAV files.
- Firing by hand; the reload dip; the strike's swing; sway and bob; a tracer; the dials sweeping in; the crosshair following the mouse; the scope gliding after its fix.
- Walking, jumping, climbing; doors moving; the searchlight sweeping; the walk clip; a hat in flight (one still caught it in the air).
- The debug keys when pressed; the free camera in flight; gamepad; the scene at 20 or 30 Hz in motion; F5 from Visual Studio.

Seen as stills: every bay; each gun in hand; the rifle aimed; the scope; a burst into steel with the flash; a guard shot down with his cap in the air; the HUD demo at both sizes; the heal button raising the dials.

## Tune by feel

All first guesses. Guns and HUD: use the table in R4's play-test sheet. Movement, light and look:

| Setting | Where | Look for |
|---|---|---|
| Run 5.8, walk 2.2, crouch 1.8 m/s; jump 0.62 m; step 0.4 m; ladder | `Sim/Player/PlayerTuning.cs` | Brisk and crisp; stairs feel like a ramp |
| Door times; Use reach and cone | `Sim/Levels/HalcyonRig*.cs`, `PlayerTuning` | Doors don't make you wait |
| Mouse sensitivity, stick speeds, invert Y | `Game/Input/LookTuning.cs` | Direct, not twitchy |
| Field of view 60° from the hip | `Sim/Player/PlayerAim.cs` (`AimTuning.HipFieldOfViewDegrees`) | Not fish-eyed, not tunnelled |
| Fog, ambient, lamps per room; searchlight and beacon | `Sim/Levels/HalcyonRig*.cs` | Indoors murky at the far end; the dark room really dark |
| How sculpted the guards are; poses | `Sim/Bodies/Skeleton.cs`, `PoseClip.cs`, `Game/Rendering/PartShapes.cs` | People, not stacks of boxes |
| Distant texture sharpness (`MipBias`) | `Engine/Content/Shaders/World.fx` | Far floors calm, not mud |

## Known issues

- You can walk through figures. A downed figure just settles into a pose.
- A hit mark on a tapered limb floats a little off the drawn surface.
- Glass is an opaque panel; nothing is shot through. Rails don't stop bullets.
- Recoil is drawn but doesn't move your aim (D-76).
- Every gunshot has the same tail whatever room it is fired in.
- Moving lights cast no shadows inside the rooms they reach; a shadow smaller than a room's light cell doesn't show.
- FXC shader warnings don't fail the build; watch for `W:` lines.

## Code map

```
src/SilverSight/          Program (crash log, --dump-sounds), LaunchOptions, GameHost (window, loop, debug keys)
src/SilverSight.Engine/   Input/InputDevices
                          Rendering/RetroTarget, HudCanvas, MeshBuilder + Mesh, DynamicMesh, WorldEffect, MipChain,
                          LineBatch, CodeTexture, PixelFont, SceneRefreshClock
                          Audio/Synth, SfxPreset, SoundPlayer
                          Content/Content.mgcb + Shaders/World.fx
src/SilverSight.Game/     Input/InputBindings, CommandReader, LookTuning
                          Rendering/GamePresenter (gathers the views, turns events into effects), LevelView,
                          RoomMeshBuilder, DoorView, FigureView, PartShapes, WeaponView, EffectsView, SkyView,
                          DynamicLights, CameraView, Conversions
                          Hud/HudState (+ HudDirector), HudRenderer
                          Audio/Sounds (the recipes), SoundDirector
                          Art/TextureFiles, TextureSet, GunModels
                          Debug/DebugToggles, DebugOverlay, LevelOverlay, FrameStats
src/SilverSight.Sim/      GameSim (the whole sim in one object)
                          Core/FixedTimestep, SimEvent (+ SimRandom); Input/PlayerCommand
                          World/LevelDef, Level (+ LevelParts, LevelGeometry, LevelQueries), LevelState, LevelBuilder,
                          BodyCollider, Doors, PortalView, LightSampler, MovingLights, SoundPaths, Surfaces
                          Player/PlayerBody, PlayerTuning, PlayerAim, PlayerVitals, Spectator
                          Weapons/WeaponDefinition (+ Arsenal), PlayerWeapons
                          Bodies/Skeleton, Pose, PoseClip (+ Poses, Outfit), HitZones
                          Actors/Figures
                          Levels/HalcyonRig (+ .Bays, .Light, .Range)
tools/SilverSight.TextureGen/  Canvas, Noise, Png, TileCheck, ContactSheet, TextureCatalog, *Painters, Program
assets/textures/          generated/ (the tool's) and custom/ (Gavin's; wins)
tests/SilverSight.Tests/  One file per class or topic; Support/WalkerBot; Levels/HalcyonRigTests walks the rig
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise. A character and a gun face their own −Z; positive pitch swings a hanging limb forward.

How a frame flows: `GameHost` steps `GameSim`; then `GamePresenter`, `HudDirector` and `SoundDirector` each read the sim's events; then the host empties the event list.

## Launch arguments

After `dotnet run --project src/SilverSight --`:

- `--bay <name>`: `move`, `deck`, `light`, `range`, `hud` (also `store`, `pump`, `marks`, `target`).
- `--weapon n`: start with gun 1 to 4 in hand. `--hold fire,aim`: buttons held through a smoke run.
- `--hud-demo`: draw the HUD from made-up state. `--dump-sounds [folder]`: write WAV files and exit.
- `--view x,y,z,yaw,pitch`: free camera there. `--map`: room and portal lines. `--doors-open`.
- `--break id,id`: break lamps first. `--flash`. `--time seconds`: run the sim on before the first frame.
- `--4x3`: 320×240. `--smoke [file.png]`: 30 frames, save the low-res picture (HUD stamped on) and `<file>_window.png`, exit.

## Controls and debug keys

- Mouse look, WASD, Shift walk, Left Ctrl crouch, Space jump, E use. Left mouse fire, right mouse aim (hold), R reload, wheel or 1 to 4 change gun, H holster, F or middle mouse strike.
- F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 hide overlay · F8 free camera · F9 room and portal lines · F10 break the nearest lamp · F11 flash · F12 screenshot. Esc quits.

## Commands

`.\dev.ps1 check` before every commit (build, test, smoke; then open `artifacts/smoke.png`). `.\dev.ps1 textures` after changing a painter.
