# R1: Skeleton

*Started 22 Dec 2026 · Milestone M0 · Attended · Status: Building*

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
| P2 | Loop and input | `FixedTimestep` and `SceneRefreshClock` copied with their tests. 60 Hz sim and scene, HUD every frame, slower scene rates as toggles. Keyboard, mouse and gamepad mapped to actions. Mouse look stays smooth. | |
| P3 | Retro renderer | `MeshBuilder` with texture coordinates. World shader: vertex colours, three-point filter, smooth fog. Low-res target, letterboxing, 15-bit dither. | |
| P4 | A room to stand in | One room with a doorway, crates and a few textures drawn in code, lit by vertex colours. A free camera flies round it. | |
| P5 | Debug overlay and wrap-up | F1 to F6 toggle resolution, refresh rate, filter, fog, dither and wireframe. FPS, sim ticks and triangles on screen. Launch arguments for opening to a view and saving a screenshot. | |

### Watch for

- MonoGame culls counter-clockwise faces by default; PolyGunner's meshes are counter-clockwise. Use `RasterizerState.CullClockwise`.
- Both sides use row vectors. Prove the matrix convention with a mesh that has an obvious front and top.
- Turn off MonoGame's own fixed timestep, so there's only one clock.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Gavin has looked at the room and is happy with the picture
- [ ] HANDOVER has a code map, launch arguments and debug keys
- [ ] DECISIONS and BACKLOG are current

## Progress log

**22 Dec 2026, before the round (cloud session):** wrote the solution, five projects, five tests, `dev.ps1` and a placeholder scene. Nothing has been compiled or run: that session couldn't build .NET. Most MonoGame calls were checked by reading the 3.8.6.1 source.

**22 Dec 2026, P0:** `develop` created from `main`; starter committed as `Starter solution and design docs`. The first `.\dev.ps1 check` passed as written: 0 warnings, 5 tests, and the smoke picture shows the shaded crate in fog-coloured clear at 426×240. `git` isn't on PATH, so GitHub Desktop's copy is used. Not yet tried: F5 in Visual Studio.

**22 Dec 2026, P1:** both risks cleared. The window opens on `net10.0-windows` (WindowsDX 3.8.6.1). `Shaders/Proof.fx` builds through the content builder (D-41) and draws an RGB triangle beside the crate, with a `Tint` parameter applied. Two fixes along the way:
- The device defaulted to the Reach profile, which rejects SM4 shaders (E_INVALIDARG in `CreatePixelShader`). Now HiDef (D-42).
- After a failed load, MonoGame's `Effect.Dispose` throws a NullReferenceException on shutdown, and `using` in `Program` let that second error replace the first. `Program` now runs and disposes separately and reports both errors.

New tests: `ContentTests` checks that every `/build:` entry exists and every `.fx` is listed. 7 tests pass.

## Feedback

## Result
