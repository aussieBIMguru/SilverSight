using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What ESCAPE is heard by (R54): nothing but the wind until the cells open, and then all of it at once: a horn that never stops, people
// running, a rifle across the yard, and an engine under you. They belong to the rules, not the level: any place whose cells open together
// has the horn and the crowd, and any friend with a rifle the shot.
public static partial class Sounds
{
    /// <summary>A tin box pushed over stone; a rifle fired a long way off; the place's horn; and a cold engine catching.</summary>
    public const string BoxSlides = "box_slides", RifleAcross = "rifle_across", BreakoutHorn = "breakout_horn", SnowmobileStarts = "snowmobile_starts";

    /// <summary>People running and shouting; a snowmobile ticking over; and the same flat out. Loops.</summary>
    public const string Crowd = "loop_crowd_running", SnowmobileIdle = "loop_snowmobile_idle", SnowmobileRun = "loop_snowmobile_run";

    /// <summary>The loops. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> EscapeLoops { get; } =
    [
        new LoopPreset(Crowd, 3f) { Tones = [(196f, 0.05f), (247f, 0.04f), (311f, 0.03f)], Noise = 0.9f, NoiseLowpass = 950f, Swells = 11, SwellDepth = 0.55f, Volume = 0.6f },
        new LoopPreset(SnowmobileIdle, 2f) { Tones = [(46f, 0.4f), (69f, 0.25f), (138f, 0.12f)], Noise = 0.5f, NoiseLowpass = 700f, Swells = 22, SwellDepth = 0.6f, Volume = 0.7f },
        new LoopPreset(SnowmobileRun, 3f) { Tones = [(124f, 0.4f), (131f, 0.28f), (248f, 0.24f), (372f, 0.12f), (497f, 0.06f)], Noise = 0.45f, NoiseLowpass = 2200f, Swells = 7, SwellDepth = 0.2f, Volume = 0.75f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> EscapeSounds { get; } =
    [
        new SfxPreset(BoxSlides,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 0.7f, Volume = 0.45f, Attack = 0.08f, Decay = 0.2f, Sustain = 0.7f, Hold = 0.6f, Release = 0.15f, Lowpass = 2100f, Highpass = 350f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Sweep = 0.85f, Duty = 0.2f, Volume = 0.05f, Attack = 0.05f, Decay = 0.2f, Sustain = 0.6f, Hold = 0.6f, Release = 0.1f, VibratoRate = 31f, VibratoDepth = 0.12f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 880f, Sweep = 0.8f, Volume = 0.3f, Delay = 1.02f, Attack = 0.002f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 0.7f, TailSeconds = 0.4f, TailAmount = 0.25f },

        // The crack goes past first and the shot comes after it, as from a long way away.
        new SfxPreset(RifleAcross,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.8f, Attack = 0.001f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f, Highpass = 1200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Sweep = 0.4f, Volume = 0.7f, Delay = 0.17f, Attack = 0.004f, Decay = 0.3f, Sustain = 0.12f, Hold = 0.1f, Release = 0.6f, Lowpass = 850f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 95f, Sweep = 0.45f, Volume = 0.7f, Delay = 0.17f, Attack = 0.003f, Decay = 0.25f, Sustain = 0f, Hold = 0f, Release = 0.15f },
        ])
        { Volume = 0.85f, TailSeconds = 1.6f, TailAmount = 0.5f },

        // Two notes, the second lower: F sharp's fifth and F sharp, so that it is in tune with what is played over it.
        new SfxPreset(BreakoutHorn,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 277f, Volume = 0.45f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.42f, Release = 0.08f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.35f, Frequency = 279f, Volume = 0.25f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.42f, Release = 0.08f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 185f, Volume = 0.45f, Delay = 0.66f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.5f, Release = 0.12f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.35f, Frequency = 186.5f, Volume = 0.25f, Delay = 0.66f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.85f, Hold = 0.5f, Release = 0.12f, Lowpass = 1100f },
        ])
        { Volume = 0.6f, TailSeconds = 0.9f, TailAmount = 0.4f },

        new SfxPreset(SnowmobileStarts,
        [
            CoughOf(0f, 58f), CoughOf(0.24f, 62f), CoughOf(0.46f, 71f),
            new SynthVoice { Wave = Waveform.Saw, Frequency = 70f, Sweep = 1.9f, Volume = 0.55f, Delay = 0.72f, Attack = 0.03f, Decay = 0.3f, Sustain = 0.7f, Hold = 0.4f, Release = 0.5f, Lowpass = 1100f, VibratoRate = 24f, VibratoDepth = 0.05f },
        ])
        { Volume = 0.75f },
    ];

    /// <summary>One turn of an engine that hasn't caught: when, and how low.</summary>
    private static SynthVoice CoughOf(float at, float hertz) => new()
    {
        Wave = Waveform.Saw, Frequency = hertz, Sweep = 0.7f, Volume = 0.5f, Delay = at, Attack = 0.01f, Decay = 0.1f, Sustain = 0.2f, Hold = 0.03f, Release = 0.06f, Lowpass = 700f,
    };
}

public sealed partial class SoundDirector
{
    /// <summary>Seconds from one sounding of the horn to the next, and how loud it is indoors, out of doors, and from the road. First guesses: it is under everything, for ten minutes.</summary>
    public const float HornEverySeconds = 2.7f, HornIndoors = 0.3f, HornOutdoors = 0.17f, HornFromTheRoad = 0.07f;

    /// <summary>How far people running are heard, in metres, and how loud they and the engine are. First guesses.</summary>
    public const float RunnersMetres = 26f, RunnersVolume = 0.55f, SnowmobileVolume = 0.6f;

    /// <summary>How far a snowmobile is heard from a window, in metres. A first guess.</summary>
    public const float SledHeardMetres = 130f;

    private float _crowd, _idling, _running, _hornIn, _engineFar;
    private bool _cellsWereOpen, _boxWasMoving;

    private void LoadEscape()
    {
        foreach (SfxPreset preset in Sounds.EscapeSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.EscapeLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }
    }

    /// <summary>
    /// Whether the score is kept silent because the cells have not opened yet (ESCAPE; Gavin: "nothing happens", and then "Alarms go off the
    /// entire time, and the action music kicks in"). Whoever is going to open them has the castle to cross first, and has music for it (RESCUE). Pure.
    /// </summary>
    public static bool BeforeTheBreakout(GameSim sim) => sim.Level.Def.Mission is { Jailbreak: not null, WallRun: null } && !sim.CellsOpen;

    /// <summary>How loud those let out are to the player, 0 to 1: by the nearest of them still running, and more for there being more. Pure.</summary>
    public static float CrowdNear(GameSim sim)
    {
        if (!sim.CellsOpen)
        {
            return 0f;
        }

        float most = 0f;
        int near = 0;
        foreach (Person person in sim.People.All)
        {
            FigureState body = sim.Figures.States[person.Figure];
            float heard = body.Absent || body.IsDown ? 0f : Nearness(N.Vector3.Distance(body.Position, sim.Player.Position), RunnersMetres);
            most = MathF.Max(most, heard);
            near += heard > 0f ? 1 : 0;
        }

        return most * Math.Clamp(0.4f + near * 0.12f, 0f, 1f);
    }

    private void ApplyEscapeEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.MarkShot)
            {
                // From the side the rifle is on, and as loud wherever that is: it is what the whole of that stretch hangs on. Quieter than it
                // was: it is silenced, as RESCUE shows, and what is left is mostly the crack of it going past.
                N.Vector3 to = N.Vector3.Normalize(simEvent.Position - sim.Player.Eye);
                _player.Play(Sounds.RifleAcross, 0.5f, to.X * MathF.Cos(sim.Player.Yaw) - to.Z * MathF.Sin(sim.Player.Yaw));
            }
            else if (simEvent.Kind == SimEventKind.RideBegan)
            {
                _player.Play(Sounds.SnowmobileStarts, 0.8f);
            }
        }
    }

    private void UpdateEscape(GameSim sim, float frameSeconds)
    {
        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);
        _crowd += (CrowdNear(sim) - _crowd) * ease;
        _player.SetLoop(Sounds.Crowd, _crowd * RunnersVolume * _duck);

        float fast = sim.Riding && sim.Level.Def.Mission?.RideOut is RideOutDef ride ? Math.Clamp(sim.RideSpeed / ride.Speed, 0f, 1f) : 0f;
        bool engine = sim.Riding && sim.RidingSeconds > 0.8f;
        if (sim.SceneSledHull >= 0)
        {
            // Heard from a window, a long way up: as loud as it is near.
            sim.SnowmobileAt(0, out N.Vector3 sled, out _, out _);
            _engineFar += (Nearness(N.Vector3.Distance(sled, sim.Player.Eye), SledHeardMetres) - _engineFar) * ease;
            _player.SetLoop(Sounds.SnowmobileRun, _engineFar * SnowmobileVolume * _duck);
            return;
        }

        _idling += ((engine ? 1f - fast * 0.8f : 0f) - _idling) * ease;
        _running += ((engine ? MathF.Min(1f, fast * 1.4f) : 0f) - _running) * ease;
        _player.SetLoop(Sounds.SnowmobileIdle, _idling * SnowmobileVolume * _duck);
        _player.SetLoop(Sounds.SnowmobileRun, _running * SnowmobileVolume * _duck);

        if (sim.Level.Def.Mission?.Jailbreak is null)
        {
            return;
        }

        bool moving = sim.Level.Def.Movers.Count > 0 && sim.MoverStarted(0) && !sim.MoverArrived(0);
        if (moving && !_boxWasMoving)
        {
            _player.Play(Sounds.BoxSlides, 0.8f);
        }

        _boxWasMoving = moving;
        if (!sim.CellsOpen || sim.PlayerDead)
        {
            return;
        }

        _hornIn = _cellsWereOpen ? _hornIn - frameSeconds : 0f;
        _cellsWereOpen = true;
        if (_hornIn <= 0f)
        {
            _hornIn = HornEverySeconds;
            bool outside = sim.Player.Room >= 0 && sim.Level.Rooms[sim.Player.Room].Def.OpenSky;
            _player.Play(Sounds.BreakoutHorn, (sim.Riding && outside ? HornFromTheRoad : outside ? HornOutdoors : HornIndoors) * _duck, muffled: outside);
        }
    }

    private void HushEscape()
    {
        _crowd = _idling = _running = _hornIn = _engineFar = 0f;
        _cellsWereOpen = _boxWasMoving = false;
        _player.SetLoop(Sounds.Crowd, 0f);
        _player.SetLoop(Sounds.SnowmobileIdle, 0f);
        _player.SetLoop(Sounds.SnowmobileRun, 0f);
    }
}
