using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// The closing credits' orchestra (R37): everything struck, rolled or blown past. The rest of the players,
// and what they are given to play, are in Music.Credits.cs.
public static partial class Music
{
    private sealed partial class Orchestra
    {
        /// <summary>A church bell, for the moments that matter: partials that do not agree.</summary>
        public void Bell(int note, float at, float loud)
        {
            foreach ((float times, float level, float ring) in ((float, float, float)[])[(0.5f, 0.6f, 3f), (1f, 1f, 2.4f), (1.19f, 0.5f, 1.8f), (2f, 0.45f, 1.2f), (2.74f, 0.3f, 0.7f)])
            {
                _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note) * times, Volume = loud * level * 0.7f, Delay = At(at), Attack = 0.002f, Decay = ring, Sustain = 0f, Hold = 0f, Release = 0.05f });
            }
        }

        public void Timpani(float at, int note, float loud)
        {
            _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = Hertz(note), Glide = 1.25f, GlideSeconds = 0.05f, Volume = loud, Delay = At(at), Attack = 0.002f, Decay = 0.42f, Sustain = 0f, Hold = 0f, Release = 0.05f, Drive = 1.6f });
            _voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = loud * 0.25f, Delay = At(at), Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1200f });
        }

        /// <summary>A timpani and a bass drum struck as one.</summary>
        public void Hit(float at, int note, float loud)
        {
            Timpani(at, note, loud);
            _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 46f, Glide = 2.6f, GlideSeconds = 0.09f, Volume = loud * 1.1f, Delay = At(at), Attack = 0.001f, Decay = 0.4f, Sustain = 0f, Hold = 0f, Release = 0.05f, Drive = 2f });
        }

        /// <summary>Written for a gunshot: a drum with a crack on the front of it.</summary>
        public void Shot(float at, float loud)
        {
            Hit(at, 38, loud * 0.8f);
            _voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 10500f, Volume = loud * 0.8f, Delay = At(at), Attack = 0.0008f, Decay = 0.11f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 5200f, Highpass = 700f, Drive = 2f });
        }

        /// <summary>Written for a blast: a drum that falls away under a roar.</summary>
        public void Boom(float at, float loud)
        {
            Hit(at, 38, loud);
            _voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 4000f, Volume = loud * 0.8f, Delay = At(at), Attack = 0.002f, Decay = 0.9f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 650f, Drive = 1.6f });
        }

        public void SideDrum(float at, float loud)
        {
            _voices.Add(new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = loud * 0.7f, Delay = At(at), Attack = 0.0008f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 5000f, Highpass = 900f });
            _voices.Add(new SynthVoice { Wave = Waveform.Sine, Frequency = 190f, Volume = loud * 0.4f, Delay = At(at), Attack = 0.0008f, Decay = 0.045f, Sustain = 0f, Hold = 0f, Release = 0.01f });
        }

        /// <summary>A roll on the side drum, growing.</summary>
        public void Roll(float at, float beats, float from, float to)
        {
            int strokes = (int)(beats * 8f);
            for (int i = 0; i < strokes; i++)
            {
                SideDrum(at + i / 8f, from + (to - from) * i / strokes);
            }
        }

        public void Tick(float at, float loud, float hertz) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Square, Frequency = hertz, Duty = 0.2f, Volume = loud, Delay = At(at), Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0.006f, Highpass = 400f,
        });

        public void Crash(float at, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 11000f, Volume = loud * 0.5f, Delay = At(at), Attack = 0.002f, Decay = 1.5f, Sustain = 0f, Hold = 0f, Release = 0.2f, Lowpass = 8000f, Highpass = 3200f,
        });

        /// <summary>A cymbal rolled up to a beat, and stopped there.</summary>
        public void Swell(float at, float beats, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 11000f, Volume = loud * 0.5f, Delay = At(at), Attack = At(beats) - 0.02f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 7000f, Highpass = 2500f,
        });

        /// <summary>Wings going by.</summary>
        public void Whoosh(float at, float beats, float loud) => _voices.Add(new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 8000f, Volume = loud, Delay = At(at), Attack = At(beats) * 0.35f, Decay = At(beats) * 0.6f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1700f, Highpass = 350f,
        });
    }
}
