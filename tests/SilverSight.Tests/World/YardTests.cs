using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

/// <summary>The ground generator says so when it cannot do what it was asked.</summary>
public sealed class YardTests
{
    private static Yard Ground(LevelBuilder b) =>
        new(b, "ground", 0f, 0f, 60f, 60f, 0f, 3f, new RoomLook("concrete_wall", "concrete_floor", "concrete_floor"), room => room with { OpenSky = true });

    [Theory]
    [InlineData(6f, true)]
    [InlineData(-8f, true)]
    [InlineData(84f, true)]
    [InlineData(10f, false)]
    [InlineData(45f, false)]
    [InlineData(80f, false)]
    public void ABuildingTurnedFurtherOrLessThanTheGroundCanCut_IsReported_NotQuietlyStoodAtAnotherAngle(float yaw, bool reported)
    {
        // Fails without the report: VIENNA asked for 6, -8 and 4 degrees, got 10 for all three, and drew
        // each block's upper floors at the angle it had asked for.
        LevelBuilder b = new("yard-test");
        Yard yard = Ground(b);
        yard.Angled("house", new Vector2(30f, 30f), 12f, 8f, yaw, "concrete_wall");
        yard.Build();
        Assert.Equal(reported, yard.Problems.Any(problem => problem.Contains("'house' is turned", StringComparison.Ordinal)));
    }
}
