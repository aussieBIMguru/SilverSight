using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The servants' ways behind Varrick's dining room (R34). Gavin's Corvane is "always moving, never in the
// open": so there has to be somewhere that is not the open for him to move in. Behind the room's far
// wall a passage runs round the back of the lift from one aisle to the other, with a baize door into
// each aisle and a back stair up to the far end of each gallery. He changes side and floor by it and is
// not seen doing it; a player who follows him in has him in a passage two metres wide. It is also the
// way he leaves by, if he is let.
public static partial class Lair
{
    /// <summary>The passage round the back of the lift, and the way into it from each side (<see cref="ServiceWay"/>).</summary>
    public const string ServiceBack = "service.back";

    /// <summary>The id of the servants' passage behind one aisle: "n" or "s".</summary>
    public static string ServiceWay(string side) => $"service.{side}";

    /// <summary>The baize doors from the aisles into the servants' passage, as points in plan on their doorways.</summary>
    public static readonly Vector2 BaizeNorth = new(DiningX1 + Wall / 2f, DiningZ0 - 1.35f), BaizeSouth = new(DiningX1 + Wall / 2f, DiningZ1 + 1.35f);

    /// <summary>How high and how thick the galleries' balustrades are: a man stood at one shows from the chest up.</summary>
    public const float BalustradeHeight = 0.9f, BalustradeDepth = 0.2f;

    /// <summary>How wide the passage is behind each walled length of a gallery, in metres.</summary>
    public const float GalleryPassage = 1.3f;

    private const float ServiceX0 = DiningX1 + Wall, ServiceHead = 2.8f, BackStairWidth = 1.1f, BackStairTread = 0.3f;
    private const int BackStairSteps = 17;

    /// <summary>Where the passage behind the lift begins and ends, west to east: the back stairs come down into its ends.</summary>
    private const float BackX0 = ServiceX0 + 0.3f + BackStairSteps * BackStairTread, BackX1 = BackX0 + 2f;

    private static readonly RoomLook ServiceLook = new("concrete_wall", "floor_planks", "ceiling_panels");
    private static readonly DoorDef Baize = new(DoorKind.Swing, "door_baize", OpenSeconds: 0.5f);

    /// <summary>Behind the green baize: bare, dim, and no carpet.</summary>
    private static RoomDef InService(RoomDef room) => room with { Ambient = new Vector3(0.2f, 0.185f, 0.17f), Fog = Indoors, TextureMetres = 3f, Hum = 0.25f };

    /// <summary>
    /// One side's servants' way: a short passage behind the aisle's far end, the baize door into it, and
    /// a back stair along its outer wall up to the far end of that side's gallery.
    /// </summary>
    /// <param name="b">The level.</param>
    /// <param name="side">"n" or "s".</param>
    /// <param name="north">Whether this is the north side.</param>
    /// <param name="aisle">The aisle the baize door opens off.</param>
    /// <param name="galleryEnd">The last length of the gallery over it.</param>
    private static void BuildServiceWay(LevelBuilder b, string side, bool north, string aisle, string galleryEnd)
    {
        // The strip the aisle and gallery are in, carried on east: the stair against its outer wall, the passage inside it.
        float outer = north ? DiningZ0 - StripDepth : DiningZ1 + StripDepth, inner = north ? DiningZ0 - Wall : DiningZ1 + Wall;
        float stairZ0 = north ? outer : outer - BackStairWidth, stairZ1 = stairZ0 + BackStairWidth;
        float wayZ0 = north ? stairZ1 : inner, wayZ1 = north ? inner : stairZ0;
        string way = b.Box(ServiceWay(side), ServiceX0, wayZ0, BackX0, wayZ1, FloorY, ServiceHead, ServiceLook, InService);
        b.Doorway(aisle, way, north ? BaizeNorth : BaizeSouth, 1.1f, 2.1f, Frame, Baize);
        b.Lamp($"service.{side}.lamp", way, new Vector3(287.4f, ServiceHead - 0.15f, (wayZ0 + wayZ1) / 2f), WorkLamp * 0.6f, 7f);

        // The back stair: from the end of the passage behind the lift, west and up, to a door in the
        // gallery's end wall. It comes down straight into that passage: a man off its bottom step has
        // two paces ahead of him before he need turn. (A stair that ended in a foot with the way on at
        // its side sent him round the corner and back up the bottom step, for good.)
        IReadOnlyList<string> up = b.Steps($"backstair.{side}", new Vector2(BackX0, stairZ0), -Vector2.UnitX, Vector2.UnitY, BackStairWidth, BackStairSteps, BackStairTread, FloorY, GalleryY / BackStairSteps, DiningHead, ServiceLook, InService);
        b.Doorway(up[^1], galleryEnd, new Vector2(DiningX1 + 0.15f, (stairZ0 + stairZ1) / 2f), 0.9f, 2.1f, Frame);
        b.Lamp($"backstair.{side}.lamp", up[8], new Vector3(BackX0 - 8.5f * BackStairTread, DiningHead - 0.15f, (stairZ0 + stairZ1) / 2f), WorkLamp * 0.5f, 7f);
    }

    /// <summary>The passage round behind the lift: it joins the two sides, and both back stairs come down into it.</summary>
    private static void BuildServiceBack(LevelBuilder b)
    {
        string back = b.Box(ServiceBack, BackX0, DiningZ0 - StripDepth, BackX1, DiningZ1 + StripDepth, FloorY, ServiceHead, ServiceLook, InService);
        foreach (string side in (string[])["n", "s"])
        {
            b.Link(ServiceWay(side), back);
            b.Link($"backstair.{side}.1", back);
        }

        b.Lamp("service.back.lamp", back, new Vector3(BackX0 + 1f, ServiceHead - 0.15f, 8f), WorkLamp * 0.6f, 8f);
    }
}
