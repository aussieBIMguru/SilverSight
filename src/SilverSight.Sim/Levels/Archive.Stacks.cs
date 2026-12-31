using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The stacks: one hall under the house and the street, nearly nine metres high, stepped like a
// theatre. The floor is in the middle with the cage standing on it. Round three sides of the floor
// runs the middle tier, an iron deck one storey up; round that, another storey up, the top tier.
// Each tier looks down over a rail onto the one below, so the cage is in sight from all of them.
// The south wall is plain, and behind it an iron stair joins the three.
//
// (An edge of a room holds one opening at a height, so the tiers cannot be stacked over one another
// and still each look into the nave. Stepped back, each looks over the next.)
public static partial class Archive
{
    /// <summary>The cage, in plan.</summary>
    private const float CageX0 = 12.5f, CageX1 = 17.5f, CageZ0 = 6.5f, CageZ1 = 11.5f;

    /// <summary>How high the mesh of the cage stands.</summary>
    private const float MeshHeight = 2.75f;

    /// <summary>Ids of the hall's rooms the tests and the people name: the floor's four pieces, and each tier's parts.</summary>
    public const string FloorNorth = "s.floor.n", FloorWest = "s.floor.w", FloorEast = "s.floor.e", FloorSouth = "s.floor.s",
        MiddleNorth = "s.middle.n", MiddleWest = "s.middle.w", MiddleEast = "s.middle.e",
        TopNorth = "s.top.n", TopWest = "s.top.w", TopEast = "s.top.e";

    private static void BuildStacks(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        RoomDef Hall(RoomDef room) => room with { Ambient = new Vector3(0.07f, 0.075f, 0.095f), Fog = new FogDef(new Vector3(0.03f, 0.033f, 0.045f), 22f, 80f), TextureMetres = 2.9f, Echo = 0.7f };
        RoomDef Meshed(RoomDef room) => Hall(room) with { RailTexture = "fence_wire", RailHeight = MeshHeight };
        RoomLook stone = Cellar with { Ceiling = "metal_panel" };
        string Part(string id, float x0, float z0, float x1, float z1, float y, RoomLook look, Func<RoomDef, RoomDef> light)
        {
            string room = b.Box(id, x0, z0, x1, z1, y, StacksCeiling, look, light);
            plan.OffLimits.Add(room);
            return room;
        }

        // The floor, in four pieces round the cage, and the cage: mesh to west and east, a pier with
        // the door in it on the north, and a wall behind the cabinets on the south.
        string floorNorth = Part(FloorNorth, 8f, 3.5f, 22f, CageZ0 - Wall, StacksY, stone, Meshed);
        // The wall behind the cabinets is as thick as the pier in front: the floor's south piece
        // starts that far back, and the side pieces run on past the cage's corner to meet it, so the
        // wall has an end you can see (Gavin: "some thickness like a wall, not a 2d plane").
        string floorWest = Part(FloorWest, 8f, CageZ0 - Wall, CageX0, CageZ1 + Wall, StacksY, stone, Meshed);
        string floorEast = Part(FloorEast, CageX1, CageZ0 - Wall, 22f, CageZ1 + Wall, StacksY, stone, Meshed);
        string floorSouth = Part(FloorSouth, 8f, CageZ1 + Wall, 22f, 18f, StacksY, stone, Meshed);
        string cage = Part(Cage, CageX0, CageZ0, CageX1, CageZ1, StacksY, stone, Meshed);
        b.Link(floorNorth, floorWest);
        b.Link(floorNorth, floorEast);
        b.Link(floorWest, floorSouth);
        b.Link(floorEast, floorSouth);
        b.Link(floorWest, cage, fence: true);
        b.Link(floorEast, cage, fence: true);
        plan.OffLimits.AddRange(b.Doorway(floorNorth, cage, new Vector2(15f, CageZ0 - Wall / 2f), 1.2f, 2.2f, Frame, CageDoor));
        b.Device(new DeviceDef
        {
            Id = CageReader, Room = floorNorth, Position = new Vector3(16f, StacksY + 1.2f, CageZ0 - Wall - 0.03f), Kind = DeviceKind.CardReader, Card = CardLevel.Red,
            Door = new Vector2(15f, CageZ0 - Wall / 2f), Needed = true, Armoured = true,
        });

        // The middle tier: north, west and east of the floor.
        string middleNorth = Part(MiddleNorth, 4.5f, 0f, 25.5f, 3.5f, MiddleTierY, Iron, Hall);
        string middleWest = Part(MiddleWest, 4.5f, 3.5f, 8f, 18f, MiddleTierY, Iron, Hall);
        string middleEast = Part(MiddleEast, 22f, 3.5f, 25.5f, 18f, MiddleTierY, Iron, Hall);
        b.Link(middleNorth, middleWest);
        b.Link(middleNorth, middleEast);
        b.Link(middleNorth, floorNorth, fence: true);
        foreach (string piece in new[] { floorNorth, floorWest, floorSouth })
        {
            b.Link(middleWest, piece, fence: true);
        }

        foreach (string piece in new[] { floorNorth, floorEast, floorSouth })
        {
            b.Link(middleEast, piece, fence: true);
        }

        // The top tier: outside the middle one, and under the street on the north.
        string topNorth = Part(TopNorth, 0f, -3.5f, 30f, 0f, TopTierY, Iron, Hall);
        string topWest = Part(TopWest, 0f, 0f, 4.5f, 18f, TopTierY, Iron, Hall);
        string topEast = Part(TopEast, 25.5f, 0f, 30f, 18f, TopTierY, Iron, Hall);
        b.Link(topNorth, topWest);
        b.Link(topNorth, topEast);
        b.Link(topNorth, middleNorth, fence: true);
        b.Link(topWest, middleNorth, fence: true);
        b.Link(topWest, middleWest, fence: true);
        b.Link(topEast, middleNorth, fence: true);
        b.Link(topEast, middleEast, fence: true);

        // The iron stair behind the south wall: from the top tier's west end down to the middle tier,
        // and on down to the floor. A landing and a doorway at each.
        float rise = (MiddleTierY - TopTierY) / 15f;
        const float z0 = 18.3f, z1 = 20.1f;
        string landingTop = Part("s.well.2", 0.5f, z0, 2.5f, z1, TopTierY, Iron, Hall);
        IReadOnlyList<string> upper = b.Steps("s.well.a", new Vector2(2.5f, z0), Vector2.UnitX, Vector2.UnitY, width: 1.8f, count: 15, tread: 0.3f, baseY: TopTierY, rise: rise, ceilingY: StacksCeiling, Iron, Hall);
        string landingMiddle = Part("s.well.1", 7f, z0, 9f, z1, MiddleTierY, Iron, Hall);
        IReadOnlyList<string> lower = b.Steps("s.well.b", new Vector2(9f, z0), Vector2.UnitX, Vector2.UnitY, width: 1.8f, count: 15, tread: 0.3f, baseY: MiddleTierY, rise: rise, ceilingY: StacksCeiling, Iron, Hall);
        string landingFloor = Part("s.well.0", 13.5f, z0, 15.5f, z1, StacksY, Iron, Hall);
        b.Link(landingTop, upper[0]);
        b.Link(upper[^1], landingMiddle);
        b.Link(landingMiddle, lower[0]);
        b.Link(lower[^1], landingFloor);
        plan.OffLimits.AddRange([.. upper, .. lower]);
        plan.OffLimits.AddRange(b.Doorway(topWest, landingTop, new Vector2(1.5f, 18.15f), 1.2f, 2.2f, Frame));
        plan.OffLimits.AddRange(b.Doorway(middleWest, landingMiddle, new Vector2(7.5f, 18.15f), 0.9f, 2.2f, Frame));
        plan.OffLimits.AddRange(b.Doorway(floorSouth, landingFloor, new Vector2(14.5f, 18.15f), 1.2f, 2.2f, Frame));

        // In from the stair below the lobby, at the top tier's south-east corner.
        plan.OffLimits.AddRange(b.Doorway("s.foot", topEast, new Vector2(26.8f, 18.15f), 1.2f, 2.2f, Frame, Steel));

        // Light, after Gavin played it ("some better/more dynamic lighting in the stacks room"): the
        // hall is darker than it was and the light in it is in pools. A hard white work light over the
        // cage, amber bulkheads low on the upper tiers' walls, green desk lamps, and the three guards'
        // torches moving through it. Between the pools it is dark enough to stand in.
        Vector3 amber = new(1f, 0.62f, 0.25f);
        b.Lamp("stacks.lamp.n", topNorth, new Vector3(15f, StacksCeiling - 0.15f, -1.75f), NightLamp * 0.7f, 9f);
        b.BareLamp("stacks.bulkhead.nw", topNorth, new Vector3(4.5f, TopTierY + 2.2f, -3.4f), amber, 6f);
        b.BareLamp("stacks.bulkhead.ne", topNorth, new Vector3(25.5f, TopTierY + 2.2f, -3.4f), amber, 6f);
        b.BareLamp("stacks.bulkhead.w", topWest, new Vector3(0.12f, TopTierY + 2.2f, 8.3f), amber, 6f);
        b.BareLamp("stacks.bulkhead.e", topEast, new Vector3(29.88f, TopTierY + 2.2f, 10.8f), amber, 6f);
        b.BareLamp("stacks.bulkhead.mw", middleWest, new Vector3(4.62f, MiddleTierY + 2.2f, 11.8f), amber * 0.8f, 5f);
        b.BareLamp("stacks.bulkhead.me", middleEast, new Vector3(25.38f, MiddleTierY + 2.2f, 6.8f), amber * 0.8f, 5f);
        b.BareLamp("stacks.bulkhead.mn", middleNorth, new Vector3(15f, MiddleTierY + 2.2f, 0.12f), amber * 0.8f, 6f);
        b.Lamp("well.lamp.2", landingTop, new Vector3(1.5f, StacksCeiling - 0.15f, 19.2f), CoolLamp, 6f);
        b.Lamp("well.lamp.1", landingMiddle, new Vector3(8f, MiddleTierY + 2.3f, 19.95f), CoolLamp, 5f);
        b.Lamp("well.lamp.0", landingFloor, new Vector3(14.5f, StacksY + 2.3f, 19.95f), CoolLamp, 5f);
        b.Lamp("stacks.lamp.floor.s", floorSouth, new Vector3(15f, StacksCeiling - 0.15f, 15f), NightLamp * 1.2f, 12f);
        b.BareLamp("cage.door.lamp", floorNorth, new Vector3(15f, StacksY + 2.5f, 6f), new Vector3(0.9f, 0.85f, 0.7f), 5f);
        b.BareLamp("cage.lamp", cage, new Vector3(15f, StacksY + 3.2f, 9f), new Vector3(1.25f, 1.25f, 1.3f), 11f);
    }
}
