using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is out this morning: thirty people on their way to work, about ten in any one place. Some walk a
// beat between two points; the rest wait for a tram, buy a paper or stand and talk.
public static partial class Streets
{
    private const float FaceNorth = 0f, FaceEast = -90f, FaceSouth = 180f, FaceWest = 90f;

    /// <summary>Someone standing about: where, which way they face, and what they wear. A room for whoever is indoors.</summary>
    private static readonly (string Id, float X, float Z, float Yaw, string Outfit, string? Room)[] Standing =
    [
        ("street.wait.1", 37f, 13.4f, FaceNorth, "traveller", null), ("street.wait.2", 39f, 13.2f, FaceNorth, "coat_woman", null), ("street.wait.3", 40.6f, 13.6f, FaceWest, "traveller_woman", null),
        ("street.paper", 24.9f, 15.2f, FaceWest, "coat_man", null), ("street.shop", 50f, 7.2f, FaceSouth, "traveller_woman", null),
        ("arcade.window", 48.7f, 33f, FaceWest, "coat_woman", Arcade),
        ("market.buyer.1", 47f, 51.4f, FaceSouth, "traveller_woman", Market), ("market.seller.1", 47f, 55f, FaceNorth, "crew", Market), ("market.buyer.2", 56f, 56.4f, FaceSouth, "coat_man", Market),
        ("market.seller.2", 59f, 47.2f, FaceSouth, "traveller", Market), ("market.buyer.3", 41f, 50.4f, FaceNorth, "coat_woman", Market),
        ("square.wait.1", 75f, 84f, FaceWest, "traveller", null), ("square.wait.2", 75.2f, 86f, FaceWest, "traveller_woman", null), ("square.stall", 79.4f, 73.2f, FaceSouth, "crew_woman", null),
        ("square.buyer", 79.6f, 76.6f, FaceNorth, "coat_woman", null), ("square.talk.1", 104f, 92f, FaceEast, "guest", null), ("square.talk.2", 105.2f, 92f, FaceWest, "coat_man", null),
        ("park.ducks", 66f, 149f, FaceSouth, "coat_man", null), ("park.reader", 92f, 146f, FaceWest, "traveller", null), ("lane.door", 35.8f, 153f, FaceWest, "traveller_woman", null),
        ("cafe.guest", 45f, 154.4f, FaceNorth, "traveller", Cafe),
    ];

    /// <summary>Someone on their way: between two points and back.</summary>
    private static readonly (string Id, float X0, float Z0, float X1, float Z1, string Outfit, string? Room)[] Walking =
    [
        ("street.walk.1", 18f, 7.4f, 47f, 7.2f, "traveller", null), ("street.walk.2", 52f, 16f, 28f, 16.8f, "coat_woman", null), ("street.walk.3", 4f, 24f, 9f, 13f, "coat_man", null),
        ("arcade.walk", 49.4f, 21f, 52.6f, 41f, "traveller_woman", Arcade), ("market.walk", 38f, 46f, 63f, 46.4f, "traveller", Market),
        ("square.walk.1", 66f, 96f, 95f, 100f, "coat_woman", null), ("square.walk.2", 104f, 78f, 112f, 97f, "traveller", null),
        ("park.walk.1", 98f, 128f, 108f, 148f, "coat_woman", null), ("park.walk.2", 72f, 140f, 79f, 152f, "traveller", null), ("lane.walk", 50f, 159.6f, 38f, 159.4f, "coat_man", null),
    ];

    private static void BuildCrowd(City c)
    {
        LevelBuilder b = c.Builder;
        foreach ((string id, float x, float z, float yaw, string outfit, string? room) in Standing)
        {
            string where = room ?? c.Ground(x, z, id);
            if (where.Length > 0)
            {
                b.Person(id, where, new Vector3(x, 0f, z), yaw, outfit, FigureRole.Civilian, follows: false);
            }
        }

        foreach ((string id, float x0, float z0, float x1, float z1, string outfit, string? room) in Walking)
        {
            string near = room ?? c.Ground(x0, z0, id), far = room ?? c.Ground(x1, z1, id);
            if (near.Length > 0 && far.Length > 0)
            {
                b.Pad(id + ".a", near, new Vector3(x0, 0f, z0), FaceNorth);
                b.Pad(id + ".b", far, new Vector3(x1, 0f, z1), FaceSouth);
                b.Stroller(id, near, new Vector3(x0, 0f, z0), FaceNorth, outfit, id + ".a", id + ".b");
            }
        }
    }
}
