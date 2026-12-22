namespace SilverSight.Tests;

/// <summary>The <c>--night</c> launch argument (R5 P0).</summary>
public sealed class NightOptionTests
{
    [Fact]
    public void Night_IsOffUnlessAskedFor()
    {
        Assert.False(LaunchOptions.Parse([]).Night);
        Assert.True(LaunchOptions.Parse(["--bay", "deck", "--night"]).Night);
        Assert.Empty(LaunchOptions.Parse(["--night"]).Warnings);
    }
}
