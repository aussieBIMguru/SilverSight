using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the rooms: the party's furniture and the seats a guest may take, the study's safe and the
// ledger in it, the telephone, the cameras and the box they run from, and what has been left for you.
public static partial class Embassy
{
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    /// <summary>The safe's three numbers. The slip in the smoking room has them; so does a patient ear.</summary>
    private static readonly int[] SafeNumbers = [22, 9, 35];

    /// <summary>
    /// A chair: a seat and a back, and a place to sit. Anyone may take it who finds it empty.
    /// </summary>
    /// <param name="facing">The way someone sat in it faces, in degrees: 0 north, 90 west, 180 south, −90 east.</param>
    private static void Chair(LevelBuilder b, string id, string room, float x, float z, float facing, float y = 0f, string cloth = "cloth_red")
    {
        float radians = facing * MathF.PI / 180f;
        Vector2 forward = new(-MathF.Sin(radians), -MathF.Cos(radians)), back = new Vector2(x, z) - forward * 0.3f;
        bool alongZ = MathF.Abs(forward.Y) > 0.5f;
        float halfX = alongZ ? 0.25f : 0.05f, halfZ = alongZ ? 0.05f : 0.25f;
        b.Prop(id, room, new Vector3(x - 0.25f, y, z - 0.25f), new Vector3(x + 0.25f, y + 0.45f, z + 0.25f), cloth, 0.6f);
        b.Prop(id + ".back", room, new Vector3(back.X - halfX, y, back.Y - halfZ), new Vector3(back.X + halfX, y + 1f, back.Y + halfZ), cloth, 0.6f);
        b.Seat(id, room, new Vector3(x, y, z), facing);
    }

    private static void Furnish(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        FurnishParty(b);
        FurnishStaff(b);
        FurnishUpstairs(b);
        FurnishOutside(b);
    }

    /// <summary>The rooms a guest is welcome in.</summary>
    private static void FurnishParty(LevelBuilder b)
    {
        // The hall: tubs either side of the door, the visitors' book, and the house's alarm by the pantry door.
        b.Prop("hall.tub.w", Hall, new Vector3(18.6f, 0f, 0.3f), new Vector3(19.4f, 1.5f, 1.1f), "hedge", 1f);
        b.Prop("hall.tub.e", Hall, new Vector3(24.6f, 0f, 0.3f), new Vector3(25.4f, 1.5f, 1.1f), "hedge", 1f);
        b.Prop("hall.book", Hall, new Vector3(16.2f, 0f, 4.4f), new Vector3(16.9f, 0.9f, 5.6f), "wood_polished", 1f);
        b.Button("alarm.hall", Hall, new Vector3(27.97f, 1.3f, 1.4f), ButtonAction.Alarm, "button_hurt");

        // The cloakroom: a counter, racks of coats behind it, and behind the last rack what Quill left.
        b.Prop("cloak.counter", Cloakroom, new Vector3(12.8f, 0f, 0.3f), new Vector3(13.2f, 1f, 4.2f), "wood_polished", 1.2f);
        b.Prop("cloak.rack.w", Cloakroom, new Vector3(6.3f, 0f, 0.4f), new Vector3(6.9f, 1.8f, 4.2f), "cloth_grey", 1f);
        b.Prop("cloak.rack.n", Cloakroom, new Vector3(8.2f, 0f, 0.3f), new Vector3(11.6f, 1.8f, 0.9f), "cloth_black", 1f);
        b.Prop("cloak.rack.m", Cloakroom, new Vector3(8.2f, 0f, 2.6f), new Vector3(11.2f, 1.8f, 3.2f), "cloth_grey", 1f);
        b.Weapon(Pistol, Cloakroom, new Vector3(7.5f, 0f, 5f), "halden_s");

        // The smoking room: armchairs round a low table by the fire, and on the drinks cabinet, by the decanters, his combination.
        b.Prop("smoking.fireplace", Smoking, new Vector3(6.05f, 0f, 8.8f), new Vector3(6.5f, 1.5f, 10.9f), "wall_stone", 1.2f);
        b.Lamp("smoking.fire", Smoking, new Vector3(6.9f, 0.5f, 9.85f), new Vector3(1.3f, 0.55f, 0.18f), 4.5f, breakable: false);
        b.Prop("smoking.table", Smoking, new Vector3(9.1f, 0f, 9.6f), new Vector3(10.3f, 0.45f, 10.4f), "wood_polished", 1f);
        Chair(b, "smoking.chair.1", Smoking, 9f, 8.6f, FaceSouth, cloth: "cloth_green");
        Chair(b, "smoking.chair.2", Smoking, 10.4f, 8.6f, FaceSouth, cloth: "cloth_green");
        Chair(b, "smoking.chair.3", Smoking, 9f, 11.4f, FaceNorth, cloth: "cloth_green");
        Chair(b, "smoking.chair.4", Smoking, 10.4f, 11.4f, FaceNorth, cloth: "cloth_green");
        b.Prop("smoking.cabinet", Smoking, new Vector3(12.6f, 0f, 13.1f), new Vector3(15.2f, 1.1f, 13.6f), "wood_polished", 1f);
        b.Prop("smoking.books", Smoking, new Vector3(7.4f, 0f, 6.05f), new Vector3(13.4f, 2.4f, 6.45f), "bookshelf", 1.2f);
        b.Item(Combination, Smoking, new Vector3(13.7f, 1.1f, 13.22f), ItemKind.Code);

        // The dining room: one long table laid for a supper nobody has sat down to yet, and a sideboard.
        b.Prop("dining.table", Dining, new Vector3(34.3f, 0f, 2.6f), new Vector3(36.7f, 0.8f, 11.2f), "cloth_white", 1.5f);
        for (int i = 0; i < 4; i++)
        {
            Chair(b, $"dining.chair.w{i + 1}", Dining, 33.7f, 3.6f + i * 2.2f, FaceEast);
            Chair(b, $"dining.chair.e{i + 1}", Dining, 37.3f, 3.6f + i * 2.2f, FaceWest);
        }

        b.Prop("dining.sideboard", Dining, new Vector3(32.5f, 0f, 0.15f), new Vector3(38.5f, 1f, 0.7f), "wood_polished", 1.4f);
        b.Lamp("dining.candles", Dining, new Vector3(35.5f, 1.15f, 7f), Lantern, 4f);

        // The ballroom: the band at the west end, chairs under the stair for those sitting a dance out,
        // and a buffet along the garden wall.
        b.Prop("ballroom.piano", Ballroom, new Vector3(6.5f, 0f, 17.4f), new Vector3(8.3f, 1.1f, 19.6f), "cloth_black", 1f);
        Chair(b, "ballroom.stool", Ballroom, 9f, 18.5f, FaceWest, cloth: "cloth_black");
        b.Prop("ballroom.stand", Ballroom, new Vector3(8.9f, 0f, 21.1f), new Vector3(9.1f, 1.2f, 21.6f), "wood_polished", 0.6f);
        for (int i = 0; i < 4; i++)
        {
            Chair(b, $"ballroom.chair.{i + 1}", Ballroom, 20.3f + i * 1.13f, 15.25f, FaceSouth);
        }

        b.Prop("ballroom.buffet", Ballroom, new Vector3(18.6f, 0f, 25.9f), new Vector3(26.4f, 0.9f, 26.5f), "cloth_white", 1.5f);
        b.Prop("ballroom.tub.w", Ballroom, new Vector3(6.2f, 0f, 25.7f), new Vector3(7f, 1.6f, 26.5f), "hedge", 1f);
        b.Prop("ballroom.tub.e", Ballroom, new Vector3(27f, 0f, 14.9f), new Vector3(27.8f, 1.6f, 15.7f), "hedge", 1f);
    }

    /// <summary>The staff's rooms: pantry, kitchen, service corridor, cellar, lane.</summary>
    private static void FurnishStaff(LevelBuilder b)
    {
        b.Prop("pantry.shelves", Pantry, new Vector3(28.4f, 0f, 3.05f), new Vector3(30.6f, 1.9f, 3.5f), "crate_wood", 1f);

        // The service corridor: a linen cupboard by the garden end, and a jacket hung beside it.
        b.Prop("corridor.linen", ServiceCorridor, new Vector3(28.4f, 0f, 25.3f), new Vector3(29.2f, 1.9f, 26.6f), "wood_polished", 1f);
        b.Prop("corridor.trolley", ServiceCorridor, new Vector3(28.4f, 0f, 15.2f), new Vector3(29f, 0.9f, 16.4f), "crate_metal", 0.8f);
        b.Item(Jacket, ServiceCorridor, new Vector3(30f, 0f, 25.6f), ItemKind.Uniform);

        // The kitchen: ranges down the east wall, a table in the middle, sinks, shelves, and the staff's alarm.
        b.Prop("kitchen.range", Kitchen, new Vector3(39.2f, 0f, 14.4f), new Vector3(39.9f, 0.95f, 20.6f), "console", 1.2f);
        b.Prop("kitchen.table", Kitchen, new Vector3(34.2f, 0f, 17.6f), new Vector3(36.8f, 0.9f, 22.4f), "crate_metal", 1.4f);
        b.Prop("kitchen.sink", Kitchen, new Vector3(31.1f, 0f, 14.6f), new Vector3(31.8f, 0.9f, 19.2f), "metal_panel", 1f);
        b.Prop("kitchen.shelves", Kitchen, new Vector3(31.1f, 0f, 23.4f), new Vector3(31.7f, 1.9f, 26.4f), "crate_wood", 1f);
        b.Button("alarm.kitchen", Kitchen, new Vector3(31.03f, 1.3f, 22.4f), ButtonAction.Alarm, "button_hurt");

        // The wine cellar: three long racks, and on the west wall the box the cameras upstairs run from.
        for (int i = 0; i < 3; i++)
        {
            float z = 15f + i * 2.4f;
            b.Prop($"cellar.rack.{i + 1}", WineCellar, new Vector3(32.2f, CellarY, z), new Vector3(38f, CellarY + 1.9f, z + 0.6f), "wine_rack", 1.6f);
        }

        b.Device(new DeviceDef { Id = "cellar.breaker", Room = WineCellar, Position = new Vector3(31.03f, CellarY + 1.4f, 19.3f), Kind = DeviceKind.BreakerBox, Links = Cameras });

        // The lane: bins by the staff door, and a van left half across it.
        b.Prop("lane.bins", Lane, new Vector3(43.2f, CellarY, 17.4f), new Vector3(44f, CellarY + 1.1f, 19f), "crate_metal", 0.8f);
        b.Prop("lane.van", Lane, new Vector3(45.2f, CellarY, 21.5f), new Vector3(47.2f, CellarY + 1.9f, 26.5f), "hull_plate", 2f);
        b.Prop("lane.van.cab", Lane, new Vector3(45.3f, CellarY, 26.5f), new Vector3(47.1f, CellarY + 1.5f, 27.9f), "metal_panel", 1.5f);
    }

    /// <summary>The private rooms: the study and its safe, the office and its telephone, the cameras.</summary>
    private static void FurnishUpstairs(LevelBuilder b)
    {
        // The study: his desk, books on two walls, and in the west wall the safe. The ledger stays in it.
        b.Prop("study.desk", Study, new Vector3(12f, UpperY, 11.4f), new Vector3(14.8f, UpperY + 0.85f, 12.6f), "wood_polished", 1.4f);
        Chair(b, "study.chair", Study, 13.4f, 10.7f, FaceSouth, UpperY, "cloth_green");
        b.Prop("study.books.n", Study, new Vector3(7f, UpperY, 9.05f), new Vector3(17.5f, UpperY + 2.4f, 9.5f), "bookshelf", 1.2f);
        b.Prop("study.books.e", Study, new Vector3(18.75f, UpperY, 10.2f), new Vector3(19.25f, UpperY + 2.4f, 16.4f), "bookshelf", 1.2f);
        b.Device(new DeviceDef
        {
            Id = Safe, Room = Study, Position = new Vector3(6.03f, UpperY + 1.2f, 14f), Kind = DeviceKind.Safe, Combination = SafeNumbers, Key = Combination, Needed = true,
        });
        b.Device(new DeviceDef
        {
            Id = Ledger, Room = Study, Position = new Vector3(6.03f, UpperY + 1.15f, 14.35f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Behind = Safe, Holds = Photographs, Needed = true,
        });

        // The office: his desk and the telephone on it, cabinets, and a chair by the door for whoever is minding him.
        b.Prop("office.desk", Office, new Vector3(34f, UpperY, 8.7f), new Vector3(37.2f, UpperY + 0.85f, 10f), "wood_polished", 1.4f);
        Chair(b, "office.chair", Office, 35.6f, 8f, FaceSouth, UpperY, "cloth_green");
        b.Prop("office.telephone", Office, new Vector3(34.9f, UpperY + 0.85f, 9.2f), new Vector3(35.3f, UpperY + 1f, 9.6f), "cloth_black", 0.4f);
        b.Device(new DeviceDef { Id = Phone, Room = Office, Position = new Vector3(35.1f, UpperY + 1.02f, 9.75f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Bug, Needed = true });
        b.Prop("office.cabinets", Office, new Vector3(39.3f, UpperY, 6.6f), new Vector3(39.9f, UpperY + 1.6f, 11f), "crate_metal", 1f);
        b.Prop("office.books", Office, new Vector3(31.1f, UpperY, 9f), new Vector3(31.6f, UpperY + 2.4f, 14f), "bookshelf", 1.2f);
        Chair(b, "office.guard.chair", Office, 38.9f, 15.9f, FaceWest, UpperY, "cloth_green");

        // Three cameras: the length of the gallery, the study, the office. One box in the cellar feeds them.
        b.Device(new DeviceDef { Id = Cameras[0], Room = Gallery, Position = new Vector3(6.25f, UpperY + 2.6f, 18.65f), Kind = DeviceKind.Camera, YawDegrees = FaceEast, SweepDegrees = 30f, RangeMetres = 18f });
        b.Device(new DeviceDef { Id = Cameras[1], Room = Study, Position = new Vector3(19f, UpperY + 2.6f, 16.7f), Kind = DeviceKind.Camera, YawDegrees = 55f, SweepDegrees = 70f, RangeMetres = 13f });
        b.Device(new DeviceDef { Id = Cameras[2], Room = Office, Position = new Vector3(31.3f, UpperY + 2.6f, 6.6f), Kind = DeviceKind.Camera, YawDegrees = -135f, SweepDegrees = 70f, RangeMetres = 13f });
        b.Button("alarm.gallery", Gallery, new Vector3(39.97f, UpperY + 1.3f, 18.65f), ButtonAction.Alarm, "button_hurt");

        // The guest rooms: a bed and a wardrobe each. The east one has the balcony.
        b.Prop("guest.1.bed", "up.guest.1", new Vector3(6.3f, UpperY, 22.4f), new Vector3(8.5f, UpperY + 0.55f, 25f), "cloth_white", 1.4f);
        b.Prop("guest.1.wardrobe", "up.guest.1", new Vector3(14.2f, UpperY, 23.4f), new Vector3(15.8f, UpperY + 2f, 25f), "wood_polished", 1.2f);
        b.Prop("guest.2.bed", GuestRoom, new Vector3(16.6f, UpperY, 22.6f), new Vector3(18.8f, UpperY + 0.55f, 25f), "cloth_white", 1.4f);
        b.Prop("guest.2.wardrobe", GuestRoom, new Vector3(26.2f, UpperY, 20.6f), new Vector3(27.8f, UpperY + 2f, 22.2f), "wood_polished", 1.2f);
        b.Prop("balcony.urn.w", Balcony, new Vector3(19.2f, UpperY, 25.7f), new Vector3(19.8f, UpperY + 0.9f, 26.3f), "wall_stone", 0.8f);
    }

    /// <summary>The drive, the terrace and the garden: light by the house, and things to stand behind beyond it.</summary>
    private static void FurnishOutside(LevelBuilder b)
    {
        // The drive: two cars drawn up, clipped hedges along the wall either side of the gate.

        b.Prop("forecourt.hedge.w", Forecourt, new Vector3(6.2f, 0f, -13.8f), new Vector3(18.4f, 1.2f, -13f), "hedge", 1.2f);
        b.Prop("forecourt.hedge.e", Forecourt, new Vector3(25.6f, 0f, -13.8f), new Vector3(39.8f, 1.2f, -13f), "hedge", 1.2f);
        b.Scenery("gate.pier.w", Gate, new Vector3(18.3f, 0f, -14.4f), new Vector3(19f, 4.2f, -13.7f), "wall_stone", 2.4f);
        b.Scenery("gate.pier.e", Gate, new Vector3(25f, 0f, -14.4f), new Vector3(25.7f, 4.2f, -13.7f), "wall_stone", 2.4f);

        // The terrace: two small tables, and urns at the corners.
        b.Prop("terrace.table.w", TerraceWest, new Vector3(8.6f, 0f, 29.1f), new Vector3(9.4f, 0.75f, 29.9f), "cloth_white", 0.8f);
        Chair(b, "terrace.chair.1", TerraceWest, 7.9f, 29.5f, FaceEast, cloth: "cloth_white");
        Chair(b, "terrace.chair.2", TerraceWest, 10.1f, 29.5f, FaceWest, cloth: "cloth_white");
        b.Prop("terrace.table.e", Terrace, new Vector3(19.6f, 0f, 29.6f), new Vector3(20.4f, 0.75f, 30.4f), "cloth_white", 0.8f);
        Chair(b, "terrace.chair.3", Terrace, 18.9f, 30f, FaceEast, cloth: "cloth_white");
        Chair(b, "terrace.chair.4", Terrace, 21.1f, 30f, FaceWest, cloth: "cloth_white");
        b.Prop("terrace.urn.w", TerraceWest, new Vector3(6.2f, 0f, 30.9f), new Vector3(6.9f, 1f, 31.6f), "wall_stone", 0.8f);
        b.Prop("terrace.urn.e", Terrace, new Vector3(26.9f, 0f, 30.9f), new Vector3(27.6f, 1f, 31.6f), "wall_stone", 0.8f);

        // The garden: a fountain in the middle, hedges low enough to see over and high enough to duck
        // behind, two benches, and trees along the far wall.
        b.Prop("garden.fountain", Garden, new Vector3(15.8f, 0f, 37.8f), new Vector3(18.2f, 0.5f, 40.2f), "wall_stone", 1.2f);
        b.Prop("garden.fountain.column", Garden, new Vector3(16.8f, 0.5f, 38.8f), new Vector3(17.2f, 1.6f, 39.2f), "wall_stone", 0.8f);
        (string Id, string Room, float X0, float Z0, float X1, float Z1)[] hedges =
        [
            ("nw", Garden, 8f, 34f, 14f, 34.8f), ("ne", Garden, 20f, 34f, 26f, 34.8f), ("sw", Garden, 8f, 43f, 14f, 43.8f), ("se", Garden, 20f, 43f, 26f, 43.8f),
            ("east.a", "garden.east", 30f, 36f, 30.8f, 44f), ("east.b", "garden.east", 35f, 34f, 38.6f, 34.8f),
        ];
        foreach ((string id, string room, float x0, float z0, float x1, float z1) in hedges)
        {
            b.Prop($"garden.hedge.{id}", room, new Vector3(x0, 0f, z0), new Vector3(x1, 1.2f, z1), "hedge", 1.2f);
        }

        Chair(b, "garden.bench.w", Garden, 11f, 41.4f, FaceNorth, cloth: "wood_polished");
        Chair(b, "garden.bench.e", Garden, 23f, 41.4f, FaceNorth, cloth: "wood_polished");
        foreach ((string id, string room, float x, float z) in new[] { ("w", Garden, 8.5f, 44.9f), ("m", Garden, 17f, 45f), ("e", "garden.east", 37.5f, 44.6f) })
        {
            b.Prop($"garden.tree.{id}", room, new Vector3(x - 0.22f, 0f, z - 0.22f), new Vector3(x + 0.22f, 2.4f, z + 0.22f), "timber_wall", 0.8f);
                        b.Scenery($"garden.tree.{id}.crown", room, new Vector3(x - 1.5f, 2.2f, z - 1.5f), new Vector3(x + 1.5f, 3.8f, z + 1.5f), "hedge", 1.6f);
            b.Scenery($"garden.tree.{id}.top", room, new Vector3(x - 0.9f, 3.8f, z - 0.9f), new Vector3(x + 0.9f, 5.2f, z + 0.9f), "hedge", 1.6f);
        }

        b.Prop("kitchen.bins", "garden.side", new Vector3(37.4f, 0f, 27.2f), new Vector3(38.6f, 1.1f, 28f), "crate_metal", 0.8f);
    }
}
