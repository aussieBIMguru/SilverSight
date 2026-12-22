namespace SilverSight;

/// <summary>Starts the game and reports a crash instead of vanishing.</summary>
internal static class Program
{
    /// <summary>Returns 0 on a clean exit and 1 on a crash, so scripts can tell.</summary>
    [STAThread]
    private static int Main(string[] args)
    {
        GameHost? game = null;
        Exception? runError = null;
        try
        {
            game = new GameHost(LaunchOptions.Parse(args));
            game.Run();
        }
        catch (Exception error)
        {
            runError = error;
        }

        // Shut down separately: with `using`, an error while disposing would replace the one that caused it.
        Exception? shutdownError = null;
        try
        {
            game?.Dispose();
        }
        catch (Exception error)
        {
            shutdownError = error;
        }

        if (runError is null && shutdownError is null)
        {
            return 0;
        }

        Exception reported = runError is not null && shutdownError is not null
            ? new AggregateException("The game crashed, then failed to shut down.", runError, shutdownError)
            : (runError ?? shutdownError)!;
        Console.Error.WriteLine(reported);
        TryWriteCrashLog(reported);
        return 1;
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
