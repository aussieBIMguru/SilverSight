namespace SilverSight;

/// <summary>What the command line asked for.</summary>
/// <param name="SmokePath">
/// When set, run for a moment, save a picture here and exit. Used to check a build from a script.
/// </param>
public sealed record LaunchOptions(string? SmokePath)
{
    private const string DefaultSmokePath = "smoke.png";

    /// <summary>Reads the arguments. Unknown ones are ignored.</summary>
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        string? smokePath = null;
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] == "--smoke")
            {
                bool hasPath = i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                smokePath = hasPath ? args[++i] : DefaultSmokePath;
            }
        }

        return new LaunchOptions(smokePath);
    }
}
