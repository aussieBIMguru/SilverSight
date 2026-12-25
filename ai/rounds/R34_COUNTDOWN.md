# R34: COUNTDOWN, hostile review and fixes

*25 Dec 2026 · Mission 16 ◆ · Unattended · Branch `r34-countdown` · Status: waiting for the merge and for Gavin to play it*

## Goal

Find what is wrong with COUNTDOWN ([`R31_COUNTDOWN.md`](R31_COUNTDOWN.md)) as a stranger would, and fix it, worst first. Gavin's bars: "ensure levels end up feeling/looking like their theme and somewhat decent"; "the levels tend to feel a bit too broad/open so you can bypass a lot of them"; on Agent the clock "should never be the reason anyone loses" but should still be felt; and this is the game's ending, so it should be the hardest fight and take a good player several minutes, not one.

The settled answers stand ([`proposals/FINALE_SETTLED.md`](../proposals/FINALE_SETTLED.md), COUNTDOWN).

## The review

Done before anything was changed, on the build as R31 left it (`9d1fa41`).

**Stills** (nineteen, guards frozen, in `artifacts/`, not committed): `b01-lift`, `b02-window`, `b03-stair`, `b04-hall`, `b05-g3w`, `b06-g3down`, `b07-g3gate`, `b08-g2`, `b09-g2s`, `b10-g1`, `b11-pump`, `b12-g1clamp`, `b13-pit`, `b14-pitup`, `b15-booth`, `b16-trench`, `b17-trench3`, `b18-jettyback`, `b19-pitstair`.

What they show. The silo itself reads: from the lift you see the launch desks and the red nose through the glass; from a gantry the grated deck, the yellow rail, the white missile with its black roll marks, the striped lips of the decks above; from the pit the launch table and the missile going up out of sight. A stranger would say "a missile silo". The computer hall (tape drives) and the fuel tanks read. What does not: looking down the shaft from a rail there is only wall and striped lips, no other deck and nobody on one (`b06`); the stairs are bare concrete wells (`b03`); the pump room is one engine block and a crate on a grating (`b11`); the flame trench is a brown corridor with one block in it (`b16`); from the jetty the volcano is one flat dark wall (`b18`); Varrick is a small still figure at a desk (`b15`). Nothing is black and nothing is burnt white.

**A bot against the live garrison** (new: `CountdownBot`, `CountdownFightTests`; the level had never been fought). Three goes each by the average and the good bot at each clearance, as R31 left it:

| Clearance | Average bot | Good bot |
|---|---|---|
| Agent | Dead on gantry three all three times, 61 to 68 s in, five or six killed | Finished twice in **163 and 166 s** with all 32 dead; died once in the pit. The count was stopped 76 to 90 s in with **510 to 524 s left**; the least it ever showed was 3:32 |
| Secret | Dead in the control room or on gantry three, 9 to 50 s | Dead on gantry three or two, 46 to 66 s |
| Covert | Dead in the lift's doorway in 3 to 6 s | Dead by gantry two, 43 to 66 s |

**Bypass**, tried: no gantry can be skipped (R31's tests hold), and the rail cannot be hopped. But all four junction boxes are in plain sight from the pit's doorway, so the pit is four shots from the door, a wait on the stair and a dash to the trench; and Varrick can be shot.

## The fault list, worst first

1. **It is over in under three minutes, and the fight is the wrong shape.** A regular player's bot is on the boat in 165 s. The game's last level is its shortest. The fight is hardest in its first half minute (seven men converge on the first gantry, with no armour to find before the second) and easiest at the end: the pit, which should be the hardest fight in the game, is six men and four boxes.
2. **The clock is not felt at all.** On Agent it never shows less than three and a half minutes, and it is stopped with over eight minutes on it. It is told only at 60, 30 and 10 seconds, which nobody will reach. It cannot be why anyone loses, and it cannot be noticed either.
3. **The pit can be skipped.** All four boxes can be shot from the doorway you come in by. Nothing arrives as they break: "break them under fire" is break them at leisure.
4. **Varrick can be shot**, which ends his scene before it starts: no telephone, no line going dead, which is the whole of the story's last beat. And he never moves: he is at the same angle talking, telephoning and (not) falling; he and his floor are gone between two frames.
5. **The missile does not go.** Out of time, it is deleted with a bang. The one thing the whole game has been heading off is not shown.
6. **Nothing happens in the flame trench.** "As the roof comes in" is a plain run past two men. On Covert the ninety seconds are a count over a corridor.
7. **Nothing is spoken.** Thirty-odd lines of radio and of Varrick, who "is never quiet", are subtitles in silence; and he would speak in a guard's voice if he spoke.
8. **You cannot see the silo's other decks.** Down the shaft is blank wall. (The men on them cannot be shown: the engine has no opening through a floor.)
9. **The dull places**: the trench, the pump room, the stairs, the jetty's view back. The Meridian's symbol is nowhere.
10. **No way of telling how the count stands without looking up**: it is the HUD's number and a picture on a wall that never changes. Small.
11. **Outfits**: the garrison wear CAVES' grey. Settled as Varrick's own people in grey boiler suits and hard hats with a house guard; LAIR is making those in another branch. For the merge, not for here.

## What was done

Before stills are the `b..` set above; after stills are `a..` (taken as the work went) and `r34-cd-1` to `-7` (the last build). All in `artifacts/`, not committed.

| # | Fault | What was done | Before, after |
|---|---|---|---|
| 1 | Over in under three minutes; hardest at the start, easiest at the end | **The men of each stage keep their posts** (they ran for you as one once the first pair was out, so the pit was empty by the time anyone reached it: `MissionDef.PartiesPressFrom`). **Each gantry's gate is a blast door on a motor**: 14 s from its terminal to being able to get under it, with the count running. In that time two come: by the lift behind you on gantry three, and up the next stair on all three. **The pit is fourteen men, not six**: its six, the pair from the stair, and a pair out of one of two new ready rooms for each of the first three junction boxes to go. Four on the way out, not two. Forty-one in all (was 32); pump room three to two. Blast shields to stand behind where you come onto each gantry and at your back at each terminal. Vests where you are bound to go (gantry three's terminal, the foot of the east stair, the head of the pit's, a ready room); three rifles left about, since 150 rounds is not enough for forty | `b05`, `b13` → `a02`, `a05`, `a06`, `a12`, `r34-cd-2`, `-4` |
| 2 | The clock is not felt | Agent 3:00 and +3:00 (was 4:00); Secret 2:45 and +2:30 (was 3:00); Covert 2:15 and +2:00 (was 2:30). A warning at two minutes as well as at 60, 30 and 10 seconds. Set from the bot: see "The count" below | numbers |
| 3 | The pit can be skipped | Each junction box is in a blast alcove, two striped fins out from the wall, so it is shot or cut from in front of it. None can be seen from anywhere by the pit's door; nowhere in the pit sees all four (three, at most). The east box moved north of the trench's door. Each of the first three brings a pair | `b13` → `a06` |
| 4 | Varrick can be shot, and never moves | The vestibule is against the booth's east side with the same glass between: when the shutter goes up you can walk in, take the slip, and watch him; nothing reaches him. He leans on his desk at the microphone and now and then makes a point (`at_microphone`); on the telephone he hunches over the receiver and begs with his free hand (`telephone`); at "They never hang up" the receiver comes down (`telephone_dead`). When the floor goes, it, the desk, the telephone and he drop for 1.1 s and then are gone | `b15` → `a07`, `a08`, `c2`, `c4`, `c5`, `r34-cd-5` |
| 5 | The missile does not go | Out of time, every piece of it climbs, faster and faster, for six seconds (43 m), and is gone when its tail is out of the top. Once it is half a metre up, it is no longer in a bullet's way where it stood | `a13` |
| 6 | Nothing happens in the trench | Six pieces of the roof come down as you run it, each a few metres ahead of you on alternate sides, so the run weaves; the first lands behind you. Under one, you lose a third of a life (on Agent, a fifth). Concrete ribs every six metres and embers at the foot of the walls make it a duct | `b16` → `a09`, `r34-cd-6` |
| 7 | Nothing is spoken | 38 clips made with Piper: the twelve radio lines, Ellery's code in her own radio voice, and all 25 of Varrick's in a voice of his own (the second guard's speaker, lower), treated as a loudspeaker. No existing clip was changed | heard by nobody |
| 8 | The silo's other decks cannot be seen | Where another gantry is, the shaft's wall is open and the gantry is there: its grating, rail, back wall and roof. Looking down from gantry three you see gantry two's deck and rail. Nobody is on it | `b06` → `a03` |
| 9 | Dull places; no symbol | The telephone is red, half a metre wide, and its dial is a circle cut by a single line. The pump room has a board of gauges and hand wheels, a header tank and pipe runs. Each stair has its deck's number stencilled where it comes down (3, 2, 1, and an arrow for the pit). The hat is half as big again | `b11`, `b03` → `a11`, `a14`, `r34-cd-7` |
| 10 | The count on the walls never changes | Left: see below | |
| 11 | Outfits | Left for the merge: see below | |

### The count

A regular player's bot, three goes at each clearance, on the last build:

| | Before (R31) | After |
|---|---|---|
| Agent, good bot | Finished 2 of 3 in 163 and 166 s; count never under 3:32 | Finished 3 of 3 in **213, 220 and 265 s**, 39 to 41 killed, health to spare. Guidance down at 26 s, fuel at 65 to 68 s, count stopped at 101 to 109 s with about 435 s on it; the least it showed was 2:34 |
| Agent, average bot | Dead on gantry three, every time | Shuts guidance down 2 times in 3; dead on gantry two after nine kills; once dead in the control room in 28 s |
| Secret, good bot | Dead by gantry two, every time | Finished 2 of 3 in 237 and 257 s; the third died in the trench with 39 killed. Least shown 1:46 |
| Covert, either | Dead by gantry two | The same: no bot gets past gantry two with 100 health, no armour and no vests |

A bot never looks about, reads or hesitates; a person is perhaps twice as slow, so a good player's COUNTDOWN is about seven or eight minutes. The rule the Agent numbers were set by, and a test holds: **somebody four times as slow as that bot to every terminal still stops the count** (as it stands, five times: nine minutes of fighting before the clamps). Most people will hear "LAUNCH: 120 SECONDS" on the first leg, and a slow one will hear sixty. A good player banks time and will not see it low again: the count adds, as settled, so it cannot both forgive the slowest and press the fastest. If it should press harder on Agent, the number to move is the +3:00.

## What was left, and why

- **Nobody is seen on another gantry.** The decks are; the men cannot be, without an opening through a floor. Engine work, not a level's.
- **The count on the walls is a picture** reading 03:59. A wall that counts needs a texture drawn each frame. The HUD's count, the four warnings and Varrick are what tell you.
- **Outfits.** The garrison still wear CAVES' grey. Settled is Varrick's own people in grey boiler suits and hard hats, with a house guard; LAIR is making those. At the merge: `Man(...)` in `Countdown.People.cs` names `garrison` and `garrison_officer` in one place; give the gantries and pump room the boiler suits and the pit, the ready rooms and the lift's pair the house guard. `CountdownTests` asserts the outfit's name starts with `garrison`: change it with them.
- **The average bot does not get past gantry two on Agent**, and nothing wins on Covert. The bot stands in the open and never uses a shield; a person will. It is the last level and is meant to be the hardest, but whether Agent is now too hard is for Gavin's hands. If it is: the lift's pair is the first thing to take out (`PartyLift`), then the gate's 14 s.
- **Three waits of 14 s at a gate.** Each has two men arriving in it, but it is still standing at a door. A judgement call; `Countdown.GateSeconds`.
- **The missile goes without fire or smoke**, and hurts nobody. It climbs, with the game's loudest bang.
- **The roof falls as whole blocks**, with no dust, and does nothing to a guard it lands on.
- **Neither clock kills** (R31's decision, kept: the reason has to stay on screen).
- **A grenade over a rail still lies in the air**; **the level check's warnings** (props against fenced openings) are now more, with the shields and fins; no errors.
- **Nothing was seen moving and nothing was heard.** See "Seen".

## Seen, and not seen

Looked at, in stills: the nineteen before; `a02` to `a16`; `c1` to `c5` (the three new clips, held on guards in the control room, since the scene itself cannot be reached by a launch argument); and the last seven, `r34-cd-1` to `-7`.

Not seen: anything moving. The missile was caught 2.6 s into its climb in one still (`a13`); the floor going, Varrick falling, a piece of roof on its way down, a gate rising and the pairs arriving are tested as numbers and have not been watched. The telephone clips were seen on a guard, not on Varrick in his booth. The shut version of Corvane's door, the jetty's men, and the east ready room were not looked at. No clip was listened to: they were made and measured (length, level), not heard. The theme has still not been listened to.

## Decisions to log

| Area | Question | Decision | Why |
|---|---|---|---|
| COUNTDOWN | The count's numbers | Agent 3:00 +3:00; Secret 2:45 +2:30; Covert 2:15 +2:00 | From a bot against the live garrison: on Agent, four times slower than a regular player still stops it |
| COUNTDOWN | How is the level made longer? | Gates on motors (14 s), a pair in each wait, and the pit's ready rooms; not more ground | The owner asked for the hardest fight, and the silo is the size it is |
| COUNTDOWN | Do the stages' men come for you? | No: they keep their posts; only the pairs come | They emptied every stage below the one you were on, and made the first gantry the hardest fight in the level |
| COUNTDOWN | Can the junction boxes still be shot? | Yes, from in front: each is in an alcove | "Break them under fire" is settled; from the door it was neither |
| COUNTDOWN | Can Varrick be shot? | No: glass between the vestibule and the booth | Shooting him skipped the telephone, which is the story's last beat. "Beat Varrick" is done when the floor takes him |
| COUNTDOWN | Whose voice is Varrick's? | His own (`v`): the second speaker, lower, treated as a loudspeaker | He is never heard except through one |
| COUNTDOWN | Ellery's line on Marsh's radio | Played from the clip in her radio voice when there is none in the mission's | One line; no new field on the clock |
| Engine | How is a thing seen to rise or fall? | `LevelState.PropLift`: the drawing moves; half a metre from its place a prop is no longer met there | One rule for a missile, a floor and a roof |

## Text written or changed by Claude, for Gavin to check

No spoken line, briefing or note was changed. On screen:

- Changed: "THE GATE TO THE EAST STAIR IS GOING UP", "THE GATE TO THE WEST STAIR IS GOING UP", "THE GATE TO THE PIT IS GOING UP" (each was "... IS OPEN").
- New: "THE LIFT HAS BROUGHT TWO MORE: BEHIND YOU"; "ONE BOX DOWN: TWO MORE, FROM THE WEST READY ROOM"; "TWO BOXES DOWN: TWO MORE, FROM BESIDE THE BOOTH"; "THREE BOXES DOWN: THE LAST OF THEM, FROM THE WEST"; "THE ROOF IS COMING IN"; "LAUNCH: 120 SECONDS".
- While gantry one's gate rises the top of the screen reads "SHUTTER 0:14", the engine's own word for a door on a motor.

R31's "what was built" is out of date where it says: thirty-two men; the gates open at once; the vestibule leads into the booth and Varrick can be shot there; the count's numbers.

## Engine rules added

Each small and general, with a test.

- **`LevelState.PropLift` / `PropAway`** and `GameSim.SetPieces.cs`: a prop drawn above or below where it stands, moved at a steady pull, then gone or at rest. More than half a metre away, bodies and bullets no longer meet it (`BodyCollider`, `LevelQueries`: one condition each). `GearView` draws turned props and crates where they now are (one line).
- **`FallDef`, `MissionDef.Falls`**: something that is not there until the player first stands in a box, then drops and is solid; hurts whoever is under it. `SimEventKind.RockFell`, played as the explosion, lower, where it landed.
- **`ClockDef.RiseSeconds`, `RisePull`**: what a clock takes away when it runs out is seen to climb first.
- **`CollapseDef.DropSeconds`** and **`CollapseLine.Clip`**; **`TannoyDef.Clip`**: a floor seen to drop with whoever is on it; a speaker who takes up a clip as he says a line.
- **`StoryClips`** (`at_microphone`, `telephone`, `telephone_dead`), found by `Poses.Find` after everything else.
- **`PartyDef.AfterCount`**, `Mission.DevicesDealtWith`: a party that sets out when so many of an objective's devices are dealt with.
- **`MissionDef.PartiesPressFrom`**: the lowest wave a party's pressing-on takes for its own, for a level that also holds posts in waves of 3 and up.
- **`Voices.VarrickVoice`**, and a radio line with no clip in the mission's voice is played from the Chief's radio voice if there is one.

## Shared files touched

Appended to or one line changed; nothing reordered.

| File | What |
|---|---|
| `Sim/World/LevelState.cs` | `PropLift`, `PropAway`; a mission's falls start gone |
| `Sim/World/BodyCollider.cs`, `LevelQueries.cs` | One condition each: a prop that is away is not met |
| `Sim/World/MissionDef.cs` | `Falls`, `PartiesPressFrom` at the end of `MissionDef` |
| `Sim/World/AlliesDef.cs` | `PartyDef.AfterCount` |
| `Sim/GameSim.cs` | One call, `StepSetPieces()`, after `StepCollapse()` |
| `Sim/GameSim.Parties.cs` | Two lines: `AfterCount`, `PartiesPressFrom` |
| `Sim/Core/SimEvent.cs` | `RockFell` at the end of the enum |
| `Sim/Bodies/PoseClip.cs` | The last line of `Poses.Find` |
| `Game/Rendering/GearView.cs` | One line in the loose props' loop |
| `Game/Audio/SoundDirector.cs` | One `case` at the end of the event switch; the radio line's clip (three lines) |
| `Game/Audio/Voices.cs` | `VarrickVoice`, its row in `CastOf`, one line in `OfFigure` and in `IsRadio`, three lines at the end of `AllLines`, `AddLoudspeaker` |
| `tools/SilverSight.TextureGen/TextureCatalog.cs` | Eight rows at the end |
| `assets/levels/*.json` | Regenerated |
| `assets/voices` | 38 clips added, none changed |
| `assets/textures/generated` | Eight new |

R31's own engine files changed: `ClockDef.cs`, `TannoyDef.cs`, `GameSim.LaunchClock.cs`, `GameSim.Tannoy.cs`. New: `FallDef.cs`, `GameSim.SetPieces.cs`, `Mission.Progress.cs`, `StoryClips.cs`, `SiloExtraPainters.cs`, `CountdownBot.cs`, `CountdownFightTests.cs`.

**For the merge**, besides R31's list: `Voices.cs` (LAIR will likely add voices in the same four places: keep both); the outfits, above; `TextureGenTests`' cap if it has one (there are about 300 textures here); regenerate `assets/levels`. R31's item 4 (voices) is done here.

## Tests

`CountdownFightTests` (new, six): the good bot finishes on Agent every time in over three minutes and four times slower still stops the count; it can finish on Secret, and the average bot gets off the first gantry; the stages' men keep their posts; no junction box can be shot from the pit's door and each brings two more; the roof comes in a piece at a time and hurts whoever is under it. `CountdownTests` (two new): every line has a clip, Varrick's in his own voice and Ellery's in hers; his three clips and the telephone. `CountdownRuleTests` and `CountdownPlayTests` changed for: the missile's climb, the floor's drop and his clips, the glass from the vestibule, the gates on motors and the lift's pair, the new numbers, the new routes round the fins and the roof. `CountdownBot` is the fighting bot for this level.

## Progress log

- Read the round file, the settled answers, R29's reviews and the 25 Dec feedback. Nineteen stills; a fighting bot written and run at each clearance; the bypasses tried. Fault list written.
- Engine rules; the level changed; tests brought up to it. The bot showed the garrison all coming at once: `PartiesPressFrom`. The count set from the bot.
- Textures, stills, the clips looked at on guards. Voices made; one of Varrick's ran past eight seconds, so he speaks a little quicker than first cast.
- All tests pass; committed (`14b81dc`). Round file finished; final stills; check.

## Result

Open: waiting for the merge, and for Gavin to play it.
