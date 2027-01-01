using System.Numerics;

namespace SilverSight.Sim.Input;

/// <summary>Buttons a player can hold. A command carries which are held; the sim works out presses itself.</summary>
[Flags]
public enum CommandButtons
{
    /// <summary>Nothing held.</summary>
    None = 0,
    /// <summary>Fire the weapon.</summary>
    Fire = 1 << 0,
    /// <summary>Precision aim (hold).</summary>
    Aim = 1 << 1,
    /// <summary>Use, open, free a hostage.</summary>
    Use = 1 << 2,
    /// <summary>Reload.</summary>
    Reload = 1 << 3,
    /// <summary>Jump.</summary>
    Jump = 1 << 4,
    /// <summary>Crouch.</summary>
    Crouch = 1 << 5,
    /// <summary>Walk instead of run.</summary>
    Walk = 1 << 6,
    /// <summary>Next weapon.</summary>
    NextWeapon = 1 << 7,
    /// <summary>Previous weapon.</summary>
    PreviousWeapon = 1 << 8,
    /// <summary>Use the gadget.</summary>
    Gadget = 1 << 9,
    /// <summary>Holster the weapon.</summary>
    Holster = 1 << 10,
    /// <summary>Lean left (while aiming).</summary>
    LeanLeft = 1 << 11,
    /// <summary>Lean right (while aiming).</summary>
    LeanRight = 1 << 12,
    /// <summary>Wrist computer (pause).</summary>
    Pause = 1 << 13,
    /// <summary>Strike with the gun in hand: a knock-out blow up close.</summary>
    Melee = 1 << 14,

    /// <summary>Hold to see what you are carrying.</summary>
    Inventory = 1 << 15,

    /// <summary>Change what is in hand to its other form: a silencer on or off, a suitcase opened or shut (R40).</summary>
    Special = 1 << 16,

    /// <summary>Call in a favour on what is looked at; held, choose one from a list (R63).</summary>
    Favour = 1 << 17,
}

/// <summary>
/// What a player asks for in one sim step, as plain data, so a device, a test, the bot or a replay can all drive the game.
/// </summary>
/// <param name="Move">X is right, Y is forward. Length at most 1.</param>
/// <param name="LookYaw">Radians to turn this step; positive turns left.</param>
/// <param name="LookPitch">Radians to tilt this step; positive looks up.</param>
/// <param name="Buttons">Buttons held during this step.</param>
/// <param name="SelectWeapon">A weapon picked by number this step, 1 to 9; 0 for none.</param>
public readonly record struct PlayerCommand(
    Vector2 Move, float LookYaw, float LookPitch, CommandButtons Buttons, int SelectWeapon = 0)
{
    /// <summary>A command that asks for nothing.</summary>
    public static PlayerCommand Idle => default;

    /// <summary>True if every one of <paramref name="buttons"/> is held.</summary>
    public bool IsHeld(CommandButtons buttons) => (Buttons & buttons) == buttons;
}
