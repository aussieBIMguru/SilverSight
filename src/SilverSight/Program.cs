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
    /// writes the clip into the repository's <c>assets/voices</c>. No window. The speech program is Piper,
    /// with one voice model for each speaker; it is run by hand and never shipped (tools/voicegen/README.md).
    /// </summary>
    /// <param name="speechProgram">Where piper.exe is. Its voice models are looked for in a <c>voices</c> folder beside its own folder, or inside it.</param>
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

        string home = Path.GetDirectoryName(Path.GetFullPath(speechProgram))!;
        string models = Directory.Exists(Path.Combine(home, "voices")) ? Path.Combine(home, "voices") : Path.Combine(Path.GetDirectoryName(home) ?? home, "voices");
        string folder = Path.Combine(Path.GetDirectoryName(textures)!, "voices");
        string scratch = Path.Combine(Path.GetTempPath(), "silversight-voice.wav");
        int made = 0;
        try
        {
            Directory.CreateDirectory(folder);
            IReadOnlyList<SilverSight.Game.Audio.VoiceLine> lines = SilverSight.Game.Audio.Voices.AllLines();
            foreach (SilverSight.Game.Audio.VoiceLine line in lines)
            {
                // A clip that is already there is kept: the speech is a little different every time it is
                // made, and a new level should add its few lines, not remake everyone's. Delete one to redo it.
                if (File.Exists(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(line.Voice, line.Text) + ".wav")))
                {
                    made++;
                    continue;
                }

                SilverSight.Game.Audio.VoiceCast cast = SilverSight.Game.Audio.Voices.CastOf(line.Voice);
                string model = Path.Combine(models, cast.Model + ".onnx");
                if (!File.Exists(model))
                {
                    Console.Error.WriteLine($"There is no voice model {model}.");
                    return 1;
                }

                // A shout is quicker and less even; the rest is as the model speaks it.
                System.Diagnostics.ProcessStartInfo start = new(speechProgram)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true, RedirectStandardOutput = true,
                    WorkingDirectory = home,
                };
                string pace = (cast.Pace * (line.Shout ? 0.88f : 1f)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                foreach (string argument in (string[])["-m", model, "-f", scratch, "--length_scale", pace, "--noise_scale", line.Shout ? "0.9" : "0.72", "--noise_w", line.Shout ? "0.95" : "0.85"])
                {
                    start.ArgumentList.Add(argument);
                }

                File.Delete(scratch);
                using System.Diagnostics.Process? run = System.Diagnostics.Process.Start(start);
                if (run is null)
                {
                    Console.Error.WriteLine("The speech program wouldn't start.");
                    return 1;
                }

                // The words go in as plain UTF-8 with no mark in front: it reads a line and speaks it.
                byte[] words = new System.Text.UTF8Encoding(false).GetBytes(line.Text + "\n");
                run.StandardInput.BaseStream.Write(words, 0, words.Length);
                run.StandardInput.Close();
                run.StandardError.ReadToEnd();
                run.StandardOutput.ReadToEnd();
                if (!run.WaitForExit(60000) || run.ExitCode != 0)
                {
                    Console.Error.WriteLine($"The speech program failed on: {line.Text}");
                    continue;
                }

                if (!SilverSight.Engine.Audio.WavFile.TryRead(scratch, out short[] raw, out int rate, out string why))
                {
                    Console.Error.WriteLine($"Couldn't read what it said for '{line.Text}': {why}");
                    continue;
                }

                short[] clip = SilverSight.Game.Audio.Voices.Treat(raw, rate, line.Shout, SilverSight.Game.Audio.Voices.IsRadio(line.Voice), out int clipRate, cast.Pitch);
                SilverSight.Engine.Audio.Synth.SaveWav(Path.Combine(folder, SilverSight.Game.Audio.Voices.Name(line.Voice, line.Text) + ".wav"), clip, clipRate);
                made++;
            }

            Console.WriteLine($"Made {made} of {lines.Count} clips in {folder}");
            return made == lines.Count ? 0 : 1;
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
