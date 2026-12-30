using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// What is heard in Act Two's ending and nowhere else (R59). All first guesses: rendered and measured, never heard.
public static partial class Sounds
{
    /// <summary>A television between two programmes: a burst of static, and the thump of it catching.</summary>
    public const string TvStatic = "tv_static";

    /// <summary>A man clearing his throat, not very loudly: two short rough breaths, the second longer.</summary>
    public const string ThroatClear = "throat_clear";

    /// <summary>One stroke of a pen, pressed hard.</summary>
    public const string PenStroke = "pen_stroke";

    private static readonly SfxPreset[] Epilogue =
    [
        new SfxPreset(TvStatic,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.55f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.75f, Hold = 0.26f, Release = 0.05f, Lowpass = 5200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 84f, Sweep = 0.6f, Volume = 0.4f, Delay = 0.3f, Attack = 0.002f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 0.55f },

        new SfxPreset(ThroatClear,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 118f, Sweep = 0.86f, Volume = 0.42f, Attack = 0.015f, Decay = 0.06f, Sustain = 0.4f, Hold = 0.05f, Release = 0.05f, Lowpass = 720f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1300f, Volume = 0.4f, Attack = 0.012f, Decay = 0.05f, Sustain = 0.3f, Hold = 0.04f, Release = 0.06f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 126f, Sweep = 0.72f, Volume = 0.5f, Delay = 0.34f, Attack = 0.02f, Decay = 0.12f, Sustain = 0.45f, Hold = 0.12f, Release = 0.1f, Lowpass = 640f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1100f, Volume = 0.5f, Delay = 0.33f, Attack = 0.02f, Decay = 0.12f, Sustain = 0.35f, Hold = 0.1f, Release = 0.12f, Lowpass = 820f },
        ])
        { Volume = 0.6f },

        new SfxPreset(PenStroke,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 0.8f, Volume = 0.35f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.6f, Hold = 0.16f, Release = 0.03f, Lowpass = 3000f },
        ])
        { Volume = 0.5f },
    ];
}
