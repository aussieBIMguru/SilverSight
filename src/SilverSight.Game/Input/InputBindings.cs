using Microsoft.Xna.Framework.Input;
using SilverSight.Sim.Input;

namespace SilverSight.Game.Input;

/// <summary>A mouse button, since MonoGame has no enum for them.</summary>
public enum MouseButton
{
    /// <summary>Left button.</summary>
    Left,
    /// <summary>Right button.</summary>
    Right,
    /// <summary>Middle button or wheel click.</summary>
    Middle,
    /// <summary>First side button.</summary>
    X1,
    /// <summary>Second side button.</summary>
    X2,
}

/// <summary>
/// Which keys, mouse buttons and pad buttons hold each <see cref="CommandButtons"/> flag. Any bound input held
/// means the button is held. Movement (WASD, left stick) and look (mouse, right stick) are fixed for now.
/// </summary>
/// <remarks>Meant to be saved to JSON and remapped later (brief §5).</remarks>
public sealed class InputBindings
{
    /// <summary>Keys for each button.</summary>
    public Dictionary<CommandButtons, Keys[]> Keys { get; } = [];

    /// <summary>Mouse buttons for each button.</summary>
    public Dictionary<CommandButtons, MouseButton[]> MouseButtons { get; } = [];

    /// <summary>Gamepad buttons (triggers included) for each button.</summary>
    public Dictionary<CommandButtons, Buttons[]> PadButtons { get; } = [];

    /// <summary>The layout from the brief's control table.</summary>
    /// <remarks>
    /// Not yet bound: weapon keys 1–9 (R4), and the gamepad's context rules (X reloads when nothing is in reach,
    /// the left stick leans while aiming), which the sim will decide. E leans only while aiming, so it is bound to
    /// both Use and LeanRight; the sim decides which applies.
    /// </remarks>
    public static InputBindings CreateDefault()
    {
        InputBindings b = new();

        b.MouseButtons[CommandButtons.Fire] = [MouseButton.Left];
        b.MouseButtons[CommandButtons.Aim] = [MouseButton.Right];
        b.Keys[CommandButtons.Use] = [Microsoft.Xna.Framework.Input.Keys.E];
        b.Keys[CommandButtons.Reload] = [Microsoft.Xna.Framework.Input.Keys.R];
        b.Keys[CommandButtons.Gadget] = [Microsoft.Xna.Framework.Input.Keys.G];
        b.Keys[CommandButtons.Crouch] = [Microsoft.Xna.Framework.Input.Keys.LeftControl];
        b.Keys[CommandButtons.Jump] = [Microsoft.Xna.Framework.Input.Keys.Space];
        b.Keys[CommandButtons.Holster] = [Microsoft.Xna.Framework.Input.Keys.H];
        b.Keys[CommandButtons.LeanLeft] = [Microsoft.Xna.Framework.Input.Keys.Q];
        b.Keys[CommandButtons.LeanRight] = [Microsoft.Xna.Framework.Input.Keys.E];
        b.Keys[CommandButtons.Walk] = [Microsoft.Xna.Framework.Input.Keys.LeftShift];
        b.Keys[CommandButtons.Pause] = [Microsoft.Xna.Framework.Input.Keys.Tab, Microsoft.Xna.Framework.Input.Keys.Escape];

        b.Keys[CommandButtons.Melee] = [Microsoft.Xna.Framework.Input.Keys.F];
        b.Keys[CommandButtons.Inventory] = [Microsoft.Xna.Framework.Input.Keys.I];
        b.MouseButtons[CommandButtons.Melee] = [MouseButton.Middle];
        b.PadButtons[CommandButtons.Melee] = [Buttons.RightStick];

        b.PadButtons[CommandButtons.Fire] = [Buttons.RightTrigger];
        b.PadButtons[CommandButtons.Aim] = [Buttons.LeftTrigger];
        b.PadButtons[CommandButtons.Use] = [Buttons.X];
        b.PadButtons[CommandButtons.NextWeapon] = [Buttons.Y];
        b.PadButtons[CommandButtons.PreviousWeapon] = [Buttons.LeftShoulder];
        b.PadButtons[CommandButtons.Gadget] = [Buttons.RightShoulder];
        b.PadButtons[CommandButtons.Crouch] = [Buttons.B];
        b.PadButtons[CommandButtons.Jump] = [Buttons.A];
        b.PadButtons[CommandButtons.Holster] = [Buttons.DPadDown];
        b.PadButtons[CommandButtons.Pause] = [Buttons.Start];

        return b;
    }
}
