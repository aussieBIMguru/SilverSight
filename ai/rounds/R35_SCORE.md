# R35, stream B: the score

*25 Dec 2026 · Branch `r35-score` · Unattended · Part of [R35](R35_ARMOURY.md)*

**Nobody has heard any of this.** I cannot hear. Everything below was written as notes and checked by measurement: loudness, drums per beat, how the mix is shared between the instruments and between low and high, loop lengths and seams. Measurement can say a theme is loud, has a beat and is not the same notes as another. It cannot say a riff is good. That is Gavin's to judge, and there is a short list of what to listen for at the end.

## What Gavin said

The music is "not good for most levels"; it "becomes very quiet in later levels". "It's OK until embassy, then goes downhill after that. Play off different riffs if you need, but we want more like the energy of Platform for all but stealthy missions, high action/octane, driving beat and riffs, elec/heavy guitar especially for more actiony tracks." Earlier: the tracks were sounding too alike.

## What was wrong, measured

Before any change, every loop as it was (RMS of the 16-bit samples; "beats with a drum" counts kick, snare or tom strokes, not cymbals or clicks):

| Theme | Beats a minute | RMS | dB | Peak | Beats with a drum |
|---|---|---|---|---|---|
| **platform calm** | 160 | **5090** | -16.2 | 22199 | 80/128 |
| **platform tense** | 160 | **8672** | -11.5 | 27346 | 128/128 |
| train calm | 140 | 3644 | -19.1 | 17444 | 128/128 |
| train tense | 140 | 6046 | -14.7 | 24199 | 128/128 |
| barracks calm | 96 | 3377 | -19.7 | 16497 | 16/64 |
| barracks tense | 96 | 5154 | -16.1 | 22096 | 64/64 |
| vienna calm | 92 | 2288 | -23.1 | 15824 | 16/64 |
| vienna tense | 92 | 3885 | -18.5 | 21326 | 48/64 |
| safehouse calm | 156 | 4514 | -17.2 | 22203 | 128/128 |
| safehouse tense | 156 | 7409 | -12.9 | 25829 | 128/128 |
| embassy calm | 174 | 3334 | -19.9 | 18357 | 64/192 |
| embassy tense | 174 | 6550 | -14.0 | 25528 | 192/192 |
| archive calm | 132 | 1723 | -25.6 | 12279 | 0/64 |
| archive tense | 132 | 2528 | -22.3 | 13910 | 0/64 |
| shipyard calm | 198 (quavers) | 2993 | -20.8 | 10594 | 0/192 |
| shipyard tense | 198 (quavers) | 4131 | -18.0 | 16317 | 0/192 |
| jungle calm | 252 (quavers) | 1279 | -28.2 | 8308 | 0/72 |
| jungle tense | 252 (quavers) | 2919 | -21.0 | 15125 | 24/72 |
| prison calm | 152 | 2949 | -20.9 | 13351 | 32/80 |
| prison tense | 152 | 4886 | -16.5 | 19468 | 80/80 |
| workshop calm | 252 (quavers) | 4801 | -16.7 | 20938 | 0/112 |
| workshop tense | 252 (quavers) | 5386 | -15.7 | 23237 | 64/112 |
| summit calm | 84 | 2875 | -21.1 | 13545 | 0/60 |
| summit tense | 84 | 3958 | -18.4 | 18575 | 0/60 |
| tower calm | 112 | 1513 | -26.7 | 9418 | 0/80 |
| tower tense | 112 | 2658 | -21.8 | 13950 | 0/80 |
| freighter calm | 210 (quavers) | 2813 | -21.3 | 13234 | 0/112 |
| freighter tense | 210 (quavers) | 3455 | -19.5 | 19611 | 64/112 |
| caves calm | 76 | 1128 | -29.3 | 10049 | 12/60 |
| caves tense | 76 | 2714 | -21.6 | 17694 | 24/60 |
| lair calm | 104 | 1805 | -25.2 | 11272 | 12/84 |
| lair tense | 104 | 2948 | -20.9 | 16553 | 24/84 |
| countdown calm | 132 | 2549 | -22.2 | 10531 | 0/112 |
| countdown tense | 132 | 3105 | -20.5 | 19049 | 64/112 |

His ear was right. From ARCHIVE on, the alarm loops were 4 to 11 dB under PLATFORM's and the calm ones up to 13 dB under; seven of the later themes had no drum at all while calm and four had none even hunted. The themes had been told apart by taking instruments out. VIENNA and BARRACKS, before EMBASSY, were quiet too.

## What was done

1. **A band, shared** (`Music.Band.cs`): a kit (kick, snare, closed and open cymbal, toms, rim, crash), a driven bass, a rhythm guitar (power chords, palm-muted chugs, single notes) and a lead guitar (picked, held, bent up into long notes, a vibrato that comes in once the note is held), each on its own track, plus colours (brass, organ, squeezebox, whistle, chimes, struck metal, a clock's tick). Everything is written into loops that wrap, so a note cut by the end of a loop carries on at its start.
2. **Every loop mastered to a named level** (`Music.Master`): PLATFORM's own, measured. `ScoreCalmLevel` 5100, `ScoreTenseLevel` 8700, `ScoreStealthLevel` 3700 (TRAIN's calm as it was, which he found fine), and `ScoreFinaleBoost` 1.1 for the last two. No theme can come out quiet again whatever is written in it.
3. **Twelve themes written again**, EMBASSY to COUNTDOWN, each with its own riff, key, pace, metre and lead. Each file says at its top what those are and how it differs from the themes either side.
4. **The four other early themes** brought to the same levels. BARRACKS and VIENNA given a backbeat while calm, and VIENNA a chugging guitar once seen. PLATFORM is the yardstick and is sample for sample as it was.
5. **The score as a list** (`Music.Score`, `Music.Score.cs`), which the tests and the sound director both go through, so a theme cannot be left out of either.

### After

| Theme | Beats a minute | Seconds | RMS | dB | Peak | Beats with a drum | Kit | Bass | Guitar | Lead | Under 150 Hz | To 600 | To 2500 | Over |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| platform calm | 160 | 48.0 | 5090 | -16.2 | 22199 | 80/128 | | | | | 0.51 | 0.35 | 0.12 | 0.03 |
| platform tense | 160 | 48.0 | 8672 | -11.5 | 27346 | 128/128 | | | | | 0.34 | 0.33 | 0.25 | 0.07 |
| train calm *(stealth)* | 140 | 54.9 | 3700 | -18.9 | 17654 | 128/128 | | | | | 0.43 | 0.43 | 0.12 | 0.02 |
| train tense | 140 | 54.9 | 8702 | -11.5 | 28084 | 128/128 | | | | | 0.28 | 0.35 | 0.28 | 0.09 |
| barracks calm | 96 | 40.0 | 5100 | -16.2 | 21789 | 64/64 | | | | | 0.48 | 0.41 | 0.10 | 0.01 |
| barracks tense | 96 | 40.0 | 8700 | -11.5 | 28127 | 64/64 | | | | | 0.36 | 0.44 | 0.16 | 0.03 |
| vienna calm | 92 | 41.7 | 5100 | -16.2 | 25857 | 48/64 | | | | | 0.37 | 0.42 | 0.17 | 0.03 |
| vienna tense | 92 | 41.7 | 8700 | -11.5 | 29220 | 64/64 | | | | | 0.37 | 0.32 | 0.23 | 0.07 |
| safehouse calm | 156 | 49.2 | 5101 | -16.2 | 23847 | 128/128 | | | | | 0.39 | 0.46 | 0.13 | 0.02 |
| safehouse tense | 156 | 49.2 | 8700 | -11.5 | 27478 | 128/128 | | | | | 0.32 | 0.33 | 0.27 | 0.08 |
| embassy calm *(stealth)* | 174 | 66.2 | 3700 | -18.9 | 19359 | 192/192 | 0.37 | 0.66 | 0.24 | 0.00 | 0.30 | 0.37 | 0.28 | 0.05 |
| embassy tense | 174 | 66.2 | 8699 | -11.5 | 27129 | 192/192 | 0.56 | 0.47 | 0.51 | 0.42 | 0.24 | 0.33 | 0.32 | 0.10 |
| archive calm *(stealth)* | 132 | 43.6 | 3700 | -18.9 | 15473 | 96/96 | 0.33 | 0.84 | 0.00 | 0.00 | 0.30 | 0.38 | 0.25 | 0.07 |
| archive tense | 132 | 43.6 | 8700 | -11.5 | 28034 | 96/96 | 0.52 | 0.58 | 0.51 | 0.26 | 0.24 | 0.36 | 0.31 | 0.09 |
| shipyard calm | 176 | 43.6 | 5099 | -16.2 | 21409 | 128/128 | 0.56 | 0.70 | 0.27 | 0.00 | 0.35 | 0.40 | 0.20 | 0.05 |
| shipyard tense | 176 | 43.6 | 8698 | -11.5 | 26297 | 128/128 | 0.62 | 0.55 | 0.45 | 0.30 | 0.33 | 0.36 | 0.24 | 0.08 |
| jungle calm | 138 | 41.7 | 5100 | -16.2 | 19876 | 96/96 | 0.50 | 0.59 | 0.23 | 0.00 | 0.32 | 0.35 | 0.27 | 0.06 |
| jungle tense | 138 | 41.7 | 8699 | -11.5 | 27649 | 96/96 | 0.57 | 0.51 | 0.45 | 0.32 | 0.30 | 0.35 | 0.26 | 0.09 |
| prison calm *(stealth)* | 152 | 31.6 | 3700 | -18.9 | 19636 | 49/80 | 0.56 | 0.79 | 0.17 | 0.00 | 0.37 | 0.44 | 0.17 | 0.03 |
| prison tense | 152 | 31.6 | 8700 | -11.5 | 26425 | 80/80 | 0.54 | 0.56 | 0.55 | 0.28 | 0.27 | 0.34 | 0.29 | 0.10 |
| workshop calm | 126 | 26.7 | 5100 | -16.2 | 23186 | 56/56 | 0.45 | 0.67 | 0.46 | 0.00 | 0.31 | 0.34 | 0.26 | 0.08 |
| workshop tense | 126 | 26.7 | 8696 | -11.5 | 27557 | 56/56 | 0.57 | 0.56 | 0.51 | 0.33 | 0.30 | 0.32 | 0.27 | 0.11 |
| summit calm | 140 | 42.9 | 5100 | -16.2 | 21881 | 100/100 | 0.51 | 0.63 | 0.35 | 0.00 | 0.35 | 0.37 | 0.23 | 0.05 |
| summit tense | 140 | 42.9 | 8702 | -11.5 | 27469 | 100/100 | 0.59 | 0.51 | 0.48 | 0.28 | 0.34 | 0.35 | 0.23 | 0.08 |
| tower calm *(stealth)* | 112 | 42.9 | 3700 | -18.9 | 17786 | 48/80 | 0.29 | 0.92 | 0.00 | 0.00 | 0.31 | 0.46 | 0.20 | 0.03 |
| tower tense | 112 | 42.9 | 8698 | -11.5 | 27199 | 80/80 | 0.47 | 0.58 | 0.50 | 0.42 | 0.23 | 0.34 | 0.33 | 0.09 |
| freighter calm | 100 | 38.4 | 5103 | -16.2 | 23997 | 64/64 | 0.46 | 0.71 | 0.39 | 0.00 | 0.32 | 0.34 | 0.26 | 0.09 |
| freighter tense | 100 | 38.4 | 8703 | -11.5 | 28344 | 64/64 | 0.51 | 0.54 | 0.58 | 0.35 | 0.25 | 0.31 | 0.33 | 0.11 |
| caves calm *(stealth)* | 92 | 31.3 | 3699 | -18.9 | 14552 | 36/48 | 0.50 | 0.74 | 0.00 | 0.00 | 0.44 | 0.34 | 0.18 | 0.04 |
| caves tense | 92 | 31.3 | 8701 | -11.5 | 26561 | 48/48 | 0.53 | 0.54 | 0.52 | 0.32 | 0.31 | 0.32 | 0.28 | 0.08 |
| lair calm *(biggest)* | 104 | 48.5 | 5609 | -15.3 | 24176 | 48/84 | 0.35 | 0.77 | 0.32 | 0.00 | 0.32 | 0.38 | 0.22 | 0.08 |
| lair tense *(biggest)* | 104 | 48.5 | 9570 | -10.7 | 28515 | 84/84 | 0.47 | 0.53 | 0.51 | 0.30 | 0.25 | 0.35 | 0.30 | 0.10 |
| countdown calm *(biggest)* | 184 | 41.7 | 5610 | -15.3 | 22799 | 128/128 | 0.54 | 0.64 | 0.35 | 0.00 | 0.34 | 0.38 | 0.23 | 0.06 |
| countdown tense *(biggest)* | 184 | 41.7 | 9569 | -10.7 | 26803 | 128/128 | 0.62 | 0.50 | 0.48 | 0.29 | 0.33 | 0.34 | 0.25 | 0.09 |

Reading the columns:

- **Beats a minute** are the beats a foot taps. Four themes are written in quavers and listed here in the bigger beat: WORKSHOP (252 quavers), SUMMIT (280), FREIGHTER (300), CAVES (276).
- **Kit, Bass, Guitar, Lead** are how much of the mix each is, by level, for the themes the band plays (the five older themes do not say). Calm, the lead column is 0 because the tune is on something other than the lead guitar: a vibraphone, a whistle, a horn, a squeezebox, a music box.
- **The last four columns** are how the loop's power is shared from low to high, split with gentle filters. They are there to compare against PLATFORM's row and nothing finer. The new alarm loops sit a little brighter than PLATFORM's (0.08 to 0.11 over 2500 Hz against 0.07) and a little lighter under 150 Hz.
- The table is made again by `dotnet test --filter "FullyQualifiedName~ScoreTests.TheTable"`, which writes `tests/SilverSight.Tests/bin/Debug/net10.0-windows/score/score.md`.

### What each theme is now

In the campaign's order. "Calm" is while nobody knows you are there; "tense" once they do.

| Mission | Key | Pace and metre | Riff | Lead | Was |
|---|---|---|---|---|---|
| PLATFORM | D minor | 160, a broken two-step | (untouched) | guitar | The yardstick |
| TRAIN *(stealth)* | D minor | 140, two-step | (notes untouched) | plucked line | Level only: tense up 3 dB |
| BARRACKS | D minor | 96, swung | (notes untouched) | trembling guitar, horn | Calm up 3.6 dB, a snare under the rim and a kick on the three; tense up 4.5 dB |
| VIENNA | D minor | 92 | (notes untouched) | zither | Calm up 7 dB with a drum answering the heartbeat and a quiet snare; tense up 7 dB with a snare on two and a chugging guitar |
| SAFEHOUSE | D minor | 156, four on the floor | (notes untouched) | lead | Level only: about 1 dB |
| EMBASSY *(stealth)* | D minor | 174 in three | chord, two chugs, the chord's third and fifth; answered down from the octave | calm a vibraphone; tense the lead guitar | Its own chords and tune kept. Calm, the waltz now has a kick, rims and a rolling bass. Tense, the breakbeat has a guitar riff and a guitar lead where it had brass |
| ARCHIVE *(stealth)* | G minor | 132, every quaver swung; twelve bars twice | a swung blues figure up through the flat third and fourth, and down through the flat fifth | calm a whistle; tense an organ, then the lead guitar | Had no kit at all. Calm: snaps, a soft kick, shaker, walking bass, organ jabs. Tense: a shuffle played hard |
| SHIPYARD | E minor | 176, a straight gallop | a quaver and two semiquavers on the low E, a chord on G, then C and D climbing home | twin lead guitars a fourth apart, a horn | Was a slow twelve with a foghorn. Now the fastest gallop in the game, with a struck plate off the beat |
| JUNGLE | A, flat second and major third | 138, three-three-two | chords on the one, the and-of-two and the four, the last a semitone up; a tail falling C sharp, B flat, A | a breathy flute, with the lead guitar under it | Was log drums at a sway. The toms still talk, in semiquavers, and the marimba's five-note figure is still there |
| PRISON *(stealth)* | F, flat second | 152 at half time | three chugs and a chord, twice; the chord a semitone up; a tail falling A flat, G flat | tense the lead guitar and a klaxon; calm none | Was in five. Calm is still "just the beat" (STORY): a piston, a relay, a bass, the motif knocked on a pipe |
| WORKSHOP | B minor | seven quavers (2+2+3) at 252 | clockwork: the low B on every other quaver and a picked note between, climbing fifth, seventh, octave | the lead guitar with a comb of steel tongues over it | Had no drum calm. The escapement and the comb are kept |
| SUMMIT | B flat minor | ten quavers (3+3+2+2) at 280 | two galloped threes on B flat, then two chords that step up the mountain bar by bar | a trumpet with the lead guitar | Had no drum and no moving bass. The struck glass and bare fifths are kept above it |
| TOWER *(stealth)* | C minor | five crotchets (3+2) at 112 | a funk: two chugs, flat third, chug, fourth, the flat fifth flicked back, then chords on C and B flat | a trumpet with the lead guitar under it | Had no drum. Calm keeps the electric piano, walking bass and clock and gains a soft kick and rim |
| FREIGHTER | G sharp minor | twelve quavers in four big beats, 100 of those | a heavy shuffle: chord and chug twice, three notes walked up and back, a chord to land on | a squeezebox with the lead guitar | Was in seven. The squeezebox and a ship's bell are kept |
| CAVES *(stealth)* | F sharp | six quavers in two big beats, 92 of those | chord, chug, then the C over F sharp walked down; every fourth bar ends a semitone over home | the lead guitar and low brass into a long echo | Was in five at 76 and all but inaudible calm. Calm keeps the double thump and the water |
| LAIR *(biggest)* | C sharp minor | seven crotchets (4+3) at 104 | a stamp: chord, three chugs, chord, flat third and fourth, then A galloped and G sharp | a music box (STORY: "too perfect, like a music box") and the lead guitar round it; brass on the roots | The box, the piston and the drone are kept; under them is now the heaviest riff in the game with the kick doubled |
| COUNTDOWN *(biggest)* | E flat minor | 184 in four | chord and three chugs, then fifth, flat fifth and fourth picked off the beat, sliding down | two lead guitars a fifth of a semitone apart (STORY: "bent out of tune"), a siren, a clock every quaver | Was in seven at 132. Now the fastest in the game |

Metre changed for SHIPYARD, JUNGLE, PRISON, FREIGHTER, CAVES and COUNTDOWN: several had been given odd metres only to be different, and three in five and three in seven is its own kind of sameness. The twelve themes from EMBASSY on are in twelve different keys, which with PLATFORM's D minor is every key there is.

Every theme still has the game's motif (`Music.Motif`) in its tune, moved into its own key; a test checks it.

## Engine features added

All general, all in `SilverSight.Engine/Audio`, all off by default. A voice that asks for none of them is rendered sample for sample as before (tested against the old renderer, kept in the test).

| Feature | Where | For |
|---|---|---|
| `SynthVoice.Highpass` | one-pole high-pass after the low-pass | Cymbals and the crack of a snare: noise with the thud taken out. Also takes the thump out of a narrow pulse wave |
| `SynthVoice.Drive` | soft clip after the filters, level kept | A kick with punch, a bass that growls |
| `SynthVoice.Glide`, `GlideSeconds` | the pitch a note starts at and how long it takes to arrive | A bent guitar note; a drum's skin settling |
| `SynthVoice.VibratoDelay` | the vibrato comes in from nothing | A held lead note that trembles only once it is held |
| `Synth.MixLoop` | mixes voices into a float buffer that wraps | Loops with no cut notes at the seam |

Also in the synth: a sweep of exactly 1 no longer calls `Pow` for every sample. It is the same arithmetic result and is covered by the sample-for-sample test.

## Shared files touched

- `src/SilverSight.Engine/Audio/Synth.cs`, `SfxPreset.cs`: the features above.
- `src/SilverSight.Game/Audio/SoundDirector.cs`: **the constructor only.** The thirty-four `LoadLoop` lines for the themes are now one loop over `Music.RenderScore()`, which renders them side by side. Rendering one after another took about 20 seconds before this round in a Debug build and would have taken about 38 with the band; side by side it is about 8 on this machine's 12 threads. Nothing else in the sound director is changed. Weapon sounds are not touched.
- `src/SilverSight.Game/Audio/Music*.cs`: all of them but `Music.cs` (the front end's music), which is untouched.
- Tests: new `tests/SilverSight.Tests/Audio/ScoreTests.cs` and `SynthVoiceTests.cs`. No existing test file was edited; the level tests that look at their own theme (EMBASSY, WORKSHOP, SUMMIT, TOWER, LAIR and the rest) pass as they were.
- No `ai/` document but this one.

## Tests

`ScoreTests` (13) and `SynthVoiceTests` (6). Suite: 2743 tests, 2742 passed, 1 skipped (the 2724 there were, plus these 19). `.\dev.ps1 check` prints ALL GREEN.

| Test | Bar |
|---|---|
| Loudness | Every tense loop within 6% of PLATFORM's tense (the last two within 6% of 1.1 times it); every non-stealth calm loop within 6% of PLATFORM's calm; every stealth calm loop within 6% of 3700 and under PLATFORM's calm; every tense at least as loud as its calm |
| No quiet stretch | Every two seconds of every loop is at least a third as loud as the loop as a whole |
| Drums | A drum on at least 75% of beats in every tense loop, 50% in a non-stealth calm loop, 25% in a stealth calm loop |
| A band | From EMBASSY on, every tense loop has kit, bass, guitar and lead each above a floor in the mix |
| Riffs | No two themes have the same riff, compared as steps so a change of key does not count; nor the same notes off the root; nor the same pace and length |
| The motif | In every theme's tune |
| Loops | Exactly their beats; calm and tense the same length; never over the top; the same samples every time, rendered alone or with the rest; no step at the seam bigger than elsewhere |
| Off centre | No band loop has more than 1.5% of its power under 20 Hz or a mean off zero |
| Mastering, amplifier | `Master` hits the level asked for from any input level; the amplifier never clips and runs on across the seam |
| Synth | Each new feature does what it says; a voice without them is unchanged |

One thing the measurements caught that I would not have found otherwise: FREIGHTER's first cut had more than half its power under 150 Hz. It was not bass. A narrow pulse wave sits off centre, so the squeezebox was thumping every time a note started and stopped, and the lead guitar was doing the same through its amplifier. Both are fixed and there is a test for it. PLATFORM's own tense loop has some of this (7% of its power under 20 Hz); I left it alone because it is the one he likes and the brief was to leave the yardstick as it is.

## Decisions taken, for whoever merges to log

- **Levels are PLATFORM's own**, and stealth calm is TRAIN's as it was. `ScoreFinaleBoost` 1.1 for LAIR and COUNTDOWN is a first guess.
- **VIENNA is treated as a loud mission**, because the round file's list of stealth missions does not include it, though Gavin once asked for it as "tense stealth". If he wants it quiet again it is three small changes: `ScoreCalmLevel` to `ScoreStealthLevel` at the end of `Music.Vienna.cs`, its `StealthCalm` flag in `Music.Score.cs`, and its name in the test's list of stealth missions.
- **Calm loops of loud missions keep the riff but with the palm down**: only the chord that opens each bar rings, the amplifier is driven at PLATFORM's calm figure, and the tune is on something gentler than the lead guitar. That is how PLATFORM's own calm loop works.
- **STORY's music notes are kept** where they said something specific: PRISON calm is still just the beat, LAIR's tune is still a music box that never changes, COUNTDOWN's is still the motif bent out of tune with sirens.
- Every number in the band is a first guess until played: drum sounds, drive, mix levels, the lead's bend and vibrato.

## Never heard

All of it. In particular nobody has heard: any of the twelve themes; the band's instruments (whether the guitar sounds like a guitar, whether the kick has punch); whether calm and tense of the same theme sit well when one fades into the other; BARRACKS' and VIENNA's new calm drums; whether mastering the quieter old themes up by 7 dB has made anything in them harsh (VIENNA's calm loop peaks highest of all, at 25857, because it is sparse).

## Listen for

To hear them without playing: set `SILVERSIGHT_SCORE_WAVS` to a folder and run `dotnet test --filter "FullyQualifiedName~ScoreTests.TheTable"`; it writes every loop as a WAV.

1. **Is the guitar a guitar?** Start with `music_shipyard_tense` and `music_lair_tense`. If the chugs are fizz or mud, the numbers to move are `GuitarTightHertz`, `CabinetHertz` and the drive in each theme's `BandMix`.
2. **Does the kit hit?** The kick and snare are new sounds. If they are soft against the guitars, raise `BandMix.Drums`; if they are tinny, the snare's noise band is in `Band.Snare`.
3. **The lead.** Long notes bend up and then tremble. If it sounds like a synth and not a guitar, that is the honest limit of what I could check; `music_embassy_tense` and `music_tower_tense` have the most of it.
4. **Calm loops of loud missions** (`music_jungle_calm`, `music_summit_calm`, `music_countdown_calm`): are they driving enough when nobody has seen you, or should the chords ring open there too?
5. **Stealth calm loops** (`music_archive_calm`, `music_tower_calm`, `music_caves_calm`, `music_prison_calm`): quiet but plainly there, with a pulse?
6. **Are they different enough?** SHIPYARD, COUNTDOWN and PLATFORM are the three fast ones in four. LAIR and WORKSHOP are both in seven (crotchets against quavers). TOWER and SUMMIT were both in five and are now five and ten.
7. **The odd metres under fire**: WORKSHOP (seven), SUMMIT (ten), TOWER (five), LAIR (seven). If any of them trips where it should drive, it is easier to straighten one into four than it looks: the riff's strokes are a short table at the top of each file.
8. **COUNTDOWN's out-of-tune lead**: meant to be unsettling. If it is only unpleasant, `CountdownBentTuning` is the number (1 is in tune).
9. **VIENNA and BARRACKS calm**: he said the early ones were OK. They are louder now and have a backbeat. If that spoils them, each change is marked `R35` in its file.

## Left

- **Nothing is heard**, so nothing is tuned by ear. Expect a play-test pass on levels and tone.
- `Program.cs --dump-sounds` still writes only PLATFORM's theme. It is the exe's file and another stream's to touch; `Music.RenderScore()` would give it all thirty-four in one line.
- `ai/ENGINE.md`'s audio section wants a line for the new voice features and for the band; `ai/DECISIONS.md` wants the rows above. Not written here because those files are shared.
- `Music.Band.cs` is 498 lines, at the limit. The colours (brass, organ, reeds, whistle, chimes, metal) would split off cleanly if it grows.
- The five older themes are still written voice by voice and not for the band. Moving them over would let them wrap at the seam and say what their mix is, but would change how they sound, and he likes them.
- Not mine, found on the way: `FairnessTests.TheShareOfFightsEachBotWins_IsWhatTheRoundAsksFor` writes to `artifacts/` and fails in a fresh worktree where that folder does not exist yet (the smoke run makes it, but runs after the tests). I made the folder by hand; the test wants a `Directory.CreateDirectory`.
