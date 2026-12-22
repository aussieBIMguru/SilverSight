using SilverSight.Engine.Audio;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

/// <summary>
/// Every sound effect, as a recipe for the synth (BRIEF §12). Guns carry the most weight: each is a hard
/// click, a body and a room tail, built so the four can be told apart with your eyes shut. All first
/// guesses: none has been heard yet, only measured.
/// </summary>
public static class Sounds
{
    /// <summary>Name of the sound a gun makes: <c>gun_</c> plus the weapon's id.</summary>
    public static string GunShot(string weaponId) => "gun_" + weaponId;

    /// <summary>Name of the sound a bullet makes on a surface.</summary>
    public static string Impact(SurfaceKind kind) => "impact_" + kind.ToString().ToLowerInvariant();

    /// <summary>Trigger on an empty gun.</summary>
    public const string DryFire = "dry_fire";

    /// <summary>Magazine out.</summary>
    public const string ReloadStart = "reload_start";

    /// <summary>Magazine in: the click.</summary>
    public const string ReloadClick = "reload_click";

    /// <summary>A gun coming up.</summary>
    public const string WeaponSwitch = "weapon_switch";

    /// <summary>A heavy door starting to move.</summary>
    public const string DoorMove = "door_move";

    /// <summary>A door reaching the end of its travel.</summary>
    public const string DoorStop = "door_stop";

    /// <summary>A wall button.</summary>
    public const string Button = "button";

    /// <summary>The player being hurt.</summary>
    public const string Hurt = "hurt";

    /// <summary>A lamp breaking.</summary>
    public const string LampBreak = "lamp_break";

    /// <summary>Landing after a jump or a drop.</summary>
    public const string Land = "land";

    /// <summary>A body going down.</summary>
    public const string BodyFall = "body_fall";

    /// <summary>Every preset.</summary>
    public static IReadOnlyList<SfxPreset> All { get; } =
    [
        // Wren 9: a sharp, small crack. Bright click, short body, a quick tail.
        new SfxPreset(GunShot("wren9"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.006f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4600f, Volume = 0.9f, Decay = 0.045f, Sustain = 0.15f, Hold = 0.01f, Release = 0.05f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 210f, Sweep = 0.3f, Volume = 0.8f, Decay = 0.05f, Sustain = 0.2f, Hold = 0f, Release = 0.04f },
        ])
        { TailSeconds = 0.35f, TailAmount = 0.4f, Volume = 0.95f },

        // Halden S: a soft, dry thup with the slide's clack after it. No tail: that is the point of it.
        new SfxPreset(GunShot("halden_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.55f, Attack = 0.003f, Decay = 0.03f, Sustain = 0.1f, Hold = 0f, Release = 0.03f, Lowpass = 650f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 150f, Sweep = 0.5f, Volume = 0.4f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.14f, Delay = 0.035f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 1800f },
        ])
        { Volume = 0.6f },

        // Kolt-Varga 74: a hard, clattering bark with a metallic ring, made to be heard in bursts.
        new SfxPreset(GunShot("kolt_varga_74"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = 1f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Decay = 0.04f, Sustain = 0.2f, Hold = 0.015f, Release = 0.05f, Lowpass = 6500f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 160f, Sweep = 0.28f, Volume = 0.55f, Decay = 0.06f, Sustain = 0.15f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Sweep = 0.85f, Duty = 0.3f, Volume = 0.16f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2500f },
        ])
        { TailSeconds = 0.3f, TailAmount = 0.35f, Volume = 1f },

        // Longacre: a deep boom that rolls away, then the bolt worked by hand.
        new SfxPreset(GunShot("longacre"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 8000f, Volume = 1f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 1f, Decay = 0.1f, Sustain = 0.25f, Hold = 0.03f, Release = 0.12f, Lowpass = 2000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.25f, Volume = 1f, Decay = 0.14f, Sustain = 0.2f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.3f, Delay = 0.42f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.34f, Delay = 0.62f, Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3800f },
        ])
        { TailSeconds = 0.9f, TailAmount = 0.5f, Volume = 1f },

        new SfxPreset(DryFire,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6500f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 5000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1400f, Volume = 0.12f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f },
        ])
        { Volume = 0.6f },

        new SfxPreset(ReloadStart,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.4f, Attack = 0.01f, Decay = 0.05f, Sustain = 0.1f, Hold = 0.02f, Release = 0.04f, Lowpass = 1800f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 520f, Sweep = 0.7f, Volume = 0.12f, Delay = 0.06f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0f },
        ])
        { Volume = 0.6f },

        new SfxPreset(ReloadClick,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 900f, Sweep = 1.3f, Volume = 0.2f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.5f, Delay = 0.09f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4000f },
        ])
        { Volume = 0.7f },

        new SfxPreset(WeaponSwitch,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.3f, Attack = 0.02f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.3f, Delay = 0.09f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f },
        ])
        { Volume = 0.5f },

        // Impacts: a bright ringing ricochet on steel, a dull crack on concrete, a knock on wood, a tinkle
        // on glass, a soft thud on a body.
        new SfxPreset(Impact(SurfaceKind.Metal),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 2900f, Sweep = 0.55f, Volume = 0.45f, Decay = 0.05f, Sustain = 0.3f, Hold = 0.02f, Release = 0.12f, VibratoRate = 38f, VibratoDepth = 0.04f },
        ])
        { TailSeconds = 0.15f, TailAmount = 0.3f, Volume = 0.6f },

        new SfxPreset(Impact(SurfaceKind.Concrete),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.8f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0.1f, Hold = 0f, Release = 0.05f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1200f, Volume = 0.3f, Delay = 0.03f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 900f },
        ])
        { TailSeconds = 0.1f, TailAmount = 0.25f, Volume = 0.55f },

        new SfxPreset(Impact(SurfaceKind.Wood),
        [
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 340f, Sweep = 0.6f, Volume = 0.8f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.45f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1800f },
        ])
        { Volume = 0.6f },

        new SfxPreset(Impact(SurfaceKind.Glass),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 11000f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0.2f, Hold = 0.02f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 4300f, Sweep = 1.15f, Volume = 0.25f, Decay = 0.04f, Sustain = 0.2f, Hold = 0f, Release = 0.12f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 6100f, Sweep = 0.9f, Volume = 0.18f, Delay = 0.03f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.08f },
        ])
        { Volume = 0.5f },

        new SfxPreset(Impact(SurfaceKind.Flesh),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.7f, Attack = 0.002f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.6f, Volume = 0.6f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { Volume = 0.6f },

        new SfxPreset(DoorMove,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 700f, Volume = 0.5f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.7f, Hold = 0.35f, Release = 0.15f, Lowpass = 420f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 62f, Sweep = 1.25f, Volume = 0.22f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.35f, Release = 0.15f, Lowpass = 300f },
        ])
        { Volume = 0.6f },

        new SfxPreset(DoorStop,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 95f, Sweep = 0.5f, Volume = 0.9f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.025f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1500f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 0.6f },

        new SfxPreset(Button,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 660f, Volume = 0.3f, Decay = 0.02f, Sustain = 0.5f, Hold = 0.03f, Release = 0.02f, Lowpass = 2200f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 990f, Volume = 0.3f, Delay = 0.07f, Decay = 0.02f, Sustain = 0.5f, Hold = 0.04f, Release = 0.03f, Lowpass = 2600f },
        ])
        { Volume = 0.5f },

        new SfxPreset(Hurt,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 190f, Sweep = 0.6f, Volume = 0.5f, Attack = 0.01f, Decay = 0.08f, Sustain = 0.3f, Hold = 0.02f, Release = 0.08f, Lowpass = 900f, VibratoRate = 22f, VibratoDepth = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1200f, Volume = 0.5f, Attack = 0.002f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 650f },
        ])
        { Volume = 0.7f },

        new SfxPreset(LampBreak,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10500f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0.25f, Hold = 0.03f, Release = 0.2f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 5200f, Sweep = 0.8f, Volume = 0.2f, Delay = 0.02f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 100f, Sweep = 0.4f, Volume = 0.3f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 500f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 0.6f },

        new SfxPreset(Land,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 85f, Sweep = 0.5f, Volume = 0.8f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1600f, Volume = 0.3f, Attack = 0.002f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 800f },
        ])
        { Volume = 0.5f },

        new SfxPreset(BodyFall,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.5f, Volume = 0.9f, Delay = 0.3f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1300f, Volume = 0.4f, Delay = 0.3f, Attack = 0.003f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.2f, Delay = 0.42f, Attack = 0.003f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 900f },
        ])
        { Volume = 0.6f },
    ];
}
