using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the prison's rooms: cots and buckets in the cells, crates and cabinets down every
// corridor to fight from, your own things on a table in the property store, your file's terminal in the
// records room, the screens in the camera room, and in the loading bay the cover the last minute is
// held from. Every piece is a solid box standing on the floor; what hangs on a wall is thin scenery.
public static partial class Prison
{
    /// <summary>Your things, on the table in the property store: the pistol, the submachine gun, grenades and a vest.</summary>
    public const string GearPistol = "gear.wren9", GearGun = "gear.halden", GearGrenades = "gear.grenades", GearVest = "gear.vest";

    /// <summary>What is behind the third brick from the drain in your cell (STORY, mission 9: the scrap under the door).</summary>
    public const string Brick = "cell.brick";

    /// <summary>The records room's terminal, which wipes your file; and the file itself, on the desk beside it.</summary>
    public const string FileTerminal = "records.file", Evidence = "prison.file";

    /// <summary>The cameras, and the camera room's terminal that watches them.</summary>
    public const string MiddleCamera = "cam.middle", TopCamera = "cam.top", WatchTerminal = "watch.terminal";

    /// <summary>Seconds of holding Use to wipe your file. A first guess.</summary>
    public const float WipeFileSeconds = 4f;

    /// <summary>A box standing on a floor.</summary>
    private static void Stand(LevelBuilder b, string room, float y, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f) =>
        b.Prop(FormattableString.Invariant($"{room}.{texture}.{x0:0.##}.{z0:0.##}"), room, new Vector3(x0, y, z0), new Vector3(x1, y + height, z1), texture, metres);

    /// <summary>Something flat against a wall or lying on a floor: scenery.</summary>
    private static void Hang(LevelBuilder b, string room, string texture, Vector3 min, Vector3 max, float metres) =>
        b.Scenery(FormattableString.Invariant($"{room}.hung.{texture}.{min.X:0.##}.{min.Z:0.##}"), room, min, max, texture, metres);

    private static void Furnish(LevelBuilder b)
    {
        FurnishCells(b);
        FurnishMiddle(b);
        FurnishTop(b);
    }

    private static void FurnishCells(LevelBuilder b)
    {
        float y = CellsY;
        for (int i = 0; i < 4; i++)
        {
            // A cot along the west wall, a steel shelf on the north one, a bucket by the door.
            float x = i * 5f;
            string cell = $"c.cell.{i + 1}";
            Stand(b, cell, y, x + 0.2f, 0.3f, x + 1.1f, 2.3f, 0.45f, "blanket");
            Stand(b, cell, y, x + 2.8f, 0.2f, x + 4.2f, 0.7f, 0.8f, "metal_panel");
            Stand(b, cell, y, x + 4.1f, 4.9f, x + 4.5f, 5.3f, 0.35f, "hull_rust", 0.5f);
        }

        // Your cell: the meal on the shelf, a drain in the floor, and what Marsh's scrap was about.
        b.Prop("cell.tray", Cell, new Vector3(3.2f, y + 0.8f, 0.3f), new Vector3(3.8f, y + 0.84f, 0.62f), "paper", 0.5f);
        Hang(b, Cell, "grating", new Vector3(0.45f, y, 4.7f), new Vector3(0.85f, y + 0.02f, 5.1f), 0.4f);
        b.Weapon(Brick, Cell, new Vector3(0.4f, y, 3.7f), "knife");

        // The showers: two partitions and a bench.
        Stand(b, "c.showers", y, 23f, 0.2f, 23.15f, 1.9f, 2f, "wall_tiles", 2f);
        Stand(b, "c.showers", y, 26f, 0.2f, 26.15f, 1.9f, 2f, "wall_tiles", 2f);
        Stand(b, "c.showers", y, 20.4f, 4.5f, 23f, 5f, 0.45f, "wood_dark");

        // The interview room: a table and two chairs, and nothing else.
        Stand(b, "c.interview", y, 4f, 11f, 6f, 12f, 0.76f, "wood_dark");
        Stand(b, "c.interview", y, 3.2f, 11.3f, 3.6f, 11.7f, 0.45f, "wood_dark", 0.6f);
        Stand(b, "c.interview", y, 6.4f, 11.3f, 6.8f, 11.7f, 0.45f, "wood_dark", 0.6f);

        // The guardroom: a desk, a console, lockers, the floor's alarm, and a first-aid box.
        Stand(b, GuardRoom, y, 11f, 12.6f, 13.4f, 13.5f, 0.76f, "wood_dark", 1.2f);
        Stand(b, GuardRoom, y, 16.5f, 13.2f, 19.2f, 13.8f, 1.2f, "console", 1.2f);
        Stand(b, GuardRoom, y, 10.2f, 9.6f, 10.8f, 11.6f, 1.9f, "filing_cabinet", 1.9f);
        b.Button("alarm.cells", GuardRoom, new Vector3(15f, y + 1.3f, 13.97f), ButtonAction.Alarm, "button_hurt");
        b.Button("cells.medical", GuardRoom, new Vector3(19.67f, y + 1.35f, 11.5f), ButtonAction.Heal, "button_heal");

        // The store: crates, shelves, and cartridges for whatever you have taken.
        Stand(b, "c.store", y, 21f, 12.5f, 22.4f, 13.7f, 1f, "crate_wood");
        Stand(b, "c.store", y, 23f, 12.8f, 24f, 13.7f, 0.8f, "crate_metal");
        Stand(b, "c.store", y, 27.5f, 9.6f, 29.4f, 10.2f, 1.8f, "box_files", 1.8f);
        b.Button("store.cartridges", "c.store", new Vector3(29.67f, y + 1.35f, 12f), ButtonAction.Ammo, "button_ammo");

        // The block: something to get behind every few paces, clear of every door.
        Stand(b, Block, y, 9.9f, 6.05f, 10.9f, 6.75f, 1.1f, "crate_metal");
        Stand(b, Block, y, 8.5f, 8.3f, 9.6f, 8.95f, 1.1f, "crate_wood");
        Stand(b, Block, y, 19.9f, 6.05f, 21.2f, 6.75f, 1.2f, "crate_metal");
        Stand(b, Block, y, 21.8f, 8.3f, 22.9f, 8.95f, 1f, "crate_wood");
        Stand(b, Block, y, 27.6f, 6.05f, 28.6f, 6.7f, 1.2f, "crate_metal");
        Stand(b, CellLobby, y, 30.6f, 4.3f, 32f, 5.3f, 1.1f, "crate_wood");
        Stand(b, CellLobby, y, 34.4f, 9.6f, 35.7f, 10.7f, 1.3f, "crate_metal");
        Hang(b, Block, "sign_exit", new Vector3(29.93f, y + 2.3f, 6.2f), new Vector3(29.97f, y + 2.6f, 7f), 0.8f);
    }

    private static void FurnishMiddle(LevelBuilder b)
    {
        float y = MiddleY;
        Stand(b, MiddleLanding, y, 41.7f, 4.3f, 43f, 5.2f, 1.1f, "crate_metal");

        // The corridor: cover on alternate sides, and a camera over the door you came in by.
        Stand(b, Corridor, y, 36f, 9.35f, 37.2f, 10f, 1.1f, "crate_metal");
        Stand(b, Corridor, y, 33f, 11.6f, 34.2f, 12.25f, 1.1f, "crate_wood");
        Stand(b, Corridor, y, 25f, 9.35f, 26f, 10f, 1.2f, "filing_cabinet", 1.2f);
        Stand(b, Corridor, y, 20.4f, 11.6f, 21.6f, 12.25f, 1.1f, "crate_metal");
        Stand(b, Corridor, y, 15.4f, 9.35f, 16.6f, 10f, 1.1f, "crate_wood");
        Stand(b, Corridor, y, 9.4f, 11.65f, 10.6f, 12.25f, 1.2f, "crate_metal");
        b.Device(new DeviceDef
        {
            Id = MiddleCamera, Room = Corridor, Position = new Vector3(40.9f, y + 2.7f, 9.6f), Kind = DeviceKind.Camera,
            YawDegrees = FaceWest, SweepDegrees = 16f, RangeMetres = 14f, ConeDegrees = 26f, PeriodSeconds = 7f,
        });

        // Intake: a counter, a bench, a board to be stood against, lockers.
        Stand(b, Intake, y, 27f, 6f, 33f, 6.7f, 1.05f, "wood_dark", 1.4f);
        Stand(b, Intake, y, 26.5f, 3.2f, 30f, 3.7f, 0.45f, "wood_dark");
        Stand(b, Intake, y, 34.9f, 3.3f, 35.5f, 6f, 1.9f, "filing_cabinet", 1.9f);
        Hang(b, Intake, "notice_board", new Vector3(32f, y + 1f, 3.02f), new Vector3(33.6f, y + 2.1f, 3.06f), 1.6f);

        // The property store: boxed belongings along the back wall, a counter, and a table with what
        // came in last, which is yours.
        Stand(b, Property, y, 16.6f, 3.2f, 25.6f, 3.8f, 1.9f, "box_files", 1.9f);
        Stand(b, Property, y, 17f, 6.6f, 20f, 7.2f, 1.05f, "wood_dark", 1.4f);
        Stand(b, Property, y, 19f, 4.6f, 23f, 5.4f, 0.8f, "wood_dark", 1.2f);
        b.Weapon(GearPistol, Property, new Vector3(19.6f, y + 0.8f, 5.3f), "wren9");
        b.Weapon(GearGun, Property, new Vector3(20.6f, y + 0.8f, 5.3f), "halden_s");
        b.Weapon(GearGrenades, Property, new Vector3(21.6f, y + 0.8f, 5.3f), "grenade");
        b.Item(GearVest, Property, new Vector3(22.5f, y + 0.8f, 5.3f), ItemKind.Armour);

        // The records room: cabinets, a desk with your file on it, and the terminal it was typed at.
        Stand(b, Records, y, 6.2f, 3.2f, 12f, 3.8f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, Records, y, 15.3f, 3.3f, 15.8f, 7f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, Records, y, 8f, 6f, 10.4f, 6.9f, 0.76f, "wood_dark", 1.2f);
        Stand(b, Records, y, 12.6f, 3.25f, 14.4f, 3.75f, 0.76f, "wood_dark", 1.2f);
        b.Prop("records.screen", Records, new Vector3(13.1f, y + 0.76f, 3.3f), new Vector3(13.9f, y + 1.3f, 3.6f), "console", 0.8f);
        b.Item(Evidence, Records, new Vector3(9.2f, y + 0.76f, 6.8f), ItemKind.Quest);
        b.Device(new DeviceDef
        {
            Id = FileTerminal, Room = Records, Position = new Vector3(13.5f, y + 1.05f, 3.62f), Kind = DeviceKind.Recorder, UseSeconds = WipeFileSeconds,
            Says = new DeviceWords("WIPE YOUR FILE", "FILE WIPED", "YOUR FILE IS WIPED: THERE IS NO WARDEN ON THIS MACHINE"),
        });

        // The camera room: a console under a wall of screens, the terminal, the floor's alarm.
        Stand(b, Watch, y, 23f, 17.2f, 30.5f, 17.8f, 1.2f, "console", 1.2f);
        Hang(b, Watch, "monitors", new Vector3(24f, y + 1.4f, 17.94f), new Vector3(29f, y + 2.3f, 17.98f), 1.6f);
        b.BareLamp("watch.screens", Watch, new Vector3(26.5f, y + 1.9f, 17.6f), new Vector3(0.5f, 0.85f, 0.65f), 6f);
        b.Device(new DeviceDef
        {
            Id = WatchTerminal, Room = Watch, Position = new Vector3(26.5f, y + 1.25f, 17.16f), Kind = DeviceKind.Terminal,
            Menu =
            [
                new TerminalEntry("MIDDLE FLOOR CAMERA", TerminalAction.WatchCamera, MiddleCamera),
                new TerminalEntry("TOP FLOOR CAMERA", TerminalAction.WatchCamera, TopCamera),
                new TerminalEntry("STOP THE ALARM", TerminalAction.StopAlarm),
            ],
        });
        b.Button("alarm.middle", Watch, new Vector3(22.03f, y + 1.3f, 15f), ButtonAction.Alarm, "button_hurt");

        // The floor chief's office: a desk, cabinets, and a first-aid box.
        Stand(b, Office, y, 12f, 15.5f, 15f, 16.5f, 0.76f, "wood_dark", 1.2f);
        Stand(b, Office, y, 8.2f, 17.3f, 12f, 17.8f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, Office, y, 18f, 13.2f, 19.4f, 14.4f, 1f, "crate_metal");
        b.Button("office.medical", Office, new Vector3(21.67f, y + 1.35f, 15.3f), ButtonAction.Heal, "button_heal");

        Stand(b, MiddleLobby, y, 0.3f, 11.4f, 1.6f, 12.7f, 1.1f, "crate_metal");
    }

    private static void FurnishTop(LevelBuilder b)
    {
        float y = TopY;
        Stand(b, TopLanding, y, 0.3f, -2.8f, 1.5f, -1.8f, 1.1f, "crate_wood");

        // The corridor: cover, and a camera over the duty office's door.
        Stand(b, TopCorridor, y, 8f, -2.95f, 9.2f, -2.3f, 1.1f, "crate_metal");
        Stand(b, TopCorridor, y, 15.5f, -0.7f, 16.7f, -0.05f, 1.1f, "crate_wood");
        Stand(b, TopCorridor, y, 19f, -2.95f, 20.2f, -2.3f, 1.2f, "filing_cabinet", 1.2f);
        Stand(b, TopCorridor, y, 26.8f, -0.7f, 28f, -0.05f, 1.1f, "crate_metal");
        b.Device(new DeviceDef
        {
            Id = TopCamera, Room = TopCorridor, Position = new Vector3(29.8f, y + 2.7f, -0.35f), Kind = DeviceKind.Camera,
            YawDegrees = FaceWest, SweepDegrees = 16f, RangeMetres = 14f, ConeDegrees = 26f, PeriodSeconds = 7f,
        });

        // The bunk room: cots down both sides, clear of the door, and lockers.
        for (int i = 0; i < 4; i++)
        {
            float x = 6.4f + i * 2.8f;
            Stand(b, Bunks, y, x, -8.8f, x + 1.9f, -7.9f, 0.45f, "blanket");
            if (i is 0 or 3)
            {
                Stand(b, Bunks, y, x, -4.4f, x + 1.9f, -3.5f, 0.45f, "blanket");
            }
        }

        Stand(b, Bunks, y, 17.1f, -8f, 17.6f, -5f, 1.9f, "filing_cabinet", 1.9f);

        // The mess: two tables with benches, and a range.
        foreach (float x in new[] { 20f, 25f })
        {
            Stand(b, Mess, y, x, -7.2f, x + 3f, -6.3f, 0.76f, "wood_dark", 1.2f);
            Stand(b, Mess, y, x, -7.9f, x + 3f, -7.5f, 0.45f, "wood_dark");
            Stand(b, Mess, y, x, -6f, x + 3f, -5.6f, 0.45f, "wood_dark");
        }

        Stand(b, Mess, y, 18.3f, -8.95f, 21f, -8.3f, 0.9f, "range_front", 0.9f);

        // The armoury: crates, a vest, grenades, cartridges.
        Stand(b, Armoury, y, 7f, 2f, 8.4f, 3.2f, 1f, "crate_metal");
        Stand(b, Armoury, y, 14f, 4f, 15.6f, 5.6f, 1.2f, "crate_wood");
        Stand(b, Armoury, y, 6.3f, 5.3f, 11f, 5.8f, 1.6f, "toolboard", 1.6f);
        b.Item("armoury.vest", Armoury, new Vector3(9.4f, y, 4f), ItemKind.Armour);
        b.Weapon("armoury.grenades", Armoury, new Vector3(11f, y, 4.4f), "grenade");
        b.Button("armoury.cartridges", Armoury, new Vector3(17.67f, y + 1.35f, 3f), ButtonAction.Ammo, "button_ammo");

        // The wash room: partitions, and a first-aid box.
        Stand(b, Wash, y, 21f, 3.8f, 21.15f, 5.8f, 2f, "wall_tiles", 2f);
        Stand(b, Wash, y, 24f, 3.8f, 24.15f, 5.8f, 2f, "wall_tiles", 2f);
        Stand(b, Wash, y, 27f, 3.8f, 27.15f, 5.8f, 2f, "wall_tiles", 2f);
        b.Button("wash.medical", Wash, new Vector3(29.97f, y + 1.35f, 2.4f), ButtonAction.Heal, "button_heal");

        // The duty office: a desk, a console, the key board, the floor's alarm.
        Stand(b, Duty, y, 33f, -5.4f, 36f, -4.5f, 0.76f, "wood_dark", 1.2f);
        Stand(b, Duty, y, 31f, 2.2f, 35f, 2.8f, 1.2f, "console", 1.2f);
        Hang(b, Duty, "key_board", new Vector3(31f, y + 1.2f, -5.98f), new Vector3(32.2f, y + 2f, -5.94f), 1.2f);
        b.Button("alarm.top", Duty, new Vector3(34.5f, y + 1.3f, -5.97f), ButtonAction.Alarm, "button_hurt");

        // The loading bay: crates to hold it from, drums that are better not stood beside, a trailer.
        Stand(b, LoadingBay, y, 42f, -6f, 44f, -4.4f, 1.2f, "crate_wood", 1.2f);
        Stand(b, LoadingBay, y, 42.5f, 2.5f, 44.5f, 4.5f, 1.4f, "crate_metal", 1.4f);
        Stand(b, LoadingBay, y, 47f, -2.6f, 49f, -0.8f, 1.1f, "crate_stencil", 1.5f);
        Stand(b, LoadingBay, y, 49.6f, 2.6f, 51.6f, 4.6f, 1.3f, "crate_wood", 1.3f);
        Stand(b, LoadingBay, y, 51f, -7.5f, 53.4f, -5.6f, 1.5f, "crate_metal", 1.5f);
        Stand(b, LoadingBay, y, 53.4f, 3.4f, 57.4f, 5.8f, 2.4f, "container_rust", 2.4f);
        b.Drum("bay.drum.1", LoadingBay, new Vector3(45.6f, y, 6.3f));
        b.Drum("bay.drum.2", LoadingBay, new Vector3(46.6f, y, 6.4f));
        Hang(b, LoadingBay, "hazard_stripes", new Vector3(57.93f, y, -3.6f), new Vector3(57.97f, y + 0.3f, -3.05f), 0.6f);
        Hang(b, LoadingBay, "sign_exit", new Vector3(57.93f, y + 3.7f, 1.3f), new Vector3(57.97f, y + 4f, 2.1f), 0.8f);

        // Outside: a lorry backed up to the wall, waiting for nobody now.
        Stand(b, Yard, y, 60.4f, 4.4f, 64.4f, 6.4f, 2.2f, "van_boards", 2.2f);
        Stand(b, Yard, y, 64.4f, 4.6f, 65.8f, 6.2f, 1.7f, "cab_plate", 1.7f);
    }
}
