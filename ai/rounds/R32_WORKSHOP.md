# R32: WORKSHOP

*Started 25 Dec 2026 · Milestone M11 (mission 10, new) · Unattended · Status: Built as a base level; not played; waiting for the merge and for Gavin*

## Goal

Build WORKSHOP, a new mission Gavin chose to fill the join after PRISON: the night after the break-out, Ellery's contractors come for Quill in his workshop under a railway arch, and you hold it with his half-built gadgets while he packs. A base level, playable by `--bay workshop`.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

All in [`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), section WORKSHOP, with the rules for all four builds at its foot.

| Question | Answer | By |
|---|---|---|
| Who, and how it plays | Contractors in black (PRISON's people); a siege in waves, as SAFEHOUSE was held, with his gadgets on the benches as traps you set. Marsh arrives with the car and says where Ellery has gone | Gavin |
| The place | A brick railway arch in a city at night, rain: the workshop inside (benches, a lathe, a test range down one side, a loft), a cobbled yard in front with a gate, a signal cabin across the yard, trains going over | Claude |
| The traps | At least four, each one of his gadgets with a bench of its own and a place it is set: the Travelling Kettle (steam across a doorway), a trip charge, a thing that makes beams and a noise, a dropped load from the loft. Set by holding Use; each works once | Claude |
| Arriving unarmed | You come from PRISON with what you took there; Quill hands you a gun and says what happened to Pemberton | Claude |

Objectives (Claude's, for Gavin to check): Agent: hold the arch until Quill has packed; get out to the car. Secret adds: fetch Marsh's envelope from the signal cabin across the yard, between waves. Covert adds: lose no ground (nobody of theirs gets inside the arch).

What Gavin said of SAFEHOUSE's siege, to be avoided here: it was "mostly waiting" (twelve to thirty seconds of shooting in four minutes). Keep the waves close together, give the player something to do between them (set a trap, fetch the envelope, bar a door), and keep it short: about four minutes.

Story, for the merge and for Gavin to check: this is where Quill and Marsh join you (mission 11's folder is an exercise book they write in), and where you learn Ellery has gone up the mountain: Marsh typed the travel warrant. Voices as `STORY.md` §6: Quill never says a thing is dangerous, he says what happened to Pemberton; Marsh gets the last word. Propose its turn, its evidence and where the Meridian's symbol is, in this file.

## In scope

The level, its people and mission; the traps; Quill and Marsh as people in the level; its theme, radio and spoken lines, textures; tests; stills.

## Out of scope

The desk's row, the story folder's page, renumbering: the merge.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | The place: arch, yard, cabin, the car's way out | Walked end to end; the checker passes | Done: the checker passes; a scripted player walks from the doors round the arch, the yard and the cabin to the car |
| P1 | The siege and the traps | Waves come by the gate and over the wall; each trap has a test | Done: five waves, four traps, a test each |
| P2 | Quill, Marsh, the objectives at each clearance, the way out | A scripted player finishes it on all three | Done: finished on all three with every attacker in the level |
| P3 | The look: textures, light, a train going over, theme, five stills | Each still reads as an inventor's workshop under a railway | Done: eleven textures, a theme in seven, four sounds; eight stills looked at |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass, `.\dev.ps1 check` green
- [x] Five stills looked at; what was not seen is listed
- [x] Decisions, text written, shared files touched and "what the merge must wire" are in this file

## What was built

**The place** (`Workshop.cs`, `Workshop.Furnish.cs`, `Workshop.Outside.cs`, `Workshop.People.cs`). X runs east, Z south. A viaduct runs east and west along the north, and the arch goes through it.

- **The arch**, 11 m wide and 16 m long under a brick vault 5.2 m high (the brick steps in as it rises, either side). The shop is its back twelve metres: three of the four gadget benches down the west wall, the fourth and the drawing desk under his drawings on the north wall, shelves and a stove on the east, the lathe in the middle under a line shaft, a pillar drill, and the trunk he is packing. The front four metres are low, under the loft, with the sliding doors to the yard.
- **The loft**, over the doors, reached by a stair in the west pier. A hatch with a rail looks down on the whole yard and the gate: somewhere to shoot from. The hoist's jib goes out through the wall over the doors with a crate hung on it.
- **The test range**, a strip 2.7 m wide down the arch's east side behind a brick partition: butts and targets at the far end, a gun table (a rifle, a pistol, a vest) by its own door to the yard.
- **The yard**, 28 by 22 m of wet cobbles inside walls 5.4 m high. The street gate (iron bars, seen and shot through) in the south wall. In the north-west corner the coal stage: eight steps up to a gap in the west wall. In the south-west corner the signal cabin. In the east wall the back gate to the lane. Cover every few paces: a stack of sleepers, a handcart, crates, a coal heap, a water tank, an old boiler, a van on blocks, two fuel drums by the gate.
- **The signal cabin**: one room at the yard's level with a lever frame, a block shelf, a register desk (Marsh's envelope is in the register) and a stove.
- **Beyond**: the street with the van they came in, and the corner the gate's men wait round; the lot beyond the west wall, level with the head of the stage, where the wall's men wait; the lane, with Marsh at its mouth and her car at its far end.
- **Trains**: a string of six lit carriages crosses the viaduct every 48 seconds, the first as you arrive, with a seven-second roll.

**Who is there.** Twenty-six contractors in black in five waves (4 by the gate; 4 over the wall; 3 and 3; 2 and 4; 4 and 2), nowhere until their wave is sent, and a last pair who come by the gate as you make for the car. Quill, a civilian in a white coat, who walks between his desk, his trunk and a bench, and gets down when there is shooting. Marsh in the lane.

**The mission.**

| | |
|---|---|
| Agent | Hold the arch until Quill has packed; keep Quill alive; get to the car in the lane |
| Secret adds | Fetch Marsh's envelope from the signal cabin |
| Covert adds | Let none of them inside the arch |

You start inside the doors with nothing (`StartsUnarmed`). Quill hands you a shotgun when you come up to him, with his line about Pemberton, and six seconds later says what the benches are for.

**The siege.** The first wave sets out at 30 s and the rest 40 s apart; with nobody put down it is called off at 220 s. When a wave is down to one man the next is warned of three seconds after it came and arrives five seconds after the warning, so a quick shot is never left waiting more than about eight seconds. The clock stops while you stand in the street, the lane or the lot.

**The traps.** Each gadget lies on its bench and is taken by walking up to the bench. Its place is marked by a blinking tag; come to empty-handed, the place says what to fetch ("NEEDS THE DOOR KNOCKER"). Holding Use there for 2.5 s sets it. It arms two seconds later and goes off once, when the first of them steps into its ground.

| Gadget | Where it goes | What it does |
|---|---|---|
| The Travelling Kettle | Inside the range's yard door | Scalds whoever is in the doorway (70) and fills the range with steam for 25 s: nobody sees in or out |
| The Door-Knocker | The street gate's west pier | A charge's blast at the gate (6 m, 220) |
| The Nightingale | The foot of the coal stage | A flash and a shriek: everyone within 8 m who can see it goes down senseless, alive |
| The Obliging Hook | The hoist, in the loft | Lets the hoist's load go on whoever is at the arch's doors (400) |

**The bars.** The arch's doors and the range's door can be barred from inside (SAFEHOUSE's rule: a bar holds twenty seconds against a shoulder). Men forcing either stand in the yard, under the loft's hatch and the hoist.

**The ground** (Covert). One of them inside the shop, the front, the range or the loft for five seconds loses it, whether or not you are in there with him. He is warned of at two seconds.

**The end.** When the siege is over the back gate lets go ("A CAR AT THE BACK GATE"), Quill says his line and makes his own way to the car, and five seconds later the last pair come by the street gate. Marsh says where Ellery has gone as you pass her, and then has the last word. Standing by the car ends the mission.

## What the scripted player measured

A scripted player with every attacker in the level (`WorkshopRun`, after SAFEHOUSE's): it runs each errand at full speed, stops whenever anyone has sight of it, and a man who has had sight of it for a set time goes down. It is kept alive. Its seconds are sorted into fighting (someone has sight of it), on an errand (walking to one or holding Use, nobody in sight), and nothing to do (stood at its post in the yard with nobody in sight).

| Clearance | A fight takes | Siege | Fighting | On errands | **Nothing to do** | Whole mission |
|---|---|---|---|---|---|---|
| Agent | 2 s a man | 78 s | 17.8 s | 36.5 s | **24.0 s** | 85 s |
| Secret Agent | 2 s | 79 s | 18.1 s | 40.2 s | **20.3 s** | 85 s |
| Covert Agent | 2 s | 80 s | 17.5 s | 30.9 s | **31.5 s** | 86 s |
| Agent | 5 s a man | 88 s | 29.6 s | 36.6 s | **22.3 s** | 95 s |
| Secret Agent | 5 s | 89 s | 31.3 s | 40.1 s | **17.3 s** | 95 s |

Put down: 19 to 23 by the player and 3 to 7 by traps. No ground was lost in any run. The test fails if the idle seconds pass 45.

What that says, and what it does not:

- **Seventeen to thirty-two seconds with nothing to do, in a siege of eighty to ninety**: a fifth to two fifths of it. They are the gaps between waves once every errand is done: three seconds after a wave is down, five of warning, and the few seconds the next takes to come into sight. The Covert Agent figure is the highest because that run skips the loft and so runs out of errands ten seconds sooner. SAFEHOUSE's siege was about 200 idle seconds in 240.
- **It is short.** The scripted player is done in under a minute and a half; a person will be slower at everything, but this is a two or three minute mission for a good shot, not four. The four minutes is the longest it can run (220 s of siege with nobody put down). More waves are a row each in `Workshop.Waves`.
- **The scripted player finishes its errands in about forty seconds**, because it knows where everything is and runs. A person will still be setting traps at the third wave.
- **It fights from the yard, so only the two traps in the yard were ever sprung** (the Door-Knocker and the Nightingale). The Kettle and the Hook are proven by their own tests only. At Covert Agent clearance it does not go up to the loft at all.
- It says the mission can be done. It says nothing about whether a person would win it, or enjoy it.

## Engine rules added

All general: any level can use them. Each is proven by a test in `WorkshopRuleTests.cs` or `WorkshopTests.cs`.

- **Traps the player sets** (`TrapDef`, `TrapKind`, `LevelDef.Traps`, `DeviceKind.TrapSpot`, `GameSim.Traps.cs`, `Devices.Traps.cs`). A trap names a place (a device) and a box of ground. The place's `Key` names the quest item that must be carried to it and its `Says` gives its words; holding Use sets it and takes the item. From then it arms (`ArmSeconds`) and is sprung once by the first guard on his feet in the box. Four kinds: `Steam` (hurts whoever is in the box and fills the rooms round it with TRAIN's steam), `Blast` (an explosion), `Dazzle` (knocks out everyone within reach who has a clear line to it), `Drop` (hurts whoever is in the box; a named prop is gone). `SimEventKind.TrapSprung`. Counts: `TrapsSprung`, `DownedByTraps`, `Devices.TrapsSet`.
- **A siege's ground can be strict** (`SiegeFloor.LostSeconds`, `EvenWithPlayer`, `LostMessage`). SAFEHOUSE's floors are lost after 14 s and never while you are on them; a place that is all one floor needs neither.
- **A siege says its own words and keeps its own time** (`SiegeDef.AwayMessage`, `EarlyAfterSeconds`, `WarningSeconds`). The defaults are SAFEHOUSE's, which is unchanged.
- **Someone can hand over a gun** (`HandoverDef.Weapon`): it comes to hand as a dead drop does.
- **Someone can leave by themselves** (`LeaverDef`, `MissionDef.Leavers`, `People.SendOut`, `People.IsOut`, `GameSim.Leavers.cs`): a civilian who makes for the way out when an objective is done, with a line as they go. They are not counted as a hostage.
- **Something goes over on a rhythm** (`OverheadDef`, `LevelDef.Overhead`, `SimEventKind.OverheadBegan`): the sim tells the view each time, and the level's passing scenery (`PassingDef`, TRAIN's) is set to the same time.
- **Drawn**: a trap's place (`GearView`, one `case`): a plate with a blinking tag until the thing is set, then the thing with a small green lamp.
- **Heard** (`SoundDirector.Workshop.cs`): a train going over, steam let go, the Nightingale's shriek, the load landing. A blast makes the explosion's own noise.
- Outfit `quill` (the white coat, bare-headed). Eleven textures (`WorkshopPainters.cs`): arch brick, the vault, a yard wall painted full height, wet cobbles, a bench top, a drawing, machine enamel, a lever frame, the cabin's outside, an iron gate, a carriage's lit side.
- Theme `music_workshop_calm` and `_tense` (`Music.Workshop.cs`): in seven (two, two and three), E minor, an escapement ticking and a comb of steel tongues; hunted, a low saw on every quaver, kick, anvil and the motif on a horn. Sixteen bars, about 27 seconds.

Found on the way, not changed: **scenery stops a round and a look as a wall does**. The stone ring round the arch's mouth crossed the loft's hatch and nobody could see out of it. A test now holds that nothing drawn stands across a door, a gate or the hatch.

## Shared files touched

Every change is an addition; nothing was reordered.

| File | What |
|---|---|
| `src/SilverSight.Sim/World/LevelDef.cs` | `LevelDef.Traps`, `LevelDef.Overhead` (end of `LevelDef`); `SiegeDef.AwayMessage`, `EarlyAfterSeconds`, `WarningSeconds` (end of `SiegeDef`); `SiegeFloor` given a body with three properties |
| `src/SilverSight.Sim/World/LevelDef.Gear.cs` | `DeviceKind.TrapSpot` (last in the enum) |
| `src/SilverSight.Sim/World/MissionDef.cs` | `MissionDef.Leavers` (end of `MissionDef`); `HandoverDef.Weapon` |
| `src/SilverSight.Sim/Core/SimEvent.cs` | `TrapSprung`, `OverheadBegan` (last in the enum) |
| `src/SilverSight.Sim/GameSim.cs` | three calls after `StepRadioCues()` |
| `src/SilverSight.Sim/GameSim.Siege.cs` | the away message read from the siege; the two times read from the siege; a floor's own time, rule and words (about twelve lines changed) |
| `src/SilverSight.Sim/GameSim.Gadgets.cs` | a handover's weapon (five lines) |
| `src/SilverSight.Sim/Gear/Devices.cs` | two `case DeviceKind.TrapSpot` |
| `src/SilverSight.Sim/Actors/People.cs` | `ArriveIfSafe` does not count a civilian as a hostage (five lines) |
| `src/SilverSight.Sim/Bodies/PoseClip.cs` | `QuillLook`, and its name in `All` |
| `src/SilverSight.Game/Bays.cs` | one line |
| `src/SilverSight.Game/Audio/Music.Level.cs` | one line in `ThemeOf` |
| `src/SilverSight.Game/Audio/SoundDirector.cs` | `LoadWorkshop()`, `ApplyWorkshopEvents(sim)`, two `LoadLoop` lines |
| `src/SilverSight.Game/Rendering/GearView.cs` | one `case` before `default` |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | eleven rows at the end |
| `assets/levels/halcyon.json`, `assets/levels/custom/example.json` | regenerated (`.\dev.ps1 levels`): the new fields |

Not touched: `Voices.cs` (see "Voice clips"), the three shared lists of levels in `FloatingThingsTests`, `SolidThingsTests` and `HouseFrontTests` (their checks are called from `WorkshopTests` instead), `Cases`, `StoryBook`, `CaseLadder`, and the documents the merge owns.

## Seen and heard

Seen in stills, by Claude (in `artifacts/`, not committed):

- `ws-1-start.png`: just inside the doors, looking up the shop: the vault stepping in overhead, the line shaft, benches down the left wall with their lamps, the lathe, Quill in his white coat, crates by the door.
- `ws-a-shop.png`: from the stair foot across the shop: the lathe, the stove and its flue, the shelves, the door to the range, Quill walking to his trunk.
- `ws-3-yard.png`: from the arch's mouth south across the yard: wet cobbles, the lamp post, the iron gate with the van beyond it, the signal cabin with its lit glazing on the right, the backs of houses over the wall.
- `ws-4-arch-train.png`: from the yard back at the arch, nine seconds in: the timber screen and its doors in a stepped ring of stone, the loft's hatch, the crate on the hoist, the viaduct above and a train of lit carriages going over it, rain.
- `ws-e-lane.png`: through the back gate: Marsh at the mouth of the lane, the car at its far end with its tail lamps lit.
- `ws-f-hatch.png`: down from the loft's hatch over its rail: the whole yard, the gate, the van on blocks, the drums, the top of the hoist's load.
- `ws-g-range.png`: down the range: the targets lit at the far end, the firing bench, the gun table.
- `ws-d-cabin.png`: in the signal cabin: the lever frame in its colours, the block shelf. A poor angle: mostly boarding.

Not seen or heard:

- **Nothing has been seen moving, and nobody has played it.** Every still is of the level standing still with the attackers frozen.
- No wave arriving, no fight, no trap going off: not the steam, the blast at the gate, the Nightingale's flash, nor the load going from the hoist (it simply is not there afterwards).
- A trap's place with its blinking tag, and a trap set, have not been looked at.
- The contractors have not been seen in this level at all; nor Quill getting down, nor leaving; nor the back gate opening.
- The theme and the four sounds have not been listened to. The train's roll is seven seconds of noise nobody has heard.
- The subtitles of Quill's and Marsh's lines.
- The coal stage and the lot beyond it (one still of them hung, as about one smoke run in ten does, and was not retaken).

## Short of what was asked

- **Voice clips are not made.** The tool needs Piper, which is not in this worktree, and the brief keeps this session inside it. The eight lines are listed under "Voice clips"; until they are made the game plays its wordless murmur for them, and `Voices.AllLines()` does not know of them (a test would fail if it did).
- **It is shorter than four minutes** for anyone who shoots well: see what the scripted player measured.
- **"Over the wall" is a stair.** The coal stage is eight steps up to a gap knocked through the west wall; they come down it. Nobody climbs anything.
- **The signal cabin is on the ground**, one room with the frame in it, not a cabin on a brick base with the frame upstairs. It has no windows you can see out of.
- **Marsh does not arrive.** She and the car are in the lane from the start, behind a gate that is shut to everyone; when Quill has packed the gate lets go and the screen says a car is there.
- **The mission ends when you reach the car**, whether or not Quill has got there yet. He must be alive, not present.
- **Nobody goes for Quill.** The contractors hunt you. He can be killed only by a stray round or by something of yours (a blast, the fuel drums). Keeping him alive is therefore easy, and holding the arch on Agent is about staying alive, not about him.
- **Quill's packing is not a clock.** The siege's clock is. He walks between three places and gets down when there is shooting.
- **The gadgets are picked up by walking to their bench**, as any item is, and are not seen in the hand. One pass round the shop takes all four.
- **"Beams and a noise" has no beams.** The Nightingale is a flash and a shriek that knocks out whoever can see it.
- **The load does not fall.** It is on the hoist, and then it is not, with a crash.
- **The lathe, the drill and the hoist are boxes** in a texture. The vault is square steps, not a curve.
- **No count on screen for the next wave**: the warning five seconds before it is all there is.
- **A train is carriages and a sound.** Nothing shakes, no lamp swings, and a shot is not hidden by it.
- **The loft is boarded off from the shop**: you cannot see or shoot down into the shop from it, only out over the yard.

## Known, not done

- On Covert Agent the ground is kept most easily by not being in the arch: they come to wherever you are. Whether that is a fair reading of "none of them inside the arch" wants playing.
- The last pair come by the street gate, which is the far side of the yard from the back gate: a player who runs for the car may never see them.
- The two fuel drums by the gate are within the Door-Knocker's reach and go up with it. Meant, and untried by hand.
- Guards open the street gate and leave it open (it has no bar: see "Decisions to log").
- Quill is a civilian like any other: point the gun he has just handed you his way from within eight metres and he gets down on the floor. He says his second line from there.
- The scripted player's walker tries any shut door within reach, and opened the street gate while setting the Door-Knocker beside it. It is told not to at that one place (`WorkshopRun.OpensDoors`). A person is not affected.

## Proposed for the story (Gavin to check; `STORY.md` is not touched)

**10. Workshop.** The night after the Black Site. Hold Quill's arch while he packs.

- *Turn:* it was never a hurried arrest. The contractors' job docket for this address is dated two days before the commandos turned their guns on you: Ellery had the three of you (Sparrow, Hask's quartermaster, her own secretary) priced as one job. And she is not at her desk to see it done. Marsh typed her travel warrant: one way, to the mountain.
- **C** At Secret Agent clearance, Marsh's envelope is the carbon of that warrant: Ellery's own signature, and no return half.
- **E** The docket, in the pocket of the man who leads the last wave (`workshop.docket`): this arch, a price, and the date.
- **S** Cast into the boss in the middle of the yard's iron street gate: a ring with one bar across it. (It is in the texture `gate_iron`; nothing points to it.)
- *Quill's gadget:* none issued; four unfinished ones on the benches.
- *Quill:* "It pulls left. Pemberton thought it pulled right, and he was very nearly correct."
- *Marsh:* "Do get in, Sparrow. You look dreadful. It rather suits you."

**The story's page for mission 10**, in the form of `StoryBook.Cases.cs`:

| Field | Words |
|---|---|
| Title | WORKSHOP |
| Report | "Held Mr Quill's arch under the viaduct against Section Chief Ellery's contractors until he had packed. Out by the lane with Miss Marsh." |
| Finding | "Ellery is not in London. She took the night train north on a warrant typed in her own office." |
| Margin (Marsh) | "I typed it. One way. I did think that was odd, and then I thought of you. O." |
| Noted | "The envelope from the signal cabin holds the warrant's carbon: her signature, and no return half." |
| Found (the evidence) | "The contractors' docket for the arch. It is dated two days before the jungle." |
| Riddle (Marsh, if missed) | "Men paid by the job keep the paperwork on them. Do go through pockets. O." |

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| WORKSHOP | How many waves, and how many men? | Five waves, twenty-six men, and a last pair | Four waves of twenty were done in seventy seconds by the scripted player. Gavin's "about forty is plenty for a long level" leaves room; a wave is a row in `Workshop.Waves` |
| WORKSHOP | How close together? | 30 s to the first, 40 s apart; the next wave warned of 3 s after a wave is all but down, and 5 s of warning | "Mostly waiting" was SAFEHOUSE's fault. Its 8 s and 8 s are still the engine's defaults; a siege may now set its own |
| WORKSHOP | Is there a bar on the street gate? | No | Tried: it held a wave in the street for twenty seconds with nothing for anyone to do. The two bars are on the arch's own doors, where men forcing them stand under the hatch and the hoist |
| WORKSHOP | What is "losing ground" here? | One of them inside the arch for 5 s, even with you in it | The arch is one floor: SAFEHOUSE's rule (not while you are on the floor) could never have been broken |
| WORKSHOP | What does the thing with "beams and a noise" do? | Knocks out whoever is within 8 m and can see it | Lasers ring an alarm when the player touches them, and there is no alarm here. A knock-out uses what exists (the Nightcap's blow) and is the one trap that kills nobody |
| WORKSHOP | What gun does Quill hand over? | The Harrow 12 | A shotgun suits a doorway. The rifle, a pistol and a vest are on the range's table |
| WORKSHOP | Does the mission wait for Quill to reach the car? | No: he must be alive | There is no objective kind for "this person has left". Easy to add if wanted |
| WORKSHOP | How is Marsh heard, if reaching the lane ends the mission? | The way out is the far end of the lane; she stands at its mouth | So her line is said on the way to the car and not cut off by the results |
| WORKSHOP | Who is on the radio? | The usual voice (Hask), three lines | STORY has Hask back on the radio after the Black Site |
| WORKSHOP | Is it an order? | No (`NoOrder`) | The briefing is Hask's pencil on the back of a docket; the exercise book starts with mission 11 |
| WORKSHOP | Which badges? | Never seen, no alarm and no kills are not offered | As PRISON: nobody holds this place unseen or without a shot |
| Engine | A new device kind, or a recorder with other words? | `DeviceKind.TrapSpot` | A recorder cannot ask for something to be carried to it |
| Engine | Is a trap's item used up? | Yes: it leaves the pockets when set | So the list of what you carry says what is still to do |
| Engine | The train's sound | Its own event and its own sound | Thunder's event would have been borrowed; a storm with a train in it would then have rolled twice |
| Tests | The shared lists of levels | Left alone; their checks are called from `WorkshopTests` | Four sessions adding a name to the same line is four conflicts |
| Voices | Make the clips with the copy of Piper in another session's scratchpad? | No | The brief: every path read or run is under this worktree |

## Text written by Claude, for Gavin to check

**Place and time**: "Under the viaduct". "0050 hours. Rain".

**Briefing**

1. "No folder. This is the back of a goods docket, and my pencil."
2. "They want Quill before he can say what he built for her. He will not leave without his trunk, and he says he needs four minutes."
3. "The arch has two doors on the yard. The yard has a gate on the street, and a coal stage where the wall is down. They will use both."
4. "His benches are covered in things that are not finished. He says each will work once. Carry them to where their tickets say, and set them. Bar what will bar."
5. "At Secret Agent clearance and above: Marsh left an envelope in the signal cabin across the yard. Fetch it between their visits. At Covert Agent clearance: none of them sets foot inside the arch."

**Notes**

- Quill: "Four, none finished. The Kettle hangs inside the range door. The Door-Knocker goes on the gate pier. The Nightingale goes at the foot of the coal stage: face the other way. Pemberton faced it. The Obliging Hook is for the hoist in the loft, and whatever is on the hoist is for whoever is under it."
- Marsh: "The cabin's register, under Tuesday. I was never there and nor was the envelope. Bring him a coat; he will forget. O."

**Objectives**: "Hold the arch until Quill has packed"; "Keep Quill alive"; "Fetch Marsh's envelope from the signal cabin"; "Let none of them inside the arch"; "Get to the car in the lane".

**Spoken** (subtitles, as lines of the story):

- Quill, handing over the gun: "Sparrow! Take this. It pulls left. Pemberton thought it pulled right, and he was very nearly correct."
- Quill, six seconds on: "Four things on the benches, each with a ticket saying where it goes. Do read the tickets. Pemberton skimmed."
- Quill, setting off: "Packed. That is everything that matters, and one thing that ticks. It is supposed to tick."
- Marsh, in the lane: "Ellery took the night train north, to the mountain. I know because I typed her travel warrant."
- Marsh, six seconds on: "Do get in, Sparrow. You look dreadful. It rather suits you."

**Radio** (Hask; each under 90 characters): "They found the arch. A van in the street, and more behind the wall. He wants four minutes." / "That's his trunk shut. Back gate, the pair of you. Marsh has the car." / "You have her envelope. Don't open it. She will know."

**On screen**

- Before each wave: "A VAN IN THE STREET: THEY ARE COMING BY THE GATE"; "BOOTS ON THE COAL STAGE: THEY ARE COMING OVER THE WALL"; "MORE OF THEM: THE GATE AND THE WALL TOGETHER"; "MORE OVER THE WALL, AND TWO AT THE GATE"; "THE LAST OF THEM: BOTH WAYS".
- As each sets out: "THEY ARE AT THE GATE"; "THEY ARE OVER THE WALL"; "THEY ARE AT THE GATE AND OVER THE WALL"; "THEY ARE OVER THE WALL AND AT THE GATE"; "ALL THEY HAVE LEFT: HOLD THE ARCH".
- "THE ARCH IS NOT HELD FROM OUT HERE"; "THEY HOLD THE ARCH: DRIVE THEM OUT" (the engine's words with the place's name); "THEY ARE IN THE ARCH: ITS GROUND IS LOST".
- At the places: "HANG THE KETTLE", "KETTLE SET", "THE KETTLE IS SET: STEAM FOR WHOEVER COMES IN BY THE RANGE DOOR"; "SET THE DOOR-KNOCKER", "DOOR-KNOCKER SET", "THE DOOR-KNOCKER IS SET AT THE GATE: STAND WELL BACK"; "SET THE NIGHTINGALE", "NIGHTINGALE SET", "THE NIGHTINGALE IS SET AT THE FOOT OF THE COAL STAGE"; "FIT THE HOOK", "HOOK FITTED", "THE HOOK IS ON THE HOIST: THE LOAD GOES WHEN SOMEONE IS UNDER IT". Empty-handed: "NEEDS THE TRAVELLING KETTLE", "NEEDS THE DOOR KNOCKER", "NEEDS THE NIGHTINGALE", "NEEDS THE OBLIGING HOOK".
- As each goes off: "THE KETTLE HAS GONE OFF IN THE RANGE DOOR"; "THE DOOR-KNOCKER HAS GONE AT THE GATE"; "THE NIGHTINGALE HAS SUNG"; "THE HOOK HAS LET GO".
- "A CAR AT THE BACK GATE"; "TWO MORE AT THE GATE: GET TO THE CAR".
- Things taken are named from their ids: "TAKEN: TRAVELLING KETTLE", "DOOR KNOCKER", "NIGHTINGALE", "OBLIGING HOOK", "ENVELOPE", "DOCKET".

## Voice clips

Not made (see "Short of what was asked"). The lines, and the voice each wants:

| Voice | Line |
|---|---|
| Radio (Hask) | "They found the arch. A van in the street, and more behind the wall. He wants four minutes." |
| Radio (Hask) | "That's his trunk shut. Back gate, the pair of you. Marsh has the car." |
| Radio (Hask) | "You have her envelope. Don't open it. She will know." |
| Quill (no voice of his own yet: `Voices.OfFigure` gives him a guard's) | "Sparrow! Take this. It pulls left. Pemberton thought it pulled right, and he was very nearly correct." |
| Quill | "Four things on the benches, each with a ticket saying where it goes. Do read the tickets. Pemberton skimmed." |
| Quill | "Packed. That is everything that matters, and one thing that ticks. It is supposed to tick." |
| Marsh ("m") | "Ellery took the night train north, to the mountain. I know because I typed her travel warrant." |
| Marsh ("m") | "Do get in, Sparrow. You look dreadful. It rather suits you." |

## What the merge must wire

WORKSHOP is playable by bay and nothing else.

1. **`Cases.Campaign`**: a row for case 10 `with { Level = Workshop.Bay }`, after the renumbering (SUMMIT 11, TOWER 12, and so on); a `WorkshopLevel` lazy and its arms in `Cases.MissionOf` and `Cases.LevelOf`.
2. **`StoryBook.EvidenceItem`**: `10 => "workshop.docket"` (`Workshop.Evidence`). **`StoryBook.Cases.cs`**: the page above in slot 10, `MarginIsMarsh` true.
3. **`STORY.md`, `CAMPAIGN.md`**: mission 10 as proposed above, if Gavin agrees it; the objectives are in "What was built".
4. **Voices**: in `Voices.AllLines()` add `AddHandlerLines(lines, Workshop.Build())` and `AddSmallTalk(lines, Workshop.Build())`; teach `AddSmallTalk` a leaver's line (`MissionDef.Leavers[].Line`, said by `Who`), which it does not know of; decide Quill's voice in `Voices.OfFigure`; then run `--make-voices` once for all four new levels.
5. **Three lists of levels**: add `Workshop.Bay` to `Bays` in `FloatingThingsTests.cs`, `SolidThingsTests.cs` and `HouseFrontTests.cs`, and drop `NothingFloats_NoWayIsPlugged_...` from `WorkshopTests.cs`. Add it to `BuiltLevels` in `BadgeTests.cs` and `DossierLayoutTests.cs` once row 10 has its level.
6. **A site photo** for the dossier (`assets/photos/workshop.png`), as the other levels have.
7. **`KICKOFF.md`, `HANDOVER.md`, `DECISIONS.md`, `ENGINE.md`**: not touched here; the tables above have the rows.
8. **Likely conflicts**, all unions: `Bays.cs` (one line), `Music.Level.cs` `ThemeOf` (one line), `SoundDirector.cs` (two calls, two `LoadLoop` lines), `SimEvent.cs` (two kinds at the end), `PoseClip.cs` (an outfit and the `All` list), `LevelDef.cs` (two properties at the end of `LevelDef`, three at the end of `SiegeDef`, `SiegeFloor`), `LevelDef.Gear.cs` (a device kind at the end), `MissionDef.cs` (`Leavers`, `HandoverDef.Weapon`), `GameSim.cs` (three calls), `Devices.cs` (two cases), `GearView.cs` (one case), `TextureCatalog.cs` (a block of rows; and `TextureGenTests`' cap on the count if another branch raised it), `assets/levels/halcyon.json` and `custom/example.json` (regenerate with `.\dev.ps1 levels`).
9. If another branch adds a `DeviceKind` or a `SimEventKind`, the numbers of the new members change with the order they are merged in. Nothing stores them, but `assets/levels` must be regenerated after the merge.

## Progress log

- 25 Dec 2026, P0: the arch, the yard (one `Yard` with the stage and the cabin as blocks), the street, the lot, the lane. The checker passes first time. Eleven textures painted. Four stills: it reads as a workshop and as a city yard.
- 25 Dec 2026, P1 and P2: traps, strict ground, a handed-over gun, leavers, the trains. People, siege, mission. Rule tests and a scripted player with everyone in the level. First run: four waves of twenty were done in about seventy seconds; a bar on the street gate left forty seconds with nothing to do. Changed: a fifth wave, no gate bar, the siege's own two times (3 s and 5 s). Committed (1567e2d).
- 25 Dec 2026, P3: theme, four sounds, the trap's place drawn. The loft's hatch could not be seen out of: the arch's stone ring, which is only scenery, crossed it, and scenery stops a look. Hatch moved and narrowed; a test for it. Light: the yard's own light raised, a lamp on the hoist for the arch's mouth, the range and the cabin lifted. Eight stills looked at. Round file written.

## Feedback

Reviewed and changed in [R34_WORKSHOP.md](R34_WORKSHOP.md) (25 Dec 2026): the waves, the traps' ground, Quill, Marsh's arrival and the cabin are as that file says, not as above.

## Result

Built as a base level. `.\dev.ps1 check` prints ALL GREEN with 0 warnings; 2401 tests pass and one measurement is skipped by design (33 of them are WORKSHOP's). Not played by anyone.
