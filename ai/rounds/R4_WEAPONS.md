# R4: Weapons and HUD

*Started 22 Dec 2026 · Milestone M3 · Unattended · Status: Building*

## Goal

Pick up the core four guns on the rig's range and shoot: each with its own look on screen, fire, reload, switching, precision aim, spread, bullet holes, noise and sound; with ammo, crosshair and the health and armour dials on screen.

**Stop when this is done. No guards.** Gavin play-tests movement and guns first (KICKOFF Stage C).

## Settled questions

Unattended, so each is a default Gavin can overrule.

| Question | Answer | By |
|---|---|---|
| What do you shoot at before there are guards? | Boards and the posed figures. A figure takes zone damage, shows a red mark, loses its hat if the hat is hit, and drops to a "down" pose at 0 health. Flinches, staggers and everything else a guard does wait for M4. | Claude, default |
| How does the `hud` bay hurt and heal you before there are devices? | Plain wall buttons worked with Use: hurt, heal, armour, ammo. They become devices in M5. | Claude, default |
| Does the player die? | Not yet. Health stops at 0 and a message says so; death and restart come with M4. | Claude, default |
| Lean while aiming, and gamepad auto-aim? | Not in Stage C's list; left in the backlog. Mouse and keyboard first (D-21). | Claude, default |
| Where do the guns' sounds come from? | A synth copied from PolyGunner (as BRIEF §2 says) with a room tail added; every sound rendered once at start-up. | Claude, default |
| Second zoom on the Longacre? | The wheel changes zoom while aiming, and weapon when not. | Claude, default |

## In scope

The weapon state machine and the four definitions; shots as rays against the world and bodies; hit zones on the posed parts; spread; noise and how far it carries through portals; precision aim; health and armour; the gun on screen; tracers, muzzle flash, bullet holes and hit marks; the HUD; the synth and sounds; bays `range` and `hud`; the play-test sheet.

## Out of scope

Guards and their reactions, pickups dropped by guards, knife, shotgun, grenades, charges, penetration, music, lean, auto-aim, menus.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Guns in the sim | `WeaponDefinition` and the four guns; the state machine (raise, ready, fire, reload at the click, lower, switch, remembered trigger press); ammo; spread that grows and settles. Tests for every arrow in ENGINE §5. | |
| P1 | Shots and targets | A shot is a ray from the eye: nearest of wall, prop, door or body part wins. Hit zones are the posed parts. Figures take zone damage, lose hats, go down. Surface kinds for impacts. Tests. | |
| P2 | Aim, vitals, noise | Precision aim with a free crosshair and zoom; health and armour with the after-hit window; buttons; noise events and how loud a sound is through portals and doors. Tests. | |
| P3 | On screen | The gun and hands in view with sway, bob, kick and reload dip, on their own depth range; tracer, flash, bullet holes by surface, red hit marks; the `range` bay. Pictures. | |
| P4 | HUD | A low-res HUD canvas at full frame rate: ammo, crosshair, dials that appear when hit, messages, hit direction. It draws from plain state; `--hud-demo` feeds it made-up state. The `hud` bay. Pictures. | |
| P5 | Sound | The synth, the sounds (four guns, reload, dry fire, impacts by surface, doors, hurt), played with volume and pan by position and muffled through shut doors. Tests on the rendered sound. | |
| P6 | Wrap-up | Handover, backlog, decisions; the play-test sheet. | |

### Watch for

- Ammo moves at the reload click, not the start or the end.
- A shot must hit the nearest thing that can be hurt, not the first in a list.
- Mouse look must stay immediate while aiming, when it moves the crosshair instead of the view.
- No audio device in a smoke run must not crash it.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen (and for sound, not heard)
- [ ] HANDOVER, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

**22 Dec 2026, P0 to P2:** everything about guns that lives in the sim.
- `Weapons/WeaponDefinition.cs`: the record, and `Arsenal` with the core four. `Weapons/PlayerWeapons.cs`: one state machine for all of them. Ammo moves at the reload click; an empty gun reloads by itself or clicks dry; a press in the last 0.15 s before the gun is ready is remembered; switching waits for the gun to lower; each gun keeps its own magazine. Holster puts the gun away and brings the same one back.
- `Bodies/HitZones.cs`: a ray against each bone's block, placed by the same pose that draws it. Head ×4, torso ×1, limbs ×0.5, hat: comes off.
- `Actors/Figures.cs`: the posed figures as targets. Zone damage, up to 8 red marks fixed to the part struck, a hat that flies off and lands, and a "down" pose at 0 health.
- `World/Surfaces.cs`: concrete, metal, wood, glass or flesh from the texture's name, for marks and sounds.
- `Player/PlayerAim.cs`: hold Aim to zoom and slow down; look moves a crosshair freely over the middle 62% of the screen and turns the view only when pushed past that; shots go through the crosshair. The wheel changes zoom on the Longacre while aiming.
- `Player/PlayerVitals.cs`: armour soaks first; hits within 0.5 s of the last do half.
- `World/SoundPaths.cs`: how well a sound is heard, by the least-lossy route through portals; a shut door costs 16 m and marks it muffled. Tested with the brief's case: a rifle next door is heard through a shut door, a silenced pistol isn't.
- `GameSim`: traces each shot (nearest of wall, prop, door, body part), reports `ShotFired`, `BulletHit` and the flash, and a bullet on a lamp's fitting now breaks it. Wall buttons (hurt, heal, armour, ammo) work with Use. Spread uses the sim's own seeded `SimRandom`, so a burst is the same every run.
- `PlayerCommand` gained `SelectWeapon` (number keys).
- **Found by test:** the first shot of a burst was reported 10% louder than the gun's stated noise, because it counted itself. A held Kolt-Varga never opened up, because spread settled as fast as it grew; it now gains 9° a second and loses 4.
- 350 tests pass.

**22 Dec 2026, P3:** guns on screen, and the `range` bay.
- `Levels/HalcyonRig.Range.cs`: a 34 m hall south of the lamp store, reached from the bright room. Firing line at the east end; a board and a guard at 3, 8, 15 and 30 m; panels of concrete, steel, wood and glass by the line; four buttons on the wall behind it. Pads `bay.range`, `bay.hud`, and two for pictures (`bay.marks`, `bay.target`).
- 14 more textures from the tool (53 now): gun steel, black and wood; muzzle flash; a bullet mark for each surface; the body hit mark; a target board; four buttons.
- `Game/Art/GunModels.cs`: the four guns built from boxes, with hands and sleeves. `Game/Rendering/WeaponView.cs`: raise and lower, reload dip, kick, sway, bob, move towards the crosshair when aiming, muzzle flash; drawn on a cleared depth buffer with its own field of view. Every number is in `WeaponViewTuning`.
- `EffectsView`: bullet marks in fixed pools of 32 for each surface, lit like the surface, and tracers. `FigureView` now draws from the sim's figures: the fall, loose hats, red marks fixed to the part struck.
- `GamePresenter` gathers the views and turns sim events into marks, tracers, flashes and kick; `GameHost` shrank to the loop. Engine gained `DynamicMesh` and `MeshBuilder.TransformFrom`.
- Number keys pick a gun. Launch arguments `--weapon n` and `--hold fire,aim` set up pictures.
- **Pictures looked at:** the range with the pistol up; the rifle; the rifle aimed (zoomed); the sniper rifle; the silenced pistol; the buttons; a burst into the steel panel (marks, wall lit by the flash); a burst at the 3 m guard: down on the floor with his cap in the air.
- **Not seen:** the muzzle-flash star and a tracer (too brief to catch in a still), the reload dip, sway and bob. The marks on a tapered limb sit on the bone's block, a centimetre or two off the drawn surface.
- 411 tests pass.

**22 Dec 2026, P4:** the HUD, and the `hud` bay.
- Engine `HudCanvas`: the HUD's own low-res picture, redrawn every frame and scaled up over the scene. `RetroTarget.Stamp` puts it onto a saved screenshot.
- Game `Hud/HudState.cs`: plain state, and `HudDirector`, which works it out from the sim and its events and keeps HUD-only timing (dials stay 2 s after a hit then fade; a message lasts 3 s; the magazine number counts back up at 30 a second after the reload click). `Hud/HudRenderer.cs` draws from the state alone: ammo at lower right with a round beside it, a crosshair only while aiming (its gap opens with spread), dials, one message line, a red flash on the edge a hit came from, and a scope mask.
- `--hud-demo` draws the HUD from made-up state with everything showing. The crosshair is worked out every frame from look the sim hasn't taken in yet, so it follows the mouse at once.
- **Pictures looked at:** the demo at 426×240 and 320×240; normal play with only the ammo count and the gun's name; aiming the pistol with the crosshair on the 3 m guard's face; the Longacre's scope.
- 429 tests pass.

**22 Dec 2026, P5:** sound. **Nothing here has been heard**: it is measured by tests only.
- Engine `Audio/Synth.cs` and `SfxPreset.cs`, copied from PolyGunner as the brief says, plus a room tail (four damped echoes that die away over a set time), a muffled copy of any sound for hearing it through a door, and a WAV writer. `Audio/SoundPlayer.cs` plays through MonoGame and stays silent, without failing, on a machine with no sound device.
- Game `Audio/Sounds.cs`: 20 recipes. Four guns (click, body, tail), dry fire, reload out and click, weapon switch, an impact for each surface, door move and stop, button, hurt, lamp break, landing, body fall. `Audio/SoundDirector.cs` plays the player's own gun straight and places everything else: volume by the route sound takes through the rooms (`SoundPaths`), pan by where it seems to come from, muffled through a shut door.
- `--dump-sounds [folder]` writes every sound, clear and muffled, as WAV files without opening a window. Done once into `artifacts/sounds`.
- A smoke run builds and plays every sound at zero volume, so the whole sound path is exercised without a noise; it ran clean.
- **Found by test:** the first recipes didn't match their own descriptions. Measured by zero crossings in the first 50 ms, the rifle was duller than the pocket pistol and the silenced pistol only 30% duller than the unsilenced. Retuned until the order is right: rifle brightest, then pistol, silenced, sniper deepest.
- 458 tests pass.

## Feedback

**22 Dec 2026, while P4 was being built.** Gavin, on seeing the first dials: "the hud health/armor should be a continuous arc with slices through it vs rotated pieces in shape, more like ge64".

- **Design change, done at once (D-74).** The first dials were ten separate tilted blocks along a curve. Each is now one continuous curved band with thin slices cut through it, making ten segments that drain from the top; a darker rim gives the band an edge. The arrangement is the classic one; the colours (amber health turning red when low, blue armour) and the drawing are ours.
- Looked at in the demo picture at both picture sizes. A test checks it is one band several pixels thick, that neighbouring segments never touch, and that segment 0 is at the bottom.

## Play-test sheet

## Result
