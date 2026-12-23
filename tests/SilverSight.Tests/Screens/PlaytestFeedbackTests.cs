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
        Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
        Assert.Equal(Sounds.PageTurn, Pressed(flow, FlowKey.Confirm));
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
}