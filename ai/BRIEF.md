# SilverSight: Project Brief

*Version 0.13 · 27 Dec 2026 · Owner: Gavin Nicholls*

> **This is the plan the game was started from, not a description of what was built.** Since then the campaign grew from twelve missions to sixteen (§14 and §17 list the first twelve; [`CAMPAIGN.md`](CAMPAIGN.md) has them all), Varrick's fight became something else (D-180 on), and the game is released publicly (D-211). Where they differ, [`HANDOVER.md`](HANDOVER.md) and [`DECISIONS.md`](DECISIONS.md) are right.

> **Act Two** (27 Dec 2026): another sixteen missions and a bonus, planned in [`ACT2.md`](ACT2.md) and [`ACT2_STORY.md`](ACT2_STORY.md). This brief still holds for how the game feels, looks and is built. The "acts" in §14 and §17 are the three parts of Act One.

## 1. Vision

SilverSight is a first-person, mission-based spy shooter in the spirit of the late-90s console classics, GoldenEye 007 above all. You infiltrate a real-feeling place, work through a list of objectives in any order, get hostages out alive, and decide for yourself how loud to be.

The project is three things built together, in this order of dependence:

1. **An engine:** a small, reusable late-90s-style 3D engine on MonoGame (rendering, collision, rooms and portals, audio synth, input).
2. **A game:** guards, weapons, objectives, hostages and a set of missions.
3. **A level designer:** an in-engine editor, so missions are drawn and play-tested rather than hand-written (§13). **Built in R11, never used for a mission, and taken out in R60 (D-603):** every level is written in C# with `LevelBuilder`. What this brief says of the designer elsewhere is history.

**Setting:** the mid-1990s: chunky computers, pagers, tape reels, cables. **Tone:** straight, with dry wit. The threat is played for real; the humour is in the handler's remarks.

### Pillars

1. **Places, not corridors.** Levels are believable buildings with several routes, dead ends and rooms you don't have to visit. Objectives send you back through them.
2. **Quiet until it isn't.** Guards react to what they see and hear. One silenced shot is fine; a rifle burst brings the floor down on you.
3. **Guards are fun to shoot.** They stagger, clutch where they were hit, dive, kneel, surrender and run for alarms. The reactions *are* the combat feel.
4. **Harder means more to do.** Higher difficulties add objectives as well as damage, so one level is really three missions.
5. **Short and replayable.** 5 to 15 minutes a mission, with a target time to beat.

### How close to the inspiration

**Heavy on feel:** the graphics, the pace, the gunplay, the mission structure, the sparse HUD, and the sound of both the guns and the music should make anyone who played it grin. When a design choice is open, ask what that game did and start there.

### What we borrow, and what we don't

We take the *shape and feel*. Every asset, name, level and tune is original.

**No third-party IP, from the first commit.** No existing characters, agencies, gadgets, brand or game weapon names, level layouts, music, sounds or fonts, even as placeholders or in comments. PolyGunner had to rename a squad, a boss, a planet and a weapon tier just before release; this project shouldn't. The README can credit influences, as PolyGunner's does.

## 2. What carries over from PolyGunner

**PolyGunner isn't a MonoGame project.** It's built on Silk.NET with its own OpenGL renderer. Its structure, working method and pure code carry over well; anything touching the GPU, input or audio device is rewritten for MonoGame.

| PolyGunner | Here | How |
|---|---|---|
| Solution split, `Directory.Build.props`, central package versions, `.editorconfig`, xUnit | Same | Copy and rename |
| Pure sim: plain structs in, no GL or devices | Same, and enforced by project references (§3) | Pattern |
| `FixedTimestep`, `SceneRefreshClock` | Same | Copy |
| `Synth`, `SfxPreset`, music as note lists | Same; output goes to MonoGame `SoundEffect` | Copy, new player |
| `SoundQueue` (the sim asks for sounds, never plays them) | Same; requests also carry position and loudness, which guards hear | Extend |
| `MeshBuilder`, `PixelFont`, `Letterbox` | Same, plus texture coordinates | Copy and extend |
| `Collision` | Swept-sphere test is useful for thrown items; walls need new code | Part copy |
| `CampaignStore`, validator, migrations, atomic save with `.bak`, `Result` instead of exceptions | Same shape for missions | Adapt |
| `BriefingPlayer`, `CommsChannel`, portraits, garble voices | Briefings and handler radio | Adapt |
| `TailBehaviour`: states plus tuning record, input struct in, output struct out | Template for the guard brain | Pattern |
| `FlatRenderer`, GLSL, `RetroTarget`, `HudRenderer`, `InputState`, `AudioPlayer` | Rewritten | New |
| Rail, rail space, lock-on, crew events | Not used | None |

Code is **copied in**, not shared through a library. The games will pull in different directions.

### Lessons to keep

- **Prove it can be won.** Six of PolyGunner's seven Round 8 bosses couldn't be beaten with plain lasers until a test tried it. Here, a headless bot must finish every mission at every difficulty (§15).
- **Hit shapes follow what's drawn.** A crab claw couldn't be hit because its hit sphere sat at the shoulder. Hit zones here are attached to the animated body parts.
- **A shot hits the nearest thing that can be hurt**, not the first in the list.
- **One tuning file per system.** Every feel number is named, in one place, and marked as a first guess until played.
- **Keep files small.** `LevelScene.cs` reached 70 KB and `HANDOVER.md` 78 KB. Split scenes by concern; keep the handover to one current page and leave history in the round files.
- **"Seen on screen" is its own status.** Handover notes list what has only been tested, not looked at.

## 3. Technical stack

| Area | Decision |
|---|---|
| Runtime | .NET 10 (LTS), C#, Visual Studio |
| Framework | **MonoGame 3.8.6.1**, `WindowsDX` (DirectX 11) |
| Maths in the sim | `System.Numerics`, so PolyGunner's pure code moves across unchanged; converted to MonoGame types only when drawing |
| Shaders | HLSL `.fx`, the only thing in the content pipeline |
| Models, sounds, music, font | Built in code. No external asset files for now. |
| Textures | **PNG files**, 32 to 64 pixels with small palettes. A generator tool (`tools/SilverSight.TextureGen`) draws the starter set in code into `assets/textures/generated`. The game loads PNGs at startup, and a file of the same name in `assets/textures/custom` always wins, so a hand repaint is never overwritten (D-49). |
| Data | JSON through `System.Text.Json` source generation: camelCase, enums as strings, `schemaVersion` with migrations |
| Tests | xUnit |
| Platform | Windows first |

**Why WindowsDX:** it's the simplest to debug on Windows and allows newer shader models than DesktopGL. MonoGame's new Vulkan target is meant to replace DesktopGL over time, so that's the cross-platform route if we want one. Only the exe and the Engine project reference MonoGame, which keeps the switch small.

### Engines considered (22 Dec 2026)

All four run C# on .NET 10.

| Option | For | Against, for this game |
|---|---|---|
| **MonoGame** (chosen) | Code only, plain `dotnet build`, tiny, full control of the picture, PolyGunner's pure code drops in | We write the renderer, animation and designer ourselves |
| **Godot 4.8** | Mature 3D editor, animation, physics, navigation and 3D audio; can be driven from the command line | The game runs inside Godot rather than our exe; its editor is for developers, so an in-game designer is still ours to build |
| **Stride 4.4** | All C#, MIT, Visual Studio workflow, good modern renderer | Built for realistic lighting, which we'd be fighting; its own asset pipeline and shader language |
| **Flax** | Strong modern editor and renderer | Same mismatch, plus royalties above a revenue threshold |

**Why MonoGame still wins here:** a big engine's best parts are realistic lighting, skinned animation, a physics solver and navigation meshes. This design uses none of them: levels are rooms and portals, characters are jointed blocks, and the sim is our own so it can be tested without a window.

**Settled:** all characters and levels are made in code, so we stay on MonoGame. Imported, skinned characters would have been the reason to switch (to Godot).

### Solution layout

```
SilverSight/
  CLAUDE.md                  working rules, read at the start of every session
  ai/                        BRIEF, ENGINE, STORY, CAMPAIGN, HANDOVER, DECISIONS, BACKLOG, rounds/, workflows/
  SilverSight.sln
  dev.ps1                    build, test, run, smoke and check from PowerShell
  src/
    SilverSight/               exe: window, main loop, launch modes                       [MonoGame]
    SilverSight.Engine/        renderer, retro target, HUD canvas, input, audio player    [MonoGame]
    SilverSight.Game/          scenes and HUD: turn sim state into pictures and sound     [Engine + Sim]
    SilverSight.Sim/           levels, movement, weapons, guards, hostages, objectives    [no MonoGame]
  tests/
    SilverSight.Tests/         tests every project
  tools/
    SilverSight.TextureGen/    draws the starter textures and their contact sheet             [no MonoGame]
  assets/textures/
    generated/                 written by the tool; safe to regenerate
    custom/                    Gavin's repaints; same file name wins; never written by tools
  missions/                  shipped missions (JSON)
```

`SilverSight.Sim` targets plain `net10.0` and has no MonoGame reference, so "keep the sim pure" is enforced by the compiler.

### Port traps to check in M0

- **Winding:** PolyGunner's meshes are counter-clockwise front faces; MonoGame culls those by default. Use `RasterizerState.CullClockwise`.
- **Matrices:** both sides use row vectors (`model * view * projection`). Check the convention survives the effect parameters.
- **.NET 10:** confirm the MonoGame package and the shader build both work from a `net10.0-windows` project on this PC.

## 4. Look: late-90s console, not early-90s

PolyGunner imitates flat-shaded 16-bit polygons. This game is one generation later, so the pipeline differs:

| Feature | PolyGunner | SilverSight |
|---|---|---|
| Surfaces | Flat colour | Small PNG textures, 32×32 or 64×64, few colours |
| Filtering | None | **Three-point filter**, the smeary look of that hardware, with mipmaps so distant floors don't shimmer |
| Lighting | One sun, hard bands | **Baked vertex colours** per room, smoothly blended, plus muzzle flashes, searchlights and beacons drawn live |
| Vertex wobble | On | **Off.** Wobble belongs to a different console; kept as a toggle |
| Distance | Pop-in, banded fade | **Smooth fog**, which also hides the far edge outdoors |
| Resolution | 320×240 | 320×240, slightly soft on upscale |
| Scene refresh | 20 Hz | **60 Hz default.** 20 and 30 as toggles for the choppy look |
| Colour | 15-bit | 15-bit with dither |

- **Authentic picture, smooth play:** low resolution, smeared textures and fog, at a steady 60 frames a second.
- **Aspect:** 4:3 and a widescreen low-res target (426×240). Widescreen is the default.
- **Characters** are jointed rigid parts (head, torso, pelvis, upper and lower limbs, hands, feet), about 300 to 500 triangles, with a pixel-drawn face texture. Animation is keyframed joint poses in code, blended.
- **Decals:** bullet holes and scorch marks in a fixed-size pool.
- All of these are debug-menu toggles, as in PolyGunner.

## 5. Player

### Movement
- Brisk: walk, run, strafe, crouch and lean. Short drops are fine. A **small jump** clears knee-high obstacles and short gaps, about 0.6 m up. It's for getting about, not for platforming: no objective or route depends on a precise jump, and level edges are walled or railed so it can't skip half a mission.
- The body is an upright cylinder that slides along walls and climbs small steps, stairs, ramps and ladders.
- Weapon sway and a gentle head bob, with a setting to turn bob off.

### Aiming
- **Hip fire:** the gun follows the view with light **auto-aim** toward a target near the centre. On for gamepad, off for mouse; adjustable. Mouse and keyboard is designed and tuned first; gamepad follows in the same milestone.
- **Precision aim (hold):** movement slows, a crosshair appears and moves freely over the screen, and the view turns when it nears the edge. Scoped weapons zoom.

### Health and armour
- Two separate bars. **Health never refills during a mission**; armour comes from vests and soaks damage first.
- After a hit there's a short window of reduced damage, so one burst can't delete you.
- No mid-mission saves or checkpoints. Missions are short, and the tension depends on it. Failing restarts the mission.

### Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move / look | WASD / mouse | Left / right stick |
| Fire | Left mouse | RT |
| Precision aim | Right mouse | LT |
| Use, open, free hostage | E | X |
| Reload | R | X (nothing usable in reach) |
| Next / previous weapon | Wheel, 1–9 | Y / LB |
| Gadget | G | RB |
| Crouch | Left Ctrl | B |
| Jump | Space | A |
| Holster weapon | H | D-pad down |
| Special: the weapon's other form (Act Two) | V | D-pad up |
| Strike (knock out) | F, middle mouse | Right stick click |
| Lean (while aiming) | Q / E | Left stick |
| Run | Always on; Shift walks | Stick distance |
| Wrist computer (pause) | Tab / Esc | Start |

E leans only while aiming, so it never clashes with Use. Bindings are remappable and saved to JSON.

## 6. Weapons and gadgets

All names and shapes are ours; the type in brackets says what each should *feel* like. The Wren, Halden, Klt-Varga and Longacre are the core four and get made first. Weapon stats are data (`WeaponDefinition`).

| Weapon | Role | Noise | Notes |
|---|---|---|---|
| **Knife** | Silent takedown | Silent | Instant from behind; can be thrown and picked up again |
| **Wren 9** | Standard sidearm (PPK type) | Medium | Small, accurate, 7 rounds |
| **Halden S** | Silenced pistol (modern 9 mm type) | Very low | Bigger magazine, slightly less damage |
| **Klt-Varga 74** | Guard rifle (AK-47 type) | High | Common, sprays when held |
| **Harrow 12** | Shotgun | High | Room clearer |
| **Longacre** | Tactical sniper rifle | High | Two zoom levels, slow bolt, one torso shot kills |
| **Grenade** | Thrown | Very high | Bounces, short fuse |
| **Remote charge** | Placed | Very high | Also used for sabotage objectives |

- **Every gun can strike.** One button swings whatever is in hand as a club: no ammunition, almost no noise, arm's reach. A blow on someone unaware or surrendered **knocks them out**: down for the rest of the mission, alive. A blow on a guard who is fighting only hurts and staggers him. The knife stays the silent kill; the strike is the quiet way that kills nobody (D-81).
- **Shots are instant rays** from the camera, tested against walls, props, then body parts. Grenades and charges are simulated objects.
- **Zone damage:** head ×4, torso ×1, limbs ×0.5. Guards' hats and helmets can be shot off.
- **Penetration:** glass and thin doors only.
- **Pickups:** guards drop what they carried, and you keep **every weapon you find**. A second copy gives ammo.
- **Reload:** the gun dips out of view and comes back. Unused rounds return to the pool; nothing is lost.
- **Gadgets** are given per mission: lock decoder, data copier, bugs, tracker, camera jammer, charges, sleeper darts. What they work on (doors, keycards, terminals, safes, cameras, spotlights) is one shared system, designed in [`ENGINE.md`](ENGINE.md) §8.
- **Destructible props:** crates, monitors, glass, and fuel drums that explode and chain.

## 7. Levels: rooms and portals

One data model drives drawing, collision, navigation, sight and hearing. This is the most important technical decision in the project.

- A **room** is a convex floor outline, a floor height with an optional slope, a ceiling height or open sky, wall, floor and ceiling textures, a light colour, and a list of props. Rooms can sit above each other. A bigger or L-shaped space is several rooms joined by open portals (D-50).
- A **portal** joins two rooms: a doorway, window, stairwell or open edge. It can hold a **door** (sliding, swinging, locked, keyed, one-way).
- The details, and how open areas fit this, are in [`ENGINE.md`](ENGINE.md) §3.
- **Pads** are named points with a facing: guard posts, patrol stops, cover, alarm buttons, spawn points, hostage spots.

| System | Uses rooms and portals for |
|---|---|
| Drawing | Start in the camera's room and flood through visible portals. Nothing else is drawn. |
| Collision | Test only the walls and props of the rooms you're touching |
| Navigation | A* over portals, then straight lines and wall-sliding inside a room |
| Sight | A ray through portals; a closed door blocks it |
| Hearing | Noise spreads through portals and loses strength at each, more through a closed door |

### Mission folder

```
missions/<missionId>/
  mission.json      title, briefing, objectives, difficulty settings, target times, loadout, music
  level.json        rooms, portals, doors, props, pads, lights, fog
  actors.json       guards, patrols, hostages, cameras, spawn triggers
```

**Authoring:** C# builders are the source, and stay so (D-603). The format can be written to JSON and read back with nothing lost, with a test that the two match: stable ids on everything, plain records, no logic in the data.

**The validator** catches: overlapping rooms on one level, portals that don't touch both rooms, pads outside a room, unreachable objectives, keys behind their own doors, guards with broken patrols, and hostages with no route to an exit.

## 8. Guards

A guard is a **state machine plus senses**, with tuning in a record, following `TailBehaviour`.

```
Idle / Patrol ──noise──> Investigate ──nothing found──> Return
      │                       │
      └──sees player──> React ┴──> Fight ──lost you──> Search ──> Return (stays wary)
                                    │
                                    ├──> Run for alarm
                                    ├──> Surrender
                                    └──> Hit reaction ──> Fight or Dead
```

### Senses
- **Sight:** a forward cone, longer when alerted. Detection builds over time, faster when you're close, running or lit; crouching slows it.
- **Hearing:** every noise has a loudness that spreads through portals. Sustained fire gets louder with each shot, up to the weapon's limit.
- **Others:** a guard reacts to seeing a colleague shot, finding a body, or an open door that should be shut.

### Fighting
- Choices: stand and fire, kneel and fire, sidestep, roll, advance, throw a grenade (rare). They don't use cover or flank as a team. They're classic, readable guards with better eyes and ears.
- **Shots are dice, not lasers, and guards get more accurate the closer you are.** Up close they're dangerous; across a yard they mostly miss. Your speed, their stance and the difficulty shift the odds. The falloff is one tuning curve per weapon. The first shot after spotting you nearly always misses, so you get a warning.
- **At most 3 guards fire at once** (first guess); the others move. This keeps groups readable.
- **As a group (R39):** shoot at one and those about him know it. Two or three close in together and stop short to aim; the rest hold, guns up, facing it. One man checks a body; the others take it as a cue to search.
- **Toughness:** on Secret Agent an ordinary guard takes 3 to 4 pistol shots to the body, or one to the head. One who already knows he is under attack may only be staggered by the first head shot, for about a second: never on Agent, half the time on Secret Agent, always on Covert Agent. The big guns always kill with one.
- **Hit reactions** depend on the body part and interrupt what the guard was doing. They're a reward for accuracy, not decoration.
- **Surrender:** aim up close at a guard who hasn't noticed you. He drops the weapon; some try something if you look away. Wounded guards fight on.
- **Holding a guard up, then knocking him out, is the default.** Once his hands are up, walk in and strike: he is out for the mission and nobody heard a thing. You may shoot him instead, but the game should make the pacifist route the natural one: it is quieter, it costs nothing, and the results screen counts it. An unconscious guard who is found raises the alarm, as a body does.
- Guards call for each other within a squad, not across the map.

### Alarms and cameras
- A guard may run to an **alarm button** pad. You can shoot the guard or the button.
- An alarm spawns responders from fixed entrances away from your view, in limited numbers, until it times out or you shut it off.
- **Cameras** sweep, show a light, and trigger the alarm after a short sighting. They can be shot or jammed.

### Cost
Guards more than a few portals away sleep, and wake on noise or alarm. Guards must behave the same whether or not they're on screen.

## 9. Hostages and civilians

Hostages are what set this game apart, so they get real behaviour instead of standing still.

```
Held ──freed──> Following ──reaches exit──> Safe
  │                 │  └──frightened──> Cowering ──calmed (Use)──> Following
  └──executed──> Dead <──shot by anyone
```

- **Held:** sitting or kneeling at a pad, usually with a **captor**.
- **The captor is a clock, not a coin toss.** If the captor becomes alert, he shouts a warning and turns on the hostage. You have about 4 seconds (longer on Agent). A quiet approach avoids it entirely.
- **Freeing** is a hold-to-use of about 1.5 seconds.
- **Following:** keeps a few metres back, stops when you hold up, hides behind you in a fight, and never blocks a doorway you're using.
- **Escort or release:** each hostage is set to follow you, or to run to a named exit once the route is clear.
- **Fire:** hostages drop flat when shooting starts near them. Your auto-aim ignores them; your bullets don't.
- **Civilians** (staff, technicians) panic, run or freeze. Some help if you don't point a gun at them: they open a door or give a code.
- **Failure:** each mission says how many losses are allowed. Shooting one yourself always counts, with a sharp word from your handler.

## 10. Objectives and difficulty

Objectives are data: a condition over sim events, plus text and the difficulties they apply to.

| Type | Done when | Can fail |
|---|---|---|
| **Reach** | Player enters a room | No |
| **Collect** | Item picked up | No |
| **Plant or use** | A bug, tracker, copier or charge is in place, or a terminal job is done | If the target is destroyed |
| **Open** | A safe or door is cracked, coded or carded | If its contents are destroyed |
| **Disable** | Every camera, spotlight or alarm in a group is out of action, by any method | No |
| **Destroy** | Target destroyed | No |
| **Rescue** | N hostages safe | Yes |
| **Protect** | Target alive at the end | Yes |
| **Avoid** | Alarm never raised, no civilian harmed | Yes |
| **Eliminate / capture** | Named target dead / surrendered | Capture can |
| **Escape** | Exit reached with all others done | No |

- Any order unless one requires another. Failing one doesn't end the mission, so you can carry on exploring, but the mission can't be completed.
- **Reaching the exit early** says what's left rather than ending the run.

| Difficulty | For | What changes |
|---|---|---|
| **Agent** | Anyone; easy enough to beat | Story objectives only, slower and weaker guards, plenty of armour |
| **Secret Agent** | A manageable challenge | More objectives, sharper guards, less armour |
| **Covert Agent** | The best players only | Every objective, fast and accurate guards, no armour |

The numbers, and how we check them, are in [`CAMPAIGN.md`](CAMPAIGN.md).

**After the mission:** time, accuracy, head/body/limb split, kills and knock-outs counted apart, hostages saved, alarms raised. A mission finished with no kills is marked as such. Beating the target time unlocks a cheat option (big heads, paintball decals, unlimited ammo).

## 11. HUD and screens

The screen is nearly empty in play.

- **Always:** weapon in view at lower right; ammo in magazine and reserve at bottom right.
- **Crosshair:** only in precision aim.
- **When hit:** two curved dials sweep in either side of the view, health on the left and armour on the right, in segments that drain from the top. They stay about 2 seconds, with a red edge flash from the direction of the shot. The arrangement follows the classic; the drawing and colours are ours. The same dials appear in the wrist computer.
- **Body armour** is a vest you pick up. It fills the armour dial and soaks damage before health.
- **Messages:** one line at lower left for pickups, objectives and doors. Handler lines use a small portrait and a voice. **Voices speak real words for now** (Gavin, 23 Dec 2026, D-128: "override the brief's never words thing for now, want to see how it sounds"): clips made offline by a speech program (Piper, with voice models that are MIT or freer and acknowledged in `THIRD-PARTY-NOTICES.md`: D-129), falling back to the garble where a line has none. Whether to offer noises or voices as an option is open.
- **Hostages:** a small status icon each, shown only while one is with you or in danger.
- **No minimap, no waypoints.** The briefing and signs in the level do that job.

**Wrist computer (pause):** the view drops to your forearm and the screen lights up with objectives, inventory, health, briefing text and settings. The game freezes. It has its own chunky design.

**Screens:** credits → the spy → title → file select → clearance → case select → dossier → mission → after-action report → back to the cases; death goes to a casualty form and straight back in. Everything outside a mission is Registry paperwork. The design is [`rounds/R14_FRONT_END.md`](rounds/R14_FRONT_END.md).

**Debug tools from M1:** free camera, god mode, unlimited ammo, wireframe, room and portal overlay, guard states and sight cones, noise ripples, freeze guards, complete an objective, jump to a pad.

## 12. Audio

The sound is half the nostalgia. Everything is still made in code, but PolyGunner's chip synth is one generation too old: that era played **short samples through a sequencer with reverb**, not raw square waves.

### Synth upgrades (`SilverSight.Engine/Audio`)
- **Instruments rendered once to short samples**, then played at pitch by the sequencer: FM bells and basses, plucked and bowed string models, filtered saws for brass and pads, layered noise for drums and metal.
- **Slightly crushed samples** (about 16 to 22 kHz) and one shared **reverb** for that console haze. Rooms set the reverb amount: a tiled hall rings, a carpeted office doesn't.

### Music
- **Style:** cool, tense spy music with an industrial edge. Prowling bass lines, minor keys with chromatic slides, metallic percussion, tubular bells, muted brass stabs, tremolo strings, and long sparse stretches.
- **Our own main theme**, a short motif that returns in every mission track. It must not quote or lean on any film or game theme, including the well-known chromatic spy riff.
- **Two layers per mission:** calm and alert, in the same key and tempo, so an alarm swaps between them on the beat.
- **Also needed:** title, the dossier, wrist computer (a filtered, quieter version of the current track), mission complete, mission failed.

### Sound effects
- **Guns** carry the most weight: a hard click, a body and a room tail. Each gun is recognisable with your eyes shut. The silenced pistol is a soft, dry *thup*.
- **Impacts by surface:** metal ricochet, concrete, wood, glass, body.
- **World:** heavy sliding doors, latches, alarms, cameras whirring, machinery hum, fans, sea and wind.
- **Guards:** short synthesised grunts, shouts and alert calls, not words.
- **Positioned:** volume and pan by distance and direction, muffled through closed doors, using the same portal route as guard hearing.

## 13. Level designer

**Taken out in R60 (D-603).** What follows is what it was meant to be. An editor in the same exe, using the game's own renderer. PolyGunner shows this works.

- **Plan view:** draw room outlines on a grid, floor by floor; drag corners and walls; snap portals between touching rooms.
- **3D view:** fly around, set floor and ceiling heights, slopes, textures and lights; place props, guards, hostages and pads.
- **Logic:** draw patrol routes; link keys to doors, cameras to alarms and actors to objectives; set what each difficulty includes.
- **Overlays:** sight cones, how far a gunshot carries, navigation routes, portal visibility.
- **F5** plays from the cursor with unsaved changes; Esc returns to where you were.
- **Validation panel** lists problems and jumps to them.
- **Bot run:** play the mission with the test bot and draw its route on the plan.
- **Undo** by whole-mission snapshot, as in PolyGunner.
- **Later:** share a mission as one file; export a stand-alone game.

The editing logic is a pure layer in the sim project (documents, commands, snapping, undo), so it can be tested without a window.

## 14. Campaign

**Twelve missions in three acts**, with a mole in the agency and a double cross. The plot and cast are in [`STORY.md`](STORY.md); objectives, difficulty and unlocking in [`CAMPAIGN.md`](CAMPAIGN.md). Gavin's four missions are the anchors.

| Act | Missions |
|---|---|
| **1. The dossier** | 1 Barracks · 2 Night Train · 3 Vienna · 4 Safe House |
| **2. The mole** | 5 Embassy · 6 The Archive · 7 Shipyard · 8 Jungle |
| **3. Countdown** | 9 Black Site · 10 Observatory · 11 The Lair · 12 Countdown |

**Corvane's fight** (Mission 11) is agent against agent: he moves like you do, uses your weapons, leaves sight and comes back from another door. He's the one enemy who plays cleverly.

**Varrick's fight** (Mission 12) has three stages: behind armoured glass with guards, on the gantries with a heavy weapon, then wounded and on the run. He follows the same damage rules as everyone else, with more armour. The bot must be able to beat them both.

### New systems the campaign needs

| System | First used | Rules |
|---|---|---|
| **Disguise** | Mission 1 | Guards see a colleague. Suspicion builds when you're too close too long, run, crouch, aim, carry the wrong weapon or enter the wrong area. Officers see through it faster. Lower your weapon and walk on to calm them. If a guard sees through it, drop him quietly before he raises the alarm and it holds. If the alarm goes up, it's gone for good. |
| **Weapons away** | Missions 1, 3, 5 | A holster button. Civilians and disguised play depend on it. |
| **Scripted events** | Mission 2 (train) | "When this happens, do that": spawn, move, speak, open, start a clock. Kept as data, editable in the designer. |
| **Pursuit** | Mission 3 | A small number of hunters who know roughly where you are and enter ahead or behind, never in view. Breaking sight for long enough shakes them. |
| **Open areas** | Missions 3, 8 | Large rooms with no ceiling, uneven ground, fog and foliage that hides you. Long sight lines need splitting into zones so portals still save drawing time. |
| **Hold out** | Mission 4 | Waves with rests between them, from fixed entrances you can block. |
| **Social play** | Mission 5 | Disguise rules without a uniform: rooms you may enter, people who question you. |
| **Sleeper darts** | Mission 6 | Knock a guard out for the rest of the mission; a found sleeper raises the alarm. |
| **Allies** | Mission 8 | Commandos using the guard brain on your side, who can change sides. |
| **Capture** | Mission 9 | Start with nothing; your gear is an objective. |
| **Countdown** | Mission 12 | A mission clock that starts on an event and fails the mission at zero. |
| **Bosses** | Missions 11, 12 | A guard brain with stages and scripted moves between them. Corvane first, then Varrick. |

**Open areas are the biggest technical risk**, because rooms and portals suit buildings best. The test level gets an outdoor deck in M1 to find problems early.

### Test level: Halcyon Platform

A decommissioned oil rig, used for testing and never part of the story. It could ship later as a bonus mission.

It starts as eight rooms in M1 and gains a test bay for each new system: lighting (M2), a gun range (M3), guard posts (M4). In M6 it's rebuilt in the designer, and M7 adds a full set of objectives and crew held hostage. That makes it the first home for hostages, since the campaign doesn't need them until Mission 8. After that, disguise, pursuit, open ground, countdown and boss each get a test corner on the rig before they go into a mission.

It suits testing because it's compact and has indoors, outdoors, height and fog in one place.

## 15. Tests

- **Sim:** wall sliding, steps, slopes, room-to-room movement, doors.
- **Weapons:** ray against walls, props and zones; nearest target wins; ammo and reload.
- **Senses:** sight blocked by walls and closed doors; noise strength through portals; a silenced shot in the next room goes unheard and a rifle doesn't.
- **Guards and hostages:** every state change; no state without a way out; a captor always gives his warning time.
- **Objectives:** each type completes and fails correctly at each difficulty.
- **Data:** round trip, migration, validator, shipped JSON matches the builders.
- **Playthrough bot:** headless, with a fixed seed. Finishes every mission at every difficulty with limits on aim and reaction. If the bot can't win, the build fails.

The sim takes a seed and an input stream, so any run can be replayed exactly. That gives us bug reproduction, and demos later.

## 16. How we work

Work happens in **rounds**. The rules are in [`CLAUDE.md`](../CLAUDE.md), and only there, so they can't drift apart.

## 17. Milestones

**Engine first.** Stage 1 builds and proves every engine system on the Halcyon test level, following [`ENGINE.md`](ENGINE.md). The game starts only once that works.

### Stage 1: Engine

| # | Milestone | Done when |
|---|---|---|
| **M0** | Skeleton | Solution builds on .NET 10; MonoGame window; 60 Hz sim; low-res target; a textured, fogged, three-point-filtered room; port traps checked |
| **M1** | Rooms and movement | Room and portal format; walking, crouching, stairs, sliding; doors; portal drawing; debug overlays; the first eight rooms of the rig, one of them outdoors |
| **M2** | Lighting and graphics | Baked room light, light through doorways, breakable lamps, muzzle-flash light, searchlights and beacons, fog, the PNG texture set and its generator, jointed characters posed and lit |
| **M3** | Weapons and HUD | The core four guns: on-screen display, fire, reload, switch, precision aim, decals, noise, sounds; ammo, crosshair and the health and armour dials |
| **M4** | Enemies | Hit reactions on a dummy, then movement, senses, decisions and shooting back; player damage and death. **"Is it fun?" check.** |
| **M5** | Devices and engine proof | Doors with keys and cards, terminals, safes, cameras, spotlights, bugs and charges, all linkable. Then every test bay passes together, within the performance budget; the bot clears the rig; loose ends fixed. **Gavin signs off the feel.** |
| **M6** | Level designer | Plan and 3D views, placing, linking, validation, undo, save, play from cursor. The rig can be rebuilt in it from nothing. |

### Stage 2: Game

| # | Milestone | Done when |
|---|---|---|
| **M7** | Mission loop | Objectives, the three difficulties with bot skills to check them, wrist computer, results, hostages and civilians, all on the rig |
| **M8** | Mission 1: Barracks | Disguise, weapons away, briefing, cameras. **Built in the designer**, three difficulties, bot passes all three |
| **M9** | The dossier and sound | Title, stage select, briefing pages, unlocking and saving, settings, rebinding, soundtrack style with calm and alert layers, handler radio. **A complete one-mission game.** |
| **M10** | Act 1 | Night Train, Vienna, Safe House. **Worth passing to friends to try.** |
| **M11** | Act 2 | Embassy, The Archive, Shipyard, Jungle |
| **M12** | Act 3 | Black Site, Observatory, The Lair, Countdown |
| **M13** | Finish | Balance across the campaign, the bonus mission and sliders, and an installer. Released publicly (D-211). |

M10 to M12 are several rounds each, about one mission per round.

### Stage 3: Act Two

| # | Milestone | Done when |
|---|---|---|
| **M14** | Armoury | Guards react better (R39); the Crimson 8, the suitcase gun and the new thrown things feel right in a test bay |
| **M15** | Part 1 | SIEGE, STREETS, RAID, CHAMBERS, played, reviewed and on the desk behind a switch |
| **M16** | Part 2 | SUBWAY to PLANE |
| **M17** | Part 3 and the bonus | RETREAT to HAVEN, RESCUE |
| **M18** | Finish | Epilogue, second credits, balance, version 2.0.0 |

Detail in [`ACT2.md`](ACT2.md) §7.

M4 and M5 are the gate. If fighting a handful of guards on the rig isn't fun, we fix that before building any game on top.

**Out of scope for now:** multiplayer, split screen, vehicles, swimming, mid-mission saves, recorded voice (synthesised speech is in, on trial: D-128), external model files, console builds.

## 18. Settled and still open

**Settled with Gavin on 22 Dec 2026** (D-19 to D-30, D-49): art in code, except textures, which are PNG files he can repaint; authentic picture at 60 fps; widescreen; mouse and keyboard first; auto-aim on gamepad only; small jump; red hit marks; dip reload; carry everything; dials only when hit; guard toughness and brains; alarms; restart on failure; tone and era; disguise, Vienna, Corvane, jungle and hostages.

**Hit marks:** a small red mark on the body where the shot landed, and a faint dark wisp off it that is gone in a quarter of a second (D-644). Nothing more: no pools, sprays or gore.

**Also settled** (D-31 to D-40, D-84 on): twelve missions in three acts; the story in `STORY.md`; the dossier; three difficulties; one ending with details that change; text with voices (spoken words on trial since D-128, garbled before); real cities and unnamed enemies; about 6 allies against 20 guards in the jungle; how guards notice, react and fight.
**Still open:** nothing that blocks a round. New questions go in the round file that needs them.

## 19. Sources

- PolyGunner: `docs/BRIEF.md`, `DECISIONS.md`, `HANDOVER.md`, `EDITOR_BRIEF.md`, `R8_BRIEF.md` and the engine source
- [The AI of GoldenEye 007](https://gamedeveloper.com/design/the-ai-of-goldeneye-007) (Game Developer): room-based sight and navigation, noise by weapon and fire rate, simple state machines. Two of its limits we deliberately avoid: guards that only think once drawn, and characters that don't know about each other.
- [MonoGame 3.8.5 release overview](https://gamefromscratch.com/monogame-3-8-5-released/) and [releases](https://github.com/MonoGame/MonoGame/releases)
