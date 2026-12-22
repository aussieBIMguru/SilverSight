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

## Feedback

## Play-test sheet

## Result
