using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Tests.Rendering;

/// <summary>R1's simple baked light: ambient plus lamps with fall-off and facing.</summary>
public sealed class LampLightTests
{
    private static readonly Color Ambient = new(40, 40, 40);
    private static readonly Lamp[] OneLamp = [new(new Vector3(0, 3, 0), Color.White, Radius: 6f)];

    [Fact]
    public void NoLampsInReach_GivesAmbient()
    {
        Color light = LampLight.At(new Vector3(100, 0, 0), Vector3.UnitY, Ambient, OneLamp);

        Assert.Equal(Ambient, light);
    }

    [Fact]
    public void Light_FadesWithDistance()
    {
        Color near = LampLight.At(new Vector3(0, 2, 0), Vector3.UnitY, Ambient, OneLamp);
        Color far = LampLight.At(new Vector3(0, -1, 0), Vector3.UnitY, Ambient, OneLamp);

        Assert.True(near.R > far.R);
        Assert.True(far.R > Ambient.R);
    }

    [Fact]
    public void SurfaceFacingAway_GetsOnlyAmbient()
    {
        Color light = LampLight.At(new Vector3(0, 0, 0), -Vector3.UnitY, Ambient, OneLamp);

        Assert.Equal(Ambient, light);
    }

    [Fact]
    public void ManyBrightLamps_ClampToWhite()
    {
        Lamp[] lamps = [.. Enumerable.Repeat(new Lamp(new Vector3(0, 1, 0), Color.White, 10f), 5)];

        Assert.Equal(Color.White, LampLight.At(Vector3.Zero, Vector3.UnitY, Ambient, lamps));
    }
}
