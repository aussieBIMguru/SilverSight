namespace SilverSight;

/// <summary>Starts the game and reports a crash instead of vanishing.</summary>
internal static class Program
{
    /// <summary>Returns 0 on a clean exit and 1 on a crash, so scripts can tell.</summary>
    [STAThread]
    private static int Main(string[] args)
    {
        LaunchOptions options = LaunchOptions.Parse(args);
        if (options.DumpSoundsPath is string folder)
        {
            return DumpSounds(folder);
        }

        if (options.DumpLevelsPath is string levels)
        {
            return DumpLevels(levels);
        }

        GameHost? game = null;
        Exception? runError = null;
        try
        {
            game = new GameHost(options);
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

    /// <summary>
    /// Renders every sound to a WAV file in a folder, without opening a window, so the sounds can be listened
    /// to and compared in any player.
    /// </summary>
    private static int DumpSounds(string folder)
    {
        try
        {
            foreach (SilverSight.Engine.Audio.SfxPreset preset in SilverSight.Game.Audio.Sounds.All)
            {
                short[] samples = SilverSight.Engine.Audio.Synth.Render(preset);
                SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, preset.Name + ".wav"), samples);
                SilverSight.Engine.Audio.Synth.SaveWav(
                    Path.Combine(folder, "muffled", preset.Name + ".wav"), SilverSight.Engine.Audio.Synth.Muffle(samples));
            }

            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.Intro + ".wav"), SilverSight.Game.Audio.Music.RenderIntro());
            SilverSight.Engine.Audio.Synth.SaveWav(
                Path.Combine(folder, SilverSight.Game.Audio.Music.TitleChord + ".wav"), SilverSight.Engine.Audio.Synth.Render(SilverSight.Game.Audio.Music.TitlePreset));
            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.Desk + ".wav"), SilverSight.Game.Audio.Music.RenderDesk());
            Console.WriteLine($"Wrote {SilverSight.Game.Audio.Sounds.All.Count} sounds to {Path.GetFullPath(folder)}");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn't write the sounds: {error.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Writes the rig, with everyone on it, as a level file, without opening a window. The C# builder is the
    /// source; this is how the file in <c>assets/levels</c> is brought back into step with it.
    /// </summary>
    private static int DumpLevels(string folder)
    {
        try
        {
            SilverSight.Sim.World.LevelDef rig = SilverSight.Sim.Levels.HalcyonRig.Build(out _, SilverSight.Sim.Levels.RigGuards.All);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, SilverSight.Sim.Levels.HalcyonRig.LevelFileName);
            File.WriteAllText(path, SilverSight.Sim.World.LevelJson.Write(rig));
            Console.WriteLine($"Wrote {Path.GetFullPath(path)}");

            // The designer's worked example goes with the designer's own levels.
            string custom = Path.Combine(folder, SilverSight.Game.Design.LevelFiles.CustomFolder);
            Directory.CreateDirectory(custom);
            string example = Path.Combine(custom, SilverSight.Game.Design.ExampleLevel.Name + ".json");
            File.WriteAllText(example, SilverSight.Sim.World.LevelJson.Write(SilverSight.Game.Design.ExampleLevel.Build()));
            Console.WriteLine($"Wrote {Path.GetFullPath(example)}");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn't write the level: {error.Message}");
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
