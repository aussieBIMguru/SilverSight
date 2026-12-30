# R55: FORTRESS

*Written 30 Dec 2026 · Milestone M17, Act Two mission 14 ◆ (planned as BASE, then "the assault") · Unattended · Status: Play-test (played twice, "almost perfect"; the last two fixes are not) · After R54*

## Goal

`--bay fortress` is playable: up the terraces of a walled island villa at night with the power cut, in through its dark halls beside an assault team, down a hidden lift to a clean white laboratory full of glowing tanks that must not be hit, and all the way back out to the boat with the villa's own drone guns turned on its guards.

## Gavin's brief, 30 Dec 2026, in his words

- "I think we might rename from ASSAULT to FORTRESS maybe? We're basically doing a forwrard assault on a core Meridian installation"
- "The setting is on a private island in Italy, sandstone and marble, lavish and opulent. A lit shoreline visible in the distance then ocean in the other. It's generally a walled and tiered exterior with some zones with guards and others with drone guns that emerge from hidden areas behind sliding wall panels, floors etc."
- "Drone guns are new and generally take about 5 shots to destroy, they take a 0.5 or so to begin firing as their barrels begin, and will sustain fire until they have to reload which takes a second or so, so youc an peek out from cover to fire at them in that period. They sustain for maybe 3 seconds or so or until they can't see you?"
- "Part of the objective here is to also find and cut the power for the compound, it's night and we will use night vision to take the fortress by force"
- "After we make our way up various zones outside in the terraced entryway towards a large villa compound within, we clear the way for a forward assault team, who use charges and half the team either side to storm the main villa, which is in the dark, but the guards are prepared and also have night vision on them, as well as balaclavan looks. The team enters a firefight with them in the main entryway, and we're told by Hask to leave them to it and seek out the way down."
- "We fight our way through lavish corridors and rooms when emergency lighting kicks in eventually as well as alarms, and guards begin to spawn in the level regularly until we get to the lift down, which we need to find behind a hidden wall panel that we identify on a blueprint we find in the study of the house nearby"
- "Once in the lift, it takes us down to a laboratory environment, slick and clean sterile lighting. The guards down here are dressed in blue hazmat suits with weapons drawn, and we fight our way through corridors and guard rooms and an airlock. We end up in a large lab filled with glowing cyan tubes that contain viral agents, our handler says he doesn't know what is in them but avoid them with your fire. We then get ambushed and have to fight our way through a few labs with these in them, and if we hit the tubes the room fills with green gas and we lose, reason: TANKS COMPROMISED."
- "Once we get to the main lab, we hack into their systems using QWorm and are warned by Quill that we're currently surrounded by an experimental viral agent, a video screen in the room flicks betwen 3 scenes, one of them moving the agent between labs, another of it filling a room and prisoners collapsing and the third of them carting it onto a plane. Quill tells us he's found their main base and masterplan, Haven - and it's currently being set up as we speak, the compound is due for transport tomorrow, they've located their destination in the Arctic circle where Haven is located."
- "Finally, Quill activates blast shields around the tanks, which he frustratingly criticizes for being left down anyway, almost as if it was dramatic show and effect, like Meridian knew we would find this. Stroud beams in on the radio 'Clever little bird, but we're one step ahead of you as always'. An alarm sounds, Hask says 'Get out of there, Eaglet'."
- "We can't destroy this facility, but we can bring in teams to contain it, we finish the mission fighting our way back to the surface with guards firing down on us, but Quill bgins to acviate hidden drone guns as we go to help with the large volume of guards. The mission ends when we make it back to the boat at the end, but we fight our way back out through guards and rooms we went through before"

And while it was being planned: "final mission will likely end up being called HAVEN vs BUNKER".

## Settled questions

| Question | Answer | By |
|---|---|---|
| The name | FORTRESS. Gavin's own "maybe", taken as the answer | Gavin, 30 Dec 2026 |
| Secret Agent | Take a sealed sample from a cold store off the labs, for Quill: it sets up the last mission, where the plague is made harmless | Gavin, 30 Dec 2026 |
| Covert Agent | Free the test prisoners held off the labs | Gavin, 30 Dec 2026 |
| Where is the study? | In the villa's far wing: read the blueprint, then double back to a panel already walked past | Gavin, 30 Dec 2026 |
| How is it run? | Unattended to the end, then two reviews, one of the code and one as played | Gavin, 30 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **Drone guns:** 0.5 s to spin up, up to 3 s of fire, 1 s to reload, about five shots of the Crimson 8 to break. Losing sight of you ends the burst. These replace the numbers in `ACT2.md` §3. A panel slides and it can be heard before it can fire.
- **They have a supply of their own,** so cutting the power doesn't stop them, and the dark doesn't fool them.
- **You begin with the goggles.** The power is cut from a generator house on the way up, before the last terrace.
- **The guards' goggles** mean the villa's men see you in the dark as well as in the light. They are drawn with them on.
- **The assault team can't be lost and can't lose:** nothing there fails the mission, and their fight goes on behind you.
- **Reinforcements** come in pairs at intervals from the emergency lights until the lift goes down, with a cap on how many are up at once, never into sight.
- **Only your own rounds and blasts break a tank.** Guards' rounds stop at them: failing for a shot you didn't fire isn't fair. The tanks are safe from everybody once the shields are up.
- **The sample and the prisoners** are both off the labs before the main one, and can still be reached on the way back.
- **One vest,** about halfway. **No checkpoint.**
- **The team that contains the place** is heard on the radio and met on the way out in the entry hall.
- Hidden evidence and the Meridian's mark, one of each.

## Layout

Up from the sea, down under the house, and the same way back.

1. **The landing.** A stone jetty and the boat. Mainland lights along one side, open sea on the other.
2. **The lower terrace.** The sea gate, a walled garden with guards.
3. **The gun court.** A marble court with nobody in it, and drone guns behind its panels and under its floor.
4. **The middle terrace.** Fountains, stairs both sides, guards. **The generator house** off it: cut the power here.
5. **The upper terrace.** Dark now. Guards and guns together, up to the villa's front.
6. **The entry hall.** The team stack on both sides of the doors, blow them, and go in. A gunfight you are told to leave.
7. **The villa.** Gallery, dining room, music room, library, and the study in the far wing. Emergency lights and the alarm come on part way. The panel is in a room you passed.
8. **The lift.**
9. **The laboratory.** Reception, guard room, airlock, first lab (tanks, and the warning), second lab (the ambush), cold store (Secret), cells (Covert), the main lab with the screen.
10. **Back.** Lift, villa, hall, terraces, boat.

## Objectives

| Agent | + Secret Agent | + Covert Agent |
|---|---|---|
| Cut the power · Clear the way for the assault team · Find the way down · Hack the main lab · Keep the tanks whole · Get back to the boat | Take a sealed sample | Free the test prisoners |

## The words, first draft ◇

Gavin's are in bold.

**Hask, landing:** "The team is ten minutes behind you, Eaglet. They need the lights out and the front steps clear."
**Quill, first gun:** "That wall is moving. Walls oughtn't. They fire for three seconds and then they have to reload: go then."
**Hask, power cut:** "Lights out. Goggles on. They'll have thought of that, so don't expect them to be blind."
**Hask, hall:** "Leave them to it, Eaglet. There's a way down in that house. Find it."
**Quill, blueprint:** "There's a shaft on that drawing with no door to it. You've walked past it."
**Hask, first tanks:** "I don't know what's in those, and I don't want to find out. Keep your fire off them."
**Quill, the hack:** "Eaglet, don't touch anything. That is an experimental viral agent, and you are standing in the middle of it."
**Quill, Haven:** "I have it. The master plan, and the main base: Haven. It's in the Arctic Circle, they're setting it up as we speak, and this lot goes there tomorrow."
**Quill, shields:** "Blast shields, up. Why were they ever down? One would think it was all for show. As if they knew we'd find it."
**Stroud:** **"Clever little bird, but we're one step ahead of you as always."**
**Hask:** **"Get out of there, Eaglet."** Then: "We can't destroy it. We can shut it in. The teams are on their way."
**Quill, the way back:** "I have their guns. Do keep to the middle of the path."

## In scope

The mission, drone guns as enemies and turned to our side, the tanks and their gas, the shields, the three-scene screen, reinforcements at intervals, the hazmat look, its theme, voices, desk entry, story page and photograph.

## Out of scope

SURFACE and the last mission. A squad you command. Any checkpoint.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** drone guns (hidden, spin-up, burst, reload, broken, changing sides); tanks, gas and shields; reinforcements at intervals; the breach | Each has a test | Done |
| P1 | The ground, walkable from the boat to the main lab and back | A walk; inside the drawing budget | Done; one view 116 triangles over |
| P2 | People, objectives, radio | Bots finish at each clearance; every objective met | Done |
| P3 | Dressing, light, the screen, the theme, voices, the desk | Stills looked at | Done |
| P4 | Two hostile reviews, fixes, write-up | Findings dealt with | Done |

## Risks

- **Length.** Everything is walked twice, with no checkpoint. The way back has to be quick and different: Quill's guns, new men, new light.
- **Drone guns nobody can learn from.** The first must be met alone, with cover, and heard first.
- **An instant loss late on.** The warning comes before the first shot is fired near a tank, and ambushers mustn't stand in front of one.
- **Terraces one above another** are long sight lines: watch the drawing budget.
- **MANSION and LAIR.** This villa is marble and dark, not timber; the laboratory is white, not rock.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [x] It can be done from start to end on each clearance (by bots)
- [x] No stage can be skipped, and none can stick (by the bots' runs and the tests of its doors)
- [x] A drone gun can be beaten from cover in its reload, and never fires before it has been seen or heard
- [x] A guard's shot never costs the mission a tank; a player's always does until the shields are up
- [x] Every line has a clip that is found (the voice maker's own count: 938 of 938)
- [x] It reads as an Italian island villa, and then as a laboratory, in five stills
- [x] Seen on screen, or listed as not seen
- [x] HANDOVER, DECISIONS, BACKLOG, ACT2 and ACT2_STORY are current

## Progress log

- **30 Dec 2026.** Planned from Gavin's brief and four answers.
- **P0, 30 Dec 2026.** Built and tested, each rule in a small level of its own: drone guns (`DroneGunDef`), tanks and gas (`TanksDef`), men who keep coming (`ReinforcementsDef`), doors blown in by a team (`StormDoorsDef`), a lift that comes back (`LiftDef.ReturnsAfter`), emergency lights (`EmergencyDef`), an alarm nobody presses (`BellDef`), men with night vision (`GuardDef.NightEyes`). Found by the lift's test: going down in a lift counted as a fall, and killed. The whole suite passes. **Not seen on screen or heard yet:** the drone gun, its sounds, the gas. The suite takes 4½ minutes in Release against 20 in Debug, with the same answers, so this round runs it in Release.
- **P1 and P2, 30 Dec 2026.** The whole place is laid out and furnished, and the mission can be finished on all three clearances: by a bot with nobody shooting back, and in one life with everybody shooting (24 runs each; the test wants 10, 8 and 8 won). It took these changes to get there, all by bots and none played: the court's guns see less far, so they are met one at a time, and a round from one does 1.8; the guards' aim is 0.27 of the usual, 0.42 on the hardest clearance; **two vests** and not one (the generators, the guard room), because everything is walked twice. Faults found by the fights and fixed, each with a test: men on the villa's terrace came down through the locked gates and left them open, so the generators could be skipped (`UnlockDef.HoldsGuards`, which also takes the gate out of the guards' ways); a man on the steps with his hands up was never "clear"; two radio lines could never be heard. The whole suite passes (4,984). **Not seen on screen yet:** any of it.
- **P3, 30 Dec 2026.** Dressed, lit and looked at, in some forty stills. The first ones showed terraces like cave rock, a yard too dark to read, green computer screens for tanks, boarded-up cell doors and emergency lamps that lit nothing: all changed (sandstone blocks and flags, a white floor, cyan tanks, barred doors, stronger red lamps). New outfits: `night_guard` and `hazmat`. The theme (`Music.Fortress.cs`), 25 voice clips, the desk entry, story page and photograph are in. A broken tank now gives "TANKS COMPROMISED" as the mission's reason as well as the cause of death.
  - **The three-scene screen is filmed, not painted.** Gavin saw the painted ones: "those video shots looked very cartoony, ideally theyre more like ingam look/fell". They are now three real rooms west of the laboratory, with no way in, filmed live by the camera that CHAMBERS' screens use, which can now cut between scenes (`LiveFeedDef.Cuts`, `Fortress.Film.cs`): suits wheel a tank down a passage, gas fills a ward and the prisoners in it go down, and a tank goes up an aeroplane's ramp.
  - **Drawing:** worst p99 3.7 ms of 16.7 on this machine; 16,398 flat triangles of 20,000, and 5,116 shape triangles of 5,000 in one view, up the steps from the jetty. Left (D-468 went further).
  - **Not heard:** the theme, the guns, the voices.
- **P4, 30 Dec 2026.** Gavin's eleven points and the two reviews' findings dealt with, in the tables below. Some twenty-five new stills looked at; they found the boat hidden behind a wall and the garden walled off from the sea, both mended. The whole suite passes (5,046). Bots finish it 20, 13 and 20 times in 24. Worst p99 3.5 ms of 16.7; four outdoor views are over 5,000 shape triangles, the worst at 5,595 (D-513).

## Feedback

- **30 Dec 2026, of the screen's stills:** "those video shots looked very cartoony, ideally theyre more like ingam look/fell". Done in P3: filmed in the game itself.
- **30 Dec 2026, played:** "played it, generally decent, some feedback", in Gavin's words. What was done about each is in the table under it.
  1. "boat looks jank, reuse speed boat again"
  2. "there are flat 2d planar walls aside tairs on the terraces"
  3. "there is a lot of talking in the labs once you install quillworm, you barely get to the lift and theyre still talking"
  4. "when you install quillworm ideally labs go into emergency light mode also and blast shields go up immediately on tanks"
  5. "em lighting should overload your nigt vision, so when it goes u pit encourages us to leave nvision so by lab weve taken it off"
  6. "viral sample shuldnt look like a file, make it test tubes or a chem kit"
  7. "when i went into the power room on terraces it glitched out, lookd like wall clips"
  8. "occasionally walls clip when em lighting is on, backfaces flicker"
  9. "maybe the lab doors shut briefly before we can escape, quill overrides them eventually using quillworm, that way dialog fits in and guards can positon in the escape in other rooms bvefore the lift"
  10. "when hakced guns hit eneies they say wtach your shots etc."
  11. "stroud/strauss is named on radio, shouldnt be, ujust 'voice'"

| # | What was done | Known by |
|---|---|---|
| 1 | RETREAT's speedboat, alongside, with a gangplank down to it through a gap in the balustrade. The mission ends on the plank | Seen; a test |
| 2 | Every flight, court and terrace wall has thickness and a marble top, and beds of earth behind where there was a drop | Seen; a test |
| 3 | Fewer and shorter lines, and all of them are over before the laboratory's door opens. "We can't destroy it" is in the lift | A test |
| 4 | The worm puts the laboratory on red emergency light, and the shields come down over the tanks at once | Seen; a test |
| 5 | Goggles wash out to near white wherever emergency light is on, with a word about it, in the villa and in the laboratory | Seen; a test |
| 6 | Four stoppered tubes in a steel rack | Seen |
| 7 | The generator house was two solid blocks that filled the room as its door opened. It is four walls and a roof now | Seen from both sides; a test |
| 8 | **Not reproduced.** One wall hung in the study wing's arch was found and moved, and the strips of floor and wall inside doorways, which stayed lit when the rooms either side went dark, now change with them. Either may be what flickered; it wants Gavin's eye | Not confirmed |
| 9 | The main laboratory's door shuts on the worm for about half a minute, "THE DOOR HAS SHUT ON YOU", until Quill lets it go; the men on the way back take their places meanwhile | Tests |
| 10 | "Watch it" is said only by men hit by their own side, on every level | A test |
| 11 | The caption is VOICE | A test |

**30 Dec 2026, played again:** "almost perfect, two fixes".

| Gavin's words | What was done | Known by |
|---|---|---|
| "in the video footage a guard walks through the tanks in two of the three clips" | The trolleys never moved: they were plain scenery, which is drawn into its room, so the crew walked on through them. They are staged now, and go along with the crew | Seen, on the screen itself; a test |
| "the speedboat is garbled on the front, same happens in the retreat level as a result" | A mesh's quads take their third corner from the other three, so every plate that narrows was skewed. The hull, deck and windscreen have their true corners now (`VehicleModel.Plate`), in both levels | Seen in both; a test |

### The two reviews

One read the code, one judged it as played by its bots, stills and script. What they found, and what was done:

- **The lift** could be left with things still to do below, could be walked into while it was away, and killed men on the terrace over it. It is barred while it is away, and says what is left.
- **The breach** hurt people through the wall. Blasts there now need a clear line.
- **Drone guns** could be walked through once broken, hit as hard at 15 m as at 3, and set off "Watch it"; a friend with the controls shot at them. All mended.
- **The panel in the music room** was the only odd piece of wall, so the drawing wasn't needed. The wall is five equal bays now, and nothing says "use" at the third until the drawing has been read.
- **The ambush** drew men from two other rooms; those hold. The far wing was empty on the way back; it has three more men.
- **Lines** that praised the wrong thing, or came too late to help: the tanks' warning now comes in the passage, before the first room with one in it.
- **Lamps** that stayed lit after the cut, and laboratory benches with a workshop's scratches: both gone.

Found while mending those: guards "forced" the doors of the barred lift from outside, which left it shut to its planner for good, and stuck a third of the bots at the top. A door the mission holds can't be forced now. And a balustrade with a gap cut in it is drawn as a solid wall, which hid the boat behind two metres of stone and walled the garden off from the sea: both have their gaps as edges of their own.

## Result

FORTRESS is built, reviewed twice, played once by Gavin, and changed to all eleven of the points Gavin made, but for the flicker, which was never reproduced. Those changes haven't been played.

- **Changed on other levels too:** "Watch it" is said only by men hit by their own side; laboratory benches in `RoomFitter` are clean panels; doors a mission holds shut can't be forced by guards.
- **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **To judge by feel:** the half minute shut in, how white the goggles go, the guns' numbers, how hard the way back is with no checkpoint.
