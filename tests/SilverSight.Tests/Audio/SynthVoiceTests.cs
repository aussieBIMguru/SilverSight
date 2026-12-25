using SilverSight.Engine.Audio;

namespace SilverSight.Tests.Audio;

/// <summary>
/// What R35 added to a synth voice for the score (a high-pass, a drive, a glide into the note, a vibrato
/// that comes in late, and voices mixed into a loop that wraps), and that none of it changes a voice that
/// does not ask for it. Measured; nobody has heard these.
/// </summary>
public sealed class SynthVoiceTests
{
    private const int Rate = Synth.DefaultSampleRate;

    private static float[] Loop(SynthVoice voice, float seconds = 1f)
    {
        float[] loop = new float[(int)(seconds * Rate)];
        Synth.MixLoop([voice], loop, Rate);
        return loop;
    }

    private static double Level(ReadOnlySpan<float> samples)
    {
        double sum = 0;
        foreach (float sample in samples)
        {
            sum += sample * sample;
        }

        return Math.Sqrt(sum / Math.Max(1, samples.Length));
    }

    /// <summary>How often the wave crosses zero going up, a second: its pitch, for a plain tone.</summary>
    private static double Pitch(ReadOnlySpan<float> samples)
    {
        int crossings = 0;
        for (int i = 1; i < samples.Length; i++)
        {
            crossings += samples[i - 1] < 0f && samples[i] >= 0f ? 1 : 0;
        }

        return crossings * (double)Rate / samples.Length;
    }

    /// <summary>The voice as the synth rendered it before R35, kept here to compare against.</summary>
    private static float[] AsBefore(SynthVoice voice, int length, int seed)
    {
        float[] mix = new float[length];
        int start = (int)(voice.Delay * Rate), end = Math.Min(mix.Length, (int)MathF.Ceiling(voice.EndSeconds * Rate));
        float envelopeSeconds = MathF.Max(voice.EnvelopeSeconds, 1e-4f);
        float lowpass = voice.Lowpass > 0f ? 1f - MathF.Exp(-MathF.Tau * voice.Lowpass / Rate) : 1f;
        uint noiseState = (uint)seed | 1u;
        float noiseValue = 0f, phase = 0f, filtered = 0f;
        for (int i = start; i < end; i++)
        {
            float time = i / (float)Rate, local = time - voice.Delay;
            float frequency = voice.Sweep > 0f ? voice.Frequency * MathF.Pow(voice.Sweep, local / envelopeSeconds) : voice.Frequency;
            if (voice.VibratoRate > 0f)
            {
                frequency *= 1f + (voice.VibratoDepth * MathF.Sin(MathF.Tau * voice.VibratoRate * local));
            }

            float previousPhase = phase;
            phase += frequency / Rate;
            phase -= MathF.Floor(phase);
            float sample;
            switch (voice.Wave)
            {
                case Waveform.Square: sample = phase < voice.Duty ? 1f : -1f; break;
                case Waveform.Triangle: sample = phase < 0.5f ? (4f * phase) - 1f : 3f - (4f * phase); break;
                case Waveform.Saw: sample = (2f * phase) - 1f; break;
                case Waveform.Sine: sample = MathF.Sin(MathF.Tau * phase); break;
                default:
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
            mix[i] += filtered * voice.Volume * Synth.Envelope(voice, time);
        }

        return mix;
    }

    [Fact]
    public void AVoiceThatAsksForNothingNew_IsRenderedSampleForSampleAsItWasBefore()
    {
        SynthVoice[] voices =
        [
            new() { Wave = Waveform.Square, Frequency = 330f, Duty = 0.3f, Lowpass = 1800f, Hold = 0.2f },
            new() { Wave = Waveform.Triangle, Frequency = 110f, Sweep = 0.5f, Delay = 0.05f, Hold = 0.3f },
            new() { Wave = Waveform.Saw, Frequency = 220f, VibratoRate = 5.5f, VibratoDepth = 0.01f, Lowpass = 900f, Hold = 0.4f },
            new() { Wave = Waveform.Sine, Frequency = 125f, Sweep = 0.35f, Decay = 0.13f, Sustain = 0f, Hold = 0f },
            new() { Wave = Waveform.Noise, Frequency = 5200f, Lowpass = 3600f, Decay = 0.11f, Sustain = 0f },
            new() { Wave = Waveform.Sine, Frequency = 440f, Sweep = -1f, Hold = 0.1f },
        ];

        // The synth mixes the voices of a preset, each with a seed of its own: 0x5EED and 7919 a voice.
        for (int i = 0; i < voices.Length; i++)
        {
            SynthVoice[] padded = [.. Enumerable.Repeat(new SynthVoice { Volume = 0f }, i), voices[i]];
            float[] now = new float[Rate];
            Synth.MixLoop(padded, now, Rate);
            Assert.Equal(AsBefore(voices[i], Rate, 0x5EED + (i * 7919)), now);
        }

        // And a whole preset comes out as it did: the same samples, pressed and tailed the same way.
        SfxPreset preset = new("old", voices) { TailSeconds = 0.3f };
        short[] rendered = Synth.Render(preset);
        float[] sum = new float[(int)MathF.Ceiling(preset.DrySeconds * Rate)];
        for (int i = 0; i < voices.Length; i++)
        {
            float[] one = AsBefore(voices[i], sum.Length, 0x5EED + (i * 7919));
            for (int at = 0; at < sum.Length; at++)
            {
                sum[at] += one[at];
            }
        }

        // Before the tail begins to be heard, a sample is the mix pressed through the soft clip and nothing else.
        int early = (int)(0.02f * Rate);
        for (int at = 0; at < early; at++)
        {
            Assert.Equal((short)Math.Clamp(MathF.Tanh(sum[at] * preset.Volume) * short.MaxValue, short.MinValue, short.MaxValue), rendered[at]);
        }
    }

    [Fact]
    public void AHighPass_TakesTheBodyOutOfNoise_AndLeavesTheHiss()
    {
        SynthVoice noise = new() { Wave = Waveform.Noise, Frequency = 2500f, Attack = 0.001f, Decay = 0.01f, Sustain = 1f, Hold = 0.8f, Release = 0.01f };
        float[] full = Loop(noise), thin = Loop(noise with { Highpass = 6000f });

        // Brightness as the synth's own tests have it: how often the wave crosses zero.
        Assert.True(Pitch(thin) > Pitch(full) * 1.2, $"{Pitch(full):0} then {Pitch(thin):0}");
        Assert.True(Level(thin) < Level(full));
        Assert.True(Level(thin) > Level(full) * 0.05, $"the hiss should be left: {Level(full)} then {Level(thin)}");

        // A low tone hardly gets through it at all.
        SynthVoice low = new() { Wave = Waveform.Sine, Frequency = 80f, Attack = 0.001f, Decay = 0.01f, Sustain = 1f, Hold = 0.8f, Release = 0.01f };
        Assert.True(Level(Loop(low with { Highpass = 6000f })) < Level(Loop(low)) * 0.05);
    }

    [Fact]
    public void Drive_MakesAVoiceFuller_AndNoLouderAtItsPeak()
    {
        SynthVoice tone = new() { Wave = Waveform.Sine, Frequency = 110f, Volume = 0.5f, Attack = 0.001f, Decay = 0.01f, Sustain = 1f, Hold = 0.8f, Release = 0.01f };
        float[] clean = Loop(tone), driven = Loop(tone with { Drive = 4f });

        Assert.InRange(driven.Max(MathF.Abs), 0.49f, 0.5001f);
        Assert.InRange(clean.Max(MathF.Abs), 0.49f, 0.5001f);
        Assert.True(Level(driven) > Level(clean) * 1.15, $"{Level(clean)} then {Level(driven)}");
        Assert.Equal(Pitch(clean), Pitch(driven), 0);
    }

    [Fact]
    public void AGlide_StartsANoteOffItsPitch_AndBringsItHome()
    {
        // A semitone and a bit under, arriving in a tenth of a second.
        SynthVoice note = new() { Wave = Waveform.Sine, Frequency = 880f, Attack = 0.001f, Decay = 0.01f, Sustain = 1f, Hold = 0.8f, Release = 0.01f, Glide = 0.89f, GlideSeconds = 0.1f };
        float[] bent = Loop(note);

        double first = Pitch(bent.AsSpan(0, Rate / 20)), later = Pitch(bent.AsSpan(Rate / 2, Rate / 5));
        Assert.InRange(first, 880 * 0.86, 880 * 0.965);
        Assert.InRange(later, 870, 890);

        // No glide asked for, or no time given to it: the note is where it was written from the start.
        float[] plain = Loop(note with { GlideSeconds = 0f });
        Assert.InRange(Pitch(plain.AsSpan(0, Rate / 20)), 858, 910);
    }

    [Fact]
    public void AVibratoWithADelay_ComesInFromNothing()
    {
        SynthVoice held = new() { Wave = Waveform.Sine, Frequency = 440f, Attack = 0.001f, Decay = 0.01f, Sustain = 1f, Hold = 0.9f, Release = 0.01f, VibratoRate = 6f, VibratoDepth = 0.05f };
        float[] atOnce = Loop(held), late = Loop(held with { VibratoDelay = 0.6f }), none = Loop(held with { VibratoRate = 0f });

        // In the first tenth of a second the late one is all but the steady tone; the other has already wandered from it.
        static double Apart(float[] one, float[] other, int from, int to)
        {
            double sum = 0;
            for (int i = from; i < to; i++)
            {
                sum += Math.Abs(one[i] - other[i]);
            }

            return sum / (to - from);
        }

        Assert.True(Apart(late, none, 0, Rate / 10) < Apart(atOnce, none, 0, Rate / 10) * 0.5);
        Assert.True(Apart(late, none, Rate * 7 / 10, Rate * 9 / 10) > 0.2, "by the end it trembles in full");
    }

    [Fact]
    public void AVoiceMixedIntoALoop_CarriesOnFromItsStart_WhereRenderWouldCutIt()
    {
        // A note that starts a tenth of a second before the end of a one-second loop and lasts half a second.
        SynthVoice late = new() { Wave = Waveform.Sine, Frequency = 220f, Delay = 0.9f, Attack = 0.01f, Decay = 0.01f, Sustain = 1f, Hold = 0.4f, Release = 0.08f };
        float[] loop = Loop(late);

        Assert.True(Level(loop.AsSpan(0, Rate * 3 / 10)) > 0.5, "its tail should be at the start of the loop");
        Assert.Equal(0d, Level(loop.AsSpan(Rate * 6 / 10, Rate * 2 / 10)));
        Assert.True(Level(loop.AsSpan(Rate * 95 / 100)) > 0.5);

        // The wave runs on across the seam: no jump between the last sample and the first.
        Assert.True(MathF.Abs(loop[0] - loop[^1]) < 0.1f);

        // Nothing is scaled or clipped: two voices are the sum of each alone.
        float[] both = new float[Rate];
        SynthVoice other = late with { Frequency = 330f, Delay = 0.2f };
        Synth.MixLoop([late, other], both, Rate);
        float[] second = new float[Rate];
        Synth.MixLoop([new SynthVoice { Volume = 0f }, other], second, Rate);
        Assert.Equal(loop[100] + second[100], both[100], 5);
        Assert.Equal(loop[Rate / 4] + second[Rate / 4], both[Rate / 4], 5);
    }
}
