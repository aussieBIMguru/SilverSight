using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// What using things sounds like (R14 play-test: "more sfx for things like using items", "general noises for
// hacking, copying files, etc."). Each kind of thing picked up and each kind of device has its own noise
// now, where before there was one pip for all of them. First guesses, not yet heard.
public static partial class Sounds
{
    /// <summary>A card picked up: a flick of plastic.</summary>
    public const string PickCard = "pick_card";

    /// <summary>A key picked up: it rings.</summary>
    public const string PickKey = "pick_key";

    /// <summary>A gadget picked up: something with weight, and a small pip as it wakes.</summary>
    public const string PickGadget = "pick_gadget";

    /// <summary>Body armour put on: a zip.</summary>
    public const string PickArmour = "pick_armour";

    /// <summary>One beat of your own heart, when you are badly hurt.</summary>
    public const string Heartbeat = "heartbeat";

    /// <summary>What is heard under a shot when few are left in the gun.</summary>
    public const string LastRounds = "last_rounds";

    /// <summary>Papers picked up.</summary>
    public const string PickPaper = "pick_paper";

    /// <summary>A card through a reader, and the reader's yes.</summary>
    public const string CardSwipe = "card_swipe";

    /// <summary>A key turned in a lock.</summary>
    public const string KeyTurn = "key_turn";

    /// <summary>A terminal doing as it was told: keys, and the machine answering.</summary>
    public const string TerminalDone = "terminal_done";

    /// <summary>One key on a terminal: moving through its menu.</summary>
    public const string TerminalKey = "terminal_key";

    /// <summary>A breaker thrown, or a generator's switch: a heavy clack and a hum dying.</summary>
    public const string Breaker = "breaker";

    /// <summary>A safe's door: the bolts, then the hinge.</summary>
    public const string SafeOpen = "safe_open";

    /// <summary>Files copied: three rising pips.</summary>
    public const string CopyDone = "copy_done";

    /// <summary>The decoder working on a lock: a two-note chirp, over and over.</summary>
    public const string DecoderChirp = "decoder_chirp";

    /// <summary>The cricket landing and starting up: a thin rising whistle, to say it is working.</summary>
    public const string LureWhistle = "lure_whistle";

    /// <summary>Birds starting up again in the trees after the shooting has stopped: two calls, one near and one far.</summary>
    public const string Birds = "birds_after";

    /// <summary>The cricket chirping: two quick dry notes.</summary>
    public const string LureChirp = "lure_chirp";

    /// <summary>The stun device: a short hard buzz.</summary>
    public const string StunBuzz = "stun_buzz";

    /// <summary>A camera jammed: a warble falling into static.</summary>
    public const string Jammed = "jammed";

    /// <summary>The radio opening: a click and a breath of static, before your handler speaks.</summary>
    public const string RadioClick = "radio_click";

    /// <summary>Data going down a wire while files copy. A loop.</summary>
    public const string DataLoop = "loop_data";

    /// <summary>The data loop's length in seconds.</summary>
    public const float DataLoopSeconds = 1.6f;

    /// <summary>Renders the data loop: quick square pips at pitches that never settle, like a tape drive talking.</summary>
    public static short[] RenderDataLoop(int sampleRate = Synth.DefaultSampleRate)
    {
        const int pips = 32;
        float each = DataLoopSeconds / pips;
        List<SynthVoice> voices = [];
        uint state = 0xC0FFEE11;
        for (int i = 0; i < pips; i++)
        {
            state = state * 1664525u + 1013904223u;
            float pitch = 700f + (state >> 24) % 9 * 190f;

            // One in five is a gap: it stutters.
            if ((state >> 16) % 5 == 0)
            {
                continue;
            }

            voices.Add(new SynthVoice
            {
                Wave = Waveform.Square, Frequency = pitch, Duty = 0.5f, Volume = 0.35f, Delay = i * each, Attack = 0.001f, Decay = each * 0.2f, Sustain = 0.7f,
                Hold = each * 0.4f, Release = each * 0.15f, Lowpass = 3600f,
            });
        }

        short[] rendered = Synth.Render(new SfxPreset(DataLoop, voices) { Volume = 0.5f }, sampleRate);
        short[] loop = new short[(int)MathF.Round(DataLoopSeconds * sampleRate)];
        Array.Copy(rendered, loop, Math.Min(rendered.Length, loop.Length));
        return loop;
    }

    private static readonly SfxPreset[] Gear =
    [
        new SfxPreset(PickCard,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4200f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2300f, Sweep = 1.3f, Duty = 0.3f, Volume = 0.25f, Delay = 0.02f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f },
        ])
        { Volume = 0.55f },

        new SfxPreset(PickKey,
        [
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 3100f, Volume = 0.4f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.1f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 3950f, Volume = 0.35f, Delay = 0.05f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.1f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 3500f, Volume = 0.3f, Delay = 0.11f, Attack = 0.001f, Decay = 0.07f, Sustain = 0.1f, Hold = 0f, Release = 0.12f },
        ])
        { Volume = 0.5f },

        new SfxPreset(PickGadget,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 180f, Sweep = 0.6f, Volume = 0.7f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 2000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1320f, Duty = 0.5f, Volume = 0.25f, Delay = 0.1f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.6f, Hold = 0.03f, Release = 0.03f, Lowpass = 3600f },
        ])
        { Volume = 0.6f },

        // A vest going on (Gavin, 1 Jan 2027: "a zipping up noise like youre putting it on"): cloth, the teeth of the zip running up, faster
        // and higher, and the tab dropping at the top.
        new SfxPreset(PickArmour,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.5f, Attack = 0.02f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 95f, Sweep = 2.7f, Volume = 0.42f, Delay = 0.13f, Attack = 0.03f, Decay = 0.05f, Sustain = 0.85f, Hold = 0.3f, Release = 0.02f, Lowpass = 5200f, Highpass = 1300f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Sweep = 1.9f, Volume = 0.4f, Delay = 0.13f, Attack = 0.04f, Decay = 0.05f, Sustain = 0.8f, Hold = 0.29f, Release = 0.03f, Lowpass = 5000f, Highpass = 1500f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2300f, Duty = 0.3f, Volume = 0.3f, Delay = 0.53f, Attack = 0.0005f, Decay = 0.018f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 4200f },
        ])
        { Volume = 0.75f },

        // Two soft thumps close together, heard from the inside: you are badly hurt.
        new SfxPreset(Heartbeat,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.6f, Volume = 1f, Attack = 0.006f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = 0.6f, Volume = 0.75f, Delay = 0.2f, Attack = 0.006f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 400f, Volume = 0.3f, Attack = 0.004f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 200f },
        ])
        { Volume = 1f },

        // The magazine running out, heard under the shot: a dry, hollow tick with nothing behind it.
        new SfxPreset(LastRounds,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1450f, Sweep = 0.8f, Duty = 0.3f, Volume = 0.5f, Delay = 0.03f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 3800f, Highpass = 700f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.4f, Delay = 0.03f, Attack = 0.0005f, Decay = 0.015f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 4600f, Highpass = 1800f },
        ])
        { Volume = 0.7f },

        new SfxPreset(PickPaper,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 1.6f, Volume = 0.5f, Attack = 0.02f, Decay = 0.07f, Sustain = 0.2f, Hold = 0.02f, Release = 0.05f, Lowpass = 2200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Sweep = 0.8f, Volume = 0.35f, Delay = 0.13f, Attack = 0.01f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2400f },
        ])
        { Volume = 0.5f },

        // The card's drag through the slot, then the reader's high pip.
        new SfxPreset(CardSwipe,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Sweep = 1.8f, Volume = 0.5f, Attack = 0.01f, Decay = 0.06f, Sustain = 0.3f, Hold = 0.02f, Release = 0.02f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1760f, Duty = 0.5f, Volume = 0.4f, Delay = 0.16f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.07f, Release = 0.03f, Lowpass = 4200f },
        ])
        { Volume = 0.55f },

        // In, round, and the bolt going back.
        new SfxPreset(KeyTurn,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 0.8f, Volume = 0.35f, Delay = 0.08f, Attack = 0.01f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1800f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 130f, Sweep = 0.6f, Volume = 0.8f, Delay = 0.2f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.45f, Delay = 0.2f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1900f },
        ])
        { TailSeconds = 0.1f, TailAmount = 0.2f, Volume = 0.7f },

        // Three keys struck, and two tones back from the machine.
        new SfxPreset(TerminalDone,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4600f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.4f, Delay = 0.06f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4900f, Volume = 0.4f, Delay = 0.11f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3400f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Duty = 0.5f, Volume = 0.3f, Delay = 0.2f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.04f, Release = 0.02f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1320f, Duty = 0.5f, Volume = 0.3f, Delay = 0.28f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.06f, Release = 0.03f, Lowpass = 3600f },
        ])
        { Volume = 0.55f },

        new SfxPreset(TerminalKey,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4400f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.009f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Duty = 0.5f, Volume = 0.15f, Decay = 0.015f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2400f },
        ])
        { Volume = 0.45f },

        new SfxPreset(Breaker,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 0.9f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 2200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 100f, Sweep = 0.35f, Volume = 0.35f, Delay = 0.05f, Attack = 0.01f, Decay = 0.2f, Sustain = 0.3f, Hold = 0.1f, Release = 0.4f, Lowpass = 500f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 0.9f },

        new SfxPreset(SafeOpen,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.6f, Volume = 1f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.6f, Volume = 0.9f, Delay = 0.14f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 210f, Sweep = 1.5f, Volume = 0.2f, Delay = 0.3f, Attack = 0.05f, Decay = 0.1f, Sustain = 0.6f, Hold = 0.2f, Release = 0.15f, Lowpass = 900f, VibratoRate = 9f, VibratoDepth = 0.05f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 0.9f },

        new SfxPreset(CopyDone,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Duty = 0.5f, Volume = 0.35f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.05f, Release = 0.02f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1108f, Duty = 0.5f, Volume = 0.35f, Delay = 0.1f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.05f, Release = 0.02f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1320f, Duty = 0.5f, Volume = 0.35f, Delay = 0.2f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.7f, Hold = 0.12f, Release = 0.05f, Lowpass = 4000f },
        ])
        { Volume = 0.55f },

        new SfxPreset(DecoderChirp,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1480f, Duty = 0.4f, Volume = 0.4f, Attack = 0.002f, Decay = 0.015f, Sustain = 0.6f, Hold = 0.02f, Release = 0.015f, Lowpass = 4000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1976f, Duty = 0.4f, Volume = 0.4f, Delay = 0.06f, Attack = 0.002f, Decay = 0.015f, Sustain = 0.6f, Hold = 0.02f, Release = 0.02f, Lowpass = 4400f },
        ])
        { Volume = 0.45f },

        new SfxPreset(LureWhistle,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1500f, Sweep = 0.9f, Volume = 0.5f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.35f, Release = 0.12f, Lowpass = 5200f, VibratoRate = 9f, VibratoDepth = 0.02f },
        ])
        { Volume = 0.55f },

        new SfxPreset(Birds,
        [
            // One bird near, a falling pair; one far, a rising three. Under two seconds: it is an effect, not a loop.
            new SynthVoice { Wave = Waveform.Sine, Frequency = 3100f, Sweep = 0.75f, Volume = 0.7f, Delay = 0.3f, Attack = 0.01f, Decay = 0.05f, Sustain = 0.6f, Hold = 0.09f, Release = 0.06f, VibratoRate = 28f, VibratoDepth = 0.03f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2700f, Sweep = 0.75f, Volume = 0.7f, Delay = 0.55f, Attack = 0.01f, Decay = 0.05f, Sustain = 0.6f, Hold = 0.12f, Release = 0.08f, VibratoRate = 28f, VibratoDepth = 0.03f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 4200f, Sweep = 0.3f, Volume = 0.4f, Delay = 1.3f, Attack = 0.01f, Decay = 0.03f, Sustain = 0.7f, Hold = 0.06f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 4500f, Sweep = 0.3f, Volume = 0.4f, Delay = 1.48f, Attack = 0.01f, Decay = 0.03f, Sustain = 0.7f, Hold = 0.06f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 4800f, Sweep = 0.3f, Volume = 0.4f, Delay = 1.66f, Attack = 0.01f, Decay = 0.03f, Sustain = 0.7f, Hold = 0.09f, Release = 0.07f },
        ])
        { Volume = 0.9f },

        new SfxPreset(LureChirp,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 3300f, Duty = 0.25f, Volume = 0.35f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.5f, Hold = 0.03f, Release = 0.02f, Lowpass = 5200f, VibratoRate = 55f, VibratoDepth = 0.08f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 3300f, Duty = 0.25f, Volume = 0.35f, Delay = 0.11f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.5f, Hold = 0.03f, Release = 0.03f, Lowpass = 5200f, VibratoRate = 55f, VibratoDepth = 0.08f },
        ])
        { Volume = 0.5f },

        new SfxPreset(StunBuzz,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 120f, Duty = 0.2f, Volume = 0.5f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.8f, Hold = 0.18f, Release = 0.05f, Lowpass = 3000f, VibratoRate = 60f, VibratoDepth = 0.2f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.3f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.6f, Hold = 0.15f, Release = 0.06f, Lowpass = 4200f },
        ])
        { Volume = 0.5f },

        new SfxPreset(Jammed,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1700f, Sweep = 0.35f, Duty = 0.3f, Volume = 0.4f, Attack = 0.003f, Decay = 0.08f, Sustain = 0.6f, Hold = 0.1f, Release = 0.08f, Lowpass = 3600f, VibratoRate = 34f, VibratoDepth = 0.12f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.35f, Delay = 0.12f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.4f, Hold = 0.1f, Release = 0.15f, Lowpass = 3800f },
        ])
        { Volume = 0.55f },

        new SfxPreset(RadioClick,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.006f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 0.3f, Delay = 0.01f, Attack = 0.004f, Decay = 0.05f, Sustain = 0.5f, Hold = 0.05f, Release = 0.06f, Lowpass = 2400f },
        ])
        { Volume = 0.5f },
    ];
}