namespace SilverSight.Engine.Audio;

/// <summary>Oscillator shapes for the synth.</summary>
public enum Waveform
{
    /// <summary>Pulse wave; <see cref="SynthVoice.Duty"/> sets the width (0.5 = square).</summary>
    Square,
    /// <summary>Triangle wave: soft and hollow.</summary>
    Triangle,
    /// <summary>Sawtooth: bright and buzzy.</summary>
    Saw,
    /// <summary>Sine: pure tone, good for thumps.</summary>
    Sine,
    /// <summary>Sample-and-hold noise; <see cref="SynthVoice.Frequency"/> sets how often it changes (pitch of the hiss).</summary>
    Noise,
}

/// <summary>
/// One oscillator with an envelope, pitch sweep, vibrato and a low-pass filter.
/// A sound effect layers one or more of these.
/// </summary>
/// <remarks>
/// Copied from PolyGunner (BRIEF §2). Envelope: silence for <see cref="Delay"/>, rise over <see cref="Attack"/>,
/// fall to <see cref="Sustain"/> over <see cref="Decay"/>, stay for <see cref="Hold"/>, then fade out over
/// <see cref="Release"/>. The pitch sweeps exponentially from <see cref="Frequency"/> to
/// <see cref="Frequency"/> × <see cref="Sweep"/> across the whole envelope.
/// </remarks>
public sealed record SynthVoice
{
    /// <summary>Shape of the wave.</summary>
    public Waveform Wave { get; init; } = Waveform.Square;

    /// <summary>Starting pitch in Hz.</summary>
    public float Frequency { get; init; } = 440f;

    /// <summary>End pitch as a multiple of the start (1 = no sweep, 0.25 = two octaves down).</summary>
    public float Sweep { get; init; } = 1f;

    /// <summary>Pulse width for <see cref="Waveform.Square"/> (0..1).</summary>
    public float Duty { get; init; } = 0.5f;

    /// <summary>Peak level of this layer (0..1).</summary>
    public float Volume { get; init; } = 1f;

    /// <summary>Seconds of silence before it starts.</summary>
    public float Delay { get; init; }

    /// <summary>Seconds to rise to full level.</summary>
    public float Attack { get; init; } = 0.002f;

    /// <summary>Seconds to fall from full level to <see cref="Sustain"/>.</summary>
    public float Decay { get; init; } = 0.05f;

    /// <summary>Level held after the decay, as a fraction of the peak.</summary>
    public float Sustain { get; init; } = 0.6f;

    /// <summary>Seconds held at <see cref="Sustain"/>.</summary>
    public float Hold { get; init; } = 0.05f;

    /// <summary>Seconds to fade out.</summary>
    public float Release { get; init; } = 0.08f;

    /// <summary>Vibrato rate in Hz (0 = off).</summary>
    public float VibratoRate { get; init; }

    /// <summary>Vibrato depth as a fraction of the pitch (0.05 = ±5%).</summary>
    public float VibratoDepth { get; init; }

    /// <summary>One-pole low-pass cutoff in Hz (0 = off). Softens harsh square and noise layers.</summary>
    public float Lowpass { get; init; }

    /// <summary>
    /// One-pole high-pass cutoff in Hz (0 = off), after the low-pass. Takes the body out of noise, which is
    /// what makes a cymbal or the crack of a snare and not a thud.
    /// </summary>
    public float Highpass { get; init; }

    /// <summary>
    /// How hard the wave is pushed into a soft clip (0 = off), after the filters and before the envelope.
    /// The peak level stays what <see cref="Volume"/> says: a driven voice is fuller, not louder at its top.
    /// </summary>
    public float Drive { get; init; }

    /// <summary>
    /// The pitch a note starts at, as a multiple of <see cref="Frequency"/>, when <see cref="GlideSeconds"/>
    /// is above zero (1 = no glide; 0.944 = a semitone under). A bent string, or a drum's skin settling.
    /// </summary>
    public float Glide { get; init; } = 1f;

    /// <summary>Seconds the pitch takes to arrive from <see cref="Glide"/> (0 = off).</summary>
    public float GlideSeconds { get; init; }

    /// <summary>Seconds over which the vibrato comes in from nothing (0 = at full depth from the start).</summary>
    public float VibratoDelay { get; init; }

    /// <summary>Envelope length in seconds, not counting <see cref="Delay"/>.</summary>
    public float EnvelopeSeconds => Attack + Decay + Hold + Release;

    /// <summary>When this layer falls silent, from the start of the sound.</summary>
    public float EndSeconds => Delay + EnvelopeSeconds;
}

/// <summary>A named sound effect made of layered <see cref="SynthVoice"/>s.</summary>
/// <param name="Name">Name it is played by.</param>
/// <param name="Voices">Layers, mixed together.</param>
public sealed record SfxPreset(string Name, IReadOnlyList<SynthVoice> Voices)
{
    /// <summary>Overall level after mixing.</summary>
    public float Volume { get; init; } = 0.8f;

    /// <summary>Bits kept per sample for a crunchy sound (16 = clean). Applied after mixing.</summary>
    public int BitDepth { get; init; } = 16;

    /// <summary>
    /// Seconds of room tail added after the dry sound: the echo that makes a gunshot sound like it happened
    /// somewhere (BRIEF §12). 0 for a dry sound, such as a silenced shot or a click.
    /// </summary>
    public float TailSeconds { get; init; }

    /// <summary>How loud the tail is against the dry sound, 0 to 1.</summary>
    public float TailAmount { get; init; } = 0.35f;

    /// <summary>Length of the dry sound in seconds: when the last layer ends.</summary>
    public float DrySeconds => Voices.Count == 0 ? 0f : Voices.Max(v => v.EndSeconds);

    /// <summary>Total length in seconds, tail included.</summary>
    public float DurationSeconds => DrySeconds + TailSeconds;
}
