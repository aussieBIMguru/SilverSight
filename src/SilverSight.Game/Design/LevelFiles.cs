using SilverSight.Sim.World;

namespace SilverSight.Game.Design;

/// <summary>
/// Levels from files: <c>assets/levels/custom/&lt;name&gt;.json</c>. The first release had a level designer that saved them there (R11, taken
/// out in R60); what somebody made with it is still read, and still lies on their desk. Nothing here writes.
/// </summary>
/// <param name="folder">The folder they are kept in. It need not be there.</param>
public sealed class LevelFiles(string folder)
{
    /// <summary>The folder under the levels folder that holds them.</summary>
    public const string CustomFolder = "custom";

    /// <summary>The longest a level's name may be.</summary>
    public const int LongestName = 40;

    /// <summary>The folder they are kept in.</summary>
    public string Folder { get; } = folder;

    /// <summary>The usual place: <c>assets/levels/custom</c> in the repository when the game is run from a build inside it; otherwise beside the exe.</summary>
    public static LevelFiles Default()
    {
        DirectoryInfo? above = new(AppContext.BaseDirectory);
        while (above is not null)
        {
            if (File.Exists(Path.Combine(above.FullName, "SilverSight.sln")))
            {
                return new LevelFiles(Path.Combine(above.FullName, "assets", "levels", CustomFolder));
            }

            above = above.Parent;
        }

        return new LevelFiles(Path.Combine(AppContext.BaseDirectory, "assets", "levels", CustomFolder));
    }

    /// <summary>
    /// Whether a name can be a level's: letters, digits, hyphens and underscores only, so it is a file name
    /// on any disk and can't point anywhere else.
    /// </summary>
    public static bool IsName(string? name) =>
        !string.IsNullOrEmpty(name) && name.Length <= LongestName && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>The file a level of a name is in.</summary>
    public string PathOf(string name) => Path.Combine(Folder, name + ".json");

    /// <summary>The names of the levels here, in order.</summary>
    public IReadOnlyList<string> Names()
    {
        try
        {
            if (!Directory.Exists(Folder))
            {
                return [];
            }

            return [.. Directory.GetFiles(Folder, "*.json").Select(Path.GetFileNameWithoutExtension)
                .Where(name => name is not null && IsName(name)).Select(name => name!).Order(StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Reads a level. Null, with the reasons, if there is none of that name or it can't be read.</summary>
    public LevelDef? Load(string name, List<string> problems)
    {
        if (!IsName(name))
        {
            problems.Add($"'{name}' can't be a level's name: use letters, digits, - and _ only.");
            return null;
        }

        string path = PathOf(name);
        try
        {
            if (!File.Exists(path))
            {
                problems.Add($"There is no file {Path.GetFileName(path)}.");
                return null;
            }

            return LevelJson.Read(File.ReadAllText(path), problems);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            problems.Add($"Couldn't read {Path.GetFileName(path)}: {error.Message}");
            return null;
        }
    }
}
