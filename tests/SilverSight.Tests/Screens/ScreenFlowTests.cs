using SilverSight.Game.Design;
using SilverSight.Game.Screens;
using SilverSight.Sim.Story;
using SilverSight.Sim.Design;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The front end's flow (R14 P0): every path in the round's diagram is walked by key presses alone, none is
/// a dead end, and what is open and what is saved follow Gavin's settled answers.
/// </summary>
public sealed class ScreenFlowTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-flow-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private FileCabinet Cabinet => new(Path.Combine(_folder, "files"));

    private LevelFiles Levels => new(Path.Combine(_folder, "levels"));

    private ScreenFlow NewFlow(bool custom = false) => new(Cabinet, custom ? Levels : null);

    /// <summary>A file that has closed the campaign's last case and nothing else: enough to break the bonus file's seal.</summary>
    private static PersonnelFile FinishedFile => new PersonnelFile().WithClosed(Cases.Campaign[^1].Id, 0, 0f);

    [Fact]
    public void ThePlatform_IsABonusFile_SealedUntilTheLastCaseIsClosed_AtAnyClearance()
    {
        // Gavin, 25 Dec 2026: "make platform a bonus mission for beating the game vs unlocked by default".
        PersonnelFile fresh = new();
        Assert.False(Cases.CampaignFinished(fresh));
        Assert.All(new[] { 0, 1, 2 }, clearance => Assert.Equal(CaseState.Sealed, Cases.StateOf(Cases.Rig, clearance, fresh)));

        // Fifteen of the sixteen is not the game.
        PersonnelFile nearly = fresh;
        foreach (CaseEntry entry in Cases.Campaign.Take(Cases.Campaign.Count - 1))
        {
            nearly = nearly.WithClosed(entry.Id, 2, 100f);
        }

        Assert.Equal(CaseState.Sealed, Cases.StateOf(Cases.Rig, 0, nearly));

        // The last one, at the easiest clearance: open at every clearance, and closed where it has been played.
        PersonnelFile done = nearly.WithClosed(Cases.Campaign[^1].Id, 0, 100f);
        Assert.True(Cases.CampaignFinished(done));
        Assert.All(new[] { 0, 1, 2 }, clearance => Assert.Equal(CaseState.Open, Cases.StateOf(Cases.Rig, clearance, done)));
        Assert.Equal(CaseState.Closed, Cases.StateOf(Cases.Rig, 1, done.WithClosed(Cases.RigId, 1, 100f)));

        // On a new file's desk it is a sealed tab that says how it is opened, and cannot be started.
        ScreenFlow flow = AtTheCases(onThePlatform: false);
        for (int i = 0; i < 20 && !flow.View().Lines[flow.View().Selected].StartsWith("--", StringComparison.Ordinal); i++)
        {
            flow.Press(FlowKey.Down);
        }

        FlowView view = flow.View();
        Assert.EndsWith("SEALED", view.Lines[view.Selected]);
        Assert.DoesNotContain("PLATFORM", view.Lines[view.Selected]);
        Assert.Equal(Cases.BonusSealedNote, view.Note);
        Assert.NotEqual(FlowAction.StartMission, flow.Press(FlowKey.Start).Action);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
    }

    private static void Press(ScreenFlow flow, params FlowKey[] keys)
    {
        foreach (FlowKey key in keys)
        {
            flow.Press(key);
        }
    }

    /// <summary>
    /// Past the intro, into the first file, taking the clearance given, to the desk; and, unless asked not
    /// to, down to the platform's folder, which most of these tests play. (The desk itself opens on case 1
    /// now that BARRACKS is built.)
    /// </summary>
    private ScreenFlow AtTheCases(int clearance = 1, bool custom = false, bool onThePlatform = true)
    {
        if (onThePlatform)
        {
            // The platform is a bonus file now, sealed until the campaign's last case is closed (R36):
            // the tests that play it start from a file that has done so, at the easiest clearance.
            Assert.True(Cabinet.Save(0, FinishedFile, out _));
        }

        ScreenFlow flow = NewFlow(custom);
        Press(flow, FlowKey.Other, FlowKey.Other, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Clearance, flow.Screen);
        Press(flow, FlowKey.Left, FlowKey.Left);
        for (int i = 0; i < clearance; i++)
        {
            flow.Press(FlowKey.Right);
        }

        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(clearance, flow.Clearance);
        for (int i = 0; i < 20 && onThePlatform && CaseUnderThePick(flow) != Cases.Rig; i++)
        {
            flow.Press(FlowKey.Down);
        }

        return flow;
    }

    /// <summary>From the desk into the stand-in mission, by Start.</summary>
    private static FlowRequest IntoTheMission(ScreenFlow flow)
    {
        Assert.Equal(Cases.Rig, CaseUnderThePick(flow));
        FlowRequest request = flow.Press(FlowKey.Start);
        Assert.Equal(FlowAction.StartMission, request.Action);
        Assert.Equal(FlowScreen.Mission, flow.Screen);
        return request;
    }

    private static CaseEntry? CaseUnderThePick(ScreenFlow flow)
    {
        FlowView view = flow.View();
        string line = view.Lines[view.Selected];
        return line.StartsWith("-- PLATFORM", StringComparison.Ordinal) ? Cases.Rig
            : line.StartsWith("--", StringComparison.Ordinal) ? Cases.OldRig
            : Cases.Campaign.FirstOrDefault(entry => line.StartsWith($"{entry.Number:00} ", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDrawersCards_ShowWhatIsOnFile_AndABlankCardIsBlank()
    {
        ScreenFlow flow = AtTheCases();
        IntoTheMission(flow);
        flow.Completed(95f, ["Time 1:35"]);
        Press(flow, FlowKey.Other, FlowKey.Back, FlowKey.Back);
        Assert.Equal(FlowScreen.Files, flow.Screen);

        PersonnelFile? used = flow.CardAt(0, out bool damaged);
        Assert.NotNull(used);
        Assert.False(damaged);
        Assert.True(used.FieldSeconds >= 95f);
        Assert.Null(flow.CardAt(1, out damaged));
        Assert.False(damaged);
    }

    [Fact]
    public void AnOpenFolder_HasItsOrders_ItsObjectives_AndThePlanOfItsSite()
    {
        ScreenFlow flow = AtTheCases();
        Assert.Equal(Cases.Rig, CaseUnderThePick(flow));
        flow.Press(FlowKey.Confirm);

        Assert.Equal(FlowScreen.Dossier, flow.Screen);
        Assert.NotNull(flow.Mission);
        Assert.NotEmpty(flow.Mission.Briefing);
        Assert.NotNull(flow.Site);
        Assert.NotEmpty(flow.Site.Rooms);
    }

    /// <summary>The spec's page: about 28 letters a line. No word of the rig's orders or objectives is too long to wrap onto one.</summary>
    [Fact]
    public void TheRigsDossier_WrapsToAPagesWidth()
    {
        MissionDef mission = Cases.MissionOf(Cases.Rig, null)!;
        int letters = Paper.Letters(172 - 14);

        Assert.NotEmpty(mission.Notes);
        Assert.All(mission.Briefing.Concat(mission.Objectives.Select(objective => objective.Text)).Concat(mission.Notes.Select(note => note.Text)), text =>
            Assert.All(Paper.Wrap(text, letters), line => Assert.True(line.Length <= letters, $"'{line}' is wider than a page.")));
    }

    [Fact]
    public void TheLadder_OpensTheNextCase_AtTheClearanceItWasClosedAt_AndEveryEasierOne()
    {
        int[] best = [CaseLadder.Never, CaseLadder.Never, CaseLadder.Never];

        // Case 1 is open at every clearance from the start; the rest are sealed.
        Assert.All(Enumerable.Range(0, 3), clearance => Assert.Equal(CaseState.Open, CaseLadder.StateOf(best, 0, clearance)));
        Assert.Equal(CaseState.Sealed, CaseLadder.StateOf(best, 1, 0));

        // Closed at Secret Agent: closed there and at Agent, still open at Covert Agent; the next opens to match.
        best[0] = CaseLadder.AfterClosing(best[0], 1);
        Assert.Equal(CaseState.Closed, CaseLadder.StateOf(best, 0, 0));
        Assert.Equal(CaseState.Closed, CaseLadder.StateOf(best, 0, 1));
        Assert.Equal(CaseState.Open, CaseLadder.StateOf(best, 0, 2));
        Assert.Equal(CaseState.Open, CaseLadder.StateOf(best, 1, 0));
        Assert.Equal(CaseState.Open, CaseLadder.StateOf(best, 1, 1));
        Assert.Equal(CaseState.Sealed, CaseLadder.StateOf(best, 1, 2));
        Assert.Equal(CaseState.Sealed, CaseLadder.StateOf(best, 2, 0));

        // An easier win afterwards takes nothing away.
        Assert.Equal(1, CaseLadder.AfterClosing(best[0], 0));
        Assert.Equal((1, 1, 0), (CaseLadder.ClosedAt(best, 0), CaseLadder.ClosedAt(best, 1), CaseLadder.ClosedAt(best, 2)));
        Assert.Equal((1, 0), (CaseLadder.NewestOpen(best, 1), CaseLadder.NewestOpen(best, 2)));
        Assert.Equal(CaseState.Sealed, CaseLadder.StateOf(best, 9, 0));
    }

    [Fact]
    public void TheIntro_RunsByItself_OrIsSkippedByAnyKey_AndNeverLocksAPress()
    {
        ScreenFlow flow = NewFlow();
        Assert.Equal(FlowScreen.Credits, flow.Screen);
        Assert.Contains("PRODUCED WITH: CLAUDE CODE", flow.View().Lines);

        flow.Advance(ScreenFlow.CreditsSeconds / 2f + 0.1f);
        Assert.Contains("AUTHOR: GAVIN NICHOLLS", flow.View().Lines);
        flow.Advance(ScreenFlow.CreditsSeconds / 2f);
        Assert.Equal(FlowScreen.Spy, flow.Screen);
        flow.Advance(ScreenFlow.SpySeconds + 0.01f);
        Assert.Equal(FlowScreen.Title, flow.Screen);
        Assert.Equal(10f, ScreenFlow.CreditsSeconds + ScreenFlow.SpySeconds);

        // A second launch: the first key, in the first frame, goes to the title; the next to the files.
        ScreenFlow hurried = NewFlow();
        hurried.Press(FlowKey.Other);
        Assert.Equal(FlowScreen.Title, hurried.Screen);
        Assert.Equal("SILVERSIGHT", hurried.View().Title);
        hurried.Press(FlowKey.Back);
        Assert.Equal(FlowScreen.Title, hurried.Screen);
        hurried.Press(FlowKey.Other);
        Assert.Equal(FlowScreen.Files, hurried.Screen);
    }

    [Fact]
    public void ThreeFiles_ANewOneIsStartedByChoosingIt_ThenClearance_ThenTheDesk()
    {
        ScreenFlow flow = NewFlow();
        Press(flow, FlowKey.Other, FlowKey.Other);
        Assert.Equal(["FILE 1   NEW FILE", "FILE 2   NEW FILE", "FILE 3   NEW FILE", "SHRED A FILE", "LEVEL DESIGNER", "SETTINGS", "QUIT"], flow.View().Lines);

        Press(flow, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Clearance, flow.Screen);
        Assert.Equal(1, flow.Slot);
        Assert.True(Cabinet.Exists(1));

        // Three passes, each saying how far you have got on it; it opens on the middle one for a new file.
        FlowView passes = flow.View();
        Assert.Equal(["AGENT         CASES CLOSED 0/16", "SECRET AGENT  CASES CLOSED 0/16", "COVERT AGENT  CASES CLOSED 0/16"], passes.Lines);
        Assert.Equal(1, passes.Selected);

        Press(flow, FlowKey.Right, FlowKey.Right, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(2, flow.Clearance);
        Assert.Equal("CASES: COVERT AGENT", flow.View().Title);

        // The clearance last used is kept: the file opens on it next time.
        ScreenFlow again = NewFlow();
        Press(again, FlowKey.Other, FlowKey.Other, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(2, again.View().Selected);
    }

    [Fact]
    public void TheCampaign_IsSixteenCases_NumberedOneToSixteen_EachOnce()
    {
        // The desk once listed SHIPYARD and JUNGLE twice over (a merge kept both sides), which also threw
        // the ladder out: a case's place in the list is its number less one.
        Assert.Equal(Enumerable.Range(1, 16), Cases.Campaign.Select(entry => entry.Number));
        Assert.Equal(16, Cases.Campaign.Select(entry => entry.Id).Distinct().Count());
        Assert.Equal(16, Cases.Campaign.Select(entry => entry.Title).Distinct().Count());
        Assert.Equal(StoryProgress.Missions, Cases.Campaign.Count);
    }

    [Fact]
    public void AFileFromBeforeTheCampaignGrew_KeepsWhatItClosed_AndTheTwoNewCasesAreOpenAndSealNothing()
    {
        // WORKSHOP and FREIGHTER went in at 10 and 13 (25 Dec 2026). A save file keeps a case under its id,
        // so SUMMIT, TOWER and CAVES keep the ids they had as 10, 11 and 12: Gavin's file had closed all
        // twelve that existed, and none of that may move to another case or be sealed behind a new one.
        string Id(string title) => Cases.Campaign.Single(entry => entry.Title == title).Id;
        Assert.Equal(("case.10", "case.11", "case.12"), (Id("Summit"), Id("Tower"), Id("Caves")));
        Assert.All(Cases.Campaign.Take(9), entry => Assert.Equal($"case.{entry.Number:00}", entry.Id));

        PersonnelFile file = new();
        for (int old = 1; old <= 12; old++)
        {
            file = file.WithClosed($"case.{old:00}", 0, 300f + old);
        }

        CaseState State(string title) => Cases.StateOf(Cases.Campaign.Single(entry => entry.Title == title), 0, file);
        Assert.All(new[] { "Barracks", "Prison", "Summit", "Tower", "Caves" }, title => Assert.Equal(CaseState.Closed, State(title)));
        Assert.Equal(CaseState.Open, State("Workshop"));
        Assert.Equal(CaseState.Open, State("Freighter"));
        Assert.Equal(CaseState.Open, State("Lair"));
        Assert.Equal(CaseState.Sealed, State("Countdown"));
        Assert.Equal(310f + 0f, file.BestSeconds(Id("Summit"), 0));
        Assert.Equal(12, CaseLadder.ClosedAt(Cases.CampaignBest(file), 0));

        // And the story folder reads the same file by the new numbers: SUMMIT's page is open at 11, WORKSHOP's locked at 10.
        StoryProgress progress = Cases.StoryProgressOf(file, null);
        Assert.True(progress.Closed(11) && progress.Closed(12) && progress.Closed(14));
        Assert.False(progress.Closed(10) || progress.Closed(13) || progress.Closed(15) || progress.Closed(16));
    }

    [Fact]
    public void TheDesk_ShowsSealedCasesByNumberOnly_AndOpensOnWhatThereIsToPlay()
    {
        ScreenFlow flow = AtTheCases(onThePlatform: false);
        FlowView desk = flow.View();

        // The desk opens on the first case there is to play: case 1, now that it is built.
        Assert.Equal(Cases.Campaign[0], CaseUnderThePick(flow));
        Assert.Equal(0, desk.Selected);
        Assert.Equal("01 BARRACKS              OPEN", desk.Lines[0]);
        Assert.Equal("NIGHT, SNOW.", desk.Note);

        // Case 2 is a number and a bar.
        Assert.StartsWith("02 ===", desk.Lines[1], StringComparison.Ordinal);
        Assert.EndsWith("SEALED", desk.Lines[1], StringComparison.Ordinal);
        Assert.DoesNotContain("NIGHT TRAIN", desk.Lines[1], StringComparison.Ordinal);
        Assert.All(desk.Lines, line => Assert.True(line.Length <= ScreenFlow.LineWidth, line));

        // It can't be gone into, and says why. A sealed case doesn't even say where it is.
        Press(flow, FlowKey.Down, FlowKey.Start);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal("SEALED. CLOSE CASE 01 AT THIS CLEARANCE FIRST.", flow.View().Note);
        Press(flow, FlowKey.Down);
        Assert.Equal(string.Empty, flow.View().Note);

        // Case 1 has a dossier of its own, and starting it asks for its level by its one-word name.
        Press(flow, FlowKey.Up, FlowKey.Up, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Dossier, flow.Screen);
        Assert.Equal("BARRACKS: ORDERS", flow.View().Title);
        Assert.Equal("barracks", Cases.BayOf(Cases.Campaign[0]));
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.Campaign[0], "secret"), flow.Press(FlowKey.Start));
    }

    [Fact]
    public void TheDossier_IsThreeSpreads_ConfirmTurnsThePage_AndTheLastOneStartsTheMission()
    {
        ScreenFlow flow = AtTheCases(clearance: 0);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Dossier, flow.Screen);
        Assert.Equal("PLATFORM: ORDERS", flow.View().Title);
        Assert.StartsWith("HALCYON PLATFORM WENT QUIET", flow.View().Lines[0], StringComparison.Ordinal);

        flow.Press(FlowKey.Confirm);
        Assert.Equal("PLATFORM: SITE AND KIT", flow.View().Title);
        flow.Press(FlowKey.Confirm);
        FlowView objectives = flow.View();
        Assert.Equal("PLATFORM: OBJECTIVES", objectives.Title);

        // At Agent's clearance, three objectives are above it: listed, and blacked out.
        Assert.Contains("- COPY THE SHIPPING FILES", objectives.Lines);
        Assert.Equal(3, objectives.Lines.Count(line => line.StartsWith("- ===", StringComparison.Ordinal)));
        Assert.DoesNotContain(objectives.Lines, line => line.Contains("GENERATOR", StringComparison.Ordinal));
        Assert.Contains("CLEARANCE       AGENT", objectives.Lines);
        Assert.All(objectives.Lines, line => Assert.True(line.Length <= ScreenFlow.LineWidth, line));

        // Left and right turn either way, and stop at the ends.
        Press(flow, FlowKey.Left, FlowKey.Left, FlowKey.Left);
        Assert.Equal(0, flow.Spread);
        Press(flow, FlowKey.Right, FlowKey.Right, FlowKey.Right);
        Assert.Equal(2, flow.Spread);

        FlowRequest request = flow.Press(FlowKey.Confirm);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.Rig, "agent"), request);

        // At Covert Agent nothing is barred.
        ScreenFlow covert = AtTheCases(clearance: 2);
        Press(covert, FlowKey.Confirm, FlowKey.Confirm, FlowKey.Confirm);
        Assert.DoesNotContain(covert.View().Lines, line => line.StartsWith("- ===", StringComparison.Ordinal));
        Assert.Contains("- DESTROY THE GENERATOR UNDER THE RIG", covert.View().Lines);
    }

    [Fact]
    public void FromTheDesk_OnePressOfStart_OrFourOfConfirm_IsInTheMission()
    {
        ScreenFlow byStart = AtTheCases();
        Assert.Equal(FlowAction.StartMission, byStart.Press(FlowKey.Start).Action);

        ScreenFlow byConfirm = AtTheCases();
        Press(byConfirm, FlowKey.Confirm, FlowKey.Confirm, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Dossier, byConfirm.Screen);
        Assert.Equal(FlowAction.StartMission, byConfirm.Press(FlowKey.Confirm).Action);

        // And Start from any spread.
        ScreenFlow fromThePage = AtTheCases();
        Press(fromThePage, FlowKey.Confirm, FlowKey.Confirm);
        Assert.Equal(FlowAction.StartMission, fromThePage.Press(FlowKey.Start).Action);
    }

    [Fact]
    public void FinishingAMission_ClosesTheCaseAtOnce_ShowsTheReport_AndTheDeskHasTheStampAndTheTime()
    {
        ScreenFlow flow = AtTheCases(clearance: 1);
        IntoTheMission(flow);

        flow.Completed(125f, ["TIME            2:05", "KILLS           0"]);

        // Saved before any key: closing the game on the report loses nothing.
        Assert.Equal(1, Cabinet.Load(0, out _)!.BestOf(Cases.RigId));
        Assert.Equal(FlowScreen.Report, flow.Screen);
        Assert.True(flow.HasThePicture);
        Assert.Equal(["TIME            2:05", "KILLS           0"], flow.View().Lines);

        flow.Press(FlowKey.Other);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        FlowView desk = flow.View();
        Assert.Equal("-- PLATFORM              CLOSED 2:05", desk.Lines[desk.Selected]);
        Assert.Equal("CLOSED.", desk.Note);

        // Closed at Secret Agent counts at Agent, with no time of its own there, and not at Covert Agent.
        Press(flow, FlowKey.Back, FlowKey.Left, FlowKey.Confirm);
        desk = DeskShowingPlatform(flow);
        Assert.EndsWith("CLOSED", desk.Lines.Single(line => line.StartsWith("-- PLATFORM", StringComparison.Ordinal)), StringComparison.Ordinal);
        Press(flow, FlowKey.Back, FlowKey.Right, FlowKey.Right, FlowKey.Confirm);
        Assert.EndsWith("OPEN", DeskShowingPlatform(flow).Lines.Single(line => line.StartsWith("-- PLATFORM", StringComparison.Ordinal)), StringComparison.Ordinal);

        // The card in the drawer has the field time.
        Press(flow, FlowKey.Back, FlowKey.Back);
        // One of sixteen: the last case, which the file had closed so that the platform could be played at all.
        Assert.Equal("FILE 1   SPARROW  1/16  2:05  SECRET AGENT", flow.View().Lines[0]);
    }

    /// <summary>The desk scrolls round the pick now there are more folders than rows: move down until Platform's tab is shown.</summary>
    private static FlowView DeskShowingPlatform(ScreenFlow flow)
    {
        for (int press = 0; press < 20 && !flow.View().Lines.Any(line => line.StartsWith("-- PLATFORM", StringComparison.Ordinal)); press++)
        {
            flow.Press(FlowKey.Down);
        }

        return flow.View();
    }

    [Fact]
    public void Dying_GivesTheCasualtyFormWithReOpenPicked_AndASecondPressIsBackInTheMission()
    {
        ScreenFlow flow = AtTheCases();
        IntoTheMission(flow);

        flow.Died("GUNFIRE", 48f, 1, 4);
        Assert.Equal(FlowScreen.Casualty, flow.Screen);
        Assert.False(flow.HasThePicture);

        // The first half second listens to nothing: the key held when the shot landed doesn't count.
        flow.Advance(0.3f);
        Assert.Equal(FlowAction.None, flow.Press(FlowKey.Confirm).Action);
        Assert.False(flow.FormIsUp);

        // After it, one press brings the form up and the next re-opens the case: under two seconds in all.
        flow.Advance(0.25f);
        Assert.Equal(FlowAction.None, flow.Press(FlowKey.Other).Action);
        Assert.True(flow.FormIsUp);
        FlowView form = flow.View();
        Assert.Equal("RE-OPEN THE CASE", form.Lines[form.Selected]);
        Assert.Contains("CAUSE           GUNFIRE", form.Lines);
        Assert.Contains("OBJECTIVES DONE 1 OF 4", form.Lines);
        Assert.Equal("LOST IN THE FIELD", form.Note);

        FlowRequest again = flow.Press(FlowKey.Confirm);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.Rig, "secret"), again);
        Assert.Equal(FlowScreen.Mission, flow.Screen);
        Assert.True(ScreenFlow.DeathLockSeconds + 0.1f < 2f);
    }

    [Fact]
    public void AMissionLostWithThePlayerAlive_GetsTheSameForm_SayingSo_AndADeathAfterItIsADeathAgain()
    {
        ScreenFlow flow = AtTheCases();
        IntoTheMission(flow);
        flow.Failed("THE MISSILE HAS GONE", 300f, 2, 5);
        flow.Advance(2f);
        FlowView form = flow.View();
        Assert.Equal(("FAILURE REPORT", "MISSION FAILED"), (form.Title, form.Note));
        Assert.Contains("CAUSE           THE MISSILE HAS GONE", form.Lines);
        Assert.Equal(FlowAction.StartMission, flow.Press(FlowKey.Confirm).Action);

        flow.Died("GUNFIRE", 5f, 0, 5);
        Assert.Equal("CASUALTY FORM", flow.View().Title);
    }

    [Fact]
    public void LeftAlone_TheCasualtyFormComesUpByItself_AndItsOtherTwoLinesGoToTheDeskAndTheTitle()
    {
        ScreenFlow flow = AtTheCases();
        IntoTheMission(flow);
        flow.Died("BLAST", 10f, 0, 4);
        flow.Advance(ScreenFlow.DeathFormSeconds + 0.01f);
        Assert.True(flow.FormIsUp);

        Press(flow, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.Rig, CaseUnderThePick(flow));

        IntoTheMission(flow);
        flow.Died("FALL", 5f, 0, 4);
        flow.Advance(2f);
        Press(flow, FlowKey.Up, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Title, flow.Screen);

        // Dying costs nothing but the time: the case is still open, and the time is on the card.
        Assert.Equal(CaseLadder.Never, Cabinet.Load(0, out _)!.BestOf(Cases.RigId));
        Assert.Equal(15f, Cabinet.Load(0, out _)!.FieldSeconds);
    }

    [Fact]
    public void Abandoning_GoesBackToTheSameFolder_StampedWithdrawn_AtNoCost()
    {
        ScreenFlow flow = AtTheCases();
        IntoTheMission(flow);

        flow.Abandon(30f);

        Assert.Equal(FlowScreen.Cases, flow.Screen);
        FlowView desk = flow.View();
        Assert.Equal("-- PLATFORM              WITHDRAWN", desk.Lines[desk.Selected]);
        Assert.StartsWith("WITHDRAWN.", desk.Note, StringComparison.Ordinal);
        Assert.Equal(CaseLadder.Never, flow.File.BestOf(Cases.RigId));

        // It can be gone straight back into, and the stamp is gone once it is.
        IntoTheMission(flow);
        flow.Completed(60f, []);
        flow.Press(FlowKey.Confirm);
        Assert.DoesNotContain(flow.View().Lines, line => line.Contains("WITHDRAWN", StringComparison.Ordinal));
    }

    [Fact]
    public void BackGoesBackOneStep_OnEveryScreen_AllTheWayToTheTitle()
    {
        ScreenFlow flow = AtTheCases();
        Press(flow, FlowKey.Confirm, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Dossier, flow.Screen);

        (FlowScreen Before, FlowScreen After)[] steps =
        [
            (FlowScreen.Dossier, FlowScreen.Cases), (FlowScreen.Cases, FlowScreen.Clearance), (FlowScreen.Clearance, FlowScreen.Files),
            (FlowScreen.Files, FlowScreen.Title), (FlowScreen.Title, FlowScreen.Title),
        ];
        foreach ((FlowScreen before, FlowScreen after) in steps)
        {
            Assert.Equal(before, flow.Screen);
            Assert.Equal(FlowAction.None, flow.Press(FlowKey.Back).Action);
            Assert.Equal(after, flow.Screen);
        }
    }

    [Fact]
    public void ShreddingAFile_AsksFirstWithNoPicked_AndABlankCardCantBeShredded()
    {
        ScreenFlow flow = AtTheCases();
        Press(flow, FlowKey.Back, FlowKey.Back);
        Assert.Equal(FlowScreen.Files, flow.Screen);

        Press(flow, FlowKey.Down, FlowKey.Down, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Shred, flow.Screen);
        Press(flow, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal("THAT CARD IS BLANK.", flow.View().Note);

        Press(flow, FlowKey.Up, FlowKey.Confirm);
        FlowView confirm = flow.View();
        Assert.Equal("SHRED FILE 1?", confirm.Title);
        Assert.Equal("NO, KEEP IT", confirm.Lines[confirm.Selected]);

        // "No" goes back to choosing; nothing is gone.
        flow.Press(FlowKey.Confirm);
        Assert.Equal("SHRED WHICH FILE?", flow.View().Title);
        Assert.True(Cabinet.Exists(0));

        Press(flow, FlowKey.Confirm, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Files, flow.Screen);
        Assert.False(Cabinet.Exists(0));
        Assert.Equal("FILE 1 SHREDDED.", flow.View().Note);
        Assert.Equal("FILE 1   NEW FILE", flow.View().Lines[0]);
        Assert.Equal(-1, flow.Slot);
    }

    [Fact]
    public void ADamagedFile_FallsBackToTheCopyBefore_AndSaysSo_AndOneBeyondSavingSaysThatAndNeverThrows()
    {
        FileCabinet cabinet = Cabinet;
        PersonnelFile first = new PersonnelFile().WithClosed(Cases.RigId, 0, 90f);
        Assert.True(cabinet.Save(0, first, out _));
        Assert.True(cabinet.Save(0, first.WithClosed(Cases.RigId, 2, 80f), out _));
        Assert.True(File.Exists(cabinet.PathOf(0) + ".bak"));
        Assert.False(File.Exists(cabinet.PathOf(0) + ".tmp"));

        File.WriteAllText(cabinet.PathOf(0), "{ not a save");
        PersonnelFile? read = cabinet.Load(0, out string note);
        Assert.Equal(0, read!.BestOf(Cases.RigId));
        Assert.Equal("File 1 was damaged. The copy saved before it was used.", note);

        // Through the screens: the card opens, and the note is on the next screen.
        ScreenFlow flow = NewFlow();
        Press(flow, FlowKey.Other, FlowKey.Other, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Clearance, flow.Screen);
        Assert.Equal("FILE 1 WAS DAMAGED. THE COPY SAVED BEFORE IT WAS USED.", flow.View().Note);

        // Saving over a damaged file doesn't make the damage the new backup.
        Assert.Equal(0, cabinet.Load(0, out _)!.BestOf(Cases.RigId));

        // Both gone bad: the card says so, can't be opened, and can be shredded.
        File.WriteAllText(cabinet.PathOf(1), "nonsense");
        ScreenFlow other = NewFlow();
        Press(other, FlowKey.Other, FlowKey.Other);
        Assert.Equal("FILE 2   DAMAGED", other.View().Lines[1]);
        Press(other, FlowKey.Down, FlowKey.Confirm);
        Assert.Equal(FlowScreen.Files, other.Screen);
        Assert.Contains("CAN'T BE READ", other.View().Note, StringComparison.Ordinal);
        Assert.False(cabinet.Save(7, first, out _));
    }

    [Fact]
    public void TheLevelDesigner_IsOnTheDrawer_ListsTheLevelsThereAre_AndComesBackToTheDrawer()
    {
        Assert.True(Levels.Save("gatehouse", ExampleLevel.Build(), out _));
        ScreenFlow flow = NewFlow(custom: true);
        // Up from the first card wraps to the foot of the drawer: quit, settings, then the designer.
        Press(flow, FlowKey.Other, FlowKey.Other, FlowKey.Up, FlowKey.Up, FlowKey.Up, FlowKey.Confirm);

        Assert.Equal(FlowScreen.Designer, flow.Screen);
        Assert.Equal(["A NEW LEVEL", "GATEHOUSE", "THE RIG, TO LOOK AT"], flow.View().Lines);

        Assert.Equal(new FlowRequest(FlowAction.OpenDesigner, Level: string.Empty), flow.Press(FlowKey.Confirm));
        Press(flow, FlowKey.Down);
        Assert.Equal(new FlowRequest(FlowAction.OpenDesigner, Level: "gatehouse"), flow.Press(FlowKey.Confirm));
        Press(flow, FlowKey.Down);
        Assert.Equal(new FlowRequest(FlowAction.OpenDesigner, Level: null), flow.Press(FlowKey.Confirm));

        flow.DesignerClosed();
        Assert.Equal(FlowScreen.Files, flow.Screen);
        Assert.Equal("LEVEL DESIGNER", flow.View().Lines[flow.View().Selected]);

        // Settings is the line under it, and quit under that.
        Press(flow, FlowKey.Down, FlowKey.Down);
        Assert.Equal(FlowAction.Quit, flow.Press(FlowKey.Confirm).Action);
    }

    [Fact]
    public void ADesignerLevelWithAMission_IsACaseOnTheDesk_AlwaysOpen()
    {
        LevelDef level = LevelEdit.AddObjective(ExampleLevel.Build(), new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the yard") { Targets = ["yard"] }).Level;
        Assert.True(Levels.Save("gatehouse", level with { Mission = level.Mission! with { Title = "The Gatehouse", Briefing = ["Get out."] } }, out _));
        Assert.True(Levels.Save("plain", ExampleLevel.Build(), out _));

        // Below the platform and the old rig.
        ScreenFlow flow = AtTheCases(custom: true);
        Press(flow, FlowKey.Down, FlowKey.Down);
        FlowView desk = flow.View();
        Assert.Equal("++ THE GATEHOUSE         OPEN", desk.Lines[desk.Selected]);
        Assert.DoesNotContain(desk.Lines, line => line.Contains("EXAMPLE", StringComparison.Ordinal));

        flow.Press(FlowKey.Confirm);
        Assert.Equal(["GET OUT.", string.Empty], flow.View().Lines);
        FlowRequest request = flow.Press(FlowKey.Start);
        Assert.Equal(CaseSource.Custom, request.Case!.Source);
        Assert.Equal("gatehouse", request.Case.Level);
    }

    [Theory]
    [InlineData("credits", FlowScreen.Credits)]
    [InlineData("spy", FlowScreen.Spy)]
    [InlineData("title", FlowScreen.Title)]
    [InlineData("files", FlowScreen.Files)]
    [InlineData("clearance", FlowScreen.Clearance)]
    [InlineData("cases", FlowScreen.Cases)]
    [InlineData("dossier", FlowScreen.Dossier)]
    [InlineData("death", FlowScreen.Casualty)]
    [InlineData("failed", FlowScreen.Casualty)]
    [InlineData("report", FlowScreen.Report)]
    public void AnyScreen_CanBeJumpedToForAPicture_AndUsesOnlyLettersTheFontHas(string name, FlowScreen screen)
    {
        // The font's own letters, now that it has lower case (R14 P1).
        string known = string.Concat(SilverSight.Engine.Rendering.PixelFont.Glyphs.Keys);
        ScreenFlow flow = NewFlow();

        Assert.True(flow.JumpTo(name));

        Assert.Equal(screen, flow.Screen);
        Assert.True(flow.HasThePicture);
        FlowView view = flow.View();
        Assert.All(view.Lines.Append(view.Title).Append(view.Note).Append(view.Keys), line => Assert.All(line, letter => Assert.Contains(letter, known)));
        Assert.True(view.Lines.Count <= ScreenFlow.ListRows);

        // Whatever is picked out is a line that is there. (The casualty form once came up with nothing picked.)
        Assert.InRange(view.Selected, -1, view.Lines.Count - 1);
        if (screen == FlowScreen.Casualty)
        {
            Assert.Equal("RE-OPEN THE CASE", view.Lines[view.Selected]);
        }

        Assert.False(flow.JumpTo("basement"));
    }
}
