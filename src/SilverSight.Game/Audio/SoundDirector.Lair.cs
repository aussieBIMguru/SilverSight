using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What LAIR is heard by (R34; R30 left the lava, the works car and the ride silent). They belong to the
// rules, not the level: any floor that kills seethes, any car on a line hums, sounds its horn as it sets
// off and hisses as it pulls up, and any ride rumbles while the land goes by.
public static partial class Sounds
{
    /// <summary>Lava: a low seething with slow swells in it. A loop.</summary>
    public const string Lava = "loop_lava";

    /// <summary>A works car running: a motor's whine over the rumble of its wheels on the beam. A loop.</summary>
    public const string RailCar = "loop_rail_car";

    /// <summary>A ride under way, heard from inside: the same motor, lower and closer, and the wind past the glass. A loop.</summary>
    public const string Ride = "loop_ride";

    /// <summary>A works car's horn: two notes a fourth apart, held, as it sets off.</summary>
    public const string RailCarHorn = "rail_car_horn";

    /// <summary>Its brakes as it pulls up: air let go.</summary>
    public const string RailCarBrakes = "rail_car_brakes";

    /// <summary>A car's doors and a jolt: a ride setting off, or arriving.</summary>
    public const string RideJolt = "ride_jolt";

    /// <summary>The three loops. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> LairLoops { get; } =
    [
        new LoopPreset(Lava, 5f) { Tones = [(41f, 0.25f), (55f, 0.12f)], Noise = 0.7f, NoiseLowpass = 260f, Swells = 4, SwellDepth = 0.45f, Volume = 0.6f },
        new LoopPreset(RailCar, 3f) { Tones = [(98f, 0.3f), (196f, 0.16f), (392f, 0.07f)], Noise = 0.45f, NoiseLowpass = 900f, Swells = 9, SwellDepth = 0.3f, Volume = 0.6f },
        new LoopPreset(Ride, 4f) { Tones = [(73f, 0.3f), (146f, 0.12f)], Noise = 0.5f, NoiseLowpass = 1400f, Swells = 6, SwellDepth = 0.25f, Volume = 0.55f },
    ];

    /// <summary>The horn, the brakes and the jolt.</summary>
    public static IReadOnlyList<SfxPreset> Lair { get; } =
    [
        new SfxPreset(RailCarHorn,
        [
            new SynthVoice { Wave = Waveform.Square, Duty = 0.4f, Frequency = 311f, Volume = 0.55f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.7f, Release = 0.18f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.4f, Frequency = 415f, Volume = 0.5f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.7f, Release = 0.18f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 155f, Volume = 0.25f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.7f, Release = 0.2f, Lowpass = 900f },
        ])
        { Volume = 0.8f, TailSeconds = 0.6f },

        new SfxPreset(RailCarBrakes,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.7f, Attack = 0.02f, Decay = 0.3f, Sustain = 0.4f, Hold = 0.5f, Release = 0.7f, Lowpass = 4200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 880f, Sweep = 0.7f, Volume = 0.12f, Attack = 0.05f, Decay = 0.4f, Sustain = 0.2f, Hold = 0.2f, Release = 0.4f },
        ])
        { Volume = 0.55f },

        new SfxPreset(RideJolt,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.6f, Volume = 0.9f, Attack = 0.002f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.4f, Attack = 0.002f, Decay = 0.12f, Sustain = 0.1f, Hold = 0.05f, Release = 0.25f, Lowpass = 1800f },
        ])
        { Volume = 0.7f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>How far lava is heard, how far a works car, and how loud each is at its nearest. First guesses.</summary>
    public const float LavaMetres = 14f, RailCarMetres = 46f, LavaVolume = 0.5f, RailCarVolume = 0.8f, RideVolume = 0.5f, LiftVolume = 0.35f;

    /// <summary>How far a works car's horn carries: the whole of a stretch, so that nobody on the line has not heard it.</summary>
    public const float HornMetres = 130f, BrakesMetres = 40f;

    private float _lava, _railCar, _ride;

    private void LoadLair()
    {
        foreach (SfxPreset preset in Sounds.Lair)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.LairLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    /// <summary>The horn, the brakes, and a ride's jolt, from what the sim reported.</summary>
    private void ApplyLairEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.RailCarHorn)
            {
                Placed(sim, Sounds.RailCarHorn, simEvent.Position, HornMetres);
            }
            else if (simEvent.Kind == SimEventKind.RailCarStopped)
            {
                Placed(sim, Sounds.RailCarBrakes, simEvent.Position, BrakesMetres);
            }
            else if (simEvent.Kind == SimEventKind.RideMoved)
            {
                _player.Play(Sounds.RideJolt, 0.8f);
            }
        }
    }

    /// <summary>How loud something is at a distance: all of it close to, none of it at its reach.</summary>
    public static float Nearness(float metres, float reach) => Math.Clamp(1f - metres / MathF.Max(reach, 0.01f), 0f, 1f);

    /// <summary>How far the player is from the nearest floor that kills, in metres; a large number where there is none.</summary>
    public static float LavaDistance(Level level, N.Vector3 from)
    {
        float least = float.MaxValue;
        foreach (string id in level.Def.DeadlyFloors?.Rooms ?? [])
        {
            int index = level.RoomIndex(id);
            if (index < 0)
            {
                continue;
            }

            Room room = level.Rooms[index];
            float dx = MathF.Max(MathF.Max(room.BoundsMin.X - from.X, 0f), from.X - room.BoundsMax.X), dz = MathF.Max(MathF.Max(room.BoundsMin.Y - from.Z, 0f), from.Z - room.BoundsMax.Y);
            least = MathF.Min(least, MathF.Sqrt(dx * dx + dz * dz));
        }

        return least;
    }

    /// <summary>The three loops, each as loud as the thing is near.</summary>
    private void UpdateLair(GameSim sim, float frameSeconds)
    {
        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);
        float lava = sim.Level.Def.DeadlyFloors is null || sim.Ride != RideStage.Waiting ? 0f : Nearness(LavaDistance(sim.Level, sim.Player.Position), LavaMetres) * LavaVolume;
        bool carMoving = sim.RailCarPresent && sim.RailCarStop < 0;
        float car = carMoving ? Nearness(MathF.Abs(sim.RailCarX - sim.Player.Position.X), RailCarMetres) * RailCarVolume : 0f;

        // A lift under way runs on the same motor, not so loud.
        float ride = sim.Ride == RideStage.Riding ? sim.State.Speed * RideVolume : sim.Lift == LiftStage.Moving ? LiftVolume : 0f;
        _lava += (lava - _lava) * ease;
        _railCar += (car - _railCar) * ease;
        _ride += (ride - _ride) * ease;

        // All three stand back while a line of the story is spoken (SoundDirector.Speech.cs).
        _player.SetLoop(Sounds.Lava, _lava * _duck);
        _player.SetLoop(Sounds.RailCar, _railCar * _duck);
        _player.SetLoop(Sounds.Ride, _ride * _duck);
    }

    private void HushLair()
    {
        _lava = _railCar = _ride = 0f;
        _player.SetLoop(Sounds.Lava, 0f);
        _player.SetLoop(Sounds.RailCar, 0f);
        _player.SetLoop(Sounds.Ride, 0f);
    }
}
