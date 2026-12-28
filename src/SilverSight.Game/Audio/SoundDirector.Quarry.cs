using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What QUARRY is heard by (R48): a helicopter's rotor, and a launcher. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A helicopter's rotor: a fast heavy beat over the whine of its engine. A loop.</summary>
    public const string Rotor = "loop_rotor";

    /// <summary>One that has been hit, on its way down: a howl, falling.</summary>
    public const string RotorFails = "rotor_fails";

    /// <summary>One knuckle on a microphone: Mr Pemberton, being clear.</summary>
    public const string RadioTap = "radio_tap";

    /// <summary>The loop. A first guess, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> QuarryLoops { get; } =
    [
        new LoopPreset(Rotor, 2f) { Tones = [(62f, 0.4f), (124f, 0.14f), (930f, 0.025f)], Noise = 0.8f, NoiseLowpass = 480f, Swells = 22, SwellDepth = 0.8f, Volume = 0.8f },
    ];

    /// <summary>The launcher, and the howl.</summary>
    public static IReadOnlyList<SfxPreset> Quarry { get; } =
    [
        // A thump as it leaves the tube, then a long tearing rush going away.
        new SfxPreset(GunShot("anvil"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 1f, Attack = 0.0005f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.6f, Volume = 1f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 0.5f, Volume = 0.7f, Delay = 0.04f, Attack = 0.02f, Decay = 0.3f, Sustain = 0.4f, Hold = 0.25f, Release = 0.6f, Lowpass = 1700f },
        ])
        { TailSeconds = 0.6f, TailAmount = 0.4f, Volume = 1.8f },

        new SfxPreset(RadioTap,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 420f, Sweep = 0.7f, Volume = 0.8f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.6f, Attack = 0.001f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2600f },
        ])
        { Volume = 0.9f },

        new SfxPreset(RotorFails,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 620f, Sweep = 0.35f, Volume = 0.5f, Attack = 0.03f, Decay = 0.3f, Sustain = 0.8f, Hold = 1.4f, Release = 0.4f, Lowpass = 1800f, VibratoRate = 13f, VibratoDepth = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 0.6f, Attack = 0.03f, Decay = 0.3f, Sustain = 0.6f, Hold = 1.4f, Release = 0.4f, Lowpass = 800f },
        ])
        { Volume = 1f, TailSeconds = 0.6f, TailAmount = 0.3f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far a rotor is heard, its loudness at its nearest, and how far one failing is heard. First guesses.</summary>
    public const float RotorMetres = 130f, RotorVolume = 0.85f, RotorFailsMetres = 160f;

    private float _rotor;

    private void LoadQuarry()
    {
        foreach (SfxPreset preset in Sounds.Quarry)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.QuarryLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplyQuarryEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.RadioTap)
            {
                _player.Play(Sounds.RadioTap, 0.8f);
            }

            if (simEvent.Kind == SimEventKind.Helicopter && simEvent.Detail == (int)HelicopterStage.Falling)
            {
                Placed(sim, Sounds.RotorFails, simEvent.Position, RotorFailsMetres);
            }
        }
    }

    /// <summary>How loud the helicopters in the air are to somebody, 0 to 1: the loudest of them.</summary>
    public static float RotorNearness(GameSim sim, N.Vector3 ear)
    {
        float most = 0f;
        for (int i = 0; i < sim.Level.Def.Helicopters.Count; i++)
        {
            if (sim.HelicopterDoing(i) is HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Leaving)
            {
                float near = Nearness(N.Vector3.Distance(ear, sim.HelicopterAt(i)), RotorMetres);
                most = MathF.Max(most, near * near);
            }
        }

        return most;
    }

    private void UpdateQuarry(GameSim sim, float frameSeconds)
    {
        float rotor = RotorNearness(sim, sim.Player.Position) * RotorVolume;
        _rotor += (rotor - _rotor) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.Rotor, _rotor * _duck);
    }

    private void HushQuarry()
    {
        _rotor = 0f;
        _player.SetLoop(Sounds.Rotor, 0f);
    }
}
