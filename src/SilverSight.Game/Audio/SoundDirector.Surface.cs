using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What SURFACE is heard by (R56): ice giving way, a helicopter going up underneath it, and men on snowmobiles. They belong to the rules,
// not the level. First guesses, like every sound until it has been heard.
public static partial class Sounds
{
    /// <summary>Thick ice breaking under something heavy; the same thing going up under the water; and one snowmobile after another going by.</summary>
    public const string IceBreaks = "ice_breaks", UnderIce = "under_ice", SledRun = "loop_sled_run";

    /// <summary>The loop: ESCAPE's engine, two tones lower and rougher, so that theirs is never taken for the player's own.</summary>
    public static IReadOnlyList<LoopPreset> SurfaceLoops { get; } =
    [
        new LoopPreset(SledRun, 3f) { Tones = [(98f, 0.42f), (104f, 0.3f), (196f, 0.26f), (294f, 0.13f)], Noise = 0.55f, NoiseLowpass = 1900f, Swells = 9, SwellDepth = 0.3f, Volume = 0.75f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> SurfaceSounds { get; } =
    [
        // A crack that runs away across the lake, pieces of it, and then the water.
        new SfxPreset(IceBreaks,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Sweep = 0.4f, Volume = 1f, Attack = 0.0005f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.03f, Highpass = 500f, Drive = 1.8f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1500f, Sweep = 0.12f, Volume = 0.35f, Attack = 0.001f, Decay = 0.32f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.5f, Volume = 1f, Attack = 0.002f, Decay = 0.4f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            Splinter(0.12f, 3400f), Splinter(0.21f, 4600f), Splinter(0.33f, 2900f), Splinter(0.5f, 3900f), Splinter(0.74f, 3100f),
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Sweep = 0.4f, Volume = 0.7f, Delay = 0.16f, Attack = 0.06f, Decay = 0.5f, Sustain = 0.3f, Hold = 0.5f, Release = 0.7f, Lowpass = 1300f },
        ])
        { Volume = 1.2f, TailSeconds = 1.1f, TailAmount = 0.35f },

        // Felt more than heard, and then a great deal of water going up and coming down again.
        new SfxPreset(UnderIce,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 52f, Sweep = 0.55f, Volume = 1f, Attack = 0.01f, Decay = 0.7f, Sustain = 0f, Hold = 0f, Release = 0.2f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 500f, Sweep = 0.5f, Volume = 0.9f, Attack = 0.01f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.2f, Lowpass = 260f, Drive = 2f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Sweep = 0.6f, Volume = 0.75f, Delay = 0.12f, Attack = 0.05f, Decay = 0.6f, Sustain = 0.35f, Hold = 0.7f, Release = 1.2f, Lowpass = 2600f, Highpass = 250f },
        ])
        { Volume = 1.3f, TailSeconds = 1.4f, TailAmount = 0.4f },
    ];

    private static SynthVoice Splinter(float at, float hertz) => new()
    {
        Wave = Waveform.Noise, Frequency = hertz, Volume = 0.5f, Delay = at, Attack = 0.0005f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Highpass = 900f,
    };
}

public sealed partial class SoundDirector
{
    /// <summary>How far a snowmobile with men on it is heard, in metres, and how loud it is at its nearest; and how far ice breaking, and what follows it, are. First guesses.</summary>
    public const float SledMetres = 60f, SledVolume = 0.6f, IceMetres = 170f;

    private float _sleds;

    private void LoadSurface()
    {
        foreach (SfxPreset preset in Sounds.SurfaceSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.SurfaceLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplySurfaceEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind is SimEventKind.IceBroken or SimEventKind.Geyser)
            {
                Placed(sim, simEvent.Kind == SimEventKind.IceBroken ? Sounds.IceBreaks : Sounds.UnderIce, simEvent.Position, IceMetres);
            }
        }
    }

    /// <summary>How loud the machines that are moving are to somebody, 0 to 1: the loudest of them.</summary>
    public static float SledNearness(GameSim sim, N.Vector3 ear)
    {
        float most = 0f;
        for (int i = 0; i < sim.Level.Def.Sleds.Count; i++)
        {
            SledSeen sled = sim.SledAt(i);
            float near = sled.Speed > 0f ? Nearness(N.Vector3.Distance(ear, sled.At), SledMetres) : 0f;
            most = MathF.Max(most, near * near);
        }

        return most;
    }

    private void UpdateSurface(GameSim sim, float frameSeconds)
    {
        _sleds += (SledNearness(sim, sim.Player.Position) * SledVolume - _sleds) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.SledRun, _sleds * _duck);
    }

    private void HushSurface()
    {
        _sleds = 0f;
        _player.SetLoop(Sounds.SledRun, 0f);
    }
}
