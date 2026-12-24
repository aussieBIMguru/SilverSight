using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SilverSight.Engine.Input;

/// <summary>
/// Reads keyboard, mouse and the first gamepad once per frame. While the mouse is captured it is hidden and
/// pulled back to the window centre each frame, so its movement becomes a look delta with no edge to hit.
/// </summary>
public sealed class InputDevices
{
    private bool _wasCaptured;
    private int _previousWheel;

    /// <summary>The keyboard this frame.</summary>
    public KeyboardState Keyboard { get; private set; }

    /// <summary>The keyboard last frame.</summary>
    public KeyboardState PreviousKeyboard { get; private set; }

    /// <summary>The mouse this frame. Its position is meaningless while captured; use <see cref="MouseDelta"/>.</summary>
    public MouseState Mouse { get; private set; }

    /// <summary>The first gamepad this frame, with a circular dead zone applied to the sticks.</summary>
    public GamePadState Pad { get; private set; }

    /// <summary>How far the captured mouse moved this frame, in mouse counts. Zero when not captured.</summary>
    public Point MouseDelta { get; private set; }

    /// <summary>Wheel movement this frame; 120 per notch on most mice.</summary>
    public int WheelDelta { get; private set; }

    /// <summary>True if the mouse is captured for look.</summary>
    public bool MouseCaptured { get; private set; }

    /// <summary>Reads every device. Call once at the start of each frame.</summary>
    /// <param name="window">The game window, for its centre.</param>
    /// <param name="captureMouse">Capture the mouse for look; pass false when the window is inactive.</param>
    public void Poll(GameWindow window, bool captureMouse)
    {
        PreviousKeyboard = Keyboard;
        Keyboard = Microsoft.Xna.Framework.Input.Keyboard.GetState();
        Mouse = Microsoft.Xna.Framework.Input.Mouse.GetState(window);
        Pad = GamePad.GetState(PlayerIndex.One, GamePadDeadZone.Circular);

        WheelDelta = Mouse.ScrollWheelValue - _previousWheel;
        _previousWheel = Mouse.ScrollWheelValue;

        MouseCaptured = captureMouse;
        Point centre = new(window.ClientBounds.Width / 2, window.ClientBounds.Height / 2);
        if (captureMouse)
        {
            // The first captured frame has no trustworthy previous position, so it gives no look.
            MouseDelta = _wasCaptured ? Mouse.Position - centre : Point.Zero;
            Microsoft.Xna.Framework.Input.Mouse.SetPosition(centre.X, centre.Y);
        }
        else
        {
            MouseDelta = Point.Zero;
        }

        _wasCaptured = captureMouse;
    }

    /// <summary>True on the frame a key goes down. For debug keys; gameplay presses are worked out by the sim.</summary>
    public bool WasKeyPressed(Keys key) => Keyboard.IsKeyDown(key) && PreviousKeyboard.IsKeyUp(key);
}
