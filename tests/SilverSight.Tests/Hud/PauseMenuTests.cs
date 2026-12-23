using SilverSight.Game.Hud;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Hud;

/// <summary>The pause menu that Escape opens, and how a shot-up alarm button is shaded.</summary>
public sealed class PauseMenuTests
{
    [Fact]
    public void TheMenu_OpensOnResume_AndGoesRoundAtTheEnds()
    {
        PauseMenu menu = new("secret", night: false);

        Assert.Equal(PauseAction.Resume, menu.Choose().Action);
        menu.Move(-1);
        Assert.Equal(menu.Lines.Count - 1, menu.Selected);
        Assert.Equal(PauseAction.Quit, menu.Choose().Action);
        menu.Move(1);
        Assert.Equal(0, menu.Selected);

        menu.Move(1);
        Assert.Equal(PauseAction.Restart, menu.Choose().Action);
        menu.Move(5);
        menu.Open();
        Assert.Equal(0, menu.Selected);
    }

    [Fact]
    public void TheWholeRigComesFirst_ThenTheFights_AndEveryBayOffered_IsOneTheRigHas()
    {
        PauseMenu menu = new("secret", night: false);
        Level rig = Level.Build(HalcyonRig.Build(out _, RigGuards.None));

        menu.Move(2);
        PauseChoice first = menu.Choose();
        Assert.Equal(PauseAction.GoToBay, first.Action);
        Assert.Equal("all", first.Bay);
        menu.Move(1);
        Assert.Equal("ambush", menu.Choose().Bay);

        Assert.All(PauseMenu.Bays, bay => Assert.NotNull(rig.FindPad($"bay.{bay.Bay}")));
        Assert.Equal(PauseMenu.Bays.Count, PauseMenu.Bays.Select(bay => bay.Bay).Distinct().Count());
    }

    [Fact]
    public void TheSettingsLines_SayWhatIsSet_AndDifficultyStepsRoundAllThree()
    {
        PauseMenu menu = new("agent", night: true);
        Assert.Contains("DIFFICULTY: AGENT", menu.Lines);
        Assert.Contains("TIME: NIGHT", menu.Lines);

        menu.Show("covert", night: false);
        Assert.Contains("DIFFICULTY: COVERT", menu.Lines);
        Assert.Contains("TIME: DAY", menu.Lines);

        Assert.Equal("secret", PauseMenu.DifficultyAfter("agent"));
        Assert.Equal("covert", PauseMenu.DifficultyAfter("secret"));
        Assert.Equal("agent", PauseMenu.DifficultyAfter("covert"));
        Assert.Equal("secret", PauseMenu.DifficultyAfter("nonsense"));

        // Every name it steps through is one the sim knows by that name.
        Assert.All(PauseMenu.Difficulties, name => Assert.Equal(name, Difficulty.Find(name).Name));
    }

    [Fact]
    public void TheMenu_FitsTheLowResPicture()
    {
        PauseMenu menu = new("secret", night: false);

        // Title, the lines, and the line of keys under the panel, in 240 rows.
        int height = (menu.Lines.Count + 1) * HudRenderer.PauseLinePitch + 18 + HudRenderer.PauseLinePitch;
        Assert.True(height <= 236, $"the pause menu needs {height} rows");
        Assert.All(menu.Lines, line => Assert.True(line.Length <= 30, line));
    }

    [Fact]
    public void AnAlarmButton_IsDrawnDarkerWithEachBullet_AndNearlyBlackOnceDestroyed()
    {
        Assert.Equal(1f, GearView.ButtonShade(0, broken: false));
        Assert.True(GearView.ButtonShade(1, false) < GearView.ButtonShade(0, false) - 0.2f);
        Assert.True(GearView.ButtonShade(2, false) < GearView.ButtonShade(1, false) - 0.2f);
        Assert.True(GearView.ButtonShade(3, true) < GearView.ButtonShade(2, false));
        Assert.True(GearView.ButtonShade(2, false) > 0.2f, "still readable as a button until it goes");
    }
}
