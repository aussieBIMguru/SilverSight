using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Audio;

/// <summary>
/// The synth and the sounds, measured rather than heard: nobody has listened to these yet. The tests check
/// what can be checked by numbers: that each sound exists, is the right sort of length and level, and that
/// the guns differ from each other in the ways the design says.
/// </summary>
public sealed class SoundTests
{
    public static TheoryData<string> Names => [.. Sounds.All.Select(preset => preset.Name)];

    private static short[] Render(string name) => Synth.Render(Sounds.All.Single(preset => preset.Name == name));

    /// <summary>Loudness: root mean square of the samples, 0 to 1.</summary>
    private static double Level(ReadOnlySpan<short> samples)
    {
        double sum = 0;
        foreach (short sample in samples)
        {
            sum += (double)sample * sample;
        }

        return Math.Sqrt(sum / Math.Max(1, samples.Length)) / short.MaxValue;
    }

    /// <summary>Brightness: how often the wave crosses zero, per second. Hiss is high, a thump is low.</summary>
    private static double Brightness(short[] samples)
    {
        int crossings = 0;
        for (int i = 1; i < samples.Length; i++)
        {
            crossings += (samples[i - 1] < 0) != (samples[i] < 0) ? 1 : 0;
        }

        return crossings * (double)Synth.DefaultSampleRate / samples.Length;
    }

    [Fact]
    public void EveryEventThatMakesNoise_HasASound()
    {
        HashSet<string> names = [.. Sounds.All.Select(preset => preset.Name)];

        Assert.Equal(names.Count, Sounds.All.Count);
        Assert.All(Arsenal.CoreFour, gun => Assert.Contains(Sounds.GunShot(gun.Id), names));
        Assert.All(Enum.GetValues<SurfaceKind>(), kind => Assert.Contains(Sounds.Impact(kind), names));
        Assert.All(
            new[] { Sounds.DryFire, Sounds.ReloadStart, Sounds.ReloadClick, Sounds.WeaponSwitch, Sounds.DoorMove, Sounds.DoorStop, Sounds.Button, Sounds.Hurt, Sounds.LampBreak, Sounds.Land, Sounds.BodyFall },
            name => Assert.Contains(name, names));
    }

    [Fact]
    public void Thunder_IsLoudForTheWholeOfItsWindow_AndNoVoiceAnywhereHasASweepThatCannotBeRendered()
    {
        // SHIPYARD's thunder was silent: one voice had a negative sweep, which has no power, and that
        // turned every sample it touched to nothing. The roll must be heard for as long as it hides a shot.
        short[] thunder = Synth.Render(Sounds.Storm.Single(preset => preset.Name == Sounds.Thunder));
        int window = (int)(new StormDef().ThunderSeconds * Synth.DefaultSampleRate), tenth = Synth.DefaultSampleRate / 10;
        Assert.True(thunder.Length >= window, "The thunder is shorter than the cover it gives.");
        for (int from = 0; from + tenth <= window - tenth; from += tenth)
        {
            Assert.True(Level(thunder.AsSpan(from, tenth)) > 0.05, $"The thunder all but stops {from / (float)Synth.DefaultSampleRate:0.0} s in.");
        }

        Assert.All(Sounds.All.Concat(Sounds.Storm).SelectMany(preset => preset.Voices), voice => Assert.True(voice.Sweep > 0f));

        // And the synth itself no longer falls over one: it is played with no sweep.
        SynthVoice voice = new() { Wave = Waveform.Sine, Frequency = 220f, Hold = 0.2f };
        Assert.Equal(Synth.Render(new SfxPreset("plain", [voice])), Synth.Render(new SfxPreset("plain", [voice with { Sweep = -0.3f }])));
    }

    [Fact]
    public void AManFalling_ScreamsForAboutAsLongAsHeFalls_FadingAllTheWay()
    {
        SfxPreset preset = Sounds.Underworks.Single(one => one.Name == Sounds.FallScream);
        Assert.DoesNotContain(Sounds.All, one => one.Name == preset.Name);
        Assert.All(preset.Voices, voice => Assert.True(voice.Sweep > 0f));
        short[] scream = Synth.Render(preset);
        int second = Synth.DefaultSampleRate;
        Assert.InRange(scream.Length / (float)second, 2.5f, 6f);
        double first = Level(scream.AsSpan(second / 5, second / 2)), middle = Level(scream.AsSpan(second * 3 / 2, second / 2)), last = Level(scream.AsSpan(second * 5 / 2, second / 4));
        Assert.True(first > 0.1 && middle > 0.02, $"{first:0.000}, {middle:0.000}");
        Assert.True(first > middle && middle > last, $"{first:0.000}, {middle:0.000}, {last:0.000}");
        Assert.True(scream.Max(sample => Math.Abs((int)sample)) < short.MaxValue);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Sound_IsAudible_NotClipped_AShortEffect_AndTheSameEveryTime(string name)
    {
        short[] samples = Render(name);

        Assert.InRange(samples.Length / (double)Synth.DefaultSampleRate, 0.01, 2.0);
        Assert.InRange(Level(samples), 0.01, 0.6);
        Assert.True(samples.Max(s => Math.Abs((int)s)) > 2500, "it should have a clear peak");
        Assert.True(samples.Max(s => Math.Abs((int)s)) < short.MaxValue, "it shouldn't hit the ceiling");

        // It ends quietly rather than being cut off, which would click: the last millisecond is near silence.
        int peak = samples.Max(s => Math.Abs((int)s));
        int ending = samples[^22..].Max(s => Math.Abs((int)s));
        Assert.True(ending < peak * 0.2, $"ends at {ending} of a peak of {peak}");

        Assert.Equal(samples, Render(name));
    }

    [Fact]
    public void TheFourGuns_DifferTheWayTheDesignSays()
    {
        short[] wren = Render(Sounds.GunShot("wren9"));
        short[] halden = Render(Sounds.GunShot("halden_s"));
        short[] rifle = Render(Sounds.GunShot("kolt_varga_74"));
        short[] sniper = Render(Sounds.GunShot("longacre"));

        // Compare the shot itself, the first twentieth of a second, so a long tail doesn't swamp the measure.
        static short[] Crack(short[] sound) => sound[..(Synth.DefaultSampleRate / 20)];
        double wrenBright = Brightness(Crack(wren)), haldenBright = Brightness(Crack(halden));
        double rifleBright = Brightness(Crack(rifle)), sniperBright = Brightness(Crack(sniper));
        string measured = $"brightness wren {wrenBright:0}, halden {haldenBright:0}, rifle {rifleBright:0}, sniper {sniperBright:0}; " +
            $"peaks {Peak(wren)}, {Peak(halden)}, {Peak(rifle)}, {Peak(sniper)}";

        // The silenced pistol is much shorter (no tail), quieter and duller.
        Assert.True(samples(halden) < samples(wren) * 0.55, "the silenced shot should be shorter");
        Assert.True(Peak(halden) < Peak(wren) * 0.7, measured);
        Assert.True(haldenBright < wrenBright * 0.6, measured);

        // The sniper rifle is the longest and the deepest; the assault rifle the brightest.
        Assert.True(sniper.Length > rifle.Length * 2);
        Assert.True(sniper.Length > wren.Length * 2);
        Assert.True(sniperBright < rifleBright, measured);
        Assert.True(rifleBright > haldenBright * 1.5, measured);

        // A burst must not smear: the rifle's shot is mostly over before the next one, a tenth of a second on.
        int tenth = Synth.DefaultSampleRate / 10;
        Assert.True(Level(rifle.AsSpan(tenth)) < Level(rifle.AsSpan(0, tenth)) * 0.5);

        static int samples(short[] sound) => sound.Length;
        static int Peak(short[] sound) => sound.Max(s => Math.Abs((int)s));
    }

    [Theory]
    [InlineData("wren9", 0.4)]
    [InlineData("kolt_varga_74", 0.4)]
    [InlineData("longacre", 0.5)]
    public void AnUnsilencedGun_HasWeight_NotJustACrack(string id, double leastLowShare)
    {
        // Play-test, R4: "a bit too pew pew, maybe need a bit more oomph". Oomph is low end: here, how much
        // of the shot's first 0.15 s is left when everything above about 250 Hz is filtered off.
        short[] shot = Render(Sounds.GunShot(id))[..(Synth.DefaultSampleRate * 15 / 100)];
        double lowShare = Level(Synth.Muffle(shot, cutoffHz: 250f)) / Level(shot);

        Assert.True(lowShare >= leastLowShare, $"{id}: only {lowShare:0.00} of the shot is low end");
    }

    [Fact]
    public void TheShotgun_IsABlastOfNoise_WithNothingInItThatSingsOrRises()
    {
        // Play-test, R9: "the shotgun sounds too pew pewy". Its first version had a sine that slid down for
        // over a quarter of a second, and two pump clacks of slow noise, the second pitched above the first.
        SfxPreset preset = Sounds.All.Single(p => p.Name == Sounds.GunShot("harrow12"));

        // Whatever has a pitch is a thump: short, and it hardly moves.
        Assert.All(preset.Voices.Where(voice => voice.Wave != Waveform.Noise), voice =>
        {
            Assert.InRange(voice.Sweep, 0.85f, 1.1f);
            Assert.True(voice.EnvelopeSeconds <= 0.12f, $"a pitched layer lasts {voice.EnvelopeSeconds:0.00} s");
            Assert.True(voice.Frequency <= 120f);
        });

        // The pump comes after the blast, and its second clack is duller than its first, not brighter.
        SynthVoice[] pump = [.. preset.Voices.Where(voice => voice.Delay > 0.2f).OrderBy(voice => voice.Delay)];
        Assert.Equal(4, pump.Length);
        Assert.True(pump[2..].Max(voice => voice.Lowpass) < pump[..2].Max(voice => voice.Lowpass));
        Assert.True(pump[2..].Min(voice => voice.Lowpass) < pump[..2].Min(voice => voice.Lowpass));

        // And it has more weight than the pistol.
        int span = Synth.DefaultSampleRate * 15 / 100;
        double low = Level(Synth.Muffle(Render(Sounds.GunShot("harrow12"))[..span], cutoffHz: 250f));
        double pistolLow = Level(Synth.Muffle(Render(Sounds.GunShot("wren9"))[..span], cutoffHz: 250f));
        Assert.True(low > pistolLow, $"low end {low:0.000} against the pistol's {pistolLow:0.000}");
    }

    [Theory]
    [InlineData("wren9")]
    [InlineData("kolt_varga_74")]
    [InlineData("longacre")]
    [InlineData("harrow12")]
    public void AGunshot_DoesNotSwoopDownInPitch_LikeAZap(string id)
    {
        // A tone that falls a long way fast is what makes a "pew". No pitched layer of a gun may fall by
        // more than an octave.
        SfxPreset preset = Sounds.All.Single(p => p.Name == Sounds.GunShot(id));

        Assert.All(
            preset.Voices.Where(voice => voice.Wave != Waveform.Noise),
            voice => Assert.InRange(voice.Sweep, 0.5f, 1.2f));
    }

    [Fact]
    public void TheUnsilencedPistol_IsNotWeakBesideTheRifle()
    {
        // Play-test, R4: "pistol a bit weak when unsilenced". Loudness over the shot's first tenth of a second.
        int tenth = Synth.DefaultSampleRate / 10;
        double wren = Level(Render(Sounds.GunShot("wren9")).AsSpan(0, tenth));
        double rifle = Level(Render(Sounds.GunShot("kolt_varga_74")).AsSpan(0, tenth));
        // The silenced shot is over in less than a tenth of a second; pad it with silence to compare like with like.
        short[] silencedShot = new short[tenth];
        short[] halden = Render(Sounds.GunShot("halden_s"));
        halden.AsSpan(0, Math.Min(tenth, halden.Length)).CopyTo(silencedShot);
        double silenced = Level(silencedShot);

        Assert.True(wren >= rifle * 0.9, $"pistol {wren:0.000} against rifle {rifle:0.000}");
        Assert.True(wren > silenced * 2.5, $"pistol {wren:0.000} against silenced {silenced:0.000}");
    }

    [Fact]
    public void TheKnockOut_IsAMeatyWhack_LouderThanAKnockOnAWall_OrABulletInABody()
    {
        // Play-test, R4: "ideally the knockout is a meatier thwack/wack noise, got some volume to it".
        short[] whack = Render(Sounds.MeleeWhack), thud = Render(Sounds.MeleeThud), bullet = Render(Sounds.Impact(SurfaceKind.Flesh));
        int span = Synth.DefaultSampleRate * 8 / 100;

        double whackLevel = Level(whack.AsSpan(0, span));
        Assert.True(whackLevel > Level(thud.AsSpan(0, Math.Min(span, thud.Length))) * 1.5);
        Assert.True(whackLevel > Level(bullet.AsSpan(0, Math.Min(span, bullet.Length))) * 1.5);

        // Meaty: plenty of mid and low, not a click. Loud: about as loud as the pistol.
        double lowAndMid = Level(Synth.Muffle(whack[..span], cutoffHz: 900f)) / whackLevel;
        Assert.True(lowAndMid > 0.5, $"only {lowAndMid:0.00} of it is below about 900 Hz");
        Assert.True(whackLevel > Level(Render(Sounds.GunShot("wren9")).AsSpan(0, span)) * 0.75);
    }

    [Fact]
    public void Impacts_SoundDifferentBySurface()
    {
        double metal = Brightness(Render(Sounds.Impact(SurfaceKind.Metal)));
        double glass = Brightness(Render(Sounds.Impact(SurfaceKind.Glass)));
        double wood = Brightness(Render(Sounds.Impact(SurfaceKind.Wood)));
        double flesh = Brightness(Render(Sounds.Impact(SurfaceKind.Flesh)));

        Assert.True(glass > wood * 2);
        Assert.True(metal > wood);
        Assert.True(flesh < metal * 0.5);
    }

    [Fact]
    public void Tail_MakesASoundLonger_AndItFadesOut()
    {
        SfxPreset dry = new("dry", [new SynthVoice { Wave = Waveform.Noise, Frequency = 4000f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0f }]);
        SfxPreset wet = dry with { TailSeconds = 0.4f };

        short[] drySamples = Synth.Render(dry), wetSamples = Synth.Render(wet);

        Assert.True(wetSamples.Length > drySamples.Length + Synth.DefaultSampleRate * 0.35);
        double early = Level(wetSamples.AsSpan(drySamples.Length, 2000));
        double late = Level(wetSamples.AsSpan(wetSamples.Length - 2000));
        Assert.True(early > 0.002, "the tail should be heard after the dry sound ends");
        Assert.True(late < early * 0.3);
    }

    [Fact]
    public void Muffle_TakesTheHighsOff_AndMakesItQuieter()
    {
        short[] clear = Render(Sounds.GunShot("kolt_varga_74"));

        short[] muffled = Synth.Muffle(clear);

        Assert.Equal(clear.Length, muffled.Length);
        Assert.True(Brightness(muffled) < Brightness(clear) * 0.5);
        Assert.True(Level(muffled) < Level(clear));
        Assert.True(Level(muffled) > 0.01, "it should still be heard");
    }

    [Fact]
    public void Envelope_RisesHoldsAndFalls()
    {
        SynthVoice voice = new() { Delay = 0.1f, Attack = 0.1f, Decay = 0.1f, Sustain = 0.5f, Hold = 0.1f, Release = 0.1f };

        Assert.Equal(0f, Synth.Envelope(voice, 0.05f));
        Assert.Equal(0.5f, Synth.Envelope(voice, 0.15f), 3);
        Assert.Equal(1f, Synth.Envelope(voice, 0.2f), 3);
        Assert.Equal(0.5f, Synth.Envelope(voice, 0.35f), 3);
        Assert.Equal(0.25f, Synth.Envelope(voice, 0.45f), 3);
        Assert.Equal(0f, Synth.Envelope(voice, 0.6f));
    }

    [Fact]
    public void Wav_HasAProperHeader_AndTheSamples()
    {
        string path = Path.Combine(Path.GetTempPath(), "silversight-" + Guid.NewGuid().ToString("N") + ".wav");
        try
        {
            Synth.SaveWav(path, [0, 1000, -1000, short.MaxValue]);
            byte[] bytes = File.ReadAllBytes(path);

            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.Equal(44 + 8, bytes.Length);
            Assert.Equal(Synth.DefaultSampleRate, BitConverter.ToInt32(bytes, 24));
            Assert.Equal(1000, BitConverter.ToInt16(bytes, 46));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ASoundToTheRight_IsPlayedOnTheRight_AndQuieterWithDistance()
    {
        Level level = TestLevels.OneRoom();
        LevelState state = new(level);
        N.Vector3 ear = new(5f, 1.6f, 5f);

        // Facing north (−Z), east (+X) is to the right.
        SoundPlacement right = SoundDirector.Place(level, state, new N.Vector3(8f, 1f, 5f), 20f, ear, 0, yaw: 0f);
        SoundPlacement left = SoundDirector.Place(level, state, new N.Vector3(2f, 1f, 5f), 20f, ear, 0, yaw: 0f);
        SoundPlacement ahead = SoundDirector.Place(level, state, new N.Vector3(5f, 1f, 1f), 20f, ear, 0, yaw: 0f);
        SoundPlacement tooFar = SoundDirector.Place(level, state, new N.Vector3(9f, 1f, 9f), 3f, ear, 0, yaw: 0f);

        Assert.Equal(SoundDirector.WidestPan, right.Pan, 2);
        Assert.Equal(-SoundDirector.WidestPan, left.Pan, 2);
        Assert.Equal(0f, ahead.Pan, 2);
        Assert.True(right.Volume > 0.8f && ahead.Volume < right.Volume);
        Assert.Equal(0f, tooFar.Volume);
    }

    [Fact]
    public void ASoundBehindAShutDoor_IsMuffled_AndSeemsToComeFromTheDoorway()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door"));
        LevelState state = new(level);
        N.Vector3 ear = new(3f, 1.6f, 1f);
        int east = level.RoomIndex("east");

        // The listener faces north in the east room; the doorway is to his left and behind, the source beyond it.
        SoundPlacement shut = SoundDirector.Place(level, state, new N.Vector3(-3f, 1f, 3f), 40f, ear, east, yaw: 0f);
        state.DoorOpen[0] = 1f;
        SoundPlacement open = SoundDirector.Place(level, state, new N.Vector3(-3f, 1f, 3f), 40f, ear, east, yaw: 0f);

        Assert.True(shut.Muffled);
        Assert.False(open.Muffled);
        Assert.True(open.Volume > shut.Volume);
        Assert.True(shut.Pan < -0.3f);
    }
}
