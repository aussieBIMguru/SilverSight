# R39: Guards with some group sense

*Started 27 Dec 2026 · Milestone M14 · Unattended · Status: Closed*

## Goal

Shoot at a group and the whole group knows it. They look to where the shot came from, a few close in together while the rest cover, and nobody queues up to kneel over the body. Act Two's levels are then balanced once, against these guards.

## Settled questions

Asked 27 Dec 2026, from his notes of 25 Dec (`BACKLOG.md`).

| Question | Answer | By |
|---|---|---|
| What let you cheese them? | "mainly just that they all just walk about and check out men down one by one, rather than taking that as a cue to search around, and if i began shooting at groups they dont clue on that theyre being shot at. Headshots are probably OK, it was just general group mentality that didnt quite work that well" | Gavin |
| How should a group behave under fire? | **Cover and close in.** Two or three advance together, not in single file, and stop short to aim at where the shot came from. The rest hold, guns up, facing that way, and stay tense for longer. No extra men | Gavin |
| Head shots on a man who knows he is under attack? | **Agent:** kills, as now. **Secret Agent:** half the time it staggers him instead. **Covert Agent:** the first staggers, the next kills | Gavin |
| What is a stagger? | About a second in which he does nothing, raising the alarm included, so you can double tap | Gavin |
| Which guns always kill with one? | "Big guns ... such as rifles, magnums etc. regardless of difficulty" | Gavin |
| Is the Kolt-Varga a rifle here? | Yes: it is the guards' rifle in every document. So the pistols and the Krieg can stagger; the Kolt-Varga, Longacre and Opus Magnum always kill. The shotgun keeps its own rule | Claude, default |
| Who "knows he is under attack"? | A man who has spotted you, or who has been under fire in the last while (below). A man who heard something an hour ago and calmed down does not count | Claude, default |
| After a stagger? | On Secret Agent and Covert Agent the next head shot always kills him, however long after | Claude, default |
| Attended? | Unattended | Gavin |

## What was wrong, from the code

1. **Bodies.** Every guard who comes across a body starts his own shout, run and two-second kneel. Nothing records that somebody has it in hand.
2. **The shout over a body** sends others to whatever the finder was last interested in, which may be nothing at all, and not to the body.
3. **Only a death counts.** A guard reacts to a colleague who falls in front of him. One hit and still standing, one who falls behind him, or a round into the wall beside his head: nothing. With a silenced gun that is most of a fight.
4. **Three go, one at a time.** Each walks by his own shortest way, so they arrive strung out, and walk right onto the spot. The rest turn round if they were at a post, and go on strolling if they were on patrol.

## In scope

- **Under fire:** a state each guard has for a while after a shot that concerns him: he heard it, he or a man near him was hit, or a round struck close by.
- **Close in together:** up to three (`MaxResponders`, unchanged), kept abreast, stopping short with the place in sight, then searching different rooms.
- **Cover:** a new state for everyone else who knows: stopped, gun up, facing where it came from.
- **Bodies:** one man checks a body, once. Everyone in earshot of his shout knows of it and takes it as a cue to search round about.
- **Head shots** by clearance, and the stagger.

## Out of scope

- More guards, new waves, or guards who use cover points or flank (BRIEF §8).
- Strikes, knives and knock-outs: the quiet way stays quiet.
- Siege waves and parties, who already come straight for you; the duellist; ARCHIVE's colleagues, who catch and don't shoot.
- Re-balancing a mission by moving or removing men. If one becomes unfair, it is noted for Gavin.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Knowing they are under fire | Tests: a friend hit, a fall behind him, a near miss with a silenced gun; and a strike or a far-off silenced shot still tells nobody | Done |
| P1 | Bodies | One checks; the rest search different places; the shout points at the body | Done |
| P2 | Cover and close in | Tests: the team arrives together and stops short; the rest hold and then go back; every state still has a way out | Done |
| P3 | Head shots and the stagger | A test for each clearance and each gun; no alarm from a staggered man | Done |
| P4 | Balance and pictures | The whole suite; the fight bots before and after; stills of cover and the stagger looked at | Done |
| P5 | Wrap-up | `ROUND_END.md` | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current
- [x] ENGINE and BRIEF match what guards now do

## Progress log

**27 Dec 2026, start.** Baseline on `develop`: 0 warnings, 2969 tests pass, 1 skipped by design. Act Two's planning documents were waiting in the working tree and were committed first.

**27 Dec 2026, P0 to P3.** Written and committed together, not phase by phase: they share one dispatcher. The first full run showed the men who held staying there for ever once those who went were dead, so the next few now follow (D-236).

**27 Dec 2026, P4.** Measured with bots, the same seeds before and after:

| | Before | After |
|---|---:|---:|
| LAIR to the car, Covert, near-perfect | 26 of 28 | 19 of 28 |
| LAIR to the car, Secret, good | 9 of 14 | 6 of 14 |
| Whole rig, loud, Covert, near-perfect | 42 of 48 | 42 of 48 |
| Whole rig, loud, Covert, good | 13 of 48 | 6 of 48 |
| Whole rig, loud, Secret, good | 44 of 48 | 43 of 48 |
| ... of those, without the alarm ringing | 34 | 21 |
| Whole rig, loud, Secret, average | 16 of 48 | 26 of 48 |
| Ambush, Secret, average | 47 % | 32 % |
| Ambush, Secret, good | 97 % | 98 % |
| Ambush, Covert, near-perfect | 94 % | 94 % |

On LAIR nearly all of the difference on Covert was the stagger and the next few coming at 3 s, so that became 8 s. The stagger is Gavin's and stays. The bots don't double tap on purpose, so a person should do better than they do.

Two tests drew lines the old guards also broke on other seeds, and were refitted (D-238).

Stills: the second stagger waved its rifle at the ceiling, and both held a fist beside the head; both put right. `--hold` now also holds through `--time`, so a picture can be taken seconds after a shot: `--bay guards --at 15.2,0,9.2,180,0 --view 14.8,3.6,-9.4,-130,-14 --hold fire --time 5`.

## Play-test sheet

1. **Shoot one man of a group from out of sight** (`--bay guards`, then PRISON or LAIR). Do the rest know at once? Do two or three come together, and stop short?
2. **The same with the silenced pistol.** A near miss should be noticed. A clean kill nobody saw should not.
3. **Leave a body on a patrol route.** One man should kneel; the next should look about.
4. **Head shots on Secret and Covert** once the fight is on. Is a second long enough to double tap? Does it read as a stagger?
5. **LAIR on Secret Agent:** harder, or unfair?

## Feedback

**27 Dec 2026, Gavin:** "that worked perfectly". Nothing to change. He didn't go through the sheet point by point.

## Result

Guards answer fire as a group. Those who hear it, see a friend hit or have a round pass their head know it; up to three close in together and stop short, and the rest hold with guns up. If those three die, the next few come. One man checks a body. Head shots on a man who knows stagger by clearance, except from the big guns. No men were added or moved.

2986 tests, one of them the measurement skipped by design. **Not seen:** any of it in motion, and the team stopping short together (tests only). Nothing new to hear.
