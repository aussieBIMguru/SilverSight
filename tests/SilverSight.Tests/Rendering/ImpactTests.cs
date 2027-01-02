using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using SilverSight.Tests.World;
using SilverSight.TextureGen;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>What a round throws off whatever it strikes (Gavin, 1 Jan 2027: "small/basic particles for bullet impact ... Water would be a bit different").</summary>
public sealed class ImpactTests
{
    /// <summary>A floor rang like a deck under the boots, and so did a plywood man (R69's review).</summary>
    [Theory]
    [InlineData("command_floor", SurfaceKind.Concrete)]
    [InlineData("clean_floor", SurfaceKind.Concrete)]
    [InlineData("target_worker", SurfaceKind.Wood)]
    public void WhatIsNotSteel_DoesNotSoundLikeIt(string texture, SurfaceKind surface)
    {
        Assert.Contains(TextureCatalog.All, spec => spec.Name == texture);
        Assert.Equal(surface, Surfaces.FromTexture(texture));
    }

    [Theory]
    [InlineData("metal_panel", ImpactLook.Sparks)]
    [InlineData("deck_plate", ImpactLook.Sparks)]
    [InlineData("concrete_wall", ImpactLook.Dust)]
    [InlineData("sandstone_blocks", ImpactLook.Dust)]
    [InlineData("wall_damask", ImpactLook.Dust)]
    [InlineData("notice_board", ImpactLook.Splinters)]
    [InlineData("notice_bell", ImpactLook.Dust)]
    [InlineData("shop_shut", ImpactLook.Dust)]
    [InlineData("crate_wood", ImpactLook.Splinters)]
    [InlineData("door_oak", ImpactLook.Splinters)]
    [InlineData("glass_dark", ImpactLook.Shards)]
    [InlineData("window_sea_glow", ImpactLook.Shards)]
    [InlineData("snow_fresh", ImpactLook.Snow)]
    [InlineData("ice_lake", ImpactLook.Snow)]
    [InlineData("quarry_ground", ImpactLook.Earth)]
    [InlineData("sandbags", ImpactLook.Earth)]
    [InlineData("hedge", ImpactLook.Leaves)]
    [InlineData("target_worker", ImpactLook.Splinters)]
    [InlineData("helmet_rack", ImpactLook.Sparks)]
    [InlineData("seat_blue", ImpactLook.Lint)]
    [InlineData("sea", ImpactLook.Splash)]
    [InlineData("river_shallows", ImpactLook.Splash)]
    [InlineData("lava", ImpactLook.Embers)]
    [InlineData("lava_rock", ImpactLook.Dust)]
    public void EachMaterial_ThrowsItsOwn(string texture, ImpactLook look)
    {
        Assert.Contains(TextureCatalog.All, spec => spec.Name == texture);
        Assert.Equal(look, ImpactLooks.Of(texture, SurfaceKind.Metal));
    }

    [Fact]
    public void ABodyIsABody_AndAStrikeThatNamesNoTexture_GoesByItsKind()
    {
        Assert.Equal(ImpactLook.Body, ImpactLooks.Of("metal_panel", SurfaceKind.Flesh));
        Assert.Equal(ImpactLook.Sparks, ImpactLooks.Of(null, SurfaceKind.Metal));
        Assert.Equal(ImpactLook.Splinters, ImpactLooks.Of(null, SurfaceKind.Wood));
        Assert.Equal(ImpactLook.Splash, ImpactLooks.Of(null, SurfaceKind.Water));
    }

    [Fact]
    public void AStrikeOnTheLevel_SaysWhatItLandedOn()
    {
        GameSim sim = new(TestLevels.OneRoom(), new N.Vector3(5f, 0f, 8f), 0f);
        for (int i = 0; i < 40; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
        }

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, 1f / 60f);
        SimEvent hit = Assert.Single(sim.Events, one => one.Kind == SimEventKind.BulletHit);
        Assert.Contains(sim.Level.Rooms, room => room.Edges.Any(edge => edge.Texture == hit.Texture));
    }

    /// <summary>The ground is under the tide, as CAVES' comes to be: the round goes into the water over it.</summary>
    [Fact]
    public void ARoundIntoTheTide_IsMetAtTheWater()
    {
        Level level = Level.Build(GuardWorld.Hall(_ => { }).Def with { Tide = new TideDef { Box = [0f, 0f, 40f, 10f], LowY = 0.3f, HighY = 0.3f } });
        GameSim sim = new(level, new N.Vector3(8f, 0f, 5f), 0f);
        SimEvent? hit = null;
        for (int i = 0; i < 240 && hit is null; i++)
        {
            // Looking at their feet.
            sim.Step(new PlayerCommand(N.Vector2.Zero, 0f, -0.2f, i > 60 && i % 20 == 0 ? CommandButtons.Fire : CommandButtons.None), 1f / 60f);
            hit = sim.Events.Where(one => one.Kind == SimEventKind.BulletHit).Select(one => (SimEvent?)one).FirstOrDefault();
        }

        Assert.NotNull(hit);
        Assert.Equal((int)SurfaceKind.Water, hit.Value.Detail);
        Assert.Equal(sim.TideY, hit.Value.Position.Y, 1);
        Assert.Equal(ImpactLook.Splash, ImpactLooks.Of(hit.Value.Texture, SurfaceKind.Water));
    }

    [Fact]
    public void ARoundOverTheRail_GoesIntoTheSea_UnlessSomethingStopsIt()
    {
        SkyDef sea = new(default, default, -10f, "sea", "sky");
        N.Vector3 from = new(0f, 10f, 0f), down = N.Vector3.Normalize(new N.Vector3(1f, -1f, 0f));
        N.Vector3 met = Assert.NotNull(EffectsView.SeaMetBy(sea, from, down, 200f, 0.0));
        Assert.Equal(-10f, met.Y, 3);
        Assert.Equal(20f, met.X, 3);
        Assert.Null(EffectsView.SeaMetBy(sea, from, down, 12f, 0.0));
        Assert.Null(EffectsView.SeaMetBy(sea, from, N.Vector3.UnitX, 200f, 0.0));

        // Streets drawn beyond a town are not a sea; a crater's lake is.
        Assert.Null(EffectsView.SeaMetBy(sea with { SeaTexture = "cobbles" }, from, down, 200f, 0.0));
        Assert.NotNull(EffectsView.SeaMetBy(sea with { SeaTexture = "lava" }, from, down, 200f, 0.0));
    }
}
