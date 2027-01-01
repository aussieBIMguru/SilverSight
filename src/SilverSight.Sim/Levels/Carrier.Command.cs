using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Where the ship is run from: operations in the dark, the flag office behind it, the computers and the duct into them; and the way up
// through the trunk into the island, where Eagle is.
public static partial class Carrier
{
    /// <summary>Where Quill is plugged in, and the camera over the passage.</summary>
    public const string Port = "computer.port", PassageCamera = "passage.camera";

    /// <summary>The door to the trunk, which opens once Quill is through, and the island's door to the deck, which opens once Eagle has been met.</summary>
    public static readonly Vector2 TrunkDoor = new(0f, -119.85f), DeckDoor = new(12.15f, -113f);

    /// <summary>The height of the island's ceiling inside.</summary>
    private const float IslandTop = 2.6f;

    private static void BuildCommand(LevelBuilder b, List<string> trouble)
    {
        b.Box(Passage, -1.5f, -156.7f, 1.5f, -120f, LowY, PassageTop, PassageLook, Below(0.13f));
        Cut(b, trouble, Cross, Passage, 0f, -156.85f, door: SteelDoor);
        RoomFitter passage = new(b, Passage);
        for (int i = 0; i < 5; i++)
        {
            float z = -153f + i * 7f;
            passage.Solid(-1.5f, z - 0.25f, -1.08f, z + 0.25f, 2.6f, "haze_grey", 1f).Solid(1.08f, z - 0.25f, 1.5f, z + 0.25f, 2.6f, "haze_grey", 1f).Show(-1.5f, z - 0.25f, 1.5f, z + 0.25f, 2.25f, 2.6f, "haze_grey", 1f);
            passage.Lamp(i == 2 ? WhiteLamp * 0.7f : RedLamp, 5.5f, (0f, z + 3.5f));
        }

        passage.Show(1.2f, -156.7f, 1.5f, -120f, 2.2f, 2.46f, "pipes", 0.9f).Hang(West, -142f, 0.9f, 1.1f, 1.8f, "deck_plan", 1f).Hang(South, 1f, 0.7f, 1.3f, 1.8f, "sign_stair_up", 0.7f).Beacon(0f, 2.4f, -133f);

        // Over the middle of it, watching the way from the bow.
        b.Device(new DeviceDef
        {
            Id = PassageCamera, Room = Passage, Position = new Vector3(1.3f, LowY + 2.35f, -131.4f), Kind = DeviceKind.Camera, YawDegrees = 12f, SweepDegrees = 46f, RangeMetres = 13f, ConeDegrees = 26f, PeriodSeconds = 9f,
        });

        // The duct: a metre and a bit high, for a person on their knees and a great many cables.
        RoomLook tin = new("vent_grille", "metal_panel", "metal_panel");
        b.Box(Duct, -13f, -156.7f, -12f, -150.3f, LowY, LowY + 1.3f, tin, Below(0.11f, 0.5f, 1.3f));
        Cut(b, trouble, Cross, Duct, -12.5f, -156.85f, 0.9f, 1.2f);
        b.Box(Computers, -18f, -150f, -1.8f, -132f, LowY, LowTop, new RoomLook("metal_panel", "floor_tiles", "ceiling_panels"), Below(0.15f, 0.7f));
        Cut(b, trouble, Duct, Computers, -12.5f, -150.15f, 0.9f, 1.2f);
        Cut(b, trouble, Passage, Computers, -1.65f, -136f, door: SteelDoor);
        b.Scenery("duct.cables", Duct, new Vector3(-13f, LowY, -156.7f), new Vector3(-12.72f, LowY + 0.3f, -150.3f), "pipes", 0.5f);
        b.BareLamp("duct.glow", Duct, new Vector3(-12.5f, LowY + 1f, -152f), BlueGlow * 0.5f, 3f);

        // Racks in rows from wall to wall but for a way round each end. What is between two of them is seen only from the end.
        RoomFitter computers = new(b, Computers);
        foreach (float x in (float[])[-15f, -11.4f, -7.8f, -4.4f])
        {
            bool split = x is -11.4f or -4.4f;
            computers.Solid(x - 0.5f, split ? -147.6f : -148.4f, x + 0.5f, split ? -142.4f : -140f, 2.1f, "server_rack", 2.1f);
            computers.Solid(x - 0.5f, split ? -140.4f : -138f, x + 0.5f, split ? -134f : -134.6f, 2.1f, "server_rack", 2.1f);
        }

        computers.Solid(-18f, -146.6f, -17.2f, -144.4f, 1.9f, "tape_drive", 1.9f).Solid(-18f, -139f, -17.2f, -135.6f, 1.9f, "tape_drive", 1.9f).Solid(-18f, -143.2f, -17.35f, -140.8f, 0.95f, "console", 1.2f).Show(-17.98f, -142.7f, -17.8f, -141.3f, 1.05f, 1.75f, "terminal_night_glow", 0.9f)
            .Lamp(BlueGlow * 0.8f, 7f, (-13.2f, -144f), (-6.2f, -139f)).Glow(-17f, 1.4f, -142f, ScopeGlow * 0.8f, 3.4f).Lamp(WhiteLamp * 0.45f, 5f, (-3f, -136f));
        b.Device(new DeviceDef
        {
            Id = Port, Room = Computers, Position = new Vector3(-17.3f, LowY + 1f, -142f), Kind = DeviceKind.Recorder, UseSeconds = 1.6f, Needed = true, Armoured = true,
            Says = new DeviceWords("PLUG QUILL IN", "QUILL IS IN", string.Empty),
        });

        // Where the patrol comes from: kit on hooks, and lockers somebody could be in.
        b.Box(ReadyRoom, -12f, -131.7f, -1.8f, -124f, LowY, LowTop, RoomsLook, Below(0.2f));
        Cut(b, trouble, Passage, ReadyRoom, -1.65f, -127f, door: SteelDoor);
        Locker(b, ReadyRoom, -12f, -130.6f, -11.2f, -126f);
        Locker(b, Computers, -18f, -134.6f, -17.2f, -132.6f);
        new RoomFitter(b, ReadyRoom).Solid(-8.6f, -129f, -5.4f, -127.6f, 0.78f, "maple_pale", 1.2f).Solid(-8.2f, -126.8f, -5.8f, -126.4f, 0.45f, "cloth_slate", 0.8f).Hang(North, -6f, 1.4f, 1.2f, 2f, "duty_board", 1.4f).Lamp(WhiteLamp * 0.7f, 7f, (-6f, -127.8f));

        BuildOperations(b, trouble);
        BuildIsland(b, trouble);
        DressCommand(b);
    }

    private static void BuildOperations(LevelBuilder b, List<string> trouble)
    {
        b.Box(Operations, 1.8f, -153f, 17f, -137f, LowY, LowTop, DimLook, Below(0.11f, 0.5f));
        b.Box(FlagOffice, 1.8f, -136.7f, 12f, -127f, LowY, LowTop, new RoomLook("wall_panelled", "carpet_sea", "carrier_overhead"), Below(0.15f));
        Cut(b, trouble, Passage, Operations, 1.65f, -149f, door: SteelDoor);
        Cut(b, trouble, Operations, FlagOffice, 9.4f, -136.85f, door: WoodDoor);
        Cut(b, trouble, Passage, FlagOffice, 1.65f, -129.4f, door: WoodDoor);

        // Scopes along the far wall, a plotting table in the middle, and the big board everybody looks at.
        RoomFitter operations = new(b, Operations);
        for (int i = 0; i < 4; i++)
        {
            float z = -150.4f + i * 3.4f;
            operations.Solid(16f, z - 1.2f, 17f, z + 1.2f, 1.1f, "console", 1.4f).Show(16.5f, z - 0.9f, 17f, z + 0.9f, 1.1f, 2f, "radar_glow", 0.9f).Glow(15.6f, 1.5f, z, ScopeGlow, 3.4f);
        }

        operations.Solid(6.6f, -147.4f, 10.8f, -143.4f, 0.95f, "haze_grey", 1.4f).Show(6.8f, -147.2f, 10.6f, -143.6f, 0.95f, 0.98f, "radar_glow", 3.8f).Glow(8.7f, 1.6f, -145.4f, ScopeGlow * 0.8f, 4.6f)
            .Solid(4.4f, -140.6f, 6.6f, -139.8f, 1.3f, "filing_cabinet", 1.2f).Solid(11.6f, -139.4f, 13.2f, -138.4f, 1.3f, "filing_cabinet", 1.2f).Hang(North, 9f, 6f, 0.7f, 2.9f, "ship_chart", 3f).Hang(South, 5f, 1.4f, 1.2f, 2f, "duty_board", 1.4f).Beacon(2.6f, 2.8f, -152.4f);

        // By the officer's cabinets, and not by the scopes: from the nearest of those it was under three metres.
        b.Button("alarm.operations", Operations, new Vector3(3f, LowY + 1.3f, -137.03f), ButtonAction.Alarm, "button_hurt");

        new RoomFitter(b, FlagOffice).Solid(7.4f, -132.8f, 9.6f, -131.4f, 0.8f, "wood_polished", 1.2f).Chair(8.5f, -133.5f, North, "cloth_blue").Solid(11.3f, -136.4f, 12f, -133.8f, 2f, "bookshelf", 1.8f).Solid(1.8f, -136.7f, 3f, -135.9f, 1.3f, "filing_cabinet", 1.2f).Sofa(3f, -128.1f, 6f, -127.1f, false, "cloth_blue")
            .Rug(5.6f, -134.6f, 11f, -129.6f, "carpet_red").Hang(South, 9f, 1.5f, 1.1f, 2f, "painting_landscape", 1.5f).Hang(West, -133.6f, 1.2f, 1.1f, 1.9f, "ship_chart", 1.2f).Glow(7.8f, 1.2f, -132.5f, WarmLamp, 4.4f).Show(7.7f, -132.6f, 7.9f, -132.4f, 0.8f, 1.14f, "lamp_glow", 0.3f);
    }

    /// <summary>The trunk under the deck, the stair up out of it, and the room in the island's foot that the stair comes up into.</summary>
    private static void BuildIsland(LevelBuilder b, List<string> trouble)
    {
        b.Box(Trunk, -1.5f, -119.7f, 14f, -117.7f, LowY, PassageTop, PassageLook, Below(0.12f));
        IReadOnlyList<string> up = b.Steps("trunk.stair", new Vector2(14f, -119.7f), Vector2.UnitX, Vector2.UnitY, 2f, 19, 0.3f, LowY, 0.2f, IslandTop, GratingLook, Below(0.14f));
        b.Box(IslandHead, 19.7f, -119.7f, 23.7f, -117.7f, 0f, IslandTop, PassageLook, Below(0.16f));
        b.Box(Island, 12.3f, -117.7f, 23.7f, -111.2f, 0f, IslandTop, PassageLook, Below(0.2f));

        // Where the deck is talked to from, and where the codes were: Eagle comes out of it as the player comes in, and isn't simply there.
        b.Box(Signals, 12.3f, -110.9f, 23.7f, -108.3f, 0f, IslandTop, DimLook, Below(0.14f, 0.4f));
        Cut(b, trouble, Island, Signals, 17.8f, -111.05f, door: SteelDoor);
        b.Link(Trunk, up[0]);
        b.Link(up[^1], IslandHead);
        b.Link(IslandHead, Island);
        foreach (string step in up)
        {
            b.Link(step, Island, fence: true);
        }

        Cut(b, trouble, Passage, Trunk, TrunkDoor.X, TrunkDoor.Y, door: HeldDoor);
        new RoomFitter(b, Trunk).Lamp(RedLamp, 6f, (3f, -118.7f), (11f, -118.7f)).Show(-1.5f, -119.7f, 14f, -119.45f, 2.1f, 2.4f, "pipes", 0.9f);
        new RoomFitter(b, Island).Solid(22.7f, -114.8f, 23.7f, -111.6f, 0.95f, "console", 1.4f).Hang(East, -113.2f, 3f, 1.1f, 1.9f, "monitors_dark", 1.2f, 0.12f).Solid(14.2f, -111.9f, 16.2f, -111.2f, 1.1f, "crate_stencil", 1.1f)
            .Hang(South, 20.6f, 1.1f, 1.1f, 1.8f, "deck_plan", 1.1f).Hang(West, -115.6f, 0.9f, 1.1f, 1.8f, "fire_point", 1f).Lamp(RedLamp, 7f, (16f, -114f)).Lamp(WhiteLamp * 0.6f, 6f, (21f, -113.4f));
        new RoomFitter(b, Signals).Solid(19.6f, -109f, 23.6f, -108.3f, 1f, "console", 1.2f).Hang(South, 21.6f, 3.6f, 1.15f, 2.05f, "monitors", 1.2f, 0.12f).Glow(21.4f, 1.5f, -109.5f, ScopeGlow, 4f).Solid(12.3f, -109.1f, 15.2f, -108.3f, 2f, "relay_front", 2f)
            .Show(20.2f, -108.9f, 20.6f, -108.5f, 1f, 1.3f, "wireless", 0.5f).Hang(North, 21f, 1.2f, 1.1f, 1.9f, "ship_chart", 1.2f).Chair(21.6f, -109.6f, North, "cloth_slate").Lamp(WhiteLamp * 0.5f, 4.5f, (17.8f, -109.6f));
    }
}
