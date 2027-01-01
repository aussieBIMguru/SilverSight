namespace SilverSight.Sim.Achievements;

/// <summary>
/// Every achievement there is (R68): Gavin's list, in the order of the missions. What earns each one is in <see cref="AchievementWatch"/>,
/// but for those with no level of their own that are worked out from the personnel file (<c>DeskFeats</c> in the game).
/// </summary>
public static partial class AchievementBook
{
    /// <summary>The one for all the others.</summary>
    public const string Everything = "any.everything";

    private static readonly Dictionary<string, Achievement> ById = [];

    static AchievementBook()
    {
        All = [.. AnyMission, .. ActOne, .. ActTwo, .. ActThree];
        foreach (Achievement one in All)
        {
            ById.Add(one.Id, one);
        }
    }

    /// <summary>All of them: any mission's first, and then act by act.</summary>
    public static IReadOnlyList<Achievement> All { get; }

    /// <summary>The one with an id, or null.</summary>
    public static Achievement? Find(string id) => ById.GetValueOrDefault(id);

    private static IReadOnlyList<Achievement> AnyMission =>
    [
        Any(Everything, "TRUE SILVERSIGHT", "Earn every other achievement"),
        Any("any.hats", "HATRICK", "Shoot off three hats with three shots running"),
        Any("any.alarm", "LOW TECH", "Switch an alarm off by hand"),
        Any("any.cameras", "WATCH THIS", "Shoot out three cameras in one mission"),
        Any("any.accuracy", "PERFECT AIM", "Finish without a miss in ten shots or more. Lamps and cameras are not misses"),
        Any("any.silencer", "ALT FIRE", "Fit a silencer to a weapon that came without it"),
        Any("any.tanks", "FUEL FOR THOUGHT", "Bring down a helicopter by its side tanks"),
        Any("any.pilot", "GROUNDED", "Bring down a helicopter by its pilot"),
        Any("any.quiet", "QUIET AS A MOUSE", "Finish a mission with silenced shots only, and at least one of them"),
        Any("any.fast", "SPEED RUNNER", "Finish a mission in under half its target time"),
        Any("any.grenade", "BOOM GOES THE DYNAMITE", "Take out three enemies with one grenade"),
        Any("any.hostage", "WORKING FOR THE ENEMY", "Kill a hostage. By accident, one hopes", Reveal.Hidden),
        Any("any.code", "CHEAT CODES", "Find the code to a safe"),
        Any("any.dial", "TAP TAP TAP", "Crack a safe by its dial"),
        Any("any.fall", "JUMP MAN", "Die of a fall", Reveal.Hidden),
        Any("any.fingers", "BUTTER FINGERS", "Shoot the gun out of a guard's hand"),
    ];

    private static Achievement Any(string id, string name, string why, Reveal reveal = Reveal.Open) => new(id, 0, null, name, why, reveal);

    private static Achievement One(string level, string id, string name, string why, Reveal reveal = Reveal.Open) => new($"{level}.{id}", 1, level, name, why, reveal);

    private static Achievement Two(string level, string id, string name, string why, Reveal reveal = Reveal.Open) => new($"{level}.{id}", 2, level, name, why, reveal);

    private static Achievement Three(string level, string id, string name, string why, Reveal reveal = Reveal.Open) => new($"{level}.{id}", 3, level, name, why, reveal);

    private static Achievement OfAct(int act, string id, string name, string why) => new($"act{act}.{id}", act, null, name, why);
}
