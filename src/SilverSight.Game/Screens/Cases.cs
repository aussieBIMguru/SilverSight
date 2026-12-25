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
    /// <summary>A level made in the designer.</summary>
    Custom,
    /// <summary>Not a case at all: the story so far, as a folder of its own on the desk (R22).</summary>
    Story,
}

/// <summary>One folder on the desk.</summary>
/// <param name="Id">What the save file keeps it under.</param>
/// <param name="Source">Where its level comes from.</param>
/// <param name="Number">Its case number in the campaign, from 1; 0 for anything else.</param>
/// <param name="Title">Its name.</param>
/// <param name="Place">A line about where it is.</param>
/// <param name="Level">A designer level's name; or a campaign level's once it is built, else null.</param>
public sealed record CaseEntry(string Id, CaseSource Source, int Number, string Title, string Place, string? Level = null)
{
    /// <summary>True if there is a level to play.</summary>
    public bool Built => Source != CaseSource.Campaign || Level is not null;
}

/// <summary>
/// The cases there are (R14): the campaign's fourteen by the names in CAMPAIGN.md, built or not, so the desk
/// already has the shape of the game; the rig as a stand-in; and designer levels that have a mission.
/// </summary>
public static class Cases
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
    /// The whole desk: the fourteen, the rig, the story, then every designer level that has a mission. The
    /// first rig is no longer on it; it is still a case (<see cref="OldRig"/>) and still a bay.
    /// </summary>
    /// <param name="custom">The designer's levels, or null to leave them out.</param>
    public static List<CaseEntry> All(LevelFiles? custom)
    {
        List<CaseEntry> all = [.. Campaign, Rig, Story];
        foreach (string name in custom?.Names() ?? [])
        {
            if (custom!.Load(name, []) is { Mission: MissionDef mission })
            {
                all.Add(new CaseEntry("custom." + name, CaseSource.Custom, 0, mission.Title, "Made in the designer", name));
            }
        }

        return all;
    }

    /// <summary>For each campaign case in order, the hardest clearance a file has closed it at: what the ladder is worked out from.</summary>
    public static int[] CampaignBest(PersonnelFile file) => [.. Campaign.Select(entry => file.BestOf(entry.Id))];

    /// <summary>
    /// Where a case stands at a clearance for a file. The campaign's cases follow the ladder. Designer
    /// levels are outside it: always open, and closed once finished at that clearance or a harder one.
    /// The rig is a bonus: sealed until the campaign has been finished, then as a designer level is.
    /// </summary>
    public static CaseState StateOf(CaseEntry entry, int clearance, PersonnelFile file) => entry.Source == CaseSource.Campaign
        ? CaseLadder.StateOf(CampaignBest(file), entry.Number - 1, clearance)
        : entry.Id == RigId && !CampaignFinished(file) ? CaseState.Sealed
        : file.BestOf(entry.Id) >= clearance ? CaseState.Closed : CaseState.Open;

    /// <summary>
    /// How far a file has got through the story: the clearance each of the fourteen is closed at, which
    /// hidden evidence is on file, and for a case closed without it, whether its level has it to find.
    /// </summary>
    public static StoryProgress StoryProgressOf(PersonnelFile file, LevelFiles? custom)
    {
        HashSet<int> found = [], placed = [];
        foreach (CaseEntry entry in Campaign)
        {
            if (file.BestOf(entry.Id) == CaseLadder.Never || StoryBook.EvidenceItem(entry.Number) is not string item)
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

        return new StoryProgress { Best = CampaignBest(file), Evidence = found, Placed = placed };
    }

    /// <summary>A case's briefing and objectives, if it has a level: the rig's from its builder, a designer level's from its file.</summary>
    public static MissionDef? MissionOf(CaseEntry entry, LevelFiles? custom) => entry.Source switch
    {
        CaseSource.StandIn => (entry.Id == OldRigId ? OldRigLevel : RigLevel).Value.Mission,
        CaseSource.Campaign when entry.Level == Barracks.Bay => BarracksLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Train.Bay => TrainLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Vienna.Bay => ViennaLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Safehouse.Bay => SafehouseLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Embassy.Bay => EmbassyLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Archive.Bay => ArchiveLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Jungle.Bay => JungleLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Prison.Bay => PrisonLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Summit.Bay => SummitLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Caves.Bay => CavesLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Shipyard.Bay => ShipyardLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Tower.Bay => TowerLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Workshop.Bay => WorkshopLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Freighter.Bay => FreighterLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == Lair.Bay => LairLevel.Value.Mission,
        CaseSource.Campaign when entry.Level == SilverSight.Sim.Levels.Countdown.Bay => CountdownLevel.Value.Mission,
        CaseSource.Custom when custom is not null && entry.Level is string name => custom.Load(name, []) is LevelDef level ? level.Mission : null,
        _ => null,
    };

    /// <summary>A case's level, for the plan of the site in its dossier: the rig's from its builder, a designer level's from its file.</summary>
    public static LevelDef? LevelOf(CaseEntry entry, LevelFiles? custom) => entry.Source switch
    {
        CaseSource.StandIn => (entry.Id == OldRigId ? OldRigLevel : RigLevel).Value,
        CaseSource.Campaign when entry.Level == Barracks.Bay => BarracksLevel.Value,
        CaseSource.Campaign when entry.Level == Train.Bay => TrainLevel.Value,
        CaseSource.Campaign when entry.Level == Vienna.Bay => ViennaLevel.Value,
        CaseSource.Campaign when entry.Level == Safehouse.Bay => SafehouseLevel.Value,
        CaseSource.Campaign when entry.Level == Embassy.Bay => EmbassyLevel.Value,
        CaseSource.Campaign when entry.Level == Archive.Bay => ArchiveLevel.Value,
        CaseSource.Campaign when entry.Level == Jungle.Bay => JungleLevel.Value,
        CaseSource.Campaign when entry.Level == Prison.Bay => PrisonLevel.Value,
        CaseSource.Campaign when entry.Level == Summit.Bay => SummitLevel.Value,
        CaseSource.Campaign when entry.Level == Caves.Bay => CavesLevel.Value,
        CaseSource.Campaign when entry.Level == Shipyard.Bay => ShipyardLevel.Value,
        CaseSource.Campaign when entry.Level == Tower.Bay => TowerLevel.Value,
        CaseSource.Campaign when entry.Level == Workshop.Bay => WorkshopLevel.Value,
        CaseSource.Campaign when entry.Level == Freighter.Bay => FreighterLevel.Value,
        CaseSource.Campaign when entry.Level == Lair.Bay => LairLevel.Value,
        CaseSource.Campaign when entry.Level == SilverSight.Sim.Levels.Countdown.Bay => CountdownLevel.Value,
        CaseSource.Custom when custom is not null && entry.Level is string name => custom.Load(name, []),
        _ => null,
    };

    /// <summary>
    /// The bay a built-in case is played in: a campaign level's own one-word name, the platform's, or the
    /// first rig's whole-rig bay. Null for a designer level, which is loaded by name instead.
    /// </summary>
    public static string? BayOf(CaseEntry entry) => entry.Source switch
    {
        CaseSource.Campaign => entry.Level,
        CaseSource.StandIn => entry.Id == OldRigId ? "all" : PlatformRig.Bay,
        _ => null,
    };

    private static readonly Lazy<LevelDef> BarracksLevel = new(() => Barracks.Build());
    private static readonly Lazy<LevelDef> TrainLevel = new(() => Train.Build());
    private static readonly Lazy<LevelDef> ViennaLevel = new(() => Vienna.Build());
    private static readonly Lazy<LevelDef> SafehouseLevel = new(() => Safehouse.Build());
    private static readonly Lazy<LevelDef> EmbassyLevel = new(() => Embassy.Build());
    private static readonly Lazy<LevelDef> ArchiveLevel = new(() => Archive.Build());
    private static readonly Lazy<LevelDef> JungleLevel = new(() => Jungle.Build());
    private static readonly Lazy<LevelDef> PrisonLevel = new(() => Prison.Build());
    private static readonly Lazy<LevelDef> SummitLevel = new(() => Summit.Build());
    private static readonly Lazy<LevelDef> CavesLevel = new(() => Caves.Build());
    private static readonly Lazy<LevelDef> ShipyardLevel = new(() => Shipyard.Build());
    private static readonly Lazy<LevelDef> TowerLevel = new(() => Tower.Build());
    private static readonly Lazy<LevelDef> WorkshopLevel = new(() => Workshop.Build());
    private static readonly Lazy<LevelDef> FreighterLevel = new(() => Freighter.Build());
    private static readonly Lazy<LevelDef> LairLevel = new(() => Lair.Build());
    private static readonly Lazy<LevelDef> CountdownLevel = new(() => SilverSight.Sim.Levels.Countdown.Build());

    private static readonly Lazy<LevelDef> RigLevel = new(() => PlatformRig.Build());
    private static readonly Lazy<LevelDef> OldRigLevel = new(() => HalcyonRig.Build(out _, RigGuards.All));

    /// <summary>A campaign case. Its id is its number's unless one is given: an id is kept in save files and must never change.</summary>
    private static CaseEntry Case(int number, string title, string place, string? id = null) => new(id ?? $"case.{number:00}", CaseSource.Campaign, number, title, place);
}
