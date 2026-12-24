using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The platform from outside its rooms: what stands above and beside Gavin's map, under it, and on its
// deck. None of it changes the map. Two things about scenery that the first dressing pass had wrong, and
// the second review found out (24 Dec 2026):
//
// - Scenery is lit by the lamps of the room it is listed under, wherever it stands. The crane and the
//   derrick were listed under a gantry and stood black beside a floodlit deck. What the deck's floods
//   should light is listed under the deck.
// - Scenery is solid to a body in the room it is listed under. So nothing here is listed under a room it
//   stands inside, unless it is flat on the floor, fixed to a wall above a body's reach, or meant to stop
//   one (the rails at the ladder's head, which are props and say so).
public static partial class PlatformRig
{
    /// <summary>The top of the plate the rig's working half stands on, south of the deck: the underside's upper face.</summary>
    private const float PlateTop = LowerTop + 0.9f;

    /// <summary>
    /// What stands above and beside the map: the leg the ladder climbs, the accommodation block over the
    /// main level with the rig's name on it, and on the open plate south of it a derrick, a crane, tanks,
    /// pipe racks, containers, a lifeboat on its davits and a flare boom.
    /// </summary>
    private static void DressOutside(LevelBuilder b)
    {
        const string sea = BoatRoom, deck = "deck.main", plate = "gantry.a";

        // "Climb one leg": the ladder's wall has a leg behind it, down into the sea, and east of the walk's
        // corner it goes on up to the rig, so that it carries something.
        b.Scenery("rig.pier", sea, new Vector3(-6f, SeaY - 2f, 17.2f), new Vector3(0f, LowerY - 0.05f, 19.98f), "hull_rust", 3f);
        b.Scenery("rig.pier.upper", sea, new Vector3(-3.9f, LowerY - 0.05f, 17.2f), new Vector3(0f, LowerTop + 0.2f, 17.9f), "hull_rust", 3f);

        // The accommodation: the main level's outside, two storeys of plate with a lit row of windows
        // looking over the deck, and a smaller top storey with the radio room's. The windows glow: they
        // are lit from inside, not by the deck's floods.
        b.Scenery("rig.block.lower", deck, new Vector3(-32.2f, 3.6f, -9.2f), new Vector3(22.25f, 6.6f, 9.2f), "hull_plate", 3f);
        b.Scenery("rig.block.upper", deck, new Vector3(-2f, 6.6f, -7f), new Vector3(18f, 9.4f, 5f), "metal_panel", 2.8f);
        b.Scenery("rig.block.windows", deck, new Vector3(22.25f, 4.4f, -7.2f), new Vector3(22.31f, 5.6f, 4.4f), "window_glow", 1.2f);
        b.Scenery("rig.block.windows.upper", deck, new Vector3(18f, 7.4f, -5f), new Vector3(18.06f, 8.6f, 3f), "window_glow", 1.2f);
        b.Scenery("rig.block.name", deck, new Vector3(22.25f, 3.9f, 5.2f), new Vector3(22.31f, 6.3f, 7.6f), "sign_halcyon", 2.4f);
        b.Scenery("rig.block.mast", deck, new Vector3(7.9f, 9.4f, -1.1f), new Vector3(8.1f, 15f, -0.9f), "hull_rust");

        // The dish faces the helipad, so it is seen as a dish from the deck and not edge-on.
        b.Scenery("rig.block.dish", deck, new Vector3(8.1f, 12.4f, -1.8f), new Vector3(8.2f, 13.8f, -0.2f), "metal_panel", 1f);
        b.Scenery("rig.block.light.mast", deck, new Vector3(7.85f, 15f, -1.15f), new Vector3(8.15f, 15.3f, -0.85f), "lamp_glow", 0.3f);
        b.Scenery("rig.block.light.n", deck, new Vector3(22.05f, 6.6f, -9.1f), new Vector3(22.25f, 6.8f, -8.9f), "lamp_glow", 0.3f);
        b.Scenery("rig.block.light.s", deck, new Vector3(22.05f, 6.6f, 8.9f), new Vector3(22.25f, 6.8f, 9.1f), "lamp_glow", 0.3f);

        // Under the main level, north and west of the plate: from the gantry platforms you looked up
        // past the plate's edge into the rooms above, and their beds hung in the sky.
        b.Scenery("rig.underside.main.n", plate, new Vector3(-32.2f, PlateTop, -9.2f), new Vector3(22.25f, -0.02f, -1f), "hull_plate", 4f);
        b.Scenery("rig.underside.main.w", plate, new Vector3(-32.2f, PlateTop, -1f), new Vector3(-14f, -0.02f, 7.3f), "hull_plate", 4f);

        // The derrick in the middle of the plate: four legs, four rings of bracing, a crown, the drill
        // string down its middle and three conductors from the plate to the sea. Its lower half is in
        // the deck's light; work lamps on the second ring, a red light at the top.
        foreach ((float x, float z) in new[] { (13.6f, 13.6f), (20f, 13.6f), (13.6f, 20f), (20f, 20f) })
        {
            b.Scenery($"rig.derrick.leg.{x:0}.{z:0}", deck, new Vector3(x, PlateTop, z), new Vector3(x + 0.4f, 21f, z + 0.4f), "hull_rust", 2f);
        }

        foreach (float y in (float[])[4f, 9.5f, 15f, 20.6f])
        {
            b.Scenery($"rig.derrick.ring.n.{y:0}", deck, new Vector3(13.6f, y, 13.6f), new Vector3(20.4f, y + 0.3f, 13.9f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.s.{y:0}", deck, new Vector3(13.6f, y, 20.1f), new Vector3(20.4f, y + 0.3f, 20.4f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.w.{y:0}", deck, new Vector3(13.6f, y, 13.6f), new Vector3(13.9f, y + 0.3f, 20.4f), "hull_rust", 2f);
            b.Scenery($"rig.derrick.ring.e.{y:0}", deck, new Vector3(20.1f, y, 13.6f), new Vector3(20.4f, y + 0.3f, 20.4f), "hull_rust", 2f);
        }

        b.Scenery("rig.derrick.floor", deck, new Vector3(12.8f, PlateTop, 12.8f), new Vector3(21.2f, PlateTop + 0.5f, 21.2f), "deck_plate", 2f);
        b.Scenery("rig.derrick.string", deck, new Vector3(16.85f, PlateTop + 0.5f, 16.85f), new Vector3(17.15f, 20.6f, 17.15f), "gun_steel", 1f);
        b.Scenery("rig.derrick.light", deck, new Vector3(16.8f, 21f, 16.8f), new Vector3(17.2f, 21.5f, 17.2f), "lamp_glow", 0.4f);
        foreach ((float x, float z) in new[] { (13.95f, 13.95f), (19.75f, 13.95f), (13.95f, 19.75f), (19.75f, 19.75f) })
        {
            b.Scenery($"rig.derrick.work.{x:0}.{z:0}", deck, new Vector3(x, 9.1f, z), new Vector3(x + 0.3f, 9.4f, z + 0.3f), "lamp_glow", 0.3f);
        }

        foreach (float x in (float[])[15.7f, 16.85f, 18f])
        {
            b.Scenery($"rig.conductor.{x:0.0}", plate, new Vector3(x, SeaY - 2f, 16.85f), new Vector3(x + 0.3f, LowerTop + 0.2f, 17.15f), "pipes", 1.2f);
        }

        // A crane on its pedestal by the deck's south rail, its jib out over the deck, a light at its tip.
        b.Scenery("rig.crane.pedestal", deck, new Vector3(24.6f, PlateTop, 12f), new Vector3(26f, 6f, 13.4f), "hull_rust", 2f);
        b.Scenery("rig.crane.cab", deck, new Vector3(24f, 6f, 11.4f), new Vector3(26.6f, 8f, 14f), "metal_panel", 2f);
        b.Scenery("rig.crane.window", deck, new Vector3(24.4f, 6.8f, 11.34f), new Vector3(26.2f, 7.7f, 11.4f), "window_glow", 0.9f);
        b.Scenery("rig.crane.jib", deck, new Vector3(26.6f, 7.2f, 12.4f), new Vector3(39f, 7.7f, 12.9f), "hazard_stripes", 1f);
        b.Scenery("rig.crane.light", deck, new Vector3(38.8f, 7.7f, 12.5f), new Vector3(39.1f, 8f, 12.8f), "lamp_glow", 0.3f);
        b.Scenery("rig.crane.cable", deck, new Vector3(38.5f, 3.4f, 12.6f), new Vector3(38.56f, 7.2f, 12.66f), "gun_black", 0.5f);
        b.Scenery("rig.crane.hook", deck, new Vector3(38.3f, 3f, 12.4f), new Vector3(38.8f, 3.4f, 12.9f), "hull_rust", 0.5f);

        // Tanks, pipe racks and containers across the rest of the plate.
        b.Scenery("rig.tank.1", plate, new Vector3(-9f, PlateTop, 14f), new Vector3(-5.4f, 3f, 17.6f), "hull_rust", 2.4f);
        b.Scenery("rig.tank.2", plate, new Vector3(-4.6f, PlateTop, 14f), new Vector3(-1f, 3f, 17.6f), "hull_rust", 2.4f);
        b.Scenery("rig.tank.walk", plate, new Vector3(-9.2f, 3f, 15.4f), new Vector3(-0.8f, 3.12f, 16.2f), "grating", 1f);
        b.Scenery("rig.rack.north", plate, new Vector3(-12f, PlateTop, 10.4f), new Vector3(9f, 0.7f, 12f), "pipes", 1.2f);
        b.Scenery("rig.rack.south", plate, new Vector3(-12f, PlateTop, 23f), new Vector3(12f, 1f, 24.6f), "pipes", 1.2f);
        b.Scenery("rig.rack.riser", plate, new Vector3(2f, 0.7f, 11.4f), new Vector3(2.5f, 3.6f, 11.9f), "pipes", 1.2f);
        b.Scenery("rig.container.1", deck, new Vector3(22.6f, PlateTop, 21f), new Vector3(28.6f, 2.1f, 23.4f), "crate_metal", 2.4f);
        b.Scenery("rig.container.2", deck, new Vector3(23.4f, PlateTop, 24f), new Vector3(29.4f, 2.1f, 26.4f), "hull_plate", 2.4f);
        b.Scenery("rig.container.3", deck, new Vector3(23f, 2.1f, 21.2f), new Vector3(29f, 4.7f, 23.6f), "crate_wood", 2.4f);

        // The flare: a boom out from the plate's south-west corner over the sea, a stack at its tip, and
        // a flame three metres tall that is the brightest thing on the rig.
        b.Scenery("rig.flare.boom", plate, new Vector3(-31f, PlateTop - 0.5f, 25.8f), new Vector3(-14f, PlateTop - 0.1f, 26.2f), "hull_rust", 1.5f);
        b.Scenery("rig.flare.boom.under", plate, new Vector3(-22f, PlateTop - 0.9f, 25.9f), new Vector3(-14f, PlateTop - 0.5f, 26.1f), "hull_rust", 1.5f);
        b.Scenery("rig.flare.tip", plate, new Vector3(-31.3f, PlateTop - 0.1f, 25.7f), new Vector3(-30.7f, 2f, 26.3f), "hull_rust", 0.6f);
        b.Scenery("rig.flare.flame", plate, new Vector3(-32.6f, 2f, 25.98f), new Vector3(-29.4f, 5.2f, 26.02f), "flame_glow", 3.2f);
        b.Scenery("rig.flare.flame.across", plate, new Vector3(-31.02f, 2f, 24.4f), new Vector3(-30.98f, 5.2f, 27.6f), "flame_glow", 3.2f);

        // A lifeboat on two davits outside the deck's north rail, in the north flood's light.
        // Slung low and a boat's width off the rail, so from the deck you look down into it and not at a wall of it.
        b.Scenery("rig.lifeboat.hull", deck, new Vector3(24.8f, -0.9f, -12.6f), new Vector3(30f, 0.4f, -10.6f), "cloth_orange", 2f);
        b.Scenery("rig.lifeboat.cover", deck, new Vector3(25.6f, 0.4f, -12.4f), new Vector3(29.2f, 0.75f, -10.8f), "cloth_grey", 2f);
        foreach (float x in (float[])[25.2f, 29.4f])
        {
            b.Scenery($"rig.davit.post.{x:0}", deck, new Vector3(x, -0.02f, -9.55f), new Vector3(x + 0.2f, 2.6f, -9.35f), "hull_rust", 1f);
            b.Scenery($"rig.davit.arm.{x:0}", deck, new Vector3(x, 2.4f, -11.7f), new Vector3(x + 0.2f, 2.6f, -9.35f), "hull_rust", 1f);
            b.Scenery($"rig.davit.fall.{x:0}", deck, new Vector3(x + 0.07f, 0.4f, -11.63f), new Vector3(x + 0.13f, 2.4f, -11.57f), "gun_black", 0.5f);
        }

        // The deck's own plate, under its rails: from the east gantry the rails showed with nothing under them.
        b.Scenery("rig.deck.slab", plate, new Vector3(22f, PlateTop - 0.5f, -9.3f), new Vector3(40.3f, -0.02f, 9.3f), "hull_plate", 4f);
        b.Scenery("rig.deck.strut.n", plate, new Vector3(34f, LowerTop + 0.2f, -6f), new Vector3(34.4f, PlateTop - 0.5f, -5.6f), "hull_rust", 2f);
        b.Scenery("rig.deck.strut.s", plate, new Vector3(34f, LowerTop + 0.2f, 5.6f), new Vector3(34.4f, PlateTop - 0.5f, 6f), "hull_rust", 2f);
    }

    /// <summary>
    /// Under the rig: girders and pipe runs over the gantries, braces on all four sides, a collar at the
    /// foot of each leg, rails by the ladder's head, and the pontoon's bits.
    /// </summary>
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

        // Braces between the legs on the east and west sides, to match the north and south ones, and
        // a collar round the foot of each leg where it meets the water.
        b.Scenery("rig.brace.west", under, new Vector3(-12.3f, SeaY + 1.4f, 3f), new Vector3(-11.7f, SeaY + 2f, 24.5f), "hull_rust", 2f);
        b.Scenery("rig.brace.east", under, new Vector3(28.7f, SeaY + 1.4f, 3f), new Vector3(29.3f, SeaY + 2f, 24.5f), "hull_rust", 2f);
        foreach ((string id, float x, float z) in new[] { ("nw", -13.5f, 0f), ("ne", 27.5f, 0f), ("sw", -13.5f, 24.5f), ("se", 27.5f, 24.5f) })
        {
            b.Scenery($"rig.caisson.{id}", under, new Vector3(x - 0.6f, SeaY - 2f, z - 0.6f), new Vector3(x + 3.6f, SeaY + 0.7f, z + 3.6f), "hull_rust", 3f);
        }

        // Pipes along the outside of the lower rooms, either side of the spur, and down the west side.
        b.Scenery("rig.pipes.south.w", under, new Vector3(3.7f, LowerY + 2.1f, 15.9f), new Vector3(8.9f, LowerY + 2.7f, 16.15f), "pipes", 0.8f);
        b.Scenery("rig.pipes.south.e", under, new Vector3(12.1f, LowerY + 2.1f, 15.9f), new Vector3(17.3f, LowerY + 2.7f, 16.15f), "pipes", 0.8f);
        b.Scenery("rig.pipes.west", under, new Vector3(3.42f, LowerY + 0.4f, 3f), new Vector3(3.7f, LowerY + 1f, 15.6f), "pipes", 0.8f);

        // By the lower door: a lifebelt and a warning board.
        b.Scenery("rig.lifebelt.door", under, new Vector3(8.1f, LowerY + 0.9f, 15.89f), new Vector3(8.8f, LowerY + 1.6f, 15.93f), "lifebelt", 0.7f);
        b.Scenery("rig.sign.door", under, new Vector3(10.25f, LowerY + 2.15f, 15.89f), new Vector3(10.75f, LowerY + 2.65f, 15.93f), "sign_danger", 0.5f);

        // Rails either side of the ladder's head, where the walk's south edge is open over the drop to
        // the pontoon. That edge is an opening on Gavin's map: you can step off it and land by the boat,
        // and the level check rightly calls anything solid there "in the way". So the rails are drawn
        // and do not stop anyone: they are listed under the pontoon's room, which they stand outside of,
        // so no body on the walk meets them. (The first pass listed them under the walk, where they
        // were a wall. Whether that edge should be shut is a question for Gavin: see the round file.)
        b.Scenery("rig.rail.ladder.w", BoatRoom, new Vector3(-6f, LowerY, 19.94f), new Vector3(-3.5f, LowerY + 1.1f, 19.98f), "railing", 1.1f);
        b.Scenery("rig.rail.ladder.e", BoatRoom, new Vector3(-2.5f, LowerY, 19.94f), new Vector3(0f, LowerY + 1.1f, 19.98f), "railing", 1.1f);

        // The pontoon: a coil of rope by the bollard (a thing to walk round, so a prop), and a painted
        // strip flat at the ladder's foot. The boat's riding light is a glass on the boat: the lamp
        // that was put on the pontoon's floor for it lit the start as bright as day.
        b.Prop("boat.rope", BoatRoom, new Vector3(-5.2f, PontoonY, 22.5f), new Vector3(-4.6f, PontoonY + 0.25f, 23.1f), "drum", 0.6f);
        b.Scenery("boat.strip", BoatRoom, new Vector3(-3.7f, PontoonY, 20f), new Vector3(-2.3f, PontoonY + 0.02f, 20.5f), "hazard_stripes", 0.7f);
        b.Scenery("boat.riding.mast", BoatRoom, new Vector3(-3.04f, SeaY + 0.55f, 24.66f), new Vector3(-2.96f, SeaY + 1.2f, 24.74f), "gun_steel", 0.3f);
        b.Scenery("boat.riding.lamp", BoatRoom, new Vector3(-3.1f, SeaY + 1.2f, 24.6f), new Vector3(-2.9f, SeaY + 1.4f, 24.8f), "lamp_glow", 0.3f);

        // The red lamp on the leg sits in a housing bolted to the leg's face, with its glass underneath.
        b.Scenery("boat.lamp.housing", BoatRoom, new Vector3(-1.4f, PontoonY + 2.5f, 20f), new Vector3(-0.6f, PontoonY + 2.8f, 20.5f), "hull_rust", 0.6f);
        b.Scenery("boat.lamp.glass", BoatRoom, new Vector3(-1.2f, PontoonY + 2.42f, 20.08f), new Vector3(-0.8f, PontoonY + 2.5f, 20.4f), "lamp_glow", 0.4f);
    }

    /// <summary>The deck and the helipad: an H that shows at night, edge lights, a windsock; a hose reel, painted strips and lifebelts.</summary>
    private static void DressDeck(LevelBuilder b)
    {
        const string deck = "deck.main";

        // The H, flat on the pad inside its ring, in a paint that shows in the dark: the pad's middle is
        // unlit on purpose, and a white H there could not be read.
        b.Scenery("deck.pad.h.w", PadRoom, new Vector3(34.6f, 0f, -2f), new Vector3(35.1f, 0.03f, 2f), "lamp_glow", 1f);
        b.Scenery("deck.pad.h.e", PadRoom, new Vector3(36.9f, 0f, -2f), new Vector3(37.4f, 0.03f, 2f), "lamp_glow", 1f);
        b.Scenery("deck.pad.h.bar", PadRoom, new Vector3(35.1f, 0f, -0.25f), new Vector3(36.9f, 0.03f, 0.25f), "lamp_glow", 1f);

        // Six low green lights along the pad's rails, set in the plate.
        (float X, float Z)[] lights = [(33f, -8.7f), (36f, -8.7f), (39f, -8.7f), (33f, 8.7f), (36f, 8.7f), (39.6f, 0f)];
        for (int i = 0; i < lights.Length; i++)
        {
            (float x, float z) = lights[i];
            b.Lamp($"deck.pad.light.{i + 1}", PadRoom, new Vector3(x, 0.02f, z), DimLamp, 2.6f, breakable: false);
        }

        // A windsock on its pole at the pad's north-west corner. It hangs: the night is flat calm.
        b.Scenery("deck.windsock.pole", deck, new Vector3(31.6f, 0f, -8.9f), new Vector3(31.7f, 4.6f, -8.8f), "hull_rust");
        b.Scenery("deck.windsock", deck, new Vector3(31.7f, 3.2f, -8.96f), new Vector3(31.94f, 4.5f, -8.74f), "cloth_orange", 0.6f);

        // On the wall by the hub door: a hose reel, two lifebelts, a muster board, and a painted threshold. Strips at the rails' feet.
        b.Scenery("deck.hose", deck, new Vector3(22.32f, 0.9f, 5f), new Vector3(22.7f, 1.5f, 5.6f), "drum", 0.6f);
        b.Scenery("deck.hose.pipe", deck, new Vector3(22.32f, 0f, 5.25f), new Vector3(22.42f, 0.9f, 5.35f), "pipes", 0.4f);
        b.Scenery("deck.lifebelt.n", deck, new Vector3(22.32f, 1.1f, -4.5f), new Vector3(22.37f, 1.8f, -3.8f), "lifebelt", 0.7f);
        b.Scenery("deck.lifebelt.s", deck, new Vector3(22.32f, 1.1f, 6.9f), new Vector3(22.37f, 1.8f, 7.6f), "lifebelt", 0.7f);
        b.Scenery("deck.threshold", deck, new Vector3(22.3f, 0f, -0.9f), new Vector3(23.1f, 0.015f, 0.9f), "hazard_stripes", 0.7f);
        b.Scenery("deck.strip.n", deck, new Vector3(22.3f, 0f, -9f), new Vector3(32f, 0.015f, -8.7f), "hazard_stripes", 0.7f);
        b.Scenery("deck.strip.s", deck, new Vector3(22.3f, 0f, 8.7f), new Vector3(32f, 0.015f, 9f), "hazard_stripes", 0.7f);
        b.Scenery("deck.board.muster", deck, new Vector3(22.32f, 1.3f, 2.4f), new Vector3(22.36f, 2.1f, 3.2f), "notice_board", 0.8f);
    }
}
