using System.Text.RegularExpressions;
using SilverSight.Game;
using SilverSight.Game.Screens;
using SilverSight.Sim;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Countdown = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Achievements;

/// <summary>The list of achievements (R68) is whole: every one can be earned, is somewhere, and has a picture.</summary>
public sealed class AchievementBookTests
{
    private const int LongestName = 30;

    /// <summary>Every mission there is, and the same under its other names where the story changes it.</summary>
    public static TheoryData<string> Missions =>
    [
        .. Enumerable.Range(1, 3).SelectMany(act => Cases.CasesOf(act).Append(Cases.BonusOf(act))).Where(entry => entry.Built && Cases.BayOf(entry) is not null).Select(entry => Cases.BayOf(entry)!),
        Countdown.ElleryBay, Countdown.CorvaneBay, Countdown.BothBay, Plane.GrenadeBay,
    ];

    [Theory]
    [MemberData(nameof(Missions))]
    public void EverythingTheRulesAskALevelFor_IsInIt_AtEveryClearance(string bay)
    {
        Level level = Bays.BuildRig(bay, RigTime.Night, -1, []);
        foreach (Difficulty difficulty in Difficulty.All)
        {
            GameSim sim = Bays.NewSim(level, bay, difficulty);
            Assert.Empty(sim.Feats.Missing);
            Assert.Empty(sim.Feats.Earned);
        }
    }

    [Fact]
    public void EachHasAnIdOfItsOwn_ANameInCapitals_SomethingToDo_AndAPicture()
    {
        Assert.Equal(AchievementBook.All.Count, AchievementBook.All.Select(one => one.Name).Distinct().Count());
        Assert.All(AchievementBook.All, one =>
        {
            Assert.Same(one, AchievementBook.Find(one.Id));
            Assert.Equal(one.Name.ToUpperInvariant(), one.Name);
            Assert.InRange(one.Name.Length, 2, LongestName);
            Assert.True(one.For.Length > 0 && !one.For.EndsWith('.'), one.Id);
            Assert.True(AchievementIcons.Has(one.Id), $"{one.Id} has no picture");
        });
        Assert.Empty(AchievementIcons.Problems);
    }

    [Fact]
    public void EachBelongsToACaseOfItsAct_AndEveryBuiltCaseButTheLatestHasSome()
    {
        foreach (Achievement one in AchievementBook.All.Where(one => one.Level is not null))
        {
            CaseEntry? entry = one.Level == Cases.RigId ? Cases.Rig : Cases.WithLevel(one.Level);
            Assert.NotNull(entry);
            Assert.Equal(one.Act, entry.Act);
        }

        // FACTORY's and RESCUE's are still to come from Gavin.
        string[] bare = [.. Cases.Campaign.Concat(Cases.ActTwo).Concat(Cases.ActThree).Append(Cases.Rescue).Where(entry => entry.Built && AchievementBook.All.All(one => one.Level != entry.Level)).Select(entry => entry.Level!)];
        Assert.Equal([Factory.Bay, Rescue.Bay], bare.Order());
    }

    [Fact]
    public void EveryOneIsGivenBySomeRule_AndNoRuleGivesOneThatIsNotInTheBook()
    {
        Regex id = new("\"((?:any|[a-z]+)\\.[a-z]+)\"");
        string sim = Path.Combine(RepoPaths.Root, "src", "SilverSight.Sim", "Achievements"), rules = string.Concat(Directory.GetFiles(sim, "AchievementWatch*.cs").Select(File.ReadAllText));
        HashSet<string> given = [.. id.Matches(rules).Select(match => match.Groups[1].Value)];
        Assert.Empty(AchievementBook.All.Where(one => (one.Level is not null || one.Act == 0) && one.Id != AchievementBook.Everything && !given.Contains(one.Id)).Select(one => one.Id));

        // Whatever is handed to Award and its like is in the book.
        Regex award = new("(?:Award|When|AtTheEnd|Lasting|Taking)\\(\"([a-z]+\\.[a-z]+)\"");
        Assert.All(award.Matches(rules).Select(match => match.Groups[1].Value), one => Assert.NotNull(AchievementBook.Find(one)));
    }
}
