# R25: PRISON

*Started 24 Dec 2026 · Milestone M11 (mission 9) · Unattended · Status: Play-test*

The level was first called BLACKSITE. Gavin renamed it the same day ("black site = PRISON, observatory = SUMMIT? just for naming"): bay, id, class, files and the title on screen are all `prison` / PRISON. The proposal documents keep their old names.

## Goal

Case 9 on the desk is playable: you start in a cell with nothing, knock down whoever brought the meal, take their gun, and shoot your way up three floors and out through a loading bay that has to be held for a minute. A base level, as ARCHIVE and JUNGLE were: walkable, completable on each clearance, peopled, tested. Balance is a guess.

## Settled questions

From [`proposals/BLACKSITE_OBSERVATORY_SETTLED.md`](../proposals/BLACKSITE_OBSERVATORY_SETTLED.md). His asking: "add a break out and escape part to the mission generally and make it quite a run and gun sort of escape through the facility", and "the levels tend to feel a bit too broad/open so you can bypass a lot of them".

| Question | Answer | By |
|---|---|---|
| Shape | "Climb up, 3 floors": cells at the bottom, gear and file in the middle, quarters and the loading bay on top; one way through | Gavin |
| Sneak or fight | "Fight from the start": knock down the meal-round guard, take their gun, shoot your way out | Gavin |
| Seen unarmed | "They open fire". No walk-back | Gavin |
| Ending | "Hold the loading bay": start the shutter, hold for about a minute against waves, then out into the snow | Gavin |
| Objectives | Agent: recover your gear; escape. Secret adds: wipe your file. Covert adds: get the other prisoner out alive | Gavin's, as CAMPAIGN.md now has them |

## In scope

The level, its mission on three clearances, the engine rules it needs, its people and their looks, two textures, a theme, the dossier, the story's page for mission 9, the two spoken lines, tests.

## Out of scope

Balance. `STORY.md`, `CAMPAIGN.md`, `LOOKS.md`, HANDOVER, KICKOFF, BACKLOG and DECISIONS (not edited). The other cases' numbers on the desk (another round moves 11 and 12).

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | Engine rules: starting with nothing, a party's floor, a slow door, a loudspeaker, a device's own words, a mission nobody ordered | Each has a test | Done |
| P1 | The place: three floors, three gates, two stairs, the yard | Builds with no problems; the checker and the lock check pass; nothing floats; no way is plugged | Done |
| P2 | People, the mission, tests | The whole mission is done on each clearance by a scripted player; the rules each have a test | Done |
| P3 | Looks and sound: outfits, textures, theme, voices, dossier, story page | Seen in stills; clips made | Done |

## Done when

- [x] Every phase is done
- [x] 0 warnings, all tests pass (2055, 1 skipped), smoke OK
- [x] Seen on screen, or listed below as not seen
- [ ] HANDOVER, DECISIONS and BACKLOG are current (left to the session that merges this)

## What was built

**The place** (`--bay prison`, case 9). Three floors one over another, 3.6 m apart, the top one at ground level. Each is one corridor with rooms off it and a gate at its far end. 109 rooms and doorways, 99 props, 60 figures.

- **The cells (bottom).** A block corridor with four cells and the showers on one side, an interview room, the guardroom (alarm, first-aid box) and a store (cartridges) on the other. Yours is the west cell, its door standing open. At the east end the **blue gate**, a lobby, and the stair up.
- **The middle floor**, walked back west. Intake, the **property store** (your pistol, your submachine gun, grenades and a vest on a table), the **records room** (your file on the desk, and the terminal that wipes it), the camera room (screens, a terminal that watches the two cameras and stops the alarm, an alarm button) and the floor chief's office (first-aid box). At the west end the **amber gate**, a lobby, and the stair up.
- **The top floor**, walked east. A bunk room, the mess, an armoury (a second vest, grenades, cartridges), a wash room (first-aid box), then the duty office across the end of the corridor (alarm button) and through it the **loading bay**: crates, two fuel drums, a trailer, and the shutter.
- **Outside.** A walled yard in snow with a lorry, and the road beyond it, which ends the mission.

**One way through.** There is one stair between each pair of floors and one gate before each stair. The blue card is on the meal-round guard, the amber on the middle floor's chief, the red on the bay foreman; each is on the floor before the gate it opens. A test takes each gate's doorway away in turn and the level falls in two.

**The mission.**

| Clearance | Objectives |
|---|---|
| Agent | Recover your gear from the property store; start the loading bay's shutter; hold the bay until it is up, and get out |
| Secret | + Wipe your file in the records room |
| Covert | + Get the other prisoner out alive |

- **The start.** No weapons at all. Whoever brought the meal is in your cell with their back to you. With nothing in your hands the trigger (or the melee key) is a blow with the hand; from behind it puts them down, and walking over them gives you their rifle and the blue card. Behind the third brick from the drain there is a knife (Marsh's scrap in `STORY.md`).
- **The fight.** 33 contractors on duty (8 in the cells, 12 on the middle floor, 13 on the top), in black, about one in three a woman. 21 more in six **parties** who appear out of sight and come for you: three down the stair as you near the cells' gate; three from the floor above three seconds after you take your gear; three out of the wash room as you start along the top corridor; and three waves of four into the bay. Four more answer an alarm.
- **Your gear.** Taking the pistol and the submachine gun completes the objective, and the Chief is heard once, over the building's loudspeaker, in her own voice.
- **The shutter.** The red card at its reader starts it. It is a door that takes 75 seconds to open and lets a body under when four fifths up, which is the minute. A hand on it does not stop it. Waves set out 2, 22 and 42 seconds after it starts.
- **The other prisoner.** Three cells along from yours. Freed, they wait there until the shutter is started, then make their own way up to the bay and out when there is room; the mission does not end on Covert until they are on the road.
- **Hask.** In the yard by the lorry, where the rising shutter shows him. He says one line as you come out.

**The dossier.** Headed NO ORDER ON FILE, unsigned, with three typed paragraphs and Marsh's scrap. The equipment page lists NOTHING.

**THE STORY.** Mission 9 has its page: an account, a finding, Marsh's margin, the fair clue, the hidden evidence (your own file, `prison.file`, on the records room's desk) and her hint for a player who missed it.

**Theme.** `Music.Prison.cs`: bars of five, no chords and no tune. Calm, it is a building's noises in time (a piston, a relay, a knock on a pipe, a hum, a far door) with the game's motif tapped out as a rhythm only. Hunted, the same bars are an engine: a kick on every beat, struck metal, a bass rocking between F and G flat, a klaxon, and the motif hammered on an anvil with its notes. `STORY.md` asks for "just the beat, no melody".

## Engine rules added

| Rule | Where | Test |
|---|---|---|
| A mission can start you with nothing: no weapons at all. A blow with the hand still lands (trigger or melee), and the first weapon taken up comes straight to hand | `MissionDef.StartsUnarmed`, `PlayerWeapons`, `Bays.LoadoutOf` | `YouStartWithNothing_...` |
| A party's ground can be one floor of a building: the lowest and highest the player's feet may be | `PartyDef.Heights` | `AParty_SetsOutForItsOwnFloorOnly_...` |
| A door that takes more than 10 s to open is a motor's: Use does not turn it back | `GameSim.SlowDoorSeconds` | `TheShutter_TakesAMinute_...` |
| What is said as objectives are done can come over a loudspeaker: its own prefix, no radio click | `MissionDef.Loudspeaker`, `Mission.SpeakerPrefix`, `SoundDirector` | `YourGearIsInThePropertyStore_...` |
| A recorder can have its own words (prompt, done, message) | `DeviceDef.Says`, `DeviceWords` | `YourFile_IsWipedAtTheRecordsTerminal_...` |
| A mission nobody ordered: its dossier is not headed as an order, is not signed, and lists nothing issued | `MissionDef.NoOrder`, `DossierLayout` | `TheDossier_IsNotAnOrder_...` |

Outfits `contractor`, `contractor_woman`, `contractor_chief`, `prisoner`; textures `uniform_black`, `cap_black` (no badge). `TextureGenTests` allowed 200 textures and there are now 202: its ceiling is 260.

## Seen and heard

Seen in stills (`artifacts/prison-*.png`, taken from this worktree's build):

- **The cell at the start:** dim, the contractor in black with a cap and their back to you at the shelf, the cot, nothing in your hands and no crash for it.
- **The cell block:** the corridor under strip lights, crates either side, a contractor walking it, the interview room's door.
- **The property store:** the boxed shelves, the table with your things as markers, a woman in black with a rifle.
- **The middle corridor:** concrete, crates, a contractor.
- **The loading bay:** crates, the shutter with its hazard stripe at the far end, contractors either side.
- **The yard:** snow, the lorry, Hask in a coat under the lamp.
- **The dossier:** NO ORDER ON FILE, three paragraphs, no signature.

Not seen: anything moving. The shutter rising. The fight anywhere. The top floor's rooms, the records room, the camera room. The story folder's page for mission 9. The wrist computer in this level. Marsh's scrap on the dossier's later page.

Not heard: the theme, either half. The Chief's line and Hask's line (their clips were made with the speech program and pass the test for length and level; nobody has listened). The loudspeaker has no treatment of its own: it is her plain voice at full level.

## Short of what was asked

- **"The meal-round guard opens the door."** They are already in the cell when it starts, with the door open behind them. Nothing in the engine opens a door on a clock for a guard, and the first second of the level would have been waiting.
- **The hold.** Three waves of four come into the bay over 42 seconds. Nothing keeps you in the bay: you can fall back into the duty office and fight from its door, and the shutter rises all the same. There is no countdown on screen; the calls say "IT IS NEARLY UP" at the third wave.
- **The other prisoner** does not talk through the door, and is nobody (the proposal's default). They wait and then run; they are not escorted.
- **Fought by bots only on the cells' floor.** With the meal guard's rifle, standing in the open in the block on Agent, a "good" bot cleared the floor's seven in all three tries (16 to 105 s, health 83 to 87); an "average" bot won once and died twice, with five and six of the seven down. The bot does not use cover or the first-aid box, so a person should do better; but the first fight is not a soft one. The whole-mission runs have nobody in them but the three who carry the cards, two of them put down beforehand. Nobody has fought the middle floor, the top floor or the bay.
- **No site photograph.** The dossier's frame still says "site photo to come", which reads oddly for a place nobody is meant to know of.
- **`STORY.md`'s second secret** ("stamped on the cell lock") is not in the level.
- **Hask is a posed figure.** He stands and says his line; he can be shot, and nothing comes of it. `STORY.md` has him open the last door: here the red card does that, and he is what is on the other side of it.
- **Contractors are the ordinary guards in black.** They do nothing new.

## Known, not done

- `FloatingThingsTests` lists this level but only holds three others to the rule (its `if` has a doubled line from an earlier merge). `PrisonTests` holds PRISON to it itself.
- The cells' first-aid box, cartridges and both vests are guesses at how much a player needs.
- The cameras raise the alarm as anywhere; with everyone already shooting that is only the four reserves.

## Progress log

- 24 Dec: read the settled answers; renamed to PRISON on Gavin's word before any file was made.
- 24 Dec: P0 to P3 in one pass. The level built clean and passed the checker, the lock check, the floating check and the plug check at the first run. The whole mission was done by the scripted player at each clearance (103 to 116 s at a run with nobody in the way).
- 24 Dec: two clips made; the Chief's line shortened once, because the first was eight seconds long and the test allows eight.
- 24 Dec: `.\dev.ps1 check` green.
- A slip to own up to: one batch of edits to six engine files went by mistake to the main checkout and not this worktree. It was caught at once, taken off the main checkout exactly as it went on, and applied here. The main checkout's `git status` was clean afterwards.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| PRISON | How does the door open? | The meal guard is already inside with their back turned | No rule opens a door on a clock; a level that starts with a wait starts badly |
| PRISON | How does the shutter work? | A card reader for the red card, on a door that takes 75 s to lift and passes a body at 60 | No new machinery: a reader gives an objective the waves and the prisoner can hang on, and the lock check can see it |
| PRISON | Covert's prisoner | Waits in the cell until the shutter is started, then goes alone (`SafeAfter`) | The rule JUNGLE's scientists were given; an escort through a gunfight would be a different mission |
| PRISON | Where is Hask? | Outside, in the yard, one line | `STORY.md` has him open the last door; the plot is not changed, and he is the first thing the shutter shows |
| PRISON | The Chief's voice | Once, when your gear is taken, over a loudspeaker, in her plain voice | The proposal's default; you have no radio |
| PRISON | Behind the brick | A knife | Marsh's scrap is in `STORY.md`; what it led to was not said |
| PRISON | Badges | Never seen, No alarm and No kills are not offered | Nobody breaks out of this place quietly |
| Engine | Unarmed | The trigger strikes as well as the melee key when nothing is carried | A player with empty hands presses the trigger first |

## Text written by Claude, for Gavin to check

- **Place and time:** "A prison with no name" (CAMPAIGN's) / "No window. No clock".
- **Dossier:** "Nobody ordered this. Nobody at the Registry knows where you are." / "Their file says you are WARDEN. The payments, the dates and the signatures all fit. It is beautiful work." (from `STORY.md`) / "The door opens once a day, for the meal. Today it has just opened." Heading "NO ORDER ON FILE". Marsh's scrap is `STORY.md`'s own words.
- **Objectives:** "Recover your gear from the property store"; "Wipe your file in the records room"; "Get the other prisoner out alive"; "Start the loading bay's shutter"; "Hold the bay until it is up, and get out".
- **The Chief, on the loudspeaker:** "He has his things. Close the top floor. I am sorry, Sparrow. I meant you to be comfortable."
- **Hask:** "You're heavy, and I haven't lifted you yet. The lorry. Now." The first sentence is `STORY.md`'s; the rest is added.
- **On screen:** "THEY ARE COMING DOWN THE STAIR"; "MORE OF THEM, FROM THE FLOOR ABOVE"; "THEY ARE COMING OUT OF THE WASH ROOM"; "THE SHUTTER IS RISING: HOLD THE BAY"; "MORE OF THEM: HOLD ON"; "THE LAST OF THEM: IT IS NEARLY UP"; "IT IS RISING"; "IT IS UP"; "WIPE YOUR FILE"; "FILE WIPED"; "YOUR FILE IS WIPED: THERE IS NO WARDEN ON THIS MACHINE".
- **The story dossier's mission 9** (`StoryBook.Cases.cs`): the account ("No order was cut. Sparrow was held in a prison that is on nobody's books, staffed by hired men and women in black."), the finding ("Their file says Sparrow is WARDEN. The payments, the dates and the signatures all fit. Hask opened the last door."), Marsh's margin ("It is beautiful work. I typed none of it. O."), the clue ("The guards wore no badge and answered to no service. Somebody pays them out of her own pocket."), the evidence ("Sparrow's own file, with a closing date already typed.", `STORY.md`'s), and the hint ("They keep a file on everyone they keep. Yours was on the desk, not in the drawer. O.").

## Feedback

### First play, 25 Dec 2026 (on Agent)

Gavin: "Black site; I think it's impossible to get out without killing/knocking out or not being seen, it's very much a run/gun. I also often failed the mission randomly, I assume by triggering alarms, wasn't clear. It also didnt seem possible to get to my gear without being seen if that was intentional?"

Asked how the escape should play, he chose **"Sneak to gear, then loud"** (D-173; the readers and the failure reason are D-174).

| Point | Sort | What was wrong | What was done |
|---|---|---|---|
| "often failed the mission randomly ... wasn't clear" | Bug | No alarm fails this mission. A bullet within 0.3 m of a gate's card reader, or any grenade's blast (the contractors throw them), broke the reader, sealed the gate and failed every objective beyond it. It was said for three seconds on the message line and then only "MISSION FAILED" stayed | `DeviceDef.Armoured`: the three gates' readers are in steel cases that neither a bullet nor a blast breaks (also SUMMIT's and SHIPYARD's gates). `Mission.FailedBecause`: the first objective to fail and why is now shown over "MISSION FAILED" for as long as you play on, on every level |
| "impossible to get out without ... being seen" | Design | The gate sentry looked down the whole block; the guard room watched it through bars; three came down the stair whenever you reached the gate; a man faced the stair head | The block's walker goes its whole length and looks the way they are going, so you can follow behind and step into the showers as they turn. The gate sentry is at the day room's notice board with his back to the block. The guard room's door is steel. The gate end of the block is dark (its tube is dead; the room's own light is lifted so you can see). The stair party comes only if somebody has noticed you (`PartyDef.NeedsNotice`). The man beyond the gate is at a desk with his back to it; the gate shuts itself after 3 s |
| "didnt seem possible to get to my gear without being seen" | Design | The only way to the property store was the lit corridor past intake's three, a post and a walker | A service door on the landing (green lamp, straight ahead as you come up), a pipe passage behind intake and the store, and a back door into the store behind the clerk. Your things are in the middle of the table and can be taken from behind. It reaches nothing else. The landing's man is now inside the corridor's door, looking down the corridor |
| After the gear | As asked | | Unchanged: the Chief's line, the party from the floor above after 3 s, and the fight to the shutter |

Tests: `AQuietPrisoner_CreepsFromTheCellToTheirGear_WithEveryoneAtTheirPost_AndNobodyTheWiser` (Agent and Covert, everyone in the building: one blow in the cell, the gear in hand after 82 s, then the party comes), `TheQuietWay_IsAServiceDoorOnTheLanding_...`, `AGatesReader_IsInASteelCase_...` (PRISON, SUMMIT, SHIPYARD), `AnArmouredReader_IsBrokenByNeitherABulletNorABlast_...`; the stair party's test now needs an alarm first.

Seen in stills (`artifacts/pt-prison-*.png`): the service door on the landing, the pipe passage, the store from its back door with the clerk's back and the gear, the dark end of the block with the gate.

Not seen or played: nobody has crept it by hand. The bot knows the route and the timing; whether a person finds the showers in time, or the service door, is not known. The first fight's numbers moved a little (the same bot test still passes: 4 of 6).

Text written by Claude, for Gavin to check: the briefing's new last line, "They walked you in past a service door on the landing above the cells, with a green lamp over it. Your things went to the property store. The pipes behind that door run along the back of it."

## Result

Open: waiting for Gavin to play it.
