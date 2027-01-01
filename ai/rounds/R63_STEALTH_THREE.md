# R63: Stealth and favours

*Started 1 Jan 2027 · Act Three · Unattended · Status: Play-test · Then R64*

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
| P3 | Favours | The call, the list, the wait, the count and each refusal tested | Done |
| P4 | Radio spoofer and distance microphone | Each tested | Done |
| P5 | Drone tank | Tested against a pulse, a blast and bullets | Done |
| P6 | Grapples | Tested, and no point can strand the player | Done |
| P7 | Models, sounds, the bay | Stills looked at | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass; Acts One and Two's guards notice nothing new
- [x] Seen on screen, or listed in the handover as not seen
- [x] HANDOVER, DECISIONS and BACKLOG are current

## Progress log

- **1 Jan 2027, P1.** Bodies are dragged and hidden (`GameSim.Drag.cs`): hold Use beside one that is down, and only when Use found nothing else to do, so a door or a reader always comes first. The gun goes away by itself and comes back. Lockers are known by their name or their look, so those of 24 older levels serve with nothing added to them (counted by a test; not tried by hand in each). Where a man fell he is seen in any light, as before; the dark hides him only once he has been dragged. The whole suite passed with it.
- **P2.** `SensesDef.Vigilant`, off unless a level asks (`Guards.Vigilant.cs`): a door the player left open, a posted man missing from his post, a lamp found dark. Each guard goes to look once for each. A test holds every level of the first two acts to having none of it. Only men who stand at a post are missed: one who walks a round is not expected anywhere.
- **P3.** Favours (`FavoursDef`, `GameSim.Favours.cs`): C, or the D-pad's left. Nine of them, each tested, with the list, the wait, the count and the refusals. A tap goes to whatever is most particular about what is looked at: a man or a machine before a door, a door before a room. One that arrives too late is given back. `FavoursDef.Never` names whoever an objective is about, so a partner never finishes one. The refusals are on the radio in words only: there are no clips for them yet.
- **A smoke run takes about 40 s while the suite has every core,** and looks hung. It is not. This may be what the old "smoke runs that hung" were.
- **P4.** The MOCKINGBIRD (radio spoofer) sends whoever is looked at to the level's pad furthest from the player, in another room; each falls for it once, and a call that comes to nothing isn't spent. The LONG EAR (distance microphone) hears a man up to 35 m off while he is kept in the middle of the view; what was heard is kept if he is lost. `ObjectiveKind.Listen` fails if he goes down unheard.
- **Found on the way:** a man with no round of his own never went back after looking at something; he stayed where his search ended. He goes back now in Act Three, and after the spoofer. The older acts were passed as they are, so nothing changes there.
- **P5.** The drone tank is HAVEN's drone gun on tracks. Its plate stops bullets, blasts hurt it, and a pulse stops it for 10 s. Having seen the player it tells the guards near it.
- **P6.** Grapples are marked points with a blue cross: look, press Use. They need no tool and go one way. A test walks the bay to show that none strands the player.
- **P7.** The yard, west of the first deck: the tank, a ledge with a grapple up and one back, a dark store, two lockers, a telephone, a man worth listening to. Stills looked at: the tank, both tools in the hand, the list of favours, the lights put out by one, the line in the air, the marks (brightened after the first look), the lockers, the listening prompt.

## Feedback

## Result

Built 1 Jan 2027, unattended; Gavin is to play it with R62 and R64, in `--bay proving`. 0 warnings; 5,815 tests pass and one is skipped by design. What nobody has seen move or heard is listed in the handover. Judgement calls are D-661 to D-670.
