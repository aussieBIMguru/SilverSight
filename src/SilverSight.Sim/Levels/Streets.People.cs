using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is out this morning: thirty people on their way to work, about ten in any one place. Some walk a
// beat between two points; the rest wait for a bus, buy a paper or stand and talk.
public static partial class Streets
{
    private const float FaceNorth = 0f, FaceEast = -90f, FaceSouth = 180f, FaceWest = 90f;

    /// <summary>Someone standing about: where, which way they face, and what they wear. A room for whoever is indoors.</summary>
    private static readonly (string Id, float X, float Z, float Yaw, string Outfit, string? Room)[] Standing =
    [
        ("street.wait.1", 37f, 10f, FaceNorth, "commuter_rust", null), ("street.wait.2", 39f, 10.2f, FaceNorth, "commuter_sky", null),
        ("street.paper", 24.9f, 15.2f, FaceWest, "commuter_mac", null),
        ("arcade.window", 48.7f, 33f, FaceWest, "commuter_sky", Arcade),
        ("market.buyer.1", 47f, 51.4f, FaceSouth, "commuter_berry", Market), ("market.seller.1", 47f, 55f, FaceNorth, "crew", Market), ("market.buyer.2", 56f, 56.4f, FaceSouth, "commuter_mac", Market),
        ("market.seller.2", 59f, 47.2f, FaceSouth, "commuter_rust", Market), ("market.buyer.3", 41f, 50.4f, FaceNorth, "commuter_sky", Market),
        ("square.wait.1", 75f, 84f, FaceWest, "commuter_rust", null), ("square.wait.2", 75.2f, 86f, FaceWest, "commuter_berry", null), ("square.stall", 79.4f, 73.2f, FaceSouth, "crew_woman", null),
        ("square.buyer", 79.6f, 76.6f, FaceNorth, "commuter_sky", null), ("square.talk.1", 104f, 92f, FaceEast, "commuter_mac", null), ("square.talk.2", 105.2f, 92f, FaceWest, "commuter_mac", null),
        ("park.ducks", 66f, 149f, FaceSouth, "commuter_mac", null), ("park.reader", 92f, 146f, FaceWest, "commuter_rust", null), ("lane.door", 35.8f, 153f, FaceWest, "commuter_berry", null),
        ("cafe.guest", 45f, 154.4f, FaceNorth, "commuter_rust", Cafe),
    ];

    /// <summary>Someone on their way: between two points and back.</summary>
    private static readonly (string Id, float X0, float Z0, float X1, float Z1, string Outfit, string? Room)[] Walking =
    [
        ("street.walk.1", 18f, 9.4f, 47f, 9.6f, "commuter_rust", null), ("street.walk.2", 52f, 16f, 28f, 16.8f, "commuter_sky", null), ("street.walk.3", 4f, 24f, 9f, 13f, "commuter_mac", null),
        ("arcade.walk", 49.4f, 21f, 52.6f, 41f, "commuter_berry", Arcade), ("market.walk", 38f, 46f, 63f, 46.4f, "commuter_rust", Market),
        ("square.walk.1", 66f, 96f, 95f, 100f, "commuter_sky", null), ("square.walk.2", 98f, 73f, 112f, 97f, "commuter_rust", null),
        ("park.walk.1", 98f, 128f, 108f, 148f, "commuter_sky", null), ("park.walk.2", 72f, 140f, 79f, 152f, "commuter_rust", null), ("lane.walk", 50f, 159.6f, 38f, 159.4f, "commuter_mac", null),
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
