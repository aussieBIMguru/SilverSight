# R15: Halcyon Platform, rebuilt

*Started 23 Dec 2026 · Milestone: the first real level (outside the twelve) · Unattended ("im going on break so when you finish that unattended...") · Status: Play-test*

## Goal

The rig as a proper mission, to Gavin's own map: in by boat at night, up a leg, across gantries under the rig, in through the lower rooms, up to the hub, and back to the boat. The first rig stays as a demo.

## Gavin's map and notes (23 Dec 2026)

The map is `RIG MAP.png` (his Downloads folder; not copied into the repository). In his words:

- "Starting loadout: Silenced pistol (fully loaded), Unsilenced pistol, Knife, 1 Grenade, No body armor."
- "The guards have mixture of pistols, AK's. Body armor can be picked up 1 place in level except covert."
- "You begin the mission with the gadgets you need on hand already except keycards which are dropped from a guard in the rooms noted."
- "Hostages are taken to helipad, but then fade away and are 'saved' and you can keep playing the mission out."
- "I like the goals you had in previous mission, keep as are roughly, similar look/feel to level, but at night ideally and new gantry environment and speed boat at entry to mission, as well as ensuring the main level fits in the 'rig' above you and has 4 pylons it sits upon. Somewhat decent sea you have under you at start."
- "No more random unmoving guards and rooms, alarmed guards spawn at dead end rooms if needed but they arent sitting there ready to mobilize, no target practice etc. just regular level for this one."
- On the map: "START POINT UP TO GANTRY, CLIMB UP ONE LEG TO GANTRY LEVEL VIA LADDER"; "RETURN TO BOAT ONCE OBJECTIVES COMPLETE TO FINISH MISSION IF ALL GOALS MET"; gantry "some guard patrols here that you can stealthily dispatch if needed or just go for them, no alarms".
- Later: "i want a decent soundtrack made for that mission, espionagey actiony, and a more upbeat/tense version that plays during alarm phases."

## Settled questions

| Question | Answer | By |
|---|---|---|
| The circled letters on the map | A is an alarm button, b a door for the blue card, g a door for the second card | Gavin |
| The generator objective, with no generator on the map | Put a generator room among the rooms under the rig | Gavin |
| "Fully loaded" | A full gun and the usual spare ammunition | Gavin |
| Where the armour is | The guards' room off the hub | Gavin |
| Which guards have pistols | Officers carry pistols and soldiers rifles, as the engine has it; the level mixes the two | Claude |
| What opens the vault | No card: the decoder you carry, or the terminal's menu | Claude |
| Where an alarm's men appear | Three at the far end of the helipad, then three in the store under the rig | Claude |

## What was built

**The level** (`Sim/Levels/PlatformRig.cs`, `.People.cs`; bay `platform`; always night):

| Place | What is there |
|---|---|
| Pontoon, on the sea | The start and the way out. The speedboat on the water beyond the rail; the face of a leg with a ladder, 6.8 m |
| Gantries, under the rig | A walk east to west, a branch north at each end to a platform, a spur to the lower door. Three guards, no alarm button. The rig's underside overhead, four legs and their braces in the sea |
| Lower rooms | Lobby, store, generator room and the stair's foot, all opening into one another. One guard. The generator, with a spot for the charge and two fuel drums |
| Stair | Twenty-one risers up to the hub |
| Hub corridor | One guard walking it; an alarm button at its east end |
| North of the hub | A hostage and his guard; the guards' room: three men, one with the blue card, an alarm button, the armour |
| West, behind the blue door | The barracks room: three guards, an alarm button |
| West of the barracks | The laboratory (the scientist, and a guard with the second card); the second hostage and her guard; and behind the second card's door an anteroom with a camera and a guard |
| Beyond that | The terminal room (files, laser grid, vault door, alarm, camera; the safe's combination on the floor); a post with an officer and an alarm button; the vault: dark, six laser beams, the safe |
| East | The deck (two guards, an alarm button, floodlights) and the helipad, where the crew are safe |

Twenty guards on duty, every one with a route or someone to watch; six more who exist only once the alarm rings.

**New rules in the engine, each with a test:**

- **Absent figures.** A guard held for a wave can be marked hidden: not drawn, not hit, not in the way, until his wave is sent. A hostage who is safe is gone four seconds later.
- **Hostages are safe somewhere other than the way out** (`MissionDef.SafeRooms`).
- **A mission issues its own weapons and gadgets** (`MissionDef.Loadout`, `.Kit`). A level with none still gives every weapon, as the test bays do. The dossier's equipment page lists what is issued.
- **Body armour is an item** (`ItemKind.Armour`), worn when picked up, and not there on Covert (`Difficulty.ArmourToFind`).
- **Scenery:** a prop that may lie outside its room, for the boat, the legs and the underside.
- **The lock check counts a card on a guard**, and a door a reachable terminal offers to open.
- **Starting at the way out says nothing** until you have left and come back with things still to do.

**The desk:** "Halcyon Platform" is now this level. The first rig is under it as "The Old Rig".

**The mission's theme** (`Music.RenderLevelCalm`, `RenderLevelTense`): sixteen bars in D minor at 116 beats a minute, about 33 seconds. Calm: a stepping bass with gaps, cymbal, a rim on two and four, a plucked line, and a tune on a muted horn in every second four bars. Tense: the same bars with the bass on every half beat, a drum on every beat, a snare, horn stabs off the beat and the tune doubled an octave up. They play in step and one fades into the other when you are hunted. It is the theme for every level until there are more.

## Done when

- [x] The level builds with no problems and the checker finds it playable (a test)
- [x] Every room can be reached from the boat with the cards guards carry (a test)
- [x] Loadout, kit, armour, hidden reinforcements, safe rooms and the boat as the way out each have a test
- [x] 0 warnings, 1145 tests pass
- [ ] Played by anyone

## Progress log

**23 Dec 2026, one sitting.** Checked `ai/` first: nothing from another session. Asked Gavin four questions before he left; all four answers were the recommended ones (above). Commit `acfdb78` is the level; the theme followed.

- First build of the level had no trouble joining rooms. The checker objected to the boat and the legs lying outside their room (now scenery), to having no `start` pad, and to every room behind the blue door being unreachable: it did not know a card could come off a guard.
- **The gantries first drew as walled corridors.** An edge is railed only if nothing opens through it; with a link in it, the rest of the edge is wall. The walks are now cut into pieces whose openings take whole edges. A roofed room does not draw the sea past a rail at all, so the gantries are open rooms and their roof is the underside scenery.
- "NOT YET: 4 STILL TO DO" came up at the first step, because the mission starts in its own way out. Fixed in the mission's rule, and the old test that expected it was changed to say why.

## Not seen, not played

**Seen as stills:** the start (the leg and ladder, sea to the left), the pontoon with the boat and the rig over it, a gantry with its rails and a guard, the hub corridor, the deck by night.

**Not seen at all:** any room off the hub; the barracks, laboratory, terminal room, post or vault; the lower rooms; the helipad's marking; the boat close up.

**Not played by anyone, and not walked by a bot:** climbing the ladder, any fight, either hostage being freed and walked to the helipad, a hostage vanishing, the alarm and its six men arriving, the camera, the lasers, the safe, the charge on the generator, finishing at the boat. The tests say every room can be reached and the rules hold; they do not say it is fun, fair or the right size. **The loud and quiet bot runs that measured the first rig do not exist for this level.**

**Not heard:** the theme, calm or tense.

**Things likely to need changing once played:** twenty guards may be too many for a pistol start; the vault's lasers are the first rig's pattern laid across a wider room; the reinforcements at the helipad arrive where the crew have just been lifted from; the sea is the still texture it always was ("somewhat decent sea" got a boat, legs and night, not waves).

## Feedback

**23 Dec 2026, Gavin's first play.** His words, then what happened.

| # | Gavin | Kind | What was done |
|---|---|---|---|
| 1 | "no alarms is brutal on agent, and hostages being shot should only be once you enter their room theres a brief chance to stop the kills, doesnt rgigger otherwise" | Design change | Read as: an alarm anywhere had both captors count down and shoot, so any alarm lost the crew. A captor's count now starts only when you are in the hostage's room with him there, and he has seen you or the alarm is ringing. The count is unchanged (6 s on Agent, 4 s above). An alarm elsewhere kills nobody. D-132. The "raise no alarm" objective was already Covert only and is untouched. |
| 2 | "the main rig underside clips out a lot when on gantry" | Bug | The underside, legs, braces and boat were baked into one gantry's mesh and went whenever that gantry was out of view. Scenery now has its own mesh, drawn whenever the outdoors is in view. Seen in a still from the west gantry looking north. |
| 3 | "theres a light pole in the way on helipad" | Bug | Two posts were in the way: one a pace in front of the hub's deck door, one in the middle of the helipad's far rail. The door's light is now on the wall with no post, and the pad has a post in each far corner. Seen in stills. |
| 4 | "theres a box in the way of blue card door cant get past it" | Bug | A bunk lay across the barracks side of the door (my own shift of it put it there). The bunks are now two each side, clear of the door. Seen in a still. The checker now warns of any solid prop in the middle of an opening, which is what should have caught 3 and 4. |
| 5 | "also can soundtrack use more synth, guitar, agression like goldeneye, less tinny" | Design change | Theme rewritten: see below. |
| 6 | "ideallt there is a core riff/chord progression that the tunes in the game somewhat dabble around, with differing tempos/instrumentation, plays on it and different things, somewhat ties into the silversight jingle at times" | Design change | `Music.Motif` is now the game's motif: the first two bars of the intro theme (D minor climbed, A fallen through), with its chords D minor, B flat, A. The mission's tune opens with it, the desk's bells start with its climb, and the dossier's five bells are it, slowed. D-133. |
| 7 | "small amount of industrial groove to it" | Design change | Struck metal off the beat and a piston's hiss in every bar. |
| 8 | "like not as technoish, but this sort of driving relentless assault music, dnb undertones but espionage tones: industrial groove" and a link to a track for the feel | Design change | The beat is a broken two-step at 160 a minute, not a kick on every beat, with ghost snares and fast cymbals when tense; a growling held bass under the picked one; the tune at half speed over it. I could not listen to the linked track and went by his words. Nothing of it is used. |
| 9 | "still getting most oif the rig pop in/out at the start on gantry, draw disance/limuits maybe" | Bug | Not draw distance. Rooms are drawn only when reached through a join that is on screen, which is right indoors and wrong over open water: a gantry across the gap is seen over the rail, not through a join, so it went whenever its join left the screen. Once the outdoors is in view, every railed room under the sky is now drawn. A test looks four ways from the ladder's head and failed on all four before the fix. **Not seen moving by me.** Suspected and not checked: guards' sight and bullets follow the same joins, so a guard on one gantry may not see or hit you across the water on another (backlog). |
| 10 | "better for outside but you need to wrap the actual rig space under in a box or something... it doesnbt show hen ykou open door and see this" (a screenshot: the lobby as a lit floor and far walls floating over the sea) | Bug | A room is only drawn from inside, so the rooms under the rig had no outside. They now hang in a rusted shell: four walls and a bottom from the gantry floor to the underside, with a gap for the lower door. The underside is cut into four round the stairwell so it can't show inside the stair. Seen in stills from the main gantry, the west gantry and up the stair. |

**The theme now** (`Music.Level.cs`): 32 bars, 48 seconds, D minor. Electric guitar made from plucked-string sums through a soft-clipping amplifier and a speaker filter (muted chugs when calm, open power chords pushed across the bar when tense); saw-and-square bass; snare with a body; a plucked synth where the tune rests; the tune on clean guitar when calm and overdriven lead plus synth when tense. Measured: calm RMS 5090, tense 8672, neither near clipping. **Not heard by me.** First guesses throughout: `RhythmDriveCalm 5`, `RhythmDriveTense 11`, `LeadDriveCalm 2.2`, `LeadDriveTense 7`, `CabinetHertz 2600`, `LevelTempo 116 → 160`, `LevelBeats 64 → 128`.

**Still not played after these fixes:** everything past the blue door, since the bunk stopped him there.

## First hostile review (24 Dec 2026)

Gavin asked for every level to be reviewed "antagonistically", and for each review to ask "does this look convincing for this setting" and "does this look sparse/underdetailed/underpopulated". A fresh session that had not built the level took 75 stills and read the code. Its findings, and what was done. **The layout was not touched:** no room, door, beat, objective, kit or card moved.

| # | Finding | What was done |
|---|---|---|
| 1 | The generator was marked as needed whole, yet destroying it is the Secret Agent objective: doing it printed "DESTROYED: THAT WAS NEEDED" | Flag removed. A test destroys it and checks the objective is done and nothing says it was needed |
| 2 | The decoder in the kit opens any reader, so both cards are optional | **Open question for Gavin, nothing changed.** See below |
| 3 | A reader shot or blown off the wall sealed its door for good without a word | It still seals (a broken reader is never a key), and now says "READER DESTROYED: THE DOOR IS SEALED". Not done: failing the objectives that lie behind it. The vault can still be opened from the terminal; behind the blue or amber door the files, a hostage and the ledger are out of reach and the mission does not say so beyond that line |
| 4 | "Climb one leg" had no leg: the pontoon was a raft alone on the sea | A pier behind the ladder's wall, from the sea to under the gantry. Seen from the west platform |
| 5 | From the helipad the rig was one wall with sky above | An accommodation block over the main level: two storeys of plate, a lit row of windows over the deck, a smaller top storey, a mast and dish. Seen from the pad |
| 6 | South of the deck you looked onto a bare black plate. And the main level does not sit over the legs | Dressed: a derrick 21 m tall, a crane with its jib over the deck's south rail, two tanks with a walkway, pipe racks, containers, a flare boom off the south-west corner. **The offset is an open question for Gavin, nothing moved.** See below |
| 7 | Bunks read as pallets, lockers as ammunition crates, tables as crates | Bunks are a steel frame with a mattress and a pillow; lockers are in door steel; tables are joinery |
| 8 | The generator was a 1.2 m cube in the same texture as the desks | A steel set 1.6 by 2 m and 1.6 m high, its panel on the face you come to, a riser through the roof. The charge spot moved to the new face |
| 9 | Lamps floated: under the gantries' roof, off the pontoon's wall, in the stair shaft | Gantry lamps are on the underside, the pontoon's is on the leg's face, the stair foot's is over its door |
| 10 | From the east gantry the deck's rails showed with no deck under them | A slab under the deck and pad, and two struts |
| 11 | Concrete walls on a steel platform; every room a box with a few props | The accommodation's walls are steel. Every room dressed: see the list below |
| 12 | Solid gantry floors; a flat black underside; empty walks | Gantry floors are grating (the sea shows through). Girders under the slab every six metres, pipe runs on the outside of the lower rooms, a lifebelt and a warning board by the lower door |
| 13 | The helipad was a ring of triangles | An H, six green edge lights flush with the plate, a windsock |
| 14 | The deck was dim and nearly empty | A hose reel, two lifebelts and a muster board on the wall, a painted threshold, painted strips at the rails. The floodlights are unchanged: how bright is his to judge |
| 15 | The south edge at the ladder's head was unrailed over the drop | Rails drawn either side of the ladder. (This row said "they are only looked at": false. Listed under the walk they were a wall; the second review found it. See the second review and open question 5) |
| 16 | The boat was an unlit block with a crate for a seat | A riding light, and a cloth seat |
| 17 | Text: a scientist the briefing says is held but nobody rescues; a charge with no job on Agent; "mess room"; "wind force six" over a flat sea | The briefing now says they "have a company scientist working under guard. Leave her unharmed" (which the standing objective already asks); she is not called held, and nobody is asked to bring her out. Quill's note says the charge is for the generator "if the Section asks for it done". Marsh says "the guards' room off the corridor". "Flat calm" |
| 18 | Tests that claimed more than they proved | Added: the generator objective; a sealed reader on each of the three doors; a route from the ladder's head to all seventeen places; every man with a beat reaching every post on it over four minutes; both alarm waves arriving. Not added: a bot that plays the mission, or walking a hostage to the pad |
| 19 | Stale comments (armour "on the far locker", the code "on the desk", the camera "over the door") | Corrected to what is there |
| 20 | The two men "at the table" stood beside it, one just inside the door | Their posts are at the table's two ends, facing across it |

**What each room has now.** Pontoon: rope, a painted strip at the ladder. Lobby: pipes over the doors, an exit board, two drums. Store: a second rack and a stack (the row the alarm's men appear on is kept clear). Generator room: the set, a fuel tank and feed, a warning board. Stair: nothing (a painted top tread was laid, stopped the player on the stair, and was removed). Hub: pipes along the south wall, a bench, a warning board, a lifebelt. First hostage's room: a bunk, a chair. Guards' room: beds, a kettle and mugs, two chairs, a second run of lockers, a notice. Barracks: nine bunks where there were four, chairs, kit bags. Anteroom: a warning board, a panel. Laboratory: a third bench, a cabinet, glassware. Second hostage's room: a bunk, a chair. Terminal room: a chair, filing cabinets. Post: a chair, a key board. Vault: two stacks of deposit boxes past the last beam.

**Seen as stills after the changes (39):** the rig from all four corners; the helipad looking back at the block; the deck from the door, its south rail two ways, the pad from above; the pontoon, the leg from below, the pontoon from the west platform; the gantries (head, west, east platform, spur door, ladder head, looking up at the girders); and every room. The outside views are very dark, as the level is: the derrick, crane and boom show as shapes against the sea and sky, not in detail.

**Not seen:** anything moving; the windsock and mast close to; the reader message on screen.

### Open questions for Gavin

1. **The decoder makes both cards optional.** It is in the starting kit and opens any reader in six seconds, so the blue card in the guards' room, the amber card on the scientist's guard, and the vault's "no card anyone here carries" can all be skipped; Marsh's note and the map's b and g doors lose their point. Guards also open any locked door from either side, so on an alarm the barracks men open the blue door and you can walk in. The reviewer's suggestions: take the decoder out of this mission's kit and leave the vault to the terminal; or mark the blue and amber readers as not decodable. Nothing was changed: the kit is his.
2. **The main level does not sit over the legs.** The rooms run x -32 to 40, z -9 to 9; the four legs stand at x -13.5 to 30.5, z 0 to 27.5. So the main level hangs nine metres north of the legs and the vault is eighteen metres west of the west pair; his note asked that it "fits in the rig above you". The plate south of the deck is now dressed as the working half of the rig (derrick, crane, tanks), which makes the offset read as intended, but the rooms are where they were. Moving them, or adding two more legs under the north side, is his call.
3. **A sealed door can strand an objective.** See 3 above: should a destroyed reader fail what lies behind it aloud, or leave the door as it was?
4. **The gantry's men ignore an alarm in the hub.** With the alarm raised at the hub's button, the three men on the gantries and the one under the rig carried on their beats for two and a half minutes (second review, measured). Hask's note says nobody on the gantries can reach an alarm; whether they should answer one is his call. Nothing changed.
5. **The edge at the ladder's head: open or shut?** On his map the walk's south edge opens onto the pontoon: you can step off it and drop 6.8 m to the boat (which now costs about a third of your health, since VIENNA's round added falling damage). The first review asked for rails; drawn there and listed under the walk they blocked the edge, which changed how the level joins. They are now drawn and do not block (they are listed under the pontoon's room), so the edge is as he played it. Shutting it for real is one word (make them props) and makes the ladder the only way down.
6. **The sea.** It is a flat textured sheet. The text says "Flat calm" and the windsock now hangs, so the three agree. A swell or chop would mean drawing the sea differently (an engine change, not made here). If he wants weather, the sea is where to start.

## Second hostile review (24 Dec 2026)

A second fresh session took 105 stills and drove the sim. It confirmed the layout intact and the route sound except for one thing the first dressing pass had broken, and found that "scenery" does not behave as that pass believed. **The layout was not touched again:** no room, door, beat, objective, kit or card moved. No engine rule was changed in this pass.

**What scenery really is** (and what the dressing files now say at their heads): it is solid to a body in the room it is listed under; it is lit by that room's lamps wherever it stands; indoors it is drawn with its room (since SAFEHOUSE's fix round; before that only when the sky was in view, so half the first pass's dressing was never seen in play).

| # | Finding | What was done |
|---|---|---|
| 1 | **Broken:** a painted strip on the stair's top tread stopped the player two steps below the hub | Removed (by the main session, with a test up the stair). `PlatformRouteTests` now walks a body the whole of his route, boat to helipad and back to the boat, and into every other room, and checks that no scenery stands on a floor in a room it is listed under |
| 2 | **Broken:** 65 indoor pieces were never drawn in play | Drawn with their rooms now (SAFEHOUSE's engine fix). Seen from inside the rooms: pipes, boards, mattresses, kettle and mugs, the generator's panel |
| 3 | **Broken:** from both gantry platforms, beds and boards hung in the sky past the underside's north edge | Two slabs under the main level, north and west of the plate. Seen from both platforms looking north and up: the rig's underside, nothing above it |
| 4 | The crane, derrick and containers stood black beside a floodlit deck | Listed under the deck, so the deck's floods light them. Lit windows and lights are in glow textures, which show at their own brightness: the block's windows, the crane's cab, work lights on the derrick, lights on the jib tip, the mast and the block's corners |
| 5 | The flare was a grey cube floating over the sea, its stay joined to nothing | A boom from the plate's corner with a member under it, a stack, and a cut-out flame three metres tall in a glow texture (two crossed sheets) |
| 6 | The boat's riding light was a lamp on the pontoon's floor, which lit the start as bright as day | No lamp. A glass on a short mast on the boat |
| 7 | The leg's red lamp was a tray sticking out of the leg | A housing on the leg's face with a glass under it |
| 8 | Barracks thin; a kit bag inside a bunk | Two-tier bunks (here and in the guards' room), four foot lockers with kit on their lids, a second run of lockers, a roster. The kit bag is gone from the bunk |
| 9 | The laboratory read as a control room | One instrument bench and two steel ones, a sink and tap, a glass-fronted cupboard, more glassware |
| 10 | The hub was a bare corridor | A boot rack, a notice board by the guards' door, an extinguisher, a telephone by the alarm, a ring lifebelt |
| 11 | The generator a featureless box; unchanged when destroyed | Louvres down its side, an exhaust through the roof, a cap. **Not done:** it looks the same destroyed |
| 12 | Under the rig: nothing from the derrick to the sea, braces on two sides, a pier that held nothing up | Three conductors from the plate to the sea, braces east and west, a collar at each leg's foot, the pier carried on up to the rig beside the ladder's head |
| 13 | No lifeboat, name board or navigation lights; lifebelts were orange squares | A lifeboat on two davits outside the deck's north rail; HALCYON on a board on the block's east face; lights; lifebelts are rings (five new textures: `flame_glow`, `lifebelt`, `sign_halcyon`, `notice_board`, `key_board`) |
| 14 | Tests: none walked a body; wave tests passed on one man moving 2 m; one-post men unchecked | The route tests above. Every one of the six men an alarm brings must come out and go more than 6 m from where he was held; each one-post man must be at his post |
| 15 | Windsock stiff in a flat calm | It hangs down its pole. See open question 6 |
| 16 | The dish was edge-on to the deck | Turned to face the pad |
| 17 | Pad lights were cushions; the ring was the danger sign; the H unreadable | Lights set in the plate; the ring is striped; the H is in a paint that shows in the dark (the pad's middle is left unlit, as it was) |
| 18 | False comments ("only looked at") and stale lines | The dressing files' heads say what scenery is. `Steel` and `Interior` were the same look: one is gone. This file's row 15 and room list corrected |
| 19 | Gantry guards ignore an alarm in the hub | Open question 4 |

**The ladder-head rails** are the one place this pass undid something the first did: see open question 5.

**Seen as stills after this pass (51, the eye inside a room or on walkable ground in every one):** the pontoon three ways (the boat with its light, the leg's lamp housing, the ladder); the ladder's head east, west and down past the rails; both gantry platforms looking north and up, across, south and at the flare (the rig's underside and nothing above it); the lower door; the lobby, store and generator room from two corners each; the stair up and down; the hub both ways; both hostages' rooms; the guards' room and the barracks with their two-tier bunks; the anteroom, laboratory, terminal room, post and vault; the deck to the pad, its south rail, the crane, the north rail, and back at the block with its name; the pad looking back, and its H. The pass was cut short at Gavin's word ("begin to wrap up... essential/important stuff is ok"), so the four outside views and three pad views were not taken, and nothing was looked at again after the last change (the lifeboat lowered).

### Known, not done

- **The lifeboat has not been seen where it now hangs.** It was a wall of orange at the north rail; it was moved lower and a boat's width out, and not photographed again.
- **The four outside views, the windsock, the dish, the flare close to and the conductors under the derrick were built and not looked at.** The flare was seen only as a spot of orange from the west platform.
- **The generator looks the same destroyed as whole.**
- **The sea is flat.** See open question 6.
- **The leg's lamp shines red and its glass is drawn white.** There is one glow texture for lamp glass.
- **The band of plate above both gantry platforms is plain:** the new slabs under the main level have nothing on them.
- **The barracks' and guards' tables are still solid blocks.**
- **No bot plays the mission** (objectives, guards live), and no hostage is walked to the pad by a test. The route tests walk the level with every guard taken out.
- **The scenery rules are kept by this level's files and one test, not by the engine.** Another session was asked to make scenery harmless in general and to make the level check see solid things in a route; when that lands, the test here that polices scenery (`NothingThatIsOnlyLookedAt_LiesWhereABodyWalks`) may be stricter than it needs to be, and the ladder-head rails will need the choice in open question 5 made on purpose.
- **The site photo** is the helipad's view back at the rig, taken in this pass before the lifeboat was lowered (it is out of that shot).

**Also:** the "muster board", the notices and the "key board" were exit and danger signs; they are a notice board and a key board now. The briefing's "The helicopter takes the crew" promised a helicopter nobody sees; it says "The crew go out by helicopter, not you" (no longer, or the orders ran off their page).

## Play-test, 24 Dec 2026 (after the reviews)

Gavin's words, each as he wrote it, against the open questions above:

| # | Asked | He said | Kind | What was done |
|---|---|---|---|---|
| 1 | Open question 1: the decoder makes both key cards optional. Keep it, or take it out? | "Keep, time penalty mainly" | Answer | Kept, nothing changed. The penalty he means is there, measured from the code: the decoder takes 6 s at a reader (`Devices.DecoderSeconds`) against 0.35 s for a card (`CardSeconds`), and beeps every 0.8 s to anyone within 6 m (`BeepEverySeconds`, `BeepMetres`). Three readers on his route is about 17 s more than with cards, and seven or eight beeps at each |
| 2 | Open question 2: the main level does not sit over the legs. Leave as drawn? | "That's OK looks fine to viewer" | Answer | Left as drawn. Closed |
| 3 | Open question 3: should a destroyed card reader fail the objectives behind its door? | "It should fail the mission yes" | Design change | Done, as a rule of the engine and not of this level. When a card reader is destroyed, every objective still to do whose place can no longer be reached from where you stand fails at once ("FAILED: COPY THE SHIPPING FILES"), followed by "SEALED OUT OF WORK STILL TO DO: THE MISSION HAS FAILED". Reaching is worked out generously: unlocked doors, a locked door from its latch side, and anything a working reader, a key lock, a brake or a terminal in a room you can still get to would open. So nothing fails while another way remains. On this level: the blue or the amber reader gone fails the files (and the ledger, from Secret up); the vault's reader gone fails nothing, because the west terminal opens that door too; and with the files already copied, the amber reader gone fails nothing. As with every failed objective here the mission goes on but cannot be completed (BRIEF §10); it does not end the level by itself |
| 4 | | "The general addition of doodads and objects worked well, levels feel more vibrant" | Praise | Nothing to do. Recorded |

The window check written for BARRACKS in the same pass (`WindowsClearTests`: nothing within half a metre of a window's wall covers any of the pane) was run over this level too and found nothing.

**Tests:** `PlatformSealedTests` (seven): each of the three readers on Agent and on Covert fails exactly what is listed above and says so, or fails nothing and says nothing; and with the files copied a destroyed amber reader fails nothing.

**Decisions to log** (for the main session to number):

- *Engine, a destroyed card reader.* Fails, at once and aloud, every objective still to do that it has cut the player off from (`Mission.Sealed.cs`). Why: Gavin, "It should fail the mission yes". Judged by whether the place can still be reached, not by a list of what is behind each door, so levels need no new data and a second way in (a terminal, a latch side) is respected. Key locks are left out: a door whose key lock is destroyed still opens to the key in your pocket (`UnlockWithKeyHeld` does not ask whether the lock works), so "LOCK DESTROYED: THE DOOR IS SEALED" is not true of them today. That is noted here and not changed. People are not judged either: hostages shut behind a sealed door do not fail the rescue by this rule.
- *PLATFORM, the decoder and the legs.* Both stay as they are, at Gavin's word.

**Not seen:** the two messages on screen. Nothing visual changed on this level in this pass.

## Result
