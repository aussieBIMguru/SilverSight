namespace SilverSight.Tests;

/// <summary>Finds the repository from the test binaries, for tests that check files in it.</summary>
internal static class RepoPaths
{
    /// <summary>The folder holding SilverSight.sln.</summary>
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SilverSight.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("SilverSight.sln not found above the test binaries.");
    }
}
