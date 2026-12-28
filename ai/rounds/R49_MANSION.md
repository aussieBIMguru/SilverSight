# R49: MANSION

*Started 28 Dec 2026 · Milestone M16, Act Two mission 8 ◆ · Unattended · Status: Building · After R48*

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
| Dogs | They track and bark, on a lead with a handler. They follow your trail and bring the guards. They never bite and can't be hurt: the sight won't fire on one. With its handler down a dog sits by him and whines. Crossing water, or a biscuit from Quill, loses it | Gavin, 28 Dec 2026 |
| Way in | The trellis, a bit of roof, the attic window; then down through every level | Gavin, 28 Dec 2026 |
| The long table | In the basement, near the end. The insider file is upstairs of it, in the study | Gavin, 28 Dec 2026 |
| How is it run? | Unattended to the end, with a hostile review | Gavin, 28 Dec 2026 |

## Defaults unless Gavin says otherwise ◇

- **The snipers:** seen from a wooded rise outside the wall, with a silenced rifle that stays there. Four on Agent, five on Secret, six on Covert, on roofs, a balcony and the greenhouse. A shot missed makes them look; one left alive can be passed, but he watches the gardens.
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

- [ ] Every phase is done; 0 warnings; all tests pass
- [ ] It can be done from start to end on each clearance, quietly and loudly
- [ ] No dog can be hurt by anything
- [ ] Every line has a clip that is found
- [ ] Seen on screen, or listed as not seen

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

## Result