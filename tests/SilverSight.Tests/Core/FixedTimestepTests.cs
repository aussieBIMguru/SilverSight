using SilverSight.Sim.Core;

namespace SilverSight.Tests.Core;

/// <summary>The fixed-step clock that drives the simulation.</summary>
public sealed class FixedTimestepTests
{
    [Fact]
    public void Advance_WithLessThanAStep_RunsNothing()
    {
        var clock = new FixedTimestep(60);

        Assert.Equal(0, clock.Advance(0.5 / 60));
    }

    [Fact]
    public void Advance_CarriesTheRemainderForward()
    {
        var clock = new FixedTimestep(60);
        clock.Advance(0.75 / 60);

        Assert.Equal(1, clock.Advance(0.5 / 60));
        Assert.Equal(0.25, clock.Alpha, 6);
    }

    [Fact]
    public void Advance_AfterAHitch_CapsTheStepsAndDropsTheBacklog()
    {
        var clock = new FixedTimestep(60, maxStepsPerFrame: 5);

        Assert.Equal(5, clock.Advance(1.0));
        Assert.Equal(0, clock.Advance(0));
    }

    [Fact]
    public void Advance_WithNegativeTime_IsIgnored()
    {
        var clock = new FixedTimestep(60);

        Assert.Equal(0, clock.Advance(-1.0));
        Assert.Equal(0.0, clock.Alpha);
    }
}
