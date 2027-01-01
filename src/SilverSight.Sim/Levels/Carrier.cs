using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// CARRIER, Act Three's first mission (<c>ai/rounds/R66_CARRIER.md</c>). Only its folder so far (R65): the words
/// that can be read at the desk. The level, and the objectives' real targets, come with its own round.
/// </summary>
public static class Carrier
{
    /// <summary>The level's one-word name.</summary>
    public const string Bay = "carrier";

    /// <summary>The folder: Eagle's note to Sparrow, and what the others have put in with it. A draft for Gavin.</summary>
    public static MissionDef Folder { get; } = new("Carrier")
    {
        Agent = "SPARROW",
        OrdersFrom = "eagle",
        SignedBy = "Eagle",
        SignedAs = string.Empty,
        Place = "At sea",
        When = "0215 hours",
        Briefing =
        [
            "There's a stealth jet on this carrier that isn't the Navy's. The Meridian hid it among theirs. It seats two. So do we.",
            "You go up the anchor chain and through the decks. I'm after the codes to the hangar, so you won't see me. Call, and I'll break something.",
            "The crew are only doing their jobs. Darts, please. Meet me up top.",
        ],
        Notes =
        [
            new DossierNote("sparrow", "Read. I notice that \"I'll break something\" is the whole of your half of the plan. Don't be late."),
            new DossierNote("hask", "I have not seen this. Had I seen it, I should say that every sailor aboard is to wake up in the morning. H."),
            new DossierNote("quill", "The Lullaby puts people to sleep, and the Mockingbird tells them to go and look somewhere else. It needs a rest between calls. Plug me in when you find a computer. I have never done a ship!"),
            new DossierNote("marsh", "Neither of you exists this month, so nobody has signed for any of it. O."),
        ],
        Loadout = [new LoadoutItem("lullaby"), new LoadoutItem("mockingbird")],
        Objectives =
        [
            new ObjectiveDef("aboard", ObjectiveKind.Reach, "Get aboard by the anchor chain"),
            new ObjectiveDef("papers", ObjectiveKind.Collect, "Find what the ship has on the Meridian"),
            new ObjectiveDef("hack", ObjectiveKind.Use, "Give Quill a way in to the ship's computer"),
            new ObjectiveDef("deck", ObjectiveKind.Reach, "Meet Eagle on the flight deck"),
            new ObjectiveDef("jet", ObjectiveKind.Board, "Take the jet"),
            new ObjectiveDef("crew", ObjectiveKind.Avoid, "Spare the crew") { Rule = AvoidRule.GuardDeaths },
            new ObjectiveDef("alarm", ObjectiveKind.Avoid, "Raise no alarm before the deck") { Rule = AvoidRule.Alarm, From = "secret", Until = "deck" },
        ],
    };
}
