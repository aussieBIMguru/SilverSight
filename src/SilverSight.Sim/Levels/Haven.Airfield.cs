using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The ground outside: the front doors, one plane with its back to them and its ramp down, and enough runway ahead of it to be gone.
public static partial class Haven
{
    /// <summary>The ground by the doors, where the plane stands; the lengths of runway ahead of it are named for it and numbered.</summary>
    public const string Apron = "apron";

    /// <summary>How far east the apron goes, how long each length of runway after it is, and how many there are.</summary>
    public const float ApronEast = 90f, RunwayLong = 120f;

    /// <inheritdoc cref="ApronEast"/>
    public const int RunwayLengths = 7;

    /// <summary>The north and south edges of the ground, and how high its bank of snow is.</summary>
    public const float FieldNorth = -52f, FieldSouth = 28f, Bank = 1.2f;

    /// <summary>The middle line of the plane; the foot of its ramp, where the ramp ends and the hold begins, and the hold's front; how high its floor is, how wide it is each way, and how tall inside.</summary>
    public const float PlaneZ = -12f, RampFoot = 60f, HoldBack = 67f, HoldFront = 80f, HoldFloor = 1.3f, HoldHalf = 2.1f, HoldHigh = 3f;

    /// <summary>What the ids of what the plane is drawn as start with, and how far above its place it is built: it is brought down to it as the level begins (<see cref="RampDef.BuiltAbove"/>).</summary>
    public const string Hull = "hull.";

    /// <inheritdoc cref="Hull"/>
    public const float HullAbove = 40f;

    /// <summary>The leaf of the door to the front of the plane, which Sparrow goes through to fly it (Gavin); and half the door's width, and its height.</summary>
    public const string HullDoor = Hull + "door";

    /// <inheritdoc cref="HullDoor"/>
    public const float DoorHalf = 0.5f, DoorHigh = 2.1f;

    /// <summary>What the ids of the plane's solid parts start with, which stay behind when it goes.</summary>
    public const string HullStops = "hold.";

    private static void BuildAirfield(LevelBuilder b)
    {
        RoomLook ground = new("snow_fresh", "tarmac", "snow_fresh");
        RoomDef Open(RoomDef room, params int[] rails) => room with
        {
            OpenSky = true, Ambient = Twilight, Fog = new FogDef(Haze, 60f, 420f), LightCell = 5f, SceneryCell = 10f, TextureMetres = 8f, RailEdges = rails, RailHeight = Bank, RailTexture = "snow", SeenFromAbove = true,
        };

        b.Box(Apron, 29.3f, FieldNorth, ApronEast, FieldSouth, 0f, 9f, ground with { Wall = "concrete_wall" }, room => Open(room, LevelBuilder.North, LevelBuilder.South));
        b.Doorway(Lock, Apron, FrontDoors, 5f, 3.4f, Frame, Shutter);
        string before = Apron;
        for (int i = 0; i < RunwayLengths; i++)
        {
            float x0 = ApronEast + i * RunwayLong;
            int[] rails = i == RunwayLengths - 1 ? [LevelBuilder.North, LevelBuilder.East, LevelBuilder.South] : [LevelBuilder.North, LevelBuilder.South];
            string next = b.Box($"runway.{i + 1}", x0, FieldNorth, x0 + RunwayLong, FieldSouth, 0f, 9f, ground, room => Open(room, rails) with { LightCell = 10f });
            b.Link(before, next);
            before = next;
        }

        BuildPlane(b);
    }

    /// <summary>
    /// The back half of a transport. Its floor, sides and roof are really there while it stands, and are nothing to look at; what is looked at
    /// is drawn beside them, and is what goes.
    /// </summary>
    private static void BuildPlane(LevelBuilder b)
    {
        const float wall = 0.25f, roof = HoldFloor + HoldHigh;
        void Stops(string id, float x0, float y0, float z0, float x1, float y1, float z1) =>
            b.Add(new PropDef(HullStops + id, Apron, new Vector3(x0, y0, PlaneZ + z0), new Vector3(x1, y1, PlaneZ + z1), "metal_panel") { Model = PropModels.Unseen });
        Stops("floor", HoldBack, 0f, -HoldHalf - wall, HoldFront, HoldFloor, HoldHalf + wall);
        Stops("side.n", HoldBack, HoldFloor, -HoldHalf - wall, HoldFront, roof, -HoldHalf);
        Stops("side.s", HoldBack, HoldFloor, HoldHalf, HoldFront, roof, HoldHalf + wall);
        Stops("roof", HoldBack, roof, -HoldHalf - wall, HoldFront, roof + wall, HoldHalf + wall);
        Stops("front", HoldFront - 0.2f, HoldFloor, -HoldHalf, HoldFront, roof, HoldHalf);
        Stops("ramp.high", HoldBack - 2.4f, 0f, -HoldHalf, HoldBack, HoldFloor * 0.75f, HoldHalf);

        int count = 0;
        void Show(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f, float yaw = 180f) =>
            b.Scenery($"{Hull}{++count}", Apron, new Vector3(x0, HullAbove + y0, PlaneZ + z0), new Vector3(x1, HullAbove + y1, PlaneZ + z1), texture, metres, yaw);

        // Inside: the floor with its rollers, ribbed sides, a row of seats folded against each, the roof with its lamps, and the bulkhead.
        Show(HoldBack, HoldFront, HoldFloor - 0.12f, HoldFloor, -HoldHalf, HoldHalf, "hold_floor");
        Show(HoldBack, HoldFront, HoldFloor, roof, -HoldHalf - 0.1f, -HoldHalf, "hold_ribs", HoldHigh);
        Show(HoldBack, HoldFront, HoldFloor, roof, HoldHalf, HoldHalf + 0.1f, "hold_ribs", HoldHigh);
        Show(HoldBack, HoldFront, roof, roof + 0.1f, -HoldHalf, HoldHalf, "hold_ribs", HoldHigh);
        BuildWayForward();
        for (int i = 0; i < 4; i++)
        {
            float x = HoldBack + 1.6f + i * 3f;

            // To one side and the other: down the middle, the first was behind the last ten seconds of the count.
            float lamp = i % 2 == 0 ? 1.5f : -1.5f;
            Show(x, x + 1.2f, roof - 0.08f, roof, lamp - 0.2f, lamp + 0.2f, "lamp_red_glow", 0.6f);
            Show(x, x + 1.8f, HoldFloor + 0.4f, HoldFloor + 1.3f, -HoldHalf, -HoldHalf + 0.18f, "cloth_red", 1f);
            Show(x, x + 1.8f, HoldFloor + 0.4f, HoldFloor + 1.3f, HoldHalf - 0.18f, HoldHalf, "cloth_red", 1f);
        }

        // Outside: a round body in three boxes, the tail over the ramp, the fins, the wings and what hangs from them.
        const float skin = 3f;
        Show(HoldBack, HoldFront + 16f, HoldFloor - 0.7f, HoldFloor - 0.12f, -1.7f, 1.7f, "plane_skin", skin);
        Show(HoldBack, HoldFront + 16f, HoldFloor - 0.3f, roof + 0.2f, -HoldHalf - 0.5f, -HoldHalf - 0.1f, "plane_skin", skin);
        Show(HoldBack, HoldFront + 16f, HoldFloor - 0.3f, roof + 0.2f, HoldHalf + 0.1f, HoldHalf + 0.5f, "plane_skin", skin);
        Show(HoldBack - 1f, HoldFront + 16f, roof + 0.1f, roof + 0.9f, -1.9f, 1.9f, "plane_skin", skin);

        // The tail sweeps up, so that from inside there is sky to be seen under it, and what comes to be in the sky.
        Show(HoldBack - 3f, HoldBack - 1f, roof + 0.75f, roof + 1.5f, -1.6f, 1.6f, "plane_skin", skin);
        Show(HoldBack - 6f, HoldBack - 3f, roof + 1.5f, roof + 2.2f, -1.3f, 1.3f, "plane_skin", skin);
        Show(HoldBack - 9f, HoldBack - 6f, roof + 2.3f, roof + 2.8f, -0.9f, 0.9f, "plane_skin", skin);
        Show(HoldBack - 9.4f, HoldBack - 5.4f, roof + 2.7f, roof + 7.4f, -0.16f, 0.16f, "plane_skin", skin);
        Show(HoldBack - 9.6f, HoldBack - 6.6f, roof + 7.2f, roof + 7.45f, -5.4f, 5.4f, "plane_skin", skin);
        Show(HoldFront - 4f, HoldFront + 2f, roof + 0.6f, roof + 1.05f, -19f, 19f, "plane_skin", skin);
        foreach (float z in (float[])[-12.5f, -6.5f, 6.5f, 12.5f])
        {
            Show(HoldFront - 3.6f, HoldFront + 4f, roof - 0.7f, roof + 0.7f, z - 0.65f, z + 0.65f, "plane_skin", skin);
        }

        // The ramp, in slats, each a hand lower than the last. What works it is underneath, and isn't seen (Gavin).
        const int slats = 14;
        for (int i = 0; i < slats; i++)
        {
            float x1 = HoldBack - (HoldBack - RampFoot) * i / slats, x0 = HoldBack - (HoldBack - RampFoot) * (i + 1) / slats, y = HoldFloor * (1f - (i + 0.5f) / slats);
            Show(x0, x1, y - 0.12f, y, -HoldHalf + 0.1f, HoldHalf - 0.1f, "hold_floor");
        }

        // The wheels, under the hold.
        foreach (float x in (float[])[70f, 72.2f, 94f])
        {
            Show(x, x + 1.1f, 0f, 1.1f, -1.9f, -1.3f, "rubber_tyre", 1.1f);
            Show(x, x + 1.1f, 0f, 1.1f, 1.3f, 1.9f, "rubber_tyre", 1.1f);
        }

        // The bulkhead round the door, its frame and its leaf, which slides across this side of it; and as much of what is past it as is seen from the hold.
        void BuildWayForward()
        {
            const float face = HoldFront - 0.2f, lintel = HoldFloor + DoorHigh, past = HoldFront + 1.7f, trim = 0.1f;
            Show(face, HoldFront, HoldFloor, roof, -HoldHalf, -DoorHalf, "metal_panel");
            Show(face, HoldFront, HoldFloor, roof, DoorHalf, HoldHalf, "metal_panel");
            Show(face, HoldFront, lintel, roof, -DoorHalf, DoorHalf, "metal_panel");
            Show(face - 0.03f, face, HoldFloor, lintel + trim, -DoorHalf - trim, -DoorHalf, "gun_steel");
            Show(face - 0.03f, face, HoldFloor, lintel + trim, DoorHalf, DoorHalf + trim, "gun_steel");
            Show(face - 0.03f, face, lintel, lintel + trim, -DoorHalf, DoorHalf, "gun_steel");
            b.Scenery(HullDoor, Apron, new Vector3(face - 0.1f, HullAbove + HoldFloor, PlaneZ - DoorHalf - 0.04f), new Vector3(face - 0.04f, HullAbove + lintel + 0.04f, PlaneZ + DoorHalf + 0.04f), "door_side", 2.1f, 180f);

            Show(HoldFront, past, HoldFloor - 0.12f, HoldFloor, -HoldHalf, HoldHalf, "hold_floor");
            Show(HoldFront, past, roof, roof + 0.1f, -HoldHalf, HoldHalf, "cockpit_shell");
            Show(past, past + 0.1f, HoldFloor, roof, -HoldHalf, HoldHalf, "cockpit_shell");
            Show(HoldFront, past, HoldFloor, roof, -HoldHalf - 0.1f, -HoldHalf, "cockpit_shell");
            Show(HoldFront, past, HoldFloor, roof, HoldHalf, HoldHalf + 0.1f, "cockpit_shell");
            Show(past - 0.03f, past, HoldFloor + 1f, HoldFloor + 1.7f, -0.35f, 0.35f, "cockpit_switches_glow", 0.7f);
        }
    }
}
