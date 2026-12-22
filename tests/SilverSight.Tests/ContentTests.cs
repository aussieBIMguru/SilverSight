namespace SilverSight.Tests;

/// <summary>Keeps the engine's content list and its files in step, so a missing shader fails a test, not a run.</summary>
public sealed class ContentTests
{
    private static readonly string ContentFolder = Path.Combine(FindRepoRoot(), "src", "SilverSight.Engine", "Content");

    [Fact]
    public void EveryBuildEntry_PointsAtAFileThatExists()
    {
        IEnumerable<string> missing = BuildEntries()
            .Where(entry => !File.Exists(Path.Combine(ContentFolder, entry)));

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryShaderFile_IsListedForBuilding()
    {
        HashSet<string> listed = new(BuildEntries(), StringComparer.OrdinalIgnoreCase);

        IEnumerable<string> unlisted = Directory
            .EnumerateFiles(ContentFolder, "*.fx", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(ContentFolder, path).Replace('\\', '/'))
            .Where(relative => !listed.Contains(relative));

        Assert.Empty(unlisted);
    }

    /// <summary>The paths after each <c>/build:</c> line in Content.mgcb.</summary>
    private static IEnumerable<string> BuildEntries()
    {
        const string prefix = "/build:";
        return File.ReadLines(Path.Combine(ContentFolder, "Content.mgcb"))
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .Select(line => line[prefix.Length..].Trim());
    }

    /// <summary>Walks up from the test binaries to the folder holding SilverSight.sln.</summary>
    private static string FindRepoRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SilverSight.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("SilverSight.sln not found above the test binaries.");
    }
}
