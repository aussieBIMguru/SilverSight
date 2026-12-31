# R49: MANSION

*Started 28 Dec 2026 · Milestone M16, Act Two mission 8 ◆ · Unattended · Status: Closed · After R48*

## Goal

`--bay mansion` is playable: snipers taken from afar, the gardens past torches and dogs, up a trellis to the attic, down through the Meridian's house to its basement and the way into UNDERWORKS.

## Gavin's brief, 28 Dec 2026, in his words

- "it should begin in the gardens of the mansion, where we have to eventually climb up an arbor trellis to an upper window and break into the mansion. Guards with torches patrolling and dogs mighty be an interesting mechanic, like they hunt you down? i dont like the idea of hurting animals though, maybe not"
- "Maybe we begin with taking out all the snipers from afar before going through the gardens, we havent sniped much in the campaign?"
- "Once in the mansion yes there are patrols heading around the corridors, its generally a round ring around the main hall and entry foyer, and a basement which we will eventually infiltrate. Maybe the basement area is accessed via secret bookcase with a head switch, Quill can remark how horribly cliche that is maybe for a laugh"
- "Maybe there's surveillance and alarm systemns to disable on upper floor before heading down, floors are pressure alarmed on ground floor until then"
- "Maybe we retrieve intel that suggests an insider of the agency operating from afar, alluding to sparrow but not directly, thats the special story item for the mission"
- "The mansion has a small greenhouse, a gallery, main foyer double height ,upper floor bedrooms and security room as well as guest and storage rooms, an attic level (maybe we come in at the atic level?), lower floor has a study where the bookcase is to further down, then basement has cellar and various operations rooms and storage rooms for Meridian equipment before we end with the entry to the underworks"

## Settled questions

| Question | Answer | By |
|---|---|---|
| Dogs | They track and bark, on a lead with a handler. They follow your trail and bring the guards. They never bite and can't be hurt: the sight won't fire on one. With its handler down a dog runs off (29 Dec 2026; it used to sit and whine). Crossing water, or a biscuit from Quill, loses it | Gavin, 28 Dec 2026 |
| Way in | The trellis, a bit of roof, the attic window; then down through every level | Gavin, 28 Dec 2026 |
| The long table | In the basement, near the end. The insider file is upstairs of it, in the study | Gavin, 28 Dec 2026 |
| How is it run? | Unattended to the end, with a hostile review | Gavin, 28 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **The snipers:** seen from a wooded rise outside the wall, with a silenced rifle that comes along. Four on Agent, five on Secret, six on Covert, on roofs, a balcony and the greenhouse. A shot missed makes them look, and all of them must be dealt with (D-384).
- **The pressure floor:** the ground floor's rings the alarm until the security room is dealt with. It is seen for what it is: a red lamp at every door and a line from Hask before the stairs. Nothing at foot level is a beam (D-323).
- **The alarm** never ends the mission. It wakes the house, and men come through the windows.
- **Sleepers** in two bedrooms, who are not guards and must not be hurt.
- **The insider file:** reports from somebody inside the Registry, in no hand you know, signed with a small drawn bird's footprint, sent from a long way off. Hask is a beat too quick to say he will look into it. Nobody says Sparrow.
- **The table:** laid for eight, titles and no names, one chair lower than the rest and still warm.
- **Objectives:** open the way below, photograph the long table, get down to it (all); take the insider file (all, it is the story's item); shut off the house's alarms (all); collect three pieces of intel (Secret); never be challenged upstairs (Covert).
- **Music:** his riff on a muted string, low; the guitars when you are seen. A real variant, not a copy.

## Out of scope

UNDERWORKS itself. Biting, or hurting, any animal. Swimming.

## Phases

| # | Phase | Done when | Status |
|---|---|---|---|
| P0 | **The unknowns first:** a dog that follows a trail, barks, loses it and is never harmed; a floor that rings when trodden on until shut off; a bookcase that opens to a switch in a bust | Each has a test | Done |
| P1 | The ground: rise, gardens, greenhouse, house on four levels, basement, all walkable | A walk from start to end; inside the drawing budget | Done, budget still to measure |
| P2 | People, objectives, radio, sniping | Bots do every stretch at each clearance; every objective met and failed | Done |
| P3 | Dressing, textures, light, theme, voices, the desk | Stills looked at | Done |
| P4 | Hostile review, fixes, write-up | Findings dealt with | Done |

## Risks

- **Dogs are new.** A tracker that can't be stopped is no fun, so there have to be two plain ways to lose one, both told in time.
- **Stacked floors.** Four levels under one roof, a double-height hall, and gardens seen from windows.
- **Sniping across the whole garden** draws everything at once. QUARRY's figures are already over their budget.

## Done when

- [x] Every phase is done; 0 warnings; all tests pass
- [ ] It can be done from start to end on each clearance, quietly and loudly (bots do it in five stretches, never in one run)
- [x] No dog can be hurt by anything
- [x] Every line has a clip that is found
- [x] Seen on screen, or listed as not seen

## Progress log

**P0 (28 Dec 2026).** `DogDef` and `GameSim.Dogs.cs`: footprints every metre, good for 45 s; a dog that comes on them pulls its handler along at 2.4 m/s and barks, and a bark near the player brings up to two more men. Water or a biscuit ends it. It has no health, rounds and blasts never ask where it is, and the trigger will not work on it. `PressureDef`: wired floors until an objective is done; furniture is not floor. The bookcase is a locked sliding door, an `UnlockDef` and a one-step `HackDef`: no new code. Seven tests. No picture or sound of a dog yet.

**P1 (28 Dec 2026).** The ground: a rise outside the wall, six gardens either side of a canal, a terrace, the leads over the greenhouse; the house on a ring round a two-storey foyer, with an attic; ten rooms underneath, behind the study's bookcase. Furnished and lit. 19 tests: every stretch walks, and each marksman's place can be seen from the rise (two could not, and were moved). Stills looked at. Not yet drawn: dogs.

**P2 (28 Dec 2026).** Twenty-six people, two dogs, two cameras, ten objectives, the radio. Bots (`MansionBotTests`): the rifles from the rise on each clearance; four stretches fought on each clearance, 12 runs apiece; the same four crouched and silenced on Covert, 24 runs apiece, at least 4 asked. The bots moved things: the gate opened on two torches' faces (a hedge inside it), the attic's smoker looked at the window, a camera shut the only quiet way to the security room, and three men below looked straight at the doors. Guards see 24 m at night, not 30. All first guesses.

**P3 (28 Dec 2026).** The dogs have a body, a walk, a sit, a lead, a bark and a whine; biscuits can be held and thrown. The theme is Eaglet's riff in an eighth key at 88, over a clock (nobody has heard it). Seventeen radio lines have clips. The desk entry, the story page and the hidden evidence (the place card) are in. Red lamps say the ground floor is live, and go out with it. The gardens and house were made brighter; the wood was not, because a lit wood gave the player away to the marksmen before a shot. Bench: every view under 3.2 ms at p99 and inside both budgets.

**P4 (29 Dec 2026).** Reviewed by an agent told to break it: 12 findings and some small ones. The worst was the arbour's roof, which stopped every climb and put the player through the greenhouse wall; no test had climbed it. All dealt with, each with a test that was seen to fail with its fix undone (`MansionReviewTests`, `DogTests`): no dog without its handler; shutting the alarms off stops a ringing one and deadens the house's buttons and cameras; the upstairs rule goes by where the player is, and counts cameras; a silenced shot from over 35 m is not placed; a miss or a wound makes a marksman look, aim for 2.4 s and fire for 38; no wave steps out beside the player; men come through the study's windows if the alarm has rung; a handler waits while his dog eats; dogs go round hedges; a man in the sights can be shot with his dog behind him; guests may not be hurt on any clearance. The gardens now count as dark where they look dark (SHIPYARD's numbers). Bots: quiet play is now run on all three clearances. The rifle comes along into the house after all, and the snipers must be dealt with: a default changed, not a fault.

## Feedback

**Gavin's first play, 29 Dec 2026** (the build before the review's fixes):

- "the mansion needs to appear ore stately from outside with an articulated roof"
- "climbing the arbor bugs out and you fall into the greenhouse partway up"
- "there arent guards in the attic, which i guess is ok?"
- "there is only one dog and it doesnt seem to make much of a difference overall. Its whine sounds weird. Maybe it just runs off if its owner is dispatched"
- "the manor itself felt a bit underdecorated, some sparse bedrooms and no bathrooms etc"
- "too much body armor again"
- "the underground area looked quite barren and concretey, should feel more like a base of operations"
- "maybe the ground floor glows red in tiles sutbley to show its alarmed during that state?"
- "maybe theres security cameras to take out as well with shots on the way to the security room"
- "felt like not much in the way of enemies once youre in, and rooms quite dead end in nature, maybe they interconnect a bit more, or youre forced to route through it more intentionally by barred doors"
- "maybe a keycard or two to deal with in getting through the mansion"
- "If possible also files should go in logical places. On study desks, next to cupboards etc. not just randomly plonked about, add proper kitchen and butlers zone etc. as well as washrooms adjoined or between bedrooms etc."
- "it should be a somewhat believable manor"
- "also lose the big walls in the lobby, grand staircase and balistrades, pillars below picking up the balcony underneath"
- "chandeleir as well"
- "im unsure if it suits but maybe we have the unknown voice (staraus) comment when we get to them main dining room that theres a little bird poking around where it's not wanted, maybe he grammar corrects and cuts off the handler at the time, and that he's sending one of their best to deal with me shortly if we proceed any further into their headquarters. Too late to turn back, but not too late to give yourself up"
- "make sure those tree textues look decent and not trees just randomly stacked"

| Point | Sort | What was done |
|---|---|---|
| Stately, articulated roof | Design | A stone front in even bays with sills, hoods, cornice and portico; a slate mansard with a clock gable, dormers and chimneys (`Mansion.Front.cs`) |
| The arbour | Bug | Already fixed when he wrote (the review found it too); climbed by a test |
| Attic guards | Tuning | One on every clearance, a second on Covert |
| Dogs | Tuning, bug | Both out on every clearance (one on Agent before). Scent found from 3.5 → 6 m, good for 45 → 60 s, followed at 2.4 → 2.8 m/s; a bark carries 14 → 22 m and brings 2 → 3 men. The whine is gone: with its handler down a dog barks once and bolts |
| Bare, no bathrooms | Design | Every room furnished again; three bathrooms, a dressing room, a sitting room, a washroom, a maid's closet, a cloakroom, a gun room, a dining room |
| Kitchen, butler's zone | Design | Kitchen, butler's pantry and servants' hall down the east side |
| Files in logical places | Design | Guest list on the butler's desk, order on the storeman's, minutes on the master's; a test holds every paper and card to a piece of furniture |
| Body armour | Tuning | Two vests → one, in the men's quarters below |
| Barren basement | Design | White and teal walls, a signals room, operations with a wall map and plotting table, stores, bunks and a mess, pipes and racks |
| Floor glowing red | New | The joints of the wired tiles glow faintly in every room downstairs, and go out with the alarms |
| Cameras to shoot | New, bug | A third one on the landing. A round now breaks a camera it flies through: it used to break only when the round landed beside it, on every level |
| More enemies, routes, barred doors | Design | Eight more people in the house and four below, by clearance, and some of the others now out on Agent too. Bedrooms run one into the next through their bathrooms. Iron gates on the study, the greenhouse and the landing never open to you |
| Keycards | New | Blue for the security room (the man on the landing, or the dressing room); amber for the study (the butler, or his pantry) |
| The lobby | Design | Walls out; a grand stair with a runner, balustrades, pillars under the landing, a chandelier |
| The voice | Story | At the long table Stroud cuts Hask off over "them who", then warns you (D-390). Subtitled VOICE, as in CHAMBERS |
| Trees | Bug | The wood's walls were one row of firs tiled upwards. Now dark trunks with a single row of tops behind; the sixth marksman's hide is in a tree with a trunk, boughs and a crown |

**P5 (29 Dec 2026).** All of the above. Bots, 12 runs a stretch, fighting (Agent, Secret, Covert): the gardens 12, 12, 12; the attic and upstairs 12, 11, 12; down to the pantry 9, 11, 12; round to the study 9, 11, 12; underneath 12, 10, 12. Unseen: 3 to 8 in 12 on Agent and Secret, 6 to 9 in 24 on Covert. The rifles: 10, 12, 12. The park drew 25,000 flat triangles with the new front, over the budget of 20,000, because every fitting in the house was drawn with it; a room can now keep its fittings to itself (`RoomDef.SceneryInside`), and it draws 12,200. 4259 tests pass, one is skipped by design.

**Gavin's second play, 29 Dec 2026:**

- "radios a bit too helpful/chatty on this one, if he can cool it a bit on basics like finding a keycard etc."
- "maybe just keycards in bedrooms and you have to sneak toa void waking them in their rooms specifically"
- "dogs are OK but should scent you out a bit more readily, forcing you to use biscuits to distract them. If you throw a biscuit theyll hunt that out first as well, one per dog so two cant hone in on one biscuit,m they become checked out. Maybe dogs run ahead of their owners to scout ahead so you can biscuit decoy thme if needed, but they hone right in on you if they catch you and dont biscuit them before"
- "the bust line triggered on 1F, we need it to happe in that specific room not before then as its a comic gag"

| Point | Sort | What was done |
|---|---|---|
| Radio too helpful | Tuning | Eight of Hask's lines cut: the rifle left alive, dogs and water, where the switch is, whose card, the cameras, the stairs, the butler's pass, the way round to the study. What is left upstairs is that people are asleep and that the floor is wired. The briefing's notes now carry the two things worth knowing beforehand: passes are kept by the bed, and dogs lose a scent over water. Quill's biscuit line now says "One each. They don't share." |
| Cards in bedrooms, sleepers | Design | Blue by the bed in the north-west bedroom, amber by the bed in the guest room, each under a lit lamp; nobody carries one now, and the dressing room and pantry have none. A third sleeper in the west bedroom. Running in the room wakes one in 0.7 s, walking within 5 m of the bed in 2.2 s, crouching never, short of climbing on the bed. A silenced shot within 7 m wakes them too. They stir first ("SOMEBODY STIRS"), and settle in 8 s if left alone; awake, they set off the alarm, or bring two men once it is cut (`SleepersDef`) |
| Dogs scent more readily | Tuning | Footprints smelt from 6 → 8 m and for 60 → 75 s, and the player in person from 14 m |
| Dogs run ahead | Design | Off the lead, up to 9 m ahead of the handler at 3.6 m/s |
| They hone in | Design | A bark and 1.2 s to get a biscuit out, then 6.6 m/s (you run at 5.8). It stands off at 1.7 m and barks every 1.6 s while its handler comes. It never bites |
| One biscuit, one dog | Design | The nearest dog claims it, runs to it even off your trail, eats for 45 s (12 before) and smells nothing for 45 s more. The other wants its own. Still three biscuits for two dogs |
| The bust, heard upstairs | Bug | It went by distance alone, through the floor. Now only in the study (`HackDef.OnlyInItsRoom`); the test fails without it |

**P6 (29 Dec 2026).** All of the above, with tests in `DogTests`, `MansionHouseTests` and `MansionBotTests`. Dogs also keep out of the water now unless there is a biscuit in it. The man in the sitting room stands at the fire with his back to you (he used to walk into the west bedroom, which has somebody asleep in it now). Bots, 12 runs a stretch, fighting (Agent, Secret, Covert): the gardens 12, 11, 12; the attic and upstairs, now by way of both beds, 12, 9, 10; down to the pantry 6, 11, 12; round to the study 11, 10, 12; underneath 12, 11, 12; the rifles 10, 12, 12. Unseen: 3 to 8 in 12 on Agent and Secret, 5 to 8 in 24 on Covert. Creeping over the gardens, every one of 12 was smelt; three got into the canal and were lost, nine were run down, and a biscuit called the dog off all nine. Every view is inside both budgets, 3.4 ms at worst for p99. 4270 tests pass, one is skipped by design.

**Gavin's third play, 29 Dec 2026:**

- "sleeping people face the wrong way around, they should get out of bed and run to the entry as well, and once theyre out of their room they set off an alarm."
- "The mission felt ever so slightly too easy on agent/secret especially once in the mansion, maybe a few extra guards needed"
- "maybe add a patrol of 2x guards in the greenhouse area"
- "maybe if you snipe a dogs walker when theyre together or take them down they also bark and alert other guards, that way you cant jjust easily snipe cheese the ggardens."

| Point | Sort | What was done |
|---|---|---|
| Sleepers the wrong way round | Bug | Heads are on the pillows now; a test holds them there |
| Up, out, and then the alarm | Design | Woken, a guest sits up, stands (1.4 s) and runs for the front door at 3.6 m/s. The alarm goes when they are out of their own room, not before: about 4 s in all. A blow on the way stops them, and does not count as hurting a guest; a bullet still does |
| Slightly too easy on Agent and Secret Agent | Tuning | Agent, in the house: a new man in the hall, and the second man in the security room, the one at the sitting-room fire and the one in the servants' hall now come from Agent (from Secret Agent before). Below: the spine and quarters men likewise. Secret Agent: a new man in the linen room and a second walker on the ground floor, and a second man in the quarters (from Covert before) |
| Two in the greenhouse | New | Two together round the benches, one with a torch, on every clearance. The morning room's man now stays in the morning room |
| A dog whose handler is taken down | Design | If it is within 14 m of him it goes to him and barks for 9 s, and up to three men who are outdoors within 45 m come running, on the alert. Then it bolts, as before. A dog with a biscuit doesn't notice. Men come to the body, not to the rise |

**P7 (29 Dec 2026).** All of the above (`People.Wake.cs`, `GameSim.Sleepers.cs`). Bots, 12 runs a stretch, fighting (Agent, Secret, Covert): the gardens 12, 8, 12; the attic and upstairs 11, 8, 10; down to the pantry 10, 10, 12; round to the study 9, 9, 8; underneath 10, 12, 12; the rifles 10, 12, 12. Unseen: 2 to 6 in 12 on Agent and Secret, 4 to 9 in 24 on Covert. The quiet bots that shoot are now given the camera by the guest room as already broken, and none of them fires beside a sleeper. Every view is inside both budgets, 2.6 ms at worst for p99. 4279 tests pass, one is skipped by design.

## Result

Playable from the rise to the way below: `.\dev.ps1 run --bay mansion`. Built, reviewed, played by Gavin and reworked to his points three times.

**Passed by Gavin, 29 Dec 2026,** after the third rework: "mansion round good to close out/commit, the fixes worked well". He gave no word on single parts, such as the theme or the voices.

**Seen by Claude, as stills:** the front and roof, the gardens and the trees, most rooms on every floor, a gate, a card reader, the lit floor, the voice's first line, the three bedrooms with their sleepers and both cards. A dog running up, and standing off from, a player. **Not seen:** a dog at a biscuit, or calling over its handler; a guest getting up and running; the greenhouse pair walking; the cloakroom, the gun room (but for a wall), the maid's closet and the upper washroom; the lit floor going out; a dog bolting; the bookcase opening; men through the study's windows; anything moving. **Not heard:** the theme, any voice, the bark, a sleeper stirring.

**Short of what was asked:** no bot has played it in one run from start to end.
