# R3: Lighting and graphics

*Started 22 Dec 2026 · Milestone M2 · Unattended · Status: Play-test*

## Goal

The rig looks like a place: painted PNG textures, lamps that cast shadows and spill through doorways and can be broken, a searchlight and an alarm beacon that sweep in real time, and posed, lit guards standing in it.

## Settled questions

Unattended (KICKOFF Stage B), so each is a default Gavin can overrule, except the first.

| Question | Answer | By |
|---|---|---|
| Where do textures come from? | PNG files from a generator tool; `custom/` wins over `generated/` (D-49) | Gavin |
| How do lights move? | In the shader, per pixel, up to 4 for each room drawn (D-53) | Claude, default |
| How are lamps broken before there are guns? | The sim has `BreakLamp`; a debug key and a launch argument call it. R4's bullets will call the same thing. | Claude, default |
| How is a muzzle flash shown before there are guns? | The sim raises a `Flash` event; a debug key and a launch argument raise one. | Claude, default |
| Do distant textures shimmer or blur? | Each texture gets smaller copies (mipmaps) and the shader picks one by distance, still three-point filtered. Sharper than real hardware would blur, calmer than none. | Claude, default |
| How are characters built? | Jointed boxes: 15 parts on a small skeleton, posed by named poses that blend; drawn one part at a time with a light colour and direction. Hit zones come with weapons. | Claude, default |

## In scope

The texture tool, set and loader; shadows, spill and breakable lamps (the sampler is already in the sim from R2); dynamic and moving lights; the `light` bay; jointed characters, posed and lit.

## Out of scope

Weapons and real muzzle flashes, hit zones, animation driven by behaviour, decals, glass that blends, sound.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Textures as PNG | `tools/SilverSight.TextureGen` draws about 30 original textures with small palettes into `assets/textures/generated`, checks each one tiles, and saves a contact sheet that has been looked at. The game loads PNGs at startup and `custom/` wins. Cut-out texels and mipmaps work. The code painters are gone. | Done |
| P1 | Baked light and the `light` bay | A bay with bright, dark and coloured rooms side by side and a doorway spilling light. Lamps break through the sim and the rooms they lit are re-baked. Tests; pictures before and after. | Done |
| P2 | Moving and dynamic lights | A searchlight and an alarm beacon sweep on the sim clock; a flash lights the room for a moment; the sim can say whether a point is in a beam. Tests; pictures. | Done; seen as stills, not in motion |
| P3 | Characters | A skeleton, named poses and blending in the sim; guards drawn from parts with face and uniform textures, lit by the room. Tests; pictures. | Done; seen as stills, not in motion |
| P4 | Wrap-up | Handover, backlog, decisions, BRIEF and ENGINE checked against what was built. | Done |

### Watch for

- The generator must never write into `custom/`.
- A PNG loaded by MonoGame is not premultiplied; cut-outs must not show a fringe.
- Moving lights must not shine through walls into rooms they can't reach.
- No per-frame allocations in the light or character draw paths.

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (302)
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

**22 Dec 2026, P0:** textures as PNG files.
- `tools/SilverSight.TextureGen` (plain .NET, no packages): `Canvas` (wraps at its edges, snaps to a palette), `Noise` (repeatable, wraps at the tile size), its own small PNG writer and reader, `TileCheck`, `ContactSheet`, and the painters in four files: metal, building, props, people. `.\dev.ps1 textures` runs it.
- **37 textures**, all original, 32 or 64 pixels, 3 to 15 colours each: hull plate, deck plate, metal panel, door frame, rust, grating, pipes, railing, ladder, hazard stripes; concrete wall and floor, floor tiles, ceiling panels, glass, lamp, sea, sky; three doors, two crates, a drum, a console, two signs; two guard faces, two caps, two uniforms, two cloths, skin, boot.
- The tool writes only `assets/textures/generated` (and removes files there it no longer makes). It creates `assets/textures/custom` with a README and never writes a picture into it.
- **Tile check:** the first version compared the wrap with the average inside and failed every texture with a joint drawn at its edge. It now steps over a joint up to 4 pixels wide, and accepts a wrap no sharper than the sharpest change inside (a checker). A ramp and a cloud that doesn't wrap still fail; tests cover both.
- **Contact sheet looked at** (`artifacts/textures_contact.png`): repeating textures shown 2×2, the rest enlarged. First pass read as camouflage, because cloud noise snapped to five shades makes hard blobs; grain is now mixed in so patches break up. Faces and uniforms read clearly.
- Game: `TextureFiles` finds `assets/textures`, loads every PNG, and a file in `custom` replaces the one in `generated`; a custom file with a new name loads too. A missing or unreadable file gives the checker and a console line. `Art/Textures.cs` (the code painters) is gone.
- Engine: `MipChain` makes smaller copies of each solid texture and the shader picks one per pixel, still three-point filtered (the deck no longer shimmers). Cut-outs: texels with no alpha are clipped; holes are given their neighbours' colour first so the filter leaves no dark fringe; cut-outs get no smaller copies, or rails would vanish at range.
- The sky dome now carries the cloud texture; the rig uses the new set (blast door to the deck, cabin door to the mess, metal-panelled control room, signs, a window, a mesh screen, drums, pipes).
- **Found by looking:** the sea showed ruled lines every 8 m. Its swell noise was one band across the whole tile, so it repeated as a line. Repainted with short crests, and the repeat is now 12 m.
- **Pictures looked at:** corridor, deck, deck from the helipad, control room, the screen and drums, the hall, the sea.
- 259 tests pass (each texture is checked, and each file on disk must match its painter).

**22 Dec 2026, P1 and P2:** the `light` bay, breakable lamps, moving lights and flashes.
- The bake itself (shadow rays, spill through open doorways, none through doors) was already in the sim's `LightSampler` from R2. New here: `GameSim.BreakLamp` marks a lamp dead and raises `LampBroken`; the view re-bakes every room that lamp reached and re-lights the doors.
- `Levels/HalcyonRig.Light.cs`: the lamp store off the deck. A hall with three lamps and an alarm beacon; a bright room with a block that throws a shadow (split at 0.5 m so the shadow has shape); a room with no lamp, lit only by what falls through its open doorway; a red-and-green room behind a door. A searchlight on a mast sweeps the deck.
- Sim: `World/MovingLights.cs`. A sweep or a spin is a pure function of sim time. `LightAt` says how much moving light falls on a point, with a real ray, for guard sight later. Each light lists the rooms it can reach through doorless portals.
- Shader: up to 4 lights per mesh, per pixel, in view space; the surface's facing comes from screen-space derivatives. Also a "facing light" term for body parts (P3).
- Game: `DynamicLights` holds flashes in fixed storage and hands each room only the lights that reach it. A flash reaches through open doors, not shut ones.
- Exe: F10 breaks the nearest lamp, F11 lets off a flash (stand-ins until R4's guns). `--break id,id`, `--flash` and `--time seconds` set up pictures.
- **Found by looking, three times:** (1) the spill into the dark room was too faint to see, so the lamp opposite its doorway is now double strength; (2) a 0.5 m pillar cast no visible shadow on a 1 m grid, so it became a 1 m block in a finer-split room: **vertex light can't show a shadow much smaller than its cell**; (3) the searchlight lit nothing, because at 13° it grazed the deck and its cone edge was softer than the cone was wide. It is now on a 7.6 m mast at 30°, brighter than 1, and a cone's soft edge is a share of its width, not a fixed amount.
- **Pictures looked at:** the hall with the beacon's red patch; the hall with its lamps broken (dark, beacon still turning); the dark room with the crate lit through the doorway; the same with a flash; the bright room and its block; the red and green room; the searchlight's patch on the deck.
- 275 tests pass.

**22 Dec 2026, P3:** jointed characters, posed and lit.
- Sim `Bodies/Skeleton.cs`: 15 blocks joined at joints, about 1.8 m tall. `Bodies/Pose.cs`: a turn per joint plus a hip offset; blending; mirroring; `PlaceParts` gives each block's place in the world. `Bodies/PoseClip.cs`: clips sampled as a pure function of time, the named poses (stand, aim, kneel, surrender, a two-key walk) and the two outfits.
- Level: `FigureDef` puts a posed figure in a room. The rig has six: a guard walking on the spot in the hall, a guard at ease and an officer with his hands up in the bright room, a guard aiming in the spill of the dark room, a guard kneeling in the red and green room, and an officer on the deck where the searchlight passes.
- Game: `FigureView` builds each outfit's blocks once (face on the head's front, uniform on the chest) and draws each figure a block at a time with a light colour and direction from the room, eased. `MeshBuilder.AddBoxFace` maps a chosen patch of a texture onto one side of a box.
- **Found by test:** the kneel put the rear foot 15 cm into the floor (toes pointing down). The foot now lies back along the ground.
- **Found by looking:** a door between the red room and the hall glowed from the dark side, because it took the brighter of its two rooms' light. It now keeps both and uses the camera's side (D-71).
- **Pictures looked at:** the guard walking towards the camera in the hall; the officer with hands up and the guard at ease, either side of the block; the guard's back lit through the dark room's doorway; the kneeling guard in red and green light; the officer on the deck in the searchlight's patch; a guard seen through a doorway from the hall.
- 302 tests pass.

**22 Dec 2026, P4:** wrap-up. ENGINE is 0.6 (what vertex light can't show, cone edges, mipmaps, cut-outs, characters). BRIEF's look table mentions mipmaps and live lights. D-64 to D-71 logged. `Level.cs` split again (`LevelParts.cs`). Swept for leftover markers and third-party names: none. Last check: a stand-in file dropped into `assets/textures/custom` as `floor_tiles.png` showed in the corridor ("1 custom" in the log), then was removed; the folder holds only its README.

## Feedback

## Result

**Built, waiting for Gavin's play-test.** The rig is drawn with 37 original PNG textures that Gavin can repaint (`assets/textures/custom` wins and is never written by the tool). Lamps cast shadows, spill through open doorways and can be broken; a searchlight sweeps the deck and a beacon turns in the lamp store; a flash lights a room for a moment; and six posed guards stand in bright, dark and coloured light.

Everything moving has been seen only as stills: the sweep, the beacon, the walk clip, a lamp breaking and a flash fading are proven by tests and by pictures at chosen moments, not watched.

Moved to the backlog: figures don't block the player yet; the texture set has no decals; glass doesn't blend; the searchlight has no visible beam in the air.

Play-test: `dotnet run --project src/SilverSight -- --bay light`. F10 breaks the nearest lamp, F11 lets off a flash. To repaint a texture, copy it from `assets/textures/generated` to `assets/textures/custom`, paint it, and run again.
