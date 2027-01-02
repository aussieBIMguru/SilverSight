using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Past the muster hall to the mainframe, and out to the front.
public static partial class Command
{
    /// <summary>The mainframe's console, and the drone tank that goes round the racks before it.</summary>
    public const string Console = "core.console", Tank = "racks.tank";

    /// <summary>The roller door the squads leave by.</summary>
    public const string RollerDoor = "muster.roller";

    private const float TankPivotY = 0.85f;

    /// <summary>The gallery, which looks down through glass into the hall where the squads form up.</summary>
    private static void BuildGallery(LevelBuilder b, List<string> trouble)
    {
        b.Box(Gallery, 56.3f, -84f, 60.3f, -42f, 0f, 3.4f, Graphite, Inside(0.16f));
        b.Box(Muster, 60.6f, -82f, 78f, -46f, MusterY, 6f, HallLook, Inside(0.34f, 3f, 0.3f));
        Cut(b, trouble, Offices, Gallery, 56.15f, -79f, 1.8f, 2.3f, Slides);
        int pane = 0;
        foreach (float z in (float[])[-80.6f, -71.4f, -62.2f, -53f])
        {
            // Each window is a sliver of a room, so that a pane has somewhere to stand.
            string sliver = b.Box($"window.{++pane}", 60.3f, z, 60.6f, z + 6f, 0.85f, 2.75f, Frame, Inside(0.2f));
            b.Link(Gallery, sliver);
            b.Hatch(sliver, Muster, 2.75f);
            for (int i = 0; i < 3; i++)
            {
                b.Glass($"window.{pane}.pane.{i + 1}", sliver, new Vector3(60.43f, 0.85f, z + i * 2f + 0.03f), new Vector3(60.47f, 2.75f, z + i * 2f + 1.97f));
            }
        }

        RoomFitter gallery = new(b, Gallery);
        gallery.Lamp(ScreenLamp * 0.8f, 7f, (58.3f, -80f), (58.3f, -70f), (58.3f, -60f), (58.3f, -50f)).Solid(56.4f, -74.6f, 57.4f, -72.6f, 1.15f, "command_desk", 1.1f).Solid(56.4f, -62.4f, 57.4f, -60.4f, 1.15f, "crate_stencil", 1.1f).Solid(56.4f, -51f, 57.4f, -49f, 1.15f, "command_desk", 1.1f)
            .Hang(West, -67f, 3f, 1f, 2.5f, "rehearsal_plan", 2.2f).Hang(West, -56f, 1.2f, 1.2f, 2.4f, "sign_command_rules").Solid(56.35f, -45f, 56.8f, -43.6f, 1f, "fire_point", 1f);

        // Racks of helmets along the far wall, and a door for lorries.
        new RoomFitter(b, Muster).Lamp(HallLamp, 13f, (65f, -76f), (73f, -76f), (65f, -64f), (73f, -64f), (65f, -52f), (73f, -52f)).Solid(76.8f, -80f, 77.9f, -62f, 2.2f, "helmet_rack", 2.2f).Solid(62.4f, -50f, 64.4f, -47.4f, 1.2f, "crate_stencil", 1.2f)
            .Hang(North, 69f, 3f, 1.6f, 4.6f, "symbol_meridian", 3f).Hang(South, 71f, 5.4f, 0f, 4.2f, "silo_void", 2f, 0.04f);
        b.Staged(RollerDoor, Muster, new Vector3(68.2f, MusterY, -46.16f), new Vector3(73.8f, MusterY + 4.3f, -46.05f), "works_car", 2.2f);
    }

    private static void BuildCore(LevelBuilder b, List<string> trouble)
    {
        b.Box(Racks, 46f, -41.7f, 74f, -20f, 0f, 5.4f, Graphite, Inside(0.18f, 2.4f, 0.7f));
        b.Box(Core, 52f, -19.7f, 68f, -7f, 0f, 4.6f, Graphite, Inside(0.2f, 2.4f, 0.8f));
        b.Box(Ready, 68.3f, -19.7f, 74f, -8f, 0f, 3.2f, Plain, Inside(0.24f));
        Cut(b, trouble, Gallery, Racks, RacksDoor.X, RacksDoor.Y, 1.8f, 2.3f, Slides with { Locked = true });
        Cut(b, trouble, Racks, Core, 60f, -19.85f, 2f, 2.4f, Slides);
        Cut(b, trouble, Racks, Ready, 71.4f, -19.85f, door: Slides);
        Cut(b, trouble, Core, Ready, 68.15f, -12f, door: Slides);

        // Racks in the middle for the tank to go round, and more of them along the walls to be behind when it comes.
        RoomFitter racks = new(b, Racks);
        racks.Lamp(ScreenLamp, 10f, (50f, -37f), (60f, -37f), (70f, -37f), (50f, -25f), (60f, -25f), (70f, -25f))
            .Solid(54f, -34.6f, 58f, -33.2f, 2.2f, "server_rack", 2.2f).Solid(62f, -34.6f, 66f, -33.2f, 2.2f, "server_rack", 2.2f).Solid(54f, -28.6f, 58f, -27.2f, 2.2f, "server_rack", 2.2f).Solid(62f, -28.6f, 66f, -27.2f, 2.2f, "server_rack", 2.2f)
            .Solid(46.1f, -40f, 47.1f, -22f, 2.2f, "server_rack", 2.2f).Solid(53.4f, -41.6f, 56f, -40.6f, 1.15f, "command_desk", 1.1f).Solid(61f, -41.6f, 63.6f, -40.6f, 1.15f, "command_desk", 1.1f).Solid(54.4f, -21.1f, 57f, -20.1f, 1.15f, "command_desk", 1.1f).Solid(63f, -21.1f, 65.6f, -20.1f, 1.15f, "command_desk", 1.1f)
            .Solid(73f, -40f, 73.9f, -22.6f, 2.2f, "server_rack", 2.2f)

            // What the racks themselves give off: each row stands in its own blue, with a hot one at the end.
            .Glow(56f, 1.6f, -31f, ScreenLamp * 0.8f, 6f).Glow(64f, 1.6f, -31f, ScreenLamp * 0.8f, 6f).Glow(48.4f, 1.6f, -34f, ScreenLamp * 0.7f, 5f).Glow(72f, 1.6f, -27f, WarmLamp * 0.8f, 5f);

        // The mainframe: a pillar of it in the middle, and the console against its south side, with desks to fight from.
        RoomFitter core = new(b, Core);
        core.Lamp(ScreenLamp * 1.2f, 9f, (55f, -16f), (65f, -16f), (55f, -10f), (65f, -10f)).Solid(58.4f, -15.4f, 61.6f, -13f, 3.4f, "mainframe", 1.7f).Solid(53.4f, -18f, 56f, -17f, 1.15f, "command_desk", 1.1f).Solid(64f, -18f, 66.6f, -17f, 1.15f, "command_desk", 1.1f)
            .Solid(55f, -11.2f, 57.4f, -10.1f, 1.15f, "command_desk", 1.1f).Solid(62.6f, -11.2f, 65f, -10.1f, 1.15f, "command_desk", 1.1f).Hang(South, 60f, 8f, 0.9f, 3.2f, "monitors", 1.2f, 0.15f).Hang(South, 54f, 1.2f, 1.1f, 2.3f, "sign_command_rules").Glow(60f, 3.7f, -12.2f, ScreenLamp, 7f);
        b.Device(new DeviceDef
        {
            Id = Console, Room = Core, Position = new Vector3(60f, 1.25f, -12.97f), Kind = DeviceKind.Recorder, UseSeconds = 2f, Armoured = true, Needed = true, Says = new DeviceWords("COPY THE MAINFRAME", "COPYING", "STAY WITH IT"),
        });

        new RoomFitter(b, Ready).Lamp(WhiteLamp, 7f, (71f, -16f), (71f, -10.6f)).Solid(72.8f, -18f, 73.9f, -12f, 2f, "gun_rack", 2f).Solid(68.5f, -9f, 70f, -8.1f, 1f, "command_desk", 1f);
    }

    /// <summary>The drone tank (kept for this since R67): round the racks for ever. It has no plate, since nobody here is given anything that would go through one: about twenty rounds of a rifle stop it, and it is slow to turn.</summary>
    private static DroneGunDef TheTank => new(Tank, Racks, new Vector3(69.4f, TankPivotY, -24f))
    {
        RestYawDegrees = 90f, ArcDegrees = 55f, RangeMetres = 16f, Damage = 1.6f, SpinSeconds = 0.9f, Health = 380f, RadiusMetres = 0.5f,
        Round = [new(69.4f, TankPivotY, -37.4f), new(51f, TankPivotY, -37.4f), new(51f, TankPivotY, -24f), new(69.4f, TankPivotY, -24f)],
    };

    private static void BuildWayOut(LevelBuilder b, List<string> trouble)
    {
        b.Box(WayOut, 30.3f, -17.7f, 51.7f, -13.7f, 0f, 3.2f, Graphite, Inside(0.2f));
        b.Box(Security, 31f, -23.4f, 42f, -18f, 0f, 3.2f, Plain, Inside(0.24f));
        b.Box(Lobby, 16f, -13.4f, 42f, 2f, 0f, 5f, Graphite, Inside(0.38f));
        Cut(b, trouble, Core, WayOut, OutDoor.X, OutDoor.Y, 1.6f, 2.3f, Held);
        Cut(b, trouble, WayOut, Security, 36f, -17.85f, door: Slides);
        Cut(b, trouble, WayOut, Lobby, 32.6f, -13.55f, 1.6f, 2.3f, Slides);
        Cut(b, trouble, WayOut, Lobby, 40.4f, -13.55f, 1.6f, 2.3f, Slides);

        new RoomFitter(b, WayOut).Lamp(WhiteLamp, 7f, (48f, -15.7f), (41f, -15.7f), (34f, -15.7f)).Solid(45.4f, -14.8f, 47.4f, -13.8f, 1.15f, "command_desk", 1.1f).Solid(42.4f, -17.6f, 44.4f, -16.6f, 1.15f, "crate_stencil", 1.1f).Solid(30.4f, -16.8f, 31.3f, -14.8f, 1.9f, "plant_yellow", 1.9f).Hang(North, 46f, 0.6f, 2.2f, 2.6f, "sign_exit");
        new RoomFitter(b, Security).Lamp(ScreenLamp, 7f, (34f, -20.6f), (39f, -20.6f)).Hang(North, 36.5f, 7f, 0.9f, 2.5f, "monitors", 0.8f, 0.2f).Solid(37.6f, -22f, 41f, -21f, 1f, "command_desk", 1f);
        Locker(b, Security, 31.1f, -19.4f, 32.3f, -18.1f);

        // The one room visitors see: a desk, columns, somewhere to wait, and the day through the doors.
        RoomFitter lobby = new(b, Lobby);
        lobby.Lamp(WhiteLamp, 11f, (21f, -9.6f), (29f, -9.6f), (37f, -9.6f), (21f, -2f), (29f, -2f), (37f, -2f)).Column(22.4f, -7.4f, 5f, "command_wall", 0.5f).Column(34f, -7.4f, 5f, "command_wall", 0.5f).Column(22.4f, -2f, 5f, "command_wall", 0.5f).Column(34f, -2f, 5f, "command_wall", 0.5f)
            .Solid(25.6f, -9f, 31f, -7.8f, 1.15f, "command_desk", 1.1f).Sofa(17f, -5.4f, 20f, -4.4f, backNorth: true, "cloth_slate").Sofa(36.8f, -5.4f, 39.8f, -4.4f, backNorth: true, "cloth_slate").Hang(West, -6f, 2.4f, 1f, 3.4f, "symbol_meridian", 2.4f).Plant(17f, 1f).Plant(41f, 1f);

        // The ground between the outpost and the works, whose wall is across the way.
        b.Box(Front, 6f, 2.3f, 52f, 24f, 0f, 9f, OutLook, room => room with { OpenSky = true, Ambient = Day, Fog = new FogDef(Horizon, 120f, 700f), TextureMetres = 4f, LightCell = 3f });
        Cut(b, trouble, Lobby, Front, 28f, 2.15f, 2.6f, 2.6f, FrontDoor);
        new RoomFitter(b, Front).Solid(14f, 9f, 15.2f, 12f, 1.1f, "crate_stencil", 1.1f).Solid(40f, 7f, 43f, 8.2f, 1.1f, "sandbags", 1.1f).Show(25f, 2.3f, 31f, 4.2f, 2.9f, 3.1f, "command_wall", 2f);
    }
}
