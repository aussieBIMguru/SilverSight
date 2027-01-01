using SilverSight.Engine.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;

namespace SilverSight.Tests.Screens;

/// <summary>The achievements outside a mission (R68): kept in the file, earned at the desk, told of by a slip, and read in a folder that gives nothing away.</summary>
public sealed class FeatScreenTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-feats-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static readonly Func<CaseEntry, IReadOnlyList<BadgeKind>> OneBadge = _ => [BadgeKind.NoAlarm, BadgeKind.SilverSight];

    private ScreenFlow InTheField(string bay = Barracks.Bay)
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("cases", bay));
        flow.Press(FlowKey.Start);
        Assert.Equal(FlowScreen.Mission, flow.Screen);
        return flow;
    }

    private static PersonnelFile Closed(params CaseEntry[] cases) => cases.Aggregate(new PersonnelFile(), (file, entry) => file.WithClosed(entry.Id, 0, 100f));

    private static ScreenFlow Reading(ScreenFlow flow, int act = 1)
    {
        Assert.True(flow.JumpTo("cases"));
        for (int i = 0; i < flow.Desk.Count && flow.Desk[flow.Picked] != Cases.FeatsOf(act); i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal(FlowAction.None, flow.Press(FlowKey.Confirm).Action);
        Assert.Equal(FlowScreen.Feats, flow.Screen);
        return flow;
    }

    [Fact]
    public void WhatAMissionEarns_IsSavedThereAndThen_AndToldOfOnce()
    {
        ScreenFlow flow = InTheField();
        flow.NoteFeats(["any.hats"]);
        flow.NoteFeats(["any.hats"]);
        flow.NoteFeats(["any.hats", "any.fall"]);
        Assert.Equal(["any.hats", "any.fall"], new FileCabinet(_folder).Load(0, out _)!.Feats!);
        Assert.Equal(2, flow.Toasts.Waiting);
    }

    [Fact]
    public void AnOldFile_HasNone_AndOneWithNullReads()
    {
        Directory.CreateDirectory(_folder);
        FileCabinet cabinet = new(_folder);
        File.WriteAllText(cabinet.PathOf(0), "{\"SchemaVersion\":1,\"Cases\":{}}");
        File.WriteAllText(cabinet.PathOf(1), "{\"SchemaVersion\":1,\"Cases\":{},\"Feats\":null}");
        Assert.False(cabinet.Load(0, out _)!.HasFeat("any.hats"));
        Assert.True(cabinet.Load(1, out _)!.WithFeats(["any.hats"]).HasFeat("any.hats"));
    }

    [Fact]
    public void AnOldFile_IsGivenWhatItHasDone_WhenItIsOpened()
    {
        FileCabinet cabinet = new(_folder);
        CaseEntry lair = Cases.WithLevel(Lair.Bay)!;
        Assert.True(cabinet.Save(0, Closed([.. Cases.Campaign]).WithChoice(lair.Id, StoryChoices.CorvaneSpared, true), out _));
        ScreenFlow flow = new(cabinet, null);
        flow.JumpTo("files");
        flow.Press(FlowKey.Confirm);
        Assert.True(flow.File.HasFeat("act1.day"));
        Assert.True(flow.File.HasFeat("lair.live"));
        Assert.False(flow.File.HasFeat("act1.more"));
        Assert.Equal(2, flow.Toasts.Waiting);
        Assert.Equal(flow.File.Feats, cabinet.Load(0, out _)!.Feats);
    }

    [Fact]
    public void AnActsBadges_WantEveryOneOfEveryCase_OverAnyRuns_ButNotAllAtOnce()
    {
        CaseEntry[] act = [.. Cases.Campaign, Cases.Rig];
        PersonnelFile file = act.Aggregate(Closed(act), (sofar, entry) => sofar.WithBadges(entry.Id, [BadgeKind.NoAlarm]));
        Assert.Contains("act1.badges", DeskFeats.New(file, OneBadge));
        PersonnelFile lacks = act[1..].Aggregate(Closed(act), (sofar, entry) => sofar.WithBadges(entry.Id, [BadgeKind.NoAlarm]));
        Assert.DoesNotContain("act1.badges", DeskFeats.New(lacks, OneBadge));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AnActsEvidence_WantsEveryCases_OverAnyRuns(int act)
    {
        string id = $"act{act}.evidence";
        CaseEntry[] cases = [.. Cases.CasesOf(act)];
        PersonnelFile all = cases.Aggregate(new PersonnelFile(), Finding);
        Assert.Contains(id, DeskFeats.New(all, OneBadge));
        for (int left = 0; left < cases.Length; left++)
        {
            PersonnelFile lacks = cases.Where((_, i) => i != left).Aggregate(Closed(cases), Finding);
            Assert.DoesNotContain(id, DeskFeats.New(lacks, OneBadge));
        }

        // A later run without it takes nothing away.
        Assert.Contains(id, DeskFeats.New(all.WithClosed(cases[0].Id, 2, 50f), OneBadge));

        PersonnelFile Finding(PersonnelFile file, CaseEntry entry) => file.WithClosed(entry.Id, 0, 100f).WithFound(entry.Id, [StoryBook.EvidenceItem(act, entry.Number)!]);
    }

    /// <summary>It can't be had until every case of the act is built and has some.</summary>
    [Fact]
    public void ActThreesEvidence_WaitsForTheWholeAct()
    {
        PersonnelFile file = Cases.ActThree.Aggregate(new PersonnelFile(), (sofar, entry) => sofar.WithClosed(entry.Id, 0, 100f).WithFound(entry.Id, StoryBook.EvidenceItem(3, entry.Number) is string item ? [item] : []));
        Assert.Equal(Cases.ActThree.All(entry => StoryBook.EvidenceItem(3, entry.Number) is not null), DeskFeats.New(file, OneBadge).Contains("act3.evidence"));
    }

    [Fact]
    public void TheBonusAtCovert_AndEveryOther_AreEachWorthOne()
    {
        PersonnelFile file = new PersonnelFile().WithClosed(Cases.RigId, 1, 100f);
        Assert.Empty(DeskFeats.New(file, OneBadge));
        Assert.Equal(["act1.more"], DeskFeats.New(file.WithClosed(Cases.RigId, 2, 100f), OneBadge));

        // The last one earns its act, and the last of all earns the lot.
        string[] others = [.. AchievementBook.All.Select(one => one.Id).Where(id => id is not ("act1.all" or "act2.all" or "act3.all" or AchievementBook.Everything))];
        Assert.Equal(["act1.all", "act2.all", "act3.all", AchievementBook.Everything], DeskFeats.New(new PersonnelFile().WithFeats(others), OneBadge));
        Assert.DoesNotContain(AchievementBook.Everything, DeskFeats.New(new PersonnelFile().WithFeats(others[1..]), OneBadge));
    }

    [Fact]
    public void WhatIsShown_IsAsMuchAsItGivesAway_UntilTheCaseIsClosed()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("cases"));
        FeatLine open = Line("barracks.bed"), isSealed = Line("lair.live");
        Assert.True(open is { Named: true, Told: true, Where: "Barracks" });
        Assert.True(isSealed is { Named: false, Told: false, Where: null });
        Assert.False(Line("any.hostage").Named);

        // Everything up to TRAIN closed: VIENNA is open, and says what it may.
        Assert.True(new FileCabinet(_folder).Save(0, Closed([.. Cases.Campaign.Take(2)]), out _));
        Assert.True(flow.JumpTo("cases"));
        Assert.True(Line("train.goose") is { Named: true, Told: true, Earned: false });
        Assert.True(Line("vienna.roofs") is { Named: true, Told: true });
        Assert.True(Line("vienna.father") is { Named: true, Told: false });
        Assert.True(Line("vienna.corners") is { Named: false, Told: false, Where: "Vienna" });

        // Earned is earned, whatever it gave away.
        Assert.True(new FileCabinet(_folder).Save(0, flow.File.WithFeats(["vienna.corners"]), out _));
        Assert.True(flow.JumpTo("cases"));
        Assert.True(Line("vienna.corners") is { Named: true, Told: true, Earned: true });

        FeatLine Line(string id) => flow.LineOf(AchievementBook.Find(id)!);
    }

    [Fact]
    public void TheFolder_LiesUnderTheStory_AndIsOpenedTurnedAndClosed()
    {
        for (int act = 1; act <= 3; act++)
        {
            List<CaseEntry> desk = Cases.All(null, act);
            Assert.Equal(desk.IndexOf(Cases.StoryOf(act)) + 1, desk.IndexOf(Cases.FeatsOf(act)));
        }

        ScreenFlow flow = Reading(new(new FileCabinet(_folder), null));
        int pages = flow.FeatPages.Count;
        Assert.Equal(AchievementBook.All.Count(one => one.Act is 0 or 1), flow.FeatPages.Sum(page => page.Lines.Count));
        flow.Press(FlowKey.Left);
        Assert.Equal(0, flow.Spread);
        for (int i = 0; i < pages + 2; i++)
        {
            flow.Press(FlowKey.Right);
        }

        Assert.Equal(pages - 1, flow.Spread);
        Assert.Equal($"PAGE {pages} OF {pages}", flow.View().Note);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.FeatsOf(1), flow.Desk[flow.Picked]);
    }

    [Fact]
    public void EveryLine_FitsItsPage()
    {
        // The narrowest picture there is: 4 by 3.
        const int width = 320, where = 12;
        int letters = PaperScreens.FeatLetters(width);
        Assert.All(AchievementBook.All, one =>
        {
            Assert.True(Paper.Wrap(one.For + ".", letters).Count <= 2, $"{one.Id} is {Paper.Wrap(one.For + ".", letters).Count} lines");
            Assert.True(one.Name.Length + where <= letters, one.Id);
        });
        Assert.All(Cases.Campaign.Concat(Cases.ActTwo).Concat(Cases.ActThree), entry => Assert.True(entry.Title.Length < where));
        Assert.True(PixelFont.Advance > 0);
    }

    [Fact]
    public void Slips_ComeOneAtATime_WaitTheirTurn_AndALotAtOnceIsOneSlip()
    {
        FeatToasts slips = new();
        slips.Add(["any.hats", "any.fall"]);
        Assert.False(slips.Step(0.1f, held: true));
        Assert.Equal(0, slips.Count);
        Assert.True(slips.Step(0.1f, held: false));
        Assert.Equal("any.hats", slips.Up!.Id);
        Assert.False(slips.Step(FeatToasts.Seconds - 0.1f, held: false));
        Assert.Equal("any.hats", slips.Up!.Id);
        Assert.True(slips.Step(0.2f, held: false));
        Assert.Equal("any.fall", slips.Up!.Id);
        Assert.False(slips.Step(FeatToasts.Seconds, held: true));
        Assert.Equal(0, slips.Count);

        slips.Add([.. AchievementBook.All.Take(FeatToasts.MostInARow + 1).Select(one => one.Id)]);
        Assert.True(slips.Step(0.1f, held: false));
        Assert.Null(slips.Up);
        Assert.Equal(FeatToasts.MostInARow + 1, slips.Count);
        Assert.Equal(0, slips.Waiting);
    }
}
