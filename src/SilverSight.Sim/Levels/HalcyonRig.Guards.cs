using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>Who is on the rig, besides the dummies in the drill room.</summary>
public enum RigGuards
{
    /// <summary>Nobody: for the bays that are about something else.</summary>
    None,
    /// <summary>The garrison on its posts and patrols, with two waves in the barracks: the <c>guards</c> bay.</summary>
    Garrison,
    /// <summary>Four soldiers and an officer on the deck, facing the door: the <c>ambush</c> bay.</summary>
    Ambush,
    /// <summary>Two guards in the secure wing, each with a keycard on him: the <c>devices</c> bay.</summary>
    Wing,
    /// <summary>The garrison and the wing's two together, with the waves in the barracks: the <c>all</c> bay, the whole rig at once.</summary>
    All,
}

public static partial class HalcyonRig
{
    /// <summary>
    /// The drill room, north of the storeroom: the <c>dummy</c> bay. A row of guards who see and hear
    /// nothing, to shoot, strike and watch react: four soldiers and two officers standing, one of them with
    /// his back to a wall, and a soldier who paces the far end.
    /// </summary>
    private static void BuildDummyBay(LevelBuilder b)
    {
        const float south = -8.6f, north = -16.6f;
        string hall = b.Box("dummy.hall", 0f, north, 14f, south, 0f, 3.2f, Interior with { Floor = "concrete_floor" },
            r => r with { Ambient = new Vector3(0.17f, 0.17f, 0.18f) });
        b.Doorway("store", hall, new Vector2(4f, -8.45f), 1.2f, 2.1f, Frame, SlidingDoor);

        for (float x = 2.5f; x <= 11.5f; x += 4.5f)
        {
            b.Lamp($"dummy.lamp.{x:0}", hall, new Vector3(x, 3.05f, -12.6f), CoolLamp, 8f);
        }

        // The row: they face the door. The last stands hard against the north wall, for the fall that slides down it.
        GuardDef soldier = new(GuardKind.Soldier, Dummy: true);
        GuardDef officer = new(GuardKind.Officer, Dummy: true);
        b.Guard("dummy.soldier.1", hall, new Vector3(2f, 0f, -13.5f), 180f, soldier);
        b.Guard("dummy.officer.1", hall, new Vector3(4f, 0f, -13.5f), 180f, officer);
        b.Guard("dummy.soldier.2", hall, new Vector3(6f, 0f, -13.5f), 180f, soldier);
        b.Guard("dummy.soldier.3", hall, new Vector3(8f, 0f, -13.5f), 180f, soldier);
        b.Guard("dummy.officer.2", hall, new Vector3(10f, 0f, -13.5f), 180f, officer);
        b.Guard("dummy.soldier.wall", hall, new Vector3(12f, 0f, -16.2f), 180f, soldier);

        // A crate to walk round, and a pacer who goes up and down behind the row, past it.
        b.Prop("dummy.crate", hall, new Vector3(6.4f, 0f, -15.9f), new Vector3(7.6f, 1f, -14.9f), "crate_wood");
        b.Pad("dummy.pace.west", hall, new Vector3(1.2f, 0f, -15.4f), -90f);
        b.Pad("dummy.pace.east", hall, new Vector3(10.6f, 0f, -15.4f), 90f);
        b.Guard("dummy.pacer", hall, new Vector3(1.2f, 0f, -15.4f), -90f,
            new GuardDef(GuardKind.Soldier, ["dummy.pace.west", "dummy.pace.east"], Dummy: true));

        b.Pad("bay.dummy", hall, new Vector3(7f, 0f, -9.6f), 0f);
    }

    /// <summary>
    /// The rig's garrison: the <c>guards</c> bay. Eleven guards on posts and patrols through the block, the
    /// drill hall, the deck and the helipad, with two alarm buttons. The player starts in the storeroom,
    /// behind a shut door, with the helipad as somewhere to get to.
    /// </summary>
    private static void BuildGarrison(LevelBuilder b, RigGuards who)
    {
        const float padY = 1.2f, pumpY = -3.2f;

        // The barracks, west of the drill hall behind a shut door: where an alarm's waves wait.
        string barracks = b.Box("barracks", -21.6f, -1.2f, -14.6f, 4.8f, 0f, 3f, Interior, r => r with { Ambient = new Vector3(0.14f, 0.13f, 0.12f) });
        b.Doorway("move.hall", barracks, new Vector2(-14.45f, 2f), 1.2f, 2.1f, Frame, SlidingDoor);
        b.Lamp("barracks.1", barracks, new Vector3(-18.1f, 2.85f, 1.8f), WarmLamp, 7f);
        b.Pad("bay.ambush", "deck.1", new Vector3(15.7f, 0f, -1f), -90f);

        // Posts. A pad's facing is the way a guard stands when he stops there.
        b.Pad("post.corridor.west", "corridor", new Vector3(1.4f, 0f, -1f), -90f);
        b.Pad("post.corridor.east", "corridor", new Vector3(12.4f, 0f, -1.1f), 90f);
        b.Pad("post.control.a", "control", new Vector3(11.9f, 0f, -3.5f), 90f);
        b.Pad("post.control.b", "control", new Vector3(10.4f, 0f, -3.5f), -90f);
        b.Pad("post.mess.door", "mess", new Vector3(3f, 0f, 1.5f), 180f);
        b.Pad("post.mess.corner", "mess", new Vector3(0.9f, 0f, 4.5f), -90f);
        b.Pad("post.stairs", "stairs.top", new Vector3(7.8f, 0f, 0.8f), 0f);
        b.Pad("post.pump", "pump", new Vector3(3f, pumpY, 3.9f), 0f);
        b.Pad("post.hall.east", "move.hall", new Vector3(-2.5f, 0f, 2f), 90f);
        b.Pad("post.hall.west", "move.hall", new Vector3(-12.6f, 0f, 1.2f), -90f);
        b.Pad("post.gantry", "move.gantry", new Vector3(-10f, 1.5f, -7.5f), 180f);
        b.Pad("post.deck.door", "deck.1", new Vector3(16.6f, 0f, -2.6f), -90f);
        b.Pad("post.deck.north", "deck.2", new Vector3(26f, 0f, -7.4f), 0f);
        b.Pad("post.deck.east", "deck.6", new Vector3(35f, 0f, 6f), -90f);
        b.Pad("post.deck.south", "deck.4", new Vector3(21.6f, 0f, 8.6f), 180f);
        b.Pad("post.deck.rail", "deck.5", new Vector3(29.6f, 0f, 9.1f), 180f);
        b.Pad("post.deck.store", "deck.4", new Vector3(16f, 0f, 2.2f), 90f);
        b.Pad("post.deck.cargo", "deck.4", new Vector3(21.4f, 0f, 2.6f), -90f);
        b.Pad("post.pad", "deck.pad.a", new Vector3(35.5f, padY, -4f), 90f);
        b.Pad("post.pad.edge", "deck.pad.a", new Vector3(36.8f, padY, -8.6f), 0f);

        b.Pad("bay.guards", "store", new Vector3(1.4f, 0f, -4.2f), -90f);
        BuildAlarm(b);
        if (who is RigGuards.None or RigGuards.Wing)
        {
            return;
        }

        if (who == RigGuards.Ambush)
        {
            // The set piece for a fight: four soldiers and an officer spread across the deck, facing the
            // block's door, which is where the player comes out.
            b.Guard("ambush.soldier.1", "deck.2", new Vector3(24.5f, 0f, -6.5f), 90f, new GuardDef());
            b.Guard("ambush.soldier.2", "deck.5", new Vector3(26.5f, 0f, 2.2f), 90f, new GuardDef());
            b.Guard("ambush.soldier.3", "deck.4", new Vector3(21.3f, 0f, 6.6f), 110f, new GuardDef());
            b.Guard("ambush.soldier.4", "deck.2", new Vector3(29.4f, 0f, -2.4f), 90f, new GuardDef());
            b.Guard("ambush.officer", "deck.5", new Vector3(28.6f, 0f, 8.4f), 100f, new GuardDef(GuardKind.Officer));
            return;
        }

        // Two waves of three wait in the barracks for the alarm.
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = new(-20.6f + i % 3 * 2.2f, 0f, 0.4f + i / 3 * 2.6f);
            b.Guard($"reserve.{i + 1}", barracks, at, -90f, new GuardDef(Wave: 1 + i / 3));
        }

        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);

        // The block: one walks the corridor; two talk in the control room, and one of them wanders off to the
        // mess and back; one stands in the mess; one goes up and down the stairs to the pump room.
        b.Guard("guard.corridor", "corridor", new Vector3(12.4f, 0f, -1.1f), 90f, Soldier("post.corridor.east", "post.corridor.west"));
        b.Guard("guard.control", "control", new Vector3(11.9f, 0f, -3.5f), 90f, Soldier("post.control.a") with { ChatsWith = "guard.wanderer" });
        b.Guard("guard.wanderer", "control", new Vector3(10.4f, 0f, -3.5f), -90f, Soldier("post.control.b", "post.mess.door") with { ChatsWith = "guard.control" });
        b.Guard("guard.mess", "mess", new Vector3(0.9f, 0f, 4.5f), -90f, Soldier("post.mess.corner"));
        b.Guard("guard.stairs", "stairs.top", new Vector3(7.8f, 0f, 0.8f), 0f, Soldier("post.stairs", "post.pump"));

        // The drill hall: one man, the floor and the gantry.
        b.Guard("guard.hall", "move.hall", new Vector3(-12.6f, 0f, 1.2f), -90f, Soldier("post.hall.west", "post.gantry", "post.hall.east"));

        // The deck: two walk it in opposite directions, one watches the sea, one keeps to the cargo.
        b.Guard("guard.deck.one", "deck.2", new Vector3(26f, 0f, -7.4f), 0f,
            Soldier("post.deck.north", "post.deck.east", "post.deck.south", "post.deck.door"));
        b.Guard("guard.deck.two", "deck.4", new Vector3(21.6f, 0f, 8.6f), 180f,
            Soldier("post.deck.south", "post.deck.east", "post.deck.north", "post.deck.door") with { ChatsWith = "guard.deck.one" });
        b.Guard("guard.rail", "deck.5", new Vector3(29.6f, 0f, 9.1f), 180f, Soldier("post.deck.rail"));
        b.Guard("guard.cargo", "deck.4", new Vector3(16f, 0f, 2.2f), 90f, Soldier("post.deck.store", "post.deck.cargo"));

        // The officer keeps the helipad.
        b.Guard("guard.officer", "deck.pad.a", new Vector3(35.5f, padY, -4f), 90f,
            new GuardDef(GuardKind.Officer, ["post.pad", "post.pad.edge"]));
    }

    /// <summary>The rig's alarm: two buttons and the beacons that turn while it rings.</summary>
    private static void BuildAlarm(LevelBuilder b)
    {
        // Alarm buttons: inside by the blast door, and outside on the block wall.
        b.Button("alarm.corridor", "corridor", new Vector3(13.97f, 1.3f, -0.2f), ButtonAction.Alarm, "button_hurt");
        b.Button("alarm.deck", "deck.4", new Vector3(14.33f, 1.3f, 3.4f), ButtonAction.Alarm, "button_hurt");

        // Red beacons that turn only while the alarm is on: one in the corridor, one over the deck.
        foreach ((string id, string room, Vector3 at, float range) in new[]
        {
            ("alarm.beacon.corridor", "corridor", new Vector3(9.5f, 2.4f, -1f), 9f),
            ("alarm.beacon.deck", "deck.1", new Vector3(15.2f, 3.4f, -4.2f), 16f),
        })
        {
            b.MovingLight(new MovingLightDef
            {
                Id = id,
                Room = room,
                Position = at,
                Kind = MovingLightKind.Spin,
                Colour = new Vector3(1.6f, 0.18f, 0.1f),
                Range = range,
                ConeDegrees = 80f,
                PitchDegrees = -24f,
                PeriodSeconds = 1.5f,
                OnAlarm = true,
            });
        }
    }
}
