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

### Decisions to log (play-test of 24 Dec 2026)

| Question | Decision | Why |
|---|---|---|
| What is the "tranq gun"? | The Nightcap: a stun device shaped like a pocket telephone. One use, back after 30 s, reach 5 m, puts down anyone whether or not he has seen you. It counts as a knock-out (Gavin) | His "taser... to justify a recharge"; "taser" is a trade name, so it has its own |
| What is the jammer? | The Blinker: shaped like a pager, pointed and triggered, blinds one camera for 15 s, back after 30 s, reach 22 m | His numbers. The older jammer gadget (hold Use within 6 m, 30 s) is untouched and other levels keep it |
| A use that hits nothing | Is given back at once, with a line saying why | Thirty seconds lost to a missed click teaches nothing |
| How does a recharging tool work in the engine? | `WeaponDefinition.RechargeSeconds`: a tool's one use comes back by itself, in or out of the hand | General; the kettle and the camera are unchanged (0) |
| How are some things issued on one clearance and found on another? | `LoadoutItem.Upto` and `.Drop`: issued up to a clearance; above it, an item in the level is the same thing, and it is taken out of the level where it was issued | General, and the level file says it in one line |
| How does the Chief hand over the card? | `MissionDef.Handovers`: stand within 3.2 m of her in her room, in sight, and it happens once. No prompt | "Walk in and speak to her"; a prompt would be one more thing to find |
| Is her door locked? | No. Her floor is still off limits and its guard still stands at her door | His "no stealing it from a locked office" |
| Where does the stacks' camera look now? | South down the west side of the floor, from a post in the north-west corner | It must not see the reader. This way it shapes the approach: the east side is clear |
| A third camera | At the west end of the corridor below stairs, looking east: it covers the surveillance room's door and the boiler's | The tapes want a camera worth blinding on the way; the fuse board also puts it out |
| How wide and long is the grid's clear lane? | Curtains 2 m wide in a 5 m cage, sliding 2.6 m in 6 s: each side is clear for a little under half of every turn | "Time movement past them". A first guess, and on the easy side |
| What does a torch mean? | A light with the guard's own clear cone and range, lighting whoever is in it. No new rule of sight | "Rooms and portals are the single source": the torch shows what the rays already do, and being lit is already what makes you seen |
| Who carries a torch? | The seven who walk rounds. The three who sit (night desk, duty room, surveillance room) do not | A sat man with a torch on would light his own desk for ever |
| How are the night staff made less sharp? | `MissionDef.Senses`, laid over the guard tuning for this mission only: numbers in the feedback table, row 8 | Named, per mission, and no other level changes |
| The microphone fix | Footsteps under a holding cover are not passed to microphones, in every level | The same reason they are not passed to guards (EMBASSY's and TRAIN's notes) |
| Whose voice has a woman? | "w" for any woman by her outfit's build, "m" for Marsh, "e" for the Chief, all from one public-domain speaker by pace and pitch | One model is about 60 MB of nothing shipped and 180 clips; three would be three times the clips |
| What does the Chief look like? | Outfit `chief`: the green jacket the typist wears, brown hair, the second woman's face | `LOOKS.md` gives her no look for this mission. A placeholder: she wants her own |
| What rewrites the tapes? | A new device kind, `Recorder`: hold Use for the time it names, once | The same shape as SAFEHOUSE's stove |
| The theme's key and pace | G minor, 132, swung, no drum kit | Every other theme is in D or A; BARRACKS is the only other one with a swing and is slow |
## Progress log

- **P0, P1** (`aedd9bc`): engine rules; the house, stairs, shaft; a first stacks with tiers over one another, which the checker refused (portals overlapping on an edge). Rebuilt stepped.
- **P2** (`70a744a`): people, mission, textures, theme, voices; rule tests; the scripted run. Found on the way: the bot was caught by a camera in the Chief's corridor on one clearance and not the others, by timing alone. Taken out (see decisions).
- **P3** (this commit): dressing (about 100 more pieces), windows and floating checks held, stills, the site photo, a rounds test.
- **Play-test fixes** (branch `pt-archive`): everything in the feedback table below; tests in `ArchiveFeedbackTests`; the whole-mission run now crosses the live grid by timing, uses the Blinker twice and visits the roof and the surveillance room.

## Feedback

### Play-test of 24 Dec 2026

Gavin played it and gave these notes, in his words. Two more in the same message (a story dossier that unfolds as the game is played, and hiding the daytime demo rig with THE STORY in its place) belong to another round and are not here.

| # | His words | Kind | What happened |
|---|---|---|---|
| 1 | "Generally the Archives mission plays out fine, with some adjustments needed, music could afford to be a bit jazzier/boppier maybe, but its OK. Theyre all beginning to sound a little too similar vs riffing on different variants of it so be carefulk with further tracks not to just use exact riff/feel as before levels" | Design change | The theme is rewritten (`Music.Archive.cs`): 132 beats a minute with the quavers swung, in G minor, finger snaps and a shaker with no drum kit, a bouncing plucked bass, an organ jabbing off the beat, and the motif whistled at twice the other themes' pace with a run up the chord in answer. Hunted, the bass walks, a ride and bongos come in and the organ holds. What differs from each other theme is in the file's heading. **Not heard.** |
| 2 | "We really need a tranq gun or something like that, guards get you too easily, that or the talk out of it once or twice is a thing" | Design change | The Nightcap: a stun device that puts whoever is in front of it (5 m, about 20° either side) to sleep, seen coming or not. Being walked back once on Agent and Marsh's vouch are both kept. |
| 3 | "The chief should give you her card with a voice line, something like you did't get this from me, and you werent' here if anyone asks me" | Design change | The Chief (Ellery) sits at her desk on the second floor. Come within about three metres of her and she says "You did not get this from me. And if anyone asks, you were never here." and the red card is yours. Her door is no longer locked; the key in Marsh's desk and the card on the desk are gone. His answer to how: "Walk in and speak to her". |
| 4 | "The camera clearing option sounds like a cool objective, wipe surveillance footage. There should be a temporary jamming device that disables a camera you aim it at for like 15 seconds or so. There shoudl be a surveillance room where you can rewrite camera evidence as an objective" | New, asked for now | The Blinker blinds the camera it is pointed at (22 m, about 14° either side) for 15 s. A surveillance room below stairs (`b.watch`): a wall of monitors, a recorder, a guard sat watching with his back to the door. Holding Use at the recorder for 6 s wipes the tapes. It is an objective on Covert only (his answer: "Covert only"). A third camera watches the corridor outside it. |
| 5 | "The alarm to the cage tripped when i used the card, that's quite confusing. I think it doesnt do that" | Bug | Cause: the stacks' camera was placed to watch the cage's door, so it saw anyone stood at the reader and rang the alarm within a second. The card and the door ring nothing. The camera now stands in the north-west corner and looks south down the west side of the floor; the east side is its blind side. Test `UsingTheCardAtTheCage_RingsNothing` fails with the camera where it was. |
| 6 | "The laser grid was pretty much impossible to cross, and once across you cant open the safe in any area without the laser crossing and tripping on you whilst you do it. Maybe it's just a couple of grids moving back/forth and not on the ground/horizontally. Time movement past them, clear room at safe beyond" | Design change | The grid is two curtains of five upright beams each, floor to head height, sliding from one side of the cage to the other and back every 6 s, half a turn out of step. Nothing lies along the floor. There is a strip to wait in between them, and past the second no beam comes: the cabinet and the reading stand are in the clear. A scripted player goes in, reads the file and comes out by timing alone in 17 s. |
| 7 | "The roof looks weird, maybe some towers beyond that look morelike a rooftop area. Maybe in secret/covert, you get a dead drop with tranq and jammer up here as an objective, agent you just begin with it" | Design change | The roof has a motor house by the hatch, three chimney stacks with pots, a water tank on legs, a ventilator cowl, duckboards and an aerial mast with a red lamp; beyond the parapet ten buildings stand on three sides and two towers over them, a few windows lit. On Agent the Nightcap and the Blinker are issued. On Secret and Covert they are in a tin behind the chimney, and collecting them is the first objective. |
| 8 | "Guards and torch extents will be needed so you know when/where they will see you. They should also be a bit less prone to hear/see you at periphery, its more stay out oftheir vision, dont make too much noise and youre Ok. theyre quite vigilant currently" | Design change, tuning | Every guard who walks a round carries a torch. Its cone is as wide as he sees clearly (36° either side) and as long as he sees at all (14 m), from where his eyes are. It is a real light: stood in it you are lit, and so seen sooner and from further; beside it in the dark you are not. Senses for this mission: sight 30 m to 14 m, clear view 45° to 36°, edge of view 80° to 62° and three times slower there, footsteps carry 0.6 as far (a walk 3 m to 1.8 m, a run 8 m to 4.8 m). All first guesses. |
| 9 | "The mission actually looks fairly decent, some better/more dynamic lighting in the stacks room would help I think" | Design change | The hall's own light is lower and what there is comes in pools: a hard white work light in the cage, amber bulkheads low on the tiers' walls, the green desk lamps, and three torches moving through it. |
| 10 | "Maybe infinite ammo but recharge time on both tranq/jam devices so you cant run out of ammo but you cant spam it too. Like 30 sec recharge or so? Tranq gun could be a taser i guess to justify it being a recharge time, maybe the camera jammer is a device issued prior with notes by the gadgets guy, a joke about how he uses it in the company toilets just in case they're watching possibly for the comic relief" | Design change | Both never run out and take 30 s to be ready again (`WeaponDefinition.RechargeSeconds`). A use that finds nothing to work on is given back. Quill's slip in the dossier issues them, with the joke. |
| 11 | "Thebackside of concrete cage should have some thickness like a wall, not a 2d plane like currently" | Bug | The wall behind the cabinets is 0.3 m thick: the floor's south piece starts that far back and the side pieces run past the cage's corner, so the wall has an end. |
| 12 | "The cricket felt awkward, it should be thrown at a spot and distract, you can go and pick it up again later and reuse if needed but generally itll distract for a bit so you dont go grab it immediately, it makes a whistling noise when it lands to signal its working" | Design change | It is thrown (about nine metres on the flat), bounces to a stop, whistles, chirps for 12 s and sends the nearest free guard to look. It is drawn where it lies. Walk over it after it has lain two seconds and it is back in the hand. |
| 13 | "Marsh/the womans lines should acutally speak. Killing marsh auto fails you just as any other person in the registry would" | New, bug | A woman's voice model was added (`en_US-kristin-medium`, public domain, in `THIRD-PARTY-NOTICES.md`): one voice for any woman, Marsh's own, and the Chief's. Marsh's vouch is spoken where it was only text. The women of the night staff, the typist and EMBASSY's women now have clips. Killing anyone in the building fails "Kill nobody", which ends any chance of completing the mission: this was already so, and now has a test for Marsh, the Chief, the typist and a guard. |
| 14 | "The guards currently on ground act a bit weird when youre around and begin seaching around you even if youre not hostile and get weird, they sohuld be chill on lower levels unless youre hostiling/gun out etc. Stungun and cmaera jammer look like phones and a pager so they dont alert the guards if you jhave those out at the ready if youre in an OK area to be in" | Bug | Cause: the hall has a microphone, and a microphone sent the nearest guard to look at every footstep, cover or no cover. Footsteps under a cover that holds are now nothing to a microphone, as they already were to a guard's ears (every level). Test `SomeoneWorkingLate_RunningAboutTheHall_BringsNobodyToLook` fails without it. The Nightcap is modelled as a pocket telephone and the Blinker as a pager; neither counts as a weapon out. |
| 15 | "The tiny doors should look more like a vent vs a small metal door" | Design change | The book lift's hatches are faced with a louvred grille (`vent_grille`). The two that stand open have their grilles off, leant beside them. |

### Seen in stills after the fixes (426×240, guards frozen)

- The roof looking west: the parapet, chimney stacks with caps, the motor house, and buildings beyond on every side with a scatter of lit windows. It reads as a roof in a town. It is dark.
- The dead drop: a tin by the chimney with the two pick-ups beside it, the skyline behind.
- The grid through the open cage door: upright red beams in two ranks, the cabinets beyond them.
- The cage's back wall from the south-west: a wall with an end face a foot thick, mesh running into it, a torch's pool on it.
- A torch in the first-floor corridor: the guard at the far end, the walls and the runner lit in a cone towards the camera. (At the first brightness tried nothing could be seen; the colour was raised 3.4 times and the light given a quarter more range than his sight.)
- The stacks from the top tier north: darker than before, the cage bright in the middle, a guard on the east tier with his torch on the shelves.
- The post room's ventilator standing open with its grille leant beside it, and Hask's office's shut one: a louvred grille in a frame. Both rooms are dark.
- The Chief at her desk, lamp on.
- The surveillance room: the monitor wall, the console under it, the recorder.

### Not seen or heard after the fixes

- **Nothing moving:** a torch sweeping as a guard walks, the curtains sliding, the cricket in flight or lying, a guard going down to the Nightcap, a camera going blind, the Chief speaking.
- **Nothing heard:** the new theme, calm or tense; the whistle, chirp and buzz; any of the 180 or so new clips in the women's voices (they were made and are the right length; nobody has listened to one).
- The Nightcap and the Blinker in the hand: a still from a fixed view does not draw the hand.
- The dossier's pages with the longer order and Quill's longer slip (the layout tests pass with them).
- The seated guard in the surveillance room; the roof's mast and tank; the third camera.

### Known, not done

- **The whole-mission run is still made with the night staff away.** It now crosses the live grid by timing, blinds two cameras with the Blinker, climbs to the roof and wipes the tapes, so it says more than it did; it still says nothing about the guards.
- There is no gauge for the 30 seconds: the screen says so when a device is used, and the count beside it shows 0 then 1.
- Cameras do not show where they look. Only the guards' torches do.
- A torch does not light the man holding it, and no torch is drawn in his hand.
- The Nightcap works on anyone, Marsh and the Chief included; it counts as harming a civilian.
- The Chief wears a placeholder (the typist's jacket, other hair). She has one line and no small talk.
- Senses, the curtain's timing, the recharge and the devices' reach are all first guesses. The grid is probably on the easy side now.
- The man in the surveillance room sits with the recorder at the edge of his view, 4 m off: on Covert he has to be drawn out with the cricket. Nobody has tried it.
### His answers to three choices (24 Dec 2026)

- The stun device on Covert: "Counts as a knock-out". It breaks "nobody knocked out"; the Blinker and the cricket are the Covert tools.
- The tapes objective: "Covert only".
- The Chief's card: "Walk in and speak to her".
## Result

Waiting for Gavin to play it. Start with the lift from the post room and the main stair: they are the two ways the level is meant to be read.
