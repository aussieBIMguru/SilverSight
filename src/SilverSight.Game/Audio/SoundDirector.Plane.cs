using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What PLANE is heard by (R52): four engines through the hull, a side door letting go and everything going out of it, and the music
// stopping at the end for something else. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>The side door let go: a klaxon, three times. Then the bang as it opens; and the thud as it shuts.</summary>
    public const string SideDoorWarns = "side_door_warns", SideDoorBursts = "side_door_bursts", SideDoorShuts = "side_door_shuts";

    /// <summary>The air going out of it. A loop.</summary>
    public const string CabinWind = "loop_cabin_wind";

    /// <summary>The loop. A first guess, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> PlaneLoops { get; } =
    [
        new LoopPreset(CabinWind, 3f) { Tones = [(92f, 0.2f)], Noise = 1f, NoiseLowpass = 2600f, Swells = 11, SwellDepth = 0.35f, Volume = 0.95f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> PlaneSounds { get; } =
    [
        new SfxPreset(SideDoorWarns, [.. Enumerable.Range(0, 3).Select(i => new SynthVoice
        {
            Wave = Waveform.Square, Duty = 0.4f, Frequency = 415f, Sweep = 1.12f, Volume = 0.5f, Delay = i * 0.8f, Attack = 0.01f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.34f, Release = 0.06f, Lowpass = 2600f, Drive = 1.4f,
        })]) { Volume = 0.7f },
        new SfxPreset(SideDoorBursts,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.4f, Volume = 1f, Attack = 0.001f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.15f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.9f, Attack = 0.001f, Decay = 0.7f, Sustain = 0.25f, Hold = 0.3f, Release = 0.6f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 262f, Sweep = 0.8f, Volume = 0.35f, Attack = 0.001f, Decay = 0.35f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2200f },
        ])
        { Volume = 1f },
        new SfxPreset(SideDoorShuts,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 72f, Sweep = 0.55f, Volume = 1f, Attack = 0.001f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.5f, Attack = 0.001f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 349f, Volume = 0.25f, Delay = 0.08f, Attack = 0.001f, Decay = 0.25f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 2600f },
        ])
        { Volume = 0.95f, TailSeconds = 0.8f, TailAmount = 0.35f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far the side door is heard, in metres; how loud the engines are through the hull, in the hold and in the cabin; and the air going out. First guesses.</summary>
    public const float SideDoorMetres = 60f, InFlightBelow = 0.34f, InFlightAbove = 0.17f, CabinWindVolume = 0.95f;

    /// <summary>How loud the capture's own music is, and the seconds it takes to come in.</summary>
    public const float TakenVolume = 0.8f, TakenFadeSeconds = 1.2f;

    private float _cabinWind, _taken;

    private void LoadPlane()
    {
        foreach (SfxPreset preset in Sounds.PlaneSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.PlaneLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }

        _player.LoadLoop(Music.PlaneTaken, Music.RenderPlaneTaken());
    }

    private void ApplyPlaneEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.SideDoor)
            {
                Placed(sim, simEvent.Detail switch { 1 => Sounds.SideDoorWarns, 2 => Sounds.SideDoorBursts, _ => Sounds.SideDoorShuts }, simEvent.Position, SideDoorMetres);
            }
        }
    }

    /// <summary>How loud the engines are to somebody aboard an aeroplane in flight, 0 to 1: more under the floor than over it. 0 anywhere else. Pure.</summary>
    public static float InFlight(GameSim sim) =>
        sim.Level.Def.Mission?.Cabin?.Blowout is not BlowoutDef door ? 0f
        : sim.Player.Position.Y < door.Hole.Y - 1.5f ? InFlightBelow : InFlightAbove;

    /// <summary>How hard the air is heard going out of the side door, 0 to 1. Pure.</summary>
    public static float WindFrom(GameSim sim) =>
        sim.Level.Def.Mission?.Cabin?.Blowout is BlowoutDef door ? sim.BlowoutPull * Nearness(N.Vector3.Distance(sim.Player.Position, door.Hole), SideDoorMetres) : 0f;

    /// <summary>Whether the capture's music has taken over from the level's. Pure.</summary>
    public static bool TakenMusic(GameSim sim) => sim.TakenBegun && !sim.PlayerDead;

    private void UpdatePlane(GameSim sim, float frameSeconds)
    {
        _cabinWind += (WindFrom(sim) - _cabinWind) * (1f - MathF.Exp(-LoopEase * 2f * frameSeconds));
        _player.SetLoop(Sounds.CabinWind, _cabinWind * CabinWindVolume * _duck);
        bool wanted = _levelMusic && MusicOn && TakenMusic(sim);
        _taken = Math.Clamp(_taken + (wanted ? 1f : -3f) * frameSeconds / TakenFadeSeconds, 0f, 1f);

        // Under what is being said, and not out of the way of it: it is what the words are heard against.
        string theme = TakenThemeOf(sim);
        _player.SetLoop(Music.PlaneTaken, theme == Music.PlaneTaken ? _taken * TakenVolume : 0f);
        _player.SetLoop(Music.RetreatTaken, theme == Music.RetreatTaken ? _taken * TakenVolume : 0f);
    }

    /// <summary>Which music a capture has: Sparrow's where the player is made an offer (RETREAT), and Eaglet's otherwise. Pure.</summary>
    public static string TakenThemeOf(GameSim sim) => sim.Level.Def.Mission?.Taken?.Offer is null ? Music.PlaneTaken : Music.RetreatTaken;

    private void HushPlane()
    {
        _cabinWind = _taken = 0f;
        _player.SetLoop(Sounds.CabinWind, 0f);
        _player.SetLoop(Music.PlaneTaken, 0f);
        _player.SetLoop(Music.RetreatTaken, 0f);
    }
}
