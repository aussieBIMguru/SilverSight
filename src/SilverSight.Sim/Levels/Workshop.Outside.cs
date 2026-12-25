using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands outside the arch: the viaduct over it and the train on top, the timber screen across the
// arch's mouth with its stone ring, the hoist and its load, the yard's cover (something to get behind
// every few paces), its lamps and puddles, the cabin's roof, the gate, the van they came in, and the car.
public static partial class Workshop
{
    /// <summary>How high the viaduct's deck is, and its parapet.</summary>
    public const float DeckY = 9.2f, ParapetY = 9.7f;

    /// <summary>How many carriages a train has, how long each is and the gap between them, in metres.</summary>
    public const int Carriages = 6;

    /// <inheritdoc cref="Carriages"/>
    public const float CarriageMetres = 15f, CarriageGap = 1f;

    private static void FurnishOutside(LevelBuilder b)
    {
        void Thing(string room, string name, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f, float bottom = 0f) =>
            b.Prop($"{room}.{name}", room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        void Show(string room, string name, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f) =>
            b.Scenery($"{room}.{name}", room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        // The viaduct above the yard's north wall: brick up to the deck, a string course, a parapet,
        // and its piers standing proud either side of the arch.
        float face = YardZ0 - YardWall;
        Show(YardMain, "viaduct.face", YardX0 - 12f, face - 2.6f, YardX1 + 14f, face + 0.02f, WallTop, DeckY, "arch_brick", 2f);
        Show(YardMain, "viaduct.course", YardX0 - 12f, face - 2.6f, YardX1 + 14f, face + 0.14f, DeckY - 0.3f, DeckY, "wall_stone", 1.5f);
        Show(YardMain, "viaduct.parapet", YardX0 - 12f, face - 0.3f, YardX1 + 14f, face + 0.08f, DeckY, ParapetY, "arch_brick", 2f);
        Show(YardMain, "viaduct.pier.w", -1.9f, YardZ0, -0.5f, YardZ0 + 0.3f, 0f, DeckY, "arch_brick", 2f);
        Show(YardMain, "viaduct.pier.e", ArchWidth + 3.2f, YardZ0, ArchWidth + 4.6f, YardZ0 + 0.3f, 0f, DeckY, "arch_brick", 2f);

        // The arch's mouth: a timber screen across it, left open for the doors and the hatch, and the
        // ring of stone round it, stepped as it climbs to the crown.
        float skin = YardZ0 + 0.04f;
        Show(YardMain, "screen.w", 0f, YardZ0, MainDoor.X - MainDoorWidth / 2f, skin, 0f, LoftY, "timber_wall", 2f);
        Show(YardMain, "screen.e", MainDoor.X + MainDoorWidth / 2f, YardZ0, ArchWidth, skin, 0f, LoftY, "timber_wall", 2f);
        Show(YardMain, "screen.over", MainDoor.X - MainDoorWidth / 2f, YardZ0, MainDoor.X + MainDoorWidth / 2f, skin, 2.5f, LoftY, "timber_wall", 2f);
        // (Whatever is drawn here stops a round and a look as a wall does: nothing may cross the hatch.)
        Show(YardMain, "screen.loft.w", 0.9f, YardZ0, HatchX0, skin, LoftY, 4.9f, "timber_wall", 2f);
        Show(YardMain, "screen.loft.e", HatchX1, YardZ0, ArchWidth - 0.9f, skin, LoftY, 4.3f, "timber_wall", 2f);
        Show(YardMain, "screen.loft.over", HatchX0, YardZ0, HatchX1, skin, HatchHead, 4.9f, "timber_wall", 2f);
        Show(YardMain, "screen.beam", 0f, YardZ0, ArchWidth, skin + 0.06f, LoftY - 0.3f, LoftY - 0.02f, "wood_dark", 1.2f);
        float ring = YardZ0 + 0.12f, crown = ArchWidth / 2f;
        Show(YardMain, "ring.w", -0.45f, YardZ0, 0f, ring, 0f, 3.3f, "wall_stone", 1.2f);
        Show(YardMain, "ring.e", ArchWidth, YardZ0, ArchWidth + 0.45f, ring, 0f, 3.3f, "wall_stone", 1.2f);
        (float From, float To, float Low, float High)[] steps = [(-0.45f, 0.7f, 3.3f, 3.7f), (0.4f, 1.6f, 3.7f, 4.25f), (1.3f, 2.6f, 4.25f, 4.75f), (2.3f, 3.8f, 4.75f, 5.1f)];
        for (int i = 0; i < steps.Length; i++)
        {
            Show(YardMain, $"ring.w.{i + 1}", steps[i].From, YardZ0, steps[i].To, ring, steps[i].Low, steps[i].High, "wall_stone", 1.2f);
            Show(YardMain, $"ring.e.{i + 1}", 2f * crown - steps[i].To, YardZ0, 2f * crown - steps[i].From, ring, steps[i].Low, steps[i].High, "wall_stone", 1.2f);
        }

        Show(YardMain, "ring.crown", 3.5f, YardZ0, 2f * crown - 3.5f, ring, 5.1f, WallTop, "wall_stone", 1.2f);

        // The hoist: a jib out of the loft's wall over the doors, a rope, and the load hung on it.
        Show(YardMain, "hoist.jib", MainDoor.X - 0.1f, YardZ0, MainDoor.X + 0.1f, YardZ0 + 1.5f, 4.75f, 4.95f, "wood_dark", 1f);
        Show(YardMain, "hoist.strut", MainDoor.X - 0.06f, YardZ0, MainDoor.X + 0.06f, YardZ0 + 0.12f, 4.75f, 5.3f, "wood_dark", 1f);
        Show(YardMain, "hoist.rope", MainDoor.X - 0.03f, YardZ0 + 1.17f, MainDoor.X + 0.03f, YardZ0 + 1.23f, LoadTop, 4.75f, "rope_rail", 0.5f);
        b.Lamp("hoist.lamp", YardMain, new Vector3(MainDoor.X + 0.6f, 5.05f, YardZ0 + 1.6f), GasLamp * 1.2f, 13f);
        b.Crate(HoistLoad, YardMain, new Vector3(MainDoor.X - 0.8f, LoadTop - 1.1f, YardZ0 + 0.5f), new Vector3(MainDoor.X + 0.8f, LoadTop, YardZ0 + 1.9f), shots: 40);

        // The train: a string of lit carriages on the viaduct, that comes round (LevelDef.Passing).
        for (int i = 0; i < Carriages; i++)
        {
            float head = TrainHeadX - i * (CarriageMetres + CarriageGap);
            b.Passing($"train.{i + 1}", YardMain, new Vector3(head - CarriageMetres, DeckY + 0.5f, face - 2.5f), new Vector3(head, DeckY + 3.3f, face - 0.2f), i == 0 ? "cab_plate" : "train_side", 3f);
        }

        // The yard's cover. Nothing stands in the straight ways from the gate and the stage to the doors.
        Thing(YardMain, "sleepers", 0.4f, 21.4f, 3.6f, 22.4f, 1f, "wood_dark", 1.2f);
        Thing(YardMain, "handcart", 9f, 20.4f, 11.2f, 21.5f, 1.05f, "wagon_wood", 1.2f, 0.35f);
        Show(YardMain, "handcart.wheel.1", 9.6f, 20.3f, 10.5f, 20.4f, 0f, 0.9f, "tyre", 0.9f);
        Show(YardMain, "handcart.wheel.2", 9.6f, 21.5f, 10.5f, 21.6f, 0f, 0.9f, "tyre", 0.9f);
        b.Crate("yard.crate.1", YardMain, new Vector3(15f, 0f, 17.2f), new Vector3(16.2f, 1.2f, 18.4f), shots: 8);
        b.Crate("yard.crate.2", YardMain, new Vector3(16.3f, 0f, 17f), new Vector3(17.2f, 0.9f, 17.9f), shots: 8);
        Thing(YardMain, "coal.heap", -3.4f, 20.2f, -1.4f, 21.4f, 0.85f, "coal", 1f);
        Thing(YardMain, "tank", -2.6f, 26f, -1.2f, 27.4f, 1.6f, "hull_rust", 1f);
        Thing(YardMain, "boiler", 10.6f, 27.4f, 14.2f, 28.8f, 1.6f, "hull_rust", 1.4f);
        Show(YardMain, "boiler.dome", 11.6f, 27.7f, 12.4f, 28.5f, 1.6f, 2.1f, "hull_rust", 0.8f);
        Thing(YardMain, "post", 7.9f, 29.5f, 8.1f, 29.7f, 4.8f, "metal_panel", 1f);
        Show(YardMain, "post.arm", 7.94f, 28.9f, 8.06f, 29.6f, 4.7f, 4.8f, "metal_panel", 1f);
        b.Lamp("yard.lamp", YardMain, new Vector3(8f, 4.55f, 28.9f), GasLamp, 15f);
        b.Lamp("arch.lamp.w", YardMain, new Vector3(2.4f, 3.9f, YardZ0 + 0.6f), GasLamp * 1.3f, 14f);
        b.Lamp("arch.lamp.e", YardMain, new Vector3(RangeDoor.X, 3.2f, YardZ0 + 0.6f), GasLamp, 11f);
        b.Lamp("stage.lamp", YardWest, new Vector3(YardX0 + 0.3f, 4.3f, 23f), GasLamp * 0.8f, 11f);
        b.Lamp("backgate.lamp", YardMain, new Vector3(YardX1 - 0.3f, 4.2f, 27f), GasLamp * 0.8f, 10f);

        // South of the cabin's line: his old van on blocks, a crate by the gate, two drums nobody should shoot.
        Thing(YardSouth, "van", 13.6f, 32.4f, 18.6f, 34.3f, 2.1f, "metal_panel", 1.6f, 0.3f);
        Show(YardSouth, "van.screen", 13.56f, 32.6f, 13.6f, 34.1f, 1.2f, 1.9f, "window_dark", 1.2f);
        Thing(YardSouth, "van.blocks.1", 14.2f, 32.5f, 14.8f, 34.2f, 0.3f, "concrete_wall", 0.6f);
        Thing(YardSouth, "van.blocks.2", 17.4f, 32.5f, 18f, 34.2f, 0.3f, "concrete_wall", 0.6f);
        b.Crate("yard.crate.3", YardSouth, new Vector3(1.4f, 0f, 34.4f), new Vector3(2.6f, 1.1f, 35.6f), shots: 8);
        b.Drum("yard.drum.1", YardSouth, new Vector3(11.8f, 0f, 37.3f));
        b.Drum("yard.drum.2", YardSouth, new Vector3(12.7f, 0f, 37.1f));
        b.Lamp("gate.lamp", YardSouth, new Vector3(StreetGate.X, 4.3f, YardZ1 - 0.35f), SodiumLamp, 12f);
        Show(YardSouth, "gate.pier.w", StreetGate.X - StreetGateWidth / 2f - 0.5f, YardZ1 - 0.12f, StreetGate.X - StreetGateWidth / 2f, YardZ1, 0f, WallTop, "wall_stone", 1.2f);
        Show(YardSouth, "gate.pier.e", StreetGate.X + StreetGateWidth / 2f, YardZ1 - 0.12f, StreetGate.X + StreetGateWidth / 2f + 0.5f, YardZ1, 0f, WallTop, "wall_stone", 1.2f);

        // Rain standing on the cobbles.
        (string Room, float X, float Z, float W, float D)[] puddles =
        [
            (YardMain, 5f, 24.5f, 2.6f, 1.6f), (YardMain, 13f, 22.6f, 2f, 1.4f), (YardMain, 16f, 29f, 2.4f, 1.2f), (YardMain, 1.2f, 28.6f, 1.8f, 1.6f),
            (YardWest, -6.8f, 27.6f, 1.6f, 1.2f), (YardSouth, 5f, 34f, 2.6f, 1.6f), (YardSouth, 9f, 36.6f, 1.2f, 1f),
        ];
        for (int i = 0; i < puddles.Length; i++)
        {
            Show(puddles[i].Room, $"puddle.{i + 1}", puddles[i].X, puddles[i].Z, puddles[i].X + puddles[i].W, puddles[i].Z + puddles[i].D, 0f, 0.015f, "puddle", 1.6f);
        }

        // The signal cabin's roof and name board, and the lamp over its door.
        Show(YardWest, "cabin.roof", YardX0 - 0.4f, CabinZ0 - 0.5f, CabinX1 + 0.5f, YardZ1 + 0.4f, WallTop, WallTop + 0.25f, "roof_felt", 1.5f);
        Show(YardWest, "cabin.ridge", YardX0, CabinZ0 + 1.2f, CabinX1 - 0.8f, YardZ1 - 1f, WallTop + 0.25f, WallTop + 0.8f, "roof_felt", 1.5f);
        b.Lamp("cabin.door.lamp", YardWest, new Vector3(CabinDoor.X, 2.35f, CabinZ0 - 0.3f), CabinLamp, 7f);

        // The sills of its two windows, boarded: something to get down behind. They stop at the sill's
        // height, so nothing crosses the opening above it.
        Show(YardSouth, "cabin.sill.e", CabinX1, CabinEastZ0, CabinX1 + 0.05f, CabinEastZ1, CabinFloorY, CabinFloorY + CabinSill - 0.06f, "timber_wall", 2f);
        Show(YardWest, "cabin.sill.n", CabinNorthX0, CabinZ0 - 0.05f, CabinNorthX1, CabinZ0, CabinFloorY, CabinFloorY + CabinSill - 0.06f, "timber_wall", 2f);

        // The city over the walls: the backs of houses with a few windows lit, and a warehouse.
        Show(YardSouth, "houses.s", YardX0 - 12f, StreetZ1 + 0.02f, YardX1 + 14f, StreetZ1 + 4f, 0f, 12.5f, "tenement", 4f);
        Show(YardSouth, "houses.s.lit", 2f, StreetZ1, 4f, StreetZ1 + 0.03f, 6.4f, 7.9f, "window_lit", 2f);
        Show(YardSouth, "houses.s.lit.2", 12.5f, StreetZ1, 14.5f, StreetZ1 + 0.03f, 9.6f, 11.1f, "window_lit", 2f);
        Show(YardMain, "warehouse.e", YardX1 + YardWall + 0.02f, YardZ0, YardX1 + 9f, 20f, WallTop, 13f, "tenement", 4f);
        Show(YardMain, "warehouse.e.2", YardX1 + YardWall + 0.02f, 28f, YardX1 + 9f, YardZ1 + YardWall, WallTop, 11f, "tenement", 4f);
        Show(YardWest, "houses.w", YardX0 - 16f, 27f, YardX0 - YardWall - 0.02f, YardZ1 + YardWall, WallTop, 11.5f, "tenement", 4f);
        Show(YardWest, "houses.w.lit", YardX0 - YardWall - 0.05f, 29f, YardX0 - YardWall - 0.02f, 31f, 7f, 8.5f, "window_lit", 2f);

        // The street: the van they came in, across from the gate where it can be seen through the bars.
        Thing(Street, "van", 3.4f, 42.6f, 8.8f, 44.5f, 2.2f, "car_paint", 1.6f, 0.3f);
        Show(Street, "van.wheel.1", 4f, 42.5f, 4.7f, 42.62f, 0f, 0.7f, "tyre", 0.7f);
        Show(Street, "van.wheel.2", 7.4f, 42.5f, 8.1f, 42.62f, 0f, 0.7f, "tyre", 0.7f);
        Show(Street, "van.lamps", 8.8f, 42.8f, 8.84f, 44.3f, 0.7f, 0.95f, "lamp_glow", 0.5f);
        b.BareLamp("street.van.glow", Street, new Vector3(9.6f, 0.9f, 43.5f), new Vector3(1.1f, 1.05f, 0.9f), 5f);

        // The lane: Marsh's car, where it stops: nose to the gate, its lamps lit, its near door standing
        // open. Every part of it is one of the things that move (Movers): it is not there until Quill
        // has packed, and then it comes up the lane.
        Thing(LaneCar, "car", CarX0, CarZ0, CarX0 + 4.3f, CarZ0 + 1.75f, 0.95f, "car_paint", 1.6f, 0.28f);
        Thing(LaneCar, "car.cabin", CarX0 + 1.1f, CarZ0 + 0.12f, CarX0 + 3.2f, CarZ0 + 1.63f, 1.45f, "window_dark", 1.2f, 0.95f);
        foreach ((string wheel, float wx) in new[] { ("f", CarX0 + 0.5f), ("r", CarX0 + 3.2f) })
        {
            Show(LaneCar, $"car.wheel.{wheel}.1", wx, CarZ0 - 0.03f, wx + 0.62f, CarZ0 + 0.2f, 0f, 0.62f, "tyre", 0.62f);
            Show(LaneCar, $"car.wheel.{wheel}.2", wx, CarZ0 + 1.55f, wx + 0.62f, CarZ0 + 1.78f, 0f, 0.62f, "tyre", 0.62f);
        }

        Show(LaneCar, "car.lamps", CarX0 - 0.04f, CarZ0 + 0.2f, CarX0, CarZ0 + 1.55f, 0.55f, 0.8f, "lamp_glow", 0.5f);
        Show(LaneCar, "car.tail", CarX0 + 4.3f, CarZ0 + 0.2f, CarX0 + 4.34f, CarZ0 + 1.55f, 0.55f, 0.75f, "tail_glow", 0.5f);
        Show(LaneCar, "car.door", CarX0 + 1.9f, CarZ0 - 0.75f, CarX0 + 1.96f, CarZ0, 0.3f, 1.4f, "car_paint", 1.2f);
        b.Lamp("lane.car.lamp", LaneCar, new Vector3(30f, 4.6f, 20.2f), SodiumLamp, 12f, breakable: false);
    }

    /// <summary>How high the top of the hoist's load hangs, and where the head of the train stands as the level starts.</summary>
    public const float LoadTop = 4.5f, TrainHeadX = TrainFrom + 12f;

    /// <summary>Where Marsh's car stops in the lane: its south-west corner.</summary>
    public const float CarX0 = 26.4f, CarZ0 = 24.9f;

    /// <summary>What the ids of the car's parts all start with.</summary>
    public const string CarProps = LaneCar + ".car";
}
