# R4: Weapons and HUD

*Started 22 Dec 2026 · Milestone M3 · Unattended · Status: Closed 22 Dec 2026*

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
| P0 | Guns in the sim | `WeaponDefinition` and the four guns; the state machine (raise, ready, fire, reload at the click, lower, switch, remembered trigger press); ammo; spread that grows and settles. Tests for every arrow in ENGINE §5. | Done; feel not played |
| P1 | Shots and targets | A shot is a ray from the eye: nearest of wall, prop, door or body part wins. Hit zones are the posed parts. Figures take zone damage, lose hats, go down. Surface kinds for impacts. Tests. | Done |
| P2 | Aim, vitals, noise | Precision aim with a free crosshair and zoom; health and armour with the after-hit window; buttons; noise events and how loud a sound is through portals and doors. Tests. | Done; feel not played |
| P3 | On screen | The gun and hands in view with sway, bob, kick and reload dip, on their own depth range; tracer, flash, bullet holes by surface, red hit marks; the `range` bay. Pictures. | Done; motion not seen |
| P4 | HUD | A low-res HUD canvas at full frame rate: ammo, crosshair, dials that appear when hit, messages, hit direction. It draws from plain state; `--hud-demo` feeds it made-up state. The `hud` bay. Pictures. | Done; dials redrawn on Gavin's note |
| P5 | Sound | The synth, the sounds (four guns, reload, dry fire, impacts by surface, doors, hurt), played with volume and pan by position and muffled through shut doors. Tests on the rendered sound. | Done; **not heard** |
| P6 | Wrap-up | Handover, backlog, decisions; the play-test sheet. | Done |

### Watch for

- Ammo moves at the reload click, not the start or the end.
- A shot must hit the nearest thing that can be hurt, not the first in a list.
- Mouse look must stay immediate while aiming, when it moves the crosshair instead of the view.
- No audio device in a smoke run must not crash it.

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (458 when built; 491 at close)
- [x] Seen on screen, or listed in the handover as not seen (and for sound, not heard)
- [x] HANDOVER, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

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

**22 Dec 2026, P6:** wrap-up. Eleven smoke runs across bays, guns and held buttons (fire, aim, use, reload, holster, 4:3) all exited clean; looked at the heal button raising the dials, and a burst with the muzzle flash caught. ENGINE is 0.7. D-75 to D-80 logged. Backlog brought up to date. Swept for leftover markers and third-party names in code: none. The play-test sheet is below.

## Feedback

**22 Dec 2026, while P4 was being built.** Gavin, on seeing the first dials: "the hud health/armor should be a continuous arc with slices through it vs rotated pieces in shape, more like ge64".

- **Design change, done at once (D-74).** The first dials were ten separate tilted blocks along a curve. Each is now one continuous curved band with thin slices cut through it, making ten segments that drain from the top; a darker rim gives the band an edge. The arrangement is the classic one; the colours (amber health turning red when low, blue armour) and the drawing are ours.
- Looked at in the demo picture at both picture sizes. A test checks it is one band several pixels thick, that neighbouring segments never touch, and that segment 0 is at the bottom.

**22 Dec 2026, Gavin's play-test of R4.** His words, then what was done.

| # | Gavin said | Kind | What happened |
|---|---|---|---|
| 1 | "guns felt great" | None | Kept: rates, spread, reload, the gun on screen. |
| 2 | "except for sniper when zoomed, it feels locked to a grid when moving the mouse down the sights" | Bug | Found and fixed, below. |
| 3 | "the guns are a bit too pew pew, maybe need a bit more oomph" | Tuning (sound) | Gun recipes rebuilt, below. **Still not heard by Claude**: judge again. |
| 4 | "can we also have a melee attack for all weapons, its also the default knock out option as well when you hold up a guard if its not already in there (you can shoot a guard as well in that case, but ideally people take pacifist route)" | Design change | The strike and the knock-out are built now. Holding a guard up needs guards, so that half is written into the brief and waits for M4. |

**2, the scope (D-82).** Cause, found before changing anything: look was not slowed with the zoom. One count of the mouse turns the view 0.0022 radians; at the Longacre's 20° zoom a low-res pixel is 0.00145 radians and at 9° it is 0.00065, so each count moved the picture 1.5 or 3.4 pixels: a grid. On top of that, the scope was feeding look into the free crosshair it doesn't show, so the view only began to turn once that hidden crosshair reached the edge of its area.
- Look is now scaled by how much less the zoomed view takes in (`PlayerAim.LookScale`: 0.30 at 20°, 0.14 at 9°), for every gun while aiming, mouse and stick alike. One count is now under half a pixel at both zooms.
- A scoped gun has no free crosshair: all look turns the view. The view's between-step prediction uses the same function (`PlayerAim.ApplyLook`), so sim and picture agree.
- New test `ThroughTheScope_LookTurnsTheViewItself_Smoothly_NotInJumps`, at both zooms: the first count turns the view, none goes into a hidden crosshair, and it moves less than one pixel. Written with the fix rather than seen to fail first; the numbers above are the old behaviour worked out by hand.
- **Side effect to judge:** aiming the other three guns is also a little slower now (about 0.75× at their zoom), which should make the crosshair steadier. If it feels sluggish, that is `LookScale`.

**3, the sound (D-83).** A new test showed what "pew" was: every unsilenced gun had a tone that fell two octaves in a twentieth of a second (sweeps of 0.25 to 0.3), which is the sound of a zap. The low end was already there by measure, so the fix is the shape, not just more bass.
- Each thump now starts low and barely falls: Wren 210 Hz falling to 63 → 98 falling to 59; Kolt-Varga 160 → 82; Longacre 120 → 62. Each gun gained a layer of low filtered noise (the boom). The rifle lost its square-wave ring. All three are driven harder into the soft clip (volume 0.95–1.0 → 1.6–1.7) and have longer, louder tails (Wren 0.35 s → 0.5; rifle 0.3 → 0.4; Longacre 0.9 → 1.2). The silenced pistol got a lower thud and stays dry.
- Tests: no pitched layer of a gun may fall more than an octave; a share of each shot must be low end; the four still keep their order of brightness.
- If they still lack weight after a listen, say so rather than stacking tweaks: the next step would be a different kind of body (two detuned low tones, or a shaped noise burst), not more of the same.

**4, the strike (D-81).**
- **F**, the middle mouse button, or a click of the right stick. Any gun is swung as a club: 0.5 s, landing at 0.16 s, no ammunition, no gunshot noise. The gun can't fire during it.
- Someone on their feet within 1.5 m and about 40° of straight ahead, with nothing between, is **knocked out**: down for good, alive, health untouched. A knocked-out figure can still be shot. A strike at a wall thumps it; at nothing, it swishes.
- On screen the gun thrusts forward and tips up so the butt leads. Two new sounds (22 now).
- For now every figure counts as unaware, so every blow knocks out. Written into BRIEF §6 and §8 for M4: a blow knocks out a guard who is unaware or has surrendered, and only hurts one who is fighting; holding a guard up and knocking him out is the default, quiet way; shooting him is allowed.
- **Not seen:** the swing in motion. Ten tests cover it.

481 tests pass.

**22 Dec 2026, Gavin's second listen.** "ok guns sound ok, pistol a bit weak when unsilenced. ideally the knockout is a meatier thwack/wack noise, got some volume to it"

| # | Gavin said | Kind | What happened |
|---|---|---|---|
| 1 | "guns sound ok" | None | The rebuilt rifle, sniper and silenced pistol are kept as they are (D-83 stands). |
| 2 | "pistol a bit weak when unsilenced" | Tuning | Wren 9: overall drive 1.6 → 2.2; a new mid-range layer (noise filtered at 1,000 Hz), which is what reads as loud on small speakers; body, thump and boom each a little longer (decay 0.05/0.08/0.08 s → 0.06/0.09/0.09); tail 0.5 s at 0.5 → 0.55 s at 0.55. A test now holds it to at least 90% of the rifle's loudness over the first tenth of a second, and well over twice the silenced pistol's. |
| 3 | "ideally the knockout is a meatier thwack/wack noise, got some volume to it" | Tuning | A new sound, `melee_whack`, for a strike that lands on a person: a sharp slap, a thick mid-range smack, a low thump and a short room tail, driven hard (2.2) and played at full volume. The old dull knock stays for a strike on a wall or crate, at 70%. A test holds the whack to at least 1.5 times the wall knock and the bullet-in-body sound, more than half of it below about 900 Hz, and at least three-quarters as loud as the pistol. |

23 sounds now. **Still unheard by Claude.** 484 tests pass.

**22 Dec 2026, Gavin:** "bug. shooting doors shows no b holes, then open door and floating b holes"

- **Kind:** bug.
- **Cause:** the sim strikes a door at the doorway's middle plane. The mark was drawn there, in the world, which is inside the 8 cm leaf, so it was hidden. It also wasn't fixed to the door, so once the leaf moved away the mark was left hanging in the opening.
- **Fix:** a bullet strike now says which door it hit (`SimEvent.Door`). A mark on a door belongs to that door's view: it is kept in the leaf's own space, on the face that was shot and just proud of it, and drawn with the leaf's matrix, so it slides, lifts or swings with it. Up to 16 a door; the oldest is replaced. A shot past the edge of a part-open leaf leaves no mark on it.
- **Tests:** `DoorMarkTests` (7), written before the fix and failing without it: the strike names the door; the mark sits outside the leaf on the shot side; it travels with all three kinds of door; none through the gap.
- **Seen on screen:** new pad `--bay door`. Three holes on the shut blast door; with the door sliding open they ride across with it and nothing is left in the opening.
- **Not done:** marks on a door are not lit by lamps the way wall marks are; they take the door's own light. Fine at this size.

491 tests pass.

## Play-test sheet

### Opening each bay

From the repo folder, in PowerShell. `.\dev.ps1 run` starts in the corridor; for a bay:

| Bay | Command | What is there |
|---|---|---|
| `range` | `dotnet run --project src/SilverSight -- --bay range` | The firing line, facing down the lane. A board and a guard at 3, 8, 15 and 30 m. Panels of concrete, steel, wood and glass on the wall to your right. |
| `hud` | `dotnet run --project src/SilverSight -- --bay hud` | The same spot, facing the wall behind the line: buttons for hurt (red), heal (green), armour (blue), ammunition (amber). Walk up and press E. |
| `move` | `... -- --bay move` | The drill hall: boxes, ramp, steps, ladder, vent, tight corners. |
| `deck` | `... -- --bay deck` | The open deck and helipad. |
| `light` | `... -- --bay light` | The lamp store. Now you can shoot the lamps out. |

Add `--hud-demo` to see every part of the HUD at once. `dotnet run --project src/SilverSight -- --dump-sounds artifacts/sounds` writes every sound as a WAV file to play in anything.

### Controls

Mouse look · WASD · Shift walk · Ctrl crouch · Space jump · E use · **left mouse fire · right mouse hold to aim · R reload · wheel or 1 to 4 change gun · H holster · F or middle mouse strike**. While aiming with the Longacre the wheel changes zoom. F10 breaks the nearest lamp, F8 is the free camera, Esc quits.

### The ten things most worth judging

Every number is a first guess. Change it, run again, say what's wrong.

| # | Judge | Should feel like | Setting | Where |
|---|---|---|---|---|
| 1 | **Each gun's rate and weight.** Tap the Wren, hold the Kolt-Varga, work the Longacre. | Pistol snappy, rifle a hose, sniper deliberate | `ShotsPerSecond`, `Damage`, `MagazineSize` | `Sim/Weapons/WeaponDefinition.cs` (`Arsenal`) |
| 2 | **Spread.** Empty the rifle at the 15 m board standing still, then walking, then aimed. | First shots true; a held trigger walks off the board; aiming pulls it back | `BaseSpreadDegrees`, `SpreadPerShotDegrees`, `MaxBloomDegrees`, `SpreadRecoveryPerSecond`, `MoveSpreadDegrees`, `AimSpreadScale` | same |
| 3 | **Reload.** Fire a few, press R, watch the number. Switch away mid-reload. | The dip, a click, the count running back up; nothing lost by reloading early | `ReloadSeconds`, `ReloadClickSeconds`; the dip: `ReloadDipShare`, `LoweredDrop` | `Arsenal`; `Game/Rendering/WeaponView.cs` (`WeaponViewTuning`) |
| 4 | **The gun on screen.** Where it sits, how it kicks, sways when you turn, bobs when you run. | Present but not in the way; a kick you feel; no seasickness | `Rest` per gun; `KickBack`, `KickRise`, `KickRecovery`, `CameraKick`, `Sway`, `Bob`, `FieldOfViewDegrees` | `Game/Art/GunModels.cs`; `WeaponViewTuning` |
| 5 | **Precision aim.** Hold right mouse, move the crosshair about, push it to the edge. Try the scope and its second zoom. | The crosshair floats freely, the view follows when pushed; steady enough for a head at 30 m | `FreeArea`, `ZoomSeconds`, `MoveScale`; zoom per gun: `AimFieldOfViewDegrees`, `SecondAimFieldOfViewDegrees` | `Sim/Player/PlayerAim.cs` (`AimTuning`); `Arsenal` |
| 6 | **Hitting people.** Body shots, a head shot, a leg; shoot a cap off; shoot a man who is down. | Four to the body or one to the head with a pistol; the cap flies; marks where you hit | Zone multipliers; `FullHealth`; `HatKnockSpeed`; mark size | `Sim/Bodies/HitZones.cs`; `Sim/Actors/Figures.cs`; `Game/Rendering/FigureView.cs` |
| 7 | **Bullet marks and flash.** Shoot each panel by the line, and a lamp. Fire in the dark room of the `light` bay. | A different mark and sound on each surface; the flash lights the room for a blink | `MarkHalfSize`, `MarksPerSurface`; `FlashRadius` per gun; `FlashSeconds` | `Game/Rendering/EffectsView.cs`; `Arsenal`; `Game/Rendering/DynamicLights.cs` |
| 8 | **The dials and the rest of the HUD.** Press hurt a few times, then armour, then hurt again. | Dials sweep in, armour drains first, they fade after two seconds; the red edge shows where it came from | `DialSeconds`, `DialFadeSeconds`, `HitFlashSeconds`, `MessageSeconds`; dial shape: `DialRadiusX`, `DialArcDegrees`, `DialThicknessPixels`, `DialSliceShare`; colours | `Game/Hud/HudState.cs` (`HudDirector`); `Game/Hud/HudRenderer.cs` |
| 9 | **How the guns sound.** Each in turn, eyes shut. A burst. The silenced pistol. | Four guns you can tell apart; the rifle doesn't smear; the silenced one is a dry thup | The recipe for each: click, body, thump, `TailSeconds`, `TailAmount`, `Volume` | `Game/Audio/Sounds.cs` |
| 10 | **Sound in the place.** Shoot a far wall, then a near one to your left. Shut a door on a noise. | Impacts come from where they land; a shut door dulls and quietens | `ImpactMetres`, `DoorMetres`, `WidestPan`; `PortalLossMetres`, `ShutDoorLossMetres`; muffle cutoff | `Game/Audio/SoundDirector.cs`; `Sim/World/SoundPaths.cs`; `Engine/Audio/Synth.cs` (`Muffle`) |

Also worth a glance: movement while aiming (40% speed), and whether the red hit marks are the right size.

Added after the first play-test:

| # | Judge | Should feel like | Setting | Where |
|---|---|---|---|---|
| 11 | **The strike.** Walk up behind the 3 m guard and press F. Try it from too far, and against a wall. | A quick, solid blow; he drops; you have to be close | `StrikeSeconds`, `StrikeLandsSeconds`; `MeleeReach`, `MeleeConeCosine`; the swing: `StrikeThrust`, `StrikeTip` | `Sim/Weapons/PlayerWeapons.cs`; `Sim/GameSim.cs`; `WeaponViewTuning` |
| 12 | **The scope again, and aiming the others.** | The scoped view glides; the crosshair on the other guns is steady, not sluggish | `LookScale` (how much zoom slows look) | `Sim/Player/PlayerAim.cs` |

### What Claude could not check

- **Sound: nothing has been heard.** Tests measure it; a smoke run plays it at zero volume without error.
- **Anything in motion or that needs a key press:** firing by hand, the reload dip, sway and bob, a tracer, the dials sweeping, the crosshair following the mouse, mouse sensitivity while zoomed. Seen only as stills set up from the command line.

## Result

**Closed 22 Dec 2026 on Gavin's word ("wrap up R4"), after three rounds of his feedback the same day.** 491 tests, 0 warnings, smoke run green.

The core four guns work end to end: on screen, fire, reload at the click, switching, holster, precision aim with a free crosshair and scope, spread, zone damage on posed figures, hats shot off, bullet marks by surface (on doors too, moving with the leaf), tracers, muzzle flash that lights the room, noise that carries through portals, and 23 synthesised sounds placed by position. Every gun can strike, and a strike knocks a figure out alive. The HUD shows ammo, crosshair, the two dials as continuous sliced arcs, messages, hit direction and the scope. Bays `range` and `hud` are on the rig, and a pad at the blast door (`--bay door`).

**What Gavin said:** guns "felt great"; rebuilt gun sounds "ok". Fixed from his notes: the scope's grid feel, "pew pew" guns, the weak unsilenced pistol, the knock-out's sound, bullet holes on doors.

**Not yet tried by Gavin** (none of it blocks R5): the scope after its fix and the slightly slower aim on the other guns; the strike by hand; the louder Wren 9 and the knock-out's whack; holes on a door.

Not built, by design or left for later (all in the backlog): lean, auto-aim, glass that breaks, penetration, pickups, real recoil, footsteps and ambient sound, music. Guards are R5 and R6.
