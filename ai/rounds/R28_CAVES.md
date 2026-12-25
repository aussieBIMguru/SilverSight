# R28: CAVES

*Started 24 Dec 2026 · Milestone M11 (mission 12) · Unattended · Status: Play-test*

## Goal

Build CAVES, the new mission 12 Gavin added on 24 Dec 2026: "a caves mission where you get from the beach where your boat comes ashore before volcano, and you go into cavern systems to access the operations base from within". A base level, playable from the boat to the back door, with its own rules proven in tests.

The layout, names and set pieces are our own. Nothing here copies any other game's level.

## Settled questions

Gavin's answers to staged questions, as recorded in `ai/proposals/BLACKSITE_OBSERVATORY_SETTLED.md` (section CAVES):

| Question | Answer |
|---|---|
| Shape | Beach, sea cave, then up inside: a flooded gallery, a chasm with rope bridges, a crystal chamber, and the base's blast door. One winding route with short dead-end side caves |
| Style | Run and gun in the dark: strongpoints in the big chambers, squads that come down the tunnels, shots that echo a long way |
| Features | Your own torch; a rising tide that closes the low passages behind you; charges and the detonator to blow a rockfall and the door. No mine carts |
| Ending | Set charges on the back door, hold off the garrison's answer, blow it and step through; the Lair starts on the other side |

Objectives from `CAMPAIGN.md` row 12: reach the back door and blow it; Secret adds photographing the landing stage's manifest; Covert adds bringing down the signal lamp before it is lit.

## In scope

The level, its people and mission, a torch, a tide, its theme, its radio lines and their clips, its textures, tests, stills.

## Out of scope

Renumbering the campaign, the desk's row for case 12, and the story folder's page list: the TOWER round does those. This round only makes the level playable by bay.

## Done when

- [x] `--bay caves` plays from the boat to the back door on all three clearances.
- [x] The way is one line: a test proves no stage can be got round.
- [x] The torch, the tide, the rockfall, the door, the parties and the Covert lamp each have a test.
- [x] `.\dev.ps1 check` is green.
- [ ] Gavin has played it.

## What was built

**The place** (`Caves.cs`, `Caves.Stages.cs`, `Caves.Dressing.cs`, `Caves.People.cs`). The land is 244 by 72 m and the way runs west to east, climbing. It is one `Yard`: 29 open rectangles in `Caves.Opens`, and everything else is rock. Six stages:

1. **The beach**, under the sky at night: the boat, the shore watch's fire, the signal lamp on its post, four rocks standing out of the sand. 40 m.
2. **The sea cave**: a mouth in the cliff, a high chamber with two pillars, a landing stage with a boat and the manifest in its north bay, a store in a dead end (a vest and a shotgun).
3. **The flooded gallery**: low, ankle deep from the start, doubling back on itself twice; an alcove; then a neck shut wall to wall by a rockfall, and a climb out of the water.
4. **The chasm**: a hall, a west rim, an island of rock and an east rim, with two drops between them, 12 m deep and glowing red from below. Each drop is crossed by one span of planks with rope rails. The spans are at different ends, so the island is crossed on the diagonal under fire from both sides.
5. **The crystal chamber**: three masses of crystal that give their own cold light, the garrison's post behind sandbags, and a side cave full of crystal (a vest, and the story's evidence).
6. **The door's chamber**: lit, with a pillar to fight round, the steel back door in the east wall, and a bent tunnel to the hatch the garrison come out of. Behind the door is one lit room of the base: stepping into it ends the mission.

**Who is there.** Thirty of the volcano's garrison on duty, eleven of them carrying torches: five on the beach, five in the sea cave, three in the gallery, eight at the chasm, five in the crystal chamber with their officer, four at the door. Twenty-one more in six parties who come for you (below). Each post inside has its own alarm.

**The mission.**

| | |
|---|---|
| Agent | Blow a way through the rockfall; reach the back door; set the charge on it; hold the chamber until it is blown; go in |
| Secret adds | Photograph the manifest at the landing stage |
| Covert adds | Bring down the signal lamp, and let no alarm be rung before it is down |

Loadout: the rifle, the silenced gun, a knife, four grenades, the detonator. Kit: two charges and a camera. The radio is the usual voice, with six lines as you come to places and six as things are done.

**The ending.** The door's charge is on a 45 second fuse, not the detonator. Setting it brings four of the garrison out of the hatch after 4 seconds and four more after 24. The door goes when the fuse says, and you walk in.

## Engine rules added

All general: any level can use them.

- **A torch the player carries** (`TorchDef`, `MissionDef.Torch`, `GameSim.Torch.cs`). The Gadget key switches it, whatever is in the hand. On, it throws a cone of light the way you look, drawn in your room and the rooms it reaches into (`DynamicLights.PlayerTorch`), and you count as lit and are seen 1.6 times further off (`Guards.PlayerTorchSeenScale`). Off, there is only what light the place has. A click as it is switched (`SimEventKind.TorchSwitched`).
- **A tide** (`TideDef`, `LevelDef.Tide`, `GameSim.Tide.cs`). The water's height is a pure function of the seconds since it turned. It turns when you first stand in a given part of the plan. Water over 0.45 m slows you to 0.7 of your pace; water over your eyes hurts 14 a second, in gulps every half second. On the clearances up to a named one the water waits at a set height until you have passed a given place. Messages as it passes set heights.
- **Water drawn** (`WaterView`, `LevelView.WaterY`): a sheet for each room the tide is in, lit by the room's lamps as the level starts and by any torch on it.
- **Stage bays**: `--bay caves.cave`, `caves.gallery`, `caves.chasm`, `caves.crystal`, `caves.door` start part-way along, for trying a stage.
- Outfits `garrison` and `garrison_officer` (existing grey, steel helmet).
- Eleven textures (`CavePainters.cs`): cave rock, cave floor, black sand, cave water, crystal, rockfall, rope rail, planks, stalactites, a steel hatch, the manifest.

## Seen and heard

Seen in stills, by Claude (in `artifacts/`, not committed):

- `caves-beach.png`: the beach at night from near the boat: two men at their fire, the cave mouth black beyond them.
- `caves-seacave-torch.png`: the sea cave by torchlight: a pillar, the water, the sandbags and a man at the post under his lantern.
- `caves-gallery-tide.png`: the gallery 200 seconds after the turn on Secret, by torchlight: the water well up under the low roof.
- `caves-chasm-torch.png`: the west rim: rope rails, the span of planks, lanterns on the island.
- `caves-crystal-dark.png`: the crystal chamber with the torch off: the crystal lit by itself.
- `caves-door-torch.png`: the door's chamber: the pillar, the striped steel door, a lantern beside it.

Not seen or heard:

- Nothing has been seen moving. Nobody has played it.
- The fight has not been played at all: the whole-mission runs have no soldiers in them.
- The theme, the torch's click and the twelve new radio clips have not been listened to.
- The water rising, the rockfall going, the door going, a party arriving: none seen on screen.
- The tide over the head (the view from under the water) has not been looked at. The sheet is drawn from above only.

## Short of what was asked

- **Rope bridges are roped spans.** Each is a causeway of rock with planks on it and rope rails, not a bridge hanging over the drop. A room cannot hang over another here. You cannot fall in.
- **Walls are stepped, not curved.** Chambers are several overlapping rectangles and standing rock, so walls step in and out, and roofs differ from piece to piece. Nothing is a diagonal or a curve.
- **The tide shuts the way back by drowning, not by a door.** Where the water is over your head you drown. On Agent it waits at knee height until you are past the rockfall, so it can never shut the way forward.
- **The garrison do not drown or wade.** Only the player is slowed and hurt by the water.
- **The torch is on the Gadget key**, not an item in the hand. See "Decisions to log".
- **Near things under the torch are too bright** in the stills (a pillar two metres off is white).
- **The garrison wear grey**, not the teal `LOOKS.md` gives the lair's guards, which is not painted yet.
- **No picture of the tide on screen** other than the water and four messages: no gauge.
- **Men beyond the rockfall who hear shooting** will walk to it and stand there until it is blown.

## Known, not done

- The level check warns about nothing; the two "floating things" and "solid things" tests list CAVES but, as for other levels, the first only writes its list out.
- `tests/.../FloatingThingsTests.cs` has two `if` lines one after the other from an earlier merge, so it only fails for VIENNA and ARCHIVE. Not touched here.
- The story's page for mission 12 is written below and not in the story book, because the book's list is being renumbered by the TOWER round.

## Progress log

- 24 Dec 2026: torch, tide and water added to the engine. Level laid out, people and mission written, textures painted, theme written. Whole mission walked by a scripted player on all three clearances (112 to 137 seconds at a run, soldiers absent). 20 tests. Stills looked at. Clips made for the 12 radio lines.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| CAVES | Is the torch an item or a key? | The Gadget key, with anything in the hand | It has to work with a gun up in a fight in the dark; as an item you could not see what you shot at. Gavin said a key for the detonator "seems silly"; a torch switch is the one thing a key suits. Easy to change: `GameSim.Torch.cs` |
| CAVES | How does the hold at the door work? | A 45 second fuse on the door's charge, and two parties out of a hatch while it burns | Uses what exists (`FuseSeconds`, `PartyDef.After`). The detonator is used once, on the rockfall |
| CAVES | Is the tide fair on Agent? | It waits at knee height until the rockfall is passed | "It only ever cuts off the way back." On Secret and Covert it is the clock alone: over the head about 4 minutes after the turn |
| CAVES | When does the tide turn? | When you first stand in the sea cave | So the fight on the beach does not eat the time |
| CAVES | What is the signal lamp? | A spotlight lit by the alarm; an alarm at each post | Covert: shoot it out before any alarm rings. Two objectives, one to do and one rule that lifts when the first is done |
| CAVES | Who is on the radio? | The usual voice | As the round's brief said. Hask is missing by now in the story: who this is wants Gavin's word |
| CAVES | What do the garrison wear? | A new outfit from existing grey and the steel helmet | `lair_teal` is not painted |
| Engine | Rope bridges | Roped causeways; drops fenced on every side | Rooms are flat in plan; a hanging deck would need rooms one over another across a portal |
| Tests | The texture catalogue's count was capped at 200 | Raised to 280 | There are 211 |

## Text written by Claude, for Gavin to check

**Briefing**

1. "The tower's books put the base under this mountain, and its supplies come in by sea. You go ashore on the black beach on its north side, where the boats land, and go in the way the stores go."
2. "There is a shore watch on the beach with a signal lamp. Beyond the cliff a sea cave runs back to a flooded gallery, a chasm, a chamber the surveyors called the crystal room, and then a steel door: the back of the base. It is one way all the way, and it is held."
3. "The tide turns as you go in, and it fills the sea cave and the gallery to the roof. There is no coming back that way. Two charges: one for whatever is in your way, one for the door. The door's has a long fuse. Set it, keep them off it, and go through when it has gone."
4. "At Secret Agent clearance and above: photograph the manifest at the landing stage in the sea cave. At Covert Agent clearance: the shore watch must not light their signal lamp. It is lit by their alarm. Put it out before anyone rings one."

Place: "A beach under the volcano". When: "0210 hours. No moon".

**Notes**

- Marsh: "I have typed this one myself, on my own machine, and burnt the ribbon. Nobody here knows where you are tonight but me. Mind the tide; I looked it up. O."
- Quill: "One torch, on your gadget key: it works with a gun in the other hand, and they will see it as far as you see by it, so do not wave it about on the beach. Two charges. The detonator is for the first; the second I have given forty-five seconds of fuse, because that door will not notice anything smaller and you will want to be elsewhere. One camera. It is not waterproof. Nor are you."

**Objectives**: "Blow a way through the rockfall in the gallery"; "Reach the back door"; "Set the charge on the back door"; "Hold the chamber until the door is blown"; "Photograph the manifest at the landing stage"; "Bring down the signal lamp"; "Let no alarm be rung before the lamp is down"; "Go in by the back door".

**Radio**, as you come to places: "You are ashore. Their fire is ahead of you." / "The sea cave. The tide is on the turn. Do not wait." / "The gallery floods first. Keep going east." / "A rockfall. Set a charge and stand well back." / "The chasm. Two spans, and both are watched." / "The crystal room. The door is beyond it."

**Radio**, as things are done: "You are through. The water cannot follow you." / "That is the door. Set the charge and hold them off." / "Forty-five seconds of fuse. Keep them off it." / "The door is down. Go in." / "You have their manifest. All they brought in." / "Their lamp is out. The base will hear nothing."

**On screen**: "TORCH ON: THEY CAN SEE IT TOO"; "THE TIDE HAS TURNED: THE SEA IS COMING IN BEHIND YOU"; "THE WATER IS AT YOUR KNEES"; "THE WATER IS AT YOUR WAIST: GET THROUGH THE GALLERY"; "THE GALLERY IS GOING UNDER"; "MORE OF THEM, OUT OF THE GALLERY"; "TORCHES COMING DOWN THE GALLERY"; "THEY HEARD THAT: THEY ARE COMING OVER THE CHASM"; "MORE OF THEM, DOWN FROM THE CRYSTAL"; "THE GARRISON ARE COMING OUT: KEEP THEM OFF THE CHARGE"; "MORE OF THEM, OUT OF THE HATCH".

**The story's page for mission 12** (not in the story book yet; see the next section). In the form of `StoryBook.Cases.cs`:

| Field | Words |
|---|---|
| Title | CAVES |
| Report | "Landed on the north beach under the mountain. In by the sea cave with the tide behind, and through the caverns to the back door of the base." |
| Finding | "The base is supplied by sea, and the caverns are its cellar. The door was blown and Sparrow went in." |
| Margin (Marsh) | "I looked up the tide and typed the order myself. Nobody else has seen this page. O." |
| Noted | "The landing stage's manifest lists more rations than a garrison that size could eat." |
| Found (the evidence) | "The shore watch's slate. The back door is opened from inside at each turn of the tide." |
| Riddle (Marsh, if missed) | "Soldiers chalk up what they must not forget, and leave it where it glitters. O." |

The evidence is the quest item `caves.slate` (`Caves.Evidence`), lying in the crystal chamber's side cave.

## What the merge must wire

CAVES is playable by bay and nothing else. After TOWER's renumbering is merged:

1. **`Cases.Campaign`**: give case 12's row `with { Level = Caves.Bay }`. `Cases.MissionOf`, `Cases.LevelOf` and the `CavesLevel` lazy are already there.
2. **`StoryBook.EvidenceItem`**: add `12 => "caves.slate"`.
3. **`StoryBook.Cases.cs`**: put the page above in slot 12 of `Written`, with `MarginIsMarsh` true.
4. **Two test lists were left alone** because they look the level up in `Cases.Campaign`: add `Caves.Bay` to `BuiltLevels` in `BadgeTests.cs` and `DossierLayoutTests.cs` once row 12 has its level. It is already in the lists of `FloatingThingsTests.cs` and `SolidThingsTests.cs`.
5. **`KICKOFF.md`, `HANDOVER.md`, `DECISIONS.md`**: not touched here; the table above has the rows.
6. **Likely conflicts**, all unions: `Bays.cs` (one line), `Music.Level.cs` `ThemeOf` (one line), `SoundDirector.cs` (two `LoadLoop` lines, one `case`), `Voices.cs` (one `AddHandlerLines`), `SimEvent.cs` (one new kind at the end), `PoseClip.cs` (two outfits and the `All` list), `LevelDef.cs` (`Tide`), `MissionDef.cs` (`Torch`), `TextureCatalog.cs` (a block of rows), `TextureGenTests.cs` (the count's cap), `GameSim.cs` (two calls and the speed line), `GamePresenter.cs` (three lines before the draw), `LevelView.cs` (the water), `DynamicLights.cs`, and `assets/levels/halcyon.json` (regenerate with `.\dev.ps1 levels`).
7. The twelve radio clips are made and are in `assets/voices`; `--make-voices` will keep them.

## Feedback

### First play, 25 Dec 2026 (on Agent)

Gavin: "Caves; generally a fine mission, quite challenging generally, and unsure how easy to avoid the signal fire lighting occuring overall. Guards seemed to be abld to spot me quite easily"

Asked how the signal lamp should be lit, he chose **"Leave the rule, ease the guards"**: any alarm still lights it (a Covert Agent objective only), and the garrison were made slower and shorter-sighted.

| Point | Sort | What was wrong | What was done (old → new) |
|---|---|---|---|
| "spot me quite easily" | Tuning | The torch is on whenever you stand under the rock, and a lit torch was seen 1.6 times further than the garrison's 28 m: 45 m, which is across any chamber and down most of a tunnel | `Caves.DarkSightMetres` 28 → 22 (in the dark 7 → 5.5 m). `Caves.TorchSeenScale` 1.6 → 1.1 (a lit torch seen at 45 → 24 m). `Caves.SlowNoticeScale` 1 → 1.5 (half as long again to notice you anywhere in view), through a new `SensesDef.NoticeTimeScale`. `Caves.SlowEdgeScale` 1 → 1.5 (and half as long again on top at the edge of their view) |
| "how easy to avoid the signal fire lighting" | Design | Unchanged, as he chose. With the guards eased, an alarm is less likely to be rung before the lamp is down | The rule stands: "Let no alarm be rung before the lamp is down", Covert Agent only |

Test: `TheDark_ShortensSight_...` now holds the four numbers against the usual guard of the same clearance, and that the lamp's rule is as it was. The torch test (a man 17 m off sees a lit torch within 8 s) still passes with the new numbers.

Not played. If a number does not fix the feel, the next thing to try is the torch itself (a switch again, or a narrower spill), not more of the same four numbers. Whether the dark is now a way past everyone on Agent is still not known (R29's note).

## Result

Open: waiting for Gavin to play it.
