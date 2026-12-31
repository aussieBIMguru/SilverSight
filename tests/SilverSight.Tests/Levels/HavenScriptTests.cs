using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Hud;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>HAVEN's last half as it is seen and heard: the music through the scene at gunpoint, who speaks, what is shown of Sparrow, and what is seen from the plane.</summary>
public sealed class HavenScriptTests
{
    private const float Step = 1f / 60f;

    private static GameSim At(Vector3 where, params string[] worked) => At(where, "covert", worked);

    private static GameSim At(Vector3 where, string clearance, string[] worked)
    {
        GameSim sim = Bays.NewSim(HavenWholeRun.Built, Haven.Bay, Difficulty.Find(clearance), seed: 5u);
        foreach (string id in worked)
        {
            Assert.True(sim.WorkForPicture(id), id);
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Player.Place(sim.Level, where, 0f);
        return sim;
    }

    private static bool Until(GameSim sim, float seconds, Func<bool> done, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && !done(); i++)
        {
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            each?.Invoke();
        }

        return done();
    }

    private static readonly string[] Doses = [Haven.DoseOne, Haven.DoseTwo, Haven.DoseThree], Doors = [Haven.DoorOne, Haven.DoorTwo, Haven.DoorThree];

    [Fact]
    public void TheMusic_IsSparrowsAloneWhileTheGunIsOnThem_AndEverythingFromTheFirstShot()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses[0]);
        Assert.Equal((Music.HavenCalm, Music.HavenTense), SoundDirector.ThemeNow(sim));

        sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        Assert.True(Until(sim, 5f, () => sim.Captive));
        Assert.Equal((Music.HavenLastCalm, Music.HavenLastTense), SoundDirector.ThemeNow(sim));
        Assert.True(Until(sim, 60f, () => SoundDirector.CaptureBroken(sim), () => Assert.False(sim.Captive && sim.CaptureSeconds < Haven.FirstShotAt - Step && SoundDirector.WideOpen(sim))));
        Assert.InRange(sim.CaptureSeconds, Haven.FirstShotAt - 0.05f, Haven.FirstShotAt + 0.05f);
        Assert.True(SoundDirector.WideOpen(sim));

        // And then the way up, which never lets go.
        sim = At(new Vector3(9f, Haven.Bottom, -8f), [.. Doses, Haven.Freed, .. Doors, Haven.Finished]);
        Assert.True(Until(sim, 30f, () => sim.DestructRunning));
        Assert.Equal((Music.HavenClimbCalm, Music.HavenClimbTense), SoundDirector.ThemeNow(sim));
        Assert.True(SoundDirector.WideOpen(sim));

        // Nobody else's mission has a word to say about any of it.
        Assert.Null(SoundDirector.ThemeOfTheAct(Bays.NewSim(Bays.BuildRig(Surface.Bay, RigTime.Day, -1, []), Surface.Bay, Difficulty.Find("agent"))));
    }

    private static int Him(GameSim sim) => sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == Haven.Stroud);

    [Fact]
    public void KnockedOut_HeIsDealtWith_AndStaysSo()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        Assert.True(Until(sim, 60f, () => sim.CaptureOver));
        foreach (string door in Doors)
        {
            Assert.True(sim.WorkForPicture(door));
            Until(sim, 14f, () => false);
        }

        // By hand, before Sparrow has waited long enough: it is done, nobody says they have waited for it, and the count begins.
        List<string> said = [];
        Assert.False(sim.Figures.States[Him(sim)].IsDown);
        Assert.True(sim.Guards.OnStruck(Him(sim), sim.Player.Position, sim.Seconds, sim.Events, certain: true));

        // A breath in the music as he goes down.
        Assert.False(SoundDirector.WideOpen(sim));
        double down = sim.Seconds;
        Until(sim, 40f, () => false, () => said.AddRange(sim.Guards.Spoken.Select(line => $"{sim.Seconds - down:0.0} {line.Text}")));
        Assert.True(!said.Exists(line => line.Contains("I've been waiting", StringComparison.Ordinal) || line.Contains("I shall not beg", StringComparison.Ordinal)), string.Join("\n", said));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(Haven.Finished));
        Assert.True(sim.Figures.States[Him(sim)].IsDown && sim.Figures.States[Him(sim)].KnockedOut);
        Assert.True(sim.DestructRunning && sim.ClockLeft(Haven.ImpactClock) > 0f);
    }

    /// <summary>
    /// Gavin, 1 Jan 2027: "we need his talking to be cut off immediately if we kill him mid lecture, and if we do Sparrow says, 'well, that's
    /// one way to shut him up.'" Put down before he has begun, there is nothing to remark on.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PutDownInTheMiddleOfIt_HeStops_AndSparrowRemarksOnIt(bool talking)
    {
        const string remark = "Well, that's one way to shut him up.";
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        Assert.True(Until(sim, 60f, () => sim.CaptureOver));
        foreach (string door in Doors[..2])
        {
            Assert.True(sim.WorkForPicture(door));
            Until(sim, 14f, () => false);
        }

        HudDirector hud = new();
        Assert.True(sim.WorkForPicture(Haven.DoorThree));
        if (talking)
        {
            Assert.True(Until(sim, 20f, () => sim.Guards.Spoken.Exists(line => line.Text.StartsWith("A curse on you", StringComparison.Ordinal)), () => hud.ApplyEvents(sim)));
            Until(sim, 1.5f, () => false, () => hud.ApplyEvents(sim));
            Assert.StartsWith("A CURSE ON YOU", hud.Build(sim, Vector2.Zero, false).Subtitle, StringComparison.Ordinal);
        }
        else
        {
            Assert.True(Until(sim, 5f, () => !sim.Figures.States[Him(sim)].Unhurt));
        }

        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
        Assert.True(sim.Guards.OnStruck(Him(sim), sim.Player.Position, sim.Seconds, sim.Events, certain: true));
        hud.ApplyEvents(sim);
        Assert.Null(hud.Build(sim, Vector2.Zero, false).Subtitle);

        double down = sim.Seconds;
        List<(double At, string Line)> said = [];
        Until(sim, 12f, () => false, () => said.AddRange([.. sim.Guards.Spoken.Select(line => (sim.Seconds - down, line.Text)), .. sim.Messages.Select(line => (sim.Seconds - down, line))]));
        Assert.DoesNotContain(said, one => one.Line.Contains("I shall not beg", StringComparison.Ordinal));
        Assert.Equal(talking, said.Exists(one => one.Line == remark));
        if (talking)
        {
            double at = said.First(one => one.Line == remark).At, over = at + Seconds(Voices.Name(Voices.AllLines().First(line => line.Text == remark).Voice, remark));
            Assert.InRange(at, 0.2, 1.0);
            Assert.True(over <= said.First(one => one.Line.Contains("I'VE DONE IT", StringComparison.Ordinal)).At, "Quill talks over it.");
        }
    }

    /// <summary>Gavin, 1 Jan 2027: on the way out some of what Stroud says in the corridors on the way down was heard, "hes dead lol".</summary>
    [Theory]
    [InlineData(Haven.HallOne, "REMEMBERS ITS ENEMIES")]
    [InlineData(Haven.HallTwo, "FOUR HUNDRED BEDS")]
    [InlineData(Haven.HallThree, "YOU DO KEEP ON")]
    public void WhatStroudSaysInTheCorridors_IsForTheWayDown(string hall, string words)
    {
        List<string> all = [];
        bool Said(params string[] worked)
        {
            GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), worked);
            RoomDef room = sim.Level.Rooms.First(one => one.Def.Id == hall).Def;
            Vector3 middle = new(room.Outline.Average(point => point.X), room.FloorY, room.Outline.Average(point => point.Y));
            sim.Player.Place(sim.Level, middle, 0f);
            sim.Guards.Frozen = true;
            bool heard = false;
            all.Clear();
            // Long enough for the briefing at the door to be over: he waits for it, which is how he came to be run past.
            Until(sim, 90f, () => heard, () =>
            {
                heard |= sim.Messages.Exists(line => line.Contains(words, StringComparison.Ordinal));
                all.AddRange(sim.Messages.Select(line => $"{sim.Seconds:0.0} {(sim.Player.Room < 0 ? "nowhere" : sim.Level.Rooms[sim.Player.Room].Def.Id)}: {line}"));
            });
            Assert.False(sim.PlayerDead, string.Join("\n", all));
            return heard;
        }

        Assert.True(Said(hall == Haven.HallOne ? [] : hall == Haven.HallTwo ? Doses[..1] : Doses[..2]), "Not said on the way down.\n" + string.Join("\n", all));
        Assert.False(Said([.. Doses, Haven.Freed, .. Doors, Haven.Finished]), "Said by a dead man.");
    }

    [Fact]
    public void StroudHasTheLoudspeakers_InHisOwnVoice_AndByNameOnceHeHasGivenIt()
    {
        MissionDef mission = Haven.Build().Mission!;
        RadioCueDef[] his = [.. mission.Cues.Where(cue => cue is { Loudspeaker: true, Voice: Chambers.StroudVoice })];
        Assert.True(his.Length >= 5);
        Assert.Contains(his, cue => cue.Caption == "VOICE");
        Assert.Contains(his, cue => cue.Caption == "STROUD");
        Assert.All(his, cue =>
        {
            string shown = cue.Line.ToUpperInvariant();
            Assert.True(Voices.IsSomebody(mission, shown), shown);
            Assert.StartsWith(cue.Caption + ": ", HudDirector.Captioned(mission, Mission.SpeakerPrefix + shown), StringComparison.Ordinal);
            Assert.Contains(Voices.AllLines(), line => Voices.Name(line.Voice, line.Text) == Voices.RadioClip(mission, shown, _ => true));
        });

        // The building's own counts are the building's.
        RadioCueDef building = mission.Cues.First(cue => cue is { Loudspeaker: true, Voice: "x" });
        Assert.False(Voices.IsSomebody(mission, building.Line.ToUpperInvariant()));
    }

    /// <summary>How long a clip in the repository is, by its own header.</summary>
    internal static double Seconds(string clip)
    {
        byte[] wav = File.ReadAllBytes(Path.Combine(RepoPaths.Root, "assets", "voices", clip + ".wav"));
        return (wav.Length - 44) / (double)BitConverter.ToInt32(wav, 28);
    }

    /// <summary>They were timed by guess at first, at half what they are, and he would have talked over himself for the whole of it.</summary>
    [Fact]
    public void NobodyInTheScenes_TalksOverAnybody()
    {
        MissionDef mission = Haven.Build().Mission!;
        void SaidInTurn(TakenLine[] lines, double end)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                VoiceLine spoken = Voices.AllLines().First(line => line.Text == lines[i].Text);
                double over = lines[i].At + Seconds(Voices.Name(spoken.Voice, spoken.Text)), next = i + 1 < lines.Length ? lines[i + 1].At : end;
                Assert.True(over <= next, $"'{lines[i].Text}' is said until {over:0.0}, and the next begins at {next:0.0}");
            }
        }

        SaidInTurn([.. mission.Capture!.Lines.Where(line => line.At < Haven.FirstShotAt)], Haven.FirstShotAt);
        SaidInTurn([.. mission.Capture!.Lines.Where(line => line.At > Haven.FirstShotAt)], Haven.FreedAt);
        SaidInTurn(mission.Fugitive!.Runs[^1].Lines, mission.Partner!.End!.Seconds);
    }

    [Fact]
    public void WhatSparrowIsAt_IsShown_AndOnTheHardestClearanceHowMuchMoreOfItTheyCanTake()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        Assert.True(Until(sim, 60f, () => sim.CaptureOver));
        Until(sim, 1f, () => false);
        HudState shown = new HudDirector().Build(sim, Vector2.Zero, false);
        Assert.Equal(("SPARROW", PartnerDoing.WaitsForGuns, 0f), (shown.Partner, shown.PartnerDoes, shown.PartnerProgress));
        Assert.Equal(1f, shown.PartnerHealth!.Value, 1);
        Assert.All(Enum.GetValues<PartnerDoing>().Where(doing => doing != PartnerDoing.Nothing), doing => Assert.StartsWith(": ", HudRenderer.PartnerWords(doing), StringComparison.Ordinal));

        GameSim easy = At(new Vector3(9f, Haven.Bottom, -8f), "secret", Doses);
        Assert.True(Until(easy, 60f, () => easy.CaptureOver));
        Until(easy, 1f, () => false);
        shown = new HudDirector().Build(easy, Vector2.Zero, false);
        Assert.Equal("SPARROW", shown.Partner);
        Assert.Null(shown.PartnerHealth);
    }

    /// <summary>
    /// Gavin: "Maybe quill remarks on the missile turning back to Haven after his success with the three, or so he thinks. Then the alarm
    /// and cleanup lady announcemnet happens instead."
    /// </summary>
    [Fact]
    public void QuillThinksItIsDone_ThenSeesThatItIsNot_AndOnlyThenDoesTheAlarmGo()
    {
        // Nobody deals with Stroud here, so Sparrow does in the end; and by then what is said before it has been said: they take turns.
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        Assert.True(Until(sim, 60f, () => sim.CaptureOver));
        foreach (string door in Doors)
        {
            Assert.True(sim.WorkForPicture(door));
            Until(sim, 14f, () => false);
        }

        List<(double At, string Line)> said = [];
        Assert.True(Until(sim, 120f, () => sim.DestructRunning, () => said.AddRange(sim.Messages.Select(line => (sim.Seconds, line)))));
        double alarm = sim.Seconds;
        Assert.True(said.Exists(one => one.Line.Contains("DONE IT", StringComparison.Ordinal)), $"until {alarm:0.0}: " + string.Join("\n", said));
        double When(string words) => said.First(one => one.Line.Contains(words, StringComparison.Ordinal)).At;
        double done = When("I'VE DONE IT"), coming = When("IT'S COMING TO YOU");
        string[] his = [.. Haven.Build().Mission!.Cues.Select(cue => cue.Line).Where(line => line.Contains("I've done it", StringComparison.Ordinal) || line.Contains("It's coming to you", StringComparison.Ordinal))];
        double Lasts(string line) => Seconds(Voices.Name(Voices.AllLines().First(one => one.Text == line).Voice, line));
        Assert.True(done + Lasts(his[0]) <= coming, $"He says it at {done:0.0} for {Lasts(his[0]):0.0} s, and then at {coming:0.0}.");
        Assert.True(coming + Lasts(his[1]) <= alarm, $"The alarm at {alarm:0.0} talks over him at {coming:0.0}.");
        Assert.True(alarm - coming - Lasts(his[1]) < 3f, "He is waited for too long.");
        Assert.DoesNotContain(said, one => one.At < alarm - 0.1 && one.Line.Contains("OPERATION CLEANUP", StringComparison.Ordinal));

        // The siren first, and her a few seconds into it: the air is given time to clear after him.
        Until(sim, 5f, () => false, () => said.AddRange(sim.Messages.Select(line => (sim.Seconds, line))));
        Assert.Contains(said, one => one.Line.Contains("OPERATION CLEANUP", StringComparison.Ordinal));
    }

    /// <summary>Whoever holds the player comes in by a door that is open, and it shuts behind them.</summary>
    [Fact]
    public void TheDoorShutsBehindThoseWhoHoldThem_AndNotOnThem()
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, new Vector2(Haven.In, -9.75f), Haven.Bottom);
        int[] both = [.. new[] { Haven.HoldsOne, Haven.HoldsTwo }.Select(id => sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == id))];
        Assert.True(Until(sim, 5f, () => sim.Captive));
        Assert.True(Until(sim, 5f, () => sim.Doors.Phase(door) != DoorPhase.Open));
        Assert.All(both, figure => Assert.True(sim.Figures.States[figure].Position.X < Haven.In - 0.5f, $"{sim.Figures.States[figure].Position}"));
        Assert.True(Until(sim, 5f, () => sim.Doors.Phase(door) == DoorPhase.Closed));
    }

    /// <summary>Asked twice, the scene goes straight on to its last words for somebody who has sat through it, and for nobody else; and it ends as it always does (R61).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheScene_CanBeSkipped_OnlyOnceItHasBeenSeen(bool seen)
    {
        GameSim sim = At(new Vector3(9f, Haven.Bottom, -8f), Doses);
        sim.CaptureSeenBefore = seen;
        Assert.True(Until(sim, 5f, () => sim.Captive));
        Until(sim, 4f, () => false);
        PlayerCommand use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        sim.Step(use, Step);
        Assert.Equal(seen, sim.ScenePrompt.Text == "SKIP THIS");
        Assert.InRange(sim.CaptureSeconds, 3f, 6f);

        // Held down is asked once: it takes a second press.
        sim.Step(use, Step);
        Assert.InRange(sim.CaptureSeconds, 3f, 6f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(use, Step);
        Assert.Equal(seen, sim.CaptureSeconds > Haven.LastWordsAt - 1f);
        if (!seen)
        {
            return;
        }

        List<string> said = [];
        Assert.True(Until(sim, 15f, () => sim.CaptureOver, () => said.AddRange(sim.Guards.Spoken.Select(line => line.Text))));
        Assert.Contains("There is no room in the new world for weakness.", said);
        Assert.DoesNotContain("My name is Stroud.", said);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(Haven.Freed));
        int Of(string id) => sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == id);
        Assert.True(sim.Figures.States[Of(Haven.HoldsOne)].IsDown && sim.Figures.States[Of(Haven.HoldsTwo)].IsDown);
        Assert.False(sim.Figures.States[Of(Haven.Sparrow)].Absent);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(sim.Level, new Vector2(Haven.In, -9.75f), Haven.Bottom);
        Assert.Equal((DoorPhase.Closed, true), (sim.Doors.Phase(door), sim.State.DoorLocked[door]));

        // And from there the work goes on.
        Assert.True(Until(sim, 40f, () => sim.PartnerFigure >= 0));
    }

    /// <summary>What was seen is kept in the file, and a file from before it was kept has seen nothing.</summary>
    [Fact]
    public void WhatHasBeenSatThrough_IsKept()
    {
        PersonnelFile file = new();
        Assert.False(file.HasSeenScene("haven"));
        PersonnelFile seen = file.WithSceneSeen("haven").WithSceneSeen("haven");
        Assert.True(seen.HasSeenScene("haven"));
        Assert.Single(seen.ScenesSeen);
        Assert.False(seen.HasSeenScene("escape"));
        Assert.False((file with { ScenesSeen = null! }).HasSeenScene("haven"));
    }

    /// <summary>The folder says neither his name, which he has still to give, nor whose side Sparrow is on.</summary>
    [Fact]
    public void TheFolder_GivesNothingAway()
    {
        MissionDef mission = Haven.Build().Mission!;
        DossierLayout layout = new(mission, 2, DossierLayout.PageWidthFor(426), DossierLayout.Issued(mission));
        string all = string.Join(" ", layout.Spreads.SelectMany(spread => spread.Left.Lines.Concat(spread.Right.Lines)).Select(line => line.Text));
        Assert.Contains("New York", all, StringComparison.Ordinal);
        Assert.DoesNotContain("Stroud", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sparrow", all, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>"I know how to fly this": Sparrow is in front of the player well before the plane. They were being walked back the way they had come.</summary>
    [Fact]
    public void OnTheRunToThePlane_SparrowLeads()
    {
        GameSim sim = At(new Vector3(28f, 0f, -11.6f), [.. Doses, Haven.Freed, .. Doors, Haven.Finished]);
        Assert.True(Until(sim, 30f, () => sim.RampStage == RampStage.Running));
        Assert.True(sim.PartnerFigure >= 0);
        FigureTrack(sim, out float least, out float most);
        Assert.True(most > 2f, $"never more than {most:0.0} m in front");
        Assert.True(least > 0.35f, $"came within {least:0.00} m of the player's eyes");
    }

    /// <summary>How near Sparrow comes to the player on the run, and how far in front they get.</summary>
    private static void FigureTrack(GameSim sim, out float least, out float most)
    {
        float near = float.MaxValue, front = float.MinValue;
        Until(sim, 15f, () => sim.RampStage != RampStage.Running || sim.Figures.States[sim.PartnerFigure].Absent, () =>
        {
            Vector3 to = sim.Figures.States[sim.PartnerFigure].Position - sim.Player.Position;
            near = MathF.Min(near, new Vector2(to.X, to.Z).Length());
            front = MathF.Max(front, to.X);
        });
        (least, most) = (near, front);
    }

    [Fact]
    public void FromTheRamp_ItIsSeenToCome_AndTheSkyLightsUp_AndTheWaveCatchesThePlane()
    {
        GameSim sim = At(new Vector3(28f, 0f, -11.6f), [.. Doses, Haven.Freed, .. Doors, Haven.Finished]);
        Assert.True(Until(sim, 90f, () => sim.RampStage == RampStage.Rolling));
        Assert.Equal(0f, BlastView.FlashAt(sim.SinceLanding));
        Assert.True(sim.SinceLanding < -BlastView.SeenBefore);
        Assert.True(Until(sim, 40f, () => sim.RampStage == RampStage.Landed));
        Assert.True(BlastView.FlashAt(sim.SinceLanding) > 0.9f);
        Assert.True(SoundDirector.BlastHasTheAir(sim));
        Assert.False(SoundDirector.WideOpen(sim));

        // The wave is felt after the light is seen, and while it is still on the screen; and the music is back before the end of it.
        Assert.True(Until(sim, 12f, () => sim.RampShake > 0.9f));
        Assert.InRange(sim.SinceLanding!.Value, 1f, 6f);
        Assert.True(GamePresenter.WaveWhite(sim) > 0.5f);
        Assert.True(Until(sim, 15f, () => sim.RampStage == RampStage.Over));
        Assert.False(SoundDirector.BlastHasTheAir(sim));
        Assert.Equal(0f, GamePresenter.WaveWhite(sim));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.True(BlastView.GrownAt(4f) > BlastView.GrownAt(1f) && BlastView.GrownAt(60f) <= 1f);
    }
}
