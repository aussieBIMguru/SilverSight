using Microsoft.Xna.Framework.Input;
using SilverSight.Game.Hud;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;

namespace SilverSight;

// The pause menu's keys, and doing what was chosen from it.
public sealed partial class GameHost
{
    private readonly PauseMenu _pauseMenu;
    private bool _paused;
    private GamePadState _previousPad;
    private MouseState _previousMouse;

    /// <summary>True on the frame a pad button goes down.</summary>
    private bool PadPressed(Buttons button) => _devices.Pad.IsButtonDown(button) && _previousPad.IsButtonUp(button);

    /// <summary>
    /// The pause menu's keys: W and S or the arrows (or the D-pad) move, Enter (or A) chooses. Escape and
    /// Start, which open and shut it, are read by the caller.
    /// </summary>
    private void StepPauseMenu()
    {
        if (_devices.WasKeyPressed(Keys.Up) || _devices.WasKeyPressed(Keys.W) || PadPressed(Buttons.DPadUp))
        {
            _pauseMenu.Move(-1);
        }
        else if (_devices.WasKeyPressed(Keys.Down) || _devices.WasKeyPressed(Keys.S) || PadPressed(Buttons.DPadDown))
        {
            _pauseMenu.Move(1);
        }
        else if (_devices.WasKeyPressed(Keys.Enter) || PadPressed(Buttons.A))
        {
            Apply(_pauseMenu.Choose());
        }
    }

    /// <summary>Does what was chosen from the pause menu.</summary>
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
                // Kept for the next start, so a fight under way isn't changed under your feet.
                _options = _options with { Difficulty = PauseMenu.DifficultyAfter(Difficulty.Find(_options.Difficulty).Name) };
                _pauseMenu.Show(_options.Difficulty, _time == RigTime.Night);
                break;

            case PauseAction.SwitchTime:
                _time = _time == RigTime.Day ? RigTime.Night : RigTime.Day;
                _pauseMenu.Show(Difficulty.Find(_options.Difficulty).Name, _time == RigTime.Night);
                break;

            case PauseAction.Quit:
                Exit();
                break;
        }
    }
}
