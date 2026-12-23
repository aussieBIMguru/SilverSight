using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the platform a rig and its rooms somebody's (first hostile review, 24 Dec 2026, after Gavin's
// "does this look convincing for this setting" and "does this look sparse/underdetailed"). Nothing here
// changes his map: no room, door, beat or objective moves. Almost all of it is scenery, which is only
// looked at; the few new props stand against walls, clear of every door, post and patrol line, and the
// level check's "stands in the way" is the test of that.
public static partial class PlatformRig
{
    private static readonly Vector3 DimLamp = new(0.5f, 0.62f, 0.4f);

    /// <summary>
    /// A bunk: a steel frame you can walk into, a mattress and a pillow that are only looked at. It
    /// stands on the main level's floor, its pillow at its low end.
    /// </summary>
    private static void Bed(LevelBuilder b, string id, string room, float x0, float z0, float x1, float z1)
    {
        b.Prop(id, room, new Vector3(x0, 0f, z0), new Vector3(x1, 0.34f, z1), "hull_plate", 1.2f);
        b.Scenery(id + ".mattress", room, new Vector3(x0 + 0.04f, 0.34f, z0 + 0.04f), new Vector3(x1 - 0.04f, 0.5f, z1 - 0.04f), "cloth_grey", 1f);
        bool alongX = x1 - x0 > z1 - z0;
        b.Scenery(
            id + ".pillow", room, new Vector3(x0 + 0.1f, 0.5f, z0 + 0.1f),
            alongX ? new Vector3(x0 + 0.55f, 0.58f, z1 - 0.1f) : new Vector3(x1 - 0.1f, 0.58f, z0 + 0.55f), "cloth_white", 0.6f);
    }

    /// <summary>A chair: a seat and a back, low enough to see over.</summary>
    private static void Chair(LevelBuilder b, string id, string room, float x, float z, float floorY = 0f)
    {
        b.Prop(id, room, new Vector3(x, floorY, z), new Vector3(x + 0.45f, floorY + 0.45f, z + 0.45f), "joinery", 0.6f);
        b.Scenery(id + ".back", room, new Vector3(x, floorY + 0.45f, z), new Vector3(x + 0.45f, floorY + 0.9f, z + 0.06f), "joinery", 0.6f);
    }

    private static void BuildDressing(LevelBuilder b)
    {
        DressOutside(b);
        DressUnderTheRig(b);
        DressRooms(b);
        DressDeck(b);
    }

    /// <summary>
    /// What stands above and beside the map: the leg the ladder climbs, the accommodation block over the
    /// main level, and on the open plate south of it a derrick, a crane, tanks, pipe racks and a flare boom.
    /// </summary>
    private static void DressOutside(LevelBuilder b)
    {
        const string sea = BoatRoom, deck = "deck.main", plate = "gantry.a";
        const float plateTop = LowerTop + 0.9f;

        // "Climb one leg": the ladder's wall now has a leg behind it, down into the sea.
        b.Scenery("rig.pier", sea, new Vector3(-6f, SeaY - 2f, 17.2f), new Vector3(0f, LowerY - 0.05f, 19.98f), "hull_rust", 3f);

        // The accommodation: the main level's outside, two storeys of plate with a lit row of windows
        // looking over the deck, and a smaller top storey with the radio room's.
        b.Scenery("rig.block.lower", deck, new Vector3(-32.2f, 3.6f, -9.2f), new Vector3(22.25f, 6.6f, 9.2f), "hull_plate", 3f);
        b.Scenery("rig.block.upper", deck, new Vector3(-2f, 6.6f, -7f), new Vector3(18f, 9.4f, 5f), "metal_panel", 2.8f);
        b.Scenery("rig.block.windows", deck, new Vector3(22.25f, 4.4f, -7.2f), new Vector3(22.31f, 5.6f, 7.2f), "window_lit", 1.2f);
        b.Scenery("rig.block.windows.upper", deck, new Vector3(18f, 7.4f, -5f), new Vector3(18.06f, 8.6f, 3f), "window_lit", 1.2f);
        b.Scenery("rig.block.mast", deck, new Vector3(7.9f, 9.4f, -1.1f), new Vector3(8.1f, 15f, -0.9f), "hull_rust");
        b.Scenery("rig.block.dish", deck, new Vector3(7.2f, 12.6f, -1.3f), new Vector3(8.8f, 13.6f, -1.2f), "metal_panel", 1f);

        // The plate the deck's south rail looks onto was bare. A derrick in the middle of it: four
        // legs, three rings of bracing, a crown, and a red light at the top.
        foreach ((float x, float z) in new[] { (13.6f, 13.6f), (20f, 13.6f), (13.6f, 20f), (20f, 20f) })
        {
            b.Scenery($"rig.derrick.leg.{x:0}.{z:0}", plate, new Vector3(x, plateTop, z), new Vector3(x + 0.4f, 21f, z + 0.4f), "hull_rust", 2f);
        }

        foreach (float y in (float[])[4f, 9.5f, 15f, 20.6f])
        {
            b.Scenery($"rig.derrick.ring.n.{y:0}", plate, new Vector3(13.6f, y, 13.6f), new Vector3(20.4f, y + 0.3f, 13.9f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.s.{y:0}", plate, new Vector3(13.6f, y, 20.1f), new Vector3(20.4f, y + 0.3f, 20.4f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.w.{y:0}", plate, new Vector3(13.6f, y, 13.6f), new Vector3(13.9f, y + 0.3f, 20.4f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.e.{y:0}", plate, new Vector3(20.1f, y, 13.6f), new Vector3(20.4f, y + 0.3f, 20.4f), "hull_rust", 2f);
        }

        b.Scenery("rig.derrick.floor", plate, new Vector3(12.8f, plateTop, 12.8f), new Vector3(21.2f, plateTop + 0.5f, 21.2f), "deck_plate", 2f);
        b.Scenery("rig.derrick.string", plate, new Vector3(16.85f, plateTop + 0.5f, 16.85f), new Vector3(17.15f, 20.6f, 17.15f), "gun_steel", 1f);
        b.Scenery("rig.derrick.light", plate, new Vector3(16.8f, 21f, 16.8f), new Vector3(17.2f, 21.5f, 17.2f), "lamp_glow", 0.4f);

        // A crane on its pedestal, its jib out over the deck's south rail.
        b.Scenery("rig.crane.pedestal", plate, new Vector3(24.6f, plateTop, 12f), new Vector3(26f, 6f, 13.4f), "hull_rust", 2f);
        b.Scenery("rig.crane.cab", plate, new Vector3(24f, 6f, 11.4f), new Vector3(26.6f, 8f, 14f), "metal_panel", 2f);
        b.Scenery("rig.crane.window", plate, new Vector3(24.4f, 6.8f, 11.34f), new Vector3(26.2f, 7.7f, 11.4f), "window_lit", 0.9f);
        b.Scenery("rig.crane.jib", plate, new Vector3(26.6f, 7.2f, 12.4f), new Vector3(39f, 7.7f, 12.9f), "hazard_stripes", 1f);
        b.Scenery("rig.crane.cable", plate, new Vector3(38.5f, 3.4f, 12.6f), new Vector3(38.56f, 7.2f, 12.66f), "gun_black", 0.5f);
        b.Scenery("rig.crane.hook", plate, new Vector3(38.3f, 3f, 12.4f), new Vector3(38.8f, 3.4f, 12.9f), "hull_rust", 0.5f);

        // Tanks, pipe racks and containers across the rest of the plate.
        b.Scenery("rig.tank.1", plate, new Vector3(-9f, plateTop, 14f), new Vector3(-5.4f, 3f, 17.6f), "hull_rust", 2.4f);
        b.Scenery("rig.tank.2", plate, new Vector3(-4.6f, plateTop, 14f), new Vector3(-1f, 3f, 17.6f), "hull_rust", 2.4f);
        b.Scenery("rig.tank.walk", plate, new Vector3(-9.2f, 3f, 15.4f), new Vector3(-0.8f, 3.12f, 16.2f), "grating", 1f);
        b.Scenery("rig.rack.north", plate, new Vector3(-12f, plateTop, 10.4f), new Vector3(9f, 0.7f, 12f), "pipes", 1.2f);
        b.Scenery("rig.rack.south", plate, new Vector3(-12f, plateTop, 23f), new Vector3(12f, 1f, 24.6f), "pipes", 1.2f);
        b.Scenery("rig.rack.riser", plate, new Vector3(2f, 0.7f, 11.4f), new Vector3(2.5f, 3.6f, 11.9f), "pipes", 1.2f);
        b.Scenery("rig.container.1", plate, new Vector3(22.6f, plateTop, 21f), new Vector3(28.6f, 2.1f, 23.4f), "crate_metal", 2.4f);
        b.Scenery("rig.container.2", plate, new Vector3(23.4f, plateTop, 24f), new Vector3(29.4f, 2.1f, 26.4f), "hull_plate", 2.4f);
        b.Scenery("rig.container.3", plate, new Vector3(23f, 2.1f, 21.2f), new Vector3(29f, 4.7f, 23.6f), "crate_wood", 2.4f);

        // The flare boom, out over the sea from the south-west corner, with the flame at its tip.
        b.Scenery("rig.flare.boom", plate, new Vector3(-31f, 0.2f, 25.8f), new Vector3(-13f, 0.6f, 26.2f), "hull_rust", 1.5f);
        b.Scenery("rig.flare.stay", plate, new Vector3(-22f, plateTop, 25.9f), new Vector3(-21.7f, 0.2f, 26.1f), "hull_rust", 1f);
        b.Scenery("rig.flare.tip", plate, new Vector3(-31.4f, 0.6f, 25.7f), new Vector3(-30.8f, 1.5f, 26.3f), "hull_rust", 0.6f);
        b.Scenery("rig.flare.flame", plate, new Vector3(-31.5f, 1.5f, 25.6f), new Vector3(-30.7f, 2.7f, 26.4f), "lamp_glow", 0.8f);

        // The deck's own plate, under its rails: from the east gantry the rails showed with nothing under them.
        b.Scenery("rig.deck.slab", plate, new Vector3(22f, plateTop - 0.5f, -9.3f), new Vector3(40.3f, -0.02f, 9.3f), "hull_plate", 4f);
        b.Scenery("rig.deck.strut.n", plate, new Vector3(34f, LowerTop + 0.2f, -6f), new Vector3(34.4f, plateTop - 0.5f, -5.6f), "hull_rust", 2f);
        b.Scenery("rig.deck.strut.s", plate, new Vector3(34f, LowerTop + 0.2f, 5.6f), new Vector3(34.4f, plateTop - 0.5f, 6f), "hull_rust", 2f);
    }

    /// <summary>Under the rig: girders and pipe runs over the gantries, rails by the ladder head, a lit boat, and the pontoon's bits.</summary>
    private static void DressUnderTheRig(LevelBuilder b)
    {
        const string under = "gantry.a";
        const float slab = LowerTop + 0.2f;

        // Girders under the slab, every six metres; the two that would cross the rooms hung under the rig stop either side of them.
        foreach (float x in (float[])[-12f, -6f, 0f, 20f, 26f])
        {
            b.Scenery($"rig.girder.{x:0}", under, new Vector3(x, slab - 0.3f, -1f), new Vector3(x + 0.3f, slab, 28f), "hull_rust", 2f);
        }

        foreach (float x in (float[])[6f, 14f])
        {
            b.Scenery($"rig.girder.{x:0}.n", under, new Vector3(x, slab - 0.3f, -1f), new Vector3(x + 0.3f, slab, 2.7f), "hull_rust", 2f);
            b.Scenery($"rig.girder.{x:0}.s", under, new Vector3(x, slab - 0.3f, 15.9f), new Vector3(x + 0.3f, slab, 28f), "hull_rust", 2f);
        }

        b.Scenery("rig.girder.long.n", under, new Vector3(-14f, slab - 0.3f, 2f), new Vector3(3.7f, slab, 2.3f), "hull_rust", 2f);
        b.Scenery("rig.girder.long.s", under, new Vector3(-14f, slab - 0.3f, 21.4f), new Vector3(31f, slab, 21.7f), "hull_rust", 2f);

        // Pipes along the outside of the lower rooms, either side of the spur, and down the west side.
        b.Scenery("rig.pipes.south.w", under, new Vector3(3.7f, LowerY + 2.1f, 15.9f), new Vector3(8.9f, LowerY + 2.7f, 16.15f), "pipes", 0.8f);
        b.Scenery("rig.pipes.south.e", under, new Vector3(12.1f, LowerY + 2.1f, 15.9f), new Vector3(17.3f, LowerY + 2.7f, 16.15f), "pipes", 0.8f);
        b.Scenery("rig.pipes.west", under, new Vector3(3.42f, LowerY + 0.4f, 3f), new Vector3(3.7f, LowerY + 1f, 15.6f), "pipes", 0.8f);

        // By the lower door: a lifebelt and a warning board.
        b.Scenery("rig.lifebelt.door", under, new Vector3(8.2f, LowerY + 1f, 15.89f), new Vector3(8.7f, LowerY + 1.5f, 15.93f), "cloth_orange", 0.5f);
        b.Scenery("rig.sign.door", under, new Vector3(10.25f, LowerY + 2.15f, 15.89f), new Vector3(10.75f, LowerY + 2.65f, 15.93f), "sign_danger", 0.5f);

        // Rails either side of the ladder's head, where the walk's south edge was open over the drop.
        b.Scenery("rig.rail.ladder.w", "gantry.corner.w", new Vector3(-6f, LowerY, 19.94f), new Vector3(-3.5f, LowerY + 1.1f, 19.98f), "railing", 1.1f);
        b.Scenery("rig.rail.ladder.e", "gantry.head", new Vector3(-2.5f, LowerY, 19.94f), new Vector3(0f, LowerY + 1.1f, 19.98f), "railing", 1.1f);

        // The pontoon: a coil of rope by the bollard, a painted strip at the ladder's foot, and a light on the boat.
        b.Scenery("boat.rope", BoatRoom, new Vector3(-5.2f, PontoonY, 22.5f), new Vector3(-4.6f, PontoonY + 0.25f, 23.1f), "drum", 0.6f);
        b.Scenery("boat.strip", BoatRoom, new Vector3(-3.7f, PontoonY, 20f), new Vector3(-2.3f, PontoonY + 0.02f, 20.5f), "hazard_stripes", 0.7f);
        b.Lamp("boat.riding.light", BoatRoom, new Vector3(-3f, PontoonY + 0.1f, 23.2f), new Vector3(0.75f, 0.85f, 0.6f), 4f, breakable: false);
        b.Scenery("boat.riding.lamp", BoatRoom, new Vector3(-3.1f, SeaY + 0.9f, 24.6f), new Vector3(-2.9f, SeaY + 1.15f, 24.8f), "lamp_glow", 0.3f);
    }

    /// <summary>Every room dressed as what it is. Positions are against walls, clear of doors, posts and beats.</summary>
    private static void DressRooms(LevelBuilder b)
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

        // The generator room: a fuel tank on the east wall, with its feed.
        b.Prop("under.plant.tank", "under.plant", new Vector3(16.2f, LowerY, 9.4f), new Vector3(16.8f, LowerY + 1.4f, 11f), "hull_rust", 1.4f);
        b.Scenery("under.plant.feed", "under.plant", new Vector3(16.6f, LowerY + 0.3f, 8.2f), new Vector3(16.8f, LowerY + 0.5f, 9.4f), "pipes", 0.6f);
        b.Scenery("under.plant.sign", "under.plant", new Vector3(12.34f, LowerY + 1.5f, 7.2f), new Vector3(12.38f, LowerY + 2f, 7.7f), "sign_danger", 0.5f);

        // Nothing is laid on the stair's treads: a painted edge on the top one stopped the player two steps
        // short of the hub (second review, 24 Dec 2026). Scenery is solid to a body in its room.

        // The hub: pipes along the south wall over the stair door, a bench, a warning board.
        b.Scenery("hub.pipes", "hub", new Vector3(0.2f, 2.3f, 1.36f), new Vector3(21.8f, 2.6f, 1.5f), "pipes", 0.8f);
        b.Prop("hub.bench", "hub", new Vector3(7.6f, 0f, -1.46f), new Vector3(9.4f, 0.45f, -1.1f), "joinery", 1f);
        b.Scenery("hub.sign", "hub", new Vector3(5.4f, 1.5f, -1.5f), new Vector3(5.9f, 2f, -1.46f), "sign_danger", 0.5f);
        b.Scenery("hub.lifebelt", "hub", new Vector3(18f, 1.2f, 1.44f), new Vector3(18.5f, 1.7f, 1.5f), "cloth_orange", 0.5f);

        // The first hostage's room: somewhere he has been sleeping, and a chair.
        Bed(b, "hub.held.bunk", "hub.held", 0.3f, -5.4f, 1.2f, -3.4f);
        Chair(b, "hub.held.chair", "hub.held", 2.3f, -8.3f);

        // The guards' room: mugs and a kettle on the table, chairs, a second run of lockers on the east wall.
        b.Scenery("hub.guards.kettle", "hub.guards", new Vector3(13.4f, 0.75f, -4.8f), new Vector3(13.6f, 0.97f, -4.6f), "gun_steel", 0.3f);
        (float X, float Z)[] mugs = [(12.9f, -4.6f), (13.9f, -4.9f), (14.2f, -4.4f)];
        for (int i = 0; i < mugs.Length; i++)
        {
            b.Scenery($"hub.guards.mug.{i + 1}", "hub.guards", new Vector3(mugs[i].X, 0.75f, mugs[i].Z), new Vector3(mugs[i].X + 0.1f, 0.86f, mugs[i].Z + 0.1f), "cloth_white", 0.2f);
        }

        Chair(b, "hub.guards.chair.1", "hub.guards", 12.9f, -4f);
        Chair(b, "hub.guards.chair.2", "hub.guards", 13.9f, -4f);
        b.Prop("hub.guards.lockers.2", "hub.guards", new Vector3(21.4f, 0f, -6.4f), new Vector3(21.9f, 1.9f, -4.2f), "door_metal", 0.6f);
        b.Scenery("hub.guards.board", "hub.guards", new Vector3(17f, 1.3f, -1.86f), new Vector3(17.7f, 2f, -1.82f), "sign_danger", 0.7f);

        // The barracks: bunks on the north and south walls and one on the west between the doors, chairs, kit.
        Bed(b, "barracks.bunk.n1", "barracks", -8.6f, -8.7f, -6.6f, -7.8f);
        Bed(b, "barracks.bunk.n2", "barracks", -3.6f, -8.7f, -1.6f, -7.8f);
        Bed(b, "barracks.bunk.s1", "barracks", -8.6f, 5f, -6.6f, 5.9f);
        Bed(b, "barracks.bunk.s2", "barracks", -3.6f, 5f, -1.6f, 5.9f);
        Bed(b, "barracks.bunk.w1", "barracks", -9.9f, -4.8f, -9f, -2.8f);
        Chair(b, "barracks.chair.1", "barracks", -5.6f, 0.8f);
        Chair(b, "barracks.chair.2", "barracks", -5.2f, -1.25f);
        foreach ((string id, float x, float z) in new[] { ("n1", -6.5f, -8.6f), ("s1", -6.5f, 5.3f), ("e3", -1.3f, 3.65f - 0.55f) })
        {
            b.Scenery($"barracks.kit.{id}", "barracks", new Vector3(x, 0f, z), new Vector3(x + 0.45f, 0.4f, z + 0.5f), "cloth_olive", 0.5f);
        }

        // The anteroom: a warning board by the door on, and a panel on the north wall.
        b.Scenery("west.ante.sign", "west.ante", new Vector3(-17.29f, 1.5f, -5.5f), new Vector3(-17.25f, 2f, -5f), "sign_danger", 0.5f);
        b.Scenery("west.ante.panel", "west.ante", new Vector3(-15.2f, 0.9f, -8.8f), new Vector3(-13.6f, 1.8f, -8.74f), "console", 0.9f);

        // The laboratory: a third bench, a cabinet of glassware, and glass on the benches.
        b.Prop("west.lab.bench.3", "west.lab", new Vector3(-17.1f, 0f, -2.6f), new Vector3(-16.5f, 0.9f, -0.4f), "console");
        b.Prop("west.lab.cabinet", "west.lab", new Vector3(-10.9f, 0f, -3.8f), new Vector3(-10.45f, 1.9f, -2.5f), "door_metal", 0.65f);
        (float X, float Z)[] glassware = [(-16.4f, -3.5f), (-15.2f, -3.4f), (-13.6f, -3.5f), (-16.2f, 0.2f), (-15.2f, 0.3f)];
        for (int i = 0; i < glassware.Length; i++)
        {
            (float x, float z) = glassware[i];
            b.Scenery($"west.lab.glass.{i + 1}", "west.lab", new Vector3(x, 0.9f, z), new Vector3(x + 0.18f, 1.2f, z + 0.18f), "glass", 0.3f);
        }

        // The second hostage's room: a bunk and a chair.
        Bed(b, "west.held.bunk", "west.held", -16.5f, 1.4f, -14.5f, 2.3f);
        Chair(b, "west.held.chair", "west.held", -13.6f, 5.3f);

        // The terminal room: a chair off to one side of the desk, filing cabinets on the east wall north of the door.
        Chair(b, "west.terminal.chair", "west.terminal.room", -19.9f, -7.6f);
        b.Prop("west.terminal.cabinets", "west.terminal.room", new Vector3(-18.1f, 0f, -8.6f), new Vector3(-17.7f, 1.5f, -7.5f), "door_metal", 0.55f);

        // The post: a chair at the desk and a key board by the vault's door.
        Chair(b, "west.post.chair", "west.post", -31.3f, -7.6f);
        b.Scenery("west.post.board", "west.post", new Vector3(-30.4f, 1.3f, -4.34f), new Vector3(-29.8f, 1.9f, -4.3f), "sign_danger", 0.6f);

        // The vault: deposit boxes stacked along the walls at the safe's end, past the last beam.
        b.Prop("vault.stack.east", "vault", new Vector3(-25.6f, 0f, 4.8f), new Vector3(-25f, 1.5f, 6.8f), "crate_metal", 0.75f);
        b.Prop("vault.stack.west", "vault", new Vector3(-31.7f, 0f, 4.6f), new Vector3(-31.1f, 1.2f, 5.5f), "crate_metal", 0.6f);
    }

    /// <summary>The deck and the helipad: an H, edge lights and a windsock; a hose reel, painted strips and lifebelts.</summary>
    private static void DressDeck(LevelBuilder b)
    {
        const string deck = "deck.main";

        // The H, flat on the pad inside its ring.
        b.Scenery("deck.pad.h.w", PadRoom, new Vector3(34.6f, 0f, -2f), new Vector3(35.1f, 0.03f, 2f), "cloth_white", 1f);
        b.Scenery("deck.pad.h.e", PadRoom, new Vector3(36.9f, 0f, -2f), new Vector3(37.4f, 0.03f, 2f), "cloth_white", 1f);
        b.Scenery("deck.pad.h.bar", PadRoom, new Vector3(35.1f, 0f, -0.25f), new Vector3(36.9f, 0.03f, 0.25f), "cloth_white", 1f);

        // Six low green lights along the pad's rails.
        (float X, float Z)[] lights = [(33f, -8.7f), (36f, -8.7f), (39f, -8.7f), (33f, 8.7f), (36f, 8.7f), (39.6f, 0f)];
        for (int i = 0; i < lights.Length; i++)
        {
            (float x, float z) = lights[i];
            // Flush with the plate: a lamp draws its own fitting, and one hung at knee height looked like a tray in the air.
            b.Lamp($"deck.pad.light.{i + 1}", PadRoom, new Vector3(x, 0.1f, z), DimLamp, 2.6f, breakable: false);
        }

        // A windsock on its pole at the pad's north-west corner, by the rail.
        b.Scenery("deck.windsock.pole", deck, new Vector3(31.6f, 0f, -8.9f), new Vector3(31.7f, 4.6f, -8.8f), "hull_rust");
        b.Scenery("deck.windsock", deck, new Vector3(31.7f, 4f, -8.95f), new Vector3(33f, 4.45f, -8.75f), "cloth_orange", 0.6f);

        // On the wall by the hub door: a hose reel, two lifebelts, and a painted threshold. Strips at the rails' feet.
        b.Scenery("deck.hose", deck, new Vector3(22.32f, 0.9f, 5f), new Vector3(22.7f, 1.5f, 5.6f), "drum", 0.6f);
        b.Scenery("deck.hose.pipe", deck, new Vector3(22.32f, 0f, 5.25f), new Vector3(22.42f, 0.9f, 5.35f), "pipes", 0.4f);
        b.Scenery("deck.lifebelt.n", deck, new Vector3(22.32f, 1.2f, -4.4f), new Vector3(22.37f, 1.8f, -3.8f), "cloth_orange", 0.6f);
        b.Scenery("deck.lifebelt.s", deck, new Vector3(22.32f, 1.2f, 7f), new Vector3(22.37f, 1.8f, 7.6f), "cloth_orange", 0.6f);
        b.Scenery("deck.threshold", deck, new Vector3(22.3f, 0f, -0.9f), new Vector3(23.1f, 0.015f, 0.9f), "hazard_stripes", 0.7f);
        b.Scenery("deck.strip.n", deck, new Vector3(22.3f, 0f, -9f), new Vector3(32f, 0.015f, -8.7f), "hazard_stripes", 0.7f);
        b.Scenery("deck.strip.s", deck, new Vector3(22.3f, 0f, 8.7f), new Vector3(32f, 0.015f, 9f), "hazard_stripes", 0.7f);
        b.Scenery("deck.sign.muster", deck, new Vector3(22.32f, 1.6f, 2.6f), new Vector3(22.36f, 2.2f, 3.2f), "sign_exit", 0.6f);
    }
}
