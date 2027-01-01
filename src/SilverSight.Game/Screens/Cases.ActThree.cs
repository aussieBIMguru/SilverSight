using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

// Act Three's cases (ACT3.md §2): sixteen in three parts, a bonus and a story. None has a level yet. A case
// whose brief has been given may have a folder before it has a level: it can be read, and not started.
public static partial class Cases
{
    /// <summary>
    /// Whether Act Three is for everyone. Until it is finished only a development build shows it, as Act Two
    /// was kept; <c>--act-three</c> shows it in any copy.
    /// </summary>
    public static bool ActThreeReady =>
#if DEBUG
        true;
#else
        false;
#endif

    /// <summary>Act Three's bonus file, sealed until its last case is closed.</summary>
    public const string ErrandId = "act3.errand";

    private const string Sparrow = "SPARROW", Eagle = "EAGLE";

    /// <summary>
    /// Act Three, in order. Ids are names and never numbers, as Act Two's are. A place on the map is given only
    /// where the plan says where a case is; the rest wait for their briefs.
    /// </summary>
    public static IReadOnlyList<CaseEntry> ActThree { get; } =
    [
        Third(1, "Carrier", "A flight deck at sea, by night", Sparrow) with { Fix = new MapFix(-38f, 42f) },
        Third(2, "Factory", "A works in the Chilean desert", Sparrow) with { Fix = new MapFix(-69f, -23f) },
        Third(3, "Command", "The same works, by the front", Eagle) with { Fix = new MapFix(-69f, -23f) },
        Third(4, "Hotel", "A tower hotel in China", Sparrow) with { Fix = new MapFix(121f, 31f) },
        Third(5, "Village", "A mountain village in China", Eagle) with { Fix = new MapFix(103f, 27f) },
        Third(6, "Casino", "America, after midnight", Sparrow) with { Fix = new MapFix(-115f, 36f) },
        Third(7, "Canyon", "America, in the open", Eagle) with { Fix = new MapFix(-109f, 39f) },
        Third(8, "River", "London, by water", Sparrow) with { Fix = new MapFix(0f, 51f) },
        Third(9, "Depths", "Under the Indian Ocean", Eagle) with { Fix = new MapFix(78f, -28f) },
        Third(10, "Temple", "Japan, in silence", Sparrow) with { Fix = new MapFix(136f, 35f) },
        Third(11, "Castle", "Japan, over the rooftops", Eagle) with { Fix = new MapFix(133f, 34f) },
        Third(12, "Complex", "Rows of machines in Shenzhen", Sparrow) with { Fix = new MapFix(114f, 23f) },
        Third(13, "Den", "Tokyo, below the street", Eagle) with { Fix = new MapFix(140f, 36f) },
        Third(14, "Breakout", "A prison in Siberia", Sparrow) with { Fix = new MapFix(110f, 63f) },
        Third(15, "Launch", "Gantries in the Gobi, and a clock", Eagle) with { Fix = new MapFix(100f, 41f) },
        Third(16, "Helios", "Up", Sparrow),
    ];

    /// <summary>Act Three's bonus file: after everything, one small job for Quill.</summary>
    public static CaseEntry Errand { get; } = new(ErrandId, CaseSource.Campaign, 0, "Errand", "Quill needs one part") { Act = 3, Agent = "PEMBERTON", Partner = "QUILL" };

    /// <summary>Act Three's story so far: a folder that is read, not played.</summary>
    public static CaseEntry StoryThree { get; } = new("act3.story", CaseSource.Story, 0, "The Story", "What is known so far") { Act = 3 };

    /// <summary>The last case of each of Act Three's parts, and what the part is called.</summary>
    private static readonly (int Last, string Number, string Name)[] Parts = [(3, "PART ONE", "HUNTED"), (11, "PART TWO", "CAT AND MOUSE"), (16, "PART THREE", "THE CURTAIN")];

    /// <summary>The part of its act a case is in: its number, and its name, which a sealed case does not give. Null for a case in no part.</summary>
    public static (string Number, string Name)? PartOf(CaseEntry entry)
    {
        if (entry.Act != 3 || entry.Number == 0)
        {
            return null;
        }

        (_, string number, string name) = Parts.First(part => entry.Number <= part.Last);
        return (number, name);
    }

    /// <summary>The folders written before there is a level to play, by case: to be read at the desk, and no more.</summary>
    private static readonly Dictionary<string, MissionDef> Drafts = new() { ["act3.carrier"] = Carrier.Folder };

    private static CaseEntry Third(int number, string title, string place, string agent) =>
        new("act3." + title.ToLowerInvariant(), CaseSource.Campaign, number, title, place) { Act = 3, Agent = agent, Partner = agent == Sparrow ? Eagle : Sparrow };
}
