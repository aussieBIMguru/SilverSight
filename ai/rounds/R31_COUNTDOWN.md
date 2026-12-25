# R31: COUNTDOWN

*Started 25 Dec 2026 · Milestone M11 (mission 16 ◆) · Unattended · Status: Built, waiting for the merge and for Gavin to play it*

## Goal

Build COUNTDOWN, Gavin's own last mission: down the silo round the missile against the clock, Varrick in the blast pit, and out by the flame trench to the boat. A base level, playable by `--bay countdown`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section COUNTDOWN, with the rules for all four builds at its foot. The map is `proposals/countdown_option_a_down.png`. In short:

| Question | Answer | By |
|---|---|---|
| Layout | Down the silo: control room, three gantries each with a launch terminal, the blast pit, the flame trench to the sea | Gavin |
| The clock | Each terminal buys time: a short clock to the first, each one worked adds the time to the next, the third stops the count. Out of time: the missile goes, the mission fails, and the screen says why | Gavin |
| First guesses | Agent 4:00 and +3:00 a terminal; Secret Agent 3:00 and +2:30; Covert Agent 2:30 and +2:00 | Claude |
| Varrick | Behind armoured glass with a microphone, never quiet; his last guards fight. Four junction boxes round the pit work his shutters: break them and the booth opens. Then the telephone, and the floor goes, and he with it | Gavin |
| The escape | The flame trench to the boat as the roof comes in. Covert Agent: 90 s on a second clock. Agent and Secret: no clock | Gavin |
| Ellery alive | Her code adds two minutes, once, said on the radio near the start: "Come home." | Gavin |
| Corvane spared | The blast door across the west service stair stands open, with a hat on a hook beside it | Gavin |
| The wipe (Secret) | 20 s at a terminal in the computer hall off the control room, while the clock runs | Gavin |

Objectives: Agent: stop the launch; beat Varrick. Secret adds: wipe the launch computers. Covert adds: escape before the lair blows.

Story (`STORY.md`, mission 16): beaten, Varrick is on the telephone begging somebody for more time; the line goes dead; he looks more frightened of that than of you. Evidence: the number he dialled. The symbol is on the telephone. Both gifts must work without the earlier missions having been played: take them as two switches on the mission (off by default; a launch argument or a test turns them on) and say in "what the merge must wire" how the saved choices should set them.

## In scope

The level, its people and mission; a clock that fails the mission and is added to; the shutters; the floor going; the second clock; the two gifts as switches; its theme, radio and Varrick's lines, textures; tests; stills.

## Out of scope

The desk's row, the story folder's page, the ending's scenes, reading the saved choices: the merge. LAIR.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The place: the silo and the missile, one way down, walked end to end | A walker goes from the lift to the boat; a test shows no gantry can be skipped | Done |
| P1 | The clock: start, add at each terminal, stop at the third, fail when it runs out | Tests at each clearance; the count is on screen | Done |
| P2 | Varrick: the booth, the shutters, his lines, the telephone, the floor | Breaking four boxes opens it; the staged end plays | Done |
| P3 | The escape, Covert's clock, the gifts, the wipe, people and parties | A scripted player finishes it on all three, with and without each gift | Done |
| P4 | The look: textures, light, theme, five stills | Each still reads as a missile silo under a volcano | Done, as stills; nothing seen moving |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [x] Five stills looked at; what was not seen is listed
- [x] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## What was built

**The place** (`Countdown.cs`, `Countdown.Dressing.cs`, `Countdown.People.cs`). X is east, Z is south, and the missile stands at (0, 0). The silo's shaft is 10 m square; round it at three heights is a ring of walkway 4.5 m wide, railed on the inside.

| Height | What | How you leave it |
|---|---|---|
| 26 m | The lift (start), the control room with its wall of glass onto the missile's nose, the computer hall to the east | The west stair, by a steel door |
| 20 m | **Gantry three: guidance.** You come on at the west side; the terminal is on the north wall | A gate on the east side, shut until guidance is down; then the east service stair |
| 14 m | **Gantry two: fuel.** You come on at the north-east corner; the terminal is on the south wall. Two fuel tanks and four fuel drums: shoot one and it goes | A gate on the west side, shut until the fuel is off; then the west service stair |
| 8 m | **Gantry one: the clamps.** You come on at the north-west corner, by Corvane's door or round it; the terminal is on the west wall | A gate on the south side, shut until the clamps are locked; then the pit's stair |
| 0 m | **The blast pit.** The missile on its launch table, deflectors to fight from, four junction boxes on the walls, and at the north end Varrick's booth behind glass, with a shuttered vestibule beside it | The flame trench's door in the east wall, shut until Varrick is beaten |
| 0 to −2 m | **The flame trench**: 48 m east, down a ramp, burnt black, to a jetty under the dawn and the boat | Stepping aboard ends the mission |

**The shaft is five rooms one over another**, each with its own copy of the whole silo as scenery (walls above and below, the full missile, a lip at each deck, the clamps, the hoses, the doors at the top). A room here cannot look down through another, and the wall drawer cannot put two openings one over another on one edge; so each shaft room's own floor and ceiling are drawn in a texture that is all holes (`clear`), and what is seen through them is that room's scenery. From a gantry you see the missile in front of you, up to its nose and the silo's doors, and down to the launch table. You do not see the other gantries or anyone on them, and nobody on one gantry can shoot at another.

**Who is there**: thirty-two of the volcano's garrison (CAVES' outfit), and Varrick. Seven are there from the start (two in the control room with their backs to the lift, one in the computer hall, four on gantry three). Each stage below is held as a wave, nowhere at all until the gate above it lets go: four on gantry two; four on gantry one and three in the pump room; six in the pit; two in the trench. A pair comes up each stair six seconds after the terminal above it is worked. Nobody below a gate exists to open it from the far side.

**The mission.**

| | |
|---|---|
| Agent | Shut down guidance (gantry three); shut off the fuel (gantry two); stop the launch at gantry one's clamps; break the four junction boxes that work Varrick's shutters; beat Varrick; get out by the flame trench to the boat |
| Secret adds | Wipe the launch computers in the hall off the control room (20 s) |
| Covert adds | Escape before the lair blows (90 s from the floor going) |

Loadout: the rifle, the shotgun, three grenades. Two vests to find (not on Covert). The radio is the usual voice.

**The clock** (`ClockDef`, below). It starts with the first step and is counted at the top of the screen as `LAUNCH m:ss`. Guidance and fuel each add; the clamps stop it. If it runs out the missile is gone from the silo, the objective "Stop the launch at gantry one's clamps" has failed, and `STOP THE LAUNCH AT GANTRY ONE'S CLAMPS: THE MISSILE HAS GONE` stays on screen for as long as the player goes on. Warnings at 60, 30 and 10 seconds.

| Clearance | Starts with | Each of the first two terminals adds |
|---|---|---|
| Agent | 4:00 | 3:00 |
| Secret Agent | 3:00 | 2:30 |
| Covert Agent | 2:30 | 2:00 |

**Varrick.** He is a posed figure in an evening suit at a desk in the booth, with a microphone and a telephone. He talks over the loudspeakers from five seconds in, a line every fourteen seconds, in four sets that follow how far down you are; the pit's set goes round until his shutters go. His lines are lines of the story: subtitles, heard wherever you are. The booth's front is a framed pane nothing goes through (a solid box drawn as glass). The four junction boxes are breaker boxes: shoot one or cut it by hand. With all four out, the vestibule's shutter is let go and goes up by itself, and the last scene runs: four lines on the telephone over 18 seconds, and at 23 seconds the booth's floor, his desk, his telephone and he are gone. Whoever is stood on that floor goes too. Then the trench's door goes up.

**The gifts** are two arguments of `Countdown.Build`, both false unless asked for: `elleryAlive` and `corvaneSpared`. The bays `countdown.ellery`, `countdown.corvane` and `countdown.both` switch them on (`--bay countdown.both`); `countdown` has neither.

- *Ellery alive*: twelve seconds in, the radio says "Sparrow. Launch room code seven one nine four. It buys two minutes. Come home." and two minutes are added, once.
- *Corvane spared*: the doorway at the foot of the west stair onto gantry one is open, its leaf back against the wall, and there is a hat on a hook beside it. Not spared, that doorway is a wall with a shut blast door painted on it, and the way on is by the pump room (three men) and a pipe passage: about 12 m further and a fight.

## Engine rules added

All general; each is small, in its own file, with a test.

- **A clock a mission is played against** (`World/ClockDef.cs`, `MissionDef.Clocks`, `GameSim.LaunchClock.cs`, `Missions/Mission.Clock.cs`). A clock has a label, seconds to start with by clearance (0 for none at that clearance), an objective that starts it (or the mission's start), an objective that stops it, an objective that fails if it runs out, the reason the screen then keeps, things that add time once each (an objective done, or a moment, with a message and a radio line), props that are gone when it runs out, and seconds-left at which it warns. The running clock with least left is what `GameSim.Waiting` returns, so the existing count at the top of the screen shows it.
- **`AvoidRule.OutOfTime`**: a rule nothing breaks but its clock ("escape before the lair blows").
- **`Mission.FailByClock`**: fails an objective of any kind with the clock's own reason in `FailedBecause`.
- **A voice on the loudspeakers** (`TannoyDef`, `MissionDef.Tannoy`, `GameSim.Tannoy.cs`): sets of lines keyed to objectives, one line every so often, as subtitles in a figure's voice at the player's ear; stops at an objective or when he is dead.
- **A floor that goes** (`CollapseDef`, `MissionDef.Collapse`, same file): after an objective, timed lines from a figure, then named props gone, named figures dead and out of sight (nobody's kill), and the player dead if stood in a named room.
- **`UnlockDef.Opens`**: a held door that opens by itself as it lets go.
- Five `SimEventKind`s at the end of the list: `ClockStarted`, `ClockAdded`, `ClockStopped`, `ClockRanOut`, `FloorCollapsed`. The sound director plays the existing chime for the middle two and the explosion for the last two.
- A texture that is all holes, `clear`, for a floor or ceiling that is not to be drawn.

## Seen and heard

Seen in stills, by Claude (in `artifacts/`, not committed):

- `cd-start.png`: stepping out of the lift on Secret Agent, seven seconds in: `LAUNCH 2:53` at the top of the screen, the control room's desks, the red nose through the glass, and Varrick's first line as a wrapped subtitle.
- `cd-control.png`: the control room from the lift: four rows of launch desks with their lamps and dials, the wall of glass, the nose beyond it.
- `cd-g3.png`: gantry three from its north-west corner: the grated deck with its yellow edge, the rail, the missile's shoulder and red nose going up through the ring, the far side of the ring beyond it, a steel box, a man of the garrison, the count on the far wall.
- `cd-g2.png`: gantry two's north side: the two green fuel tanks with their red diamonds, a red drum, the count.
- `cd-pit.png`: the pit from the foot of its stair, looking up: the launch table, the missile towering out of sight with the deck lips round the shaft, the count on the apron's wall.
- `cd-booth.png`: the booth from the apron: Varrick at his desk with the microphone and telephone, behind framed glass.
- `cd-trench.png`: the flame trench from the foot of its ramp: burnt walls, a concrete block, the dawn, the sea and the boat.
- `cd-hat.png` (`--bay countdown.corvane`): Corvane's door standing open at the foot of the west stair, gantry one through it, the hat on the wall beside it. The hat is small: about a dozen pixels.

Not seen or heard:

- Nothing has been seen moving. Nobody has played it. The fight has not been played at all: the whole-mission runs have no garrison in them.
- The count running down on screen, its last ten seconds, the missile going, either failure's words on screen.
- The shutter going up, the telephone scene, the booth's floor going, the trench's door. The drop under the booth with its red light has not been looked into.
- Gantry one and its clamps; the pump room; the computer hall; the stairs; the jetty looking back at the mountain; the shut version of Corvane's door.
- The theme has not been listened to. No voice clips were made (below).

## Short of what was asked

- **You cannot see one gantry from another.** Each shaft room shows the whole missile and the silo's walls, and nothing of the other levels: no men on the gantry below, no fight seen from above. The engine has no opening through a floor.
- **The missile does not rise.** If the count runs out it is simply gone, with the explosion's sound. Nothing is drawn of it leaving, and nobody is hurt.
- **Neither clock kills.** The mission fails and says why, and the player can walk on, as with every failed mission here. Decided so that the reason stays on screen: the HUD hides it once the player is dead. On Covert the lair "blows" as words and a sound only.
- **"As the roof comes in" is not built.** The trench is a run with two men in it and, on Covert, a count. Nothing falls.
- **Varrick does not move.** He stands at his desk in one pose for the whole mission, the telephone scene included, and when the floor goes he is gone between one frame and the next. There is no pose of a man on a telephone.
- **Varrick can be shot once the shutter is up**, by going through the vestibule. That counts as beating him; the telephone lines stop and the floor still goes on time.
- **A grenade over a gantry's rail** lands on the shaft room's unseen floor, 0.4 m below the deck, and lies in the air.
- **The level check gives eight warnings** ("stands in the way through an opening"): the steel boxes and drums along the rails, which are cover put against a fenced opening on purpose, the booth's glass, and one deflector. No errors.
- **No voice clips.** Piper is not on this machine (`tools/voicegen/README.md`). The lines to make are listed under "Text written". COUNTDOWN is not in `Voices.AllLines`, so the test that every listed line has a clip is not affected.
- **Varrick's voice** will be whichever of the four guards' voices his figure's number gives him. He should have his own (`Voices.OfFigure`, `Voices.CastOf`).
- **The garrison wear CAVES' grey**, and Varrick an existing evening suit: no new outfits, to keep out of `PoseClip.cs`.
- **Balance is a guess.** A scripted player with nobody in the way stops the count 55 to 75 seconds after the lift, so on every clearance the first clock is three or four times the bare running time. Whether that is right with thirty men in the way is not known.

## Progress log

- 25 Dec 2026, P0 to P3: engine rules written (clock, tannoy, collapse, `Opens`). Level laid out, dressed and peopled; mission written. First version of the shaft was five open-sky rooms, which passed every test.
- 25 Dec 2026, P4: stills showed the shaft boxed in by its own scenery, which under an open sky is drawn from everywhere. Rebuilt as five roofed rooms with unseen floors and ceilings and scenery of their own. Stills looked at again: eight listed above. Items put on floors and a table (the floating test). 32 tests of the level's own. `.\dev.ps1 check`: ALL GREEN, 0 warnings, 2,409 tests pass and one is skipped by design; `artifacts/smoke.png` looked at (the rig's corridor, as it always is).

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| COUNTDOWN | How is "each terminal buys time" three objectives or one? | Three, in a chain, with "Stop the launch" the third; each lets a gate go | So no gantry can be skipped, and the objective list says which terminal is next. CAMPAIGN's "stop the launch" is the third |
| COUNTDOWN | Is "break his shutters" its own objective? | Yes: "Break the four junction boxes that work Varrick's shutters", given once the count is stopped. "Beat Varrick" is done when he is gone | The player has to be told what the boxes are for |
| COUNTDOWN | What are the junction boxes? | Breaker boxes: shot or cut by hand, either counts | Uses what exists; "break them under fire" is the usual way, cutting is for whoever has cleared the pit |
| COUNTDOWN | What happens when a clock runs out? | The objective fails with the clock's own reason, kept on screen; the missile's props are gone; nobody dies | "The screen says why": the HUD hides the reason once you are dead. Easy to change: `StepClocks` |
| COUNTDOWN | How are the gifts switched? | Two arguments to `Countdown.Build`, and three more bays | Off by default; a test or `--bay countdown.both` turns them on; the merge passes the saved choices |
| COUNTDOWN | What is Corvane's door when he was not spared? | A wall, with the way round by the pump room | A locked door is opened by any guard who walks through it; a wall is not |
| COUNTDOWN | Does Ellery's code need entering? | No: it is added as she reads it | "She radios a code that adds two minutes"; one thing fewer to do against a clock |
| COUNTDOWN | Who are the garrison below each gate before it opens? | Nowhere: held as waves, as SUMMIT's dome is | Guards pass locked doors; anyone below would let the player through |
| COUNTDOWN | The level's class name | `Countdown`, as asked, though `SilverSight.Sim.Countdown` (the struct `Waiting` returns) already exists | Where both namespaces are imported the name must be written in full. One existing test line was changed for it (below) |
| Engine | How is a silo seen from a gantry? | Five roofed shaft rooms with floors and ceilings in a texture of holes, each with the whole silo as its own scenery | Two openings one over another on one edge are refused by `Level`; open-sky scenery is drawn from everywhere |
| Engine | Where does the mission's clock show? | Through `GameSim.Waiting`, ahead of doors and fuses | The count at the top of the screen was already there (R29); one line added to the getter |

## Text written by Claude, for Gavin to check

**Place**: "Under the volcano. The silo". **When**: "0540 hours. The count is running".

**Briefing** (signed H.)

1. "The lift from his dining room goes down to one place, and the missile is in it. It is fuelled, it is aimed at the summit, and its count has started. Nobody is coming. There is you."
2. "The silo goes down in stages: the control room, then three gantries round the missile, then the pit. Each gantry has a launch terminal. Shut down guidance on the third and the fuel on the second, and each puts the count back. Lock the clamps on the first and it stops. Each gate down opens when its terminal is done, and not before."
3. "Varrick is at the bottom, in a booth made to keep a launch out. He will not come out of it and he will not stop talking. Four junction boxes round the pit work its shutters. After him there is one way out: the flame trench, east, to the sea. Marsh has a boat there. H."
4. "At Secret Agent clearance and above: wipe the launch computers in the hall off the control room. It takes twenty seconds and the count does not wait. At Covert Agent clearance: when he is done with, the mountain will not stand long. Be on the boat before it goes."

**Notes**

- Marsh: "I have borrowed a boat. Its owner does not know and I should like to return it. The trench comes out where the cliff is burnt black: you cannot miss it, though I expect you will try. O."
- Quill: "A Kolt, a Harrow, three grenades. Nothing clever this time: there was no time to make it, and nothing I make would go through that glass. Do not shoot the green tanks on the second gantry while you are standing on the second gantry. Pemberton read a count backwards once. We found his watch."

**Objectives**: "Shut down guidance at the terminal on gantry three"; "Shut off the fuel at the terminal on gantry two"; "Stop the launch at gantry one's clamps"; "Break the four junction boxes that work Varrick's shutters"; "Beat Varrick"; "Wipe the launch computers in the hall off the control room"; "Escape before the lair blows"; "Get out by the flame trench to the boat".

**Radio**, the usual voice, as you come to places (clips to make, voice `radio`):

- "The count is running. Three terminals, one to a gantry. The stair is on your right."
- "Gantry three. The guidance terminal is on the north side, past the stair you came by."
- "Gantry two is the fuel. One stray round in those tanks and the whole deck goes."
- "Gantry one. The clamps are on the west wall. Lock them and it goes nowhere."
- "He is behind armoured glass. Four junction boxes round the pit work his shutters."
- "That is the flame trench. It comes out at the sea, and there is a boat. Run."

**Radio**, as things are done (clips to make, voice `radio`):

- "Guidance is down and the count is put back. The east stair. Go."
- "The fuel is off. One more. The west stair."
- "The count has stopped. Now Varrick. He is in the pit."
- "His shutters are up. He has nowhere left to go."
- "He is gone, and the floor with him. The trench, east. Run."
- "Wiped. He cannot build another from that."

**Ellery**, on the radio, if she is alive (a clip to make in her radio voice; it is sent as an ordinary radio line, so today it would be said in the usual voice):

- "Sparrow. Launch room code seven one nine four. It buys two minutes. Come home."

**Varrick, over the loudspeakers** (clips to make in a voice of his own).

At the top:

- "Sparrow! You came by the lift. Everyone does. I had the stairs built for show."
- "Do you know what peace costs? I do. I have the invoice. It is very reasonable."
- "One missile, one summit, one old enemy to blame. And then the whole world buys its umbrella from me."
- "That is the finest control room money ever dug out of a volcano. Touch nothing."
- "Your Registry counts paper clips. I count governments. Tell me which of us is serious."
- "The count is on every wall, Sparrow. I had it made large, so that you could not miss it."

After guidance:

- "Guidance? It knows the way without being told. I hire only the best. Them, and their silence."
- "You have bought minutes. I buy years. That is the difference between a clerk and a man of vision."
- "Peace is a product, Sparrow. Somebody has to manufacture the demand."
- "My guards are paid by the head. Yours, in particular. Do be careful on the stairs."
- "Those tanks are full. I would not fire a gun near them. But then I am not a vandal."

After the fuel:

- "The fuel is aboard already! You are turning off a tap over a full bath!"
- "Do you imagine they will thank you? They will cut your budget and promote the man who sent you."
- "I offered Corvane a fortune to stop you before the stairs. I see now what a fortune buys."
- "One gantry left, and the best of them are on it. I chose them for their lack of imagination."

In the pit, going round:

- "Stopped? Stopped! It is a postponement. I have postponed before. I am very good at it."
- "This glass was made for a head of state. Shoot it all you like. He never did get to use it."
- "Kill him! He is one man with a borrowed gun and a pension. Kill him and I double everything!"
- "Leave those boxes alone! They are not yours! Somebody stop him touching my boxes!"
- "I can make you rich. I can make you a minister. I have made ministers out of much less."
- "You are costing me money by the second, Sparrow. I want you to know that I am keeping count."

On the telephone:

- "No. No, wait. Operator! Get me the number. The other number. Now!"
- "It is Varrick. There has been a delay. Only a delay. I need a little more time."
- "A week. Three days! I have always delivered. You know that I have always delivered."
- "Hello? Hello? ...They have hung up. They never hang up."

**On screen**: "GUIDANCE IS SHUT DOWN"; "THE FUEL IS SHUT OFF"; "THE CLAMPS ARE LOCKED: THE MISSILE STAYS"; "GUIDANCE IS DOWN: THE COUNT IS PUT BACK"; "THE FUEL IS OFF: THE COUNT IS PUT BACK"; "ELLERY'S CODE: TWO MINUTES MORE"; "THE COUNT HAS STOPPED"; "LAUNCH: 60 SECONDS" (and 30, 10); "THE GATE TO THE EAST STAIR IS OPEN"; "THE GATE TO THE WEST STAIR IS OPEN"; "THE GATE TO THE PIT IS OPEN"; "TWO MORE, COMING UP THE EAST STAIR"; "TWO MORE, COMING UP THE WEST STAIR"; "TWO MORE, COMING UP FROM THE PIT"; "THE SHUTTER IS UP: HE IS ON THE TELEPHONE"; "THE FLOOR OF THE BOOTH HAS GONE, AND VARRICK WITH IT"; "THE FLAME TRENCH IS OPEN"; "THE MOUNTAIN IS GOING: NINETY SECONDS TO THE BOAT"; "THE LAIR: 30 SECONDS" (and 10); "THE LAUNCH COMPUTERS ARE WIPED: THERE WILL BE NO SECOND MISSILE". Prompts: "SHUT DOWN GUIDANCE", "SHUT OFF THE FUEL", "LOCK THE CLAMPS", "WIPE THE LAUNCH COMPUTERS".

**Why it failed**: "STOP THE LAUNCH AT GANTRY ONE'S CLAMPS: THE MISSILE HAS GONE"; "ESCAPE BEFORE THE LAIR BLOWS: THE LAIR BLEW WITH YOU IN IT".

**The story's page for mission 16** (not in the story book). In the form of `StoryBook.Cases.cs`:

| Field | Words |
|---|---|
| Title | COUNTDOWN |
| Report | "Down the silo by its three gantries with the count running. Guidance, fuel, clamps. The count was stopped. Varrick was in the pit, behind glass." |
| Finding | "He telephoned somebody for more time and was not given it. The floor of his booth went, and he with it. Out by the flame trench." |
| Margin (Marsh) | "The boat has gone back where I found it. Nobody has asked. O." |
| Noted | "He was more frightened of the telephone than of Sparrow." |
| Found (the evidence) | "The exchange's slip from his booth. The number he dialled is not a number any exchange admits to." |
| Riddle (Marsh, if missed) | "A man who begs writes the number down first. Look beside his door, not behind his glass. O." |

The evidence is the quest item `countdown.number` (`Countdown.Evidence`), on a table in the booth's vestibule: there once the shutter is up, and still there after the floor has gone. The symbol "on the telephone" is not built: the telephone is a plain box that goes with the floor.

## Shared files touched

Appended to, nothing reordered:

| File | What |
|---|---|
| `src/SilverSight.Game/Bays.cs` | One line: the four countdown bays build `Countdown` |
| `src/SilverSight.Game/Audio/Music.Level.cs` | One line in `ThemeOf` |
| `src/SilverSight.Game/Audio/SoundDirector.cs` | Two `LoadLoop` lines; two `case`s at the end of the event switch |
| `src/SilverSight.Sim/Core/SimEvent.cs` | Five kinds at the end of the enum |
| `src/SilverSight.Sim/GameSim.cs` | Three calls after `StepRadioCues()` |
| `src/SilverSight.Sim/GameSim.Countdown.cs` | Five lines at the top of the `Waiting` getter: a mission's clock first. Nothing renamed |
| `src/SilverSight.Sim/GameSim.Unlocks.cs` | Four lines: `Opens` |
| `src/SilverSight.Sim/World/UnlockDef.cs` | One property, `Opens` |
| `src/SilverSight.Sim/World/MissionDef.cs` | `AvoidRule.OutOfTime` at the end of its enum; `Clocks`, `Tannoy`, `Collapse` at the end of `MissionDef` |
| `src/SilverSight.Sim/Missions/Mission.Judge.cs` | One `case` in the rule switch |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | A block of fourteen rows at the end |
| `tests/SilverSight.Tests/World/SharedRulesTests.cs` | One line: `new Countdown(...)` written as `new SilverSight.Sim.Countdown(...)` |
| `assets/levels/halcyon.json`, `assets/levels/custom/example.json` | Regenerated (`.\dev.ps1 levels`): the mission's three new fields |
| `assets/textures/generated/` | Fourteen new PNGs |

New files: `Countdown.cs`, `Countdown.Dressing.cs`, `Countdown.People.cs`; `World/ClockDef.cs`, `World/TannoyDef.cs`; `GameSim.LaunchClock.cs`, `GameSim.Tannoy.cs`; `Missions/Mission.Clock.cs`; `Audio/Music.Countdown.cs`; `SiloPainters.cs`; `CountdownTests.cs`, `CountdownRuleTests.cs`, `CountdownPlayTests.cs`.

Not touched: `Voices.cs`, `PoseClip.cs`, `LevelDef.cs`, `Cases`, `StoryBook*`, `CaseLadder`, and every document but this one.

## What the merge must wire

1. **`Cases.Campaign`**: a row for case 16 `with { Level = Countdown.Bay }`, and its `MissionOf` and `LevelOf` arms. Write the class as `SilverSight.Sim.Levels.Countdown` wherever `SilverSight.Sim` is also imported: the struct `SilverSight.Sim.Countdown` has the same short name.
2. **The gifts.** `Countdown.Build(out problems, elleryAlive, corvaneSpared)`. When the case is started from the desk, build it with the file's saved choices: `elleryAlive` true if Ellery was taken alive in SUMMIT (its "alive" outcome: she was not dead when the mission ended), `corvaneSpared` true if Corvane was alive when LAIR ended. `Bays.BuildRig` only knows bays; either give it the two flags, or map the choices to the bay names `countdown`, `countdown.ellery`, `countdown.corvane`, `countdown.both` (`Countdown.GiftsOf` reads them back). Whatever builds the dossier's page should use the same level.
3. **`StoryBook.EvidenceItem`**: `16 => "countdown.number"`. **`StoryBook.Cases.cs`**: the page above in slot 16, `MarginIsMarsh` true.
4. **Voices**: add `AddHandlerLines(lines, Countdown.Build())` to `Voices.AllLines` once Piper is to hand, then `--make-voices`. Give Varrick a voice of his own (`Voices.OfFigure` by `Countdown.Varrick`, a row in `CastOf`) and add his lines (`Countdown.VarrickAtTheTop`, `VarrickAfterGuidance`, `VarrickAfterFuel`, `VarrickInThePit`, `VarrickOnTheTelephone`). Ellery's line wants her radio voice: a `ClockAddDef` says its line in the mission's radio voice, so that needs a voice on `ClockAddDef` or the line sent another way.
5. **Test lists**: add the bay to `Bays` in `FloatingThingsTests.cs`, `SolidThingsTests.cs` and `HouseFrontTests.cs`, and to `BuiltLevels` in `BadgeTests.cs` and `DossierLayoutTests.cs` once row 16 has its level. `CountdownTests.NothingFloats_AndNothingSolidPlugsAWay` already holds the level to the first two.
6. **The ending.** The mission ends as the player steps onto the boat; the ending's three scenes (`STORY.md` §5) start there. Marsh's line on the radio ("Do come home...") is the ending's, not this level's.
7. **LAIR ends at the lift.** This level starts inside the lift car at the top of the silo with its doors open.
8. **Likely conflicts**, all unions: `Bays.cs`, `Music.Level.cs`, `SoundDirector.cs` (the `LoadLoop` block and the end of the event switch), `SimEvent.cs` (the end of the enum), `GameSim.cs` (the run of `Step...` calls), `MissionDef.cs` (the end of `AvoidRule` and of `MissionDef`), `Mission.Judge.cs` (the rule switch), `UnlockDef.cs`, `TextureCatalog.cs` (the end of the list), `TextureGenTests.cs` if another level raised the count's cap (there are 268 here; the cap is 280 and four levels' worth will pass it), `assets/levels/*.json` (regenerate with `.\dev.ps1 levels` after merging, do not merge by hand).
9. **`KICKOFF.md`, `HANDOVER.md`, `DECISIONS.md`, `CAMPAIGN.md`, `STORY.md`**: not touched here. The decisions table above has the rows; `CAMPAIGN.md`'s row 16 should say the count's numbers and that "stop the launch" is three terminals.

## Feedback

The hostile review and what it changed are in [`R34_COUNTDOWN.md`](R34_COUNTDOWN.md); where the two differ, that file is the later.

## Result

Open: waiting for the merge, and for Gavin to play it.
