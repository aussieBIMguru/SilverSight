using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The holiday: a cabin on a shelf over the beach, with a cupboard Quill has locked and a back gate he has the key of; and down on
// the sand a deck chair, a wireless on a crate, and a cool box.
public static partial class Retreat
{
    /// <summary>The cabin's rooms: where you live, where you sleep, and what is behind the locked door.</summary>
    public const string Living = "cabin.living", Sleeping = "cabin.sleeping", GunRoom = "cabin.gunroom";

    /// <summary>The wireless on the beach, the deck chair beside it, and what sitting there long enough gives you: the call.</summary>
    public const string Wireless = "beach.wireless", DeckChair = "beach.chair", TheCall = "retreat.the_call";

    /// <summary>What is in the gun room: your own pistol, the only vest there is, and Quill's two coconuts.</summary>
    public const string OwnPistol = "gunroom.wren", Vest = "gunroom.vest";

    /// <inheritdoc cref="OwnPistol"/>
    public static IReadOnlyList<string> Coconuts { get; } = ["gunroom.coconut.1", "gunroom.coconut.2"];

    /// <summary>The gun room's door, the back gate, and the front door, in plan.</summary>
    public static readonly Vector2 GunDoor = new(72.2f, 46.4f), BackGate = new(84.5f, 46f), FrontDoor = new(63.85f, 44f);

    /// <summary>The chair, in plan.</summary>
    public static readonly Vector2 Chair = new(14f, 43f);

    /// <summary>Seconds sat in the chair before the music breaks up and Hask is there. Long enough to look at the sea. A first guess.</summary>
    public const float HolidaySeconds = 14f;

    private const float CabinX0 = 64f, CabinZ0 = 38f, CabinX1 = 76f, CabinZ1 = 50f, Wall = 0.3f, CabinHigh = 2.8f;

    private static readonly RoomLook Boards = new("beach_boards", "floor_planks", "timber_wall");

    private static void BlockCabin(Yard yard) => yard.Solid("cabin", CabinX0 - Wall, CabinZ0 - Wall, CabinX1 + Wall, CabinZ1 + Wall, "timber_wall");

    private static void BuildCabin(Site s)
    {
        LevelBuilder b = s.Builder;
        static RoomDef Homely(RoomDef room) => room with { Ambient = new Vector3(0.42f, 0.37f, 0.3f), TextureMetres = 2f, LightCell = 1f };
        const float y = ShelfY, top = ShelfY + CabinHigh;
        b.Box(Living, CabinX0, CabinZ0, 72f, CabinZ1, y, top, Boards, Homely);
        b.Box(Sleeping, 72.4f, CabinZ0, CabinX1, 42f, y, top, Boards, Homely);
        b.Box(GunRoom, 72.4f, 42.4f, CabinX1, CabinZ1, y, top, Boards, Homely);
        b.Doorway(Living, Sleeping, new Vector2(72.2f, 40f), 1.1f, 2.1f, Frame);
        b.Doorway(Living, GunRoom, GunDoor, 1.1f, 2.1f, Frame, Wooden with { Locked = true });
        string outside = s.At(CabinX0 - Wall - 0.3f, FrontDoor.Y, "the cabin's front door");
        if (b.Doorway(outside, Living, FrontDoor, 1.4f, 2.1f, Frame, Wooden).Count == 0)
        {
            s.Trouble.Add("The cabin's front door has no ground to open onto.");
        }

        b.Pad(StartPad, Living, new Vector3(69f, y, 44f), 90f);
        b.Pad(HalcyonRig.StartPad, Living, new Vector3(69f, y, 44f), 90f);
        Furnish(s, y, top);
        Porch(s, y);
        BuildGate(s);
        BuildBeach(s);
    }

    private static void Furnish(Site s, float y, float top)
    {
        LevelBuilder b = s.Builder;
        // Where you live: a table with the breakfast things, a stove, books, a chair, somebody's picture of the sea.
        b.Prop("living.table", Living, new Vector3(66f, y, 39.4f), new Vector3(68f, y + 0.75f, 40.8f), "wood_polished");
        b.Scenery("living.plate", Living, new Vector3(66.4f, y + 0.75f, 39.8f), new Vector3(66.8f, y + 0.78f, 40.2f), "dinner_plate", 0.4f);
        b.Scenery("living.postcard", Living, new Vector3(67.3f, y + 0.75f, 39.9f), new Vector3(67.6f, y + 0.765f, 40.1f), "postcard_vienna", 0.3f);
        b.Prop("living.stool", Living, new Vector3(66.7f, y, 41.1f), new Vector3(67.2f, y + 0.45f, 41.6f), "wood_dark");
        b.Prop("living.stove", Living, new Vector3(70.4f, y, 38.05f), new Vector3(71.6f, y + 0.95f, 38.9f), "boiler_grey", 1.2f);
        b.Scenery("living.flue", Living, new Vector3(70.9f, y + 0.95f, 38.1f), new Vector3(71.1f, top, 38.3f), "pipes", 0.6f);
        b.Prop("living.shelf", Living, new Vector3(65f, y, 49.55f), new Vector3(67.6f, y + 1.7f, 49.98f), "bookshelf", 1.7f);
        b.Prop("living.chair", Living, new Vector3(69.4f, y, 48.4f), new Vector3(70.4f, y + 0.5f, 49.4f), "seat_tan");
        b.Prop("living.chair.back", Living, new Vector3(69.4f, y + 0.5f, 49.2f), new Vector3(70.4f, y + 1.1f, 49.4f), "seat_tan");
        b.Scenery("living.picture", Living, new Vector3(68.4f, y + 1.3f, 49.94f), new Vector3(69.6f, y + 2.1f, 49.98f), "painting_landscape", 1.2f);
        b.Scenery("living.rug", Living, new Vector3(67.6f, y + 0.005f, 42.6f), new Vector3(70.6f, y + 0.02f, 45.4f), "rug", 3f);
        b.Scenery("living.hat", Living, new Vector3(64.02f, y + 1.5f, 46.4f), new Vector3(64.1f, y + 2f, 46.9f), "hat_on_hook", 0.5f);
        foreach (float z in (float[])[40.6f, 47.6f])
        {
            // Windows, seen by what comes through them.
            b.Scenery($"living.window.{z}", Living, new Vector3(64.01f, y + 1f, z - 0.55f), new Vector3(64.05f, y + 2f, z + 0.55f), "window_sea_glow", 1.1f);
            b.Scenery($"cabin.window.{z}", s.Away(66f, 44f), new Vector3(CabinX0 - Wall - 0.05f, y + 1f, z - 0.55f), new Vector3(CabinX0 - Wall - 0.01f, y + 2f, z + 0.55f), "window_shutters", 1.1f);
            b.BareLamp($"living.day.{z}", Living, new Vector3(64.8f, y + 1.6f, z), DayShaft * 0.8f, 7f);
        }

        // Where you sleep: a bed that has been made, a suitcase that has not been unpacked.
        b.Prop("sleeping.bed", Sleeping, new Vector3(74.4f, y, 38.05f), new Vector3(75.95f, y + 0.5f, 40.4f), "blanket", 1.6f);
        b.Prop("sleeping.case", Sleeping, new Vector3(72.6f, y, 41.2f), new Vector3(73.6f, y + 0.35f, 41.9f), "luggage");
        b.BareLamp("sleeping.lamp", Sleeping, new Vector3(74f, y + 1.9f, 40.6f), WarmLamp * 0.7f, 5f);

        // What Quill has locked: a rack, a bench, a parcel.
        b.Prop("gunroom.bench", GunRoom, new Vector3(75.1f, y, 44f), new Vector3(75.95f, y + 0.85f, 48.6f), "wood_polished", 1.2f);
        b.Scenery("gunroom.board", GunRoom, new Vector3(75.93f, y + 1.1f, 44.4f), new Vector3(75.97f, y + 2.1f, 46.4f), "toolboard", 2f);
        b.Prop("gunroom.locker", GunRoom, new Vector3(72.6f, y, 49.4f), new Vector3(74.4f, y + 1.9f, 49.95f), "lockers", 1.8f);
        b.Scenery("gunroom.parcel", GunRoom, new Vector3(75.3f, y + 0.85f, 47.2f), new Vector3(75.8f, y + 0.92f, 48.2f), "paper", 0.6f);
        b.Weapon(OwnPistol, GunRoom, new Vector3(75.2f, y + 0.9f, 45f), "wren9");
        b.Item(Vest, GunRoom, new Vector3(73.6f, y, 48.7f), ItemKind.Armour);
        b.Weapon(Coconuts[0], GunRoom, new Vector3(75.3f, y + 0.94f, 47.45f), "coconut");
        b.Weapon(Coconuts[1], GunRoom, new Vector3(75.3f, y + 0.94f, 47.95f), "coconut");
        b.Lamp("gunroom.lamp", GunRoom, new Vector3(74.2f, top - 0.1f, 46f), WarmLamp, 7f);
    }

    /// <summary>The porch along the front: boards, posts, a roof with eaves, a hammock nobody has got out of today.</summary>
    private static void Porch(Site s, float y)
    {
        LevelBuilder b = s.Builder;
        string away = s.Away(66f, 44f);
        s.Show("porch.boards", 61f, 38f, 63.7f, 50f, 0.01f, 0.06f, "floor_planks", 1.4f);
        foreach (float z in (float[])[38.4f, 42f, 46f, 49.6f])
        {
            b.Scenery($"porch.post.{z}", away, new Vector3(61.1f, y, z - 0.08f), new Vector3(61.26f, y + 2.7f, z + 0.08f), "wood_polished");
        }

        foreach ((float x, float z) in ((float, float)[])[(61f, 36.6f), (61f, 51.4f), (77.6f, 36.6f), (77.6f, 51.4f), (77.6f, 44f), (66f, 51.6f), (73.6f, 51.6f), (66f, 36.4f), (73.6f, 36.4f)])
        {
            // No tree up through the eaves.
            s.Keep(x, z, 2.6f);
        }

        // A steep roof, wide enough at every step to cover the block the rooms are cut in, which goes up as far as the forest does.
        (float X0, float Z0, float X1, float Z1, float Low, float High)[] thatch =
        [
            (60.5f, 36.2f, 78.2f, 51.8f, 2.7f, 3.4f), (61.4f, 36.6f, 77.7f, 51.4f, 3.4f, 4.4f), (62.3f, 37f, 77.2f, 51f, 4.4f, 5.6f), (63.1f, 37.4f, 76.7f, 50.6f, 5.6f, WallHigh + 0.1f),
            (65f, 39f, 75f, 49f, WallHigh + 0.1f, WallHigh + 1f), (67f, 41f, 73f, 47f, WallHigh + 1f, WallHigh + 1.7f),
        ];
        for (int i = 0; i < thatch.Length; i++)
        {
            (float x0, float z0, float x1, float z1, float low, float high) = thatch[i];
            b.Scenery($"cabin.roof.{i + 1}", away, new Vector3(x0, y + low, z0), new Vector3(x1, y + high, z1), "thatch", 2f);
        }

        b.Scenery("porch.hammock", away, new Vector3(61.1f, y + 0.75f, 46.2f), new Vector3(61.9f, y + 0.95f, 49.4f), "rope_rail", 0.8f);
        s.Keep(62f, 44f, 5f);
        s.Keep(70f, 52f, 3f);
        s.Keep(70f, 36f, 3f);

        // A washing line, a barrel of rainwater, a boat nobody has mended.
        s.Must("yard.butt", 76.6f, 36.4f, 77.4f, 37.2f, 1.1f, "wood_dark");
        s.Must("yard.boat", 66f, 54f, 70f, 55.4f, 0.6f, "boat_hull", 2f, 14f);
        s.Keep(68f, 54.7f, 3f);
        // The line is a line, and has a post at each end: it had a railing's picture on it, which is mostly holes, and no posts (Gavin, 29 Dec 2026).
        s.Must("yard.post.west", 73.92f, 55.94f, 74.08f, 56.1f, 2.05f, "wood_dark");
        s.Must("yard.post.east", 79.92f, 55.94f, 80.08f, 56.1f, 2.05f, "wood_dark");
        s.Keep(77f, 56f, 3.6f);
        s.Show("yard.line", 74f, 56f, 80f, 56.04f, 1.88f, 1.93f, "jacket_white");
        s.Show("yard.towel", 75f, 56f, 76.2f, 56.04f, 1f, 1.9f, "awning_red", 1.2f);
        s.Show("yard.shirt", 77.4f, 56f, 78.3f, 56.04f, 1.1f, 1.9f, "cloth_sky");
    }

    /// <summary>The way out at the back, which Quill has the key of until there is a reason.</summary>
    private static void BuildGate(Site s)
    {
        LevelBuilder b = s.Builder;
        string near = s.At(83.8f, BackGate.Y, "the back gate"), far = s.At(85.2f, BackGate.Y, "the back gate");
        if (b.Doorway(near, far, BackGate, 1.8f, 2.4f, new RoomLook("palisade", "mud_track", "palisade"), new DoorDef(DoorKind.Swing, "gate_timber", OpenSeconds: 0.8f) { Locked = true }).Count == 0)
        {
            s.Trouble.Add("The back gate has no ground either side of it.");
        }

        s.Keep(BackGate.X, BackGate.Y, 4f);
        s.Show("gate.sign", 83.9f, 44f, 83.96f, 44.8f, 1.2f, 1.7f, "notice_private", 0.8f);
    }

    /// <summary>Where the wireless is heard from: on its crate, beside the chair.</summary>
    public static Vector3 WirelessAt => new(Chair.X - 0.05f, SandY + 0.8f, Chair.Y + 1.85f);

    /// <summary>The chair, the wireless and what else you need.</summary>
    private static void BuildBeach(Site s)
    {
        LevelBuilder b = s.Builder;
        (float x, float z) = (Chair.X, Chair.Y);
        string room = s.At(x, z, DeckChair);
        s.Keep(x, z, 6f);
        s.Keep(22f, 24f, 7f);

        // A deck chair: two rails and a length of striped cloth, facing the sea. Looked at, and sat in.
        s.Show("chair.seat", x - 0.6f, z - 0.35f, x + 0.35f, z + 0.35f, 0.3f, 0.38f, "awning_green", 0.7f);
        s.Show("chair.back", x + 0.3f, z - 0.35f, x + 0.42f, z + 0.35f, 0.35f, 1.1f, "awning_green", 0.7f);
        s.Show("chair.rail.north", x - 0.65f, z - 0.42f, x + 0.5f, z - 0.35f, 0f, 0.45f, "wood_polished", 1f);
        s.Show("chair.rail.south", x - 0.65f, z + 0.35f, x + 0.5f, z + 0.42f, 0f, 0.45f, "wood_polished", 1f);
        b.Seat(new SeatDef(DeckChair, room, s.On(x, z), 90f) { Gives = TheCall, GivesSeconds = HolidaySeconds, GivesAfter = "wireless", GivesMessage = "THE MUSIC BREAKS UP" });

        // The wireless, on a crate within reach.
        s.Must("wireless.crate", x - 0.4f, z + 1.5f, x + 0.3f, z + 2.2f, 0.6f, "crate_wood", 0.7f);
        s.Show("wireless.set", x - 0.3f, z + 1.65f, x + 0.2f, z + 2.05f, 0.6f, 0.92f, "wireless", 0.5f);
        s.Show("wireless.aerial", x + 0.14f, z + 1.98f, x + 0.16f, z + 2f, 0.92f, 1.6f, "gun_silver", 0.2f);
        b.Device(new DeviceDef
        {
            Id = Wireless, Room = room, Position = s.On(x - 0.05f, z + 1.6f, 0.8f), Kind = DeviceKind.Recorder, UseSeconds = 0.6f, Needed = true, Armoured = true, Bare = true,
            Says = new DeviceWords("SWITCH ON THE WIRELESS", "THE WIRELESS IS ON", "A DANCE BAND, A LONG WAY OFF"),
        });

        // A parasol, a towel, a cool box, a book left face down.
        s.Must("beach.pole", x + 1.2f, z - 1.6f, x + 1.28f, z - 1.52f, 2.4f, "wood_polished");
        s.Show("beach.parasol.low", x - 0.2f, z - 3f, x + 2.7f, z - 0.1f, 2.15f, 2.3f, "awning_red", 1.2f);
        s.Show("beach.parasol.top", x + 0.5f, z - 2.3f, x + 2f, z - 0.8f, 2.3f, 2.55f, "awning_red", 1.2f);
        s.Show("beach.towel", x - 1f, z - 4.8f, x + 1f, z - 3.8f, 0.005f, 0.03f, "awning_red", 1f);
        s.Must("beach.coolbox", x + 0.6f, z + 1.5f, x + 1.3f, z + 2f, 0.45f, "cloth_sky", 1f);
        s.Show("beach.book", x - 0.2f, z - 4.4f, x + 0.1f, z - 4.15f, 0.03f, 0.08f, "books", 0.4f);
    }
}
