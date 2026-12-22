# SilverSight: Backlog

Anything not in the current round. Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Bugs

None yet.

## Feedback to act on

None yet.

## Engine notes

- Wall textures are anchored at the top of each face, so a 2 m texture on a 3.2 m wall puts the skirting band at waist height. Anchor wall V to the floor (or to world height) when the room format arrives (R2).
- FXC shader warnings show as `W:` lines in the build output but don't fail the build. Make `dev.ps1 build` fail on them.
- Input still to do: weapon keys 1–9 (R4); the gamepad's context rules (X reloads when nothing is in reach, the left stick leans while aiming), which the sim decides; saving and loading bindings as JSON.
- The overlay's drop shadow smudges thin glyphs slightly at 2× scale. Try a dark panel behind the text instead.

## Ideas

- Target-time cheats: big heads, paintball decals, unlimited ammo.
- Replays recorded from the sim's seed and input stream.
- Classic single-stick control preset.
- Share a mission as one file; export a stand-alone game.
- Split-screen multiplayer. Out of scope for now, but avoid assuming a single player in the sim where it costs nothing.
- Machine pistol, one in each hand.
- Halcyon Platform as a bonus mission.

## Before release

- Check the name SilverSight for clashes with existing products.
- Sweep names, text, levels and music for anything too close to existing IP.
- Third-party notices and licences.
