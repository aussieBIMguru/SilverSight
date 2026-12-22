# R6: Guards that fight

*Planned 22 Dec 2026 with Gavin · Milestone M4, part 2 of 2 · Unattended · Status: Planned*

**Don't start until R5 is closed and Gavin has played it.** Check this file against what R5 made, and correct it where they differ.

## Goal

A real firefight on the rig against three to five guards, which you can lose. **This is the "is it fun?" round.** If it isn't, we fix it here before building anything on top.

## Settled questions

| Question | Answer | By |
|---|---|---|
| How big is a normal fight? | 3 to 5 guards, three at most firing at once | Gavin |
| How clever? | Classic with better senses: stand, kneel, sidestep, roll, advance. No cover, no flanking. | Gavin |
| Surrender? | Built in R5. New here: turn your back too long and some reach for the gun. Wounded guards don't give up. | Gavin |
| Can they hurt each other? | They hold fire when a friend is in the way, but accidents happen, and count | Gavin |
| Grenades? | Rarely, with a shout first. **Not in this round:** added when the player's grenades are. | Gavin |
| Alarm? | Limited waves, and it can be shut off | Gavin |
| Failing? | Restart (the bay, for now) | Gavin |

## In scope

Guards shooting; fighting moves; crossfire; the officer; prisoners who go for the gun; alarm waves; player damage and death; leaning; the ambush half of the `guards` bay; difficulty settings; a bot that fights.

## Out of scope

Grenades, sniper and heavy guards, cameras, hostages, disguise, gamepad auto-aim (backlog), music.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Guards shoot | Aiming, bursts, reloads and misses as below, with the same guns and shot code as the player. Tests on hit rates at each distance. | |
| P1 | You can die | Damage, armour, the after-hit window, dials and hit direction from real shots; death, fade, restart. Tests. | |
| P2 | Fighting moves | Turns at firing, sidestep, kneel, roll, advance, holding fire for friends. A fight looks busy and readable. Tests; pictures. | |
| P3 | Officer, prisoners, alarm | As below. Tests for every arrow. | |
| P4 | Lean and difficulty | Q and E lean while aiming, and only what's round the corner can be seen or shot. Agent, Secret Agent and Covert Agent settings, with `--difficulty`. | |
| P5 | Is it fair? | The fighting bot at three skills runs each set piece 100 times with different seeds. Tune until it meets the table below. | |
| P6 | Wrap-up | Handover, backlog, decisions, ENGINE and BRIEF; play-test sheet. | |

## Design

First guesses for Secret Agent.

### Shooting

- **Chance to hit, each shot:** 70% at 3 m, 45% at 8 m, 25% at 15 m, 8% at 30 m, on one smooth curve.
- **Your side of it:** running × 0.6, strafing × 0.75, crouched × 0.85, leaning × 0.6. **His:** kneeling × 1.2, moving × 0.5, just hit × 0.4.
- **The dice choose, then a real shot is fired.** A hit is aimed at your body, a miss is aimed near you. Both are ordinary rays, so a crate still saves you, and a miss still breaks a lamp or hits a friend.
- **The first shot after spotting you always misses,** close enough to hear.
- **Bursts** of 2 to 4 for the rifle, single shots for the pistol, with 0.6 to 1.4 s between. They reload, and you can hear it.
- **Damage to you:** rifle 7, pistol 9, before difficulty. You have 100 health and up to 100 armour.

### Moves

Every 1 to 2 seconds a guard picks one, weighted by distance and by what he did last: stand and fire, kneel and fire, sidestep 1 to 2 m, roll (rare, only with room), or advance to about 6 m. He never repeats a roll and never backs into a wall.

- **Turns:** three may fire at once. The rest move or shout. A turn passes on after a burst, so pressure comes in waves you can feel.
- **Friends in the way:** he checks a half-metre lane to you. Blocked means sidestep, not shoot. He judges it when the burst starts, so walking behind a guard mid-burst can get his friend hit.
- **Shot by a friend:** the normal reaction, and "Watch it!"

### The officer

Pistol, better aim, less patience. When he spots you he points and shouts, and up to three guards within earshot come. He runs for the alarm first if he's nearer to it than to you. Drop him early and the others are slower and less accurate for 10 seconds.

### Surrender

- As R5, except when you look away.
- **Look away for 4 seconds or go beyond 10 m,** and 4 in 10 go for the gun; the rest run for the alarm. Never the same guard twice.
- Take his gun, or knock him out, and there's no gamble. That's the reward for doing it properly.
- Shooting a man with his hands up is allowed here. Missions can object later.

### Alarm

Two waves of three, from fixed doors out of your sight, 15 seconds apart, then it stops. Using the button shuts it off and cancels a wave that hasn't arrived. Breaking the button first means nobody can raise it from there.

### Dying

A stagger, the view tips, the dials empty, a slow fade. Any key restarts at once. Never more than 3 seconds from death to trying again.

### Difficulty

Use the table in `CAMPAIGN.md`: reaction, accuracy, damage, guard health and senses.

### Fair, by the numbers

A strike on a guard who is fighting hurts and staggers him, and is a poor way to win. Being cornered with an empty gun should still leave you something to do.

Share of bot wins on the ambush set piece (four soldiers and an officer), starting with one armour vest except on Covert Agent:

| Bot | Agent | Secret Agent | Covert Agent |
|---|---:|---:|---:|
| **Average** | 85% or more | 30 to 50% | Under 5% |
| **Good** | Nearly always | 60 to 80% | 10 to 25% |
| **Near perfect** | Always | 90% or more | 50 to 75% |

The bot finds unfair fights. **It can't tell whether they're fun.** Gavin decides that.

## Watch for

- If a guard can shoot you, you could have seen him. Never let one fire through a gap you couldn't shoot back through.
- Reactions from R5 must still win over fighting. A guard hit mid-burst stops firing.
- Don't let everybody shout at once. One voice at a time within 10 m.
- Muzzle flashes from three rifles in one room pass the limit of 4 live lights. Decide which ones win.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] The bot table is met, or the gap is explained
- [ ] Seen on screen, or listed in the handover as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file

## Progress log

## Feedback

## Play-test sheet

Start with one question: **did you want another go?** Then: did deaths feel like your fault; were three shooters too many or too few; is Agent easy enough for a friend who rarely plays; which guard move looks silly.

## Result
