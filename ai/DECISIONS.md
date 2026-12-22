# SilverSight: Decisions

Judgement calls, newest at the bottom. To change one, add a new row and mark the old one "Superseded by D-nn".

**By:** *Gavin* means he asked for it or agreed to it. *Claude* means a default he can overrule.

| # | Date | Round | Question | Choice | Why | By |
|---|---|---|---|---|---|---|
| D-01 | 2026-12-22 | Setup | Framework? | MonoGame on .NET 10 | As asked. PolyGunner is Silk.NET, so its GPU, input and audio device code is rewritten rather than copied. | Gavin |
| D-02 | 2026-12-22 | Setup | Name and repo? | SilverSight | As asked | Gavin |
| D-03 | 2026-12-22 | Setup | Scope? | An engine, a game and a level designer, with heavy late-90s console inspiration in graphics, gameplay, music and sound | As asked | Gavin |
| D-04 | 2026-12-22 | Setup | Where do the working documents live? | `ai/`, with `CLAUDE.md` at the root | The repo already had an empty `ai` folder | Claude |
| D-05 | 2026-12-22 | Setup | Which MonoGame backend? | WindowsDX (DirectX 11) | Simplest to debug on Windows, with newer shader models than DesktopGL. Only two projects touch it, so it can change. | Claude |
| D-06 | 2026-12-22 | Setup | How are levels stored? | Rooms and portals, one model for drawing, collision, navigation, sight and hearing | Suits indoor levels, is testable, and is easy to edit in plan view | Claude |
| D-07 | 2026-12-22 | Setup | When does the designer arrive? | M6, before the first full mission | 25 rooms is too many to write by hand, and building the mission tests the tool | Claude |
| D-08 | 2026-12-22 | Setup | Share code with PolyGunner? | Copy it in, no shared library | The two games will diverge | Claude |
| D-09 | 2026-12-22 | Setup | Keep the round brief and progress log separate, as PolyGunner did? | One file per round | Fewer files to keep in step | Claude |
| D-10 | 2026-12-22 | Setup | Would another C# engine do better? | Stay on MonoGame; Godot 4.8 is the fallback | Compared with Godot, Stride and Flax in BRIEF §3. Their strengths are things this design doesn't use. Decide for good before M2. | Claude |
| D-11 | 2026-12-22 | Setup | MonoGame version? | 3.8.6.1, pinned | Newest stable release on NuGet | Claude |
| D-12 | 2026-12-22 | Setup | How does Claude check a build from PowerShell? | `dev.ps1 check`, ending in a smoke run that saves a PNG to look at | Works without driving the window or real key presses | Claude |
| D-13 | 2026-12-22 | Setup | What's the campaign? | Four missions: barracks, Vienna, jungle, volcano (BRIEF §14) | Gavin's outlines. Items marked † there are Claude's suggestions. | Gavin |
| D-14 | 2026-12-22 | Setup | What happens to the oil rig? | Kept as the test level, growing with each milestone | One familiar place to prove every system | Gavin |
| D-15 | 2026-12-22 | Setup | Real weapon names? | Real *types* (PPK, AK-47, tactical sniper, silenced pistol) with our own names and shapes | Keeps the feel and avoids brand names and names from other games | Claude |
| D-16 | 2026-12-22 | Setup | Build all four missions together? | One at a time, Mission 1 first, with a complete one-mission game at M8 | Each brings new systems, and it's playable early | Claude |
| D-17 | 2026-12-22 | Setup | Engine or game first? | Engine: design it top down, then build and prove lighting, graphics, weapons, HUD and enemies on the rig before any missions. Changes the milestone numbers in D-16: a complete one-mission game is now M9. | As asked | Gavin |
| D-18 | 2026-12-22 | Setup | How is a system proven? | Tests, a test bay on the rig, and a picture, then a play-test (ENGINE §8) | Each system can be judged alone | Claude |
| D-19 | 2026-12-22 | Setup | Where does the art come from? | All in code, so MonoGame is final (closes D-10) | Matches PolyGunner; no import pipeline | Gavin |
| D-20 | 2026-12-22 | Setup | Picture and frame rate? | Authentic low-res look at a steady 60 fps, widescreen | Replaces the 30 Hz default in R1 | Gavin |
| D-21 | 2026-12-22 | Setup | Controls and aim help? | Mouse and keyboard tuned first; auto-aim on gamepad only | His pick | Gavin |
| D-22 | 2026-12-22 | Setup | Lighting features? | Baked light, breakable lamps, muzzle flash, searchlights and beacons | His pick: all four | Gavin |
| D-23 | 2026-12-22 | Setup | Jumping? | A small jump; no route depends on a precise one | His pick, over no jump | Gavin |
| D-24 | 2026-12-22 | Setup | Violence? | Small red hit marks, no gore | His pick, over bloodless | Gavin |
| D-25 | 2026-12-22 | Setup | Reload, ammo and carrying? | Gun dips away, spare rounds return to the pool, carry every weapon found | His pick | Gavin |
| D-26 | 2026-12-22 | Setup | Weapons after the core four? | Shotgun, knife with silent takedown, grenades, remote charges | His pick; machine pistol goes to the backlog | Gavin |
| D-27 | 2026-12-22 | Setup | Dials, guard toughness, brains and alarms? | Dials only when hit; 3 to 4 pistol body shots; classic guards with better senses; limited alarm waves | His pick | Gavin |
| D-28 | 2026-12-22 | Setup | Disguise, Vienna and jungle? | Disguise holds if you silence the guard in time; a running fight with route choice; storm the gates with commandos | His pick | Gavin |
| D-29 | 2026-12-22 | Setup | The rival agent? | Corvane is hired by Varrick, escapes Mission 2 and is the sub-boss of Mission 4 | His idea | Gavin |
| D-30 | 2026-12-22 | Setup | Hostages, failure, tone and era? | Hostages in Missions 3 and 4 only; restart the mission; straight with dry wit; mid-1990s | His pick | Gavin |
| D-31 | 2026-12-22 | Setup | How long is the campaign? | Aim for 12 missions with more espionage and a double cross (replaces the four in D-13; those four are its anchors) | As asked | Gavin |
| D-32 | 2026-12-22 | Setup | Who double-crosses whom? | Section Chief Ellery is the mole; Hask is framed (CAMPAIGN) | Explains how Corvane knew about Vienna, and makes the player doubt a friend | Claude |
| D-33 | 2026-12-22 | Setup | Split the volcano in two? | Yes: Corvane ends Mission 11, Varrick ends Mission 12 (updates D-29) | A finale for each boss | Claude |
| D-34 | 2026-12-22 | Setup | Difficulty names and aims? | Agent (easy enough to beat), Secret Agent (manageable), Covert Agent (best players only), with extra objectives and tougher enemies | As asked | Gavin |
| D-35 | 2026-12-22 | Setup | Menu and stage select? | A dossier that unlocks mission by mission | As asked | Gavin |
| D-36 | 2026-12-22 | Setup | How does unlocking work with difficulty? | Finishing a mission opens the next on that difficulty and easier ones | Covert players must earn it; nobody is locked out of the story | Claude |
| D-37 | 2026-12-22 | Setup | Doors, keycards, terminals, bugs, safes, surveillance, spotlights, bombs, quest items? | All in | As asked | Gavin |
| D-38 | 2026-12-22 | Setup | How are they built? | One linked device system, used in real time, with more than one way past most things (ENGINE §7). Built in M5, before the engine sign-off. | New devices become data, and the level designer can wire them up | Claude |
| D-39 | 2026-12-22 | Setup | Laser grid set piece? | One level gets one | As asked | Gavin |
| D-40 | 2026-12-22 | Setup | Which level, and what does it do? | The Archive, Mission 6; touching a beam sets off the alarm but doesn't hurt | It suits the no-killing stealth level, and keeps the centrepiece tense without instant deaths | Claude |
| D-41 | 2026-12-22 | R1 | How are shaders built? | `.fx` files in `SilverSight.Engine/Content`, listed in `Content.mgcb`, built at compile time by `MonoGame.Content.Builder.Task` 3.8.6.1 and the `dotnet-mgcb` local tool (`.config/dotnet-tools.json`, roll-forward on). The `.xnb` files flow to the exe's `Content/` folder. | No manual step: `dotnet build` and F5 both build shaders. Shaders live with the engine that owns them. A test checks the list and the files match. | Claude |
| D-42 | 2026-12-22 | R1 | Graphics profile and shader model? | HiDef (Direct3D feature level 10+), shaders compiled as `vs_4_0` / `ps_4_0` | Reach rejects SM4 shaders with E_INVALIDARG. Any DX11-era card has FL10, and SM4 leaves room for the world shader's dither and filtering. | Claude |
| D-43 | 2026-12-22 | R1 | What does the test project reference? | Every project; it targets `net10.0-windows` | Input mapping, mesh building and launch arguments need tests too. Sim purity is still enforced by Sim's own target and `ArchitectureTests`. | Claude |
| D-44 | 2026-12-22 | R1 | Do smoke runs read devices? | No: idle commands, mouse never captured, debug keys ignored. They save the low-res picture and the whole window. | A smoke picture must be the same every run, whatever Gavin is doing at his desk. Seen to differ before this. | Claude |
| D-45 | 2026-12-22 | R1 | How is R1's room lit? | Ambient plus lamps with fall-off and facing, no shadows, baked into vertex colours on faces split to 1 m cells. Each area is lit only by its own lamps. | Stand-in for M2's bake. Per-area lamps keep light from passing through walls and match the room-owns-its-lamps design. | Claude |
| D-46 | 2026-12-22 | R1 | Scale-up and overlay text? | Bilinear (soft) scale-up by default. The overlay is drawn on the window after scale-up, at a whole-number scale, in our own 5×7 font. | ENGINE §3 asks for slight softness; a first guess until seen. Text drawn after scale-up stays crisp and updates every frame even at a 20 Hz scene. | Claude |
| D-47 | 2026-12-22 | R1 | Esc? | Quits, until the wrist computer exists (menus wait for M5). Also bound to Pause, per the brief. | Something has to close the window. | Claude |
| D-48 | 2026-12-22 | R1 | Wheel direction? | Wheel down is next weapon, wheel up previous | The common convention. Easy to flip in `CommandReader`. | Claude |
