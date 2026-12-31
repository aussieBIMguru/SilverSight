using System.Diagnostics;
using System.Globalization;
using System.Text;
using SilverSight.Engine.Audio;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;

namespace SilverSight;

/// <summary>
/// Makes the clip for every spoken line: runs the speech program once a line, treats what it says, and
/// writes the clip into the repository's <c>assets/voices</c>. No window. The speech program is Piper,
/// with one voice model for each speaker; it is run by hand and never shipped (tools/voicegen/README.md).
/// </summary>
internal static class VoiceMaker
{
    /// <summary>
    /// How many times a line is tried before the shortest of them is taken. The program now and then says a short line and babbles on
    /// after it: "Down!" once took three and a half seconds.
    /// </summary>
    private const int MostTakes = 12;

    /// <summary>How many of them are as lively as the line asks. After that it is said more evenly, which is what stops the babble.</summary>
    private const int LivelyTakes = 3;

    /// <summary>How long one line may take the program, in milliseconds.</summary>
    private const int MostMilliseconds = 60000;

    /// <summary>
    /// Makes whatever is missing, and has another go at any clip far too long for its words. The rest are kept: the speech is a little
    /// different every time, and a new level should add its few lines, not remake everyone's. Delete one to redo it.
    /// </summary>
    /// <param name="speechProgram">Where piper.exe is. Its voice models are looked for in a <c>voices</c> folder beside its own folder, or inside it.</param>
    /// <returns>0 when every line has a clip.</returns>
    public static int Run(string speechProgram)
    {
        if (!File.Exists(speechProgram))
        {
            Console.Error.WriteLine($"There is no speech program at {speechProgram}.");
            return 1;
        }

        string? textures = TextureFiles.FindTexturesFolder();
        if (textures is null)
        {
            Console.Error.WriteLine("The repository's assets folder wasn't found.");
            return 1;
        }

        string home = Path.GetDirectoryName(Path.GetFullPath(speechProgram))!;
        string models = Directory.Exists(Path.Combine(home, "voices")) ? Path.Combine(home, "voices") : Path.Combine(Path.GetDirectoryName(home) ?? home, "voices");
        string folder = Path.Combine(Path.GetDirectoryName(textures)!, "voices");
        try
        {
            Directory.CreateDirectory(folder);
            IReadOnlyList<VoiceLine> lines = Voices.AllLines();
            int have = 0;
            foreach (VoiceLine line in lines)
            {
                string file = Path.Combine(folder, Voices.Name(line.Voice, line.Text) + ".wav");
                float before = WavFile.TryRead(file, out short[] kept, out int keptRate, out _) ? (float)kept.Length / keptRate : float.MaxValue;
                if (before <= Voices.LongestSeconds(line.Voice, line.Text))
                {
                    have++;
                    continue;
                }

                string model = Path.Combine(models, Voices.CastOf(line.Voice).Model + ".onnx");
                if (!File.Exists(model))
                {
                    Console.Error.WriteLine($"There is no voice model {model}.");
                    return 1;
                }

                (short[] Clip, int Rate)? best = BestTake(speechProgram, home, model, line);
                if (best is (short[] clip, int rate) && (float)clip.Length / rate < before)
                {
                    Synth.SaveWav(file, clip, rate);
                    Console.WriteLine($"{Path.GetFileName(file)}: {(float)clip.Length / rate:0.0} s{(before < float.MaxValue ? $", was {before:0.0} s" : string.Empty)}");
                }

                have += File.Exists(file) ? 1 : 0;
            }

            Console.WriteLine($"Have {have} of {lines.Count} clips in {folder}");
            return have == lines.Count ? 0 : 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Console.Error.WriteLine($"Couldn't make the voices: {error.Message}");
            return 1;
        }
    }

    /// <summary>The first take about as long as its words, or the shortest of them all; null if none could be made.</summary>
    private static (short[] Clip, int Rate)? BestTake(string speechProgram, string home, string model, in VoiceLine line)
    {
        (short[] Clip, int Rate)? best = null;
        for (int take = 0; take < MostTakes; take++)
        {
            if (Speak(speechProgram, home, model, line, steady: take >= LivelyTakes) is not (short[] clip, int rate))
            {
                return best;
            }

            if (best is null || (float)clip.Length / rate < (float)best.Value.Clip.Length / best.Value.Rate)
            {
                best = (clip, rate);
            }

            if ((float)clip.Length / rate <= Voices.LongestSeconds(line.Voice, line.Text))
            {
                break;
            }
        }

        return best;
    }

    /// <summary>One go at a line, treated and ready to keep; null, having said why, if it could not be made.</summary>
    private static (short[] Clip, int Rate)? Speak(string speechProgram, string home, string model, in VoiceLine line, bool steady)
    {
        string scratch = Path.Combine(Path.GetTempPath(), "silversight-voice.wav");
        VoiceCast cast = Voices.CastOf(line.Voice);
        ProcessStartInfo start = new(speechProgram)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true, RedirectStandardOutput = true,
            WorkingDirectory = home,
        };

        // A shout is quicker and less even; the rest is as the model speaks it.
        string pace = (cast.Pace * (line.Shout ? 0.88f : 1f)).ToString("0.###", CultureInfo.InvariantCulture);
        foreach (string argument in (string[])["-m", model, "-f", scratch, "--length_scale", pace, "--noise_scale", steady ? "0.5" : line.Shout ? "0.9" : "0.72", "--noise_w", steady ? "0.3" : line.Shout ? "0.95" : "0.85"])
        {
            start.ArgumentList.Add(argument);
        }

        File.Delete(scratch);
        using Process? run = Process.Start(start);
        if (run is null)
        {
            Console.Error.WriteLine("The speech program wouldn't start.");
            return null;
        }

        // The words go in as plain UTF-8 with no mark in front: it reads a line and speaks it. A full stop is where a babble begins, so
        // an even take is read with a breath at each instead.
        string spoken = Voices.SpokenAs(line.Text);
        string words = steady ? spoken.TrimEnd('.', '!').Replace(". ", ", ", StringComparison.Ordinal).Replace("! ", ", ", StringComparison.Ordinal) : spoken;
        run.StandardInput.BaseStream.Write(new UTF8Encoding(false).GetBytes(words + "\n"));
        run.StandardInput.Close();
        run.StandardError.ReadToEnd();
        run.StandardOutput.ReadToEnd();
        if (!run.WaitForExit(MostMilliseconds) || run.ExitCode != 0)
        {
            Console.Error.WriteLine($"The speech program failed on: {line.Text}");
            return null;
        }

        if (!WavFile.TryRead(scratch, out short[] raw, out int rate, out string why))
        {
            Console.Error.WriteLine($"Couldn't read what it said for '{line.Text}': {why}");
            return null;
        }

        short[] clip = Voices.Treat(raw, rate, line.Shout, Voices.IsRadio(line.Voice), out int clipRate, cast.Pitch);
        return (clip, clipRate);
    }
}
