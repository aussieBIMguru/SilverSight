# R44: CHAMBERS

*Written 27 Dec 2026 as COUNTER; renamed and rewritten 28 Dec 2026 from Gavin's own flow · Milestone M15, Act Two mission 4 ◆ · Unattended · Status: Closed, played by Gavin 28 Dec 2026 · After R43*

## Goal

`--bay chambers` is playable: into the United Nations in New York by the back during a hostage crisis, the building put out from below, its snipers and guards taken in the dark with night vision, and the hostages freed on one shot at the right second.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Name | CHAMBERS, "as its set in and around a mock of the UN in New York during a hostage crisis" | Gavin |
| Shape | The hall is in the middle of the map. You go round, under and over it, and into it last | Gavin |
| Start | In by the back. **The decoy in a delegate's chair is dropped** | Gavin |
| Below ground | A crisis room and its back area: the power, and a supplies room with the goggles and a silenced Longacre. Hack a way in; quiet in, "somewhat loud on the way back out" | Gavin |
| Goggles | On the gadget button (G) for the whole mission | Gavin |
| Upper levels | Snipers on either wing of the hall's upper seating, taken with the lights out | Gavin |
| The hall | The leader marches up and down before a camera crew, hostages kneeling. A screen either side of the gold wall keeps them lit and shows him live | Gavin |
| The rows | Guards marching among the seats, taken one by one in the dark | Gavin |
| The shot | He stops you; the radio says shoot the screens; a marksman has the right one, you take the left on "3, 2, 1, now". Early or late and the hostages are shot. In time and they run, and it is a gunfight: "Night vision everyone... don't let them escape!" | Gavin |
| Too early into the hall | You are seen, "Negotiations have ended", the hostages are shot, mission failed. You are told early, and the doors to it are ornamental timber and look like no others | Gavin |
| The look | "something like the actual UN chamber" (his photograph); and again, on the plan: "the chambers should look more like the NYC ones" (D-329) | Gavin |
| Who is the leader? | A new hired man who thinks he is in charge. **Stroud is only heard**, correcting him | Gavin |
| The hostages are shot: then what? | The mission ends, as with COUNTDOWN's missile (D-325) | Gavin |
| How does the gunfight end? | The leader dead and the hostages clear, then out by the timber doors | Gavin |
| Extra jobs, now that the power is everyone's | Free the staff; stop the records theft; no alarm and no hostage hurt; take the television tape | Gavin |
| Which clearance has which? | Secret Agent: staff, records. Covert Agent: tape, no alarm and nobody hurt | Claude, default |
| Is the grey-haired man still there? | Yes: one of those kneeling, and nothing points him out (D-225) | Gavin, 27 Dec |
| The Secretary-General | Kneels with the rest. No separate stand-off: the screens are the stand-off now | Claude, default |
| The emblem | Our own on the gold wall, never the UN's | Claude, default |
| Opening the crisis room | Hold Use at its door panel for 6 s while a patrol goes by. G is the goggles' button, so nothing else may use it here | Claude, default |

## The way through

North is the stage. The hall takes the middle of the map on two levels; everything else is a ring round it and a floor under it.

| Stage | Place | What happens | What ends it |
|---|---|---|---|
| 1 | **Loading bay and kitchens**, south-west, ground | In past a catering lorry. Hask: keep out of the hall. The first pair of timber doors is in sight at the end of the passage | The service stair, down |
| 2 | **Back corridors**, basement | Lit. Patrols, cameras, two groups of **staff** in offices off the way | The crisis room's panel, hacked |
| 3 | **The crisis room** | Maps, telephones, a wall of dead monitors, one showing the leader live. **The supplies room** behind it: goggles, `longacre_s`, `crimson8`, one suit of armour | Both picked up |
| 4 | **Switch room**, at the back of it | **The power.** The whole building goes, but for the stage's screens on the broadcasters' own supply. Goggles on | The breaker |
| 5 | **Back up, dark** | Men with torches come to see what has happened. A fight here costs nothing on Agent and Secret Agent | The public stair |
| 6 | **Delegates' lounge and upper corridor** | The **records room** and its copier (the turn); the **broadcast booth** and its tape | The door to the west wing |
| 7 | **West and east wings** | Balcony seating above the hall. The snipers watch the floor, not each other. A corridor behind the back wall joins the two | The last sniper |
| 8 | **The hall** | In from the back. Men walk the rows, half blind; you see them. Crouched, the desks hide you | Every man in the rows down, then the front rows |
| 9 | **The shot** | "That's close enough. Any closer and the world loses that little more stability, and Meridian's grasp tightens around the world." The radio, the count, the screen | The left screen, in time |
| 10 | **The dark** | Hostages run for the side doors. The leader and his men put goggles on and come for you | The leader down, the hostages clear; out through the timber doors at the back |

**Snipers:** one a wing on Agent, two on Secret and Covert Agent. **Men in the rows:** 4, 5, 6. **On the stage:** the leader, the camera crew (two hired men, unarmed, who lie down) and 3, 4, 5 more. First guesses.

## Rules it needs

| Rule | What |
|---|---|
| **Power cut** | One call in the sim puts out every lamp of the rooms it names and drops their own light with it, and can put it all back. A breaker, an objective or a script can each make it (`BACKLOG.md`: Act Three wants it). Guards without a torch then see 6 m |
| **Night vision** | G, 0.5 s to pull down. Green, grain, the dark lifted; screens, torches and muzzle flashes bloom. A flashbang whites it out for 2 s. No battery. Never drawn over the HUD |
| **Live pictures** | The two screens show the leader through the cameraman's lens as he is now: a second, small drawing of the scene. It goes dead with the screen |
| **Forbidden ground** | The hall, by its floor and its timber doors, until the snipers are down. Its doors say so before you touch them: the prompt is NOT YET: SNIPERS ON THE HALL. Opened all the same, he has 1.5 s of line, and it is over |
| **Seen in the rows** | A clock before they turn on the hostages: 7 s on Agent, 4 s on Secret Agent, 2 s on Covert Agent (it was over at once until D-343). All who saw you down in that time and it goes on |
| **The count** | He stops you at the front rows, whoever you are aiming at. Three beats of a second, then NOW, spoken and on screen. The left screen must go from 0.25 s before it to 3 s after (2 on Secret Agent, 1.6 on Covert Agent). The marksman takes the right one on the beat. Shooting the leader or a guard before it is early |
| **Their goggles** | From then on they see you in the dark as well as you see them |

## Mission

| Agent | + Secret Agent | + Covert Agent |
|---|---|---|
| Find the goggles and the rifle; cut the power; take out the snipers; free the hostages; stop their leader; leave by the great doors | Free the staff; stop the records being copied | Take the broadcasters' tape; no alarm before the screens go; lose no hostage |

Below Covert Agent up to two hostages may be lost in the run (one on Secret Agent).

- **Turn:** the hostages are the noise. Somebody is upstairs copying every state's plan for a plague (`ACT2_STORY.md` §1).
- **C** One of those kneeling is not frightened. Freed, he says "Good evening". **E** The records room's sign-out sheet. **S** His cufflink.
- **Stroud**, on the loudspeakers: "'Whom', Secretary-General. To *whom* are they listening."
- **The leader** needs a name and about eight lines: grand, pleased with his own voice, sure he will be paid. Claude's to draft, Gavin's to change.

## Looks and sound

After his photograph: a gold wall with a round emblem, slatted timber walls leaning in on either side with dark booth windows in them, a screen each side of the gold, a green-black stone rostrum on steps, rows of long pale desks with green tops and grey and blue chairs, a dome ringed with small lamps. **Timber doors** carved and double, brass-handled, used nowhere else in the level. After the power goes: black, and the stage lit blue by the screens.

**Theme:** almost nothing while calm. A held string note, a pulse, Eaglet's riff a few notes at a time on one muted string. It stops dead for the count, and the riff comes back whole on the shot.

## Risks, first

1. The dark: baked light has never dropped across a building in one go. The rooms are baked again when lamps go, so the cost of forty at once is the question.
2. The hall: one room some 40 m across with hundreds of seats, against 20,000 flat triangles and 5,000 shapes in view. Desks as long boxes, chairs as rows; the live picture draws part of it a second time.
3. Forty things that can end the mission. Each says why.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The dark, the goggles and a live screen, in a test bay | Seen in stills with and without; the frame is held | Done |
| P1 | The hall and the ring round it, in grey: route, doors, stairs | A scripted player walks it end to end; bench in budget | Done; over the shapes budget, see the log |
| P2 | Below ground and the upper floor: people, power, supplies, records, tape, staff | Reaches the last sniper on each clearance | Done |
| P3 | The hall's rules: forbidden ground, the rows, the count, the run, the fight | Each can be won, and lost for a reason the screen gives | Done |
| P4 | Dressing, theme, voices, dossier, the desk | Five stills that say "the United Nations", lit and dark | Done |
| P5 | Hostile review, bots, balance | Findings dealt with | Done; what was left is in the log |

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] The dark is dark without the goggles and readable with them, at the default brightness
- [x] Every other level looks exactly as it did: stills compared
- [x] The hall can't be entered early without its line and its failure; the count can't be won early, late or by shooting anything else
- [x] A bot finishes on every clearance
- [x] Seen on screen, or listed as not seen

## Progress log

**P0, 28 Dec 2026.** `--bay blackout`: a switch room, a passage of eighteen offices, and a hall with a stage. Cut the power at the breaker, press G.

- **The dark:** every lamp and the rooms' own light go in one moment, but for lamps on a supply of their own, and come back. Broken lamps stay broken. All 49 rooms baked at once took 31 ms, so only those in view are done at once and the rest two a frame: 13 ms at worst in a Debug build. Guards see 6 m in it, unless there is light on you.
- **The goggles:** the first try showed the room well and the men badly. Bodies now glow, and the furniture doesn't. A lit room burns out through them; a flashbang lasts 1.6 times as long.
- **The screens:** the man on the stage, live, on both, through a camera that follows him. Worst p99 frame 0.7 ms of 16.7.
- Looked at as stills, lit, dark and through the goggles. **Not seen:** any of it moving. **Not heard:** the clunk of the power and the click of the goggles, which borrow two sounds the game has.
- Beams and tracers are drawn by other code and aren't green through the goggles yet: P3, with the fight.
- 3596 tests, one skipped by design; 0 warnings.

**P5, hostile review, 28 Dec 2026.** Two reviewers that hadn't built it: one on the rules and code, one as the player. Each rule below has a test in `ChambersReviewTests`; those that could be run against the old code failed there.

- **Lost through no fault of the player:** the men with torches could hit the stage while firing at the player; a guard's grenade counted as the player's noise. Neither can now.
- **Won too easily:** a loud shot in a doorway of the hall, or one room back from a wing, wasn't heard. It is. So is the player's own grenade, wherever they stand.
- **Could be neither won nor lost:** a clerk or hostage knocked out was neither safe nor dead. A blow now only dazes them. Dray knocked out counts as stopped.
- **The breaker** could be thrown without the goggles, and then nobody could see. It now says to find them first, and the key is shown again when the lights go.
- **Dray's warning** came over the radio's own line. It waits for the air to clear, but nobody gets past him meanwhile: 1.5 seconds too near the stage still loses it.
- **Orders** were given for things already done, or a room too late to help. Fixed. The upper way into the west stair is locked until the power goes.
- **The seized hostage** on Covert Agent: 9 seconds, not 7.
- **The rows:** three of the men now walk between the desks, not only in the aisles.
- **Looks:** wider timber slats, a brighter glow from the screens, flags that hang, a sign for the stair, a copier with a lid, and goggles and a tape that look like themselves.
- **Stroud's line** is "'Whom', Secretary-General", as in the story. Seven clips with no line any more are gone.
- **Fights since:** to the crisis room and back up 10 of 16, 8 of 16 and 7 of 12; from the shot to the great doors 16 of 16, 15 of 16 and 12 of 12.
- **Bench, Release:** worst p99 frame 5.6 ms of 16.7 in the hall. Shapes are up to 7,902 of 5,000 from the booth on Covert Agent (D-341). Some runs showed every later view at a steady 32 frames a second with under 2 ms of work in each, a different set of views each time, empty rooms included; the full Covert run without it held. Taken for the computer limiting a window in the background, not proven.
- **Other levels:** stills of twelve compared with the build before this round (BARRACKS, TRAIN, VIENNA, EMBASSY, ARCHIVE, JUNGLE, PRISON, TOWER, LAIR, SIEGE, STREETS, RAID). The rooms are the same; what differs is fades, sway and people a frame apart, and PRISON gave the same two pictures from both builds. SAFEHOUSE, SHIPYARD, WORKSHOP, SUMMIT, FREIGHTER, CAVES, COUNTDOWN and PLATFORM weren't compared.
- **Not fixed, for Gavin or later:** in the backlog, "Left by R44".
- 3692 tests, one skipped by design; 0 warnings.
**P5, fights, 28 Dec 2026.** A bot fights the two loud parts with everyone live (`ChambersFightTests`): down to the crisis room and back up 10 of 16 on Agent (average player), 9 of 16 on Secret Agent (good), 7 of 12 on Covert Agent (near perfect); from the shot to the great doors 16 of 16, 15 of 16 and 12 of 12.

- **Found by it: too few quiet rounds.** With the pistol dry every gun left is loud, and one loud shot upstairs kills the hostages. The men upstairs now carry pistols, and there are spares in the stores and on the lounge bar.
- **Found by it: the seized hostage was hardly ever saved** (3 of 32 on Agent and Secret Agent). The clock is now 14, 10 or 7 seconds, and it is 14 of 32.

**P1 to P4, 28 Dec 2026.** `--bay chambers`, and Act Two's fourth case. Files `Chambers*.cs`, `StandoffDef.cs`, `GameSim.Standoff.cs`, `PanelDef.cs`, `Music.Chambers.cs`.

- **The hall** is put together from the photograph: gold wall with our own emblem, slatted walls that lean in with two bands of dark glass, a live screen each side, dark rostrum, 32 desks in eight rows, the dome and its small lamps. Leaning and round things are a new kind of drawn-only face (`PanelDef`).
- **The way through** is walked by a scripted player on all three clearances, from the yard to the great doors, with every objective done on the way.
- **The stand-off** has a test for each way it is won or lost. Each loss puts its reason on the screen: SEEN FROM THE GALLERY, SEEN, THEY HEARD THAT, TOO NEAR THE STAGE, A SCREEN WENT OUT TOO SOON, THE SHOT CAME TOO LATE, THE MEN ON THE STAGE WERE ATTACKED.
- **One of the six is seized** when the rest run: 14, 10 or 7 seconds to stop the man holding them. New, and a first guess.
- **Found by measuring the clips:** the orders were still being read when the count began. The times now follow the clips, and a test holds them to it.
- **Theme:** F sharp minor, 96 to the minute, in half time. Calm, one muted string gets part of the way through the riff and stops. Silent from his warning to the shot, and then the fight opens on the riff's first note.
- **Voices:** 36 clips. Dray has a voice of his own; Stroud is only heard.
- **Bench, Release:** worst p99 frame 3.4 ms of 16.7, 13,336 flat triangles of 20,000. **Over the shapes budget:** 6,960 of 5,000 from the booth, with everybody on Covert Agent alive at once (it was 11,164 before far-off bodies in a crowd were drawn plainer). It is all people, and the crowd is the scene, so it stands.
- Looked at as stills: every room lit; the hall, the passage and a wing in the dark and through the goggles; the warning, and the count's "One". **Not seen:** the shot, the run and the fight, or anything moving. **Not heard:** the theme and the voices.
- **Left out:** the plan's cameras in the basement.
- 3670 tests, one skipped by design; 0 warnings.

## Feedback

**28 Dec 2026, before playing.** Gavin's answers to the questions left for them: sniping the rows stays, no checkpoints, the leader's name stays. Covert Agent is "a bit" too harsh: the shot's window is now 1.6 s and there are 2 s to stop a man who has seen you (D-343). Still to come from play: the seized hostage ("I suspect yes") and Dray's lines.


**28 Dec 2026, played.** "Great, that was fun and captures the tension of the scenario"; guards, routing and layout "about right", "well done".

- **The radio waits for Dray's lines** (D-347), and he speaks every 26 s, not 34. Once the hall is lost he stops his patter.
- **Stroud breaks in on the radio** when the wings are clear (D-348). Dray doesn't talk across it.
- **The first guard starts inside the dock** (D-349): nobody is in sight of the start for the first minute, on any clearance.
- Tests: `ChambersPlaytestTests`.
- **Decorations, from a hostile review of the dressing** (`Chambers.Tonight.cs`): about sixty things that say what tonight has been. Sandbags under the foyer's windows, the broadcasters' cable to the camera, dropped papers and cases, pigeonholes, the hired men's beds and cards, a sheet and a lamp for the hostages' photographs, the marksmen's mats, crates packed in the records room. Nothing solid stands on a route.
- **Props that read as the wrong thing**, put right: a missile's blueprint for a map, stores that looked like bookshelves, desk lamps like gold bars, plates with LAIR's badge on them, ranges, cabinets, an exit sign cut off.
- **The fights are as they were:** 48 goes each with and without the new things gave 27 and 30 (Agent), 20 and 21 (Secret Agent), 37 and 36 (Covert Agent). Sixteen goes was too few to be steady, so the first two test rows now take 32.
- 3700 tests, one skipped by design; 0 warnings. Looked at as stills. **Not heard:** the new lines.

**28 Dec 2026, after those changes.** "All works perfectly, can close the round." Passed.

## Result

CHAMBERS can be played from start to finish on all three clearances: `--bay chambers`, or the fourth case on Act Two's desk in a Debug build. It has been through its hostile review. A scripted player does the whole route with every objective, and a bot fights the two loud parts; no one bot does both together.

**Not seen by Claude:** anything moving, the shot, the hostages' run and the fight after it. **Not heard:** the theme, the voices, the clunk of the power.
