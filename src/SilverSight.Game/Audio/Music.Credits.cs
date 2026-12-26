using SilverSight.Engine.Audio;
using SilverSight.Game.Screens;

namespace SilverSight.Game.Audio;

// The closing credits' piece (R37): one orchestral movement, as long as the reel and laid out from the
// reel's own timeline (CreditsReel), so every shot, launch, blast and eruption on screen has its drum.
// It is built from the game's motif, our own tune, and quotes no film's or game's music.
//
//   Mark        a low drone, the Meridian's four piano notes, a heartbeat; a swell
//   Duel        the motif on horns over a running string figure
//   Sparrows    light: plucked strings, a flute's flutter, a long violin line
//   Halves      low strings ask with the motif, a celesta answers with it upside down
//   Devices     clockwork and a side drum, tightening; the last beat is silence
//   Missiles    the drop: everyone, with the motif in octaves
//   Money       the same a tone higher, and pushed
//   Volcano     a fourth higher, with voices
//   Everything  one stroke; the four piano notes, left hanging
//   Homage      the motif, slowly, resolving to a major chord
//   Name        the last chord
//
// Written by measurement. Claude has not heard a note of it.
public static partial class Music
{
    /// <summary>The closing credits' piece: played once.</summary>
    public const string Credits = "music_credits";

    /// <summary>How loud the piece is made: the root mean square of its samples. A first guess, unheard.</summary>
    public const float CreditsLevel = ScoreCalmLevel;

    /// <summary>Beats of silence before the missiles go: the breath before the drop.</summary>
    public const float CreditsBreathBeats = 1f;

    /// <summary>Renders the closing credits' piece: exactly as long as the reel.</summary>
    public static short[] RenderCredits(int sampleRate = Synth.DefaultSampleRate)
    {
        Orchestra play = new(CreditsReel.BeatSeconds);
        PlayMark(play, CreditsReel.PartOf(ReelScene.Mark));
        PlayDuel(play, CreditsReel.PartOf(ReelScene.Duel));
        PlaySparrows(play, CreditsReel.PartOf(ReelScene.Sparrows));
        PlayHalves(play, CreditsReel.PartOf(ReelScene.Halves));
        PlayDevices(play, CreditsReel.PartOf(ReelScene.Devices));
        PlayFull(play, CreditsReel.PartOf(ReelScene.Missiles), raise: 0, choir: false);
        PlayFull(play, CreditsReel.PartOf(ReelScene.Money), raise: 2, choir: false);
        PlayFull(play, CreditsReel.PartOf(ReelScene.Volcano), raise: 5, choir: true);
        PlayTheEnd(play);

        // Kept low going in, so that the clip inside the renderer is not leaned on: the master does the levelling.
        short[] rendered = Synth.Render(new SfxPreset(Credits, play.Voices) { Volume = 0.16f, TailSeconds = 1.4f, TailAmount = 0.35f }, sampleRate);
        return MasterPiece(ToLoop(rendered, CreditsReel.Seconds, sampleRate), CreditsLevel);
    }

    private static void PlayMark(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        play.Hold([26, 38, 45], start, 15f, 0.3f);

        // The four notes, one every two beats, over a heartbeat.
        for (int i = 0; i < MeridianNotes.Count; i++)
        {
            play.PianoNote(MeridianNotes[i], start + 1f + i * 1.75f, 3f, 0.75f);
        }

        for (float at = 0f; at < 14f; at += 2f)
        {
            play.Timpani(start + at, 38, 0.45f + at * 0.03f);
            play.Timpani(start + at + 0.4f, 38, 0.25f + at * 0.03f);
        }

        // The line cuts the circle; then everything climbs into the first shot.
        play.Hit(start + part.Hits[0], 38, 0.8f);
        play.Swell(start + 10f, 6f, 0.5f);
        play.Roll(start + 12f, 4f, 0.1f, 0.5f);
        int[] climb = [50, 52, 53, 55, 57, 58, 60, 61];
        for (int i = 0; i < climb.Length; i++)
        {
            play.Bow(climb[i], start + 12f + i * 0.5f, 0.45f, 0.25f + i * 0.05f);
            play.Bow(climb[i] + 12, start + 12f + i * 0.5f, 0.45f, 0.2f + i * 0.05f);
        }
    }

    private static void PlayDuel(Orchestra play, ReelPart part)
    {
        // Two bars to a pair of credits: the motif on D minor, again a fourth up, and a third time to close.
        (int Root, bool Minor)[] bars = [(38, true), (33, false), (43, true), (38, false), (34, false), (33, false)];
        int[] raises = [0, 5, 0];
        for (int bar = 0; bar < bars.Length; bar++)
        {
            float at = part.StartBeat + bar * CreditsReel.BeatsPerBar;
            Ostinato(play, at, bars[bar], 0.34f, sixteenths: false);
            play.Low(bars[bar].Root, at, 1.4f, 0.6f);
            play.Low(bars[bar].Root, at + 1.5f, 0.45f, 0.45f);
            play.Low(bars[bar].Root + 7, at + 2f, 1.8f, 0.5f);
            for (int beat = 0; beat < 4; beat++)
            {
                play.SideDrum(at + beat + 0.5f, 0.16f);
                play.SideDrum(at + beat + 0.75f, 0.1f);
            }
        }

        for (int pair = 0; pair < raises.Length; pair++)
        {
            Theme(play, part.StartBeat + pair * 8f, raises[pair], 0.5f, octave: pair == 2);
        }

        foreach (float hit in part.Hits)
        {
            play.Shot(part.StartBeat + hit, hit < 20f ? 0.9f : 0.75f);
        }

        play.Crash(part.StartBeat, 0.8f);
        play.Crash(part.StartBeat + 16f, 0.5f);
    }

    private static void PlaySparrows(Orchestra play, ReelPart part)
    {
        (int Root, bool Minor)[] bars = [(46, false), (41, false), (43, true), (38, true), (39, false), (45, false)];
        for (int bar = 0; bar < bars.Length; bar++)
        {
            float at = part.StartBeat + bar * CreditsReel.BeatsPerBar;
            (int root, bool minor) = bars[bar];
            int third = root + (minor ? 3 : 4);

            // Plucked: root, then the chord twice, as a bird hops.
            play.Pluck(root - 12, at, 0.75f);
            play.Pluck(root, at + 2f, 0.55f);
            foreach (float off in (float[])[1f, 1.5f, 3f, 3.5f])
            {
                play.Pluck(third + 12, at + off, 0.34f);
                play.Pluck(root + 19, at + off, 0.3f);
            }

            play.Hold([root, third, root + 7], at, 3.9f, 0.13f);

            // The flutter: up through the chord and a turn at the top, in the second half of every bar.
            int[] flight = [root + 24, third + 24, root + 31, root + 36, root + 31, root + 36, third + 36, root + 36];
            for (int i = 0; i < flight.Length; i++)
            {
                play.Flute(flight[i], at + 2f + i * 0.25f, 0.24f, 0.2f);
            }
        }

        // The violins' line.
        (int Note, float At, float For)[] line =
        [
            (77, 0f, 2f), (74, 2f, 1f), (77, 3f, 1f), (81, 4f, 3f), (79, 7f, 1f),
            (82, 8f, 2f), (81, 10f, 1f), (79, 11f, 1f), (77, 12f, 3f), (74, 15f, 1f),
            (79, 16f, 2f), (82, 18f, 2f), (81, 20f, 3.6f),
        ];
        foreach ((int note, float at, float held) in line)
        {
            play.Sing(note, part.StartBeat + at, held, 0.3f);
        }

        foreach (float hit in part.Hits)
        {
            // A wing going past the ear, not a blow.
            play.Whoosh(part.StartBeat + hit, 1.5f, 0.5f);
            play.Timpani(part.StartBeat + hit, 46, 0.7f);
            play.Crash(part.StartBeat + hit, 0.35f);
        }
    }

    private static void PlayHalves(Orchestra play, ReelPart part)
    {
        int[] raises = [0, -2, 2];
        for (int pair = 0; pair < raises.Length; pair++)
        {
            float at = part.StartBeat + pair * 8f;
            int raise = raises[pair];
            play.Hold([38 + raise, 45 + raise], at, 7.8f, 0.24f);
            play.Hold([50 + raise, 53 + raise, 57 + raise], at + 2f, 5.8f, 0.1f);
            foreach ((int note, float from, float held) in Motif)
            {
                // The question, low; and the same shape turned over about its first note, high, two beats behind it.
                play.Bow(note - 12 + raise, at + from, held * 0.95f, 0.55f);
                float answer = from + CreditsReel.SecondCreditBeats;
                if (answer < 8f)
                {
                    play.Chime(86 - (note - 62) + raise, at + answer, MathF.Min(held, 8f - answer), 0.42f);
                }
            }

            // Three against four: the waltz that never quite sits (STORY §8).
            for (float three = 0f; three < 7.9f; three += 4f / 3f)
            {
                play.Pluck(62 + raise, at + three, 0.3f);
                play.Pluck(65 + raise, at + three + 2f / 3f, 0.22f);
            }
        }

        for (int i = 0; i < part.Hits.Count; i++)
        {
            // One side is a drum, the other a bell.
            float at = part.StartBeat + part.Hits[i];
            if (i % 2 == 0)
            {
                play.Hit(at, 38, 0.7f);
            }
            else
            {
                play.Timpani(at, 45, 0.6f);
                play.Bell(62, at, 0.5f);
            }
        }
    }

    private static void PlayDevices(Orchestra play, ReelPart part)
    {
        float last = part.Beats - CreditsBreathBeats;
        int[] roots = [38, 38, 39, 39, 41, 45];
        for (float at = 0f; at < last - 0.01f; at += 0.25f)
        {
            float beat = part.StartBeat + at, share = at / last;
            int step = (int)MathF.Round(at * 4f), root = roots[Math.Min(5, (int)(at / 4f))];

            // Clockwork: a tick on every quarter of a beat, and a clipped string figure that opens up as it goes.
            play.Tick(beat, step % 4 == 0 ? 0.3f : 0.15f, step % 2 == 0 ? 2300f : 1700f);
            int[] figure = [0, 0, 7, 0, 1, 0, 7, 6];
            if (step % 2 == 0 || share > 0.5f)
            {
                play.Spike(root + 12 + figure[step % 8], beat, 0.2f + 0.3f * share);
            }

            if (step % 4 == 0)
            {
                play.Low(root, beat, 0.5f, 0.4f + 0.3f * share);
            }

            if (step % 4 == 2 || share > 0.66f)
            {
                play.SideDrum(beat, 0.1f + 0.35f * share);
            }
        }

        foreach (float hit in part.Hits)
        {
            int root = roots[Math.Min(5, (int)(hit / 4f))];
            play.Shot(part.StartBeat + hit, 0.7f);
            play.BrassChord([root + 12, root + 18, root + 24], part.StartBeat + hit, 0.6f, 0.42f);
        }

        // The climb, cut dead a beat before the missiles.
        play.Swell(part.StartBeat + last - 7f, 7f, 0.6f);
        for (int i = 0; i < 14; i++)
        {
            play.Bow(57 + i, part.StartBeat + last - 7f + i * 0.5f, 0.48f, 0.2f + i * 0.03f);
        }
    }

    /// <summary>The whole orchestra: the running figure in sixteenths, the motif in octaves, drums on the hits.</summary>
    private static void PlayFull(Orchestra play, ReelPart part, int raise, bool choir)
    {
        (int Root, bool Minor)[] bars = [(38, true), (33, false), (34, false), (31, true), (38, true), (33, false)];
        for (int bar = 0; bar < bars.Length; bar++)
        {
            float at = part.StartBeat + bar * CreditsReel.BeatsPerBar;
            int root = bars[bar].Root + raise, third = root + (bars[bar].Minor ? 3 : 4);
            Ostinato(play, at, (root, bars[bar].Minor), 0.27f, sixteenths: true);
            foreach (float beat in (float[])[0f, 0.75f, 1.5f, 2f, 2.75f, 3.5f])
            {
                play.Low(root, at + beat, 0.45f, 0.62f);
            }

            play.BrassChord([root + 12, third + 12, root + 19], at, 1.2f, 0.32f);
            play.BrassChord([root + 12, third + 12, root + 19], at + 1.5f, 0.4f, 0.26f);
            play.Hold([root + 24, third + 24, root + 31], at, 3.9f, 0.12f);
            play.Timpani(at, root, 0.7f);
            play.Timpani(at + 2f, root + 7, 0.5f);
            for (int step = 0; step < 16; step++)
            {
                play.SideDrum(at + step * 0.25f, step % 8 == 4 ? 0.5f : step % 2 == 0 ? 0.2f : 0.1f);
            }

            if (choir)
            {
                play.Voices4([root + 24, third + 24, root + 31, root + 36], at, 3.9f, 0.2f);
            }
        }

        // The motif, its answer, and the motif an octave up.
        Theme(play, part.StartBeat, raise, 0.62f, octave: true);
        (int Note, float At, float For)[] answer = [(70, 0f, 1.5f), (69, 1.5f, 0.5f), (65, 2f, 2f), (67, 4f, 1.5f), (70, 5.5f, 0.5f), (74, 6f, 2f)];
        foreach ((int note, float at, float held) in answer)
        {
            play.Brass(note + raise, part.StartBeat + 8f + at, held, 0.6f);
            play.Brass(note + raise - 12, part.StartBeat + 8f + at, held, 0.45f);
        }

        Theme(play, part.StartBeat + 16f, raise, 0.66f, octave: true);
        foreach (float hit in part.Hits)
        {
            play.Boom(part.StartBeat + hit, 1f);
        }

        play.Crash(part.StartBeat, 1f);
        play.Crash(part.StartBeat + 8f, 0.6f);
        play.Crash(part.StartBeat + 16f, 0.8f);
        play.Swell(part.StartBeat + part.Beats - 3f, 3f, 0.4f);
        play.Roll(part.StartBeat + part.Beats - 2f, 2f, 0.15f, 0.5f);
    }

    private static void PlayTheEnd(Orchestra play)
    {
        // Everything: one stroke and its bell, then the four notes over the fifth that is nobody's key but theirs.
        ReelPart part = CreditsReel.PartOf(ReelScene.Everything);
        float start = part.StartBeat;
        play.Boom(start, 1f);
        play.Hit(start, 38, 1f);
        play.Crash(start, 0.9f);
        play.Bell(50, start, 0.9f);
        play.BrassChord([38, 45, 50, 57], start, 1f, 0.45f);
        play.Hold([34, 41], start + 1f, 14.5f, 0.22f);
        for (int i = 0; i < MeridianNotes.Count; i++)
        {
            play.PianoNote(MeridianNotes[i], start + 4f + i * 2f, i == 3 ? 5f : 2.6f, 0.85f);
        }

        // The homage: the motif in no hurry on one horn, and home to D major.
        part = CreditsReel.PartOf(ReelScene.Homage);
        start = part.StartBeat;
        play.Hold([38, 45, 50, 53], start, 4f, 0.22f);
        play.Hold([33, 45, 49, 52], start + 4f, 4f, 0.22f);
        play.Hold([38, 45, 50, 54, 57], start + 8f, 7.8f, 0.24f);
        play.Bell(62, start, 0.35f);
        foreach ((int note, float at, float held) in Motif)
        {
            play.Brass(note, start + at, held, 0.45f);
        }

        play.Brass(62, start + 8f, 2f, 0.45f);
        play.Brass(66, start + 10f, 2f, 0.45f);
        play.Brass(69, start + 12f, 3.6f, 0.5f);
        play.Sing(78, start + 8f, 7.5f, 0.22f);

        // Under the thanks: a step up to G and home again, and the swell into the name.
        play.Hold([43, 50, 55, 59], start + 16f, 4f, 0.22f);
        play.Hold([38, 45, 50, 54, 57], start + 20f, 3.8f, 0.24f);
        play.Sing(79, start + 16f, 3.8f, 0.2f);
        play.Sing(78, start + 20f, 3.5f, 0.2f);
        play.Bell(67, start + 16f, 0.3f);
        play.Swell(start + part.Beats - 4f, 4f, 0.45f);
        play.Roll(start + part.Beats - 3f, 3f, 0.06f, 0.35f);

        // The name: the title's own chord, by everyone, left to ring.
        part = CreditsReel.PartOf(ReelScene.Name);
        start = part.StartBeat;
        play.Boom(start, 1f);
        play.Hit(start, 38, 1f);
        play.Crash(start, 1f);
        play.BrassChord([38, 50, 57, 62, 65, 69], start, 5f, 0.4f);
        play.Voices4([62, 65, 69, 76], start, 6f, 0.24f);
        play.Hold([26, 38, 50, 57, 65, 76], start, 9f, 0.22f);
        play.Bell(62, start, 0.6f);
        play.PianoNote(64, start + 9f, 4f, 0.5f);
    }

    /// <summary>The motif on horns, two bars of it.</summary>
    private static void Theme(Orchestra play, float start, int raise, float loud, bool octave)
    {
        foreach ((int note, float at, float held) in Motif)
        {
            play.Brass(note + raise, start + at, held, loud);
            if (octave)
            {
                play.Brass(note + raise - 12, start + at, held, loud * 0.75f);
                play.Sing(note + raise + 12, start + at, held, loud * 0.4f);
            }
        }
    }

    /// <summary>A bar of the strings' running figure over a chord, in two octaves.</summary>
    private static void Ostinato(Orchestra play, float start, (int Root, bool Minor) chord, float loud, bool sixteenths)
    {
        int third = chord.Minor ? 3 : 4;
        int[] figure = sixteenths ? [0, 12, 7, 12, third, 12, 7, 12, 0, 12, 7, 12, third + 12, 12, 7, third] : [0, 7, 12, 7, third + 12, 12, 7, third];
        float step = sixteenths ? 0.25f : 0.5f;
        for (int i = 0; i < figure.Length; i++)
        {
            float accent = i % 4 == 0 ? 1.25f : 0.9f;
            play.Spike(chord.Root + 12 + figure[i], start + i * step, loud * accent);
            play.Spike(chord.Root + 24 + figure[i], start + i * step, loud * 0.6f * accent);
        }
    }

    /// <summary>The players: each writes voices, with times in beats from the start of the piece. All first guesses at how they sound.</summary>
    private sealed partial class Orchestra(float beatSeconds)
    {
        private readonly List<SynthVoice> _voices = [];

        public IReadOnlyList<SynthVoice> Voices => _voices;

        private float At(float beats) => beats * beatSeconds;

        /// <summary>Strings held under everything: two players a hair apart to each note.</summary>
        public void Hold(int[] notes, float at, float beats, float loud)
        {
            foreach (int note in notes)
            {
                foreach (float apart in (float[])[0.997f, 1.003f])
                {
                    _voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Saw, Frequency = Hertz(note) * apart, Volume = loud * 0.6f, Delay = At(at), Attack = 0.18f, Decay = 0.2f, Sustain = 0.85f,
                        Hold = MathF.Max(0f, At(beats) - 0.5f), Release = 0.4f, Lowpass = 1100f, VibratoRate = 4.8f, VibratoDepth = 0.004f,
                    });
                }
            }
        }

        /// <summary>One bowed note, with an edge to it.</summary>
        public void Bow(int note, float at, float beats, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Saw, Frequency = Hertz(note), Volume = loud, Delay = At(at), Attack = 0.03f, Decay = 0.12f, Sustain = 0.75f,
            Hold = MathF.Max(0f, At(beats) - 0.22f), Release = 0.1f, Lowpass = 1500f, VibratoRate = 5.4f, VibratoDepth = 0.007f, VibratoDelay = 0.2f,
        });

        /// <summary>A short, bitten bow stroke: the running figure.</summary>
        public void Spike(int note, float at, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Saw, Frequency = Hertz(note), Volume = loud, Delay = At(at), Attack = 0.004f, Decay = 0.09f, Sustain = 0.18f, Hold = 0.01f, Release = 0.04f, Lowpass = 2300f, Highpass = 90f,
        });

        /// <summary>The violins singing: three a hair apart, high.</summary>
        public void Sing(int note, float at, float beats, float loud)
        {
            foreach (float apart in (float[])[0.996f, 1f, 1.004f])
            {
                _voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(note) * apart, Volume = loud * 0.45f, Delay = At(at), Attack = 0.07f, Decay = 0.15f, Sustain = 0.85f,
                    Hold = MathF.Max(0f, At(beats) - 0.3f), Release = 0.16f, Lowpass = 2600f, Highpass = 200f, VibratoRate = 5.8f, VibratoDepth = 0.008f, VibratoDelay = 0.25f,
                });
            }
        }

        /// <summary>Cellos and basses together.</summary>
        public void Low(int note, float at, float beats, float loud)
        {
            float hold = MathF.Max(0f, At(beats) - 0.16f);
            _voices.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(note), Volume = loud * 0.7f, Delay = At(at), Attack = 0.008f, Decay = 0.1f, Sustain = 0.7f, Hold = hold, Release = 0.06f, Lowpass = 620f });
            _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = loud * 0.8f, Delay = At(at), Attack = 0.008f, Decay = 0.1f, Sustain = 0.7f, Hold = hold, Release = 0.06f });
        }

        /// <summary>A horn pushed until it brays: brighter at the front of the note.</summary>
        public void Brass(int note, float at, float beats, float loud)
        {
            _voices.Add(Horn(note, At(at), At(beats) * 0.96f, loud));
            _voices.Add(new SynthVoice
            {
                Wave = Waveform.Saw, Frequency = Hertz(note) * 1.002f, Volume = loud * 0.5f, Delay = At(at), Attack = 0.02f, Decay = 0.22f, Sustain = 0.35f,
                Hold = MathF.Max(0f, At(beats) - 0.36f), Release = 0.1f, Lowpass = 2800f, Highpass = 250f, Drive = 1.5f,
            });
        }

        public void BrassChord(int[] notes, float at, float beats, float loud)
        {
            foreach (int note in notes)
            {
                Brass(note, at, beats, loud * 0.8f);
            }
        }

        /// <summary>Voices on an open vowel: soft triangles with a slow tremble, two to a note.</summary>
        public void Voices4(int[] notes, float at, float beats, float loud)
        {
            foreach (int note in notes)
            {
                foreach (float apart in (float[])[0.994f, 1.006f])
                {
                    _voices.Add(new SynthVoice
                    {
                        Wave = Waveform.Triangle, Frequency = Hertz(note) * apart, Volume = loud, Delay = At(at), Attack = 0.16f, Decay = 0.2f, Sustain = 0.85f,
                        Hold = MathF.Max(0f, At(beats) - 0.6f), Release = 0.45f, Lowpass = 1800f, VibratoRate = 5.1f, VibratoDepth = 0.009f, Drive = 1.8f,
                    });
                }
            }
        }

        public void Pluck(int note, float at, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Triangle, Frequency = Hertz(note), Volume = loud, Delay = At(at), Attack = 0.002f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2600f, Drive = 1.4f,
        });

        public void Flute(int note, float at, float beats, float loud)
        {
            _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = loud, Delay = At(at), Attack = 0.012f, Decay = 0.05f, Sustain = 0.7f, Hold = MathF.Max(0f, At(beats) - 0.08f), Release = 0.04f });
            _voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = loud * 0.1f, Delay = At(at), Attack = 0.004f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Highpass = 2000f });
        }

        /// <summary>A celesta: a struck bar with an octave in it.</summary>
        public void Chime(int note, float at, float beats, float loud)
        {
            _voices.Add(Music.Bell(note, At(at), At(beats), loud));
            _voices.Add(Music.Bell(note + 12, At(at), At(beats) * 0.5f, loud * 0.3f));
        }

        public void PianoNote(int note, float at, float beats, float loud) => _voices.AddRange(Piano(note, At(at), At(beats), loud));
    }
}
