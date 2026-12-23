using Microsoft.Xna.Framework.Input;
using SilverSight.Game.Hud;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;

namespace SilverSight;

// Pausing: the wrist computer (objectives, briefing, kit, status, and the menu of bays and settings), and the
// results page a finished mission ends on.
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
            _wrist.Open(_sim);
        }

        _sceneClock.ForceRefresh();
    }

    /// <summary>One frame of the wrist computer: turn the pages, move the pick, choose.</summary>
    private void StepPauseMenu()
    {
        if (_devices.WasKeyPressed(Keys.Left) || _devices.WasKeyPressed(Keys.A) || PadPressed(Buttons.LeftShoulder) || PadPressed(Buttons.DPadLeft))
        {
            _wrist.Turn(-1, _sim);
        }
        else if (_devices.WasKeyPressed(Keys.Right) || _devices.WasKeyPressed(Keys.D) || PadPressed(Buttons.RightShoulder) || PadPressed(Buttons.DPadRight))
        {
            _wrist.Turn(1, _sim);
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
        if (_paused)
        {
            return under with
            {
                Screen = HudScreen.Wrist, ScreenLines = _wrist.Lines, ScreenSelected = _wrist.Selected, ScreenTitle = _wrist.Title,
                ScreenTabs = WristComputer.Tabs, ScreenTab = (int)_wrist.Page,
                Health = _sim.Vitals.Health / Sim.Player.PlayerVitals.MaxHealth, Armour = _sim.Vitals.Armour / Sim.Player.PlayerVitals.MaxArmour,
            };
        }

        return under with { Screen = HudScreen.Results, ScreenLines = _results ??= MissionReport.Lines(_sim), ScreenTitle = "MISSION COMPLETE" };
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
