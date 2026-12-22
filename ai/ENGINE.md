# SilverSight: Engine design

*Version 0.4 · 22 Dec 2026. The design from the top down: the whole first, then each system, then how each is proven. `BRIEF.md` says what the game is; this says how the engine is put together. Numbers are first guesses.*

**Rule for this stage:** no missions, story or menus until every system here works on the test level (Halcyon Platform).

## 1. The whole

```
 input ──> SIM (60 Hz, no MonoGame) ──> snapshot + events ──> VIEW (redraw rate)
           player, weapons, guards,                           renderer, weapon view,
           rooms, doors, damage                               HUD, audio, effects
```

- **The sim decides; the view shows.** The view never changes the sim.
- **Snapshot:** what exists now (positions, poses, ammo, health). The view blends the last two for smooth movement.
- **Events:** things that happened once (shot fired, bullet hit metal, guard shouted). Each becomes sound, a decal, a flash or a HUD message.
- **Inputs are plain data** (`PlayerCommand`: move, look, fire, reload...), so a test, the bot, a replay or a gamepad can all drive the same game.

### One frame

1. Read devices into a `PlayerCommand`. Mouse look goes straight to the camera, so aiming never lags.
2. Run 0 to 5 sim steps.
3. Turn the new events into sounds and effects.
4. Redraw the 3D scene if it's due: rooms, props, characters, effects, then the weapon on its own depth range.
5. Draw the HUD every frame, scale up, present.

## 2. Systems

| System | Lives in | Owns | Needs |
|---|---|---|---|
| **World** | Sim | Rooms, portals, doors, ray casts, sound spread, routes | Nothing |
| **Player** | Sim | Movement, small jump, stance, health, armour, view angles | World |
| **Weapons** | Sim | Fire, reload, switch, spread, ray hits, noise | World, bodies |
| **Bodies** | Sim | Joints, poses, hit zones, animation timing | Nothing |
| **Devices** | Sim | Doors, locks, terminals, safes, cameras, spotlights, planted items, links between them | World |
| **Guards** | Sim | Senses, decisions, movement, shooting | World, Bodies, Weapons, Devices |
| **Renderer** | Engine | Meshes, textures, lighting, fog, low-res target | Nothing |
| **Weapon view** | Game | The gun and hands on screen: sway, kick, reload dip | Renderer |
| **HUD** | Game | Dials, ammo, crosshair, messages | Renderer |
| **Audio** | Engine | Synth, voices, position, reverb | Nothing |

"Needs" only ever points up the table within the sim, so systems can be built and tested in this order.

## 3. Lighting and graphics

| Layer | What it does |
|---|---|
| **Baked light** | Each room's lamps are spread over wall and floor vertices at load, with simple shadowing. Big faces are split to about 1 metre so light has shape. |
| **Portal spill** | Light passes through doorways, so a bright corridor leaks into a dark room. |
| **Character light** | One colour and direction sampled from the room, blended as they move. |
| **Dynamic light** | Up to 4 short-lived lights: muzzle flash, explosion. |
| **Moving light** | Searchlights and alarm beacons: a cone that sweeps over surfaces and characters. Standing in one makes you easier to see. |
| **Lamps can break** | Shooting one re-bakes that room without it. Darker rooms help you hide. |
| **Surface** | 32 to 64 pixel textures made in code, three-point filter, texture × vertex colour. |
| **Air** | Smooth fog per room, blended through portals. |
| **Finish** | 426×240 target, 15-bit dither, slight softness on scale-up. |

Render order: sky → rooms front to back → props → characters → decals → glass and smoke back to front → weapon.

**Budget:** 5,000 triangles a frame, 60 frames a second on a laptop's built-in graphics.

## 4. Weapons: display, fire, reload

One state machine for every gun. The sim owns it; the weapon view only animates it.

```
Raising ──> Ready ──trigger──> Firing ──cooldown──> Ready
              │                   └──magazine empty──> Reloading
              ├──reload──> Reloading ──> Ready
              └──switch──> Lowering ──> (next gun) Raising
```

- **Fire modes:** single, automatic, bolt. A press during the last moment of cooldown is remembered.
- **Reload:** the gun drops out of view, the magazine clicks, the gun comes back. Unused rounds stay in the pool, so nothing is lost by reloading early. Ammo moves at the **click**, so switching away before it loses nothing and gains nothing. Runs by itself when empty, if there's ammo.
- **Shots** leave the camera, not the barrel. The tracer and flash come from the barrel.
- **Spread** grows with sustained fire and movement and shrinks when still or aiming.
- **On screen:** each gun has a rest position, sway, walk bob, kick and recovery, and a muzzle flash that also lights the room. It draws on its own depth range, so it never pokes through a wall.
- **Everything is data** in `WeaponDefinition`: damage, rate, magazine, reload time and click time, spread, range falloff, noise, view offsets.

| First guesses | Rounds | Shots a second | Damage | Reload (s) |
|---|---:|---:|---:|---:|
| Wren 9 (PPK type) | 7 | 5 | 25 | 1.4 |
| Halden S (silenced) | 16 | 5 | 22 | 1.6 |
| Kolt-Varga 74 (AK-47 type) | 30 | 10 | 20 | 2.0 |
| Longacre (tactical sniper) | 5 | 0.8 | 100 | 2.6 |

A normal guard has 100 health, so a pistol needs four body shots or one to the head. Knife, shotgun, grenades and remote charges follow the core four, through the same state machine.

## 5. HUD

- Drawn on a fixed low-res canvas over the scene, at full frame rate.
- **Health and armour dials:** left and right of the view, segmented, appear when hit, fade after 2 seconds.
- **Ammo:** magazine and reserve, bottom right, with an icon for the round. The magazine number counts back up at the reload click.
- **Crosshair:** only while aiming. **Messages:** one line, lower left. **Hit direction:** red edge flash.
- The HUD reads the snapshot and events only. A picture test feeds it a made-up snapshot, with no game running.

## 6. Enemies

Built in layers, each usable before the next exists:

1. **Body:** jointed blocks with a head, torso, limbs and hit zones that follow the pose.
2. **Reactions:** flinch, clutch, stagger, fall, by zone. Tested on a dummy that never fights back.
3. **Movement:** routes through portals, opening doors, not getting stuck on each other.
4. **Senses:** sight and hearing.
5. **Decisions:** patrol, investigate, fight, search, run for the alarm, surrender. In a fight: stand, kneel, sidestep, roll, advance. No cover or team tactics.
6. **Shooting back:** more accurate the closer you are, using the same weapons and rules as you.

First-guess chance to hit, each shot, on Secret Agent:

| Distance | 3 m | 8 m | 15 m | 30 m |
|---|---:|---:|---:|---:|
| Chance | 70% | 45% | 25% | 8% |

## 7. Devices: doors, keys, terminals and gadgets

One system covers everything you can use, plant, crack, hack or break. A new device is mostly new data, not new code.

### The shape

Every device has a **state**, an optional **need** (a key item or gadget), a **use time**, a **noise**, and **links** to other devices.

```
 keycard ──> card reader ──opens──> door
 terminal ──switches──> cameras, doors, lights, alarm
 breaker box ──powers──> spotlights, cameras, electric fence
 charge ──destroys──> generator ──powers──> everything on that circuit
```

- **Links are data**, drawn as lines in the level designer.
- **Using something happens in real time.** The world never pauses. Let go, move away or get hit and it stops; long jobs keep their progress.
- **Guards notice.** They see you doing it, hear it, and find what you left: an open safe, a dead camera, a dark spotlight. Each has a small chance to be checked, so quiet methods matter.
- **There's usually a second way:** the card, or the decoder, or a charge, or the vent. Loud ways are quicker.

### The devices

| Device | How you use it | Notes |
|---|---|---|
| **Doors** | Use | Plain, locked, one-way, blast. Guards open doors they have the right to. |
| **Key items** | Pick up, or take from a guard | Metal keys for old locks; **keycards** in three levels (blue, amber, red), where a higher card opens lower readers. |
| **Card reader** | Use with the right card | Decoder works too: slower, and it beeps. Shooting it jams the door shut. |
| **Remote terminal** | Use, then pick from a short menu on its screen | Watch a camera, unlock a door, cut lights, stop an alarm, copy files. You can't see behind you while you're on it. |
| **Data copier** | Plant on a terminal and wait | You can walk off, but must collect it. |
| **Safe** | Hold and turn the dial, stop on the clicks | Three numbers, about 10 seconds with a steady hand. A code found elsewhere opens it at once. A charge opens it loudly. |
| **Bug** | Plant on a phone, lamp or desk | Must be out of sight of everyone. |
| **Tracker** | Plant on a vehicle or crate | As above. |
| **Camera** | Jam (30 s), shoot, or switch off | Shooting is loud unless silenced, and a dead camera brings a guard. Jamming brings nobody. |
| **Microphones** | Move slowly, or cut the wire | They hear footsteps and gunshots. |
| **Laser beam** | Duck, step over, time it, or cut power | Always visible, brighter through dust. One beam, or a **grid**: a group of beams that hold still, sweep, or switch between patterns. Patterns are data, run on the sim clock, and give a warning before they change. Touching one fires its link, usually an alarm. |
| **Spotlight** | Shoot the lamp, cut power, or take out the operator | Being caught in one alerts every guard who can see you. |
| **Charge** | Plant on a marked spot | Timer or remote. Planted ones can be found and disarmed on Covert Agent. |
| **Alarm button, alarm box** | Use to stop, shoot to break | A broken box can't be used by them either. |
| **Quest items** | Pick up | Dossier, ledger, plans, tape reels. Listed in the wrist computer, never lost, never dropped. |

### Rules that keep it fair

- **Nothing can lock you out.** If you destroy something an objective needs, that objective fails at once and says so. The way out of a level never depends on something breakable.
- The one prompt on screen says what will happen: "Crack safe", "Needs amber card".
- The validator and the bot both check that every key can be reached before its door.

## 8. How each system is proven

Every system gets three kinds of proof before the next one starts:

1. **Tests** on the sim, headless.
2. **A test bay** on the Halcyon rig, opened directly with `--bay <name>`.
3. **A picture** from a smoke run in that bay, looked at by Claude, then a play-test by Gavin.

| Bay | Shows |
|---|---|
| `move` | Jumps, stairs, ramps, ladders, tight corners, doors |
| `light` | A searchlight, an alarm beacon, bright, dark and coloured rooms side by side, a doorway spilling light, breakable lamps, fog |
| `range` | Targets at 3, 8, 15 and 30 m, every gun, every surface for decals |
| `hud` | Buttons to hurt, heal, armour up and swap guns |
| `dummy` | Guards that react but don't fight |
| `devices` | One of everything above, wired together: cards, terminal, safe, camera, spotlight, charges, a short laser grid |
| `guards` | Quiet patrols, an alarm, an ambush |
| `deck` | Open air, long sight lines, fog, height |
| `all` | Everything at once: the engine's final exam |
