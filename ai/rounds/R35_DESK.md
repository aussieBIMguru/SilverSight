# R35, stream C: the desk

*25 Dec 2026 · Branch `r35-desk` · Unattended · Part of [R35](R35_ARMOURY.md) · Status: built, waiting to be merged and read*

Gavin, after playing all sixteen: "the missions need pictures added in the dossiers"; "the mission briefing gives away too much of what to do like getting keycard etc., it should be a higher level mission brief and goal, the objectives lay out the requirements. Maybe an overview of where the mission is at currently, then sections from each guide from there"; "the debug menu can go, and have actual regular options only like restart, quit etc."

## What was built

### 1. A site picture in every dossier

Nine of the seventeen had one (BARRACKS, TRAIN, VIENNA, SAFEHOUSE, EMBASSY, ARCHIVE, SHIPYARD, JUNGLE, PLATFORM). Eight did not: PRISON, WORKSHOP, SUMMIT, TOWER, FREIGHTER, CAVES, LAIR, COUNTDOWN. Each now has `assets/photos/<level>.png`, made as the others were: a still of the level from a free camera (`--bay <level> --freeze-guards --view ... --smoke`), which has no gun and no HUD in it, copied in at the game's own 426 by 240. The dossier washes it grey as it draws it.

| Level | View (`x,y,z,yaw,pitch`) | What it shows |
|---|---|---|
| PRISON | `0.55,-5.6,5.25,-35,0` | The cell: a bunk, a vent, one lamp, green walls. The yard was tried and was a blank wall |
| WORKSHOP | `11,2.2,35,4,6` | The arch from across the yard in the rain: its doors, a lamp post, crates, the tenement beside it |
| SUMMIT | `40,22,100,-121,5` | The road up in falling snow: retaining walls in steps, a barred gate, lamp posts. The station was tried and was a concrete hall |
| TOWER | `39.5,23.6,11.6,90,9` | The roof at dusk with the city's towers lit behind it. Dark at the foot: the roof itself is unlit |
| FREIGHTER | `2.6,2.6,8,-90,-3` | Her foredeck from the bows in rain: mast, deck cargo, rails, three of the crew small in the distance |
| CAVES | `6,2.6,57.2,-24,3` | The black beach under the cliff by moonlight, surf on the left, the watch's shelter far off. The darkest of the eight |
| LAIR | `16,1.9,10,-90,-4` | A railed catwalk over lava in the tubes, a rock pillar, one guard at the left |
| COUNTDOWN | `8,21.7,8,45,-15` | The third gantry: the missile's body through the middle of the grating, crates, two of the house guard |

The nine older pictures were looked at and left. The weakest are BARRACKS (half of it is a hut wall) and SAFEHOUSE (a wall and crates in the foreground); neither was bad enough to redo without being asked.

`SitePhotoTests`: every played case on the desk (the sixteen and the rig) has a photograph file that is a whole PNG of the game's size, and no two cases share one.

### 2. Briefings

**The shape.** `MissionDef.Briefing` is now the *situation*: one or two short typed paragraphs on where the story stands and what the job is for. `MissionDef.Notes` are the sections, one from each person who briefs Sparrow for that mission, in the order written. The dossier heads each with a small faded heading and a rule: `SITUATION`, `THE CHIEF`, `HASK, CONTROL`, and on the slips `QUILL, EQUIPMENT` and `MARSH`. The wrist computer's briefing page shows the same, each section under its name. Nothing new was added to the level file format.

**Who briefs which mission**, as `STORY.md` section 3 has the folder: 1 to 6 the Chief, Hask, Marsh, Quill. 7 and 8 the Chief (in her own hand), Marsh, Quill; Hask is razored out. 9 Marsh's scrap only. 10 to 16 Hask, Marsh, Quill, and the page is headed `NO ORDER ON FILE` with no signature. PLATFORM as 1 to 6.

**What it no longer says.** No route, no "the key is in", no "go up for his pass". A test holds a list of such phrases out of every briefing and section. Objectives are untouched.

**Where the hints went.** A radio cue can now be `Seen` (`RadioCueDef.Seen`): a thing noticed, put on the screen as one plain line when you first come to a place, with no radio and no voice, so it needs no clip. What a briefing used to give away and a player could otherwise be stuck without is now one of those, in the place itself. They are listed under each mission below as "Seen in the level". Levels that already said it on the radio (SUMMIT, TOWER, SHIPYARD, CAVES, LAIR, FREIGHTER, COUNTDOWN) needed few or none.

**Voice clips.** No spoken line was changed, added or removed: briefings are not spoken, and `Seen` lines are left out of `Voices.AllLines`, so no line now lacks a clip and the clip tests pass as they were.

### 3. Pause menu

The menu page of the wrist computer is now: `RESUME`, `RESTART MISSION`, `OPTIONS`, `QUIT TO DESK` (asked twice, as abandoning was), `QUIT GAME`. The test bays, the difficulty and the time of day are only listed when the game is started with `--debug`.

`OPTIONS` shows the settings in place of the menu: flashes and shake, spoken voices, music, **music volume** (0 to 10), **sound volume** (0 to 10), **mouse speed** (1 to 10, 5 is the tuned speed), **invert look**, and back. W and S move, A and D change, Enter switches or steps round. They are the same settings as the file drawer's sheet, which shows the new four too, and they are kept in `settings.json` beside the save files. Started straight into a bay with no drawer open, they hold for the run only.

Music is levelled apart from every other sound by the sound player, by the start of its name (`music_`); a test holds every constant of `Music` to that.

## Decisions to log

| # | Decision | Why |
|---|---|---|
| a | A briefing is a situation and a section from each briefer; it never says how. A test lists the phrases | Gavin's words above |
| b | Hints a briefing held go into the level as `Seen` cues (one plain line on arriving), not into radio lines | New radio lines would each need a voice clip, and none was to be made |
| c | Missions 11 to 16 are `NoOrder`: headed `NO ORDER ON FILE`, unsigned | They were typed orders signed "M. Ellery" while being about hunting her; STORY has the official voice gone from 10 on |
| d | Missions 1 to 6 and PLATFORM gain a short section from the Chief in her own hand, under her signed order | "Sections from each guide"; she had no voice of her own before mission 7. Each carries STORY's clue for that mission where it has one |
| e | The debug list is behind `--debug`. The F keys (overlay, free camera, wireframe) are unchanged | He named the menu. Say if the keys should go behind `--debug` too |
| f | Music on or off is kept beside music volume | Cheap, and the drawer's test and old settings files rely on it |
| g | The old test rig ("Test Rig", bay `all`) keeps its old briefing | It is not on the desk |
| h | PLATFORM's sections are kept very short so its order stays one spread | Three flow tests count on the rig's dossier being three spreads |

## For Gavin to read: every briefing, old and new

All of this text is Claude's until read. "Typed" is the page's typed part: the whole order before, the situation now, paragraphs parted by " / ". Each line after it is one person's section. "Seen in the level" lines are new and appear on screen in capitals.

New facts worth a look, none of which changes the plot: BARRACKS has the Chief say "Not the registry, not Control"; TRAIN has her promise to find out why the line was not clear; SAFEHOUSE has Hask say her order to burn reached him before the attack did (STORY's clue for mission 4); EMBASSY uses STORY's own line for Marsh; SHIPYARD has the Chief hope the crates come to harm (STORY's turn for mission 7); JUNGLE has her say she chose you herself; LAIR has Hask say he is sorry he taught Corvane; TOWER and FREIGHTER have a Pemberton line each. Quill names the guns as now settled: a Krieg in SUMMIT, LAIR and COUNTDOWN, the quiet Krieg in FREIGHTER. The `Loadout` lines were not touched, so until stream A is merged the equipment list beside his slip still says Kolt-Varga 74.

### 01 BARRACKS

**Old**

- Typed: The garrison holds a file on arms moving through the district, in the commandant's own safe. Bring it out unopened, to my hand only. / The wire is cut at the south-west corner. A uniform will take you across the camp. The man in the wash house is your size: first hut east of the motor pool, door on the far side. / His safe is wired. Find the box and cut it, or open it and run. A man in his front hall watches the door, and the hall is no place for a soldier: go in by the side door, behind him, and tread softly. It is kept locked; its key hangs in the wash house. Leave by the gate or the wire.
- HASK, CONTROL: In their coat you are one of them. Gun away. Don't crouch, don't stand close. Keep clear of the officers. Their front hall and upstairs are not for you: in by the side door, up when no one is looking. H.
- MARSH: The uniform should fit. I guessed your measurements. I'm rarely wrong and never sorry.
- QUILL, EQUIPMENT: Spare magazines by the wire. A rifle and grenades on the floor beside the lorries in the motor pool, for the way out. In the coat, an empty hand drops a man who trusts it. Quietly.

**New**

- Typed: A garrison in the hills keeps a file its commandant has shown to nobody: who is moving arms through the district, and who is paid to look away. It is in his own safe, and by the end of the week it will be somewhere we cannot reach. / You go in over the wire tonight, cross the camp as one of them, and bring the file out. Getting in should be quiet. Getting out need not be.
- THE CHIEF: Bring it out unopened, Sparrow, and to my hand only. Not the registry, not Control. I would not ask if it did not matter. E.
- HASK, CONTROL: In their coat you are one of them, so be one: gun away, no crouching, and do not stand close to anybody. Officers know their own men. A soldier has no business in the commandant's end of the house, and his safe is wired to something. H.
- MARSH: The uniform should fit. I guessed your measurements. I'm rarely wrong and never sorry.
- QUILL, EQUIPMENT: The quiet pistol and a knife, signed for. Spare magazines went ahead to the wire, and something louder is under a tarpaulin among their lorries, for the way out. In the coat, an empty hand drops a man who trusts it. Quietly.
- Seen in the level: A lit hut east of the motor pool: their wash house
- Seen in the level: The wash house: a coat your size, and a key by the lockers
- Seen in the level: The front hall is watched. The side door is kept locked

### 02 TRAIN

**Old**

- Typed: You are carrying the dossier west by the night express. It was stopped at the last halt and soldiers came aboard at both ends. They are asking for you by your berth. / Their own coach is coupled on behind. Go back, drop it and the men in it, then come forward to the engine. Pull the brake in the cab. Its side door opens once she has stopped and there is nothing left for you to do aboard. / There are passengers in every carriage. They are not yours to spend.
- HASK, CONTROL: Three ways along: the corridor, over the roofs, or the footboard on the south side. Gun away and you are a passenger as far forward as the dining car. The men searching look hard at anyone on their feet: take a free seat as one comes through, or shut a berth door on him, and he walks by. Beyond it, and outside, you are nobody's passenger. On the roof, get down for the gantries. The release is by the rear door of the second day coach. The mail van is locked; the steward keeps the key at his counter. H.
- MARSH: The Chief had me type your travel plans twice. One for the file. She does like a spare. Two papers aboard say who had the other: the officers' list in the dining car, and a telegram in the guard's van. The van goes when you drop the rear. Fetch it first. Wrap up warm.
- QUILL, EQUIPMENT: The Travelling Kettle: take it in hand like a pistol and pull the trigger, and the carriage fills with steam. Refill at any tap. Do not make tea in it. Pemberton made tea in it.

**New**

- Typed: You are carrying the dossier west on the night express. She was stopped at the last halt, and soldiers came aboard at both ends with a coach of their own coupled on behind. They are not searching the train. They are asking for you, by your berth. / Keep the dossier, be rid of their coach, stop her where you choose and be gone before they know which field you are in. The passengers are not yours to spend.
- THE CHIEF: I am told the line was to have been clear. I shall find out why it was not. Do not let that folder out of your coat for anyone, Sparrow, in any uniform. E.
- HASK, CONTROL: Somebody gave them your berth, and I should like to know who. Gun away and you are a passenger like the rest, as far forward as the diners. The men searching look hardest at anyone on his feet. Further forward, or outside, you are nobody's passenger. H.
- MARSH: The Chief had me type your travel plans twice. One for the file. She does like a spare. If a paper aboard says who had the other, I should like to read it. Wrap up warm.
- QUILL, EQUIPMENT: The Travelling Kettle: take it in hand like a pistol and pull the trigger, and the carriage fills with steam. Refill at any tap. Do not make tea in it. Pemberton made tea in it.
- Seen in the level: Three ways along: the corridor, the roofs, the footboard
- Seen in the level: A free seat or a shut berth door, and a searcher walks by
- Seen in the level: The coupling release is by this coach's rear door
- Seen in the level: The guard's van goes with the rear: fetch from it first
- Seen in the level: The steward keeps the mail van's key at his counter
- Seen in the level: Signal gantries over the line: get down for them

### 03 VIENNA

**Old**

- Typed: You have the dossier. Hask has chosen a man to take it off you, and has written down nowhere who he is or how he will know you. / A dead drop says where Hask's own man is sitting: the yards behind the arcade street, the middle one, at the foot of the well. Sit down beside him and he will give you a word. / Take the word to the man at the rail on the canal quay: grey suit, bare-headed. Say it before anything else. If anything is wrong, the safe house is number 14, to the south-east. / This is a city, not a camp. The police are doing their job: leave them alive. And in a city a man who walks is nobody. A man who runs is the one they want.
- HASK, CONTROL: My choice of man, and I have told nobody at the office where. H.
- MARSH: Only one person asked Hask where you were meeting. I typed the answer. M.
- QUILL, EQUIPMENT: Hands empty, walking, and keep six paces off any policeman. If one is coming at you: a doorway nook, or down behind a hedge that is against a wall. A cart in the open hides nothing. Up a fire ladder is quiet. Coming down the quick way is not survivable.

**New**

- Typed: You have the dossier, and the office does not. Hask has chosen a man of his own to take it from you, here, tonight, and has put nothing about him on paper. / Find his people, learn the word, and make the handover on the quay. This is a city, not a camp: the police are doing their job, and a man who walks is nobody. A man who runs is the one they want.
- THE CHIEF: I should have preferred it brought straight to me, and I have said so. Since it is not to be, hand it over and come home. Only tell me when it is done. I do worry. E.
- HASK, CONTROL: My choice of man, and I have told nobody at the office where. If it goes wrong there is a house of ours in the old town, and you know the number. H.
- MARSH: Only one person asked Hask where you were meeting. I typed the answer. M.
- QUILL, EQUIPMENT: Your sidearm, and you will not want it: hands empty, walking, and six paces off any policeman. If one comes at you, be somewhere a man might reasonably stand. Roofs are quiet going up. Coming down the quick way is not survivable. Pemberton has the X-rays.
- Seen in the level: A doorway nook, or a hedge against a wall, will hide you

### 04 SAFEHOUSE

**Old**

- Typed: The handover never happened, and now they know the house. Two of Corvane's people are in the street already, and some got in over the roofs in the night: expect them in the flats as you climb. More will come by the yard, the cellar and the roofs. / The office's papers are in a trunk in the study: top floor, the flat on the left of the stairs as you come up. Burn them in the stove. Hold the house until they have nothing left to send, then go out through the cellar: the old culvert runs to the canal. / Neither stair goes all the way up. Each climbs one floor and stops, and the next flight is at the other end of the house: to change floor you go through the flats.
- HASK, CONTROL: All of it, in the stove. Do not read it first. And do not let them settle on a floor behind you: if they are left standing in its back rooms while you are elsewhere, that floor is theirs. You will be warned.
- MARSH: The caretaker is Herr Adler, first floor. He has kept that house for us for eleven years and he will not leave it. There are tenants: a family below him, a student and a widow above. Please see that they are all still there tomorrow.
- QUILL, EQUIPMENT: Three door-knockers issued: set one by a landing door and two seconds later it is waiting for whoever comes through. The doors have bars: a bar holds about twenty seconds against a shoulder, from the side without the bar. Rifle and shotgun in the ground floor back room; cartridges there, with Adler, and in the study.

**New**

- Typed: The handover never happened. The contact is dead, the police have your description, and by first light Corvane's people have the address of the one house in the old town that was ours. / The office's papers are still in it. Burn them, hold the house until they have nothing left to send, and get out from under it. There are people living there who have nothing to do with us.
- THE CHIEF: Burn everything, Sparrow, every sheet, and do not stop to look at what you are burning. I am so sorry about the quay. I had no idea our friend was in any danger. E.
- HASK, CONTROL: Her order to burn it all was on my desk before they were in the street. Think about that later. Do not let them settle on a floor behind you: a floor they are left standing on is theirs. You will be warned. H.
- MARSH: The caretaker is Herr Adler, first floor. He has kept that house for us for eleven years and he will not leave it. There are tenants: a family below him, a student and a widow above. Please see that they are all still there tomorrow.
- QUILL, EQUIPMENT: Three door-knockers: set one by a door and two seconds later it is waiting for whoever comes through. The doors have bars, and a bar holds about twenty seconds against a shoulder. Something heavier is in the house already, downstairs at the back, with cartridges. Pemberton set one on his own door.
- Seen in the level: The papers are in the study: top floor, left of the stair
- Seen in the level: Neither stair goes all the way up: cross the flats

### 05 EMBASSY

**Old**

- Typed: The ambassador keeps a ledger of what has gone through the district and who was paid to look away. It is in the safe in his study, upstairs. Photograph it and leave it there: the less he knows of tonight, the longer it is worth having. / You are on the list. Downstairs you are a guest, and a guest has no weapon and no business on the upper floor or below stairs: found there, you will be asked to leave, once. The grand stair is watched. There are other ways up: the back stair off the pantry, which is the staff's; and the garden front, where a trellis at the east end of the terrace and old ivy at the west each reach a balcony. / The study is kept locked and its key is on the desk in his office, along the gallery. There are cameras upstairs. Leave by the gate as you came, or by the staff door to the lane.
- HASK, CONTROL: You are a guest until someone has a reason to look twice. Stand where you like downstairs and keep your hands empty. Their own men wear grey and do not drink. H.
- MARSH: The invitation is real. I had it printed twice. He keeps the safe's combination where he can find it after brandy: in the smoking room.
- QUILL, EQUIPMENT: One camera: hold it on the ledger, there are a good many pages. One bug, for a telephone. Three cameras of theirs upstairs, all fed from a box in the wine cellar. A waiter's jacket hangs just inside the service door off the ballroom: in it the kitchen, the cellar and the back stair are yours. Something heavier is behind the coats, if the evening goes that way.

**New**

- Typed: The dossier's money runs through one embassy. Its ambassador keeps a ledger of what has gone through the district and who was paid to look away, and tonight he gives a reception with it locked in his study upstairs. / You are on the guest list. Photograph the ledger and leave it where it lies: the less he knows of tonight, the longer it is worth having. A guest carries nothing and has no business off the ground floor.
- THE CHIEF: Bring the photographs to me, and to nobody else until I have read them. There are names in that ledger that could hurt people who do not deserve it. Do enjoy the party. E.
- HASK, CONTROL: You are a guest until someone has a reason to look twice. Stand where you like downstairs and keep your hands empty. Their own men wear grey and do not drink. Found where a guest should not be, you will be asked to leave, once. H.
- MARSH: The invitation is real. I had it printed twice. Black tie suits you. I had the seams let out where it counts: under the holster.
- QUILL, EQUIPMENT: One camera: hold it on the ledger, there are a good many pages. One bug, for a telephone, if you are asked. They have cameras of their own upstairs. No sidearm on the list, though I am told a house like that keeps something behind the coats. The last camera went to a wedding with Pemberton.
- Seen in the level: The grand stair is watched. There are other ways up
- Seen in the level: A waiter's jacket hangs inside the service door
- Seen in the level: The back stair, off the pantry, is the staff's
- Seen in the level: A trellis at one end of the terrace, old ivy at the other
- Seen in the level: He keeps the safe's numbers here, where the brandy is
- Seen in the level: Something heavier is behind the coats
- Seen in the level: Their cameras upstairs are fed from a box in the wine cellar
- Seen in the level: The study is kept locked. Its key is on his office desk

### 06 ARCHIVE

**Old**

- Typed: The dossier names WARDEN and nothing else. The Registry's own file on WARDEN is in the stacks under this building, in the cage. You are not cleared to read it, and nobody who is can be asked. Read it tonight and be gone before anyone knows it was opened. / Come in at the front with your own pass, as people do who are working late. The ground and first floors are yours on that footing. The Chief's floor, the roof, below stairs and the stacks are not. The night staff are our own people: nobody is to be hurt, and no alarm is to ring. They carry torches: keep out of the light and walk softly and they will not trouble you. One of them finding you where you should not be will walk you back to the night desk, once. After that it is a matter for the Chief. / The file's shelf mark is in the card index on the second floor; without it you would have to find the cabinet's numbers by ear. The cage wants the Chief's card. She is in her office tonight: go in and ask her. In the cage two curtains of beams slide from side to side across the way in. Watch them and walk through when the way is clear, or put them out for a minute at the duty room's switch or the fuse board in the boiler room. Past the second there is nothing between you and the cabinet. The stair down to the stacks is watched. The book lift's shaft, from the ventilator in the post room, is not. / At Secret Agent clearance and above, your two instruments are not issued at the door: they are in a tin on the roof, behind the chimney, and the roof is reached by the book lift. At Covert Agent clearance nothing of tonight may remain: wipe the tapes in the surveillance room below stairs before you leave.
- HASK, CONTROL: I have not seen this order and you have not shown it to me. The night staff walk their rounds by the clock: learn the clock. If you are walked out, go quietly. H.
- MARSH: If anyone catches you after hours, say you came for me. They'll believe it and I shall deny it.
- QUILL, EQUIPMENT: No sidearm: you would only be tempted. One data copier. One Clockwork Cricket: throw it, and when it whistles it has started. Fetch it back afterwards; they are not cheap. One Nightcap, which looks like a telephone: point it at a colleague within five paces and apologise in the morning. One Blinker, which looks like a pager: point it at a camera and for fifteen seconds that camera sees nothing. I take mine into the staff lavatory. One never knows who is watching, and I would sooner they were not. Each wants half a minute to get its breath back. So do I.

**New**

- Typed: The ledger pays a name the dossier only hints at: WARDEN, on the Registry's own payroll. The Registry has a file of its own on WARDEN, in the cage in the stacks under this building. You are not cleared to read it, and nobody who is can be asked. / Read it tonight, in your own headquarters, and be gone before anyone knows it was opened. The night staff are our own people: nobody is to be hurt and no alarm is to ring.
- THE CHIEF: I cannot sign you into the cage, Sparrow, but I can work late, and my door will be open. Whatever that file says, I would rather you read it than heard it from someone else. E.
- HASK, CONTROL: I have not seen this order and you have not shown it to me. The night staff walk their rounds by the clock, with torches: keep out of the light and tread softly. One of them finding you will walk you back to the desk, once. If you are walked out, go quietly. H.
- MARSH: If anyone catches you after hours, say you came for me. They'll believe it and I shall deny it.
- QUILL, EQUIPMENT: No sidearm: you would only be tempted. One copier. A Clockwork Cricket: throw it, and when it whistles it has started. A Nightcap, which looks like a telephone: point it at a colleague and apologise in the morning. A Blinker, which looks like a pager: for fifteen seconds a camera sees nothing. Each wants half a minute to get its breath back. So do I.
- Seen in the level: The ground and first floors are yours. The rest are not
- Seen in the level: The book lift's shaft, behind the ventilator, is not watched
- Seen in the level: The card index has the file's shelf mark
- Seen in the level: The cage wants the Chief's card. Her light is on
- Seen in the level: The beams go out at the duty room's switch or the fuse board

### 07 SHIPYARD

**Old**

- Typed: A freighter at the east end of this quay sails before light with crates that are not on her manifest. Put a tracker on her deck cargo and come away. Nobody is to know she was visited. / You go in by boat at the west end and up onto the warehouse roof. The quay is three fenced yards, and each gate wants a pass. The passes are on the men who watch from above: the marksman in the west crane has the first, the searchlight man on the harbour office the second, the marksman in the east crane the one for her gangway. They see what is lit. Put each down, go up for his pass, and go on east. A third marksman is on her bridge and a second searchlight on the long shed. / Your rifle is loud. There is a storm over the harbour: count three from each flash and fire under the thunder, and nobody will hear it. A silencer has been left in the open container at the south-east corner of the first rows. Leave by either boat. / At Secret Agent clearance and above: photograph what is in the open crate in the second rows, and put the yard's three cameras out; their breaker is in the harbour office. At Covert Agent clearance the two searchlight men are to go down, and no shot of yours is to be heard before they have.
- THE CHIEF: Control Officer Hask is not available. I shall be on your radio myself tonight. I am told I have a soothing voice. Do be careful, Sparrow. E.
- MARSH: Take a waterproof. I would say more, but these days one's notes are read. So: take a waterproof. O.
- QUILL, EQUIPMENT: One Longacre, as loud as its maker intended. One Barnacle: a magnetic tracker. Keep away from pacemakers, compasses and Pemberton. One camera. There are rounds in the crane cabs if you can get up to them. Dry your feet afterwards.

**New**

- Typed: The ledger's shipments leave from one commercial quay. A freighter at its east end sails before light with crates that are on nobody's manifest, and we should like to know where she takes them. / Put a tracker on her deck cargo and come away. Nobody is to know she was visited. The quay is fenced, lit and watched from above, and there is a storm over the harbour that will cover a good deal.
- THE CHIEF: Control Officer Hask is not available. I shall be on your radio myself tonight. I am told I have a soothing voice. If you should see what is in those crates, Sparrow, I should not be sorry to hear it had come to harm. Do be careful. E.
- MARSH: Take a waterproof. I would say more, but these days one's notes are read. So: take a waterproof. O.
- QUILL, EQUIPMENT: One Longacre, as loud as its maker intended: there is thunder about, and a shot under it is a shot nobody heard. Something to quieten it went ahead and is in the first rows, in a container left open. One Barnacle: a magnetic tracker. Keep away from pacemakers, compasses and Pemberton. One camera. Dry your feet afterwards.
- Seen in the level: Each gate wants a pass. The men on the cranes carry them

### 08 JUNGLE

**Old**

- Typed: A camp at the head of this river holds the plans for the weapon the shipyard's crates were for, and three scientists who would rather not be building it. I am sending you because I trust you to come back. / Go up the river bed alone and quietly: it is the one way they do not watch. Where the river ends, climb the hill, go round the camp by its north wall, and come down on the gate from outside. Set a charge on it and blow it. / A section of commandos will be in the trees by the track from last light. When the gate goes they come in, and they go forward when you do. Find the plans in the command hut. I shall be on the radio the whole time.
- MARSH: Mr Hask's desk has been cleared. I was not asked to do it and I was not told why. Do be careful whom you thank for things.
- QUILL, EQUIPMENT: Five charges, on you: gate, mast, one for each gun if you are asked for them, and a spare that would suit their generator. Hold Use at the marked place to set one. The detonator is the little box with the guarded switch: take it out like a gun and pull the trigger, and all that are waiting go off together, so stand well back first. A rifle under a tarpaulin in the upper river, below the drain. There are marksmen in the gate towers: they shoot at what their lamps find, so stay out of the light or put it out. The section's kit is not mine and I was not shown it.

**New**

- Typed: The shipyard's crates were parts of a weapon, and the plans for it are in a camp at the head of this river, with three scientists who would rather not be building it. / You go up alone and quietly and open the gate from outside. A section of commandos is in the trees from last light, and they come in when it goes. Take the camp, find the plans, and bring the scientists out if you can.
- THE CHIEF: The section is not ours, but they are good, and they go forward when you do. I shall be on the radio the whole time. I am sending you because I trust you to come back, Sparrow, and I want you to know that I chose you for this myself. E.
- MARSH: Mr Hask's desk has been cleared. I was not asked to do it and I was not told why. Do be careful whom you thank for things.
- QUILL, EQUIPMENT: Five charges, on you, and the detonator: the little box with the guarded switch. Take it out like a gun and pull the trigger, and all that are waiting go off together, so stand well back first. A rifle went upriver ahead of you, under a tarpaulin. Their marksmen shoot at what their lamps find. The section's kit is not mine and I was not shown it.
- Seen in the level: The river bed is the one way they do not watch

### 09 PRISON

**Old**

- Typed: Nobody ordered this. Nobody at the Registry knows where you are. / Their file says you are WARDEN. The payments, the dates and the signatures all fit. It is beautiful work. / The door opens once a day, for the meal. Today it has just opened. / They walked you in past a service door on the landing above the cells, with a green lamp over it. Your things went to the property store. The pipes behind that door run along the back of it.
- MARSH: Third brick from the drain. I did try to tell you. Twice. O.

**New**

- Typed: Nobody ordered this. Nobody at the Registry knows where you are. / Their file says you are WARDEN. The payments, the dates and the signatures all fit. It is beautiful work. / The door opens once a day, for the meal. Today it has just opened.
- MARSH: Third brick from the drain. I did try to tell you. Twice. O.
- Seen in the level: A service door under a green lamp. Pipes run behind it

### 10 WORKSHOP

**Old**

- Typed: No folder. This is the back of a goods docket, and my pencil. / They want Quill before he can say what he built for her. He will not leave without his trunk, and he says he needs four minutes. / The arch has two doors on the yard. The yard has a gate on the street, and a coal stage where the wall is down. They will use both, and when that fails they will go for him and not for you. / His benches are covered in things that are not finished. He says each will work once. Carry them to where their tickets say, and set them. Bar what will bar. / At Secret Agent clearance and above: Marsh left an envelope in the signal cabin across the yard. Fetch it between their visits. At Covert Agent clearance: none of them sets foot inside the arch.
- QUILL, EQUIPMENT: Four, two finished. The Door-Knocker goes on the gate pier. The Nightingale goes at the foot of the coal stage: face the other way. Pemberton faced it. Come back to me for the Kettle, which hangs inside the range door, and for the Obliging Hook, which is for the hoist in the loft, and whatever is on the hoist is for whoever is under it.
- MARSH: The cabin's register, upstairs, under Tuesday. I was never there and nor was the envelope. Bring him a coat; he will forget. O.

**New**

- Typed: The night after the prison. The Registry is closed to you, and the one place left is Quill's workshop under a railway arch. The contractors who held you have found it too. / They want Quill before he can say what he built for her. He will not leave without his trunk, and he says he needs four minutes. Hold the arch until he has packed, and see him to the car.
- HASK, CONTROL: No folder. This is the back of a goods docket, and my pencil. They will come by the street and over the wall, and when that fails they will go for him and not for you. Bar what will bar. I am too old to carry a trunk. H.
- QUILL, EQUIPMENT: Nothing is issued, because nothing is finished. Four things on my benches will each work once, and each has a ticket tied to it that says where it likes to be. Come back to me for the last two. The Nightingale wants you facing the other way. Pemberton faced it.
- MARSH: I am bringing the car, and I shall not be parking it twice. I left an envelope in the signal cabin, and I was never there. Bring him a coat. He will forget. O.
- Seen in the level: Four tickets: gate pier, coal stage, range door, loft hoist

### 11 SUMMIT

**Old**

- Typed: She is on the mountain. The observatory has a dish that talks to whatever Varrick has in the sky, and Maud went up there this morning with every contractor she has left. I do not know what she means to trade. I know she has nothing else. / There is one road from the cable car to the dome and no other way: the mountain on one hand and the drop on the other, three gates across it, and their people behind whatever is on it, with more coming down as you go up. Each gate wants a card, and whoever has that stretch of road has it on him. Put a charge on the dish's mount on the terrace and that is the uplink done. The dome's door is on the same circuit: it will not open until the dish is down. / The weather is yours. Every half minute it closes in and nobody sees past his own hand: go forward in that. Each stage's floodlights have a breaker at the foot of it. Then the dome. I should like to hear what she has to say. H.
- MARSH: Nine years ago she wrote a letter and did not send it. I typed the envelope. If it is still in her desk I should like to know what day she put on it. O.
- QUILL, EQUIPMENT: A Kolt, a Harrow, four grenades. Two charges, one more than you need, because the cold does things to putty. The detonator is the little box: take it out and pull the trigger. One data copier. I tested everything in the cold store and lost a glove to it. There are rifles on the dome and nothing I have given you will reach them, so a Longacre went up ahead of you with the met office's stores: on a crate behind their instrument hut, the first thing you come to at the top.

**New**

- Typed: She is on the mountain. The observatory has a dish that talks to whatever Varrick has in the sky, and Ellery went up this morning with every contractor she has left. Nobody knows what she means to trade. She has nothing else. / Break the uplink, and reach her. There is one road up, in a blizzard, and it is held all the way.
- HASK, CONTROL: One road: the mountain on one hand, the drop on the other, and more of them coming down as you go up. The weather is yours. When it closes in nobody sees past his own hand, and that includes them. Then the dome. I should like to hear what Maud has to say. H.
- MARSH: Nine years ago she wrote a letter and did not send it. I typed the envelope. If it is still in her desk I should like to know what day she put on it. O.
- QUILL, EQUIPMENT: A Krieg, a Harrow, four grenades. Two charges, one more than you need, because the cold does things to putty, and the detonator. One data copier. I tested everything in the cold store and lost a glove to it. There are rifles on the dome and nothing I have given you will reach them, so a Longacre went up ahead with the met office's stores.
- Seen in the level: A long rifle on a crate behind the instrument hut

### 12 TOWER

**Old**

- Typed: Calder & Voss Mineral Survey has a tower in the city to itself and has never surveyed anything. It pays for an island. Its books will say which. / You go in from the roof. The top floor is the chairman's flat and the one below it is the partners': a few of the firm's own guards, and the cleaners, who are nobody's enemy. The records are a floor below that, in a strongroom. The combination will be somewhere a partner can find it. / Opening that safe will be noticed. The lifts lock the moment it is, so the way out is the stairs, and they will be coming up them. The stairs change ends at every floor: to go down you cross the building, the dealing floor and the front hall last.
- MARSH: The cleaners are Mrs Dunmore's people. I have had the same firm in for the office for years. Do let them finish their shift.
- QUILL, EQUIPMENT: A silenced pistol, and the copier for the partners' ledger if you are asked for it: twenty seconds on their terminal, then bring it away. Their guard room is on the records floor and keeps a rifle, a shotgun, and the switch for the strongroom: three beams across it and a camera over the safe, and either one is the alarm. I should call there before you open anything.

**New**

- Typed: She told you who pays for it. Calder & Voss Mineral Survey has a tower in the city to itself and has never surveyed anything. It pays for an island, and its books will say which. / You are put down on the roof at night and you leave by the street. It should be quiet at the top. It will not be quiet once their records are open, and it is a long way down.
- HASK, CONTROL: A few of the firm's own guards at the top, and the cleaners, who are nobody's enemy. The moment their strongroom is touched the lifts lock and the rest come up the stairs to meet you. I should be gone before they are organised. H.
- MARSH: The cleaners are Mrs Dunmore's people. I have had the same firm in for the office for years. Do let them finish their shift.
- QUILL, EQUIPMENT: The quiet pistol and a knife, and the copier for the partners' ledger if you are asked for it: twenty seconds on their terminal, then bring it away. Nothing louder on the list. Firms like that keep a guard room, and guard rooms keep what guards like. Pemberton worked in an office once. They still talk about it.
- Seen in the level: A partner will keep the strongroom's numbers on this floor
- Seen in the level: Their guard room has the switch for the strongroom
- Seen in the level: The stairs change ends at every floor: cross the building

### 13 FREIGHTER

**Old**

- Typed: Calder & Voss own one ship, the Oriel Voss, and Quill's Barnacle has been riding on her since the shipyard. She sailed for the island two nights ago. She is the only thing afloat their shore watch will not fire on, and her boat is how you land. / A trawler puts you under her bows in the dark and you go up the anchor chain. There is a gale and she is steaming into it. Her well deck is awash and chained off, so the way aft is through her: the foredeck, down the companion, both holds, up among the deck cargo, over to the house, up to the bridge. Every stage has a door, and what opens each is in that stage. The crew are Varrick's, in oilskins, and there are a good many of them. / Ring her engines to stop from the bridge. She cannot put a boat down with way on her, and I want her left drifting, not arriving. Then lower the boat and go. There is thunder about, and a shot fired under it is a shot nobody heard. I know you can count. H. / At Secret Agent clearance and above: photograph whatever is in her second hold. At Covert Agent clearance: her wireless mast stands on the gallery in front of the house. Bring it down before you set foot on the bridge, or the island will know she was taken.
- MARSH: I asked the register what she carries. Mineral samples, outward, every voyage. Nobody ships rocks to an island made of them. Wear something that dries. O.
- QUILL, EQUIPMENT: The Barnacle is still on her, so do thank it. A rifle, the quiet pistol, three grenades, a camera, and one charge on an eight-second fuse for anything tall and made of lattice. Stand round a corner. The camera is the waterproof one. Pemberton tested the other.

**New**

- Typed: Calder & Voss own one ship, the Oriel Voss, and Quill's Barnacle has been riding on her since the shipyard. She sailed for the island two nights ago. She is the only thing afloat their shore watch will not fire on, and her boat is how you land. / Board her at sea, in the dark, in a gale. Take her from the bows to the bridge, stop her, and leave in her boat. She is to be left drifting, not arriving.
- HASK, CONTROL: The crew are Varrick's, in oilskins, and there are a good many of them. Her well deck is awash, so the way aft is through her. There is thunder about, and a shot fired under it is a shot nobody heard. I know you can count. H.
- MARSH: I asked the register what she carries. Mineral samples, outward, every voyage. Nobody ships rocks to an island made of them. Wear something that dries. O.
- QUILL, EQUIPMENT: The Barnacle is still on her, so do thank it. The quiet Krieg, the quiet pistol, a knife, three grenades, a camera, and one charge on an eight-second fuse for anything tall and made of lattice. Stand round a corner. The camera is the waterproof one. Pemberton tested the other.

### 14 CAVES

**Old**

- Typed: The tower's books put the base under this mountain, and its supplies come in by sea. You go ashore on the black beach on its north side, where the boats land, and go in the way the stores go. / There is a shore watch on the beach with a signal lamp. Beyond the cliff a sea cave runs back to a flooded gallery, a chasm, a chamber the surveyors called the crystal room, and then a steel door: the back of the base. It is one way all the way, and it is held. / The tide turns as you go in, and it fills the sea cave and the gallery to the roof. There is no coming back that way. Two charges: one for whatever is in your way, one for the door. The door's has a long fuse. Set it, keep them off it, and go through when it has gone. / At Secret Agent clearance and above: photograph the manifest at the landing stage in the sea cave. At Covert Agent clearance: the shore watch must not light their signal lamp. It is lit by their alarm. Put it out before anyone rings one.
- MARSH: I have typed this one myself, on my own machine, and burnt the ribbon. Nobody here knows where you are tonight but me. Mind the tide; I looked it up. O.
- QUILL, EQUIPMENT: One torch, clipped to your collar so both hands are free. It lights itself when you go in under the rock, and it is out while you crouch. They will see it as far as you see by it. Two charges. The detonator is for the first; the second I have given forty-five seconds of fuse, because that door will not notice anything smaller and you will want to be elsewhere. One camera. It is not waterproof. Nor are you.

**New**

- Typed: The tower's books put the base under this mountain, and its supplies come in by sea. The freighter's boat has put you on the black beach on its north side, where their boats land. / Go in the way the stores go: under the cliff, through the rock, to the back door of the base, and through it. It is one way all the way, it is held, and the tide is coming in behind you.
- HASK, CONTROL: There is a shore watch on the beach, and what they see the base hears. Past them it is dark, and they know it better than you do. The sea fills the way in behind you to the roof, so there is no coming back. Keep going. H.
- MARSH: I have typed this one myself, on my own machine, and burnt the ribbon. Nobody here knows where you are tonight but me. Mind the tide. I looked it up. O.
- QUILL, EQUIPMENT: One torch, clipped to your collar so both hands are free. It lights itself under the rock and is out while you crouch. They will see it as far as you see by it. Two charges: the detonator is for the first, and the second has forty-five seconds of fuse, because that door will not notice anything smaller. One camera. It is not waterproof. Nor are you.

### 15 LAIR

**Old**

- Typed: You are inside. From the back door there is one way through the mountain, and it runs beside their monorail: lava tubes they never finished, then the works, then where they live. Each ends at a blast door, and each door wants a card. Whoever has that stretch has its card on him. / A works car runs the line every forty seconds. While it stands at a platform it is something to get behind. When it is moving, be off the rail. The tubes have lava in them, railed off but for two slabs across it. Do not test either. / The red card opens a platform, and a car from there crosses the crater to Varrick's dining room. Corvane is his dinner guest. He will want to talk first; he always did. Then go through him to the lift. / At Secret Agent clearance and above: Varrick has four launch technicians locked up, one in the tubes, two in the works, one in the quarters. Without them nothing flies. Let them out. At Covert Agent clearance: there are four reactor pumps in a pit under the works. Put a charge on each.
- MARSH: Edmund wrote to him once. I posted it myself, to a hotel in Vienna, and I have always wondered whether it was read. If you find it, do not open it either. O.
- QUILL, EQUIPMENT: A Kolt, a Halden, a Harrow, four grenades. Four charges for the pumps: they are on a long clock and will keep. And the tie clip. It opens one blast door that you have no card for, blue or amber, once: face the reader and use it. It will not shift the red one; that door was built by somebody who had met me. Pemberton wore the prototype to a wedding. I'd stand further back than you're thinking.

**New**

- Typed: You are inside the mountain. From the back door there is one way through it, beside their monorail: the lava tubes, the works, and where they live. Beyond those a car crosses the crater to Varrick's dining room. / Corvane is his dinner guest. He will want to talk first. He always did. Go through him to the lift, and the lift goes down to the missile.
- HASK, CONTROL: Each stretch ends at a blast door, and the men on it open it for each other. The works car runs the line whether you are on it or not, and there is lava where the floor stops. As for Lukas: I taught him the same things I taught you. I am sorry for that now. H.
- MARSH: Edmund wrote to him once. I posted it myself, to a hotel in Vienna, and I have always wondered whether it was read. If you find it, do not open it either. O.
- QUILL, EQUIPMENT: A Krieg, a Halden, a Harrow, four grenades, and four charges on a long clock, for pumps if you are asked. And the tie clip. It opens one blast door you have no card for, blue or amber, once: face the reader and use it. It will not shift the red one. Pemberton wore the prototype to a wedding. I'd stand further back than you're thinking.

### 16 COUNTDOWN

**Old**

- Typed: The lift from his dining room goes down to one place, and the missile is in it. It is fuelled, it is aimed at the summit, and its count has started. Nobody is coming. There is you. / The silo goes down in stages: the control room, then three gantries round the missile, then the pit. Each gantry has a launch terminal. Shut down guidance on the third and the fuel on the second, and each puts the count back. Lock the clamps on the first and it stops. Each gate down opens when its terminal is done, and not before. / Varrick is at the bottom, in a booth made to keep a launch out. He will not come out of it and he will not stop talking. Four junction boxes round the pit work its shutters. After him there is one way out: the flame trench, east, to the sea. Marsh has a boat there. H. / At Secret Agent clearance and above: wipe the launch computers in the hall off the control room. It takes twenty seconds and the count does not wait. At Covert Agent clearance: when he is done with, the mountain will not stand long. Be on the boat before it goes.
- MARSH: I have borrowed a boat. Its owner does not know and I should like to return it. The trench comes out where the cliff is burnt black: you cannot miss it, though I expect you will try. O.
- QUILL, EQUIPMENT: A Kolt, a Harrow, three grenades. Nothing clever this time: there was no time to make it, and nothing I make would go through that glass. Do not shoot the green tanks on the second gantry while you are standing on the second gantry. Pemberton read a count backwards once. We found his watch.

**New**

- Typed: The lift from his dining room goes down to one place, and the missile is in it. It is aimed at the summit and its count has started, on what fuel they have. Nobody is coming. There is you. / Stop the launch, finish Varrick, and get out before the mountain does what mountains do. Marsh has a boat.
- HASK, CONTROL: The silo goes down in stages round the missile, and every stage you take from them buys you time for the next. Varrick is at the bottom, behind glass made to keep a launch out. He will not come out and he will not stop talking. Do not listen. H.
- MARSH: I have borrowed a boat. Its owner does not know and I should like to return it. I shall be where the cliff is burnt black: you cannot miss it, though I expect you will try. O.
- QUILL, EQUIPMENT: A Krieg, a Harrow, three grenades. Nothing clever this time: there was no time to make it, and nothing I make would go through that glass. Do not shoot the green tanks on the second gantry while you are standing on the second gantry. Pemberton read a count backwards once. We found his watch.

### Bonus: PLATFORM

**Old**

- Typed: Halcyon Platform went quiet two days ago. The men who took it hold two of the crew, and have a company scientist working under guard. Leave her unharmed. / Go in by boat, under the rig. Climb the leg to the gantries, find the lower door and work up. Copy the shipping files, get the crew to the helipad, and come back down to the boat. / The crew go out by helicopter, not you. Their guards will turn on them if they see you coming.
- HASK, CONTROL: Nobody on the gantries can reach an alarm. Deal with them there, quietly, and the rig sleeps on. H.
- MARSH: Two cards on two guards: blue in the guards' room off the corridor, the other on whoever is minding the scientist. I do hope she is being difficult.
- QUILL, EQUIPMENT: Decoder, copier, jammer and one charge, all signed for. The charge is for the generator, if the Section asks for it done. Do not test it on the boat. Pemberton tested one on a boat.

**New**

- Typed: Halcyon Platform went quiet two days ago. The men who took it hold two of the crew, and have a company scientist working under guard. / Go in by boat. The Section wants the shipping files, and the crew alive: their guards will turn on them if they see you coming. They leave by helicopter. You go back to the boat.
- THE CHIEF: The scientist is not to be harmed. Bring the crew home, Sparrow. E.
- HASK, CONTROL: Nobody on the gantries can reach an alarm. Deal with them there, quietly, and the rig sleeps on. H.
- MARSH: Two doors want cards, and cards live in pockets. As for the scientist, I do hope she is being difficult.
- QUILL, EQUIPMENT: Decoder, copier, jammer and one charge, all signed for. The charge is for the generator, if the Section asks for it done. Do not test it on the boat. Pemberton tested one on a boat.
- Seen in the level: A blue card in the guards' room off this corridor
- Seen in the level: Whoever minds the scientist has the other card

## What should go in the shared documents

Not edited here, as asked.

- **HANDOVER:** every dossier has a site photo; briefings are a situation and headed sections; the pause menu is five lines with options, and `--debug` brings the bays back; `--options` opens paused on the options for a still. The wrist computer's fifth page is "resume, restart, options, quit to desk, quit game", and Esc then "Abandon the case" is now "Quit to desk". Launch arguments: add `--debug`, `--options`.
- **DECISIONS:** rows a to h above.
- **CAMPAIGN:** nothing changed. Its line "Opening a folder gives the mission's pages: situation, objectives, site photo and plan, people, equipment" is now nearer the truth.
- **STORY:** nothing changed. Section 3's table could say missions 1 to 6 carry a line in the Chief's hand as well as her signature.
- **BACKLOG:** the items under "Left" below.

## Shared files touched

Other streams may have touched these; none is in `Weapons/`, `Gear/` or `Audio/Music*.cs`.

- `src/SilverSight.Sim/Levels/<Level>.People.cs` for all sixteen and `PlatformRig.People.cs`: the `Briefing` and `Notes` blocks, a `Cues` block or lines in it, and `NoOrder = true` on six. **No `Loadout` line was edited.**
- `src/SilverSight.Sim/World/NestDef.cs` (`RadioCueDef.Seen`), `src/SilverSight.Sim/GameSim.Storm.cs` (one line).
- `src/SilverSight.Game/Audio/Voices.cs` (one line: `Seen` cues have no voice).
- `src/SilverSight.Engine/Audio/SoundPlayer.cs` (music and effects levelled apart). `SoundDirector.cs` was not touched.
- `src/SilverSight.Game/Hud/PauseMenu.cs`, `WristComputer.cs`, `HudRenderer.cs` (one string); `Screens/GameSettings.cs`, `DossierLayout.cs`, `PaperScreens.cs`, `PaperScreens.Cases.cs`, `ScreenFlow.cs`, `ScreenFlow.Views.cs`; `Input/CommandReader.cs`.
- `src/SilverSight/GameHost.cs`, `GameHost.Pause.cs`, `GameHost.Flow.cs`, `LaunchOptions.cs`.
- Tests changed to match: `PauseMenuTests`, `DossierLayoutTests`, `PrisonTests`, `BarracksSideDoorTests`, `EmbassyLiveTests`, `TowerPlayTests`, `TowerTests`, `SummitRuleTests`, `WorkshopTests`. New: `SitePhotoTests`, `SeenCueTests`.
- `assets/photos/`: eight new pictures.

## Tests

0 warnings. 2784 tests pass and one measurement is skipped by design (2723 before); `.\dev.ps1 check` is all green and `artifacts/smoke.png` was looked at (the rig's corridor, as ever). New or extended:

- `PauseMenuTests`: a player's menu is the five lines and names no bay, difficulty or time; quitting to the desk is asked twice; with `--debug` the bays are as before; the options list every setting, change by Enter or sideways and go back; a setting is what the game then does (volumes as shares, the mouse scaled and inverted in `CommandReader`); every piece of music is named so its volume is the music's.
- `DossierLayoutTests`: every dossier still keeps every word on a page at both page widths; a heading is never last on its page; every briefer has a heading; and for each of the seventeen, the briefing is a short situation and one section from each of the right people, with no phrase from the how-to list.
- `SeenCueTests`: a `Seen` line is put on screen without the radio's prefix and the radio still speaks after it; none has a voice line; each is noticed in a room the level has, and fits one line.
- `SitePhotoTests`: above.

## Seen, and never seen

**Seen as stills** (in this worktree's `artifacts/`, not committed): the pause menu (`r35-pause`), its options (`r35-pause-options`), the debug menu on two sheets (`r35-pause-debug`), the drawer's settings sheet with its rules of ticks (`r35-settings`); BARRACKS' first two spreads with `SITUATION`, the signature, `THE CHIEF` and `HASK, CONTROL` (`r35-dossier-barracks`, `-2`); LAIR's first spread headed `NO ORDER ON FILE` with its new photograph (`r35-dossier-lair`); SUMMIT's equipment spread with Quill's slip headed (`r35-dossier-summit-2`); the wrist computer's briefing page in TOWER (`r35-wrist-briefing`); every candidate photograph, and all nine older ones.

**Never seen:** a `Seen` line on screen in play (tests only: nobody has walked to one); Marsh's yellow note with its heading; the Chief's hand under a photograph in missions 2 to 8; the dossiers of the other thirteen missions; the new photographs on the cases screen's folder (the still's scratch save had the case sealed); a setting being changed with a key, in the pause menu or on the sheet; a volume heard to change. Nothing was heard. Nobody pressed a key.

## Left

- **The `Seen` lines are placed by room or by a box in plan, from reading the builders, not from walking the levels.** BARRACKS' three and SUMMIT's one use boxes worked out from building footprints and may fire early, late or not at all. A play of each early level will say.
- **A volume changed while paused is heard on resuming**, not at once: the loops are only given their level while the game runs.
- BARRACKS' dossier runs to four spreads with Hask alone on the second and a blank page opposite; EMBASSY's and ARCHIVE's are longer too. Shorter sections, or the Chief's hand moved to the left page, would bring them back to three.
- A `Seen` line stays three seconds, as any message does. The longest are sixty letters. If they are missed, they could stay as long as a wrapped subtitle.
- The ring round OFF on the settings sheet touches the line above and below, now that the lines are closer.
- The equipment list still reads "Body armour: none issued" on every mission.
- Photographs of BARRACKS and SAFEHOUSE could be retaken.
- The F keys are still live for a player (decision e).
