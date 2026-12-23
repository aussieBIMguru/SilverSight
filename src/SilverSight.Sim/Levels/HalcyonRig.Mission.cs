using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>The crew held in the mess, by name: the mission's hostages.</summary>
    public static IReadOnlyList<string> Crew { get; } = ["crew.hand", "crew.engineer"];

    /// <summary>The helipad's three rooms: the way out.</summary>
    public static IReadOnlyList<string> HelipadRooms { get; } = ["deck.pad.a", "deck.pad.b", "deck.pad.c"];

    /// <summary>
    /// The rig as a mission (R12, BRIEF §14): the whole rig with everyone on it, two of the crew held in the
    /// mess, the rig's doctor in the control room, and a list of things to do that grows with the difficulty.
    /// It is the test of the mission loop, not a campaign mission: it has no story of its own.
    /// </summary>
    /// <remarks>
    /// Only the <c>all</c> bay has it. The other bays are for trying one thing in peace.
    /// </remarks>
    private static void BuildMission(LevelBuilder b, RigGuards who)
    {
        if (who != RigGuards.All)
        {
            return;
        }

        // Against the mess's east wall, facing the room. The guard in the corner holds the first of them.
        b.Person(Crew[0], "mess", new Vector3(5.3f, 0f, 1.2f), 90f, "crew", FigureRole.Hostage, captor: "guard.mess");
        b.Person(Crew[1], "mess", new Vector3(5.3f, 0f, 2.3f), 90f, "crew_woman", FigureRole.Hostage);
        b.Person("crew.doctor", "control", new Vector3(13.2f, 0f, -6.5f), 90f, "coat_woman", FigureRole.Civilian);

        b.Mission = new MissionDef("Halcyon Platform")
        {
            Briefing =
            [
                "Halcyon Platform went quiet two days ago. The men who took it are holding the crew in the mess, and have locked something away in the secure wing.",
                "Go in by the boat dock under the block. Copy the shipping files from the terminal in the wing's office, get the crew out, and be on the helipad when we come for you.",
                "The crew are oil men, not soldiers. If their guard sees you coming he will turn on them, and you will have a few seconds.",
            ],

            Place = "North Sea, off the shipping lanes",
            When = "0410 hours. Wind force six",

            // The stand-in has no story of its own, but the office still writes in its dossier, so the
            // dossier's layers can be seen. The voices are STORY's; nothing here is plot.
            Notes =
            [
                new DossierNote("hask", "The dock ladder is slick. Don't hurry it. Their man in the mess is jumpy: come at him from behind or not at all. H."),
                new DossierNote("marsh", "The Chief wants the files. I want the crew. Bring both and I shall overlook the expenses."),
                new DossierNote("quill", "Decoder, mark 2. Hold it to the lock and wait for the pip. Mark 1 also opened Pemberton's car. Unrelated, we think."),
            ],

            // A first guess: the bot's loud runs take four to six minutes.
            TargetSeconds = 480f,
            Objectives =
            [
                new ObjectiveDef("files", ObjectiveKind.Collect, "Copy the shipping files") { Targets = ["wing.files"] },
                new ObjectiveDef("crew", ObjectiveKind.Rescue, "Get the crew to the helipad"),
                new ObjectiveDef("unharmed", ObjectiveKind.Avoid, "Harm none of the crew") { Rule = AvoidRule.HarmCivilian },
                new ObjectiveDef("ledger", ObjectiveKind.Collect, "Take the ledger from the vault safe") { Targets = ["wing.ledger"], From = "secret" },
                new ObjectiveDef("generator", ObjectiveKind.Destroy, "Destroy the wing's generator") { Targets = ["wing.generator"], From = "secret" },
                new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Raise no alarm before the files are copied")
                {
                    Rule = AvoidRule.Alarm, Until = "files", From = "covert", Radio = "Files received. Make all the noise you like.",
                },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Reach the helipad") { Targets = [.. HelipadRooms] },
            ],
        };
    }
}
