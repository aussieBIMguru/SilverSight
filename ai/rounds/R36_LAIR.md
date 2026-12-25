# R36 stream A: LAIR's ride and duel

*26 Dec 2026 · Unattended · Branch `r36-lair` (from `b5ac7ad`) · Follows `R30_LAIR.md`, `R34_LAIR.md` · Status: built, ready to merge and play*

## The owner's points, and what was done

| # | Gavin | Cause found | Done |
|---|---|---|---|
| 1 | "Corvane's voice lines didn't play, and couldn't be heard when you were on the monorail" (and his lead: the monorail's noise) | **They were playing, and drowned; none was missing.** The eight clips exist (`assets/voices/say_k_*.wav`) and were asked for by the right name and voice. His words came through four openings (1.5 m of reach lost at each) against a 14 m reach, so arrived at 0.09 to 0.41 of their level: 0.041 at best, against 0.135 for the ride's loop. The ride was 3.3 times as loud as his words at best, 15 times at worst. The music was over them as well (0.068 calm, 0.149 tense) | A line of the story is always played at 0.9 or more, clear, from his side. While one (or the radio) is spoken, every loop of the place drops to 0.2 and the level's music to 0.3. Now: his words 0.090, ride 0.027; ride and calm music together 0.040, with tense music 0.059. Subtitles show (seen in a still). No clip was made or changed |
| 2 | "ideally you're forced to look at him" | | As each line begins you are turned squarely to his face (110 degrees a second), then held within 24 degrees either side and 12 up or down until it is said; free between lines; a shot ends it. The rule is the finale's own turn, made general (`GameSim.TurnPlayerTo`). The two posts in that window are gone: from the door's end of the car one stood exactly over him |
| 3 | "he just vanishes at the end" | He was two figures: one in the car, gone as it stopped, and another on a gallery | One man. 2.6 s before the stop he walks to a door at the end of his car, out onto a platform of his own beside your landing (a rail between), in by his own door, and up the south stair to the first box. The test follows him every step: never absent, never a jump, in your sight for more than 1.5 s after the stop. **His car does not pull ahead:** rooms cannot move in this engine; Gavin's other option (he goes into the area ahead of you) is what was built |
| 4 | "The larger scenery pieces didn't move" | The rim and its scree stood still; only rocks, pylons and masts slid | The whole crater is laid out once and slides as one piece at the car's speed. In two seconds the rim crosses 9 degrees of the window and the rocks in the lake 32. Nothing comes round, so nothing pops. Only the two beams stand still, and they look the same all along |
| 5 | "a bit too easy/basic, maybe he spawns minions then comes out and shoots at you then retreats in a few rounds" | | Three rounds. Each: his house guard come in while he keeps out of reach; when they are down (or after 22 s) he comes out of the servants' passage, by a way you are not watching, fights from his R34 places for a spell, and goes back. Hurt only while out; no round costs him more than a third. The third lost, he is beaten, any house guard left give up, and the choice is as it was (`DuelSpared` and how it is read are untouched) |

## The fight's numbers

House guard a round: Agent 2, 2, 2; Secret Agent 2, 2, 3; Covert Agent 2, 3, 4.
He stays out 16 s plus 14 for each second of the clearance's reaction time (about 33, 26 and 21 s); away 5 s between spells, 4 s between rounds.

The duel alone, fresh off the car, by the bot each clearance is meant for:

| Clearance | Bot | Won, of 48 | Length of a win: middle (shortest to longest) | One grade worse, of 48 |
|---|---|---|---|---|
| Agent | average | 37 | 175 s (78 to 293) | |
| Secret Agent | good | 36 | 76 s (53 to 168) | average: 0 |
| Covert Agent | near-perfect | 48 | 57 s (44 to 91) | good: 4 |

After fighting the whole level first: average on Agent beat him 4 times of the 6 he was reached (in 8 tries); good on Agent 4 of 4; good on Secret Agent 3 of 3; near-perfect on Covert 2 of 4 (it arrives with 13 to 82 health and no armour).

The test asks for the same shares as before (8, 7 and 7 in 12) but over 48 fights a row: twelve are too few to tell (on Secret Agent the first dozen gave 6 and failed, the second 11). An average player's fight on Agent is long (about three minutes): the first thing to ask Gavin about.

## Bugs found on the way, and fixed

- One heavy hit in a single step could beat him outright in round one or two. (`Guards.DuellistBeaten`)
- House guard still up when he yielded went on shooting while you made the choice, and killed the test's player. They now give up for good. (`Guards.WaveGivesUp`)

## Old tests changed, and why

| Test | Change | Owner's note |
|---|---|---|
| `TheRide_CrossesTheCrater...` | He is not gone at the end; the rock ahead is a face of its own | 3, 4 |
| `AShotOnTheRide...` | "Unhurt" is read from the duel's own health, since he is one man | 3 |
| `TheDuel_HeTakesThreeGuardsWorth...` | He is on his feet, not in reserve; hurt only once out; the head shot is 15, not 30, to fit in one round's share; the minute watched counts only from his first place of each spell; the first two rounds are lost before the last is tested. The limits themselves are unchanged | 5 |
| `Beaten()` and the two choice tests | He loses two rounds first | 5 |
| `TheGarrison...` | The house guard of the rounds are counted apart | 5 |
| Bot fights | The clock is 300 s, not 240: three fights now, not one. The duel's own rows run 48 fights, not 12, for the same share of wins | 5 |
| `LairDuelBot` | Shoots the house guard too; lets go of the trigger with a pistol (it used to fire one round and stop); low on rounds, fetches a dropped gun | 5 |

New: `LairRoundsTests` (the view held, the crater sliding, him walking in, the rounds at each clearance, the house guard giving up), `LairRideSoundTests` (every line has its clip; it is raised and heard from anywhere in the car; his real clips are louder than ride and music together).

## Engine rules added (all general, all off unless a level asks, except the speech rule)

- **On everywhere:** `SoundDirector.Speech.cs`: `PlaceSpoken`, `StoryLeastVolume`, `SpeechDuckTo`, `SpeechMusicDuckTo`, `DuckAfter`. In every level, music and place loops now drop while a story line or the radio is spoken. `SoundPlayer.SecondsOf`.
- `GameSim.TurnPlayerTo` (`GameSim.Facing.cs`); `RideDef.FacesSpeaker`, `FaceDegreesPerSecond`, `FaceFreeDegrees`, `FaceFreePitchDegrees`, `SpeakerStays`; `GameSim.RideFacing`, `RideTurnSeconds`.
- `DuelDef.EntersBy`, `EnterLeadSeconds`, `EnterSpeed`; `Guards.EnterDuellist`.
- `DuelDef.Rounds` (`DuelRoundDef`, `DuelWaveDef`) and its times and messages; `GameSim.DuelRounds.cs`; `Guards.DuelRounds.cs`; `GuardState.GaveUpForGood`.
- `PassingDef.Light`.

Every number is a first guess until played.

## Shared files touched

| File | What |
|---|---|
| `Game/Audio/SoundDirector.cs` | The spoken loop calls `PlaySpoken`; the radio line calls `SpeechBegins`; `Update` and `Hush` call theirs; the theme's two levels are multiplied by `MusicDuckFor` |
| `Game/Audio/SoundDirector.Rooms.cs`, `SoundDirector.Lair.cs` | Loop levels multiplied by `_duck` |
| `Engine/Audio/SoundPlayer.cs` | `SecondsOf` added |
| `Game/Rendering/GearView.cs` | One line: passing scenery lit by `PassingDef.Light` if given |
| `Sim/World/LevelDef.cs` | `PassingDef.Light` at the end of the record |
| `Sim/GameSim.Finale.cs` | The turn to an ally is one call to `TurnPlayerTo` (same behaviour) |
| `Sim/Actors/Guards.Allies.cs` | `EveryoneGivesUp` split so one man can give up (same behaviour) |
| `Sim/Actors/Guards.HoldUp.cs`, `Guards.Seat.cs`, `GuardState.cs` | A man who gave up for good stays so, and is not hunting |

`Voices.cs`, `SimEvent.cs`, `MissionDef.cs`, `GameSim.cs`, `LevelState.cs`, `HudState.cs`, `HudRenderer.cs` were not touched.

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

## Decisions to log

- A line of the story is never lost to distance or noise; music and the place stand back for it, in every level.
- Corvane walks in ahead of you; his car does not pull ahead.
- The duel now has helpers (this supersedes "no helpers" from 25 Dec 2026, on Gavin's own suggestion).
- When he yields, his people do too.

## Seen, and not seen

Stills looked at (in `artifacts/`, not committed):

- `b-side-north-10/12`, before: the rim is identical in both. `a-side-north-10/12`, after: rim, scree and rocks have all moved.
- `a-ride-own`, the player's own view: Corvane in the middle, unobstructed, with his subtitle.
- `a-car-0`: seen from your car, he walks off to his door. `a-arr-0`: crossing his platform beyond the rail. `a-arr-1`: gone in.
- `d-t38.4`: the dining room, a pair of the house guard coming down both sides and Corvane withdrawing. (Taken with a temporary edit that began the fight from the car, since taken out.)

Not seen in a still: him climbing the stair, him out at a place in a round, the round messages on screen, men with their hands up.
**Never seen moving, and never heard:** any of it. That his words win is measured from the files, not listened to.

## Left

- His car pulling ahead of yours (needs rooms that can move).
