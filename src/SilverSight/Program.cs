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

        if (options.DumpRiffsPath is string riffs)
        {
            return DumpRiffs(riffs);
        }

        if (options.DumpLevelsPath is string levels)
        {
            return DumpLevels(levels);
        }

        if (options.MakeVoicesWith is string speechProgram)
        {
            return VoiceMaker.Run(speechProgram);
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
            foreach (SilverSight.Engine.Audio.SfxPreset preset in SilverSight.Game.Audio.Sounds.All.Concat(SilverSight.Game.Audio.Sounds.Storm))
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
            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.Dossier + ".wav"), SilverSight.Game.Audio.Music.RenderDossier());
            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.LevelCalm + ".wav"), SilverSight.Game.Audio.Music.RenderLevelCalm());
            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.LevelTense + ".wav"), SilverSight.Game.Audio.Music.RenderLevelTense());
            SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Music.Credits + ".wav"), SilverSight.Game.Audio.Music.RenderCredits());
            Console.WriteLine($"Wrote {SilverSight.Game.Audio.Sounds.All.Count} sounds to {Path.GetFullPath(folder)}");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn't write the sounds: {error.Message}");
            return 1;
        }
    }

    /// <summary>Renders Eaglet's candidate riffs, three pieces each, to WAV files in a folder, without opening a window.</summary>
    private static int DumpRiffs(string folder)
    {
        try
        {
            for (int i = 0; i < SilverSight.Game.Audio.Music.EagletCandidates.Count; i++)
            {
                SilverSight.Game.Audio.Music.EagletCandidate riff = SilverSight.Game.Audio.Music.EagletCandidates[i];
                string name = Path.Combine(folder, $"{i + 1}_{riff.Name}");
                SilverSight.Engine.Audio.Synth.SaveWav(name + "_alone.wav", SilverSight.Game.Audio.Music.RenderEagletAlone(riff));
                SilverSight.Engine.Audio.Synth.SaveWav(name + "_band.wav", SilverSight.Game.Audio.Music.RenderEagletBand(riff).Loop);
                SilverSight.Engine.Audio.Synth.SaveWav(name + "_with_sparrow.wav", SilverSight.Game.Audio.Music.RenderEagletWithSparrow(riff).Loop);
            }

            Console.WriteLine($"Wrote {SilverSight.Game.Audio.Music.EagletCandidates.Count} riffs to {Path.GetFullPath(folder)}");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Couldn't write the riffs: {error.Message}");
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
