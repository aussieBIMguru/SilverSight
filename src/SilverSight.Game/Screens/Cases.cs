using SilverSight.Game.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

/// <summary>Where a case's level comes from.</summary>
public enum CaseSource
{
    /// <summary>One of the campaign's fourteen. Its level may not be built yet.</summary>
    Campaign,
    /// <summary>The test rig, standing in for a mission until the campaign has one (D-124).</summary>
    StandIn,
    /// <summary>A level of the player's own, from a file (<see cref="LevelFiles"/>).</summary>
    Custom,
    /// <summary>Not a case at all: the story so far, as a folder of its own on the desk (R22).</summary>
    Story,
    /// <summary>Nor is this: the achievements, in a folder under the story's (R68).</summary>
    Feats,
}

/// <summary>One folder on the desk.</summary>
/// <param name="Id">What the save file keeps it under.</param>
/// <param name="Source">Where its level comes from.</param>
/// <param name="Number">Its case number in the campaign, from 1; 0 for anything else.</param>
/// <param name="Title">Its name.</param>
/// <param name="Place">A line about where it is.</param>
/// <param name="Level">The name of a level of the player's own; or a campaign level's once it is built, else null.</param>
public sealed record CaseEntry(string Id, CaseSource Source, int Number, string Title, string Place, string? Level = null)
{
    /// <summary>The act it belongs to, from 1.</summary>
    public int Act { get; init; } = 1;

    /// <summary>True for an act's bonus file, sealed until the act's last case is closed.</summary>
    public bool Bonus => Id is Cases.RigId or Cases.RescueId or Cases.ErrandId;

    /// <summary>True for a folder that is there to be read and not played.</summary>
    public bool IsToRead => Source is CaseSource.Story or CaseSource.Feats;

    /// <summary>True if there is a level to play.</summary>
    public bool Built => Source != CaseSource.Campaign || Level is not null;

    /// <summary>Who goes in, in Act Three, where it is now one of them and now the other; null where the desk needn't say.</summary>
    public string? Agent { get; init; }

    /// <summary>Who is on hand with favours, in Act Three; null where nobody is.</summary>
    public string? Partner { get; init; }

    /// <summary>Where it is on the jet's map; null where that isn't known.</summary>
    public MapFix? Fix { get; init; }
}

/// <summary>
/// The cases there are (R14): the campaign's fourteen by the names in CAMPAIGN.md, built or not, so the desk
/// already has the shape of the game; the rig as a stand-in; and levels of the player's own that have a mission.
/// </summary>
public static partial class Cases
{
    /// <summary>The rig's id in a save file: the platform as rebuilt to Gavin's map (23 Dec 2026).</summary>
    public const string RigId = "platform";

    /// <summary>The first rig's id: the engine's test level, kept as a demo.</summary>
    public const string OldRigId = "halcyon";

/// <summary>
    /// The rig: a bonus file, outside the campaign. Sealed until the last case is closed (Gavin, 25 Dec
    /// 2026: "make platform a bonus mission for beating the game vs unlocked by default. Maybe set its
    /// scene as Sparrow's first proper mission"). Until then it was the one mission that was always open.
    /// </summary>
    public static CaseEntry Rig { get; } = new(RigId, CaseSource.StandIn, 0, "Platform", "Halcyon Platform, North Sea, by night. Sparrow's first job");

    /// <summary>What the desk says of a bonus file that is still sealed.</summary>
    public const string BonusSealedNote = "A BONUS FILE. CLOSE THE LAST CASE TO BREAK ITS SEAL.";

    /// <summary>True once a file has closed the campaign's last case at any clearance: the game has been finished.</summary>
    public static bool CampaignFinished(PersonnelFile file) => file.BestOf(Campaign[^1].Id) != CaseLadder.Never;

    /// <summary>The first rig, kept as a demo and a test level (Gavin: "keep old rig in as a demo/test thing anyway for now").</summary>
    public static CaseEntry OldRig { get; } = new(OldRigId, CaseSource.StandIn, 0, "Test Rig", "The engine's test level, by day");

    /// <summary>
    /// The story so far: a folder that is read, not played. It lies where the first rig's used to (Gavin,
    /// 24 Dec 2026: "hide the daytime demo rig level for now and put THE STORY under there").
    /// </summary>
    public static CaseEntry Story { get; } = new("story", CaseSource.Story, 0, "The Story", "What is known so far");

    /// <summary>The campaign, in order (CAMPAIGN.md). All names are placeholders. None has a level yet.</summary>
    public static IReadOnlyList<CaseEntry> Campaign { get; } =
    [
        Case(1, "Barracks", "Night, snow") with { Level = Barracks.Bay },
        Case(2, "Train", "A sleeper train, by night") with { Level = Train.Bay },
        Case(3, "Vienna", "Dusk, a canal quay") with { Level = Vienna.Bay },
        Case(4, "Safehouse", "An apartment block at dawn") with { Level = Safehouse.Bay },
        Case(5, "Embassy", "A black-tie party") with { Level = Embassy.Bay },
        Case(6, "Archive", "Your own headquarters at night") with { Level = Archive.Bay },
        Case(7, "Shipyard", "Rain, cranes and containers") with { Level = Shipyard.Bay },
        Case(8, "Jungle", "River gullies, then the gates") with { Level = Jungle.Bay },
        Case(9, "Prison", "A prison with no name") with { Level = Prison.Bay },

        // Sixteen since 25 Dec 2026 (D-182): WORKSHOP and FREIGHTER went in at 10 and 13. A case's id is
        // what a save file keeps it under, so it does not move with its number: SUMMIT, TOWER and CAVES
        // keep the ids they had as 10, 11 and 12, and what was closed before the change is still closed.
        Case(10, "Workshop", "A railway arch at night, in rain", "case.workshop") with { Level = Workshop.Bay },
        Case(11, "Summit", "A mountain top in a blizzard", "case.10") with { Level = Summit.Bay },
        Case(12, "Tower", "A city office tower at night", "case.11") with { Level = Tower.Bay },
        Case(13, "Freighter", "A supply ship at sea, in a storm", "case.freighter") with { Level = Freighter.Bay },
        Case(14, "Caves", "A beach at night, then caverns under the volcano", "case.12") with { Level = Caves.Bay },
        Case(15, "Lair", "Lava tubes and a monorail", "case.lair") with { Level = Lair.Bay },
        Case(16, "Countdown", "The control room and the silo", "case.countdown") with { Level = SilverSight.Sim.Levels.Countdown.Bay },
    ];

    /// <summary>
    /// The whole desk: the fourteen, the rig, the story, then every level of the player's own that has a mission. The
    /// first rig is no longer on it; it is still a case (<see cref="OldRig"/>) and still a bay.
    /// </summary>
    /// <param name="custom">The player's own levels, or null to leave them out.</param>
    /// <param name="act">The act, from 1. The player's own levels lie with the first.</param>
    public static List<CaseEntry> All(LevelFiles? custom, int act = 1)
    {
        if (act > 1)
        {
            return [.. CasesOf(act), BonusOf(act), StoryOf(act), FeatsOf(act)];
        }

        List<CaseEntry> all = [.. Campaign, Rig, Story, FeatsOf(1)];
        foreach (string name in custom?.Names() ?? [])
        {
            if (custom!.Load(name, []) is { Mission: MissionDef mission })
            {
                all.Add(new CaseEntry("custom." + name, CaseSource.Custom, 0, mission.Title, "A level of your own", name));
            }
        }

        return all;
    }

    /// <summary>For each campaign case in order, the hardest clearance a file has closed it at: what the ladder is worked out from.</summary>
    /// <param name="file">The file.</param>
    /// <param name="act">The act, from 1.</param>
    public static int[] CampaignBest(PersonnelFile file, int act = 1) => [.. CasesOf(act).Select(entry => file.BestOf(entry.Id))];

    /// <summary>
    /// Where a case stands at a clearance for a file. The campaign's cases follow the ladder. The player's
    /// own levels are outside it: always open, and closed once finished at that clearance or a harder one.
    /// The rig is a bonus: sealed until the campaign has been finished, then as one of those is.
    /// </summary>
    public static CaseState StateOf(CaseEntry entry, int clearance, PersonnelFile file) => entry.Source == CaseSource.Campaign && !entry.Bonus
        ? CaseLadder.StateOf(CampaignBest(file, entry.Act), entry.Number - 1, clearance)
        : entry.Bonus && !Finished(file, entry.Act) ? CaseState.Sealed
        : file.BestOf(entry.Id) >= clearance ? CaseState.Closed : CaseState.Open;

    /// <summary>
    /// How far a file has got through an act's story: the clearance each of the fourteen is closed at, which
    /// hidden evidence is on file, and for a case closed without it, whether its level has it to find.
    /// </summary>
    public static StoryProgress StoryProgressOf(PersonnelFile file, LevelFiles? custom, int act = 1)
    {
        HashSet<int> found = [], placed = [];
        foreach (CaseEntry entry in CasesOf(act))
        {
            if (file.BestOf(entry.Id) == CaseLadder.Never || StoryBook.EvidenceItem(act, entry.Number) is not string item)
            {
                continue;
            }

            if (file.HasFound(entry.Id, item))
            {
                found.Add(entry.Number);
                placed.Add(entry.Number);
            }
            else if (LevelOf(entry, custom) is LevelDef level && level.Items.Any(thing => thing.Id == item))
            {
                placed.Add(entry.Number);
            }
        }

        return new StoryProgress { Best = CampaignBest(file, act), Evidence = found, Placed = placed };
    }

    /// <summary>
    /// A case's briefing and objectives, from its level if it has one: a built-in one's from its builder, the player's own from its file.
    /// </summary>
    public static MissionDef? MissionOf(CaseEntry entry, LevelFiles? custom) => LevelOf(entry, custom)?.Mission;

    /// <summary>A case's level, for the plan of the site in its dossier: a built-in one's from its builder, the player's own from its file.</summary>
    public static LevelDef? LevelOf(CaseEntry entry, LevelFiles? custom) => entry.Source switch
    {
        CaseSource.StandIn => (entry.Id == OldRigId ? OldRigLevel : RigLevel).Value,
        CaseSource.Campaign when entry.Level is string bay && Levels.TryGetValue(bay, out Lazy<LevelDef>? level) => level.Value,
        CaseSource.Custom when custom is not null && entry.Level is string name => custom.Load(name, []),
        _ => null,
    };

    /// <summary>
    /// The bay a built-in case is played in: a campaign level's own one-word name, the platform's, or the
    /// first rig's whole-rig bay. Null for a level of the player's own, which is loaded by name instead.
    /// </summary>
    public static string? BayOf(CaseEntry entry) => entry.Source switch
    {
        CaseSource.Campaign => entry.Level,
        CaseSource.StandIn => entry.Id == OldRigId ? "all" : PlatformRig.Bay,
        _ => null,
    };

    /// <summary>Every campaign level there is, of either act, by its one-word name: built when first asked for.</summary>
    private static readonly Dictionary<string, Lazy<LevelDef>> Levels = new()
    {
        [Barracks.Bay] = new(() => Barracks.Build()),
        [Train.Bay] = new(() => Train.Build()),
        [Vienna.Bay] = new(() => Vienna.Build()),
        [Safehouse.Bay] = new(() => Safehouse.Build()),
        [Embassy.Bay] = new(() => Embassy.Build()),
        [Archive.Bay] = new(() => Archive.Build()),
        [Shipyard.Bay] = new(() => Shipyard.Build()),
        [Jungle.Bay] = new(() => Jungle.Build()),
        [Prison.Bay] = new(() => Prison.Build()),
        [Workshop.Bay] = new(() => Workshop.Build()),
        [Summit.Bay] = new(() => Summit.Build()),
        [Tower.Bay] = new(() => Tower.Build()),
        [Freighter.Bay] = new(() => Freighter.Build()),
        [Caves.Bay] = new(() => Caves.Build()),
        [Lair.Bay] = new(() => Lair.Build()),
        [SilverSight.Sim.Levels.Countdown.Bay] = new(() => SilverSight.Sim.Levels.Countdown.Build()),
        [Siege.Bay] = new(() => Siege.Build()),
        [Streets.Bay] = new(() => Streets.Build()),
        [Raid.Bay] = new(() => Raid.Build()),
        [Chambers.Bay] = new(() => Chambers.Build()),
        [Subway.Bay] = new(() => Subway.Build()),
        [Trial.Bay] = new(() => Trial.Build()),
        [Quarry.Bay] = new(() => Quarry.Build()),
        [Mansion.Bay] = new(() => Mansion.Build()),
        [Underworks.Bay] = new(() => Underworks.Build()),
        [Airport.Bay] = new(() => Airport.Build()),
        [Plane.Bay] = new(() => Plane.Build()),
        [Retreat.Bay] = new(() => Retreat.Build()),
        [Escape.Bay] = new(() => Escape.Build()),
        [Fortress.Bay] = new(() => Fortress.Build()),
        [Surface.Bay] = new(() => Surface.Build()),
        [Haven.Bay] = new(() => Haven.Build()),
        [SilverSight.Sim.Levels.Rescue.Bay] = new(() => SilverSight.Sim.Levels.Rescue.Build()),
        [Carrier.Bay] = new(() => Carrier.Build()),
        [Factory.Bay] = new(() => Factory.Build()),
        [Command.Bay] = new(() => Command.Build()),
    };

    private static readonly Lazy<LevelDef> RigLevel = new(() => PlatformRig.Build());
    private static readonly Lazy<LevelDef> OldRigLevel = new(() => HalcyonRig.Build(out _, RigGuards.All));

    /// <summary>A campaign case. Its id is its number's unless one is given: an id is kept in save files and must never change.</summary>
    private static CaseEntry Case(int number, string title, string place, string? id = null) => new(id ?? $"case.{number:00}", CaseSource.Campaign, number, title, place);
}
