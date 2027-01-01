using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What FORTRESS is heard by (R55): guns that work themselves. One is met by ear before it is met by eye: a panel slides, barrels whine
// up, and then after three seconds of it a clank says that it has nothing to fire. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A steel panel sliding and a gun coming out; its barrels spinning up; its box of rounds changed; and one shot to pieces.</summary>
    public const string PanelSlides = "drone_panel", DroneSpins = "drone_spins", DroneReloads = "drone_reloads", DroneBreaks = "drone_breaks";

    /// <summary>A drone gun's barrels at the full. A loop.</summary>
    public const string DroneWhine = "loop_drone_whine";

    /// <summary>The loops. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> FortressLoops { get; } =
    [
        new LoopPreset(DroneWhine, 2f) { Tones = [(415f, 0.3f), (622f, 0.22f), (831f, 0.14f), (104f, 0.3f)], Noise = 0.35f, NoiseLowpass = 1800f, Swells = 36, SwellDepth = 0.35f, Volume = 0.6f },
        new LoopPreset(TankHum, 2f) { Tones = [(58f, 0.5f), (116f, 0.3f), (174f, 0.12f)], Noise = 0.3f, NoiseLowpass = 700f, Swells = 14, SwellDepth = 0.4f, Volume = 0.7f },
        new LoopPreset(BeltRuns, 2f) { Tones = [(98f, 0.35f), (147f, 0.18f), (294f, 0.08f)], Noise = 0.4f, NoiseLowpass = 1100f, Swells = 10, SwellDepth = 0.3f, Volume = 0.6f },
        new LoopPreset(UnderWater, 4f) { Tones = [(47f, 0.4f), (71f, 0.25f)], Noise = 0.5f, NoiseLowpass = 380f, Swells = 2, SwellDepth = 0.35f, Volume = 0.7f },
    ];

    /// <summary>A drone tank's motors and tracks (R63). A loop.</summary>
    public const string TankHum = "loop_tank_hum";

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> FortressSounds { get; } =
    [
        new SfxPreset(PanelSlides,
        [
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 240f, Sweep = 0.7f, Volume = 0.4f, Attack = 0.002f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Sweep = 1.2f, Volume = 0.35f, Delay = 0.05f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.7f, Hold = 0.36f, Release = 0.08f, Lowpass = 2600f, Highpass = 500f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 180f, Sweep = 1.6f, Volume = 0.2f, Delay = 0.5f, Attack = 0.04f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.4f, Release = 0.06f, Lowpass = 1400f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 150f, Sweep = 0.6f, Duty = 0.4f, Volume = 0.4f, Delay = 1.04f, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1200f },
        ])
        { Volume = 0.85f, TailSeconds = 0.5f, TailAmount = 0.25f },

        // Half a second, and at the end of it the first round: it has to say so.
        new SfxPreset(DroneSpins,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 130f, Sweep = 3.2f, Volume = 0.45f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.9f, Hold = 0.42f, Release = 0.06f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 260f, Sweep = 3.2f, Volume = 0.35f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f, Hold = 0.4f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Sweep = 2.2f, Volume = 0.2f, Attack = 0.1f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.35f, Release = 0.05f, Highpass = 700f },
        ])
        { Volume = 0.85f },

        new SfxPreset(DroneReloads,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 415f, Sweep = 0.3f, Volume = 0.35f, Attack = 0.005f, Decay = 0.3f, Sustain = 0.2f, Hold = 0.1f, Release = 0.2f, Lowpass = 1800f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 210f, Sweep = 0.6f, Duty = 0.3f, Volume = 0.45f, Delay = 0.35f, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 1600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.3f, Delay = 0.36f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Highpass = 900f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 290f, Sweep = 0.7f, Duty = 0.3f, Volume = 0.5f, Delay = 0.82f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 2000f },
        ])
        { Volume = 0.8f, TailSeconds = 0.3f, TailAmount = 0.2f },

        new SfxPreset(DroneBreaks,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 0.4f, Volume = 0.6f, Attack = 0.001f, Decay = 0.22f, Sustain = 0.1f, Hold = 0.1f, Release = 0.3f, Highpass = 400f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 620f, Sweep = 0.12f, Volume = 0.4f, Attack = 0.002f, Decay = 0.6f, Sustain = 0.2f, Hold = 0.2f, Release = 0.3f, Lowpass = 2200f, VibratoRate = 27f, VibratoDepth = 0.2f },
        ])
        { Volume = 0.8f, TailSeconds = 0.6f, TailAmount = 0.3f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far a drone gun's workings are heard, in metres, and how loud its whine is close to. First guesses: further than it fires, so that it is always heard first.</summary>
    public const float DroneGunHeardMetres = 34f, DroneWhineVolume = 0.5f;

    private float _droneWhine;

    private void LoadFortress()
    {
        foreach (SfxPreset preset in Sounds.FortressSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.FortressLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    /// <summary>What a drone gun is heard to do, or null for anything that is not one. Pure.</summary>
    public static string? DroneGunSound(SimEventKind kind) => kind switch
    {
        SimEventKind.DroneGunComesOut => Sounds.PanelSlides,
        SimEventKind.DroneGunSpins => Sounds.DroneSpins,
        SimEventKind.DroneGunReloads => Sounds.DroneReloads,
        SimEventKind.DroneGunBroken => Sounds.DroneBreaks,
        _ => null,
    };

    /// <summary>How loud the barrels that are turning are to the player, 0 to 1: the loudest of them. Pure.</summary>
    public static float DroneWhineNear(GameSim sim)
    {
        float most = 0f;
        for (int i = 0; i < sim.DroneGuns.Count; i++)
        {
            most = MathF.Max(most, sim.DroneGuns[i].Spin * Nearness(N.Vector3.Distance(sim.DroneGunAt(i), sim.Player.Position), DroneGunHeardMetres));
        }

        return most;
    }

    private void ApplyFortressEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (DroneGunSound(simEvent.Kind) is string sound)
            {
                Placed(sim, sound, simEvent.Position, DroneGunHeardMetres);
            }
        }
    }

    private void UpdateFortress(GameSim sim, float frameSeconds)
    {
        _droneWhine += (DroneWhineNear(sim) - _droneWhine) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.DroneWhine, _droneWhine * DroneWhineVolume * _duck);
        _tankHum += (TankHumNear(sim) - _tankHum) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.TankHum, _tankHum * TankHumVolume * _duck);
    }

    /// <summary>How far off a tank is heard coming, in metres, how loud it is close to, and the share of that it makes standing still. First guesses.</summary>
    public const float TankHeardMetres = 22f, TankHumVolume = 0.55f, TankIdles = 0.45f;

    private float _tankHum;

    /// <summary>How loud the nearest tank that is working is to the player, 0 to 1. One that is broken or stopped by a pulse is silent. Pure.</summary>
    public static float TankHumNear(GameSim sim)
    {
        float most = 0f;
        for (int i = 0; i < sim.DroneGuns.Count; i++)
        {
            DroneGunState gun = sim.DroneGuns[i];
            if (sim.Level.Def.Mission!.DroneGuns[i].IsTank && gun.PulsedLeft <= 0f && gun.Stage is not (DroneGunStage.Hidden or DroneGunStage.Broken))
            {
                most = MathF.Max(most, (gun.Rolling ? 1f : TankIdles) * Nearness(N.Vector3.Distance(sim.DroneGunAt(i), sim.Player.Position), TankHeardMetres));
            }
        }

        return most;
    }

    private void HushFortress()
    {
        _tankHum = 0f;
        _player.SetLoop(Sounds.TankHum, 0f);
        _droneWhine = 0f;
        _player.SetLoop(Sounds.DroneWhine, 0f);
    }
}
