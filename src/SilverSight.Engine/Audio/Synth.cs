using System.Buffers.Binary;

namespace SilverSight.Engine.Audio;

/// <summary>
/// Renders <see cref="SfxPreset"/>s to 16-bit mono PCM. Pure and repeatable (noise uses a fixed seed), so
/// sounds can be rendered once at load and tested without an audio device.
/// </summary>
/// <remarks>
/// The oscillator and envelope are copied from PolyGunner (BRIEF §2). New here: a room tail, a muffled copy
/// for sounds heard through a door, and a WAV writer so the sounds can be listened to outside the game.
/// </remarks>
public static class Synth
{
    /// <summary>
    /// Output rate. Low on purpose: slightly crushed samples are part of the period sound (BRIEF §12), and
    /// buffers stay small.
    /// </summary>
    public const int DefaultSampleRate = 22050;

    // Delay times of the tail's echoes in seconds, chosen not to line up with each other.
    private static readonly float[] TailDelays = [0.0297f, 0.0371f, 0.0411f, 0.0437f];

    /// <summary>Renders a preset to mono samples.</summary>
    /// <param name="preset">Sound to render.</param>
    /// <param name="sampleRate">Samples per second.</param>
    public static short[] Render(SfxPreset preset, int sampleRate = DefaultSampleRate)
    {
        int length = Math.Max(1, (int)MathF.Ceiling(preset.DurationSeconds * sampleRate));
        float[] mix = new float[length];

        for (int i = 0; i < preset.Voices.Count; i++)
        {
            RenderVoice(preset.Voices[i], mix, sampleRate, seed: 0x5EED + (i * 7919), wrap: false);
        }

        if (preset.TailSeconds > 0f)
        {
            AddTail(mix, sampleRate, preset.TailSeconds, preset.TailAmount);
        }

        return ToPcm(mix, preset.Volume, preset.BitDepth);
    }

    /// <summary>
    /// Adds voices into a buffer that is a loop: a voice still sounding at the end of the buffer carries on
    /// from its start, so a piece of music repeats without a cut note. Nothing is clipped or scaled; the
    /// caller mixes and limits. A voice longer than the loop laps it.
    /// </summary>
    /// <param name="voices">The voices, each with its own delay from the start of the loop.</param>
    /// <param name="loop">The loop to add them to. Its length is the loop's length.</param>
    /// <param name="sampleRate">Samples per second.</param>
    public static void MixLoop(IReadOnlyList<SynthVoice> voices, float[] loop, int sampleRate = DefaultSampleRate)
    {
        if (loop.Length == 0)
        {
            return;
        }

        for (int i = 0; i < voices.Count; i++)
        {
            RenderVoice(voices[i], loop, sampleRate, seed: 0x5EED + (i * 7919), wrap: true);
        }
    }

    /// <summary>Envelope level (0..1) of <paramref name="voice"/> at <paramref name="time"/> seconds from the sound's start.</summary>
    public static float Envelope(SynthVoice voice, float time)
    {
        float t = time - voice.Delay;
        if (t < 0f)
        {
            return 0f;
        }

        if (t < voice.Attack)
        {
            return t / voice.Attack;
        }

        t -= voice.Attack;
        if (t < voice.Decay)
        {
            return 1f - ((1f - voice.Sustain) * (t / voice.Decay));
        }

        t -= voice.Decay;
        if (t < voice.Hold)
        {
            return voice.Sustain;
        }

        t -= voice.Hold;
        if (t < voice.Release)
        {
            return voice.Sustain * (1f - (t / voice.Release));
        }

        return 0f;
    }

    /// <summary>
    /// A duller copy of a sound, as heard through a shut door: the highs are filtered off and it is quieter.
    /// </summary>
    /// <param name="samples">The clear sound.</param>
    /// <param name="sampleRate">Its sample rate.</param>
    /// <param name="cutoffHz">Frequencies above this are rolled off.</param>
    public static short[] Muffle(short[] samples, int sampleRate = DefaultSampleRate, float cutoffHz = 700f)
    {
        float blend = 1f - MathF.Exp(-MathF.Tau * cutoffHz / sampleRate);
        short[] muffled = new short[samples.Length];
        float first = 0f, second = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            // Two passes of the same gentle filter make a steeper roll-off.
            first += (samples[i] - first) * blend;
            second += (first - second) * blend;
            muffled[i] = (short)Math.Clamp(second, short.MinValue, short.MaxValue);
        }

        return muffled;
    }

    /// <summary>Samples as the bytes MonoGame's sound effect wants: 16-bit, little-endian.</summary>
    public static byte[] ToBytes(short[] samples)
    {
        byte[] bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), samples[i]);
        }

        return bytes;
    }

    /// <summary>Writes samples as a mono 16-bit WAV file, creating its folder if needed.</summary>
    public static void SaveWav(string path, short[] samples, int sampleRate = DefaultSampleRate)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using FileStream file = File.Create(path);
        using BinaryWriter writer = new(file);
        int dataBytes = samples.Length * 2;
        writer.Write("RIFF"u8);
        writer.Write(36 + dataBytes);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataBytes);
        writer.Write(ToBytes(samples));
    }

    /// <summary>
    /// Adds a room tail: a few echoes that feed back on themselves and die away over the given time.
    /// </summary>
    private static void AddTail(float[] mix, int sampleRate, float tailSeconds, float amount)
    {
        float[] dry = (float[])mix.Clone();
        foreach (float delaySeconds in TailDelays)
        {
            int delay = Math.Max(1, (int)(delaySeconds * sampleRate));

            // Feedback chosen so each echo train has fallen by 60 dB at the end of the tail.
            float feedback = MathF.Pow(0.001f, delaySeconds / MathF.Max(tailSeconds, 0.01f));
            float[] wet = new float[mix.Length];
            float damp = 0f;
            for (int i = delay; i < mix.Length; i++)
            {
                // Each trip round loses a little brightness, as a real room's echo does.
                damp += (wet[i - delay] - damp) * 0.55f;
                wet[i] = dry[i - delay] + damp * feedback;
                mix[i] += wet[i] * amount / TailDelays.Length;
            }
        }
    }

    private static void RenderVoice(SynthVoice voice, float[] mix, int sampleRate, int seed, bool wrap)
    {
        int start = (int)(voice.Delay * sampleRate);
        int last = (int)MathF.Ceiling(voice.EndSeconds * sampleRate);
        int end = wrap ? last : Math.Min(mix.Length, last);
        float envelopeSeconds = MathF.Max(voice.EnvelopeSeconds, 1e-4f);
        float lowpass = voice.Lowpass > 0f ? 1f - MathF.Exp(-MathF.Tau * voice.Lowpass / sampleRate) : 1f;
        float highpass = voice.Highpass > 0f ? 1f - MathF.Exp(-MathF.Tau * voice.Highpass / sampleRate) : 0f;

        // Driven, the wave is pushed into a soft clip and brought back to the level it had, so a voice is
        // no louder for it at its peak, only fuller.
        bool driven = voice.Drive > 0f;
        float driveLevel = driven ? 1f / MathF.Tanh(voice.Drive) : 1f;
        bool glides = voice.GlideSeconds > 0f && voice.Glide > 0f && voice.Glide != 1f;

        uint noiseState = (uint)seed | 1u;
        float noiseValue = 0f;
        float phase = 0f;
        float filtered = 0f;
        float low = 0f;
        int at = mix.Length > 0 ? start % mix.Length : 0;

        for (int i = start; i < end; i++)
        {
            float time = i / (float)sampleRate;
            float local = time - voice.Delay;

            // The sweep is a ratio: a negative one has no power, and would turn the whole mix to nothing
            // (it did: SHIPYARD's thunder was silent for it). Anything not above zero means no sweep.
            // A sweep of exactly one is no sweep either, and is spared the arithmetic.
            float frequency = voice.Sweep > 0f && voice.Sweep != 1f ? voice.Frequency * MathF.Pow(voice.Sweep, local / envelopeSeconds) : voice.Frequency;
            if (glides && local < voice.GlideSeconds)
            {
                // A bent note: it starts off its pitch and arrives, quickly at first and then easing in.
                float left = 1f - (local / voice.GlideSeconds);
                frequency *= MathF.Pow(voice.Glide, left * left);
            }

            if (voice.VibratoRate > 0f)
            {
                float depth = voice.VibratoDelay > 0f ? voice.VibratoDepth * Math.Clamp(local / voice.VibratoDelay, 0f, 1f) : voice.VibratoDepth;
                frequency *= 1f + (depth * MathF.Sin(MathF.Tau * voice.VibratoRate * local));
            }

            float previousPhase = phase;
            phase += frequency / sampleRate;
            phase -= MathF.Floor(phase);

            float sample;
            switch (voice.Wave)
            {
                case Waveform.Square:
                    sample = phase < voice.Duty ? 1f : -1f;
                    break;
                case Waveform.Triangle:
                    sample = phase < 0.5f ? (4f * phase) - 1f : 3f - (4f * phase);
                    break;
                case Waveform.Saw:
                    sample = (2f * phase) - 1f;
                    break;
                case Waveform.Sine:
                    sample = MathF.Sin(MathF.Tau * phase);
                    break;
                default:
                    // New random level each time the phase wraps: noise "pitched" by the frequency.
                    if (phase < previousPhase || i == start)
                    {
                        noiseState ^= noiseState << 13;
                        noiseState ^= noiseState >> 17;
                        noiseState ^= noiseState << 5;
                        noiseValue = ((noiseState >> 8) / 8388608f) - 1f;
                    }

                    sample = noiseValue;
                    break;
            }

            filtered += (sample - filtered) * lowpass;
            float shaped = filtered;
            if (highpass > 0f)
            {
                // What is left when the slow part of the wave is taken away.
                low += (shaped - low) * highpass;
                shaped -= low;
            }

            if (driven)
            {
                shaped = MathF.Tanh(shaped * voice.Drive) * driveLevel;
            }

            float value = shaped * voice.Volume * Envelope(voice, time);
            mix[at] += value;
            if (++at == mix.Length)
            {
                // Only a wrapped voice gets here: an unwrapped one stops at the end of the mix.
                at = 0;
            }
        }
    }

    private static short[] ToPcm(float[] mix, float volume, int bitDepth)
    {
        int bits = Math.Clamp(bitDepth, 2, 16);
        float levels = (1 << (bits - 1)) - 1;

        short[] pcm = new short[mix.Length];
        for (int i = 0; i < mix.Length; i++)
        {
            // Soft clip so stacked layers saturate gently instead of wrapping.
            float value = MathF.Tanh(mix[i] * volume);
            if (bits < 16)
            {
                value = MathF.Round(value * levels) / levels;
            }

            pcm[i] = (short)Math.Clamp(value * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return pcm;
    }
}
