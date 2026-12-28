using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What SUBWAY is heard by (R46): trains, long before they are seen; a live rail; and a grille coming off
// overhead with a rope after it. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A train running in a tunnel: a deep roar with the beat of its wheels over the joints. A loop.</summary>
    public const string SubwayTrain = "loop_subway_train";

    /// <summary>Its horn: three reedy notes in a chord, one long blast.</summary>
    public const string SubwayHorn = "subway_horn";

    /// <summary>A shock from a live rail: a crack and a fizz.</summary>
    public const string RailShock = "rail_shock";

    /// <summary>A grille knocked out overhead, and grit coming down after it: the warning before men come down a rope.</summary>
    public const string GrilleClang = "grille_clang";

    /// <summary>A man sliding down a rope: cloth and gloves, falling in pitch as he brakes.</summary>
    public const string RopeSlide = "rope_slide";

    /// <summary>Three tins on a wire, knocked together.</summary>
    public const string TinsRattle = "tins_rattle";

    /// <summary>A fist on the far side of a thick door.</summary>
    public const string DoorPound = "door_pound";

    /// <summary>The loop. A first guess, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> SubwayLoops { get; } =
    [
        new LoopPreset(SubwayTrain, 3f) { Tones = [(47f, 0.4f), (94f, 0.16f), (141f, 0.06f)], Noise = 0.9f, NoiseLowpass = 620f, Swells = 11, SwellDepth = 0.5f, Volume = 0.85f },
    ];

    /// <summary>The horn, the shock, the grille and the slide.</summary>
    public static IReadOnlyList<SfxPreset> Subway { get; } =
    [
        new SfxPreset(SubwayHorn,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 277f, Volume = 0.45f, Attack = 0.04f, Decay = 0.1f, Sustain = 0.9f, Hold = 0.9f, Release = 0.25f, Lowpass = 1900f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 349f, Volume = 0.4f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f, Hold = 0.9f, Release = 0.25f, Lowpass = 2100f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.35f, Frequency = 440f, Volume = 0.3f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.9f, Hold = 0.88f, Release = 0.25f, Lowpass = 2300f },
        ])
        { Volume = 0.8f, TailSeconds = 1.1f, TailAmount = 0.45f },

        new SfxPreset(RailShock,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.05f, Sustain = 0.35f, Hold = 0.12f, Release = 0.12f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 100f, Volume = 0.6f, Attack = 0.001f, Decay = 0.08f, Sustain = 0.6f, Hold = 0.16f, Release = 0.08f, Lowpass = 3200f },
        ])
        { Volume = 1.1f },

        new SfxPreset(GrilleClang,
        [
            // Iron on iron, twice, and then a patter of grit.
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 523f, Sweep = 0.96f, Volume = 0.45f, Attack = 0.0005f, Decay = 0.28f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 3800f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 787f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.35f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 662f, Volume = 0.35f, Delay = 0.17f, Attack = 0.0005f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = 0.3f, Delay = 0.25f, Attack = 0.03f, Decay = 0.3f, Sustain = 0.2f, Hold = 0.1f, Release = 0.35f, Lowpass = 2600f },
        ])
        { Volume = 1.1f, TailSeconds = 0.7f, TailAmount = 0.35f },

        new SfxPreset(RopeSlide,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 0.55f, Volume = 0.6f, Attack = 0.05f, Decay = 0.2f, Sustain = 0.7f, Hold = 0.45f, Release = 0.2f, Lowpass = 3000f },
        ])
        { Volume = 0.7f },

        new SfxPreset(TinsRattle,
        [
            // Four light knocks, none quite like another.
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 1480f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 1130f, Volume = 0.22f, Delay = 0.07f, Attack = 0.0005f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 4200f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 1710f, Volume = 0.34f, Delay = 0.16f, Attack = 0.0005f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 1260f, Volume = 0.26f, Delay = 0.27f, Attack = 0.0005f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 0.7f, TailSeconds = 0.5f, TailAmount = 0.25f },

        new SfxPreset(DoorPound,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.7f, Volume = 0.9f, Attack = 0.001f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.4f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 84f, Sweep = 0.7f, Volume = 0.8f, Delay = 0.24f, Attack = 0.001f, Decay = 0.18f, Sustain = 0f, Hold = 0f, Release = 0.06f },
        ])
        { Volume = 1f, TailSeconds = 0.4f, TailAmount = 0.25f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far a train is heard coming, its loudness at its nearest, and how far its horn carries. First guesses.</summary>
    public const float SubwayHeardMetres = 170f, SubwayVolume = 1f, SubwayHornMetres = 260f;

    /// <summary>How far a grille coming off, and a man on a rope, are heard, in metres.</summary>
    public const float GrilleMetres = 45f, SlideMetres = 18f, TinsMetres = 40f, PoundMetres = 30f;

    /// <summary>Off the line's own rooms and those beside them, a train is only a rumble in the walls: this much of itself.</summary>
    public const float TrainThroughWalls = 0.35f;

    private float _subwayTrain;

    private void LoadSubway()
    {
        foreach (SfxPreset preset in Sounds.Subway)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.SubwayLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplySubwayEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.TrainComing:
                    Placed(sim, Sounds.SubwayHorn, simEvent.Position, SubwayHornMetres);
                    break;

                case SimEventKind.LiveRailShock:
                    _player.Play(Sounds.RailShock);
                    break;

                case SimEventKind.DropWarning:
                    Placed(sim, Sounds.GrilleClang, simEvent.Position, GrilleMetres);
                    break;

                case SimEventKind.TinsRattled:
                    Placed(sim, Sounds.TinsRattle, simEvent.Position, TinsMetres);
                    break;

                case SimEventKind.DoorPounded:
                    Placed(sim, Sounds.DoorPound, simEvent.Position, PoundMetres);
                    break;

                case SimEventKind.RopeSlide:
                    Placed(sim, Sounds.RopeSlide, simEvent.Position, SlideMetres);
                    break;
            }
        }
    }

    /// <summary>How loud the trains on a level's lines are to somebody, 0 to 1: the loudest of them.</summary>
    public static float TrainNearness(GameSim sim, N.Vector3 ear, int room)
    {
        float most = 0f;
        for (int i = 0; i < sim.Trains.Count; i++)
        {
            if (sim.Trains[i].Present)
            {
                (N.Vector3 min, N.Vector3 max) = sim.Level.Def.Trains[i].BoxAt(sim.Trains[i].NoseX);
                float near = Nearness(N.Vector3.Distance(ear, N.Vector3.Clamp(ear, min, max)), SubwayHeardMetres);
                most = MathF.Max(most, near * near * (sim.ByLine(i, room) ? 1f : TrainThroughWalls));
            }
        }

        return most;
    }

    private void UpdateSubway(GameSim sim, float frameSeconds)
    {
        float train = TrainNearness(sim, sim.Player.Position, sim.Player.Room) * SubwayVolume;
        _subwayTrain += (train - _subwayTrain) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.SubwayTrain, _subwayTrain * _duck);
    }

    private void HushSubway()
    {
        _subwayTrain = 0f;
        _player.SetLoop(Sounds.SubwayTrain, 0f);
    }
}
