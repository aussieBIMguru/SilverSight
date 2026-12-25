using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// WORKSHOP's sounds (R32): a train going over the viaduct, and what each kind of trap sounds like as it
// is sprung. A blast makes its own noise (the explosion's); the other three have one here.
public static partial class Sounds
{
    /// <summary>A train going over: a long roll, with the beat of its wheels on the rail joints in it.</summary>
    public const string TrainOver = "train_over";

    /// <summary>Steam let go all at once.</summary>
    public const string SteamBurst = "steam_burst";

    /// <summary>The Nightingale: a shriek that climbs, over a crack of flash powder.</summary>
    public const string Shriek = "trap_shriek";

    /// <summary>A crate of castings landing on cobbles from the height of a loft.</summary>
    public const string LoadCrash = "load_crash";

    /// <summary>WORKSHOP's sounds. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<SfxPreset> Workshop { get; } =
    [
        new SfxPreset(TrainOver, TrainVoices()) { Volume = 0.9f },

        new SfxPreset(SteamBurst,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.9f, Attack = 0.01f, Decay = 0.3f, Sustain = 0.6f, Hold = 0.9f, Release = 1.1f, Lowpass = 5200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2200f, Volume = 0.5f, Attack = 0.005f, Decay = 0.2f, Sustain = 0.3f, Hold = 0.4f, Release = 0.6f, Lowpass = 1600f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1900f, Sweep = 1.25f, Volume = 0.12f, Attack = 0.02f, Decay = 0.3f, Sustain = 0.4f, Hold = 0.5f, Release = 0.5f },
        ])
        { Volume = 0.7f },

        new SfxPreset(Shriek,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.8f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.1f, Hold = 0.03f, Release = 0.12f, Lowpass = 7000f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.3f, Frequency = 1500f, Sweep = 1.9f, Volume = 0.5f, Delay = 0.03f, Attack = 0.01f, Decay = 0.2f, Sustain = 0.8f, Hold = 0.9f, Release = 0.25f, VibratoRate = 19f, VibratoDepth = 0.05f, Lowpass = 5200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2250f, Sweep = 1.9f, Volume = 0.3f, Delay = 0.03f, Attack = 0.01f, Decay = 0.2f, Sustain = 0.8f, Hold = 0.9f, Release = 0.25f, VibratoRate = 23f, VibratoDepth = 0.04f },
        ])
        { Volume = 0.6f },

        new SfxPreset(LoadCrash,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 90f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.25f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.8f, Attack = 0.001f, Decay = 0.2f, Sustain = 0.15f, Hold = 0.1f, Release = 0.4f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.4f, Frequency = 870f, Volume = 0.22f, Delay = 0.05f, Attack = 0.001f, Decay = 0.3f, Sustain = 0.05f, Hold = 0.02f, Release = 0.5f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Duty = 0.35f, Frequency = 1313f, Volume = 0.16f, Delay = 0.12f, Attack = 0.001f, Decay = 0.3f, Sustain = 0.05f, Hold = 0.02f, Release = 0.6f, Lowpass = 3400f },
        ])
        { Volume = 0.85f },
    ];

    /// <summary>
    /// The train: a low roll that swells and goes, and over it the wheels on the joints, two knocks and
    /// a gap, getting no faster. Seven seconds, as long as the level says a train takes.
    /// </summary>
    private static List<SynthVoice> TrainVoices()
    {
        const float Seconds = 7f;
        List<SynthVoice> voices =
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 1f, Attack = 1.6f, Decay = 0.4f, Sustain = 0.85f, Hold = Seconds - 4.2f, Release = 2.2f, Lowpass = 420f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 46f, Volume = 0.5f, Attack = 1.4f, Decay = 0.4f, Sustain = 0.8f, Hold = Seconds - 4f, Release = 2.2f, VibratoRate = 9f, VibratoDepth = 0.25f, Lowpass = 300f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.16f, Attack = 2.2f, Decay = 0.4f, Sustain = 0.7f, Hold = Seconds - 5.2f, Release = 2.4f, Lowpass = 3000f },
        ];

        // The joints: da-dum, da-dum, loudest as it is overhead.
        for (float at = 0.8f; at < Seconds - 1f; at += 0.56f)
        {
            float near = 1f - MathF.Abs(at - Seconds * 0.45f) / (Seconds * 0.55f);
            foreach (float offset in (float[])[0f, 0.13f])
            {
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Sine, Frequency = 150f, Sweep = 0.6f, Volume = 0.5f * MathF.Max(0.1f, near), Delay = at + offset, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.04f,
                });
                voices.Add(new SynthVoice
                {
                    Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.22f * MathF.Max(0.1f, near), Delay = at + offset, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1800f,
                });
            }
        }

        return voices;
    }
}

public sealed partial class SoundDirector
{
    /// <summary>How loud a train going over is out in the yard, and under the arch, where it is the whole roof. First guesses.</summary>
    public const float TrainVolume = 0.75f, TrainVolumeInside = 0.95f;

    /// <summary>How far each trap is heard, in metres.</summary>
    public const float TrapSoundMetres = 45f;

    private void LoadWorkshop()
    {
        foreach (SfxPreset preset in Sounds.Workshop)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }
    }

    /// <summary>A train starting over, and a trap being sprung, from what the sim reported.</summary>
    private void ApplyWorkshopEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind == SimEventKind.OverheadBegan)
            {
                // Under the arch the train is on the roof; out in the open it is up on the viaduct.
                float air = OpenAir(sim.Level, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room));
                _player.Play(Sounds.TrainOver, TrainVolumeInside + (TrainVolume - TrainVolumeInside) * air);
            }
            else if (simEvent.Kind == SimEventKind.TrapSprung)
            {
                string? sound = (TrapKind)simEvent.Detail switch
                {
                    TrapKind.Steam => Sounds.SteamBurst,
                    TrapKind.Dazzle => Sounds.Shriek,
                    TrapKind.Drop => Sounds.LoadCrash,
                    _ => null,
                };
                if (sound is not null)
                {
                    Placed(sim, sound, simEvent.Position, TrapSoundMetres);
                }
            }
        }
    }
}
