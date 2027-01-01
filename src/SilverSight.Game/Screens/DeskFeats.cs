using SilverSight.Sim.Achievements;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;

namespace SilverSight.Game.Screens;

/// <summary>
/// The achievements that are earned at the desk and not in any one run (R68): read off the personnel file whenever it changes, and when
/// it is opened, so a file from before there were any gets what it has already done. Pure.
/// </summary>
public static class DeskFeats
{
    /// <summary>The clearance, from 0, an act's bonus file has to be closed at: Covert.</summary>
    private const int Covert = 2;

    /// <summary>What a file has earned at the desk and hasn't been given yet.</summary>
    /// <param name="file">The file.</param>
    /// <param name="offered">The badges up for grabs on a case. Working that out builds its level, so it is asked as little as can be.</param>
    public static List<string> New(PersonnelFile file, Func<CaseEntry, IReadOnlyList<BadgeKind>> offered)
    {
        List<string> earned = [];

        // The choices an older file remembers, and the two that come with the end of a mission.
        Give("summit.merciful", file.HasFound(IdOf(Summit.Bay), StoryChoices.ElleryAlive));
        Give("lair.live", file.HasFound(IdOf(Lair.Bay), StoryChoices.CorvaneSpared));
        Give("retreat.side", IsClosed(Retreat.Bay));
        Give("haven.ramp", IsClosed(Haven.Bay));

        for (int act = 1; act <= 3; act++)
        {
            Give($"act{act}.{Last(act)}", Cases.Finished(file, act));
            Give($"act{act}.more", file.BestOf(Cases.BonusOf(act).Id) >= Covert);
            string badges = $"act{act}.badges";
            Give(badges, !file.HasFeat(badges) && HasEveryBadge(file, act, offered));
            Give($"act{act}.evidence", HasAllEvidence(file, act));
            string all = $"act{act}.all";
            Give(all, AchievementBook.All.All(one => one.Act != act || one.Id == all || Has(one.Id)));
        }

        Give(AchievementBook.Everything, AchievementBook.All.All(one => one.Id == AchievementBook.Everything || Has(one.Id)));
        return earned;

        bool Has(string id) => file.HasFeat(id) || earned.Contains(id);

        void Give(string id, bool so)
        {
            if (so && !Has(id))
            {
                earned.Add(id);
            }
        }

        bool IsClosed(string level) => file.BestOf(IdOf(level)) != CaseLadder.Never;
    }

    private static string Last(int act) => act switch { 1 => "day", 2 => "world", _ => "earth" };

    private static string IdOf(string level) => Cases.WithLevel(level)?.Id ?? string.Empty;

    /// <summary>The hidden evidence of every case of an act; its bonus has none. A case whose evidence isn't written yet keeps its act's from being earned.</summary>
    private static bool HasAllEvidence(PersonnelFile file, int act) =>
        Cases.CasesOf(act).All(entry => StoryBook.EvidenceItem(act, entry.Number) is string item && file.HasFound(entry.Id, item));

    /// <summary>Every badge of an act's cases and its bonus. The SilverSight badge is not asked for: it is all the others in a single run.</summary>
    private static bool HasEveryBadge(PersonnelFile file, int act, Func<CaseEntry, IReadOnlyList<BadgeKind>> offered)
    {
        List<CaseEntry> cases = [.. Cases.CasesOf(act), Cases.BonusOf(act)];

        // Nothing is built to find out about an act that isn't even finished.
        if (cases.Any(entry => !entry.Built || file.BestOf(entry.Id) == CaseLadder.Never))
        {
            return false;
        }

        return cases.All(entry => offered(entry).All(badge => badge == BadgeKind.SilverSight || file.HasBadge(entry.Id, badge)));
    }
}
