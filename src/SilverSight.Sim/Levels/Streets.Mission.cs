using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 §2) and the rules the streets run by.
public static partial class Streets
{
    /// <summary>
    /// The ways off the street: where the side streets turn out of sight, and doors people know. A pad's
    /// id, where it is, and its room if it is indoors.
    /// </summary>
    private static readonly (string Id, float X, float Z, string? Room)[] WaysOff =
    [
        ("off.street.west", 12f, 31f, null), ("off.street.mid", 29f, 17.4f, null), ("off.street.shop", 45f, 6.6f, null), ("off.street.east", 60.6f, 13f, null),
        ("off.chemist", 60.2f, 34f, Chemist), ("off.arcade", 53.4f, 40.5f, Arcade), ("off.market.west", 26f, 60f, "market.west.end"), ("off.market.south", 51f, 65.5f, "market.south.end"),
        ("off.delivery", 88f, 38f, "bay.end"), ("off.square.west", 52f, 74f, null), ("off.square.east", 126f, 101f, null), ("off.square.north", 63f, 74f, null), ("off.square.block", 84f, 94.7f, null),
        ("off.square.south", 63.4f, 104.8f, null), ("off.hardware", 84f, 105f, Hardware), ("off.park.south", 94f, 177f, null), ("off.park.east", 124f, 163f, null), ("off.kitchen", 46f, 143f, Kitchen),
        ("off.lane.north", 50f, 131f, null), ("off.lane.west", 3.7f, 150f, null), ("off.lane.court", 27.5f, 150f, null),
    ];

    /// <summary>What Hask says the first time you hurt somebody who was only going to work. It is the one thing said after he has gone quiet.</summary>
    public const string HarmLine = "They were going to work, Eaglet. Not one more.";

    // Hask on the radio, and what is there to be noticed. He says nothing after the delivery yard, a street
    // before the logbook says why (ACT2_STORY, mission 2): evasive, and not one word of it false.
    private static readonly RadioCueDef[] Cues =
    [
        new("The cars are watched. Walk, like anyone who is late.") { Box = [-1f, -14f, 63f, 38.5f], NotBefore = 3f, WhileQuiet = true },
        new("There's a helicopter on a roof, the far side of the park.") { Box = [-1f, -14f, 63f, 38.5f], NotBefore = 4f },
        new("Two men by the news stand have folded their papers") { Box = [27f, 6f, 40f, 18.2f], Seen = true, WhileQuiet = true },
        new("The street's roped off. Go through the arcade.") { Box = [44f, 6f, 62f, 18.2f] },
        new("That van is theirs. There are two more. You have three charges.") { Box = [66f, 51f, 92.5f, 67.8f] },
        new("I shall be quiet from here. Keep going. You know where.") { Box = [84f, 63.5f, 92.5f, 71.5f] },
        new("There is a logbook on the seat of that van") { Box = [96f, 98f, 106f, 109.4f], Seen = true, UnlessTaken = Logbook },
        new("Padlocked. The keeper's key hangs in the bandstand") { Box = [55.9f, 154f, 63f, 164f], Seen = true, UnlessTaken = GateKey },
        new(HarmLine) { WhenHarmed = true },
    ];

    private static void BuildMission(City c)
    {
        foreach ((string id, float x, float z, string? room) in WaysOff)
        {
            if (room is null)
            {
                c.Pad(id, x, z);
            }
            else
            {
                c.Builder.Pad(id, room, new Vector3(x, 0f, z), 0f);
            }
        }

        c.Builder.Mission = new MissionDef("Streets")
        {
            Agent = "EAGLET",
            SignedBy = "E. Hask",
            SignedAs = "Chief",
            Place = "The city",
            When = "0740 hours. Rain",
            Briefing =
            [
                "The house is ours again, and no use to us. Everyone who came last night knows the way. You leave now, by the front door, with the file.",
                "There is a helicopter on a roof beyond the park. The roads are watched, so you walk. The pavements are full of people going to work, and they are to get there.",
                "Three grey vans have stood about the district since the spring. I should like there to be none.",
            ],
            Notes =
            [
                new DossierNote("quill", "By post, as I have moved. Four small round things. Stuns whoever it hits. Quite harmless. Pemberton says he remembers most of the weekend. Also three charges, which are not harmless. The detonator is the one with the trigger."),
                new DossierNote("marsh", "Typed at the Station Hotel, whose ribbon is a disgrace. If the street is shut the arcade cuts the corner. The chemist keeps something behind the counter for us, and the hardware shop has a back door. Nobody will charge you. O."),
            ],
            Loadout = [new LoadoutItem("crimson8") { FormLocked = true }, new LoadoutItem("krieg"), new LoadoutItem("stun_grenade", 4), new LoadoutItem("detonator")],
            StartHolstered = true,
            Crowd = new CrowdDef(),
            FleeTo = [.. WaysOff.Select(way => way.Id)],
            Pursuit = Pursuit(),
            Cues = Cues,
            Kit = [ItemKind.Charge, ItemKind.Charge, ItemKind.Charge],
            PartiesPressFrom = PursuitDef.Wave,

            // A first guess: eight minutes for someone who stops for the vans and does not stop to look.
            TargetSeconds = 480f,

            // They know you from the first street and never stop coming: nobody does this unseen, or without a shot.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
            Parties =
            [
                new PartyDef(StairWave) { Box = [BuildingWest, 91f, 8.5f, 99.8f], Heights = [-0.5f, 1.6f] },
                new PartyDef(UpperStairWave) { Box = [17.9f, 91f, BuildingEast, 99.8f], Heights = [OfficeY - 0.5f, OfficeY + 1.6f] },
            ],
            Breaches =
            [
                new BreachDef(WindowWave, [new BreachWay("pane.office.1", "land.office.1"), new BreachWay("pane.office.2", "land.office.2")])
                {
                    Box = [BuildingWest, FrontNorth, BuildingEast, FrontSouth], Heights = [OfficeY - 0.5f, OfficeY + 1.5f], Patient = true, RopesFrom = RoofY + Parapet,
                },
            ],
            Changes = [.. Vans.Select(van => new SceneChangeDef("vans") { WhenGone = van, Hides = van == Vans[1] ? [van + ".cab", van + ".dish", VanSeat] : [van + ".cab", van + ".dish"], Loses = van == Vans[1] ? [Logbook] : [], Ruins = [VanCharges[Array.IndexOf(Vans, van)]], LosesMessage = "WHATEVER WAS ON THE SEAT WENT WITH IT" })],
            Objectives =
            [
                new ObjectiveDef("vans", ObjectiveKind.Destroy, "Blow up the three comms vans") { Targets = Vans, From = FromSecret },
                new ObjectiveDef("bystanders", ObjectiveKind.Avoid, "Harm no more than two bystanders") { Rule = AvoidRule.CiviliansHurt, Allowed = [2, 2, 2] },
                new ObjectiveDef("nobody", ObjectiveKind.Avoid, "Harm no bystanders") { Rule = AvoidRule.HarmCivilian, From = "covert" },
                new ObjectiveDef("helipad", ObjectiveKind.Escape, "Reach the helipad") { Targets = [Helipad] },
            ],
        };
    }
}
