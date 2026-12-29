using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

// What RETREAT is heard by (R53): a dance band on a wireless until somebody breaks in on it, falling water, a hand shaken, and the long
// room's own music. They belong to the rules, not the level: a mission has a wireless (WirelessDef), and spray is where water falls.
public static partial class Sounds
{
    /// <summary>The band breaking up as the call comes in; and one hand taken by another.</summary>
    public const string WirelessBreaks = "wireless_breaks", HandTaken = "hand_taken";

    /// <summary>Water coming down a long way. A loop.</summary>
    public const string Waterfall = "loop_waterfall";

    /// <summary>The loop. A first guess, like every sound until it has been heard.</summary>
    public static IReadOnlyList<LoopPreset> RetreatLoops { get; } =
    [
        new LoopPreset(Waterfall, 4f) { Tones = [(47f, 0.12f)], Noise = 1f, NoiseLowpass = 3400f, Swells = 5, SwellDepth = 0.14f, Volume = 0.8f },
    ];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<SfxPreset> RetreatSounds { get; } =
    [
        // Bites of static, closer and closer together, a whistle sliding down through them, and then nothing but the hiss.
        new SfxPreset(WirelessBreaks,
        [
            StaticBite(0f, 0.12f), StaticBite(0.34f, 0.18f), StaticBite(0.66f, 0.1f), StaticBite(0.86f, 0.5f),
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1900f, Sweep = 0.22f, Volume = 0.22f, Delay = 0.1f, Attack = 0.03f, Decay = 0.2f, Sustain = 0.7f, Hold = 0.9f, Release = 0.3f },
        ])
        { Volume = 0.6f },
        new SfxPreset(HandTaken,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.5f, Attack = 0.004f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 130f, Sweep = 0.6f, Volume = 0.5f, Attack = 0.003f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 0.55f },
    ];

    /// <summary>One bite of static: when it starts, and how long it is held.</summary>
    private static SynthVoice StaticBite(float at, float held) => new()
    {
        Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.6f, Delay = at, Attack = 0.002f, Decay = 0.05f, Sustain = 0.8f, Hold = held, Release = 0.05f, Lowpass = 3600f, Highpass = 500f,
    };
}

public sealed partial class SoundDirector
{
    /// <summary>How far a wireless is heard, in metres; how loud it and falling water are at their nearest; and how much of a fall is left through a shut door. First guesses.</summary>
    public const float WirelessMetres = 34f, WirelessVolume = 0.6f, WaterfallVolume = 0.5f, MuffledShare = 0.35f;

    private float _wireless, _waterfall;
    private bool _wirelessWasOn;

    private void LoadRetreat()
    {
        foreach (SfxPreset preset in Sounds.RetreatSounds)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.RetreatLoops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }

        _player.LoadLoop(Music.RetreatWireless, Music.RenderRetreatWireless());
        _player.LoadLoop(Music.RetreatTaken, Music.RenderRetreatTaken());
    }

    /// <summary>Whether the mission's wireless is playing: switched on, and nobody has broken in on it yet. The score is silent for it. Pure.</summary>
    public static bool WirelessPlaying(GameSim sim) =>
        sim.Level.Def.Mission?.Wireless is WirelessDef wireless && sim.Mission.StateOf(wireless.From) == ObjectiveState.Done && sim.Mission.StateOf(wireless.Until) != ObjectiveState.Done;

    /// <summary>How loud falling water is to the player, 0 to 1: the loudest of the level's falls, by the way its sound has to come to them. Pure.</summary>
    public static float WaterfallNear(GameSim sim)
    {
        float most = 0f;
        IReadOnlyList<MistDef> mists = sim.Level.Def.Mists;
        for (int i = 0; i < mists.Count; i++)
        {
            MistDef mist = mists[i];
            if (mist.HeardMetres > 0f && N.Vector3.Distance(sim.Player.Eye, mist.Position) < mist.HeardMetres)
            {
                SoundPlacement heard = Place(sim.Level, sim.State, mist.Position, mist.HeardMetres, sim.Player.Eye, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room), sim.Player.Yaw);
                most = MathF.Max(most, heard.Muffled ? heard.Volume * MuffledShare : heard.Volume);
            }
        }

        return most;
    }

    private void ApplyRetreatEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.HandShaken)
            {
                _player.Play(Sounds.HandTaken, 0.7f);
            }
        }
    }

    private void UpdateRetreat(GameSim sim, float frameSeconds)
    {
        float ease = 1f - MathF.Exp(-LoopEase * frameSeconds);
        bool on = WirelessPlaying(sim);
        N.Vector3 set = sim.Level.Def.Mission?.Wireless?.At ?? sim.Player.Position;
        if (_wirelessWasOn && !on && sim.Level.Def.Mission?.Wireless is not null)
        {
            // Cut off, not faded: somebody else is on the air.
            Placed(sim, Sounds.WirelessBreaks, set, WirelessMetres);
            _wireless = 0f;
        }

        _wirelessWasOn = on;
        _wireless += ((on ? Nearness(N.Vector3.Distance(sim.Player.Position, set), WirelessMetres) : 0f) - _wireless) * ease;

        // It is the mission's music while it plays, so whoever has turned the music off doesn't get it either.
        _player.SetLoop(Music.RetreatWireless, MusicOn ? _wireless * WirelessVolume * _duck : 0f);
        _waterfall += (WaterfallNear(sim) - _waterfall) * ease;
        _player.SetLoop(Sounds.Waterfall, _waterfall * WaterfallVolume * _duck);
    }

    private void HushRetreat()
    {
        _wireless = _waterfall = 0f;
        _wirelessWasOn = false;
        _player.SetLoop(Music.RetreatWireless, 0f);
        _player.SetLoop(Sounds.Waterfall, 0f);
    }
}
