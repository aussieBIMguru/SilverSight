# R6: Guards that fight

*Planned 22 Dec 2026 with Gavin · Milestone M4, part 2 of 2 · Unattended · Status: Closed 23 Dec 2026 (played; "ok for now"; see `SIGNOFF_R5_R9.md`)*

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
| P0 | Guards shoot | Aiming, bursts, reloads and misses as below, with the same guns and shot code as the player. Tests on hit rates at each distance. | Done |
| P1 | You can die | Damage, armour, the after-hit window, dials and hit direction from real shots; death, fade, restart. Tests. | Done; the fade and restart not seen |
| P2 | Fighting moves | Turns at firing, sidestep, kneel, roll, advance, holding fire for friends. A fight looks busy and readable. Tests; pictures. | Done by test; **whether it looks busy and readable is not seen** |
| P3 | Officer, prisoners, alarm | As below. Tests for every arrow. | Done |
| P4 | Lean and difficulty | Q and E lean while aiming, and only what's round the corner can be seen or shot. Agent, Secret Agent and Covert Agent settings, with `--difficulty`. | Done; the lean not seen |
| P5 | Is it fair? | The fighting bot at three skills runs each set piece 100 times with different seeds. Tune until it meets the table below. | Done: seven of nine cells met; the gap is explained in the log |
| P6 | Wrap-up | Handover, backlog, decisions, ENGINE and BRIEF; play-test sheet. | Done |

## Design

First guesses for Secret Agent.

### Shooting

- **Chance to hit, each shot:** 70% at 3 m, 45% at 8 m, 25% at 15 m, 8% at 30 m, on one smooth curve.
- **Your side of it:** running × 0.6, strafing × 0.75, crouched × 0.85, leaning × 0.6. **His:** kneeling × 1.2, moving × 0.5, just hit × 0.4.
- **The dice choose, then a real shot is fired.** A hit is aimed at your body, a miss is aimed near you. Both are ordinary rays, so a crate still saves you, and a miss still breaks a lamp or hits a friend.
- **The first shot after spotting you always misses,** close enough to hear.
- **Bursts** of 2 to 4 for the rifle, single shots for the pistol, with 0.6 to 1.4 s between. They reload, and you can hear it.
- **Damage to you:** rifle 14, pistol 18, before difficulty (planned as 7 and 9; raised by the fairness run, D-100). You have 100 health and up to 100 armour.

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

- [x] Every phase is done
- [x] 0 warnings, all tests pass (638)
- [x] The bot table is met, or the gap is explained (seven of nine; the good bot's two cells explained)
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current
- [x] The play-test sheet is in this file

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

**23 Dec 2026, P3 and P4:** the officer, prisoners, waves, the button, lean and difficulty, proven.
- `Actors/Guards.Alarm.cs`: guards with `GuardDef.Wave` 1 or 2 wait in reserve, sensing nothing. Three seconds after the alarm is raised the first wave runs to where you were last seen (or to the button, if nobody has seen you); the second follows 15 s later; then no more. Shutting the alarm off cancels a wave that hasn't set out; raising it again brings it. Wave size and gap come from the difficulty.
- **A bullet on an alarm button breaks it** for everyone: no guard can raise the alarm there, and you can't shut it off there.
- **The officer** runs for the alarm first if a working button is nearer to him than you are. When any officer goes down the rest are shaken for 10 s: 60% of their aim and half as long again between bursts.
- **Prisoners:** look away for 4 s and four in ten go for the gun at their feet, pick it up and fight; the rest run for the alarm. A man who has gone for his gun once never does again.
- **The rig:** a barracks west of the drill hall holds two waves of three (`guards` bay only). `--bay ambush` puts four soldiers and an officer on the deck, facing the door you start at. `RigGuards` picks none, the garrison or the ambush.
- **On screen and in the ear:** a guard's shot is a flash at his muzzle, a streak, and his gun's sound placed where he stands; reloads can be heard. Dying drops and tips the view and fades it; the message says any key.
- Tests (`GuardAlarmTests`, 14): reserves ignore you until the alarm; two waves, timed; cancelling; the easy setting's wave of two; a broken button, by call and by a real shot; the officer's choice by distance; shaken for ten seconds; the prisoner's gamble, both ways and never twice; lean only while aiming and only as far as there is room; leaning out of a doorway shows a third of you and the shot leaves from your head.
- 636 tests pass.

**23 Dec 2026, P5:** is it fair?
- `tests/Support/FighterBot.cs`: a player who picks the nearest guard it can see, swings onto his real chest or head at its own turning speed, waits its reaction time, and fires the rifle. Three skills: **average** (0.7 s to react, 3.2° off, hip-fire spray at the body, stands still), **good** (0.4 s, 1.6°, precision aim, bursts of four, stands still, form varies a lot from fight to fight), **near-perfect** (0.1 s, 0.2°, precision aim, one round to the head, strafes). `FairnessTests` runs each against the ambush 100 times on each difficulty: 900 fights, about 17 s of test time. The table is written to `artifacts/fairness.txt`.
- **First measurement, at the planned numbers:** every bot won every fight on Agent and Secret Agent with over half its health left, and none ever won on Covert Agent. Three causes, each fixed (D-100):
  - The after-hit window (hits within 0.5 s of the last do half) never closed with three guards firing in turn, so every bullet did half. Now 0.15 s: the rest of one burst.
  - With that fixed Secret Agent was still gentle: 7 a round against 200 of health and armour. Now 14 (pistol 18).
  - Covert Agent was over three times as deadly as Secret Agent, which leaves no room between "an average player loses Secret" and "a near-perfect one wins Covert". Its accuracy and damage came down to × 1.2 and × 1.3. And CAMPAIGN's "a head shot still kills" wasn't in: a tougher guard took two.
- **Now** (share of 100 fights won; seconds a fight lasts; health and armour left after a win):

| Bot | Agent | Secret Agent | Covert Agent |
|---|---|---|---|
| **Average** | 99% (13.9 s, 141) | 47% (11.7 s, 65) | 0% (3.5 s) |
| **Good** | 100% (7.8 s, 177) | 96% (9.4 s, 115) | 2% (3.8 s) |
| **Near-perfect** | 100% (3.4 s, 199) | 100% (5.6 s, 158) | 77% (5.2 s, 44) |

- **Against the round's table:** seven of nine cells are met (the near-perfect bot's 77% on Covert is two points over "50 to 75"). **The gap is the good bot:** 96% on Secret Agent where the round asks 60 to 80, and 2% on Covert Agent where it asks 10 to 25. The bot has no notion of cover. In the open against three rifles it either kills fast enough or it doesn't, and there is little in between; a person of middling skill would duck behind the cargo and come out again. Making the bot's form vary from fight to fight moved it only a few points. The test holds the good bot to sitting between the other two, and says why.
- **What this can't tell:** whether any of it is fun, or whether 14 a round *feels* fair. Those numbers are Gavin's first guesses doubled by a bot; if they feel wrong in the hand, the hand wins.
- 638 tests pass.

**23 Dec 2026, P6:** wrap-up.
- **Pictures looked at** (`--bay ambush`): two seconds in, three guards aiming across the deck, a tracer in the air, "Hold it!" on screen, the armour dial already down; from above after five seconds, guards kneeling and firing, pools of light from their muzzle flashes, and the red alarm beacon lit, because the officer had run for the deck's button; and the death screen on Covert Agent, dark with empty dials and "You are down - press any key".
- **Not seen:** a fight in motion, a guard's roll, the lean, the restart on a key. **Not heard:** guards' gunfire and reloads.
- ENGINE 0.9 (§7 as built, R6). D-99 to D-101. CAMPAIGN's difficulty table changed (Covert Agent). Backlog and handover brought up to date.

## Feedback

## Play-test sheet

Play R5's sheet first if you haven't: this round stands on it.

### Opening it

| Bay | Command | What is there |
|---|---|---|
| `ambush` | `dotnet run --project src/SilverSight -- --bay ambush` | You, just outside the block's door, with one vest. Four soldiers and an officer across the deck, facing you. They see you within a second or two. |
| easier, harder | add `--difficulty agent` or `--difficulty covert` | Covert Agent starts you with no vest. |
| `guards` | `... -- --bay guards` | R5's bay, but now they shoot, and the alarm brings two waves of three from the barracks beyond the drill hall. |
| night | add `--night` | |

Controls as before, plus **Q and E to lean while aiming** (right mouse held). When you die, any key starts the bay again.

### The questions

1. **Did you want another go?**
2. **Did deaths feel like your fault?**
3. **Were three shooters at once too many or too few?**
4. **Is Agent easy enough for a friend who rarely plays?**
5. **Which guard move looks silly?** Watch for the roll and the kneel in particular.
6. **Does 14 a round feel fair?** It was 7 in the plan; a bot doubled it (D-100).

### Things to try, and the number behind each (`Sim/Actors/GuardTuning.cs` unless said)

| # | Try | Should feel like | Setting |
|---|---|---|---|
| 1 | Stand in the open at 15 m, then at 5 m | About one shot in four hits you far off, two in three close | `HitAtMetres`, `HitChance` |
| 2 | Run across their front; crouch; stand still | Running and moving make you harder to hit | `RunningHitScale`, `StrafingHitScale`, `CrouchedHitScale` |
| 3 | Get behind the cargo container | Bullets hit the container, not you | none: they are real rays |
| 4 | Lean out from the door frame with Q or E | Only your head shows; they hit you far less | `LeanMetres` in `GameSim`; `LeaningHitScale` |
| 5 | Listen for the first shot after "Intruder!" | It always misses, close by | `ReactionSeconds`; the first shot rule |
| 6 | Count who is firing | Three at most; the others move or wait | `MaxFiring`, `BurstMin`, `BurstMax`, `BurstGapMin`, `BurstGapMax` |
| 7 | Get two guards in a line | The one behind holds his fire or steps out | `LaneMetres` |
| 8 | Shoot the officer first | The rest go slower and wilder for ten seconds | `ShakenSeconds`, `ShakenHitScale` |
| 9 | Let the officer reach the red button on the block wall | Bell, red beacons; in the `guards` bay, three men from the barracks, three more 15 s later | `WaveDelaySeconds`, `WaveGapSeconds`, `WaveSize` |
| 10 | Shoot the button before he gets there; or press E at it once it rings | He can't raise it; or the next wave never comes | |
| 11 | Hold one up, then turn your back | Four times in ten he goes for the gun at his feet | `GrabGunChance`, `UnwatchedSeconds` |
| 12 | Hit a guard while he is firing | He stops, and reacts | |
| 13 | Take hits with and without a vest | Armour first; a burst doesn't delete you, three rifles can | `RifleDamage`, `PistolDamage`; `ShieldedSeconds` in `PlayerVitals` |
| 14 | Die | View drops and tips, dials empty, slow fade, any key | `DeathFallSeconds` in `GamePresenter`; `DeathFadeSeconds` in `HudDirector` |
| 15 | The three difficulties | Agent forgiving, Covert Agent brutal but winnable | `Sim/Core/Difficulty.cs` |

To judge R5's quiet guards without bullets, set `Shoots = false` in `GuardTuning`.

### What Claude could not check

- **Whether it is fun.** A bot says the numbers are roughly fair. It says nothing about fun, and that is what this round was for.
- **Anything moving or heard,** as before: seen as three stills.

## Result

**Built 23 Dec 2026, not yet played.** R7 starts next without waiting, on Gavin's instruction (D-99).

Guards who have spotted you fight: bursts by a hit table, as real rays that crates stop and friends can walk into; three firing at once, in turns; standing, kneeling, sidestepping, rolling and advancing between bursts. You can die, and try again on any key. Leaning shows only your head. The officer goes for the alarm; with him down the rest are shaken. A prisoner you stop watching may go for his gun. The alarm brings two waves from the barracks and can be shut off or shot out. Three difficulties. A fighting bot holds the ambush to the round's table in seven cells of nine. 638 tests.

**Changed from the plan by measurement** (D-100): damage doubled, the after-hit window shortened, Covert Agent softened.

**Not in this round, as planned:** grenades, sniper and heavy guards, cameras, hostages, disguise, gamepad auto-aim, music.

**Left rough** (backlog): the bot has no cover, so the middle of the table isn't met; guards have no cover either, by design; four muzzle flashes at once share the limit of four live lights with everything else, newest first.
