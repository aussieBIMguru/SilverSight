using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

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
}
