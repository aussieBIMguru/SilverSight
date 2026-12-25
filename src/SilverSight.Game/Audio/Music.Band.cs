using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The band every mission's theme from EMBASSY on is played by (Gavin, 25 Dec 2026: "more like the energy
// of Platform for all but stealthy missions, high action/octane, driving beat and riffs, elec/heavy guitar").
// The later themes had been made different from each other by taking things out, and had lost their drive
// and their loudness with it. Here the instruments are shared and loud, and a theme differs by what it
// plays on them: its riff, key, pace, metre and groove, and what carries its tune.
// The instruments, all first guesses that nobody has heard:
//   - a kit: a kick with a skin that settles, a snare that is a crack of noise over a drum's note, closed
//     and open cymbals, toms, a rim, a crash;
//   - a bass: a driven saw over a sine, with a pick's click;
//   - a rhythm guitar: plucked strings (Music.AddString) into an overdriven amplifier with the low end
//     taken off before the clip, so that chugs stay tight: power chords, palm-muted chugs, single notes;
//   - a lead guitar: a pick on a string and then a sustained note that can be bent up into and that
//     trembles once it is held, through its own amplifier.
// Everything is written into loops that wrap, so a note cut by the end of the loop carries on at its start.
public static partial class Music
{
    /// <summary>How loud a mission's calm loop is made: the root mean square of its samples. PLATFORM's own, which is the yardstick.</summary>
    public const float ScoreCalmLevel = 5100f;

    /// <summary>How loud a mission's loop is made once the alarm is up. PLATFORM's own.</summary>
    public const float ScoreTenseLevel = 8700f;

    /// <summary>How loud the calm loop of a mission played by stealth is made: under the others, and still plainly heard.</summary>
    public const float ScoreStealthLevel = 3700f;

    /// <summary>How much louder than the rest the last two missions are made.</summary>
    public const float ScoreFinaleBoost = 1.1f;

    /// <summary>Below this, in hertz, the rhythm guitar is thinned before it is clipped: what keeps a low chug from turning to mud.</summary>
    public const float GuitarTightHertz = 150f;

    /// <summary>The lead guitar's speaker, in hertz: duller than the rhythm's, so a high held note sings and does not fizz.</summary>
    public const float LeadCabinetHertz = 2000f;

    /// <summary>A loop as rendered, with what was measured while it was made.</summary>
    /// <param name="Loop">The samples: exactly the loop's length.</param>
    /// <param name="DrumBeatShare">The share of its beats on which a drum is struck: kick, snare, tom or rim. Cymbals do not count.</param>
    /// <param name="Drums">How much of the mix is the kit, 0 to 1, by level. Zero for the themes not played by the band.</param>
    /// <param name="Bass">How much of the mix is the bass.</param>
    /// <param name="Guitar">How much of the mix is the rhythm guitar.</param>
    /// <param name="Lead">How much of the mix is the lead.</param>
    public sealed record ScoreTake(short[] Loop, float DrumBeatShare, float Drums = 0f, float Bass = 0f, float Guitar = 0f, float Lead = 0f);

    /// <summary>The levels a band's parts are mixed at, and how hard its amplifiers are driven.</summary>
    private sealed record BandMix
    {
        /// <summary>The loudness the finished loop is brought to: the root mean square of its samples.</summary>
        public float Level { get; init; } = ScoreTenseLevel;

        public float Drums { get; init; } = 0.6f;

        public float Bass { get; init; } = 1.15f;

        public float Rhythm { get; init; } = 0.42f;

        public float Lead { get; init; } = 0.44f;

        public float Colour { get; init; } = 1f;

        public float RhythmDrive { get; init; } = RhythmDriveTense;

        public float LeadDrive { get; init; } = LeadDriveTense;

        /// <summary>The lead's echo: how many beats later it comes back (0 = none), and how much of it.</summary>
        public float EchoBeats { get; init; }

        public float EchoAmount { get; init; } = 0.4f;
    }

    /// <summary>The pieces of the kit a pattern can be written for.</summary>
    private enum Drum
    {
        Kick,
        Snare,
        Hat,
        OpenHat,
        Rim,
    }

    /// <summary>One stroke of a guitar riff: when in the bar, how far above the bar's root, for how long, and how it is played.</summary>
    /// <param name="At">Beats from the start of the bar.</param>
    /// <param name="Step">Semitones above the bar's root.</param>
    /// <param name="For">Beats it rings.</param>
    /// <param name="How">'m' muted under the palm, 'c' an open power chord, 'n' a single open note.</param>
    private readonly record struct Stroke(float At, int Step, float For, char How);

    /// <summary>
    /// The band: a kit, a bass, a rhythm guitar, a lead and whatever else a theme brings, each on its own
    /// track until they are mixed. Times are in beats from the start of the loop.
    /// </summary>
    private sealed class Band
    {
        private readonly List<SynthVoice> _drums = [], _bass = [], _lead = [], _colour = [];
        private readonly float[] _rhythm, _leadStrings;
        private readonly bool[] _drumBeats;
        private uint _seed;

        private readonly float _pulse;

        /// <param name="tempo">Beats a minute, in whatever the theme counts: crotchets, or quavers in a compound or odd metre.</param>
        /// <param name="beats">How many of those the loop is.</param>
        /// <param name="sampleRate">Samples a second.</param>
        /// <param name="seed">The strings' noise: a theme's own, so no two pluck alike.</param>
        /// <param name="pulse">How many of the theme's beats make one of the beats a foot taps, which is what the drums are counted against: 3 in compound time written in quavers.</param>
        public Band(float tempo, int beats, int sampleRate, uint seed, float pulse = 1f)
        {
            Beat = 60f / tempo;
            Beats = beats;
            SampleRate = sampleRate;
            Length = (int)MathF.Round(beats * Beat * sampleRate);
            _rhythm = new float[Length];
            _leadStrings = new float[Length];
            _pulse = pulse;
            _drumBeats = new bool[(int)MathF.Round(beats / pulse)];
            _seed = seed;
        }

        /// <summary>Seconds a beat lasts.</summary>
        public float Beat { get; }

        public int Beats { get; }

        public int SampleRate { get; }

        /// <summary>Samples in the loop.</summary>
        public int Length { get; }

        /// <summary>Seconds from the start of the loop of a time in beats.</summary>
        public float At(float beats) => beats * Beat;

        private void Struck(float at)
        {
            int beat = (int)MathF.Floor((at + 0.01f) / _pulse), count = _drumBeats.Length;
            _drumBeats[((beat % count) + count) % count] = true;
        }

        public void Kick(float at, float loud = 1f)
        {
            Struck(at);
            float when = At(at);

            // The skin: a low note that starts three times too high and settles in a twelfth of a second.
            _drums.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 52f, Glide = 3.4f, GlideSeconds = 0.08f, Volume = loud, Delay = when, Attack = 0.001f, Decay = 0.19f, Sustain = 0f, Hold = 0f, Release = 0.04f, Drive = 2f });

            // The beater, which is what is heard of a kick on a small speaker.
            _drums.Add(new SynthVoice { Wave = Waveform.Triangle, Frequency = 190f, Glide = 2.2f, GlideSeconds = 0.02f, Volume = 0.4f * loud, Delay = when, Attack = 0.0005f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.01f });
            _drums.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.22f * loud, Delay = when, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0.004f, Highpass = 1500f });
        }

        public void Snare(float at, float loud = 1f)
        {
            Struck(at);
            float when = At(at);

            // The wires: a burst of noise with the thud taken out of it. The drum: a note that drops as it is hit.
            _drums.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 10500f, Volume = 0.58f * loud, Delay = when, Attack = 0.0008f, Decay = 0.13f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 5200f, Highpass = 900f, Drive = 1.6f });
            _drums.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 180f, Glide = 1.7f, GlideSeconds = 0.03f, Volume = 0.55f * loud, Delay = when, Attack = 0.0008f, Decay = 0.085f, Sustain = 0f, Hold = 0f, Release = 0.03f, Drive = 1.4f });
            _drums.Add(new SynthVoice { Wave = Waveform.Triangle, Frequency = 331f, Volume = 0.2f * loud, Delay = when, Attack = 0.0008f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f });
        }

        public void Hat(float at, float loud = 1f, bool open = false) => _drums.Add(new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 11000f, Volume = (open ? 0.14f : 0.12f) * loud, Delay = At(at), Attack = 0.0005f, Decay = open ? 0.17f : 0.028f, Sustain = 0f, Hold = 0f,
            Release = open ? 0.06f : 0.012f, Highpass = 5000f, Lowpass = 8000f,
        });

        public void Rim(float at, float loud = 1f)
        {
            Struck(at);
            float when = At(at);
            _drums.Add(new SynthVoice { Wave = Waveform.Square, Frequency = 820f, Duty = 0.3f, Volume = 0.3f * loud, Delay = when, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 3000f, Highpass = 200f });
            _drums.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 410f, Volume = 0.25f * loud, Delay = when, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f });
        }

        public void Tom(float at, float hertz, float loud = 1f)
        {
            Struck(at);
            float when = At(at);
            _drums.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = hertz, Glide = 1.5f, GlideSeconds = 0.05f, Volume = 0.8f * loud, Delay = when, Attack = 0.001f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.05f, Drive = 1.5f });
            _drums.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.14f * loud, Delay = when, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Highpass = 900f });
        }

        public void Crash(float at, float loud = 1f)
        {
            float when = At(at);
            _drums.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 11000f, Volume = 0.17f * loud, Delay = when, Attack = 0.001f, Decay = 0.9f, Sustain = 0f, Hold = 0f, Release = 0.3f, Highpass = 4200f, Lowpass = 8000f });
            _drums.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 6200f, Volume = 0.12f * loud, Delay = when, Attack = 0.001f, Decay = 0.4f, Sustain = 0f, Hold = 0f, Release = 0.2f, Highpass = 2400f });
        }

        /// <summary>
        /// Plays a pattern on one piece of the kit: a character a step, 'X' an accent, 'x' a stroke, 'o' a
        /// ghost stroke, anything else a rest.
        /// </summary>
        public void Drums(Drum drum, string pattern, float start, float step, float loud = 1f)
        {
            for (int i = 0; i < pattern.Length; i++)
            {
                float how = pattern[i] switch { 'X' => 1f, 'x' => 0.78f, 'o' => 0.32f, _ => 0f };
                if (how <= 0f)
                {
                    continue;
                }

                float at = start + i * step;
                switch (drum)
                {
                    case Drum.Kick: Kick(at, how * loud); break;
                    case Drum.Snare: Snare(at, how * loud); break;
                    case Drum.Hat: Hat(at, how * loud); break;
                    case Drum.OpenHat: Hat(at, how * loud, open: true); break;
                    default: Rim(at, how * loud); break;
                }
            }
        }

        public void Bass(int note, float at, float beats, float loud = 1f)
        {
            float when = At(at), seconds = beats * Beat, hold = MathF.Max(0f, seconds - 0.15f);
            _bass.Add(new SynthVoice { Wave = Waveform.Saw, Frequency = Hertz(note), Volume = 0.45f * loud, Delay = when, Attack = 0.004f, Decay = 0.1f, Sustain = 0.7f, Hold = hold, Release = 0.045f, Lowpass = 700f, Drive = 2.5f });
            _bass.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Volume = 0.62f * loud, Delay = when, Attack = 0.004f, Decay = 0.1f, Sustain = 0.75f, Hold = hold, Release = 0.045f });
            _bass.Add(new SynthVoice { Wave = Waveform.Square, Frequency = Hertz(note + 12), Duty = 0.3f, Volume = 0.13f * loud, Delay = when, Attack = 0.002f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f, Highpass = 120f });
        }

        /// <summary>An open power chord: the root, the fifth over it and the octave, struck a hair apart.</summary>
        public void Chord(int root, float at, float beats, float loud = 1f)
        {
            float when = At(at), rings = beats * Beat * 0.95f;
            AddString(_rhythm, SampleRate, root, when, rings, 0.5f * loud, 1.4f, ref _seed);
            AddString(_rhythm, SampleRate, root + 7, when + 0.004f, rings, 0.45f * loud, 1.4f, ref _seed);
            AddString(_rhythm, SampleRate, root + 12, when + 0.008f, rings, 0.4f * loud, 1.2f, ref _seed);
        }

        /// <summary>A chug: the root and its fifth with the palm on the strings.</summary>
        public void Chug(int root, float at, float loud = 1f)
        {
            float when = At(at), rings = MathF.Min(0.4f * Beat, 0.16f);
            AddString(_rhythm, SampleRate, root, when, rings, 0.5f * loud, 0.07f, ref _seed);
            AddString(_rhythm, SampleRate, root + 7, when, rings, 0.35f * loud, 0.06f, ref _seed);
        }

        /// <summary>One note of a riff on the rhythm guitar, left to ring for its length.</summary>
        public void Pick(int note, float at, float beats, float loud = 1f)
        {
            float when = At(at), rings = beats * Beat * 0.95f;
            AddString(_rhythm, SampleRate, note, when, rings, 0.62f * loud, 1.1f, ref _seed);
            AddString(_rhythm, SampleRate, note + 12, when + 0.003f, rings, 0.2f * loud, 0.8f, ref _seed);
        }

        /// <summary>
        /// A bar's riff on the rhythm guitar, over a root. With <paramref name="bassUnder"/> the bass plays it
        /// too. <paramref name="held"/> is how a riff is played while nobody is after you: the same strokes
        /// with the palm kept down, so only the chord that opens the bar rings and the rest of its chords are chugs.
        /// </summary>
        public void Riff(IReadOnlyList<Stroke> riff, float start, int root, float loud = 1f, bool bassUnder = false, bool held = false)
        {
            for (int i = 0; i < riff.Count; i++)
            {
                Stroke stroke = riff[i];
                float at = start + stroke.At;
                char how = held && stroke.How == 'c' && stroke.At > 0f ? 'm' : stroke.How;
                switch (how)
                {
                    case 'm': Chug(root + stroke.Step, at, loud); break;
                    case 'c': Chord(root + stroke.Step, at, held ? MathF.Min(stroke.For, 0.35f / Beat) : stroke.For, held ? loud * 0.85f : loud); break;
                    default: Pick(root + stroke.Step, at, stroke.For, held ? loud * 0.85f : loud); break;
                }

                if (bassUnder)
                {
                    int note = root + stroke.Step;
                    Bass(note > 43 ? note - 12 : note, at, MathF.Min(stroke.For, stroke.How == 'm' ? 0.4f : stroke.For), stroke.How == 'm' ? 0.85f : 1f);
                }
            }
        }

        /// <summary>
        /// A note on the lead guitar: picked, then held. <paramref name="bend"/> is how many semitones under
        /// the note it is picked at and bent up from; a note held long enough trembles.
        /// </summary>
        public void Lead(int note, float at, float beats, float loud = 1f, int bend = 0, float detune = 1f)
        {
            float when = At(at), seconds = beats * Beat;
            AddString(_leadStrings, SampleRate, note - bend, when, MathF.Min(seconds, 0.22f), 0.55f * loud, 0.5f, ref _seed);
            float decay = MathF.Min(0.12f, seconds * 0.4f), release = MathF.Min(0.07f, seconds * 0.25f);
            bool trembles = seconds > 0.32f;
            foreach ((Waveform wave, float volume) in ((Waveform, float)[])[(Waveform.Saw, 0.34f), (Waveform.Square, 0.18f)])
            {
                _lead.Add(new SynthVoice
                {
                    Wave = wave, Duty = 0.35f, Frequency = Hertz(note) * detune, Volume = volume * loud, Delay = when, Attack = 0.008f, Decay = decay, Sustain = 0.82f,
                    Hold = MathF.Max(0f, seconds - 0.008f - decay - release), Release = release, Lowpass = 2600f, Highpass = 60f,
                    Glide = bend == 0 ? 1f : MathF.Pow(2f, -bend / 12f), GlideSeconds = bend == 0 ? 0f : MathF.Min(0.16f, seconds * 0.5f),
                    VibratoRate = trembles ? 5.6f : 0f, VibratoDepth = 0.008f, VibratoDelay = 0.22f,
                });
            }
        }

        /// <summary>
        /// A tune on the lead guitar: each note its bar, the beat in it, how long, and its pitch. A long note
        /// reached from below is bent up into, as a player would.
        /// </summary>
        public void LeadTune(IReadOnlyList<(int Bar, float At, float For, int Note)> tune, float barBeats, float loud = 1f, int raise = 0, float detune = 1f)
        {
            for (int i = 0; i < tune.Count; i++)
            {
                (int bar, float at, float held, int note) = tune[i];
                int rise = i > 0 ? note - tune[i - 1].Note : 0;
                bool bent = held * Beat >= 0.8f && rise >= 2;
                Lead(note + raise, bar * barBeats + at, held * 0.96f, loud, bent ? Math.Min(2, rise) : 0, detune);
            }
        }

        /// <summary>Anything else a theme brings: an organ, a bell, a siren. Its delay is in seconds (see <see cref="At"/>).</summary>
        public void Colour(SynthVoice voice) => _colour.Add(voice);

        /// <summary>A brass note: a horn, and an octave under it when <paramref name="octaves"/>.</summary>
        public void Brass(int note, float at, float beats, float loud, bool octaves = false)
        {
            _colour.Add(Horn(note, At(at), beats * Beat, loud));
            if (octaves)
            {
                _colour.Add(Horn(note - 12, At(at), beats * Beat, loud * 0.8f));
            }
        }

        /// <summary>A struck bell or bar: a vibraphone low down, a music box or a comb of steel tongues high up.</summary>
        public void Chime(int note, float at, float beats, float loud)
        {
            _colour.Add(Bell(note, At(at), beats * Beat, loud));
            _colour.Add(Bell(note + 12, At(at), beats * Beat * 0.6f, loud * 0.22f));
        }

        /// <summary>An organ's note: three drawbars and a fast tremble, as a spinning speaker gives it.</summary>
        public void Organ(int note, float at, float beats, float loud)
        {
            float when = At(at), seconds = beats * Beat;
            foreach ((float times, float level) in ((float, float)[])[(1f, 1f), (2f, 0.55f), (3f, 0.4f)])
            {
                _colour.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = Hertz(note) * times, Volume = loud * level, Delay = when, Attack = 0.006f, Decay = 0.05f, Sustain = 0.85f,
                    Hold = MathF.Max(0f, seconds - 0.09f), Release = 0.035f, VibratoRate = 6.4f, VibratoDepth = 0.006f, Drive = 1.6f,
                });
            }
        }

        /// <summary>A squeezebox's note: two reeds a hair apart.</summary>
        public void Reeds(int note, float at, float beats, float loud)
        {
            float when = At(at), seconds = beats * Beat;
            foreach (float apart in (float[])[0.996f, 1.005f])
            {
                _colour.Add(new SynthVoice
                {
                    Wave = Waveform.Square, Duty = 0.26f, Frequency = Hertz(note) * apart, Volume = loud, Delay = when, Attack = 0.03f, Decay = 0.08f, Sustain = 0.85f,
                    // A narrow pulse sits off centre, which is a thump every time a note starts and stops: the high-pass takes that out.
                    Hold = MathF.Max(0f, seconds - 0.17f), Release = 0.06f, Lowpass = 2100f, Highpass = 60f,
                });
            }
        }

        /// <summary>A whistled or blown note: a sine that trembles, with breath in it.</summary>
        public void Whistle(int note, float at, float beats, float loud)
        {
            float when = At(at), seconds = beats * Beat;
            _colour.Add(new SynthVoice
            {
                Wave = Waveform.Sine, Frequency = Hertz(note), Volume = loud, Delay = when, Attack = 0.03f, Decay = 0.08f, Sustain = 0.85f, Hold = MathF.Max(0f, seconds - 0.18f), Release = 0.07f,
                VibratoRate = 5.2f, VibratoDepth = 0.008f, VibratoDelay = 0.15f, Glide = 0.97f, GlideSeconds = 0.05f,
            });
            _colour.Add(new SynthVoice
            {
                Wave = Waveform.Noise, Frequency = Hertz(note) * 2f, Volume = loud * 0.12f, Delay = when, Attack = 0.02f, Decay = 0.1f, Sustain = 0.5f, Hold = MathF.Max(0f, seconds - 0.2f), Release = 0.08f,
                Lowpass = 3000f, Highpass = 900f,
            });
        }

        /// <summary>Struck metal: a plate, an anvil, a pipe. Two notes that do not agree, and gone at once.</summary>
        public void Metal(float at, float loud, float hertz = 1130f)
        {
            foreach (float times in (float[])[1f, 1.493f])
            {
                _colour.Add(new SynthVoice
                {
                    Wave = Waveform.Square, Frequency = hertz * times, Duty = 0.35f, Volume = loud, Delay = At(at), Attack = 0.0005f, Decay = 0.06f, Sustain = 0.1f, Hold = 0.01f, Release = 0.09f,
                    Lowpass = 3200f, Highpass = 200f,
                });
            }
        }

        /// <summary>A clock's tick, or a relay's.</summary>
        public void Tick(float at, float loud, float hertz = 2100f) => _colour.Add(new SynthVoice
        {
            Wave = Waveform.Square, Frequency = hertz, Duty = 0.2f, Volume = loud, Delay = At(at), Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 5200f, Highpass = 300f,
        });

        /// <summary>Strings holding a note under everything.</summary>
        public void Strings(int note, float at, float beats, float loud) => _colour.Add(Pad(note, At(at), beats * Beat, loud));

        /// <summary>Mixes the tracks to one loop at the level asked for.</summary>
        public ScoreTake Mix(BandMix mix)
        {
            float[] drums = new float[Length], bass = new float[Length], lead = new float[Length], colour = new float[Length];
            Synth.MixLoop(_drums, drums, SampleRate);
            Synth.MixLoop(_bass, bass, SampleRate);
            Synth.MixLoop(_lead, lead, SampleRate);
            Synth.MixLoop(_colour, colour, SampleRate);
            for (int i = 0; i < Length; i++)
            {
                lead[i] += _leadStrings[i];
            }

            Overdrive(_rhythm, mix.RhythmDrive, SampleRate, GuitarTightHertz);
            Overdrive(lead, mix.LeadDrive, SampleRate, 0f, LeadCabinetHertz);
            if (mix.EchoBeats > 0f)
            {
                Echo(lead, (int)(mix.EchoBeats * Beat * SampleRate), mix.EchoAmount);
            }

            float[] mixed = new float[Length];
            double drumPower = 0, bassPower = 0, rhythmPower = 0, leadPower = 0, power = 0;
            for (int i = 0; i < Length; i++)
            {
                // The kit and the bass are each pressed a little on their own, which is what holds a band together.
                float d = MathF.Tanh(drums[i] * 1.2f) * mix.Drums, b = MathF.Tanh(bass[i] * 1.3f) * mix.Bass, r = _rhythm[i] * mix.Rhythm, l = lead[i] * mix.Lead;
                float all = d + b + r + l + colour[i] * mix.Colour;
                mixed[i] = all;
                drumPower += d * d;
                bassPower += b * b;
                rhythmPower += r * r;
                leadPower += l * l;
                power += all * all;
            }

            float share = 0f;
            foreach (bool struck in _drumBeats)
            {
                share += struck ? 1f : 0f;
            }

            double whole = Math.Max(power, 1e-9);
            return new ScoreTake(
                Master(mixed, mix.Level), share / _drumBeats.Length,(float)Math.Sqrt(drumPower / whole), (float)Math.Sqrt(bassPower / whole), (float)Math.Sqrt(rhythmPower / whole), (float)Math.Sqrt(leadPower / whole));
        }
    }

    /// <summary>
    /// Brings a mix to a loudness and to 16 bits. The mix is pushed into a soft clip, so no sample can pass
    /// the top, and how hard it is pushed is found by trying: the level asked for is the level that comes out.
    /// </summary>
    /// <param name="mixed">The mix, at any level.</param>
    /// <param name="level">The root mean square of the samples wanted, of 32768.</param>
    public static short[] Master(float[] mixed, float level)
    {
        const float top = 30000f;
        double power = 0;
        foreach (float sample in mixed)
        {
            power += sample * sample;
        }

        short[] loop = new short[mixed.Length];
        float quiet = (float)Math.Sqrt(power / Math.Max(1, mixed.Length));
        if (quiet < 1e-6f)
        {
            return loop;
        }

        // A soft clip gives back less than it is given, so the gain is corrected until the level is right.
        float gain = level / top / quiet;
        for (int pass = 0; pass < 8; pass++)
        {
            double got = 0;
            for (int i = 0; i < mixed.Length; i += 4)
            {
                float clipped = MathF.Tanh(mixed[i] * gain);
                got += clipped * clipped;
            }

            float reached = (float)Math.Sqrt(got / ((mixed.Length + 3) / 4)) * top;
            gain *= MathF.Min(2f, level / MathF.Max(reached, 1f));
        }

        for (int i = 0; i < mixed.Length; i++)
        {
            loop[i] = (short)(MathF.Tanh(mixed[i] * gain) * top);
        }

        return loop;
    }

    /// <summary>
    /// A guitar amplifier for a loop, in place: the lows are thinned, the signal is clipped twice (the second
    /// time a little lopsided, as a valve does), and the speaker lets nothing harsh out. The filters are run
    /// over the end of the loop first, so the start of it follows on from the end.
    /// </summary>
    /// <param name="signal">The strings, replaced by what comes out of the speaker.</param>
    /// <param name="drive">How hard it is pushed.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="tightHertz">What is thinned before the clip, in hertz. 0 for none.</param>
    /// <param name="cabinetHertz">The speaker: nothing above this comes out of it.</param>
    public static void Overdrive(float[] signal, float drive, int sampleRate, float tightHertz, float cabinetHertz = CabinetHertz)
    {
        int length = signal.Length, warm = Math.Min(length, sampleRate / 4);
        float keep = 1f - MathF.Exp(-MathF.Tau * cabinetHertz / sampleRate), thin = tightHertz > 0f ? 1f - MathF.Exp(-MathF.Tau * tightHertz / sampleRate) : 0f;
        float low = 0f, first = 0f, second = 0f, lean = MathF.Tanh(0.12f);

        // A lopsided clip leaves the wave sitting off centre while a note sounds. Centred again after the speaker, slowly.
        float centre = 1f - MathF.Exp(-MathF.Tau * 25f / sampleRate), off = 0f;
        for (int i = length - warm; i < length * 2; i++)
        {
            // Each sample is read before it is written over, the end of the loop twice: once to warm the filters.
            float sample = signal[i % length];
            low += thin * (sample - low);
            float clipped = MathF.Tanh((sample - low) * drive);
            clipped = (MathF.Tanh(clipped * 1.3f + 0.12f) - lean) * 0.9f;
            first += keep * (clipped - first);
            second += keep * (first - second);
            off += centre * (second - off);
            if (i >= length)
            {
                signal[i - length] = second - off;
            }
        }
    }

    /// <summary>An echo for a loop, in place: what was played comes back later and quieter, and again, round the end of the loop.</summary>
    private static void Echo(float[] signal, int delay, float amount)
    {
        if (delay <= 0 || delay >= signal.Length)
        {
            return;
        }

        // Twice round: the first pass carries the end of the loop's echoes over its start.
        float[] dry = (float[])signal.Clone();
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < signal.Length; i++)
            {
                int from = i - delay;
                signal[i] = dry[i] + amount * signal[from < 0 ? from + signal.Length : from];
            }
        }
    }

    /// <summary>
    /// The share of a loop's beats on which one of these voices strikes a drum: a thump that falls in pitch,
    /// or a loud burst of noise. For the themes written before the band, whose drums are plain voices.
    /// </summary>
    private static float DrumBeatShare(IReadOnlyList<SynthVoice> voices, float beatSeconds, int beats)
    {
        bool[] struck = new bool[beats];
        for (int i = 0; i < voices.Count; i++)
        {
            SynthVoice voice = voices[i];
            bool drum = voice.Sustain == 0f && ((voice.Wave == Waveform.Sine && voice.Sweep < 0.9f && voice.Volume >= 0.4f)
                || (voice.Wave == Waveform.Noise && voice.Volume >= 0.2f && voice.Decay >= 0.07f));
            int beat = (int)MathF.Floor(voice.Delay / beatSeconds + 0.01f);
            if (drum && beat >= 0 && beat < beats)
            {
                struck[beat] = true;
            }
        }

        return struck.Count(hit => hit) / (float)beats;
    }
}
