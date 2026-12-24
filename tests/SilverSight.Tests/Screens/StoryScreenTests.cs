using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Story;

namespace SilverSight.Tests.Screens;

/// <summary>
/// The story's folder on the desk (R22; Gavin, 24 Dec 2026: "hide the daytime demo rig level for now and
/// put THE STORY under there in its own dossier you can view, flick through, close"): where it is, how it
/// is opened, turned and closed, that it fills from the file, and that every word lies on a page.
/// </summary>
public sealed class StoryScreenTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-story-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ScreenFlow AtTheStorysFolder()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("cases"));
        for (int i = 0; i < flow.Desk.Count && flow.Desk[flow.Picked] != Cases.Story; i++)
        {
            flow.Press(FlowKey.Down);
        }

        Assert.Equal(Cases.Story, flow.Desk[flow.Picked]);
        return flow;
    }

    [Fact]
    public void TheDesk_HasTheStoryWhereTheFirstRigWas_AndTheRigIsStillACaseAndABay()
    {
        List<CaseEntry> desk = Cases.All(null);
        Assert.Contains(Cases.Story, desk);
        Assert.DoesNotContain(Cases.OldRig, desk);
        Assert.Equal(desk.IndexOf(Cases.Rig) + 1, desk.IndexOf(Cases.Story));

        Assert.NotNull(Cases.MissionOf(Cases.OldRig, null));
        Assert.Equal("all", Cases.BayOf(Cases.OldRig));
        Assert.Null(Cases.MissionOf(Cases.Story, null));
        Assert.Null(Cases.BayOf(Cases.Story));
    }

    [Theory]
    [InlineData(FlowKey.Confirm)]
    [InlineData(FlowKey.Start)]
    public void TheStory_IsOpenedTurnedAndClosed_AndNeverStartsAMission(FlowKey opens)
    {
        ScreenFlow flow = AtTheStorysFolder();
        Assert.Equal(FlowAction.None, flow.Press(opens).Action);
        Assert.Equal(FlowScreen.Story, flow.Screen);
        Assert.True(flow.HasThePicture);
        int spreads = flow.Story.Spreads.Count;
        Assert.True(spreads >= 3);

        // Forward to the end and no further; back to the start and no further.
        for (int i = 0; i < spreads + 2; i++)
        {
            Assert.Equal(FlowAction.None, flow.Press(FlowKey.Right).Action);
        }

        Assert.Equal(spreads - 1, flow.Spread);
        Assert.Equal($"PAGE {spreads} OF {spreads}", flow.View().Note);
        for (int i = 0; i < spreads + 2; i++)
        {
            flow.Press(FlowKey.Left);
        }

        Assert.Equal(0, flow.Spread);
        Assert.Contains("THE STORY SO FAR", flow.View().Lines);

        // Enter turns the page, and on the last one closes the folder; Esc closes it from anywhere.
        flow.Press(FlowKey.Confirm);
        Assert.Equal(1, flow.Spread);
        flow.Press(FlowKey.Back);
        Assert.Equal(FlowScreen.Cases, flow.Screen);
        Assert.Equal(Cases.Story, flow.Desk[flow.Picked]);

        flow.Press(FlowKey.Confirm);
        for (int i = 0; i < spreads; i++)
        {
            Assert.Equal(FlowAction.None, flow.Press(FlowKey.Confirm).Action);
        }

        Assert.Equal(FlowScreen.Cases, flow.Screen);
    }

    [Fact]
    public void ClosingACase_FillsItsPagesIn_AndWhatWasBroughtBackIsKeptOnTheCard()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("cases", Barracks.Bay));
        Assert.False(flow.StoryProgress.Closed(1));

        // Closed without the letter: the level has one, so Marsh owes a hint.
        flow.Press(FlowKey.Start);
        flow.Completed(200f, ["TIME            3:20"], found: ["barracks.side_key"]);
        StoryProgress progress = flow.StoryProgress;
        Assert.True(progress.Closed(1));
        Assert.DoesNotContain(1, progress.Evidence);
        Assert.Contains(1, progress.Placed);
        Assert.Contains(StoryBook.Pages(progress), page => page is { Mission: 1, Kind: StoryPageKind.Clues } && page.Lines.Any(line => line.Ink == StoryInk.Marsh));

        // Closed again with it: on file, on disk, and it is not lost by a later run without.
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        flow.Completed(190f, ["TIME            3:10"], found: [StoryBook.EvidenceItem(1)!]);
        Assert.Contains(1, flow.StoryProgress.Evidence);
        flow.Press(FlowKey.Confirm);
        flow.Press(FlowKey.Start);
        flow.Completed(400f, ["TIME            6:40"]);
        PersonnelFile onDisk = new FileCabinet(_folder).Load(0, out _)!;
        Assert.True(onDisk.HasFound("case.01", "barracks.letter"));
        Assert.True(onDisk.HasFound("case.01", "barracks.side_key"));
        Assert.Contains(1, Cases.StoryProgressOf(onDisk, null).Evidence);
    }

    [Fact]
    public void ACardWrittenBeforeAnythingFoundWasKept_StillLoads_AndCanBeAddedTo()
    {
        FileCabinet cabinet = new(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(cabinet.PathOf(0), """
            { "SchemaVersion": 1, "LastClearance": 1, "FieldSeconds": 300,
              "Cases": { "case.01": { "BestClearance": 1, "BestSeconds": [0, 201.5, 0], "Badges": ["NoKills"] },
                         "case.02": { "BestClearance": 0, "BestSeconds": [90, 0, 0], "Found": null } } }
            """);
        PersonnelFile old = cabinet.Load(0, out string note)!;
        Assert.Equal(string.Empty, note);
        Assert.False(old.HasFound("case.01", "barracks.letter"));
        Assert.False(old.HasFound("case.02", "train.telegram"));

        StoryProgress progress = Cases.StoryProgressOf(old, null);
        Assert.True(progress.Closed(1) && progress.Closed(2) && !progress.Closed(3));
        Assert.Empty(progress.Evidence);

        PersonnelFile added = old.WithFound("case.02", ["train.telegram"]).WithClosed("case.02", 1, 80f);
        Assert.True(added.HasFound("case.02", "train.telegram"));
        Assert.Equal(["NoKills"], added.WithClosed("case.01", 2, 100f).Cases["case.01"].Badges);
        Assert.Same(old, old.WithFound("case.09", ["anything"]));
    }

    public static TheoryData<string, int> Pictures
    {
        get
        {
            TheoryData<string, int> pictures = [];
            foreach (int width in (int[])[426, 320])
            {
                for (int missions = 0; missions <= StoryProgress.Missions; missions++)
                {
                    pictures.Add($"story@{missions}", width);
                    pictures.Add($"story@{missions}e", width);
                }
            }

            return pictures;
        }
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void EveryWordOfTheStory_LiesOnItsPage_AtEveryStageAndWidth(string screen, int width)
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null) { PaperWidth = width };
        Assert.True(flow.JumpTo(screen));
        StoryLayout layout = flow.Story;
        int pageWidth = layout.PageWidth, right = pageWidth - DossierLayout.TextLeft;
        Rectangle page = new(0, 0, pageWidth, DossierLayout.PageHeight);
        for (int spread = 0; spread < layout.Spreads.Count; spread++)
        {
            foreach ((StorySide side, int foot) in ((StorySide, int)[])[(layout.Spreads[spread].Left, DossierLayout.LeftFoot), (layout.Spreads[spread].Right, DossierLayout.RightFoot)])
            {
                Assert.True(side.Heading.Length * PixelFont.Advance <= pageWidth - 2 * DossierLayout.TextLeft, $"Heading '{side.Heading}' is too wide.");
                foreach (DossierLine line in side.Lines)
                {
                    Assert.True(line.X >= DossierLayout.TextLeft && line.X + line.Text.Length * PixelFont.Advance <= right + 1, $"'{line.Text}' runs off the side of spread {spread + 1}.");
                    Assert.True(line.Y >= DossierLayout.HeadedTop && line.Y + PixelFont.GlyphHeight <= foot, $"'{line.Text}' runs off the foot of spread {spread + 1}.");
                    if (side.Portrait is not null)
                    {
                        Rectangle words = new(line.X, line.Y, line.Text.Length * PixelFont.Advance, PixelFont.GlyphHeight);
                        Assert.False(words.Intersects(side.PortraitAt), $"'{line.Text}' is under the photograph.");
                    }
                }

                foreach (DossierSlip slip in side.Slips)
                {
                    Assert.True(page.Contains(slip.At) && slip.At.Bottom <= foot + 2, $"A note leaves the page on spread {spread + 1}.");
                    Assert.True(slip.At.Contains(slip.Words), "A note's words leave the note.");
                }

                if (side.Portrait is not null)
                {
                    Assert.True(page.Contains(side.PortraitAt));
                }

                if (side.Locked)
                {
                    Assert.Empty(side.Lines);
                    Assert.Empty(side.Slips);
                    Assert.Null(side.Portrait);
                }
            }
        }

        // A mission that can be read opens on a left page with its file opposite.
        foreach (StorySpread spread in layout.Spreads)
        {
            Assert.False(spread.Right is { Kind: StoryPageKind.Account, Locked: false, Heading.Length: > 0 }, "An account is on a right page.");
            if (spread.Left is { Kind: StoryPageKind.Account, Locked: false } && spread.Left.Heading.Contains(':'))
            {
                Assert.Equal(StoryPageKind.Clues, spread.Right.Kind);
            }
        }
    }

    [Theory]
    [InlineData("story", true)]
    [InlineData("story3", true)]
    [InlineData("story2@6e", true)]
    [InlineData("story@1", true)]
    [InlineData("storyboard", false)]
    [InlineData("story@x", false)]
    public void APictureOfTheStory_CanBeAskedForAtAnyStage(string screen, bool known)
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.Equal(known, flow.JumpTo(screen));
        if (known)
        {
            Assert.Equal(FlowScreen.Story, flow.Screen);
        }
    }

    [Fact]
    public void APretendedStage_DoesNotOutliveTheDrawer()
    {
        ScreenFlow flow = new(new FileCabinet(_folder), null);
        Assert.True(flow.JumpTo("story@6e"));
        Assert.Equal(6, flow.StoryProgress.ClosedCount);
        flow.Press(FlowKey.Back);
        flow.Press(FlowKey.Back);
        flow.Press(FlowKey.Back);
        Assert.Equal(FlowScreen.Files, flow.Screen);
        Assert.Equal(0, flow.StoryProgress.ClosedCount);
    }
}
