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

**First play, 1 Jan 2027.** Gavin's words, and what was done.

| Said | Kind | Done |
|---|---|---|
| "the guards feel insanely perceptive, like they spot me anywhere, i cant even get a listening test in on the radio as he sees me across the room as do the two across the room before him" | Bug, in the bay | The senses are those of Acts One and Two, but the bay gave nowhere to hide: every room was lit evenly above the level at which the player counts as fully lit, two men looked straight down the deck, the man at the post faced the door, and the tank told everybody. Rooms are dim between their lamps now (0.5 → 0.18), a wall screens the first deck, the men by the swords and in the yard look elsewhere, and the man to listen to has a room of his own west of the gallery, with a crate to crouch behind (D-676). Tests listen to him through to the end on every difficulty with nobody the wiser |
| "favour calling feels quite awkward on the keys, can pressing c bring up the menu, or it brings up a wheel of options you move the mouse to choose from instead graphically, numbers dont feel good in the fingers" | Design | A wheel (D-677). Hold C, move the mouse to one, let go: asked. Or tap C and the wheel stays; click, or C again, asks, and the right button puts it away. No number keys |
| "carrying a body felt ok, but ideally itd just hide when carrying vs drag about, and then dump when you drop it or put in locker, speed comes back" | Design | Done so (D-678): out of sight and unfindable while carried, laid in front of the player when put down. Speed while carrying is still 0.45 of usual |
| "grapple and tanks felt about right" | Passed | |

Stills looked at: the new rooms, the wheel, a body before, during and after being carried. Not seen: the wheel with one picked out, a body going into a locker.

## Result

Built 1 Jan 2027, unattended; Gavin is to play it with R62 and R64, in `--bay proving`. 0 warnings; 5,815 tests pass and one is skipped by design. What nobody has seen move or heard is listed in the handover. Judgement calls are D-661 to D-670.
