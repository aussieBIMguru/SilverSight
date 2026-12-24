# SilverSight: Handover

*Updated 24 Dec 2026 (late). This page is where things stand now. History is in `ai/rounds/`.*

## Now

- **[R10](rounds/R10_ENGINE_PROOF.md) (engine proof) is built up to its sign-off and waiting for Gavin to play it.** Its play-test sheet is at the foot of the round file: `.\dev.ps1 run -- --bay all`, quiet by night and loud by day, about forty minutes. **The engine is not signed off until he has.**
- **What R10 did:** a review of the whole codebase by four fresh readers (thirty-odd real faults fixed, each with a test; seven oversized files split); `--bay all`, the whole rig from a new roofed boat dock to the helipad with everyone on it; a bot that plays it end to end, loud and quiet; `.\dev.ps1 bench` (the worst frame of the whole rig is under a millisecond on this PC); the rig as a level file held to its builder.
- **[R11](rounds/R11_DESIGNER.md) (level designer) is built and waiting for Gavin to use it.** `.\dev.ps1 edit example` opens a small level that is already made; `.\dev.ps1 edit <name>` starts one. The guide is one page: [`DESIGNER.md`](DESIGNER.md). Its play-test sheet is at the foot of the round file. **Nobody has used it with a hand:** every click's decision has a test and clicks were tried with a pretend pointer in stills, but typing, shortcuts, menus, the wheel, panning and flying have never been tried by anyone.
- **[R14](rounds/R14_FRONT_END.md) (front end) is building: P0 is done and played, and every screen has had a first pass in the paper look (23 Dec). It waits on Gavin's eye before more is drawn.** `.\dev.ps1 run` now opens on the game: credits, the spy, title, files, clearance, cases, dossier, mission, and back by report, casualty form or abandoning. **Every screen is now paper on a desk** (Game/Screens/Paper.cs is the kit, PaperScreens the screens): index-card credits, silver title on the cracked lens, a drawer of personnel cards, clearance passes, folders with bars, seals and stamps, a two-page dossier with the site's plan, redaction bars and a casualty form. **Gavin has played it once and his eleven notes are done** (round file, "Feedback"): the lens stays put, dossier notes from Hask, Marsh and Quill, an arrival card, a failed-mission line, hit sounds with a flash, a jolt and a small knock, a range of cries, music and desk noises, fire and smoke for explosions. A second batch followed the same day (rows 12 to 18): darkness hides you properly, item and hacking sounds, a level theme that tightens when you are hunted, a dossier loop, mission-end wipes. **Guards and the radio now speak real words** (245 clips in `assets/voices`, four guard voices and the radio's, made with Piper and public-domain voice models, D-129; `tools/voicegen/README.md`; acknowledged in `THIRD-PARTY-NOTICES.md`). Then items 1 to 5 of what was left (round file, "Items 1 to 5"): the spy is a jointed silhouette through a surveillance lens, death freezes into a watched frame, the desk moves (page turn, stamp, seal, shredder), the dossier has a signature and a real site photo, and there is a settings sheet. **Gavin has heard the voices ("will do for now") and nothing else new; almost none of the motion has been seen by anyone.** Next from him: maps for Barracks and a new rig, with loadouts and dead drops (D-130). Levels start with health only; the old rig stays as a demo; the designer is shelved. What is short of the spec is listed in the round's log. The level designer is on the file drawer ("Level designer"), so it no longer needs a command. Nobody has pressed a key in any of it. Started on Gavin's word before Barracks and before the sign-off (D-124).
- **[R15](rounds/R15_PLATFORM.md): Halcyon Platform rebuilt to Gavin's own map (23 Dec 2026), waiting for him to play it.** In by speedboat at night, up a leg, over gantries under the rig, in through the lower rooms, up to the hub, back to the boat. It is "Halcyon Platform" on the desk (`--bay platform` from the command line); the first rig is under it as "The Old Rig". Pistols, a knife and one grenade; gadgets on you; cards on guards; armour to find except on Covert; six men who exist only once the alarm rings; the crew are lifted from the helipad and gone. It has its own theme, with a tense version for alarms. **Gavin played it once, as far as the blue door, and his notes are done** (round file, "Feedback"): a bunk across that door and two light posts moved, the rig's underside no longer vanishes from the gantries, a captor only turns on his hostage once you are in the room (D-132), and the theme was rewritten as fast broken-beat drums, overdriven guitar and a growling bass round a motif every tune in the game now shares (D-133; not heard by Claude). **Nobody has played past the blue door and no bot has walked the level:** tests say every room can be reached and each rule holds.
- **[R13](rounds/R13_BARRACKS.md): BARRACKS, mission 1, is built and waiting for Gavin to play it (23 Dec 2026).** Case 1 on the desk, or `--bay barracks`. A wide camp in the snow at night: start in the trees, in through a cut in the wire, steal a uniform from the wash house, cross the camp as one of them, open the commandant's wired safe upstairs in the headquarters while he sleeps next door, out by the gate or the wire. New in the engine for it: disguise, 15 m of sight in the dark outdoors, sleepers, a safe wired to an alarm box, fences you see and shoot through, dead drops, and `Yard`, which writes open ground round buildings (D-136). It has a march version of the theme. **A bot walks it from the trees to the upper floor; nobody has played it, and the march has not been heard.** Its buildings are all square to the axes, which is the main gap from what Gavin asked (round file, "Short of what was asked"). Levels are named by one word in code (D-134).
- **[R16](rounds/R16_TRAIN.md): TRAIN, mission 2, is built and waiting for Gavin to play it (24 Dec 2026).** Case 2 on the desk, or `--bay train`. Fourteen carriages at night that stand still while the land goes by the windows; you wake in your berth in the ninth, fetch the telegram from the guard's van if you want it, drop the rear at the release behind the second day coach, and go forward to the engine or the flat wagon's step. Corridor, roofs and a footboard; a kettle of steam that refills at taps; no more than 5, 3 or 0 passengers killed by you. New in the engine: rooms left behind, steam, passing land, windows, sitting (D-142). Its own theme. **A bot walks back and pulls the release; nobody has played it; nothing in it has been seen moving.** BARRACKS had two batches of notes done the same day (its round file): the uniform works at the player's pace, a bare-handed blow, bodies start a search not an alarm, crates burst, cabins at angles, rising ground, its own slow theme. Every level has its own theme (D-140) and a one-word name on screen (D-134).
- **Five missions and the rig are built; none of the three newest has been played (25 Dec 2026).** On the desk: 1 BARRACKS, 2 TRAIN, 3 VIENNA, 4 SAFEHOUSE, 5 EMBASSY, plus PLATFORM and the old test rig. Each has its own theme and a site photo (`assets/photos/<level>.png`, D-147).
  - **[R17](rounds/R17_VIENNA.md) VIENNA, [R18](rounds/R18_SAFEHOUSE.md) SAFEHOUSE, [R19](rounds/R19_EMBASSY.md) EMBASSY** were built in one night as base levels (D-144): VIENNA in the main tree, the other two by parallel sessions in git worktrees, merged. "Base" means walkable, completable, peopled, tested; balance is a guess.
  - **Every level has been through hostile reviews** by fresh sessions that did not build it (Gavin: "at least 2 or 3 times", asking also whether each place is convincing and whether it is sparse), then stopped at his word to wrap up with essentials only. Reviews and fix rounds merged: VIENNA 3 and 3; TRAIN, BARRACKS, PLATFORM and SAFEHOUSE 2 and 2; EMBASSY 1 and 1 (its second review was stopped unfinished, and BARRACKS' third). Each round file has a table per review (finding, what was done, or why not) and, where the last round was cut to essentials, a **"Known, not done" list with the reviewer's measurements**: read those before play-testing R15 to R19. All fix branches are merged; the worktrees under the session scratchpad can be deleted (`git worktree prune`).
  - **The biggest things known and not done:** VIENNA is not yet "tense stealth" (walking past police is safer than standing still in a hide; being spotted is being shot, with no challenge; the courtyards with the key are a route that meets nobody). SAFEHOUSE's siege is mostly waiting (twelve to thirty seconds of shooting in four minutes). TRAIN's cover is strong in the forward vans. EMBASSY has had one review only. None of the three new levels has been played by a person.
  - **Engine rules added on the way** (all with tests): locked doors latch from the side without the lock (D-146); a guard's crossing point must hold a body (D-150); doors found by height as well as place; scenery under a roof drawn with its room; a staged shot and call-outs (VIENNA); a siege, door bars and trip charges (SAFEHOUSE); a crowd cover where nearness gives nobody away and trespass is warned first (EMBASSY, TRAIN); falling damage with an opt-out; seats the player can take; seated guards.
  - **Open questions the reviews left for Gavin:** PLATFORM: the decoder in the kit makes both cards optional; the main level does not sit over the legs; whether a sealed door should fail the objectives behind it. BARRACKS: after the uniform there is no route choice and the side key is redundant. Each is written up in its round file.
- **Gavin played all six levels ("ok pretty solid") and his notes are done (24 Dec 2026, D-151 to D-156), waiting for him to play again.** Six parallel sessions, one per area, merged. VIENNA has four errands now: the dead drop in the middle courtyard, an agent in a new church who gives a word when you sit beside him, the word given to the contact before the shot, the safe house. SAFEHOUSE has four men inside on the way up and four left below for the way down. TRAIN: seated and sleeping people no longer clip furniture or walls, and on Secret and Covert being made inside the train before the rear is dropped fails an objective. BARRACKS: nothing covers a window, and the HQ hall is off limits in the coat so the side door matters. PLATFORM: a destroyed reader fails what it seals you out of. EMBASSY: guests make small talk, and ivy on the terrace is a fourth way up. **[R20](rounds/R20_BADGES.md):** badges per mission with a SilverSight badge for all in one run, a dossier whose order turns over to more pages, notes that fit. His answers to the open questions are in D-154. **None of it has been played or heard;** each round file's "Feedback" says what was seen in stills.
- **[R21](rounds/R21_ARCHIVE.md): ARCHIVE, mission 6, is built as a base level and waiting for Gavin to play it (24 Dec 2026, D-157).** Case 6, or `--bay archive`. His plan: the five-floor records office in front, the stacks hall underneath, the WARDEN file in a cage with the laser grid inside; in and out by the front door. No gun; the night staff catch you and never fire; on Agent the first catch walks you back to the night desk; Marsh is at her desk and vouches once. New in the engine: the escort rule, a caught count, a breaker that restores itself, a clockwork cricket to draw a guard. **Short of what was asked** (round file): the stacks are terraces not stacked tiers, the walk back is a cut, no torches, no fire escape, the roof has nothing on it, women's lines are text only. **Nobody has played it; the whole-mission bot run is with the guards absent.** `STORY.md` and `LOOKS.md` still say Marsh is only in notes: ask Gavin before changing them.
- **Before starting any round, check ``ai/`` for files another session wrote** (`workflows/ROUND_START.md`, step 0). Gavin runs other sessions to grow the spec. R14's own spec was missed once this way.
- **Mission layouts wait for Gavin.** He finds the rig's layout "a bit weird/awkward" and will give a design for real missions (backlog, "Feedback not yet acted on").
- **[R12](rounds/R12_MISSION_LOOP.md) (mission loop) is built and waiting for Gavin to play it.** `.\dev.ps1 run -- --bay all` is now a mission, "Halcyon Platform": a briefing, objectives that grow with the difficulty, two of the crew held hostage in the mess, a wrist computer on Esc, the helipad as the way out, and a results page. Its play-test sheet is at the foot of the round file. **Nobody has played it:** a bot completes it at every difficulty, which says it can be done and nothing about whether it is good.
- **Three built rounds wait on Gavin's play, in this order: R10, R11, R12;** and R14 waits on his eye for P1. R11 and R12 were built without waiting for R10's sign-off, on his word (D-120: "go forward with the next 2 rounds after that in sequence unattended"). If his play of R10 says the fight or the sneaking isn't fun, that is fixed first and some of R11 and R12 may be redone. R13 is the first real mission: it isn't started until the engine is signed off and he has given a layout.
- **People are no longer all one man** (Gavin, 23 Dec 2026). [`LOOKS.md`](LOOKS.md) plans who appears in each of the twelve missions and what they wear: two bodies, about thirty-five outfits. Built so far: the woman's body, the skirt as a part of the body (hit where it is drawn), and five outfits (crew in overalls and hard hats, white coats, a long evening dress). `--bay deck` has them lined up beside the officer. Three questions for Gavin are at the foot of `LOOKS.md`.
- **What R12's bot measured:** CAMPAIGN's balance rule holds on the rig's mission as it stands (average wins 8 in 12 on Agent, good 8 in 12 on Secret Agent, only a near-perfect quiet player on Covert Agent). Going in loud costs the crew: the alarm starts the captor's count. The table is in the round file.
- **Two things R10's bot found for Gavin to judge:** the difficulties are far apart over a whole level (a regular player clears it loud 12 in 12 on Agent, 6 on Secret Agent, never on Covert Agent) with nothing on the rig to heal or re-armour you; and a stray round can jam a needed lock for good.
- **A rule changed in R10: what can't be drawn can't be seen.** A line of sight that leaves the rooms (over a rail, across open water) is now "not seen" for guards, cameras and reach. If a guard fails to see the player somewhere he plainly should, this is the first place to look (`Level.HasLineOfSight`).
- **R5 to R9 are closed** on Gavin's "ive tested all of these, they are ok for now" (23 Dec 2026; [`rounds/SIGNOFF_R5_R9.md`](rounds/SIGNOFF_R5_R9.md)). None of it is final tuning. D-116 stands (any bullet in the head kills; Covert Agent is easier for it).
- **Not yet tried by Gavin, from R4:** the scope after its fix, the strike by hand, the louder Wren 9, bullet holes on a door (`--bay door`). **No gamepad has ever been plugged in.**
- **Four more missions are built as base levels and the campaign is fourteen (24 Dec 2026).** PRISON (9, [R25](rounds/R25_PRISON.md), was Black Site), SUMMIT (10, [R26](rounds/R26_SUMMIT.md), was Observatory), TOWER (11, [R27](rounds/R27_TOWER.md), new) and CAVES (12, [R28](rounds/R28_CAVES.md), new); Lair is 13 and Countdown 14. All four are linear, run and gun, on Gavin's word that levels were too broad and could be bypassed (`proposals/BLACKSITE_OBSERVATORY_SETTLED.md`, D-165 to D-169). Ellery now gives a company's name at the end of SUMMIT, not the volcano's place. **Nobody has played any of the four.** Each round file lists what is short and the text Claude wrote for Gavin to check.
- **SHIPYARD and JUNGLE have had Gavin's first play and fixes** (round files, Feedback). A negative `SynthVoice.Sweep` silences a whole sound: the synth now ignores one, and a test forbids them.
- **R29, the hostile review of six levels, is done and merged (25 Dec 2026):** one general pass ([R29_REVIEW](rounds/R29_REVIEW.md): running water, a clock for holds, parties that stay out of view) and one review and fix pass each for SHIPYARD, JUNGLE, PRISON, SUMMIT, TOWER and CAVES (`rounds/R29_<LEVEL>.md`). Gavin's bar was that each level "end up feeling/looking like their theme and somewhat decent"; Claude looked at each level's proof stills before merging and sent CAVES back once. JUNGLE is now one road at sunset with the gate blown from outside; SHIPYARD is three gated yards where each pass is on a nest; SUMMIT has three card gates and the dome shut until the dish is blown. VIENNA's stretched windows were a fault in how turned boxes are drawn, fixed for every level. **Nobody has played any of it since.** Each round file lists what is still short, the decisions to log and the changed text for Gavin to check.
- **Rules any level can now use:** parties who come for the player (`MissionDef.Parties`), hostages who wait for the way out (`SafeAfter`), a carried detonator, starting unarmed, a loudspeaker, whiteouts (`LevelDef.Blizzard`), a tide (`LevelDef.Tide`), the player's torch (`MissionDef.Torch`).
- **State:** 0 warnings, 2322 tests pass and one measurement is skipped by design (about 22 s), `.\dev.ps1 check` green. All committed on `develop`, nothing pushed.
- **Tooling:** `git` isn't on PATH; use GitHub Desktop's copy (`%LOCALAPPDATA%\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`). Shaders build through the `dotnet-mgcb` local tool. Don't add `2>&1` to `dotnet` commands in PowerShell 5.1: it turns stderr lines into errors. Warnings are errors in every build now (`Directory.Build.props`); shader warnings fail `dev.ps1 build` and `check`.
- [`KICKOFF.md`](KICKOFF.md) lists every round and how to start it. The story is in [`STORY.md`](STORY.md).

## Rounds

| Round | Milestone | Status |
|---|---|---|
| R1 to R3 Skeleton, rooms, light | M0 to M2 | Played once; fixes done |
| R4 Weapons and HUD | M3 | Closed |
| R5, R6 Guards | M4 | Closed; "ok for now" |
| R7 to R9 Devices, gadgets, arsenal | M5 | Closed; "ok for now" |
| R10 Engine proof | M5 | **Built; waiting for Gavin's sign-off** |
| R11 Level designer | M6 | **Built; waiting for Gavin to use it** |
| [R12 Mission loop](rounds/R12_MISSION_LOOP.md) | M7 | **Built; waiting for Gavin to play it** |
| R13 Mission 1: Barracks | M8 | Not started. Waits for the engine's sign-off, Gavin's word and his layout |
| [R14 Front end](rounds/R14_FRONT_END.md) | M9 | **Built bar the photo zoom and RECALLED; waiting on Gavin's eye. Missions wait on his maps** |

## Working

- **World (sim):** convex rooms joined by portals; doorways are small rooms; rooms stack. Find-room, ray cast, portal flood, light at a point, how far a sound carries through portals and doors. Sight is through portals only.
- **Player (sim):** run, walk, crouch, jump, steps, ramps, ladders; precision aim with a free crosshair and zoom; health and armour; lean.
- **Guns (sim):** seven on one state machine: four guns, the Harrow 12 pump shotgun, a knife (slash, or throw and fetch), grenades (cook, bounce). A shot is a ray; the nearest of wall, prop, door or body part wins. Rounds go through glass and wooden doors, weaker. Each round reports its own flight for its tracer.
- **Figures and guards (sim):** every character's body, pose, hit zones, health, marks, hats. Guards route through rooms and portals; notice by the sight table; hear through portals; find bodies. Post, patrol, habits, chat, curious, investigate, spotted, search, alarm, hands up, fetch a dropped gun. Armed and spotted, they fight: bursts as real rays, three firing at once, kneel, sidestep, roll, advance, the odd grenade. Officer, alarm waves from the barracks, three difficulties.
- **Devices (sim):** locked, one-way and windowed doors; glass; cards, keys, decoder, jammer; readers, locks, cameras, microphones, breaker boxes, spotlights; terminals; a safe cracked by ear; bug, tracker, copier, charge; explosions stopped by walls; fuel drums; generators; laser beams; quest items.
- **Levels:** `LevelDef` records, built in C# (`HalcyonRig`) and written as JSON (`LevelJson`, `assets/levels/halcyon.json`), or made in the designer (`assets/levels/custom/<name>.json`) and played with `--level <name>`.
- **Missions (sim):** objectives as data in the level, judged by the sim each step from its own state; eleven kinds; rules of engagement that can lift on the radio; time, accuracy, kills and knock-outs apart, alarms and hostages counted. How it works: ENGINE §11.
- **People who aren't guards (sim):** hostages held, freed by holding Use, following or making for the way out, safe when there, dropping at gunfire; a captor who turns on his hostage and counts; civilians who cower at a gun. Two bodies, skirts, eight outfits.
- **Wrist computer and results:** Esc opens five pages (objectives, briefing, kit, status, and the old pause menu); a finished mission ends on its results.
- **Front end (R14 P0):** `Game/Screens/ScreenFlow` is every screen outside a mission as rules with no drawing; three save files in `%LOCALAPPDATA%\SilverSight\files` (`FileCabinet`), a damaged one falling back to its backup; the unlock rule in `Sim/Missions/CaseLadder`. Clearance is chosen before the cases; each clearance has its own ladder. The rig is a stand-in case outside the twelve. Tab is Start.
- **Level designer** (from the file drawer, or `--edit`): plan and 3D views, seventeen tools, properties to type, a checker that points at each problem, undo for every step, safe saves with a backup and an autosave, F5 to play and Esc to come back. How it is put together: ENGINE §10. **Rooms are the spaces and walls are the gaps:** rooms that touch are joined by the designer itself.
- **Drawing:** the level through its portals with baked and live light; figures; the gun and hands; marks; tracers (hidden by what is in front of them); muzzle flash. **HUD** on its own low-res picture. **Sound:** 46 synthesised effects placed by position, footsteps by floor, room echo, wind, sea and hum. **Input:** mouse and keys or gamepad; `bindings.json` beside the exe.
- **The rig:** block, pump room, boat dock, drill hall, secure wing, deck and helipad, lamp store, firing range, drill room, barracks. Day or night. Bays: `all`, `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices`. Who is on the rig in each is in `Game/Bays.cs`.

## Repainting a texture

Copy the PNG from `assets/textures/generated` to `assets/textures/custom` with the same name, paint it (32 or 64 pixels, few colours, fully transparent pixels are holes), and run. `.\dev.ps1 textures` redraws only `generated` and the contact sheet; it never touches `custom`.

## Not seen or heard

Smoke runs send no key presses, so anything that needs input or time is proven by tests and by stills set up from the command line. **Claude has heard nothing and seen nothing move.**

- **From R14 P0:** no key has been pressed in the front end by anyone. Never run in the window: a mission started from the desk, finished, died in, or abandoned; the designer opened from the drawer and closed; a real save file written to the user's folder (stills use a scratch set). Seen as stills in the paper look: credits, title, files, clearance, cases, dossier orders, casualty form, report. Not seen: used or damaged cards, the shred slip, closed or withdrawn folders, the third dossier spread, the bars in motion, the arrival card, the failed-mission line, smoke moving. **Not heard by anyone: every sound and both tunes added on 23 Dec.** About one smoke run in ten hangs with no error; unexplained.
- **From R12:** nobody has seen anyone follow, cower, be freed or be shot by a captor; the kneel and the cower except once each, standing still; a skirt on someone walking; four of the wrist computer's six pages, or any page being turned; the results over a real finished mission. No sound was added for objectives or the radio. Seen as stills: the line-up of new people on the deck; the crew kneeling in the mess; the objectives page (made up, and real on Covert Agent); the results page (made up); the designer's mission panel and a hostage's properties.
- **From R11, the designer:** never tried by anyone: typing in a box, every keyboard shortcut, the menus (new, open, save, save as, the backup), the wheel, panning, flying the 3D view, F5 and Esc by key, the autosave firing, and all of it in motion. Seen as stills, some with a pretend pointer: the rig and the example in the plan; a crate dragged with the 3D view following; a wall dragged; a room being dragged out with its size; each kind of thing picked with its properties; playing from the designer and coming back. If a grey "Assertion failed" box appears, it is Dear ImGui refusing something a panel asked (ENGINE §10).
- **From R10:** anything in the `all` bay moving (the bot's runs are headless); a tracer in flight; lamps re-baking after a blast; a restart after dying with the alarm on; the bench's window. Seen as stills: the dock, the launch, the corridor with a patrol, the deck at night with the garrison, the drill hall with the kit, the wing's lobby.
- **Sound:** Gavin has heard the guns, the shotgun, the alarm's dent and blast, and passed them "ok for now". Unheard by anyone as far as is known: voices, the safe's ticks, laser trip, footsteps by floor, echoes, the loops.
- **Motion Gavin has now seen** (R5 to R9 sign-off): guards walking, reacting, falling and fighting; devices in use; thrown things. He gave no detail, so treat none of it as tuned.
- **No laptop has run the bench.** No gamepad has been connected.
- The `guards` bay played by hand as a whole; the scene at 20 or 30 Hz in motion; F5 from Visual Studio.

## Tune by feel

All first guesses. Hostages and civilians: the named constants at the top of `Sim/Actors/People.cs`. The woman's build and the skirts: `Skeleton.Create`. The rig's objectives and time to beat: `Sim/Levels/HalcyonRig.Mission.cs`. Guns and HUD: the table in R4's play-test sheet. Guards: `Sim/Actors/GuardTuning.cs` and R5's table. Safe, planting, blasts and beams: named constants at the top of `Sim/Gear/Devices.Screens.cs`, `.Plant.cs`, `.Lasers.cs` and `Sim/GameSim.Blast.cs`. Night: `NightTuning` in `Sim/Levels/HalcyonRig.Night.cs`. Movement: `Sim/Player/PlayerTuning.cs`. Look: `Game/Input/LookTuning.cs`. Field of view: `AimTuning.HipFieldOfViewDegrees`. Fog, ambient and lamps: `Sim/Levels/HalcyonRig*.cs`. Body shapes: `Sim/Bodies/Skeleton.cs`, `Game/Rendering/PartShapes.cs`. Distant texture sharpness: `MipBias` in `World.fx`.

## Known issues

- Guards walk round props but not round people; they see through each other; a search is a few random rooms.
- A stray round on a card reader or key lock jams its door for good, with nothing said unless the device is marked `Needed`.
- Nothing on the rig restores health or armour except the `hud` bay's buttons.
- Guards' bullets stop at glass and wooden doors; yours go through (D-112). Rails don't stop bullets.
- Recoil is drawn but doesn't move your aim (D-76). Every gunshot has the same tail whatever room it is fired in.
- Moving lights cast no shadows inside the rooms they reach; a shadow smaller than a room's light cell doesn't show.
- Drawing allocates about 100 bytes a frame from somewhere not traced. The sim allocates nothing in steady play.
- The designer's gaps are in the backlog under "Level designer: left out of R11"; the mission loop's under "Mission loop: left out of R12".
- Every blast counts as the player's kill, whoever threw it. Civilians only cower. A woman is as tall as a man.
- The rest of R10's smaller findings are in the backlog under "From R10's review".

## Code map

```
src/SilverSight/          Program (crash log, --dump-sounds, --dump-levels), LaunchOptions,
                          GameHost (loop) + .Bay (start, restart, day and night) + .Pause + .Debug (keys, smoke, bench)
                          + .Flow (the front end in the window; missions it starts; the designer from its drawer)
                          + .Edit (the designer in the window) + .Edit.Files (open, save, play and come back)
                          Design/DesignerUi (panels) + .Menu, .Plan, .Properties, .Properties.Things, .Mission
src/SilverSight.Engine/   Ui/ImGuiLayer (our binding to Dear ImGui); Input/InputDevices; Rendering/RetroTarget, HudCanvas, MeshBuilder, Mesh, DynamicMesh,
                          WorldEffect, MipChain, LineBatch, CodeTexture, PixelFont, SceneRefreshClock;
                          Audio/Synth, SfxPreset, SoundPlayer, LoopSynth; Content/Shaders/World.fx
src/SilverSight.Game/     Bays (who is on the rig in each bay, where you start, with what, when a death restarts)
                          Input/InputBindings, CommandReader, LookTuning, Rumble
                          Rendering/GamePresenter, LevelView, RoomMeshBuilder, DoorView, FigureView, PartShapes,
                          GearView, WeaponView, EffectsView, SkyView, DynamicLights, CameraView
                          Hud/HudState (+ HudDirector), HudRenderer (+ .Screens, .Wrist), PauseMenu,
                          WristComputer (+ MissionReport: the results)
                          Audio/Sounds (+ .Arsenal), SoundDirector (+ .Rooms); Art/TextureFiles, TextureSet, GunModels
                          Debug/DebugToggles, DebugOverlay, LevelOverlay, FrameStats, BenchRun
                          Screens/ScreenFlow (+ .Views), PersonnelFile (+ FileCabinet), Cases
                          Design/EditorState (+ .Tools: what every click does), PlanView (camera, picking),
                          LevelFiles (save, backup, autosave), ExampleLevel (the worked example's recipe)
src/SilverSight.Sim/      GameSim (the step) + .Use, .Noise, .Fight, .Blast, .Weapons, .Thrown
                          Core/FixedTimestep, SimEvent (+ SimRandom), Difficulty; Input/PlayerCommand
                          Missions/Mission (+ .Judge: each kind of objective), MissionStats
                          World/LevelDef (+ .Gear), MissionDef, LevelJson, Level (+ LevelParts, LevelGeometry, LevelQueries), LevelState,
                          LevelBuilder, BodyCollider, Doors, PortalView, LightSampler, MovingLights, SoundPaths,
                          Surfaces, Routes, RoomSound
                          Player/PlayerBody, PlayerTuning, PlayerAim, PlayerVitals, Spectator
                          Weapons/WeaponDefinition (+ Arsenal), WeaponSlot, PlayerWeapons
                          Bodies/Skeleton, Pose, PoseClip (+ Poses, Outfit), HitZones, GuardClips, ReactionClips
                          Actors/Figures (+ .Animate), GuardState, GuardTuning, GuardLines,
                          Guards (the step) + .Move, .Sense (eyes), .Hear (who answers a noise), .Think (calm),
                          .Alert (curious to searching), .Alarm (bodies, the button, waves), .HoldUp, .Fight,
                          .React (hits and falls), .Guns (on the floor), .Arsenal (knife, grenades), .Traces
                          People (hostages and civilians) + .Walk
                          Gear/Devices (using one) + .Inventory, .Power (breaking, switching), .Watch, .Screens,
                          .Plant, .Lasers; DeviceStatus; LockCheck
                          Levels/HalcyonRig (+ .Bays, .Light, .Range, .Night, .Guards, .Wing, .All, .Mission)
                          Design/LevelEdit (+ .Doorways, .Things: every change to a level), LevelDocument (undo),
                          Snap, Polygons, LevelCheck (the validator)
tools/SilverSight.TextureGen/  the texture painter
assets/textures/          generated/ (the tool's) and custom/ (Gavin's; wins)
assets/levels/            halcyon.json (the builder's); custom/ (the designer's; example.json is held to its recipe)
tests/SilverSight.Tests/  One file per class or topic. Support/WalkerBot, FighterBot, RigBot (plays the whole rig).
                          Levels/WholeRigTests, WholeRigSpeedTests, LevelJsonTests are R10's. Design/ is R11's.
```

`Game` on its own means the `SilverSight.Game` namespace, so write MonoGame's class as `Microsoft.Xna.Framework.Game`. In Game code, `N` is an alias for `System.Numerics`.

Conventions: +Y up, metres; X east, Z south. Yaw 0 faces −Z, positive yaw turns left. Plan points are `Vector2(X, Z)`. Front faces are counter-clockwise. A character and a gun face their own −Z.

How a frame flows: `GameHost` steps `GameSim`; then `GamePresenter`, `HudDirector` and `SoundDirector` each read the sim's events and what guards have said; then the host empties those lists. **Whenever the sim is replaced, go through `GameHost.UseSim`**, which resets all three.

How a sim step flows: blasts and fuses; a terminal or safe if one has the controls; aim, lean, player; guns (a shot is traced and anyone hit reacts); thrown things; devices, then plain Use; footstep noise; guards (light on the player, then each guard: reaction, senses, decisions, movement); guards' shots; the player moved out of anyone standing; guns picked up; figures posed; doors.

## Launch arguments

After `dotnet run --project src/SilverSight --`, or `.\dev.ps1 run --`:

- `--bay <name>`: `all`, `move`, `deck`, `light`, `range`, `hud`, `dummy`, `guards`, `ambush`, `devices` (also `store`, `pump`, `marks`, `target`, `door`).
- `--difficulty agent|secret|covert`. `--night`. `--freeze-guards`. `--guards n`. `--clips a,b,c --clip-at 0.5`.
- `--weapon n` (1 to 7). `--hold fire,aim`. `--auto-aim 0..1`, `--auto-aim-always`.
- `--hud-demo [terminal|safe|inventory|wrist|results]`. `--paused`. `--wrist objectives|briefing|kit|status|menu` (paused, on that page). `--view x,y,z,yaw,pitch`. `--map`. `--doors-open`. `--break id,id`. `--flash`. `--time seconds`. `--4x3`.
- `--smoke [file.png]`: 30 frames, save the picture and `<file>_window.png`, exit.
- `--bench [file.txt]` `--bench-seconds n`: measure the rig's widest views and exit. `--dump-sounds [folder]`. `--dump-levels [folder]`.
- **With no arguments the game opens on the front end.** `--no-intro` starts at the title. `--screen credits|spy|title|files|clearance|cases|dossier|death|report` opens on one screen (with `--time` for a moment of a sequence). Any of `--bay`, `--level`, `--edit`, `--smoke`, `--bench`, `--view` goes straight in as before.
- `--edit [name]`: the designer. `--level name`: play a designed level. For stills of the designer in a smoke run: `--pointer x1,y1,x2,y2` (a pretend pointer that presses and drags), `--tool name`, `--edit-play [back]`.

## Controls and debug keys

- Mouse look, WASD, Shift walk, Left Ctrl crouch, Space jump, E use. Left mouse fire, right mouse aim (hold), R reload, wheel or 1 to 7 change weapon (5 shotgun, 6 knife, 7 grenades), H holster, F or middle mouse strike, Q and E lean while aiming. Hold I for what you carry. G sets off remote charges. Terminal: W and S move, E or fire chooses, Space leaves. Safe: the mouse turns the dial. Any fresh press after dying starts the bay again.
- Gamepad: sticks move and look, right trigger fire, left trigger aim, A jump, B crouch, X use or reload, Y next weapon, left bumper previous, right bumper gadget, right stick click strike, left stick click walk, Back inventory, D-pad down holster.
- F1 picture size · F2 scene rate · F3 filter · F4 fog · F5 dither · F6 wireframe · F7 overlay · F8 free camera · F9 room, portal and guard lines · F10 break the nearest lamp · F11 flash · F12 screenshot · N day or night.
- **Front end:** W S or arrows move, Enter or Space confirms, Esc goes back a step, **Tab (Start on a pad) goes straight into the mission**, any key skips the intro. After dying, any key brings up the casualty form and Enter re-opens the case.
- **Esc (or Start) pauses** and opens the wrist computer (its menu page has "Abandon the case", asked twice): A and D turn its pages, W and S move on the menu page, Enter chooses. "THE WHOLE RIG" is the menu's first bay, and the mission. Hold E beside a hostage to free them.

## Commands

`.\dev.ps1 check` before every commit (build with fresh shaders, test, smoke; then open `artifacts/smoke.png`). `.\dev.ps1 textures` after changing a painter. `.\dev.ps1 levels` after changing the rig or the example's recipe. `.\dev.ps1 bench` to measure speed. `.\dev.ps1 edit [name]` for the designer.
