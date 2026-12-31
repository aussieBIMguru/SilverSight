using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Game.Design;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Screens;

/// <summary>
/// What came of Gavin's first play of the paper front end (R14, "Feedback"): the desk's noises, the music's
/// lengths, voices for the hurt, the knock and the flash of a hit, and the line that says a mission has failed.
/// </summary>
public sealed class PlaytestFeedbackTests : IDisposable
{
    private const float Step = 1f / 60f;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-feedback-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ScreenFlow NewFlow() => new(new FileCabinet(Path.Combine(_folder, "files")), null);

    private static string? Pressed(ScreenFlow flow, FlowKey key)
    {
        FlowScreen before = flow.Screen;
        int pick = flow.Picked, spread = flow.Spread;
        bool shredding = before == FlowScreen.Shred && flow.Shredding >= 0 && pick == 1 && key == FlowKey.Confirm;
        flow.Press(key);
        return FlowSounds.ForPress(before, pick, spread, key, shredding, flow);
    }

    [Fact]
    public void TheDesk_SoundsLikePaper_ADrawerOpens_PagesTurn_AndGoingInIsAStamp()
    {
        ScreenFlow flow = NewFlow();
        flow.SkipIntro();
        Assert.Equal(FlowScreen.Title, flow.Screen);

        Assert.Equal(Sounds.Drawer, Pressed(flow, FlowKey.Other));
        Assert.Equal(Sounds.PaperMove, Pressed(flow, FlowKey.Down));
        Assert.Equal(Sounds.PaperMove, Pressed(flow, FlowKey.Up));
        Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(FlowScreen.Clearance, flow.Screen);
        Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(FlowScreen.Cases, flow.Screen);

        // The pick starts on the newest open case: the stand-in. Opening it, turning its pages, and going in.
        Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(FlowScreen.Dossier, flow.Screen);
        // A dossier has as many spreads as its words need (R20): never fewer than three.
        Assert.True(flow.SpreadCount >= ScreenFlow.LeastSpreads);
        for (int turn = 1; turn < flow.SpreadCount; turn++)
        {
            Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
        }

        Assert.Equal(Sounds.Stamp, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(FlowScreen.Mission, flow.Screen);
    }

    [Fact]
    public void ACaseThatIsntBuilt_IsRefusedAloud()
    {
        ScreenFlow flow = NewFlow();
        Assert.True(flow.JumpTo("cases"));
        while (flow.Picked > 0)
        {
            flow.Press(FlowKey.Up);
        }

        // Case 1 is built now; case 2 is the first that isn't.
        flow.Press(FlowKey.Down);
        Assert.Equal(Sounds.Refused, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(FlowScreen.Cases, flow.Screen);
    }

    [Fact]
    public void TheSpy_HasThreeShutters_ThenTheShot_ThenTheLens_AndASkipPlaysOnlyTheLast()
    {
        List<string> heard = [];
        float clock = -1f;
        for (float now = 0f; now <= ScreenFlow.SpySeconds; now += Step)
        {
            FlowSounds.Passed(FlowScreen.Spy, clock, now, heard);
            clock = now;
        }

        Assert.Equal([Sounds.Shutter, Sounds.Shutter, Sounds.Shutter, Sounds.GunShot("halden_s"), Sounds.GlassBreak], heard);

        // Jumping the whole sequence in one frame is a skip: one sound, not five at once.
        List<string> skipped = [];
        FlowSounds.Passed(FlowScreen.Spy, 0.2f, ScreenFlow.SpySeconds, skipped);
        Assert.Equal([Sounds.GlassBreak], skipped);

        // Every sound named is one the game has.
        HashSet<string> known = [.. Sounds.All.Select(preset => preset.Name)];
        Assert.All(FlowSounds.Timed, timed => Assert.Contains(timed.Sound, known));
    }

    [Fact]
    public void TheTheme_LastsTheCreditsAndTheSpy_AndTheDesksLoopIsExactlyItsBeats()
    {
        float intro = Music.RenderIntro().Length / (float)Synth.DefaultSampleRate;
        Assert.InRange(intro, 9f, ScreenFlow.CreditsSeconds + ScreenFlow.SpySeconds + 0.5f);

        short[] desk = Music.RenderDesk();
        Assert.Equal((int)MathF.Round(Music.DeskBeats * 60f / Music.DeskTempo * Synth.DefaultSampleRate), desk.Length);

        // It repeats without a click: silent at its very end, and it is not silence throughout.
        Assert.All(desk[^200..], sample => Assert.InRange(sample, (short)-300, (short)300));
        Assert.Contains(desk, sample => Math.Abs((int)sample) > 4000);
        Assert.Equal(440f, Music.Hertz(69), 3);
    }

    [Fact]
    public void EveryCryHasItsSound_AndThereIsARangeOfEach()
    {
        HashSet<string> known = [.. Sounds.All.Select(preset => preset.Name)];
        HashSet<string> cries = [];
        for (int i = 0; i < 12; i++)
        {
            cries.Add(Sounds.GruntOf(i));
            cries.Add(Sounds.DeathOf(i));
            cries.Add(Sounds.KnockOutOf(i));
            cries.Add(Sounds.HurtOf(i));
        }

        Assert.Equal(Sounds.Grunts + Sounds.Deaths + Sounds.KnockOuts + Sounds.Hurts, cries.Count);
        Assert.All(cries, cry => Assert.Contains(cry, known));
        Assert.True(Sounds.Grunts >= 3 && Sounds.Deaths >= 3 && Sounds.KnockOuts >= 2);
        Assert.Contains(Sounds.HitMark, known);
        Assert.Contains(Sounds.HitTaken, known);
    }

    [Fact]
    public void AGuardAndAHostageHaveVoices_AWomansIsHigher_AndAPosedFigureHasNone()
    {
        Level rig = Level.Build(HalcyonRig.Build(out _, RigGuards.All));
        int Figure(string id) => Enumerable.Range(0, rig.Figures.Count).First(i => rig.Figures[i].Def.Id == id);

        Assert.True(SoundDirector.VoiceOf(rig, Figure("crew.hand"), out float man));
        Assert.True(SoundDirector.VoiceOf(rig, Figure("crew.engineer"), out float woman));
        Assert.True(SoundDirector.VoiceOf(rig, Figure("guard.mess"), out _));
        Assert.True(woman > man);
        Assert.False(SoundDirector.VoiceOf(rig, -1, out _));

        Level plain = TestLevels.OneRoom(b => b.Figure("statue", "room", new N.Vector3(5f, 0f, 8f), 0f, "idle", "guard"));
        Assert.False(SoundDirector.VoiceOf(plain, 0, out _));
    }

    [Fact]
    public void ABlast_KnocksYouAwayFromIt_ALittle_AndTheGroundStopsYou()
    {
        GameSim sim = new(TestLevels.OneRoom(), new N.Vector3(5f, 0f, 5f), 0f);
        for (int i = 0; i < 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        N.Vector3 before = sim.Player.Position;
        sim.Explode(before + new N.Vector3(0f, 1f, 2f), 6f, 10f);
        Assert.True(sim.Vitals.Health < SilverSight.Sim.Player.PlayerVitals.MaxHealth);
        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        // The blast was to the +Z side: the knock is towards −Z, and small.
        N.Vector3 moved = sim.Player.Position - before;
        Assert.InRange(moved.Z, -0.2f, -0.02f);
        Assert.Equal(0f, moved.X, 2);
        Assert.Equal(0f, sim.Player.Velocity.Length(), 2);
    }

    [Fact]
    public void AFailedMission_SaysSoForAsLongAsYouPlayOn()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Person("doctor", "room", new N.Vector3(5f, 0f, 8f), 180f, "coat_woman", FigureRole.Civilian);
            b.Mission = new MissionDef("Test")
            {
                Objectives = [new ObjectiveDef("keep", ObjectiveKind.Protect, "Keep the doctor alive") { Targets = ["doctor"] }, new ObjectiveDef("never", ObjectiveKind.Reach, "Go nowhere") { Targets = ["nowhere"] }],
            };
        });
        GameSim sim = new(level, new N.Vector3(5f, 0f, 1.2f), 0f);
        HudDirector hud = new();
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(hud.Build(sim, default, false).MissionFailed);

        sim.Figures.Hurt(0, 1000f, sim.Seconds, sim.Events);
        for (int i = 0; i < 300; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(hud.Build(sim, default, false).MissionFailed);
    }
    [Fact]
    public void EachKindOfThing_HasItsOwnNoise_ToPickUpAndToUse()
    {
        HashSet<string> known = [.. Sounds.All.Select(preset => preset.Name)];
        Assert.All(Enum.GetValues<ItemKind>(), kind => Assert.Contains(SoundDirector.PickUpSound(kind), known));
        Assert.All(Enum.GetValues<DeviceKind>(), kind => Assert.Contains(SoundDirector.DeviceSound(kind), known));

        // A card, a key, a gadget and papers are told apart by ear; so are a reader, a lock, a terminal and a safe.
        string[] picked = [SoundDirector.PickUpSound(ItemKind.Card), SoundDirector.PickUpSound(ItemKind.Key), SoundDirector.PickUpSound(ItemKind.Decoder), SoundDirector.PickUpSound(ItemKind.Quest)];
        string[] used = [SoundDirector.DeviceSound(DeviceKind.CardReader), SoundDirector.DeviceSound(DeviceKind.KeyLock), SoundDirector.DeviceSound(DeviceKind.Terminal), SoundDirector.DeviceSound(DeviceKind.Safe)];
        Assert.Equal(4, picked.Distinct().Count());
        Assert.Equal(4, used.Distinct().Count());
        Assert.Contains(Sounds.CopyDone, known);
        Assert.Contains(Sounds.DecoderChirp, known);
        Assert.Contains(Sounds.RadioClick, known);
    }

    [Fact]
    public void TheLevelsTwoThemes_AreOneLength_SoOneFadesIntoTheOther_AndEveryLoopIsExactlyItsBeats()
    {
        short[] calm = Music.RenderLevelCalm(), tense = Music.RenderLevelTense(), dossier = Music.RenderDossier(), data = Sounds.RenderDataLoop();

        Assert.Equal(calm.Length, tense.Length);
        Assert.Equal((int)MathF.Round(Music.LevelBeats * 60f / Music.LevelTempo * Synth.DefaultSampleRate), calm.Length);
        Assert.Equal((int)MathF.Round(Music.DossierBeats * 60f / Music.DossierTempo * Synth.DefaultSampleRate), dossier.Length);
        Assert.Equal((int)MathF.Round(Sounds.DataLoopSeconds * Synth.DefaultSampleRate), data.Length);
        Assert.All((short[][])[calm, tense, dossier, data], loop => Assert.Contains(loop, sample => Math.Abs((int)sample) > 3000));

        // The tense one is the busier: more of it is loud.
        static double Level(short[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);
        Assert.True(Level(tense) > Level(calm) * 1.3);
    }

    [Fact]
    public void AGuitarString_SoundsAtItsNote_DiesWhenMuted_AndRunsRoundTheEndOfTheLoop_AndTheAmplifierNeverClips()
    {
        const int rate = Synth.DefaultSampleRate;
        uint seed = 1;
        float[] open = new float[rate], muted = new float[rate], late = new float[rate];
        Music.AddString(open, rate, 45, 0f, 0.8f, 0.5f, 1.4f, ref seed);
        Music.AddString(muted, rate, 45, 0f, 0.8f, 0.5f, 0.06f, ref seed);
        Music.AddString(late, rate, 45, 0.95f, 0.3f, 0.5f, 1.4f, ref seed);

        // A at 110 Hz: the wave repeats every 200.5 samples, and not at a semitone either side of that.
        float Repeats(int lag)
        {
            float same = 0f, power = 0f;
            for (int i = rate / 10; i < rate * 6 / 10; i++)
            {
                same += open[i] * open[i + lag];
                power += open[i] * open[i];
            }

            return same / power;
        }

        Assert.True(Repeats(200) > 0.85f, $"{Repeats(200)}");
        Assert.True(Repeats(200) > Repeats(189) + 0.1f && Repeats(200) > Repeats(212) + 0.1f, $"{Repeats(189)} {Repeats(200)} {Repeats(212)}");
        static float Loud(float[] samples, int from, int to) => MathF.Sqrt(samples[from..to].Sum(sample => sample * sample) / (to - from));
        Assert.True(Loud(open, rate / 2, rate * 7 / 10) > 0.02f);
        Assert.True(Loud(muted, rate / 2, rate * 7 / 10) < Loud(open, rate / 2, rate * 7 / 10) * 0.05f);
        Assert.Equal(0f, Loud(open, rate * 9 / 10, rate));
        Assert.True(Loud(late, 0, rate / 10) > 0.02f, "a note cut by the end of the loop should carry on at its start");

        Music.Amplify(open, Music.RhythmDriveTense, rate);
        Assert.All(open, sample => Assert.InRange(sample, -1f, 1f));
    }

    [Fact]
    public void TheTheme_Tightens_WhenTheAlarmRings_AndNotOtherwise()
    {
        GameSim sim = new(TestLevels.OneRoom(), new N.Vector3(5f, 0f, 5f), 0f);

        Assert.False(SoundDirector.Hunted(sim, alarm: false));
        Assert.True(SoundDirector.Hunted(sim, alarm: true));
    }

    [Fact]
    public void EverySpokenLine_HasAClipNameOfItsOwn_AndAGuardsVoiceIsHisOwn()
    {
        IReadOnlyList<VoiceLine> lines = Voices.AllLines();
        Assert.True(lines.Count > 200);
        Assert.Equal(4, Enumerable.Range(0, 8).Select(Voices.OfGuard).Distinct().Count());
        Assert.True(Voices.Guards.Select(voice => Voices.CastOf(voice)).Distinct().Count() == Voices.Guards.Count);
        Assert.Equal(lines.Count, lines.Select(line => Voices.Name(line.Voice, line.Text)).Distinct().Count());
        Assert.Contains(lines, line => line.Voice == Voices.Radio);
        Assert.Contains(lines, line => line.Shout);

        Assert.Equal("who_s_there", Voices.KeyOf("Who's there?"));
        Assert.Equal(Voices.KeyOf("INTRUDER!"), Voices.KeyOf("Intruder!"));
        Assert.Equal("say_a_hm", Voices.Name(Voices.OfGuard(0), "Hm?"));
        Assert.NotEqual(Voices.OfGuard(0), Voices.OfGuard(1));
        Assert.All(lines, line => Assert.Matches("^say_[a-z]+_[a-z0-9_]+$", Voices.Name(line.Voice, line.Text)));
    }

    [Fact]
    public void AClip_IsTrimmed_BroughtUpToLevel_AndHalvedInRate_AndAWavComesBackAsItWasSaved()
    {
        // Half a second of silence, a second of a 300 Hz tone, half a second of silence, as a speech program gives it.
        const int rate = 22050;
        short[] raw = new short[rate * 2];
        for (int i = rate / 2; i < rate * 3 / 2; i++)
        {
            raw[i] = (short)(6000 * MathF.Sin(MathF.Tau * 300f * i / rate));
        }

        short[] clip = Voices.Treat(raw, rate, shout: false, radio: false, out int clipRate);
        Assert.Equal(Voices.ClipRate, clipRate);
        Assert.InRange(clip.Length / (float)clipRate, 1f, 1.15f);

        // Made to a set loudness, the murmur's, not to full level.
        double level = Math.Sqrt(clip.Sum(sample => (double)sample * sample) / clip.Length) / short.MaxValue;
        Assert.InRange(level, Voices.TalkLevel * 0.8, Voices.TalkLevel * 1.1);
        short[] shouted = Voices.Treat(raw, rate, shout: true, radio: false, out _);
        Assert.True(shouted.Max(sample => Math.Abs((int)sample)) > clip.Max(sample => Math.Abs((int)sample)) * 1.5);

        string file = Path.Combine(_folder, "clip.wav");
        Synth.SaveWav(file, clip, clipRate);
        Assert.True(WavFile.TryRead(file, out short[] back, out int backRate, out _));
        Assert.Equal(clipRate, backRate);
        Assert.Equal(clip, back);

        File.WriteAllText(file, "not a wav at all");
        Assert.False(WavFile.TryRead(file, out _, out _, out string why));
        Assert.NotEmpty(why);
        Assert.False(WavFile.TryRead(Path.Combine(_folder, "missing.wav"), out _, out _, out _));
    }
    [Fact]
    public void EveryLineThatCanBeSaid_HasItsClipInTheRepository_AndTheClipCanBeHeard()
    {
        string folder = Path.Combine(RepoPaths.Root, "assets", "voices");

        Assert.All(Voices.AllLines(), line =>
        {
            string file = Path.Combine(folder, Voices.Name(line.Voice, line.Text) + ".wav");
            Assert.True(File.Exists(file), $"No clip for '{line.Text}' in voice {line.Voice}. Make it: tools/voicegen/README.md");
            Assert.True(WavFile.TryRead(file, out short[] samples, out int rate, out string why), why);
            Assert.Equal(Voices.ClipRate, rate);
            // Nobody is asked to listen for longer than eight seconds; but Dray's warning is Gavin's own line, and nothing else can happen while it is said.
            float longest = line.Text == Warning ? 10.5f : 8f;
            Assert.InRange(samples.Length / (float)rate, 0.15f, longest);

            // Nor is there a babble after the words: "Down!" was three and a half seconds of it once (R61).
            Assert.True(samples.Length / (float)rate <= Voices.LongestSeconds(line.Voice, line.Text), $"'{line.Text}' in voice {line.Voice} takes {samples.Length / (float)rate:0.0} s to say.");
            Assert.Contains(samples, sample => Math.Abs((int)sample) > 2500);
            Assert.DoesNotContain(samples, sample => Math.Abs((int)sample) > 31000);
        });
    }
    private static readonly string Warning = SilverSight.Sim.Levels.Chambers.Build().Mission!.Standoff!.WarningLine;

    [Fact]
    public void Settings_AreOnTheDrawer_SwitchWithAKey_AndAreStillSetNextTime()
    {
        ScreenFlow flow = NewFlow();
        flow.SkipIntro();
        flow.Press(FlowKey.Other);
        for (int i = 0; i < FileCabinet.Slots + 1; i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal("SETTINGS", flow.View().Lines[flow.View().Selected]);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Settings, flow.Screen);
        Assert.True(flow.Settings.Flashes && flow.Settings.SpokenVoices && flow.Settings.Music);

        // Flashes off, then down one and voices off with a sideways key.
        Assert.Equal(Sounds.TerminalKey, Pressed(flow, FlowKey.Confirm));
        flow.Press(FlowKey.Down);
        flow.Press(FlowKey.Right);
        Assert.False(flow.Settings.Flashes);
        Assert.False(flow.Settings.SpokenVoices);
        Assert.True(flow.Settings.Music);
        Assert.Contains("OFF", flow.View().Lines[0]);

        // Back to the drawer, on the label it was opened from; and a new run finds them as they were left.
        flow.Press(FlowKey.Back);
        Assert.Equal(FlowScreen.Files, flow.Screen);
        Assert.Equal("SETTINGS", flow.View().Lines[flow.View().Selected]);
        Assert.False(NewFlow().Settings.Flashes);
        Assert.False(NewFlow().Settings.SpokenVoices);

        // A settings file that is rubbish gives the defaults, and nothing is thrown.
        File.WriteAllText(Path.Combine(_folder, "files", "settings.json"), "{ nonsense");
        Assert.True(NewFlow().Settings.Flashes);
    }

    [Fact]
    public void APageTurn_ACaseJustClosed_AndAFileJustShredded_AreKnownForTheirMomentOfMotion()
    {
        // The platform's dossier is what "dossier" jumps to, and it is a bonus file now (R36): the file
        // on the desk has closed the last case, so its seal is broken and it can be started.
        Assert.True(new FileCabinet(Path.Combine(_folder, "files")).Save(0, new PersonnelFile().WithClosed(Cases.Campaign[^1].Id, 0, 0f), out _));
        ScreenFlow flow = NewFlow();
        Assert.True(flow.JumpTo("dossier"));
        Assert.True(flow.SincePageTurn > PaperScreens.PageTurnSeconds);

        flow.Press(FlowKey.Right);
        Assert.Equal(0f, flow.SincePageTurn);
        Assert.True(flow.PageTurnedForward);
        flow.Advance(0.1f);
        Assert.InRange(flow.SincePageTurn, 0.09f, 0.11f);
        flow.Press(FlowKey.Left);
        Assert.False(flow.PageTurnedForward);

        // The turn never holds the next press: straight on to the last page and in.
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowAction.StartMission, flow.Press(FlowKey.Confirm).Action);

        // Finished: the desk knows which case's stamp to land, until anything else is done.
        flow.Completed(60f, ["Time 1:00"]);
        flow.Press(FlowKey.Other);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.RigId, flow.JustClosed);
        flow.Press(FlowKey.Back);
        Assert.Null(flow.JustClosed);

        // Shredded: the drawer knows which card to send through the teeth.
        flow.Press(FlowKey.Back);
        Assert.Equal(FlowScreen.Files, flow.Screen);
        while (flow.View().Lines[flow.View().Selected] != "SHRED A FILE")
        {
            flow.Press(FlowKey.Down);
        }

        flow.Press(FlowKey.Confirm);
        while (flow.Picked > 0)
        {
            flow.Press(FlowKey.Up);
        }

        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Down);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Files, flow.Screen);
        Assert.Equal(0, flow.LastShredded);
        flow.Press(FlowKey.Down);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(-1, flow.LastShredded);
    }

    [Fact]
    public void TheSpysFilm_StandsStillForAMomentAtEachClick_AndCountsItsFrames()
    {
        Assert.Equal(1f, PaperScreens.SpyFilmTime(1f, out int frames, out bool frozen));
        Assert.Equal(0, frames);
        Assert.False(frozen);

        Assert.Equal(1.5f, PaperScreens.SpyFilmTime(1.6f, out frames, out frozen));
        Assert.Equal(1, frames);
        Assert.True(frozen);

        Assert.Equal(2f, PaperScreens.SpyFilmTime(2f, out frames, out frozen));
        Assert.False(frozen);
        PaperScreens.SpyFilmTime(5f, out frames, out _);
        Assert.Equal(3, frames);

        // The beats are in order and inside the sequence; the freeze of dying comes before the bars.
        Assert.True(PaperScreens.SpyStops < PaperScreens.SpyZooms && PaperScreens.SpyZooms < PaperScreens.SpyTurns && PaperScreens.SpyTurns < PaperScreens.SpyAims);
        Assert.True(PaperScreens.SpyAims < PaperScreens.SpyFires && PaperScreens.SpyFires < PaperScreens.SpyBlack && PaperScreens.SpyBlack < ScreenFlow.SpySeconds);
        Assert.True(ScreenFlow.DeathLockSeconds <= PaperScreens.DeathFreezeSeconds && PaperScreens.DeathFreezeSeconds < ScreenFlow.DeathFormSeconds);
    }
}
