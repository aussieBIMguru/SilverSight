# R35: Armoury, score and desk

*Started 25 Dec 2026 · After the sixteen missions · Unattended · Status: Play-test*

## Goal

Gavin played the four new missions ("actually decent and not too hard at all, if anything somewhat straightforward but I like them generally") and named what to do next. At the end: two new guns that guards carry too, pickups that look like what they are and can be reached, a score with PLATFORM's drive on every mission that is not a stealth one, dossiers with a site picture and a briefing that does not give the route away, and a pause menu without the debug list.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Which guns? | The rifle stays. The **Krieg SMG** (maker Deutsche DMK), silenced and unsilenced; you usually start with the Krieg, not the rifle. The **Opus Magnum**: a bit more damage, slow rate of fire, recoil; silver, with a barrel and a light brown stock; more elite enemies carry it | Gavin |
| Ammunition | Four kinds: pistols share one, machine guns share one, magnums their own, rifles their own | Gavin |
| Pickups | Each looks like what it is (a gun, that kind's ammunition, body armour, the item). They sit and turn slowly, as he offered; lying on the ground is the fallback if it looks cheesy | Gavin; the choice of turning is Claude's default |
| Reach | Things on crates could not be taken, some of them needed for the mission: a bigger reach for pickups, raised ones above all | Gavin |
| Music | Fine up to EMBASSY, poor and too quiet after. PLATFORM's energy for all but stealth missions: a driving beat, riffs, electric and heavy guitar on the action tracks. Other riffs than the motif are welcome | Gavin |
| Dossier | A picture of the place in every dossier. The briefing is a high-level brief and goal: where things stand now, then a section from each of the people who brief you. The objectives carry the requirements; no "get the keycard" in the briefing | Gavin |
| Pause menu | The debug list goes. Ordinary options only: resume, restart, options, quit | Gavin |
| Attended? | Unattended, as the last rounds: defaults taken and logged | Claude's default |
| Which missions are stealth ones (quiet score)? | TRAIN, ARCHIVE, EMBASSY's first half, PRISON until the gear, TOWER until the alarm, CAVES. Their calm loops stay quiet; their alarm loops drive like the rest | Claude's default; Gavin to say |

## In scope

Three streams, each in its own worktree, merged here.

- **A, guns and pickups** (this session): the two guns and the silenced Krieg in the sim, in the hand, in guards' hands, with sounds; four kinds of ammunition; starting loadouts; pickup shapes that turn; reach.
- **B, score** (branch `r35-score`): the level themes from EMBASSY on, and any earlier one that is thin.
- **C, desk** (branch `r35-desk`): a site picture for every dossier, the briefings rewritten, the pause menu.

## Out of scope

His notes on LAIR and COUNTDOWN from the same play (Corvane's lines on the ride, scenery that does not move, a duel in rounds with minions, the countdown boards and a clock that is no threat, Varrick's end): in the backlog, for the round after.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Round file, worktrees, streams B and C started | Committed | Done |
| A1 | Krieg, silenced Krieg and Opus Magnum in the sim; four kinds of ammunition | Tests | |
| A2 | The guns in the hand and in guards' hands, with sounds; elites with the magnum; loadouts | Tests, stills | |
| A3 | Pickups that look like what they are and turn; a longer reach | Tests, stills | |
| B | The score | Merged, check green | |
| C | Pictures, briefings, pause menu | Merged, check green, stills | |
| P9 | Merge, check, handover | `.\dev.ps1 check` green | |

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **P0** (25 Dec 2026): this file; worktrees `wt\r35-score` and `wt\r35-desk` under the session's scratchpad.
- **A1 to A3, guns and pickups** (commit `9ec2177`, 2751 tests, check green):
  - **Guns** (`Weapons/Arsenal.Krieg.cs`): `krieg` (KRIEG SMG: 12 a second, 20 a round as the rifle, full to 20 m then falling to four tenths at 55 m; quieter than the rifle), `krieg_s` (silenced: 15 a round, heard 7 m, no flash), `opus_magnum` (OPUS MAGNUM: six rounds of 62, under two a second, 4.5° of kick). All first guesses. The Krieg's reach was set by the bots: with less in each round or a shorter reach, bots that had fought COUNTDOWN and LAIR with the rifle lost.
  - **Ammunition** (`AmmoKind`): pistol, machine-gun, magnum, rifle, and shells for the shotgun (a fifth kind Gavin did not name). Every gun of a kind loads from one store (`PlayerWeapons.Rounds`), so a guard's rifle feeds the Krieg. The reserve the HUD shows is that store.
  - **Loadouts:** SUMMIT, LAIR and COUNTDOWN issue the Krieg in place of the rifle; FREIGHTER the silenced Krieg. No other mission issued the rifle. A test bay with no mission has all ten guns (Krieg on 8, magnum on 9).
  - **Guards** (`LevelDef.SoldierGun`/`OfficerGun`, `GuardDef.Gun`): soldiers carry the Krieg in TRAIN, VIENNA, SAFEHOUSE, EMBASSY, ARCHIVE, PRISON, TOWER, WORKSHOP and FREIGHTER; officers carry the magnum in SUMMIT, LAIR and COUNTDOWN (each round 1.4 times a pistol's, 1.45 times the wait between; Corvane's rounds stay the duel's own). A soldier with a Krieg fights exactly as one with a rifle did: it is what he is seen with, heard with and drops. Models in the hand and on the floor, and a shot sound, for each.
  - **Pickups** (`Rendering/PickupView.cs`): a gun is that gun's model, over life size, turning; a gun you already carry is drawn as its kind of ammunition (carton, magazine, red carton of six, charger clip, shells); a vest is a vest; key, card, decoder, jammer, bug, tracker, copier, charge, slip and folder each have a shape. They turn and bob as before.
  - **Reach** (`Devices.PickUpMetres` 0.8 to 1.1; 1.7 for a thing more than 0.2 m above your feet; past the old 0.8 only with nothing solid between).
  - **Also fixed:** the silenced Longacre was drawn as the small pistol and had no shot sound.
  - **Tests changed because behaviour did:** three that counted one pistol's reserve; FREIGHTER's and LAIR's that named the rifle as issued; COUNTDOWN's bot and LAIR's duel bot now take up a rifle when they have one (the Krieg alone lost one seed in three down the gantries, and the duel on Secret Agent); the bay tests' count of guns.
  - **Seen:** the Krieg and silenced Krieg in the hand (read well); PRISON's gear table (two pistols as pistols, a vest as a vest). **The magnum in the hand reads pale tan under the rig's warm lamps, not silver: for Gavin to judge.** **Not seen:** any gun in a guard's hand, ammunition or the other item shapes, anything turning; nothing heard.
- **C, desk** (merged `a5f310b`, 2812 tests, check green): see [R35_DESK](R35_DESK.md). Seen in its stills: the pause menu, LAIR's and BARRACKS' dossiers with photo and headed sections.
- **B, score** (merged `5a21936`, 2831 tests, check green, no conflicts): see [R35_SCORE](R35_SCORE.md). Unheard.
- **P9** (25 Dec 2026): all three merged; `.\dev.ps1 check` ALL GREEN, 0 warnings, 2831 pass, 1 skipped by design; `artifacts/smoke.png` looked at (the rig's corridor, the pistol, 7 and 106 on the counter: the shared pistol store).

## Feedback

## Result

Built and merged on 25 Dec 2026; waiting for Gavin to play. Everything he asked for in this round is in: the two guns and the silenced Krieg, guards who carry them, ammunition by kind, pickups that look like what they are, a longer reach, the score, dossier pictures, briefings and the pause menu.

- **To play-test:** the feel of the Krieg against the rifle and of the magnum's kick; whether the magnum looks silver; whether pickups read at a glance and whether turning is right or cheesy; whether things on crates can now be taken; every theme by ear, loud missions and stealth ones; each briefing's words; the on-screen hint lines.
- **Not seen or heard:** in the handover.
- **Moved to the backlog:** "Left by R35", and his notes on LAIR and COUNTDOWN for the next round.
