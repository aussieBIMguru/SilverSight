using System.Text.Json;

namespace SilverSight.Game.Screens;

/// <summary>
/// What the player has set, for every file alike (R14 P6): kept beside the save files and read at launch.
/// </summary>
public sealed record GameSettings
{
    /// <summary>Flashes and shake: the white of a shot at the lens, the red wash and the jolt of a hit. Off for anyone they trouble.</summary>
    public bool Flashes { get; init; } = true;

    /// <summary>Guards and the radio speak words. Off, they murmur as they first did (Gavin: "we can always option gate noises vs voices").</summary>
    public bool SpokenVoices { get; init; } = true;

    /// <summary>Music: the theme, the desk, the dossier and the level.</summary>
    public bool Music { get; init; } = true;

    /// <summary>The settings, as lines to show: a name and whether it is on.</summary>
    public IReadOnlyList<(string Name, bool On)> Lines => [("Flashes and shake", Flashes), ("Spoken voices", SpokenVoices), ("Music", Music)];

    /// <summary>The same with one line switched over.</summary>
    public GameSettings Toggled(int line) => line switch
    {
        0 => this with { Flashes = !Flashes },
        1 => this with { SpokenVoices = !SpokenVoices },
        2 => this with { Music = !Music },
        _ => this,
    };

    /// <summary>Reads the settings from a folder. Anything wrong with the file gives the defaults: it never throws.</summary>
    public static GameSettings Load(string folder)
    {
        try
        {
            string file = Path.Combine(folder, FileName);
            return System.IO.File.Exists(file) ? JsonSerializer.Deserialize<GameSettings>(System.IO.File.ReadAllText(file)) ?? new GameSettings() : new GameSettings();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return new GameSettings();
        }
    }

    /// <summary>Writes the settings to a folder. False if it couldn't; the settings still hold for this run.</summary>
    public bool Save(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            System.IO.File.WriteAllText(Path.Combine(folder, FileName), JsonSerializer.Serialize(this, Indented));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private const string FileName = "settings.json";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };
}