# R9: The rest of the arsenal

*Outlined 22 Dec 2026 · Started 23 Dec 2026 · Milestone M5, part 3 of 3 · Unattended · Status: Closed 23 Dec 2026 (played; fixes done; "ok for now"; see `SIGNOFF_R5_R9.md`)*

Checked against the code at the start. What was already there: guns dropped by guards lie where they fall and give a magazine (R6); R8's `Blast` is the explosion grenades need; the detonator for remote charges is the Gadget button (R8), so "remote charges in your hands" is done and not repeated here.

## Goal

Knife, shotgun, grenades and remote charges in your hands, guns picked up off the floor, and a gamepad that feels as good as the mouse.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which weapons? | Knife with a silent takedown, the Harrow 12 shotgun, grenades, remote charges. Machine pistol stays in the backlog. | Gavin (D-26) |
| Do guards throw grenades? | Rarely, with a shout first, mostly to move you out of a corner | Gavin |
| How much can you carry? | Everything you find | Gavin |
| Auto-aim? | On for gamepad, off for mouse, adjustable | Gavin |

## In scope

The four weapons above; pickups and ammo from guards; guards' grenades; shooting through glass and thin doors; auto-aim and the gamepad's context rules; bindings saved as JSON; footsteps and room sound.

## Out of scope

Rebinding screens (M9), dual weapons, the bosses' weapons.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Knife and shotgun | Silent kill from behind, a slash in front, thrown and picked up again. Shotgun with pellets, a pump, and R5's thrown-back reaction. | Done |
| P1 | Grenades | A cooked throw in an arc, bounces, R8's explosion. Guards shout and scatter. Guards throw them rarely. | Done |
| P2 | Pickups and penetration | Guns lie where they fall; the same gun gives ammo. Bullets pass through glass and thin doors, weaker. | Done (a gun you don't carry is taken up as a new one) |
| P3 | Gamepad | Auto-aim, stick curves, context rules, vibration. The bot passes a run using gamepad-style input. Bindings load and save. | Done; **no pad was ever plugged in** |
| P4 | Sound pass | Footsteps by surface, hum, wind and sea as loops, and each room's own echo. | Done; unheard |
| P5 | Wrap-up | Bays `range` and `hud` updated, pictures, documents, play-test sheet. | Done: every bay starts with everything (D-115) |

## Watch for

- **The strike stays the natural quiet choice.** The knife kills, so it must not be simply better.
- More guns than number keys: check that switching still feels quick.
- Gavin must try the gamepad himself. Tests can't feel a stick.

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (770)
- [x] Seen on screen, or listed in the handover as not seen or heard
- [x] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

## Progress log

- **23 Dec, P0 to P2 (sim).** `WeaponKind` (gun, knife, grenade), pellets, `Arsenal.Harrow12`, `.Knife`, `.Grenade`, `.Everything`. `PlayerWeapons`: cooking, throwing, slots that run out are passed over, `Give`. `GameSim.Weapons` (shots moved here: pellets gathered into one reaction, rounds through glass at 0.75 and wooden doors at 0.5, auto-aim), `GameSim.Thrown` (flight, bounce, knife sticks and is picked up, grenade uses R8's blast). `Guards.Arsenal`: knifed, run from a grenade, shout then lob one. 18 tests in `ArsenalTests`; 746 in all.
- **23 Dec, P3 to P5.** View: models for the three new weapons, the hand drawn back while a grenade cooks, thrown things in the world with a spark that quickens with the fuse, a count-only ammo readout. Sound: shotgun, knife cut, pin, clink, three footsteps, three loops (`LoopSynth`, looping voices in `SoundPlayer`), echo and other people's footsteps (`SoundDirector.Rooms`). Gamepad: `UsingPad`, stick lean, Use that reloads, `Rumble`, `bindings.json`. `GamepadTests`, `RoomSoundTests`. Every bay starts with everything.

## Feedback

## Play-test sheet

Launch any bay; you now carry seven things on keys 1 to 7 (5 shotgun, 6 knife, 7 grenades). `--bay range` for the weapons, `--bay ambush` for guards who throw back, `--bay guards --guards 3` for the knife.

| Try | Judge |
|---|---|
| Shotgun (5) at a target across the room, then down the range. | Is it the biggest bang? Does the pump rhythm feel right (0.87 s)? Useless enough at range? Does a man at close range go flying? |
| Knife (6): creep up behind a guard, left click. Then try it on one who has seen you. | Is the silent kill satisfying without making the strike (F) pointless? Is 1.25 m too fussy? |
| Knife: hold right mouse, left click to throw. Fetch it. | Does it fly where the crosshair says? Is fetching it a chore or a nice bit of tension? |
| Grenade (7): tap to throw; hold to cook; bounce one round a corner. | Is 3.5 s right? Can you read the fuse from the blinking spark? Does the arc make sense? |
| Throw one among guards. | Do they shout and scatter believably, or look silly? |
| `--bay ambush`: break line of sight behind a crate and wait. | Does a guard's "Grenade out!" and lob move you? Too often, too rare, fair warning (0.9 s)? Try `--difficulty agent`: none should come. |
| Shoot through the wing's glass, and through the wooden mess-hall door by the start. | Does a bullet through a door feel right or cheap? |
| Kill a guard, walk over his rifle. | Message and ammo. |
| **Plug in a gamepad.** Play the range, then the ambush. | Stick speed and curve; does auto-aim feel like help or like cheating (`--auto-aim 0.5` to halve it); X reloading when nothing is near; left stick leaning while aiming; the shake on a shot, a hit, a blast. Could you play a whole mission on it? |
| Edit `bindings.json` beside the exe (it is written on first run). | Does a change take? |
| Walk and run on the deck, the tiled block, the steel plant rooms. Stand on deck; stand by the wing's generator. | Footsteps: can you tell floors apart? Too loud? Wind and sea: there, not annoying? The hum? |
| Fire the pistol in the drill hall, in a small room, on deck. Then the silenced one. | Can you hear the room? Is the echo a room or a stutter? |
| Stand still near a patrolling guard round a corner. | Can you hear him coming? |
| All seven: | **Which do you never use, and why?** Is wheel-switching through seven too slow? |

## Result

Built unattended. 770 tests. Seen as stills: each new weapon in hand, the grenade drawn back, the count-only readout. **Not seen:** anything thrown in flight, a bounce, guards scattering, a guard's throw, the pump. **Not heard:** every new sound, the echoes, the loops. **Never tried:** a real gamepad: nothing in this round has been felt through a stick, and vibration has never reached a motor.
