# R10: Engine proof

*Outlined 22 Dec 2026 · Milestone M5, sign-off · Unattended · Status: Outlined*

**This is an outline, written before the rounds ahead of it were built.** Start by checking it against the code, the handover and Gavin's latest feedback. Correct it, fill in the numbers, then build.

## Goal

Everything built so far, working together on one rig, at full speed. **Gavin signs off the feel, and the engine stage ends.**

**Attended for the last phase.** The rest can run unattended.

## In scope

The `all` bay; a full code review; performance; the backlog's engine notes; a complete bot run; a simple start-to-finish infiltration of the rig.

## Out of scope

New features. If something is missing, it goes in the backlog with a reason.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Sceptic's review | Read the whole codebase as a stranger. Rules in `CLAUDE.md` kept? Files too big, systems tangled, numbers unnamed, tests that prove nothing? List, rank, fix the worst. | |
| P1 | Everything at once | An infiltration across the whole rig: boat landing to helipad, by day and by night, using every system. Quiet and loud both work. | |
| P2 | Speed | 60 frames a second in the worst spot, measured. No allocation in steady play. A 30-minute bot soak with no leak, no stuck guard, no error. | |
| P3 | Clean-up | Engine notes in the backlog: each fixed, or kept with a reason. Levels saved as JSON, with a test that they match the builder (needed for R11). | |
| P4 | Sign-off | Gavin plays it through, quiet and loud. His notes are fixed here. | |

## Watch for

- This round exists to say no. If fighting or sneaking isn't fun yet, that is the finding, and it gets fixed before R11.

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass
- [ ] Seen on screen, or listed in the handover as not seen or heard
- [ ] HANDOVER, KICKOFF, DECISIONS and BACKLOG are current
- [ ] The play-test sheet is in this file
- [ ] **Gavin has signed off the feel**

## Progress log

## Feedback

## Play-test sheet

One page: play it quiet, play it loud, then say what you would be embarrassed to show a friend.

## Result
