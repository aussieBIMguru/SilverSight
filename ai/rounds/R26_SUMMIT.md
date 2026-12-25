# R26: SUMMIT

*Started 24 Dec 2026 · Milestone M11 (mission 10) · Unattended · Status: Play-test*

Called OBSERVATORY until Gavin renamed it the same day ("black site = PRISON, observatory = SUMMIT? just for naming"). The place is still an observatory on a mountain top. Bay, id, class, files and screen title are `summit` / `Summit`.

## Goal

Mission 10 as a base level: one road up a mountain in a blizzard, fought the whole way, to Ellery in the dome. Built on branch `r26-observatory` in its own worktree, alongside PRISON (R25).

## Settled questions

From `ai/proposals/BLACKSITE_OBSERVATORY_SETTLED.md`, Gavin's answers:

| Question | Answer |
|---|---|
| Shape | One road up the mountain in four stages: cable-car station, a walled switchback road with snow sheds and a tunnel, the staff block and uplink dish on a terrace, the dome at the summit |
| Style | Run and gun, with whiteouts |
| Defenders | Marksmen on the dome; squads that come down the road; breakers that cut a stage's floodlights. No machine-gun posts |
| Ellery | Her last guards hold the dome. With them down she does not fight: walk up, she says her piece, the mission ends. Shooting her still completes it but fails Covert |
| Later | She gives a name, not a place: "Calder & Voss Mineral Survey". TOWER (mission 11) starts from it |

## In scope

The level, its rules, its mission at three clearances, its theme, its page in THE STORY, its spoken lines, tests, a few stills.

## Out of scope

Quill's Hand Warmers (STORY's gadget for this mission). The telescope's engraved signature. Machine-gun posts (Gavin left them out). Any change to `STORY.md`, `DECISIONS.md`, `HANDOVER.md`, `KICKOFF.md` or `BACKLOG.md`: the coordinator merges those.

## Phases

1. The blizzard as an engine rule, in the sim, the picture and the sound.
2. The land and the buildings; the linear proof.
3. People, parties, marksmen, lights and breakers; the mission and its ending.
4. Theme, story page, voices, tests, stills, check, commit.

## Done when

- [x] `.\dev.ps1 check` is green in the worktree.
- [x] A scripted player finishes the mission at each clearance.
- [x] A test shows no stage can be reached without the ramp before it.
- [x] Each of Gavin's picks has a test.
- [ ] Gavin has played it.

## What was built

**The place.** 74 by 156 m, south is uphill. Four bands of level ground, each 3 m above the last, with a strip of rock between each pair and one gap in each strip, which is a ramp. The gaps are at opposite ends in turn, so each leg is walked the other way from the one before: that is the switchback.

1. **Station** (0 m): the cable-car hall you start in, a forecourt, two men at the foot of the road.
2. **Road** (3 m and 6 m): the first leg west under a snow shed; the second leg east through a 16 m tunnel that is a real roofed room with its own dark and two lamps.
3. **Terrace** (9 m): the uplink dish, the staff block (terminal with the guidance data, the summit's breaker), a snowcat, sandbags.
4. **Summit** (12 m): 20 m of open ground under three floodlights, then the dome, with a gallery either side of its door 5 m up.

**Who is there.** 33 contractors in white smocks on duty (2, 6, 6, 10, 4 by stage, plus 2 marksmen and 3 in the dome), 16 more in five parties, and Ellery. The level has 50 figures.

**The mission.**

| Clearance | Objectives |
|---|---|
| Agent | Break the uplink: blow the dish. Confront Ellery in the dome |
| Secret adds | Copy the guidance data in the staff block |
| Covert adds | Take Ellery alive |

Loadout: Kolt rifle, Harrow shotgun, four grenades, the detonator, two charges, the copier. No stealth badges are offered.

**The ending.** Ellery stands behind her desk, unarmed. Come within 3.6 m and she says STORY.md's three sentences, then 7.5 s later the name. The name is then carried ("CALDER AND VOSS"), "Confront Ellery" is done, and with nothing else left the mission ends itself 21 s later, after one closing line on the radio. You can walk about while she talks. If she is shot, the name is a paper beside her body behind the desk: pick it up and the mission ends the same way on Agent and Secret. On Covert "Take Ellery alive" fails and the mission cannot be completed.

**Theme.** In five (three and two), in B flat minor: struck glass, bare fifths on strings and wind when calm; shaking strings, kettledrums, a climbing low figure and the motif on a trumpet when hunted. Twelve bars at 84.

**THE STORY.** Mission 10's page is written (see the text list below). Its hidden evidence is `summit.letter`, on Ellery's desk: her letter of resignation, as STORY.md has it.

## Engine rules added

| Rule | Where | What it does |
|---|---|---|
| Blizzard | `World/BlizzardDef.cs`, `LevelDef.Blizzard`, `GameSim.Blizzard.cs` | On a fixed rhythm (first at 22 s, then every 27, 33, 24, 30 s) the wind rises for 3 s, then for 7 s nobody out of doors sees past 5 m, then it thins over 2 s. Pure of the clock, same on every seed. Events `WhiteoutWarned`, `WhiteoutBegan` |
| Sight cap | `Guards.SightCapMetres`, `GameSim.Nests.cs` | The furthest any guard or marksman sees just now. The blizzard sets it |
| Whiteout in the picture | `LevelView.Whiteout`, `SkyView.Draw(white:)`, `GamePresenter.Weather.cs` | Outdoor fog turns to the snow's colour and comes in to 9 m; the sky goes with it; snow is drawn as streaks, more and flatter in a whiteout |
| Weather on people and things | `FigureView.RoomFog`, `GearView.RoomFog` | Figures, devices and loose guns now take the level view's fog for their room. Before, they used the room's plain fog and stood out black in a whiteout (and would have ignored SHIPYARD's lightning) |
| Wind | `Sounds.WindGust`, `SoundDirector.Storm.cs`, `.Rooms.cs` | A gust as the wind rises; the wind loop up to 2.4 times louder at the full |
| Handover, second line | `HandoverDef.Then`, `ThenSeconds`, `GameSim.Gadgets.cs` | Someone who hands something over can say a second thing a few seconds later. A clip may be at most 8 s, and Ellery has more to say than that |
| Handed over counts as collected | `Mission.Judge.cs` | A Collect objective on a level item is done if the item was handed over, not only if picked up |
| Outfit | `Outfit.SnowSmock` | White coat to the knee, fur cap |

## Seen and heard

Stills looked at (in the worktree's `artifacts/`, not committed):

- `summit-fore.png`: the forecourt, rock both sides, the ramp ahead in the murk, snow falling.
- `summit-lega.png`: the first leg from its east end, the shed and two men behind cover.
- `summit-tunnel.png`: the tunnel's mouth with its sign, lit inside, a crate and a man in it. The best-looking part.
- `summit-terrace.png`, `summit-dish.png`: the terrace, a floodlight's pool on the snow, the dish, contractors in white.
- `summit-summit.png`: the last terrace with sandbags, the dome stepped against the sky.
- `summit-dome.png`, `summit-station.png`, `summit-staff.png`: the three insides.
- `summit-white.png` (`--time 24`): a whiteout from the first leg. Everything beyond a few metres is white, people included.

Not seen or heard:

- Nothing has been seen moving, and nothing heard: not the gust, the louder wind, the theme, or the nine new clips.
- A whiteout closing in and thinning (only its full was looked at).
- The marksmen's glint and line here; the floodlights going out; the dish blowing.
- Ellery, and the ending.
- No person has fought up the road. The whole-mission run has no contractors in it.

## Short of what was asked

- **Switchback.** Two legs and four ramps, not a long zigzag. End to end it is about 250 m; a bot runs it in 88 s with nobody there.
- **Snow sheds.** One, over the first leg.
- **Gates.** A striped bar on posts at each ramp. They are open: the rock forces the route, not a door.
- **The dome** is a square room with a box on a box for a telescope. The outside is a stepped block, not a round dome. No slit you can see the sky through.
- **The dish** is a slab on a mast.
- **Breakers.** They put out moving floodlights, as breakers do. Ordinary lamps stay on.
- **Parties** are told where you are and come; in a whiteout they still walk to you, and only see you at 5 m.
- **Order.** Nothing stops you going up to Ellery before blowing the dish; the mission then waits for the dish.
- **Covert.** Shooting Ellery leaves the mission unfinishable, which is how every failed objective works here; there is no special screen for it.
- **Bodyguards** are three ordinary contractors.
- **Hask's "one favour" margin** in the story page is new text of mine.

## Known, not done

- Five checker warnings: three props near openings, and the two gallery parapets.
- `Summit.OnRoad` is only used to choose the floor texture.
- The radio in this mission is the ordinary voice (STORY: "Hask again" from mission 10).

## Progress log

- Blizzard rule, sight cap, whiteout fog, snow, gust. Build clean.
- Land, rock, tunnel (roofed ground, portals cut down to the roof), buildings, galleries. Level builds; linear test passes.
- People, parties, marksmen, floods and breakers, mission. First stills: figures showed black through a whiteout; fixed by giving figures and gear the view's fog.
- Collect did not count a handed-over level item: fixed in the judge. Whole mission passes at three clearances.
- Rule tests. Marksmen needed steadier floodlights and a shorter "near" (9 m) to be fair in the dark.
- Ellery's line was 15 s, over the 8 s limit for a clip: split in two with `HandoverDef.Then`.
- Nine, then ten, clips made with Piper in the worktree (453 of 453). `.\dev.ps1 levels` run.

## Decisions to log

| Question | Decision | Why |
|---|---|---|
| How is the uplink broken? | A charge on the dish's mount, set off with the detonator | Gavin's detonator was new that day; a console would be a second copier |
| Who is on the radio? | The ordinary voice | Ellery is the target; STORY has Hask back from mission 10 |
| How does the mission end? | `FinaleDef` after "Confront Ellery", 21 s, player free to move | She needs time to say it; nobody turns a gun on you here |
| What if she is shot? | The name is a paper on her (`Carried`), picked up as an item | "Shooting her still completes it" |
| Is Ellery a guard or a civilian? | A dummy guard: no senses, no gun | A civilian cowers at gunfire and could not then hand anything over |
| Whiteout numbers | 3 s warning, 7 s white, 5 m sight, about every 28 s | First guesses; a third of the time is cover |
| Marksmen | Two, range 60 m, arc 80 degrees, see you lit or within 9 m | The shipyard's 16 m "near" covered half the last terrace |
| Summit floodlights | Nearly still (8 degrees of swing) | Sweeping ones lit you for under the 1.5 s a marksman needs |
| Evidence | Her resignation letter, on her desk | STORY.md's own evidence for this mission |
| Tunnel | Ground rooms changed to roofed, their portals cut to the roof | The yard only lays open ground |

## Text written by Claude, for Gavin to check

Ellery (the first is STORY.md's):

- "One favour. I only ever meant to do the one. You were bleeding, and they had a helicopter."
- "Varrick left me to the clock. Calder and Voss Mineral Survey. Their books say where the money goes."

Briefing, signed H.:

- "She is on the mountain. The observatory has a dish that talks to whatever Varrick has in the sky, and Maud went up there this morning with every contractor she has left. I do not know what she means to trade. I know she has nothing else."
- "There is one road from the cable car to the dome and no other way: rock both sides, their people behind whatever is on it, and more coming down as you go up. Put a charge on the dish's mount on the terrace and that is the uplink done."
- "The weather is yours. Every half minute it closes in and nobody sees past his own hand: go forward in that. Each stage's floodlights have a breaker at the foot of it. Then the dome. I should like to hear what she has to say. H."

Notes:

- Marsh: "Nine years ago she wrote a letter and did not send it. I typed the envelope. If it is still in her desk I should like to know what day she put on it. O."
- Quill: "A Kolt, a Harrow, four grenades. Two charges, one more than you need, because the cold does things to putty. The detonator is the little box: take it out and pull the trigger. One data copier. I tested everything in the cold store and lost a glove to it."

Radio:

- "One road, and you are at the bottom of it. The breaker for its lights is on the rock by the ramp."
- "When the wind rises, move. Nobody sees ten feet in a whiteout, and that includes them."
- "The dish is the uplink. A charge on its mount, and stand well back."
- "The summit's lights are on a breaker in that staff block. There are rifles on the dome."
- "Rifles either side of the dome's door. In the dark or in the white they cannot find you."
- "That's the uplink down. Whatever she was sending, it has stopped. Go on up."
- "Copied. Quill will want a week alone with that."
- "Calder and Voss. We'll find them. Come down off there, Sparrow."

On screen: "THE WIND IS RISING: A WHITEOUT IS COMING"; "THEY ARE COMING DOWN THE ROAD"; "MORE OF THEM, FROM THE TERRACE"; "MORE OF THEM, FROM THE SUMMIT"; "MORE OF THEM, ROUND THE DOME"; "THEY HEARD THAT: MORE COMING DOWN". Place and time: "An observatory, above the snow line", "1640 hours. A blizzard". Objectives as in the table above, and "Hear her out".

THE STORY, mission 10:

- Account: "The uplink dish at the observatory blown. The Chief found in the dome."
- Finding: "She had nothing left to sell. Varrick left her there. She gave a name: Calder & Voss Mineral Survey."
- Hask's margin: "She said one favour. I have known which for nine years. H."
- Noticed: "Your file has a week missing, nine years back. Nobody will say why."
- Evidence: "Her letter of resignation, never sent: dated the day after that week."
- Marsh's hint: "A letter not sent is kept where it was written. Try her desk. O."

## Feedback

### First play, 25 Dec 2026 (on Agent)

Gavin: "Summit; mision was OK, but there were a lot of guards to deal with, maybe a few too many overall? There were a lot of packs of 3, maybe pairs would make more sense generally. Being able to find a sniper dead drop might make sense to deal wih the two on the roof near the end. We need subtitles during the story based lines at the end"

| Point | Sort | What was done |
|---|---|---|
| "a few too many overall" | Tuning | On duty 51 → 40: one fewer in the forecourt and on the summit, two fewer on each leg of the road, three fewer on the terrace. The sandbags they stood behind are still there. Her three in the dome are unchanged |
| "packs of 3, maybe pairs" | Tuning | All six parties are pairs: 19 men → 12 |
| "a sniper dead drop" | Design | A Longacre on a crate against the east wall of the instrument hut, the first thing on the summit (`Summit.RifleDrop`). The hut stands between it and both galleries. Quill's note says where it is |
| "subtitles during the story based lines" | Bug | Ellery's two lines were one row of text for 2.8 s that ran off both edges of the screen, and the radio's last line was on the message line for 3 s. Now, on every level, what the radio, a loudspeaker or anyone handing something over says is a subtitle: wrapped to the screen in up to as many rows as it needs, held for as long as it takes to read (1.5 s and 14 letters a second, 3.5 to 12 s), and never pushed off by a guard's talk (`HudDirector.ShowStory`, `HudRenderer.WrapEnd`) |

Tests: `ThereAreFewerOfThem_InPairs_AndARifleIsLeftBehindTheHutForTheMarksmen`, `ALineOfTheStory_IsASubtitle_StaysLongEnoughToRead_AndNoGuardsTalkPushesItOff`, `ALongSubtitle_IsBrokenAtSpacesIntoRowsThatFit`; the parties' test now asks for pairs.

Seen in a still (`artifacts/pt-summit-drop.png`): the crate and the rifle's marker against the hut. Not seen: a wrapped subtitle on screen (the wrapping is tested as rows of text, not looked at), Ellery's lines at the end, the fight with fewer men. The gates' readers can no longer be shot off the wall (see R25's feedback).

Text changed by Claude, for Gavin to check: Quill's note ends "... There are rifles on the dome and nothing I have given you will reach them, so a Longacre went up ahead of you with the met office's stores: on a crate behind their instrument hut, the first thing you come to at the top."

## Result

Open: waiting for Gavin to play it.
