using Microsoft.Xna.Framework;
using SilverSight.Game.Rendering;

namespace SilverSight.Tests.Rendering;

/// <summary>The speedboat's own model, which RETREAT and FORTRESS share.</summary>
public sealed class SpeedboatModelTests
{
    /// <summary>
    /// Where one length of the side ends the next begins, at the same corners. Skewed plates left a stair of slats up the bow (Gavin, 30 Dec
    /// 2026: "the speedboat is garbled on the front"). Four heights to a rib, port and starboard.
    /// </summary>
    [Theory]
    [InlineData(-2.5f)]
    [InlineData(-1.5f)]
    [InlineData(-0.2f)]
    [InlineData(1.4f)]
    public void TheHullsPlates_MeetAtEveryRib(float rib)
    {
        VehicleModel boat = SpeedboatView.Boat();
        HashSet<Vector3> corners =
        [
            .. boat.In("jacket_white").Vertices.Select(vertex => vertex.Position).Where(at => MathF.Abs(at.Z - rib) < 0.001f)
                .Select(at => new Vector3(MathF.Round(at.X, 3), MathF.Round(at.Y, 3), rib)),
        ];
        Assert.Equal(8, corners.Count);
    }
}
