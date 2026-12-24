# R1: Skeleton

*Started 22 Dec 2026 · Milestone M0 · Attended · Status: Play-test*

## Goal

Press F5 in Visual Studio and look around one textured, foggy room that already has the late-90s look.

## Settled questions

| Question | Answer | By |
|---|---|---|
| MonoGame or PolyGunner's Silk.NET engine? | MonoGame (D-01) | Gavin |
| Another engine instead? | No, MonoGame is final (D-19) | Gavin |
| Backend? | WindowsDX (D-05) | Claude, default |
| Default picture? | 426×240 widescreen at 60 Hz; 320×240, and 20 or 30 Hz scene redraw, as toggles (D-20) | Gavin |

## In scope

The solution, main loop, retro renderer, basic input, a hard-coded room and a debug overlay.

## Out of scope

The room and portal format, collision, weapons, guards, sound and the designer.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Solution | The starter solution passes `.\dev.ps1 check` on Gavin's PC with 0 warnings, and it runs from Visual Studio. `develop` branch created, everything committed. | Done, except the Visual Studio F5 run, which Gavin checks |
| P1 | MonoGame proof | A window opens on .NET 10. A custom `.fx` shader compiles and draws a triangle. **If either fails, stop and tell Gavin.** | Done |
| P2 | Loop and input | `FixedTimestep` and `SceneRefreshClock` copied with their tests. 60 Hz sim and scene, HUD every frame, slower scene rates as toggles. Keyboard, mouse and gamepad mapped to actions. Mouse look stays smooth. | Done; feel not yet played |
| P3 | Retro renderer | `MeshBuilder` with texture coordinates. World shader: vertex colours, three-point filter, smooth fog. Low-res target, letterboxing, 15-bit dither. | Done |
| P4 | A room to stand in | One room with a doorway, crates and a few textures drawn in code, lit by vertex colours. A free camera flies round it. | Done |
| P5 | Debug overlay and wrap-up | F1 to F6 toggle resolution, refresh rate, filter, fog, dither and wireframe. FPS, sim ticks and triangles on screen. Launch arguments for opening to a view and saving a screenshot. | Done |

### Watch for

- MonoGame culls counter-clockwise faces by default; PolyGunner's meshes are counter-clockwise. Use `RasterizerState.CullClockwise`.
- Both sides use row vectors. Prove the matrix convention with a mesh that has an obvious front and top.
- Turn off MonoGame's own fixed timestep, so there's only one clock.

## Done when

- [x] Every phase is done (P0's Visual Studio F5 run is Gavin's to try)
- [x] 0 warnings, all tests pass (58)
- [ ] Gavin has looked at the room and is happy with the picture
- [x] HANDOVER has a code map, launch arguments and debug keys
- [x] DECISIONS and BACKLOG are current

## Progress log

**22 Dec 2026, before the round (cloud session):** wrote the solution, five projects, five tests, `dev.ps1` and a placeholder scene. Nothing has been compiled or run: that session couldn't build .NET. Most MonoGame calls were checked by reading the 3.8.6.1 source.

**22 Dec 2026, P0:** `develop` created from `main`; starter committed as `Starter solution and design docs`. The first `.\dev.ps1 check` passed as written: 0 warnings, 5 tests, and the smoke picture shows the shaded crate in fog-coloured clear at 426×240. `git` isn't on PATH, so GitHub Desktop's copy is used. Not yet tried: F5 in Visual Studio.

**22 Dec 2026, P1:** both risks cleared. The window opens on `net10.0-windows` (WindowsDX 3.8.6.1). `Shaders/Proof.fx` builds through the content builder (D-41) and draws an RGB triangle beside the crate, with a `Tint` parameter applied. Two fixes along the way:
- The device defaulted to the Reach profile, which rejects SM4 shaders (E_INVALIDARG in `CreatePixelShader`). Now HiDef (D-42).
- After a failed load, MonoGame's `Effect.Dispose` throws a NullReferenceException on shutdown, and `using` in `Program` let that second error replace the first. `Program` now runs and disposes separately and reports both errors.

New tests: `ContentTests` checks that every `/build:` entry exists and every `.fx` is listed. 7 tests pass.

**22 Dec 2026, P2:** loop and input.
- Sim: `Input/PlayerCommand` (move, look delta, held-button flags; the sim works out presses) and `Player/Spectator`, a free camera with `SpectatorTuning` (first guesses).
- Engine: `Input/InputDevices` polls once a frame. While the window is focused, and never in a smoke run, the mouse is hidden and recentred each frame to give a look delta. `Rendering/SceneRefreshClock` copied from PolyGunner with its tests.
- Game: `Input/InputBindings` follows the brief's control table. `Input/CommandReader` gathers look every frame and hands it to the next step, and `Rendering/CameraView` draws sim angles plus not-yet-handed-over look, so the mouse never waits for a step. Position is blended between steps. `Debug/DebugToggles`: F2 cycles the scene redraw rate 60 → 30 → 20; the sim stays at 60.
- The test project now targets `net10.0-windows` and references Engine and Game. Sim purity is still guarded by `ArchitectureTests`.
- Not done yet: weapon keys 1–9 (R4), and the gamepad's context rules (X reloads when nothing's in reach, the stick leans while aiming), which belong to the sim later.
- **Not seen on screen:** mouse look, WASD flying and F2's choppy redraw. The smoke run doesn't capture the mouse or press keys. The picture matched P1 exactly, which confirms the camera's axes.
- 30 tests pass.

**22 Dec 2026, P3:** retro renderer.
- Engine: `MeshBuilder` builds position + colour + texture-coordinate triangles. Quads are given top-left, bottom-left, bottom-right, top-right (counter-clockwise from the front), with U to the right and V down, tiled by world size. It also does boxes seen from outside, room boxes seen from inside, and per-face colour. `Mesh` holds the vertex buffer. `CodeTexture` paints textures from functions, plus a repeatable hash for grain. `WorldEffect` wraps the shader with typed setters, `Fog` and `WorldLook`. `RetroTarget.SoftScale` blends pixels on scale-up (on by default, a first guess).
- `Shaders/World.fx`: texture × vertex colour, three-point filter, per-pixel distance fog, and 15-bit colour with a 4×4 ordered dither. Each switch is a float, so one technique covers every combination.
- Game: `Art/Textures` has a crate and floor tiles, 64×64, drawn in code. `StartScene` draws a turning crate on a 40 m tiled floor with the world shader; the P1 triangle stays until P4.
- **Bug found by looking:** the floor came out pure fog colour. Fog was worked out per vertex, and all four floor corners are 20+ m away. Fog is now per pixel. The smoke picture is the test; shader maths can't be unit-tested here.
- **Bug found by looking:** two smoke runs gave different views, because live device input reached the sim. Smoke runs now feed idle commands; two runs since give the same picture.
- Fixed an FXC warning (integer modulus) by using `uint`. FXC warnings don't fail the build; watch the build output for `W:` lines.
- **Not seen on screen:** the soft scale-up (the smoke picture is the low-res target, not the window). Dither is too fine to judge in a 426×240 PNG at this size.
- 38 tests pass.

**22 Dec 2026, P4:** a room to stand in.
- `Scenes/RoomScene` (hard-coded until R2's room format): a 10 × 8 × 3.2 m storeroom with five crates, and a 1.4 × 2.2 m doorway into a 6 m corridor. The corridor side of the doorway wall is built too.
- Light: `Engine/Rendering/Lamp` + `LampLight` (ambient plus lamps, fall-off and facing, no shadows) baked into vertex colours with `MeshBuilder.ApplyLighting`. Faces are split into cells of 1 m or less (`MeshBuilder.MaxCellMetres`), so light has shape. Each area is lit only by its own lamps, so the room's cool lamps don't shine through the corridor walls and the corridor stays warm. Lamp fittings are unlit glowing panels.
- Textures in code: concrete wall, ceiling panels, lamp glow, plus the crate and floor from P3.
- Removed `StartScene` and `Proof.fx`; P1's proof is in the log above.
- Picture checked: room, crates, lamps, and the warm corridor through the doorway. The wall texture's skirting band falls at waist height, because textures are anchored at the top of the wall; it reads as a dado rail. Logged in the backlog.
- **Not seen on screen:** the corridor side, and flying round (P5's view argument will cover the first).
- 44 tests pass.

**22 Dec 2026, P5:** debug overlay and wrap-up.
- Keys: F1 426×240 ↔ 320×240, F2 scene 60/30/20 Hz, F3 three-point filter, F4 fog, F5 dither, F6 wireframe, F7 hide the overlay, F12 save a screenshot (`screenshots/` beside the exe). Esc quits.
- `Engine/Rendering/PixelFont`: our own 5×7 font made in code (no font files). `Game/Debug/DebugOverlay` draws FPS, scene redraws, sim steps, triangles and each switch on the window after scale-up, every frame, at a whole-number scale. Its text is rebuilt only when something changes. `FrameStats` averages over half a second.
- `RetroTarget`: `Resize`, `Wireframe`, `PresentedArea`, and `SaveWindowPng`, which reads back the whole window.
- Launch arguments: `--view x,y,z,yaw,pitch` (metres, degrees) and `--4x3`. Smoke runs now also save `<name>_window.png`, so letterboxing, soft scale-up and the overlay can be looked at.
- Pictures checked: the default view (window and low-res), and `--view 0.4,1.6,-11,180,-5 --4x3` from inside the corridor. The corridor side of the doorway wall is closed, 4:3 is pillar-boxed, and the overlay sits inside the picture.
- `FrameStats` needed a small tolerance: 30 × 1/60 s adds to just under 0.5 s in floating point. The test caught it.
- The test project now also references the exe, for `LaunchOptions`.
- **Not seen on screen:** what F1 to F6 do when pressed (no key presses allowed); each switch is unit-tested and its shader path compiled.
- 58 tests pass.

## Feedback

## Result

**Built, waiting for Gavin's play-test.** On .NET 10 with MonoGame WindowsDX you can fly a free camera round a textured, fogged, three-point-filtered storeroom and corridor, lit by baked lamp light, at 426×240 or 320×240 with 15-bit dither. The sim runs at a fixed 60 Hz, mouse look never waits for a step, and F1 to F7 switch the picture.

Left for Gavin: F5 in Visual Studio, and whether the picture is right. Not built: weapon keys 1–9 and the gamepad's context rules (backlog).
