using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The air vents, the rooms they look into, and the training hall they end over.
public static partial class Command
{
    /// <summary>The panel the alarms are cut at, which is the first thing there is to hack.</summary>
    public const string AlarmPanel = "panel.alarms";

    /// <summary>How long a panel is worked for, in seconds. A first guess.</summary>
    public const float PanelSeconds = 4f;

    private const float HallSouth = -20.25f, VentNorth = -20f, VentSouth = -18.9f;

    private static void BuildVents(LevelBuilder b, List<string> trouble)
    {
        RoomDef Duct(RoomDef room) => Inside(0.07f, 1.3f, 0.5f)(room) with { Echo = 0.5f };
        b.Box(VentOne, -0.6f, VentNorth, 0.6f, 0f, VentY, VentTop, Tin, Duct);
        b.Box(VentTwo, 0.6f, VentNorth, 15f, VentSouth, VentY, VentTop, Tin, Duct);
        b.Link(VentOne, VentTwo);
        foreach ((string id, string vent, float x0, float z0, float x1, float z1) in ((string, string, float, float, float, float)[])
            [("pipes.1", VentOne, -0.6f, -19f, -0.45f, -0.2f), ("pipes.2", VentTwo, 1f, -20f, 13.2f, -19.88f)])
        {
            b.Scenery(id, vent, new Vector3(x0, VentTop - 0.26f, z0), new Vector3(x1, VentTop - 0.06f, z1), "pipes", 0.5f);
        }

        // A red lamp over the panel, and a little light from nowhere at the start: enough to see that it goes on.
        b.BareLamp("vent.glow.start", VentOne, new Vector3(0f, VentY + 1f, -2f), ScreenLamp * 0.4f, 3.5f);
        b.BareLamp("vent.glow.panel", VentOne, new Vector3(0f, VentY + 1f, -18.6f), RedLamp * 0.6f, 3.5f);
        b.BareLamp("vent.glow.end", VentTwo, new Vector3(12.4f, VentY + 1f, -19.4f), ScreenLamp * 0.4f, 3.5f);

        // Where men eat, where the guns are kept, and where the night shift sleeps.
        b.Box(Canteen, -13f, -11f, -0.9f, -1f, 0f, OverlookedHigh, Plain, Inside(0.3f));
        b.Box(Armoury, 0.9f, -11.7f, 12f, -2f, 0f, OverlookedHigh, Graphite, Inside(0.26f));
        b.Box(Bunks, 1.5f, -18.8f, 14.7f, -12f, 0f, OverlookedHigh, Plain, Inside(0.12f));
        b.Box(Training, -6f, -44f, 26f, HallSouth, 0f, HallHigh, HallLook, Inside(0.3f, 3f, 0.1f));
        Grille(b, VentOne, Canteen, -0.9f, -7.4f, -0.6f, -5.8f);
        Grille(b, VentOne, Armoury, 0.6f, -10.4f, 0.9f, -8.8f);
        Grille(b, VentTwo, Bunks, 6.4f, VentSouth, 8f, -18.8f);
        Grille(b, VentTwo, Training, 3f, HallSouth, 4.6f, VentNorth);
        Grille(b, VentTwo, Training, 9f, HallSouth, 10.6f, VentNorth);
        Cut(b, trouble, VentTwo, Training, GrilleDoor.X, GrilleDoor.Y, 0.95f, 1.2f, LooseGrille);

        b.Device(Panel(AlarmPanel, VentOne, new Vector3(0f, VentY + 0.72f, VentNorth + 0.03f), "CUT THE ALARMS", "ALARMS CUT"));
        b.Device(Panel(AskVent, VentTwo, new Vector3(11.8f, VentY + 0.72f, VentSouth - 0.03f), "STOP THE BELT", "THE BELT HAS STOPPED"));
        b.Box(Passage, -10.3f, -40f, -6.3f, -11.3f, 0f, 3.2f, Graphite, Inside());
        Cut(b, trouble, Canteen, Passage, -8.3f, -11.15f, door: Swings);
        Cut(b, trouble, Training, Passage, -6.15f, -24f, door: Slides);
        Cut(b, trouble, Training, Passage, -6.15f, -37f, door: Slides);
        Cut(b, trouble, Armoury, Bunks, 4f, -11.85f, door: Swings);
        Cut(b, trouble, Bunks, Training, 2.6f, -19.5f, door: Swings);

        RoomFitter canteen = new(b, Canteen);
        canteen.Lamp(WarmLamp, 7f, (-10f, -8f), (-4f, -8f), (-10f, -3.4f), (-4f, -3.4f));
        foreach (float z in (float[])[-8.2f, -4f])
        {
            canteen.Solid(-10.4f, z - 0.4f, -4.4f, z + 0.4f, 0.76f, "maple_pale", 1.4f).Solid(-10.2f, z - 1.05f, -4.6f, z - 0.7f, 0.45f, "floor_planks", 1f).Solid(-10.2f, z + 0.7f, -4.6f, z + 1.05f, 0.45f, "floor_planks", 1f)
                .Show(-8f, z - 0.15f, -7.6f, z + 0.15f, 0.76f, 0.79f, "dinner_plate", 0.4f).Show(-6f, z - 0.15f, -5.6f, z + 0.15f, 0.76f, 0.79f, "dinner_plate", 0.4f);
        }

        canteen.Solid(-13f, -6.6f, -12f, -1.4f, 1.05f, "metal_panel", 1f).Show(-12.8f, -5f, -12.2f, -3.4f, 1.05f, 1.5f, "cold_case", 0.8f).Hang(South, -7f, 1.2f, 1.3f, 2.5f, "sign_canteen");
        Locker(b, Canteen, -2.2f, -2.4f, -1f, -1.05f);

        // Racks of rifles down the middle and a cage of ammunition: worth coming back for.
        new RoomFitter(b, Armoury).Lamp(WhiteLamp, 8f, (4f, -9f), (9f, -9f), (4f, -4.6f), (9f, -4.6f)).Solid(4.4f, -7.6f, 9f, -6.6f, 2f, "gun_rack", 2f).Solid(10.8f, -10.6f, 11.9f, -4f, 1.1f, "crate_stencil", 1.1f).Solid(1f, -6f, 2f, -2.4f, 1f, "command_desk", 1f)
            .Hang(South, 7f, 3f, 1f, 2.4f, "gun_rack", 2f, 0.3f).Hang(North, 9.4f, 1.2f, 1.2f, 2.4f, "sign_command_rules");

        RoomFitter bunks = new(b, Bunks);
        bunks.Lamp(ScreenLamp * 0.5f, 6f, (4f, -15.4f), (11f, -15.4f));
        foreach (float x in (float[])[5.6f, 8.2f, 10.8f, 13.4f])
        {
            bunks.Solid(x - 0.45f, -14.1f, x + 0.45f, -12.1f, 0.5f, "blanket", 1f).Show(x - 0.45f, -14.1f, x + 0.45f, -12.1f, 1.5f, 1.62f, "blanket", 1f).Show(x - 0.45f, -14.14f, x - 0.4f, -14.1f, 0f, 1.9f, "gun_steel", 1f).Show(x + 0.4f, -14.14f, x + 0.45f, -14.1f, 0f, 1.9f, "gun_steel", 1f);
        }

        Locker(b, Bunks, 13.4f, -18.7f, 14.6f, -17.3f);
        new RoomFitter(b, Passage).Lamp(WhiteLamp, 7f, (-8.3f, -36f), (-8.3f, -26f), (-8.3f, -16f)).Solid(-10.2f, -31.4f, -9.2f, -29.4f, 1.1f, "crate_metal", 1f).Solid(-7.4f, -21f, -6.4f, -19f, 1.1f, "crate_stencil", 1f).Hang(West, -26f, 1.2f, 1.2f, 2.4f, "sign_command_rules");
    }

    /// <summary>A panel in the wall that is worked for a few seconds.</summary>
    private static DeviceDef Panel(string id, string room, Vector3 at, string prompt, string done) => new()
    {
        Id = id, Room = room, Position = at, Kind = DeviceKind.Recorder, UseSeconds = PanelSeconds, Armoured = true, Needed = true, Says = new DeviceWords(prompt, done, done),
    };

    /// <summary>An opening from a vent into a room, with slats across it: looked through, and no more. The slats are seen and stop nothing.</summary>
    private static void Grille(LevelBuilder b, string vent, string room, float x0, float z0, float x1, float z1)
    {
        const float Sill = VentY + 0.3f, Head = VentY + 1.05f, Thin = 0.02f;
        string slot = b.Box($"grille.{room}.{MathF.Abs(x0 + z0):0}", x0, z0, x1, z1, Sill, Head, Tin, Inside(0.12f, 1.3f));
        b.Link(vent, slot);
        b.Hatch(slot, room, Head);
        bool along = x1 - x0 > z1 - z0;
        for (int i = 0; i < 4; i++)
        {
            float y = Sill + 0.12f + i * 0.17f;
            Vector3 min = along ? new(x0, y, (z0 + z1) / 2f - 0.03f) : new((x0 + x1) / 2f - 0.03f, y, z0), max = along ? new(x1, y + Thin, (z0 + z1) / 2f + 0.03f) : new((x0 + x1) / 2f + 0.03f, y + Thin, z1);
            b.Scenery($"{slot}.slat.{i}", slot, min, max, "gun_steel", 0.5f);
        }
    }

    /// <summary>
    /// The hall: a class in front of a board at the near end of it, and behind them a works made of plywood, with people made of plywood in it.
    /// It is a copy of the machining hall next door, and everybody cut out of the board is a worker.
    /// </summary>
    private static void BuildHall(LevelBuilder b, List<string> trouble)
    {
        RoomFitter hall = new(b, Training);
        hall.Lamp(HallLamp, 13f, (0f, -39f), (10f, -39f), (20f, -39f), (0f, -26f), (10f, -26f), (20f, -26f))

            // Somewhere soft to come down, which is there for them to practise falling on.
            .Solid(12.6f, -22.6f, 15.4f, HallSouth - 0.02f, 0.4f, "mat_blue", 1.4f)

            // And somewhere to be behind, two steps from it: a plywood corner, as the works has corners.
            .Solid(11.3f, -24.6f, 11.6f, -21.6f, 1.25f, "plywood", 1.3f).Solid(11.6f, -24.6f, 13.6f, -24.3f, 1.25f, "plywood", 1.3f)

            // The board, and the trainer's desk.
            .Hang(West, -29.5f, 4.4f, 0.9f, 3f, "rehearsal_plan", 2.2f).Solid(-4.6f, -28f, -3.6f, -26f, 0.95f, "command_desk", 1f);

        // Plywood machines in two rows, as the real ones stand, and a belt along the north wall.
        foreach ((float x, float z) in ((float, float)[])[(0f, -35f), (6.6f, -35f), (13.2f, -35f), (19.8f, -35f), (17f, -26.6f), (22.4f, -30.4f)])
        {
            hall.Solid(x - 1.3f, z - 0.6f, x + 1.3f, z + 0.6f, 1.15f, "plywood", 1.3f).Solid(x - 1.3f, z - 0.6f, x - 0.4f, z + 0.6f, 1.9f, "plywood", 1.3f, 1.15f);
        }

        hall.Solid(-2f, -41.2f, 18f, -40f, 0.8f, "plywood", 1.3f).Show(-2f, -41.1f, 18f, -40.1f, 0.8f, 0.84f, "belt_rubber", 1f);
        foreach ((float x, float z, bool across) in ((float, float, bool)[])[(3.3f, -35.6f, true), (9.9f, -34.4f, true), (16.5f, -36f, true), (24f, -36.6f, false), (-3.6f, -38.6f, false), (20.4f, -41f, true)])
        {
            float half = 0.32f;
            hall.Solid(across ? x - half : x - 0.03f, across ? z - 0.03f : z - half, across ? x + half : x + 0.03f, across ? z + 0.03f : z + half, 1.75f, "target_worker", 1.75f);
        }

        b.Device(Panel(AskHall, Training, new Vector3(22f, 1.3f, -43.97f), "STOP THE BELT", "THE BELT HAS STOPPED"));
        hall.Hang(North, 6f, 2.5f, 2.6f, 5.1f, "symbol_meridian", 2.5f);
    }
}
