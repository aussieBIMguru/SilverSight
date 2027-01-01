using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// What the jet is heard by (R66): a canopy, two engines winding up, the burn of the run, the air going by, and a tone in the ears when it
// will fly. First guesses, like every sound until it has been heard.
public static partial class Sounds
{
    /// <summary>The engines turning over, the engines flat out, and the air over the canopy. Loops.</summary>
    public const string JetWhine = "loop_jet_whine", JetBurn = "loop_jet_burn", JetAir = "loop_jet_air";

    /// <summary>The canopy coming down, the engines winding up, and the kick as the throttle first opens.</summary>
    public const string JetCanopy = "jet_canopy", JetWindsUp = "jet_winds_up", JetKicks = "jet_kicks";

    /// <summary>The tone that says it will fly, the knock of a nose-wheel dropping back, and the wheels leaving the deck.</summary>
    public const string JetTone = "jet_tone", JetDropsBack = "jet_drops_back", JetLeaves = "jet_leaves";

    /// <summary>The three loops.</summary>
    public static IReadOnlyList<LoopPreset> JetLoops { get; } =
    [
        new LoopPreset(JetWhine, 3f) { Tones = [(412f, 0.16f), (415f, 0.12f), (824f, 0.07f), (103f, 0.3f)], Noise = 0.4f, NoiseLowpass = 1800f, Swells = 11, SwellDepth = 0.15f, Volume = 0.6f },
        new LoopPreset(JetBurn, 3f) { Tones = [(41f, 0.5f), (55f, 0.35f), (83f, 0.2f)], Noise = 1f, NoiseLowpass = 1300f, Swells = 31, SwellDepth = 0.35f, Volume = 0.95f },
        new LoopPreset(JetAir, 4f) { Noise = 1f, NoiseLowpass = 3200f, Swells = 7, SwellDepth = 0.25f, Volume = 0.6f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> JetSounds { get; } =
    [
        new SfxPreset(JetCanopy,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.35f, Attack = 0.05f, Decay = 0.3f, Sustain = 0.6f, Hold = 0.5f, Release = 0.2f, Lowpass = 1600f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.5f, Volume = 0.9f, Delay = 0.95f, Attack = 0.002f, Decay = 0.18f, Sustain = 0f, Hold = 0f, Release = 0.05f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 900f, Sweep = 0.8f, Volume = 0.2f, Delay = 0.97f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2600f },
        ])
        { Volume = 0.7f },

        new SfxPreset(JetWindsUp,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 90f, Sweep = 4.5f, Volume = 0.4f, Attack = 0.3f, Decay = 0.2f, Sustain = 0.8f, Hold = 0.9f, Release = 0.5f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Sweep = 2f, Volume = 0.5f, Attack = 0.9f, Decay = 0.2f, Sustain = 0.8f, Hold = 0.3f, Release = 0.5f, Lowpass = 1500f },
        ])
        { Volume = 0.8f },

        new SfxPreset(JetKicks,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2200f, Sweep = 0.5f, Volume = 1f, Attack = 0.03f, Decay = 0.9f, Sustain = 0.2f, Hold = 0.2f, Release = 0.7f, Lowpass = 1400f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 58f, Sweep = 0.6f, Volume = 1f, Attack = 0.01f, Decay = 0.8f, Sustain = 0f, Hold = 0f, Release = 0.3f, Drive = 1.6f },
        ])
        { Volume = 0.95f },

        new SfxPreset(JetTone,
        [
            new SynthVoice { Wave = Waveform.Square, Duty = 0.5f, Frequency = 880f, Volume = 0.3f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.9f, Hold = 0.07f, Release = 0.02f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.5f, Frequency = 1175f, Volume = 0.3f, Delay = 0.12f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.9f, Hold = 0.16f, Release = 0.04f, Lowpass = 3000f },
        ])
        { Volume = 0.6f },

        new SfxPreset(JetDropsBack,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.5f, Volume = 1f, Delay = 0.28f, Attack = 0.002f, Decay = 0.24f, Sustain = 0f, Hold = 0f, Release = 0.08f, Drive = 1.8f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Sweep = 0.6f, Volume = 0.4f, Delay = 0.28f, Attack = 0.002f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 2400f },
        ])
        { Volume = 0.9f },

        new SfxPreset(JetLeaves,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1100f, Sweep = 2.2f, Volume = 1f, Attack = 0.1f, Decay = 0.8f, Sustain = 0.3f, Hold = 0.3f, Release = 0.7f, Lowpass = 2600f, Drive = 1.4f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 50f, Sweep = 0.7f, Volume = 0.9f, Attack = 0.05f, Decay = 1.2f, Sustain = 0f, Hold = 0f, Release = 0.4f, Drive = 1.5f },
        ])
        { Volume = 0.95f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How loud the engines are turning over, and flat out with the throttle shut and open, from the seat. First guesses.</summary>
    public const float JetWhineVolume = 0.4f, JetCoastVolume = 0.3f, JetBurnVolume = 0.85f;

    /// <summary>How loud the air is at its loudest, and the speed it is that loud from, in metres a second. First guesses.</summary>
    public const float JetAirVolume = 0.6f, JetAirFull = 70f;

    private float _jetWhine, _jetBurn, _jetAir;

    /// <summary>How loud each of the jet's three loops should be: the whine, the burn and the air. Pure.</summary>
    public static (float Whine, float Burn, float Air) JetNoise(GameSim sim)
    {
        float fast = Math.Clamp(sim.JetSpeed / JetAirFull, 0f, 1f), air = fast * fast * JetAirVolume;
        return sim.JetStage switch
        {
            JetStage.Starting => (JetWhineVolume * Math.Clamp(sim.JetSeconds / (sim.Level.Def.Mission?.Jet?.StartSeconds ?? 1f), 0f, 1f), 0f, 0f),
            JetStage.Rolling or JetStage.Airborne or JetStage.Over => (JetWhineVolume, (fast * JetCoastVolume) + ((JetBurnVolume - JetCoastVolume) * sim.JetThrottle), air),
            JetStage.Falling => (JetWhineVolume * 0.5f, 0f, JetAirVolume),
            _ => (0f, 0f, 0f),
        };
    }

    private void LoadJet()
    {
        // The short ones are among Sounds.All, and loaded with the rest.
        foreach (LoopPreset loop in Sounds.JetLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplyJetEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            string? sound = simEvent.Kind switch
            {
                SimEventKind.JetReady => Sounds.JetTone,
                SimEventKind.JetTooSoon => Sounds.JetDropsBack,
                SimEventKind.Jet => (JetStage)simEvent.Detail switch
                {
                    JetStage.Seated => Sounds.JetCanopy,
                    JetStage.Starting => Sounds.JetWindsUp,
                    JetStage.Airborne => Sounds.JetLeaves,
                    _ => null,
                },
                _ => null,
            };
            if (sound is not null)
            {
                _player.Play(sound);
            }
        }
    }

    private void UpdateJet(GameSim sim, float frameSeconds)
    {
        (float whine, float burn, float air) = JetNoise(sim);
        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);

        // The kick is for a throttle thrown open, from near enough nothing.
        if (sim.JetStage == JetStage.Rolling && sim.JetThrottle > 0.5f && _jetBurn < 0.05f)
        {
            _player.Play(Sounds.JetKicks);
            _jetBurn = 0.05f;
        }

        _jetWhine += (whine - _jetWhine) * ease;
        _jetBurn += (burn - _jetBurn) * ease;
        _jetAir += (air - _jetAir) * ease;
        _player.SetLoop(Sounds.JetWhine, _jetWhine * _duck);
        _player.SetLoop(Sounds.JetBurn, _jetBurn * _duck);
        _player.SetLoop(Sounds.JetAir, _jetAir * _duck);
    }

    private void HushJet()
    {
        _jetWhine = _jetBurn = _jetAir = 0f;
        _player.SetLoop(Sounds.JetWhine, 0f);
        _player.SetLoop(Sounds.JetBurn, 0f);
        _player.SetLoop(Sounds.JetAir, 0f);
    }
}
