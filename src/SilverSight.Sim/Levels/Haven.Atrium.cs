using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The well, the turn of landings and stairs round it, the lowest chamber at its foot with the three booths, and the residences.
public static partial class Haven
{
    /// <summary>
    /// The top, the first side down, and the three other sides, which are shuttered until the way out is up them. Where a terrace looks into
    /// the well the well's edge is a length of its own, for an edge of a room can hold one opening and no more.
    /// </summary>
    private static void BuildAtrium(LevelBuilder b)
    {
        b.Room(Clean(new RoomDef
        {
            Id = Well,
            Outline =
            [
                new(-In, -In), new(-3f, -In), new(1.5f, -In), new(In, -In), new(In, -7.5f), new(In, 1.5f), new(In, In),
                new(5f, In), new(-1.5f, In), new(-In, In), new(-In, 5f), new(-In, -1.5f),
            ],
            FloorY = Bottom, CeilingY = Dome, Look = new RoomLook("lab_panel", "floor_marble", "lab_ceiling"),
        }) with { LightCell = 2f, TextureMetres = 3.5f, Echo = 0.7f, Ambient = new Vector3(0.4f, 0.4f, 0.42f), Fog = new FogDef(new Vector3(0.34f, 0.36f, 0.38f), 40f, 160f) });

        b.Box(Lock, 17.3f, -16f, 29f, -8f, 0f, 4f, Stone, room => Rough(room) with { Ambient = new Vector3(0.3f, 0.3f, 0.33f) });
        b.Box(Lobby, In, -Out, Out, -7.5f, 0f, High, White, Clean);
        b.Doorway(Lock, Lobby, new Vector2(17.15f, -12f), 3f, 2.6f, Frame, Slides);

        // East: open from the start.
        b.Box(TerraceEast, In, -7.5f, Out, 1.5f, 0f, High, White, Clean);
        b.Link(Lobby, TerraceEast);
        b.Link(TerraceEast, Well, fence: true);
        Corner(b, CornerOne, In, In, First);
        Flight(b, "flight.e", TerraceEast, CornerOne, new Vector2(In, 1.5f), Vector2.UnitY, Vector2.UnitX, 0f);

        // South: behind a shutter at its top.
        b.Box(TerraceSouthEnd, 5f, In, In, Out, First, First + High, White, Clean);
        b.Box(TerraceSouth, -1.5f, In, 5f, Out, First, First + High, White, Clean);
        b.Link(CornerOne, TerraceSouthEnd, Shutter);
        b.Link(TerraceSouthEnd, TerraceSouth);
        b.Link(TerraceSouth, Well, fence: true);
        Corner(b, CornerTwo, -Out, In, Second);
        Flight(b, "flight.s", TerraceSouth, CornerTwo, new Vector2(-1.5f, In), -Vector2.UnitX, Vector2.UnitY, First);

        // West: a gallery that is always open and goes nowhere any more.
        b.Box(TerraceWestEnd, -Out, 5f, -In, In, Second, Second + High, White, Clean);
        b.Box(TerraceWest, -Out, -1.5f, -In, 5f, Second, Second + High, White, Clean);
        b.Link(CornerTwo, TerraceWestEnd);
        b.Link(TerraceWestEnd, TerraceWest);
        b.Link(TerraceWest, Well, fence: true);
        Corner(b, CornerThree, -Out, -Out, Third);

        // North: behind the other shutter.
        b.Box(TerraceNorth, -In, -Out, -3f, -In, Third, Third + High, White, Clean);
        b.Box(TerraceNorthEnd, -3f, -Out, 1.5f, -In, Third, Third + High, White, Clean);
        b.Link(CornerThree, TerraceNorth, Shutter);
        b.Link(TerraceNorth, TerraceNorthEnd);
        b.Link(TerraceNorth, Well, fence: true);
        Corner(b, CornerFour, In, -Out, Bottom);
        Flight(b, "flight.n", TerraceNorthEnd, CornerFour, new Vector2(1.5f, -Out), Vector2.UnitX, Vector2.UnitY, Third);
    }

    private static void Corner(LevelBuilder b, string id, float x0, float z0, float y) => b.Box(id, x0, z0, x0 + Out - In, z0 + Out - In, y, y + High, White, Clean);

    /// <summary>A storey of steps down from the end of a terrace to a corner, as wide as both.</summary>
    private static void Flight(LevelBuilder b, string id, string top, string foot, Vector2 corner, Vector2 along, Vector2 across, float fromY)
    {
        IReadOnlyList<string> steps = b.Steps(id, corner, along, across, Out - In, Risers, Tread, fromY, -Rise, fromY + High, White, Clean);
        b.Link(top, steps[0]);
        b.Link(steps[^1], foot);
        for (int i = 0; i < 2; i++)
        {
            int step = 8 + i * 18;
            Vector2 at = corner + along * (step * Tread) + across * ((Out - In) / 2f);
            b.Lamp($"{id}.lamp.{i + 1}", steps[step], new Vector3(at.X, fromY + High - 0.12f, at.Y), DayLamp, 10f);
        }
    }

    /// <summary>
    /// What is round the well's floor: the way in from the last corner, a booth on each of the other three sides behind a blast door, the
    /// passage that joins the booths behind their glass, and three rooms that men come in from.
    /// </summary>
    private static void BuildLowestChamber(LevelBuilder b)
    {
        const float top = Bottom + High, wall = 0.3f, near = In + wall, back = 15.2f, far = 17.2f;
        b.Box(Foot, In, -In, Out, -7.5f, Bottom, top, White, Clean);
        b.Link(CornerFour, Foot);
        b.Link(Foot, Well, Hazard with { StartsOpen = true, Locked = false }, head: Bottom + 3.2f);

        // The booths: the first two have armoured glass across them, with him behind it. The third has him this side of it.
        RoomLook booth = new("metal_panel", "floor_tiles", "ceiling_panels");
        RoomDef Dim(RoomDef room) => Clean(room) with { Ambient = new Vector3(0.3f, 0.31f, 0.35f), RailHeight = 2.9f };
        b.Box(BoothOne, near, 2f, back, 11.4f, Bottom, top, booth, Dim);
        b.Box(BoothTwo, -11.4f, near, -2f, back, Bottom, top, booth, Dim);
        b.Box(BoothThree, -far, -11.4f, -near, -2f, Bottom, top, booth, Dim);
        b.Box(RunEast, back, 2f, far, back, Bottom, top, Raw, Dim);
        b.Box(RunSouth, -far, back, far, far, Bottom, top, Raw, Dim);
        b.Box(RunWest, -far, -2f, -back, back, Bottom, top, Raw, Dim);
        b.Link(BoothOne, RunEast, fence: true);
        b.Link(BoothTwo, RunSouth, fence: true);
        b.Link(RunEast, RunSouth);
        b.Link(RunSouth, RunWest);
        b.Link(RunWest, BoothThree);
        string[] booths = [BoothOne, BoothTwo, BoothThree];
        for (int i = 0; i < booths.Length; i++)
        {
            // The first stands open: it is where he is waiting.
            b.Doorway(Well, booths[i], BlastDoors[i], 3.4f, 2.9f, Frame, Hazard with { OpenSeconds = 2.2f, StartsOpen = i == 0, Locked = i > 0 });
        }

        b.Box(ReadyNorth, -2.8f, -16.8f, 1.3f, -near, Bottom, top, Raw, Rough);
        b.Box(ReadySouth, 5.2f, near, 11.8f, back - wall, Bottom, top, Raw, Rough);
        b.Box(ReadyWest, -back + wall, 5.2f, -near, 11.8f, Bottom, top, Raw, Rough);
        b.Doorway(Well, ReadyNorth, new Vector2(-0.75f, -In - wall / 2f), 1.5f, 2.3f, Frame, Slides);
        b.Doorway(Well, ReadySouth, new Vector2(8.5f, In + wall / 2f), 1.5f, 2.3f, Frame, Slides);
        b.Doorway(Well, ReadyWest, new Vector2(-In - wall / 2f, 8.5f), 1.5f, 2.3f, Frame, Slides);
    }

    /// <summary>
    /// Where the few were to live. The upper room is off the second corridor and open to anybody; its stair down, and the lower room's door,
    /// are shut until the west side of the turn has gone and there is no other way up.
    /// </summary>
    private static void BuildResidences(LevelBuilder b)
    {
        b.Box(ResidenceLow, -32f, -12.2f, -20f, -5f, Third, Third + High, Warm, Clean);
        b.Box(ResidenceHigh, -32f, 5.5f, -20f, 12.2f, Second, Second + High, Warm, Clean);
        IReadOnlyList<string> up = b.Steps("home.stair", new Vector2(-27.5f, -5f), Vector2.UnitY, Vector2.UnitX, 3f, Risers, Tread, Third, Rise, Second + High, Warm, Clean);
        b.Link(ResidenceLow, up[0]);
        b.Link(up[^1], ResidenceHigh, Shutter);
        b.Lamp("home.stair.lamp", up[17], new Vector3(-26f, Second + 1.4f, 0.4f), WarmLamp, 11f);
    }
}
