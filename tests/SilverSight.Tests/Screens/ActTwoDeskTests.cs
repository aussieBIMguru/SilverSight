using SilverSight.Game.Art;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Screens;

/// <summary>
/// Act Two on the desk (Gavin, 27 Dec 2026): a tab to the right of Act One's, SIEGE and fifteen sealed slots,
/// a story folder of its own that fills from missions and evidence, and nothing of any of it for a player
/// whose copy doesn't have it.
/// </summary>
public sealed class ActTwoDeskTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-acts-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>A file with Act One closed at a clearance, all of it.</summary>
    private static PersonnelFile Finished(int clearance)
    {
        PersonnelFile file = new() { LastClearance = clearance };
        foreach (CaseEntry entry in Cases.Campaign)
        {
            file = file.WithClosed(entry.Id, clearance, 100f);
        }

        return file.WithClosed(Cases.RigId, clearance, 100f);
    }

    /// <summary>The front end taken from its first screen to the desk with the first card, by key.</summary>
    private ScreenFlow AtTheDesk(PersonnelFile file, bool shows = true, int width = 364)
    {
        FileCabinet cabinet = new(_folder);
        Assert.True(cabinet.Save(0, file, out _));
        ScreenFlow flow = new(cabinet, null) { ShowsActTwo = shows, PaperWidth = width };
        flow.SkipIntro();
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Clearance, flow.Screen);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        return flow;
    }

    private static void Pick(ScreenFlow flow, CaseEntry entry)
    {
        for (int i = 0; i < flow.Desk.Count && flow.Desk[flow.Picked] != entry; i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal(entry, flow.Desk[flow.Picked]);
    }

    [Fact]
    public void ActTwo_IsSixteenFoldersABonusAndAStory_WithNamesForIds_AndAllOfItBuilt()
    {
        Assert.Equal(Enumerable.Range(1, 16), Cases.ActTwo.Select(entry => entry.Number));
        Assert.Equal([.. Cases.ActTwo, Cases.Rescue, Cases.StoryTwo, Cases.FeatsOf(2)], Cases.All(null, 2));
        string[] ids = [.. Cases.All(null, 1).Concat(Cases.All(null, 2)).Select(entry => entry.Id)];
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.All(Cases.All(null, 2), entry => Assert.Equal(2, entry.Act));
        Assert.All(Cases.All(null, 2), entry => Assert.StartsWith("act2.", entry.Id));
        Assert.All(Cases.ActTwo, entry => Assert.DoesNotContain(entry.Id["act2.".Length..], char.IsDigit));
        Assert.Equal(["act2.siege", "act2.streets", "act2.raid", "act2.chambers", "act2.subway", "act2.trial", "act2.quarry", "act2.mansion", "act2.underworks", "act2.airport", "act2.plane", "act2.retreat", "act2.escape", "act2.fortress", "act2.surface", "act2.haven"], Cases.ActTwo.Where(entry => entry.Built).Select(entry => entry.Id));
        Assert.Equal(StoryProgress.Missions, Cases.ActTwo.Count);
        Assert.Equal(Siege.Bay, Cases.BayOf(Cases.ActTwo[0]));
        Assert.Equal(Cases.ActTwo[0], Cases.WithLevel(Siege.Bay));
        Assert.Equal(Cases.ActTwo[1], Cases.WithLevel(Streets.Bay));
        Assert.Equal(Cases.ActTwo[2], Cases.WithLevel(Raid.Bay));
        Assert.Equal(Cases.ActTwo[3], Cases.WithLevel(Chambers.Bay));
        Assert.Equal(Cases.ActTwo[4], Cases.WithLevel(Subway.Bay));
        Assert.Equal(Cases.ActTwo[5], Cases.WithLevel(Trial.Bay));
        Assert.Equal(Cases.ActTwo[6], Cases.WithLevel(Quarry.Bay));
        Assert.Equal(Cases.ActTwo[7], Cases.WithLevel(Mansion.Bay));
        Assert.Equal(Cases.ActTwo[8], Cases.WithLevel(Underworks.Bay));
        Assert.Equal(Cases.ActTwo[9], Cases.WithLevel(Airport.Bay));
        Assert.Equal(Cases.ActTwo[10], Cases.WithLevel(Plane.Bay));
        Assert.Equal(Cases.ActTwo[11], Cases.WithLevel(Retreat.Bay));
        Assert.Equal(Cases.ActTwo[12], Cases.WithLevel(Escape.Bay));
        Assert.Equal(Cases.ActTwo[13], Cases.WithLevel(Fortress.Bay));
        Assert.Equal(Cases.ActTwo[14], Cases.WithLevel(Surface.Bay));
        Assert.Equal(Cases.ActTwo[15], Cases.WithLevel(Haven.Bay));
        Assert.Equal(Cases.Rescue, Cases.WithLevel(Rescue.Bay));
        Assert.True(Cases.Rescue is { Built: true, Bonus: true });
    }

    [Fact]
    public void TheTab_ComesWithCountdownClosed_AtAnyClearance_AndSiegeIsThenOpenAtEvery()
    {
        PersonnelFile nearly = new();
        foreach (CaseEntry entry in Cases.Campaign.Take(15))
        {
            nearly = nearly.WithClosed(entry.Id, 2, 100f);
        }

        ScreenFlow flow = AtTheDesk(nearly);
        Assert.Equal(1, flow.Acts);
        flow.Press(FlowKey.Right);
        Assert.Equal((1, Cases.Campaign[0]), (flow.Act, flow.Desk[0]));

        flow = AtTheDesk(Finished(0));
        Assert.Equal(2, flow.Acts);
        Assert.All(new[] { 0, 1, 2 }, clearance => Assert.Equal(CaseState.Open, Cases.StateOf(Cases.ActTwo[0], clearance, flow.File)));
        Assert.All(Cases.ActTwo.Skip(1).Append(Cases.Rescue), entry => Assert.Equal(CaseState.Sealed, Cases.StateOf(entry, 0, flow.File)));
    }

    [Fact]
    public void WithActOneDone_TheDeskOpensOnSiege_AndLeftAndRightGoBetweenTheActs_AndNoFurther()
    {
        ScreenFlow flow = AtTheDesk(Finished(1));
        Assert.Equal((2, Cases.ActTwo[0]), (flow.Act, flow.Desk[flow.Picked]));
        flow.Press(FlowKey.Right);
        Assert.Equal(2, flow.Act);
        flow.Press(FlowKey.Left);
        Assert.Equal((1, Cases.Campaign[0]), (flow.Act, flow.Desk[0]));
        flow.Press(FlowKey.Left);
        Assert.Equal(1, flow.Act);
        flow.Press(FlowKey.Right);
        Assert.Equal((2, Cases.ActTwo[0]), (flow.Act, flow.Desk[flow.Picked]));

        // With the first act still to do at a clearance, the desk opens there as it always has.
        flow = AtTheDesk(Finished(0) with { LastClearance = 2 });
        Assert.Equal((1, Cases.Campaign[0]), (flow.Act, flow.Desk[flow.Picked]));
    }

    [Fact]
    public void ACopyWithoutIt_SaysNothingOfAnActTwo()
    {
        ScreenFlow flow = AtTheDesk(Finished(1).WithClosed("act2.siege", 1, 300f), shows: false);
        Assert.Equal(1, flow.Acts);
        flow.Press(FlowKey.Right);
        Assert.Equal(1, flow.Act);
        Assert.DoesNotContain(flow.Desk, entry => entry.Act != 1);
        flow.Press(FlowKey.Back);
        Assert.Contains(flow.View().Lines, line => line.Contains("16/16", StringComparison.Ordinal));

        // Its story has no way on to another folder either.
        flow.Press(FlowKey.Confirm);
        Pick(flow, Cases.Story);
        flow.Press(FlowKey.Confirm);
        for (int i = 0; i < 40; i++)
        {
            flow.Press(FlowKey.Right);
        }

        Assert.Equal((1, flow.Story.Spreads.Count - 1), (flow.Act, flow.Spread));
    }

    [Fact]
    public void ASealedFolder_SaysHowItIsOpened_ABonusOneToo()
    {
        ScreenFlow flow = AtTheDesk(Finished(1));
        flow.Press(FlowKey.Down);
        Assert.Equal(default, flow.Press(FlowKey.Confirm));
        Assert.Equal("SEALED. CLOSE CASE 01 AT THIS CLEARANCE FIRST.", flow.Note);
        Pick(flow, Cases.Rescue);
        Assert.Equal(default, flow.Press(FlowKey.Confirm));
        Assert.Equal(Cases.BonusSealedNote, flow.Note);

        // And PLATFORM, which used to ask for case -1.
        flow = AtTheDesk(new PersonnelFile());
        Pick(flow, Cases.Rig);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(Cases.BonusSealedNote, flow.Note);
    }

    [Fact]
    public void SiegeIsPlayedFromTheDesk_AndClosingItFillsTheJournal_AndOpensStreets_AndAfterThatIsAPlaceholderThatCannotBeStarted()
    {
        ScreenFlow flow = AtTheDesk(Finished(1));
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[0], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(500f, ["TIME            8:20"]);
        Assert.True(flow.StoryProgress.Closed(1));
        Assert.Contains(1, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page is { Mission: 1, Kind: StoryPageKind.Clues } && page.Lines.Any(line => line.Ink == StoryInk.Marsh));

        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Cases, 2), (flow.Screen, flow.Act));
        Pick(flow, Cases.ActTwo[1]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[1], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(400f, ["TIME            6:40"], found: [Streets.Logbook]);
        Assert.Contains(2, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 2 && page.Lines.Any(line => line.Text.Contains("logbook", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);
        Pick(flow, Cases.ActTwo[2]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[2], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(700f, ["TIME            11:40"], found: [Raid.Seating]);
        Assert.Contains(3, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 3 && page.Lines.Any(line => line.Text.Contains("ringed", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[3]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[3], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(800f, ["TIME            13:20"], found: [Chambers.SignOut]);
        Assert.Contains(4, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 4 && page.Lines.Any(line => line.Text.Contains("sign-out sheet", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[4]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[4], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(600f, ["TIME            10:00"], found: [Subway.BenchDrawing]);
        Assert.Contains(5, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 5 && page.Lines.Any(line => line.Text.Contains("workbench", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[5]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[5], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(300f, ["TIME            5:00"], found: [Trial.Ledger]);
        Assert.Contains(6, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 6 && page.Lines.Any(line => line.Text.Contains("visitors' book", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[6]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[6], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(500f, ["TIME            8:20"], found: [Quarry.Deed]);
        Assert.Contains(7, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 7 && page.Lines.Any(line => line.Text.Contains("deed of sale", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[7]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[7], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(800f, ["TIME            13:20"], found: [Mansion.PlaceCard]);
        Assert.Contains(8, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 8 && page.Lines.Any(line => line.Text.Contains("lowest chair", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        // Until UNDERWORKS is closed Sparrow's page says missing; after it, it says something else.
        StoryPage Sparrow() => StoryBook.Pages(flow.StoryProgress, 2).Single(page => page.Id == "act2.sparrow");
        Assert.Equal("MISSING", Sparrow().Stamp);
        Pick(flow, Cases.ActTwo[8]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[8], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(1000f, ["TIME            16:40"], found: [Underworks.BedList]);
        Assert.Contains(9, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 9 && page.Lines.Any(line => line.Text.Contains("four hundred names", StringComparison.Ordinal)));
        Assert.Equal("DEFECTED", Sparrow().Stamp);
        flow.Press(FlowKey.Confirm);

        Pick(flow, Cases.ActTwo[9]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[9], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(700f, ["TIME            11:40"], found: [Airport.Tickets]);
        Assert.Contains(10, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 10 && page.Lines.Any(line => line.Text.Contains("Forty tickets", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        // PLANE ends with Eaglet taken: the page about them says so.
        string Eaglet() => string.Join(" ", StoryBook.Pages(flow.StoryProgress, 2).Single(page => page.Id == "eaglet").Lines.Select(line => line.Text));
        Assert.Contains("Status: active", Eaglet(), StringComparison.Ordinal);
        Pick(flow, Cases.ActTwo[10]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[10], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(700f, ["TIME            11:40"], found: [Plane.PassengerList]);
        Assert.Contains(11, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 11 && page.Lines.Any(line => line.Text.Contains("passenger list", StringComparison.Ordinal)));
        Assert.Contains("Status: missing in action", Eaglet(), StringComparison.Ordinal);
        flow.Press(FlowKey.Confirm);

        // RETREAT's folder is an old one, and there is a page gone from it: nothing in it says what Hask said in Sparrow's ear.
        Pick(flow, Cases.ActTwo[11]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[11], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Retreat.HouseLog]);
        Assert.Contains(12, flow.StoryProgress.Placed);
        string old = string.Join(" ", StoryBook.Pages(flow.StoryProgress, 2).Where(page => page.Mission == 12).SelectMany(page => page.Lines).Select(line => line.Text));
        Assert.Contains("green ink", old, StringComparison.Ordinal);
        Assert.DoesNotContain("Shadow", old, StringComparison.OrdinalIgnoreCase);
        flow.Press(FlowKey.Confirm);

        // ESCAPE brings Eaglet home. It says nothing of who opened the doors: Sparrow asked for that to be kept, and the file keeps it.
        Pick(flow, Cases.ActTwo[12]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[12], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(700f, ["TIME            11:40"], found: [Escape.Register]);
        Assert.Contains(13, flow.StoryProgress.Placed);
        string castle = string.Join(" ", StoryBook.Pages(flow.StoryProgress, 2).Where(page => page.Mission == 13).SelectMany(page => page.Lines).Select(line => line.Text));
        Assert.Contains("under Departures", castle, StringComparison.Ordinal);
        Assert.DoesNotContain("Sparrow", castle, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Status: active. Escaped", Eaglet(), StringComparison.Ordinal);
        Assert.DoesNotContain("missing in action", Eaglet(), StringComparison.Ordinal);
        flow.Press(FlowKey.Confirm);

        // FORTRESS says what they make, and not who was listening while it was found.
        Pick(flow, Cases.ActTwo[13]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[13], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(1100f, ["TIME            18:20"], found: [Fortress.StandingOrder]);
        Assert.Contains(14, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 14 && page.Lines.Any(line => line.Text.Contains("leave the shields down", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        // SURFACE says who is to sleep in the haven, and how many of them have been crossed out.
        Pick(flow, Cases.ActTwo[14]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[14], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Surface.Berths]);
        Assert.Contains(15, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 15 && page.Lines.Any(line => line.Text.Contains("two are crossed out", StringComparison.Ordinal)));
        flow.Press(FlowKey.Confirm);

        // HAVEN brings Sparrow home, and gives the voice its name.
        Assert.Equal("DEFECTED", Sparrow().Stamp);
        Pick(flow, Cases.ActTwo[15]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActTwo[15], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Haven.PillowCard]);
        Assert.Contains(16, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 16 && page.Lines.Any(line => line.Text.Contains("WELCOME HOME", StringComparison.Ordinal)));
        Assert.NotEqual("DEFECTED", Sparrow().Stamp);
        Assert.NotEqual("MISSING", Sparrow().Stamp);
        flow.Press(FlowKey.Confirm);

        // Act Two's ending and its credits come before the desk (R59): a key a scene, and two for the credits.
        for (int i = 0; i <= Ending.ScenesOf(2).Count; i++)
        {
            Assert.Equal(i < Ending.ScenesOf(2).Count ? FlowScreen.Ending : FlowScreen.EndCredits, flow.Screen);
            flow.Advance(1.1f);
            flow.Press(FlowKey.Confirm);
        }

        flow.Advance(0.5f);
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Cases, 2, Cases.ActTwo[15].Id), (flow.Screen, flow.Act, flow.JustClosed));

        // The bonus is open now, and closing it writes nothing in the file: Sparrow asked for it to be kept, and it is.
        string[] before = [.. StoryBook.Pages(flow.StoryProgress, 2).SelectMany(page => page.Lines).Select(line => line.Text)];
        Pick(flow, Cases.Rescue);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.Rescue, "secret"), flow.Press(FlowKey.Start));
        flow.Completed(400f, ["TIME            6:40"]);
        Assert.Equal(before, StoryBook.Pages(flow.StoryProgress, 2).SelectMany(page => page.Lines).Select(line => line.Text));
        Assert.Equal(CaseState.Closed, Cases.StateOf(Cases.Rescue, 1, flow.File));
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);

        // Again, with the plan: it is on file, on disk, and it changes nothing of the first act's story.
        Pick(flow, Cases.ActTwo[0]);
        flow.Press(FlowKey.Start);
        flow.Completed(480f, ["TIME            8:00"], found: [Siege.Plan]);
        PersonnelFile onDisk = new FileCabinet(_folder).Load(0, out _)!;
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16], Cases.StoryProgressOf(onDisk, null, 2).Evidence);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 2), page => page.Mission == 1 && page.Lines.Any(line => line.Text.Contains("M. Ellery's hand", StringComparison.Ordinal)));
        Assert.Empty(Cases.StoryProgressOf(onDisk, null).Evidence);
    }

    [Fact]
    public void TheTwoStories_AreTurnedBetweenAtTheirEnds()
    {
        ScreenFlow flow = AtTheDesk(Finished(1));
        flow.Press(FlowKey.Left);
        Pick(flow, Cases.Story);
        flow.Press(FlowKey.Confirm);
        int spreads = flow.Story.Spreads.Count;
        for (int i = 0; i < spreads; i++)
        {
            flow.Press(FlowKey.Right);
        }

        Assert.Equal((2, 0), (flow.Act, flow.Spread));
        Assert.Contains("WHERE THINGS STAND", flow.View().Lines);
        flow.Press(FlowKey.Left);
        Assert.Equal((1, spreads - 1), (flow.Act, flow.Spread));
        flow.Press(FlowKey.Right);
        flow.Press(FlowKey.Back);
        Assert.Equal((FlowScreen.Cases, Cases.StoryTwo), (flow.Screen, flow.Desk[flow.Picked]));
    }

    [Fact]
    public void TheJournal_OpensKnowingThreeThings_AndTheRestIsLocked_AndNoPageGivesAwayWhatIsNotDone()
    {
        string all = Words(StoryProgress.Through(0, false));
        Assert.Contains("three years since Varrick", all, StringComparison.Ordinal);
        Assert.Contains("MERIDIAN", all, StringComparison.Ordinal);
        Assert.Contains("SPARROW is missing", all, StringComparison.Ordinal);
        Assert.Contains("EAGLET", all, StringComparison.Ordinal);
        Assert.DoesNotContain("SIEGE", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Ellery", all, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(17, StoryBook.Pages(StoryProgress.Through(0, false), 2).Count(page => page.Locked));

        // On Agent the files were never wiped, so nothing says they were.
        Assert.DoesNotContain("File wiped", Words(StoryProgress.Through(1, true, clearance: 0)), StringComparison.Ordinal);
        Assert.Contains("File wiped", Words(StoryProgress.Through(1, true)), StringComparison.Ordinal);
    }

    [Fact]
    public void TheJournal_KeepsTheStorysTwoRules()
    {
        // ACT2_STORY: the agent has no other name before the epilogue, and Hask is never false about Sparrow.
        foreach (string text in StoryBook.SheetsOf(2).SelectMany(sheet => sheet.Texts.Concat(sheet.Headings).Concat(sheet.Stamps)).Select(text => text.Text))
        {
            Assert.DoesNotMatch("(?i)\\beagle\\b", text);
            Assert.DoesNotMatch("(?i)don't know where", text);
        }

        // Nor is there a name for the voice until he has given it himself, at the bottom of HAVEN (D-509).
        Assert.DoesNotContain("Stroud", Words(StoryProgress.Through(15, true)), StringComparison.Ordinal);
        Assert.Contains("Stroud", Words(StoryProgress.Through(16, true)), StringComparison.Ordinal);

        // And no sheet of either folder is in the other.
        Assert.Empty(StoryBook.SheetsOf(1).Select(sheet => sheet.Id).Intersect(StoryBook.SheetsOf(2).Select(sheet => sheet.Id)));
    }

    [Theory]
    [InlineData(426)]
    [InlineData(320)]
    public void EveryWordOfTheJournal_LiesOnItsPage(int width)
    {
        foreach (int missions in (int[])[0, 1, 2, 3, 16])
        {
            foreach (bool evidence in (bool[])[false, true])
            {
                int page = DossierLayout.PageWidthFor(width);
                foreach (StorySide side in new StoryLayout(StoryBook.Pages(StoryProgress.Through(missions, evidence), 2), page).Spreads.SelectMany(spread => (StorySide[])[spread.Left, spread.Right]))
                {
                    Assert.All(side.Lines, line => Assert.True(
                        line.X + line.Text.Length * SilverSight.Engine.Rendering.PixelFont.Advance <= page - DossierLayout.TextLeft + SilverSight.Engine.Rendering.PixelFont.Advance
                        && line.Y + SilverSight.Engine.Rendering.PixelFont.GlyphHeight <= DossierLayout.LeftFoot, $"'{line.Text}' runs off '{side.Heading}'"));

                    // Nor under the photograph: Eaglet's "Status: active." went on beneath his (R61).
                    Assert.All(side.Lines.Where(_ => side.Portrait is not null), line => Assert.False(
                        side.PortraitAt.Intersects(new Microsoft.Xna.Framework.Rectangle(line.X, line.Y, line.Text.Length * SilverSight.Engine.Rendering.PixelFont.Advance, SilverSight.Engine.Rendering.PixelFont.GlyphHeight)), $"'{line.Text}' runs under the photograph on '{side.Heading}'"));
                }
            }
        }
    }

    [Theory]
    [InlineData(426)]
    [InlineData(320)]
    public void SiegesFolder_IsABurntSheet_WhoseWordsStopAboveTheBurn_SignedOutToEaglet_WithAPhotograph(int width)
    {
        MissionDef mission = Cases.MissionOf(Cases.ActTwo[0], null)!;
        Assert.True(mission.Burnt && mission.NoOrder);
        DossierLayout layout = new(mission, 1, DossierLayout.PageWidthFor(width), DossierLayout.Issued(mission));
        DossierSide sheet = layout.Spreads[0].Left;
        Assert.True(sheet.Burnt);
        Assert.All(sheet.Lines, line => Assert.True(line.Y + SilverSight.Engine.Rendering.PixelFont.GlyphHeight <= DossierLayout.BurntFoot));

        // The last sentence breaks off at the burn: it doesn't carry on, whole, under the photograph.
        Assert.EndsWith("before", sheet.Lines[^1].Text, StringComparison.Ordinal);
        Assert.Empty(layout.Spreads[0].Right.Lines);
        Assert.Contains(layout.Spreads[1].Left.Lines, line => line.Text == "Signed out to: EAGLET");
        Assert.True(mission.Briefing.Sum(paragraph => paragraph.Length) <= 420);

        string photo = Path.Combine(RepoPaths.Root, "assets", TextureFiles.PhotosFolder, Siege.Bay + ".png");
        byte[] bytes = File.ReadAllBytes(photo);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], bytes[..8]);
        Assert.Equal((426, 240), (System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)), System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4))));
    }

    [Fact]
    public void StreetsFolder_HasItsOrdersItsNotesAndItsPhotograph_AndDoesNotSayWhyTheRadioGoesQuiet()
    {
        MissionDef mission = Cases.MissionOf(Cases.ActTwo[1], null)!;
        Assert.Equal(("EAGLET", false), (mission.Agent, mission.Burnt));
        Assert.InRange(mission.Briefing.Sum(paragraph => paragraph.Length), 100, 420);
        Assert.Equal(["quill", "marsh"], mission.Notes.Select(note => note.From));
        Assert.All(mission.Notes, note => Assert.True(note.Text.Length <= 360));
        string all = string.Join(" ", [.. mission.Briefing, .. mission.Notes.Select(note => note.Text), .. mission.Cues.Select(cue => cue.Line)]);
        Assert.DoesNotContain("listening", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("our channel", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch("(?i)\\beagle\\b", all);
        Assert.True(File.Exists(Path.Combine(RepoPaths.Root, "assets", TextureFiles.PhotosFolder, Streets.Bay + ".png")));
    }

    [Fact]
    public void RaidsFolder_HasItsOrdersItsNotesAndItsPhotograph_AndNamesNeitherQuillNorWhatIsInTheVault()
    {
        MissionDef mission = Cases.MissionOf(Cases.ActTwo[2], null)!;
        Assert.Equal(("EAGLET", false, "E. Hask"), (mission.Agent, mission.Burnt, mission.SignedBy));
        Assert.InRange(mission.Briefing.Sum(paragraph => paragraph.Length), 100, 420);
        Assert.Equal(["quill", "marsh"], mission.Notes.Select(note => note.From));
        Assert.All(mission.Notes, note => Assert.True(note.Text.Length <= 360));

        // Quill is in hiding, so no order says who is on the radio; and what the plans are for, and when, is the turn.
        string orders = string.Join(" ", mission.Briefing), all = string.Join(" ", [orders, .. mission.Notes.Select(note => note.Text)]);
        Assert.DoesNotContain("Quill", orders, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("World Council", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tonight", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch("(?i)\\beagle\\b", all);
        Assert.True(File.Exists(Path.Combine(RepoPaths.Root, "assets", TextureFiles.PhotosFolder, Raid.Bay + ".png")));
    }

    [Fact]
    public void ActOnesPaperwork_IsStillSparrows()
    {
        foreach (CaseEntry entry in Cases.Campaign)
        {
            MissionDef mission = Cases.MissionOf(entry, null)!;
            Assert.Equal(("SPARROW", false), (mission.Agent, mission.Burnt));
            Assert.Equal(MissionDef.Ellery, mission.SignedBy);
        }

        // And nothing Eaglet is given with an order on it is signed by somebody three years gone.
        Assert.All(
            Cases.ActTwo.Where(entry => entry.Built).Select(entry => Cases.MissionOf(entry, null)!).Where(mission => !mission.NoOrder),
            mission => Assert.Equal("E. Hask", mission.SignedBy));
    }

    private static string Words(StoryProgress progress) =>
        string.Join("\n", StoryBook.Pages(progress, 2).SelectMany(page => page.Lines.Select(line => line.Text).Prepend(page.Heading)));
}
