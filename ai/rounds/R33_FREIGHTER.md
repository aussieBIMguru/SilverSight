# R33: FREIGHTER

*Started 25 Dec 2026 · Milestone M11 (mission 13, new) · Unattended · Status: Built; waiting for Gavin to play it*

## Goal

Build FREIGHTER, a new mission Gavin chose to fill the join after TOWER: board the front company's supply ship at sea in a storm, fight from the bow to the bridge, and take her boat to the island. A base level, playable by `--bay freighter`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section FREIGHTER, with the rules for all four builds at its foot.

| Question | Answer | By |
|---|---|---|
| Aboard, and the end | Over the bow, up the anchor chain, at night in a storm; one way aft: foredeck, the holds, the deck cargo, the superstructure, the bridge. Thunder to shoot under. Lower her boat and leave her adrift; CAVES starts as it lands | Gavin |
| Whose ship | Calder & Voss's (TOWER's company), crewed by Varrick's people in oilskins | Claude |
| The stages | Each ends at something done there: a hatch that is opened from the hold beneath it, a gangway lowered, a card on the bosun, the bridge's door | Claude |
| The sea | The ship stands still and the sea goes by (TRAIN's rule), with a roll if it can be had cheaply; SHIPYARD's storm: lightning, then thunder that covers a shot | Claude |

Objectives (Claude's, for Gavin to check): Agent: reach the bridge; stop her engines; lower the boat and go. Secret adds: photograph the cargo in the second hold. Covert adds: bring down the radio mast before you reach the bridge.

Story, for the merge and for Gavin to check: the Barnacle planted in SHIPYARD (mission 7) is how the ship was found; TOWER ends with "an island" and this is how you get there. Propose its turn, its evidence and where the Meridian's symbol is, in this file. The radio is Hask's.

SHIPYARD's ship (`Shipyard.Ship.cs`) is a moored freighter seen from a quay: look at it, and make this one a different ship seen from her own deck, not the same boxes.

## In scope

The level, its people and mission; the storm and the sea; the boat; its theme, radio lines, textures, outfits; tests; stills.

## Out of scope

The desk's row, the story folder's page, renumbering: the merge. CAVES's start is unchanged.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The ship: bow to bridge, the gates between stages, walked end to end | A walker goes from the anchor chain to the boat; a test shows no stage can be skipped | Done |
| P1 | The storm and the sea | Thunder covers a shot; the sea goes by; rain | Done, without the roll |
| P2 | People, parties, objectives at each clearance, the engines, the boat | A scripted player finishes it on all three | Done |
| P3 | The look: textures, light, theme, five stills | Each still reads as a cargo ship at sea at night in a storm | Done; stills looked at |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [x] Five stills looked at; what was not seen is listed
- [x] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## What was built

**The ship** (`Freighter.cs`, `.House.cs`, `.Sea.cs`, `.Dressing.cs`, `.People.cs`). The *Oriel Voss*: 140 m long, 16 in the beam, X running aft. Her weather deck is at 0, the sea 4 m below it, her holds' floor 4.8 m under the deck, the top of her deck cargo and her upper deck at 2.8, her bridge deck at 5.6. Six stages, one way, each ending at a locked door that something in that stage opens:

| # | Stage | What is there | What ends it |
|---|---|---|---|
| 1 | **The foredeck** (40 m) | Her bows with the windlass and both chains, a winch, ventilators, lockers, the companion house with the foremast stepped on it, the breakwater | The companion's door: a steel-cased reader, and the **card is on the bosun** beside it |
| 2 | **The holds** | Down 24 steps inside the house. Two holds, each 18 by 12 m and 4.4 high, cargo in stacks with lanes between, one door in the bulkhead. In the second, two long steel cases on cradles | **The hatch**, at the head of the stair up out of the second hold, shut until its **gear is worked from the hold**: on the far side from the stair's foot |
| 3 | **The deck cargo** | Out under a hood onto the deck among containers; a stair of crates between two of them up onto a stack that crosses the whole ship | **The gangway** from the stack's top to the house, hauled up until **its winch is worked** on the stack |
| 4 | **The house** | The fore gallery with the wireless mast on it; an alleyway with the mess, the pantry, the wireless room and the master's cabin off it; the stair up; a passage on the bridge deck | **The bridge's door**: a lock, and the **key is on the master** in his cabin |
| 5 | **The bridge** | The wheelhouse, with three windows over the whole length of her, the wheel, the telegraph, a chart table; the chart room behind | **The lee door** to the starboard wing, held shut by the wind until the **telegraph is rung to stop** |
| 6 | **The boat deck** | Down the wing's stair. The boat in its davits, the falls' winch, three men who were waiting | **The gate** to the ladder down her side, shut until the **boat is lowered**. Standing in the boat ends the mission |

The well deck over the two holds is awash and chained off at both ends: it is looked along and shot along and nobody walks it, which is why the way is below. A test shuts each of the six doors in turn, and takes out each of fifteen rooms in turn, and shows the boat cannot then be reached.

She is not SHIPYARD's ship. That one is a moored hull seen from a quay: one deck, two hatches as lids, a house you cannot enter. This one is gone through at four heights and has an inside.

**The storm and the sea.** `StormDef` as SHIPYARD has it: lightning on a fixed rhythm, thunder three seconds behind it for a second and a half, a shot fired under it heard by nobody; rain. `PassingDef` as TRAIN has it: the sea itself slides past at 6 m/s with 32 breaking crests alongside that come round again, and a cross swell that runs whatever she does. The engine telegraph is a `Brake`: ring it and the sea slows to a stop over seven seconds.

**Who is aboard.** 34 on duty: 5 on the foredeck, 4 and 5 in the holds, 6 at the deck cargo, 7 in the house, 4 on the bridge, and 3 on the boat deck who are held (`UnlockDef.Wave`) until she has stopped. Twelve more in six pairs who come forward at you: up the companion, through the bulkhead, down the hatch when it opens, over the gangway when it drops, down from the bridge, and up from below once the engines stop. Oilskins on deck, overalls and hard hats below, uniforms on her officers.

**The mission.**

| | |
|---|---|
| Agent | Work the hatch gear in the second hold; lower the gangway to the house; reach the bridge; stop her engines; lower her boat; go down to the boat |
| Secret adds | Photograph the cargo in the second hold |
| Covert adds | Bring down the wireless mast before you reach the bridge |

Loadout: the rifle, the silenced pistol, a knife, three grenades. Kit: a camera and one charge (eight seconds of fuse, for the mast). Two vests aboard, in the bosun's store and among the deck cargo. Hask is on the radio: nine lines as you come to places, seven as things are done.

On Covert, stepping into the wheelhouse with the mast still standing fails that objective, and the reason stays on screen: "BRING DOWN THE WIRELESS MAST BEFORE YOU REACH THE BRIDGE: YOU WENT ON WITHOUT DOING IT". On Agent the mast can still be blown down; nothing asks for it.

## Proposed for the story (for Gavin to read; nothing in `STORY.md` is changed)

**13. Freighter.** The *Oriel Voss*, Calder & Voss's one ship, found by the Barnacle put on her in the shipyard. Over her bows in a gale; out by her boat.

- *Turn:* she is not a supply ship. Her second hold has two long steel cases signed out as "survey instruments", and they are the missile's fuel: **the launch is waiting for this ship.** Left adrift with her engines stopped, she is why there is still a clock to beat when you reach the silo; they will come out for her at first light.
- **C** Marsh's note: the register has her carrying mineral samples *outward* on every voyage, to an island made of rock.
- **E** *The master's standing orders, in Varrick's hand:* "If she is boarded, open the sea cocks. The cargo is worth more than the ship, and the ship more than the crew." It is the quest item `freighter.orders`, on the table in the pantry off the mess: a dead end, off the way.
- **S** *Painted on her side by the head of the ladder, where a ship's load mark goes:* a ring with one line through it. A load mark's line lies level. This one stands upright. Seen as you go down to the boat.
- *Marsh, if the evidence is missed:* "A master who is told to drown his own crew keeps the order where he keeps the bottle. O."
- *Why CAVES can start on the beach:* she is the only thing afloat the shore watch will not fire on, and it is her boat that lands. On Covert the mast is down first, so the island never hears she was taken.

**The story book's page**, in the form of `StoryBook.Cases.cs`:

| Field | Words |
|---|---|
| Title | FREIGHTER |
| Report | "Boarded the Oriel Voss over her bows in a gale. Through her holds and over her deck cargo to the bridge. Engines stopped; left adrift. Away in her boat." |
| Finding | "She carries the fuel. The launch cannot go until she arrives, and she will not arrive tonight." |
| Margin (Hask) | "They will fetch it by launch when the sea goes down. That is a day. Do not spend it. H." |
| Noted | "Two cases in the second hold, shipped as survey instruments. Photographed." |
| Found (the evidence) | "The master's standing orders, in Varrick's hand. If boarded, sink her." |
| Riddle (Marsh, if missed) | "A master who is told to drown his own crew keeps the order where he keeps the bottle. O." |

## Engine rules added

All general: any level can use them. Each has a test (in `FreighterRuleTests.cs`, with FREIGHTER as the level it is tried on).

- **Things that change when an objective is done** (`SceneChangeDef`, `MissionDef.Changes`, `GameSim.Changes.cs`). Props named in `Shows` are not there until the objective is done; props named in `Hides` are gone after it. `WhenGone` names a prop whose going brings the change as well, for something that can be done on a clearance with no objective for it. Used for the boat (davits, then water), the mast (standing, then a stump and a length across the rail) and the gangway's hauled-up plate. `LevelBuilder.Staged` adds scenery that can be taken away like this.
- **Something that must be done before a place is reached** (`ObjectiveDef.Before`, `Mission.Before.cs`). Stand in one of the rooms with the objective still open and it fails, with its own reason (`Mission.TooLateReason`).
- **A brake with its own words** (`DeviceDef.Says` and `UseSeconds`, now read by `DeviceKind.Brake`): the telegraph says "RING STOP ENGINES" and "STOP ENGINES: SHE IS LOSING WAY", not TRAIN's. A brake with no door of its own opens nothing by itself; the lee door is a `MissionDef.Unlocks` entry.

Found on the way, not changed: **a railed side with an opening in it is drawn as a wall all the way along**, to the room's full height (`RoomMeshBuilder.AddEdge`). The gallery and the boat deck are each cut into pieces so that no railed side has an opening in it. The top of the deck cargo was left: its aft side is a low wall with the gate in it.

## Shared files touched

Appended to or changed by a line or two, nothing reordered:

| File | What |
|---|---|
| `src/SilverSight.Game/Bays.cs` | one line: the bay and its stage bays |
| `src/SilverSight.Game/Audio/Music.Level.cs` | one line in `ThemeOf` |
| `src/SilverSight.Game/Audio/SoundDirector.cs` | two `LoadLoop` lines |
| `src/SilverSight.Game/Audio/Voices.cs` | one `AddHandlerLines` |
| `src/SilverSight.Sim/GameSim.cs` | one call, `StepChanges()`, after `StepUnlocks()` |
| `src/SilverSight.Sim/World/MissionDef.cs` | `ObjectiveDef.Before` and `MissionDef.Changes`, each at the foot of its record |
| `src/SilverSight.Sim/Missions/Mission.cs` | one branch in `Step` (too late), one clause in `Settle`'s reason |
| `src/SilverSight.Sim/Gear/Devices.cs` | two lines: the brake's prompt and message |
| `src/SilverSight.Sim/World/LevelDef.Gear.cs` | one line of comment on `DeviceDef.Says` |
| `src/SilverSight.Sim/World/LevelBuilder.cs` | `Staged`, a new method |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | a block of twelve rows at the foot |
| `assets/levels/halcyon.json`, `custom/example.json` | regenerated by `.\dev.ps1 levels` |

New files: `Freighter*.cs` (five), `GameSim.Changes.cs`, `Mission.Before.cs`, `SceneChangeDef.cs`, `Music.Freighter.cs`, `FreighterPainters.cs`, twelve textures, sixteen voice clips, four test files. `PoseClip.cs`, `SimEvent.cs`, `LevelDef.cs`, `TextureGenTests.cs`: not touched.

## What the merge must wire

FREIGHTER is playable by bay and nothing else.

1. **`Cases.Campaign`**: a row for case 13 `with { Level = Freighter.Bay }`, and `Cases.MissionOf` / `Cases.LevelOf` entries with a `FreighterLevel` lazy, as the other levels have. CAVES, LAIR and COUNTDOWN move down one.
2. **`StoryBook.EvidenceItem`**: `13 => "freighter.orders"` (`Freighter.Evidence`).
3. **`StoryBook.Cases.cs`**: the page above in slot 13, with the margin as Hask's.
4. **Test lists** left alone so as not to collide with the other three builds: add `Freighter.Bay` to `Bays` in `FloatingThingsTests.cs`, `SolidThingsTests.cs` and `HouseFrontTests.cs` (and to the list `FloatingThingsTests` holds to the rule: nothing floats here), and to `BuiltLevels` in `BadgeTests.cs` and `DossierLayoutTests.cs` once row 13 has its level. Until then `FreighterTests.NothingHangsInTheAir_AndNothingSolidPlugsAWay` holds the first two rules.
5. **`STORY.md`, `CAMPAIGN.md`, `KICKOFF.md`, `HANDOVER.md`, `DECISIONS.md`**: not touched; the rows are below.
6. **Likely conflicts**, all unions: the files in the table above. `MissionDef.cs` and `Mission.cs` are the two where another build may have added a field or a branch in the same place. `assets/levels/*.json`: regenerate with `.\dev.ps1 levels`.
7. The sixteen radio clips are in `assets/voices` (made with Piper, 490 of 490); `--make-voices` keeps them.
8. A site photo for the dossier (`assets/photos/freighter.png`) has not been made.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| FREIGHTER | Why can't the well deck be walked? | It is awash and chained off at both ends; seen and shot along | It is what makes the holds a stage and not a detour. Gavin: "too broad/open so you can bypass a lot of them" |
| FREIGHTER | What is "a hatch opened from the hold beneath it"? | The hatch at the head of the stair out of the second hold; its gear is a wheel on the hold's far bulkhead, 3 s of Use | The gear is across the hold from the stair, so the hold is fought through, not run along one wall |
| FREIGHTER | What is the gangway? | A grating from the top of the deck cargo to the house's gallery, over a gap. Hauled up, it is a plate stood across its own end behind a locked gate; the winch (4 s) takes the plate away and lets the gate go | A room cannot be made to appear, so the span is always there behind the plate. See "Short of what was asked" |
| FREIGHTER | What opens the bridge's door? | A key the master has on him, in his cabin on the deck below | A second card would have been the bosun's again. A key on a man in a side room makes the house a stage |
| FREIGHTER | Why does stopping the engines open the lee door? | The door is on the weather side of the wheelhouse while she steams; with the way off her the wind is off it | The boat must not be lowered from a ship under way, and the bridge needed something that ends it |
| FREIGHTER | How does "before you reach the bridge" work? | A new rule: the objective fails if you stand in the wheelhouse first, and says so | "Anything that fails the mission must say why" |
| FREIGHTER | Is the mast there on Agent? | Yes, and the charge is issued on every clearance | It can be blown for the sake of it. Only Covert asks |
| FREIGHTER | How loud is a shot? | The weapon's own distance, not SHIPYARD's 140 m | A gale on a ship is not a still quay. Thunder still hides it entirely |
| FREIGHTER | What do they see and hear? | 24 m of sight (SHIPYARD's rain), footsteps carry 0.6 as far, dark below 0.33 | First guesses |
| FREIGHTER | What do the crew wear? | Existing outfits: `rain_cape` on deck, `crew` below, `officer` for her officers | Nothing new was needed, and `PoseClip.cs` is a shared file |
| FREIGHTER | Who is on the radio? | Hask | As the round's brief says |
| FREIGHTER | What is her name? | *Oriel Voss* | Ours. Easy to change: `Freighter.Ship` |
| Engine | A roll | Not built | The camera, the horizon and the rain would all have to lean together; not cheap. See below |
| Tests | Shared lists of built levels | Not edited; the two rules are held in FREIGHTER's own test | Four builds would each have changed the same line |

## Text written by Claude, for Gavin to check

**Place:** "The Oriel Voss, at sea". **When:** "0340 hours. A gale".

**Briefing** (Hask's, in the exercise book)

1. "Calder & Voss own one ship, the Oriel Voss, and Quill's Barnacle has been riding on her since the shipyard. She sailed for the island two nights ago. She is the only thing afloat their shore watch will not fire on, and her boat is how you land."
2. "A trawler puts you under her bows in the dark and you go up the anchor chain. There is a gale and she is steaming into it. Her well deck is awash and chained off, so the way aft is through her: the foredeck, down the companion, both holds, up among the deck cargo, over to the house, up to the bridge. Every stage has a door, and what opens each is in that stage. The crew are Varrick's, in oilskins, and there are a good many of them."
3. "Ring her engines to stop from the bridge. She cannot put a boat down with way on her, and I want her left drifting, not arriving. Then lower the boat and go. There is thunder about, and a shot fired under it is a shot nobody heard. I know you can count. H."
4. "At Secret Agent clearance and above: photograph whatever is in her second hold. At Covert Agent clearance: her wireless mast stands on the gallery in front of the house. Bring it down before you set foot on the bridge, or the island will know she was taken."

**Notes**

- Marsh: "I asked the register what she carries. Mineral samples, outward, every voyage. Nobody ships rocks to an island made of them. Wear something that dries. O."
- Quill: "The Barnacle is still on her, so do thank it. A rifle, the quiet pistol, three grenades, a camera, and one charge on an eight-second fuse for anything tall and made of lattice. Stand round a corner. The camera is the waterproof one. Pemberton tested the other."

**Objectives:** "Work the hatch gear in the second hold"; "Lower the gangway to the house"; "Reach the bridge"; "Stop her engines"; "Lower her boat"; "Photograph the cargo in the second hold"; "Bring down the wireless mast before you reach the bridge"; "Go down to the boat".

**Radio (Hask), as you come to places:** "You're aboard. I can hear that wind from here. Go aft." / "Thunder comes three seconds after the flash. Shoot under it." / "The companion wants a card. Their bosun will have it." / "Below decks. Two holds, and one door between them." / "Second hold. The hatch gear is on the far bulkhead." / "Deck cargo. The way on is over the top of it." / "That lattice is her wireless mast. The bridge wants the master's key." / "That door is the bridge. Have the key ready." / "There's her boat. Work the falls."

**Radio (Hask), as things are done:** "That's the hatch. Up you go, and mind the deck cargo." / "Gangway's down. They will have heard that winch." / "You're on her bridge. The telegraph, Sparrow. Stop her." / "She's losing way. Lee side, and down to the boat deck." / "Boat's on the water. Down the ladder and cast off." / "Fuel. So that is what their launch is waiting for." / "Her wireless is gone. The island hears nothing."

**On screen:** "WORK THE HATCH GEAR" / "THE HATCH IS OPEN" / "THE HATCH AT THE HEAD OF THE STAIR IS OPEN"; "LOWER THE GANGWAY" / "THE GANGWAY IS DOWN"; "RING STOP ENGINES" / "STOP ENGINES: SHE IS LOSING WAY"; "SHE IS LOSING WAY: THE WIND IS OFF THE LEE DOOR"; "LOWER THE BOAT" / "THE BOAT IS DOWN" / "THE BOAT IS ON THE WATER: THE GATE TO THE LADDER IS OPEN"; "HER WIRELESS MAST IS DOWN"; "TWO MORE, UP THE COMPANION"; "MORE OF THEM, THROUGH THE BULKHEAD"; "THE HATCH IS OPEN: THEY ARE COMING DOWN IT"; "THEY ARE COMING OVER THE GANGWAY"; "MORE OF THEM, DOWN FROM THE BRIDGE"; "THE WATCH BELOW IS COMING UP"; and, for a failure, "…: YOU WENT ON WITHOUT DOING IT".

## The theme

`Music.Freighter.cs`. In seven: seven quavers to the bar, counted two, two and three, so every bar comes up late, as a deck does in a head sea. Nothing else in the game is in seven (SHIPYARD rolls in twelve; CAVES and SUMMIT are in five). In C minor, which no other theme uses, on the motif's own three chords moved there. Quiet: a squeezebox breathed in and out across the bar, an engine's thump under it, a wire singing in the wind, and the motif once on the reeds, a tone down, drawn out over two bars. Hunted: the same bars stamped, a crack on the sixth quaver, the bass running root, root, fifth against the seven, the motif twice on brass. Thirty-two seconds. **Not heard by anyone.**

## Seen and heard

Seen in stills, by Claude (in `artifacts/`, not committed; 426 by 240):

1. `fr9-bow.png`, where it starts: the windlass at your feet, rails either side, two of the crew, the companion house with its red lamp, the foremast and its crosstree against the sky, rain.
2. `fr1-foredeck.png` and `fr13-flash.png`, the foredeck: a locker and a ventilator, the house with its lifebelt, crests going by over the rail; and the same in a lightning flash, with the derrick posts and the house aft showing against a lit sky.
3. `fr2-hold1.png` and `fr3-hold2.png`, the holds: frames up the sides, plank floor, crates stencilled with arrows, lamps under the deckhead; the long grey cases with their yellow panels, men in orange overalls and hard hats.
4. `fr4-cargo.png`, the deck cargo: a red container, the stair of crates between two more, the house beyond with lit ports.
5. `fr5-top.png` and `fr14-flashtop.png`, on top of the stack: crates, a lamp on a post, the house two decks high with its ports, the bridge's windows, the company's band on the funnel; and in a flash the whole of it.

Also looked at: the gallery looking forward over the hauled-up gangway (`d6`), the house from the stack with the wheelhouse lit red behind its windows (`d2`), the wheelhouse from inside (`fr7`), the mess (`fr10`), the well deck over the rail with its hatch and derrick posts (`fr11`), the boat deck with its davits and rail (`d5`), the ladder down her side with the boat hanging beside it (`fr12`), and three from the air.

Not seen or heard:

- **Nothing has been seen moving, and nobody has played it.** The sea going by, a crest passing, the sea slowing, the gangway's plate going, the mast going, the boat on the water, a pair arriving, a door letting go: all proven by tests and none seen.
- **The fight has not been played.** The whole-mission runs have no crew in them. One live test stands the player on the foredeck after a shot: in seven seconds they are hit and the pair from the hold are out of the companion's door.
- The boat on the water has not been looked at in a still, nor the fallen mast, nor the cases' photograph prompt, nor the pantry and the evidence, nor the master's cabin, nor the chart room.
- Through the wheelhouse's windows at night almost nothing can be made out. Whether the deck shows from there in a flash was not looked at.
- The theme, the sixteen radio clips, thunder over this level, rain on steel: not listened to.

## Short of what was asked

- **No roll.** She does not heel or pitch. The sea moves; the ship and the horizon do not.
- **The gangway does not swing down.** Until the winch is worked a plate stands across its end behind a locked gate; the span behind it is already there, and can be seen from the gallery and from above. Working the winch takes the plate away.
- **The boat does not travel down its falls.** It is in the davits, and then it is on the water: one step. The ladder down her side is rigged from the start.
- **It is short.** A scripted player with nobody aboard runs it in 64 to 79 seconds (CAVES: 112 to 137). With 46 to fight it will be a good deal longer, but it is a smaller place than SUMMIT or CAVES.
- **No new outfit**, and her officers wear the army officer's uniform.
- **The crests are flat boards** turned a little to the eye, and the sea's surface is one sheet: no spray comes aboard, and nothing shows the well deck awash but two storm boards and the briefing.
- **The top of the deck cargo has a low wall, not a rail, along its aft edge** (the engine fault noted above).
- **Nothing in the wheelhouse is a wheel.** It is a stand and a square of dark wood.
- **The bridge's forward view is nearly black** at night.
- **No site photo** for the dossier.
- **The level check gives two warnings**: the two kerbs on the stack's fore edge, which are meant (they stop anyone walking off it).

## Progress log

- 25 Dec 2026, P0 to P2: read the brief, the settled answers, SHIPYARD, TRAIN, SUMMIT, CAVES and TOWER. Three engine rules added. The ship laid out in two stretches of open deck (`Yard`) and boxes; 193 rooms. People, pairs, mission, twelve textures, the theme, sixteen clips made with Piper. A scripted player finishes on all three clearances at the first run. 21 tests, 2389 in all, green. Commit `0edf4fa`.
- 25 Dec 2026, P3: twelve stills taken and looked at. Found: a wall across the boat deck's seaward side and across the gallery's (a railed side with an opening is drawn as a wall): both decks cut into pieces. The gallery's wall stood across the wheelhouse's glass from inside: the bridge's front built round its windows instead. Windlass lowered so the first view is the ship and not a box. `SceneChangeDef.WhenGone` added so that the mast goes whole on Agent too. A live test of the foredeck fight. 23 tests of its own, 2391 in all, `.\dev.ps1 check` ALL GREEN.

## Feedback

Reviewed and fixed in [`R34_FREIGHTER.md`](R34_FREIGHTER.md) (25 Dec 2026).

## Result

Built as a base level; waiting for Gavin to play it. What he should look at first: whether six doors in 140 m is too many stops, whether the holds are a fight or a corridor, and whether 34 and six pairs is right for a ship this size.
