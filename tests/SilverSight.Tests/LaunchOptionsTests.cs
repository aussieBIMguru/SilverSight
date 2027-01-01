using System.Numerics;

namespace SilverSight.Tests;

/// <summary>Command-line arguments: opening straight to a view and smoke runs.</summary>
public sealed class LaunchOptionsTests
{
    [Fact]
    public void NoArguments_GivesDefaults()
    {
        LaunchOptions options = LaunchOptions.Parse([]);

        Assert.Null(options.SmokePath);
        Assert.Null(options.View);
        Assert.False(options.FourByThree);
        Assert.Empty(options.Warnings);
    }

    [Fact]
    public void Smoke_TakesAnOptionalPath()
    {
        Assert.Equal("out.png", LaunchOptions.Parse(["--smoke", "out.png"]).SmokePath);
        Assert.Equal("smoke.png", LaunchOptions.Parse(["--smoke", "--4x3"]).SmokePath);
    }

    [Fact]
    public void Tap_TakesButtonsAndAMoment_AndAWarningWithout()
    {
        LaunchOptions options = LaunchOptions.Parse(["--tap", "fire,aim@1.5"]);
        Assert.Equal((SilverSight.Sim.Input.CommandButtons.Fire | SilverSight.Sim.Input.CommandButtons.Aim, 1.5f), (options.Tap, options.TapAt));
        Assert.Empty(options.Warnings);

        LaunchOptions thrice = LaunchOptions.Parse(["--tap", "fire@1x3", "--still"]);
        Assert.True(thrice.Still && !options.Still);
        Assert.Empty(thrice.Warnings);
        Assert.Equal([false, true, false, true, true, false],
            new[] { 0.9, 1.05, 1.4, 1.75, 2.45, 3.15 }.Select(at => thrice.Tapping(at, 0.1f)));

        Assert.Single(LaunchOptions.Parse(["--tap", "fire"]).Warnings);
        Assert.Equal(SilverSight.Sim.Input.CommandButtons.None, LaunchOptions.Parse([]).Tap);
    }

    [Fact]
    public void Hold_TakesButtons_AndAMomentToStartIfGivenOne()
    {
        LaunchOptions options = LaunchOptions.Parse(["--hold", "use@54.2"]);
        Assert.Equal((SilverSight.Sim.Input.CommandButtons.Use, 54.2f), (options.Hold, options.HoldFrom));
        Assert.Empty(options.Warnings);
        options = LaunchOptions.Parse(["--hold", "fire,aim"]);
        Assert.Equal((SilverSight.Sim.Input.CommandButtons.Fire | SilverSight.Sim.Input.CommandButtons.Aim, 0f), (options.Hold, options.HoldFrom));
        Assert.Single(LaunchOptions.Parse(["--hold", "use@soon"]).Warnings);
        Assert.Equal(SilverSight.Sim.Input.CommandButtons.None, LaunchOptions.Parse(["--hold", "use@-1"]).Hold);
    }

    [Fact]
    public void View_ReadsPositionAndDegrees_InAnyCulture()
    {
        LaunchOptions options = LaunchOptions.Parse(["--view", "0,1.6,-9.5,180,-10"]);

        Assert.Equal(new ViewPlacement(new Vector3(0f, 1.6f, -9.5f), 180f, -10f), options.View);
    }

    [Theory]
    [InlineData("1,2,3")]
    [InlineData("a,b,c,d,e")]
    public void View_Malformed_IsSkippedWithAWarning(string value)
    {
        LaunchOptions options = LaunchOptions.Parse(["--view", value]);

        Assert.Null(options.View);
        Assert.Single(options.Warnings);
    }

    [Fact]
    public void AtAndWorked_SetAMissionPartWayThrough()
    {
        LaunchOptions options = LaunchOptions.Parse(["--at", "2,0,3,90,-5", "--worked", "terminal.3, terminal.2"]);

        Assert.Equal(new ViewPlacement(new Vector3(2f, 0f, 3f), 90f, -5f), options.At);
        Assert.Equal(["terminal.3", "terminal.2"], options.Worked);
        Assert.Equal(2, LaunchOptions.Parse(["--at", "1,2", "--worked"]).Warnings.Count);
    }

    [Fact]
    public void Drop_NamesGunsToLayOnTheFloor()
    {
        Assert.Equal(["krieg", "crimson8"], LaunchOptions.Parse(["--drop", "krieg, crimson8"]).Drop);
        Assert.Single(LaunchOptions.Parse(["--drop"]).Warnings);
    }

    [Fact]
    public void FourByThree_IsAFlag()
    {
        Assert.True(LaunchOptions.Parse(["--4x3"]).FourByThree);
    }

    [Fact]
    public void Bay_NamesATestBay_AndNeedsAName()
    {
        Assert.Equal("move", LaunchOptions.Parse(["--bay", "move"]).Bay);

        LaunchOptions missing = LaunchOptions.Parse(["--bay", "--map"]);
        Assert.Null(missing.Bay);
        Assert.True(missing.MapLines);
        Assert.Single(missing.Warnings);
    }

    [Fact]
    public void View_AcceptsANegativeFirstNumber()
    {
        Assert.NotNull(LaunchOptions.Parse(["--view", "-11,1.6,1.5,-10,-5"]).View);
    }

    [Fact]
    public void Break_TakesAListOfLampIds_Flash_IsAFlag_AndTime_IsSeconds()
    {
        LaunchOptions options = LaunchOptions.Parse(["--break", "a.1, b.2", "--flash", "--time", "2.5"]);

        Assert.Equal(["a.1", "b.2"], options.BreakLamps);
        Assert.True(options.Flash);
        Assert.Equal(2.5f, options.StartSeconds);
        Assert.Empty(options.Warnings);
    }

    [Theory]
    [InlineData("--time", "soon")]
    [InlineData("--time", "9999")]
    public void Time_Malformed_IsSkippedWithAWarning(string name, string value)
    {
        LaunchOptions options = LaunchOptions.Parse([name, value]);

        Assert.Equal(0f, options.StartSeconds);
        Assert.Single(options.Warnings);
    }

    [Fact]
    public void MapAndDoorsOpen_AreFlags()
    {
        LaunchOptions options = LaunchOptions.Parse(["--map", "--doors-open"]);

        Assert.True(options.MapLines);
        Assert.True(options.DoorsOpen);
    }
}
