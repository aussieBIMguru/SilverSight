using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Story;

/// <summary>
/// The story dossier's rule (R22; Gavin, 24 Dec 2026): a file is given only what it has earned. Nothing
/// written for later is on any page it can turn to, a locked tab says nothing, and a bar keeps no words.
/// </summary>
public sealed class StoryBookTests
{
    /// <summary>Every stage a file can be at: so many missions closed in order, with or without their evidence, at two clearances.</summary>
    public static TheoryData<int, bool, int> Stages
    {
        get
        {
            TheoryData<int, bool, int> stages = [];
            for (int missions = 0; missions <= StoryProgress.Missions; missions++)
            {
                stages.Add(missions, false, 0);
                stages.Add(missions, true, 1);
            }

            return stages;
        }
    }

    private static IEnumerable<string> Shown(StoryPage page) => [page.Heading, page.Stamp, .. page.Lines.Select(line => line.Text)];

    [Theory]
    [MemberData(nameof(Stages))]
    public void NoPage_HoldsAnythingWrittenForLater(int missions, bool evidence, int clearance)
    {
        StoryProgress progress = StoryProgress.Through(missions, evidence, clearance);
        List<StoryPage> pages = StoryBook.Pages(progress);
        HashSet<string> shown = [.. pages.SelectMany(Shown)];
        string everything = string.Join('\n', shown);

        foreach (StorySheet sheet in StoryBook.Sheets)
        {
            bool sheetOpen = sheet.Open(progress);
            foreach (StoryText text in (IEnumerable<StoryText>)[.. sheet.Headings, .. sheet.Stamps, .. sheet.Texts])
            {
                // A label that is also on a page already earned (FINDING, CLOSED) gives nothing away.
                if ((sheetOpen && text.Open(progress)) || shown.Contains(text.Text) || text.Text == sheet.LockedHeading)
                {
                    continue;
                }

                Assert.False(everything.Contains(text.Text, StringComparison.Ordinal), $"'{text.Text}' ({sheet.Id}) is shown with {missions} closed.");
            }
        }

        // And nothing at all is said about a mission still ahead, or by a tab still locked.
        foreach (StoryPage page in pages)
        {
            Assert.False(page.Mission > missions && !page.Locked, $"{page.Id} is open with {missions} closed.");
            if (page.Locked)
            {
                Assert.Empty(page.Lines);
                Assert.Null(page.Portrait);
                Assert.Equal(StoryBook.LockedStamp, page.Stamp);
            }
        }
    }

    [Fact]
    public void ANewFile_HasATabForEveryMissionAndPerson_AndTheyGiveNothingAway()
    {
        List<StoryPage> pages = StoryBook.Pages(StoryProgress.Through(0, evidence: false));
        List<StoryPage> locked = [.. pages.Where(page => page.Locked)];

        // Every mission and the two people not yet met; the four colleagues have cards from the first day.
        Assert.Equal(StoryProgress.Missions, locked.Count(page => page.Kind == StoryPageKind.Account));
        Assert.Equal(2, locked.Count(page => page.Kind == StoryPageKind.Person));
        Assert.Equal(4, pages.Count(page => page is { Kind: StoryPageKind.Person, Locked: false, PortraitShown: true }));
        Assert.Equal("? ? ?", pages.Single(page => page.Kind == StoryPageKind.Unknown).Heading);

        string[] secrets = ["BARRACKS", "TRAIN", "VIENNA", "SAFEHOUSE", "EMBASSY", "ARCHIVE", "SHIPYARD", "CORVANE", "VARRICK", "MERIDIAN", "WARDEN"];
        string said = string.Join('\n', pages.SelectMany(Shown)).ToUpperInvariant();
        foreach (string secret in secrets)
        {
            // As a word: Hask "trained" Sparrow, which is no train.
            Assert.DoesNotMatch($@"\b{secret}\b", said);
        }

        foreach (StoryPage tab in locked)
        {
            Assert.Matches(@"^(CASE \d\d|SUBJECT [A-Z])$", tab.Heading);
        }
    }

    [Fact]
    public void WhoeverIsBehindIt_IsNotNamed_UntilTheLastMissionIsClosed()
    {
        for (int missions = 0; missions < StoryProgress.Missions; missions++)
        {
            string said = string.Join('\n', StoryBook.Pages(StoryProgress.Through(missions, evidence: true, clearance: 2)).SelectMany(Shown));
            Assert.DoesNotContain("meridian", said, StringComparison.OrdinalIgnoreCase);
        }

        StoryPage last = StoryBook.Pages(StoryProgress.Through(StoryProgress.Missions, evidence: true)).Single(page => page.Kind == StoryPageKind.Unknown);
        Assert.Equal("THE MERIDIAN", last.Heading);
        Assert.DoesNotContain(last.Lines, line => line.Ink == StoryInk.Redacted);
    }

    [Fact]
    public void AMissionClosedWithoutItsEvidence_GetsMarshsHint_AndOneClosedWithItGetsThePage()
    {
        StoryPage Clues(StoryProgress progress) => StoryBook.Pages(progress).Single(page => page is { Kind: StoryPageKind.Clues, Mission: 1 });

        StoryPage with = Clues(StoryProgress.Through(1, evidence: true));
        Assert.Contains(with.Lines, line => line.Text.Contains("draft of a letter", StringComparison.Ordinal));
        Assert.DoesNotContain(with.Lines, line => line.Ink == StoryInk.Marsh);

        StoryPage without = Clues(StoryProgress.Through(1, evidence: false));
        Assert.DoesNotContain(without.Lines, line => line.Text.Contains("draft of a letter", StringComparison.Ordinal));
        Assert.Single(without.Lines, line => line.Ink == StoryInk.Marsh);

        // Where the level has no such thing in it yet, there is nothing to hint at, and the page says so.
        StoryPage unplaced = Clues(StoryProgress.Through(1, evidence: false) with { Placed = new HashSet<int>() });
        Assert.DoesNotContain(unplaced.Lines, line => line.Ink == StoryInk.Marsh);
        Assert.Equal(StoryBook.NothingYet, unplaced.Lines[^1].Text);
    }

    [Fact]
    public void SparrowsSheet_IsMostlyBars_AndTheyLiftAsTheGameGoesOn()
    {
        int before = int.MaxValue;
        for (int missions = 0; missions <= StoryProgress.Missions; missions++)
        {
            StoryPage sheet = StoryBook.Pages(StoryProgress.Through(missions, evidence: true)).Single(page => page.Kind == StoryPageKind.Sparrow);
            Assert.False(sheet.PortraitShown);
            List<StoryLine> bars = [.. sheet.Lines.Where(line => line.Ink == StoryInk.Redacted)];
            Assert.All(bars, bar => Assert.True(bar.Text.All(letter => letter == StoryBook.BarLetter)));
            Assert.True(bars.Count <= before, $"A bar came back at {missions}.");
            before = bars.Count;
            if (missions == 0)
            {
                Assert.True(bars.Count >= 8, "A new file's sheet should be heavily redacted.");
            }
        }

        // In the end nothing is left black: the name is said to be withheld, in type.
        Assert.Equal(0, before);
    }

    /// <summary>Gavin, 31 Dec 2026, of three bars in Act Two that never lifted: "players will hunt for them otherwise".</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryBar_CanBeLifted_ByAFileThatHasDoneEverything(int act)
    {
        List<StoryPage> pages = StoryBook.Pages(StoryProgress.Through(StoryProgress.Missions, evidence: true, clearance: 2), act);

        Assert.DoesNotContain(pages, page => page.Locked);
        Assert.Empty(pages.SelectMany(page => page.Lines.Where(line => line.Ink == StoryInk.Redacted).Select(_ => page.Id)));
    }

    [Fact]
    public void ActTwosLastTwoBars_WaitForHaven_AndThenSayWhereSparrowWas_AndWhoIsLeft()
    {
        IEnumerable<string> Said(int missions) => StoryBook.Pages(StoryProgress.Through(missions, evidence: true, clearance: 2), 2).SelectMany(Shown);

        Assert.DoesNotContain(Said(15), line => line.Contains("at their table", StringComparison.Ordinal) || line.Contains("one man", StringComparison.Ordinal));
        Assert.Contains("Last known position: at their table", Said(16));
        Assert.Contains("They answer to one man. He was not at Haven.", Said(16));
    }

    [Fact]
    public void WhatOnlyAHarderClearanceShows_IsOnlyOnAFileThatClosedItThere()
    {
        const string log = "The duty log shows";
        StoryPage Archive(int clearance) => StoryBook.Pages(StoryProgress.Through(6, evidence: false, clearance)).Single(page => page is { Kind: StoryPageKind.Clues, Mission: 6 });
        Assert.DoesNotContain(Archive(0).Lines, line => line.Text.StartsWith(log, StringComparison.Ordinal));
        Assert.Contains(Archive(1).Lines, line => line.Text.StartsWith(log, StringComparison.Ordinal));
    }

    /// <summary>JUNGLE's page said "Not yet written up." until 31 Dec 2026.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void EveryClosedCase_HasItsAccount_AndItsClues(int act)
    {
        List<StoryPage> pages = StoryBook.Pages(StoryProgress.Through(StoryProgress.Missions, evidence: true), act);
        for (int mission = 1; mission <= StoryProgress.Missions; mission++)
        {
            Assert.True(pages.Single(page => page.Kind == StoryPageKind.Account && page.Mission == mission).Lines.Count >= 4, $"Act {act}'s case {mission} has no account.");
            Assert.Contains(pages, page => page.Kind == StoryPageKind.Clues && page.Mission == mission);
        }
    }

    [Theory]
    [InlineData(5, "")]
    [InlineData(6, "UNDER REVIEW")]
    [InlineData(7, "UNDER REVIEW")]
    [InlineData(8, "")]
    [InlineData(16, "")]
    public void HaskIsUnderReview_OnlyUntilItIsKnownWhoseWorkTheFileWas(int closed, string stamp) =>
        Assert.Equal(stamp, StoryBook.Pages(StoryProgress.Through(closed, evidence: false)).Single(page => page.Id == "hask").Stamp);

    [Fact]
    public void ALetterFoundEarly_NamesItsMan_BeforeHeHasAFace()
    {
        StoryPage Varrick(StoryProgress progress) => StoryBook.Pages(progress).Single(page => page.Id == "varrick");
        Assert.True(Varrick(StoryProgress.Through(1, evidence: false)).Locked);

        StoryPage named = Varrick(StoryProgress.Through(1, evidence: true));
        Assert.Equal("A. VARRICK", named.Heading);
        Assert.False(named.PortraitShown);
        Assert.Single(named.Lines);

        StoryPage met = Varrick(StoryProgress.Through(5, evidence: false));
        Assert.True(met.PortraitShown);
        Assert.Equal(2, met.Lines.Count);
    }

    /// <summary>
    /// Every mission of both acts has its evidence lying in its level, or on somebody in it. Without all
    /// sixteen an act's last scene can't be earned: SAFEHOUSE, EMBASSY and ARCHIVE had none until 31 Dec 2026.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void EveryMission_HasItsEvidenceInItsLevel(int act)
    {
        IReadOnlyList<CaseEntry> cases = Cases.CasesOf(act);
        Assert.Equal(StoryProgress.Missions, cases.Count);
        List<string> missing = [];
        foreach (CaseEntry entry in cases)
        {
            string? item = StoryBook.EvidenceItem(act, entry.Number);
            LevelDef? level = Cases.LevelOf(entry, null);
            if (item is null || level is null || level.Items.Count(thing => thing.Id == item && thing.Kind == ItemKind.Quest) != 1)
            {
                missing.Add($"{entry.Title}: {item ?? "no name"}");
            }
        }

        Assert.Empty(missing);
    }

    /// <summary>The three placed last can be walked up to and taken, and say what they are.</summary>
    [Theory]
    [InlineData(Safehouse.Bay, Safehouse.VisitorsBook, 0f, -1.9f, "TAKEN: VISITORS BOOK")]
    [InlineData(Embassy.Bay, Embassy.GuestList, 1.9f, 0f, "TAKEN: GUEST LIST")]
    [InlineData(Archive.Bay, Archive.CarbonSheet, 0.6f, -1.75f, "TAKEN: CARBON SHEET")]
    public void TheEvidence_CanBeTaken_FromWhereAPlayerStands(string bay, string evidence, float dx, float dz, string says)
    {
        Level level = Bays.BuildRig(bay, RigTime.Night, -1, []);
        ItemDef item = level.Def.Items.Single(thing => thing.Id == evidence);

        // From just out of reach, walking half the way to it.
        float floor = bay == Safehouse.Bay ? Safehouse.FloorY(1) : bay == Archive.Bay ? Archive.FirstY : 0f;
        Vector3 start = new(item.Position.X + dx, floor, item.Position.Z + dz);
        GameSim sim = Bays.NewSimAt(level, bay, Difficulty.Agent, start, 0f);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        Assert.DoesNotContain(evidence, sim.Devices.Quest);

        WalkerBot bot = new(sim);
        bot.WalkTo(item.Position.X + dx / 2f, item.Position.Z + dz / 2f, seconds: 4f);
        Assert.True(sim.Devices.Quest.Contains(evidence), $"Not taken from {sim.Player.Position} in {bot.Room}.");
        Assert.Contains(says, sim.Messages);
    }
}
