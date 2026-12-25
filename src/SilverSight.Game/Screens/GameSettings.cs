using System.Text.Json;

namespace SilverSight.Game.Screens;

/// <summary>
/// What the player has set, for every file alike (R14 P6): kept beside the save files and read at launch.
/// The same list is on the file drawer's sheet and under OPTIONS on the pause menu (R35).
/// </summary>
public sealed record GameSettings
{
    /// <summary>The top of the two volumes' scale, and of the mouse's: each is a whole number up to this.</summary>
    public const int Steps = 10;

    /// <summary>The mouse's setting at which it turns as <see cref="Input.LookTuning"/> says: half way up the scale.</summary>
    public const int UsualMouse = 5;

    /// <summary>What the name of every piece of music begins with: how the sound player tells music from the rest.</summary>
    public const string MusicPrefix = "music_";

    /// <summary>Flashes and shake: the white of a shot at the lens, the red wash and the jolt of a hit. Off for anyone they trouble.</summary>
    public bool Flashes { get; init; } = true;

    /// <summary>Guards and the radio speak words. Off, they murmur as they first did (Gavin: "we can always option gate noises vs voices").</summary>
    public bool SpokenVoices { get; init; } = true;

    /// <summary>Music: the theme, the desk, the dossier and the level.</summary>
    public bool Music { get; init; } = true;

    /// <summary>How loud the music is, 0 to <see cref="Steps"/>. The top is as it was composed.</summary>
    public int MusicVolume { get; init; } = Steps;

    /// <summary>How loud everything that is not music is, 0 to <see cref="Steps"/>.</summary>
    public int SoundVolume { get; init; } = Steps;

    /// <summary>How far the view turns for a movement of the mouse, 1 to <see cref="Steps"/>; <see cref="UsualMouse"/> is the tuned speed.</summary>
    public int MouseSensitivity { get; init; } = UsualMouse;

    /// <summary>Pushing the mouse or the stick forward looks down.</summary>
    public bool InvertLook { get; init; }

    /// <summary>The music's level as a share of full, 0 to 1; nothing when music is switched off.</summary>
    public float MusicGain => Music ? Math.Clamp(MusicVolume, 0, Steps) / (float)Steps : 0f;

    /// <summary>The level of every other sound as a share of full, 0 to 1.</summary>
    public float SoundGain => Math.Clamp(SoundVolume, 0, Steps) / (float)Steps;

    /// <summary>What the mouse's turn is multiplied by: 1 at <see cref="UsualMouse"/>, a fifth of that at the bottom, twice it at the top.</summary>
    public float MouseScale => Math.Clamp(MouseSensitivity, 1, Steps) / (float)UsualMouse;

    /// <summary>The settings, as lines to show: a name and what it is set to (ON, OFF or a number).</summary>
    public IReadOnlyList<(string Name, string Value)> Lines =>
    [
        ("Flashes and shake", OnOff(Flashes)), ("Spoken voices", OnOff(SpokenVoices)), ("Music", OnOff(Music)),
        ("Music volume", $"{MusicVolume}"), ("Sound volume", $"{SoundVolume}"),
        ("Mouse speed", $"{MouseSensitivity}"), ("Invert look", OnOff(InvertLook)),
    ];

    /// <summary>The same with one line switched over, or stepped up one and round to the bottom at the top: what Confirm does.</summary>
    public GameSettings Toggled(int line) => Changed(line, 1, round: true);

    /// <summary>
    /// The same with one line changed. A switch goes over whichever way it is pushed; a number goes up or
    /// down by one and stops at its ends, or with <paramref name="round"/> goes round them.
    /// </summary>
    /// <param name="line">Which line of <see cref="Lines"/>.</param>
    /// <param name="by">Up (positive) or down.</param>
    /// <param name="round">Past the top comes the bottom, and the other way.</param>
    public GameSettings Changed(int line, int by, bool round = false) => line switch
    {
        0 => this with { Flashes = !Flashes },
        1 => this with { SpokenVoices = !SpokenVoices },
        2 => this with { Music = !Music },
        3 => this with { MusicVolume = Stepped(MusicVolume, by, 0, round) },
        4 => this with { SoundVolume = Stepped(SoundVolume, by, 0, round) },
        5 => this with { MouseSensitivity = Stepped(MouseSensitivity, by, 1, round) },
        6 => this with { InvertLook = !InvertLook },
        _ => this,
    };

    private static string OnOff(bool on) => on ? "ON" : "OFF";

    private static int Stepped(int value, int by, int least, bool round)
    {
        int next = Math.Clamp(value, least, Steps) + Math.Sign(by);
        return round ? next > Steps ? least : next < least ? Steps : next : Math.Clamp(next, least, Steps);
    }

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
