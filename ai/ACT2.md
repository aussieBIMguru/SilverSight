# SilverSight: Act Two, the brief

*Version 0.5 · 27 Dec 2026 · Owner: Gavin Nicholls · Sixteen missions and a bonus one. **Spoilers.***

What Act Two is, what each mission asks for, and what has to be built. The plot is [`ACT2_STORY.md`](ACT2_STORY.md). Everything not mentioned here works as Act One does ([`BRIEF.md`](BRIEF.md), [`CAMPAIGN.md`](CAMPAIGN.md), [`ENGINE.md`](ENGINE.md)).

**◆** is Gavin's (27 Dec 2026). **◇** is Claude's default, which he can overrule. **Every number is a first guess.**

**"Act One"** is the finished sixteen-mission game. Older documents call its three stretches "Act 1", "Act 2" and "Act 3"; read those as parts of Act One. Act Two's own stretches are called **parts**.

## 1. In short

- You play **Eaglet**, who becomes Eagle in the epilogue ◆. RETREAT is played as Sparrow ◆.
- It opens once COUNTDOWN is closed at any clearance ◇. Same three clearances, its own ladder.
- **Missions 1 to 4 are briefed to build** (R41 to R44). **5 to 16 and the bonus are drafts**, to be grown one at a time ◆.
- It is released whole, as version 2.0.0 ◆. Until then its missions run by `--bay` only, so `develop` can still ship fixes to Act One.

## 2. The missions

| # | Mission | Place | Kit it starts from | Gadget |
|---|---|---|---|---|
| | **Part 1: The war comes home** | | | |
| 1 | **SIEGE** ◆ | The Registry under attack, before dawn | ARCHIVE, the same building | Trip bombs |
| 2 | **STREETS** ◆ | City streets in the morning rush | VIENNA; mostly new | Stun grenades |
| 3 | **RAID** ◆ | A Meridian operations base in an office block | TOWER | Smoke bomb |
| 4 | **CHAMBERS** ◆ | UN headquarters, inside, at night | EMBASSY, TOWER; new hall | Night vision goggles |
| | **Part 2: The hunt** | | | |
| 5 | **SUBWAY** ◆ | Underground tunnels and a shut station | COUNTDOWN's trench, LAIR's rail | [R46](rounds/R46_SUBWAY.md) |
| 6 | **TRIAL** ◆ | Quill's three tests, and a rescue | WORKSHOP, the range | [R47](rounds/R47_TRIAL.md) |
| 7 | **QUARRY** ◆ | An open quarry, relay at the bottom | CAVES' rock, SHIPYARD's steel | [R48](rounds/R48_QUARRY.md) |
| 8 | **MANSION** ◆ | The Meridian's meeting house | EMBASSY | [R49](rounds/R49_MANSION.md) |
| 9 | **UNDERWORKS** ◆ | Caves and a half-built shelter beneath it | CAVES, LAIR | [R50](rounds/R50_UNDERWORKS.md) |
| 10 | **AIRPORT** ◆ | A terminal, then behind the scenes | New hall; SHIPYARD, TOWER | Radar and scanner. [R51](rounds/R51_AIRPORT.md) |
| 11 | **PLANE** ◆ | The Meridian's own large cargo plane, in flight (Gavin, 29 Dec 2026, in AIRPORT's brief; for a day it was the airliner) | TRAIN, FREIGHTER | |
| | **Part 3: The other side** | | | |
| 12 | **RETREAT** ◆ | A tropical island, a few years ago | JUNGLE's plants, CAVES' yard | Coconut. [R53](rounds/R53_RETREAT.md) |
| 13 | **ESCAPE** ◆ (planned as CELLS) | An old castle in the Swiss Alps, at night, in a blizzard | PRISON's cells, SUMMIT's snow | [R54](rounds/R54_ESCAPE.md) |
| 14 | **FORTRESS** ◆ (planned as BASE) | A walled villa on a private Italian island, at night, and the laboratory under it | MANSION, CHAMBERS' dark; new look below | Night vision. [R55](rounds/R55_FORTRESS.md) |
| 15 | **SURFACE** ◆ | A wide Arctic snowfield in polar twilight, three outposts round it and the bunker beyond | QUARRY's helicopters, ESCAPE's snow and snowmobile | [R56](rounds/R56_SURFACE.md) |
| 16 | **HAVEN** ◆ (planned under another name: D-527) | Haven: a deep atrium, three launch cylinders off it, and a chamber at the bottom | COUNTDOWN's stack; new look | [R57](rounds/R57_HAVEN.md) |
| | **Bonus** | | | |
| | **RESCUE** ◆ (planned as FLEDGLING) | ESCAPE's castle on the same night, as Sparrow | ESCAPE | Draft: [R58](rounds/R58_RESCUE.md) |

### Objectives

Each column adds to the ones before it. The tasks are Gavin's; which clearance each falls on is ◇ throughout.

| # | Mission | Agent | + Secret Agent | + Covert Agent |
|---|---|---|---|---|
| 1 | SIEGE | Free Hask; reach the stacks; leave by the front door; lose no more than two hostages | Wipe the Registry's files; restart the surveillance system; lose no more than one | Take out the elite team in the vault; lose none |
| 2 | STREETS | Reach the helipad; harm no more than two bystanders | Blow up the three comms vans | Harm no bystanders |
| 3 | RAID | Take over the lifts; take the plans from the vault; leave by the roof | Copy the intel from a computer; sabotage the network servers | Reach lift control undetected; find the four extra intel files |
| 4 | CHAMBERS | Find the goggles and the rifle; cut the power; take out the snipers; free the hostages; stop their leader | Free the staff; stop the records being copied | Take the broadcasters' tape; no alarm before the screens go; lose no hostage |
| 5 | SUBWAY | Find where they have searched, the way behind the tiles, and Quill's door; harm no track worker | Restore power to the signals | Never be seen by a patrol |
| 6 | TRIAL | Pass the range, the beams and Pemberton's room; save Quill and Pemberton in time; never harm Pemberton | One more target; less time | One more again; the whole of it without one mistake |
| 7 | QUARRY | Reach the relay and copy its bearings; destroy it with charges from the old workings (Gavin, 28 Dec 2026); get out | | Bring down a helicopter |
| 8 | MANSION | Shut off the alarms; take the insider file; open the way below; photograph the long table | Collect three pieces of intel | Never be challenged upstairs |
| 9 | UNDERWORKS | Copy the plans off the server; beat the assassin; get out | Disable both communication relays | Rescue all three prisoners (all Gavin, 29 Dec 2026) |
| 10 | AIRPORT | Get the case through customs; tag the three couriers, who are the hijackers; draw no weapon in public; harm no traveller or staff; board the plane | Tag the couriers' three marked bags | Tag nobody by mistake (all Gavin, 29 Dec 2026) |
| 11 | PLANE | Three junction boxes, a photograph of the cold cases, the side door, the flight deck | The hold unseen | The files in the cabin at the tail |
| 12 | RETREAT | The wireless and the chair; arm yourself at the cabin; reach the safe house; free the three who keep it; the long room | Blow up their two landing boats | Bring down the mast that jams the radio (all Gavin, 29 Dec 2026) |
| 13 | ESCAPE | The earpiece; the parapets; take the haven plans; override the garage doors; find the keys; ride out | Wreck the other snowmobiles | Recover your own gear (all Gavin, 29 Dec 2026) |
| 14 | FORTRESS | Cut the power; clear the way for the assault team; find the way down; hack the main lab; keep the tanks whole; get back to the boat | Take a sealed sample | Free the test prisoners (all Gavin, 30 Dec 2026) |
| 15 | SURFACE | Put out the three relays, the QuillWorm at the last; bring down the last helicopter; enter the bunker | The last two helicopters; hold out while the worm works; photograph the planes on the runway | All three helicopters; blow up their fuel dump (all Gavin, 30 Dec 2026) |
| 16 | HAVEN | Put Quill's compound in all three missiles before they launch; open the three blast doors; deal with Stroud; get out of Haven; hold the ramp | The same, harder ◆ | The same, harder ◆ (Gavin, 30 Dec 2026) |
| ★ | RESCUE (draft ◇) | Collect the radio; break in over the cells; get the box to Eaglet; open the cells; clear the walls; get back to your quarters | Get the rifle from the cache; let nobody reach Eaglet on the walls | Get both guns from the cache; reach the cells unseen |

**Taking Sparrow alive** (9) can't be failed: nothing kills Sparrow, who goes by the hidden way after three rounds, whatever hits them ◇.

### Missions 1 to 4

The full briefs are the round files: [SIEGE](rounds/R41_SIEGE.md), [STREETS](rounds/R42_STREETS.md), [RAID](rounds/R43_RAID.md), [CHAMBERS](rounds/R44_CHAMBERS.md).

### Drafts for 5 to 16

Gavin's words set each one. "To settle" is what to ask him before its round file is written, with a layout.

| # | How it plays | To settle |
|---|---|---|
| 5 SUBWAY | Tunnels with trains on a clock: a rumble and a light, then get into a nook or be hit. Meridian patrols between trains, a shut station, then Quill's door | Settled, and built: [R46](rounds/R46_SUBWAY.md) |
| 6 TRIAL | Three tests, each begun again until it is passed: pop-up targets, a net of beams, and Pemberton with a camera. Then the Meridian take Quill, and it is back through all three against a clock | Settled, and built: [R47](rounds/R47_TRIAL.md) |
| 7 QUARRY | Down the benches of the quarry by ramps and ladders, in at the bottom, then the same way up with men roping down and firing from above. Tunnels under the west side hold the charges, and others send men | Settled, and built: [R48](rounds/R48_QUARRY.md). Yes, with something heavy found there |
| 8 MANSION | **A burglary at night** ◆: over the wall, dogs or patrols in the grounds, a dark house with people asleep and awake in it; a study, the long table, a way down behind something | Settled, and built: [R49](rounds/R49_MANSION.md). Snipers first, dogs that only track, the attic window |
| 9 UNDERWORKS | Loud from the second room: caves and finished shelter by turns, men on ropes over ravines, the server, then Sparrow across a chasm for three rounds and out by a door nobody admits to opening | Settled: [R50](rounds/R50_UNDERWORKS.md) |
| 10 AIRPORT | The gun is in the suitcase, and the suitcase has to go through customs while Quill has their scanner blind. Read the crowd with the radar's beep and scan a face to tag it. Two go quietly; the third shoots his way out, and it becomes a chase through baggage to a cargo plane already moving | Settled: [R51](rounds/R51_AIRPORT.md). No count of scans: a wrong one raises suspicion |
| 11 PLANE | Built ([R52](rounds/R52_PLANE.md)) to Gavin's own brief of 29 Dec 2026. Quietly through the hold, three junction boxes and a photograph; a minute in a lavish cabin at the tail (Covert); three bays of seats; Quill lets go of the side door; nobody on the flight deck but the voice behind you | Settled: shots do nothing to the hull, and a grenade loses the plane |
| 12 RETREAT | Built ([R53](rounds/R53_RETREAT.md)) to Gavin's own brief of 29 Dec 2026. A deck chair and a wireless; the run home unarmed; Sparrow's Wren and two of Quill's coconuts; falls, a rope bridge, caves; three helicopters that put men down and go; the house behind the water and the rooms in it; an offer at gunpoint | Settled: the holiday lasts until the music breaks up |
| 13 ESCAPE | Built ([R54](rounds/R54_ESCAPE.md)) to Gavin's own brief of 29 Dec 2026. Nothing for a while, then a box under the door and a voice; every cell open at once; the parapets, with Sparrow's rifle clearing them; down through the castle for the plans, the override and the keys; out on a snowmobile | Settled |
| 14 FORTRESS | Built ([R55](rounds/R55_FORTRESS.md)) to Gavin's own brief of 30 Dec 2026. Up the terraces past guards and hidden **drone guns** ◆, the power cut, an assault team through the front doors, a hidden lift, a laboratory of glowing tanks that must not be hit, and back out to the boat with the drone guns on our side | Settled. Hask and Quill are on the radio |
| 15 SURFACE | Built ([R56](rounds/R56_SURFACE.md)) to Gavin's own brief of 30 Dec 2026. Down a rope into a running fight on open ice; three outposts in any order, and each time you come back out there are more men, snowmobiles that hunt you and a helicopter; the second relay opens a missile silo under each outpost; the last helicopter is shot down through the ice, and the bunker's doors open | Settled |
| 16 HAVEN | Built ([R57](rounds/R57_HAVEN.md)) to Gavin's own brief of 30 Dec 2026. Down the stack against a count, making three missiles harmless; taken at the bottom, until Sparrow turns; three blast doors behind **drone guns** ◆, held while Sparrow opens each; Stroud; back up against a second count; out on the ramp of a plane | Settled. Three missiles, no checkpoint, and Sparrow can be lost only on Covert ◆ |

**16 is the longest mission in the game and has no checkpoint** ◆: die in the escape and you start again. So the escape must be hard to lose by surprise: a generous clock on Agent, nothing that kills without a warning, and the whole mission kept near fifteen minutes. The bot's runs in R57 measure both.

**RESCUE** ◆ (Gavin, 30 Dec 2026; it takes FLEDGLING's place, D-520): ESCAPE through Sparrow's eyes. The Meridian's own table, the castle unseen, a box pushed under a door between one guard's boots and the next, every cell opened, the walls cleared with the Longacre, and a window with a snowmobile going away below it. Its draft brief, what must line up with ESCAPE, and what to settle are in [R58](rounds/R58_RESCUE.md). Opens when HAVEN is closed ◇.

## 3. Weapons and gadgets

### New guns

| Weapon | Role | What it is |
|---|---|---|
| **Crimson 8** ◆ | Your pistol, in place of the Wren and the Halden | A classic broom-handled military pistol: the magazine ahead of the trigger, a thin barrel, a round wooden grip. 10 rounds, 28 a round, loaded from a charger clip. Loud as the Wren, or silenced: 22 a round, heard 5 m |
| **Suitcase gun** ◆ | A machine pistol nobody notices | **Shut:** a suitcase, and to any guard or cover you are carrying luggage. **Open:** an SMG at 8 rounds a second (the Wren does 5, the Krieg 12), 20 rounds, 18 a round |
| **Flashbang** ◆ | Thrown | Blinds, doesn't knock out. Guards for 8 s. You too: the screen goes white unless you look away, up to 3 s by distance and angle |

The Krieg, Kolt-Varga, Harrow, Longacre, Opus Magnum and grenades stay ◆. The Krieg can't be fitted with a silencer in the field ◆; `krieg_s` stays a separate gun.

**The gun Gavin named as the Crimson 8's model isn't written here,** because it is another game's weapon and the repository allows none. Build it from the description above.

### The Special button ◆

One new button changes the weapon in your hand: silencer on or off for the Crimson 8, open or shut for the suitcase.

- **V** on the keyboard, **D-pad up** on the pad ◆.
- It takes a moment (0.9 s) and can't fire during it. Rounds in the magazine carry over.
- One rule for both: a weapon may name its **other form**. It is one slot on the wheel, not two.
- **Opening the suitcase where someone can see breaks any cover.** Shutting it again doesn't mend it.
- The HUD's gun name says which form it is in.

### Gadgets by mission ◆

| Gadget | Mission | How it works | Starts from |
|---|---|---|---|
| **Trip bomb** (3) | SIEGE | Stick it on a wall or door frame; a beam crosses to the far side, up to 4 m. Any enemy sets it off, and so do you unless you **jump** it. Hold Use to take back one that hasn't gone off. Freed hostages step over it ◆ | `DeviceDef.Trip`, but placed anywhere |
| **Stun grenade** (4) | STREETS | Everyone within 4.5 m with a clear line goes down, unhurt. A stunned bystander isn't a casualty ◇ | `TrapKind.Dazzle`, the grenade |
| **Smoke bomb** (1) | RAID | Fills one room for about 8 s, thinning from 5 and gone by 10: a way through, or out of a corner ◆. Nobody sees in, out or through, and guards in it stop and wander | The Kettle's steam |
| **Night vision goggles** | CHAMBERS | Green, grainy, and you see in the dark. Bright light and flashes white them out | New |
| **Radar and scanner** | AIRPORT | Beeps faster as somebody with metal on them gets nearer, security included. Hold on a face to scan: right tags them, wrong raises suspicion ◆ | New |

Flashbangs are first found in RAID's armoury and issued from QUARRY on ◇. The suitcase gun is first issued in AIRPORT ◆.

### Window ambush ◆

In loud missions inside buildings, men on ropes **crash in through the windows**: a burst of glass, a somersault, up and shooting. Usually a group, usually as you come into a room.

| Part | How it works ◇ |
|---|---|
| **Trigger** | You reach a marked part of a room, or finish something. Once each |
| **Warning** | 0.8 s (1.2 s on Agent): boots on the wall, a rope slapping the pane, a shadow across it. Then the glass goes |
| **Entry** | Two to four, 0.25 s apart, one to a window. About 0.9 s from glass to feet, then half a second before the first can fire. **They can be shot on the rope and in mid-roll** |
| **Fairness** | Always through windows you are facing or that are beside you, never behind. Nobody lands on you or on a hostage |
| **Clever play** | A trip bomb across the landing catches them. Shoot the panes out first and they swing in without the crash, and you see them coming |
| **How often** | Once or twice a mission, never twice the same way. It is a surprise only while it is rare |
| **Where** | SIEGE, STREETS' last building, RAID. Later: AIRPORT's back rooms, MANSION if the alarm is up. Not underground, and not in CHAMBERS, where the quiet is the point |

The crash is one of the game's big sounds: its own recipe, louder than a pane shot out.

### Drone guns ◆

An automatic gun on a ceiling mount or a floor tripod. If you are near enough and it can see you, it turns, aims and hits you. **A few shots blow it up.** First met in FORTRESS, thick on the ground in HAVEN.

| Part | How it works ◇ |
|---|---|
| **Sees** | 18 m, with a clear line, inside its arc (120° unless the level says otherwise). At rest it sweeps slowly, with a hum you can hear round a corner |
| **Fires** | Its barrels spin up for about 0.5 s, then it fires for up to about 3 s, or until it can't see you, and reloads for about 1 s: that is when to lean out and shoot it ◆ (Gavin, 30 Dec 2026). 8 rounds a second at 6 each. It turns at 80° a second, so it can be outrun close to |
| **Hides** | Behind sliding wall panels and under floors, until you are near ◆ |
| **Breaks** | About five shots ◆: 135 health at 28 each from the Crimson 8. It goes up with a small bang that hurts anyone within 1.5 m, and is heard |
| **Can't be fooled by** | The dark, a flashbang, a stun grenade, the suitcase |
| **Can be fooled by** | Smoke, staying out of its arc, going under its line |
| **Switched off** | FORTRESS's can't be; on the way out Quill turns the ones still hidden on the guards ◆. HAVEN's come in groups, each with a panel |
| **Fairness** | You always see or hear one before it can see you. Never two covering the same doorway below Covert |

Meridian men walk past them freely. In Act Three they can be turned on their owners ([`BACKLOG.md`](BACKLOG.md)), so keep whose side one is on as data.

## 4. What has to be built

Ordered by when it is first needed. "Has" is what Act One already built.

| System | First used | Has | New |
|---|---|---|---|
| Weapon with two forms, Special button | R40 | A silenced gun is a separate weapon | One slot, two definitions, shared magazine |
| Placed trip bombs | R40 | Trip charges at fixed spots | Free placement, a beam to jump, picking up |
| Eaglet's riff | R40 | `Music.Motif`, the band, `Music.Score` | A second motif; each theme says which it carries. **A test now insists that every theme holds Sparrow's:** it has to ask for the right one instead |
| Stun, flash, smoke | R40 | Dazzle, steam | Thrown versions; a blinded guard; the white screen |
| Hostages freed as you go down a building | SIEGE | Held, freed, `SafeAfter` | Several groups, each with its own captors |
| A crowd that runs from gunfire | STREETS | Cowering, `FleeTo` | Running clear, thinning out, coming back |
| Pursuit along a line | STREETS | Parties, VIENNA's police | Agents who enter behind you and from side streets |
| Shops with supplies | STREETS | Doors, pickups | Nothing but the places |
| Lights cut for a whole building | CHAMBERS | Breakers, lamps that go out | Guards in the dark who can't see you; baked light dropping cleanly |
| Night vision | CHAMBERS | | A shader mode and its white-out |
| A hostage held at gunpoint | CHAMBERS | The captor's clock | A count of three and one shot at a screen; hostages who run; live pictures on the screens |
| Leaving by parachute | RAID | The ending's scripted camera | A jump off the edge and a short scene |
| Trains you must avoid | SUBWAY | LAIR's works car kills on the rail | Two lines, a warning, nooks |
| A course of tests and pop-up targets | TRIAL (built, R47) | Range figures, clocks | `CourseDef`, painted boards |
| Window ambush | R40, then SIEGE | Parties; panes that break | Men on ropes, a window that can be come through, the somersault. **Two things work the other way today:** a party waits until you are *not* looking, and TOWER's windows are rails painted as glass that nothing breaks |
| Men down ropes from above | SUBWAY, then QUARRY | The window ambush's ropes | A long straight drop from a vent or a moving point; can be shot on it (Gavin, 28 Dec 2026) |
| Helicopters that bring them | QUARRY | STREETS' helicopter, movers; SUBWAY's rope drop | Coming in, hovering, leaving |
| A fight that must not kill | UNDERWORKS (built, R50) | Corvane's duel in rounds | A scene first; shots pulled to where you have just been; helpers down ropes; an enemy who withdraws |
| Men who hang over a drop | UNDERWORKS (built, R50) | SUBWAY's rope drop | Stopping part way and firing; the long fall and the scream |
| Reading a crowd | AIRPORT | Civilians, small talk | The radar, the tag, a false tag |
| A side door that pulls people out | PLANE | Built in R52 (`BlowoutDef`) | Took the place of shots through a hull, which Gavin ruled out |
| Playing as someone else | RETREAT | Built in R53: `MissionDef.Agent`, Sparrow's hands and riff | Hands, dossier and loadout by mission; Sparrow says nothing |
| Drone guns | FORTRESS | `TurretDef` (COUNTDOWN's booth guns): turns, watches you, fires at a figure it is ordered to | Firing at **you** by its own sight; being shot out; a tripod; switching off; whose side it is on. Today it never fires at the player and can't be broken, so COUNTDOWN's stay as they are by default |
| Doors opened for you | ESCAPE | Unlocks on an objective | Every cell at once, on a count |
| Somebody else's rifle | ESCAPE | SHIPYARD's nests, allies' shots | A laser that marks each man as you come near him, then the shot |
| Riding out | ESCAPE | AIRPORT's boarding, RAID's jump | A snowmobile, from your own eyes |
| Sparrow beside you | HAVEN | RAID's and FORTRESS's allies | Works a panel while covered, follows, never in the way |
| Three missiles made harmless | HAVEN | Launch terminals that buy time; SURFACE's missile tops | One count over all three, and a launch seen from below |
| Two acts on the desk | R45 | `Cases`, `CaseLadder`, saves | §6 |
| A second reel and epilogue | R59 | `CreditsReel`, `Ending` | Built in R59: five scenes, a filmed news report, a reel to an act |

**Biggest risks:** the crowd and the drawing cost of STREETS (large, open, many people); the dark in CHAMBERS (baked light has never been dropped across a whole building); HAVEN's length.

**The engine can't open a hole in a floor.** No skylight drops and no holes blown downward: every way down is a stair, a ladder or a ramp.

## 5. Looks

People, on top of [`LOOKS.md`](LOOKS.md) ◆ ("more guard and NPC/civilian looks"):

| Look | Where | Notes |
|---|---|---|
| **Shadow operative**, two builds | 1, 3, 4, 13 on | Black, **balaclava** (new head part), chest rig. Leader has a red armband |
| **Elite operative** | 1, 4, 16 | The same with a visor and plates; takes half as much again |
| **Meridian agent** | 2, 3, 10 | Long coat or grey suit, earpiece. Must read as *not* a commuter at 20 m |
| **City people**, eight or more | 2, 10 | Commuters, shopkeepers, a courier, a tourist, parents. Both bodies, more faces and coats |
| **Delegates and staff** | 4 | Suits, sashes, headsets; interpreters; the Secretary-General |
| **UN guards** | 4 | Light blue shirt. On your side; hostages |
| **Track worker** | 5 | Orange vest; some aren't |
| **House staff** | 8 | Black and white, better cut than EMBASSY's |
| **Aircrew, ground crew, travellers** | 10, 11 | |
| **Arctic troops** | 14 to 16 | White hood, dark goggles, not SUMMIT's smock |
| **Bunker staff** | 16 | White and pale grey, a sleek collar |
| **Stroud, Sparrow (masked; hooded), Eaglet's hands** | as the story | Eaglet's gloves differ from Sparrow's |

**New texture and shape sets:** city streets and shop fronts (2), a council chamber (4), tiled station and tunnel (5), quarry rock and plant (7), airport hall and signs (10), aircraft interior (11), sunlit beach (12), ice (15), and the bunker's clean white and glass (16). SIEGE needs damage over what exists: scorch, plaster dust, broken glass, red emergency lamps.

## 6. The desk and the save file

- **An act is a tab on the dossier** ◆: ACT TWO to the right of ACT ONE, with room for a third. Left and right go between them. It appears once COUNTDOWN is closed, with its own sixteen folders and bonus ◇.
- **Its own ladder.** `CaseLadder` already works from any list. SIEGE is open at every clearance.
- **Ids are `act2.siege` and so on**, never `case.17`: an id is kept in save files and never changes (D-185).
- **RESCUE** (the desk still says Fledgling until R58) is sealed until HAVEN is closed. PLATFORM stays as it is.
- **The story folder:** `StoryProgress.Missions` is a constant 16 and every gate is a mission number, so a second act needs an act in the gate or a second book. Settle in R45; a second book is the default ◇.
- **Act One's saves must open unchanged.** Test it with a file from 1.0.0.

## 7. Rounds and milestones

| Milestone | Rounds | Done when |
|---|---|---|
| **M14** Armoury | R39 guards (already planned), R40 | The new guns and thrown things feel right in a test bay; Gavin has heard Eaglet's riff |
| **M15** Part 1 | R41 to R44, R45 | SIEGE, STREETS, RAID and CHAMBERS played by Gavin, reviewed, and on the desk behind a switch |
| **M16** Part 2 | R46 to R52 | SUBWAY to PLANE |
| **M17** Part 3 and the bonus | R53 to R57, then R58 | RETREAT to HAVEN, RESCUE |
| **M18** Finish | R59, then after | Epilogue and credits (R59), balance over the act, Act One's last line changed, version 2.0.0 |

One mission a round, in order, as Act One settled into. **R39 comes first ◇:** it changes how every guard behaves, and levels balanced before it would need balancing twice.

**Lessons to carry in**, from Gavin's play of Act One:

- One way through. Every stage ends at something that must be done there, and a test proves it can't be skipped.
- It must read as its place in five stills, without being told.
- About forty on duty is plenty. Parties come in pairs.
- Readers on gates that a fight happens at are steel-cased (`Armoured`).
- Anything that fails the mission says why.
- Briefings are high-level. Route hints are on-screen lines where you need them.
- Every level has its own theme, and not another reading of the same riff. Eaglet's riff leads where you play him, Sparrow's where you play Sparrow, both where they meet ◆ (`ACT2_STORY.md` §7).
- He is asked for a layout before a level is built.

## 8. Settled, and still open

**Settled with Gavin, 27 Dec 2026** (24 staged questions; D-225 to D-229):

| Question | Answer |
|---|---|
| Is the grey-haired man one of CHAMBERS' hostages? | Yes, and nothing points him out |
| When is Act Two set? | Three years after Act One |
| Is Sparrow unmasked? | Never |
| What becomes of Sparrow? | Comes home, and is in the office scene |
| The right hand | Aurel Stroud, heard early, seen only in HAVEN |
| SIEGE: Hask, once freed | Goes to the roof and runs the radio |
| SIEGE: does the surveillance matter? | Yes. Restarted, you surprise the last of them; not, they are waiting |
| SIEGE: hostages lost | Two, one and none by clearance. Hask, Marsh or Quill always fails it |
| Who trips a trip bomb? | Enemies, and you unless you jump |
| Special button | V, D-pad up |
| Suitcase gun | From AIRPORT |
| STREETS | The drafted route with a park added; the crowd runs at the first shot or blast |
| RAID | Gavin's flow of 28 Dec: dock, parking decks, lift control, two caged fights in the lift, floors 10 to 13, out by parachute |
| CHAMBERS | Gavin's own route of 28 Dec 2026 (R44): in by the back, the power from below, the snipers, the rows, and one shot at a screen on a count. A man who sees you starts a clock, a short one on Covert |
| TRIAL | Gavin's brief of 28 Dec 2026 (R47): only the rescue has a time limit; Sparrow's time is one to beat |
| MANSION | A burglar, at night |
| HAVEN | No checkpoint |
| Release | Whole, as 2.0.0 |
| Drone guns | First met on our side, in TRIAL (D-363). As enemies in FORTRESS and HAVEN. Aim at you and hit you when you're visible and near; a few shots blow one up |
| Window ambush | Men on ropes crash in through the glass and somersault, in groups, as an ambush when you reach a room |
| Music | Eaglet has his own riff: faster, more guitar. Both riffs where Sparrow is involved, Sparrow's alone in RETREAT, and the credits play between them |

**Still open.** None blocks R40 to R45; defaults are used unless Gavin says otherwise.

| # | Question | Default |
|---|---|---|
| 1 | Do Act One's choices (Ellery, Corvane) show in Act Two? | Ellery alive: it's her statement they came for in SIEGE. Corvane spared: one postcard. Nothing that affects play |
| 2 | The bonus mission's one-word name | Settled: RESCUE (Gavin, 30 Dec 2026). Its own questions are in [R58](rounds/R58_RESCUE.md) |
| 3 | Missions 5 to 16 | The "To settle" column in §2, asked before each round |
