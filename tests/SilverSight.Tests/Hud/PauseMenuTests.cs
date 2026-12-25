using SilverSight.Game.Audio;
using SilverSight.Game.Hud;
using SilverSight.Game.Input;
using SilverSight.Game.Rendering;
using SilverSight.Game.Screens;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Hud;

/// <summary>The pause menu that Escape opens, its options, and how a shot-up alarm button is shaded.</summary>
public sealed class PauseMenuTests
{
    [Fact]
    public void APlayersMenu_IsResumeRestartOptionsAndTheTwoWaysOut_WithNoDebugList()
    {
        // Gavin, 25 Dec 2026: "the debug menu can go, and have actual regular options only like restart, quit etc."
        PauseMenu menu = new("secret", night: false);

        Assert.Equal(["RESUME", "RESTART MISSION", "OPTIONS", "QUIT TO DESK", "QUIT GAME"], menu.Lines);
        Assert.False(menu.Debug);
        PauseAction[] offered = [.. Enumerable.Range(0, menu.Lines.Count).Select(_ =>
        {
            PauseAction action = menu.Choose().Action;
            menu.Move(1);
            return action;
        })];
        Assert.Equal([PauseAction.Resume, PauseAction.Restart, PauseAction.Options, PauseAction.Abandon, PauseAction.Quit], offered);

        // Nothing a player can reach names a bay, a difficulty or the time of day; and setting them is no error.
        menu.Show("covert", night: true);
        Assert.DoesNotContain(menu.Lines, line => line.Contains("DIFFICULTY", StringComparison.Ordinal) || line.Contains("TIME", StringComparison.Ordinal));
        Assert.DoesNotContain(menu.Lines, line => PauseMenu.Bays.Any(bay => bay.Label == line));
    }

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
    public void QuittingToTheDesk_IsAskedTwice_AndMovingAwayForgetsIt()
    {
        PauseMenu menu = new("agent", night: false);
        menu.Move(3);
        Assert.Equal(PauseAction.Abandon, menu.Choose().Action);

        menu.AskAbandon(true);
        Assert.True(menu.AbandonAsked);
        Assert.Contains("QUIT TO DESK: ENTER TO CONFIRM", menu.Lines);
        menu.Move(1);
        Assert.False(menu.AbandonAsked);
        Assert.Contains("QUIT TO DESK", menu.Lines);
    }

    [Fact]
    public void WithDebug_TheWholeRigComesAfterOptions_ThenTheFights_AndEveryBayOffered_IsOneTheRigHas()
    {
        PauseMenu menu = new("secret", night: false, debug: true);
        Level rig = Level.Build(HalcyonRig.Build(out _, RigGuards.None));

        menu.Move(3);
        PauseChoice first = menu.Choose();
        Assert.Equal(PauseAction.GoToBay, first.Action);
        Assert.Equal("all", first.Bay);
        menu.Move(1);
        Assert.Equal("ambush", menu.Choose().Bay);

        Assert.All(PauseMenu.Bays, bay => Assert.NotNull(rig.FindPad($"bay.{bay.Bay}")));
        Assert.Equal(PauseMenu.Bays.Count, PauseMenu.Bays.Select(bay => bay.Bay).Distinct().Count());
    }

    [Fact]
    public void WithDebug_TheSettingsLines_SayWhatIsSet_AndDifficultyStepsRoundAllThree()
    {
        PauseMenu menu = new("agent", night: true, debug: true);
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
    public void TheOptions_ListEverySetting_ChangeWithEnterOrASidewaysKey_AndGoBack()
    {
        PauseMenu menu = new("agent", night: false);
        menu.Move(2);
        Assert.Equal(PauseAction.Options, menu.Choose().Action);
        Assert.False(menu.Adjust(1), "nothing to adjust outside the options");
        menu.EnterOptions();

        GameSettings fresh = new();
        Assert.Equal(fresh.Lines.Count + 1, menu.Lines.Count);
        Assert.Equal("BACK", menu.Lines[^1]);
        Assert.Contains(menu.Lines, line => line.StartsWith("MUSIC VOLUME", StringComparison.Ordinal) && line.EndsWith("10", StringComparison.Ordinal));
        Assert.Contains(menu.Lines, line => line.StartsWith("SOUND VOLUME", StringComparison.Ordinal));
        Assert.Contains(menu.Lines, line => line.StartsWith("MOUSE SPEED", StringComparison.Ordinal) && line.EndsWith("5", StringComparison.Ordinal));
        Assert.Contains(menu.Lines, line => line.StartsWith("INVERT LOOK", StringComparison.Ordinal) && line.EndsWith("OFF", StringComparison.Ordinal));

        // Enter on a switch puts it over.
        Assert.Equal(PauseAction.Setting, menu.Choose().Action);
        Assert.False(menu.Settings.Flashes);
        Assert.EndsWith("OFF", menu.Lines[0], StringComparison.Ordinal);

        // A sideways key on a number moves it one and stops at the end; Enter goes round.
        menu.Move(3);
        Assert.True(menu.Adjust(-1));
        Assert.Equal(9, menu.Settings.MusicVolume);
        Assert.True(menu.Adjust(1));
        Assert.False(menu.Adjust(1), "already at the top");
        Assert.Equal(GameSettings.Steps, menu.Settings.MusicVolume);
        Assert.Equal(PauseAction.Setting, menu.Choose().Action);
        Assert.Equal(0, menu.Settings.MusicVolume);

        // The last line is the way back, and the menu is where it was left.
        menu.Move(-4);
        Assert.Equal(PauseAction.Back, menu.Choose().Action);
        menu.LeaveOptions();
        Assert.Equal(PauseAction.Options, menu.Choose().Action);

        // Opening the menu afresh never opens it in the options.
        menu.EnterOptions();
        menu.Open();
        Assert.False(menu.InOptions);
        Assert.Equal(PauseAction.Resume, menu.Choose().Action);
    }

    [Fact]
    public void ASetting_IsWhatTheGameThenDoes_VolumesAsSharesAndTheMouseScaledAndTurnedOver()
    {
        GameSettings settings = new();
        Assert.Equal(1f, settings.MusicGain);
        Assert.Equal(1f, settings.SoundGain);
        Assert.Equal(1f, settings.MouseScale);

        Assert.Equal(0.5f, (settings with { MusicVolume = 5 }).MusicGain);
        Assert.Equal(0f, (settings with { Music = false }).MusicGain);
        Assert.Equal(0.3f, (settings with { SoundVolume = 3 }).SoundGain, 3);
        Assert.Equal(2f, (settings with { MouseSensitivity = 10 }).MouseScale);
        Assert.Equal(0.2f, (settings with { MouseSensitivity = 1 }).MouseScale, 3);

        // A file with nonsense in it cannot make the game silent for ever or turn the view the wrong way round.
        Assert.Equal(1f, (settings with { MusicVolume = 99 }).MusicGain);
        Assert.Equal(0.2f, (settings with { MouseSensitivity = -4 }).MouseScale, 3);
        Assert.Equal(1, (settings with { MouseSensitivity = 1 }).Changed(5, -1).MouseSensitivity);

        // The reader turns twice as far at twice the setting, and the other way up when inverted.
        CommandReader usual = new(), fast = new() { MouseScale = 2f }, inverted = new() { InvertLook = true };
        Microsoft.Xna.Framework.Point moved = new(10, 6);
        usual.AddFrame(moved, default, 0, 0.016f);
        fast.AddFrame(moved, default, 0, 0.016f);
        inverted.AddFrame(moved, default, 0, 0.016f);
        Assert.Equal(usual.PendingYaw * 2f, fast.PendingYaw, 5);
        Assert.Equal(usual.PendingPitch * 2f, fast.PendingPitch, 5);
        Assert.Equal(usual.PendingYaw, inverted.PendingYaw, 5);
        Assert.Equal(-usual.PendingPitch, inverted.PendingPitch, 5);
    }

    [Fact]
    public void EveryPieceOfMusic_IsNamedSoThatItsVolumeIsTheMusics()
    {
        // The sound player levels a sound as music by the start of its name.
        string[] names = [.. typeof(Music).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string)).Select(field => (string)field.GetRawConstantValue()!)];
        Assert.True(names.Length > 30, "the level themes are constants of Music");
        Assert.All(names, name => Assert.StartsWith(GameSettings.MusicPrefix, name, StringComparison.Ordinal));

        using SilverSight.Engine.Audio.SoundPlayer player = new() { MusicPrefix = GameSettings.MusicPrefix, MusicVolume = 0.5f, EffectsVolume = 0.25f, Volume = 0.8f };
        Assert.Equal(0.4f, player.GainOf(Music.Desk), 4);
        Assert.Equal(0.2f, player.GainOf(Sounds.Wind), 4);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheMenu_FitsTheWristComputersScreen(bool debug)
    {
        PauseMenu menu = new("secret", night: false, debug);

        // A player's menu is one sheet; the debug list is longer and the wrist computer cuts it into sheets.
        Assert.True(debug || menu.Lines.Count <= WristComputer.ScreenRows);
        Assert.All(menu.Lines, line => Assert.True(line.Length <= 30, line));
        menu.AskAbandon(true);
        Assert.All(menu.Lines, line => Assert.True(line.Length <= 30, line));
        menu.EnterOptions();
        Assert.True(menu.Lines.Count <= WristComputer.ScreenRows);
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
