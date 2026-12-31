using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The thickness of the island's walls. A room's own wall is one face with nothing behind it, which is no matter indoors; out here they are
// looked down on, and along the tops of. Gavin, 30 Dec 2026: "there are flat 2d planar walls aside tairs on the terraces".
public static partial class Fortress
{
    /// <summary>How thick a garden wall is, how far clear of the room it stands behind, and how its coping lies over it. In metres.</summary>
    private const float WallThick = 0.3f, WallClear = 0.02f, CopingOver = 0.05f, CopingHigh = 0.12f;

    /// <summary>The gangplank: the only way through the jetty's balustrade, and where the mission ends.</summary>
    public const string Gangplank = "landing.gangplank";

    /// <summary>The boat that brought you, alongside: the prop that stands for it.</summary>
    public const string Boat = "landing.boat";

    /// <summary>The jetty's south edge and the end of the plank, in metres of Z, and the plank's sides, in X; and where the boat lies off it, and its size.</summary>
    private const float JettySouth = 122f, PlankSouth = 123f, PlankWest = 19.2f, PlankEast = 20.8f,BoatNorth = 122.8f, BoatBeam = 2.4f, BoatLong = 5.8f;

    /// <summary>The same boat RETREAT has, bow to the west, with a plank down to it.</summary>
    private static void BuildBoat(LevelBuilder b)
    {
        // RETREAT's own: how deep the hull sits, and how high its box is.
        const float sunk = 0.58f, high = 1.7f, middle = 20.6f;
        b.Box(Gangplank, PlankWest, JettySouth, PlankEast, PlankSouth, JettyY, GardenY, new RoomLook("bridge_planks", "bridge_planks", "bridge_planks"), room => Outside(room) with
        {
            RailEdges = [LevelBuilder.East, LevelBuilder.South, LevelBuilder.West], RailHeight = 0.03f, RailTexture = "bridge_planks", TextureMetres = 1.6f,
        });
        b.Link(Landing, Gangplank);
        b.Scenery("landing.plank", Landing, new Vector3(PlankWest, JettyY - 0.09f, JettySouth + 0.31f), new Vector3(PlankEast,JettyY - 0.02f, PlankSouth), "bridge_planks", 1.6f);
        b.Staged(Boat, Landing, new Vector3(middle - BoatLong / 2f, SeaY - sunk, BoatNorth), new Vector3(middle + BoatLong / 2f, SeaY - sunk + high, BoatNorth + BoatBeam), "hull_plate", BoatBeam);
    }

    /// <summary>Gives every flight of steps, the courts and the terrace's back wall something behind the face, and a marble top.</summary>
    private static void ThickenWalls(LevelBuilder b)
    {
        int count = 0;
        const float bank = 0.12f;

        void Wall(string room, float x0, float z0, float x1, float z1, float y0, float top)
        {
            string id = $"wall.{++count}";
            b.Scenery(id, room, new Vector3(x0, y0, z0), new Vector3(x1, top - 0.01f, z1), "sandstone_blocks", 3f);
            b.Scenery(id + ".top", room, new Vector3(x0 - CopingOver, top - 0.01f, z0 - CopingOver), new Vector3(x1 + CopingOver, top + CopingHigh, z1 + CopingOver), "marble_wall", 1.6f);
        }

        // Both sides of a flight: from the ground it goes up from, to so far above the ground it comes out on.
        void Sides(string room, float x, float z, float width, float baseY, float top)
        {
            Wall(room, x - WallClear - WallThick, z - FlightLong + 0.01f, x - WallClear, z - 0.01f, baseY - 0.5f, top);
            Wall(room, x + width + WallClear, z - FlightLong + 0.01f, x + width + WallClear + WallThick, z - 0.01f, baseY - 0.5f, top);
        }

        Sides(Garden, 17f, JettyNorth, 6f, JettyY, GardenY + 1f);
        Sides(GateCourt, 32f, GardenNorth, 4f, GardenY, CourtY + 1f);
        Sides(Middle, 4f, CourtNorth, 4f, CourtY, CourtTop);
        Sides(Upper, 5.6f, MiddleNorth, 2.4f, MiddleY, VillaY + 1f);
        Sides(Upper, 32f, MiddleNorth, 2.4f, MiddleY, VillaY + 1f);

        // The two courts, which are looked down into from the terraces above them.
        Wall(GunCourt, 1.68f, CourtNorth - 0.32f, 1.98f, CourtSouth, CourtY - 0.5f, CourtTop);
        Wall(GunCourt, 1.98f, CourtNorth - 0.32f, 3.66f, CourtNorth - WallClear, CourtY - 0.5f, CourtTop);
        Wall(GunCourt, 8.34f, CourtNorth - 0.32f, 28f, CourtNorth - WallClear, CourtY - 0.5f, CourtTop);
        Wall(GunCourt, 27.72f, CourtNorth, 28.02f, 71.66f, CourtY - 0.5f, CourtTop);
        Wall(GateCourt, 28f, 71.68f, 40.3f, 71.98f, CourtY - 0.5f, CourtTop);
        Wall(GateCourt, 40.02f, 71.98f, 40.32f, CourtSouth, CourtY - 0.5f, CourtTop);
        b.Scenery("wall.between.top", GateCourt, new Vector3(27.65f, CourtTop - 0.01f, 72f), new Vector3(28.05f, CourtTop + CopingHigh, CourtSouth), "marble_wall", 1.6f);

        // The middle terrace's south wall, either side of the head of the steps.
        Wall(Middle, -0.3f, MiddleSouth + WallClear, 3.6f, MiddleSouth + WallClear + WallThick, MiddleY - 0.5f, VillaY);
        Wall(Middle, 8.4f, MiddleSouth + WallClear, 40.3f, MiddleSouth + WallClear + WallThick, MiddleY - 0.5f, VillaY);

        // Beds behind the walls that are looked over: solid ground, where there was a drop with nothing at the bottom.
        void Bed(string room, float x0, float z0, float x1, float z1, float ground)
        {
            string id = $"bed.{++count}";
            b.Scenery(id, room, new Vector3(x0, SeaY - 1f, z0), new Vector3(x1, ground - bank, z1), "sandstone_blocks", 3f);
            b.Scenery(id + ".top", room, new Vector3(x0, ground - bank, z0), new Vector3(x1, ground - 0.04f, z1), "lawn", 3f);
        }

        Bed(GateCourt, 36.34f, CourtSouth + 0.33f, 40.3f, GardenNorth - 0.02f, CourtY);
        Bed(Upper, -0.3f, UpperSouth + 0.02f, 5.26f, MiddleNorth - 0.02f, VillaY);
        Bed(Upper, 34.74f, UpperSouth + 0.02f, 40.3f, MiddleNorth - 0.02f, VillaY);
    }

    /// <summary>
    /// The generator house from outside: four walls and a roof round the room, and none of them in it. It was two solid blocks, which filled
    /// the room as soon as its door was open. Gavin, 30 Dec 2026: "when i went into the power room on terraces it glitched out, lookd like
    /// wall clips".
    /// </summary>
    private static void BuildGeneratorHouse(LevelBuilder b)
    {
        const float roof = MiddleY + 3.6f, foot = SeaY - 1f, ground = MiddleY - 0.02f;
        void Side(string id, float x0, float z0, float x1, float z1, float y0, float y1, string texture = "sandstone_blocks") =>
            b.Scenery($"plant.{id}", Middle, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, 3f);

        Side("ground", 40.32f, 43.7f, 51.3f, 54.3f, foot, ground);
        Side("west.n", 40.02f, 43.7f, 40.28f, 48.23f, ground, roof);
        Side("west.s", 40.02f, 49.77f, 40.28f, 54.3f, ground, roof);
        Side("west.lintel", 40.02f, 48.23f, 40.28f, 49.77f, MiddleY + 2.32f, roof);
        Side("north", 40.28f, 43.7f, 51.3f, 43.98f, ground, roof);
        Side("south", 40.28f, 54.02f, 51.3f, 54.3f, ground, roof);
        Side("east", 51.02f, 43.98f, 51.3f, 54.02f, ground, roof);
        Side("roof", 39.8f, 43.5f, 51.5f, 54.5f, roof, roof + 0.25f, "marble_wall");
        Side("chimney", 47f, 45f, 48f, 46f, roof + 0.25f, roof + 2.4f);
    }
}
