using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;

namespace SilverSight.Tests.Screens;

/// <summary>
/// Where the ending stands in the front end (R36): after the last case's report and before the desk, a key
/// a scene, never in a scene's first second, and to be seen again from the story once it has been earned.
/// </summary>
public sealed class EndingFlowTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-ending-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>At the desk with every case closed before the numbered one, and it under the hand, played and finished.</summary>
    private ScreenFlow JustClosed(int number)
    {
        FileCabinet cabinet = new(_folder);
        PersonnelFile file = new();
        foreach (CaseEntry entry in Cases.Campaign.Where(entry => entry.Number < number))
        {
            file = file.WithClosed(entry.Id, 1, 60f);
        }

        Assert.True(cabinet.Save(0, file, out _));
        ScreenFlow flow = AtTheDesk(cabinet, Cases.Campaign[number - 1]);
        Assert.Equal(FlowAction.StartMission, flow.Press(FlowKey.Start).Action);
        flow.Completed(90f, ["Time 1:30"]);
        Assert.Equal(FlowScreen.Report, flow.Screen);
        return flow;
    }

    private static ScreenFlow AtTheDesk(FileCabinet cabinet, CaseEntry on)
    {
        ScreenFlow flow = new(cabinet, null);
        Assert.True(flow.JumpTo("cases"));
        for (int i = 0; i < flow.Desk.Count && flow.Desk[flow.Picked] != on; i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal(on, flow.Desk[flow.Picked]);
        return flow;
    }

    private static void Wait(ScreenFlow flow, float seconds)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            flow.Advance(1f / 60f);
        }
    }

    [Fact]
    public void ClosingTheLastCase_GoesToTheThreeScenes_TheCredits_AndThenTheDesk()
    {
        ScreenFlow flow = JustClosed(16);
        Assert.Equal("case.countdown", ScreenFlow.LastCaseId);
        flow.Press(FlowKey.Confirm);

        foreach (EndingScene scene in Enum.GetValues<EndingScene>())
        {
            Assert.Equal(FlowScreen.Ending, flow.Screen);
            EndingScript script = flow.EndingNow!;
            Assert.Equal(scene, script.Scene);
            Wait(flow, script.Seconds - 0.1f - flow.Clock);
            Assert.Same(script, flow.EndingNow);
            Wait(flow, 0.2f);
        }

        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Assert.Null(flow.EndingNow);
        Wait(flow, ScreenFlow.EndCreditsSeconds + 0.1f);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(ScreenFlow.LastCaseId, flow.JustClosed);
        Assert.Equal(ScreenFlow.LastCaseId, flow.Desk[flow.Picked].Id);
    }

    [Fact]
    public void AKey_MovesOnOneSceneAtATime_ButNotInItsFirstSecond()
    {
        ScreenFlow flow = JustClosed(16);
        flow.Press(FlowKey.Confirm);

        for (int stop = 0; stop < 4; stop++)
        {
            (FlowScreen, EndingScene?) before = (flow.Screen, flow.EndingNow?.Scene);
            Wait(flow, ScreenFlow.EndingSkipLockSeconds - 0.2f);
            flow.Press(FlowKey.Confirm);
            Assert.Equal(before, (flow.Screen, flow.EndingNow?.Scene));
            Wait(flow, 0.4f);
            flow.Press(FlowKey.Confirm);
            Assert.NotEqual(before, (flow.Screen, flow.EndingNow?.Scene));
        }

        Assert.Equal(FlowScreen.Cases, flow.Screen);
    }

    [Fact]
    public void ClosingAnyOtherCase_GoesStraightToTheDesk()
    {
        ScreenFlow flow = JustClosed(15);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.Campaign[14].Id, flow.JustClosed);
        Assert.False(flow.EndingEarned);
    }

    [Fact]
    public void TheStorysFolder_PlaysTheEndingAgain_OnlyOnceItIsEarned()
    {
        FileCabinet cabinet = new(_folder);
        Assert.True(cabinet.Save(0, new PersonnelFile(), out _));
        ScreenFlow flow = AtTheDesk(cabinet, Cases.Story);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        Assert.Equal(FlowScreen.Story, flow.Screen);

        Assert.True(cabinet.Save(0, new PersonnelFile().WithClosed(ScreenFlow.LastCaseId, 0, 60f), out _));
        flow = AtTheDesk(cabinet, Cases.Story);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        Assert.Equal((FlowScreen.Ending, EndingScene.Escape), (flow.Screen, flow.EndingNow!.Scene));
        for (int i = 0; i < 4; i++)
        {
            Wait(flow, 1.1f);
            flow.Press(FlowKey.Back);
        }

        // Back at the story it was opened from, with nothing newly closed.
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.Story, flow.Desk[flow.Picked]);
        Assert.Null(flow.JustClosed);
    }

    [Theory]
    [InlineData("ending.escape", EndingScene.Escape)]
    [InlineData("ending.office", EndingScene.Office)]
    [InlineData("ending.room", EndingScene.Room)]
    [InlineData("ending", EndingScene.Escape)]
    [InlineData("ending.credits", null)]
    public void EachScene_CanBeOpenedByName_WithWhatIsPretended(string name, EndingScene? scene)
    {
        EndingFacts pretend = new(true, false, true);
        ScreenFlow flow = new(new FileCabinet(_folder), null) { EndingPretend = pretend };
        Assert.True(flow.JumpTo(name));
        Assert.Equal(scene is null ? FlowScreen.EndCredits : FlowScreen.Ending, flow.Screen);
        Assert.Equal(scene, flow.EndingNow?.Scene);
        Assert.True(flow.EndingNow is null || flow.EndingNow.Facts == pretend);
        Assert.False(new ScreenFlow(new FileCabinet(_folder), null).JumpTo("ending.nowhere"));
    }
}
