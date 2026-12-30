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

        foreach (EndingScene scene in Ending.ScenesOf(1))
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
        Wait(flow, CreditsReel.ActOne.Seconds - 0.5f);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Wait(flow, 0.7f);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(ScreenFlow.LastCaseId, flow.JustClosed);
        Assert.Equal(ScreenFlow.LastCaseId, flow.Desk[flow.Picked].Id);
    }

    [Fact]
    public void AKey_MovesOnOneSceneAtATime_ButNotInItsFirstSecond()
    {
        ScreenFlow flow = JustClosed(16);
        flow.Press(FlowKey.Confirm);

        for (int stop = 0; stop < 3; stop++)
        {
            (FlowScreen, EndingScene?) before = (flow.Screen, flow.EndingNow?.Scene);
            Wait(flow, ScreenFlow.EndingSkipLockSeconds - 0.2f);
            flow.Press(FlowKey.Confirm);
            Assert.Equal(before, (flow.Screen, flow.EndingNow?.Scene));
            Wait(flow, 0.4f);
            flow.Press(FlowKey.Confirm);
            Assert.NotEqual(before, (flow.Screen, flow.EndingNow?.Scene));
        }

        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
    }

    [Fact]
    public void TheCredits_AreSkippedByTwoKeys_TheSecondOfThemConfirm()
    {
        // Gavin, 26 Dec 2026: "skip by a button then another to confirm the intent".
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("ending.credits"));
        flow.Press(FlowKey.Confirm);
        Assert.False(flow.SkipAsked);

        // Asked by any key; a double press is not an answer; another key means no.
        Wait(flow, 1.1f);
        flow.Press(FlowKey.Other);
        Assert.True(flow.SkipAsked);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Wait(flow, 0.4f);
        flow.Press(FlowKey.Back);
        Assert.False(flow.SkipAsked);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);

        // Left alone, the question goes away, and the next key only asks again.
        flow.Press(FlowKey.Confirm);
        Assert.True(flow.SkipAsked);
        Wait(flow, ScreenFlow.SkipQuestionSeconds + 0.1f);
        Assert.False(flow.SkipAsked);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Wait(flow, 0.4f);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
    }

    [Fact]
    public void TheDrawer_OffersTheCredits_OnceAnyCardHasClosedTheLastCase_AndGetsThemBack()
    {
        FileCabinet cabinet = new(_folder);
        ScreenFlow flow = new(cabinet, null);
        Assert.True(flow.JumpTo("files"));
        Assert.False(flow.CreditsEarned);
        Assert.DoesNotContain("CREDITS", flow.View().Lines);

        // On the second card, so that it isn't only the open file that counts.
        Assert.True(cabinet.Save(1, new PersonnelFile().WithClosed(ScreenFlow.LastCaseId, 0, 60f), out _));
        Assert.True(flow.JumpTo("files"));
        Assert.True(flow.CreditsEarned);
        Assert.Equal("QUIT", flow.View().Lines[^1]);
        while (flow.View().Lines[flow.Picked] != "CREDITS")
        {
            flow.Press(FlowKey.Down);
        }

        int picked = flow.Picked;
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Wait(flow, CreditsReel.ActOne.Seconds + 0.1f);
        Assert.Equal((FlowScreen.Files, picked), (flow.Screen, flow.Picked));

        // Quit is still quit, one further along.
        flow.Press(FlowKey.Down);
        Assert.Equal(FlowAction.Quit, flow.Press(FlowKey.Confirm).Action);
    }

    [Fact]
    public void TheCreditsClock_WaitsForTheMusic_AndThenFollowsIt()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("ending.credits"));
        flow.CreditsHeld = true;
        Wait(flow, 2f);
        Assert.Equal(0f, flow.Clock);
        flow.CreditsHeld = false;
        flow.KeepCreditsTime(31.5f);
        flow.Advance(0.5f);
        Assert.Equal(32f, flow.Clock, 3);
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

        // The credits' question is up: answer it.
        Wait(flow, 0.4f);
        flow.Press(FlowKey.Confirm);

        // Back at the story it was opened from, with nothing newly closed.
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.Story, flow.Desk[flow.Picked]);
        Assert.Null(flow.JustClosed);
    }

    /// <summary>A desk with every case of both acts closed but HAVEN, or with that closed too.</summary>
    private ScreenFlow ActTwoDesk(bool finished, CaseEntry on)
    {
        FileCabinet cabinet = new(_folder);
        PersonnelFile file = new();
        foreach (CaseEntry entry in Cases.Campaign.Concat(Cases.ActTwo).Where(entry => finished || entry != Cases.ActTwo[^1]))
        {
            file = file.WithClosed(entry.Id, 1, 60f);
        }

        Assert.True(cabinet.Save(0, file, out _));
        ScreenFlow flow = new(cabinet, null) { ShowsActTwo = true };
        Assert.True(flow.JumpTo("act2.cases"));
        for (int i = 0; i < flow.Desk.Count && flow.Desk[flow.Picked] != on; i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal(on, flow.Desk[flow.Picked]);
        return flow;
    }

    /// <summary>R59: HAVEN's report is followed by Act Two's five scenes and its own credits, and never by Act One's.</summary>
    [Fact]
    public void ClosingHaven_GoesToItsFiveScenes_ItsOwnCredits_AndThenTheDesk()
    {
        ScreenFlow flow = ActTwoDesk(finished: false, Cases.ActTwo[^1]);
        Assert.Equal(FlowAction.StartMission, flow.Press(FlowKey.Start).Action);
        flow.Completed(900f, ["TIME 15:00"]);
        flow.Press(FlowKey.Confirm);
        foreach (EndingScene scene in (EndingScene[])[EndingScene.News, EndingScene.Workshop, EndingScene.Promotion, EndingScene.Handshake, EndingScene.Table])
        {
            Assert.Equal((FlowScreen.Ending, scene), (flow.Screen, flow.EndingNow?.Scene));
            Wait(flow, flow.EndingNow!.Seconds + 0.1f - flow.Clock);
        }

        Assert.Equal((FlowScreen.EndCredits, 2), (flow.Screen, flow.CreditsAct));

        // As long as its own reel, which is longer than the other.
        Wait(flow, 119f);
        Assert.Equal(FlowScreen.EndCredits, flow.Screen);
        Wait(flow, 1.5f);
        Assert.Equal((FlowScreen.Cases, 2, Cases.ActTwo[^1].Id), (flow.Screen, flow.Act, flow.JustClosed));
    }

    [Fact]
    public void ActTwosStoryFolder_PlaysActTwosEndingAgain_OnlyOnceItIsEarned()
    {
        ScreenFlow flow = ActTwoDesk(finished: false, Cases.StoryTwo);
        Assert.False(flow.EndingEarned);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        Assert.Equal(FlowScreen.Story, flow.Screen);

        flow = ActTwoDesk(finished: true, Cases.StoryTwo);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        Assert.Equal((FlowScreen.Ending, EndingScene.News), (flow.Screen, flow.EndingNow?.Scene));
    }

    [Fact]
    public void TheDrawersCredits_AskWhose_OnceACardHasFinishedActTwo()
    {
        FileCabinet cabinet = new(_folder);
        Assert.True(cabinet.Save(0, new PersonnelFile().WithClosed(ScreenFlow.LastCaseId, 0, 60f), out _));
        ScreenFlow flow = new(cabinet, null) { ShowsActTwo = true };
        Assert.True(flow.JumpTo("files"));
        Choose(flow);
        Assert.Equal((FlowScreen.EndCredits, 1), (flow.Screen, flow.CreditsAct));

        // Two acts' earned: it asks, with the latest picked, and either can be had.
        Assert.True(cabinet.Save(1, new PersonnelFile().WithClosed(ScreenFlow.LastCaseId, 0, 60f).WithClosed(Cases.ActTwo[^1].Id, 0, 60f), out _));
        Assert.True(flow.JumpTo("files"));
        Choose(flow);
        Assert.Equal(FlowScreen.CreditsChoice, flow.Screen);
        Assert.Equal(["ACT ONE", "ACT TWO", "BACK TO THE DRAWER"], flow.View().Lines);
        Assert.Equal((1, 2), (flow.Picked, flow.CreditsNextAct));
        flow.Press(FlowKey.Up);
        Assert.Equal(1, flow.CreditsNextAct);
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.EndCredits, 1), (flow.Screen, flow.CreditsAct));

        // Watched to the end: back at the choice, on the act just watched, and the other is one press away.
        Wait(flow, CreditsReel.ActOne.Seconds + 0.1f);
        Assert.Equal((FlowScreen.CreditsChoice, 0), (flow.Screen, flow.Picked));
        flow.Press(FlowKey.Down);
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.EndCredits, 2), (flow.Screen, flow.CreditsAct));
        Wait(flow, CreditsReel.Of(2).Seconds + 0.1f);
        Assert.Equal((FlowScreen.CreditsChoice, 1), (flow.Screen, flow.Picked));

        // Both ways out lead to the label it was asked from.
        flow.Press(FlowKey.Down);
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Files, "CREDITS"), (flow.Screen, flow.View().Lines[flow.Picked]));
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Back);
        Assert.Equal((FlowScreen.Files, "CREDITS"), (flow.Screen, flow.View().Lines[flow.Picked]));

        // A game that does not show Act Two gives nothing of it away, whatever is in its cards.
        ScreenFlow without = new(cabinet, null);
        Assert.True(without.JumpTo("files"));
        Choose(without);
        Assert.Equal((FlowScreen.EndCredits, 1), (without.Screen, without.CreditsAct));

        static void Choose(ScreenFlow flow)
        {
            for (int i = 0; i < 12 && flow.View().Lines[flow.Picked] != "CREDITS"; i++)
            {
                flow.Press(FlowKey.Down);
            }

            flow.Press(FlowKey.Confirm);
        }
    }

    [Theory]
    [InlineData("act2.ending", EndingScene.News, 0)]
    [InlineData("ending.table", EndingScene.Table, 0)]
    [InlineData("act2.ending.credits", null, 2)]
    [InlineData("ending.credits", null, 1)]
    public void ActTwosScenes_AndCredits_CanBeOpenedByName(string name, EndingScene? scene, int credits)
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo(name));
        Assert.Equal(scene, flow.EndingNow?.Scene);
        Assert.True(credits == 0 || (flow.Screen == FlowScreen.EndCredits && flow.CreditsAct == credits));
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
        Assert.False(flow.SkipAsked);
    }

    [Fact]
    public void ForAPicture_TheSkipQuestion_AndTheDrawersCredits_CanBeOpenedWithoutASave()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null) { EndingPretend = new EndingFacts(true, true, true) };
        Assert.True(flow.JumpTo("ending.skip"));
        Wait(flow, 2f);
        Assert.True(flow.SkipAsked);
        Assert.True(flow.JumpTo("files"));
        Assert.Contains("CREDITS", flow.View().Lines);
    }
}
