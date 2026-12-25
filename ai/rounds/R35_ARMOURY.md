# R35: Armoury, score and desk

*Started 25 Dec 2026 · After the sixteen missions · Unattended · Status: Building*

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

## Feedback

## Result
