using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The open ground, a yard for each place: where the houses are, and the side streets that turn a corner
// and stop. No straight look is much over sixty metres. Each block is its corners in plan.
public static partial class Streets
{
    /// <summary>A block of houses: x0, z0, x1, z1.</summary>
    private readonly record struct Block(float X0, float Z0, float X1, float Z1);

    /// <summary>Registry Street, west to east, with a side street north (roped off) and one round the corner behind the start.</summary>
    private static readonly Block[] StreetBlocks =
    [
        new(0f, -14f, 26f, 6f), new(26f, -14f, 40f, -10f), new(31f, -6f, 40f, 6f), new(40f, -14f, 62f, 6f),
        new(0f, 34f, 62f, 38f), new(8f, 18f, 47f, 28f), new(16f, 28f, 47f, 34f), new(47f, 18f, 62f, 34f),
    ];

    /// <summary>The market's delivery yard.</summary>
    private static readonly Block[] DeliveryBlocks = [new(66.3f, 44f, 74f, 51f)];

    /// <summary>
    /// The crossroads: four streets round one city block (Gavin, 28 Dec 2026: "having it on a city grid is
    /// ok too, dont need to do awkward viennan piazzas"), a side street west and one east, the hardware
    /// shop, and the way south past the shop.
    /// </summary>
    private static readonly Block[] SquareBlocks =
    [
        new(46f, 68.3f, 50f, 124f), new(50f, 68.3f, 54f, 72f), new(54f, 68.3f, 62f, 80f), new(50f, 86f, 62f, 124f), new(62f, 106f, 82f, 124f),
        new(82f, 102f, 98f, 124f), new(106f, 100f, 116f, 124f), new(116f, 94f, 124f, 124f), new(124f, 104f, 128f, 124f), new(128f, 68.3f, 132f, 124f),
        new(116f, 68.3f, 128f, 88f), new(106f, 68.3f, 116f, 84f), new(76f, 81f, 92f, 94f),
    ];

    /// <summary>The park, with a gate south and one east, each to a street that turns.</summary>
    private static readonly Block[] ParkBlocks =
    [
        new(56f, 168f, 82f, 180f), new(88f, 168f, 118f, 174f), new(96f, 174f, 118f, 180f),
        new(118f, 124.3f, 130f, 150f), new(126f, 150f, 130f, 180f), new(118f, 156f, 122f, 180f), new(122f, 166f, 126f, 180f),
    ];

    /// <summary>The back lanes: in from the park at the east, round two corners, and north under the railway to the fire door.</summary>
    private static readonly Block[] LaneBlocks =
    [
        new(-2f, 161f, 55.7f, 168f), new(37.5f, 141.5f, 55.7f, 157f), new(29f, 141.5f, 34f, 157f), new(26f, 141.5f, 29f, 148f), new(5.5f, 141.5f, 26f, 157f),
        new(-2f, 157f, 26f, 161f), new(-2f, 112f, 2f, 157f), new(2f, 152f, 5.5f, 157f), new(2f, 112f, 10f, 138f), new(14.5f, 112f, 48f, 138f),
        new(48f, 112f, 52f, 128f), new(52f, 112f, 55.7f, 141.5f),
    ];

    private static void BuildGround(City c)
    {
        Yard Open(string id, float x0, float z0, float x1, float z1, RoomLook look, Block[] blocks, string front, float metres = WallTop)
        {
            Yard yard = new(c.Builder, id, x0, z0, x1, z1, 0f, WallTop, look, room => room with
            {
                Ambient = Morning, Fog = new FogDef(Haze, 18f, 120f), LightCell = 2f, SceneryCell = CityCell, TextureMetres = metres,
            })
            {
                EdgeTexture = front, FenceTexture = "railing", FenceHeight = 1.1f,
            };
            for (int i = 0; i < blocks.Length; i++)
            {
                yard.Solid($"{id}.block.{i + 1}", blocks[i].X0, blocks[i].Z0, blocks[i].X1, blocks[i].Z1, front);
            }

            c.Yards.Add(yard);
            return yard;
        }

        Yard street = Open("street", 0f, -14f, 62f, 38f, StreetLook, StreetBlocks, "housefront_base");

        // The side street is roped off: seen up, and not walked up.
        street.Fence("street.rope", 26f, 5f, 31f, 5f);
        street.Build();
        Open("delivery", 66.3f, 44f, 92f, 68f, YardLook, DeliveryBlocks, "tenement").Build();

        // The buses are blocks too: what is behind one is not drawn.
        Yard square = Open("square", 46f, 68.3f, 132f, 124f, StreetLook, SquareBlocks, "housefront_base");
        for (int i = 0; i < Buses.Length; i++)
        {
            square.Solid($"square.bus.{i + 1}", Buses[i].X0, Buses[i].Z0, Buses[i].X1, Buses[i].Z1, "bus_side");
        }

        square.Build();
        Open("park", 56f, 124.3f, 130f, 180f, ParkLook, ParkBlocks, "park_trees").Build();
        Open("lane", -2f, 112f, 55.7f, 168f, LaneLook, LaneBlocks, "tenement").Build();

        c.Pad(StartPad, 6f, 9f, -90f);
        c.Pad(HalcyonRig.StartPad, 6f, 9f, -90f);

        // From the delivery yard to the square; from the square to the park; from the park to the lanes.
        c.Way(null, null, 86f, 68.15f, true, 2.4f, 2.8f, Iron);
        c.Way(null, null, 100.6f, 124.15f, true, 4f, 3f);
        c.Way(null, null, 55.85f, 159f, false, 1.8f, 2.4f, ParkGate);
        BuildCover(c);
    }

    /// <summary>The two buses standing at the kerb by the crossroads.</summary>
    private static readonly Block[] Buses = [new(62f, 88f, 64.6f, 98f), new(92f, 83f, 94.6f, 93f)];

    /// <summary>A car parked along the street: its body, and the glass and roof over the middle of it.</summary>
    private static void Car(City c, string id, float x, float z)
    {
        const float length = 4.2f, wide = 1.8f, waist = 0.86f, top = 1.4f;
        if (c.Stand(id, x, z, x + length, z + wide, waist, "car_side", waist) is { Length: > 0 } room)
        {
            c.Wheels(id, room, new Vector3(x, 0f, z), new Vector3(x + length, waist, z + wide), 0.62f, 0.45f);
            c.Builder.Prop(id + ".cabin", room, new Vector3(x + 0.9f, waist, z + 0.12f), new Vector3(x + 3.4f, top, z + wide - 0.12f), "car_cabin", top - waist);
        }
    }

    /// <summary>What there is to get behind, as plain boxes.</summary>
    private static void BuildCover(City c)
    {
        // Registry Street: a bus at its stop, the news stand, two parked cars.
        c.Stand("street.bus", 33f, 6f, 43f, 8.6f, 3.6f, "bus_side", 3.6f);
        c.Stand("street.stand", 22f, 16f, 24.4f, 17.6f, 2.3f, "news_rack", 1.6f);
        Car(c, "street.car.1", 11f, 15.8f);
        Car(c, "street.car.2", 55f, 7f);
        Car(c, "square.car.1", 108f, 86.4f);

        c.Stand("delivery.crates", 76f, 62f, 78.4f, 64.4f, 1.3f, "crate_wood");
        c.Stand("delivery.bins", 90.4f, 56f, 91.8f, 59f, 1.3f, "boiler_grey");

        // The crossroads: two barrows.
        c.Near("square.stall.1", 78f, 74f, 3f, 1.6f, 1.2f, "crate_wood");
        c.Near("square.stall.2", 74f, 101f, 3f, 1.6f, 1.2f, "crate_wood");

        // The park: hedges you can crouch behind, the bandstand's floor, the pond's kerb.
        (float X0, float Z0, float X1, float Z1)[] hedges =
        [
            (92f, 131f, 99f, 132.2f), (104f, 136f, 105.2f, 143f), (74f, 134f, 81f, 135.2f), (94f, 152f, 101f, 153.2f), (76f, 156f, 77.2f, 163f), (62f, 142f, 69f, 143.2f), (106f, 160f, 113f, 161.2f),
            (63f, 154f, 64.2f, 158f),
        ];
        for (int i = 0; i < hedges.Length; i++)
        {
            c.Stand($"park.hedge.{i + 1}", hedges[i].X0, hedges[i].Z0, hedges[i].X1, hedges[i].Z1, 1.25f, "hedge");
        }

        c.Stand("park.bandstand", 83f, 143f, 89f, 149f, 0.3f, "wall_stone", 1.5f);

        c.Stand("lane.bins.1", 44f, 157.1f, 46f, 158f, 1.3f, "boiler_grey");
        c.Stand("lane.bins.2", 34.1f, 146f, 35f, 148f, 1.3f, "boiler_grey");
        c.Stand("lane.crates", 26f, 140.4f, 28f, 141.4f, 1.2f, "crate_wood");
    }
}
