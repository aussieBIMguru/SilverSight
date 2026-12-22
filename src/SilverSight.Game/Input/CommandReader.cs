using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SilverSight.Sim.Input;

namespace SilverSight.Game.Input;

/// <summary>
/// Turns device state into <see cref="PlayerCommand"/>s. Look is gathered every frame and handed to the next
/// sim step; until then <see cref="PendingYaw"/> and <see cref="PendingPitch"/> let the camera show it at once,
/// so aiming never waits for a step.
/// </summary>
public sealed class CommandReader
{
    private static readonly CommandButtons[] AllButtons =
        [.. Enum.GetValues<CommandButtons>().Where(button => button != CommandButtons.None)];

    private readonly InputBindings _bindings;
    private readonly LookTuning _look;
    private int _pendingWheel;

    /// <summary>Creates a reader.</summary>
    public CommandReader(InputBindings? bindings = null, LookTuning? look = null)
    {
        _bindings = bindings ?? InputBindings.CreateDefault();
        _look = look ?? LookTuning.Default;
    }

    /// <summary>Turn gathered since the last command, in radians; positive is left.</summary>
    public float PendingYaw { get; private set; }

    /// <summary>Tilt gathered since the last command, in radians; positive is up.</summary>
    public float PendingPitch { get; private set; }

    /// <summary>Adds one frame's look from the mouse, the right stick and the wheel.</summary>
    /// <param name="mouseDelta">Captured mouse movement in counts; +Y is down the screen.</param>
    /// <param name="rightStick">Right stick, dead zone already applied; +Y is up.</param>
    /// <param name="wheelDelta">Wheel movement this frame.</param>
    /// <param name="frameSeconds">Length of the frame, for the stick's turn rate.</param>
    public void AddFrame(Point mouseDelta, Vector2 rightStick, int wheelDelta, float frameSeconds)
    {
        float invert = _look.InvertY ? -1f : 1f;

        PendingYaw -= mouseDelta.X * _look.MouseRadiansPerCount;
        PendingPitch -= mouseDelta.Y * _look.MouseRadiansPerCount * invert;

        PendingYaw -= Curve(rightStick.X) * _look.StickYawRadiansPerSecond * frameSeconds;
        PendingPitch += Curve(rightStick.Y) * _look.StickPitchRadiansPerSecond * frameSeconds * invert;

        _pendingWheel += wheelDelta;
    }

    /// <summary>Builds the command for one sim step, handing over all gathered look.</summary>
    public PlayerCommand TakeCommand(KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        CommandButtons held = CommandButtons.None;
        foreach (CommandButtons button in AllButtons)
        {
            if (IsHeld(button, keys, mouse, pad))
            {
                held |= button;
            }
        }

        // A wheel notch holds next or previous weapon for exactly one step.
        if (_pendingWheel < 0)
        {
            held |= CommandButtons.NextWeapon;
        }
        else if (_pendingWheel > 0)
        {
            held |= CommandButtons.PreviousWeapon;
        }

        // Number keys pick a weapon outright.
        int select = 0;
        for (int number = 1; number <= 9; number++)
        {
            if (keys.IsKeyDown(Keys.D0 + number))
            {
                select = number;
                break;
            }
        }

        PlayerCommand command = new(ReadMove(keys, pad), PendingYaw, PendingPitch, held, select);
        PendingYaw = 0f;
        PendingPitch = 0f;
        _pendingWheel = 0;
        return command;
    }

    /// <summary>WASD plus the left stick, clamped to length 1. X is right, Y is forward.</summary>
    private static System.Numerics.Vector2 ReadMove(KeyboardState keys, GamePadState pad)
    {
        System.Numerics.Vector2 move = System.Numerics.Vector2.Zero;
        if (keys.IsKeyDown(Keys.A)) move.X -= 1f;
        if (keys.IsKeyDown(Keys.D)) move.X += 1f;
        if (keys.IsKeyDown(Keys.W)) move.Y += 1f;
        if (keys.IsKeyDown(Keys.S)) move.Y -= 1f;

        Vector2 stick = pad.ThumbSticks.Left;
        move += new System.Numerics.Vector2(stick.X, stick.Y);

        return move.LengthSquared() > 1f ? System.Numerics.Vector2.Normalize(move) : move;
    }

    // Plain loops rather than LINQ: this runs for every button on every step.
    private bool IsHeld(CommandButtons button, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        if (_bindings.Keys.TryGetValue(button, out Keys[]? boundKeys))
        {
            foreach (Keys key in boundKeys)
            {
                if (keys.IsKeyDown(key))
                {
                    return true;
                }
            }
        }

        if (_bindings.MouseButtons.TryGetValue(button, out MouseButton[]? boundMouse))
        {
            foreach (MouseButton mouseButton in boundMouse)
            {
                if (IsMouseDown(mouse, mouseButton))
                {
                    return true;
                }
            }
        }

        if (pad.IsConnected && _bindings.PadButtons.TryGetValue(button, out Buttons[]? boundPad))
        {
            foreach (Buttons padButton in boundPad)
            {
                if (pad.IsButtonDown(padButton))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsMouseDown(MouseState mouse, MouseButton button) => button switch
    {
        MouseButton.Left => mouse.LeftButton == ButtonState.Pressed,
        MouseButton.Right => mouse.RightButton == ButtonState.Pressed,
        MouseButton.Middle => mouse.MiddleButton == ButtonState.Pressed,
        MouseButton.X1 => mouse.XButton1 == ButtonState.Pressed,
        MouseButton.X2 => mouse.XButton2 == ButtonState.Pressed,
        _ => false,
    };

    /// <summary>Keeps the sign and raises the size to <see cref="LookTuning.StickCurve"/>.</summary>
    private float Curve(float value) => MathF.Sign(value) * MathF.Pow(MathF.Abs(value), _look.StickCurve);
}
