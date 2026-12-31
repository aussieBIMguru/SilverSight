using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Everything in the house that is not a flat: the stairs (a number and a colour to every floor, so you
// know where you are), the bars and the places for charges, the cellar and the culvert, the roof, and
// the street and yard outside. Most of it came from the first hostile review (24 Dec 2026), which found
// the stairwells bunkers, the coal two black boxes, the culvert a dead end and the street a blank court.
public static partial class Safehouse
{
    private static void Furnish(LevelBuilder b)
    {
        FurnishFlats(b);
        FurnishStairs(b);
        PlaceDefences(b);
        FurnishCellar(b);
        FurnishRoof(b);
        FurnishOutside(b);
    }

    /// <summary>The texture of the enamel number on a floor's landings.</summary>
    private static string PlateOf(int floor) => floor switch { 1 => "floor_1", 2 => "floor_2", 3 => "floor_3", _ => "floor_g" };

    /// <summary>
    /// Each landing: a lamp, its floor's number by the flat door, a dado in the floor's colour, a radiator
    /// under the window, a fire bucket (plain steel: only fuel drums are red), a doormat, and whatever the
    /// people on that floor leave out there.
    /// </summary>
    private static void FurnishStairs(LevelBuilder b)
    {
        for (int floor = Ground; floor <= Top; floor++)
        {
            float y = FloorY(floor);
            string colour = ClothOf(floor);
            foreach (bool west in (bool[])[true, false])
            {
                string landing = Landing(floor, west);
                float middle = west ? 1.8f : 22.2f, outer = west ? 0f : Width, inner = west ? WestX1 : EastX0, into = west ? 1f : -1f;
                b.Lamp($"{landing}.lamp", landing, new Vector3(middle, y + Ceiling - 0.15f, 3.2f), DimLamp, 8f);

                // The number, on the wall beside the flat's door, and the dado round three walls.
                b.Scenery($"{landing}.number", landing, new Vector3(MathF.Min(inner, inner - into * 0.04f), y + 1.45f, 4f), new Vector3(MathF.Max(inner, inner - into * 0.04f), y + 2f, 4.55f), PlateOf(floor), 0.55f);
                b.Scenery($"{landing}.dado.outer", landing, new Vector3(MathF.Min(outer, outer + into * 0.03f), y, 0f), new Vector3(MathF.Max(outer, outer + into * 0.03f), y + 1.1f, LandingZ1), colour, 1.1f);
                b.Scenery($"{landing}.dado.street", landing, new Vector3(MathF.Min(outer, inner), y, 0f), new Vector3(MathF.Max(outer, inner), y + (floor >= 1 ? 0.95f : 1.1f), 0.03f), colour, 1.1f);
                b.Scenery($"{landing}.dado.rail", landing, new Vector3(MathF.Min(outer, outer + into * 0.05f), y + 1.1f, 0f), new Vector3(MathF.Max(outer, outer + into * 0.05f), y + 1.16f, LandingZ1), "joinery", 1f);

                b.Prop($"{landing}.radiator", landing, new Vector3(middle - 0.6f, y + 0.1f, 0.03f), new Vector3(middle + 0.6f, y + 0.75f, 0.2f), "hull_plate", 0.4f);
                b.Prop($"{landing}.bucket", landing, new Vector3(west ? 0.15f : Width - 0.5f, y, 5.2f), new Vector3(west ? 0.5f : Width - 0.15f, y + 0.38f, 5.55f), "hull_plate", 0.5f);
                b.Scenery($"{landing}.mat", landing, new Vector3(MathF.Min(inner - into * 0.9f, inner - into * 0.1f), y, 2.5f), new Vector3(MathF.Max(inner - into * 0.9f, inner - into * 0.1f), y + 0.02f, 3.5f), "rug", 1f);

                // What each floor's people leave on the stairs.
                (float x0, float x1) = west ? (0.15f, 1.1f) : (Width - 1.1f, Width - 0.15f);
                switch (floor, west)
                {
                    case (Ground, true):
                        b.Scenery($"{landing}.down", landing, new Vector3(0.7f, y + 2.2f, LandingZ1 - 0.05f), new Vector3(1.3f, y + 2.5f, LandingZ1 - 0.01f), "sign_exit_left", 0.6f);
                        break;
                    case (Ground, false):
                        b.Prop($"{landing}.pram", landing, new Vector3(x0, y, 1f), new Vector3(x1, y + 0.9f, 1.8f), "cloth_grey", 0.8f);
                        break;
                    case (1, true):
                        b.Prop($"{landing}.pushchair", landing, new Vector3(x0, y, 0.9f), new Vector3(x1 - 0.2f, y + 0.8f, 1.6f), "cloth_green", 0.8f);
                        b.Scenery($"{landing}.boots", landing, new Vector3(2.6f, y, 1.9f), new Vector3(3.4f, y + 0.25f, 2.2f), "cloth_black", 0.4f);
                        break;
                    case (1, false):
                        b.Prop($"{landing}.toolbox", landing, new Vector3(x0, y, 1f), new Vector3(x1, y + 0.4f, 1.5f), "hull_rust", 0.6f);
                        b.Scenery($"{landing}.steps", landing, new Vector3(Width - 0.12f, y, 2.2f), new Vector3(Width - 0.04f, y + 1.8f, 2.7f), "ladder", 0.5f);
                        break;
                    case (2, true):
                        b.Prop($"{landing}.bicycle", landing, new Vector3(0.12f, y, 0.9f), new Vector3(0.36f, y + 1f, 2.5f), "gun_black", 0.6f);
                        b.Scenery($"{landing}.books", landing, new Vector3(2.9f, y, 1.6f), new Vector3(3.4f, y + 0.4f, 2f), "bookshelf", 0.5f);
                        break;
                    case (2, false):
                        b.Prop($"{landing}.plantstand", landing, new Vector3(x0, y, 1f), new Vector3(x0 + 0.45f, y + 0.7f, 1.45f), "wood_polished", 0.4f);
                        b.Scenery($"{landing}.plant", landing, new Vector3(x0 - 0.1f, y + 0.7f, 0.9f), new Vector3(x0 + 0.55f, y + 1.5f, 1.55f), "foliage", 0.6f);
                        break;
                    case (Top, true):
                        b.Prop($"{landing}.crate", landing, new Vector3(x0, y, 1f), new Vector3(x1, y + 0.6f, 1.8f), "crate_wood", 0.8f);
                        break;
                    default:
                        b.Prop($"{landing}.sheeted", landing, new Vector3(x0, y, 0.9f), new Vector3(x1, y + 1.2f, 2.2f), "cloth_white", 1f);
                        break;
                }

                if (floor == Ground)
                {
                    b.Scenery($"{landing}.picture", landing, new Vector3(middle - 0.45f, y + 1.3f, 0.03f), new Vector3(middle + 0.45f, y + 2.2f, 0.07f), "picture", 0.9f);
                }
            }
        }

        // The cellar stair's landing: a sign, and coal dust.
        float cellar = FloorY(Cellar);
        b.Scenery("cellar.west.sign", Landing(Cellar, true), new Vector3(WestX1 - 0.05f, cellar + 2.2f, 2.7f), new Vector3(WestX1 - 0.01f, cellar + 2.5f, 3.3f), "sign_exit", 0.6f);
        b.Prop("cellar.west.sack", Landing(Cellar, true), new Vector3(0.2f, cellar, 0.3f), new Vector3(1.3f, cellar + 0.5f, 1f), "cloth_grey", 0.8f);
    }

    /// <summary>
    /// The bars and the places for charges. Each flat's landing door has a bar on the flat's side, and so
    /// has the door in the party wall; beside each landing door, on the stair side, a charge can be set.
    /// </summary>
    private static void PlaceDefences(LevelBuilder b)
    {
        for (int floor = 1; floor <= Top; floor++)
        {
            float y = FloorY(floor);
            foreach (bool west in (bool[])[true, false])
            {
                string inside = Room(floor, west ? "a.front" : "b.front");
                float wallX = west ? AX0 + 0.04f : BX1 - 0.04f, stairX = west ? WestX1 - 0.04f : EastX0 + 0.04f;
                b.Device(new DeviceDef
                {
                    Id = Bar(west ? "west" : "east", floor), Room = inside, Position = new Vector3(wallX, y + 1.2f, BarBesideDoor(3f, -1f)), Kind = DeviceKind.DoorBar, Door = LandingDoor(west),
                });
                b.Device(new DeviceDef
                {
                    Id = ChargeSpot(floor, west), Room = Landing(floor, west), Position = new Vector3(stairX, y + 0.45f, BarBesideDoor(3f, 1f)), Kind = DeviceKind.PlantSpot,
                    Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
                });
            }

            b.Device(new DeviceDef
            {
                Id = Bar("party", floor), Room = Room(floor, "a.back"), Position = new Vector3(AX1 - 0.04f, y + 1.2f, BarBesideDoor(9f, 1f)), Kind = DeviceKind.DoorBar, Door = PartyDoor,
            });
        }

        // The ground floor's two outside doors can be barred from inside; a charge can go in the back room and in the cellar.
        b.Device(new DeviceDef { Id = Bar("street"), Room = Room(Ground, "a.front"), Position = new Vector3(BarBesideDoor(8f, 1f), 1.2f, 0.04f), Kind = DeviceKind.DoorBar, Door = StreetDoor });
        b.Device(new DeviceDef { Id = Bar("yard"), Room = Room(Ground, "a.back"), Position = new Vector3(BarBesideDoor(8f, 1f), 1.2f, Depth - 0.04f), Kind = DeviceKind.DoorBar, Door = YardDoor });
        b.Device(new DeviceDef
        {
            Id = "charge.back", Room = Room(Ground, "b.back"), Position = new Vector3(BX0 + 0.04f, 0.45f, BarBesideDoor(9f, 1f)), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
        });
        b.Device(new DeviceDef
        {
            Id = "charge.cellar", Room = "cellar.coal", Position = new Vector3(AX0 + 0.04f, FloorY(Cellar) + 0.45f, BarBesideDoor(3f, 1f)), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Trip = true,
        });

        // The house guns, where they always were: against the gun room's yard wall. And the one vest, upstairs.
        b.Weapon("safehouse.rifle", Room(Ground, "b.back"), new Vector3(18.6f, 0f, 10.7f), "kolt_varga_74");
        b.Weapon("safehouse.shotgun", Room(Ground, "b.back"), new Vector3(19.4f, 0f, 10.7f), "harrow12");
        b.Item("safehouse.vest", Room(2, "b.back"), new Vector3(18f, FloorY(2), 10.3f), ItemKind.Armour);
    }

    /// <summary>The cellar: coal in a heap under its chute, the boiler, and the culvert with water in it running off to a grating.</summary>
    private static void FurnishCellar(LevelBuilder b)
    {
        float cellar = FloorY(Cellar);

        // Coal: a heap that climbs to the street wall under the chute, in steps, with spill round its foot.
        (float X0, float Z0, float X1, float Z1, float H)[] heap =
        [
            (5.2f, 0.15f, 10.2f, 2.9f, 0.45f), (5.7f, 0.15f, 9.6f, 2.3f, 0.85f), (6.3f, 0.15f, 9f, 1.6f, 1.25f), (6.9f, 0.15f, 8.4f, 0.9f, 1.6f),
        ];
        for (int i = 0; i < heap.Length; i++)
        {
            (float x0, float z0, float x1, float z1, float h) = heap[i];
            if (i == 0)
            {
                b.Prop("coal.heap", "cellar.coal", new Vector3(x0, cellar, z0), new Vector3(x1, cellar + h, z1), "coal", 1.2f);
            }
            else
            {
                b.Scenery($"coal.heap.{i + 1}", "cellar.coal", new Vector3(x0, cellar, z0), new Vector3(x1, cellar + h, z1), "coal", 1.2f);
            }
        }

        b.Scenery("coal.spill", "cellar.coal", new Vector3(4.8f, cellar, 2.9f), new Vector3(8.2f, cellar + 0.08f, 3.6f), "coal", 1.2f);
        b.Scenery("coal.chute", "cellar.coal", new Vector3(7.2f, cellar + 1.9f, 0.02f), new Vector3(8.1f, cellar + 2.6f, 0.5f), "hull_plate", 0.6f);
        b.Prop("coal.sacks", "cellar.coal", new Vector3(10.4f, cellar, 0.3f), new Vector3(11.6f, cellar + 0.7f, 1.5f), "cloth_grey", 0.8f);
        b.Scenery("coal.shovel", "cellar.coal", new Vector3(5f, cellar, 3.7f), new Vector3(5.2f, cellar + 0.08f, 5f), "hull_rust", 0.5f);
        b.Prop("cellar.racks", "cellar.coal", new Vector3(4f, cellar, 6.2f), new Vector3(4.5f, cellar + 1.9f, 11.6f), "joinery", 0.9f);
        b.Prop("cellar.bench", "cellar.coal", new Vector3(8.6f, cellar, 11.1f), new Vector3(11.6f, cellar + 0.9f, 11.85f), "joinery", 1.2f);
        b.Crate("cellar.crate.3", "cellar.coal", new Vector3(10.2f, cellar, 7.4f), new Vector3(11.3f, cellar + 1f, 8.5f), 20f);
        b.Scenery("cellar.jars", "cellar.coal", new Vector3(4.05f, cellar + 1.1f, 7f), new Vector3(4.45f, cellar + 1.4f, 10.6f), "glass", 0.4f);

        b.Prop("boiler", "cellar.boiler", new Vector3(13.2f, cellar, 0.4f), new Vector3(15.8f, cellar + 2f, 2.6f), "hull_rust", 1.2f);
        b.Scenery("boiler.door", "cellar.boiler", new Vector3(14.1f, cellar + 0.4f, 2.6f), new Vector3(14.9f, cellar + 1f, 2.66f), "lamp_glow", 0.6f);
        b.Scenery("boiler.gauge", "cellar.boiler", new Vector3(15.1f, cellar + 1.3f, 2.6f), new Vector3(15.45f, cellar + 1.65f, 2.65f), "brass", 0.35f);
        b.Prop("boiler.pipes", "cellar.boiler", new Vector3(15.8f, cellar + 1.6f, 1.2f), new Vector3(20f, cellar + 1.9f, 1.5f), "pipes", 0.8f);
        b.Prop("cellar.tank", "cellar.boiler", new Vector3(16.4f, cellar, 0.4f), new Vector3(19.6f, cellar + 1.5f, 1.9f), "hull_plate", 1.2f);
        b.Prop("cellar.shelves", "cellar.boiler", new Vector3(12.25f, cellar, 7.6f), new Vector3(12.7f, cellar + 1.9f, 11.6f), "joinery", 0.9f);
        b.Scenery("culvert.sign", "cellar.boiler", new Vector3(BX1 - 0.06f, cellar + 2.15f, 5.7f), new Vector3(BX1 - 0.02f, cellar + 2.45f, 6.3f), "sign_exit", 0.6f);
        b.Crate("cellar.crate.1", "cellar.boiler", new Vector3(17.6f, cellar, 9.6f), new Vector3(18.7f, cellar + 1f, 10.7f), 12f);
        b.Crate("cellar.crate.2", "cellar.boiler", new Vector3(13f, cellar, 10.2f), new Vector3(14.1f, cellar + 0.9f, 11.3f), -8f);
        b.Scenery("cellar.pipes.coal", "cellar.coal", new Vector3(AX0, cellar + 2.4f, 5.9f), new Vector3(AX1, cellar + 2.6f, 6.1f), "pipes", 0.8f);
        b.Scenery("cellar.pipes.boiler", "cellar.boiler", new Vector3(BX0, cellar + 2.4f, 3.4f), new Vector3(BX1, cellar + 2.6f, 3.6f), "pipes", 0.8f);
        b.Scenery("cellar.pipes.down", "cellar.boiler", new Vector3(14.3f, cellar + 2f, 3.4f), new Vector3(14.5f, cellar + 2.5f, 3.6f), "pipes", 0.8f);

        // The culvert: a walkway down one side, water along the other, and at the far end the grating to the canal.
        float tunnelEnd = Width + 13f;
        foreach ((string room, float x0, float x1) in new[] { (Culvert, EastX0, Width + 3f), (CulvertTunnel, Width + 3f, tunnelEnd) })
        {
            b.Scenery($"{room}.water", room, new Vector3(x0, cellar + 0.01f, 5.9f), new Vector3(x1, cellar + 0.04f, 7.5f), "sea", 3f);
            b.Scenery($"{room}.kerb", room, new Vector3(x0, cellar, 5.78f), new Vector3(x1, cellar + 0.1f, 5.9f), "concrete_wall", 1f);
            b.Scenery($"{room}.pipe", room, new Vector3(x0, cellar + 1.8f, 4.52f), new Vector3(x1, cellar + 2f, 4.7f), "pipes", 0.8f);
        }

        b.Scenery("culvert.grating", CulvertTunnel, new Vector3(tunnelEnd - 0.06f, cellar, 4.5f), new Vector3(tunnelEnd - 0.01f, cellar + 2.2f, 7.5f), "grating", 1.1f);
        b.Scenery("culvert.canal", CulvertTunnel, new Vector3(tunnelEnd - 0.01f, cellar, 4.5f), new Vector3(tunnelEnd, cellar + 2.2f, 7.5f), "sea", 3f);
        b.Prop("culvert.barrel", CulvertTunnel, new Vector3(Width + 12f, cellar, 6.6f), new Vector3(Width + 12.7f, cellar + 0.9f, 7.3f), "hull_rust", 0.6f);
    }

    /// <summary>The roof: chimney stacks to fight round, pots, a skylight, a pigeon loft, an aerial; and the next house's roof beyond.</summary>
    private static void FurnishRoof(LevelBuilder b)
    {
        float roof = FloorY(Roof), pots = roof + 2.2f;
        foreach (float x in (float[])[7.4f, 8.2f, 15.4f, 16.2f])
        {
            b.Scenery($"roof.pot.{x * 10f:0}", RoofMain, new Vector3(x, pots, 5.7f), new Vector3(x + 0.38f, pots + 0.55f, 6.08f), "hull_rust", 0.4f);
        }

        b.Prop("roof.stack.1", RoofMain, new Vector3(7.2f, roof, 5.2f), new Vector3(8.8f, roof + 2.2f, 6.8f), "stucco", 1.6f);
        b.Prop("roof.stack.2", RoofMain, new Vector3(15.2f, roof, 5.2f), new Vector3(16.8f, roof + 2.2f, 6.8f), "stucco", 1.6f);
        b.Prop("roof.tank", RoofMain, new Vector3(11f, roof, 0.5f), new Vector3(13f, roof + 1.3f, 2.1f), "hull_rust", 1f);
        b.Prop("roof.skylight", RoofMain, new Vector3(18.4f, roof, 1.6f), new Vector3(20.6f, roof + 0.55f, 3.4f), "window_lit", 1.8f);
        b.Prop("roof.loft", RoofMain, new Vector3(21.6f, roof, 9.6f), new Vector3(23.6f, roof + 1.5f, 11.6f), "joinery", 1f);
        b.Prop("roof.vent", RoofMain, new Vector3(10.6f, roof, 9.8f), new Vector3(11.3f, roof + 0.9f, 10.5f), "hull_plate", 0.6f);
        b.Scenery("roof.aerial", RoofMain, new Vector3(4.4f, roof, 10.9f), new Vector3(4.48f, roof + 3.6f, 10.98f), "gun_steel", 0.3f);
        b.Scenery("roof.aerial.arm", RoofMain, new Vector3(3.9f, roof + 3.2f, 10.92f), new Vector3(5f, roof + 3.26f, 10.96f), "gun_steel", 0.3f);
        // The line hangs between two posts (it hung in the air: Gavin, 24 Dec 2026).
        b.Prop("roof.line.post.1", RoofMain, new Vector3(8.92f, roof, 3.875f), new Vector3(9f, roof + 1.96f, 3.955f), "joinery", 0.5f);
        b.Prop("roof.line.post.2", RoofMain, new Vector3(15f, roof, 3.875f), new Vector3(15.08f, roof + 1.96f, 3.955f), "joinery", 0.5f);
        b.Scenery("roof.line", RoofMain, new Vector3(9f, roof + 1.9f, 3.9f), new Vector3(15f, roof + 1.93f, 3.93f), "gun_black", 0.5f);
        b.Scenery("roof.sheet", RoofMain, new Vector3(10f, roof + 0.7f, 3.88f), new Vector3(12.4f, roof + 1.9f, 3.94f), "cloth_white", 1f);

        // Next door's roof: a stack big enough for five men to stand behind, a skylight, more pots.
        b.Prop("next.stack", NextRoof, new Vector3(Width + 2.4f, roof, 3.2f), new Vector3(Width + 4.2f, roof + 2.4f, 9f), "stucco", 1.6f);
        b.Prop("next.skylight", NextRoof, new Vector3(Width + 6f, roof, 0.8f), new Vector3(Width + 8f, roof + 0.5f, 2.4f), "window_pane", 1.8f);
        foreach (float z in (float[])[4f, 5.6f, 7.2f])
        {
            b.Scenery($"next.pot.{z * 10f:0}", NextRoof, new Vector3(Width + 3.1f, roof + 2.4f, z), new Vector3(Width + 3.5f, roof + 2.95f, z + 0.4f), "hull_rust", 0.4f);
        }

        // The houses either side and across the way: only looked at, from a window or the roof.
        float high = roof + 0.8f;
        b.Scenery("next.west", RoofMain, new Vector3(-24f, -0.3f, 0f), new Vector3(-0.05f, high - 0.6f, Depth), "stucco", Storey);
        b.Scenery("next.east.under", RoofMain, new Vector3(Width + 0.05f, -0.3f, 0f), new Vector3(Width + 9f, roof - 0.05f, Depth), "stucco", Storey);
        b.Scenery("next.east", RoofMain, new Vector3(Width + 9f, -0.3f, 0f), new Vector3(Width + 30f, high + 1.6f, Depth), "stucco", Storey);
        b.Scenery("across.street", RoofMain, new Vector3(-24f, -0.3f, -21f), new Vector3(Width + 30f, high + 1f, -9.2f), "tenement", Storey);
        b.Scenery("across.yard", RoofMain, new Vector3(-24f, -0.3f, Depth + 8.2f), new Vector3(Width + 30f, high - 1f, Depth + 20f), "tenement", Storey);
    }

    /// <summary>
    /// The street and the yard. The street has a pavement and a kerb, lamps at the kerb on arms, a van, a
    /// car, a cart and a shut kiosk; number 14 has its number by the door, and its real windows have
    /// frames and glass on the outside where the front used to carry painted ones a stride off.
    /// </summary>
    private static void FurnishOutside(LevelBuilder b)
    {
        // Pavements either side, a hand high, and the arch the street's men wait in.
        b.Scenery("street.pavement", Street, new Vector3(-6f, 0f, -1.9f), new Vector3(Width + 6f, 0.1f, -Wall), "concrete_floor", 1.5f);
        b.Scenery("street.pavement.far", Street, new Vector3(-6f, 0f, -9f), new Vector3(Width + 6f, 0.1f, -7.9f), "concrete_floor", 1.5f);
        b.Scenery("street.number", Street, new Vector3(9f, 1.5f, -Wall - 0.05f), new Vector3(9.5f, 2f, -Wall - 0.01f), "sign_14", 0.5f);
        b.Scenery("street.step", Street, new Vector3(7.2f, 0f, -0.75f), new Vector3(8.8f, 0.16f, -Wall), "wall_stone", 1f);
        foreach (float x in (float[])[4f, 20f])
        {
            b.Prop($"street.post.{x:0}", Street, new Vector3(x - 0.08f, 0f, -1.98f), new Vector3(x + 0.08f, 4.7f, -1.82f), "hull_rust", 0.5f);
            b.Scenery($"street.arm.{x:0}", Street, new Vector3(x - 0.04f, 4.62f, -2.6f), new Vector3(x + 0.04f, 4.7f, -1.9f), "hull_rust", 0.5f);
        }

        b.Prop("street.van", Street, new Vector3(13.5f, 0f, -7.4f), new Vector3(18.2f, 2.1f, -5.3f), "metal_panel", 1.5f);
        b.Prop("street.cart", Street, new Vector3(0.6f, 0f, -6.6f), new Vector3(2.8f, 1.1f, -5.2f), "crate_wood", 1.1f);
        b.Prop("street.car", Street, new Vector3(21.6f, 0f, -3.9f), new Vector3(25.8f, 1.35f, -2.2f), "hull_plate", 1.4f);
        b.Prop("street.car.roof", Street, new Vector3(22.6f, 1.35f, -3.8f), new Vector3(24.9f, 1.75f, -2.3f), "gun_black", 0.6f);
        b.Prop("street.kiosk", Street, new Vector3(-5.6f, 0f, -8.8f), new Vector3(-3.6f, 2.5f, -7.2f), "joinery", 1.2f);
        b.Scenery("street.kiosk.awning", Street, new Vector3(-5.8f, 2.5f, -9f), new Vector3(-3.4f, 2.65f, -6.6f), "cloth_green", 0.8f);
        b.Prop("street.trestle", Street, new Vector3(-5.4f, 0f, -5.6f), new Vector3(-5f, 1.05f, -2.4f), "hazard_stripes", 0.7f);
        b.Crate("street.crate.1", Street, new Vector3(3.1f, 0f, -5.6f), new Vector3(4f, 0.9f, -4.7f), 14f);
        b.Crate("street.crate.2", Street, new Vector3(9.8f, 0f, -8.3f), new Vector3(10.9f, 1f, -7.2f), -10f);
        b.Prop("street.bollard.1", Street, new Vector3(6.4f, 0f, -2.3f), new Vector3(6.7f, 0.8f, -2f), "hull_rust", 0.4f);
        b.Prop("street.bollard.2", Street, new Vector3(9.3f, 0f, -2.3f), new Vector3(9.6f, 0.8f, -2f), "hull_rust", 0.4f);
        b.Prop("street.pillar", Street, new Vector3(-0.2f, 0f, -2.6f), new Vector3(0.3f, 1.5f, -2.1f), "hull_rust", 0.5f);
        b.Scenery("street.arch.head", Street, new Vector3(Width + 5.9f, 3.2f, -7.2f), new Vector3(Width + 6f, 3.8f, -2.8f), "wall_stone", 1f);
        b.Prop("street.barrel", Street, new Vector3(Width + 4.6f, 0f, -8.8f), new Vector3(Width + 5.3f, 0.9f, -8.2f), "hull_rust", 0.6f);

        // Wheels and glass for the van and the car, so they are not boxes.
        foreach ((string id, float x0, float x1, float z0, float z1) in new[] { ("van", 13.5f, 18.2f, -7.4f, -5.3f), ("car", 21.6f, 25.8f, -3.9f, -2.2f) })
        {
            foreach (float x in (float[])[x0 + 0.5f, x1 - 1.1f])
            {
                b.Scenery($"street.{id}.wheel.{x * 10f:0}.a", Street, new Vector3(x, 0f, z0 - 0.06f), new Vector3(x + 0.6f, 0.6f, z0 + 0.02f), "gun_black", 0.5f);
                b.Scenery($"street.{id}.wheel.{x * 10f:0}.b", Street, new Vector3(x, 0f, z1 - 0.02f), new Vector3(x + 0.6f, 0.6f, z1 + 0.06f), "gun_black", 0.5f);
            }
        }

        b.Scenery("street.van.screen", Street, new Vector3(13.44f, 1.2f, -7.2f), new Vector3(13.5f, 1.9f, -5.5f), "window_lit", 1.7f);
        b.Scenery("street.van.stripe", Street, new Vector3(14.2f, 0.9f, -5.3f), new Vector3(18.2f, 1.1f, -5.26f), "cloth_green", 0.8f);
        b.Scenery("street.car.glass", Street, new Vector3(22.7f, 1.38f, -2.32f), new Vector3(24.8f, 1.72f, -2.28f), "window_pane", 2.1f);
        b.Scenery("street.car.glass.2", Street, new Vector3(22.7f, 1.38f, -3.82f), new Vector3(24.8f, 1.72f, -3.78f), "window_pane", 2.1f);

        // The house's own windows, on the outside of both fronts, where they really are: a stone surround,
        // and glass that is lit where someone is up.
        float[] columns = [WestX1 / 2f, AX0 + 2f, AX0 + 6f, Width - AX0 - 6f, Width - AX0 - 2f, (EastX0 + Width) / 2f];
        for (int floor = Ground; floor <= Top; floor++)
        {
            float y = FloorY(floor);
            for (int c = 0; c < columns.Length; c++)
            {
                bool landing = c is 0 or 5, flatB = c >= 3;
                bool onStreet = floor >= 1 || (!landing && flatB);
                bool onYard = !landing && (floor >= 1 || flatB);
                bool lit = !(floor == Top && flatB) && !(floor == Ground);
                string glass = landing ? "window_pane" : lit ? "window_glow" : "gun_black";
                float x = columns[c];
                if (onStreet)
                {
                    b.Scenery($"front.surround.{floor}.{c}", Street, new Vector3(x - HalfWindow - 0.12f, y + Sill - 0.12f, -Wall - 0.04f), new Vector3(x + HalfWindow + 0.12f, y + Head + 0.12f, -Wall - 0.01f), "wall_stone", 1f);
                    b.Scenery($"front.glass.{floor}.{c}", Street, new Vector3(x - HalfWindow, y + Sill, -Wall - 0.06f), new Vector3(x + HalfWindow, y + Head, -Wall - 0.04f), glass, 1.1f);
                }

                if (onYard)
                {
                    b.Scenery($"back.surround.{floor}.{c}", Yard, new Vector3(x - HalfWindow - 0.12f, y + Sill - 0.12f, Depth + Wall + 0.01f), new Vector3(x + HalfWindow + 0.12f, y + Head + 0.12f, Depth + Wall + 0.04f), "wall_stone", 1f);
                    b.Scenery($"back.glass.{floor}.{c}", Yard, new Vector3(x - HalfWindow, y + Sill, Depth + Wall + 0.04f), new Vector3(x + HalfWindow, y + Head, Depth + Wall + 0.06f), glass, 1.1f);
                }
            }
        }

        // The yard: a wash house, bins, a handcart, the coal hatch, and the washing left out along the back wall.
        b.Prop("yard.wash", Yard, new Vector3(18.5f, 0f, Depth + 4.6f), new Vector3(23.6f, 2.3f, Depth + 7.8f), "stucco", 2.3f);
        b.Scenery("yard.wash.door", Yard, new Vector3(20.4f, 0f, Depth + 4.54f), new Vector3(21.4f, 2f, Depth + 4.6f), "door_panel", 2f);
        b.Scenery("yard.wash.sign", Yard, new Vector3(21.6f, 1.4f, Depth + 4.54f), new Vector3(22.2f, 2f, Depth + 4.6f), "sign_wash", 0.6f);
        b.Scenery("yard.wash.roof", Yard, new Vector3(18.3f, 2.3f, Depth + 4.4f), new Vector3(23.8f, 2.45f, Depth + 8f), "roof_felt", 2f);
        b.Prop("yard.bins", Yard, new Vector3(1f, 0f, Depth + 6.6f), new Vector3(3.6f, 1.1f, Depth + 7.7f), "hull_plate", 0.8f);
        b.Prop("yard.cart", Yard, new Vector3(13.6f, 0f, Depth + 5.4f), new Vector3(15.6f, 0.8f, Depth + 6.6f), "crate_wood", 1f);
        b.Prop("yard.hatch", Yard, new Vector3(4.6f, 0f, Depth + 0.35f), new Vector3(6.2f, 0.25f, Depth + 1.5f), "hull_plate", 0.8f);
        b.Prop("yard.bins.2", Yard, new Vector3(10.2f, 0f, Depth + 0.4f), new Vector3(11.6f, 1.1f, Depth + 1.1f), "hull_plate", 0.7f);
        b.Prop("yard.pump", Yard, new Vector3(16.4f, 0f, Depth + 0.4f), new Vector3(16.8f, 1.3f, Depth + 0.8f), "hull_rust", 0.4f);
        b.Scenery("yard.arch.head", Yard, new Vector3(Width - 0.1f, 2.8f, Depth + 0.9f), new Vector3(Width, 3.3f, Depth + 4.1f), "wall_stone", 1f);
        float lineZ = Depth + 7.2f;
        foreach (float x in (float[])[4.4f, 17.6f])
        {
            b.Prop($"yard.post.{x:0}", Yard, new Vector3(x - 0.06f, 0f, lineZ - 0.06f), new Vector3(x + 0.06f, 2.3f, lineZ + 0.06f), "joinery", 0.5f);
        }

        b.Scenery("yard.line", Yard, new Vector3(4.4f, 2.22f, lineZ - 0.015f), new Vector3(17.6f, 2.25f, lineZ + 0.015f), "gun_black", 0.5f);
        for (int i = 0; i < 5; i++)
        {
            float x = 5.2f + i * 2.4f;
            b.Prop($"yard.washing.{i}", Yard, new Vector3(x, 0.95f + i % 2 * 0.3f, lineZ - 0.02f), new Vector3(x + 1.5f + i % 3 * 0.2f, 2.22f, lineZ + 0.02f), i % 2 == 0 ? "cloth_white" : "cloth_grey", 1f);
        }
    }
}
