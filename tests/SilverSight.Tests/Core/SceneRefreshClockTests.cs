using SilverSight.Engine.Rendering;

namespace SilverSight.Tests.Core;

/// <summary>The clock that throttles 3D redraws for the choppy console look. Copied from PolyGunner.</summary>
public sealed class SceneRefreshClockTests
{
    [Fact]
    public void Tick_FirstCall_AlwaysRedraws()
    {
        var clock = new SceneRefreshClock();

        Assert.True(clock.Tick(0.0, 20));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    public void Tick_At60FpsDisplay_RedrawsAtRequestedRate(int refreshHz)
    {
        var clock = new SceneRefreshClock();
        clock.Tick(0.0, refreshHz);

        int redraws = Enumerable.Range(0, 60).Count(_ => clock.Tick(1.0 / 60.0, refreshHz));

        Assert.Equal(refreshHz, redraws);
    }

    [Fact]
    public void Tick_At60Hz_RedrawsEveryFrameEvenOnAFastDisplay()
    {
        var clock = new SceneRefreshClock();
        clock.Tick(0.0, 60);

        Assert.All(Enumerable.Range(0, 10), _ => Assert.True(clock.Tick(1.0 / 144.0, 60)));
    }

    [Fact]
    public void ForceRefresh_RedrawsOnNextTick()
    {
        var clock = new SceneRefreshClock();
        clock.Tick(0.0, 20);
        Assert.False(clock.Tick(0.001, 20));

        clock.ForceRefresh();

        Assert.True(clock.Tick(0.001, 20));
    }
}
