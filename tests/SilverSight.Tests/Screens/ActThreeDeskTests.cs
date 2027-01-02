using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Screens;

/// <summary>
/// Act Three on the desk (R65; Gavin, 1 Jan 2027): a third tab once HAVEN is closed, orders that are notes between
/// the two agents, a story folder that knows only the start, a wanted page to each contract killer, and nothing of
/// any of it in a copy that isn't to show it.
/// </summary>
public sealed class ActThreeDeskTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-act3-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>A file with the first two acts closed, all but the last few of the second's.</summary>
    private static PersonnelFile Finished(int clearance = 1, int short1 = 0)
    {
        PersonnelFile file = new() { LastClearance = clearance };
        foreach (CaseEntry entry in Cases.Campaign.Append(Cases.Rig).Concat(Cases.ActTwo.SkipLast(short1)).Append(Cases.Rescue))
        {
            file = file.WithClosed(entry.Id, clearance, 100f);
        }

        return file;
    }

    private ScreenFlow AtTheDesk(PersonnelFile file, bool shows = true)
    {
        FileCabinet cabinet = new(_folder);
        Assert.True(cabinet.Save(0, file, out _));
        ScreenFlow flow = new(cabinet, null) { ShowsActTwo = true, ShowsActThree = shows, PaperWidth = 364 };
        flow.SkipIntro();
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Confirm);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        return flow;
    }

    private static string Words(StoryProgress progress) =>
        string.Join("\n", StoryBook.Pages(progress, 3).SelectMany(page => page.Lines.Select(line => line.Text).Prepend(page.Heading)));

    [Fact]
    public void ActThree_IsSixteenFoldersInThreeParts_ABonusAndAStory_WithNamesForIds()
    {
        Assert.Equal(Enumerable.Range(1, StoryProgress.Missions), Cases.ActThree.Select(entry => entry.Number));
        List<CaseEntry> desk = Cases.All(null, 3);
        Assert.Equal([.. Cases.ActThree, Cases.Errand, Cases.StoryThree, Cases.FeatsOf(3)], desk);
        Assert.All(desk, entry => Assert.True(entry.Act == 3 && entry.Id.StartsWith("act3.", StringComparison.Ordinal) && !entry.Id[5..].Any(char.IsDigit)));
        string[] ids = [.. Enumerable.Range(1, 3).SelectMany(act => Cases.All(null, act)).Select(entry => entry.Id)];
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.Equal([3, 8, 5], Cases.ActThree.GroupBy(entry => Cases.PartOf(entry)!.Value.Number).Select(part => part.Count()));
        Assert.True(Cases.Errand.Bonus);

        // One goes in and the other gives the favours; Sparrow has the first two and the last (D-682, D-620).
        Assert.All(Cases.ActThree, entry => Assert.Equal(["EAGLE", "SPARROW"], new[] { entry.Agent, entry.Partner }.Order()));
        Assert.Equal(["SPARROW", "SPARROW", "EAGLE"], Cases.ActThree.Take(3).Select(entry => entry.Agent));
        Assert.Equal("SPARROW", Cases.ActThree[^1].Agent);
    }

    [Fact]
    public void TheTab_ComesWithHavenClosed_AndKeysGoToItAndBack()
    {
        ScreenFlow flow = AtTheDesk(Finished(short1: 1));
        Assert.Equal(2, flow.Acts);

        flow = AtTheDesk(Finished());
        Assert.Equal((3, 3, Cases.ActThree[0]), (flow.Acts, flow.Act, flow.Desk[flow.Picked]));
        flow.Press(FlowKey.Right);
        Assert.Equal(3, flow.Act);
        flow.Press(FlowKey.Left);
        Assert.Equal(2, flow.Act);
        flow.Press(FlowKey.Right);
        Assert.Equal(3, flow.Act);
        Assert.All(new[] { 0, 1, 2 }, clearance => Assert.Equal(CaseState.Open, Cases.StateOf(Cases.ActThree[0], clearance, flow.File)));
        Assert.All(Cases.ActThree.Skip(1).Append(Cases.Errand), entry => Assert.Equal(CaseState.Sealed, flow.StateOf(entry)));
    }

    [Fact]
    public void ACopyWithoutIt_SaysNothingOfAnActThree()
    {
        ScreenFlow flow = AtTheDesk(Finished().WithClosed("act3.carrier", 1, 300f), shows: false);
        Assert.Equal(2, flow.Acts);
        for (int i = 0; i < 3; i++)
        {
            flow.Press(FlowKey.Right);
        }

        Assert.Equal(2, flow.Act);
        Assert.DoesNotContain(flow.Desk, entry => entry.Act == 3);
#if !DEBUG
        Assert.False(Cases.ActThreeReady, "A released copy would show an act that isn't finished.");
#endif
    }

    [Fact]
    public void CarrierCanBePlayed_AndItsEvidenceGoesOnFile_AndTheNextCaseIsNotBuilt()
    {
        ScreenFlow flow = AtTheDesk(Finished());
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Dossier, "Carrier"), (flow.Screen, flow.Mission!.Title));

        flow = AtTheDesk(Finished());
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActThree[0], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Carrier.Receipt]);
        Assert.Contains(1, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 3), page => page.Mission == 1 && page.Lines.Any(line => line.Text.Contains("parking", StringComparison.Ordinal)));
        Assert.Equal(Cases.ActThree[0], Cases.WithLevel(Carrier.Bay));

        // With CARRIER closed there is FACTORY, whose evidence counts as the second; and after that one with no folder to read yet.
        flow = AtTheDesk(Finished().WithClosed("act3.carrier", 1, 300f));
        Assert.Equal(Cases.ActThree[1], flow.Desk[flow.Picked]);
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActThree[1], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Factory.Rota]);
        Assert.Contains(2, flow.StoryProgress.Placed);
        Assert.Contains(StoryBook.Pages(flow.StoryProgress, 3), page => page.Mission == 2 && page.Lines.Any(line => line.Text.Contains("rota", StringComparison.Ordinal)));
        flow = AtTheDesk(Finished().WithClosed("act3.carrier", 1, 300f));
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Dossier, "Factory"), (flow.Screen, flow.Mission!.Title));

        // And COMMAND after that, the same hour from the other side, which has the third.
        flow = AtTheDesk(Finished().WithClosed("act3.carrier", 1, 300f).WithClosed("act3.factory", 1, 300f));
        Assert.Equal(new FlowRequest(FlowAction.StartMission, Cases.ActThree[2], "secret"), flow.Press(FlowKey.Start));
        flow.Completed(900f, ["TIME            15:00"], found: [Command.ClassPhoto]);
        Assert.Contains(3, flow.StoryProgress.Placed);
        flow = AtTheDesk(Finished().WithClosed("act3.carrier", 1, 300f).WithClosed("act3.factory", 1, 300f).WithClosed("act3.command", 1, 300f));
        Assert.Equal(Cases.ActThree[3], flow.Desk[flow.Picked]);
        flow.Press(FlowKey.Confirm);
        Assert.Equal((FlowScreen.Cases, ScreenFlow.NotBuiltNote), (flow.Screen, flow.Note));
    }

    [Theory]
    [InlineData(Carrier.Bay, 426)]
    [InlineData(Carrier.Bay, 364)]
    [InlineData(Carrier.Bay, 320)]
    [InlineData(Factory.Bay, 426)]
    [InlineData(Factory.Bay, 364)]
    [InlineData(Factory.Bay, 320)]
    [InlineData(Command.Bay, 426)]
    [InlineData(Command.Bay, 364)]
    [InlineData(Command.Bay, 320)]
    public void TheOrders_AreANoteFromTheOneStayingOut_AnsweredByTheOther_AndAllOfItLiesOnItsPages(string level, int width)
    {
        MissionDef mission = (level == Carrier.Bay ? Carrier.Build() : level == Factory.Bay ? Factory.Build() : Command.Build()).Mission!;
        bool eagles = level == Command.Bay;
        int page = DossierLayout.PageWidthFor(width);
        DossierLayout layout = new(mission, 1, page, DossierLayout.Issued(mission));
        DossierSide note = layout.Spreads[0].Left;
        Assert.Equal(eagles ? "TO EAGLE, FROM SPARROW" : "TO SPARROW, FROM EAGLE", note.Heading);
        Assert.True(note.Ruled);
        Assert.All(note.Lines, line => Assert.Equal(eagles ? DossierInk.Sparrow : DossierInk.Eagle, line.Ink));
        DossierSide[] sides = [.. layout.Spreads.SelectMany(spread => (DossierSide[])[spread.Left, spread.Right])];
        DossierLine[] orders = [.. sides.Where(side => side.Kind == DossierSideKind.Orders).SelectMany(side => side.Lines)];
        Assert.Contains(orders, line => line.Ink == (eagles ? DossierInk.Eagle : DossierInk.Sparrow));
        Assert.True(eagles || orders.Any(line => line.Ink == DossierInk.Pencil));
        Assert.DoesNotContain(orders, line => line.Text == DossierLayout.SituationHeading);
        Assert.Contains(sides, side => side.SignatureY >= 0);
        Assert.Contains(sides.SelectMany(side => side.Slips), slip => slip.Quill);
        foreach (DossierSide side in sides)
        {
            Assert.True(side.Heading.Length * PixelFont.Advance <= page - 2 * DossierLayout.TextLeft + PixelFont.Advance, side.Heading);
            Assert.All(side.Lines, line => Assert.True(
                line.X + line.Text.Length * PixelFont.Advance <= page - DossierLayout.TextLeft + PixelFont.Advance && line.Y + PixelFont.GlyphHeight <= DossierLayout.LeftFoot, line.Text));
        }
    }

    [Fact]
    public void TheTwoOfThem_AreNeverHeOrShe_InAnythingWrittenForTheAct()
    {
        // In FACTORY there is a manager to talk about, so there only what is said of the two of them is looked at: what each says of the other.
        // Nor in COMMAND, where Sparrow speaks of a guard.
        MissionDef carrier = Carrier.Build().Mission!;
        string[] aboutThem = [.. new[] { Factory.Build().Mission!, Command.Build().Mission! }.SelectMany(mission => mission.Briefing.Concat(mission.Notes.Select(note => note.Text)).Concat(mission.Cues.Select(cue => cue.Line)))
            .Where(text => Regex.IsMatch(text, "(?i)eagle|sparrow"))];
        Assert.All(aboutThem, text => Assert.DoesNotMatch(@"(?i)\b(he|she|him|her|his|hers)\b", text));
        foreach (string text in new[] { StoryBook.SheetsOf(3).Single(sheet => sheet.Id == "act3.sparrow"), StoryBook.SheetsOf(3).Single(sheet => sheet.Id == "act3.eagle"), StoryBook.SheetsOf(3).Single(sheet => sheet.Id == "act3.wanted.kurayami") }
            .SelectMany(sheet => sheet.Texts).Select(text => text.Text).Concat(carrier.Briefing).Concat(carrier.Notes.Select(note => note.Text)).Concat(carrier.Cues.Select(cue => cue.Line)))
        {
            Assert.DoesNotMatch(@"(?i)\b(he|she|him|her|his|hers)\b", text);
        }
    }

    [Fact]
    public void TheStory_OpensKnowingOnlyTheStart()
    {
        string start = Words(StoryProgress.Through(0, false));
        Assert.Contains("A councillor", start, StringComparison.Ordinal);

        // Nothing of what the act is about, who is met in it, or who is lost.
        foreach (string later in (string[])["Helios", "Eye of Ra", "station", "mirror", "laser", "space", "grey-haired", "Yin", "Yang", "Haoran", "Blitz", "Ice Queen", "Kurayami", "contract", "killer", "We have a jet"])
        {
            Assert.DoesNotContain(later, start, StringComparison.OrdinalIgnoreCase);
        }

        Assert.All(Cases.ActThree, entry => Assert.DoesNotMatch($@"(?i)\b{entry.Title}\b", start));
        Assert.Equal(StoryProgress.Missions + 3, StoryBook.Pages(StoryProgress.Through(0, false), 3).Count(page => page.Locked));

        // Nothing anywhere in it yet says what becomes of anybody, or what is overhead: that is written with its mission.
        string all = string.Join("\n", StoryBook.SheetsOf(3).SelectMany(sheet => sheet.Texts.Concat(sheet.Headings).Concat(sheet.Stamps)).Select(text => text.Text));
        Assert.DoesNotMatch(@"(?i)\b(helios|haoran|died|dead|killed)\b", all);
        Assert.Empty(StoryBook.SheetsOf(3).Select(sheet => sheet.Id).Intersect(StoryBook.SheetsOf(1).Concat(StoryBook.SheetsOf(2)).Select(sheet => sheet.Id)));
    }

    [Theory]
    [InlineData("blitzkrieg", "BLITZKRIEG", 5)]
    [InlineData("ice_queen", "ICE QUEEN", 6)]
    [InlineData("kurayami", "KURAYAMI", 10)]
    public void AKiller_IsATabThenAnOutlineThenAFace(string id, string name, int met)
    {
        StoryPage Page(int closed) => StoryBook.Pages(StoryProgress.Through(closed, false), 3).Single(page => page.Id == "act3.wanted." + id);
        Assert.True(Page(0).Locked);
        for (int closed = 1; closed <= StoryProgress.Missions; closed++)
        {
            StoryPage page = Page(closed);
            bool known = closed >= met;
            Assert.Equal((StoryPageKind.Wanted, false, known), (page.Kind, page.Locked, page.PortraitShown));
            Assert.Equal(known, page.Heading == name);
            Assert.Equal(known, page.Lines.All(line => line.Ink != StoryInk.Redacted));
        }
    }

    [Theory]
    [InlineData(426)]
    [InlineData(320)]
    public void EveryWordOfTheStory_LiesOnItsPage_AndNotUnderAPicture(int width)
    {
        int page = DossierLayout.PageWidthFor(width);
        foreach (int missions in (int[])[0, 1, 5, 6, 10, 16])
        {
            foreach (StorySide side in new StoryLayout(StoryBook.Pages(StoryProgress.Through(missions, false), 3), page).Spreads.SelectMany(spread => (StorySide[])[spread.Left, spread.Right]))
            {
                foreach (DossierLine line in side.Lines)
                {
                    Rectangle at = new(line.X, line.Y, line.Text.Length * PixelFont.Advance, PixelFont.GlyphHeight);
                    Assert.True(at.Right <= page - DossierLayout.TextLeft + PixelFont.Advance && at.Bottom <= DossierLayout.LeftFoot, $"'{line.Text}' runs off '{side.Heading}'");
                    Assert.False(side.Portrait is not null && side.PortraitAt.Intersects(at), $"'{line.Text}' runs under the picture on '{side.Heading}'");
                }

                Assert.All(side.Slips, slip => Assert.True(slip.At.Bottom <= DossierLayout.LeftFoot, side.Heading));

                // One page each (Gavin), and Hask's pencil doesn't run over on to a page of its own.
                Assert.False(side.Kind is StoryPageKind.Wanted or StoryPageKind.Unknown && side.Heading.Contains("continued", StringComparison.Ordinal), side.Heading);
            }
        }
    }

    [Fact]
    public void TheDesk_IsPapersUntilCarrierIsClosed_AndACockpitAfter()
    {
        Assert.False(AtTheDesk(Finished()).InTheCockpit);
        ScreenFlow flow = AtTheDesk(Finished().WithClosed("act3.carrier", 0, 300f));
        Assert.True(flow.InTheCockpit);
        flow.Press(FlowKey.Left);
        Assert.False(flow.InTheCockpit);
    }

    [Fact]
    public void APicture_CanBeAskedForAtAnyStage_AndIsNotWrittenDown()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null) { PaperWidth = 364 };
        Assert.True(flow.JumpTo("act3.cases@6"));
        Assert.Equal((FlowScreen.Cases, 3, 3, true), (flow.Screen, flow.Act, flow.Acts, flow.InTheCockpit));
        Assert.Equal(Cases.ActThree[6], flow.Desk[flow.Picked]);
        Assert.Equal((CaseState.Closed, CaseState.Open, CaseState.Sealed), (flow.StateOf(Cases.ActThree[5]), flow.StateOf(Cases.ActThree[6]), flow.StateOf(Cases.ActThree[7])));
        Assert.Equal(0, flow.File.HighestClearance + 1);
        Assert.True(flow.JumpTo("act3.dossier"));
        Assert.Equal((FlowScreen.Dossier, "Carrier", false), (flow.Screen, flow.Mission?.Title, flow.InTheCockpit));
        Assert.True(flow.JumpTo("act3.story2@1"));
        Assert.Equal((FlowScreen.Story, 3), (flow.Screen, flow.Act));

        // It has no ending yet, and must not play another act's.
        Assert.False(flow.JumpTo("act3.ending"));
        Assert.True(flow.JumpTo("act2.ending"));
    }

    [Fact]
    public void TheMap_HasLandWhereThereIsLand_AndTheFuelGaugeFallsWithTheDistance()
    {
        static bool LandAt(float east, float north)
        {
            (float column, float row) = FlightPlan.DotOf(new MapFix(east, north));
            return FlightPlan.IsLand((int)MathF.Round(column), (int)MathF.Round(row));
        }

        Assert.True(LandAt(20f, 5f) && LandAt(-100f, 40f) && LandAt(130f, -25f) && LandAt(100f, 60f));
        Assert.False(LandAt(-40f, 42f) || LandAt(-150f, 0f) || LandAt(80f, -30f));
        foreach (CaseEntry entry in Cases.ActThree.Where(entry => entry.Fix is not null))
        {
            (float column, float row) = FlightPlan.DotOf(entry.Fix!.Value);
            Assert.True(column is >= 0 and <= FlightPlan.Columns - 1 && row is >= 0 and <= FlightPlan.Rows - 1, entry.Title);
        }

        MapFix carrier = Cases.ActThree[0].Fix!.Value, london = Cases.ActThree[7].Fix!.Value, japan = Cases.ActThree[9].Fix!.Value;
        Assert.Equal(1f, FlightPlan.FuelAfter(carrier, null));
        Assert.Equal(1f, FlightPlan.FuelAfter(carrier, carrier), 3);
        Assert.InRange(FlightPlan.FuelAfter(carrier, japan), 1f - FlightPlan.LongestFlightUses, FlightPlan.FuelAfter(carrier, london));

        // It stands where it last landed, and never anywhere the player hasn't been.
        Assert.Equal(carrier, FlightPlan.JetAt(entry => entry.Number <= 1 ? CaseState.Closed : CaseState.Open));
        Assert.Equal(london, FlightPlan.JetAt(entry => entry.Number <= 8 ? CaseState.Closed : CaseState.Open));

        // FACTORY and COMMAND are one site, on land; DEPTHS is out at sea (D-690).
        MapFix works = Cases.ActThree[1].Fix!.Value, depths = Cases.ActThree[8].Fix!.Value;
        Assert.Equal(works, Cases.ActThree[2].Fix);
        Assert.True(LandAt(works.East, works.North));
        Assert.False(LandAt(depths.East, depths.North));

        // COMPLEX and LAUNCH are in China (D-691), and only HELIOS is nowhere on Earth.
        MapFix complex = Cases.ActThree[11].Fix!.Value, launch = Cases.ActThree[14].Fix!.Value;
        Assert.True(LandAt(complex.East, complex.North));
        Assert.True(LandAt(launch.East, launch.North));
        Assert.Equal(16, Assert.Single(Cases.ActThree, entry => entry.Fix is null).Number);
    }
}
