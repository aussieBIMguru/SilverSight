using SilverSight.Sim.World;

namespace SilverSight.Game.Design;

/// <summary>
/// The designer's levels on disk (R11): <c>assets/levels/custom/&lt;name&gt;.json</c>. Nothing here ever
/// writes outside that folder, so the rig's own file, which belongs to its builder, can't be saved over.
/// Saving never loses work: the new file is written whole beside the old one before it takes its place, and
/// the old one is kept as <c>.bak</c>.
/// </summary>
/// <param name="folder">The folder the designer's levels are kept in. Made on the first save.</param>
public sealed class LevelFiles(string folder)
{
    /// <summary>The folder under the levels folder that holds the designer's own.</summary>
    public const string CustomFolder = "custom";

    /// <summary>The longest a level's name may be.</summary>
    public const int LongestName = 40;

    /// <summary>The folder the designer's levels are kept in.</summary>
    public string Folder { get; } = folder;

    /// <summary>
    /// The usual place: <c>assets/levels/custom</c> in the repository when the game is run from a build
    /// inside it, so a level saved while developing is where git can see it; otherwise beside the exe.
    /// </summary>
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

    /// <summary>The file a level of a name is saved in.</summary>
    public string PathOf(string name) => Path.Combine(Folder, name + ".json");

    /// <summary>The file the last save of a level was moved to.</summary>
    public string BackupOf(string name) => Path.Combine(Folder, name + ".json.bak");

    /// <summary>The file a level's unsaved work is kept in between saves.</summary>
    public string AutosaveOf(string name) => Path.Combine(Folder, name + ".autosave.json");

    /// <summary>The names of the levels saved here, in order.</summary>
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

    /// <summary>True if a level of this name has been saved.</summary>
    public bool Exists(string name) => IsName(name) && File.Exists(PathOf(name));

    /// <summary>
    /// Saves a level. The last save, if there was one, becomes the backup; the autosave, now out of date, is
    /// removed. Returns false, with the reason, if it couldn't be written; what was on disk is then untouched.
    /// </summary>
    public bool Save(string name, LevelDef level, out string problem)
    {
        if (!Write(name, PathOf(name), level, keepBackup: true, out problem))
        {
            return false;
        }

        try
        {
            File.Delete(AutosaveOf(name));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The save itself is safe. A stale autosave is only offered again next time, and can be refused.
        }

        return true;
    }

    /// <summary>Keeps unsaved work beside the saved level, without touching the saved level or its backup.</summary>
    public bool Autosave(string name, LevelDef level, out string problem) => Write(name, AutosaveOf(name), level, keepBackup: false, out problem);

    /// <summary>
    /// True if there is unsaved work from an earlier session newer than the saved level: the designer was
    /// closed, or fell over, with changes not saved.
    /// </summary>
    public bool HasNewerAutosave(string name)
    {
        try
        {
            string autosave = AutosaveOf(name);
            return IsName(name) && File.Exists(autosave)
                && (!File.Exists(PathOf(name)) || File.GetLastWriteTimeUtc(autosave) > File.GetLastWriteTimeUtc(PathOf(name)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Reads a saved level. Null, with the reasons, if there is none of that name or it can't be read.</summary>
    public LevelDef? Load(string name, List<string> problems) => Read(name, PathOf(name), problems);

    /// <summary>Reads a level's autosave.</summary>
    public LevelDef? LoadAutosave(string name, List<string> problems) => Read(name, AutosaveOf(name), problems);

    /// <summary>Reads the backup of a level: the save before the last.</summary>
    public LevelDef? LoadBackup(string name, List<string> problems) => Read(name, BackupOf(name), problems);

    private static LevelDef? Read(string name, string path, List<string> problems)
    {
        if (!IsName(name))
        {
            problems.Add($"'{name}' can't be a level's name: use letters, digits, - and _ only.");
            return null;
        }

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

    /// <summary>
    /// Writes a level to a file by way of a temporary one beside it: the file is never seen half written,
    /// and a failure part way leaves what was there.
    /// </summary>
    private bool Write(string name, string path, LevelDef level, bool keepBackup, out string problem)
    {
        problem = string.Empty;
        if (!IsName(name))
        {
            problem = $"'{name}' can't be a level's name: use letters, digits, - and _ only.";
            return false;
        }

        string temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(temporary, LevelJson.Write(level with { Id = name }));

            // What was just written must read back, or it doesn't replace anything.
            List<string> readBack = [];
            if (LevelJson.Read(File.ReadAllText(temporary), readBack) is null)
            {
                File.Delete(temporary);
                problem = "What was written didn't read back: " + string.Join(" ", readBack);
                return false;
            }

            if (File.Exists(path))
            {
                File.Replace(temporary, path, keepBackup ? BackupOf(name) : null);
            }
            else
            {
                File.Move(temporary, path);
            }

            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            problem = $"Couldn't save {Path.GetFileName(path)}: {error.Message}";
            return false;
        }
    }
}
