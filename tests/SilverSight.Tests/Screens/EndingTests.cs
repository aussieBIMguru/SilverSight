using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The ending (R36; STORY §5): each row of "One ending, with details that change" makes the difference it
/// says and no other, the three sets build and are looked at from inside, and the words and music are there.
/// </summary>
public sealed class EndingTests
{
    private static readonly EndingFacts Nothing = new(false, false, false);

    private static LevelDef Set(EndingScene scene, EndingFacts facts) => Ending.Build(scene, facts);

    private static bool HasProp(LevelDef level, string id) => level.Props.Any(prop => prop.Id == id);

    private static string AllWords(EndingFacts facts) =>
        string.Join(" ", Ending.ScenesOf(1).SelectMany(scene => EndingScript.For(scene, facts).Lines).Select(line => line.Text));

    public static TheoryData<EndingScene, EndingFacts> EveryVersion()
    {
        TheoryData<EndingScene, EndingFacts> data = [];
        foreach (EndingScene scene in Enum.GetValues<EndingScene>())
        {
            foreach (EndingFacts facts in EndingScript.EveryFacts)
            {
                data.Add(scene, facts);
            }
        }

        return data;
    }

    // ---- STORY's table, a row at a time -------------------------------------------------------------

    [Fact]
    public void ElleryAlive_SheIsInThePlainRoomWriting_AndTheRegistryHasTheWord()
    {
        EndingFacts alive = Nothing with { ElleryAlive = true };
        LevelDef level = Set(EndingScene.Office, alive);

        FigureDef ellery = Assert.Single(level.Figures, figure => figure.Id == Ending.Ellery);
        Assert.Equal((Ending.PlainRoom, "sit_write"), (ellery.Room, ellery.Clip));
        Assert.True(HasProp(level, Ending.Statement));
        Assert.False(HasProp(level, Ending.BirthdayCard));
        Assert.Contains("Meridian", AllWords(alive));
    }

    [Fact]
    public void ElleryDead_HerChairIsEmpty_HerCardIsInTheOutTray_AndTheWordIsNeverSaid()
    {
        LevelDef level = Set(EndingScene.Office, Nothing);

        Assert.DoesNotContain(level.Figures, figure => figure.Id == Ending.Ellery || figure.Room == Ending.PlainRoom);
        Assert.True(HasProp(level, "plain.chair.seat"));
        Assert.False(HasProp(level, Ending.Statement));
        PropDef card = Assert.Single(level.Props, prop => prop.Id == Ending.BirthdayCard), tray = Assert.Single(level.Props, prop => prop.Id == "tray");
        Assert.True(card.Min.X >= tray.Min.X && card.Max.X <= tray.Max.X && card.Min.Z >= tray.Min.Z && card.Max.Z <= tray.Max.Z, "The card is not in the tray.");
        foreach (EndingFacts facts in EndingScript.EveryFacts.Where(facts => !facts.ElleryAlive))
        {
            Assert.DoesNotContain("Meridian", AllWords(facts), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void CorvaneSpared_HaskReadsAPostcard_AndSaysNothingOfIt()
    {
        EndingFacts spared = Nothing with { CorvaneSpared = true };
        LevelDef level = Set(EndingScene.Office, spared);

        Assert.True(HasProp(level, Ending.Postcard));
        Assert.False(HasProp(level, Ending.Matchbook));
        Assert.Equal("sit_read", Assert.Single(level.Figures, figure => figure.Id == Ending.Hask).Clip);

        // Not one word is different for it.
        Assert.Equal(AllWords(Nothing), AllWords(spared));
    }

    [Fact]
    public void CorvaneShot_HaskKeepsTheMatchbook()
    {
        LevelDef level = Set(EndingScene.Office, Nothing);

        Assert.True(HasProp(level, Ending.Matchbook));
        Assert.False(HasProp(level, Ending.Postcard));
    }

    [Fact]
    public void AllTheEvidence_HisFaceComesIntoTheLight_AndTheFileIsSparrows_AndIsOpened()
    {
        EndingFacts all = Nothing with { AllEvidence = true };
        EndingScript script = EndingScript.For(EndingScene.Room, all);
        LevelDef level = Set(EndingScene.Room, all);

        Assert.Equal("file_sparrow", Assert.Single(level.Props, prop => prop.Id == Ending.NextFile).Texture);
        Assert.True(HasProp(level, Ending.NextFileOpen) && HasProp(level, Ending.NextFilePage));

        GameSim sim = Standing(level);
        float lit = Assert.Single(script.Cues, cue => cue.Kind == EndingCueKind.Light).At, opened = Assert.Single(script.Cues, cue => cue.Kind == EndingCueKind.Hide).At;
        Assert.True(lit < opened);
        script.Apply(sim, lit - 0.1f);
        Assert.All(sim.State.MovingLightOff, off => Assert.True(off));
        Assert.True(Gone(sim, Ending.NextFileOpen));
        script.Apply(sim, opened + 0.1f);
        Assert.All(sim.State.MovingLightOff, off => Assert.False(off));
        Assert.True(Gone(sim, Ending.NextFile));
        Assert.False(Gone(sim, Ending.NextFileOpen) || Gone(sim, Ending.NextFilePage));
    }

    [Fact]
    public void LessThanAllTheEvidence_HeStaysInShadow_AndSoDoesTheName_AndTheFileIsNeverOpened()
    {
        foreach (EndingFacts facts in EndingScript.EveryFacts.Where(facts => !facts.AllEvidence))
        {
            EndingScript script = EndingScript.For(EndingScene.Room, facts);
            LevelDef level = Set(EndingScene.Room, facts);

            Assert.Equal("file_plain", Assert.Single(level.Props, prop => prop.Id == Ending.NextFile).Texture);

            // The first build had the open file, with SPARROW at its head, lying on the table all through this version.
            Assert.DoesNotContain(level.Props, prop => prop.Id == Ending.NextFileOpen || prop.Id == Ending.NextFilePage || prop.Texture == "file_page");
            Assert.DoesNotContain(script.Cues, cue => cue.Kind == EndingCueKind.Light);

            GameSim sim = Standing(level);
            for (float t = 0f; t < script.Seconds; t += 0.5f)
            {
                script.Apply(sim, t);
                Assert.All(sim.State.MovingLightOff, off => Assert.True(off));
            }

            // No lamp of the room's own reaches his face either.
            int room = sim.Level.RoomIndex(Ending.Boardroom);
            System.Numerics.Vector3 light = LightSampler.ForCharacter(sim.Level, sim.State, Ending.GreySeat + new System.Numerics.Vector3(0f, 1f, 0f), room, out _);
            Assert.True(light.X < 0.15f && light.Y < 0.15f && light.Z < 0.15f, $"He is lit: {light}.");
        }
    }

    // ---- What every version has ---------------------------------------------------------------------

    /// <summary>Gavin: "slight pause in outro between the chair line and the hask line about the summit ... it seems like pemberton talks but he shouldnt".</summary>
    [Fact]
    public void Hask_LetsTheChairLie_BeforeTheSummit_AndPembertonIsDoneWavingBeforeAnybodySpeaks()
    {
        EndingScript office = EndingScript.For(EndingScene.Office, Nothing);
        Assert.Equal(2, office.Lines.Count);
        double Over(EndingLine line) => line.At + SilverSight.Tests.Levels.HavenScriptTests.Seconds(Voices.Name(line.Voice, line.Text));
        Assert.InRange(office.Lines[1].At - Over(office.Lines[0]), 1.2, 2.6);

        EndingCue still = Assert.Single(office.Cues, cue => cue.Kind == EndingCueKind.Pose && cue.Target == Ending.Pemberton);
        Assert.True(still.At + still.Seconds < office.Lines[0].At, "He is still waving as Hask begins.");

        // And nobody speaks over the desk.
        Assert.True(Over(office.Lines[1]) <= office.Cues.Single(cue => cue.Kind == EndingCueKind.Sound).At);
    }

    [Fact]
    public void TheThreeScenes_SayAndShowWhatTheStoryGivesThem()
    {
        Assert.Equal("Do come home. Somebody has to sign for the damage, and I've put your name down.", Assert.Single(EndingScript.For(EndingScene.Escape, Nothing).Lines).Text);
        Assert.Contains(EndingScript.For(EndingScene.Office, Nothing).Lines, line => line.Text.StartsWith("The summit goes ahead", StringComparison.Ordinal));

        // The room: stamped, then another slid over, then the cufflink; and not a word said.
        EndingScript room = EndingScript.For(EndingScene.Room, Nothing);
        Assert.Empty(room.Lines);
        LevelDef set = Set(EndingScene.Room, Nothing);
        GameSim sim = Standing(set);
        EndingCue stamp = Assert.Single(room.Cues, cue => cue.Target == Ending.WrittenOff), slide = Assert.Single(room.Cues, cue => cue.Kind == EndingCueKind.Slide);
        Assert.True(stamp.At < slide.At);
        room.Apply(sim, stamp.At - 0.1f);
        Assert.True(Gone(sim, Ending.WrittenOff));
        room.Apply(sim, stamp.At);
        Assert.False(Gone(sim, Ending.WrittenOff));
        Assert.Equal(slide.From, sim.State.PropShift[IndexOf(sim, Ending.NextFile)]);
        room.Apply(sim, slide.At + slide.Seconds);
        Assert.Equal(0f, sim.State.PropShift[IndexOf(sim, Ending.NextFile)].Length(), 4);
        Assert.Equal("cufflink", Assert.Single(set.Props, prop => prop.Id == Ending.Cufflink).Texture);
        System.Numerics.Vector3 last = room.CameraAt(room.Seconds).Eye;
        Assert.InRange(System.Numerics.Vector3.Distance(last, Ending.Wrist), 0.1f, 0.4f);

        // A one-armed man waves in the office scene (STORY §6).
        FigureDef waving = Assert.Single(Set(EndingScene.Office, Nothing).Figures, figure => figure.Id == Ending.Pemberton);
        Assert.Equal("wave", waving.Clip);
        Assert.True(Outfit.Find(waving.Outfit).EmptySleeve);
    }

    [Theory]
    [MemberData(nameof(EveryVersion))]
    public void EverySet_Builds_AndItsCameraNeverLeavesIt(EndingScene scene, EndingFacts facts)
    {
        LevelDef def = Ending.Build(scene, facts, out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Level level = Level.Build(def);

        Assert.True(Ending.TryParse(Ending.BayOf(scene, facts), out EndingScene read, out EndingFacts done));
        Assert.Equal((scene, facts), (read, done));

        EndingScript script = EndingScript.For(scene, facts);
        Assert.All(script.Cues.Where(cue => cue.Kind == EndingCueKind.Slide), cue => Assert.True(HasProp(def, cue.Target), cue.Target));
        Assert.All(script.Cues.Where(cue => cue.Kind is EndingCueKind.Show or EndingCueKind.Hide), cue => Assert.True(HasProp(def, cue.Target) || def.Figures.Any(figure => figure.Id == cue.Target), cue.Target));
        Assert.All(script.Cues.Where(cue => cue.Kind == EndingCueKind.Pose), cue =>
        {
            Assert.Contains(def.Figures, figure => figure.Id == cue.Target);
            Assert.Equal(cue.Clip, Poses.Find(cue.Clip).Name);
        });
        Assert.All(script.Cues.Where(cue => cue.Kind == EndingCueKind.Light), cue => Assert.Contains(level.MovingLights, light => light.Def.Id == cue.Target));
        Assert.True(script.Cues.Zip(script.Cues.Skip(1)).All(pair => pair.First.At <= pair.Second.At), "The cues are out of order.");
        Assert.All(def.Figures, figure => Assert.Equal((figure.Clip, figure.Outfit), (Poses.Find(figure.Clip).Name, Outfit.Find(figure.Outfit).Name)));
        Assert.True(script.Camera.Zip(script.Camera.Skip(1)).All(pair => pair.First.At <= pair.Second.At));
        Assert.All(script.Lines, line => Assert.True(line.At + line.Seconds <= script.Seconds, line.Text));
        for (float t = 0f; t <= script.Seconds; t += 0.1f)
        {
            Assert.True(level.FindRoom(script.CameraAt(t).Eye, -1) >= 0, $"At {t:0.0} s the camera is outside the set.");
        }

        // Out of black and into it, or else through static: never a plain picture that is simply there.
        Assert.True(script.BlackAt(0f) > 0.999f || script.StaticAt(0f), "It starts on a plain picture.");
        Assert.True(script.BlackAt(script.Seconds) > 0.999f || script.StaticAt(script.Seconds), "It ends on a plain picture.");
        Assert.Equal(0f, script.BlackAt(script.Seconds / 2f));
    }

    [Fact]
    public void NoOtherBay_IsTakenForTheEndings()
    {
        Assert.False(Ending.TryParse(null, out _, out _));
        Assert.False(Ending.TryParse("countdown", out _, out _));
        Assert.False(Ending.TryParse("ending", out _, out _));
    }

    [Fact]
    public void TheFacts_AreReadFromTheFile_EachFromItsOwnCase()
    {
        string summit = Cases.Campaign.Single(entry => entry.Level == Summit.Bay).Id, lair = Cases.Campaign.Single(entry => entry.Level == Lair.Bay).Id;
        PersonnelFile file = new PersonnelFile().WithClosed(summit, 1, 60f).WithClosed(lair, 1, 60f);
        Assert.Equal(Nothing, EndingScript.FactsOf(file, null));
        Assert.Equal(new EndingFacts(true, false, false), EndingScript.FactsOf(file.WithChoice(summit, StoryChoices.ElleryAlive, true), null));
        Assert.Equal(new EndingFacts(false, true, false), EndingScript.FactsOf(file.WithChoice(lair, StoryChoices.CorvaneSpared, true), null));

        // Fifteen of the sixteen is not all of them.
        PersonnelFile all = file;
        foreach (CaseEntry entry in Cases.Campaign)
        {
            Assert.False(EndingScript.FactsOf(all, null).AllEvidence);
            all = all.WithClosed(entry.Id, 1, 60f).WithFound(entry.Id, [StoryBook.EvidenceItem(entry.Number)!]);
        }

        Assert.True(EndingScript.FactsOf(all, null).AllEvidence);
    }

    // ---- Bodies, voices and music -------------------------------------------------------------------

    [Fact]
    public void AnEmptySleeve_LeavesOutTheForearmAndHand_AndNothingElse()
    {
        Outfit whole = Outfit.PembertonLook with { EmptySleeve = false };
        HashSet<BodyPart> with = [.. FigureView.BuildParts(whole.Skeleton, whole).Select(part => part.Part)];
        HashSet<BodyPart> without = [.. FigureView.BuildParts(whole.Skeleton, Outfit.PembertonLook).Select(part => part.Part)];

        Assert.Equal([BodyPart.LowerArmLeft, BodyPart.HandLeft], with.Except(without).Order());
        Assert.Equal(Outfit.PembertonLook.Name, Assert.Single(Outfit.All, outfit => outfit.EmptySleeve).Name);
    }

    [Fact]
    public void EveryLine_IsAmongTheVoicesLines()
    {
        Assert.Equal(4 + 16, EndingScript.EveryLine().Count);
        Assert.All(EndingScript.EveryLine(), line => Assert.Contains(Voices.AllLines(), spoken => spoken.Voice == line.Voice && spoken.Text == line.Text));
    }

    [Fact]
    public void AScenesSounds_AreHeardOnceEach_AndNoneLateAfterAJump()
    {
        EndingScript script = EndingScript.For(EndingScene.Office, new EndingFacts(true, true, true));
        List<string> heard = [];
        for (int step = 0; step < script.Seconds * 60f; step++)
        {
            script.Heard((step - 1) / 60f, step / 60f, heard);
        }

        Assert.Equal(3, heard.Count(name => name.StartsWith("say_", StringComparison.Ordinal)));
        Assert.Equal(script.Cues.Count(cue => cue.Kind == EndingCueKind.Sound) + 3, heard.Count);

        heard.Clear();
        script.Heard(0f, 20f, heard);
        Assert.Empty(heard);
    }

    [Fact]
    public void TheEndingsPieces_AreAtTheirLevels_AndOutlastTheirScenes()
    {
        foreach ((string piece, EndingScene scene, EndingFacts facts, float level) in ((string, EndingScene, EndingFacts, float)[])
        [
            (Music.EndingEscape, EndingScene.Escape, Nothing, Music.EndingEscapeLevel),
            (Music.EndingRoom, EndingScene.Room, Nothing, Music.EndingRoomLevel),
            (Music.EndingRoomLong, EndingScene.Room, Nothing with { AllEvidence = true }, Music.EndingRoomLevel),
            (Music.EndingNews, EndingScene.News, Nothing, Music.EndingNewsLevel),
            (Music.EndingWorkshop, EndingScene.Workshop, Nothing, Music.EndingWorkshopLevel),
            (Music.EndingHandshake, EndingScene.Handshake, Nothing, Music.EndingHandshakeLevel),
            (Music.EndingTable, EndingScene.Table, Nothing, Music.EndingRoomLevel),
        ])
        {
            EndingScript script = EndingScript.For(scene, facts);
            Assert.Equal(piece, script.Music);
            short[] samples = Music.RenderEnding(piece);
            double loud = Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);
            Assert.InRange(loud, level * 0.85, level * 1.15);
            Assert.InRange(samples.Length / (float)Synth.DefaultSampleRate, script.Seconds - 5f, script.Seconds + 6f);
        }
    }

    /// <summary>A set as the window has it: built, with nobody playing.</summary>
    private static GameSim Standing(LevelDef level) => new(Level.Build(level), level.Pads[0].Position, 0f);

    private static int IndexOf(GameSim sim, string id) => sim.Level.Props.Select((prop, index) => (prop, index)).Single(pair => pair.prop.Def.Id == id).index;

    private static bool Gone(GameSim sim, string id) => sim.State.PropGone[IndexOf(sim, id)];
}
