using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands about: cover every few paces where a fight is meant (Gavin, 25 Dec 2026), and what says
// which place each stretch is. Everything here is a solid prop and nothing is scenery: scenery is drawn
// whenever the sky is in view, wherever it stands, and the car that crosses the crater has windows.
public static partial class Lair
{
    /// <summary>
    /// The vests left about: in the works' pump hall and the guards' armoury, and (R34) in the room
    /// behind the back door and by the lockers through the blue door, because the first of the other two
    /// was 118 m and twenty men in. Not there at all on Covert Agent.
    /// </summary>
    public static IReadOnlyList<string> Vests { get; } = ["lair.vest.works", "lair.vest.armoury", "lair.vest.backdoor", "lair.vest.lobby", "lair.vest.landing"];

    /// <summary>The rifle left on the landing outside the dining room (R34).</summary>
    public const string LandingRifle = "lair.landing.rifle";

    private static void BuildDressing(LevelBuilder b)
    {
        // A box on the floor of a room: west, north, east, south, how high, what it looks like.
        void Stand(string id, string room, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float y = FloorY) =>
            b.Prop(id, room, new Vector3(x0, y, z0), new Vector3(x1, y + height, z1), texture, metres);

        // Something on a wall or a floor, too thin or too low to be in anyone's way.
        void Flat(string id, string room, Vector3 min, Vector3 max, string texture, float metres = 1f) => b.Prop(id, room, min, max, texture, metres);

        void Crate(string id, string room, float x0, float z0, float size, float height = 1f, float y = FloorY) =>
            b.Crate(id, room, new Vector3(x0, y, z0), new Vector3(x0 + size, y + height, z0 + size));

        // A bunk to be locked up with, and the duct a freed technician leaves by.
        void Cell(string room, float bedX, float bedZ, Vector3 hatchMin, Vector3 hatchMax)
        {
            Stand(room + ".bunk", room, bedX, bedZ, bedX + 1.9f, bedZ + 0.8f, 0.4f, "blanket", 1.9f);
            Flat(room + ".duct", room, hatchMin, hatchMax, "hatch_steel", 1.2f);
        }

        // The room behind the back door: the door's own guard room, with their lockers and a vest left in it.
        Stand("backdoor.lockers", BackDoor, 1f, 4f, 3.4f, 4.5f, 1.9f, "metal_panel", 2f);
        Stand("backdoor.bench", BackDoor, 0.2f, 5.2f, 0.7f, 7f, 0.45f, "wood_dark", 1.2f);
        b.Item(Vests[2], BackDoor, new Vector3(3.9f, FloorY + 0.2f, 4.7f), ItemKind.Armour);
        b.Item(Vests[3], WorksLobby, new Vector3(82.9f, FloorY + 0.2f, 4.3f), ItemKind.Armour);

        // And one on the landing outside his dining room: whatever the walk has cost, nobody below
        // Covert Agent goes in to Corvane without it (R34: a bot that reached him did so with nothing left).
        b.Item(Vests[4], RideArrive, new Vector3(253.4f, FloorY + 0.2f, 5f), ItemKind.Armour);

        // With a rifle beside it, at every clearance: the walk empties one, and a pistol is a poor
        // thing to have left for a man who shows his head for two seconds at twenty metres.
        b.Weapon(LandingRifle, RideArrive, new Vector3(252.2f, FloorY + 0.3f, 5f), "kolt_varga_74");

        DressTubes(Stand, Flat, Crate, Cell);
        DressWorks(b, Stand, Flat, Crate, Cell);
        DressQuarters(b, Stand, Flat, Cell);
        DressCrater(b, Stand, Flat);
    }

    private delegate void StandIt(string id, string room, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float y = FloorY);

    private delegate void FlatIt(string id, string room, Vector3 min, Vector3 max, string texture, float metres = 1f);

    private delegate void CrateIt(string id, string room, float x0, float z0, float size, float height = 1f, float y = FloorY);

    private delegate void CellIt(string room, float bedX, float bedZ, Vector3 hatchMin, Vector3 hatchMax);

    private static void DressTubes(StandIt stand, FlatIt flat, CrateIt crate, CellIt cell)
    {
        // The first ledge: the yellow line at the bed's edge, stores left by the back door, their sandbags.
        flat("tube.a.line", TubeWest, new Vector3(6f, FloorY, RailZ1), new Vector3(30f, FloorY + 0.02f, RailZ1 + 0.3f), "hazard_stripes", 0.6f);
        crate("tube.a.crate.1", TubeWest, 8.2f, 6.7f, 1.1f);
        crate("tube.a.crate.2", TubeWest, 12.6f, 4f, 1f, 0.9f);
        stand("tube.a.rock", TubeWest, 16.4f, 6.2f, 17.8f, 7.6f, 1.3f, "lava_rock", 2f);
        stand("tube.a.bags", TubeWest, 20.6f, 4.4f, 21.2f, 6.8f, 1f, "sandbags");
        flat("tube.a.sign", TubeWest, new Vector3(29.94f, 1.2f, 5f), new Vector3(30f, 2f, 5.9f), "sign_danger", 0.9f);
        stand("tube.a.end", TubeWest, 28.6f, 6.4f, 29.8f, 7.8f, 1.6f, "lava_rock", 2f);

        // The side cave: a mass of rock from floor to roof to fight round, their stores, the foreman's sandbags.
        crate("side.a.crate.1", SideCave, 16.2f, 13.4f, 1.2f);
        crate("side.a.crate.2", SideCave, 17.5f, 13.5f, 1f, 0.8f);
        stand("side.a.pillar", SideCave, 24.4f, 15.6f, 26.4f, 17.6f, 5.6f, "lava_rock", 3f);
        stand("side.a.bags", SideCave, 28.6f, 14.2f, 29.2f, 17f, 1f, "sandbags");
        crate("side.a.crate.3", SideCave, 31.6f, 20.4f, 1.2f);
        stand("side.a.rock", SideCave, 11f, 19.6f, 12.6f, 21.2f, 1.2f, "lava_rock", 2f);
        stand("side.a.drums", SideCave, 36f, 20.2f, 37.4f, 21.6f, 1.1f, "crate_metal", 1.4f);
        cell(Cells[0], 13.2f, 25.5f, new Vector3(18.44f, 0.2f, 23.6f), new Vector3(18.5f, 1.4f, 24.8f));
        crate("side.b.crate", SidePassage, 40.3f, 13.2f, 1f);

        // The second ledge: the platform, and the door.
        flat("tube.b.line", TubeEast, new Vector3(44f, FloorY, RailZ1), new Vector3(BlueX, FloorY + 0.02f, RailZ1 + 0.3f), "hazard_stripes", 0.6f);
        crate("tube.b.crate.1", TubeEast, 48.2f, 4.6f, 1.2f, 1.1f);
        stand("tube.b.bags", TubeEast, 51.4f, 4.6f, 52f, 7f, 1f, "sandbags");
        crate("tube.b.crate.2", TubeEast, 61f, 6.7f, 1.2f);
        crate("tube.b.crate.3", TubeEast, 62.3f, 6.9f, 1f, 0.8f);
        stand("tube.b.rock", TubeEast, 66f, 4f, 67.2f, 5.2f, 1.2f, "lava_rock", 2f);
        stand("tube.b.gate.bags", TubeEast, 70.8f, 4.2f, 71.4f, 6.8f, 1f, "sandbags");
        flat("tube.b.gate.stripe", TubeEast, new Vector3(BlueX - 0.05f, 2.7f, 4.1f), new Vector3(BlueX, 3f, 6.9f), "hazard_stripes", 0.6f);
        flat("tube.b.sign", TubeEast, new Vector3(BlueX - 0.05f, 1.6f, 3.4f), new Vector3(BlueX, 2.4f, 4.2f), "sign_danger", 0.8f);
    }

    private static void DressWorks(LevelBuilder b, StandIt stand, FlatIt flat, CrateIt crate, CellIt cell)
    {
        stand("works.lobby.lockers", WorksLobby, 78f, RailZ1 + Wall, 82f, RailZ1 + Wall + 0.6f, 2f, "metal_panel", 2f);
        crate("works.lobby.crate", WorksLobby, 77.2f, 8.2f, 1.1f);

        // The pump hall: six machines to fight among, pipes and a crane beam overhead, the platform's line.
        (float X0, float Z0, float X1, float Z1, float Height)[] machines =
        [
            (88.6f, 11.4f, 91.6f, 14.4f, 3.2f), (96f, 8f, 99f, 11f, 3.2f), (96f, 15f, 99f, 18f, 3.6f), (106f, 15.4f, 109f, 18.4f, 3.2f), (111f, 8.4f, 114f, 11.4f, 3.6f),
            (102.6f, 20.4f, 104.4f, 22.2f, 1.5f),
        ];
        for (int i = 0; i < machines.Length; i++)
        {
            (float x0, float z0, float x1, float z1, float height) = machines[i];
            stand($"hall.machine.{i + 1}", PumpHall, x0, z0, x1, z1, height, "reactor_pump", 3f);
            if (height > 3f)
            {
                // A riser from each big one to the pipes overhead.
                flat($"hall.machine.{i + 1}.riser", PumpHall, new Vector3((x0 + x1) / 2f - 0.3f, height, (z0 + z1) / 2f - 0.3f), new Vector3((x0 + x1) / 2f + 0.3f, 5.6f, (z0 + z1) / 2f + 0.3f), "pipes", 1f);
            }
        }

        flat("hall.pipes.north", PumpHall, new Vector3(84.3f, 5.6f, 9.2f), new Vector3(120f, 6.1f, 10f), "pipes", 1f);
        flat("hall.pipes.south", PumpHall, new Vector3(84.3f, 5.6f, 16.2f), new Vector3(120f, 6.1f, 17f), "pipes", 1f);
        flat("hall.crane", PumpHall, new Vector3(103f, 6.8f, 4f), new Vector3(103.8f, 7.5f, 24f), "crane_steel", 1.5f);
        flat("hall.line", PumpHall, new Vector3(CarStops[1] - 5f, FloorY, 4f), new Vector3(CarStops[1] + 5f, FloorY + 0.02f, 4.3f), "hazard_stripes", 0.6f);
        crate("hall.crate.1", PumpHall, 86.6f, 8.4f, 1.2f);
        crate("hall.crate.2", PumpHall, 87.9f, 8.6f, 1f, 0.8f);
        crate("hall.crate.3", PumpHall, 101.4f, 11.6f, 1.2f);
        crate("hall.crate.4", PumpHall, 116.4f, 16.4f, 1.2f);
        stand("hall.bags", PumpHall, 109.6f, 5.4f, 110.2f, 7.8f, 1f, "sandbags");
        b.Item(Vests[0], PumpHall, new Vector3(118.4f, FloorY + 0.2f, 22.4f), ItemKind.Armour);

        // The pipe gallery: pipes low along its far wall (broken where the stair and the cell open off it) and high along its near one.
        foreach ((string part, float x0, float x1) in new[] { ("w", 88.2f, 95.8f), ("m", 98.4f, 126.2f), ("e", 127.8f, 133.1f), ("f", 134.5f, 139.8f) })
        {
            flat($"gallery.pipes.low.{part}", PipeGallery, new Vector3(x0, FloorY, 27.02f), new Vector3(x1, FloorY + 0.36f, 27.28f), "pipes", 0.36f);
        }

        flat("gallery.pipes.high", PipeGallery, new Vector3(88f, 2.5f, 24.32f), new Vector3(140f, 3f, 24.6f), "pipes", 0.5f);
        crate("gallery.crate", PipeGallery, 106f, 24.4f, 1f);
        crate("gallery.crate.2", PipeGallery, 120f, 26f, 1f);
        cell(Cells[1], 124.2f, 31f, new Vector3(129.94f, 0.2f, 29.4f), new Vector3(130f, 1.4f, 30.6f));
        cell(Cells[2], 126.3f, RailZ1 + Wall + 0.1f, new Vector3(133.94f, 0.2f, 3.9f), new Vector3(134f, 1.4f, 5.1f));

        // The control room: desks down the north wall either side of the cell's door, an island of them, a wall of screens.
        stand("control.desk.nw", Control, 121f, 6f, 128.8f, 6.9f, 1.1f, "console", 1.2f);
        stand("control.desk.ne", Control, 131.2f, 6f, 139f, 6.9f, 1.1f, "console", 1.2f);
        stand("control.island", Control, 127f, 13.6f, 133f, 15f, 1.05f, "console", 1.2f);
        flat("control.screens", Control, new Vector3(139.94f, 1.1f, 14.4f), new Vector3(140f, 2.5f, 22.4f), "monitors", 2f);
        flat("control.plan", Control, new Vector3(120.3f, 1.1f, 17f), new Vector3(120.36f, 2.4f, 21f), "plans_map", 2f);
        stand("control.cabinet", Control, 121f, 22.8f, 124f, 23.6f, 1.8f, "filing_cabinet", 1f);

        // (R34: the room was a bare floor with one island.) A second desk, the reactor's board along the
        // back wall with its own screens, and the line's diagram over the north desks.
        stand("control.desk.w", Control, 121.6f, 16.6f, 125.6f, 17.5f, 1.05f, "console", 1.2f);
        stand("control.board", Control, 125f, 23.3f, 130.6f, 23.95f, 2.3f, "metal_panel", 2f);
        flat("control.board.screens", Control, new Vector3(125.3f, 1.1f, 23.24f), new Vector3(130.3f, 2.1f, 23.3f), "monitors", 1.6f);
        flat("control.line", Control, new Vector3(131.6f, 1.5f, 6f), new Vector3(138.6f, 2.6f, 6.06f), "plans_map", 2.4f);

        // The corridor to the amber door.
        crate("works.east.crate", WorksEast, 143f, 9.2f, 1.2f);
        stand("works.east.bags", WorksEast, 147.4f, 10.2f, 148f, 12.8f, 1f, "sandbags");
        flat("works.east.stripe", WorksEast, new Vector3(AmberX - 0.05f, 2.7f, 10.1f), new Vector3(AmberX, 3f, 12.9f), "hazard_stripes", 0.6f);

        // The pit: a watch desk between the pumps.
        stand("pit.desk", Pit, 101.6f, 42.2f, 104.4f, 43f, 1f, "console", 1.2f, PitY);
        flat("pit.sign", Pit, new Vector3(90f, PitY + 1.4f, 41f), new Vector3(90.06f, PitY + 2.3f, 42f), "sign_danger", 1f);
    }

    private static void DressQuarters(LevelBuilder b, StandIt stand, FlatIt flat, CellIt cell)
    {
        stand("q.lobby.desk", QuartersLobby, 158.6f, 9f, 161f, 9.8f, 1f, "joinery", 1.2f);
        flat("q.lobby.picture", QuartersLobby, new Vector3(158.4f, 1.3f, 8f), new Vector3(160.2f, 2.3f, 8.05f), "painting_landscape", 1.8f);
        flat("q.corridor.picture.1", QuartersCorridor, new Vector3(172f, 1.3f, 12.95f), new Vector3(173.4f, 2.2f, 13f), "painting_still", 1.4f);
        flat("q.corridor.picture.2", QuartersCorridor, new Vector3(174.4f, 1.3f, 10f), new Vector3(175.6f, 2.2f, 10.05f), "painting_portrait", 1.2f);
        flat("q.corridor.runner", QuartersCorridor, new Vector3(163.3f, FloorY, 11f), new Vector3(186f, FloorY + 0.02f, 12f), "rug", 2f);

        // The bunk rooms.
        stand("q.bunks.a.bed.1", BunksWest, 164.3f, 4.7f, 166.3f, 5.6f, 0.45f, "blanket", 2f);
        stand("q.bunks.a.bed.2", BunksWest, 168f, 3.5f, 170f, 4.4f, 0.45f, "blanket", 2f);
        stand("q.bunks.a.bed.3", BunksWest, 171.6f, 3.5f, 173.6f, 4.4f, 0.45f, "blanket", 2f);
        stand("q.bunks.a.lockers", BunksWest, 173.3f, 6f, 173.9f, 8.4f, 1.9f, "metal_panel", 2f);
        stand("q.bunks.b.bed.1", BunksEast, 175.3f, 3.5f, 177.3f, 4.4f, 0.45f, "blanket", 2f);
        stand("q.bunks.b.bed.2", BunksEast, 179f, 3.5f, 181f, 4.4f, 0.45f, "blanket", 2f);
        stand("q.bunks.b.bed.3", BunksEast, 183f, 3.5f, 185f, 4.4f, 0.45f, "blanket", 2f);
        stand("q.bunks.b.table", BunksEast, 176.2f, 7f, 177.4f, 8.2f, 0.8f, "wood_dark", 1.2f);

        // The linen store the last technician is in, and the armoury.
        stand("q.store.shelves", Cells[3], 164.2f, 17.3f, 168.6f, 17.9f, 2f, "blanket", 1f);
        cell(Cells[3], 164.2f, 13.5f, new Vector3(169.94f, 0.2f, 15.4f), new Vector3(170f, 1.4f, 16.6f));
        stand("q.armoury.racks", Armoury, 172f, 18.3f, 184.6f, 18.9f, 2f, "toolboard", 2f);
        stand("q.armoury.counter", Armoury, 173.4f, 15.4f, 176.4f, 16.2f, 1.05f, "crate_metal", 1.5f);
        stand("q.armoury.crate", Armoury, 183.6f, 13.6f, 185f, 15f, 0.9f, "crate_stencil", 1.4f);
        b.Item(Vests[1], Armoury, new Vector3(182.6f, FloorY + 0.2f, 16.6f), ItemKind.Armour);
        b.Weapon("lair.armoury.shotgun", Armoury, new Vector3(174.9f, FloorY + 0.5f, 14.9f), "harrow12");

        // The mess: three long tables, a counter along the far wall, the platform's line.
        stand("q.mess.table.1", Mess, 189.4f, 6.4f, 194.4f, 7.4f, 0.8f, "wood_polished", 2f);
        stand("q.mess.table.2", Mess, 189.4f, 13f, 194.4f, 14f, 0.8f, "wood_polished", 2f);
        stand("q.mess.table.3", Mess, 197.4f, 9.6f, 202.4f, 10.6f, 0.8f, "wood_polished", 2f);
        foreach ((string table, float x0, float z) in new[] { ("1", 189.4f, 6.9f), ("2", 189.4f, 13.5f), ("3", 197.4f, 10.1f) })
        {
            // A cloth down each: the tables were three black boxes.
            flat($"q.mess.cloth.{table}", Mess, new Vector3(x0 + 0.2f, 0.8f, z - 0.3f), new Vector3(x0 + 4.8f, 0.82f, z + 0.3f), "blanket", 1.2f);
        }
        stand("q.mess.counter", Mess, 188f, 19.8f, 200f, 20.6f, 1.05f, "joinery", 1.5f);
        stand("q.mess.urn", Mess, 201.6f, 19.6f, 202.6f, 20.6f, 1.5f, "crate_metal", 1f);
        flat("q.mess.line", Mess, new Vector3(CarStops[2] - 4f, FloorY, 4.3f), new Vector3(CarStops[2] + 4f, FloorY + 0.02f, 4.6f), "hazard_stripes", 0.6f);
        flat("q.mess.notice", Mess, new Vector3(186.3f, 1.2f, 15f), new Vector3(186.36f, 2.2f, 17f), "notice_board", 2f);

        // The cinema: three rows facing the screen on the south wall, the projector's box at the back.
        for (int row = 0; row < 3; row++)
        {
            float z = 12.6f + row * 2.2f;
            stand($"q.cinema.row.{row + 1}", Cinema, 209f, z, 220f, z + 0.6f, 0.95f, "carpet_red", 1f);
        }

        flat("q.cinema.screen", Cinema, new Vector3(209.4f, 1.1f, 21.92f), new Vector3(219.6f, 4.1f, 22f), "cinema_screen", 10.2f);
        stand("q.cinema.projector", Cinema, 213.6f, 8f, 215.4f, 9f, 2.1f, "crate_metal", 1.8f);

        // The landing before the red door.
        stand("q.landing.bench", Landing, 224f, 4.5f, 226.4f, 5.1f, 0.5f, "wood_polished", 1.2f);
        flat("q.landing.picture", Landing, new Vector3(225f, 1.3f, 13.94f), new Vector3(227f, 2.4f, 14f), "painting_portrait", 2f);
        flat("q.landing.stripe", Landing, new Vector3(RedX - 0.05f, 2.7f, 7.6f), new Vector3(RedX, 3f, 10.4f), "hazard_stripes", 0.6f);
    }

    private static void DressCrater(LevelBuilder b, StandIt stand, FlatIt flat)
    {
        // The station: benches, a carpet to the car's door.
        stand("ride.platform.bench.n", RidePlatform, 232f, 4.5f, 234.6f, 5.1f, 0.5f, "wood_polished", 1.3f);
        stand("ride.platform.bench.s", RidePlatform, 232f, 12.9f, 234.6f, 13.5f, 0.5f, "wood_polished", 1.3f);
        flat("ride.platform.carpet", RidePlatform, new Vector3(231f, FloorY, 8f), new Vector3(240f, FloorY + 0.02f, 10f), "carpet_red", 2f);
        stand("ride.car.bench", RideCar, 241.3f, CarZ0, 248.3f, CarZ0 + 0.45f, 0.45f, "wood_polished", 1.4f);
        stand("ride.other.bench", RideOther, 241.3f, OtherZ1 - 0.45f, 248.3f, OtherZ1, 0.45f, "wood_polished", 1.4f);
        flat("ride.arrive.carpet", RideArrive, new Vector3(249.6f, FloorY, 8f), new Vector3(256f, FloorY + 0.02f, 10f), "carpet_red", 2f);

        // The end of the car, standing in the wall at each station with its door in it: cream and teal,
        // a lamp either side, and the dark of the tunnel round it.
        foreach ((string station, string room, float x0, float x1) in new[] { ("platform", RidePlatform, 239.9f, 240f), ("arrive", RideArrive, 249.6f, 249.7f) })
        {
            float darkX0 = x0 < 245f ? x0 + 0.04f : x0, darkX1 = x0 < 245f ? x1 : x1 - 0.04f;
            flat($"ride.{station}.tunnel.n", room, new Vector3(darkX0, FloorY, 6.2f), new Vector3(darkX1, 3.3f, CarZ0), "gun_black", 2f);
            flat($"ride.{station}.tunnel.s", room, new Vector3(darkX0, FloorY, CarZ1), new Vector3(darkX1, 3.3f, 11.8f), "gun_black", 2f);
            flat($"ride.{station}.tunnel.top", room, new Vector3(darkX0, CarHead, CarZ0), new Vector3(darkX1, 3.3f, CarZ1), "gun_black", 2f);
            flat($"ride.{station}.car.n", room, new Vector3(x0, FloorY, CarZ0), new Vector3(x1, CarHead, 8.2f), "lair_car", CarHead + 0.7f);
            flat($"ride.{station}.car.s", room, new Vector3(x0, FloorY, 9.8f), new Vector3(x1, CarHead, CarZ1), "lair_car", CarHead + 0.7f);
            flat($"ride.{station}.car.top", room, new Vector3(x0, 2.2f, 8.2f), new Vector3(x1, CarHead, 9.8f), "lair_car", CarHead + 0.7f);
            float lampX = x0 < 245f ? x0 - 0.06f : x1;
            flat($"ride.{station}.lamp.n", room, new Vector3(lampX, 1.7f, 7.5f), new Vector3(lampX + 0.06f, 1.95f, 7.75f), "lamp_red_glow", 0.25f);
            flat($"ride.{station}.lamp.s", room, new Vector3(lampX, 1.7f, 10.25f), new Vector3(lampX + 0.06f, 1.95f, 10.5f), "lamp_red_glow", 0.25f);
        }
        stand("ride.arrive.urn.n", RideArrive, 254.6f, 4.6f, 255.4f, 5.4f, 1.3f, "marble_wall", 1f);
        // (R36: the landing ends at the rail of his platform, and the second urn stands on that.)
        stand("ride.arrive.urn.s", RideHis, 254.6f, OtherZ1 - 1.1f, 255.4f, OtherZ1 - 0.3f, 1.3f, "marble_wall", 1f);
        flat("ride.his.carpet", RideHis, new Vector3(249.6f, FloorY, HisCarDoorZ - 0.9f), new Vector3(256f, FloorY + 0.02f, HisCarDoorZ + 0.9f), "carpet_red", 2f);
        flat("ride.his.car.n", RideHis, new Vector3(249.6f, FloorY, OtherZ0), new Vector3(249.7f, CarHead, HisCarDoorZ - 0.7f), "lair_car", CarHead + 0.7f);
        flat("ride.his.car.s", RideHis, new Vector3(249.6f, FloorY, HisCarDoorZ + 0.7f), new Vector3(249.7f, CarHead, OtherZ1), "lair_car", CarHead + 0.7f);
        flat("ride.his.car.top", RideHis, new Vector3(249.6f, 2.2f, HisCarDoorZ - 0.7f), new Vector3(249.7f, CarHead, HisCarDoorZ + 0.7f), "lair_car", CarHead + 0.7f);

        // The dining room: four pillars, the table laid for twelve, and Varrick's plates on it, each
        // with the circle cut by a line (STORY: the symbol's sighting for this mission).
        (float X, float Z)[] pillars = [(265f, 3.6f), (274f, 3.6f), (265f, 11.6f), (274f, 11.6f)];
        for (int i = 0; i < pillars.Length; i++)
        {
            stand($"dining.pillar.{i + 1}", Dining, pillars[i].X, pillars[i].Z, pillars[i].X + 0.8f, pillars[i].Z + 0.8f, DiningHead, "marble_wall", 2f);
        }

        const float tableX0 = 262.4f, tableX1 = 277.6f, tableZ0 = 7.3f, tableZ1 = 8.7f, tableTop = 0.8f;
        stand("dining.table", Dining, tableX0, tableZ0, tableX1, tableZ1, tableTop, "wood_polished", 2f);
        flat("dining.runner", Dining, new Vector3(tableX0 + 0.4f, tableTop, 7.86f), new Vector3(tableX1 - 0.4f, tableTop + 0.02f, 8.14f), "carpet_red", 1f);
        for (int i = 0; i < 6; i++)
        {
            float x = tableX0 + 1.3f + i * 2.5f;
            flat($"dining.plate.n.{i + 1}", Dining, new Vector3(x - 0.22f, tableTop, tableZ0 + 0.08f), new Vector3(x + 0.22f, tableTop + 0.03f, tableZ0 + 0.52f), "dinner_plate", 0.44f);
            flat($"dining.plate.s.{i + 1}", Dining, new Vector3(x - 0.22f, tableTop, tableZ1 - 0.52f), new Vector3(x + 0.22f, tableTop + 0.03f, tableZ1 - 0.08f), "dinner_plate", 0.44f);
            stand($"dining.chair.n.{i + 1}", Dining, x - 0.25f, tableZ0 - 0.75f, x + 0.25f, tableZ0 - 0.25f, 1.05f, "wood_dark", 1f);
            stand($"dining.chair.s.{i + 1}", Dining, x - 0.25f, tableZ1 + 0.25f, x + 0.25f, tableZ1 + 0.75f, 1.05f, "wood_dark", 1f);
        }

        flat("dining.portrait", Dining, new Vector3(DiningX1 - 0.06f, 2.6f, 10.6f), new Vector3(DiningX1, 4.8f, 12.6f), "painting_portrait", 2.2f);
        flat("dining.portrait.2", Dining, new Vector3(DiningX1 - 0.06f, 2.6f, 3.4f), new Vector3(DiningX1, 4.8f, 5.4f), "painting_landscape", 2.2f);
        flat("dining.rug", Dining, new Vector3(258f, FloorY, 5.6f), new Vector3(282f, FloorY + 0.02f, 10.4f), "rug", 4f);

        // The aisles: sideboards against the outer walls.
        foreach ((string side, string aisle, float wallZ) in new[] { ("n", AisleNorth, DiningZ0 - StripDepth), ("s", AisleSouth, DiningZ1 + StripDepth - 0.6f) })
        {
            stand($"aisle.{side}.sideboard.w", aisle, 264.4f, wallZ, 267f, wallZ + 0.6f, 1f, "joinery", 1.6f);
            stand($"aisle.{side}.sideboard.e", aisle, 270.6f, wallZ, 273.6f, wallZ + 0.6f, 1f, "joinery", 1.6f);
        }

        // Over each arch, on the room's side, a picture: the walled lengths of the galleries are not left bare.
        foreach ((string side, float z0, float z1) in new[] { ("n", DiningZ0, DiningZ0 + 0.06f), ("s", DiningZ1 - 0.06f, DiningZ1) })
        {
            flat($"dining.over.{side}.w", Dining, new Vector3(267.6f, 4.2f, z0), new Vector3(269.6f, 5.8f, z1), "painting_still", 2f);
            flat($"dining.over.{side}.e", Dining, new Vector3(274.6f, 4.2f, z0), new Vector3(276.6f, 5.8f, z1), "painting_landscape", 2f);
        }

        // (The baize doors at the far end of each aisle are real ones now: Lair.Service.cs.)
        stand("service.back.trolley", ServiceBack, BackX1 - 0.65f, 3.2f, BackX1 - 0.05f, 4.4f, 0.9f, "crate_metal", 1.2f);
        stand("service.back.linen", ServiceBack, BackX1 - 0.6f, 11.6f, BackX1 - 0.05f, 13.2f, 1.6f, "blanket", 1f);

        // The letter: on a small table at the far end of the north aisle, with the post that came for him.
        stand("aisle.n.lettertable", AisleNorth, 282.2f, -0.8f, 283f, 0f, 0.6f, "wood_polished", 0.8f);
        b.Item(Letter, AisleNorth, new Vector3(282.6f, FloorY + 0.6f, -0.4f), ItemKind.Quest);
    }
}
