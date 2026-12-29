using Microsoft.Xna.Framework.Input;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;

namespace SilverSight;

// Pausing: the wrist computer (objectives, briefing, kit, status, and the menu with its options), what the
// player has set, and the results page a finished mission ends on.
public sealed partial class GameHost
{
    private readonly PauseMenu _pauseMenu;
    private readonly WristComputer _wrist;
    private List<string>? _results;
    private bool _paused;
    private GamePadState _previousPad;
    private MouseState _previousMouse;

    /// <summary>True when the mission has been completed and its results are up: the sim stands still.</summary>
    /// <remarks>Only where the game was started straight into a bay or a level. A mission begun from the cases ends on the flow's own report.</remarks>
    private bool ShowingResults => _sim.Mission.Outcome == MissionOutcome.Complete && !Editing && !_flowOwnsTheMission;

    private bool PadPressed(Buttons button) => _devices.Pad.IsButtonDown(button) && _previousPad.IsButtonUp(button);

    /// <summary>Opens or closes the wrist computer.</summary>
    private void TogglePause()
    {
        _paused = !_paused;
        if (_paused)
        {
            // The options show what is set now, wherever it was last changed.
            _pauseMenu.Settings = Settings;
            _wrist.Open(_sim);
        }

        _sceneClock.ForceRefresh();
    }

    private GameSettings _looseSettings = new();

    /// <summary>
    /// What the player has set: the open drawer's, kept beside the save files; or, started straight into a
    /// bay with no drawer, a set of its own that lasts for the run.
    /// </summary>
    private GameSettings Settings => _flow?.Settings ?? _looseSettings;

    /// <summary>Takes what the pause menu's options now say, keeps it where settings are kept, and applies it.</summary>
    private void KeepTheOptions()
    {
        if (_flow is null)
        {
            _looseSettings = _pauseMenu.Settings;
        }
        else if (!_flow.ChangeSettings(_pauseMenu.Settings))
        {
            Console.WriteLine("The settings couldn't be saved. They hold until you quit.");
        }

        ApplySettings();
    }

    /// <summary>
    /// What the player has set holds everywhere, from the moment it is switched: the two volumes, whether
    /// the radio speaks, the flashes, and how the mouse turns the view.
    /// </summary>
    private void ApplySettings()
    {
        GameSettings settings = Settings;
        _reader.MouseScale = settings.MouseScale;
        _reader.InvertLook = settings.InvertLook;
        PaperScreens.Calm = !settings.Flashes;
        if (_presenter is not null)
        {
            _presenter.Calm = !settings.Flashes;
        }

        if (_sounds is not null)
        {
            _sounds.SpokenWords = settings.SpokenVoices;
            _sounds.MusicOn = settings.Music;
            _sounds.Player.MusicVolume = settings.MusicGain;
            _sounds.Player.EffectsVolume = settings.SoundGain;
        }
    }

    /// <summary>One frame of the wrist computer: turn the pages, move the pick, choose. In the options the sideways keys change the setting picked.</summary>
    private void StepPauseMenu()
    {
        if (_devices.WasKeyPressed(Keys.Left) || _devices.WasKeyPressed(Keys.A) || PadPressed(Buttons.LeftShoulder) || PadPressed(Buttons.DPadLeft))
        {
            if (_wrist.Adjust(-1, _sim))
            {
                KeepTheOptions();
            }
            else
            {
                _wrist.Turn(-1, _sim);
            }
        }
        else if (_devices.WasKeyPressed(Keys.Right) || _devices.WasKeyPressed(Keys.D) || PadPressed(Buttons.RightShoulder) || PadPressed(Buttons.DPadRight))
        {
            if (_wrist.Adjust(1, _sim))
            {
                KeepTheOptions();
            }
            else
            {
                _wrist.Turn(1, _sim);
            }
        }
        else if (_devices.WasKeyPressed(Keys.Up) || _devices.WasKeyPressed(Keys.W) || PadPressed(Buttons.DPadUp))
        {
            _wrist.Move(-1, _sim);
        }
        else if (_devices.WasKeyPressed(Keys.Down) || _devices.WasKeyPressed(Keys.S) || PadPressed(Buttons.DPadDown))
        {
            _wrist.Move(1, _sim);
        }
        else if (_devices.WasKeyPressed(Keys.Enter) || PadPressed(Buttons.A))
        {
            Apply(_wrist.Choose());
        }
    }

    /// <summary>The results page: Enter plays the bay again. Escape opens the wrist computer as usual.</summary>
    private void StepResults()
    {
        _results ??= MissionReport.Lines(_sim);
        if (_devices.WasKeyPressed(Keys.Enter) || PadPressed(Buttons.A))
        {
            RestartBay();
        }
    }

    /// <summary>What the HUD shows while paused or at the results: the game's own state with a page laid over it.</summary>
    private HudState OverTheGame(HudState under)
    {
        // What Use would do is for hands that are free: it showed through the page.
        under = under with { Prompt = null };
        if (_paused)
        {
            return under with
            {
                Screen = HudScreen.Wrist, ScreenLines = _wrist.Lines, ScreenSelected = _wrist.Selected, ScreenTitle = _wrist.Title,
                ScreenTabs = WristComputer.Tabs, ScreenTab = (int)_wrist.Page,
                Health = _sim.Vitals.Health / Sim.Player.PlayerVitals.MaxHealth, Armour = _sim.Vitals.Armour / Sim.Player.PlayerVitals.MaxArmour,
            };
        }

        return under with { Screen = HudScreen.Results, ScreenLines = _results ??= MissionReport.Lines(_sim), ScreenTitle = _sim.Level.Def.Mission?.EndStamp ?? "MISSION COMPLETE" };
    }

    private void Apply(PauseChoice choice)
    {
        switch (choice.Action)
        {
            case PauseAction.Resume:
                _paused = false;
                break;

            case PauseAction.Restart:
                StartBay(_options.Bay);
                break;

            case PauseAction.Options:
                _pauseMenu.EnterOptions();
                _wrist.Write(_sim);
                break;

            case PauseAction.Setting:
                KeepTheOptions();
                _wrist.Write(_sim);
                break;

            case PauseAction.Back:
                _pauseMenu.LeaveOptions();
                _wrist.Write(_sim);
                break;

            case PauseAction.GoToBay:
                StartBay(choice.Bay);
                break;

            case PauseAction.NextDifficulty:
                _options = _options with { Difficulty = PauseMenu.DifficultyAfter(Difficulty.Find(_options.Difficulty).Name) };
                _pauseMenu.Show(_options.Difficulty, _time == RigTime.Night);
                _wrist.Write(_sim);
                break;

            case PauseAction.SwitchTime:
                _time = _time == RigTime.Day ? RigTime.Night : RigTime.Day;
                _pauseMenu.Show(Difficulty.Find(_options.Difficulty).Name, _time == RigTime.Night);
                _wrist.Write(_sim);
                break;

            case PauseAction.Abandon:
                AbandonTheCase();
                break;

            case PauseAction.Quit:
                Exit();
                break;
        }
    }
}
