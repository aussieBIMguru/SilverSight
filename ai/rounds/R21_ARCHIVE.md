# R21: ARCHIVE

*Started 24 Dec 2026 · Milestone M11 (mission 6) · Unattended · Status: Play-test*

## Goal

Case 6 on the desk is playable: the Registry at night, in at the front as staff working late, down to the stacks, the WARDEN file read in its cage, and out again with nobody hurt. A base level, as VIENNA, SAFEHOUSE and EMBASSY were: walkable, completable, peopled, tested. Balance is a guess.

## Settled questions

From [`proposals/ARCHIVE_OPTIONS.md`](../proposals/ARCHIVE_OPTIONS.md), "Settled with Gavin, 24 Dec 2026". His words first: "Can we sort of combine the office environment before the archives in a longer level, so option A front end, option B back end?"

| Question | Answer | By |
|---|---|---|
| The join | The stacks are below the house. A guarded stair from the dead files and the book lift's shaft go down into them | Gavin |
| The office | All five floors as drawn in option A | Gavin |
| The file | In a mesh cage in the middle of the stacks hall, with the laser grid inside it | Gavin |
| The way out | Back up and out the front, signed out at the night desk | Gavin |
| Caught | On Agent the first guard walks you back to the night desk; a second time, or any alarm, fails it. Secret and Covert fail at once | Gavin |
| Kit | No gun. Hands, the data copier, one gadget to draw a guard away | Gavin |
| Cover | Ground and first floor only, as staff working late | Gavin |
| The grid | A moving pattern you can walk, and a switch that puts it out for a few seconds | Gavin |
| Length | One level; once you have been down, the book lift and back stair open from the inside for the way back | Gavin |
| Marsh | Seen at her desk, working late. She covers for you once if a guard follows you to the first floor | Gavin |
| When | Build it now, unattended, as a base level | Gavin |

## In scope

The level, its mission on three clearances, the engine rules it needs, its people and their looks, textures, theme, dossier, site photo, tests.

## Out of scope

Balance. A second pass on looks. Anything in `STORY.md`, `CAMPAIGN.md` or `LOOKS.md` (not edited; see "Decisions to log").

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Engine rules: escort, guards who never fire, the cricket, a breaker that restores itself | Each has a test | Done |
| P1 | The house, the stairs, the shaft, the stacks, the cage | Builds with no problems; the checker passes | Done |
| P2 | People, mission, textures, theme, voices | A scripted player completes it on each clearance | Done |
| P3 | Dressing, stills, site photo, case 6 | Seen on screen or listed as not seen | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the main session, as asked)

## What was built

**The place.** `--bay archive`, or case 6 on the desk. 266 rooms (most of them stair treads and doorways), 317 props, 55 lamps.

- **The street:** the front of the house, the door, railings, a lamp. It starts and ends here.
- **The house, 30 m by 18 m, five floors.** Each of three floors has three rooms across the front and a corridor behind.
  - Ground: the public counter, the hall with the night desk, the post room.
  - First: the typing pool, Marsh's room, Hask's office.
  - Second: the reading room, the card index, the Chief's office (locked; the key is beside Marsh's desk).
  - Below: the boiler and stores (the fuse board), the dead files, the duty room (the grid's switch), and a lobby at the head of the stair down.
  - Roof: reached from the lift's top. A skylight, stacks, a tank. Nothing to do there.
- **Stairs.** The main stair, ground to second. The cellar stair, from a staff door off the ground corridor. The back stair, below stairs to the second floor, whose doors have no handle on the corridor side: the way back up, not down. The stair to the stacks, from the lobby.
- **The book lift's shaft:** six cells up the outside of the east wall, one to a floor, a ladder from each to the next, a crawl-size hatch from each into the house. The post room's hatch and the stacks' are open; the duty room's, Hask's and the Chief's open from the shaft only. So the shaft is the unwatched way down, and the way into the Chief's office without her key.
- **The stacks:** one hall under the house and the street, nearly nine metres high, stepped. The floor in the middle with the cage on it; the middle tier round three sides, a storey up; the top tier round that, another storey up. Each tier looks over a rail at the one below, so the cage is in sight from all of them. An iron stair behind the south wall joins the three.
- **The cage:** mesh to east and west, a concrete pier with the card door on the north, cabinets against the south. Inside, five beams: one that switches on and off across the door, one to duck, one to step over, and two that sweep together across the cabinet's front and apart again (7 s). A camera on a post watches the door.

**The mission.**

| Clearance | Objectives |
|---|---|
| Agent | Read the WARDEN file; kill nobody; ring no alarm; be caught no more than once; leave by the front |
| Secret Agent | adds: copy the duty log (the copier on the registry terminal in Marsh's room, 20 s); being caught once fails |
| Covert Agent | adds: nobody knocked out |

- You carry the Clockwork Cricket and the data copier. No gun.
- The shelf mark (card index) opens the cabinet at once (2.5 s); without it the cabinet is a three-number dial.
- The Chief's card (her office) opens the cage.
- The duty room's switch puts the grid out for 60 s. The fuse board in the boiler room puts out the grid and both cameras for 60 s.
- Target time 420 s, a guess.

**People.** Nine night staff in dark blue, men and women: one sat at the night desk, one each walking the ground, first and second floors, one on watch in the lobby who walks to the duty room for his tea, one sat in the duty room, and one on each tier of the stacks. Marsh at her desk (teal blouse and skirt, red hair). A clerk sorting post and a typist, which is why someone working late is nothing odd. Marsh and the two late workers have small talk.

**Engine rules added**, each small and general, each with a test. Every number is a first guess.

| Rule | Where | What |
|---|---|---|
| Escort | `MissionDef.Escort` (`EscortDef`), `Guards.Escort.cs`, `GameSim.Escort.cs` | Where a mission has one, nobody fires. A guard who is sure of you runs at you; within 1.7 m you are caught: counted, the clock charged 40 s, everyone stood down and the alarm off, and you are stood at the named pad |
| Caught | `AvoidRule.Caught` with `Allowed` | Fails when you have been caught more often than the clearance allows: 1, 0, 0 here |
| Voucher | `EscortDef.Voucher` | Caught within 7 m of the named person, on their floor, the first time: they speak, everyone stands down, nothing is counted |
| A breaker that restores itself | `DeviceDef.RestoreSeconds` | Cut, it comes back by itself after that many seconds |
| The Clockwork Cricket | `Arsenal.Cricket`, `GameSim.Escort.cs` | A tool: set down with the trigger, silent 4 s, then chirps for 8 s (heard to 16 m) and the nearest free guard is sent to look. One use |
| `PlayerBody.Place` | | Stands the player somewhere else, for the walk back |

Not needed after all: a "low crawl shaft" rule. A hatch 1.15 m high already makes you crouch, and you cannot stand until there is room. "Shortcuts opening" is the existing one-way door.

**Also:** 11 textures (card index, box files, a brass plate, the blue uniform, cap and cloth, Marsh's blouse, cloth, face and two hair pieces); three outfits (`registry`, `registry_woman`, `marsh`); the theme (a pendulum, a plucked bass, the motif on a musical box; wound tighter when sought); a held model for the cricket; one radio line voiced; `assets/photos/archive.png`.

## Short of what was asked

- **Being walked back is a cut, not a walk.** You are stood at the desk in one step. No fade, no escort beside you.
- **The cricket is not drawn** once it is set down, and its chirp borrows the decoder's sound.
- **No guard carries a torch.** The plan's "a guard with a torch walking them in turn" is a guard walking.
- **The stacks are stepped, not stacked.** A room's edge holds one opening at a height, so three tiers over one another could not each look into the nave. Terraces can. It is not the "twelve aisles on three iron tiers" of option B's drawing.
- **The cage's north and south sides are concrete piers to the roof**, not mesh: a door needs a wall to be in, and the checker will not have cabinets against a fence.
- **The fire escape is not built**, and the skylight is not a way in. The roof is reachable and has nothing to do on it.
- **The shaft climbs at a slant**, a cell to a floor, not straight up: one ladder cannot share an edge with the hatch below it.
- **The whole-mission run is with the guards absent.** It shows every errand can be done in order on each clearance (118 s to 131 s at a run). No bot has beaten the night staff.
- **Marsh's cover** works when a guard reaches you near her. She does not turn, stand or look up.
- **Signing out** is walking out of the front door. There is no book to use.
- **Microphones** have a red light beside each, and send a guard as they always did. Nothing tells you one has heard you.
- **Women's lines have no voice** (there is no woman's voice model): Marsh, the typist and the women of the night staff show as text.

## Tests

1732 pass, 1 skipped by design; `.\dev.ps1 check` is green. New: `ArchiveTests` (1), `ArchivePlayTests` (5), `ArchiveRuleTests` (15 cases), and ARCHIVE added to `FloatingThingsTests` (asserted), `WindowsClearTests` (asserted), `SolidThingsTests`, `BadgeTests` and `DossierLayoutTests`.

- The level builds with no problems; the checker, the lock check and the mission find nothing wrong.
- Every floor is joined to the next by a stair a walker can find, and the back stair goes all the way up.
- The lift: in at the post room on hands and knees, down two ladders to the stacks, up four to the Chief's office; her hatch has no handle on the office side.
- The cover holds on the ground and first floors and nowhere else (five places).
- A guard who finds you upstairs warns you, then comes for you, and you are stood at the night desk: nobody fires, no alarm, no harm. Forgiven once on Agent; a second time fails. Once fails on Secret and Covert.
- Marsh speaks for you once, in her room; not twice, and not from a floor away.
- A beam touched rings the alarm and fails the mission and hurts nobody; crouched, you go under the high one.
- Each switch puts the whole grid out for 60 s and it comes back.
- The cricket brings a guard to it after four seconds and runs down.
- The night staff walk their rounds (every post reached in 200 s), the two sat down stay sat, and nobody looks twice at someone stood in the hall.
- The whole mission on each clearance, by a scripted player with the guards absent and the grid and cameras live.

## Seen on screen (stills, 426×240)

The street front and door; the counter; the hall with the night desk and its guard; the typing pool; Marsh at her desk; the card index; the Chief's office; the duty room with its guard; the top tier looking down at the cage; the middle tier; the floor with a guard and the cage; inside the cage with the grid lit; the dossier's first spread.

## Not seen or heard

- Anything moving: a guard coming for you, the walk back, Marsh's line, the beams sweeping or switching, the grid going out and coming back, a ladder climbed by hand, the cricket.
- The theme, calm or tense. The radio line.
- The post room, Hask's office, the reading room, the dead files, the boiler room, the lobby, the roof, the first-floor corridor, the lift's cells and hatches from inside: stills were taken of all but the cells and were not all looked at.
- The cricket in the hand. The dossier's later spreads, the site photograph in it (added after the dossier still was taken), and case 6's folder on the desk.
- Nobody has played it.

## Decisions to log

| Question | Decision | Why |
|---|---|---|
| How are three tiers built when a room's edge holds one opening at a height? | Stepped back like a theatre: floor, middle tier round three sides, top tier round that | Each tier still looks down on the cage, which was the point of option B |
| What is "walked back to the night desk"? | Counted, 40 s on the clock, everyone stood down and the alarm off, the player placed at a pad in the hall | Smallest thing that is the rule he chose. A real walk is a scripted sequence the engine has not got |
| What catches you? | A guard who has seen you for what you are, within 1.7 m | "Catch" needs him to reach you; spotted across the hall is a chase, not a catch |
| Does a warning come first? | Yes: ARCHIVE uses the crowd cover, so off limits and unarmed you are told to go back, once per guard, before he is sure | These are colleagues. And it is the rule EMBASSY already taught |
| What does "any alarm fails" cover? | The grid and the two cameras. The level has no alarm buttons, so a guard never rings one | Otherwise being seen once would also be an alarm, and "walked out once" could never happen |
| Where are the cameras? | Only where you may not be: the lobby and the cage's door. One planned for the Chief's corridor was taken out | A camera does not know staff from intruder; one in a room you are allowed in would be a trap |
| How long is "a few seconds" for the grid's switch? | 60 s | The duty room and the fuse board are two floors and a hall from the cage. Less could not be used |
| What is the gadget? | The Clockwork Cricket: set down, chirps after 4 s, draws the nearest guard | Quill's manner; needs nothing new but a timer and a noise |
| What does Marsh look like? | Teal blouse and skirt, red hair in a bob, pale | `LOOKS.md` says "her own colour, red hair". Its third question (should she be seen) is answered by Gavin's "seen at her desk". `LOOKS.md` and `STORY.md` are not edited |
| What opens the cabinet? | The shelf mark at once; without it, three numbers by ear | The card index gets a purpose and is still optional |
| Fall damage | Off in this level | A slip on the lift's ladders would otherwise be a death with nothing to learn |

## Progress log

- **P0, P1** (`aedd9bc`): engine rules; the house, stairs, shaft; a first stacks with tiers over one another, which the checker refused (portals overlapping on an edge). Rebuilt stepped.
- **P2** (`70a744a`): people, mission, textures, theme, voices; rule tests; the scripted run. Found on the way: the bot was caught by a camera in the Chief's corridor on one clearance and not the others, by timing alone. Taken out (see decisions).
- **P3** (this commit): dressing (about 100 more pieces), windows and floating checks held, stills, the site photo, a rounds test.

## Feedback

None yet.

## Result

Waiting for Gavin to play it. Start with the lift from the post room and the main stair: they are the two ways the level is meant to be read.
