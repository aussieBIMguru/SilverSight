using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The technicians' rooms (R34). Gavin: "scattered, one a stretch ... each locked in a side room". R30
// had them bolted in, which any hand opened, and each vanished where they stood once freed. Now each
// door has a padlock on the outside: the key is on one of that stretch's people, or a round knocks the
// lock off. Freed, each goes out of their door and to the nearest way out of the mountain there is: an
// emergency shaft off that stretch, a few paces from the door, where they are seen to go.
public static partial class Lair
{
    /// <summary>The padlocks on the four rooms, in the order of <see cref="Cells"/>.</summary>
    public static IReadOnlyList<string> CellLocks { get; } = ["cell.lock.tubes", "cell.lock.works.a", "cell.lock.works.b", "cell.lock.quarters"];

    /// <summary>The key each of those locks takes: one for each stretch (the works' two rooms share theirs).</summary>
    public static IReadOnlyList<string> CellKeys { get; } = ["lair.key.tubes", "lair.key.works", "lair.key.works", "lair.key.quarters"];

    /// <summary>Who has each stretch's key on him: tubes, works, quarters.</summary>
    public static IReadOnlyList<string> KeyHolders { get; } = ["side.a.3", "control.1", "q.corridor.1"];

    /// <summary>The emergency shafts the technicians leave by: one off each stretch.</summary>
    public static IReadOnlyList<string> WaysOut { get; } = ["wayout.tubes", "wayout.works", "wayout.quarters"];

    private static readonly DoorDef CellDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f, HoldSeconds: 0f, Locked: true);
    private static readonly Vector3 ExitLamp = new(0.3f, 1.1f, 0.45f);

    /// <summary>Hangs the padlock on a technician's door, on the outside.</summary>
    /// <param name="b">The level.</param>
    /// <param name="cell">Which room, as an index into <see cref="Cells"/>.</param>
    /// <param name="outside">The room the door opens off.</param>
    /// <param name="door">A point in plan on the doorway.</param>
    /// <param name="at">Where the lock is, on the wall beside the door.</param>
    private static void LockCell(LevelBuilder b, int cell, string outside, Vector2 door, Vector3 at) => b.Device(new DeviceDef
    {
        Id = CellLocks[cell], Room = outside, Position = at, Kind = DeviceKind.KeyLock, Key = CellKeys[cell], Door = door, ShotOpens = true,
    });

    /// <summary>
    /// An emergency shaft: an alcove off a wall with a hatch in its floor, a green lamp over it and a
    /// notice beside its doorway. Nobody but a freed technician has any use for it.
    /// </summary>
    /// <param name="b">The level.</param>
    /// <param name="stretch">Which stretch, as an index into <see cref="WaysOut"/>.</param>
    /// <param name="from">The room it opens off.</param>
    /// <param name="x0">Its west side.</param>
    /// <param name="z0">Its north side.</param>
    /// <param name="door">A point in plan on its doorway, in the wall between.</param>
    private static void BuildWayOut(LevelBuilder b, int stretch, string from, float x0, float z0, Vector2 door)
    {
        const float wide = 1.6f, deep = 1.4f;
        string id = b.Box(WaysOut[stretch], x0, z0, x0 + wide, z0 + deep, FloorY, 2.5f, Steel, InBase);
        b.Doorway(from, id, door, 1f, 2.1f, Frame);
        b.Prop(id + ".hatch", id, new Vector3(x0 + 0.35f, FloorY, z0 + 0.45f), new Vector3(x0 + wide - 0.35f, FloorY + 0.03f, z0 + deep - 0.1f), "hatch_steel", 0.9f);
        b.Prop(id + ".stripe", id, new Vector3(x0, 2.1f, z0 + deep - 0.04f), new Vector3(x0 + wide, 2.4f, z0 + deep), "hazard_stripes", 0.6f);
        b.BareLamp(id + ".lamp", id, new Vector3(x0 + wide / 2f, 2.2f, z0 + deep / 2f), ExitLamp, 4.5f);
    }
}
