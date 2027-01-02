# SilverSight: Handover

*Rewritten 31 Dec 2026 for version 2.0.0, and brought up to date 1 Jan 2027 for Act Three. This page is where things stand now. History is in `ai/rounds/`; older versions of this page are in git.*

## Now

- **The game is complete, both acts:** thirty-two missions, two bonus ones (PLATFORM and RESCUE), three difficulties, two endings and two sets of credits. Gavin has played and passed all of it.
- **Version 2.0.0 is released,** Gavin says (1 Jan 2027; [R61](rounds/R61_RELEASE.md)). The references on this machine don't show it: no `v2.0.0` tag, and `origin/main` still at 1.0.0, which may only mean nothing has been fetched. Act Three's code is on `develop` from here, so if 2.0.0 is ever built again, build it from `e6da446`.
- **Act Three has begun.** [R62](rounds/R62_ARMOURY_THREE.md) built its armoury and [R63](rounds/R63_STEALTH_THREE.md) its stealth, favours, drone tank and grapples, and [R64](rounds/R64_SWIMMING.md) its swimming, all in `--bay proving`. None of it is in a mission. The only change to Acts One and Two is that bodies can be carried and hidden. Gavin has played the bay once: swimming, darts, harpoon, Thresher, pulse disc, grapples and the tank are passed, and everything else said was done the same day (Feedback in R62 and R63, D-676 to D-681). Gavin has tried those changes: "this all works well".
- **Act Three's dossier is built** ([R65](rounds/R65_ACT_THREE_DESK.md)): a third tab once HAVEN is closed, with CARRIER the first of its missions that can be played. It shows in a development build, or with `--act-three`, and never in a released copy (`Cases.ActThreeReady`). 
- **[R66](rounds/R66_CARRIER.md), CARRIER, is built** and plays from the boat to the air at every clearance (`--bay carrier`). Gavin has played it once (1 Jan 2027, "generally decent"), and everything said is acted on under Feedback in the round file: a livelier crew's quarters, nobody facing a door at the start, no stutter when lights go, Eagle coming in by a door, a third helicopter and nearer, larger lots on the deck, and every room dressed again. The second play was "pretty perfect", with four small points, all done: five darts to begin with and three in a pack, plain plates in round piles, and the ship's own signs.
- **[R67](rounds/R67_FACTORY.md), FACTORY, is built and reviewed** (2 Jan 2027), unattended, to Gavin's brief and answers, and plays from the crate to the take-off at every clearance (`--bay factory`; `--bay belts` tries its conveyors alone). Gavin has played it ("BRILLIANT"), and the three points said are done: the belt is now the one way into the assembly hall.
- **[R69](rounds/R69_COMMAND.md), COMMAND, is built and reviewed** (2 Jan 2027), unattended, to Gavin's brief and answers, and plays from the vents to the front door at every clearance (`--bay command`). **Gavin played it the same day: "FAN.TAS.TIC!"** The points that came with it, and a crate in FACTORY, are done. FACTORY's hour from Eagle's side: what the two say to each other is word for word the same in both, and a test holds them to it. Next is Act Three's fourth mission, [HOTEL (R70)](rounds/R70_HOTEL.md): **the twins' fights are built and wait for Gavin to try** (`--bay twins`; `--bay yang` for the second alone). Nothing else of the mission is begun. Once he has tried them, the rest is built unattended, from P2.
- **Three later fights are written down** in [`ACT3.md`](ACT3.md), from Gavin's notes of 2 Jan 2027: Kurayami in TEMPLE, BlitzKrieg in CANYON, and Vyuga in CASINO and BREAKOUT. Vyuga was Ice Queen until that day (D-765). Kurayami may become Karasu or Kurotaka: Gavin has still to say.
- **[R68](rounds/R68_ACHIEVEMENTS.md), achievements, is built** (2 Jan 2027), unattended, and waits for Gavin to play with it: 136 from Gavin's list, each with a picture, a slip when one is earned, and a folder on each act's desk (`--screen feats`; `--toast any.hats` for the slip alone). Every new mission wants its own: see [`ENGINE.md`](ENGINE.md) §10.
- **The licence changed** to PolyForm Noncommercial 1.0.0 (D-610). Version 1.0.0, and whatever was pushed before, stays MIT.
- **Act Two shows in every copy** (`Cases.ActTwoReady`), once COUNTDOWN is closed.
- **What was put off** is in [`BACKLOG.md`](BACKLOG.md), all of it on purpose (D-617). 
- **Act Three's plan** is [`ACT3.md`](ACT3.md), from Gavin's briefs of 31 Dec 2026 and 1 Jan 2027 and the answers to both.
- **The names were swept** for 2.0.0: no copied words, tunes, people or places were found, and Gavin has settled what was worth a choice (D-619).
- **State:** 0 warnings, 6,559 tests pass with the twins built, and one measurement is skipped by design. `.\dev.ps1 test` takes about 7 minutes: three parts at once, in Release, from a copy, so building can go on meanwhile. Work is committed on `develop`; Claude never pushes.
- **The repository takes no pull requests;** ideas and bugs come in as issues (`CONTRIBUTING.md`).

## Not seen or heard by Claude

Claude sees stills and hears nothing. So nobody but Gavin has judged anything that moves, any music, or any voice. Since his last play, and so unseen by him:

- the dark band behind subtitles, thunder under a roof, and the skipping of Stroud's scene in HAVEN (R61);
- 25 voice clips made again or new (R61): the guards' "Down!", "Man down!", "Easy. Don't shoot.", three reworded shouts, Corvane at the table, the newsreader's World Council, Sparrow's "Cover me.";
- the black bars that lift in the story folder (D-609);
- the evidence in SAFEHOUSE, EMBASSY and ARCHIVE (D-629);
- dropped guns and quest items as themselves (D-630, D-631);
- Gavin's five small ones of 31 Dec: FREIGHTER's pair out of the house, COUNTDOWN's fuel, Hask's new line and the pause before it, HAVEN's missile trails and whether the two stutters are gone, and HAVEN coming apart by degrees (D-632 to D-635);
- Stroud cut off in the middle of a line and Sparrow's remark on it, a new clip (D-639), and bullet holes that move with what they are in (D-640, D-643: proven by tests, not seen in the game by Claude; HAVEN's plane leaving with its holes above all);
- what flies off when a round lands, and the splash and sound of one going into water (D-644): stills only, and the numbers are first guesses;
- the small touches of 1 Jan 2027 (D-645, D-646): the guards' new lines and last words, four more death cries, the armour's zip, the heartbeat, the last rounds' tick, and empty cases;
- everything in `--bay proving` (R62). Claude has seen stills of the six weapons in the hand, the block, each stroke of the sword, the star's toss, a darted man swaying, the six looks, the helmets and a swordsman with his blade up. Not seen: any of it moving, stars and harpoons in flight or lying, the pulse's ring. Not heard: any of its sounds;
- R63's half of the same bay: stills seen of the yard, the tank, both tools, the favour wheel, a body carried and put down, and the grapple. Not seen: the wheel with one picked out, a body put in a locker, the tank moving or firing, any favour arriving but the lights, a guard going to look at an open door. Not heard: the partners' tunes, the tank, the spoofer, the grapple. And bodies carried in the older missions, whose lockers were counted but not tried one by one;
- R64's water, in the same bay: stills seen from above, from below, in the passage and in the pocket. Not seen: any of it moving, the leap out, a harpoon fired under water, the bar gone red. Not heard: the splash, the gasp, the hush below;
- CARRIER (R66): stills seen of every room, the deck, the tower and the hangar. Not seen: Eagle in the jet's other seat, the hangar with its doors run back, the helicopters coming in (the third is new since Gavin's play), Eagle walking in, anybody moving. Not heard: Eagle's voice, its music, the three new loudspeaker lines on the deck, anything;
- FACTORY (R67): stills seen of every room, the apron, the ropes, the crash and the strip. Not seen: anything moving, which is the crate's ride, the belts, workers running and the take-off. Not heard: its theme, its 73 new clips, any of its sounds;
- COMMAND (R69): stills seen of every room, the squads leaving, the favour's bar and the mainframe's. Not seen: anything moving, the drop out of the vent above all, or a helmet going. Not heard: its theme, its 40 new clips, the lecture through a grille and its being cut off;
- the twins (R70), in `--bay twins`: stills seen of the ballroom lit, dark and through goggles, and of every pose. Not seen: any of it moving, above all the somersault down, a cartwheel out of a round's way, and the lights coming on for Yang's charge. Not heard: both themes, their 34 clips, the five new sounds;
- achievements (R68): stills seen of the slip in two missions, the folder and its pages, at both widths. Not seen: the slip sliding in, or one earned by really playing. Not heard: its stamp;
- the jet, in `--bay jet` (R66), polished since Gavin flew it: stills seen of it from outside and from the seat, at each stage. Not seen: any of it moving, the canopy shutting, the shake. Not heard: any of its sounds;
- Act Three's dossier (R65): stills seen of every kind of page, at both widths. Not seen: the ring beating on the map, pages turning on the new backgrounds, and a card with three acts closed on it.

## The missions

One word each in code (D-134), which is also the bay: `--bay barracks`.

| # | Act One | Round file | # | Act Two | Round file |
|---|---|---|---|---|---|
| 1 | BARRACKS | [R13](rounds/R13_BARRACKS.md) | 1 | SIEGE | [R41](rounds/R41_SIEGE.md) |
| 2 | TRAIN | [R16](rounds/R16_TRAIN.md) | 2 | STREETS | [R42](rounds/R42_STREETS.md) |
| 3 | VIENNA | [R17](rounds/R17_VIENNA.md) | 3 | RAID | [R43](rounds/R43_RAID.md) |
| 4 | SAFEHOUSE | [R18](rounds/R18_SAFEHOUSE.md) | 4 | CHAMBERS | [R44](rounds/R44_CHAMBERS.md) |
| 5 | EMBASSY | [R19](rounds/R19_EMBASSY.md) | 5 | SUBWAY | [R46](rounds/R46_SUBWAY.md) |
| 6 | ARCHIVE | [R21](rounds/R21_ARCHIVE.md) | 6 | TRIAL | [R47](rounds/R47_TRIAL.md) |
| 7 | SHIPYARD | [R23](rounds/R23_SHIPYARD.md) | 7 | QUARRY | [R48](rounds/R48_QUARRY.md) |
| 8 | JUNGLE | [R24](rounds/R24_JUNGLE.md) | 8 | MANSION | [R49](rounds/R49_MANSION.md) |
| 9 | PRISON | [R25](rounds/R25_PRISON.md) | 9 | UNDERWORKS | [R50](rounds/R50_UNDERWORKS.md) |
| 10 | WORKSHOP | [R32](rounds/R32_WORKSHOP.md), [R34](rounds/R34_WORKSHOP.md) | 10 | AIRPORT | [R51](rounds/R51_AIRPORT.md) |
| 11 | SUMMIT | [R26](rounds/R26_SUMMIT.md) | 11 | PLANE | [R52](rounds/R52_PLANE.md) |
| 12 | TOWER | [R27](rounds/R27_TOWER.md) | 12 | RETREAT | [R53](rounds/R53_RETREAT.md) |
| 13 | FREIGHTER | [R33](rounds/R33_FREIGHTER.md), [R34](rounds/R34_FREIGHTER.md) | 13 | ESCAPE | [R54](rounds/R54_ESCAPE.md) |
| 14 | CAVES | [R28](rounds/R28_CAVES.md) | 14 | FORTRESS | [R55](rounds/R55_FORTRESS.md) |
| 15 | LAIR | [R30](rounds/R30_LAIR.md), [R34](rounds/R34_LAIR.md), [R36](rounds/R36_LAIR.md) | 15 | SURFACE | [R56](rounds/R56_SURFACE.md) |
| 16 | COUNTDOWN | [R31](rounds/R31_COUNTDOWN.md), [R34](rounds/R34_COUNTDOWN.md), [R36](rounds/R36_COUNTDOWN.md) | 16 | HAVEN | [R57](rounds/R57_HAVEN.md) |

PLATFORM, Act One's bonus, is [R15](rounds/R15_PLATFORM.md): sealed until the last case is closed (D-199). RESCUE, Act Two's, is [R58](rounds/R58_RESCUE.md), sealed until HAVEN is. Act Two's desk is [R45](rounds/R45_ACT_TWO_DESK.md), its armoury [R40](rounds/R40_ARMOURY_TWO.md) (`--bay armoury`), its ending and credits [R59](rounds/R59_EPILOGUE.md). SHIPYARD to CAVES were also reviewed in `rounds/R29_<LEVEL>.md`. Each file lists how bots fare, what is still short, the arguments that begin part way, and Gavin's feedback with what was done.

## Loose threads

- **Never tried, as far as is known:** a gamepad; the game or the bench on a laptop. The README says both.
- **Smoke runs that hung,** about one in ten in the first days, with no error: 41 starts in a row of six kinds came up clean in R61, so it is closed as not reproduced. If it comes back, look at which thread is waiting before stopping it.
## Rules worth knowing before changing anything

- **What can't be drawn can't be seen.** A line of sight that leaves the rooms is "not seen" for guards, cameras and reach (`Level.HasLineOfSight`).
- **A case's id doesn't follow its number** (D-185), so save files survive renumbering.
- **The story's two choices are saved** (`StoryChoices`, D-186) and COUNTDOWN and the ending read them.
- **Every card reader or lock with a door is steel** (`DeviceDef.Armoured`) or opened by shooting it; a test holds every campaign level to it (D-612).
- **Nobody talks over anybody:** Varrick waits for the air to be clear (`GameSim.AirSeconds`, D-210). Radio static and his loudspeakers are added as clips load (`Game/Audio/VoiceEffects.cs`), so the clips themselves are clean.
- **Change a spoken line and its clip must be made again:** delete the old one and run `--make-voices` (`tools/voicegen/README.md`). A clip far too long for its words fails a test.
- **Whenever the sim is replaced, go through `GameHost.UseSim`**, which resets the presenter, HUD and sound.
- A negative `SynthVoice.Sweep` would silence a whole sound; a test forbids them.
- Rules any level can use: parties who come for the player (`MissionDef.Parties`, `PartyDef.NeedsNotice`), men through the windows (`MissionDef.Breaches`), hostages who wait for the way out (`SafeAfter`), a loudspeaker (`TannoyDef`), `LevelDef.Blizzard` and `.Tide`, the player's torch (`MissionDef.Torch`), allies who close in at the end (`FinaleDef.AlliesClose`), a scene at gunpoint (`CaptureDef`), a partner (`PartnerDef`), clocks (`ClockDef`), `SensesDef.NoticeTimeScale`, a story subtitle (`SpokenLine.Story`), a moved prop (`LevelState.PropShift`).

## Making a release

`publish.bat`, or `build\publish.ps1` (`-SkipTests` if the suite has just been run). It empties `artifacts\release`, then writes `SilverSight-Setup-<version>.exe` and its `.sha256` there. The version is in `Directory.Build.props`. The installer is `installer\SilverSight.iss`; the icon and its artwork are drawn by `tools\icon\make-icon.ps1`. **A copy run from inside the repository reads the repository's `assets`**, so test a published build from somewhere else.

## Repainting a texture

Copy the PNG from `assets/textures/generated` to `assets/textures/custom` with the same name, paint it (32 or 64 pixels, few colours, fully transparent pixels are holes), and run. `.\dev.ps1 textures` redraws only `generated` and the contact sheet; it never touches `custom`.

## Tune by feel

Guards: `Sim/Actors/GuardTuning.cs`, and `.Group.cs` for how they act together (`NextTeamSeconds` changes difficulty most). Head-shot staggers: `Core/Difficulty.cs`. Hostages and civilians: top of `Sim/Actors/People.cs`. Safe, planting, blasts and beams: tops of `Sim/Gear/Devices.Screens.cs`, `.Plant.cs`, `.Lasers.cs` and `Sim/GameSim.Blast.cs`. Movement: `Sim/Player/PlayerTuning.cs`. Look: `Game/Input/LookTuning.cs`. Field of view: `AimTuning.HipFieldOfViewDegrees`. Bodies: `Sim/Bodies/Skeleton.cs`, `Game/Rendering/PartShapes.cs`. Distant texture sharpness: `MipBias` in `World.fx`. Radio and loudspeaker: top of `Game/Audio/VoiceEffects.cs`. Thunder indoors: `SoundDirector.Storm.cs`. The band behind subtitles: `HudRenderer.SubtitleBandInk`.

## Known issues

- Guards walk round props but not round people; they see through each other; a search is a few random rooms, though no two men take the same one. Men who hold stand where the shot found them, in the open or not.
- Guards' bullets stop at glass and wooden doors; yours go through (D-112). Rails don't stop bullets.
- Recoil is drawn but doesn't move your aim (D-76). Every gunshot has the same tail whatever room it is fired in.
- Moving lights cast no shadows inside the rooms they reach.
- Civilians only cower.
- More in the backlog.

## Code map

```
src/SilverSight/          Program (crash log, --dump-sounds, --dump-levels), VoiceMaker, LaunchOptions,
                          GameHost (loop) + .Bay (start, restart) + .Pause + .Debug (keys, smoke, bench)
                          + .Flow (the front end in the window) + .Credits
src/SilverSight.Engine/   Input/InputDevices; Rendering/RetroTarget, HudCanvas, MeshBuilder, WorldEffect,
                          CodeTexture, PixelFont; Audio/Synth, SfxPreset, SoundPlayer, WavFile; Content/Shaders/World.fx
src/SilverSight.Game/     Bays (each bay: who, where, with what); Input/InputBindings, CommandReader
                          Rendering/GamePresenter, LevelView, FigureView, GearView, WeaponView, EffectsView, SkyView
                          Hud/HudState, HudRenderer, PauseMenu, WristComputer (+ MissionReport)
                          Audio/Sounds, SoundDirector, Voices, VoiceEffects, Music (a theme per level); Art/TextureSet, GunModels
                          Screens/ScreenFlow, Paper, PersonnelFile, Cases, CreditsReel; Design/LevelFiles (a player's own levels)
src/SilverSight.Sim/      GameSim (the step) + .Use, .Noise, .Fight, .Blast, .Weapons, .Thrown, .Tannoy, .Capture, .Scenes, .Partner
                          Missions/Mission (+ .Judge), CaseLadder; World/LevelDef, MissionDef, Level, LevelBuilder, PortalView, Routes
                          Player/, Weapons/, Bodies/; Actors/Guards (+ senses, alert, alarm, fight), Figures, People
                          Gear/Devices; Levels/ (one builder per level); Design/LevelCheck (what the tests hold a level to)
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

- `--bay <name>`: a mission by its word, or a test bay: `all`, `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices`, `armoury`, `proving` (Act Three), `jet` (CARRIER's take-off), `pickups` (every gun and quest item in rows; `--drop` lays the guns down as if dropped).
- `--difficulty agent|secret|covert`. `--night`. `--freeze-guards`. `--unhurt`. `--guards n`. `--clips a,b,c --clip-at 0.5`.
- `--at x,y,z,yaw,pitch` (stand the player there), `--view x,y,z,yaw,pitch` (a free camera), `--worked id,id` (devices already done), `--time seconds`.
- `--weapon n`. `--hold fire,aim`. `--tap fire@1.5` (pressed once, that far into `--time`; `fire@1.5x3` three times, 0.7 s apart). `--still` (the smoke picture is of the very end of `--time`, not half a second after). `--auto-aim 0..1`, `--auto-aim-always`.
- `--hud-demo [terminal|safe|inventory|wrist|results]`. `--paused`. `--options`. `--wrist objectives|briefing|kit|status|menu`. `--debug` (development tools on the pause menu). `--map`. `--doors-open`. `--break id,id`. `--flash`. `--4x3`.
- `--smoke [file.png]`: 30 frames, save the picture and `<file>_window.png`, exit. The first has no debug text on it; at three times its size it is what the README's pictures are.
- `--bench [file.txt]`, `--bench-seconds n`. `--dump-sounds [folder]`. `--dump-riffs [folder]`. `--dump-levels [folder]`. `--make-voices <piper.exe>`.
- `--no-intro` starts at the title. `--screen credits|spy|title|files|clearance|cases|dossier|death|report|ending.credits|ending.skip`; a later act's with `act2.` or `act3.` in front; `act3.cases@6` is the desk with six cases closed; `story2@16e` is the story folder's second spread with sixteen missions closed and all the evidence. `--ending ellery,corvane,evidence` or `--ending none` plays the ending.
- `--act-three` shows Act Three's tab in a copy built for release, once HAVEN is closed.
- `--level name`: play a level from `assets/levels/custom/<name>.json`.

## Debug keys

F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 overlay · F8 free camera · F9 room, portal and guard lines · F10 break the nearest lamp · F11 flash · F12 screenshot · N day or night. The player's controls are in the README.

## Tooling

- `.\dev.ps1 check` before every commit, then open `artifacts/smoke.png`. `textures` after changing a painter, `levels` after changing the rig or the example's recipe.
- `git` isn't on PATH: use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`).
- Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors.
