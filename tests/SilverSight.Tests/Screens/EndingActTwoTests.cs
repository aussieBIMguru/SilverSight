using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>Act Two's ending (R59; ACT2_STORY §5): what Gavin asked each of its five scenes to say and show. That the sets build and hold the camera is in <see cref="EndingTests"/>.</summary>
public sealed class EndingActTwoTests
{
    private static readonly EndingFacts Nothing = new(false, false, false), All = new(true, true, true);

    private static GameSim Standing(EndingScene scene, EndingFacts facts)
    {
        LevelDef def = Ending.Build(scene, facts);
        return new GameSim(Level.Build(def), def.Pads[0].Position, 0f);
    }

    private static int Figure(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id);

    private static int Prop(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id);

    /// <summary>Runs a set as the window does, and says what there is to be seen at each step.</summary>
    private static void Run(GameSim sim, EndingScript script, float until, Action<float>? each = null)
    {
        while (sim.Seconds < until)
        {
            script.Apply(sim, (float)sim.Seconds);
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            each?.Invoke((float)sim.Seconds);
            sim.Events.Clear();
        }
    }

    // ---- The words ----------------------------------------------------------------------------------

    [Fact]
    public void GavinsWords_AreSaid_ByWhomTheyWereGivenTo()
    {
        string Said(EndingScene scene) => string.Join(" ", EndingScript.For(scene, Nothing).Lines.Select(line => line.Shown));
        string news = Said(EndingScene.News);
        Assert.Contains("NEWSREADER: In breaking news, the culprits for the nuclear incident in the Arctic have been identified.", news);
        Assert.Contains("THE COUNCILLOR: Ladies and gentlemen of the world, evil has a name, and faces.", news);
        Assert.Contains("known now as the Registry", news);
        Assert.EndsWith("We will find you, and we will stop you.", news);
        Assert.EndsWith("PEMBERTON: Thank... you... Quill.", Said(EndingScene.Workshop));
        Assert.Contains("HASK: You've earnt this", Said(EndingScene.Promotion));
        Assert.EndsWith("SPARROW: Welcome to the shadows, Eagle.", Said(EndingScene.Handshake));
        Assert.Contains("THE COUNCILLOR: ", Said(EndingScene.Table));
    }

    [Fact]
    public void NobodySaysEagle_BeforeSparrowDoes_NorGivesTheAgencyAnotherName()
    {
        List<EndingLine> lines = [.. Ending.ScenesOf(2).SelectMany(scene => EndingScript.For(scene, All).Lines)];
        Assert.Equal(EndingScript.WelcomeLine, Assert.Single(lines, line => line.Text.Contains("Eagle", StringComparison.OrdinalIgnoreCase)).Text);
        Assert.DoesNotContain(lines, line => line.Text.Contains("Agency", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>He is one man wherever he is heard: in CHAMBERS as the councillor, behind Sparrow in RETREAT, and here.</summary>
    [Fact]
    public void TheCouncillor_HasOneVoice_FromChambersToTheTable()
    {
        FigureDef inChambers = Assert.Single(Chambers.Build().Figures, figure => figure.Outfit == Outfit.MeridianLook.Name);
        Assert.Equal(Voices.CouncillorVoice, Voices.OfFigure(inChambers.Id, inChambers.Outfit, 0));
        Assert.Equal(Voices.CouncillorVoice, Voices.OfFigure(Retreat.Behind, string.Empty, 0));
        List<EndingLine> his = [.. EndingScript.EveryLine().Where(line => line.Speaker == EndingScript.CouncillorName)];
        Assert.Equal(5, his.Count);
        Assert.All(his, line => Assert.Equal(Voices.CouncillorVoice, line.Voice));
        Outfit byDay = Outfit.Find(Assert.Single(Ending.Build(EndingScene.News, Nothing).Figures, figure => figure.Id == Ending.Councillor).Outfit);
        Assert.Equal((Outfit.MeridianLook.Face, Outfit.MeridianLook.Head), (byDay.Face, byDay.Head));
        Assert.Equal(Outfit.MeridianLook.Name, Assert.Single(Ending.Build(EndingScene.Table, Nothing).Figures, figure => figure.Id == Ending.GreyMan).Outfit);
    }

    /// <summary>By the clips themselves: each is there, is over before the next begins and before the scene is, and its words are up for as long as it is heard.</summary>
    [Fact]
    public void EveryLine_IsRecorded_AndNobodyIsTalkedOver_OrCutOff()
    {
        List<string> wrong = [];
        foreach (EndingScript script in Ending.ScenesOf(2).Select(scene => EndingScript.For(scene, All)))
        {
            for (int i = 0; i < script.Lines.Count; i++)
            {
                EndingLine line = script.Lines[i];
                string file = Path.Combine(RepoPaths.Root, "assets", "voices", Voices.Name(line.Voice, line.Text) + ".wav");
                Assert.True(WavFile.TryRead(file, out short[] samples, out int rate, out string why), $"{line.Text}: {why}");
                float said = samples.Length / (float)rate, next = i + 1 < script.Lines.Count ? script.Lines[i + 1].At : script.Seconds;
                if (line.At + said > next || said > line.Seconds + 0.1f)
                {
                    wrong.Add($"{line.Shown} takes {said:0.0} s: its words are up for {line.Seconds:0.0} s, and what follows comes after {next - line.At:0.0} s.");
                }
            }
        }

        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>A key moves a scene on in the middle of a line: played as any other sound is, the voice went on over the next scene.</summary>
    [Fact]
    public void ALineOfAnEnding_IsPlayedAsSpeech_SoThatItCanBeCutOff()
    {
        using SilverSight.Engine.Audio.SoundPlayer player = new();
        EndingLine line = EndingScript.For(EndingScene.News, Nothing).Lines[0];
        string clip = Voices.Name(line.Voice, line.Text);
        SoundDirector.PlayEndingSound(player, clip, spokenWords: false);
        Assert.Null(player.Speech);
        SoundDirector.PlayEndingSound(player, clip, spokenWords: true);
        SoundDirector.PlayEndingSound(player, Sounds.TvStatic, spokenWords: true);
        Assert.Equal(clip, player.Speech);
        player.CutSpeech();
        Assert.Null(player.Speech);
    }

    // ---- The news -----------------------------------------------------------------------------------

    /// <summary>"Cut in via static cut, and out via static cut to the next scene maybe" (Gavin, 31 Dec 2026).</summary>
    [Fact]
    public void TheNews_CutsInAndOutThroughStatic_WithItsNoise()
    {
        EndingScript news = EndingScript.For(EndingScene.News, Nothing);
        Assert.Equal(1f, news.BlackAt(0f));
        Assert.True(news.StaticAt(EndingScript.NewsBlackSeconds + 0.01f) && news.BlackAt(EndingScript.NewsBlackSeconds + 0.01f) == 0f, "It does not break in out of black.");
        Assert.True(news.StaticAt(news.Seconds - 0.05f));
        EndingScript workshop = EndingScript.For(EndingScene.Workshop, Nothing);
        Assert.True(workshop.StaticAt(0f), "The static stops at the cut.");
        foreach (EndingScript script in new[] { news, workshop })
        {
            Assert.All(script.Statics, burst => Assert.Contains(script.Cues, cue => cue.Kind == EndingCueKind.Sound && cue.Target == Sounds.TvStatic && MathF.Abs(cue.At - burst.At) < 0.01f));
        }

        // Nobody is cut off by one.
        Assert.All(news.Lines, line => Assert.DoesNotContain(news.Statics, burst => burst.At < line.At + line.Seconds && burst.At + burst.Seconds > line.At));
        Assert.Equal("BREAKING NEWS", news.CaptionAt(3f)?.Tab);
        Assert.Equal("LIVE", news.CaptionAt(news.Seconds - 1f)?.Tab);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFilm_IsTheRaid_ThenTheFaces_ThenTwoWithNone_AndStaysThere(bool elleryAlive)
    {
        EndingFacts facts = Nothing with { ElleryAlive = elleryAlive };
        LiveFeedDef film = Ending.Build(EndingScene.News, facts).Film!;
        string[] faces = elleryAlive ? ["face.hask", "face.marsh", "face.ellery", "face.pemberton", "face.quill"] : ["face.hask", "face.marsh", "face.pemberton", "face.quill"];
        Assert.Equal(["run", "fight", "rocket", .. faces, "unknown"], film.Cuts.Select(cut => cut.Id));

        // Each is a set of its own with no way in, and the raid is all over before the councillor has finished.
        GameSim sim = Standing(EndingScene.News, facts);
        Assert.All(film.Cuts, cut => Assert.True(sim.Level.FindRoom(cut.Lens) >= 0, cut.Id));
        Assert.All(film.Cuts, cut => Assert.DoesNotContain(sim.Level.Portals, portal => portal.RoomA == sim.Level.FindRoom(cut.Lens) || portal.RoomB == sim.Level.FindRoom(cut.Lens)));
        EndingScript script = EndingScript.For(EndingScene.News, facts);
        List<int> seen = [];
        bool early = false;
        Run(sim, script, script.Seconds + 30f, seconds =>
        {
            early |= seconds < Ending.FilmFrom - 0.05f && sim.FilmCut >= 0;
            if (sim.FilmCut >= 0 && (seen.Count == 0 || seen[^1] != sim.FilmCut))
            {
                seen.Add(sim.FilmCut);
            }
        });
        Assert.False(early, "It ran before anybody could see it.");
        Assert.Equal(Enumerable.Range(0, film.Cuts.Length), seen);
        float lastFrom = Ending.FilmFrom + film.Cuts.SkipLast(1).Sum(cut => cut.Seconds);
        Assert.True(lastFrom + 2f < script.Lines[^1].At, $"The last picture is not up until {lastFrom} s.");
    }

    [Fact]
    public void InTheFilm_TheTwoRun_TheTwoShoot_AndTheThreeGoDown_WithoutASoundInTheHall()
    {
        GameSim sim = Standing(EndingScene.News, Nothing);
        EndingScript script = EndingScript.For(EndingScene.News, Nothing);
        LiveFeedDef film = sim.Level.Def.Film!;
        int[] runners = [.. Enumerable.Range(0, sim.Level.Figures.Count).Where(i => sim.Level.Figures[i].Def.Id.StartsWith(film.Cuts[0].Moves!, StringComparison.Ordinal))];
        Assert.Equal(2, runners.Length);
        Run(sim, script, Ending.FilmFrom + film.Cuts[0].Seconds - 0.1f);
        Assert.All(runners, runner => Assert.True(sim.Figures.States[runner].Position.X - sim.Level.Figures[runner].Def.Position.X > 10f, "They are not running."));

        int shots = 0, heard = 0;
        Run(sim, script, Ending.FilmFrom + film.Cuts[0].Seconds + film.Cuts[1].Seconds - 0.05f, _ =>
        {
            shots += sim.Events.Count(happened => happened.Kind == SimEventKind.Tracer);
            heard += sim.Events.Count(happened => happened.Kind is SimEventKind.ShotFired or SimEventKind.GuardFired or SimEventKind.FigureDown);
        });
        Assert.Equal(film.Cuts[1].Guns.Sum(gun => gun.Shots.Length), shots);
        Assert.Equal(0, heard);
        Assert.Equal(3, film.Cuts[1].Falls.Length);
        Assert.All(film.Cuts[1].Falls, fall => Assert.Equal(fall.Clip, sim.Figures.States[Figure(sim, fall.Figure)].ClipName));
    }

    // ---- The other four -----------------------------------------------------------------------------

    [Fact]
    public void Pemberton_HasOneArm_AndThenTheOneOnTheBench()
    {
        GameSim sim = Standing(EndingScene.Workshop, Nothing);
        EndingScript script = EndingScript.For(EndingScene.Workshop, Nothing);
        float fitted = Assert.Single(script.Cues, cue => cue.Target == Ending.ArmMended && cue.Kind == EndingCueKind.Show).At;
        int before = Figure(sim, Ending.ArmPemberton), after = Figure(sim, Ending.ArmMended);
        Assert.True(Outfit.Find(sim.Level.Figures[before].Def.Outfit).EmptySleeve);
        Assert.False(Outfit.Find(sim.Level.Figures[after].Def.Outfit).EmptySleeve);

        script.Apply(sim, fitted - 0.1f);
        Assert.True(!sim.Figures.States[before].Absent && sim.Figures.States[after].Absent);
        Assert.All(Ending.ArmPieces, piece => Assert.False(sim.State.PropGone[Prop(sim, piece)]));
        script.Apply(sim, fitted + 0.1f);
        Assert.True(sim.Figures.States[before].Absent && !sim.Figures.States[after].Absent);
        Assert.All(Ending.ArmPieces, piece => Assert.True(sim.State.PropGone[Prop(sim, piece)]));

        // He clears his throat before he says it.
        Assert.True(Assert.Single(script.Cues, cue => cue.Target == Sounds.ThroatClear).At < script.Lines[^1].At);
    }

    [Fact]
    public void Hask_StrikesTheLastLetterOut_OnceTheCardHasCome()
    {
        GameSim sim = Standing(EndingScene.Promotion, Nothing);
        EndingScript script = EndingScript.For(EndingScene.Promotion, Nothing);
        EndingCue slide = Assert.Single(script.Cues, cue => cue.Kind == EndingCueKind.Slide), stroke = Assert.Single(script.Cues, cue => cue.Kind == EndingCueKind.Show);
        Assert.True(slide.At + slide.Seconds < stroke.At);
        script.Apply(sim, stroke.At - 0.05f);
        Assert.True(sim.State.PropGone[Prop(sim, Ending.CardStroke)]);
        Assert.Equal(0f, sim.State.PropShift[Prop(sim, Ending.EagletCard)].Length(), 4);
        script.Apply(sim, stroke.At + 0.05f);
        Assert.False(sim.State.PropGone[Prop(sim, Ending.CardStroke)]);
    }

    /// <summary>They shook hands for eleven seconds, up and down all the time.</summary>
    [Fact]
    public void TheyShakeHandsTwice_AndLetGo_OnceSparrowHasSaidIt()
    {
        PoseClip clip = EndingClips.Handshake;
        Assert.False(clip.Loops);
        EndingScript script = EndingScript.For(EndingScene.Handshake, Nothing);
        Assert.Equal(2, script.Cues.Count(cue => cue.Kind == EndingCueKind.Pose));
        Assert.All(script.Cues.Where(cue => cue.Kind == EndingCueKind.Pose), cue => Assert.InRange(cue.At, script.Lines[0].At + script.Lines[0].Seconds, script.Lines[1].At));
    }

    /// <summary>Gavin's answer, 31 Dec 2026: "Face kept in shadow".</summary>
    [Fact]
    public void AtTheHandshake_SparrowsFace_IsNeverSeen()
    {
        GameSim sim = Standing(EndingScene.Handshake, Nothing);
        FigureDef sparrow = sim.Level.Figures[Figure(sim, Ending.HangarSparrow)].Def;
        Assert.Equal("sparrow_shaded", sparrow.Outfit);
        Vector3 light = LightSampler.ForCharacter(sim.Level, sim.State, sparrow.Position + new Vector3(0f, 1.5f, 0f), sim.Level.RoomIndex(Ending.Hangar), out _);
        Assert.True(light.X < 0.55f && light.Y < 0.4f && light.Z < 0.4f, $"Sparrow is lit: {light}.");
    }

    [Fact]
    public void AtTheTable_BothFilesAreMarked_HeliosIsPassed_AndHeLeansIntoTheLight_AndSpeaks()
    {
        GameSim sim = Standing(EndingScene.Table, Nothing);
        EndingScript script = EndingScript.For(EndingScene.Table, Nothing);
        Assert.Equal(["file_haven", "file_sparrow", "file_helios"], ((string[])[Ending.HavenFile, Ending.OldFile, Ending.HeliosFile]).Select(id => sim.Level.Props[Prop(sim, id)].Def.Texture));
        float haven = Shown(Ending.HavenClosed), sparrow = Shown(Ending.OldFileStamp), helios = Assert.Single(script.Cues, cue => cue.Target == Ending.HeliosFile).At, lit = Assert.Single(script.Cues, cue => cue.Kind == EndingCueKind.Light).At;
        Assert.True(haven < sparrow && sparrow < lit && lit < helios && helios < Assert.Single(script.Lines).At, "He is not there to pass it.");

        // Seen whatever was found (Gavin: "the councillor is seen actively this time"), where in Act One it took every piece of the evidence.
        script.Apply(sim, lit - 0.1f);
        Assert.All(sim.State.MovingLightOff, off => Assert.True(off));
        script.Apply(sim, lit + 0.1f);
        Assert.All(sim.State.MovingLightOff, off => Assert.False(off));

        // Three chairs with nobody in them; Stroud's is the nearest to his.
        Assert.Equal(5, sim.Level.Figures.Count(figure => figure.Def.Id.StartsWith(Ending.MemberPrefix, StringComparison.Ordinal)));
        Assert.DoesNotContain(sim.Level.Figures, figure => figure.Def.Id == Ending.MemberPrefix + "4");
        Assert.Contains(sim.Level.Props, prop => prop.Def.Id == "chair.4.seat");

        float Shown(string id) => Assert.Single(script.Cues, cue => cue.Target == id && cue.Kind == EndingCueKind.Show).At;
    }

    [Fact]
    public void ThePhotograph_IsOnTheNewFile_OnlyIfAllOfActTwosEvidenceWasFound()
    {
        foreach (EndingFacts facts in EndingScript.EveryFacts)
        {
            Assert.Equal(facts.AllEvidence, Ending.Build(EndingScene.Table, facts).Props.Any(prop => prop.Id == Ending.HeliosPhoto));
            Assert.Equal(facts.AllEvidence, EndingScript.For(EndingScene.Table, facts).Cues.Any(cue => cue.Target == Ending.HeliosPhoto));
        }

        // Each act counts its own.
        PersonnelFile file = new();
        foreach (CaseEntry entry in Cases.ActTwo)
        {
            Assert.False(EndingScript.FactsOf(file, null, 2).AllEvidence);
            file = file.WithClosed(entry.Id, 1, 60f).WithFound(entry.Id, [StoryBook.EvidenceItem(2, entry.Number)!]);
        }

        Assert.True(EndingScript.FactsOf(file, null, 2).AllEvidence);
        Assert.False(EndingScript.FactsOf(file, null, 1).AllEvidence);
    }
}
