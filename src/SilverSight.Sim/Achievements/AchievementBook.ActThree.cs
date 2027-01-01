using static SilverSight.Sim.Achievements.Reveal;

namespace SilverSight.Sim.Achievements;

public static partial class AchievementBook
{
    /// <summary>Act Three's so far: each mission adds its own as it is built (FACTORY's are still to come from Gavin).</summary>
    private static IReadOnlyList<Achievement> ActThree =>
    [
        Three("carrier", "sleep", "SLEEPING ON THE JOB", "Put the man at the searchlight to sleep"),
        Three("carrier", "close", "CLOSE CALL", "Take off with less than a second of deck left", Titled),
        Three("carrier", "ocean", "PILOT, MY ASS", "Put the jet in the ocean", Titled),

        OfAct(3, "badges", "THE FULL SET", "Earn every badge in Act Three, at any clearance and over any number of runs"),
        OfAct(3, "earth", "SAVING THE EARTH", "Close the last case of Act Three"),
        OfAct(3, "more", "YOU ARE A SUPER PLAYER", "Close Act Three's bonus file as a Covert Agent"),
        OfAct(3, "all", "TRUE ACTING", "Earn every achievement of Act Three"),
    ];
}
