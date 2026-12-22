# SilverSight: Backlog

Anything not in the current round. Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Bugs

None yet.

## Feedback to act on

- Doors with vision panels, and glass in the game (Gavin, 22 Dec 2026). Needs glass that blends and can be shot through, due with weapons (R4); then a door kind with a window in it.
- Hats that can be shot off (Gavin, 22 Dec 2026). The cap is already its own part; R4's bullets need a hit zone on it and a way to send it flying.
- "Rooms generally bright-ish" (Gavin, 22 Dec 2026; he put it down to a daytime level). A dusk or night setting for the rig would show lamps, spill and the searchlight far better. Try it as a second sky and ambient set, switchable.
- Characters could go further if they still read as blocky after R4: a neck, shaped shoulders, a chin, more faces, helmets.

## Engine notes

- FXC shader warnings show as `W:` lines in the build output but don't fail the build. Make `dev.ps1 build` fail on them.
- Input still to do: weapon keys 1–9 (R4); the gamepad's context rules (X reloads when nothing is in reach, the left stick leans while aiming), which the sim decides; saving and loading bindings as JSON.
- The overlay's drop shadow smudges thin glyphs slightly at 2× scale. Try a dark panel behind the text instead.
- Levels as JSON (`level.json`), with a test that the file matches the C# builder (D-59). Wait until devices have added their records (M5).
- A scripted `--walk` launch argument (a short list of moves) so a smoke run can take a picture after moving: doors mid-swing, the view from a ladder. Until then motion is proven by tests, not seen.
- Props are axis-aligned boxes owned by one room. Add a turn about Y, and let rays and bodies find a prop that straddles two rooms.
- Rails never stop a ray. When bullets arrive (R4), decide whether a rail stops one.
- Small T-junctions remain where a door jamb meets the floor (the floor has no vertex there). Not seen to sparkle; add the jamb to the floor's cuts if it ever does.
- A door takes the fog of one of its two rooms. Look again if a door between a foggy room and a clear one reads wrongly.
- Lean (Q and E while aiming) is bound but does nothing until precision aim exists (R4).
- Figures don't block the player or stop rays: they are drawn only. They get a body and hit zones with weapons and the dummy (R4, M4).
- A figure's light is sampled every redraw. Fine for six; sample every few redraws when there are twenty guards.
- Each body part is its own draw call (about 17 a figure). Batch them if guards ever cost more than the world.
- Moving lights have no shadows inside the rooms they reach, and no visible beam in the air. A cone of faint additive haze would sell the searchlight.
- Vertex light can't show a shadow smaller than a room's cell (ENGINE §4). If small shadows matter, split faces finer near lamps only.
- Glass is an opaque texture for now; blending glass, and decals, come with weapons (R4).
- Texture set gaps to paint as levels need them: posters and notices, more signs, a second wall for living quarters, wooden floor, a helipad marking, more faces. Hand repaints go in `assets/textures/custom`.
- The walk clip is two keys. A proper cycle needs contact and passing poses, and feet that don't slide, once guards move (M4).
- The texture tool's tile check steps over joints up to 4 pixels wide. A wider deliberate border would need the texture marked as not tiling.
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
