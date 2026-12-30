# SilverSight: Backlog

Anything not in the current round. Starting a round picks from here; closing one and play-testing add to it. Delete an item once a round has finished it.

## Bugs

- **Older voice clips that babble** (found by measuring in R54, not heard). The speech program goes on for seconds after a sentence of one or two words. Far too long for their words: `say_b_get_back` 4.1 s, `say_b_down` 3.5, `say_b_eh` 3.1, `say_b_easy_don_t_shoot` 4.5, `say_b_get_back_all_of_you` 4.2, `say_b_you_there_stop` 3.2, `say_d_eh` 1.7, `say_b_steady_i_m_not_moving` 3.7, `say_b_gunfire` 2.2, `say_b_man_down` 2.1. Listen to them; to redo one, delete it and run `--make-voices`. Better: have the tool make several takes and keep one that is as long as its words.

## Feedback to act on

- Doors with vision panels, and glass (Gavin, 22 Dec 2026): built in R7. To judge: glass is only a faint sheen and may be too hard to see; the older "glass" panels on the range and the control room wall are still opaque props.
- Devices, left rough in R7: the `hud` bay's buttons are not `DeviceDef` rows; an open door is never a trace; guards pass any locked door (no clearance by guard); a door's vision panel has no pane to break; devices are plain boxes; one prompt can hide another when two devices are close; nothing shows which cards and gadgets you carry (the wrist computer, R12); the red card opens nothing yet.
- The pacifist route (Gavin, 22 Dec 2026; D-81): holding up, the knock-out and its own falls are built (R5). Still to do: the results screen counts knock-outs apart from kills and marks a no-kill run (R12); a strike with nothing in hand (holstered).
- **From R6, to judge by play:** whether the fight is fun (the round's whole point); whether 14 a round and the 0.15 s after-hit window feel fair (a bot set them, D-100); whether Agent is easy enough for someone who rarely plays.
- The fairness bot has no notion of cover, so the middle of R6's table isn't met (the good bot wins 96% on Secret Agent and 2% on Covert Agent). Teach it to break line of sight when hurt and come back out, then measure again. Until then the table can't say whether cover makes Covert Agent winnable for a good player.
- Fights, left rough in R6: more than four lights at once (three muzzle flashes, the beacon, a searchlight) drop the oldest; a guard's tracer is a fixed 14 m streak, not cut where the bullet lands; a guard reloading just stands there; the roll is three poses; guards never back away, take cover or flank (by design, BRIEF §8); a dead player's gun still shows.
- **From Gavin's play of R7 to R9 (23 Dec 2026; D-116, D-117), to judge on the next play:** whether pickups are now easy to find, or too toy-like floating at knee height; whether the shotgun still sounds "pew pewy" (unheard by Claude; if so, rebuild it from a different body, don't nudge it); whether a grenade at your feet costing half, three quarters or all is right; whether Covert Agent is now too easy for someone who hits heads (one rifle round kills where it took two; the near-perfect bot went from 77% to 96%), and if so toughen it some way other than head shots.
- The range's figures are cut-outs, not guards: they never react. Gavin took them for passive soldiers. Either make them dummy guards (as in `--bay dummy`) so every weapon can be judged on something that reacts, or put a sign of some kind on them. Kept in R10: the range's tests and its pictures are built on figures held in set poses at set distances; which of the two he wants is his to say.
- **From R10's bot on the whole rig, for Gavin to judge in the sign-off:** the difficulties are far apart over a whole level (the same regular player clears it loud 12 times in 12 on Agent, 6 on Secret Agent, never on Covert Agent), and there is nothing on the rig to get health or armour back, so nineteen guards is a long way on one vest. Armour and health as things to pick up are not built: `ItemKind` has no such kind (the `hud` bay's wall buttons are the only way). If the loud route feels like attrition, that is the first thing to add.
- A stray round that hits a card reader or a key lock jams its door for good (by design, R7). On the whole rig the bot lost the closet's combination that way in about one loud run in ten, and had to crack the safe by ear. In a mission that could put a needed thing out of reach with nothing said: either mark such locks `Needed` (the event exists) or make only a deliberate shot jam them.
- **From R5, to judge by play and tune:** every number in `GuardTuning`; whether the reactions and falls are a pleasure to watch in motion; whether hold-up is easy enough (the round says to widen the numbers if it is fiddly).
- Gun sounds: Gavin has passed the rebuilt set as "ok" (D-83). Third pass made the Wren 9 louder and gave the knock-out its own whack; neither has been heard back yet. If anything still lacks weight, try a different body (two detuned low tones, or a shaped noise burst) rather than more drive.
- "Rooms generally bright-ish" (Gavin, 22 Dec 2026; he put it down to a daytime level). A dusk or night setting for the rig would show lamps, spill and the searchlight far better. Try it as a second sky and ambient set, switchable.
- Characters could go further if they still read as blocky after R4: a neck, shaped shoulders, a chin, more faces, helmets.

## Engine notes

**Gone through in R10 P3 (23 Dec 2026).** Fixed and removed from this list: shader warnings now fail `dev.ps1 build` and `check`; levels are JSON with a test against the builder; `Devices.cs` and `Guards.Alert.cs` are split; the glass test now measures a chest shot. Every note still here was looked at and kept, for one of four reasons:

| Reason | Notes it covers |
|---|---|
| **Waits for the round that needs it.** Building it now would be guessing at what that round wants. | Rebinding screen and movement bindings (M9 menus). Props that turn, or straddle rooms (R11: the designer decides whether a level can ask for one). Weapons lying about as items, charges guards can find, bugs out of sight, objectives failing on `NeededThingDestroyed`, the inventory as a wrist computer, per-guard clearance on locked doors (R12: the mission loop). Uneven ground and foliage (before Mission 8). HUD places for hostage icons and the handler (R12). Texture gaps (as levels need them). |
| **Polish that nobody has asked for.** Each is a look or a sound Gavin has seen or heard and passed "for now", or not yet remarked on. Doing them unasked risks tuning what he hasn't judged. | Explosions with smoke and pieces; drums, safes and terminals as more than boxes; guns in view and in guards' hands as more than boxes; the pump as an animation; shell cases, sparks, a flash on a guard's gun; the run cycle's sliding feet; a hit mark floating off a tapered limb; the overlay's drop shadow; alarm buttons' own texture; the launch on the landing; a camera's picture at a terminal; a searchlight's beam in the air; reverb by room, echo for guards' shots, loops that pan. |
| **Only matters at a size or in a case not yet reached,** and measured or reasoned not to matter now. | A figure's light sampled every redraw and one draw call a body part (R10's bench: the worst frame is 0.25 ms). More than four lights at once. T-junctions at door jambs (never seen to sparkle). A door's fog between a foggy and a clear room. Shadows smaller than a light cell. The texture tool's 4-pixel joint. Rails that don't stop bullets. Seven weapons on the wheel. |
| **Behaviour that needs Gavin's play before it changes,** because it changes how fights or sneaking feel. | Everything under "Guards, left rough in R5" (routes round people, smarter searches, seeing through each other, reacting to open doors and missing colleagues). Guards' bullets through glass and wooden doors. A guard running from a grenade with thought for cover; throwing one back. Recoil that moves the aim. The gamepad's numbers, which nobody has felt. |

- **From R10's review (23 Dec 2026), not fixed there:**
  - Bare feel numbers still in logic rather than in a tuning record: the guards' fight (`Guards.Fight.cs`: reaction, burst and move weights), `Guards.Move.cs` (gait thresholds), `Guards.React.cs`; every size and colour in `GearView.cs`; volumes in `SoundDirector.cs`; `WeaponView.cs` sway and kick; `Rumble.cs`. Move each when it is next tuned by feel, not before: naming a number nobody has played is churn.
  - Game decisions still in the exe: auto-aim on for the pad and off for the mouse, and Use that reloads, are set in `GameHost.Update`; F10, F11 and N change the sim in normal play.
  - The view knows two guns by name: `FigureView` (what a guard holds) and `SoundDirector` (what his shot sounds like). A third guard gun would be invisible in the hand and sound like the pistol. Take both from the weapon's definition.
  - A guard's words carry by the sim's numbers (shout × 1.4, overhear) and his voice by the sound director's own (40 m, 14 m): words can show with no voice, or the reverse. One pair of numbers.
  - A figure's light eases by a share each redraw, so three times slower at a 20 Hz scene. Make it per second.
  - Nothing drives `GamePresenter.ApplyEvents` or `SoundDirector.ApplyEvents` in a test: both need a device to construct. Move the event-to-sound table and the alarm bell into a pure class.
  - `RoutePlanner` has no test of its own (it is walked through guards); it silently ignores more than 16 props to go round in one room.
  - "Can a body pass this portal" is written twice, `BodyCollider.CanPass` and `RoutePlanner.CanCross`, with different inputs: on a ramp or a tall sill a guard could plan through a gap his body treats as a wall. Share one.
  - `PlayerAim` depends on `Weapons` (a gun's zoom), against ENGINE §2's order. Pass the numbers in.
  - Climbing down a ladder fast raises `Landed`; the ladder test filters it out.
  - `LevelDef.cs` is 564 lines of records: split devices, items and lasers into their own file when next added to.
  - Per-frame costs found by reading and left because measured (R10 P2: the worst frame on the whole rig is 0.25 ms on a Quadro P5200, 163 draw calls): light is sampled by rays every redraw for every device, drum, button, thrown thing and loose gun, all of which stand still (cache it, clear on a lamp breaking); each figure is about twenty draw calls; each HUD dial is about a thousand one-pixel sprites; drawing still allocates 75 to 160 bytes a frame from somewhere not traced. Pick these up if `.\dev.ps1 bench` on a laptop's built-in graphics says the frame is not held.
  - **No laptop has run the bench.** The brief's target is built-in graphics; R10 measured a workstation card.
  - `GuardWorld._clock` (tests) is thread-static and carries from one test to the next, so sim time in a test depends on test order.

- Input still to do: a rebinding screen (M9); movement and look are not in `bindings.json` (WASD and the sticks are fixed).
- The overlay's drop shadow smudges thin glyphs slightly at 2× scale. Try a dark panel behind the text instead.
- A scripted `--walk` launch argument (a short list of moves) so a smoke run can take a picture after moving: doors mid-swing, the view from a ladder. Until then motion is proven by tests, not seen.
- Props are axis-aligned boxes owned by one room. Add a turn about Y, and let rays and bodies find a prop that straddles two rooms.
- Rails never stop a ray, so bullets pass through them. Left that way in R4: a rail is mostly air. Look again if it ever matters for cover.
- Small T-junctions remain where a door jamb meets the floor (the floor has no vertex there). Not seen to sparkle; add the jamb to the floor's cuts if it ever does.
- A door takes the fog of one of its two rooms. Look again if a door between a foggy room and a clear one reads wrongly.
- A red hit mark sits on the bone's block, so on a tapered limb it floats a centimetre or two off the drawn surface. Project marks onto the drawn shape, or tighten the blocks.
- Guards, left rough in R5:
  - Routes go round props but not round people: a posed figure or a body standing in the way is pushed past, or squeezed through after 1.2 s.
  - A search checks the middle of rooms next door, picked at random. Better: corners out of sight of where he stands, and behind big props.
  - Guards see through each other, and a body on the floor never hides you.
  - A gun shot out of a hand lands at once where it is going to lie: no arc, no bounce. Hats do fly.
  - The gun in a guard's hand is four boxes, and both hands don't meet on a rifle. A rifle "aimed" is held out like a pistol.
  - One line of speech on screen at a time; talk is dropped while a shout is showing.
  - F9's guard lines show what he is doing by colour only; no names in the world.
  - The alarm buttons use the red hurt-button texture. Paint one of their own.
  - Nobody reacts to a door opening by itself, to a missing colleague, or to their own gun lying on the floor in front of them when someone else dropped it.
  - A man on one knee from a leg wound can't turn to face you.
  - Posed targets (the range) still use the old plain fall, not the new ones.
- Devices and gadgets, left rough in R8:
  - Explosions have a flash, a scorch (the concrete bullet mark drawn large and dark), a jolt and a sound, but no smoke, no fireball and no flying pieces. A destroyed drum or generator just vanishes or goes dark. The frame cost of a blast hasn't been measured.
  - "Watch a camera" at a terminal is one line of text, not a picture (D-104).
  - The terminal, safe, spots, generator and drums are plain boxes; a fuel drum is a square red box. Paint a drum texture and a safe door.
  - Planted charges can't be found or disarmed by guards (ENGINE §8 wants that on Covert Agent). A charge doesn't open a safe.
  - Bugs and trackers may be planted in sight (you're caught if seen); ENGINE's table says they must be out of sight of everyone.
  - Guards don't react to lasers going dark or to a terminal left switched off; only cameras, spotlights and breakers leave traces.
  - The inventory is a list while I is held; nothing can be selected or used from it. The wrist computer (M7) replaces it.
  - `NeededThingDestroyed` is raised and shown, but nothing fails yet: objectives arrive in M7.
- The arsenal and gamepad, left rough in R9:
  - **No gamepad has been plugged in.** Stick speeds, the curve, auto-aim's 7°, the lean threshold and every vibration strength are guesses nobody has felt.
  - Guards' bullets still stop at glass and wooden doors; only yours go through (D-112). Switch theirs on after play-testing whether being shot through a door is fair.
  - A guard runs from a grenade in a straight line or to one side, with no thought for cover or for running towards you. A grenade doesn't bounce off people, and nobody can throw one back.
  - A guard's lob takes no account of ceilings or doorways: it may bounce off a lintel and come back at him.
  - The knife and grenade in hand are a few boxes; the thrown knife is a sliver. The shotgun has no separate pump animation: the pump is only in its sound.
  - No weapons lie about a level to be picked up, only what guards drop. `ItemKind` needs a weapon kind when a mission wants a shotgun on a rack.
  - Seven weapons on the wheel is a lot of scrolling. A "last weapon" key, or grouping, when it annoys.
  - Echo is the same sound replayed (D-114), and only for your own gun: guards' shots and explosions have none. Loops don't pan or muffle. Footsteps take the room's floor, not the prop or stair you are standing on.
- Recoil is only drawn (D-76). If the guns feel tame, give the sim a small real kick that the player has to pull down.
- Guns in view are plain boxes. If they read as too crude next to the reshaped guards, give them the same treatment: tapered, cut corners, more parts. Reload is a dip out of view with no magazine seen.
- No shell cases, no smoke, no sparks at a bullet strike, no flash on a figure's own gun. Tracers are single lines.
- Sound: Gavin has passed the guns; the other recipes in `Game/Audio/Sounds.cs` (doors, impacts, reload, hurt) have had no comment yet. Guards now murmur, grunt, drop guns with a clatter, and the alarm rings (R5): **none of it heard by anyone yet.** Still to make: footsteps by surface (yours and theirs), ambient hum, wind and sea, music (M9).
- Sounds are placed when they start and don't move or fade as you walk. Fine for short effects; loops (machinery, sea) will need live voices.
- The room sets no reverb amount yet: every gunshot has its own fixed tail whatever room it is fired in (BRIEF §12 wants a tiled hall to ring and an office not to).
- Bullet marks all take the fog of the room the eye is in. A mark on a door takes the door's light, not the lamps'.
- The HUD's crosshair and dials are placed for 426×240 and 320×240 only. Hostage icons, the handler's portrait and the wrist computer are later rounds.
- A figure's light is sampled every redraw. Fine for six; sample every few redraws when there are twenty guards.
- Each body part is its own draw call (about 17 a figure). Batch them if guards ever cost more than the world.
- Moving lights have no shadows inside the rooms they reach, and no visible beam in the air. A cone of faint additive haze would sell the searchlight.
- Vertex light can't show a shadow smaller than a room's cell (ENGINE §4). If small shadows matter, split faces finer near lamps only.
- Texture set gaps to paint as levels need them: posters and notices, more signs, a second wall for living quarters, wooden floor, a helipad marking, more faces. Hand repaints go in `assets/textures/custom`.
- The run cycle is the walk with bigger angles: no moment with both feet off the ground, and feet slide a little. Fine from across a room; look again when guards chase (R6).
- The texture tool's tile check steps over joints up to 4 pixels wide. A wider deliberate border would need the texture marked as not tiling.
- Open areas: uneven ground and foliage (D-51) need an answer before Mission 8.

## Feedback not yet acted on

- **The rig's layout is "a bit weird/awkward"** (Gavin, 23 Dec 2026, after R12): "i probably need to give you more of a design once we do actual missions". The rig grew a bay at a time as a test rig and was never laid out as a place. Not being reworked now. **For every real mission, ask Gavin for a layout before building**, and don't take the rig as the model for one.

## Mission loop: left out of R12

Nobody had played the rig's mission when these were written.

- **Hostages, the rest of BRIEF §9:** stop when you hold up; hide behind you in a fight; a small status icon each while one is with you or in danger; a per-mission limit on losses (the Rescue count does that job for now).
- **Civilians** only cower. Wanted: running for somewhere safe, freezing, and helping (opening a door, giving a code) if no gun is pointed at them.
- **Whose blast was it?** Every blast is counted as the player's, so a guard's grenade that kills another guard is your kill and breaks a "kill nobody" rule. Blasts need an owner.
- **"Never seen"** means no guard spotted you for certain. A camera or a spotlight catching you raises the alarm but doesn't count as seen.
- **Sound and voice for the mission:** objective done, objective failed, mission complete, and the handler's radio lines (BRIEF §11: a small portrait and a garbled voice) are words on the screen only.
- **The wrist computer as an arm:** the view dropping to a modelled forearm (BRIEF §11). Settings on it. A page too long for the screen is cut off, not scrolled.
- **Results:** target-time cheats; best times kept; "play it again" is the only way on.
- **Looks:** about thirty outfits, eleven hats and nine faces in `LOOKS.md` are still to draw, each when its mission is built. The white coat's skirts were narrowed after one look and not looked at again. A woman is as tall as a man; a shorter build needs every clip's hip heights scaled.
- **The kneel and the cower** have been seen once, standing still, from the front.
- **Objectives the rig doesn't use** (Reach, Use, Open, Disable, Protect, Eliminate, Capture) are tested on a two-room level only.
- **The bot** does every job on the route whatever the difficulty asks, and frees the crew last. It can't choose an order, and it never checks who is behind its target.
- **A terminal's jobs** other than copying files can't be an objective: they leave nothing behind to look at.
- `RigBot.cs` is 572 lines and `GuardMindTests.cs` 549: split when next touched.

## Level designer: left out of R11

Nobody had used the designer when these were written; Gavin's first session will reorder them and add to them.

- **Sound on the plan:** how far a shot or a footstep carries from the pointer, through portals and doors (`SoundPaths` has the answer; only the drawing is missing).
- **Sight as it really is:** a guard's view is drawn as a plain 90° cone to 12 m. It should stop at walls and use the sight table.
- **One wall, one texture:** a room's walls all wear one texture. Painting a single wall needs the level format to hold it.
- **Copy and paste; picking several things;** dragging a box round a group.
- **Turning:** a room or a crate can't be rotated. Crates sit square to the grid.
- **A doorway can't be moved or resized once cut:** delete its two small rooms and cut it again.
- **Glass and drums** are crates with a box ticked in Properties, not tools of their own.
- **Terminals' lines and a guard's "chats with"** can't be edited in the panels (the commands exist).
- **The mission panel** (R12) shows only when nothing is picked, and targets are typed as names; clicking things in the plan to add them would save the typing.
- **The window's own X closes without asking or autosaving.** File, Close does autosave a named level.
- **Dear ImGui's assertions stop the program with a dialog.** One is known and avoided (ENGINE §10). A build of cimgui without assertions, or a check of every panel by the pretend pointer in `dev.ps1 check`, would make this safe.
- **A bot that plays a designed level** end to end: needs objectives (R12).
- `--pointer`, `--tool` and `--edit-play` have no tests of their own; they are tools for stills.

## Ideas

- **More looks and types of people (Gavin, 23 Dec 2026; for R11 or R12).** "Maybe add on to those rounds more NPC/guard looks and types, possibly a woman in dress base for when we do embassy mission so not everyone is a dude." Today every figure is one male body in one of two outfits (guard, officer). Wanted: a second body base, a woman, with a dress as one of her outfits (the skirt as its own shaped part or parts, so hit zones still follow what is drawn); more outfits and faces on both bases (civilian suit, scientist's coat, mechanic's overalls, a second guard uniform, hair and hats); and more guard types where a mission wants them (see "More guard types" below). Belongs with R12, where civilians and hostages arrive and need to be told from guards at a glance; the designer (R11) needs only to be able to pick an outfit by name. **Plan it from the campaign first** (Gavin, same day: "look at mission and campaign and plan the looks to suit and cover all of those levels"): read `CAMPAIGN.md` and `STORY.md`, list who appears in each of the twelve missions (guards by place and climate, officers, civilians, staff, the named cast), and settle one table of bases, outfits and faces that covers all of them before drawing any.

- **Mission rules of engagement (Gavin, 23 Dec 2026; for the mission system, after M5).** "We will eventually want mission failure for innocents or mission failure for killing anyone, or being caught at certain mission stages. We also want an area where you get radioed in with license to kill on some missions that switch mode." As a mission has stages, each stage carries rules: fail if an innocent is killed; fail if anyone is killed (knock-outs allowed: the strike and hold-up are the tools, D-81); fail if you are caught (spotted for sure, or the alarm raised). Reaching a marked area, or an objective, can change the rules mid-mission: a radio message gives licence to kill and the stage's rules switch. What the engine needs for it: figures marked innocent (civilians, scientists) who never fight; kills and knock-outs counted apart (already wanted for the results screen); a "caught" signal (spotted and alarm events exist); trigger areas as rooms or boxes in a room; a radio line (the subtitle line and wordless voice exist); and the HUD saying which rules are in force when they change. Belongs in CAMPAIGN.md's objectives once the mission system is designed; agree with Gavin which missions use which.
- Target-time cheats: big heads, paintball decals, unlimited ammo.
- Replays recorded from the sim's seed and input stream.
- Classic single-stick control preset.
- Share a mission as one file; export a stand-alone game.
- Split-screen multiplayer. Out of scope for now, but avoid assuming a single player in the sim where it costs nothing.
- Machine pistol, one in each hand.
- More guard types: a sniper on a high post, and an armoured heavy who needs head shots.
- Halcyon Platform as a bonus mission: agreed (D-87), built at the end.

## Before release

The game is being released publicly (D-211, [R38](rounds/R38_RELEASE.md)). Third-party notices and licences are done. Still open:

- Check the name SilverSight for clashes with existing products.
- Sweep names, text, levels and music for anything too close to existing IP. Only a search for the obvious names has been done.
- The installer isn't signed. `publish.bat -Sign` is ready if Gavin gets a certificate.

## From R14's first feedback (23 Dec 2026)

- **Voices: a setting for noises or spoken words** (Gavin, 23 Dec 2026: "we can always option gate noises vs voices later"). The clips are made (D-128); the murmur is still there underneath for any line without one. Also a theme per level rather than one for all, and whether an alert guard should be blunted by the dark. Earlier note follows. (Gavin: "maybe we eventually replace these with actual voice clips generated via the third party lib polygunner uses"). PolyGunner's `tools/voicegen` runs eSpeak NG by hand to make speech, then its own vocoder. eSpeak NG is GPL-3.0: the program, not what it says, so clips can ship, but it is a tool run offline and not a package. Needs Gavin's yes, and a treatment that sounds like a man and not a ship's computer.
- **The photograph growing into the live view** on going in (spec, screen 8). Today it is a fade through black. Needs the site photographs to exist first.
- **Several shots at the lens, one sticking** (his other idea for the title). The shot now lands where the ring ends up instead.
- **Dossier notes in the level designer:** `MissionDef.Notes`, `Place` and `When` can only be written in code or by hand in the level file.
- **A texture and a test for fire and smoke.** The puff is drawn in code and has only been seen in one still.
- **Smoke runs that never finish**, about one in ten, no error. Find out why.
- **British voices.** The clips are Piper's now (D-129) but the three speakers are American, because no British male voice is MIT or freer. `en_GB-vctk` (many British men), `en_GB-aru` and `en_GB-alba` are CC BY 4.0, attribution only. Gavin to say if that will do, above all for Hask on the radio.
- **Left from R14's items 1 to 5:** `RECALLED` and a `FALL` cause need the game to be able to fail a mission without a death; the spy in the 3D engine with its own turn-and-aim clip, if the flat one is not enough; a true black and white death frame (needs a shader); site photographs for cases other than the stand-in; a volume setting rather than music on or off; the designer is shelved (D-130).
- **Sight and bullets across open water (R15, suspected, not checked).** Drawing now shows every railed outdoor room from any other, but guards' sight and shots still follow rooms and their joins. A guard on one gantry may not see or hit the player on another across the gap, and the player's shots may stop at the rail. Check with a test; if so, the gap needs rooms of air, or sight needs a rule for rails.
- **Halcyon Platform (R15), not done:** a bot that plays it end to end, loud and quiet, as the first rig has; a sea that moves; a theme of its own for each level; rails on an edge that has an opening in it (the engine draws wall there, which is why the gantries are cut into pieces); the speedboat as something you step onto.
- **BARRACKS (R13), not done:** buildings set at an angle (the yard only cuts ground round blocks on the axes: the main thing between the camp and "not too orthogonal"); ground that rises and falls; people and guard numbers that change with clearance (the commandant awake at his desk on Covert); a site photograph for a campaign case; manned watchtowers; a fence that stops a thrown grenade; a bot that plays it through, loud and quiet; a way to open a named case's dossier from the command line for stills.
- **TRAIN (R16), not done:** falling off a roof; the rear receding instead of vanishing; sway and the sound of wheels; a jump at a passing water tower instead of a step; the hidden bug CAMPAIGN lists; a count of passengers lost on the HUD; a sound for the kettle; guards who can sit; a bot that plays it through. The old rig's Covert table wants measuring again now that bodies do not raise the alarm (D-138).
- **From the hostile reviews (24 to 25 Dec 2026), not done:** each of `ai/rounds/R13`, `R15`, `R16`, `R17`, `R18`, `R19` has a "Known, not done" list or open questions. The general ones: a challenge before fire for an unarmed man; hiding as the play in VIENNA; SAFEHOUSE's waves re-timed so something reaches you every twenty to thirty seconds; tenants and the caretaker at risk; whether a round that leaves the rooms should be gone in every level; a second review of EMBASSY and a third of BARRACKS; whole-mission bot runs with guards live for every level.

## Left from the play-test fixes of 24 Dec 2026

- TRAIN: the intercom variant of the "made" rule (a soldier who makes you must reach an intercom to warn the other cars), written up in R16 and not built.
- The kneeling `cower` and `held` poses probably lean and look backwards, as the seated cower did.
- A door whose key lock is destroyed still opens to the key, though the message says it is sealed. Hostages behind a sealed door don't fail the rescue.
- Floating-things check (`FloatingThingsTests`) is asserted for VIENNA and SAFEHOUSE only. Unlooked-at hits: EMBASSY about 25 (cloakroom racks, coats, hats), BARRACKS 7, PLATFORM 8, TRAIN 147 (mostly under-floor running gear, likely false).
- EMBASSY: climbing a ladder or ivy is not itself a cover fault; women's small-talk lines have no voice; people don't turn to face you when they speak.
- SAFEHOUSE: the men inside aren't scaled by clearance; heading down before the siege ends meets no late men; the hold itself is still mostly waiting.
- VIENNA: no police beat enters the church; the seat gives the word even if the agent has fled; turned scenery isn't drawn inside a turned roofed room.
- Badges: nobody has shown by play that each offered badge can be earned ("Never seen" in VIENNA, TRAIN and EMBASSY are the ones to try; the offers were gone through on paper on 28 Dec 2026, D-292); the in-mission results panel doesn't show them; `PaperScreens.Cases.cs` is past 500 lines.

## Left from ARCHIVE's play-test and THE STORY (24 Dec 2026)

- ARCHIVE: no gauge for the 30 s recharge; cameras don't show where they look; a torch isn't drawn in the hand and doesn't light its holder; the Nightcap works on Marsh and the Chief; the Chief's outfit is a placeholder; the grid is probably easy now; the whole-mission run still has no night staff in it.
- THE STORY: SAFEHOUSE, EMBASSY and ARCHIVE need their evidence items placed (`safehouse.visitors`, `embassy.guestlist`, `archive.carbon`); evidence counts only if the case is closed holding it; pictures are flat drawn heads, not the game's figures; the folder is 11 to 14 spreads long.
- Gavin on music: "Theyre all beginning to sound a little too similar"; older themes could be revisited as variants.

## For the hostile review of levels 7 on (Gavin, 24 Dec 2026)

- JUNGLE: "some odd trees and sparse texturing/static water texturing that looks a bit ugly". Gavin: revisit in a hostile review once the next few levels exist, as was done for the earlier ones.
- JUNGLE: the land was not made longer when soldiers were added; longer lead-up ground is still open.
- The Gadget key still detonates on levels that issue no detonator (none do now but JUNGLE); fold the kettle's key the same way if wanted.
- JUNGLE, after the second play (Gavin): "its a bit weird being able to get to the other side of the door pre letting in the commandos"; make the level "slightly more linear, possibly even some snipers or people on machine gun turrets or something to change it up, the water flowing down and better edges to the stage. Let a hostile review figure it out later".
- All levels (Gavin): "the levels tend to feel a bit too broad/open so you can bypass a lot of them vs a run/gun style approach". New levels are built linear; the review should ask of each older one what can be bypassed.
- The hostile review is of SHIPYARD, JUNGLE, BLACKSITE and OBSERVATORY together, once the last two are in.

## Left from the play-test of 25 Dec 2026 (PRISON, TOWER, SUMMIT, JUNGLE, CAVES)

Each level's round file has the table of what was done ("Feedback"). What was not:

- PRISON: quiet stops at the gear, as Gavin chose; a quiet way on the upper floors was his third option and was not built. The creep has only been done by a bot that knows the route: whether a person finds the showers in time and the service door is not known.
- CAVES: the signal lamp is still lit by any alarm anywhere (his choice). The other two options offered were a runner who must reach the lamp and can be stopped, or only the beach's alarm counting; try one if easing the garrison is not enough. If they still spot him too easily, change the torch (a switch, or less spill), not the same four numbers again.
- TOWER: the fight with 26 on duty and 23 in parties has not been tried by a bot or a person. No level but TOWER, ARCHIVE and the old rig has beams; the middle of the campaign still has few devices.
- SUMMIT: 40 on duty and pairs are guesses aimed at Agent; Secret and Covert were not looked at separately.
- Steel-cased readers (`DeviceDef.Armoured`) are on PRISON, SUMMIT and SHIPYARD only. PLATFORM, ARCHIVE and the rest keep D-154 (a destroyed reader fails what it seals); a stray round can still do that there.
- Subtitles: a line longer than about 150 letters stays the full 12 s; nothing queues two story lines said within a second of each other (the second replaces the first).
- SHIPYARD was not in this batch of notes.

## Offered and not chosen (25 Dec 2026, `proposals/FINALE_OPTIONS.md`)

- Missions for other gaps in the story: BORDER (after SAFEHOUSE: home across a frontier), OPERA (after EMBASSY: Corvane asks to talk; he is otherwise seen once before the fight in LAIR), LODGINGS (after ARCHIVE: Hask's rooms the night he goes). Each has a paragraph and a place on `proposals/story_gaps.png`.
- One more bonus mission ("None for now"): BRIDGE (nine years ago, the job in the missing week, Corvane as your partner), RANGE (Quill's proving ground against the clock), MERIDIAN (the house with the long table, with all the evidence). Each has a map.
- LAIR's other layouts (the ride as the whole level; the crater in rings) and COUNTDOWN's (up the silo; three wings), and one long clock for COUNTDOWN in place of terminals that buy time.

## Small bugs from Gavin's play (25 Dec 2026): to fix later

- (FREIGHTER's sky-high door is fixed: R36's log.)
- The ending (R36): STORY §3's count of Meridian symbols walked past, and the dossier unlocked with Ellery's signatures circled, are not built. Half way round the escape's turn there is a second or two of empty sea.

## More bonus missions (Gavin, 25 Dec 2026): for later

"We might also have one for beating all missions on secret, and one for covert as well later", as the best console spy shooters of the period rewarded each difficulty. PLATFORM is the first, for finishing the game at all (D-199). The three sketched in `proposals/FINALE_OPTIONS.md` (BRIDGE, RANGE, MERIDIAN) are the candidates; since Act Two was planned, TRIAL covers most of RANGE and MANSION most of MERIDIAN, which leaves BRIDGE. `Cases.StateOf` is where a bonus file's seal is decided.

## Act Two (27 Dec 2026)

Planned in `ACT2.md`; its open questions are in §8 there. Kept here so they aren't lost:

- Act One's last credits line changes from "SPARROW WILL BE BACK, TOKENS PERMITTING." to "THE STORY CONTINUES IN ACT 2" (Gavin). Built; a release shows it, and Act Two, only once `Cases.ActTwoReady` is turned on (R45's constant).
- HAVEN has no checkpoint (Gavin, 27 Dec 2026). If playing it says otherwise, COUNTDOWN's escape wants the same rule ("Left by R36").
- Guards who throw flashbangs, and guards who spot a trip bomb on Covert: not in R40.
- A third act is what Act Two's last scene sets up, with a file marked HELIOS (Gavin, 30 Dec 2026; it was to be ENDGAME): see below.
- **RESCUE** has taken FLEDGLING's place as the bonus mission (Gavin, 30 Dec 2026; D-520). Its draft brief is `rounds/R58_RESCUE.md`. The desk's sealed folder is still called Fledgling in the code. With it, ESCAPE changes too: Sparrow seen upside down on a rope in the cell across, and the gantry over the cells (Gavin, 30 Dec 2026).
- FLEDGLING's idea, if another bonus is ever wanted: Eaglet's first training, a stealth course in the jungle in stages (a wire crawl, huts, a river, a watchtower), instructors with paint guns, nothing that kills, pretend intelligence to carry back out, and a walk back to the last flag when caught.

## Act Three: first ideas (27 Dec 2026)

Nothing is agreed beyond Gavin's lines, and nothing is to be built. Spoilers for Act Two. Its file is marked **HELIOS** (it was ENDGAME when these were written), and the epilogue leaves three things to pick up: the world is hunting the Registry, Sparrow is written off as decommissioned, and the councillor says the sun will be up soon (R59).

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
- **Drone guns** are met first as plain enemies, in Act Two's FORTRESS and HAVEN (Gavin; `ACT2.md` §3), so that hacking one means something.
- **The other way round.** One mission has you as Sparrow on the roof, covering Eagle through the windows.
- **Two rules.** The partner never finishes an objective for you, and can't die by accident.
- **Music.** The other one's riff comes in just before the help lands.
- **The finale** breaks the pattern once: one mission that switches between them and ends with both in the room with the grey-haired man.
- **The question of the act** isn't who he is, which a sharp player knows by then, but how two agents of an office that only keeps records bring down a man the world trusts.

Already in the engine to start from: JUNGLE's allies, breakers and lamps, cameras and their recorder, doors unlocked by an objective. CHAMBERS (R44) adds a whole building going dark. Build that so a script or a radio call can trigger it, not only a breaker.

## Guards as a group: left over from R39 (27 Dec 2026)

Gavin's three notes from playing the whole game on Secret Agent were R39 and are built.

- **LAIR is harder** for the bots on Secret and Covert Agent (the round file has the table). No men were moved. If it feels unfair, `GuardTuning.NextTeamSeconds` is the first number to try, then fewer men.
- Guards who hold don't look for cover or step out of a doorway; they stand where the shot found them.
- They say nothing new: no line for "hold here" or "with me".
- `People.cs`, `LaunchOptions.cs`, `Figures.cs` and `WeaponDefinition.cs` are past 500 lines: split when next touched.

## Left by R48 (28 Dec 2026)

- **For Gavin to judge in play:** whether 22 m of sight in the dust is right, and whether men picked off from beyond it should run for cover or come looking. Now they mostly do neither for a quiet gun.
- Quill talks the player through the relay even if its generator has already been blown up.
- With everybody alive on Covert Agent every view is over the shapes budget: 7,688 of 5,000 from the rim, some 370 for each man in sight. Frames are far inside theirs (p99 3 ms of 16.7). A plainer figure still, beyond 70 m, would bring it back.
- No comment on a helicopter brought down on Agent or Secret Agent.
- One still in about sixty came out wholly black and was right when taken again; perhaps the same unexplained fault as the smoke run that hangs.

## Left by R47 (28 Dec 2026)

- **For Gavin to judge in play:** the rescue's clock (120, 100, 85 s), how long each target stays up, and whether Covert Agent's one mistake is fair in Pemberton's room.
- The bookcase inside the parlour's door fills the view as you come in.
- The board in the hall never shows Eaglet's own time; only Quill speaks of it.
- No bot plays TRIAL from start to finish in one go.

## Left by R46 (28 Dec 2026)

- **Idea worth asking Gavin about:** a lever in the signal cabin that holds a train at red, or sends one early at men on the line.
- Cut a strip light at the door as each lot comes down the vents. A second way to flank in the door hall. Guards tapping tiles as they search.
- **On screen:** the radio's text can overlap MISSION FAILED; A TRAIN IS COMING could sit better; subtitles could do with a dark band behind them.
- Torches burn out pale tiles: cap their brightness on light walls.
- `GameSim.cs` is 527 lines: split by concern.

## Left by R44 (28 Dec 2026)

- **For Gavin to judge in play:** whether Covert Agent is now fair (D-343), the seized hostage, and Dray's lines.
- The route is about 86 s of plain running. The foyer and the east passage aren't used until the way out.
- Dray has no clips for a guard's ordinary shouts, so he may be silent in the fight.
- Looks: the panel, the breaker and the copier share one small console.
- The basement cameras in the plan were left out.
- Beams and tracers may not be green through the goggles (P0's note): check in play.
- The bench sometimes sits at 32 frames a second for the later views with almost no work in them: find out whether that is the window being in the background.
## Left by R43 (28 Dec 2026)

- **SIEGE's Stroud** (voice "sr") is not treated as a voice on a radio when their clips load (`VoiceEffects.For`), as Quill's now is.
- **Files past 500 lines:** `Missions/Mission.cs` (about 720) and `World/MissionDef.cs` (about 680) should be split by concern.
- **RAID's dock is near the budget** for flat triangles (19,452 of 20,000): take something out before adding anything there.
- **A blast that does the player's work for them:** a guard's grenade still breaks generators and other devices in reach, though no longer vans or gates (D-312).

## Left by R42 (28 Dec 2026)

- Not made: steam from a grating; newspapers the first two agents fold; hotel notepaper for the dossiers of missions 2 to 5, which use the ordinary folder.
- The bench doesn't cover a chase: four agents and fallen bodies in the widest view may pass the 5,000 shapes budget.

## Left by R41 (27 Dec 2026)

- **The surveillance on Covert** makes no difference a bot can show (25 in 48 either way). If restarting it doesn't feel worth it, make the men who are ready worse to meet, not the unwarned ones easier.
- **Thunder should be muffled a bit indoors** (Gavin, 27 Dec 2026, "small one for later"). It plays at one volume wherever you are (`SoundDirector.Storm.cs`, `ThunderVolume`); needs a duller, quieter version under a roof, and perhaps in between by a broken window.
- **Freed hostages** walk to the roof and are gone; nobody is seen waiting there.
- **No dust falls** in the house after the attack, and rain isn't heard louder by a window.
- **Two files past 500 lines** that this round added to: `World/MissionDef.cs` and `Audio/Voices.cs`.

## Left by R40 (27 Dec 2026)

- Every new sound and all three of Eaglet's riffs are unheard.
- A broken window comes back whole when the bay's button springs it again. In a mission a window is come through once.
- No guard carries or drops the Crimson 8 yet, though one that did would feed the same slot.
- The people in the bay stand about; none has a line to say about a flash, smoke or luggage.
- `LaunchOptions.cs` is still past 500 lines (631) and was touched here without being split: its reading could go to a file of its own. So are `GearView.cs`, `SoundDirector.cs`, `LevelDef.cs`, `MissionDef.cs` and `LevelBuilder.cs`.

## Gavin's play of the four new levels (25 Dec 2026)

He played all four: "actually decent and not too hard at all, if anything somewhat straightforward but I like them generally". Do not ease them. Everything he asked for from it was R35 and R36, and is done.

## Left by R37 (26 Dec 2026)

- The credits' music and timing want a pass by ear and eye (`rounds/R37_CREDITS.md`, "What to listen and look for"). If every hit is early or late by the same amount, one offset in `GameHost.Credits.cs` moves them all.
- At 4:3 the figure running down the volcano leaves the picture before the scene ends.

## Left by R36 (26 Dec 2026)

- LAIR: his car does not pull ahead of yours (rooms cannot move); he walks in ahead of you instead. The duel's middle winning time on Agent is about three minutes by bot: too long?
- COUNTDOWN: no checkpoint before the escape, so dying to its clock replays the mission; Covert's count was not fought by the bot; the gas ending has no choking pose; Varrick falls out of sight behind his desk from in front of the glass; the unused `launch_clock` texture can go.

## Left by R35 (25 Dec 2026)

- The magnum in the hand reads pale tan under warm lamps: the silver texture wants an eye on it, or a darker steel for sights, hammer and flutes.
- No gun has been seen in a guard's hand; the Krieg's and magnum's held shapes are a few boxes.
- Explicit ammunition pickups (a box of a kind, not a gun's "dead drop") if levels come to want them; the magnum has no ammunition lying in any level, only what officers drop.
- The on-screen hint lines (`RadioCueDef.Seen`) were placed from the level code: walk each level and check they fire where they should. BARRACKS' three and SUMMIT's one are the likeliest to be off.
- BARRACKS' dossier is four spreads with a blank page; EMBASSY's and ARCHIVE's may be as long.
- A volume changed while paused takes effect on resume. The F keys still work without `--debug`.
- BARRACKS' and SAFEHOUSE's site photos are foreground-heavy; CAVES' and TOWER's are dark.
- The score is unheard: expect a pass by ear (`R35_SCORE.md` has a "listen for" list, and a way to write every loop to a WAV). `--dump-sounds` writes only PLATFORM's theme. `Music.Band.cs` is at the split limit.
- `FairnessTests` fails in a fresh checkout until `artifacts/` exists: it wants a `Directory.CreateDirectory`.
- Quill's notes in CAVES and JUNGLE and any other text that names the rifle as issued: check against the loadouts.

## Left by the reviews of the four new levels (R34, 25 Dec 2026)

Each `rounds/R34_<LEVEL>.md` has the full list under "left, and why".

- **All four:** Agent may be too hard for an average player (bots only; D-191). No site photo for any dossier. No voice clip has been listened to. The ending's three scenes after COUNTDOWN are not built.
- **A rule for who comes at which clearance**, so WORKSHOP can send fewer men on Agent only.
- **WORKSHOP:** "over the wall" is a walled stair that reads as a blank box; men who reach Quill only stand by him; the car has no light or engine sound; Quill has a guard's voice; lathe, drill and hoist are boxes.
- **FREIGHTER:** still shorter than CAVES (a second task on the bridge?); rain, lamps and deck do not lean with the sea; the gangway does not swing; crew below still in orange overalls; the briefing does not mention the engine room.
- **LAIR:** the whole stretch comes to the first shot; the works car kills some of the garrison; a strafing player can fall into the lava; the tubes' roof is stepped; Corvane says "on the sideboard" of a letter on a small table; Quill's note does not mention vests or padlocks; the duel is lenient for a good player who arrives fresh.
- **COUNTDOWN:** the count on the walls is a still picture (03:59, while Agent starts at 3:00); no men seen on other gantries (needs an opening through a floor); the missile leaves without flame; falling roof has no dust; a grenade over a rail lies in the air; the three 14 s waits at gates want playing.
- **Engine:** a railed room edge with an opening is drawn as a wall; one stretch of a room's side holds only one opening (no window over a door).

## Act One against Act Two: what the read-through found (31 Dec 2026)

Asked for by Gavin ("a simple continuity check on act 1 dialog"). **Nothing below is changed yet: waiting for Gavin's word.**

- **EMBASSY has no grey-haired man.** STORY has him there, wishing you good evening, with the cufflink. Nobody in the level says it and nobody wears his look, so "Good evening" in CHAMBERS and RETREAT points back at nothing.
- **JUNGLE's page in the story folder is blank** ("Not yet written up."), though it is the mission in which Ellery turns.
- **COUNTDOWN's page has the old end:** "His floor went, and he with it." In the game his own guns turn on him (D-203).
- **Sparrow is called a man, aloud:** ARCHIVE, Marsh ("the look of a man", "He is with me, and he is late"); PRISON, Ellery ("He has his things"); COUNTDOWN, Varrick ("Kill him! He is one man", "stop him touching my boxes"). EMBASSY, a guest ("there's a good fellow"). Each needs its clip said again. The guards' own shouts ("Lost him.") are every level's, and are guesses by people who don't know who it is: leave.
- **VIENNA, Marsh signs "M."** and everywhere else "O.".
- **Hask's card in Act One's folder says UNDER REVIEW to the end,** though Ellery is known to be WARDEN from JUNGLE on, and he is Chief by the last scene.

## From R59 (EPILOGUE)

- **From its second review, not done:** the news at 4:3 shows one of the two question marks and the edge of the other; the shade of Hask's lamp is darker than its light; the pen's stroke touches the E. Three credits have little joke in them ("Waterfall plumbing by", "Helmets that don't help", "Clouds by").
- **Act One's times to beat are still guesses,** most of them. Act Two's were set from Gavin's own times (D-585); a list of theirs for Act One would do the same.
- **The clouds' scene has not been timed.** The bench measures levels, not the reel. It has the most to draw of any of them; if it stutters, `NearClouds` in `ReelPainter.Fire.cs` is the number.

- **The drawer has room for one CREDITS entry,** so it plays Act Two's once that is finished; Act One's are then reached through its story folder (D-570). A choice of the two would want a longer label.
- **The credits' music and timing want a pass by ear and eye,** as Act One's did. If every hit is early or late by the same amount, it is the offset in `GameHost.Credits.cs`, for both reels.

## From R57 (HAVEN)

- **Stroud's scene can't be skipped** (42 seconds; D-550, D-561). If it grates on a second try, let a key end it, but only once it has been seen through.
- **From the play review, left:** the runway is a plain slab from the air; the airfield's other planes stand on empty ground; more steam and men about while Singapore's dose goes in; the stripe on the stairs breaks at the landings; the flames have hard edges.
- **A bot once stood stuck on the residence stairs** (`home.stair.25`), never explained. A later one, on the south stairs, was traced: it never corrected its aim and shot at the same furniture until its time ran out. Probably the same. Only HAVEN's bots aim afresh (`FighterBot.AimsAfreshSeconds`); the older missions' numbers were measured without.
- **Unnamed numbers** in `GameSim.Partner.cs` and `GameSim.Ramp.cs`: name them when they are tuned. `GameSim.cs` is 587 lines and wants splitting.
- **Bots on Covert Agent mostly die to the drone guns at the second and third doors.** If Gavin does too, those are the guns to thin.

## From R56 (SURFACE)

- **Guards in crowded rooms, everywhere.** They look for a way round the first 48 things in a room, scenery included, and walk into the rest. `LevelDef.WaysRoundSolidFirst` counts solid things first. It is better, but only SURFACE has it, because it makes UNDERWORKS, AIRPORT and QUARRY harder than they were passed at (D-524). Turning it on elsewhere means balancing those again.
- **Voice clips are named by a line's first letters.** A line changed after that point keeps the old clip and nothing notices: delete the clip when a line changes.
- **A real clock for the missiles** in SURFACE, if the spoken count wants teeth (D-534).
- **Dressing the play review asked for and that was left:** the four corner lanes are bare; the lake's edge is ruler-straight; the control room has no map of the runway.
- **SURFACE's drawing** is over both triangle budgets (D-526, D-540). If a laptop struggles, plainer planes for far off come first.

## From R55 (FORTRESS)

- **Walls that flickered under emergency light** (Gavin, 30 Dec 2026): never reproduced. Two likely causes were mended; if it is seen again, note the room and which way you faced.
- **Not tried by a person or a test:** grenades beside the tanks, and shooting tanks through the airlock's windows.
- **The outdoor views are over the shapes budget** (D-513). Try it on a laptop.
- **A rail with an opening is drawn as a wall** (also under Engine, from R31): it caught this level twice. The engine could cut the gap itself; other levels may be hiding the same fault.
- **Files past 500 lines** that this round touched: `LevelDef.cs`, `MissionDef.cs`, `Mission.cs`, `GameSim.cs`, `Routes.cs`. Split by concern when next touched.

## From R54 (ESCAPE)

- Raised by the as-played review and left, since Gavin liked it as it is (D-492): the walls ask only that you keep going; most bots that die do it in the shed; Sparrow can say "now the keys" to somebody who has them.
- On Secret and Covert Agent nothing is said if you have no way left to wreck the snowmobiles.
- The planes and other vehicles still take the last corner of a flat piece from the other three (`VehicleModel.Sheet`), which can leave slits. `Skin` and `Plate` don't; the snowmobile and (since 30 Dec 2026) the speedboat use them.
- Men who follow late come through rooms already cleared. The screen warns of them.

## From R53 (RETREAT)

- **To judge by play:** the pause before they come, and whether the run home still frightens; the mess, bunks and plant room, and how many men are in them; the outboards, by ear; whether 51 seconds held at gunpoint before the hand is too long.
- Covert Agent is all or nothing for the bots, as elsewhere: near-perfect wins 30 in 32, good none in 32 when last measured. There is no vest on Covert.
- Somebody who runs before Hask has finished the order is home before they are seen (D-477).
- The long room has nothing moving in it once everybody is on their mark. A guard who walks round behind you would help.
- The sky doesn't change as the light does (D-472). A level has one sky.
- The palms cost about two and a half times the triangle budget (D-468); try it on a laptop.
- The beach, the ravine and the great fall are distinct; the forest between has one landmark in each stretch and could have more.

## From R52 (PLANE)

- **The three bays are over the triangle budget** (7,656 shapes against 5,000; D-451). Try it on a laptop; if it is slow, draw the far rows of seats as one box each.
- **Leaving the computer late** (all four lots already come) still means a second minute with nobody in it. It is only a wait, and nothing is gained by it; spare men would fix it.
- **The capture's music, and the engines, go on under the report** until it is left, as every level's theme does. To judge by ear.
- **How hard the quiet hold is for a person** isn't known: only a planner that sees ahead has crossed it.

## From R51 (AIRPORT)

- **The halls are over the shapes budget** (D-428). They hold their frame time here; the bench has never been run on a laptop.
- **The terminal is lost to the far plane at 400 m,** about when the ramp starts to come up. It reads as fading away; a few lamps drawn past that would show the airport for longer.
- **Somebody who stands in the plane's road** is taken aboard when the ramp reaches them, from under it. It takes trying.
- **The notices about wires, shelves and privacy are Quill's own jokes** and hang in other levels too, where they may not belong either.

## From R50 (UNDERWORKS)

- **The prisoner in the lab runs the moment the bag is off,** so the face is only seen from the door's side. A second's pause first would show it.
- **The bridges are walls of rock with planks or concrete on top,** seen from the side: a room's floor goes down to the next room's. A room that hangs over another would need the engine.
- **The `sandbags` texture reads as a brick wall,** here and in a dozen other levels: one repaint would mend them all, but Gavin has passed those as they are.
- MANSION's potted plants are drawn as boxes, lids and all, as this level's was: a line in the air over each (`Mansion.Fitter.cs`, `Plant`).
- **Sparrow is a small figure at the back of a big room** when Hask names them. A slower walk out of real shadow, or a lamp that comes on, might say "from the shadows" better. For Gavin's eye first.
- **Stroud's welcome is on our own radio,** and is meant for his men; loudspeakers might suit it better.
- `LairDuelBot` now picks up guns the level has placed, and goes for the nearest it can walk to. LAIR's rows still pass with it.

## From R49 (MANSION)

- No bot plays MANSION in one run from the rise to the way below; it is proven in five stretches.
- `RoomDef.SceneryInside` would save drawing on other levels with furnished rooms and open sky (STREETS, SAFEHOUSE); only MANSION uses it.
- **Files well past 500 lines** that this round touched: `SoundDirector.cs` (880), `LevelDef.cs` (798), `GearView.cs` (753), `Mission.cs` (749), `People.cs` (740), `MissionDef.cs` (729), `Voices.cs` (658), `LevelView.cs` (645). Split by concern when next touched.
