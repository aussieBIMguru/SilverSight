# VIENNA, SAFEHOUSE, EMBASSY: options for a three-level blitz

*Drafted by Claude, 24 Dec 2026, at Gavin's asking ("guess how many levels you can draft options for... then you go unattended and make that many base levels"). Nothing here is decided. Vienna is Gavin's own mission (◆). `STORY.md` and `CAMPAIGN.md` are untouched.*

**The guess: three.** About an hour each to build, test and photograph, using what the engine already has. A base level means: the whole layout walkable, objectives that can be completed, guards and civilians placed, its own theme, a dossier page, tests. Not balanced, not polished, and each with a "short of what was asked" list.

Code names: **VIENNA**, **SAFEHOUSE**, **EMBASSY**.

---

# VIENNA (mission 3 ◆)

The three layouts, the flow and the questions are already in [`NEXT_LEVELS_OPTIONS.md`](NEXT_LEVELS_OPTIONS.md), with maps:

- **A, the quay and the old town (recommended):** towpath, locked courtyards, roofs, or the lit streets. Three routes that cross.
- **B, one long street:** the quay, then 250 m of tram street with doors off it.
- **C, both banks:** the canal down the middle, three crossings.

Since that was written the engine has gained angled buildings and rising ground (BARRACKS), which was the thing Vienna needed most. What a one-hour base build would leave out: the tram, civilians who run rather than cower, and anything curved.

---

# SAFEHOUSE (mission 4)

## Fixed already

- An apartment block at dawn, held in waves. It starts where Vienna ends: number 14.
- Agent: burn the papers; hold out; escape. Secret adds: save the caretaker. Covert adds: lose none of the three floors.
- Devices: doors you can bar, papers to burn, trip charges.

## Three layouts

### A: one stair (recommended)

```
 roof      [ skylight ]----[ chimneys ]----[ next door's roof ]
 3rd       [ flat 5 ][ landing ][ flat 6: the papers, the stove ]
 2nd       [ flat 3 ][ landing ][ flat 4: the radio            ]
 1st       [ flat 1 ][ landing ][ flat 2: the caretaker        ]
 ground    [ street door ][ hall ][ yard door ]--[ back yard ]
 cellar    [ coal ][ boiler ][ the way out: a culvert to the canal ]
```

One tenement, one stairwell, two flats a floor. They come in three waves: the street door, then the yard and the cellar at once, then over the roofs. Each landing has a door you can bar and a place for a trip charge. You burn the papers on the top floor, which takes time you have to buy, then go down through all of it to the cellar.

For: small, vertical, every room matters, and "lose none of the three floors" reads straight off the plan. Against: one stair is one chokepoint; it could play as standing on a landing.

About 25 rooms, 18 attackers in three waves.

### B: the courtyard block

```
 [ street ]
 +--------- north range ---------+
 | gallery   .   .   .   gallery |
 | west   [    courtyard    ] east|
 | range  [  well, washing  ] range|
 | gallery   .   .   .   gallery |
 +--------- south range: no. 14 -+
 [ back lane ]
```

A four-sided block round a yard, with open galleries on each floor looking down into it. They cross the yard under your windows and come round by the galleries. More shooting across open space, less on stairs.

For: room to fight, sight lines, attackers you can see coming. Against: four ranges of three floors is twice the building; and it is less "held" than "patrolled".

About 45 rooms.

### C: two houses

```
 [ no. 14: papers on top ]==attic==[ no. 16: the way out ]
 [ stair                 ]         [ stair               ]
 [ street door           ]==cellar==[ yard, lane          ]
```

Numbers 14 and 16, joined through the attic and the cellar. You are driven out of one into the other: burn in 14, fall back across, leave from 16.

For: a retreat with a shape to it. Against: "hold the three floors" stops meaning anything once you are meant to leave them.

About 35 rooms.

### Claude's pick

**A.** If the stair is dull, B's galleries can be added to the back of it later as a second way between floors.

## What the engine needs

| Need | Have it? |
|---|---|
| Waves that arrive | Yes |
| Papers to burn: hold Use at a stove for a while | Yes (a timed device) |
| A door you can bar | **No.** Small: a bar on a door that holds for so many seconds of being forced, then breaks |
| Trip charges | **No.** Smallest version: charges already fixed at set places that you arm with Use; the blast exists |
| A floor being "lost" | Small: a room on each floor that an attacker must not stand in for more than a few seconds |
| The caretaker | Yes (a civilian who can be led) |
| Dawn | Numbers |

---

# EMBASSY (mission 5)

## Fixed already

- A black-tie party, weapons away.
- Agent: photograph the ledger; leave. Secret adds: bug the ambassador's phone. Covert adds: never be challenged.
- Devices: bugs, cameras, a safe with a findable code.

## Three layouts

### A: the residence (recommended)

```
 upstairs   [ study: safe, ledger ][ gallery ][ ambassador's office: phone ]
            [ guest rooms         ][ landing over the hall ][ private stair ]
 ground     [ cloakroom ][ hall, grand stair ][ ballroom ][ terrace ]--[ garden ]
            [ smoking room ][ dining room ][ service corridor ][ kitchen ]
 below      [ wine cellar ][ service stair ][ staff door to the lane ]
```

Downstairs is the party and you are a guest: the passenger rule from TRAIN, in a dinner jacket. Upstairs is private. Three ways up: the grand stair (watched, lit), the service stair from the kitchen (staff only), and the terrace trellis to a balcony. The safe's code is on something downstairs.

For: it is the mission as written; it reuses the cover rule that was built today; the party is the camouflage and the obstacle at once. Against: a party wants a crowd, and thirty figures standing still is what the engine does least well.

About 30 rooms, 10 security, 20 to 25 guests and staff.

### B: the garden party

```
 [ gate, cars ]--[ drive ]--[ lawn, marquee, band ]--[ fountain ]
                                   |                        |
                            [ lantern walk ]         [ dark shrubbery ]
                                   |                        |
                 [ chancery: ground floor offices, the ledger upstairs ]
```

Most of it outdoors at night: a lit lawn with a marquee, and the chancery dark at the far end. Cross the garden from light to dark, then a quiet building.

For: it reuses BARRACKS' lit-paths-and-dark idea; fewer walls. Against: it turns into a second BARRACKS with a marquee.

About 25 rooms.

### C: two wings

```
 [ public wing: hall, ballroom, party ]==glazed bridge, cameras==[ chancery wing: registry, safe, office ]
```

The party in one wing, the offices in the other, and a glass bridge with cameras between them.

For: the cameras get a proper set piece. Against: half the level has nobody in it.

About 30 rooms.

### Claude's pick

**A.**

## What the engine needs

| Need | Have it? |
|---|---|
| A cover that holds while you behave | Yes (passenger cover, as of today) |
| Cameras; a safe with a code to find | Yes |
| Photograph a ledger; bug a phone | Yes (a timed Use each) |
| "Never be challenged" | Small: fails the first time anyone's suspicion reaches the point of coming over |
| Guests who stand, talk and drift | Partly: they stand and sit; drifting between groups is a route |
| No weapons at the start | Yes (an empty loadout) |
| A dinner jacket and evening dress | Partly: one green dress and suits exist. **No dinner-jacket silhouette on a title or intro** (the standing rule); guests in dark suits are fine |

---

## Settled with Gavin, 24 Dec 2026

**VIENNA**
- Layout A, the quay and the old town.
- Police: "MINIMIZE CASUALTIES. Ideally they search for you vs know where you are so you get chances to evade/knock out etc. Maybe places to hide like low bushes you can duck behind or dark alleys or nooks you can hide in as they go past."
- You start with a holstered silenced pistol; the contact dies; the man across the water cannot be reached.
- Covert: the safe house door opens only when nobody has you in sight or is searching.

**SAFEHOUSE**
- Layout, in his words: "progressively make way up/around through and alternate between two stairwells to force you across the apartments... that or one stair but you need a reason to not just go up/down one stairwell."
- Bars and charges at fixed spots; you choose which to use.
- House guns (rifle, shotgun) as well as your pistol; three waves.
- Corvane's men in plain clothes; no rule against killing them.

**EMBASSY**
- Layout A, the residence.
- Guest downstairs, intruder upstairs and below stairs; a waiter's jacket makes the service areas safe.
- Nothing carried in; a silenced pistol hidden in the cloakroom. Loud is allowed.
- Guests and staff: the TRAIN limit, 5, 3, 0 killed by you.
