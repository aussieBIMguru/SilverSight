# SilverSight: Backlog

Anything not in the current round. Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Bugs

None yet.

## Feedback to act on

None yet.

## Engine notes

- FXC shader warnings show as `W:` lines in the build output but don't fail the build. Make `dev.ps1 build` fail on them.
- Input still to do: weapon keys 1–9 (R4); the gamepad's context rules (X reloads when nothing is in reach, the left stick leans while aiming), which the sim decides; saving and loading bindings as JSON.
- The overlay's drop shadow smudges thin glyphs slightly at 2× scale. Try a dark panel behind the text instead.
- Levels as JSON (`level.json`), with a test that the file matches the C# builder (D-59). Wait until devices have added their records (M5).
- A scripted `--walk` launch argument (a short list of moves) so a smoke run can take a picture after moving: doors mid-swing, the view from a ladder. Until then motion is proven by tests, not seen.
- Props are axis-aligned boxes owned by one room. Add a turn about Y, and let rays and bodies find a prop that straddles two rooms.
- Rails never stop a ray. When bullets arrive (R4), decide whether a rail stops one.
- Small T-junctions remain where a door jamb meets the floor (the floor has no vertex there). Not seen to sparkle; add the jamb to the floor's cuts if it ever does.
- A door is lit by one sample at its middle and takes the fog of one of its two rooms. Fine for now; look again if a door between a dark room and a bright one reads wrongly.
- Lean (Q and E while aiming) is bound but does nothing until precision aim exists (R4).
- Open areas: uneven ground and foliage (D-51) need an answer before Mission 8.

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
