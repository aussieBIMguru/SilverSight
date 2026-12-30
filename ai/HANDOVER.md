# SilverSight: Handover

*Rewritten 26 Dec 2026 for the public release; R39 to R41 added 27 Dec, R42 to R48 on 28 Dec, R49 to R53 on 29 Dec, R54 to R57 on 30 Dec. This page is where things stand now. History is in `ai/rounds/`; older versions of this page are in git.*

## Now

- **The game is complete:** sixteen missions, a bonus mission (PLATFORM), three difficulties, the ending and the credits. Gavin has played it through on Secret Agent and loved the credits. The radio, Varrick's loudspeakers and COUNTDOWN's timings are heard and passed ("all sounds good", 26 Dec 2026).
- **[R39](rounds/R39_GUARD_SENSE.md) is done, and Gavin has passed it** ("that worked perfectly", 27 Dec 2026). Guards answer fire as a group, one man checks a body, and head shots stagger by clearance. LAIR is harder for the bots on Secret and Covert Agent.
- **[R40](rounds/R40_ARMOURY_TWO.md), Act Two's armoury, is done and Gavin has played it** (`--bay armoury`; "The items and crash in work really well, new guns are great", 27 Dec 2026): the Crimson 8 and its silencer, the suitcase gun, trip bombs, flashbang, stun, smoke, the window ambush. His feedback is in: smoke is 10 seconds and thins from 5, and men caught in it stop and wander. **He hasn't seen that change yet, nor heard the riff written from his notes** (*surge*, in use; *charge* is the other; `artifacts/eaglet/`, `Music.EagletPick`).
- **[R41](rounds/R41_SIEGE.md), SIEGE, Act Two's first mission, is done and Gavin has passed it** (`--bay siege`; "a perfect level", 27 Dec 2026). He gave no word on single parts, such as the theme, the 18 new voice clips, or the storm indoors. **Not seen by Claude:** the flash of lightning lighting a room, both window ambushes and the hostages' walk to the roof as moving pictures. Bots with no cover, bombs or grenades get out 47 times in 48 (average, Agent), 14 in 48 (good, Secret) and 25 in 48 (near-perfect, Covert).
- **Act Two is on the desk** (the first part of [R45](rounds/R45_ACT_TWO_DESK.md), done early): a tab right of Act One's once COUNTDOWN is closed, left and right between them, SIEGE, STREETS, RAID, CHAMBERS, SUBWAY, TRIAL, QUARRY, MANSION, UNDERWORKS, AIRPORT, PLANE, RETREAT, ESCAPE, FORTRESS, SURFACE and HAVEN playable, a sealed bonus, and a story folder of its own fed by missions and evidence. **Only a Debug build shows it** (`Cases.ActTwoReady`; `--act-two` shows it in any). Gavin hasn't seen it yet. R45's log lists what each new mission must add.
- **[R42](rounds/R42_STREETS.md), STREETS, Act Two's second mission, is done, and Gavin has passed it** ("fantastic", 28 Dec 2026; "covert got me but felt about right") (`--bay streets`, or the desk). A wet, overcast British city; two men who follow, then a chase in pairs; three vans; a helicopter. He found it "a little bit too easy/dull on agent and secret": more pursuers there now, and men posted through the last building, three of them always on the helipad. Dead ends have doors. Bots get out 17, 5 and 19 times in 24 (average on Agent, good on Secret, near-perfect on Covert). **Not seen:** the crowd running, the chase or a van going up as moving pictures. The theme and Hask's radio lines are heard and passed ("sounded fine and suited the level"). Since then a hostile review found eleven faults, all fixed (in R43's log); hurting a third bystander now fails it, not only killing one.
- **[R43](rounds/R43_RAID.md), RAID, Act Two's third mission, is done, and Gavin has played it** (`--bay raid`, or the desk; "generally fine", "otherwise worked well", 28 Dec 2026). His five points were dealt with: more men upstairs on Agent, files with names, every room dressed, low beams that can be jumped at a run (on every level), and two suits of armour where there were five: "great, better". Since then, unseen by him: no beams at foot level on any level (D-323), and ropes that stop at the roof's edge (SIEGE and STREETS too). His own flow: a loading dock, two parking decks, the QuillWorm in the lift controls, a lift that is fought over at two caged stops, floors 10 to 13 with the vault on 12, and off the roof by parachute. Reviewed by somebody told to break it. Bots get out 15, 9 and 15 times in 24; one that never fires reaches lift control unseen on Covert 10 times in 12. **Not seen:** anything moving, the second stop with men in it. **Not heard:** the theme and 31 new voice clips. A failed objective is played on from, RAID's radio call included (D-324); only COUNTDOWN's missile ends a mission with you alive, after a taunt from Varrick (D-325; unseen and unheard by Gavin). 
- **[R44](rounds/R44_CHAMBERS.md), CHAMBERS (it was COUNTER), Act Two's fourth mission, is done, and Gavin has passed it** ("fun and captures the tension of the scenario"; after the last changes, "all works perfectly", 28 Dec 2026) (`--bay chambers`, or the desk), to his own flow of 28 Dec 2026. A council hall after the one in New York with our own emblem; the power cut from below, night vision on G, snipers in the wings, men in the rows, and one shot at a screen on a count. It has been through its hostile review: what was found and fixed is in the round's log, what was left is in the backlog. Bots fight to the crisis room and back 10 of 16, 8 of 16 and 7 of 12 times, and out from the shot 16 of 16, 15 of 16 and 12 of 12. Since his first play: the radio waits for Dray's lines, Stroud breaks in on it once the wings are clear, nobody is in sight at the start, Covert Agent is a little kinder (D-343), and every room is dressed for the night. **Not heard by Claude:** the theme, the voices.
- **[R48](rounds/R48_QUARRY.md), QUARRY, Act Two's seventh mission, is done, and Gavin has passed it** (played once, "the bones are generally fine"; after his twelve points went in, "hell yeah, thats what im talking about. Approved") (`--bay quarry`, or the desk; `--worked bearings` begins with the bearings copied). Quiet down an open pit; charges for the relay from tunnels under the west side; Pemberton taps and Quill translates; back up under three helicopters that stay and fight, with men coming out of tunnels. Bots get back out 7, 5 and 8 times in 12. **Not seen by Claude:** anything moving. **Not heard:** any of it, the new failing-engine sound above all. 
- **[R50](rounds/R50_UNDERWORKS.md), UNDERWORKS, Act Two's ninth mission, is built to Gavin's own brief, reviewed and played** (`--bay underworks`, or the desk). Loud from the second room: caves and a half-built shelter by turns, men who hang on ropes over drops and fall screaming, three prisoners (Covert), two relays (Secret and up), the server with the airport plans, and Sparrow, who pulls every shot and is let get away with it. Nobody says who opened the door in the rock. No checkpoint; guns before the fight, and one vest in the whole level. Bots that never take cover finish it in one life 10 times in 48 (average, Agent), 19 in 48 (good, Secret) and 10 in 12 (near-perfect, Covert). He has played it twice ("that was awesome"); his one idea from the second play, a 30-second copy with two waves (D-418), is in and he hasn't played that. **Not seen by Claude:** anything moving. **Not heard:** both themes, 29 new voice clips, the warped voice, the scream.
- **[R51](rounds/R51_AIRPORT.md), AIRPORT, Act Two's tenth mission, is built to Gavin's own brief, reviewed twice and played by him** ("fantastic, near perfect", 29 Dec 2026). His three points are in and he hasn't played those: the couriers and the marked bags are different each time, the third courier comes only once two are scanned, and Quill has a line about the case (`--bay airport`, or the desk). A passenger with a gun in a suitcase: customs while Quill has their machine blind, three couriers found in a crowd with a radar and a scanner, two led off quietly, and the third chased through the back of the airport to a cargo plane already moving. A weapon seen in public, or anybody harmed, ends it. The case is opened and shut with V. Bots finish it in one life 20 times in 24 (average, Agent), 12 in 24 (good, Secret) and 6 in 12 (near-perfect, Covert), and none misses the plane. **Not seen by Claude:** anything moving: the arrests, the crowd running, the chase, boarding, the ramp shutting. **Not heard:** any of it.
- **[R52](rounds/R52_PLANE.md), PLANE, Act Two's eleventh mission, is done, and Gavin has passed it** ("great yes thats done", 29 Dec 2026) (`--bay plane`, or the desk; `--bay plane.grenade` has AIRPORT's grenade aboard). Quietly through the hold with three junction boxes and a photograph; on Covert a minute in a lavish cabin at the tail with men at both doors; three bays of men who fight from behind the seats; Quill lets the side door go and they go out of it, and so do you from the open aisle; nobody on the flight deck but a voice behind you, and MISSING IN ACTION. AIRPORT now has one grenade in it, which is still in your pocket here if you didn't throw it, and loses the plane if you do. Bots that never take cover finish it in one life 22 times in 24 (average, Agent), 13 in 24 (good, Secret) and 19 in 32 (near-perfect, Covert); a planner crosses the hold unseen on both harder clearances. **Changed in finished missions:** what a dossier lists is what you get, so LAIR and SUMMIT give four grenades and CHAMBERS two knives (D-452). **Not seen by Claude:** anything moving. **Not heard:** any of it, both themes above all.
- **[R53](rounds/R53_RETREAT.md), RETREAT, Act Two's twelfth mission, is built to Gavin's own brief, reviewed twice and played by him** ("pretty solid overall", 29 Dec 2026). His nine points are in and he hasn't played those: speedboats, rooms to fight through before the long room, the mast up a path of its own, a pause before they arrive, and the last scene's lines moved; the round file has a table (`--bay retreat`, or the desk; `--worked wireless,sit,armed,boats,mast,house,staff` begins with nothing left but the long room). A few years ago, as Sparrow: a wireless and a deck chair, a call, a run home with empty hands, then a pistol, one vest and two coconuts through jungle, a ravine, caves and a great waterfall to the Registry's safe house, three of its staff to let go, and a hand to shake. Three helicopters put men on ropes and leave. Secret blows up two boats, Covert a mast as well. Bots that never take cover finish it 21 times in 32 (average, Agent), 20 in 32 (good, Secret) and 30 in 32 (near-perfect, Covert); a "good" one on Covert never does. **Not seen by Claude:** anything moving. **Not heard:** any of it. Defaults he may want to change are listed in the round file.
- **[R54](rounds/R54_ESCAPE.md), ESCAPE, Act Two's thirteenth mission, is done, and Gavin has passed it** ("generally amazing, lines and tone and action were on point"; "it all works well", 30 Dec 2026) (`--bay escape`, or the desk). A cell where nothing happens, a box under the door, Sparrow in your ear, every cell open at once, the castle's walls with Sparrow's rifle clearing them, then down through the keep for the plans, the override and the key, and out on a snowmobile. Secret wrecks the other three machines, Covert fetches your own gear. One vest, before the shed, by his word. Changed after his first play: the whiteouts begin as you step onto the wall and are dark, the snow is thicker, the box is easier to find, the key, gear, plans and register each look like what they are, and the folder's first page is the cell wall. Bots that never take cover finish it in one life 22 times in 24 (average, Agent), 16 in 24 (good, Secret) and 32 in 32 (near-perfect, Covert). **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **[R55](rounds/R55_FORTRESS.md), FORTRESS, Act Two's fourteenth mission, is built to Gavin's own brief, reviewed twice and played by him twice** ("generally decent", then "almost perfect, two fixes", 30 Dec 2026). The two fixes, tanks that didn't move in the screen's scenes and the speedboat's skewed bow (RETREAT's too), are in; the round file has tables (`--bay fortress`, or the desk; `--worked generators.switch,clear,fortress.villa_drawing,music.moulding` has the way down open). Up the walled terraces of a private island at night past hidden drone guns, the power cut, an assault team through the front doors, a hidden lift found on a drawing, a white laboratory of tanks that must not be hit, and back to the boat with the guns on our side. Secret takes a sealed sample, Covert frees the prisoners. Two vests, no checkpoint. **One point isn't confirmed:** walls that flickered under emergency light were never reproduced; two likely causes were mended. Bots that never take cover finish it in one life 20 times in 24 (average, Agent), 13 in 24 (good, Secret) and 20 in 24 (near-perfect, Covert). **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **[R56](rounds/R56_SURFACE.md), SURFACE, Act Two's fifteenth mission, is done, and Gavin has passed it** ("holy crap that was amazing, yep its all good, all things check out", 30 Dec 2026) (`--bay surface`, or the desk; `--worked relay.one,relay.two` has the silos open). Down a rope from a helicopter into a fight on open ice; three outposts in any order with a relay in each; more men, machines and a helicopter each time you come out; the last helicopter goes through the ice, and the bunker's doors open. Secret adds a second boss, a photograph and a last stand; Covert a third boss and a fuel dump. Two vests, no checkpoint. Bots that never take cover finish it in one life 18 times in 24 (average, Agent), 9 in 24 (good, Secret) and 20 in 24 (near-perfect, Covert). It is over the triangle budgets, inside the time (D-540). **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **[R57](rounds/R57_HAVEN.md), HAVEN, Act Two's sixteenth and last mission, is built to Gavin's own brief, reviewed twice and played by him** ("otherwise, perfect, a nice tense final mission and haven itself looks great", 30 Dec 2026). His five points are in and he hasn't played those: a flat five-minute count with a word from Hask at 1:30 left, Sparrow swinging and aiming before each shot, the second vest at the bottom, and a door to the front of the plane that Sparrow goes through before asking Quill how to start it (`--bay haven`, or the desk; the round file has the arguments that begin at Stroud's scene or at the climb). Down a white atrium against a count, a dose of Quill's compound into each of three missiles; taken at the bottom, where Sparrow turns; three blast doors held while Sparrow opens them; Stroud; then up the same atrium, dark and burning, against a second count, and out on the ramp of a plane. No checkpoint. Harder clearances only make it harder; Sparrow can be lost only on Covert. Bots that never take cover finish it in one life 20 times in 20 (average, Agent), 13 in 20 (good, Secret) and 12 in 20 (near-perfect, Covert). **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **[R49](rounds/R49_MANSION.md), MANSION, Act Two's eighth mission, is done, and Gavin has passed it** (reworked to his points three times; "the fixes worked well", 29 Dec 2026) (`--bay mansion`, or the desk). Snipers from a rise, dogs that scout ahead and run you down in the gardens unless they get a biscuit each, in at the attic, two cards by sleepers' beds and three barred gates through a furnished manor, the bookcase, and the long table, where Stroud breaks in on the radio. The round file has a table of each point and what was done. **Not seen by Claude:** anything moving. **Not heard:** any of it.
- **[R47](rounds/R47_TRIAL.md), TRIAL, Act Two's sixth mission: built unattended to Gavin's own brief, reviewed twice, and passed by him** ("friggin hilarious, loved it") (`--bay trial`, or the desk; `--bay trial --worked range,beams,parlour,last` begins at the rescue). Three of Quill's tests, each begun again until it is passed (one mistake ends it on Covert Agent), then a timed rescue back through them, ended with Quill's own guns from behind his one-way mirror. Bots do the rescue 12, 11 and 11 times in 12. **Not seen by Claude:** anything moving. **Not heard:** the theme, the voices.
- **[R46](rounds/R46_SUBWAY.md), SUBWAY, Act Two's fifth mission, is done: reviewed twice, and passed by Gavin** ("feels about right", 28 Dec 2026) (`--bay subway`, or the desk). Three stations between two running lines, men on ropes from the vents, a live rail, and 45 seconds at Quill's door. A bot that never hides gets through 11 of 16 (average, Agent), 10 of 16 (good, Secret) and 4 of 12 (near-perfect, Covert). **Not seen by Claude:** most of the fight at the door, and the door shutting behind you. His one fault, Quill's six lines at the door being silent, is fixed and **he hasn't heard the fix yet**. What was left is in the backlog. R45's review of the first four together is still to do (D-350).
- **[R38](rounds/R38_RELEASE.md) is done:** the public release. README, licences, installer, icon, issue templates. Version 1.0.0.
- **The repository takes no pull requests;** ideas and bugs come in as issues (`CONTRIBUTING.md`).
- **Act Two:** sixteen more missions and a bonus, planned on 27 Dec 2026. Its armoury and all sixteen missions are built. **Next:** the ending and the second credits, whose questions are settled ([R59](rounds/R59_EPILOGUE.md)), and the bonus, RESCUE, ESCAPE as Sparrow (D-520), with a draft brief in [R58](rounds/R58_RESCUE.md) and ten questions for Gavin in it. [`ACT2.md`](ACT2.md) is the brief, [`ACT2_STORY.md`](ACT2_STORY.md) the plot; R40 to R45 are written and in the table in [`KICKOFF.md`](KICKOFF.md). In a released copy nothing has changed for it but one picture: steam now hides men as well as walls (D-250).
- **State:** 0 warnings, 5,273 tests pass and one measurement is skipped by design (about 5 minutes in Release, in three parts at once, `-c Release`; far longer in Debug). Work is committed on `develop`; Claude never pushes.

## The missions

One word each in code (D-134), which is also the bay: `--bay barracks`.

| # | Mission | Round file | # | Mission | Round file |
|---|---|---|---|---|---|
| 1 | BARRACKS | [R13](rounds/R13_BARRACKS.md) | 9 | PRISON | [R25](rounds/R25_PRISON.md) |
| 2 | TRAIN | [R16](rounds/R16_TRAIN.md) | 10 | WORKSHOP | [R32](rounds/R32_WORKSHOP.md), [R34](rounds/R34_WORKSHOP.md) |
| 3 | VIENNA | [R17](rounds/R17_VIENNA.md) | 11 | SUMMIT | [R26](rounds/R26_SUMMIT.md) |
| 4 | SAFEHOUSE | [R18](rounds/R18_SAFEHOUSE.md) | 12 | TOWER | [R27](rounds/R27_TOWER.md) |
| 5 | EMBASSY | [R19](rounds/R19_EMBASSY.md) | 13 | FREIGHTER | [R33](rounds/R33_FREIGHTER.md), [R34](rounds/R34_FREIGHTER.md) |
| 6 | ARCHIVE | [R21](rounds/R21_ARCHIVE.md) | 14 | CAVES | [R28](rounds/R28_CAVES.md) |
| 7 | SHIPYARD | [R23](rounds/R23_SHIPYARD.md) | 15 | LAIR | [R30](rounds/R30_LAIR.md), [R34](rounds/R34_LAIR.md), [R36](rounds/R36_LAIR.md) |
| 8 | JUNGLE | [R24](rounds/R24_JUNGLE.md) | 16 | COUNTDOWN | [R31](rounds/R31_COUNTDOWN.md), [R34](rounds/R34_COUNTDOWN.md), [R36](rounds/R36_COUNTDOWN.md) |

PLATFORM, the bonus, is [R15](rounds/R15_PLATFORM.md): sealed until the last case is closed (D-199). SHIPYARD to CAVES were also reviewed in `rounds/R29_<LEVEL>.md`. Each file lists what is still short, and Gavin's feedback with what was done.

## Loose threads

- **Words Claude wrote** for missions 10 to 16 (radio lines, notes, briefings) are listed in each round file. Gavin has played them, but hasn't gone through the lists.
- **Never tried, as far as is known:** a gamepad; the bench on a laptop; the designer by hand (R11's play-test sheet).
- **The engine's formal sign-off** (R10's sheet) was overtaken by the game being finished on it.
- **About one smoke run in ten** once hung with no error; unexplained (`BACKLOG.md`).
- Old worktrees and branches (`fix-*`, `pt-*`, `r18-*` to `r36-*`, `review-*`) are local only and merged or finished with; Gavin to say when they can go.

## Rules worth knowing before changing anything

- **What can't be drawn can't be seen.** A line of sight that leaves the rooms is "not seen" for guards, cameras and reach (`Level.HasLineOfSight`).
- **A case's id doesn't follow its number** (D-185), so save files survive renumbering.
- **The story's two choices are saved** (`StoryChoices`, D-186) and COUNTDOWN and the ending read them.
- **Nobody talks over anybody:** Varrick waits for the air to be clear (`GameSim.AirSeconds`, D-210). Radio static and his loudspeakers are added as clips load (`Game/Audio/VoiceEffects.cs`), so the clips themselves are clean.
- **Whenever the sim is replaced, go through `GameHost.UseSim`**, which resets the presenter, HUD and sound.
- A negative `SynthVoice.Sweep` would silence a whole sound; a test forbids them.
- Rules any level can use: parties who come for the player (`MissionDef.Parties`, `PartyDef.NeedsNotice`), men through the windows (`MissionDef.Breaches`), hostages who wait for the way out (`SafeAfter`), a loudspeaker (`TannoyDef`), `LevelDef.Blizzard` and `.Tide`, the player's torch (`MissionDef.Torch`), steel-cased readers (`DeviceDef.Armoured`), allies who close in at the end (`FinaleDef.AlliesClose`), `SensesDef.NoticeTimeScale`, a story subtitle (`SpokenLine.Story`), a moved prop (`LevelState.PropShift`).

## Making a release

`publish.bat`, or `build\publish.ps1` (`-SkipTests` for a trial). It writes `artifacts\release\SilverSight-Setup-<version>.exe` and its `.sha256`. The version is in `Directory.Build.props`. The installer is `installer\SilverSight.iss`; the icon and its artwork are drawn by `tools\icon\make-icon.ps1`. **A copy run from inside the repository reads the repository's `assets`**, so test a published build from somewhere else.

## Repainting a texture

Copy the PNG from `assets/textures/generated` to `assets/textures/custom` with the same name, paint it (32 or 64 pixels, few colours, fully transparent pixels are holes), and run. `.\dev.ps1 textures` redraws only `generated` and the contact sheet; it never touches `custom`.

## Tune by feel

Guards: `Sim/Actors/GuardTuning.cs`, and `.Group.cs` for how they act together (`NextTeamSeconds` changes difficulty most). Head-shot staggers: `Core/Difficulty.cs`. Hostages and civilians: top of `Sim/Actors/People.cs`. Safe, planting, blasts and beams: tops of `Sim/Gear/Devices.Screens.cs`, `.Plant.cs`, `.Lasers.cs` and `Sim/GameSim.Blast.cs`. Movement: `Sim/Player/PlayerTuning.cs`. Look: `Game/Input/LookTuning.cs`. Field of view: `AimTuning.HipFieldOfViewDegrees`. Bodies: `Sim/Bodies/Skeleton.cs`, `Game/Rendering/PartShapes.cs`. Distant texture sharpness: `MipBias` in `World.fx`. Radio and loudspeaker: top of `Game/Audio/VoiceEffects.cs`.

## Known issues

- Guards walk round props but not round people; they see through each other; a search is a few random rooms, though no two men take the same one. Men who hold stand where the shot found them, in the open or not.
- A stray round on a card reader or key lock jams its door for good, unless the reader is steel-cased.
- Guards' bullets stop at glass and wooden doors; yours go through (D-112). Rails don't stop bullets.
- Recoil is drawn but doesn't move your aim (D-76). Every gunshot has the same tail whatever room it is fired in.
- Moving lights cast no shadows inside the rooms they reach.
- Civilians only cower.
- More, by round, in the backlog.

## Code map

```
src/SilverSight/          Program (crash log, --dump-sounds, --dump-levels), LaunchOptions,
                          GameHost (loop) + .Bay (start, restart) + .Pause + .Debug (keys, smoke, bench)
                          + .Flow (the front end in the window) + .Credits + .Edit, .Edit.Files (the designer)
                          Design/DesignerUi (panels) + .Menu, .Plan, .Properties, .Mission
src/SilverSight.Engine/   Ui/ImGuiLayer; Input/InputDevices; Rendering/RetroTarget, HudCanvas, MeshBuilder, WorldEffect,
                          CodeTexture, PixelFont; Audio/Synth, SfxPreset, SoundPlayer, WavFile; Content/Shaders/World.fx
src/SilverSight.Game/     Bays (each bay: who, where, with what); Input/InputBindings, CommandReader
                          Rendering/GamePresenter, LevelView, FigureView, GearView, WeaponView, EffectsView, SkyView
                          Hud/HudState, HudRenderer, PauseMenu, WristComputer (+ MissionReport)
                          Audio/Sounds, SoundDirector, Voices, VoiceEffects, Music (a theme per level); Art/TextureSet, GunModels
                          Screens/ScreenFlow, Paper, PersonnelFile, Cases, CreditsReel; Design/EditorState, PlanView, LevelFiles
src/SilverSight.Sim/      GameSim (the step) + .Use, .Noise, .Fight, .Blast, .Weapons, .Thrown, .Tannoy
                          Missions/Mission (+ .Judge), CaseLadder; World/LevelDef, MissionDef, Level, LevelBuilder, PortalView, Routes
                          Player/, Weapons/, Bodies/; Actors/Guards (+ senses, alert, alarm, fight), Figures, People
                          Gear/Devices; Levels/ (one builder per level); Design/LevelEdit, LevelDocument, LevelCheck
tools/                    SilverSight.TextureGen (the texture painter), icon, voicegen
assets/                   textures/generated and custom (custom wins), voices, photos, levels
tests/SilverSight.Tests/  One file per class or topic; Support/ has the bots that play levels
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise. A character and a gun face their own −Z.

How a frame flows: `GameHost` steps `GameSim`; then `GamePresenter`, `HudDirector` and `SoundDirector` each read the sim's events and what has been said; then the host empties those lists.

How a sim step flows: blasts and fuses; a terminal or safe if one has the controls; aim, lean, player; guns; thrown things; devices, then plain Use; footstep noise; guards (light on the player, then each guard: reaction, senses, decisions, movement); guards' shots; the player moved out of anyone standing; guns picked up; figures posed; doors.

## Launch arguments

After `dotnet run --project src/SilverSight --`, or `.\dev.ps1 run --`. With none, the game opens on the front end.

- `--bay <name>`: a mission by its word, or a test bay: `all`, `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices`, `armoury`.
- `--difficulty agent|secret|covert`. `--night`. `--freeze-guards`. `--guards n`. `--clips a,b,c --clip-at 0.5`.
- `--at x,y,z,yaw,pitch` (stand the player there), `--view x,y,z,yaw,pitch` (a free camera), `--worked id,id` (devices already done), `--time seconds`.
- `--weapon n`. `--hold fire,aim`. `--tap fire@1.5` (pressed once, that far into `--time`). `--auto-aim 0..1`, `--auto-aim-always`.
- `--hud-demo [terminal|safe|inventory|wrist|results]`. `--paused`. `--options`. `--wrist objectives|briefing|kit|status|menu`. `--debug` (development tools on the pause menu). `--map`. `--doors-open`. `--break id,id`. `--flash`. `--4x3`.
- `--smoke [file.png]`: 30 frames, save the picture and `<file>_window.png`, exit.
- `--bench [file.txt]`, `--bench-seconds n`. `--dump-sounds [folder]`. `--dump-riffs [folder]`. `--dump-levels [folder]`. `--make-voices <piper.exe>`.
- `--no-intro` starts at the title. `--screen credits|spy|title|files|clearance|cases|dossier|death|report|ending.credits|ending.skip`. `--ending ellery,corvane,evidence` or `--ending none` plays the ending.
- `--edit [name]`: the designer. `--level name`: play a designed level. For stills of the designer: `--pointer x1,y1,x2,y2`, `--tool name`, `--edit-play [back]`.

## Debug keys

F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 overlay · F8 free camera · F9 room, portal and guard lines · F10 break the nearest lamp · F11 flash · F12 screenshot · N day or night. The player's controls are in the README.

## Tooling

- `.\dev.ps1 check` before every commit, then open `artifacts/smoke.png`. `textures` after changing a painter, `levels` after changing the rig or the example's recipe.
- `git` isn't on PATH: use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`).
- Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.
