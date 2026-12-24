using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the house's rooms, and the devices the mission turns on: the key in Marsh's desk, the
// Chief's card, the shelf mark, the switches for the grid, the cameras and the microphones. Every piece
// of furniture is a solid box standing on the floor; what hangs on a wall is thin scenery against it.
public static partial class Archive
{
    /// <summary>A box of furniture standing on a room's floor.</summary>
    private static void Stand(LevelBuilder b, string room, float y, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f) =>
        b.Prop(FormattableString.Invariant($"{room}.{texture}.{x0:0.##}.{z0:0.##}"), room, new Vector3(x0, y, z0), new Vector3(x1, y + height, z1), texture, metres);

    /// <summary>Something small set on top of a piece of furniture.</summary>
    private static void On(LevelBuilder b, string room, float top, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f) =>
        b.Prop(FormattableString.Invariant($"{room}.on.{texture}.{x0:0.##}.{z0:0.##}"), room, new Vector3(x0, top, z0), new Vector3(x1, top + height, z1), texture, metres);

    /// <summary>A desk with its chair on one side: 0.76 m high, the chair 0.45.</summary>
    private static void Desk(LevelBuilder b, string room, float y, float x0, float z0, float x1, float z1, bool chairNorth, string wood = "wood_dark")
    {
        Stand(b, room, y, x0, z0, x1, z1, 0.76f, wood, 1.2f);
        float cx = (x0 + x1) / 2f, cz = chairNorth ? z0 - 0.55f : z1 + 0.55f;
        Stand(b, room, y, cx - 0.22f, cz - 0.22f, cx + 0.22f, cz + 0.22f, 0.45f, "wood_dark", 0.6f);
    }

    /// <summary>Something flat hung on a wall: a board, a map, a window. Scenery, 4 cm proud of the wall.</summary>
    private static void Hang(LevelBuilder b, string room, string texture, Vector3 min, Vector3 max, float metres) =>
        b.Scenery(FormattableString.Invariant($"{room}.hung.{texture}.{min.X:0.##}.{min.Z:0.##}"), room, min, max, texture, metres);

    /// <summary>A dark window in the north wall, onto the street: every front room has two.</summary>
    private static void Windows(LevelBuilder b, string room, float y, float x0)
    {
        foreach (float x in new[] { x0 + 2.2f, x0 + 6.4f })
        {
            Hang(b, room, "window_dark", new Vector3(x, y + 1f, 0.02f), new Vector3(x + 1.3f, y + 2.5f, 0.06f), 1.5f);
        }
    }

    /// <summary>A microphone with its red tell-tale: you are meant to see it before it hears you.</summary>
    private static void Microphone(LevelBuilder b, string id, string room, Vector3 at)
    {
        b.Device(new DeviceDef { Id = id, Room = room, Position = at, Kind = DeviceKind.Microphone });
        b.BareLamp(id + ".light", room, at - Vector3.UnitY * 0.18f, RedLamp, 2.6f);
    }

    private static void Furnish(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        FurnishGround(b);
        FurnishFirst(b);
        FurnishSecond(b);
        FurnishBelow(b);
        FurnishRoof(b);
    }

    private static void FurnishGround(LevelBuilder b)
    {
        // The public counter: a long counter with a grille on it, a flap at the east end, benches and a
        // table of forms on the public's side, cabinets behind.
        Stand(b, Counter, 0f, 0.3f, 4f, 7.6f, 4.7f, 1.05f, "wood_dark", 1.4f);
        On(b, Counter, 1.05f, 0.3f, 4.3f, 7.6f, 4.36f, 0.95f, "railing", 1f);
        Stand(b, Counter, 0f, 0.5f, 0.3f, 3f, 0.8f, 0.45f, "wood_polished", 1f);
        Stand(b, Counter, 0f, 7.4f, 0.4f, 9.2f, 1.1f, 1f, "wood_dark", 1f);
        On(b, Counter, 1f, 7.7f, 0.55f, 8.2f, 0.9f, 0.04f, "paper", 0.5f);
        On(b, Counter, 1f, 8.4f, 0.55f, 8.9f, 0.9f, 0.04f, "paper", 0.5f);
        Stand(b, Counter, 0f, 0.3f, 10.4f, 4.2f, 10.95f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, Counter, 0f, 5.9f, 10.4f, 9.4f, 10.95f, 1.4f, "filing_cabinet", 1.4f);
        Desk(b, Counter, 0f, 1.2f, 6.6f, 2.8f, 7.3f, chairNorth: false);
        Desk(b, Counter, 0f, 4.4f, 6.6f, 6f, 7.3f, chairNorth: false);
        On(b, Counter, 0.76f, 1.5f, 6.75f, 1.95f, 7.1f, 0.22f, "cloth_grey", 0.5f);
        On(b, Counter, 0.76f, 4.7f, 6.75f, 5.15f, 7.1f, 0.22f, "cloth_grey", 0.5f);
        Hang(b, Counter, "notice_board", new Vector3(0.02f, 1.1f, 1.4f), new Vector3(0.06f, 2.1f, 3f), 1.6f);
        Hang(b, Counter, "sign_registry", new Vector3(2.4f, 2.2f, 4.28f), new Vector3(5.4f, 2.7f, 4.38f), 3f);
        Windows(b, Counter, 0f, 0f);

        // The hall: the night desk facing the way in, the signing-in book on it, a bench, the kettle.
        Stand(b, Hall, 0f, 12.2f, 3.2f, 14.4f, 4f, 0.78f, "wood_polished", 1.2f);
        On(b, Hall, 0.78f, 12.5f, 3.4f, 13f, 3.8f, 0.05f, "paper", 0.5f);
        On(b, Hall, 0.78f, 13.1f, 3.0f + 0.25f, 13.3f, 3.45f, 0.4f, "brass", 0.4f);
        Stand(b, Hall, 0f, 13.08f, 1.78f, 13.52f, 2.22f, 0.45f, "wood_dark", 0.6f);
        Stand(b, Hall, 0f, 18.5f, 0.3f, 19.4f, 0.9f, 0.8f, "wood_dark", 0.8f);
        On(b, Hall, 0.8f, 18.8f, 0.45f, 19.05f, 0.7f, 0.24f, "gun_steel", 0.3f);
        Stand(b, Hall, 0f, 10.4f, 8f, 10.9f, 10.4f, 0.45f, "wood_polished", 1f);
        Stand(b, Hall, 0f, 16.6f, 0.25f, 17.9f, 0.7f, 1.9f, "wood_dark", 1.2f);
        Hang(b, Hall, "key_board", new Vector3(11.2f, 1.2f, 0.02f), new Vector3(12.4f, 2f, 0.06f), 1.2f);
        Hang(b, Hall, "painting_portrait", new Vector3(14.4f, 1.3f, 0.02f), new Vector3(15.6f, 2.7f, 0.06f), 1.4f);
        Hang(b, Hall, "rug", new Vector3(12.4f, 0.005f, 5f), new Vector3(17.2f, 0.02f, 8.6f), 4.8f);
        Microphone(b, "mic.hall", Hall, new Vector3(19.55f, 2.5f, 9.4f));
        b.Pad(DeskPad, Hall, new Vector3(13.3f, 0f, 5.4f), FaceNorth);

        // The post room: the sorting table, sacks, pigeonholes, the tube station. The lift's hatch is in
        // the east wall, behind where the trolley is left.
        Stand(b, Post, 0f, 23f, 4.6f, 26.6f, 6.2f, 0.9f, "wood_dark", 1.4f);
        On(b, Post, 0.9f, 23.4f, 4.9f, 24.2f, 5.5f, 0.12f, "paper", 0.8f);
        On(b, Post, 0.9f, 25.2f, 5.2f, 26f, 5.9f, 0.3f, "luggage", 0.8f);
        Stand(b, Post, 0f, 20.4f, 8.2f, 21.2f, 9f, 0.7f, "blanket", 0.8f);
        Stand(b, Post, 0f, 20.4f, 9.2f, 21.3f, 10.1f, 0.55f, "blanket", 0.8f);
        Stand(b, Post, 0f, 21.5f, 9.6f, 22.3f, 10.5f, 0.8f, "blanket", 0.8f);
        Stand(b, Post, 0f, 21.4f, 0.25f, 27.2f, 0.7f, 2f, "mailboxes", 1.9f);
        Stand(b, Post, 0f, 28.4f, 8.6f, 29.6f, 10.6f, 1.2f, "console", 1.2f);
        Hang(b, Post, "pipes", new Vector3(27.6f, 2.5f, 10.9f), new Vector3(29.9f, 3.1f, 10.98f), 1.2f);
        Stand(b, Post, 0f, 28.9f, 1.6f, 29.5f, 2.6f, 0.9f, "crate_metal", 0.9f);
        Windows(b, Post, 0f, 20f);
    }

    private static void FurnishFirst(LevelBuilder b)
    {
        float y = FirstY;

        // The typing pool: nine desks in three rows, a cover on every machine, the supervisor's at the head.
        foreach (float z in new[] { 2.1f, 5f, 7.9f })
        {
            foreach (float x in new[] { 1.1f, 3.9f, 6.7f })
            {
                Desk(b, Typing, y, x, z, x + 1.3f, z + 0.7f, chairNorth: false);
                On(b, Typing, y + 0.76f, x + 0.4f, z + 0.15f, x + 0.9f, z + 0.55f, 0.22f, "cloth_grey", 0.5f);
            }
        }

        Stand(b, Typing, y, 0.25f, 9.6f, 3.6f, 10.2f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, Typing, y, 8.9f, 0.4f, 9.4f, 0.9f, 1.7f, "wood_dark", 1f);
        Hang(b, Typing, "notice_board", new Vector3(0.02f, y + 1.1f, 4.2f), new Vector3(0.06f, y + 2.1f, 5.8f), 1.6f);
        Windows(b, Typing, y, 0f);

        // Marsh's room: her desk across the way to the Chief's stair, the machine, a vase, a sofa for
        // people kept waiting, cabinets she alone has the order of, and the registry's terminal.
        Stand(b, MarshRoom, y, 12.6f, 3.6f, 14.6f, 4.4f, 0.76f, "wood_polished", 1.2f);
        Stand(b, MarshRoom, y, 13.38f, 2.78f, 13.82f, 3.22f, 0.45f, "wood_dark", 0.6f);
        On(b, MarshRoom, y + 0.76f, 13.2f, 3.75f, 13.75f, 4.2f, 0.2f, "gun_black", 0.5f);
        On(b, MarshRoom, y + 0.76f, 12.75f, 3.8f, 13.05f, 4.1f, 0.03f, "cloth_yellow", 0.3f);
        On(b, MarshRoom, y + 0.76f, 14.05f, 4.1f, 14.2f, 4.25f, 0.42f, "brass", 0.3f);
        On(b, MarshRoom, y + 0.76f, 14.3f, 3.7f, 14.5f, 3.9f, 0.3f, "dress_red", 0.3f);
        Stand(b, MarshRoom, y, 10.3f, 6.6f, 11.1f, 9f, 0.45f, "carpet_red", 1f);
        Stand(b, MarshRoom, y, 10.3f, 6.4f, 10.55f, 9.2f, 0.9f, "carpet_red", 1f);
        Stand(b, MarshRoom, y, 15.4f, 0.25f, 19.2f, 0.8f, 1.4f, "filing_cabinet", 1.4f);
        Stand(b, MarshRoom, y, 18.4f, 7.4f, 19.4f, 8.8f, 0.76f, "wood_dark", 1f);
        On(b, MarshRoom, y + 0.76f, 18.7f, 7.7f, 19.3f, 8.5f, 0.45f, "console", 0.8f);
        Hang(b, MarshRoom, "rug", new Vector3(11.6f, y + 0.005f, 5.2f), new Vector3(15.8f, y + 0.02f, 8.4f), 4.2f);
        Hang(b, MarshRoom, "painting_still", new Vector3(12f, y + 1.4f, 0.02f), new Vector3(13.2f, y + 2.3f, 0.06f), 1.2f);
        Windows(b, MarshRoom, y, 10f);
        b.Item(ChiefKey, MarshRoom, new Vector3(15.05f, y, 3.3f), ItemKind.Key);
        b.Device(new DeviceDef { Id = DutyLogSpot, Room = MarshRoom, Position = new Vector3(18.66f, y + 1f, 8.1f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = DutyLog });

        // Hask's office: a plain desk, a wall of books, a map, and his coat still on the hook.
        Desk(b, HaskRoom, y, 24f, 2.8f, 26.4f, 3.6f, chairNorth: true);
        On(b, HaskRoom, y + 0.76f, 24.3f, 3f, 24.9f, 3.4f, 0.05f, "paper", 0.5f);
        On(b, HaskRoom, y + 0.76f, 25.5f, 3.1f, 25.7f, 3.3f, 0.4f, "brass", 0.3f);
        Stand(b, HaskRoom, y, 24.5f, 4.6f, 24.95f, 5.05f, 0.45f, "wood_dark", 0.6f);
        Stand(b, HaskRoom, y, 25.6f, 4.6f, 26.05f, 5.05f, 0.45f, "wood_dark", 0.6f);
        Stand(b, HaskRoom, y, 20.3f, 0.25f, 23.4f, 0.65f, 2.3f, "bookshelf", 1.6f);
        Stand(b, HaskRoom, y, 20.3f, 8.2f, 20.9f, 10.6f, 1.4f, "filing_cabinet", 1.4f);
        Hang(b, HaskRoom, "greatcoat", new Vector3(29.9f, y + 0.6f, 9.2f), new Vector3(29.97f, y + 1.9f, 9.9f), 1.3f);
        Hang(b, HaskRoom, "painting_landscape", new Vector3(26f, y + 1.3f, 10.94f), new Vector3(28.4f, y + 2.5f, 10.98f), 2.4f);
        Windows(b, HaskRoom, y, 20f);
    }

    private static void FurnishSecond(LevelBuilder b)
    {
        float y = SecondY;

        // The reading room: two long tables under green lamps, books to the ceiling.
        foreach (float z in new[] { 3.2f, 7f })
        {
            Stand(b, Reading, y, 1.5f, z, 5.5f, z + 0.8f, 0.76f, "wood_polished", 1.4f);
            On(b, Reading, y + 0.76f, 3.3f, z + 0.3f, 3.5f, z + 0.5f, 0.42f, "brass", 0.3f);
            On(b, Reading, y + 0.76f, 2f, z + 0.2f, 2.5f, z + 0.6f, 0.08f, "books", 0.5f);
            foreach (float x in new[] { 2f, 3.5f, 5f })
            {
                Stand(b, Reading, y, x - 0.22f, z + 1.05f, x + 0.22f, z + 1.5f, 0.45f, "wood_dark", 0.6f);
            }
        }

        Stand(b, Reading, y, 0.25f, 0.25f, 0.7f, 10.6f, 2.6f, "bookshelf", 1.6f);
        Stand(b, Reading, y, 7.2f, 9.9f, 9.4f, 10.4f, 2.6f, "bookshelf", 1.6f);
        Stand(b, Reading, y, 7.6f, 2.2f, 8.2f, 2.8f, 1.1f, "brass", 0.6f);
        Hang(b, Reading, "rug", new Vector3(1.2f, y + 0.005f, 2.6f), new Vector3(6f, y + 0.02f, 9f), 4.8f);
        Windows(b, Reading, y, 0f);
        Microphone(b, "mic.reading", Reading, new Vector3(9.55f, y + 2.5f, 9.4f));

        // The card index: ten thousand drawers in three ranks, and one drawer left out.
        foreach ((float x0, float x1) in new[] { (11.5f, 12.1f), (14.4f, 15.6f), (17.6f, 18.2f) })
        {
            Stand(b, Index, y, x0, 1.6f, x1, 8.8f, 1.5f, "card_index", 1.5f);
        }

        Stand(b, Index, y, 16.2f, 1.7f, 16.6f, 2.3f, 0.9f, "wood_dark", 0.6f);
        On(b, Index, y + 0.9f, 16.22f, 1.75f, 16.58f, 2.25f, 0.12f, "card_index", 0.5f);
        b.Item(ShelfMark, Index, new Vector3(16.85f, y, 2f), ItemKind.Code);
        b.Device(new DeviceDef
        {
            Id = "index.terminal", Room = Index, Position = new Vector3(13.2f, y + 1.1f, 0.14f), Kind = DeviceKind.Terminal,
            Menu = [new TerminalEntry("CAGE CAMERA", TerminalAction.WatchCamera, CageCamera), new TerminalEntry("LOBBY CAMERA", TerminalAction.WatchCamera, "cam.lobby")],
        });
        Stand(b, Index, y, 12.7f, 0.25f, 13.7f, 0.75f, 0.76f, "wood_dark", 1f);
        Windows(b, Index, y, 10f);

        // The Chief's office: a big desk, her card in its tray, two armchairs, books, a portrait.
        Stand(b, Chief, y, 24f, 2.8f, 27f, 3.8f, 0.78f, "wood_polished", 1.4f);
        Stand(b, Chief, y, 25.25f, 1.9f, 25.75f, 2.4f, 0.5f, "carpet_red", 0.6f);
        On(b, Chief, y + 0.78f, 24.3f, 3f, 24.9f, 3.5f, 0.06f, "paper", 0.5f);
        On(b, Chief, y + 0.78f, 25.3f, 3.3f, 25.5f, 3.5f, 0.42f, "brass", 0.3f);
        Stand(b, Chief, y, 23.6f, 5.6f, 24.3f, 6.3f, 0.5f, "carpet_red", 0.7f);
        Stand(b, Chief, y, 26.2f, 5.6f, 26.9f, 6.3f, 0.5f, "carpet_red", 0.7f);
        Stand(b, Chief, y, 20.3f, 0.25f, 23.2f, 0.65f, 2.6f, "bookshelf", 1.6f);
        Stand(b, Chief, y, 20.3f, 8f, 20.8f, 10.6f, 1.2f, "wood_polished", 1.2f);
        Hang(b, Chief, "painting_portrait", new Vector3(26.6f, y + 1.3f, 10.94f), new Vector3(27.8f, y + 2.7f, 10.98f), 1.4f);
        Hang(b, Chief, "rug", new Vector3(22.6f, y + 0.005f, 1.6f), new Vector3(28.4f, y + 0.02f, 7.2f), 5.6f);
        Windows(b, Chief, y, 20f);
        b.Item("chief.card", Chief, new Vector3(27.35f, y, 3.3f), ItemKind.Card, CardLevel.Red);
        b.Device(new DeviceDef
        {
            Id = "cam.chief", Room = SecondCorridor, Position = new Vector3(29.75f, y + 2.7f, 12.5f), Kind = DeviceKind.Camera,
            YawDegrees = FaceWest, SweepDegrees = 30f, RangeMetres = 9f, ConeDegrees = 22f, PeriodSeconds = 9f,
        });
    }

    private static void FurnishBelow(LevelBuilder b)
    {
        float y = BelowY;

        // The boiler and the stores: the boiler itself, its coal, shelves of what an office runs on, and
        // the fuse board on the east wall.
        Stand(b, Boiler, y, 1f, 1f, 3.6f, 4f, 2.4f, "hull_rust", 1.6f);
        Hang(b, Boiler, "pipes", new Vector3(0.02f, y + 2.3f, 4f), new Vector3(0.1f, y + 2.9f, 10.8f), 1.2f);
        Stand(b, Boiler, y, 0.3f, 4.6f, 2.2f, 6.4f, 0.8f, "coal", 1f);
        b.Crate("boiler.crate.1", Boiler, new Vector3(6.2f, y, 0.4f), new Vector3(7.2f, y + 1f, 1.4f));
        b.Crate("boiler.crate.2", Boiler, new Vector3(7.4f, y, 0.4f), new Vector3(8.4f, y + 1f, 1.4f));
        b.Crate("boiler.crate.3", Boiler, new Vector3(6.8f, y + 1f, 0.5f), new Vector3(7.7f, y + 1.9f, 1.4f), 12f);
        Stand(b, Boiler, y, 0.3f, 8f, 0.9f, 10.6f, 2f, "joinery", 1.2f);
        Stand(b, Boiler, y, 4.4f, 6.4f, 5.6f, 7.2f, 0.9f, "crate_metal", 0.9f);
        b.Device(new DeviceDef
        {
            Id = FuseBoard, Room = Boiler, Position = new Vector3(9.67f, y + 1.4f, 7f), Kind = DeviceKind.BreakerBox,
            Links = [.. Grid, CageCamera, "cam.lobby", "cam.chief"], RestoreSeconds = GridOutSeconds,
        });

        // The dead files: four ranks of them, to the ceiling.
        foreach (float x in new[] { 11.2f, 13.4f, 15.9f, 18.1f })
        {
            Stand(b, DeadFiles, y, x, 1f, x + 0.6f, 8f, 2.4f, "box_files", 1.2f);
        }

        Stand(b, DeadFiles, y, 12.2f, 9.6f, 12.9f, 10.5f, 0.9f, "crate_metal", 0.9f);

        // The duty room: the guards' table and kettle, their lockers, the roster, and the grid's switch.
        Stand(b, Duty, y, 23.6f, 4.2f, 26.4f, 5.4f, 0.76f, "wood_dark", 1.2f);
        On(b, Duty, y + 0.76f, 24f, 4.5f, 24.5f, 4.9f, 0.03f, "paper", 0.5f);
        On(b, Duty, y + 0.76f, 25.6f, 4.6f, 25.85f, 4.85f, 0.24f, "gun_steel", 0.3f);
        Stand(b, Duty, y, 24.78f, 2.78f, 25.22f, 3.22f, 0.45f, "wood_dark", 0.6f);
        Stand(b, Duty, y, 24.3f, 5.8f, 24.75f, 6.25f, 0.45f, "wood_dark", 0.6f);
        Stand(b, Duty, y, 25.6f, 5.8f, 26.05f, 6.25f, 0.45f, "wood_dark", 0.6f);
        Stand(b, Duty, y, 20.3f, 0.3f, 20.9f, 3.4f, 1.9f, "metal_panel", 1f);
        Stand(b, Duty, y, 20.3f, 8.4f, 21.3f, 10.6f, 0.45f, "blanket", 1f);
        Hang(b, Duty, "notice_board", new Vector3(22.4f, y + 1.1f, 0.02f), new Vector3(24f, y + 2.1f, 0.06f), 1.6f);
        Hang(b, Duty, "key_board", new Vector3(20.02f, y + 1.2f, 5f), new Vector3(20.06f, y + 2f, 6.2f), 1.2f);
        b.Device(new DeviceDef
        {
            Id = GridSwitch, Room = Duty, Position = new Vector3(27f, y + 1.4f, 0.03f), Kind = DeviceKind.BreakerBox, Links = Grid, RestoreSeconds = GridOutSeconds,
        });
        b.Device(new DeviceDef
        {
            Id = "duty.terminal", Room = Duty, Position = new Vector3(28.6f, y + 1.1f, 10.86f), Kind = DeviceKind.Terminal,
            Menu = [new TerminalEntry("CAGE CAMERA", TerminalAction.WatchCamera, CageCamera), new TerminalEntry("CHIEF'S CORRIDOR", TerminalAction.WatchCamera, "cam.chief")],
        });
        Stand(b, Duty, y, 28.1f, 10.2f, 29.1f, 10.7f, 0.76f, "wood_dark", 1f);

        // The lobby at the head of the stair down: a camera on the door, and a chair for whoever has the watch.
        b.Device(new DeviceDef
        {
            Id = "cam.lobby", Room = Lobby, Position = new Vector3(10.25f, y + 2.7f, 20.05f), Kind = DeviceKind.Camera,
            YawDegrees = -70f, SweepDegrees = 40f, RangeMetres = 7f, ConeDegrees = 26f, PeriodSeconds = 8f,
        });
        Stand(b, Lobby, y, 14.9f, 19.6f, 15.35f, 20.05f, 0.45f, "wood_dark", 0.6f);
    }

    private static void FurnishRoof(LevelBuilder b)
    {
        // The roof: the reading room's skylight glowing, chimney stacks, a water tank.
        b.Prop("roof.skylight", Roof, new Vector3(2f, RoofY, 3f), new Vector3(7f, RoofY + 0.5f, 8f), "window_glow", 2.5f);
        b.BareLamp("roof.skylight.glow", Roof, new Vector3(4.5f, RoofY + 0.9f, 5.5f), GreenLamp * 0.7f, 6f);
        b.Prop("roof.stack.1", Roof, new Vector3(12f, RoofY, 8f), new Vector3(13.2f, RoofY + 2.2f, 9.2f), "tenement", 2f);
        b.Prop("roof.stack.2", Roof, new Vector3(20f, RoofY, 13f), new Vector3(21.2f, RoofY + 2.2f, 14.2f), "tenement", 2f);
        b.Prop("roof.tank", Roof, new Vector3(23f, RoofY, 2f), new Vector3(26f, RoofY + 1.6f, 4.4f), "hull_plate", 1.6f);
        b.Prop("roof.motor", Roof, new Vector3(28.2f, RoofY, 9.2f), new Vector3(29.6f, RoofY + 1.4f, 10.8f), "engine", 1.4f);
    }
}
