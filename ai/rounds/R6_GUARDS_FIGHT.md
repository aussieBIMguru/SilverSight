# R6: Guards that fight

*Planned 22 Dec 2026 with Gavin · Milestone M4, part 2 of 2 · Unattended · Status: Building (started 22 Dec 2026)*

Started straight after R5 was built, **before Gavin had played it**, on his instruction: "start R5 and go straight on to R6 when it's closed" (D-91). So everything here stands on guards nobody has yet seen move. Where R5's play-test later changes something R6 leans on, R6 follows.

**Checked against what R5 made** (22 Dec 2026), and corrected where they differ:
- "Spotted" in R5 means he follows to 5 m and holds his aim (`Guards.Alert.cs`, `ThinkSpotted`). R6 replaces that with the fight; the old behaviour stays behind `GuardTuning.Shoots = false`, which R5's own tests use.
- Surrender, the dropped gun, fetching it and running for the alarm exist. New here is only the gamble when you look away.
- The alarm exists as a flag, a bell and beacons, raised by a guard at a button and shut off by the player. New here: the waves, and breaking a button.
- R5 has no notion of difficulty beyond one number (`DifficultyTimeScale`). The settings are new here.
- A guard's gun is in his hand but has no muzzle or magazine in the sim yet.
- Lean is bound (Q and E) and does nothing.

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

**22 Dec 2026, P0 to P2, with the sim side of P3 and P4:** guards shoot, you can die, and they move about in a fight.
- `Core/Difficulty.cs`: Agent, Secret Agent, Covert Agent from CAMPAIGN's table, laid over `GuardTuning` (`GuardTuning.For`). `--difficulty agent|secret|covert`.
- `Actors/Guards.Fight.cs`: a guard who has spotted you and holds a gun fights. After his reaction time he fires bursts of 2 to 4 (an officer, single shots) with 0.6 to 1.4 s between, reloads when empty, and loses you after 4 s out of sight. **The dice choose, then a real shot is fired** from his muzzle: at the part of you he can see, or 0.45 to 1.1 m to one side. The first shot after spotting you always misses.
- `GameSim.Fight.cs`: each of those shots is traced like any other. The nearest of wall, prop, door, another guard or you stops it. A crate saves you; a stray breaks a lamp or an alarm button; a friend who is hit reacts, can die of it, and says so.
- **Turns:** three may fire at once; the turn passes on after each burst. A friend in the half-metre lane to you means no burst.
- **Moves:** every 1 to 2 s he picks stand, kneel, sidestep, roll or advance to 6 m, weighted by distance, less likely to repeat, never two rolls running, never a step or roll with no floor to take it.
- **Dying:** at no health you are down: nothing you press does anything, guards stop firing and go back to their posts, the view drops and tips, the picture fades, and any key starts the bay again after half a second.
- **Lean:** Q and E while aiming move the eye out up to 0.5 m, less if a wall is nearer. Guards' rays go to where your head really is, so only what is round the corner is seen and shot.
- **Corrected against the plan:** "strafing × 0.75" is applied whenever you are moving but not running; the sim can't tell a strafe from a walk towards him, and a walk towards a rifle shouldn't be safer than a walk across it.
- Tests (`GuardFightTests`, 22): the curve; hit rates at 3, 8, 15 and 28 m over three minutes each, within 6 points of the table, and every called hit a real wound; reaction time then a first miss, on twelve seeds; bursts and gaps; the reload; damage by difficulty; death; three at once and the turn going round all five; a friend in the lane; stepping out to get a shot; a stray on a friend; a crate; hit mid-burst; all five moves; difficulty's reaction, health and notice time.
- **Found by test:** he could roll twice running: the rule looked at the move before last.
- R5's tests of noticing and deciding run with `Shoots = false`, which is R5's guard.
- **Not seen or heard:** any of it.
- 622 tests pass.

## Feedback

## Play-test sheet

Start with one question: **did you want another go?** Then: did deaths feel like your fault; were three shooters too many or too few; is Agent easy enough for a friend who rarely plays; which guard move looks silly.

## Result
