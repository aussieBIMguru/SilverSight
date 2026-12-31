using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Sim.Gear;
using SilverSight.Game.Art;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>CHAMBERS as it is seen, heard and filed: every line has its clip and the time it needs, the folder gives nothing away, and no lock can be got round.</summary>
public sealed class ChambersLookTests(ITestOutputHelper output)
{
    private static readonly LevelDef Def = Chambers.Build();

    private static float Seconds(string clip)
    {
        byte[] file = File.ReadAllBytes(Path.Combine(Voices.FindFolder()!, clip + ".wav"));
        return (file.Length - 44) / (float)BitConverter.ToInt32(file, 28);
    }

    [Fact]
    public void EveryLineOfTheStandoff_HasItsClip_AndTheTimeItNeeds()
    {
        StandoffDef hall = Def.Mission!.Standoff!;
        Assert.Equal(Voices.DrayVoice, Voices.OfFigure(Chambers.Leader, "long_coat", 0));
        float warning = Seconds(Voices.Name(Voices.DrayVoice, hall.WarningLine)), orders = Seconds(Voices.Name(Voices.Radio, hall.OrdersLine));
        output.WriteLine($"warning {warning:0.00} of {hall.WarningSeconds}, orders {orders:0.00} of {hall.OrdersSeconds}");

        // Fails on the first times given: the orders were still being read when the count began.
        Assert.InRange(hall.WarningSeconds, warning + 0.3f, warning + 2f);
        Assert.InRange(hall.OrdersSeconds, orders + 0.3f, orders + 2f);
        Assert.All(hall.CountLines, line => Assert.True(Seconds(Voices.Name(Voices.Radio, line)) < 0.9f, line));
        Assert.All((string[])[hall.EndedLine, hall.DarkLine], line => Assert.True(Seconds(Voices.Name(Voices.DrayVoice, line)) > 1f));
        Assert.True(Seconds(Voices.Name(Voices.Radio, hall.RowsLine)) > 1f);
    }

    [Fact]
    public void EveryOtherLine_HasItsClip_AndStroudIsOnlyHeard()
    {
        MissionDef mission = Def.Mission!;
        string folder = Voices.FindFolder()!;
        bool OnDisk(string name) => File.Exists(Path.Combine(folder, name + ".wav"));
        Assert.All(mission.Tannoy!.Sets.SelectMany(set => set.Lines), line => Assert.True(OnDisk(Voices.Name(Voices.DrayVoice, line)), line));
        Assert.All(mission.Cues.Select(cue => cue.Line).Concat(mission.Objectives.Select(objective => objective.Radio).OfType<string>()),
            line => Assert.True(OnDisk(Voices.RadioClip(mission, line.ToUpperInvariant(), OnDisk)), line));
        Assert.Equal([Voices.DrayVoice, Voices.StroudRadio, Voices.StroudRadio, Voices.StroudRadio], mission.Cues.Where(cue => cue.Voice is not null).Select(cue => cue.Voice!));
        Assert.DoesNotContain(Def.Figures, figure => figure.Id.Contains("stroud", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Good evening.", Def.Figures.Select(figure => figure.Held?.Says));
    }

    [Fact]
    public void EveryClip_IsOverInTheTimeTheAirIsKeptForIt_ButTheOneBrokenInOn()
    {
        MissionDef mission = Def.Mission!;
        string folder = Voices.FindFolder()!;
        bool OnDisk(string name) => File.Exists(Path.Combine(folder, name + ".wav"));
        foreach (string line in mission.Tannoy!.Sets.SelectMany(set => set.Lines))
        {
            Assert.True(Seconds(Voices.Name(Voices.DrayVoice, line)) <= GameSim.AirSeconds(line.Length), line);
        }

        foreach (string line in mission.Cues.Select(cue => cue.Line).Concat(mission.Objectives.Select(objective => objective.Radio).OfType<string>()))
        {
            Assert.True(Seconds(Voices.RadioClip(mission, line.ToUpperInvariant(), OnDisk)) <= GameSim.AirSeconds(line.Length), line);
        }

        // He starts on its last words, and not after them.
        string cut = mission.Objectives.Single(objective => objective.Id == "snipers").Radio!;
        Assert.InRange(Seconds(Voices.RadioClip(mission, cut.ToUpperInvariant(), OnDisk)) - cut.Length / GameSim.CutInLettersPerSecond, 0.2f, 1.5f);
    }

    [Fact]
    public void NothingOnTheScreen_PointsOutTheManWhoIsNotAfraid()
    {
        // ACT2_STORY's own rule: he is one of six, and is counted and named as the rest are, which is not at all.
        Assert.All(Def.Figures.Where(figure => Chambers.Hostages.Contains(figure.Id)), figure => Assert.Equal(string.Empty, figure.Held!.Name));
        string all = string.Join(' ', [.. Def.Mission!.Briefing, .. Def.Mission.Notes.Select(note => note.Text), .. Def.Mission.Cues.Select(cue => cue.Line)]);
        Assert.DoesNotMatch("(?i)grey-haired|not afraid|cufflink", all);
    }

    [Fact]
    public void TheFolder_HasItsOrdersNotesAndPhotograph_AndGivesAwayNoTurn()
    {
        MissionDef mission = Cases.MissionOf(Cases.ActTwo[3], null)!;
        Assert.Equal(("EAGLET", false, "E. Hask"), (mission.Agent, mission.Burnt, mission.SignedBy));
        Assert.InRange(mission.Briefing.Sum(paragraph => paragraph.Length), 100, 560);
        Assert.All(mission.Notes, note => Assert.True(note.Text.Length <= 360));
        string all = string.Join(" ", [.. mission.Briefing, .. mission.Notes.Select(note => note.Text)]);
        Assert.DoesNotMatch("(?i)plague|epidemic|copying|Stroud|hired|\\beagle\\b", all);
        Assert.True(File.Exists(Path.Combine(RepoPaths.Root, "assets", TextureFiles.PhotosFolder, Chambers.Bay + ".png")));
    }

    [Fact]
    public void NoLock_CanBeGotRound()
    {
        Level level = Level.Build(Def);
        IReadOnlyList<string> locked = LockCheck.Problems(level, Chambers.StartPad);
        output.WriteLine(string.Join(Environment.NewLine, locked));

        // The two rooms behind the stage are opened by the shot and by nothing else, which the check rightly can't see.
        Assert.All(locked, problem => Assert.Contains("backstage", problem, StringComparison.Ordinal));
        Assert.Equal(4, locked.Count);
    }

    [Fact]
    public void FarOffInACrowd_ABodyIsPlainer_AndNoSmaller()
    {
        List<(BodyPart Part, string Texture, MeshBuilder Builder)> near = FigureView.BuildParts(Skeleton.Human, Outfit.Guard), far = FigureView.BuildParts(Skeleton.Human, Outfit.Guard, plain: true);
        int nearTriangles = near.Sum(part => part.Builder.TriangleCount), farTriangles = far.Sum(part => part.Builder.TriangleCount);
        output.WriteLine($"{nearTriangles} near, {farTriangles} far");
        Assert.True(farTriangles < nearTriangles * 0.6f);
        Assert.Equal(near.Select(part => part.Part).Distinct(), far.Select(part => part.Part).Distinct());
    }
}