using System.Numerics;
using SilverSight.Game.Debug;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Debug;

/// <summary>The measured run (R10 P2): it goes round its views, throws away the warm-up, and says plainly whether the budget was kept.</summary>
public sealed class BenchRunTests
{
    private static readonly BenchView[] TwoViews = [new("one", Vector3.Zero, 0f, 0f), new("two", Vector3.UnitX, 90f, 0f)];

    private static BenchFrame Frame(double milliseconds, int triangles = 1000, int flat = 600) =>
        new(milliseconds, milliseconds * 0.1, milliseconds * 0.5, triangles, flat, 40, 0);

    [Fact]
    public void ItSpendsItsTimeAtEachView_ThenFinishes_AndThrowsAwayTheWarmUp()
    {
        BenchRun bench = new(TwoViews, secondsEach: 0.5);
        Assert.Equal("one", bench.View.Name);

        // The warm-up frames count for nothing, however slow they are.
        for (int i = 0; i < BenchRun.WarmUpFrames; i++)
        {
            bench.Add(Frame(400));
        }

        Assert.Equal(0, bench.ViewIndex);

        // Half a second of two-millisecond frames, and it moves on.
        for (int i = 0; i < 249; i++)
        {
            bench.Add(Frame(2));
        }

        Assert.Equal(0, bench.ViewIndex);
        bench.Add(Frame(2));
        Assert.Equal(1, bench.ViewIndex);
        Assert.Equal("two", bench.View.Name);
        Assert.False(bench.Finished);

        for (int i = 0; i < BenchRun.WarmUpFrames + 250; i++)
        {
            bench.Add(Frame(2));
        }

        Assert.True(bench.Finished);
        string report = bench.Report("a test");
        Assert.Contains("HELD: every view", report, StringComparison.Ordinal);
        Assert.Contains("IN BUDGET", report, StringComparison.Ordinal);
        Assert.DoesNotContain("400.00", report, StringComparison.Ordinal);
    }

    [Fact]
    public void ASlowView_OrOneOverItsTriangles_IsSaidSo()
    {
        BenchRun slow = new(TwoViews[..1], secondsEach: 0.2);
        for (int i = 0; i < BenchRun.WarmUpFrames + 20; i++)
        {
            slow.Add(Frame(25));
        }

        Assert.True(slow.Finished);
        Assert.Contains("NOT HELD", slow.Report("a test"), StringComparison.Ordinal);

        BenchRun heavy = new(TwoViews[..1], secondsEach: 0.2);
        for (int i = 0; i < BenchRun.WarmUpFrames + 200; i++)
        {
            heavy.Add(Frame(1, triangles: BenchRun.ShapeBudget + 700, flat: 600));
        }

        string report = heavy.Report("a test");
        Assert.Contains("OVER BUDGET", report, StringComparison.Ordinal);
        Assert.Contains("HELD: every view", report, StringComparison.Ordinal);
    }

    [Fact]
    public void AViewNeverMeasured_IsNotCalledHeld()
    {
        BenchRun bench = new(TwoViews, secondsEach: 1);

        Assert.Contains("not measured", bench.Report("a test"), StringComparison.Ordinal);
        Assert.Contains("NOT HELD", bench.Report("a test"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.5, 3.0)]
    [InlineData(1.0, 5.0)]
    [InlineData(0.25, 2.0)]
    public void APercentile_IsReadOffTheSortedTimes(double share, double expected) =>
        Assert.Equal(expected, BenchRun.Percentile([1.0, 2.0, 3.0, 4.0, 5.0], share), 6);

    [Fact]
    public void EveryRigView_IsInsideARoomOfTheRig()
    {
        Level level = Level.Build(HalcyonRig.Build(out _, RigGuards.All));

        Assert.All(BenchRun.RigViews, view => Assert.True(level.FindRoom(view.Eye) >= 0, $"'{view.Name}' is in no room"));
        Assert.Equal(BenchRun.RigViews.Count, BenchRun.RigViews.Select(view => view.Name).Distinct().Count());
    }

    [Fact]
    public void TheCommandLine_AsksForABench()
    {
        LaunchOptions plain = LaunchOptions.Parse(["--bay", "all"]);
        Assert.Null(plain.BenchPath);

        LaunchOptions bench = LaunchOptions.Parse(["--bench", "out/bench.txt", "--bench-seconds", "1.5", "--bay", "all"]);
        Assert.Equal("out/bench.txt", bench.BenchPath);
        Assert.Equal(1.5f, bench.BenchSeconds);
        Assert.Equal("all", bench.Bay);

        Assert.Equal("bench.txt", LaunchOptions.Parse(["--bench", "--night"]).BenchPath);
        Assert.NotEmpty(LaunchOptions.Parse(["--bench-seconds", "0"]).Warnings);
    }
}
