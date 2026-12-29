using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;

namespace SilverSight.Game.Audio;

// What UNDERWORKS is heard by (R50): a man falling a long way. It belongs to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A man falling off a rope into the dark: a long cry that drops in pitch and dies away, never landing (Gavin, 29 Dec 2026: "screaming the full way down until they fade out").</summary>
    public const string FallScream = "fall_scream";

    /// <summary>The scream. Heard by Gavin on 29 Dec 2026: "a bit too loud but about right otherwise", so its volume came down from 0.9.</summary>
    public static IReadOnlyList<SfxPreset> Underworks { get; } =
    [
        new SfxPreset(FallScream,
        [
            // A throat: a reedy note with a wide shake in it, sliding down and going duller and quieter all the way.
            new SynthVoice { Wave = Waveform.Saw, Frequency = 520f, Sweep = 0.72f, Volume = 0.6f, Attack = 0.04f, Decay = 2.6f, Sustain = 0.12f, Hold = 0.1f, Release = 0.6f, VibratoRate = 7f, VibratoDepth = 0.5f, Lowpass = 1700f, Highpass = 260f, Drive = 1.4f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.28f, Frequency = 524f, Sweep = 0.715f, Volume = 0.3f, Attack = 0.06f, Decay = 2.4f, Sustain = 0.1f, Hold = 0.1f, Release = 0.6f, VibratoRate = 6.2f, VibratoDepth = 0.7f, Lowpass = 2300f, Highpass = 500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.16f, Attack = 0.05f, Decay = 1.8f, Sustain = 0.08f, Hold = 0.1f, Release = 0.6f, Lowpass = 2200f },
        ])
        { Volume = 0.55f, TailSeconds = 1.6f, TailAmount = 0.45f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far a man falling is heard, in metres: right across a cavern. A first guess.</summary>
    public const float FallScreamMetres = 90f;

    private void LoadUnderworks()
    {
        foreach (SfxPreset preset in Sounds.Underworks)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }
    }

    private void ApplyUnderworksEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.FallScream)
            {
                // No two men scream alike.
                Placed(sim, Sounds.FallScream, simEvent.Position, FallScreamMetres, pitch: (simEvent.Subject % 5 - 2) * 0.07f);
            }
        }
    }
}
