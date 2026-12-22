using Microsoft.Xna.Framework;
using SilverSight.Game.Hud;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests.Rendering;

/// <summary>The pure parts of what R8 put on screen: the safe's dial, the inventory list, the jolt of a blast.</summary>
public sealed class ScreenTests
{
    [Fact]
    public void TheMarkUnderThePointer_IsStraightUp_AndHigherNumbersAreToItsRight()
    {
        Vector2 under = HudRenderer.DialDirection(12, 12f);
        Assert.Equal(0f, under.X, 4);
        Assert.Equal(-1f, under.Y, 4);

        Assert.True(HudRenderer.DialDirection(15, 12f).X > 0f);
        Assert.True(HudRenderer.DialDirection(9, 12f).X < 0f);

        // Half way round is straight down.
        Assert.Equal(1f, HudRenderer.DialDirection(32, 12f).Y, 4);
    }

    [Fact]
    public void AnExplosionsJolt_IsFullInsideItsRadius_AndGoneAtFourTimesThat()
    {
        Assert.Equal(1f, GamePresenter.ShakeFor(3f, 6f));
        Assert.Equal(0.5f, GamePresenter.ShakeFor(15f, 6f), 3);
        Assert.Equal(0f, GamePresenter.ShakeFor(24f, 6f));
        Assert.Equal(0f, GamePresenter.ShakeFor(1f, 0f));
    }

    [Fact]
    public void TheInventory_ListsWhatIsCarried_AndItsStampChangesWhenThatDoes()
    {
        GameSim sim = GuardWorld.Start(GuardWorld.Hall(_ => { }), new System.Numerics.Vector3(20f, 0f, 5f));
        List<string> lines = ["stale"];
        sim.Devices.ListInventory(lines);
        Assert.Empty(lines);

        int before = sim.Devices.InventoryStamp;
        sim.Devices.Give(ItemKind.Bug);
        sim.Devices.Give(ItemKind.Bug);
        sim.Devices.Give(ItemKind.Charge);
        sim.Devices.Give(ItemKind.Copier);
        sim.Devices.Give(ItemKind.Card, CardLevel.Amber);
        sim.Devices.Give(ItemKind.Key, key: "rig.store_room");
        sim.Devices.ListInventory(lines);

        Assert.Equal(["DATA COPIER", "BUG X2", "CHARGE", "AMBER CARD", "KEY: STORE ROOM"], lines);
        Assert.NotEqual(before, sim.Devices.InventoryStamp);
    }

    [Theory]
    [InlineData(HudScreen.Terminal)]
    [InlineData(HudScreen.Safe)]
    [InlineData(HudScreen.Inventory)]
    public void EachPanel_HasAMadeUpStateForItsPicture(HudScreen screen)
    {
        HudState state = HudState.DemoOf(screen);

        Assert.Equal(screen, state.Screen);
        Assert.Equal(screen != HudScreen.Safe, state.ScreenLines is { Count: > 0 });
        Assert.Equal(HudScreen.None, HudState.DemoOf(HudScreen.None).Screen);
    }

    [Fact]
    public void GadgetsHaveTheirOwnColours()
    {
        Vector3[] colours = [.. new[] { ItemKind.Bug, ItemKind.Tracker, ItemKind.Copier, ItemKind.Charge }.Select(GearView.PlantColour)];

        Assert.Equal(colours.Length, colours.Distinct().Count());
    }
}
