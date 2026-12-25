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
    private bool _movedMouse;

    /// <summary>Creates a reader.</summary>
    public CommandReader(InputBindings? bindings = null, LookTuning? look = null)
    {
        _bindings = bindings ?? InputBindings.CreateDefault();
        _look = look ?? LookTuning.Default;
    }

    /// <summary>What the mouse's turn is multiplied by: the player's setting. 1 is the tuned speed.</summary>
    public float MouseScale { get; set; } = 1f;

    /// <summary>Pushing forward looks down, for the mouse and the stick: the player's setting, over the tuning's own.</summary>
    public bool InvertLook { get; set; }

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
        float invert = _look.InvertY != InvertLook ? -1f : 1f;
        _movedMouse |= mouseDelta != Point.Zero || wheelDelta != 0;

        PendingYaw -= mouseDelta.X * _look.MouseRadiansPerCount * MouseScale;
        PendingPitch -= mouseDelta.Y * _look.MouseRadiansPerCount * MouseScale * invert;

        PendingYaw -= Curve(rightStick.X) * _look.StickYawRadiansPerSecond * frameSeconds;
        PendingPitch += Curve(rightStick.Y) * _look.StickPitchRadiansPerSecond * frameSeconds * invert;

        _pendingWheel += wheelDelta;
    }

    /// <summary>How far over the left stick must be, while aiming, to lean and not sidestep.</summary>
    public const float LeanStick = 0.7f;

    /// <summary>
    /// True when the last thing touched was the gamepad: the game then helps the aim, lets Use reload, and
    /// shakes the pad. Any key, mouse button or mouse movement hands it back.
    /// </summary>
    public bool UsingPad { get; private set; }

    /// <summary>
    /// Whether the pad or the keyboard and mouse was touched last. A stick must move a fair way to count, so
    /// a worn one that drifts doesn't steal the game from the mouse.
    /// </summary>
    public static bool PadWasTouched(bool usingPad, KeyboardState keys, MouseState mouse, Point mouseDelta, GamePadState pad)
    {
        bool padActive = pad.IsConnected && (pad.ThumbSticks.Left.LengthSquared() > 0.09f || pad.ThumbSticks.Right.LengthSquared() > 0.09f
            || pad.Triggers.Left > 0.2f || pad.Triggers.Right > 0.2f || AnyPadButton(pad));
        bool deskActive = keys.GetPressedKeyCount() > 0 || mouseDelta != Point.Zero
            || mouse.LeftButton == ButtonState.Pressed || mouse.RightButton == ButtonState.Pressed || mouse.MiddleButton == ButtonState.Pressed;
        return deskActive ? false : padActive || usingPad;
    }

    private static bool AnyPadButton(GamePadState pad) =>
        pad.Buttons.A == ButtonState.Pressed || pad.Buttons.B == ButtonState.Pressed || pad.Buttons.X == ButtonState.Pressed
        || pad.Buttons.Y == ButtonState.Pressed || pad.Buttons.LeftShoulder == ButtonState.Pressed || pad.Buttons.RightShoulder == ButtonState.Pressed
        || pad.Buttons.Start == ButtonState.Pressed || pad.Buttons.LeftStick == ButtonState.Pressed || pad.Buttons.RightStick == ButtonState.Pressed
        || pad.DPad.Up == ButtonState.Pressed || pad.DPad.Down == ButtonState.Pressed || pad.DPad.Left == ButtonState.Pressed || pad.DPad.Right == ButtonState.Pressed;

    /// <summary>
    /// The gamepad's lean (BRIEF §5): while the aim trigger is held, the left stick pushed well over leans
    /// that way and stops being a sidestep. Returns the buttons to add and the move to use.
    /// </summary>
    public static (CommandButtons Lean, System.Numerics.Vector2 Move) StickLean(bool padAiming, System.Numerics.Vector2 stick, System.Numerics.Vector2 move)
    {
        if (!padAiming || MathF.Abs(stick.X) < LeanStick)
        {
            return (CommandButtons.None, move);
        }

        return (stick.X > 0f ? CommandButtons.LeanRight : CommandButtons.LeanLeft, new System.Numerics.Vector2(0f, move.Y));
    }

    /// <summary>Builds the command for one sim step, handing over all gathered look.</summary>
    public PlayerCommand TakeCommand(KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        UsingPad = PadWasTouched(UsingPad, keys, mouse, _movedMouse ? new Point(1, 0) : Point.Zero, pad);
        _movedMouse = false;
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

        bool padAiming = pad.IsConnected && _bindings.PadButtons.TryGetValue(CommandButtons.Aim, out Buttons[]? aimButtons) && aimButtons.Any(pad.IsButtonDown);
        Vector2 left = pad.IsConnected ? pad.ThumbSticks.Left : Vector2.Zero;
        (CommandButtons lean, System.Numerics.Vector2 move) = StickLean(padAiming, new System.Numerics.Vector2(left.X, left.Y), ReadMove(keys, pad));
        PlayerCommand command = new(move, PendingYaw, PendingPitch, held | lean, select);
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
