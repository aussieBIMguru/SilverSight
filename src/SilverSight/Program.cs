namespace SilverSight;

/// <summary>Starts the game and reports a crash instead of vanishing.</summary>
internal static class Program
{
    /// <summary>Returns 0 on a clean exit and 1 on a crash, so scripts can tell.</summary>
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            using var game = new GameHost(LaunchOptions.Parse(args));
            game.Run();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            TryWriteCrashLog(error);
            return 1;
        }
    }

    /// <summary>Writes crash.log beside the exe. A failure here must not hide the original error.</summary>
    private static void TryWriteCrashLog(Exception error)
    {
        try
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "crash.log"), error.ToString());
        }
        catch (Exception writeError) when (writeError is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn't write crash.log: {writeError.Message}");
        }
    }
}
