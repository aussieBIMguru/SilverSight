# R9: The rest of the arsenal

*Outlined 22 Dec 2026 · Started 23 Dec 2026 · Milestone M5, part 3 of 3 · Unattended · Status: Building*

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
| P0 | Knife and shotgun | Silent kill from behind, a slash in front, thrown and picked up again. Shotgun with pellets, a pump, and R5's thrown-back reaction. | |
| P1 | Grenades | A cooked throw in an arc, bounces, R8's explosion. Guards shout and scatter. Guards throw them rarely. | |
| P2 | Pickups and penetration | Guns lie where they fall; the same gun gives ammo. Bullets pass through glass and thin doors, weaker. | |
| P3 | Gamepad | Auto-aim, stick curves, context rules, vibration. The bot passes a run using gamepad-style input. Bindings load and save. | |
| P4 | Sound pass | Footsteps by surface, hum, wind and sea as loops, and each room's own echo. | |
| P5 | Wrap-up | Bays `range` and `hud` updated, pictures, documents, play-test sheet. | |

## Watch for

- **The strike stays the natural quiet choice.** The knife kills, so it must not be simply better.
- More guns than number keys: check that switching still feels quick.
- Gavin must try the gamepad himself. Tests can't feel a stick.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

- **23 Dec, P0 to P2 (sim).** `WeaponKind` (gun, knife, grenade), pellets, `Arsenal.Harrow12`, `.Knife`, `.Grenade`, `.Everything`. `PlayerWeapons`: cooking, throwing, slots that run out are passed over, `Give`. `GameSim.Weapons` (shots moved here: pellets gathered into one reaction, rounds through glass at 0.75 and wooden doors at 0.5, auto-aim), `GameSim.Thrown` (flight, bounce, knife sticks and is picked up, grenade uses R8's blast). `Guards.Arsenal`: knifed, run from a grenade, shout then lob one. 18 tests in `ArsenalTests`; 746 in all.

## Feedback

## Play-test sheet

Must cover: which gun you never use, and why; does the gamepad feel good enough to play a whole mission with.

## Result
