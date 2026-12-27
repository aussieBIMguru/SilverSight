using System.Numerics;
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
        ("off.square.south", 63.4f, 104.8f, null), ("off.hardware", 95f, 111f, Hardware), ("off.park.south", 94f, 177f, null), ("off.park.east", 124f, 163f, null), ("off.kitchen", 46f, 143f, Kitchen),
        ("off.lane.north", 50f, 131f, null), ("off.lane.west", 3.7f, 150f, null), ("off.lane.court", 27.5f, 150f, null),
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
            Place = "The city",
            When = "0740 hours. Rain",
            Loadout = [new LoadoutItem("crimson8") { FormLocked = true }, new LoadoutItem("krieg"), new LoadoutItem("stun_grenade", 4), new LoadoutItem("detonator")],
            StartHolstered = true,
            Crowd = new CrowdDef(),
            FleeTo = [.. WaysOff.Select(way => way.Id)],
            Objectives = [new ObjectiveDef("helipad", ObjectiveKind.Escape, "Reach the helipad") { Targets = [Helipad] }],
        };
    }
}
