using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The second and third stretches: the works (the pump hall, the pipe gallery, the control room, and the
// reactor pumps in a pit below), and the living quarters (bunk rooms, an armoury, the mess, a cinema).
public static partial class Lair
{
    /// <summary>The four places a charge goes, one on each reactor pump (Covert Agent).</summary>
    public static IReadOnlyList<string> PumpCharges { get; } = ["pump.charge.1", "pump.charge.2", "pump.charge.3", "pump.charge.4"];

    /// <summary>Where the four pumps stand in the pit, in plan.</summary>
    public static IReadOnlyList<Vector2> Pumps { get; } = [new(94f, 39f), new(112f, 39f), new(94f, 46f), new(112f, 46f)];

    /// <summary>
    /// Seconds from setting a pump's charge to its bang: longer than anyone is here. They are for when the
    /// whole place goes, and that is the next mission's business.
    /// </summary>
    public const float PumpFuseSeconds = 1e7f;

    private const float HallHead = 8f, PitHead = -0.6f, MessWindowSill = 1.25f, MessWindowHead = 3.1f;

    // The works: poured concrete, plate overhead, and pipes on everything.
    private static readonly RoomLook Works = new("concrete_wall", "concrete_floor", "hull_plate");
    private static readonly RoomLook WorksBed = new("concrete_wall", "rail_bed", "hull_plate");
    private static readonly RoomLook PitLook = new("works_wall", "grating", "hull_plate");
    private static readonly RoomLook ControlLook = new("lair_wall", "lair_floor", "ceiling_panels");

    // The quarters: where people live, and where one man lives well.
    private static readonly RoomLook Carpeted = new("wall_panelled", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Bunk = new("lair_wall", "floor_planks", "ceiling_panels");
    private static readonly RoomLook MessLook = new("lair_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook CinemaLook = new("wall_damask", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook CarpetFrame = new("door_frame", "carpet_red", "door_frame");

    private static readonly Vector3 WorkLamp = new(1.15f, 1.05f, 0.8f), WarmLamp = new(1.15f, 0.9f, 0.6f), ReactorGlow = new(0.3f, 1.1f, 1.2f);

    /// <summary>The works: hard light, grey concrete, a hum you feel.</summary>
    private static RoomDef InWorks(RoomDef room) => room with { Ambient = new Vector3(0.17f, 0.17f, 0.16f), Fog = Indoors, LightCell = 2f, TextureMetres = 4f, Hum = 0.8f, Echo = 0.8f };

    /// <summary>The quarters: warm, carpeted, quiet.</summary>
    private static RoomDef InQuarters(RoomDef room) => room with { Ambient = new Vector3(0.17f, 0.14f, 0.11f), Fog = Indoors, TextureMetres = 3f, Hum = 0.15f };

    /// <summary>The room beyond the blue door: laid first, because the door is cut from the tubes' side.</summary>
    private static string WorksLobbyBox(LevelBuilder b) => b.Box(WorksLobby, BlueX + GateWall, RailZ1 + Wall, 84f, 9.5f, FloorY, 3.4f, Works, InWorks);

    /// <summary>
    /// The works, walked west to east: a lobby, the pump hall with the works' platform on its north side,
    /// the control room, a corridor and the amber door. A pipe gallery runs along the south of the hall
    /// and the control room, with a technician's room and the stair down to the reactor pit off it; the
    /// other technician is in a room off the control room.
    /// </summary>
    private static void BuildWorks(LevelBuilder b)
    {
        string lobby = WorksLobby;
        BuildRail(b, RailWorks, "car.moving.works", BlueX + GateWall, AmberX, WorksBed, InWorks);
        string hall = b.Box(PumpHall, 84.3f, 4f, 120f, 24f, FloorY, HallHead, Works, InWorks);
        b.Doorway(lobby, hall, new Vector2(84.15f, 6.6f), 2.6f, 2.8f, Frame);

        // The works' platform: a wide opening in the hall's north wall, onto the rail.
        b.Doorway(hall, RailWorks, new Vector2(CarStops[1], 3.5f), 10f, 3.4f, Frame);
        BuildStop(b, 1, RailWorks);
        BuildFarPlatform(b, 1, RailWorks, Works, InWorks, WorkLamp);

        string gallery = b.Box(PipeGallery, 88f, 24.3f, 140f, 27.3f, FloorY, 3.2f, Works, InWorks);
        b.Doorway(hall, gallery, new Vector2(92f, 24.15f), 2.2f, 2.5f, Frame);

        // (Cut from the gallery's side: a doorway is named for its two rooms in the order given.)
        b.Doorway(gallery, hall, new Vector2(114f, 24.15f), 2.2f, 2.5f, Frame);

        string control = b.Box(Control, 120.3f, 6f, 140f, 24f, FloorY, 3.6f, ControlLook, InBase);
        b.Doorway(hall, control, new Vector2(120.15f, 14f), 2.6f, 2.8f, Frame);
        b.Doorway(control, gallery, new Vector2(132f, 24.15f), 1.6f, 2.4f, Frame, Plain);

        // Two technicians, each padlocked into a side room from outside; and the works' way out, off the gallery.
        string cellSouth = b.Box(Cells[1], 124f, 27.6f, 130f, 32f, FloorY, 3f, Steel, InBase);
        b.Doorway(gallery, cellSouth, new Vector2(127f, 27.45f), 1.1f, 2.1f, Frame, CellDoor);
        LockCell(b, 1, gallery, new Vector2(127f, 27.45f), new Vector3(127.85f, FloorY + 1.2f, 27.27f));
        string cellNorth = b.Box(Cells[2], 126f, RailZ1 + Wall, 134f, 5.7f, FloorY, 3f, Steel, InBase);
        b.Doorway(control, cellNorth, new Vector2(130f, 5.85f), 1.1f, 2.1f, Frame, CellDoor);
        LockCell(b, 2, control, new Vector2(130f, 5.85f), new Vector3(130.85f, FloorY + 1.2f, 6.03f));
        BuildWayOut(b, 1, gallery, 133f, 27.6f, new Vector2(133.8f, 27.45f));

        // The stair down from the gallery, and the pit: four pumps, a charge's place on each.
        IReadOnlyList<string> down = b.Steps("pit.stair", new Vector2(96f, 27.3f), Vector2.UnitY, Vector2.UnitX, width: 2.2f, count: 25, tread: 0.32f, baseY: FloorY, rise: -0.2f, ceilingY: 3.2f, Works, InWorks);
        b.Link(gallery, down[0]);
        string pit = b.Box(Pit, 90f, 35.3f, 116f, 49f, PitY, PitHead, PitLook, room => InWorks(room) with { Ambient = new Vector3(0.1f, 0.16f, 0.17f), Hum = 1f });
        b.Link(down[^1], pit);
        for (int i = 0; i < Pumps.Count; i++)
        {
            // A pump: a casing taller than a man, pipes up to the roof, and on its inward face the spot.
            Vector2 at = Pumps[i];
            bool westSide = at.X < 103f;
            b.Prop($"pump.{i + 1}", pit, new Vector3(at.X - 1.4f, PitY, at.Y - 1.4f), new Vector3(at.X + 1.4f, PitY + 2.6f, at.Y + 1.4f), "reactor_pump", 2.8f);
            b.Prop($"pump.{i + 1}.riser", pit, new Vector3(at.X - 0.4f, PitY + 2.6f, at.Y - 0.4f), new Vector3(at.X + 0.4f, PitHead, at.Y + 0.4f), "pipes", 1f);
            float face = westSide ? at.X + 1.4f + 0.04f : at.X - 1.4f - 0.04f;
            b.Device(new DeviceDef
            {
                Id = PumpCharges[i], Room = pit, Position = new Vector3(face, PitY + 1.2f, at.Y), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = PumpFuseSeconds,
            });
            b.BareLamp($"pump.{i + 1}.glow", pit, new Vector3(westSide ? at.X + 2.2f : at.X - 2.2f, PitY + 1.8f, at.Y), ReactorGlow, 6f);
        }

        b.Lamp("pit.lamp", pit, new Vector3(103f, PitHead - 0.15f, 42f), StripLamp * 0.7f, 12f);
        b.Lamp("pit.stair.lamp", down[12], new Vector3(97.1f, 3.05f, 31.3f), WorkLamp * 0.8f, 8f);

        string corridor = b.Box(WorksEast, 140.3f, 9f, AmberX, 14f, FloorY, 3.4f, Works, InWorks);
        b.Doorway(control, corridor, new Vector2(140.15f, 11.5f), 2.2f, 2.6f, Frame);

        b.Lamp("works.lobby.lamp", lobby, new Vector3(80.3f, 3.25f, 6.4f), WorkLamp, 8f);
        (float X, float Z)[] hallLamps = [(92f, 9f), (92f, 19f), (102f, 14f), (112f, 9f), (112f, 19f)];
        for (int i = 0; i < hallLamps.Length; i++)
        {
            b.Lamp($"hall.lamp.{i + 1}", hall, new Vector3(hallLamps[i].X, HallHead - 0.15f, hallLamps[i].Z), WorkLamp * 1.25f, 15f);
        }

        b.Lamp("rail.works.lamp.w", RailWorks, new Vector3(90f, TubeHead - 0.15f, 1.5f), WorkLamp * 0.7f, 9f);
        b.Lamp("rail.works.lamp.p", RailWorks, new Vector3(CarStops[1], TubeHead - 0.15f, 1.5f), WorkLamp, 10f);
        b.Lamp("rail.works.lamp.e", RailWorks, new Vector3(130f, TubeHead - 0.15f, 1.5f), WorkLamp * 0.7f, 9f);
        for (int i = 0; i < 5; i++)
        {
            b.Lamp($"gallery.lamp.{i + 1}", gallery, new Vector3(93f + i * 10.5f, 3.05f, 25.8f), WorkLamp * 0.8f, 8f);
        }

        b.Lamp("control.lamp.w", control, new Vector3(125f, 3.45f, 11f), StripLamp, 9f);
        b.Lamp("control.lamp.e", control, new Vector3(135f, 3.45f, 11f), StripLamp, 9f);
        b.Lamp("control.lamp.s", control, new Vector3(130f, 3.45f, 19f), StripLamp, 9f);
        b.Lamp("cell.works.a.lamp", cellSouth, new Vector3(127f, 2.85f, 29.8f), StripLamp, 6f);
        b.Lamp("cell.works.b.lamp", cellNorth, new Vector3(130f, 2.85f, 4.5f), StripLamp, 6f);
        b.Lamp("works.east.lamp.w", corridor, new Vector3(144f, 3.25f, 11.5f), WorkLamp, 8f);
        b.Lamp("works.east.lamp.e", corridor, new Vector3(152f, 3.25f, 11.5f), WorkLamp, 8f);

        // The amber door.
        string beyond = b.Box(QuartersLobby, AmberX + GateWall, 8f, 163f, 15f, FloorY, 3.2f, Carpeted, InQuarters);
        b.Doorway(corridor, beyond, AmberGate, 2.4f, 2.6f, Frame, Gate);
        b.Device(new DeviceDef
        {
            Id = AmberReader, Room = corridor, Position = new Vector3(AmberX - 0.03f, FloorY + 1.3f, 13.3f), Kind = DeviceKind.CardReader, Card = CardLevel.Amber, Door = AmberGate, Needed = true, Armoured = true,
        });
    }

    /// <summary>
    /// The living quarters, walked west to east: a lobby, a corridor with the bunk rooms on its north side
    /// and a linen store (the last technician) and the armoury on its south, the mess (which has the
    /// quarters' platform on its north side), the cinema, a landing, and the red door.
    /// </summary>
    private static void BuildQuarters(LevelBuilder b)
    {
        string lobby = QuartersLobby;
        BuildRail(b, RailQuarters, "car.moving.quarters", AmberX + GateWall, RedX, WorksBed, InWorks);
        string corridor = b.Box(QuartersCorridor, 163.3f, 10f, 186f, 13f, FloorY, 3f, Carpeted, InQuarters);
        b.Doorway(lobby, corridor, new Vector2(163.15f, 11.5f), 2f, 2.4f, CarpetFrame);

        string bunksWest = b.Box(BunksWest, 164f, RailZ1 + Wall, 174f, 9.7f, FloorY, 3f, Bunk, InQuarters);
        string bunksEast = b.Box(BunksEast, 175f, RailZ1 + Wall, 185.7f, 9.7f, FloorY, 3f, Bunk, InQuarters);
        b.Doorway(bunksWest, corridor, new Vector2(169f, 9.85f), 1.1f, 2.1f, CarpetFrame, Wooden);
        b.Doorway(bunksEast, corridor, new Vector2(180f, 9.85f), 1.1f, 2.1f, CarpetFrame, Wooden);

        string store = b.Box(Cells[3], 164f, 13.3f, 170f, 18f, FloorY, 3f, Bunk, InQuarters);
        b.Doorway(corridor, store, new Vector2(167f, 13.15f), 1.1f, 2.1f, CarpetFrame, CellDoor);
        LockCell(b, 3, corridor, new Vector2(167f, 13.15f), new Vector3(167.85f, FloorY + 1.2f, 12.97f));
        BuildWayOut(b, 2, lobby, 158.2f, 15.3f, new Vector2(159f, 15.15f));
        string armoury = b.Box(Armoury, 171f, 13.3f, 185.7f, 19f, FloorY, 3f, Steel, InBase);
        b.Doorway(corridor, armoury, new Vector2(178f, 13.15f), 1.2f, 2.1f, CarpetFrame, Plain with { Window = true });

        string mess = b.Box(Mess, 186.3f, 4.3f, 206f, 21f, FloorY, 4.2f, MessLook, room => InQuarters(room) with { Ambient = new Vector3(0.18f, 0.17f, 0.15f), LightCell = 2f });
        b.Doorway(corridor, mess, new Vector2(186.15f, 11.5f), 2.2f, 2.5f, CarpetFrame);

        // The mess's window (R34): behind the servery, a long pane onto a cavern with a lake of lava in it.
        // The quarters said "hotel"; this says where the hotel is. (A window's foot is the higher of the
        // two floors it joins, so the pane stands on a sill that is a room a hand deep.)
        b.Change(mess, room => room with { RailTexture = "car_glass", RailHeight = MessWindowHead - MessWindowSill });
        string sill = b.Box("q.view.sill", 190f, 21f, 198f, 21.15f, MessWindowSill, MessWindowHead, Tube, room => InRock(room) with { RailHeight = 0.001f });
        string view = b.Box("q.view", 187f, 21.15f, 201f, 29f, LavaY - 1.6f, 7f, LavaLook, Molten);
        b.Link(mess, sill, fence: true, head: MessWindowHead);
        b.Link(sill, view, fence: true, head: MessWindowHead);
        b.BareLamp("q.view.glow.w", view, new Vector3(191f, LavaY, 25f), LavaGlow, 12f);
        b.BareLamp("q.view.glow.e", view, new Vector3(197f, LavaY, 25f), LavaGlow, 12f);
        b.Prop("q.view.rock.w", view, new Vector3(187.6f, LavaY - 1.6f, 25.4f), new Vector3(190.4f, 2.4f, 28.4f), "lava_rock", 3f, 18f);
        b.Prop("q.view.rock.e", view, new Vector3(197.4f, LavaY - 1.6f, 26f), new Vector3(199.8f, 0.6f, 28.6f), "lava_rock", 3f, -24f);

        // The quarters' platform: the staff come to dinner by the car.
        b.Doorway(mess, RailQuarters, new Vector2(CarStops[2], 3.65f), 8f, 3f, Frame);
        BuildStop(b, 2, RailQuarters);
        BuildFarPlatform(b, 2, RailQuarters, Works, InWorks, WorkLamp);

        // The cinema: dark but for the screen, which is running a newsreel nobody is watching now.
        string cinema = b.Box(Cinema, 206.3f, 8f, 223f, 22f, FloorY, 4.5f, CinemaLook, room => InQuarters(room) with { Ambient = new Vector3(0.09f, 0.085f, 0.1f), LightCell = 2f });
        b.Doorway(mess, cinema, new Vector2(206.15f, 12f), 1.8f, 2.4f, CarpetFrame, Wooden);
        string landing = b.Box(Landing, 223.3f, 4.3f, RedX, 14f, FloorY, 3.4f, Carpeted, InQuarters);
        b.Doorway(cinema, landing, new Vector2(223.15f, 11f), 1.6f, 2.4f, CarpetFrame, Wooden);

        b.Lamp("q.lobby.lamp", lobby, new Vector3(159.8f, 3.05f, 11.5f), WarmLamp, 8f);
        b.Lamp("q.corridor.lamp.w", corridor, new Vector3(169f, 2.85f, 11.5f), WarmLamp, 8f);
        b.Lamp("q.corridor.lamp.e", corridor, new Vector3(180f, 2.85f, 11.5f), WarmLamp, 8f);
        b.Lamp("q.bunks.a.lamp", bunksWest, new Vector3(169f, 2.85f, 6.5f), WarmLamp * 0.6f, 7f);
        b.Lamp("q.bunks.b.lamp", bunksEast, new Vector3(180f, 2.85f, 6.5f), WarmLamp * 0.8f, 7f);
        b.Lamp("q.store.lamp", store, new Vector3(167f, 2.85f, 15.6f), WarmLamp * 0.8f, 6f);
        b.Lamp("q.armoury.lamp", armoury, new Vector3(178f, 2.85f, 16f), StripLamp, 9f);
        (float X, float Z)[] messLamps = [(191f, 9f), (201f, 9f), (191f, 17f), (201f, 17f)];
        for (int i = 0; i < messLamps.Length; i++)
        {
            b.Lamp($"q.mess.lamp.{i + 1}", mess, new Vector3(messLamps[i].X, 4.05f, messLamps[i].Z), WarmLamp * 1.1f, 11f);
        }

        b.Lamp("rail.quarters.lamp.w", RailQuarters, new Vector3(172f, TubeHead - 0.15f, 1.5f), WorkLamp * 0.7f, 9f);
        b.Lamp("rail.quarters.lamp.p", RailQuarters, new Vector3(CarStops[2], TubeHead - 0.15f, 1.5f), WorkLamp, 10f);
        b.Lamp("rail.quarters.lamp.e", RailQuarters, new Vector3(218f, TubeHead - 0.15f, 1.5f), WorkLamp * 0.7f, 9f);

        // The screen's own light: cold, and all there is in the room but the lamp over the door.
        b.BareLamp("q.cinema.screen.glow", cinema, new Vector3(214.5f, 2.5f, 20.8f), new Vector3(0.75f, 0.85f, 1.1f), 14f);
        b.Lamp("q.cinema.lamp", cinema, new Vector3(208.6f, 4.35f, 12f), WarmLamp * 0.45f, 6f);
        b.Lamp("q.landing.lamp", landing, new Vector3(226.6f, 3.25f, 9f), WarmLamp, 9f);

        // The red door: beyond it the platform the car leaves from (Lair.Crater.cs).
        string platform = b.Box(RidePlatform, RedX + GateWall, 4.3f, 240f, 13.7f, FloorY, 4f, Station, InStation);
        b.Doorway(landing, platform, RedGate, 2.4f, 2.6f, CarpetFrame, Gate);
        b.Device(new DeviceDef
        {
            Id = RedReader, Room = landing, Position = new Vector3(RedX - 0.03f, FloorY + 1.3f, 10.8f), Kind = DeviceKind.CardReader, Card = CardLevel.Red, Door = RedGate, Needed = true, Armoured = true,
        });
    }
}
