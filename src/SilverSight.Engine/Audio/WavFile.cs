using System.Buffers.Binary;

namespace SilverSight.Engine.Audio;

/// <summary>
/// Reads plain WAV files: 16-bit PCM, one channel or two (mixed down to one). Enough for sounds we have made
/// ourselves and saved with <see cref="Synth.SaveWav"/>, and for a speech tool's output. Never throws for a
/// bad file: it says no.
/// </summary>
public static class WavFile
{
    /// <summary>Reads a file. False, with why, if it is not a WAV this reader understands.</summary>
    /// <param name="path">The file.</param>
    /// <param name="samples">Its samples, mono.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="why">Why not, when false.</param>
    public static bool TryRead(string path, out short[] samples, out int sampleRate, out string why)
    {
        samples = [];
        sampleRate = 0;
        try
        {
            return TryParse(File.ReadAllBytes(path), out samples, out sampleRate, out why);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            why = error.Message;
            return false;
        }
    }

    /// <summary>Reads a WAV from its bytes.</summary>
    public static bool TryParse(ReadOnlySpan<byte> bytes, out short[] samples, out int sampleRate, out string why)
    {
        samples = [];
        sampleRate = 0;
        why = string.Empty;
        if (bytes.Length < 12 || !bytes[..4].SequenceEqual("RIFF"u8) || !bytes.Slice(8, 4).SequenceEqual("WAVE"u8))
        {
            why = "Not a WAV file.";
            return false;
        }

        int channels = 0, bits = 0, format = 0;
        int at = 12;
        while (at + 8 <= bytes.Length)
        {
            ReadOnlySpan<byte> id = bytes.Slice(at, 4);
            int size = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(at + 4, 4));
            int body = at + 8;

            // A tool writing to a pipe can leave the data's size as "unknown": take what is there.
            if (size < 0 || body + size > bytes.Length)
            {
                size = bytes.Length - body;
            }

            if (id.SequenceEqual("fmt "u8) && size >= 16)
            {
                format = BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(body, 2));
                channels = BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(body + 2, 2));
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(body + 4, 4));
                bits = BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(body + 14, 2));
            }
            else if (id.SequenceEqual("data"u8))
            {
                if (format != 1 || bits != 16 || channels is < 1 or > 2 || sampleRate <= 0)
                {
                    why = "Only 16-bit PCM with one or two channels is read.";
                    return false;
                }

                int frames = size / (2 * channels);
                samples = new short[frames];
                for (int i = 0; i < frames; i++)
                {
                    int sum = 0;
                    for (int c = 0; c < channels; c++)
                    {
                        sum += BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(body + (i * channels + c) * 2, 2));
                    }

                    samples[i] = (short)(sum / channels);
                }

                return true;
            }

            // Chunks are padded to an even length.
            at = body + size + (size & 1);
        }

        why = "It has no sound in it.";
        return false;
    }
}
