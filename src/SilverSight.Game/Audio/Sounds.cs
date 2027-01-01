using SilverSight.Engine.Audio;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

/// <summary>
/// Every sound effect, as a recipe for the synth (BRIEF §12). Guns carry the most weight: each is a hard
/// click, a body and a room tail, built so the four can be told apart with your eyes shut. All first
/// guesses: none has been heard yet, only measured.
/// </summary>
public static partial class Sounds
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

    /// <summary>A gun swung as a club.</summary>
    public const string MeleeSwing = "melee_swing";

    /// <summary>A strike landing on a wall or a prop: a dull knock.</summary>
    public const string MeleeThud = "melee_thud";

    /// <summary>A strike landing on a person: the knock-out's whack.</summary>
    public const string MeleeWhack = "melee_whack";

    /// <summary>A guard talking: a garbled murmur, never words. Two voices, so a chat sounds like two men.</summary>
    public const string VoiceLow = "voice_low";

    /// <inheritdoc cref="VoiceLow"/>
    public const string VoiceHigh = "voice_high";

    /// <summary>A guard shouting.</summary>
    public const string VoiceShout = "voice_shout";

    /// <summary>A grunt from a man who has been hit.</summary>
    public const string Grunt = "grunt";

    /// <summary>A gun hitting the floor.</summary>
    public const string GunClatter = "gun_clatter";

    /// <summary>One ring of the alarm bell; it is played over and over while the alarm is on.</summary>
    public const string AlarmBell = "alarm_bell";

    /// <summary>The decoder at work, and a reader accepting a card: a short high pip.</summary>
    public const string Beep = "beep";

    /// <summary>No: a locked door, a reader that wants a card you haven't got. A low double buzz.</summary>
    public const string Refused = "refused";

    /// <summary>Something picked up off the floor.</summary>
    public const string PickUp = "pick_up";

    /// <summary>A pane of glass, a camera or a lamp going: a sharp crack and a fall of pieces.</summary>
    public const string GlassBreak = "glass_break";

    /// <summary>An explosion: a crack, a heavy low boom and a long rumbling tail.</summary>
    public const string Explosion = "explosion";

    /// <summary>A safe's dial passing a mark: a tiny dry tick.</summary>
    public const string SafeTick = "safe_tick";

    /// <summary>The dial coming onto the number sought: a lower, fuller click you learn to listen for.</summary>
    public const string SafeClick = "safe_click";

    /// <summary>One of a safe's numbers set: a bolt drawing back.</summary>
    public const string SafeSet = "safe_set";

    /// <summary>A laser beam touched: a rising electric whine, before the bell starts.</summary>
    public const string LaserTrip = "laser_trip";

    /// <summary>A gadget pressed onto its spot: a soft clamp and a click.</summary>
    public const string Plant = "plant";

    /// <summary>
    /// A voice with no words in it: a run of short buzzes, each at its own pitch, like speech heard through a
    /// wall. Guards speak in text; this is only the sound of someone speaking (BRIEF §12).
    /// </summary>
    /// <param name="pitch">The voice's pitch, in hertz.</param>
    /// <param name="syllables">Each syllable's pitch as a share of that.</param>
    /// <param name="spacing">Seconds from one syllable to the next.</param>
    /// <param name="volume">Loudness of each.</param>
    private static SynthVoice[] Murmur(float pitch, float[] syllables, float spacing, float volume)
    {
        SynthVoice[] voices = new SynthVoice[syllables.Length];
        for (int i = 0; i < syllables.Length; i++)
        {
            voices[i] = new SynthVoice
            {
                Wave = Waveform.Square,
                Frequency = pitch * syllables[i],
                Sweep = 0.94f,
                Duty = 0.28f,
                Volume = volume,
                Delay = i * spacing,
                Attack = 0.008f,
                Decay = 0.03f,
                Sustain = 0.6f,
                Hold = spacing * 0.35f,
                Release = spacing * 0.3f,
                VibratoRate = 21f,
                VibratoDepth = 0.035f,
                Lowpass = 850f,
            };
        }

        return voices;
    }

    private static IReadOnlyList<SfxPreset>? _all;

    /// <summary>Every preset: the first rounds' here, R9's in <c>Sounds.Arsenal.cs</c>.</summary>
    public static IReadOnlyList<SfxPreset> All => _all ??= [.. Core, .. Later, .. People, .. Gear, .. ActTwo, .. Epilogue, .. ActThree, .. JetSounds];

    private static readonly SfxPreset[] Core =
    [
        // Guns were reworked after the first play-test ("a bit too pew pew, need more oomph"). What made the
        // pew was a tone falling two octaves in a twentieth of a second. Now each thump starts low and barely
        // falls, a layer of low filtered noise gives the boom, and the whole shot is driven harder into the
        // soft clip so it lands as one heavy hit.

        // Wren 9: a sharp crack with a punch under it. Bright click, short body, a quick tail.
        new SfxPreset(GunShot("wren9"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.006f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4600f, Volume = 1f, Decay = 0.06f, Sustain = 0.2f, Hold = 0.015f, Release = 0.07f, Lowpass = 2600f },

            // A mid-range bark, added after Gavin found the pistol "a bit weak": the part of a shot that
            // reads as loud on small speakers, where the low thump barely registers.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 1f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.15f, Hold = 0.01f, Release = 0.06f, Lowpass = 1000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 98f, Sweep = 0.6f, Volume = 1f, Decay = 0.09f, Sustain = 0.1f, Hold = 0f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 700f, Volume = 0.9f, Attack = 0.001f, Decay = 0.09f, Sustain = 0.1f, Hold = 0f, Release = 0.07f, Lowpass = 320f },
        ])
        { TailSeconds = 0.55f, TailAmount = 0.55f, Volume = 2.2f },

        // Halden S: a soft, dry thup with the slide's clack after it. No tail: that is the point of it.
        new SfxPreset(GunShot("halden_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.55f, Attack = 0.003f, Decay = 0.03f, Sustain = 0.1f, Hold = 0f, Release = 0.03f, Lowpass = 650f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 95f, Sweep = 0.7f, Volume = 0.6f, Decay = 0.045f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.14f, Delay = 0.035f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 1800f },
        ])
        { Volume = 0.75f },

        // Klt-Varga 74: a hard, heavy bark, made to be heard in bursts: a bright crack on top of a thump.
        new SfxPreset(GunShot("kolt_varga_74"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = 1f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.9f, Decay = 0.035f, Sustain = 0.2f, Hold = 0.01f, Release = 0.04f, Lowpass = 6500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.9f, Decay = 0.04f, Sustain = 0.2f, Hold = 0.01f, Release = 0.04f, Lowpass = 1400f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 82f, Sweep = 0.6f, Volume = 1f, Decay = 0.06f, Sustain = 0.1f, Hold = 0f, Release = 0.035f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 600f, Volume = 0.8f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.1f, Hold = 0f, Release = 0.035f, Lowpass = 300f },
        ])
        { TailSeconds = 0.4f, TailAmount = 0.4f, Volume = 1.6f },

        // Longacre: a deep boom that rolls away, then the bolt worked by hand.
        new SfxPreset(GunShot("longacre"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 8000f, Volume = 1f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 1f, Decay = 0.1f, Sustain = 0.25f, Hold = 0.03f, Release = 0.12f, Lowpass = 2000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = 0.6f, Volume = 1f, Decay = 0.2f, Sustain = 0.2f, Hold = 0f, Release = 0.14f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 500f, Volume = 1f, Attack = 0.001f, Decay = 0.18f, Sustain = 0.2f, Hold = 0f, Release = 0.16f, Lowpass = 260f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.3f, Delay = 0.5f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.34f, Delay = 0.7f, Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3800f },
        ])
        { TailSeconds = 1.2f, TailAmount = 0.6f, Volume = 1.7f },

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

        // A round into water: a plop that rises, and the spray after it.
        new SfxPreset(Impact(SurfaceKind.Water),
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 260f, Sweep = 2.4f, Volume = 0.55f, Attack = 0.002f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.5f, Attack = 0.004f, Decay = 0.07f, Sustain = 0.25f, Hold = 0.03f, Release = 0.14f, Lowpass = 2600f },
        ])
        { Volume = 0.5f },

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

        // A strike: a short rush of air, then a blunt knock with no ring to it.
        new SfxPreset(MeleeSwing,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 1.8f, Volume = 0.5f, Attack = 0.05f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1300f },
        ])
        { Volume = 0.5f },

        // The knock-out: a meaty whack with some volume to it (Gavin, after hearing the first, duller one).
        // A sharp slap on top, a thick mid-range smack, a low thump under it, and a little room so it has size.
        new SfxPreset(MeleeWhack,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6500f, Volume = 1f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3800f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1900f, Volume = 1f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.15f, Hold = 0.01f, Release = 0.05f, Lowpass = 1100f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 800f, Volume = 1f, Attack = 0.001f, Decay = 0.07f, Sustain = 0.1f, Hold = 0f, Release = 0.05f, Lowpass = 420f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.7f, Volume = 1f, Decay = 0.08f, Sustain = 0.1f, Hold = 0f, Release = 0.05f },
        ])
        { TailSeconds = 0.14f, TailAmount = 0.3f, Volume = 2.2f },

        // A strike on a wall or a crate: a blunt knock.
        new SfxPreset(MeleeThud,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 105f, Sweep = 0.7f, Volume = 1f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 0.6f, Attack = 0.001f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 800f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.25f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3000f },
        ])
        { Volume = 1.1f },

        // Voices: four or five short buzzes at wandering pitch, like speech heard through a wall. No words.
        new SfxPreset(VoiceLow, Murmur(118f, [1f, 1.12f, 0.94f, 1.05f], 0.11f, 0.45f))
        { Volume = 0.5f },
        new SfxPreset(VoiceHigh, Murmur(156f, [1.06f, 0.92f, 1.1f, 0.98f, 0.9f], 0.1f, 0.45f))
        { Volume = 0.5f },
        new SfxPreset(VoiceShout, Murmur(190f, [1f, 1.22f, 1.3f], 0.14f, 0.8f))
        { TailSeconds = 0.3f, TailAmount = 0.35f, Volume = 1f },

        // A grunt: one low buzz that falls away, with breath on it.
        new SfxPreset(Grunt,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 132f, Sweep = 0.72f, Duty = 0.3f, Volume = 0.8f, Attack = 0.004f, Decay = 0.09f, Sustain = 0.2f, Hold = 0.02f, Release = 0.06f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.35f, Attack = 0.004f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 900f },
        ])
        { Volume = 0.7f },

        // A gun on a hard floor: two metal knocks and a rattle.
        new SfxPreset(GunClatter,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 1f, Attack = 0.0005f, Decay = 0.025f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Sweep = 0.9f, Volume = 0.35f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.7f, Delay = 0.11f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2800f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 0.4f, Delay = 0.19f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2400f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 0.7f },

        // The alarm: a harsh two-note bell, struck twice.
        new SfxPreset(AlarmBell,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 932f, Duty = 0.5f, Volume = 0.7f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.6f, Hold = 0.12f, Release = 0.1f, VibratoRate = 28f, VibratoDepth = 0.02f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1244f, Duty = 0.5f, Volume = 0.6f, Delay = 0.36f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.6f, Hold = 0.12f, Release = 0.1f, VibratoRate = 28f, VibratoDepth = 0.02f, Lowpass = 3000f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.3f, Volume = 0.6f },

        new SfxPreset(Beep,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1480f, Duty = 0.5f, Volume = 0.5f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.04f, Release = 0.03f, Lowpass = 4000f },
        ])
        { Volume = 0.45f },

        new SfxPreset(Refused,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 150f, Duty = 0.4f, Volume = 0.6f, Attack = 0.003f, Decay = 0.03f, Sustain = 0.7f, Hold = 0.05f, Release = 0.03f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 132f, Duty = 0.4f, Volume = 0.6f, Delay = 0.13f, Attack = 0.003f, Decay = 0.03f, Sustain = 0.7f, Hold = 0.07f, Release = 0.04f, Lowpass = 900f },
        ])
        { Volume = 0.5f },

        new SfxPreset(PickUp,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 660f, Sweep = 1.5f, Volume = 0.6f, Attack = 0.003f, Decay = 0.05f, Sustain = 0.2f, Hold = 0.02f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.25f, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 2200f },
        ])
        { Volume = 0.5f },

        new SfxPreset(GlassBreak,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0.1f, Hold = 0.02f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2900f, Sweep = 1.2f, Duty = 0.2f, Volume = 0.25f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.5f, Delay = 0.09f, Attack = 0.002f, Decay = 0.12f, Sustain = 0.1f, Hold = 0.05f, Release = 0.15f, Lowpass = 6000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 3600f, Sweep = 0.9f, Duty = 0.15f, Volume = 0.15f, Delay = 0.2f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.3f, Volume = 0.8f },

        // An explosion: the crack, then a boom that starts low and falls lower, and a long rumble. Driven hard.
        // A first guess, like every sound here until it has been heard.
        new SfxPreset(Explosion,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 8000f, Volume = 1f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 72f, Sweep = 0.45f, Volume = 1f, Attack = 0.001f, Decay = 0.3f, Sustain = 0.25f, Hold = 0.1f, Release = 0.4f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 1f, Attack = 0.002f, Decay = 0.35f, Sustain = 0.3f, Hold = 0.15f, Release = 0.6f, Lowpass = 380f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.7f, Attack = 0.001f, Decay = 0.18f, Sustain = 0.15f, Hold = 0.05f, Release = 0.3f, Lowpass = 1400f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 500f, Volume = 0.5f, Delay = 0.3f, Attack = 0.05f, Decay = 0.3f, Sustain = 0.2f, Hold = 0.05f, Release = 0.4f, Lowpass = 220f },
        ])
        { TailSeconds = 0.6f, TailAmount = 0.6f, Volume = 2.6f },

        new SfxPreset(SafeTick,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4500f },
        ])
        { Volume = 0.35f },

        // The number: the same tick with a body under it. The difference is the whole of the safe game.
        new SfxPreset(SafeClick,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.8f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 310f, Sweep = 0.8f, Volume = 0.8f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { Volume = 0.7f },

        new SfxPreset(SafeSet,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 140f, Sweep = 0.75f, Volume = 0.9f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3800f, Volume = 0.4f, Delay = 0.09f, Attack = 0.0005f, Decay = 0.015f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2600f },
        ])
        { TailSeconds = 0.12f, TailAmount = 0.25f, Volume = 0.8f },

        new SfxPreset(LaserTrip,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 520f, Sweep = 2.4f, Duty = 0.3f, Volume = 0.6f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.7f, Hold = 0.16f, Release = 0.06f, Lowpass = 5000f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.3f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
        ])
        { Volume = 0.7f },

        new SfxPreset(Plant,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.5f, Attack = 0.004f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 800f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.5f, Delay = 0.08f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3000f },
        ])
        { Volume = 0.55f },

        new SfxPreset(BodyFall,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.5f, Volume = 0.9f, Delay = 0.3f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1300f, Volume = 0.4f, Delay = 0.3f, Attack = 0.003f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.2f, Delay = 0.42f, Attack = 0.003f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 900f },
        ])
        { Volume = 0.6f },
    ];
}
