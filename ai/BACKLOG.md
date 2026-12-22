# SilverSight: Backlog

Anything not in the current round. Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Bugs

None yet.

## Feedback to act on

- Doors with vision panels, and glass in the game (Gavin, 22 Dec 2026). Needs glass that blends, breaks and lets a bullet through (BRIEF §6: glass and thin doors only), then a door kind with a window in it. Not done in R4: glass is still an opaque panel that takes a cracked mark.
- Holding a guard up and knocking him out as the default, pacifist way (Gavin, 22 Dec 2026; D-81, BRIEF §8). The strike and the knocked-out state exist. For M4: surrender when aimed at; a blow knocks out only the unaware or surrendered and merely hurts a fighting guard; a found unconscious guard raises the alarm; the results screen counts knock-outs apart from kills and marks a no-kill run. Also: a strike with nothing in hand (holstered), and a proper fall when struck.
- Gun sounds: Gavin has passed the rebuilt set as "ok" (D-83). Third pass made the Wren 9 louder and gave the knock-out its own whack; neither has been heard back yet. If anything still lacks weight, try a different body (two detuned low tones, or a shaped noise burst) rather than more drive.
- "Rooms generally bright-ish" (Gavin, 22 Dec 2026; he put it down to a daytime level). A dusk or night setting for the rig would show lamps, spill and the searchlight far better. Try it as a second sky and ambient set, switchable.
- Characters could go further if they still read as blocky after R4: a neck, shaped shoulders, a chin, more faces, helmets.

## Engine notes

- FXC shader warnings show as `W:` lines in the build output but don't fail the build. Make `dev.ps1 build` fail on them.
- Input still to do: lean while aiming (Q and E are bound but do nothing); gamepad auto-aim; the gamepad's context rules (X reloads when nothing is in reach, the left stick leans while aiming), which the sim decides; saving and loading bindings as JSON (D-80).
- The overlay's drop shadow smudges thin glyphs slightly at 2× scale. Try a dark panel behind the text instead.
- Levels as JSON (`level.json`), with a test that the file matches the C# builder (D-59). Wait until devices have added their records (M5).
- A scripted `--walk` launch argument (a short list of moves) so a smoke run can take a picture after moving: doors mid-swing, the view from a ladder. Until then motion is proven by tests, not seen.
- Props are axis-aligned boxes owned by one room. Add a turn about Y, and let rays and bodies find a prop that straddles two rooms.
- Rails never stop a ray, so bullets pass through them. Left that way in R4: a rail is mostly air. Look again if it ever matters for cover.
- Small T-junctions remain where a door jamb meets the floor (the floor has no vertex there). Not seen to sparkle; add the jamb to the floor's cuts if it ever does.
- A door takes the fog of one of its two rooms. Look again if a door between a foggy room and a clear one reads wrongly.
- Figures have hit zones now, but still don't block the player: you can walk through them. They get a body with the dummy (M4).
- A red hit mark sits on the bone's block, so on a tapered limb it floats a centimetre or two off the drawn surface. Project marks onto the drawn shape, or tighten the blocks.
- A downed figure just blends to a "down" pose. The fall, and reactions by zone, are M4.
- Recoil is only drawn (D-76). If the guns feel tame, give the sim a small real kick that the player has to pull down.
- Guns in view are plain boxes. If they read as too crude next to the reshaped guards, give them the same treatment: tapered, cut corners, more parts. Reload is a dip out of view with no magazine seen.
- No shell cases, no smoke, no sparks at a bullet strike, no flash on a figure's own gun. Tracers are single lines.
- Sound: nothing has been heard yet. After Gavin's first listen, expect a tuning pass on every recipe in `Game/Audio/Sounds.cs`. Still to make: footsteps by surface, ambient hum, wind and sea, guards' voices, music (M9).
- Sounds are placed when they start and don't move or fade as you walk. Fine for short effects; loops (machinery, sea) will need live voices.
- The room sets no reverb amount yet: every gunshot has its own fixed tail whatever room it is fired in (BRIEF §12 wants a tiled hall to ring and an office not to).
- Bullet marks all take the fog of the room the eye is in, and a mark on a door stays in the air when the door slides away.
- The HUD's crosshair and dials are placed for 426×240 and 320×240 only. Hostage icons, the handler's portrait and the wrist computer are later rounds.
- A figure's light is sampled every redraw. Fine for six; sample every few redraws when there are twenty guards.
- Each body part is its own draw call (about 17 a figure). Batch them if guards ever cost more than the world.
- Moving lights have no shadows inside the rooms they reach, and no visible beam in the air. A cone of faint additive haze would sell the searchlight.
- Vertex light can't show a shadow smaller than a room's cell (ENGINE §4). If small shadows matter, split faces finer near lamps only.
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
- More guard types: a sniper on a high post, and an armoured heavy who needs head shots.
- Halcyon Platform as a bonus mission: agreed (D-87), built at the end.

## Before release

No public release is planned (D-87). If that changes:

- Check the name SilverSight for clashes with existing products.
- Sweep names, text, levels and music for anything too close to existing IP.
- Third-party notices and licences.
