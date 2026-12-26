# R37: The closing credits

*Started 26 Dec 2026 · Milestone M9 · Unattended · Status: Play-test*

## Goal

After the last case and its three closing scenes, Gavin can watch a 007-style credits sequence: bold cut-out graphics with the credits set into them, cut to an orchestral piece. Once the game is beaten it can be watched again from the drawer.

## Settled questions

| Question | Answer | By |
|---|---|---|
| Do the three closing scenes stay? | Yes, untouched. The reel comes after them, where the two index cards and the title were | Gavin |
| How long? | 1 minute 56 seconds ("about a minute, up to 2") | Claude, D-206 |
| Skipping | Any key asks; Enter then skips; any other key, or four seconds, puts the question away | Gavin; details Claude, D-207 |
| Where is it on the menu? | CREDITS on the drawer's label, before QUIT, once any of the three cards has closed COUNTDOWN | Gavin; place Claude, D-208 |
| Naming other games | Gavin asked for the two N64 games by name in the homage. That card is the only place they appear | Gavin, D-209 |

## How it is built

- **One timeline** (`Game/Screens/CreditsReel.cs`): scenes in bars and beats, the beats on which something goes off, and every credit. The picture and the music both read it, so moving a hit moves the shot and the drum together.
- **The picture** (`Game/Screens/ReelPainter.cs`, `.Mono.cs`, `.Colour.cs`): a pure function of the scene and the beat.
- **The music** (`Game/Audio/Music.Credits.cs`, drums in `Music.Credits.Drums.cs`): 120 beats a minute, built on the game's own motif and the Meridian's four notes. It is rendered in the background while the closing scenes play.
- **Keeping time** (`GameHost.Credits.cs`): the reel holds its first moment until the music is ready, then follows a real clock, so a slow frame can't leave the picture behind the beat.
- **Launch arguments:** `--screen ending.credits` (with `--time s`), `--screen ending.skip` (the question already up), `--screen files --ending none` (the drawer with CREDITS on it, whatever the save says).

| Time | Scene | What it shows |
|---|---|---|
| 0:00 | Mark | The Meridian's circle draws itself and is cut by its line; one half grows into the next scene |
| 0:08 | Duel | Two spies, black on white and white on black, firing on the beat. Gavin's four credits, on slabs |
| 0:20 | Sparrows | A flock over the rooftops, credits strung on telegraph wires, day then night |
| 0:32 | Halves | A yin and yang with an agent in each half, turning over like a playing card: a thing Gavin did, and Claude's side of it |
| 0:44 | Devices | Credits stamped on giant rounds; a safe dial, a radio, a timer counting to the drop; a beat of silence |
| 0:56 | Missiles | The first colour: a red sun and three launches |
| 1:08 | Money | Stacks growing while bombs fall, credits on Meridian banknotes |
| 1:20 | Volcano | Credits cut out of the mountain, lava down both flanks, somebody in a long coat leaving |
| 1:32 | Everything | The mark, cooling: PRETTY MUCH EVERYTHING BY CLAUDE CODE |
| 1:40 | Homage | Dawn, the boat, and the games Gavin named |
| 1:48 | Name | SILVERSIGHT |

## Words written, for Gavin to check

Gavin's own eleven are as he gave them. The other 31 paired credits are Claude's and are all in `CreditsReel.cs`, one line each. Also Claude's: "A HOMAGE" over his sentence, and the last line, "SPARROW WILL BE BACK, TOKENS PERMITTING."

## Tests

`CreditsReelTests`: Gavin's credits and their order, the summing-up credit last, his homage sentence whole; length and no gaps; every paired credit up for three seconds or more and narrow enough for 4:3; and the music measured against the timeline (its length, a stroke on every hit, the silence before the drop, the build, the quiet end). `EndingFlowTests`: the two-key skip, a double press not counting, the question timing out, the drawer entry only once earned and coming back to it, the held clock.

## Seen, as stills only

Every scene at 16:9 and most at 4:3, the skip question, and the drawer with five labels. Fixed from them: a gap at the figures' waists, a figure standing in front of a credit, missile trails through the words, the ring through CLAUDE, a boat lost against the sea.

## Not seen or heard

- Claude has seen only stills and heard nothing. Gavin has watched it with its music (Feedback).
- As far as is known nobody has used the skip or the drawer entry by hand: both are proven by tests.

## Progress log

| Phase | What | State |
|---|---|---|
| P0 | Timeline, music, flow, skip, drawer | Done |
| P1 | The picture, looked at in stills and fixed | Done |
| P2 | Tests, documents | Done: 0 warnings, 2,961 tests pass, 1 skipped by design, smoke run fine. The steps of `dev.ps1 check` were run with the tests in parallel parts |

The reel was opened in the game's window with its music on 26 Dec 2026, at Gavin's request; what he thought of it goes under Feedback.

## Feedback

| Gavin, 26 Dec 2026 | Done |
|---|---|
| "loved the credits" | The credits stay as they are |
| COUNTDOWN: "lose or find ways to avoid the audio of radio vs varrick overlapping ... perfect otherwise" | No line was lost. Varrick waits for the radio and the base's voice to finish (`GameSim.NoteTheAir`). If either speaks while he is talking he is cut off, since the radio says where to go (`SoundPlayer.CutSpeech`). His telephone scene is respaced to start after "His shutters are up", and so that his own lines no longer run into each other: it is 7.5 s longer. With Ellery alive he begins after her code. A test plays the mission's lines against the real lengths of the clips, and fails without the wait. (Its first version took the clips for half their length; they are 11,025 samples a second.) **The cut itself has not been heard** |
| Varrick "more like it's coming via speakers, slightest distortion and echo, maybe not quite as loud" | `VoiceEffects.OverLoudspeakers`: driven a little, three soft echoes off the walls, at 0.7 of the loudness |
| "all radio voices need to sound like via radio, slight static in/out etc" | `VoiceEffects.OverRadio`, on every radio voice in every mission and the ending: static as it opens and shuts, a thinner sound, a faint hiss under the words. Both effects go on as the clips are loaded, so no clip was remade; every number is at the top of `VoiceEffects.cs`. **Not heard by Claude** |

## What to listen and look for

`.\dev.ps1 run -- --screen ending.credits`, with the sound on.

1. Do the shots, launches and blasts land with the drums?
2. Is the drop into the missiles big enough after the silence?
3. Is three seconds enough to read the second credit of a pair?
4. Are the flashes too much? The calm setting takes them out.
