# SilverSight: Kickoff plan

*22 Dec 2026. For Claude Code, running in PowerShell on Gavin's PC. Delete this file once R4 is closed.*

Gavin names a stage ("follow Stage A"). Read `CLAUDE.md`, `ai/HANDOVER.md` and `ai/ENGINE.md` first, then do that stage only.

## Rules for every stage

- Follow `ai/workflows/ROUND_START.md` and `ROUND_END.md`. Write each round file before building it.
- After every phase: `.\dev.ps1 check` passes, you've opened the picture and looked at it, the progress log is current, and the work is committed on `develop`. Never push.
- **If a stage is already partly done, resume it** from the progress log and `git log`. Don't start again.
- If a tool or command is refused, don't work around it. Do what you can without it and note it in the handover.
- If the same problem beats you twice, stub it with `TODO(R<n>)`, log it, move on.
- Smoke runs are approved, including ones that take focus. Don't send real key presses.
- Judgement calls go in `ai/DECISIONS.md`. Don't wait for answers in an unattended stage.
- Stay inside the current milestone. No missions, story or menus.

## Stage A: first build (attended)

**Round R1, milestone M0.** Gavin is there, so ask if something is really his call.

1. Switch to a `develop` branch, creating it from `main`. Commit everything in the working tree as `Starter solution and design docs`.
2. Run `.\dev.ps1 doctor`, then `.\dev.ps1 check`. **This code has never been compiled.** It was written in a cloud session, so expect mistakes and fix them.
3. Confirm two things early, because everything rests on them: MonoGame runs from `net10.0-windows`, and a custom `.fx` shader builds and draws. If either can't be made to work, stop and tell Gavin.
4. Finish R1 and close it. Show Gavin the room.

## Stage B: rooms, movement and light (unattended)

1. **Review `ai/ENGINE.md` as a sceptic.** Look for missing pieces, wrong dependencies and things that will hurt later, above all: open areas in a room-and-portal world, moving lights at 60 frames a second, and splitting faces for baked light. Fix the document and log the changes.
2. **Round R2, milestone M1:** rooms, portals, doors, movement, the small jump, debug overlays, and the first eight rooms of the Halcyon rig, one of them outdoors. Test bays `move` and `deck`.
3. **Round R3, milestone M2:** lighting and graphics as in ENGINE §4, and jointed characters, posed and lit. Test bay `light`.
4. Stop.

## Stage C: weapons and HUD (unattended)

1. **Round R4, milestone M3:** the core four guns with display, fire, reload, switching, aiming, spread, decals and noise; ammo, crosshair, health and armour dials; the synth and gun sounds. Test bays `range` and `hud`.
2. **Stop here. Don't build guards.** Gavin play-tests movement and guns first.
3. Finish with a play-test sheet in the round file: how to open each bay, and the ten things most worth judging by feel, each with the setting to change and where it lives.
