using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

// The parapet high on the keep's face, which ESCAPE only looks up at, and the air between it and the walls: a shot goes from room to room, so
// what it goes through has to be rooms. Nobody is ever in any of them.
public static partial class Rescue
{
    /// <summary>The parapet, and the middle of it, further out, which all three walls are seen from.</summary>
    public const string Parapet = "parapet", Nest = "parapet.nest";

    /// <summary>The bottom of the air, just under the snow the yard is drawn with.</summary>
    private const float AirY = YardY - 0.4f;

    private static readonly string[] Air = ["air.north", "air.near.north", "air.near.south", "air.south", "air.yard", "air.east"];

    /// <summary>How far off a man on the walls is still seen from up here, in metres: ESCAPE's snow is thick because whoever is in it is on foot. First guesses.</summary>
    private const float ClearFrom = 26f, ClearTo = 150f;

    private static void BuildParapet(LevelBuilder b)
    {
        const float top = KeepTop, wall = WallY;
        Func<RoomDef, RoomDef> clear = room => Outside(room) with { Fog = new FogDef(SnowAir, ClearFrom, ClearTo), RailHeight = 0.02f, RailTexture = "wall_ashlar", SeenFromAbove = true };
        b.Box(Parapet, 53.3f, ParapetNorth, ParapetX, ParapetSouth, NestY, top, Rampart, clear);
        b.Box(Nest, ParapetX, NestNorth, NestX, NestSouth, NestY, top, Rampart, clear);
        b.Link(Parapet, Nest);
        b.Doorway(KeepHead, Parapet, new Vector2(53.1f, 18f), 1.6f, 2.4f, Frame, Oak);

        // Along the keep's face its walls go up as high as the keep does; out over the yard they stop at the walls' own floor.
        b.Box(Air[0], 53.3f, 9f, NestX, ParapetNorth, AirY, top, Rampart, clear);
        b.Box(Air[1], ParapetX, ParapetNorth, NestX, NestNorth, AirY, top, Rampart, clear);
        b.Box(Air[2], ParapetX, NestSouth, NestX, ParapetSouth, AirY, top, Rampart, clear);
        b.Box(Air[3], 53.3f, ParapetSouth, NestX, 54.2f, AirY, top, Rampart, clear);
        b.Box(Air[4], NestX, 9f, 93.3f, 54.2f, AirY, wall, Rampart, clear);
        b.Box(Air[5], 93.3f, 11.8f, 95.8f, 51.8f, AirY, wall, Rampart, clear);
        foreach ((string from, string to) in ((string, string)[])
            [
                (Parapet, Air[0]), (Parapet, Air[1]), (Parapet, Air[2]), (Parapet, Air[3]), (Nest, Air[1]), (Nest, Air[2]), (Nest, Air[4]),
                (Air[0], Air[1]), (Air[0], Air[4]), (Air[1], Air[4]), (Air[2], Air[3]), (Air[2], Air[4]), (Air[3], Air[4]), (Air[4], Air[5]),
                (Air[0], WallNorth), (Air[4], WallNorth), (Air[3], WallSouth), (Air[4], WallSouth), (Air[5], WallEast),
            ])
        {
            b.Link(from, to, fence: true);
        }

        foreach (string walk in Walls)
        {
            b.Change(walk, room => room with { Fog = new FogDef(SnowAir, ClearFrom, ClearTo), SeenFromAbove = true });
        }
    }
}
