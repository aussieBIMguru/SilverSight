# R40: Act Two's armoury

*Written 27 Dec 2026 · Milestone M14 · Unattended · Status: Closed (built and played 27 Dec 2026, on Opus) · After R39*

## Goal

In a test bay, Gavin can carry the Crimson 8 and take its silencer on and off with one button, open a suitcase into a gun, and throw or lay every new thing Part 1 needs. He can also hear Eaglet's riff, which every level after this is written round. No missions.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What replaces the pistols? | The Crimson 8, a broom-handled military pistol, silenced or not on one gun | Gavin |
| How is it switched? | A new button, on the weapon in hand | Gavin |
| Can the Krieg do it? | No | Gavin |
| Suitcase gun | Starts as a suitcase and passes guards; opens to an SMG between a pistol and an SMG in rate; the same button shuts it | Gavin |
| Flashbang | Blinds guards and people for about 8 s, knocks nobody out; look away or your own screen whites out | Gavin |
| Trip bomb | Three; laid across corridors; you can jump them; unexploded ones can be picked up | Gavin |
| Stun grenade | Knocks out whoever it hits, not lethal | Gavin |
| Smoke bomb | Fills one room | Gavin |
| Which button? | V; D-pad up on the pad | Gavin |
| Who sets off a trip bomb? | Enemies, and you unless you jump it | Gavin |
| Window ambush | Rappelling enemies crash and somersault in through the side of a building, with a glass crash, often in groups, sprung when you come to a room | Gavin |
| Eaglet's music | His own riff, unlike Sparrow's: higher octane, more guitar, faster (`ACT2_STORY.md` §7) | Gavin |
| Are the Wren and Halden removed? | No. Act Two doesn't issue them; Act One and RETREAT still do | Claude, default |

## In scope

Numbers are first guesses, in `WeaponDefinition` or named beside the code that uses them.

**Two forms, one slot.** `WeaponDefinition.OtherForm` names another weapon's id. `CommandButtons.Special = 1 << 16`. `PlayerWeapons` gets a changing phase of 0.9 s that can't fire, strike or be skipped by swapping; the slot's definition changes and its magazine is kept. A guard's dropped copy of either form tops up the same slot.

| Id | Name | Ammo | Magazine | Damage | Shots a second | Heard | Other form |
|---|---|---|---|---|---|---|---|
| `crimson8` | CRIMSON 8 | Pistol | 10 | 28 | 4.2 | 24 to 32 m | `crimson8_s` |
| `crimson8_s` | CRIMSON 8, SILENCED | Pistol | 10 | 22 | 4.2 | 5 to 7 m, no flash | `crimson8` |
| `suitcase` | SUITCASE | | | | | | `suitcase_gun` |
| `suitcase_gun` | SUITCASE GUN | Machine | 20 | 18 | 8 | 30 to 45 m | `suitcase` |

- The shut suitcase is `WeaponKind.Tool`. It counts as empty hands for every cover rule, as ARCHIVE's telephone and pager do. It can strike. It has no reload.
- Opening it in anyone's sight is a new `DisguiseFault`. A mission can issue the Crimson 8 with its Special locked (SIEGE: no silencer yet).

**Thrown and laid.**

| Id | Count | Does |
|---|---|---|
| `flashbang` | 2 | 1.8 s fuse. Anyone within 10 m with a clear line is blind for 8 s: guards stop shooting at what they can't see, stagger, and may fire wild at the last place they knew. The player's white-out is up to 3 s, less with distance and with the angle turned away; none through a wall |
| `stun_grenade` | 4 | 2 s fuse. Everyone within 4.5 m with a clear line is knocked out. Shares WORKSHOP's `Dazzle` code |
| `smoke_bomb` | 1 | Bursts where it lands and fills the room it is in, and only that one, for 30 s. Shares the Kettle's steam. No sight through it either way |
| `trip_bomb` | 3 | Aim at a wall or frame within 1.6 m: a faint beam is shown to the far side (4 m at most) at 0.35 m up. Fire to lay it. Arms in 2 s. Blast 4 m, 200 |

- The trip bomb's beam: enemies always trip it; the player trips it with feet below it, so a jump (0.62 m) clears it with room; freed hostages and civilians don't. Hold Use for 0.7 s to take one back, before or after it arms.
- A trip bomb is refused with a reason ("NO WALL TO REACH") and never lost to a misplaced click.
- Guards don't see trip bombs, on any clearance, in this round.

**Views.** Models for each in the hand and as a pickup; the suitcase opening; the beam; smoke by room; the white-out; blind and stunned clips for guards; sounds for all of it. The silencer going on is seen.

**Window ambush** (`ACT2.md` §3 has the rule and its numbers). `BreachDef`, beside `PartyDef`: a wave, a trigger (box and heights, or `After`), the windows it uses, a landing pad for each, a warning time.

- **A window that can be come through** is new: an opening onto a sliver of outdoor room, as TOWER's are, but closed by a breakable pane (`PropDef.Glass`) instead of a rail. `LevelBuilder.BreachWindow` makes one. The player can't climb out of it.
- **It is the reverse of a party.** `StepParties` holds men back while their place is in view. A breach goes *when* its trigger is reached and the windows are ahead of or beside the player (within about 100° of the view); if they are behind, it waits for the turn, 4 s at most, then is called off to the next trigger.
- **States:** on the rope, through the glass, rolling, up. He is hittable in all of them, his hit blocks following the drawn body, and a kill in the air falls into the room. A landing pad with somebody on it is moved to the next free one.
- **Clips:** `rope_wait`, `rope_swing`, `breach_roll`. **Sounds:** boots on brick, rope on glass, the crash, boots landing. Shards fly and lie; they hurt nobody.
- The crash is a noise guards hear, at 40 m. First guess.
- The bay gets a room with three windows and a button that springs it, so it can be watched again and again.

**Eaglet's riff.** `Music.EagletMotif`, two bars of four over D minor and A, so that it can answer `Music.Motif` or lie on top of it. Claude can't hear, so write **three candidates** that differ in shape and not only in notes, and render each to a WAV in `artifacts/eaglet/`: alone on guitar, with the full band at about 165 beats a minute, and played with Sparrow's. The first is used until Gavin picks; one constant changes it. `ScoreTheme` gains which riff it carries (Sparrow's, Eaglet's or both), and the test that looks for the motif in every tune looks for the right one. Act One's sixteen are unchanged.

**The bay.** `--bay armoury`: a corridor to lay bombs in, a room to fill with smoke, six guards, two civilians and a man who minds about luggage.

## Out of scope

Men on ropes in the open and helicopters (QUARRY's round), night vision (R44), the radar (AIRPORT's round), any mission, guards who carry flashbangs.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Two forms and the Special button; the Crimson 8 | Switches in the bay; magazine kept; tested | Done |
| P1 | The suitcase and its cover | A guard ignores it shut and minds it open | Done |
| P2 | Trip bombs | Laid, jumped, tripped by a guard, taken back | Done |
| P3 | Flashbang, stun grenade, smoke | Each does what the table says to guards, civilians and the player | Done |
| P4 | Models, clips, sounds, the bay | Stills looked at | Done; no sound heard |
| P5 | Window ambush | Two, three and four men come through; shot on the rope, in the roll, and caught by a trip bomb, each tested; seen in stills at three moments of the entry | Done |
| P6 | Eaglet's riff: three candidates as WAVs; the score knows whose riff a theme carries | Files written; Act One's loops are sample for sample as they were; listed as **not heard** until Gavin has | Done; **not heard** |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass; Act One's levels and loadouts unchanged
- [x] A test for each row of the two tables, and for: switching mid-reload, switching with an empty magazine, jumping a beam at a run, a beam across a door that opens, smoke in a room with an open door
- [x] `bindings.json` from 1.0.0 still loads, with Special at its default
- [x] README's controls, HANDOVER, DECISIONS and BACKLOG are current

## To check by feel

Whether 0.9 s to switch is a choice or a nuisance; whether the beam can be seen without shouting; whether 3 s of white is too long; whether the Crimson 8 sounds unlike the Wren; whether the window crash makes you jump, and whether 0.8 s of warning is fair or gives it away. **And which of the three riffs is Eaglet's**, best answered before R41's theme is written.

## Progress log

- **Baseline (27 Dec 2026):** 0 warnings; 2985 passed, 1 skipped.
- **P0 to P3, the rules (27 Dec 2026).** All in the sim; how they look and sound is P4.
  - Two forms: `PlayerWeapons.Forms.cs`, `Arsenal.ActTwo.cs`, `CommandButtons.Special` (V, D-pad up).
  - Trip bombs: `GameSim.TripBombs.cs`. Flash, stun, smoke: `GameSim.Bursts.cs`; a blinded guard: `Guards.Blind.cs`. Smoke is `LevelState.Smoke`, and `Level.HasClearSight` is sight that smoke stops; everything that *looks* now asks it.
  - Tests: `TwoFormsTests`, `TripBombTests`, `BurstTests`, and a `bindings.json` from before Special. 3017 passed, 1 skipped.
  - The LAIR duel's forty-eight fights are now fought four at a time. Same seeds, and the same ends fight for fight.
- **P5, the window ambush (27 Dec 2026).** `BreachDef`, `GameSim.Breach.cs`, `Guards.Breach.cs`, `BreachClips.cs`, `LevelBuilder.BreachWindow`. Glass to feet is 0.9 s, and half a second more before he can fire. `BreachTests`.
- **P4, how it looks and sounds (27 Dec 2026).** `GunModels.ActTwo.cs`, `ArmouryView.cs` (bombs, beams, ropes), `EffectsView.Bursts.cs`, `Sounds.ActTwo.cs`, and `ArmouryBay.cs`. Stills were taken of all of it, with a new launch argument, `--tap`.
  - Put right from the stills: guards stood out plainly in smoke, because people and things were fogged without it (D-250); a flash and flying glass were drawn in fire's colours; the suitcase sat too low; the bay was too dark.
- **P6, Eaglet's riff (27 Dec 2026).** `Music.Eaglet.cs`, `ScoreTheme.Whose`, `--dump-riffs`. All 34 of Act One's loops were written to files before and after and are identical.
- **At the close:** 0 warnings; 3057 passed, 1 skipped. The rig's and the example's level files were written again for two new fields, both at "none".

## Feedback

Gavin played the bay and heard the riffs, 27 Dec 2026.

| His words | Kind | What was done |
|---|---|---|
| "i like the drive of hammer and the general notes of leap, if a bit too all over the shop" | Design | Two more riffs: *surge*, now in use, and *charge* (D-259). **Not heard** |
| "The items and crash in work really well, new guns are great" | Passed | |
| "Eaglet generally uses that pistol vs the old ones, sparrow uses older armaments" | Design | As planned; made a rule (D-256) |
| "The smoke bomb was pretty intense, lasts too long, should moreso be a way to get through or out of a pickle for 5s or so maybe, if not 8s with gradual dissipation from 5-10s" | Tuning | `SmokeSeconds` 30 → 10, thinning over the last 5 (was 4); sight comes back with 2 s left; one sees 3.4 m in it (was 2.4) |
| "Ideally guards stop and vaguely wander, currently they all sort of bunched together which was weird" | Bug | The bomb's hiss was a noise to go and look at, so all who heard it went to it. In smoke they now stop and wander apart (`Guards.Smoke.cs`, D-258) |
| "Everything else looks good" | Passed | |
| Act Two as a dossier tab beside Act One, room for a third, left and right between them | New | In R45's file (D-261) |

## Result

Everything Part 1 needs is in `--bay armoury`: `dotnet run --project src/SilverSight -- --bay armoury`.

- **Slots:** 1 the Crimson 8, 2 the suitcase, 3 trip bombs, 4 flashbangs, 5 stun grenades, 6 the smoke bomb. **V** fits or takes off the silencer, and opens or shuts the case.
- **Where:** the corridor ahead of you is for trip bombs, the room past it for flash, stun and smoke. The room to the right has three windows and a button on its south wall: press it and turn round. Three men come each time, three times over.

**Eaglet's riff.** `artifacts/eaglet/` has three files for each, not in git; `dotnet run --project src/SilverSight -- --dump-riffs` writes them again. Each riff is played alone, with the band, and with Sparrow's (two bars each in turn, then both at once).

| `EagletPick` | Name | Shape |
|---|---|---|
| 3, **in use** | surge | Hammer's rhythm, leap's notes: one jump to the octave, then down; a breath at the end of each bar |
| 4 | charge | Surge without the breath |
| 0 | leap | Jumps an octave off the beat, falls through the chord, and is into the second bar early |
| 1 | hammer | Knocks on the root in threes and a two, a step higher each time |
| 2 | dive | Misses the first beat, runs down, climbs back |

**Not heard:** every new sound, and the riffs. **Not seen on screen:** any of it in motion (stills only), the pickups lying in a level, 4:3. **Not tried:** the gamepad's D-pad up.
