using SilverSight.Engine.Rendering;
using SilverSight.Game.Debug;

namespace SilverSight.Tests.Debug;

/// <summary>The picture and timing switches behind the debug keys, and the frame counters.</summary>
public sealed class DebugTogglesTests
{
    [Fact]
    public void CycleSceneRefresh_Goes60To30To20AndBack()
    {
        var toggles = new DebugToggles();
        List<int> seen = [toggles.SceneRefreshHz];
        for (int i = 0; i < 3; i++)
        {
            toggles.CycleSceneRefresh();
            seen.Add(toggles.SceneRefreshHz);
        }

        Assert.Equal([60, 30, 20, 60], seen);
    }

    [Fact]
    public void CycleSize_SwitchesBetween426And320Wide()
    {
        var toggles = new DebugToggles();
        Assert.Equal((426, 240), toggles.Resolution);

        toggles.CycleSize();
        Assert.Equal((320, 240), toggles.Resolution);

        toggles.CycleSize();
        Assert.Equal((426, 240), toggles.Resolution);
    }

    [Fact]
    public void LookToggles_EachFlipOnlyTheirOwnSwitch()
    {
        var toggles = new DebugToggles();

        toggles.ToggleFilter();
        Assert.Equal(WorldLook.Default with { ThreePointFilter = false }, toggles.Look);

        toggles.ToggleFilter();
        toggles.ToggleFog();
        Assert.Equal(WorldLook.Default with { FogEnabled = false }, toggles.Look);

        toggles.ToggleFog();
        toggles.ToggleDither();
        Assert.Equal(WorldLook.Default with { Dither = false }, toggles.Look);
    }

    [Fact]
    public void Defaults_AreTheIntendedLookWithTheOverlayShowing()
    {
        var toggles = new DebugToggles();

        Assert.Equal(WorldLook.Default, toggles.Look);
        Assert.False(toggles.Wireframe);
        Assert.True(toggles.OverlayVisible);
    }

    [Fact]
    public void FrameStats_At60Fps_Reports60StepsAndFrames()
    {
        var stats = new FrameStats();
        for (int i = 0; i < 30; i++)
        {
            stats.AddFrame(1.0 / 60.0, steps: 1, redrew: i % 3 == 0);
        }

        Assert.True(stats.Updated);
        Assert.Equal(60, stats.FramesPerSecond, 1);
        Assert.Equal(60, stats.StepsPerSecond, 1);
        Assert.Equal(20, stats.RedrawsPerSecond, 1);
    }

    [Fact]
    public void FrameStats_OnlyUpdatesOncePerWindow()
    {
        var stats = new FrameStats();

        stats.AddFrame(0.1, 6, true);

        Assert.False(stats.Updated);
        Assert.Equal(0, stats.FramesPerSecond);
    }
}
