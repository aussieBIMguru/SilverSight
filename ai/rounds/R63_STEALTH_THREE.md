# R63: Stealth and favours

*Started 1 Jan 2027 · Act Three · Unattended · Status: Building · Then R64*

## Goal

In `--bay proving`, Gavin can hide a body, watch guards notice what is out of place, call in a favour and have it come, fight a drone tank, and cross a gap on a grapple. No missions.

## Settled questions

| Question | Answer | By |
|---|---|---|
| What do guards newly notice? | Open doors, missing colleagues, dead lights. They look first, and raise the alarm only if they find something. Act Three only | Gavin (D-652) |
| Can bodies be moved? | Dragged, and hidden in lockers or dark corners, in all three acts | Gavin (D-653) |
| How are favours called? | Look and press one free key; hold it for a small list. One that can't work says why on the radio and isn't used up | Gavin (D-652) |
| How many favours? | 4, 3 and 2 by clearance, with a short wait between | Gavin |
| What else comes with it? | Radio spoofer (one guard sent elsewhere; each falls for it once), distance microphone, drone tank, grapples | Gavin |

## In scope

Numbers are first guesses.

- **Bodies:** dragged slowly, backwards, with no gun up. A body in a locker is never found; one in the dark is found only from close to.
- **What guards notice:** each of the three is off unless a level asks for it, so Acts One and Two play as they were passed.
- **Favours:** the call, the list, the wait, the count, and the reasons one can't come.
- **Radio spoofer and distance microphone:** tools, with the rest.
- **Drone tank:** slow and armoured; stopped for 10 s by a pulse, and finished by something heavy.
- **Grapples:** to marked points only.

## Out of scope

Swimming (R64). Any mission. Changing how Acts One and Two's guards behave, beyond finding a body that has been moved.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P1 | Dragging and hiding bodies, all acts | Each rule tested; the campaign's tests still pass | Done |
| P2 | Open doors, missing colleagues, dead lights | Each tested, and a test that the older acts have none of it | Done |
| P3 | Favours | The call, the list, the wait, the count and each refusal tested | Done; not seen on screen yet |
| P4 | Radio spoofer and distance microphone | Each tested | |
| P5 | Drone tank | Tested against a pulse, a blast and bullets | |
| P6 | Grapples | Tested, and no point can strand the player | |
| P7 | Models, sounds, the bay | Stills looked at | |

## Done when

- [ ] Every phase is done
- [ ] 0 warnings, all tests pass; Acts One and Two's guards notice nothing new
- [ ] Seen on screen, or listed in the handover as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **1 Jan 2027, P1.** Bodies are dragged and hidden (`GameSim.Drag.cs`): hold Use beside one that is down, and only when Use found nothing else to do, so a door or a reader always comes first. The gun goes away by itself and comes back. Lockers are known by their name or their look, so those of 24 older levels serve with nothing added to them (counted by a test; not tried by hand in each). Where a man fell he is seen in any light, as before; the dark hides him only once he has been dragged. The whole suite passed with it.
- **P2.** `SensesDef.Vigilant`, off unless a level asks (`Guards.Vigilant.cs`): a door the player left open, a posted man missing from his post, a lamp found dark. Each guard goes to look once for each. A test holds every level of the first two acts to having none of it. Only men who stand at a post are missed: one who walks a round is not expected anywhere.
- **P3.** Favours (`FavoursDef`, `GameSim.Favours.cs`): C, or the D-pad's left. Nine of them, each tested, with the list, the wait, the count and the refusals. A tap goes to whatever is most particular about what is looked at: a man or a machine before a door, a door before a room. One that arrives too late is given back. `FavoursDef.Never` names whoever an objective is about, so a partner never finishes one. The refusals are on the radio in words only: there are no clips for them yet.
- **A smoke run takes about 40 s while the suite has every core,** and looks hung. It is not. This may be what the old "smoke runs that hung" were.

## Feedback

## Result
