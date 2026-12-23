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

        if (options.MakeVoicesWith is string speechProgram)
        {
            return MakeVoices(speechProgram);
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
    /// Makes the clip for every spoken line: runs the speech program once a line, treats what it says, and
    /// writes the clip into the repository's <c>assets/voices</c>. No window. The speech program is eSpeak NG,
    /// run by hand and never shipped (tools/voicegen/README.md).
    /// </summary>
    private static int MakeVoices(string speechProgram)
    {
        if (!File.Exists(speechProgram))
        {
            Console.Error.WriteLine($"There is no speech program at {speechProgram}.");
            return 1;
        }

        string? textures = SilverSight.Game.Art.TextureFiles.FindTexturesFolder();
        if (textures is null)
        {
            Console.Error.WriteLine("The repository's assets folder wasn't found.");
            return 1;
        }

        string folder = Path.Combine(Path.GetDirectoryName(textures)!, "voices");
        string scratch = Path.Combine(Path.GetTempPath(), "silversight-voice.wav");
        int made = 0;
        try
        {
            foreach (SilverSight.Game.Audio.VoiceLine line in SilverSight.Game.Audio.Voices.AllLines())
            {
                // Two men and a handler: a variant of the British voice each, at his own pitch and pace.
                (string variant, int pitch, int speed) = line.Voice switch
                {
                    SilverSight.Game.Audio.Voices.GuardA => ("en-gb-x-rp+m3", 34, 150),
                    SilverSight.Game.Audio.Voices.GuardB => ("en-gb+m7", 46, 158),
                    _ => ("en-gb-x-rp+m2", 30, 146),
                };
                System.Diagnostics.ProcessStartInfo start = new(speechProgram) { UseShellExecute = false, CreateNoWindow = true };
                // Unpacked and not installed, it has to be told where its own data is: beside it.
                start.ArgumentList.Add("--path=" + Path.GetDirectoryName(Path.GetFullPath(speechProgram)));

                // As much rise and fall as it will give (-P is the pitch's range), slower than its habit, and
                // a shout marked as one so it leans on the words. Marked-up text needs -m.
                string words = System.Net.WebUtility.HtmlEncode(line.Text);
                string marked = line.Shout
                    ? $"<prosody range=\"x-high\"><emphasis level=\"strong\">{words}</emphasis></prosody>"
                    : $"<prosody range=\"x-high\">{words}</prosody>";
                foreach (string argument in (string[])["-v", variant, "-p", $"{pitch + (line.Shout ? 10 : 0)}", "-P", "88", "-s", $"{speed + (line.Shout ? 14 : 0)}", "-a", "150", "-m", "-w", scratch, marked])
                {
                    start.ArgumentList.Add(argument);
                }

                using System.Diagnostics.Process? run = System.Diagnostics.Process.Start(start);
                if (run is null || !run.WaitForExit(20000) || run.ExitCode != 0)
                {
                    Console.Error.WriteLine($"The speech program failed on: {line.Text}");
                    continue;
                }

                if (!SilverSight.Engine.Audio.WavFile.TryRead(scratch, out short[] raw, out int rate, out string why))
                {
                    Console.Error.WriteLine($"Couldn't read what it said for '{line.Text}': {why}");
                    continue;
                }

                short[] clip = SilverSight.Game.Audio.Voices.Treat(raw, rate, line.Shout, line.Voice == SilverSight.Game.Audio.Voices.Radio, out int clipRate);
                SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(line.Voice, line.Text) + ".wav"), clip, clipRate);
                made++;
            }

            Console.WriteLine($"Made {made} of {SilverSight.Game.Audio.Voices.AllLines().Count} clips in {folder}");
            return made > 0 ? 0 : 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Console.Error.WriteLine($"Couldn't make the voices: {error.Message}");
            return 1;
        }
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
