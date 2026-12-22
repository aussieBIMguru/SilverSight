using System.Buffers.Binary;
using System.IO.Compression;

namespace SilverSight.TextureGen;

/// <summary>
/// Writes and reads the one kind of PNG this tool makes: 8-bit RGBA, no interlace, no row filters. Enough
/// for small textures, and it needs no library. The reader is only for checking the tool's own files; the
/// game reads PNGs (including hand-painted ones in any flavour) through MonoGame.
/// </summary>
public static class Png
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>Encodes a canvas as PNG bytes.</summary>
    public static byte[] Encode(Canvas canvas)
    {
        using MemoryStream output = new();
        output.Write(Signature);

        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, canvas.Width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], canvas.Height);
        header[8] = 8;  // bits per channel
        header[9] = 6;  // colour type: RGBA
        header[10] = 0; // compression
        header[11] = 0; // filter method
        header[12] = 0; // no interlace
        WriteChunk(output, "IHDR", header);

        // Each row starts with a filter byte; 0 means the row is stored as it is.
        byte[] raw = new byte[canvas.Height * (1 + canvas.Width * 4)];
        int at = 0;
        ReadOnlySpan<Rgba> pixels = canvas.Pixels;
        for (int y = 0; y < canvas.Height; y++)
        {
            raw[at++] = 0;
            for (int x = 0; x < canvas.Width; x++)
            {
                Rgba pixel = pixels[y * canvas.Width + x];
                raw[at++] = pixel.R;
                raw[at++] = pixel.G;
                raw[at++] = pixel.B;
                raw[at++] = pixel.A;
            }
        }

        using MemoryStream packed = new();
        using (ZLibStream zlib = new(packed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write(raw);
        }

        WriteChunk(output, "IDAT", packed.ToArray());
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    /// <summary>Writes a canvas to a PNG file, creating its folder if needed.</summary>
    public static void Save(string path, Canvas canvas)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path, Encode(canvas));
    }

    /// <summary>
    /// Decodes a PNG written by <see cref="Encode"/>. Returns null for anything else (another colour type,
    /// filtered rows, a damaged file) rather than throwing.
    /// </summary>
    public static Canvas? Decode(ReadOnlySpan<byte> file)
    {
        if (file.Length < Signature.Length || !file[..Signature.Length].SequenceEqual(Signature))
        {
            return null;
        }

        int width = 0, height = 0;
        using MemoryStream packed = new();
        int at = Signature.Length;
        while (at + 12 <= file.Length)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file[at..]);
            string type = System.Text.Encoding.ASCII.GetString(file.Slice(at + 4, 4));
            if (length < 0 || at + 12 + length > file.Length)
            {
                return null;
            }

            ReadOnlySpan<byte> data = file.Slice(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                if (data[8] != 8 || data[9] != 6 || data[12] != 0)
                {
                    return null;
                }
            }
            else if (type == "IDAT")
            {
                packed.Write(data);
            }

            at += 12 + length;
        }

        if (width <= 0 || height <= 0 || width > 4096 || height > 4096)
        {
            return null;
        }

        byte[] raw = new byte[height * (1 + width * 4)];
        packed.Position = 0;
        try
        {
            using ZLibStream zlib = new(packed, CompressionMode.Decompress);
            zlib.ReadExactly(raw);
        }
        catch (Exception error) when (error is InvalidDataException or EndOfStreamException)
        {
            return null;
        }

        Canvas canvas = new(width, height);
        for (int y = 0; y < height; y++)
        {
            int row = y * (1 + width * 4);
            if (raw[row] != 0)
            {
                return null;
            }

            for (int x = 0; x < width; x++)
            {
                int p = row + 1 + x * 4;
                canvas[x, y] = new Rgba(raw[p], raw[p + 1], raw[p + 2], raw[p + 3]);
            }
        }

        return canvas;
    }

    private static void WriteChunk(Stream output, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> four = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(four, data.Length);
        output.Write(four);

        Span<byte> name = stackalloc byte[4];
        System.Text.Encoding.ASCII.GetBytes(type, name);
        output.Write(name);
        output.Write(data);

        uint crc = Crc(name, 0xFFFFFFFFu);
        crc = Crc(data, crc) ^ 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(four, crc);
        output.Write(four);
    }

    private static uint Crc(ReadOnlySpan<byte> data, uint crc)
    {
        foreach (byte b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
