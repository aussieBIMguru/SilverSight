# SilverSight: Backlog

Gone through with Gavin for 2.0.0 (R61, 31 Dec 2026). **Everything here is put off on purpose: later, and not before 2.0.0.** Notes that had been overtaken, answered by play or passed by Gavin were taken out; the long list as it was is in this file's history, before R61.

Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Later: how it plays

- **Enemies with only swords, or swords and throwing stars** (Gavin, 1 Jan 2027: "eventually"). Swordsmen exist (`GuardDef.Sword`); a guard who throws does not.
- **BlitzKrieg holds nothing** in the gallery of `--bay proving`, and is broader than anybody but no taller: a taller figure needs poses that scale. His fists, his heavy weapon and walls that come down go with the mission he arrives in.
- **A remark from Quill** the first time a round rings off a helmet (R62): needs a mission with Quill in it, and a clip.
- **For the release that has Act Three in it:** `Cases.ActThreeReady` becomes true in every build; an ending and credits for it (`Ending.ScenesOf(3)` is empty); and Act Two's last credits line, "THE REGISTRY WILL RETURN IN ACT 3", changes as Act One's did (R65).
- **For each Act Three mission:** its `Level` in `Cases.ActThree`, a line in `Cases.Levels`, its words in `StoryBook.WrittenThree` and its evidence in `EvidenceItem`, a site photograph, and its place on the map (`Fix`) where the plan hadn't one (R65). CARRIER has all of them.
- **For the release that has Act Three in it:** the README's controls need carrying a body, the favour wheel, the block and swimming (R62 to R64).
- **Under water** (R64), before DEPTHS: other sounds are not muffled, there are no bubbles, and grenades, stars and blasts act as if it were air. Nobody else can swim.
- **Favours that can't come are refused in words only** (R63): no voice clips, and none for the lines the distance microphone hears. It makes no sound of its own either.
- **Guards don't walk round a drone tank** (R63). A mission should keep their rounds off its tracks, or this be mended first.
- **Guards in crowded rooms.** They look for a way round the first 48 things in a room, scenery included, and walk into the rest. `LevelDef.WaysRoundSolidFirst` mends it and only SURFACE has it, since it makes UNDERWORKS, AIRPORT and QUARRY harder than they were passed at (D-524).
- **A screen for changing keys.** Movement and look are not in `bindings.json`.
- **The gamepad has never been plugged in.** Stick speeds, the curve, auto-aim's 7° and every vibration strength are guesses. The README says so.
- **Act One's times to beat** are mostly guesses, kept by Gavin's choice. A list of theirs, as for Act Two, would set them.
- **Nobody has shown by play that each offered medal can be earned.**
- A guard's grenade still breaks generators and other devices in reach, though no longer vans or gates (D-312).
- Guards don't take cover on their own account, don't look round people, and see through each other. Their bullets stop at glass and wooden doors.
- JUNGLE: you can be on the far side of the door before the commandos are let in (Gavin); a little more linear, better edges to the stage.
- Older levels can be bypassed more than the newer ones (Gavin): ask of each what can be.
- CAVES: with enough armour the fall into a pit may be survived (read in the code, not tried). Is there a way out?
- COUNTDOWN has no checkpoint before its escape. Its clock replays the mission.
- SAFEHOUSE's hold is still mostly waiting. VIENNA: hiding is not much of a play.
- A door whose key lock is destroyed still opens to the key, though the message says it is sealed. Hostages behind a sealed door don't fail the rescue. No reader or lock in the campaign can be destroyed since R61, so only a level made by hand meets this.
- HAVEN: bots on Covert Agent mostly die to the drone guns at the second and third doors. If Gavin does too, those are the guns to thin.
- PLANE: leaving the computer late means a second minute with nobody in it.
- Not tried by a person or a test: grenades beside FORTRESS's tanks, and shooting tanks through the airlock's windows.

## Later: how it looks and sounds

- Walls that flickered under emergency light in FORTRESS (Gavin, 30 Dec 2026): never reproduced. Two likely causes were mended; if it is seen again, note the room and which way you faced.
- **A rail with an opening in it is drawn as a wall.** The engine could cut the gap itself.
- A room that hangs over another shows as a wall of rock from the side (UNDERWORKS' bridges).
- Fire and smoke have hard edges; explosions have no flying pieces. Guards' guns throw no cases (yours do: D-646).
- The `sandbags` texture reads as a brick wall. MANSION's potted plants are boxes with lids.
- Sparrow is a small figure at the back of a big room when Hask names them in UNDERWORKS.
- No dust falls in SIEGE after the attack; the freed hostages walk to the roof and are gone.
- The credits' clouds have not been timed (`NearClouds` in `ReelPainter.Fire.cs`), and at 4:3 the figure running down the volcano leaves the picture early.
- A figure's light, a room's own echo, loops that pan: as they were.
- **British voices.** The speakers are American, since no British male voice is MIT or freer. Some are CC BY 4.0, attribution only.
- A setting for spoken words or noises (Gavin, 23 Dec 2026).
- Offered on 1 Jan 2027 and not picked: a key for the last weapon, a field of view setting, a larger subtitle setting (D-646).
- **Voice clips are named by a line's first letters.** A line changed after that point keeps the old clip and nothing notices: delete the clip when a line changes.

## Later: speed

- **No laptop has run it or the bench.** Several views are over the shapes budget on a workstation that holds its frame time: AIRPORT's halls (D-428), PLANE's bays (D-451), RETREAT's palms (D-468), FORTRESS outdoors (D-513), SURFACE (D-526, D-540), QUARRY from the rim on Covert Agent. The README asks for reports. Plainer shapes for far things come first.

## Later: the code

- **Files well past 500 lines,** to be split by concern when next touched: `SoundDirector.cs`, `LevelDef.cs`, `GearView.cs`, `Mission.cs`, `People.cs`, `MissionDef.cs`, `Voices.cs`, `LevelView.cs`, `GameSim.cs`, `LaunchOptions.cs`, `Routes.cs`, `Figures.cs`, `WeaponDefinition.cs`.
- Feel numbers with no name: the guards' fight and gait, `GearView.cs`, `WeaponView.cs`, `Rumble.cs`, `GameSim.Partner.cs`, `GameSim.Ramp.cs`. Name each when it is next tuned.
- "Can a body pass this portal" is written twice, `BodyCollider.CanPass` and `RoutePlanner.CanCross`.
- Nothing drives `GamePresenter.ApplyEvents` or `SoundDirector.ApplyEvents` in a test: both need a device.
- `FairnessTests` fails in a fresh checkout until `artifacts/` exists.
- A bot once stood stuck on HAVEN's residence stairs (`home.stair.25`), never explained.
- **CARRIER's scripted run** (`CarrierWholeRun`) could move on to `SparrowRun`, which was made from it for FACTORY (R67).

## Later: before a wider release

- The installer isn't signed. `publish.bat -Sign` is ready if Gavin gets a certificate.
- The game's own name has not been looked up against other products, by Gavin's choice.

## Later: ideas

- **Bonus missions.** One for beating everything on Secret Agent and one for Covert Agent (Gavin). BRIDGE is the candidate left: nine years ago, the job in the missing week (`proposals/FINALE_OPTIONS.md`). FLEDGLING's idea, if wanted: Eaglet's first training, a stealth course in the jungle with paint guns.
- **Achievements still to be named** (R68 built the rest): any for RESCUE, and those of each Act Three mission as it is built. Gavin's to name; each wants a rule, a picture and a line in the workbook. COMMAND's three are in the game but not yet in the workbook.
- **COMMAND, left as they are** (R69's review): the squads take no notice of being shot at through the glass; and if somebody is still on the radio as the gallery is entered, the squads may run a second or two before the loudspeakers have spoken.
- **Missions for gaps in Act One's story:** BORDER, OPERA, LODGINGS (same file).
- Cheats for beating a time: big heads, paint decals, unlimited ammunition. Replays from the sim's seed. A single-stick preset.
- Civilians who run, freeze or help. Guards who throw flashbangs.
- A lever in SUBWAY's signal cabin that holds a train at red, or sends one early at men on the line.
- Split screen. Out of scope, but avoid assuming a single player in the sim where it costs nothing.

## Act Three: first ideas (27 Dec 2026)

**The plan is now [`ACT3.md`](ACT3.md)** (Gavin's brief of 31 Dec 2026). What follows are the notes it grew from; where they differ, the plan is right. Spoilers for Act Two. Its file is marked **HELIOS** (it was ENDGAME when these were written), and the epilogue leaves three things to pick up: the world is hunting the Registry, Sparrow is written off as decommissioned, and the councillor says the sun will be up soon (R59).

**Gavin's:**
- The last act. You play as both Eagle and Sparrow, one of them to a mission.
- Now and then the other one helps, for example sniping from above.
- **Calling in Sparrow to interfere with a building** (its surveillance, its lights and so on). "LOVE the idea."
- **And the opposite: as Sparrow, calling in Eagle's chaos.** Sniping from a window or a nest, hacking drone guns, throwing smoke grenades into rooms. "Super fun."

**Claude's suggestions, to keep or strike:**
- **Call-ins.** As Eagle, look at a thing and call it in. A few a mission, fewer at each clearance, so each is a decision. Cameras: blind for about 10 s. Lights: one floor dark for about 20 s, which makes the night vision goggles worth carrying. A door: a locked one opens. A telephone or loudspeaker: draws a guard away. A marked guard: one shot from above.
- **Sparrow is somewhere real.** Calls work only where Sparrow could have reached, and the radio says why when they can't.
- **Eagle's call-ins, in detail.** The same button and the same few calls, but each one is loud and costs you quiet:
  - *Nest:* he has a window or a roof across the way. Mark up to three men in his line of sight and he drops them in a row. Guards then take cover from that side, so where his nest is matters.
  - *Drone gun:* a ceiling or tripod gun you have met as an enemy changes sides for about 15 s, then burns out.
  - *Smoke:* through a window you mark; fills that room for 30 s (R40's smoke bomb).
  - *Racket:* he starts a fight at the front, and your route empties towards it.
  - *Window:* he comes in through the glass himself (Act Two's window ambush, on your side for once). Once in the act.
- **The contrast is the point.** Sparrow's help takes things away (light, cameras, locks) and nobody knows. Eagle's adds things (bullets, smoke, noise) and everybody does. So Sparrow's missions ask *when* to break the quiet, and Eagle's ask *what* to switch off first.
- **The other way round.** One mission has you as Sparrow on the roof, covering Eagle through the windows.
- **Two rules.** The partner never finishes an objective for you, and can't die by accident.
- **Music.** The other one's riff comes in just before the help lands.
- **The finale** breaks the pattern once: one mission that switches between them and ends with both in the room with the grey-haired man.
- **The question of the act** isn't who he is, which a sharp player knows by then, but how two agents of an office that only keeps records bring down a man the world trusts.

Already in the engine to start from: JUNGLE's allies, breakers and lamps, cameras and their recorder, doors unlocked by an objective, CHAMBERS' whole building going dark, HAVEN's partner and drone guns.
