using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the platform's rooms somebody's (the two hostile reviews of 24 Dec 2026, after Gavin's "does
// this look convincing for this setting" and "does this look sparse/underdetailed"). Nothing here changes
// his map: no room, door, beat or objective moves.
//
// Scenery is NOT "only looked at" indoors, which is what the first pass believed: a piece of scenery is
// solid to a body in the room it is listed under (a strip painted on the stair's top tread stopped the
// player two steps short of the hub). So in a room, scenery is only ever one of three things: lying on a
// solid prop (a mattress on a bunk, a mug on a table), fixed to a wall above the floor (a board, a pipe
// run), or flat on the floor and a finger thick. Anything that stands on the floor is a prop, placed
// against a wall and clear of every door, post and beat. PlatformRouteTests walks the level to prove it.
public static partial class PlatformRig
{
    private static readonly Vector3 DimLamp = new(0.5f, 0.62f, 0.4f);

    /// <summary>
    /// A bunk: a steel frame you walk into, with a mattress and a pillow lying on it. With
    /// <paramref name="upper"/>, a second tier over it on four posts. It stands on the main level's
    /// floor, its pillows at its low end.
    /// </summary>
    private static void Bed(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1, bool upper = false)
    {
        b.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x1, 0.34f, z1), "hull_plate", 1.2f);
        bool alongX = x1 - x0 > z1 - z0;
        void Bedding(string tier, float y)
        {
            b.Scenery($"{id}.mattress{tier}", room, new Vector3(x0 + 0.04f, y, z0 + 0.04f), new Vector3(x1 - 0.04f, y + 0.16f, z1 - 0.04f), "cloth_grey", 1f);
            b.Scenery(
                $"{id}.pillow{tier}", room, new Vector3(x0 + 0.1f, y + 0.16f, z0 + 0.1f),
                alongX ? new Vector3(x0 + 0.55f, y + 0.24f, z1 - 0.1f) : new Vector3(x1 - 0.1f, y + 0.24f, z0 + 0.55f), "cloth_white", 0.6f);
        }

        Bedding(string.Empty, 0.34f);
        if (!upper)
        {
            return;
        }

        // The upper tier: a frame at shoulder height on a post at each corner, and its own bedding.
        const float tierY = 1.3f;
        foreach ((float x, float z) in new[] { (x0, z0), (x1 - 0.07f, z0), (x0, z1 - 0.07f), (x1 - 0.07f, z1 - 0.07f) })
        {
            b.Scenery($"{id}.post.{x:0.00}.{z:0.00}", room, new Vector3(x, 0.34f, z), new Vector3(x + 0.07f, tierY + 0.5f, z + 0.07f), "gun_steel", 0.5f);
        }

        b.Scenery(id + ".upper", room, new Vector3(x0, tierY, z0), new Vector3(x1, tierY + 0.08f, z1), "hull_plate", 1.2f);
        Bedding(".upper", tierY + 0.08f);
    }

    /// <summary>A chair: a seat and a back, low enough to see over.</summary>
    private static void Chair(LevelBuilder b, string id, string room, float x, float z, float floorY = 0f)
    {
        b.Prop(id, room, new Vector3(x, floorY, z), new Vector3(x + 0.45f, floorY + 0.45f, z + 0.45f), "joinery", 0.6f);
        b.Scenery(id + ".back", room, new Vector3(x, floorY + 0.45f, z), new Vector3(x + 0.45f, floorY + 0.9f, z + 0.06f), "joinery", 0.6f);
    }

    /// <summary>A foot locker at the end of a bunk, with a man's kit bag on its lid.</summary>
    private static void FootLocker(LevelBuilder b, string id, string room, float x, float z)
    {
        b.Prop(id, room, new Vector3(x, 0f, z), new Vector3(x + 0.5f, 0.4f, z + 0.4f), "door_metal", 0.5f);
        b.Scenery(id + ".kit", room, new Vector3(x + 0.05f, 0.4f, z + 0.04f), new Vector3(x + 0.45f, 0.68f, z + 0.36f), "cloth_olive", 0.5f);
    }

    private static void BuildDressing(LevelBuilder b)
    {
        DressOutside(b);
        DressUnderTheRig(b);
        DressLowerRooms(b);
        DressHub(b);
        DressWest(b);
        DressDeck(b);
    }

    /// <summary>The lobby, the store and the generator room under the rig.</summary>
    private static void DressLowerRooms(LevelBuilder b)
    {
        // The lobby: pipes over the doors, an exit board by the blast door, drums in the corner.
        b.Scenery("under.lobby.pipes", "under.lobby", new Vector3(4.1f, LowerY + 2.2f, 11.6f), new Vector3(16.9f, LowerY + 2.8f, 11.78f), "pipes", 0.8f);
        b.Scenery("under.lobby.sign", "under.lobby", new Vector3(11.5f, LowerY + 1.5f, 15.55f), new Vector3(12f, LowerY + 2f, 15.59f), "sign_exit", 0.5f);
        b.Prop("under.lobby.drum.1", "under.lobby", new Vector3(16.1f, LowerY, 12.2f), new Vector3(16.8f, LowerY + 1.05f, 12.9f), "drum", 1.05f);
        b.Prop("under.lobby.drum.2", "under.lobby", new Vector3(16.1f, LowerY, 13f), new Vector3(16.8f, LowerY + 1.05f, 13.7f), "drum", 1.05f);

        // The store: a second rack and a stack in the corner. The men an alarm brings appear along z 7.6: kept clear.
        b.Prop("under.store.shelf.2", "under.store", new Vector3(8.15f, LowerY, 8.2f), new Vector3(8.6f, LowerY + 1.6f, 9.4f), "crate_wood", 1.4f);
        b.Prop("under.store.stack.1", "under.store", new Vector3(4.2f, LowerY, 10.2f), new Vector3(5f, LowerY + 0.8f, 11f), "crate_wood", 0.8f);
        b.Scenery("under.store.stack.2", "under.store", new Vector3(4.3f, LowerY + 0.8f, 10.3f), new Vector3(4.9f, LowerY + 1.4f, 10.9f), "crate_metal", 0.6f);

        // The generator: louvres down its long side, an exhaust up through the roof beside the riser, a
        // fuel tank on the east wall with its feed, and a board on the wall as you come in.
        b.Scenery("under.generator.louvres", "under.plant", new Vector3(15.4f, LowerY + 0.3f, 8.2f), new Vector3(16.6f, LowerY + 1.3f, 8.24f), "grating", 0.6f);
        b.Scenery("under.generator.exhaust", "under.plant", new Vector3(15.45f, LowerY + 1.6f, 7.6f), new Vector3(15.85f, LowerTop, 8f), "hull_rust", 0.8f);
        b.Scenery("under.generator.cap", "under.plant", new Vector3(15.3f, LowerY + 1.6f, 6.3f), new Vector3(16.4f, LowerY + 1.72f, 7.4f), "hull_plate", 0.8f);
        b.Prop("under.plant.tank", "under.plant", new Vector3(16.2f, LowerY, 9.4f), new Vector3(16.8f, LowerY + 1.4f, 11f), "hull_rust", 1.4f);
        b.Scenery("under.plant.feed", "under.plant", new Vector3(16.6f, LowerY + 0.3f, 8.25f), new Vector3(16.8f, LowerY + 0.5f, 9.4f), "pipes", 0.6f);
        b.Scenery("under.plant.sign", "under.plant", new Vector3(12.34f, LowerY + 1.5f, 7.2f), new Vector3(12.38f, LowerY + 2f, 7.7f), "sign_danger", 0.5f);

        // Nothing is laid on the stair's treads: a painted edge on the top one stopped the player two steps
        // short of the hub (second review, 24 Dec 2026).
    }

    /// <summary>The hub corridor and the two rooms north of it.</summary>
    private static void DressHub(LevelBuilder b)
    {
        // The hub: pipes along the south wall over the stair door, a bench and a boot rack on the north
        // wall, a notice by the guards' door, an extinguisher, a lifebelt, and a telephone by the alarm.
        b.Scenery("hub.pipes", "hub", new Vector3(0.2f, 2.3f, 1.36f), new Vector3(21.8f, 2.6f, 1.5f), "pipes", 0.8f);
        b.Prop("hub.bench", "hub", new Vector3(7.6f, 0f, -1.46f), new Vector3(9.4f, 0.45f, -1.1f), "joinery", 1f);
        b.Prop("hub.boots", "hub", new Vector3(17f, 0f, -1.47f), new Vector3(18.2f, 0.35f, -1.2f), "joinery", 0.6f);
        b.Scenery("hub.boots.pairs", "hub", new Vector3(17.05f, 0.35f, -1.44f), new Vector3(18.15f, 0.6f, -1.24f), "boot", 0.3f);
        b.Scenery("hub.sign", "hub", new Vector3(5.4f, 1.5f, -1.5f), new Vector3(5.9f, 2f, -1.46f), "sign_danger", 0.5f);
        b.Scenery("hub.notice", "hub", new Vector3(16.1f, 1.2f, -1.5f), new Vector3(16.9f, 2f, -1.46f), "notice_board", 0.8f);
        b.Scenery("hub.extinguisher", "hub", new Vector3(12.9f, 0.5f, 1.36f), new Vector3(13.12f, 1.05f, 1.5f), "cloth_red", 0.4f);
        b.Scenery("hub.lifebelt", "hub", new Vector3(18f, 1.1f, 1.44f), new Vector3(18.7f, 1.8f, 1.5f), "lifebelt", 0.7f);
        b.Scenery("hub.telephone", "hub", new Vector3(21.9f, 1.2f, 0.45f), new Vector3(21.98f, 1.6f, 0.7f), "gun_black", 0.3f);

        // The first hostage's room: somewhere he has been sleeping, and a chair.
        Bed(b, "hub.held.bunk", "hub.held", 0.3f, -5.4f, 1.2f, -3.4f);
        Chair(b, "hub.held.chair", "hub.held", 2.3f, -8.3f);

        // The guards' room: mugs and a kettle on the table, chairs, a second run of lockers on the east
        // wall beside the armour, and the duty roster.
        b.Scenery("hub.guards.kettle", "hub.guards", new Vector3(13.4f, 0.75f, -4.8f), new Vector3(13.6f, 0.97f, -4.6f), "gun_steel", 0.3f);
        (float X, float Z)[] mugs = [(12.9f, -4.6f), (13.9f, -4.9f), (14.2f, -4.4f)];
        for (int i = 0; i < mugs.Length; i++)
        {
            b.Scenery($"hub.guards.mug.{i + 1}", "hub.guards", new Vector3(mugs[i].X, 0.75f, mugs[i].Z), new Vector3(mugs[i].X + 0.1f, 0.86f, mugs[i].Z + 0.1f), "cloth_white", 0.2f);
        }

        Chair(b, "hub.guards.chair.1", "hub.guards", 12.9f, -4f);
        Chair(b, "hub.guards.chair.2", "hub.guards", 13.9f, -4f);
        b.Prop("hub.guards.lockers.2", "hub.guards", new Vector3(21.4f, 0f, -6.4f), new Vector3(21.9f, 1.9f, -4.2f), "door_metal", 0.6f);
        b.Scenery("hub.guards.board", "hub.guards", new Vector3(17f, 1.2f, -1.86f), new Vector3(17.8f, 2f, -1.82f), "notice_board", 0.8f);
    }

    /// <summary>West of the blue door: the barracks, the laboratory, the second hostage's room, and the rooms past the amber door.</summary>
    private static void DressWest(LevelBuilder b)
    {
        // The barracks: more bunks on the north and south walls and one on the west between the doors,
        // foot lockers, a second run of lockers, chairs round the table, and the roster.
        Bed(b, "barracks.bunk.n1", "barracks", -8.6f, -8.7f, -6.6f, -7.8f, upper: true);
        Bed(b, "barracks.bunk.n2", "barracks", -3.6f, -8.7f, -1.6f, -7.8f, upper: true);
        Bed(b, "barracks.bunk.s1", "barracks", -8.6f, 5f, -6.6f, 5.9f, upper: true);
        Bed(b, "barracks.bunk.s2", "barracks", -3.6f, 5f, -1.6f, 5.9f, upper: true);
        Bed(b, "barracks.bunk.w1", "barracks", -9.9f, -4.8f, -9f, -2.8f, upper: true);
        FootLocker(b, "barracks.locker.e1", "barracks", -1.3f, -7.04f);
        FootLocker(b, "barracks.locker.e2", "barracks", -1.3f, -2.18f);
        FootLocker(b, "barracks.locker.n1", "barracks", -6.56f, -8.7f);
        FootLocker(b, "barracks.locker.s1", "barracks", -6.56f, 5.5f);
        b.Prop("barracks.lockers.2", "barracks", new Vector3(-9.8f, 0f, 4.5f), new Vector3(-9.2f, 1.9f, 5.9f), "door_metal", 0.6f);
        Chair(b, "barracks.chair.1", "barracks", -5.6f, 0.8f);
        Chair(b, "barracks.chair.2", "barracks", -5.2f, -1.25f);
        b.Scenery("barracks.roster", "barracks", new Vector3(-0.36f, 1.2f, -3f), new Vector3(-0.32f, 2f, -2.2f), "notice_board", 0.8f);
        b.Scenery("barracks.mug", "barracks", new Vector3(-5.4f, 0.75f, -0.2f), new Vector3(-5.3f, 0.86f, -0.1f), "cloth_white", 0.2f);

        // The anteroom: a warning board by the door on, and a panel on the north wall.
        b.Scenery("west.ante.sign", "west.ante", new Vector3(-17.29f, 1.5f, -5.5f), new Vector3(-17.25f, 2f, -5f), "sign_danger", 0.5f);
        b.Scenery("west.ante.panel", "west.ante", new Vector3(-15.2f, 0.9f, -8.8f), new Vector3(-13.6f, 1.8f, -8.74f), "console", 0.9f);

        // The laboratory: steel benches, a sink in the first, a glass-fronted cupboard over it, a
        // cabinet of glassware, and glass on the benches. Only the first bench is an instrument console.
        b.Prop("west.lab.bench.3", "west.lab", new Vector3(-17.1f, 0f, -2.6f), new Vector3(-16.5f, 0.9f, -0.4f), "metal_panel", 0.9f);
        b.Prop("west.lab.cabinet", "west.lab", new Vector3(-10.9f, 0f, -3.8f), new Vector3(-10.45f, 1.9f, -2.5f), "door_metal", 0.65f);
        b.Scenery("west.lab.sink", "west.lab", new Vector3(-13.3f, 0.9f, -3.62f), new Vector3(-12.7f, 0.97f, -3.1f), "gun_steel", 0.4f);
        b.Scenery("west.lab.tap", "west.lab", new Vector3(-13.04f, 0.97f, -3.66f), new Vector3(-12.96f, 1.2f, -3.58f), "gun_steel", 0.2f);
        b.Scenery("west.lab.cupboard", "west.lab", new Vector3(-16.8f, 1.45f, -3.98f), new Vector3(-13.6f, 2.15f, -3.72f), "glass", 0.7f);
        b.Scenery("west.lab.cupboard.shelf", "west.lab", new Vector3(-16.8f, 1.4f, -3.98f), new Vector3(-13.6f, 1.45f, -3.7f), "metal_panel", 0.7f);
        (float X, float Z)[] glassware = [(-16.4f, -3.5f), (-15.2f, -3.4f), (-14f, -3.5f), (-16.2f, 0.2f), (-15.2f, 0.3f), (-16.9f, -1.4f), (-16.8f, -2.2f)];
        for (int i = 0; i < glassware.Length; i++)
        {
            (float x, float z) = glassware[i];
            b.Scenery($"west.lab.glass.{i + 1}", "west.lab", new Vector3(x, 0.9f, z), new Vector3(x + 0.18f, 1.2f + i % 2 * 0.1f, z + 0.18f), "glass", 0.3f);
        }

        // The second hostage's room: a bunk and a chair.
        Bed(b, "west.held.bunk", "west.held", -16.5f, 1.4f, -14.5f, 2.3f);
        Chair(b, "west.held.chair", "west.held", -13.6f, 5.3f);

        // The terminal room: a chair off to one side of the desk, filing cabinets on the east wall north of the door.
        Chair(b, "west.terminal.chair", "west.terminal.room", -19.9f, -7.6f);
        b.Prop("west.terminal.cabinets", "west.terminal.room", new Vector3(-18.1f, 0f, -8.6f), new Vector3(-17.7f, 1.5f, -7.5f), "door_metal", 0.55f);

        // The post: a chair at the desk and the key board by the vault's door.
        Chair(b, "west.post.chair", "west.post", -31.3f, -7.6f);
        b.Scenery("west.post.board", "west.post", new Vector3(-30.5f, 1.2f, -4.34f), new Vector3(-29.7f, 2f, -4.3f), "key_board", 0.8f);

        // The vault: deposit boxes stacked along the walls at the safe's end, past the last beam.
        b.Prop("vault.stack.east", "vault", new Vector3(-25.6f, 0f, 4.8f), new Vector3(-25f, 1.5f, 6.8f), "crate_metal", 0.75f);
        b.Prop("vault.stack.west", "vault", new Vector3(-31.7f, 0f, 4.6f), new Vector3(-31.1f, 1.2f, 5.5f), "crate_metal", 0.6f);
    }
}
