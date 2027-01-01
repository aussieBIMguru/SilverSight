using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// Act Two's cases (ACT2.md §2 and §6): sixteen folders of their own, a bonus and a story, on a ladder of
// their own. A case with no level yet is a placeholder: sealed until the one before it is closed, and
// "not built yet" after that.
public static partial class Cases
{
    /// <summary>
    /// Whether Act Two is for everyone: it has been since 2.0.0. Until then only a development build showed it (Gavin, 27 Dec 2026).
    /// </summary>
    public static bool ActTwoReady => true;

    /// <summary>Act Two's bonus file, sealed until its last case is closed.</summary>
    public const string RescueId = "act2.rescue";

    /// <summary>
    /// Act Two, in order. Its ids are names and never numbers, so they hold whatever the order becomes
    /// (D-185 learnt that the hard way). The places are short on purpose: a sealed one shows neither.
    /// </summary>
    public static IReadOnlyList<CaseEntry> ActTwo { get; } =
    [
        Second(1, "Siege", "Your own headquarters, taken, in a storm") with { Level = Siege.Bay },
        Second(2, "Streets", "The city, on its way to work") with { Level = Streets.Bay },
        Second(3, "Raid", "An office block that isn't one") with { Level = Raid.Bay },
        Second(4, "Chambers", "The council building, at night") with { Level = Chambers.Bay },
        Second(5, "Subway", "Tunnels, and a station long shut") with { Level = Subway.Bay },
        Second(6, "Trial", "Quill's own obstacle course") with { Level = Trial.Bay },
        Second(7, "Quarry", "An open quarry, with something at the bottom") with { Level = Quarry.Bay },
        Second(8, "Mansion", "A country house, after dark") with { Level = Mansion.Bay },
        Second(9, "Underworks", "What lies beneath it") with { Level = Underworks.Bay },
        Second(10, "Airport", "Departures") with { Level = Airport.Bay },
        Second(11, "Plane", "In flight") with { Level = Plane.Bay },
        Second(12, "Retreat", "An island, a few years ago") with { Level = Retreat.Bay },
        Second(13, "Escape", "A Meridian site, whereabouts unknown") with { Level = Escape.Bay },
        Second(14, "Fortress", "The address on the plans") with { Level = Fortress.Bay },
        Second(15, "Surface", "The Arctic, at noon, in the dark") with { Level = Surface.Bay },
        Second(16, "Haven", "The last door") with { Level = Haven.Bay },
    ];

    /// <summary>Act Two's bonus file: ESCAPE's night again, from the other side of the door (R58).</summary>
    public static CaseEntry Rescue { get; } = new(RescueId, CaseSource.Campaign, 0, "Rescue", "The same castle, the same night") { Act = 2, Level = SilverSight.Sim.Levels.Rescue.Bay };

    /// <summary>Act Two's story so far: a folder that is read, not played.</summary>
    public static CaseEntry StoryTwo { get; } = new("act2.story", CaseSource.Story, 0, "The Story", "What is known so far") { Act = 2 };

    /// <summary>An act's cases, in order, without its bonus or its story.</summary>
    /// <param name="act">The act, from 1.</param>
    public static IReadOnlyList<CaseEntry> CasesOf(int act) => act switch { 2 => ActTwo, 3 => ActThree, _ => Campaign };

    /// <summary>An act's story folder.</summary>
    /// <param name="act">The act, from 1.</param>
    public static CaseEntry StoryOf(int act) => act switch { 2 => StoryTwo, 3 => StoryThree, _ => Story };

    /// <summary>An act's bonus file.</summary>
    /// <param name="act">The act, from 1.</param>
    public static CaseEntry BonusOf(int act) => act switch { 2 => Rescue, 3 => Errand, _ => Rig };

    private static readonly CaseEntry[] FeatFolders =
        [.. Enumerable.Range(1, 3).Select(act => new CaseEntry(act == 1 ? "feats" : $"act{act}.feats", CaseSource.Feats, 0, "Achievements", "What has been done, and how") { Act = act })];

    /// <summary>An act's folder of achievements (R68): read, not played.</summary>
    /// <param name="act">The act, from 1.</param>
    public static CaseEntry FeatsOf(int act) => FeatFolders[Math.Clamp(act, 1, 3) - 1];

    /// <summary>True once a file has closed an act's last case at any clearance.</summary>
    public static bool Finished(PersonnelFile file, int act) => file.BestOf(CasesOf(act)[^1].Id) != CaseLadder.Never;

    /// <summary>The case, of any act, that is played in a level; null for a level that is no case's.</summary>
    /// <param name="bay">The level's one-word name.</param>
    public static CaseEntry? WithLevel(string? bay) =>
        bay is null ? null : Campaign.Concat(ActTwo).Append(Rescue).Concat(ActThree).Append(Errand).FirstOrDefault(entry => entry.Level == bay);

    private static CaseEntry Second(int number, string title, string place) =>
        new("act2." + title.ToLowerInvariant(), CaseSource.Campaign, number, title, place) { Act = 2 };
}
