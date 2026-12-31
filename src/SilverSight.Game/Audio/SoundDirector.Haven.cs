using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What HAVEN is heard by (R57): three missiles going up out of the ground, floors that burn, a transport that leaves with you in the back
// of it, and what comes down behind. Its three themes are chosen here too (Music.Haven.cs). First guesses, like every sound until it has
// been heard.
public static partial class Sounds
{
    /// <summary>What a missile sounds like from the next room, for as long as it is lit; and a floor that burns.</summary>
    public const string MissileRoar = "loop_missile_roar", FloorBurns = "loop_floor_burns";

    /// <summary>What the last count was to, a long way off; and the wind of it arriving.</summary>
    public const string MissileLands = "missile_lands", WaveArrives = "blast_wave";

    /// <summary>The two loops.</summary>
    public static IReadOnlyList<LoopPreset> HavenLoops { get; } =
    [
        new LoopPreset(MissileRoar, 4f) { Tones = [(31f, 0.5f), (43f, 0.35f), (58f, 0.22f)], Noise = 1f, NoiseLowpass = 900f, Swells = 23, SwellDepth = 0.35f, Volume = 0.95f },
        new LoopPreset(FloorBurns, 3f) { Tones = [(47f, 0.08f)], Noise = 0.7f, NoiseLowpass = 1500f, Swells = 14, SwellDepth = 0.75f, Volume = 0.6f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> HavenSounds { get; } =
    [
        // A crack, a floor that drops out from under it, and then a very long time of it rolling away.
        new SfxPreset(MissileLands,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Sweep = 0.3f, Volume = 0.9f, Attack = 0.001f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.05f, Drive = 2f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = 0.38f, Volume = 1f, Attack = 0.004f, Decay = 1.6f, Sustain = 0.2f, Hold = 0.6f, Release = 1.6f, Drive = 1.8f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Sweep = 0.35f, Volume = 1f, Delay = 0.05f, Attack = 0.03f, Decay = 1.8f, Sustain = 0.3f, Hold = 1.2f, Release = 2.4f, Lowpass = 420f, Drive = 1.8f },
        ])
        { Volume = 1.35f, TailSeconds = 2f, TailAmount = 0.45f },

        // It comes up behind them, goes through, and takes everything loose with it.
        new SfxPreset(WaveArrives,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 1f, Attack = 0.35f, Decay = 0.9f, Sustain = 0.4f, Hold = 1.1f, Release = 2f, Lowpass = 1100f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 44f, Sweep = 0.7f, Volume = 1f, Delay = 0.3f, Attack = 0.02f, Decay = 1.1f, Sustain = 0.2f, Hold = 0.5f, Release = 0.8f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 207f, Sweep = 0.94f, Volume = 0.2f, Delay = 0.38f, Attack = 0.001f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2200f, VibratoRate = 21f, VibratoDepth = 0.3f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 311f, Sweep = 0.9f, Volume = 0.16f, Delay = 0.72f, Attack = 0.001f, Decay = 0.6f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2600f, VibratoRate = 17f, VibratoDepth = 0.3f },
        ])
        { Volume = 1.2f, TailSeconds = 1.2f, TailAmount = 0.3f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How loud a missile going up is, and how far a burning floor is heard, in metres, and how loud it is at its nearest. First guesses.</summary>
    public const float RoarVolume = 0.95f, FloorFireMetres = 13f, FloorFireVolume = 0.55f;

    /// <summary>How loud the transport's engines are in its open back, standing and rolling; and from the front doors. First guesses.</summary>
    public const float HoldIdle = 0.42f, HoldRolls = 0.85f, HoldMetres = 60f;

    /// <summary>Seconds after the end of Haven before there is any music again: the blast has the air to itself, and then the wave. A first guess.</summary>
    public const float MusicBackAfterSeconds = 6f;

    /// <summary>What the ids of the props a missile's flame is made of start with.</summary>
    private const string FlameProps = "flame.";

    private int[]? _flameProps;
    private Level? _flamesOf;
    private float _roar, _floorFire, _hold;

    /// <summary>
    /// The pair of loops for a mission with a capture and a way back out of it (HAVEN): its own until the guns are on the player, the fight's
    /// from then on, and the climb's once the place has begun to go; null for any other. Pure.
    /// </summary>
    public static (string Calm, string Tense)? ThemeOfTheAct(GameSim sim) =>
        sim.Level.Def.Mission is not { Capture: not null, Ramp: not null } ? null
        : sim.DestructRunning || sim.RampStage != RampStage.None ? (Music.HavenClimbCalm, Music.HavenClimbTense)
        : sim.Captive || sim.CaptureOver ? (Music.HavenLastCalm, Music.HavenLastTense)
        : Music.ThemeOf(sim.Level.Def.Id);

    /// <summary>True from the first shot of whoever ends a capture (<see cref="CaptureDef.Shots"/>). Pure.</summary>
    public static bool CaptureBroken(GameSim sim) =>
        sim.CaptureOver || (sim.Captive && sim.Level.Def.Mission?.Capture is { Shots: { Length: > 0 } shots } && sim.CaptureSeconds >= shots[0].At);

    /// <summary>
    /// Whether HAVEN's music is at the full whoever knows of the player: from the first shot until the last of them is dealt with, and from
    /// the count to the ground's falling away. Pure.
    /// </summary>
    public static bool ActWideOpen(GameSim sim) =>
        ThemeOfTheAct(sim) is not null && (sim.DestructRunning || sim.RampStage != RampStage.None
            ? sim.RampStage is not (RampStage.Landed or RampStage.Over)
            : CaptureBroken(sim) && sim.Level.Def.Mission!.Fugitive is FugitiveDef him && !sim.Figures.States[FigureOf(sim, him.Who)].IsDown);

    /// <summary>Whether what has just come down behind the plane has the air to itself. Pure.</summary>
    public static bool BlastHasTheAir(GameSim sim) => sim.SinceLanding is >= 0f and < MusicBackAfterSeconds;

    private static int FigureOf(GameSim sim, string id)
    {
        for (int i = 0; i < sim.Level.Figures.Count; i++)
        {
            if (sim.Level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        return 0;
    }

    private void LoadHaven()
    {
        foreach (SfxPreset preset in Sounds.HavenSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.HavenLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    private void ApplyHavenEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.MissileLanded)
            {
                _player.Play(Sounds.MissileLands);
            }
            else if (simEvent.Kind == SimEventKind.BlastWave)
            {
                _player.Play(Sounds.WaveArrives);
            }
            else if (simEvent.Kind == SimEventKind.PlaneMoved && simEvent.Detail == 0 && sim.RampStage == RampStage.Rolling)
            {
                _player.Play(Sounds.PlaneOpensUp);
            }
        }
    }

    /// <summary>How loud the nearest floor that burns is to somebody, 0 to 1. Pure.</summary>
    public static float FloorFireNearness(GameSim sim, N.Vector3 ear)
    {
        float most = 0f;
        FireDef[] fires = sim.DestructRunning && sim.Level.Def.Mission?.Ramp is not null ? sim.Level.Def.Mission.Destruct!.Fires : [];
        for (int i = 0; i < fires.Length; i++)
        {
            FireDef fire = fires[i];
            if (!sim.FireIsLit(i))
            {
                continue;
            }

            N.Vector3 nearest = new(Math.Clamp(ear.X, fire.Box[0], fire.Box[2]), fire.Y, Math.Clamp(ear.Z, fire.Box[1], fire.Box[3]));

            // A floor is between two storeys: what burns under one's feet or overhead is hardly heard.
            float apart = N.Vector3.Distance(ear, nearest) + MathF.Max(0f, MathF.Abs(ear.Y - nearest.Y) - 1.5f) * 3f, near = Nearness(apart, FloorFireMetres);
            most = MathF.Max(most, near * near);
        }

        return most;
    }

    /// <summary>How loud the engines of a plane whose back is held are, 0 to 1. Pure.</summary>
    public static float HoldEngines(GameSim sim)
    {
        if (sim.Level.Def.Mission?.Ramp is not RampDef def || !sim.DestructRunning)
        {
            return 0f;
        }

        return sim.RampStage switch
        {
            RampStage.None => HoldIdle * Nearness(N.Vector3.Distance(sim.Player.Position, def.Way[^1]), HoldMetres),
            RampStage.Running or RampStage.Held => HoldIdle,
            _ => HoldRolls,
        };
    }

    private void UpdateHaven(GameSim sim, float frameSeconds)
    {
        if (!ReferenceEquals(_flamesOf, sim.Level))
        {
            _flamesOf = sim.Level;
            _flameProps = [.. Enumerable.Range(0, sim.Level.Props.Count).Where(i => sim.Level.Props[i].Def.Id.StartsWith(FlameProps, StringComparison.Ordinal))];
        }

        // Lit from the moment its flame is seen to the moment it is out of the top of the ground.
        bool lit = false;
        foreach (int prop in _flameProps!)
        {
            lit |= !sim.State.PropGone[prop];
        }

        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);
        _roar += ((lit && sim.Seconds > 1.0 ? RoarVolume : 0f) - _roar) * ease;
        _floorFire += (FloorFireNearness(sim, sim.Player.Position) * FloorFireVolume - _floorFire) * ease;
        _hold += (HoldEngines(sim) - _hold) * ease;
        _player.SetLoop(Sounds.MissileRoar, _roar * MusicDuckFor(_duck));
        _player.SetLoop(Sounds.FloorBurns, _floorFire * _duck);
    }

    private void HushHaven()
    {
        _roar = _floorFire = _hold = 0f;
        _player.SetLoop(Sounds.MissileRoar, 0f);
        _player.SetLoop(Sounds.FloorBurns, 0f);
    }
}
