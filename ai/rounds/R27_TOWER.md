# R27: TOWER

*Started 24 Dec 2026 · Milestone M11 (mission 11, new) · Unattended · Status: Play-test*

## Goal

Case 11 on the desk is playable: a city office tower at night, entered by the roof and left by the street, one way down each floor, quiet at the top and a fight at the bottom. And the campaign is fourteen, with TOWER as 11 and a place kept for CAVES as 12. A base level, as SHIPYARD and JUNGLE were: walkable, completable on each clearance, peopled, tested. Balance is a guess, and so are its looks: it is for the hostile review of levels 7 on.

## Settled questions

From [`proposals/BLACKSITE_OBSERVATORY_SETTLED.md`](../proposals/BLACKSITE_OBSERVATORY_SETTLED.md), section TOWER. Gavin: "maybe we add a level after observatory, an office tower where we hunt down the location of the base of operations vs just going right to it? TOWER".

| Question | Answer | By |
|---|---|---|
| Count | Thirteen missions, nothing cut; then fourteen, when CAVES was added the same day | Gavin |
| Story hook | Ellery gives a name, not a place: Calder & Voss Mineral Survey | Gavin |
| Shape | "Roof down to the street (Recommended)": one way down each floor | Gavin |
| Style | "Quiet top, loud bottom (Recommended)" | Gavin |

`CAMPAIGN.md` row 11 is used as written: Agent, find where the money goes and reach the street; Secret adds, copy the partners' ledger; Covert adds, leave the cleaners unharmed and ring no alarm before you have it.

## In scope

The level, its mission on three clearances, the two small engine rules it needs, its people and their looks, its theme, radio lines and their clips, the story's page for mission 11, the renumbering of the campaign to fourteen, tests.

## Out of scope

Balance. New textures (none were drawn: see "Short of what was asked"). CAVES itself. `STORY.md`, `CAMPAIGN.md`, HANDOVER, KICKOFF, BACKLOG and DECISIONS (not edited).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The campaign is fourteen | The desk, the ladder, the story folder and every count say so; tests pass | Done |
| P1 | The building: roof, five floors, two stairs that take turns, the street | Builds with no problems; the checker passes; one way down is proved | Done |
| P2 | People, the mission, the trip and the parties | The whole mission is done on each clearance by a scripted player | Done |
| P3 | Looks and sound: furniture, outfits, theme, clips, story page | Seen in stills; clips made | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS, KICKOFF and BACKLOG are current (left to the session that merges this)

## What was built

### The campaign is fourteen (job 1)

- `Cases.Campaign`: 11 Tower (built), 12 Caves ("A beach at night, then caverns under the volcano", no level yet), 13 Lair, 14 Countdown. Rows 9 and 10 are untouched.
- `StoryProgress.Missions` is 14. Everything in the story folder that counted to twelve counts from it: the tabs, the cover's "Cases closed: n of 14", and whoever is behind it all, who is named when the last mission is closed (`After(StoryProgress.Missions)`, not `After(12)`).
- The desk and the personnel card read the count from `Cases.Campaign.Count` ("0/14", "n of 14") instead of a written 12.
- `StoryBook.Cases.cs`: the list of written pages has one line a mission now, so the three levels being built at once each change their own line. Mission 12 (CAVES) has the same empty page the other unwritten missions have: a locked tab "CASE 12", and "Not yet written up." once closed.
- The case ladder needed nothing: it works from the list's length.
- **Save files.** A save keeps each case under `case.NN`. `case.11` and `case.12` used to be Lair and Countdown, which had no levels, so no save can hold anything under them: nothing is migrated.

### The level (job 2)

`src/SilverSight.Sim/Levels/Tower.cs` (the building), `Tower.Furnish.cs` (what stands in it and the things the mission is about), `Tower.People.cs` (guards, cleaners, parties, the mission).

- **The building** is 34 m by 14 m, five floors of 3.6 m and the roof at 18 m. Each floor is a stairwell at either end and three rooms in a row between them, with a small room or two behind.
- **One way down.** The two stairs take turns, as SAFEHOUSE's do. West stair: roof to penthouse, executive to records, trading to lobby. East stair: penthouse to executive, records to trading. So every floor is crossed end to end through all three of its rooms, and the doors between the rooms are offset so no floor is a straight line. The lifts are steel doors in the wall, shut for the night.
- **The floors.** Penthouse: a lounge and bar, the boardroom, the chairman's office and private room. Executive: the partners' office, the secretaries, a waiting room. Records: a reading room, the stacks with the guard room behind them, the strongroom. Trading: three rooms of desks and screens with glass that breaks, a server room, a kitchen. Lobby: the night desk, the hall, the doors to the street.
- **What you came for** is in the strongroom's safe (`tower.survey`). The slip with its combination is on a partner's desk on the floor above, on the way. With the slip the safe opens at once; without it, it is cracked on the dial as any safe is.
- **The trip.** As the safe gives up the file the alarm rings, the screen says "THE BUILDING IS LOCKED DOWN: THEY ARE COMING UP THE STAIRS", and the first party sets out.
- **Parties** (`MissionDef.Parties`), 15 men in dark blue and helmets: four up from the trading floor as the safe opens; four from the lobby 25 s later; four in from the street as you reach the trading floor; three more at the street door as you reach the lobby.
- **On duty from the start**, 14 of the firm's own guards in dark blazers: one on the roof, two in the penthouse, three on the executive floor (one the night officer), four on the records floor (one in the guard room), two on the trading floor, two in the lobby.
- **Cleaners**, three, one a floor at the top, each walking between two jobs.
- **The guard room** on the records floor has a rifle, a shotgun and body armour.
- **Mission.** Loadout: the silenced pistol and a knife; the copier. Radio: the ordinary voice, three lines as you go and one for each thing done.
- **Hidden evidence:** a cancelled cheque (`tower.cheque`) on the side table under the chairman's picture.
- **Theme:** `Music.Tower.cs`. In five, in F minor, an electric piano, a plucked bass and a clock; hunted, the bass runs in quavers under a chattering cymbal. Nothing else in the game is in five.
- **The city** outside: thirteen towers as scenery, seen from every window and the roof.

## Engine rules added

Both are general, small, and in files JUNGLE's play-test fixes made (`AlliesDef.cs`, `GameSim.Parties.cs`).

- `PartyDef.Alarm`: the alarm rings as the party sets out, and its call is shown even if none of its men is left to send. Test: `OpeningTheSafe_TripsTheBuilding_...`.
- `PartyDef.Heights`: for floors one over another, the lowest and highest the player's feet may be for the box to count. **The PRISON fork has made the same field with the same words** (seen in the main checkout's working tree), so the two should merge as one. Test: `ThePartiesBelow_WaitForThePlayerToReachTheirFloor_...`.

## Seen and heard

Seen in stills (`artifacts/tower-*.png`, guards frozen, taken before the top floors' lamps were turned up a little):

- **The roof** from where the mission starts: felt underfoot, steel plant housings to either side, a guard a long way off, and four of the city's towers against a dull red sky with their windows lit.
- **The lounge** (penthouse): red carpet, panelled walls, a guard in a dark blazer, and the skyline through both windows. Dim, as meant.
- **The boardroom:** the long table and its chairs under one ceiling light, the partners' portraits on the back wall, a cleaner standing by them.
- **The strongroom:** steel walls, the safe's striped door in the back wall, deed boxes, a steel table, a guard.
- **The trading floor:** tiled floor, two rows of desks with screens on them, a pane of glass behind, green doors, bright.
- **The lobby:** chequered marble, stone walls, the reception desk and the brass plate behind it, bright.
- Through the windows of the penthouse and the executive floor, looking out: neighbouring towers, lit.

Not seen: the street and the building's front from outside (the camera was put inside a wall both times); a stair from inside (the same); the guard room, the stacks, the partners' office from the door, the chairman's desk; the lifts; the armed response's look; glass breaking; anything moving; the dossier's plan and photograph for this level.

Not heard: the theme, calm or hunted. The five radio clips were made by the voice program and not listened to.

Not played by a person. The scripted player walks the whole way down on each clearance with the guards absent.

## Short of what was asked

- **The lifts do not lock; they are never open.** Asked: "lifts that are locked or lock". They are doors drawn on the wall with a brass plate. Nothing on them says LOCKED and nothing changes at the trip but the message.
- **No new textures.** The offices are in the textures there were: damask walls, red carpet, the marble and panel of other levels. No office carpet, no partition, no desk with a screen as one picture, no lift door of its own. The armed response wear the Registry's blue under a steel helmet, and the blazers are the embassy guests' evening suit: there were no contractors' looks on this branch to reuse. Say at the merge if PRISON's or SUMMIT's contractors should be used for the response instead.
- **The whole-mission runs have no guards in them.** As JUNGLE's: they prove the way down and every objective at each clearance, not the fight. Other tests have everyone live (the roof for three minutes; the trip and the parties climbing).
- **Cover is desks.** A desk is 0.78 m: cover crouched, not standing. The trading floor has rows of them and three panes of glass; the lobby has two pillars, a reception desk and planters. Whether that is enough to fight down through is not known.
- **The top floors may be too dark or too light to sneak in.** The lamps are turned down and the rooms are dim; nobody has tried to get past the guards there.
- **Nothing is said aloud by anyone in the building.** No small talk for the cleaners; the guards have the lines every guard has.
- **The story's later pages** (12 to 14) have tabs and no words, as before.

## Known, not done

- A party can be seen arriving if the player is already on its floor: each appears where the level put it. The street's parties appear in the street, which is seen only from the lobby's door.
- A player who goes down without opening the safe still brings the street's parties out, and cannot finish: reaching the street needs everything else done.
- The copier takes twenty seconds on the partners' terminal with a guard walking that room.
- The site photograph and plan in the dossier are whatever the dossier draws for any level; they were not looked at.

## Progress log

- 24 Dec 2026. P0: the campaign to thirteen, then to fourteen with CAVES as an unbuilt 12 when the coordinator said so.
- P1: the building, from SAFEHOUSE's two stairs. The checker and the solid-things test found two doors blocked by furniture on the executive floor; moved.
- P2: people, mission, parties. The trip needed the alarm to ring by itself: `PartyDef.Alarm`. The parties under one another needed a height: `PartyDef.Heights`.
- P3: furniture, four outfits, the theme, five radio clips made with the voice program, the story page, stills.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| R27 | How does taking the file trip the building? | A party marked `Alarm` sets out when the objective is done: the alarm rings by the game's own rule | No new machinery; the Covert rule "no alarm before you have it" lifts in the same step, so it is not broken by it |
| R27 | Covert's line is two things | Two objectives: "Leave the cleaners unharmed" (lasts the whole mission) and "Ring no alarm before you have it" (lifts at the safe) | Each can be kept or broken by itself, and the report says which |
| R27 | Where is the combination? | On a partner's desk on the executive floor, on the only way down | The briefing says "somewhere a partner can find it"; a player who misses it can still crack the safe |
| R27 | The lifts | Drawn shut; never open | A lift that works is a way to skip a floor. One that visibly locks is for the review |
| R27 | The response's look | Registry blue with a steel helmet, as a new outfit `tower_response`; guards `tower_guard`; `cleaner`, `cleaner_woman` | No new textures this round |
| R27 | Who is on the radio? | The ordinary voice, as told. `MissionDef.Handler` is left at its default | STORY does not say who runs Sparrow after SUMMIT |
| Campaign | Old saves | Not migrated | Nothing could be saved under the ids that moved |
| Story | Mission 11's page | Written by Claude, in Marsh's hand for the margin as missions 7 on are | STORY.md gives the mission three lines and says its turn and evidence are Claude's until read |

## Text written by Claude, for Gavin to check

**The desk.** "Tower", "A city office tower at night". "Caves", "A beach at night, then caverns under the volcano" (the coordinator's words).

**Arriving.** "The city. Calder & Voss Mineral Survey", "0210 hours".

**Briefing.**
1. "Calder & Voss Mineral Survey has the top four floors of a tower in the city and has never surveyed anything. It pays for an island. Its books will say which."
2. "You go in from the roof. The top two floors are the partners': a few of the firm's own guards, and the cleaners, who are nobody's enemy. The records are a floor below, in a strongroom. The combination will be somewhere a partner can find it."
3. "Opening that safe will be noticed. The lifts are shut for the night, so the way out is the stairs, and they will be coming up them. The stairs change ends at every floor: to go down you cross the building."

(The first line says "the top four floors"; the firm has all five and the lobby. Say which you want.)

**Notes.**
- Marsh: "The cleaners are Mrs Dunmore's people. I have had the same firm in for the office for years. Do let them finish their shift."
- Quill: "A silenced pistol, and the copier for the partners' ledger if you are asked for it: twenty seconds on their terminal, then bring it away. Their guard room is on the records floor and keeps a rifle and a shotgun. I should call there before you open anything."

**Objectives.** "Find where the money goes"; "Copy the partners' ledger"; "Leave the cleaners unharmed"; "Ring no alarm before you have it"; "Reach the street".

**Radio.**
- On the roof: "You're down. West stair, then through their offices. Quietly, while you can."
- Records floor: "Records floor. The strongroom is at the far end."
- The safe: "That's it. An island. Now get down those stairs."
- The ledger: "The ledger too. Good."
- The lobby: "That's the lobby. The street door is at the far end. Go."

**On screen.** "THE BUILDING IS LOCKED DOWN: THEY ARE COMING UP THE STAIRS"; "MORE OF THEM, FROM THE LOBBY"; "VANS IN THE STREET: THEY ARE COMING IN"; "MORE AT THE STREET DOOR".

**The story folder, mission 11** (`StoryBook.Cases.cs`).
- Account: "The offices of Calder & Voss Mineral Survey entered by the roof, at night. Sparrow left by the street."
- Finding: "Calder & Voss surveys nothing. It buys fuel, cable and concrete, and ships all of it to one island with a mountain on it."
- Marsh's margin: "A survey company with no surveyors. I have filed it under Fiction. O."
- Noted: "The fuel goes out every month. Nothing has ever come back."
- Evidence: "A cancelled cheque from the partners' safe. The payee's mark is a circle cut by a single line."
- Marsh's hint: "Partners keep what could hang them where they can see it. Try behind the chairman's picture. O."

(The evidence line says "from the partners' safe"; in the level the cheque is on the table under the chairman's picture, which is what the hint says. One of the two should change. The mark, a circle cut by a line, is the Meridian's from STORY.md, shown here before they are named.)

**Names made up:** Mrs Dunmore (the cleaning firm).

## Feedback

### First play, 25 Dec 2026 (on Agent)

Gavin: "Tower; mission was OK, maybe a few more contractors needed, a few extra in the final shootout would help a bit as well, was slightly too easy. Maybe implement a device as we hadnt had any for a while"

Asked which kind of device, he chose **"Security on the strongroom"**.

| Point | Sort | What was done |
|---|---|---|
| "a few more contractors needed" | Tuning | 19 on duty → 26: one more in the chairman's flat (at the bedroom door), one who walks the secretaries' floor from door to door, one at the west end of the stacks' middle aisle, two more on the trading floor, two more in the front hall. Each is stood by a door or in an aisle, clear of furniture |
| "a few extra in the final shootout" | Tuning | The street's party 4 → 6, the street door's 3 → 5, and a new last party of 4 (`Tower.PartyHall`) from the street's east end as you come out into the middle of the front hall: "A SECOND VAN: MORE OF THEM, FROM THE EAST". Parties: 15 men → 23 |
| "implement a device" | Design | The strongroom is no longer guarded by a man but by three beams and a camera (`Tower.FurnishVaultSecurity`). The beams run from the front of the room to the back between the door and the safe: one at the shin, one at the chest, one that rides up and down every 5 s. The camera is in the back corner and sees the door and the safe. Either is the alarm, which locks the lifts and brings the armed response up before the safe is open (and on Covert breaks "ring no alarm before you have it"). Three answers: the terminal in the guard room ("STRONGROOM BEAMS AND CAMERA") switches all of it off; the camera can be shot out from the door with the silenced pistol; the beams can be stepped over and ducked. The strongroom's man now walks the stacks' back aisle past the guard room's door, and the one off duty in the guard room stands at his locker with his back to the door and the terminal |

Tests: `TheStrongroom_HasThreeBeamsAndACamera_EitherIsTheAlarm_AndTheGuardRoomsTerminalSwitchesBothOff` (Agent and Covert), `ThereAreMoreOfThem_OnEveryFloor_AndInTheLastShootout`; the whole-mission run now goes by the guard room's terminal and counts five parties.

Seen in stills (`artifacts/pt-tower-vault.png`, `pt-tower-guardroom.png`): the beams across the strongroom from its door with the safe beyond; the console in the guard room.

Not seen or played: the beam that moves, the camera turning, anyone stepping over a beam by hand, the fight with the extra men. The whole-mission run still has the guards sent away, so whether 26 and 23 is right, too many or still too few is a guess. No voiced line changed.

Text changed by Claude, for Gavin to check: Quill's note now reads "... Their guard room is on the records floor and keeps a rifle, a shotgun, and the switch for the strongroom: three beams across it and a camera over the safe, and either one is the alarm. I should call there before you open anything."

## Result

Open: waiting for Gavin to play it.
