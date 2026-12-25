# R36 stream A: LAIR's ride and duel

*25 Dec 2026 · Unattended · Branch `r36-lair` · Follows `R30_LAIR.md`, `R34_LAIR.md` · Status: building (see "Where it stands")*

## Where it stands (keep current: a different session may have to finish from this)

Done and committed: points 1 and 2 in the sim and the sound director; the sim's rules for point 5 (rounds) and point 3 (he walks in). The level now uses all of it (crater scenery that slides, his platform, one Corvane, helpers, rounds).

Still to do, in order:

1. Make the old LAIR tests fit the new flow (`LairRuleTests`: the ride test, the shot test, the duel test, `Beaten()`; `LairPlayTests`; `LairFightTests`) and add the new ones (`LairRoundsTests.cs`: he walks in and is never gone; the view is held; the scenery moves; the rounds).
2. A duel bot that fights the helpers as well as him (`LairDuelBot` only aims at Corvane), then set the numbers (`DuelDef`, the helpers' counts in `Lair.People.cs`) so average wins on Agent, good on Secret, near-perfect on Covert. Write the numbers here.
3. `.\dev.ps1 levels`, after stills (the before stills are in `artifacts/b-*.png`, not committed), `.\dev.ps1 check`, final commit.

## The owner's points, and what was done

| # | Gavin | Cause found | Done |
|---|---|---|---|
| 1 | "Corvane's voice lines didn't play, and couldn't be heard when you were on the monorail" (and his lead: the monorail's noise) | The eight clips exist (`assets/voices/say_k_*.wav`) and were asked for by the right name and voice. They were drowned, as he thought, and quiet to begin with: his words came from his car to yours through four openings (1.5 m lost at each) against a 14 m reach, so arrived at 0.09 to 0.41 of a clip made at 0.1 RMS, while the ride's loop played at 0.135: 3.3 times as loud as his words at best, 15 times at worst | General rules in the sound director (`SoundDirector.Speech.cs`): a line of the story (`SpokenLine.Story`) is always played at `StoryLeastVolume` (0.9) or more, clear, from his side; while a story line or a radio line is spoken every loop of the place (ride, works car, lava, hum, wind, sea) is ducked to `SpeechDuckTo` (0.2). The ride is now 0.30 of his words while he speaks. Subtitles were already shown for story lines whatever the routing (`HudState.ShowStory`). No clip was made or changed |
| 2 | "ideally you're forced to look at him" | | `RideDef.FacesSpeaker`: while a line is being said the view is turned to his face at 110 degrees a second and held within 24 degrees either side and 12 up or down; a shot ends it. One rule with the finale's (`GameSim.TurnPlayerTo`, which is `PlayerBody.TurnTowards` with a free angle; `GameSim.Finale.cs` now calls it) |
| 3 | "he just vanishes at the end" | He was two figures: one in the car, made absent as it stopped, and a guard made present on a gallery | One man. He rides at his glass; 4.5 s before the car stops he walks out of a door at the far end of his car onto a platform of his own beside the landing (a rail between), in by his own door at the corner of the dining room, across in front of the main door, and up the north stair to the first box. He is never absent from the moment he is first seen until he withdraws in the fight. **His car does not pull ahead**: rooms cannot move in this engine, and a moving car would be an engine rule of its own; Gavin's other option (he goes into the area ahead of you) is what was built |
| 4 | "The larger scenery pieces didn't move" | The rim and its scree were fixed scenery; only the rocks, pylons and masts slid, and the one rock face came round with a pop | Nothing comes round now. The whole crater is laid out once (26 rim masses and 26 of scree a side, end masses behind both rock faces, a rock face at each end) and slides as one piece at the car's speed, so far things cross the window slowly and near ones fast. `PassingDef.Light` (new, general) lights it red from the lake |
| 5 | "a bit too easy/basic, maybe he spawns minions then comes out and shoots at you then retreats in a few rounds" | | Three rounds (`DuelDef.Rounds`). Each: helpers in by the doors while he is out of reach (gone, behind the baize); when they are down (or after 22 s) he comes out to his R34 places and fights as before for a spell, then withdraws; hurt only while out; no round costs him more than a third; the third lost, he is beaten and the choice is as it was (`DuelSpared` untouched) |

## Engine rules added (all general, all off unless a level asks)

- `SoundDirector.PlaceSpoken`, `StoryLeastVolume`, `SpeechDuckTo`, `SpeechDuck`; `SoundPlayer.SecondsOf`.
- `GameSim.TurnPlayerTo` (`GameSim.Facing.cs`); `RideDef.FacesSpeaker`, `FaceDegreesPerSecond`, `FaceFreeDegrees`, `FaceFreePitchDegrees`, `SpeakerStays`; `GameSim.RideFacing`.
- `DuelDef.EntersBy`, `EnterLeadSeconds`, `EnterSpeed`; `Guards.EnterDuellist`.
- `DuelDef.Rounds` (`DuelRoundDef`, `DuelWaveDef`), `OutAfterSeconds`, `OutBeatSeconds`, `OutSeconds`, `OutPerReaction`, `AwaySeconds`, `BetweenRoundsSeconds`, `OutMessage`, `AwayMessage`, `RoundLostMessage`; `GameSim.DuelRound`, `DuelStage`, `DuelSpells`, `DuelHelpersUp` (`GameSim.DuelRounds.cs`); `Guards.SetDuelRound`, `WithdrawDuellist`, `ComeOutDuellist`, `DuellistAway`, `PressOnWave` (`Guards.DuelRounds.cs`).
- `PassingDef.Light`.

Every number is a first guess until played.

## Shared files touched

| File | What |
|---|---|
| `src/SilverSight.Game/Audio/SoundDirector.cs` | The spoken loop calls `PlaySpoken`; the radio line calls `SpeechBegins`; `Update` calls `UpdateSpeech`; `Hush` calls `HushSpeech` (five lines) |
| `src/SilverSight.Game/Audio/SoundDirector.Rooms.cs`, `SoundDirector.Lair.cs` | Loop levels multiplied by `_duck` |
| `src/SilverSight.Engine/Audio/SoundPlayer.cs` | `SecondsOf` added |
| `src/SilverSight.Sim/GameSim.Finale.cs` | The turn to an ally is one call to `TurnPlayerTo` (same behaviour) |
| `src/SilverSight.Sim/World/LevelDef.cs` | `PassingDef.Light` added at the end of the record |
| `src/SilverSight.Game/Rendering/GearView.cs` | One line: passing scenery lit by `PassingDef.Light` if given |

`Voices.cs`, `SimEvent.cs`, `MissionDef.cs`, `GameSim.cs`, `HudState.cs` were not touched.

## Text written by Claude, for Gavin to check

On screen only; no spoken line was written or changed.

- "ROUND 1 OF 3: HIS HOUSE GUARD, BY THE SERVANTS' DOORS"
- "ROUND 2 OF 3: MORE OF THEM, OFF HIS CAR BEHIND YOU"
- "LAST ROUND: THE HOUSE GUARD, FROM BOTH ENDS"
- "CORVANE IS OUT: HE CAN BE HURT NOW"
- "CORVANE HAS GONE BACK BEHIND THE BAIZE DOOR"
- "THAT ROUND IS YOURS: CORVANE HAS GONE BACK"

## Hint lines

LAIR has no on-screen hint lines (`RadioCueDef.Seen`) in this branch: its six cues are all radio lines, at the first ledge, the first slab, the blue door, the pump hall, the quarters' lobby and the ride's platform. None of those rooms was changed.
