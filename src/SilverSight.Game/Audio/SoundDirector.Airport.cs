using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What AIRPORT is heard by (R51): the scanner's beeps, a tray on a belt, a crowd taking fright, and four engines. They belong
// to the rules, not the level.
public static partial class Sounds
{
    /// <summary>The radar's beep: metal somewhere about; and the higher one, for metal straight ahead.</summary>
    public const string RadarNearby = "radar_nearby", RadarAhead = "radar_ahead";

    /// <summary>The scanner's word on a face or a bag: the right one, two notes up; or nobody it knows, a flat buzz.</summary>
    public const string ScanRight = "scan_right", ScanWrong = "scan_wrong";

    /// <summary>A tray put down on a belt that starts to run; and the belt stopping dead.</summary>
    public const string TrayRuns = "tray_runs", TrayStops = "tray_stops";

    /// <summary>A hall full of people taking fright at once.</summary>
    public const string CrowdScreams = "crowd_screams";

    /// <summary>Four propellers, near. A loop.</summary>
    public const string PlaneEngines = "loop_plane_engines";

    /// <summary>The engines opened up to go; the wheels leaving the ground; and a ramp shutting.</summary>
    public const string PlaneOpensUp = "plane_opens_up", PlaneLifts = "plane_lifts", RampShuts = "ramp_shuts";

    /// <summary>The loop. A first guess, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> AirportLoops { get; } =
    [
        new LoopPreset(PlaneEngines, 3f) { Tones = [(68f, 0.5f), (136f, 0.26f), (204f, 0.12f), (69f, 0.3f)], Noise = 0.55f, NoiseLowpass = 900f, Swells = 27, SwellDepth = 0.3f, Volume = 0.85f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> AirportSounds { get; } =
    [
        // Small and dry: it goes on for minutes.
        new SfxPreset(RadarNearby, [new SynthVoice { Wave = Waveform.Triangle, Frequency = 880f, Volume = 0.6f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f }]) { Volume = 0.4f },
        new SfxPreset(RadarAhead, [new SynthVoice { Wave = Waveform.Triangle, Frequency = 1318f, Volume = 0.6f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f }]) { Volume = 0.45f },
        new SfxPreset(ScanRight,
        [
            new SynthVoice { Wave = Waveform.Square, Duty = 0.4f, Frequency = 784f, Volume = 0.4f, Attack = 0.001f, Decay = 0.1f, Sustain = 0.3f, Hold = 0.02f, Release = 0.04f, Lowpass = 4000f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.4f, Frequency = 1175f, Volume = 0.45f, Delay = 0.12f, Attack = 0.001f, Decay = 0.22f, Sustain = 0.3f, Hold = 0.05f, Release = 0.12f, Lowpass = 4600f },
        ])
        { Volume = 0.6f },
        new SfxPreset(ScanWrong,
        [
            new SynthVoice { Wave = Waveform.Square, Duty = 0.5f, Frequency = 196f, Volume = 0.5f, Attack = 0.001f, Decay = 0.1f, Sustain = 0.6f, Hold = 0.1f, Release = 0.05f, Lowpass = 1800f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.5f, Frequency = 185f, Volume = 0.5f, Delay = 0.2f, Attack = 0.001f, Decay = 0.1f, Sustain = 0.6f, Hold = 0.14f, Release = 0.06f, Lowpass = 1800f },
        ])
        { Volume = 0.6f },
        new SfxPreset(TrayRuns,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 0.7f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 58f, Sweep = 1.25f, Volume = 0.4f, Delay = 0.15f, Attack = 0.2f, Decay = 0.2f, Sustain = 0.7f, Hold = 1.4f, Release = 0.5f, Lowpass = 520f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2200f, Volume = 0.16f, Delay = 0.15f, Attack = 0.2f, Decay = 0.2f, Sustain = 0.8f, Hold = 1.4f, Release = 0.5f, Lowpass = 1800f },
        ])
        { Volume = 0.7f },
        new SfxPreset(TrayStops,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.6f, Volume = 0.7f, Attack = 0.001f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.5f, Frequency = 440f, Volume = 0.35f, Delay = 0.12f, Attack = 0.001f, Decay = 0.1f, Sustain = 0.7f, Hold = 0.22f, Release = 0.05f, Lowpass = 2400f },
        ])
        { Volume = 0.65f },
        new SfxPreset(CrowdScreams,
        [
            // Four or five throats over a roar, each starting when it notices and none on the same note.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.5f, Attack = 0.12f, Decay = 1.2f, Sustain = 0.35f, Hold = 0.5f, Release = 1.2f, Lowpass = 1500f, Highpass = 300f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 740f, Sweep = 0.9f, Volume = 0.26f, Attack = 0.05f, Decay = 0.9f, Sustain = 0.2f, Hold = 0.1f, Release = 0.4f, VibratoRate = 7f, VibratoDepth = 0.5f, Lowpass = 2600f, Highpass = 500f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 988f, Sweep = 0.86f, Volume = 0.22f, Delay = 0.16f, Attack = 0.04f, Decay = 0.8f, Sustain = 0.2f, Hold = 0.1f, Release = 0.4f, VibratoRate = 8f, VibratoDepth = 0.6f, Lowpass = 3000f, Highpass = 700f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 392f, Sweep = 0.92f, Volume = 0.28f, Delay = 0.3f, Attack = 0.05f, Decay = 0.7f, Sustain = 0.2f, Hold = 0.1f, Release = 0.3f, VibratoRate = 6f, VibratoDepth = 0.4f, Lowpass = 1700f, Highpass = 260f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 880f, Sweep = 0.8f, Volume = 0.2f, Delay = 0.62f, Attack = 0.05f, Decay = 1f, Sustain = 0.15f, Hold = 0.1f, Release = 0.5f, VibratoRate = 7.4f, VibratoDepth = 0.6f, Lowpass = 2800f, Highpass = 600f },
        ])
        { Volume = 0.6f, TailSeconds = 1.4f, TailAmount = 0.4f },
        new SfxPreset(PlaneOpensUp,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 62f, Sweep = 1.5f, Volume = 0.6f, Attack = 0.5f, Decay = 0.4f, Sustain = 0.8f, Hold = 1.4f, Release = 1.2f, Lowpass = 900f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.45f, Attack = 0.6f, Decay = 0.4f, Sustain = 0.8f, Hold = 1.4f, Release = 1.2f, Lowpass = 1300f },
        ])
        { Volume = 0.8f },
        new SfxPreset(PlaneLifts,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.6f, Volume = 0.8f, Attack = 0.002f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 700f, Volume = 0.35f, Delay = 0.1f, Attack = 0.4f, Decay = 0.8f, Sustain = 0.4f, Hold = 0.6f, Release = 1f, Lowpass = 700f },
        ])
        { Volume = 0.7f },
        new SfxPreset(RampShuts,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.55f, Volume = 1f, Attack = 0.001f, Decay = 0.32f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 311f, Sweep = 0.95f, Volume = 0.35f, Attack = 0.0005f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 1f, TailSeconds = 1f, TailAmount = 0.4f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far the plane, a tray and a frightened crowd are heard, in metres. First guesses.</summary>
    public const float PlaneHeardMetres = 210f, TrayMetres = 18f, CrowdMetres = 140f;

    /// <summary>How loud the engines are at their nearest, and how much of them is left once the ramp is shut. First guesses.</summary>
    public const float PlaneVolume = 0.9f, PlaneShutIn = 0.45f;

    /// <summary>How loud a beep is at the edge of the radar's reach, and how much louder beside the metal.</summary>
    private const float BeepLeast = 0.45f, BeepMore = 0.55f;

    private float _plane;
    private bool _rampShut;

    /// <summary>The sound of a beep, by whether the metal is straight ahead.</summary>
    public static string RadarSound(int detail) => detail == 1 ? Sounds.RadarAhead : Sounds.RadarNearby;

    private void LoadAirport()
    {
        foreach (SfxPreset preset in Sounds.AirportSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.AirportLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplyAirportEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.RadarBeep:
                    _player.Play(RadarSound(simEvent.Detail), BeepLeast + BeepMore * simEvent.Amount);
                    break;

                case SimEventKind.FaceScanned:
                    _player.Play(simEvent.Amount > 0f ? Sounds.ScanRight : Sounds.ScanWrong);
                    break;

                case SimEventKind.TrayMoved:
                    Placed(sim, simEvent.Amount > 0f ? Sounds.TrayStops : Sounds.TrayRuns, simEvent.Position, TrayMetres);
                    break;

                case SimEventKind.CrowdPanicked:
                    Placed(sim, Sounds.CrowdScreams, simEvent.Position + N.Vector3.UnitY, CrowdMetres);
                    break;

                case SimEventKind.PlaneMoved:
                    _rampShut = simEvent.Detail == 3;
                    string? sound = simEvent.Detail switch { 1 => Sounds.PlaneOpensUp, 2 => Sounds.PlaneLifts, 3 => Sounds.RampShuts, _ => null };
                    if (sound is not null)
                    {
                        _player.Play(sound);
                    }

                    break;
            }
        }
    }

    /// <summary>How far four engines ticking over are heard, in metres, and how loud they are at their nearest, against rolling. First guesses.</summary>
    public const float PlaneIdleMetres = 110f, PlaneIdle = 0.5f;

    /// <summary>How loud the plane is to somebody, 0 to 1: ticking over once the chase is on, which is what says where he is going; and everything aboard it.</summary>
    public static float PlaneNearness(GameSim sim)
    {
        if (!sim.PlaneRolling)
        {
            float idle = sim.RunnerLoose && sim.Level.Def.Mission?.Boarding is not null ? Nearness(N.Vector3.Distance(sim.Player.Position, sim.RampFootNow), PlaneIdleMetres) : 0f;
            return idle * idle * PlaneIdle;
        }

        float near = sim.Boarded ? 1f : Nearness(N.Vector3.Distance(sim.Player.Position, sim.RampFootNow), PlaneHeardMetres);
        return near * near;
    }

    private void UpdateAirport(GameSim sim, float frameSeconds)
    {
        // HAVEN's transport is the same engines, heard from its open back (SoundDirector.Haven.cs).
        float wanted = MathF.Max(MathF.Max(InFlight(sim), _hold), PlaneNearness(sim) * PlaneVolume * (_rampShut && sim.Boarded ? PlaneShutIn : 1f));
        _plane += (wanted - _plane) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.PlaneEngines, _plane * _duck);
    }

    private void HushAirport()
    {
        _plane = 0f;
        _rampShut = false;
        _player.SetLoop(Sounds.PlaneEngines, 0f);
    }
}
