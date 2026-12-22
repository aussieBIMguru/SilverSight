# SilverSight: Handover

*Updated 23 Dec 2026. This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **R4 (weapons and HUD) is closed** (22 Dec 2026). Gavin played it: guns "felt great", rebuilt sounds "ok". Everything he raised is fixed; see [R4](rounds/R4_WEAPONS.md) under Feedback.
- **Not yet tried by Gavin from R4:** the scope after its fix (and the slightly slower aim on the other guns), the strike by hand, the louder Wren 9, the knock-out's whack, bullet holes on a door (`--bay door`), and the reshaped guards from R3.
- **[R5](rounds/R5_GUARDS_NOTICE.md) (guards that notice and react) is built and waiting to be played.** Its play-test sheet is in the round file: `--bay guards` and `--bay dummy`. Guards don't shoot yet.
- **[R6](rounds/R6_GUARDS_FIGHT.md) (guards that fight) is built and waiting to be played** (23 Dec 2026): `--bay ambush`, and `--bay guards` now has bullets and alarm waves. Its sheet starts with one question: did you want another go?
- **A bot changed three of Gavin's numbers in R6** (D-100): a guard's round does 14, not 7; the after-hit window is 0.15 s, not 0.5; Covert Agent is softer. Seven of the nine cells of R6's fairness table are met; the other two are explained in the round file.
- **[R7](rounds/R7_DEVICES_DOORS.md) (doors, keys, glass, cameras, microphones, spotlights) is built and waiting to be played** (23 Dec 2026): `--bay devices`.
- **[R8](rounds/R8_DEVICES_GADGETS.md) (terminals, the safe, planting, explosions, lasers) is built and waiting to be played** (23 Dec 2026): `--bay devices`, second half.
- **[R9](rounds/R9_ARSENAL.md) (shotgun, knife, grenades, pickups, gamepad, the sound of places) is built and waiting to be played** (23 Dec 2026). **No gamepad has ever been plugged in.**
- **Gavin has played R7 to R9 once** (23 Dec 2026). Eight points, all dealt with: see Feedback in [`rounds/SIGNOFF_R5_R9.md`](rounds/SIGNOFF_R5_R9.md). Pickups stand up and float so they can be found; any bullet in the head kills; blasts hurt you by difficulty (D-116); the shotgun's sound was rebuilt (**unheard**); a locked door no longer opens when leaned on as it closes (D-117); `.\dev.ps1 run -- <arguments>` now really passes the arguments on.
- **Then he asked for, and got (D-118):** Escape pauses instead of quitting, with a menu to start any test bay (the fights first), set difficulty and day or night, or quit; alarm buttons take three bullets, darkening and clanking at each, and blow up at the third. Seen as a still: the pause menu. **Not seen:** a dented or blown alarm button. **Unheard:** the dent. His wish for mission rules (fail on innocents, on any kill, on being caught; licence to kill by radio at a marked area) is in the backlog under Ideas.
- **Signed off for now** (23 Dec 2026). After the fixes Gavin played the fights and tried everything that had been unseen or unheard (shotgun, alarm dent and blast, the steps), and said: "ive tested all of these, they are ok for now". So R5 to R9 are played and accepted as they stand. "For now" means none of it is final tuning; he gave no detail on the fights.
- **D-116 stands:** the fairness bots win 54% (average, Secret Agent) and 96% (near-perfect, Covert Agent), both over what R6 asked. He has seen this and left it. Revisit if Covert Agent proves too easy.
- **[R10](rounds/R10_ENGINE_PROOF.md) (engine proof) is building** (started 23 Dec 2026, unattended until its last phase). Resume from its progress log. Its plan was corrected at the start (D-119): a boat landing is added to the rig, "infiltration" is a route and not objectives, and the speed target is measured on this PC. R5 to R9 are marked Closed; their leftovers were already in the backlog.
- [`KICKOFF.md`](KICKOFF.md) lists every round and how to start it. The story is in [`STORY.md`](STORY.md).
- **Stairs fixed:** the drill hall's steps could only be jumped; a flight whose risers are over half the step height is now climbable (`BodyCollider.Gather` judges each step from the one before).
- **Door panels fixed:** a shut door's vision panel now shows the room behind it (the view flood goes through the panel's rectangle); before, it only showed once the door moved.
- **State:** builds with 0 warnings, 793 tests pass (they take about 20 s: 900 bot fights), smoke run green. All committed on `develop`, nothing pushed.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool, restored by the build. Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 Skeleton | M0 | Built; never played on its own (R2 replaced its scene) |
| R2 Rooms and movement | M1 | Played once; fixes done |
| R3 Lighting and graphics | M2 | Played once; fixes done. Gavin hasn't yet seen the reshaped guards |
| R4 Weapons and HUD | M3 | Closed. Played; fixes done, some not yet tried |
| R5 Guards that notice and react | M4 | Played; "ok for now" |
| R6 Guards that fight | M4 | Played; "ok for now" |
| R7 Doors, keys and watching eyes | M5 | Played; fixes done; "ok for now" |
| R8 Terminals, safes, planting, explosions, lasers | M5 | Played; fixes done; "ok for now" |
| R9 Knife, shotgun, grenades, pickups, gamepad | M5 | Played; fixes done; "ok for now". Gamepad still never plugged in, as far as is known |
| R10 Engine proof | M5 | **Building** |
| R11 Level designer | M6 | Planned; see `KICKOFF.md` |

## Working

- **World (sim):** convex rooms joined by portals; doorways are small rooms; rooms stack. Find-room, ray cast, portal flood, light at a point, how far a sound carries through portals and doors.
- **Player (sim):** run, walk, crouch, jump, steps, ramps, ladders; precision aim with a free crosshair and zoom; health and armour.
- **Guns (sim):** the core four on one state machine: raise, fire, reload at the click, switch, holster, strike; spread; noise. A shot is a ray; the nearest of wall, prop, door or body part wins. Look slows with the zoom. **And three more on the same machine (R9):** the Harrow 12 pump shotgun (nine pellets), a knife (kills a man who hasn't seen you, wounds one who has; thrown while aiming and fetched back), grenades (cooked, bounced; guards scatter, and now and then lob one at you). Rounds go through glass and wooden doors, weaker. A fallen guard's gun is yours. Auto-aim for the gamepad.
- **Figures (sim):** every character's body: place, pose, hit zones, health, red marks, hats shot off. Posed targets play the clip named in the level; anything else is animated clip by clip.
- **Guards (sim):** figures with a `GuardDef`. Routes through rooms and portals and round props; doors; solid to you and each other. A notice meter from the sight table (distance, light, crouch, cone); hearing through portals; bodies found. Post, patrol, habits, chat, curious, investigate, spotted, search, alarm, hands up, fetch a dropped gun. **Spotted and armed, he fights:** bursts by a hit table as real rays, three firing at once in turns, stand, kneel, sidestep, roll, advance. Officer, shaken men, prisoners who grab the gun, two alarm waves from the barracks, buttons that can be shot out. Three difficulties. You can die, lean, and restart on a key. Nine reactions and ten falls by where and from where he was hit. What they say is text with a wordless voice.
- **Devices (sim):** locked, one-way and windowed doors; glass that sight passes and a bullet breaks; cards (blue, amber, red), keys, decoder, jammer; card readers, key locks, cameras, microphones, breaker boxes, spotlights; hold Use with one prompt; traces that guards may check; a check that nothing locks you out. **Terminals** with a menu (camera report, unlock, power, stop alarm, copy files); a **safe** cracked by ear; **bug, tracker, copier, charge** on marked spots; **explosions** stopped by walls, with fuel drums that chain and generators that take their circuit with them; **laser beams** that hold, sweep or switch; quest items and an inventory list (hold I).
- **Drawing:** the level through its portals with baked and live light; figures; the gun and hands; bullet marks by surface; tracers; muzzle flash.
- **HUD:** its own low-res picture every frame: ammo, crosshair when aiming, two dials (continuous sliced arcs) when hit, one message line, hit direction, scope.
- **Sound:** 46 synthesised effects, placed by position and muffled through shut doors; footsteps by floor (yours and theirs); each room's echo on your gunshot; wind, sea and hum as loops.
- **Input:** mouse and keys, or a gamepad (whoever was touched last): auto-aim, Use that reloads, lean on the stick, vibration. `bindings.json` beside the exe, written on first run.
- **Textures:** 53 PNGs from `tools/SilverSight.TextureGen`; a file in `assets/textures/custom` wins.
- **The rig:** block, pump room, drill hall, deck and helipad, lamp store, firing range, drill room. By day or night (`--night`, N). A secure wing south of the drill hall. Bays: `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices`. The garrison of eleven (plus six in the barracks) is on the rig only in the `guards` bay; `ambush` has five on the deck (D-97).

## Repainting a texture

Copy the PNG from `assets/textures/generated` to `assets/textures/custom` with the same name, paint it (32 or 64 pixels, few colours, fully transparent pixels are holes), and run. `.\dev.ps1 textures` redraws only `generated` and the contact sheet; it never touches `custom`. To change a generated one, edit its painter and run `.\dev.ps1 textures`; a test fails if files and painters differ.

## Not seen or heard

Smoke runs send no key presses, so anything that needs input or time is proven by tests and by stills set up from the command line.

- **Sound: Claude has heard nothing.** Gavin has heard the rebuilt guns and passed them as "ok"; he has not yet heard the louder pistol or the knock-out's new whack. Tests measure length, level, brightness, low end, and that no gun has a falling tone. `--dump-sounds` writes WAV files.
- Firing by hand; the reload dip; the strike's swing; sway and bob; a tracer; the dials sweeping in; the crosshair following the mouse; the scope gliding after its fix.
- Walking, jumping, climbing; doors moving; the searchlight sweeping; a hat in flight (one still caught it in the air).
- **Guards, all of it in motion:** walking and running, every reaction and fall, a guard changing his mind, speech appearing, the alarm beacons, the N key. Seen as stills: the garrison about the rig by day and night, each reaction and fall frozen, the pacer mid-stride, a line of speech in the HUD demo, the F9 guard lines. **Heard by nobody:** voices, grunt, clatter, bell.
- **A fight in motion:** bursts, the roll, the lean, dying and the restart key. Seen as three stills of the ambush. Guards' gunfire unheard. **Whether it is fun: unknown.**
- **Devices in use:** holding E on anything, a camera sweeping and its lamp changing, glass breaking, a guard going to check a dead camera. Seen as stills: the wing's lobby and office, the prompt in the HUD demo.
- **R8 in motion:** the safe's dial turning, beams sweeping and flickering, an explosion (flash, scorch, jolt, drums chaining), planted gadgets blinking. Seen as stills: the terminal, safe and inventory panels, the laser corridor, the generator room. **Heard by nobody:** explosion, safe tick, click and bolt, laser trip, plant. The frame cost of an explosion is not measured.
- **R9 in motion:** anything thrown, a bounce, guards scattering or throwing, the pump. Seen as stills: each new weapon in hand, the grenade drawn back. **Heard by nobody:** shotgun, knife, pin, clink, footsteps, echoes, wind, sea, hum. **A gamepad has never been connected:** sticks, auto-aim, the shake and the pad's bindings are untried by anyone.
- **The `guards` bay has not been played by hand.** Tests walk the garrison for ten minutes, wait unseen for three, and bring guards with a shot.
- The debug keys when pressed; the free camera in flight; gamepad; the scene at 20 or 30 Hz in motion; F5 from Visual Studio.

Seen as stills: every bay; each gun in hand; the rifle aimed; the scope; a burst into steel with the flash; a guard shot down with his cap in the air; the HUD demo at both sizes; the heal button raising the dials.

## Tune by feel

All first guesses. Guns and HUD: use the table in R4's play-test sheet. Guards: the table in R5's, and every number is in `Sim/Actors/GuardTuning.cs`. Safe, planting, blasts and beams: the named constants at the top of `Sim/Gear/Devices.Screens.cs`, `.Plant.cs`, `.Lasers.cs` and `Sim/GameSim.Blast.cs` (D-105 to D-107). Night: `NightTuning` in `Sim/Levels/HalcyonRig.Night.cs`. Movement, light and look:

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

- Guards walk round props but not round people; they see through each other; a search is a few random rooms. See the backlog's list of what R5 left rough.
- A hit mark on a tapered limb floats a little off the drawn surface.
- Guards' bullets stop at glass and wooden doors; yours go through (D-112). Rails don't stop bullets.
- `Devices.cs` and `Guards.Alert.cs` are past 500 lines and due a split.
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
                          Audio/Sounds (+ .Arsenal: the recipes and loops), SoundDirector (+ .Rooms: echo, loops,
                          others' footsteps); Input/Rumble; Engine: Audio/LoopSynth
                          Art/TextureFiles, TextureSet, GunModels
                          Debug/DebugToggles, DebugOverlay, LevelOverlay, FrameStats
src/SilverSight.Sim/      GameSim (the whole sim in one object)
                          Core/FixedTimestep, SimEvent (+ SimRandom); Input/PlayerCommand
                          World/LevelDef, Level (+ LevelParts, LevelGeometry, LevelQueries), LevelState, LevelBuilder,
                          BodyCollider, Doors, PortalView, LightSampler, MovingLights, SoundPaths, Surfaces
                          Player/PlayerBody, PlayerTuning, PlayerAim, PlayerVitals, Spectator
                          Weapons/WeaponDefinition (+ Arsenal), PlayerWeapons
                          Bodies/Skeleton, Pose, PoseClip (+ Poses, Outfit), HitZones, GuardClips (gaits, arms, habits),
                          ReactionClips (reactions and falls)
                          Actors/Figures (+ .Animate), Guards (+ .Move, .React, .Sense, .Think, .Alert), GuardState,
                          GuardTuning, GuardLines
                          World/Routes (planner and path)
                          Gear/Devices (+ .Watch: cameras, microphones, spotlights; .Screens: terminal, safe,
                          inventory; .Plant: gadgets, fuses, blasts on devices; .Lasers), LockCheck
                          GameSim.Fight (guards' shots, hurting the player), .Blast (explosions), .Weapons (your
                          shots, pellets, penetration, auto-aim, strike and slash), .Thrown (knife and grenades)
                          Actors/Guards.Arsenal (knifed, running from and throwing grenades); World/RoomSound
                          Levels/HalcyonRig (+ .Bays, .Light, .Range, .Night, .Guards, .Wing)
tools/SilverSight.TextureGen/  Canvas, Noise, Png, TileCheck, ContactSheet, TextureCatalog, *Painters, Program
assets/textures/          generated/ (the tool's) and custom/ (Gavin's; wins)
tests/SilverSight.Tests/  One file per class or topic; Support/WalkerBot; Levels/HalcyonRigTests walks the rig
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise. A character and a gun face their own −Z; positive pitch swings a hanging limb forward.

How a frame flows: `GameHost` steps `GameSim`; then `GamePresenter`, `HudDirector` and `SoundDirector` each read the sim's events and what guards have said; then the host empties those lists.

How a sim step flows: aim, player, guns (a shot is traced and anyone hit reacts), footstep noise, guards (light on the player, then each guard: reaction, senses, decisions, movement), the player moved out of anyone standing, guns picked up, figures posed, doors.

## Launch arguments

After `dotnet run --project src/SilverSight --`:

- `--bay <name>`: `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices` (also `store`, `pump`, `marks`, `target`, `door`).
- `--auto-aim 0..1`: how strong auto-aim is on the gamepad (default 1). `--auto-aim-always`: give it to the mouse too.
- `--difficulty agent|secret|covert`. `--night`. `--freeze-guards`. `--guards n`: put the garrison on the rig in any bay, keeping the first n guards (the dummies come first). `--clips a,b,c --clip-at 0.5`: hold the guards, in order, in one moment of a named clip.
- `--weapon n`: start with weapon 1 to 7 in hand. `--hold fire,aim`: buttons held through a smoke run.
- `--hud-demo [terminal|safe|inventory]`: draw the HUD, or one of its panels, from made-up state. `--dump-sounds [folder]`: write WAV files and exit.
- `--view x,y,z,yaw,pitch`: free camera there. `--map`: room and portal lines. `--doors-open`.
- `--break id,id`: break lamps first. `--flash`. `--time seconds`: run the sim on before the first frame.
- `--paused`: start with the pause menu up, for a picture of it.
- `--4x3`: 320×240. `--smoke [file.png]`: 30 frames, save the low-res picture (HUD stamped on) and `<file>_window.png`, exit.

## Controls and debug keys

- Mouse look, WASD, Shift walk, Left Ctrl crouch, Space jump, E use. Left mouse fire, right mouse aim (hold), R reload, wheel or 1 to 7 change weapon (5 shotgun, 6 knife, 7 grenades), H holster, F or middle mouse strike, Q and E lean while aiming. Hold I for what you carry. G sets off planted remote charges. At a terminal: W and S move, E or fire chooses, Space leaves. At a safe: the mouse turns the dial, Space leaves. Knife: fire slashes, fire while aiming throws. Grenade: hold fire to cook, let go to throw. Any key after dying starts the bay again.
- Gamepad: sticks move and look, right trigger fire, left trigger aim (left stick then leans), A jump, B crouch, X use or reload, Y next weapon, left bumper previous, right bumper gadget, right stick click strike, left stick click walk, Back inventory, D-pad down holster.
- F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 hide overlay · F8 free camera · F9 room, portal and guard lines · F10 break the nearest lamp · F11 flash · F12 screenshot · N day or night.
- **Esc (or Start) pauses** and opens the menu: W and S or the arrows move, Enter (or A) chooses, Esc goes back. Quit is its last line.

## Commands

`.\dev.ps1 check` before every commit (build, test, smoke; then open `artifacts/smoke.png`). `.\dev.ps1 textures` after changing a painter.
