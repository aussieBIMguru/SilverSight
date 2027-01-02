using static SilverSight.Sim.Achievements.Reveal;

namespace SilverSight.Sim.Achievements;

public static partial class AchievementBook
{
    /// <summary>Act Three's so far: each mission adds its own as it is built.</summary>
    private static IReadOnlyList<Achievement> ActThree =>
    [
        Three("carrier", "sleep", "SLEEPING ON THE JOB", "Put the man at the searchlight to sleep"),
        Three("carrier", "close", "CLOSE CALL", "Take off with less than a second of deck left", Titled),
        Three("carrier", "ocean", "PILOT, MY ASS", "Put the jet in the ocean", Titled),

        Three("factory", "item", "UNEXPECTED ITEM", "Set off one of the machines over the belt", Titled),
        Three("factory", "unarmed", "DON'T SHOOT, I'M UNARMED", "Finish without taking out anybody who carries no weapon"),
        Three("factory", "listening", "LISTENING IN", "Hear both conversations through without losing either"),

        Three("command", "timing", "COMEDIC TIMING", "Interrupt the training at an ironic moment"),
        Three("command", "bro", "GOT YOU BRO", "Don't miss any favours for Sparrow"),
        Three("command", "donk", "DONK", "Shoot off at least five helmets in one run"),

        OfAct(3, "badges", "THE FULL SET", "Earn every badge in Act Three, at any clearance and over any number of runs"),
        OfAct(3, "evidence", "PUZZLER", "Find the evidence in every case of Act Three, over any number of runs"),
        OfAct(3, "earth", "SAVING THE EARTH", "Close the last case of Act Three"),
        OfAct(3, "more", "YOU ARE A SUPER PLAYER", "Close Act Three's bonus file as a Covert Agent"),
        OfAct(3, "all", "TRUE ACTING", "Earn every achievement of Act Three"),
    ];
}
