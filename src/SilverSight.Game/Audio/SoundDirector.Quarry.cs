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

    /// <summary>One that has been hit, on its way down: its engine coughing and dying and its rotor slowing.</summary>
    public const string RotorFails = "rotor_fails";

    /// <summary>The launcher's sight with something in it, and with a lock.</summary>
    public const string LockSeeks = "lock_seeks", LockHeld = "lock_held";

    /// <summary>The gun in a helicopter's door: heavier than a rifle.</summary>
    public const string DoorGun = "door_gun";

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

        new SfxPreset(LockSeeks, [new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Volume = 0.35f, Attack = 0.002f, Decay = 0.01f, Sustain = 0.8f, Hold = 0.03f, Release = 0.02f, Lowpass = 3000f }]) { Volume = 0.5f },
        new SfxPreset(LockHeld, [new SynthVoice { Wave = Waveform.Square, Frequency = 1320f, Volume = 0.4f, Attack = 0.002f, Decay = 0.01f, Sustain = 0.9f, Hold = 0.06f, Release = 0.015f, Lowpass = 3600f }]) { Volume = 0.5f },
        new SfxPreset(DoorGun,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 1f, Attack = 0.0005f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 3200f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.5f, Volume = 0.9f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.03f },
        ])
        { Volume = 1.3f, TailSeconds = 0.4f, TailAmount = 0.35f },
        new SfxPreset(RotorFails, [.. EngineDying()]) { Volume = 1.15f, TailSeconds = 0.5f, TailAmount = 0.25f },
    ];

    /// <summary>
    /// A machine failing (Gavin, 28 Dec 2026: "the noise they make when going down is very dinky/doinky, needs to be more
    /// machine like, a rotor sputter and machine failure type noise"): a bang, blades that beat slower and slower and out of
    /// true, an engine that catches and misses, and metal grinding all the way down. Noise and low rough waves only: no tune in it.
    /// </summary>
    private static IEnumerable<SynthVoice> EngineDying()
    {
        yield return new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 1f, Attack = 0.001f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 1400f, Drive = 2f };

        // The blades: each beat a thud with air in it, and every other one lame.
        float at = 0.08f, gap = 0.075f;
        for (int beat = 0; beat < 20; beat++)
        {
            float loud = beat % 2 == 0 ? 1f : 0.55f;
            yield return new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.85f * loud, Delay = at, Attack = 0.008f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 420f, Drive = 2f };
            yield return new SynthVoice { Wave = Waveform.Sine, Frequency = 66f, Sweep = 0.6f, Volume = 0.7f * loud, Delay = at, Attack = 0.005f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.03f };
            at += gap * (beat % 2 == 0 ? 0.8f : 1.25f);
            gap *= 1.07f;
        }

        // The engine: it catches, misses, and catches again, lower each time.
        foreach ((float when, float hertz, float runs) in ((float, float, float)[])[(0.1f, 104f, 0.34f), (0.56f, 98f, 0.16f), (0.8f, 91f, 0.24f), (1.18f, 84f, 0.1f), (1.4f, 76f, 0.2f), (1.8f, 66f, 0.08f), (2.05f, 58f, 0.14f), (2.45f, 48f, 0.1f)])
        {
            yield return new SynthVoice { Wave = Waveform.Saw, Frequency = hertz, Sweep = 0.82f, Volume = 0.5f, Delay = when, Attack = 0.012f, Decay = 0.04f, Sustain = 0.8f, Hold = runs, Release = 0.05f, Lowpass = 620f, Drive = 3f };
            yield return new SynthVoice { Wave = Waveform.Noise, Frequency = hertz * 9f, Volume = 0.5f, Delay = when, Attack = 0.01f, Decay = 0.04f, Sustain = 0.7f, Hold = runs, Release = 0.04f, Lowpass = 1500f, Drive = 2f };
        }

        // Metal on metal, and the rush of it coming down.
        yield return new SynthVoice { Wave = Waveform.Noise, Frequency = 3100f, Sweep = 0.5f, Volume = 0.3f, Delay = 0.3f, Attack = 0.2f, Decay = 0.2f, Sustain = 0.8f, Hold = 1.7f, Release = 0.4f, Lowpass = 2600f, Highpass = 900f, VibratoRate = 11f, VibratoDepth = 0.35f, Drive = 2.5f };
        yield return new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.45f, Delay = 0.2f, Attack = 1.2f, Decay = 0.1f, Sustain = 1f, Hold = 1.1f, Release = 0.3f, Lowpass = 520f };
    }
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

            if (simEvent.Kind == SimEventKind.LockTone)
            {
                _player.Play(simEvent.Detail == 1 ? Sounds.LockHeld : Sounds.LockSeeks, 0.7f);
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
            if (sim.HelicopterDoing(i) is HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking or HelicopterStage.Leaving)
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
