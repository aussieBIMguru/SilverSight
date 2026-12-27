using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The last building: in at the fire door, the lift out of order, up the west stair two floors, across an
// office with two windows, up the east stair two more, and out on the roof where the helicopter is.
public static partial class Streets
{
    /// <summary>How far one floor is above the next, how many steps to half a floor, and how deep each is.</summary>
    public const float FloorMetres = 3.4f, Tread = 0.28f;

    /// <inheritdoc cref="FloorMetres"/>
    public const int HalfFlight = 10;

    /// <summary>The office's floor, where men come in by the windows, and the roof's.</summary>
    public const float OfficeY = FloorMetres * 2f, RoofY = FloorMetres * 4f;

    private const float RoomTop = 3f, StairNorth = 92.2f, FlightNorth = 94.2f, FlightSouth = FlightNorth + HalfFlight * Tread, LandingSouth = 99.7f,
        BuildingWest = 4f, BuildingEast = 22.4f, FrontNorth = 100f, FrontSouth = 111.7f, StairWidth = 2f, StairAcross = 4.4f, Parapet = 1.1f;

    private static readonly RoomLook StairLook = new("wall_office", "concrete_floor", "ceiling_plaster");
    private static readonly RoomLook OfficeLook = new("wall_office", "carpet_grey", "ceiling_panels");
    private static readonly RoomLook RoofLook = new("concrete_wall", "roof_felt", "roof_felt");

    /// <summary>The landing of a stair at a floor.</summary>
    public static string Landing(string stair, int floor) => $"b.{stair}.{floor}";

    private static void BuildBuilding(City c)
    {
        LevelBuilder b = c.Builder;
        RoomDef Lit(RoomDef room) => room with { Ambient = Indoors, LightCell = 1.5f, TextureMetres = 2.4f };

        b.Box(Hall, BuildingWest, FrontNorth, BuildingEast, FrontSouth, 0f, RoomTop, StairLook, Lit);
        b.Box(Office, BuildingWest, FrontNorth, BuildingEast, FrontSouth, OfficeY, OfficeY + RoomTop, OfficeLook, Lit);
        const float doorAt = 12.2f, doorHalf = 0.65f, doorHigh = 2.2f, jamb = 0.6f, lintel = 1f, streetFace = 112f, proud = 0.05f;
        c.Way(Hall, null, doorAt, 111.85f, true, doorHalf * 2f, doorHigh, Iron);

        // It is cut through a window painted on the wall: a stone surround covers what is left of it.
        c.Flat("firedoor.frame.w", true, doorAt - doorHalf - jamb, doorAt - doorHalf, streetFace, streetFace + proud, 0f, doorHigh, "wall_stone", 1.2f, null);
        c.Flat("firedoor.frame.e", true, doorAt + doorHalf, doorAt + doorHalf + jamb, streetFace, streetFace + proud, 0f, doorHigh, "wall_stone", 1.2f, null);
        c.Flat("firedoor.frame.top", true, doorAt - doorHalf - jamb, doorAt + doorHalf + jamb, streetFace, streetFace + proud, doorHigh, doorHigh + lintel, "wall_stone", 1.2f, null);

        Stair(b, "west", BuildingWest, 0, 2, Lit);
        Stair(b, "east", BuildingEast - StairAcross, 2, 4, Lit);
        void Door(string from, string to, float x) => b.Doorway(from, to, new Vector2(x, (LandingSouth + FrontNorth) / 2f), 1.2f, 2.2f, Frame, Wooden);
        Door(Landing("west", 0), Hall, 6.2f);
        Door(Landing("west", 2), Office, 6.2f);
        Door(Landing("east", 2), Office, 20.2f);

        // A store off the stair on the first floor and one on the third: whoever comes down at you was in there.
        (string Id, string Stair, int Floor, float X0, float X1, float DoorX)[] stores = [("b.store.1", "west", 1, 8.7f, 17f, 8.55f), ("b.store.3", "east", 3, 9.4f, 17.7f, 17.85f)];
        foreach ((string id, string stair, int floor, float x0, float x1, float doorX) in stores)
        {
            b.Box(id, x0, FlightSouth, x1, LandingSouth, floor * FloorMetres, floor * FloorMetres + RoomTop, StairLook, Lit);
            b.Doorway(Landing(stair, floor), id, new Vector2(doorX, 98.3f), 1.2f, 2.2f, Frame, Wooden);
        }

        // The roof: the stair comes out through a door in its head, and the pad is at the west end.
        RoomDef Open(RoomDef room) => room with { OpenSky = true, Ambient = Morning, Fog = new FogDef(Haze, 30f, 160f), LightCell = 2f, TextureMetres = 3f };
        const float padEast = 10.6f;
        b.Box(RoofNear, padEast, FrontNorth, BuildingEast, FrontSouth, RoofY, RoofY + Parapet, RoofLook, Open);
        b.Box(Helipad, BuildingWest, FrontNorth, padEast, FrontSouth, RoofY, RoofY + Parapet, RoofLook, Open);
        b.Link(RoofNear, Helipad);
        Door(Landing("east", 4), RoofNear, 20.2f);

        (string Room, float X, float Y, float Z)[] lamps =
        [
            (Hall, 13f, 0f, 105.8f), (Office, 9f, OfficeY, 105.8f), (Office, 17.6f, OfficeY, 105.8f),
            (Landing("west", 0), 6.2f, 0f, 98.3f), (Landing("west", 1), 6.2f, FloorMetres, 98.3f), (Landing("west", 2), 6.2f, OfficeY, 98.3f),
            (Landing("east", 2), 20.2f, OfficeY, 98.3f), (Landing("east", 3), 20.2f, FloorMetres * 3f, 98.3f), (Landing("east", 4), 20.2f, RoofY, 98.3f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            (string room, float x, float y, float z) = lamps[i];
            b.Lamp($"lamp.b.{i + 1}", room, new Vector3(x, y + RoomTop - 0.12f, z), ShopLamp, 6.5f);
        }
    }

    /// <summary>
    /// A stair in its own well: a landing at the south end on every floor, half a flight north to a half
    /// landing, and half a flight back. Each step's ceiling keeps its height over the step, so the flights
    /// sit one over another with a floor's thickness between.
    /// </summary>
    private static void Stair(LevelBuilder b, string id, float west, int from, int to, Func<RoomDef, RoomDef> lit)
    {
        float inner = west + StairAcross - StairWidth, rise = FloorMetres / (2f * HalfFlight);
        for (int floor = from; floor <= to; floor++)
        {
            b.Box(Landing(id, floor), west, FlightSouth, west + StairAcross, LandingSouth, floor * FloorMetres, floor * FloorMetres + RoomTop, StairLook, lit);
        }

        RoomDef Headroom(RoomDef step) => lit(step) with { CeilingY = step.FloorY + RoomTop - 0.1f };
        for (int floor = from; floor < to; floor++)
        {
            float y = floor * FloorMetres, half = y + FloorMetres / 2f;
            string turn = b.Box($"b.{id}.{floor}.half", west, StairNorth, west + StairAcross, FlightNorth, half, half + RoomTop, StairLook, lit);
            IReadOnlyList<string> up = b.Steps($"b.{id}.{floor}.a", new Vector2(west, FlightSouth), -Vector2.UnitY, Vector2.UnitX, StairWidth, HalfFlight, Tread, y, rise, 0f, StairLook, Headroom);
            IReadOnlyList<string> back = b.Steps($"b.{id}.{floor}.b", new Vector2(inner, FlightNorth), Vector2.UnitY, Vector2.UnitX, StairWidth, HalfFlight, Tread, half, rise, 0f, StairLook, Headroom);
            b.Link(Landing(id, floor), up[0]);
            b.Link(up[^1], turn);
            b.Link(turn, back[0]);
            b.Link(back[^1], Landing(id, floor + 1));
        }
    }
}
