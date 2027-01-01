using System.Text.Json;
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
        b.Keys[CommandButtons.Special] = [Microsoft.Xna.Framework.Input.Keys.V];
        b.PadButtons[CommandButtons.Special] = [Buttons.DPadUp];
        b.Keys[CommandButtons.Favour] = [Microsoft.Xna.Framework.Input.Keys.C];
        b.PadButtons[CommandButtons.Favour] = [Buttons.DPadLeft];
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
        b.PadButtons[CommandButtons.Inventory] = [Buttons.Back];
        b.PadButtons[CommandButtons.Walk] = [Buttons.LeftStick];

        return b;
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// The bindings as JSON (D-80): three tables, <c>keys</c>, <c>mouse</c> and <c>pad</c>, each from a
    /// button's name to the names of what holds it. Made to be edited by hand.
    /// </summary>
    public string ToJson()
    {
        static SortedDictionary<string, string[]> Named<T>(Dictionary<CommandButtons, T[]> table) where T : struct, Enum
        {
            SortedDictionary<string, string[]> named = new(StringComparer.Ordinal);
            foreach ((CommandButtons button, T[] inputs) in table)
            {
                named[button.ToString()] = [.. inputs.Select(input => input.ToString())];
            }

            return named;
        }

        return JsonSerializer.Serialize(
            new SortedDictionary<string, SortedDictionary<string, string[]>>(StringComparer.Ordinal)
            {
                ["keys"] = Named(Keys),
                ["mouse"] = Named(MouseButtons),
                ["pad"] = Named(PadButtons),
            },
            JsonOptions);
    }

    /// <summary>
    /// Reads bindings from JSON. Anything it can't make sense of (a misspelt key, an unknown button) is
    /// skipped and listed in <paramref name="problems"/>; text that isn't JSON at all gives the defaults.
    /// A button the file doesn't mention keeps its default, so an old file still works after a new button
    /// is added.
    /// </summary>
    public static InputBindings FromJson(string json, out IReadOnlyList<string> problems)
    {
        List<string> found = [];
        problems = found;
        InputBindings bindings = CreateDefault();
        Dictionary<string, Dictionary<string, string[]>>? tables;
        try
        {
            tables = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(json);
        }
        catch (JsonException error)
        {
            found.Add("Not readable as bindings: " + error.Message);
            return bindings;
        }

        if (tables is null)
        {
            found.Add("Empty bindings file.");
            return bindings;
        }

        void Fill<T>(string table, Dictionary<CommandButtons, T[]> into) where T : struct, Enum
        {
            if (!tables.TryGetValue(table, out Dictionary<string, string[]>? named) || named is null)
            {
                return;
            }

            foreach ((string button, string[] inputs) in named)
            {
                if (!Enum.TryParse(button, ignoreCase: true, out CommandButtons flag) || flag == CommandButtons.None || !Enum.IsDefined(flag))
                {
                    found.Add($"{table}: no button called '{button}'.");
                    continue;
                }

                List<T> read = [];
                foreach (string input in inputs ?? [])
                {
                    if (Enum.TryParse(input, ignoreCase: true, out T value) && Enum.IsDefined(value))
                    {
                        read.Add(value);
                    }
                    else
                    {
                        found.Add($"{table}.{button}: nothing called '{input}'.");
                    }
                }

                into[flag] = [.. read];
            }
        }

        Fill("keys", bindings.Keys);
        Fill("mouse", bindings.MouseButtons);
        Fill("pad", bindings.PadButtons);
        return bindings;
    }

    /// <summary>
    /// Loads bindings from a file, or writes the defaults there if there is none, so there is always a file
    /// to edit. Never throws: a file that can't be read or written just means the defaults.
    /// </summary>
    public static InputBindings LoadOrCreate(string path, out IReadOnlyList<string> problems)
    {
        try
        {
            if (File.Exists(path))
            {
                return FromJson(File.ReadAllText(path), out problems);
            }

            InputBindings defaults = CreateDefault();
            File.WriteAllText(path, defaults.ToJson());
            problems = [];
            return defaults;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            problems = [$"Bindings file {path}: {error.Message}"];
            return CreateDefault();
        }
    }
}
