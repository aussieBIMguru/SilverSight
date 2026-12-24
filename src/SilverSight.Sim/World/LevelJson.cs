using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SilverSight.Sim.World;

/// <summary>
/// Levels as JSON (BRIEF §7, D-59): a <see cref="LevelDef"/> written out and read back with nothing lost.
/// The records in <c>LevelDef.cs</c> are the format; this only says how they look in a file. The C# builders
/// are the source until the level designer takes over (R11), and a test holds the shipped file to them.
/// </summary>
public static class LevelJson
{
    /// <summary>
    /// The format's number, written at the top of every file. It goes up when a file written before could no
    /// longer be read as it stands; a reader meeting a higher number than it knows says so and stops.
    /// </summary>
    public const int Format = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Converters = { new JsonStringEnumConverter(), new Vector2Json(), new Vector3Json() },
    };

    /// <summary>Writes a level as JSON text: every field, in the records' own order, vectors on one line.</summary>
    public static string Write(LevelDef level) => JsonSerializer.Serialize(new LevelFile(Format, level), Options) + "\n";

    /// <summary>
    /// Reads a level from JSON text. Returns null, with the reason in <paramref name="problems"/>, if the text
    /// is not a level this version can read. Never throws: a broken file is something to report, not a crash.
    /// </summary>
    /// <param name="json">The text.</param>
    /// <param name="problems">Receives what was wrong, if anything.</param>
    public static LevelDef? Read(string json, List<string> problems)
    {
        try
        {
            LevelFile? file = JsonSerializer.Deserialize<LevelFile>(json, Options);
            if (file is null || file.Level is null)
            {
                problems.Add("The file holds no level.");
                return null;
            }

            if (file.Format > Format)
            {
                problems.Add($"The file is format {file.Format}; this version reads up to format {Format}.");
                return null;
            }

            if (file.Format < 1)
            {
                problems.Add($"The file says it is format {file.Format}, which is no format at all.");
                return null;
            }

            return file.Level;
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or ArgumentException or InvalidOperationException)
        {
            problems.Add($"The file is not a level: {error.Message}");
            return null;
        }
    }

    /// <summary>What a level file holds: the format's number, then the level.</summary>
    /// <param name="Format">The format's number.</param>
    /// <param name="Level">The level.</param>
    private sealed record LevelFile(int Format, LevelDef Level);

    /// <summary>A number as it is written: the shortest text that reads back to exactly the same value.</summary>
    private static string Text(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A plan point as <c>[x, z]</c>, on one line.</summary>
    private sealed class Vector2Json : JsonConverter<Vector2>
    {
        public override Vector2 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Span<float> values = stackalloc float[2];
            ReadNumbers(ref reader, values);
            return new Vector2(values[0], values[1]);
        }

        public override void Write(Utf8JsonWriter writer, Vector2 value, JsonSerializerOptions options) =>
            writer.WriteRawValue($"[{Text(value.X)}, {Text(value.Y)}]", skipInputValidation: true);
    }

    /// <summary>A point or a colour as <c>[x, y, z]</c>, on one line.</summary>
    private sealed class Vector3Json : JsonConverter<Vector3>
    {
        public override Vector3 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Span<float> values = stackalloc float[3];
            ReadNumbers(ref reader, values);
            return new Vector3(values[0], values[1], values[2]);
        }

        public override void Write(Utf8JsonWriter writer, Vector3 value, JsonSerializerOptions options) =>
            writer.WriteRawValue($"[{Text(value.X)}, {Text(value.Y)}, {Text(value.Z)}]", skipInputValidation: true);
    }

    /// <summary>Reads an array of exactly as many numbers as there is room for.</summary>
    private static void ReadNumbers(ref Utf8JsonReader reader, scoped Span<float> into)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException($"Expected [ and {into.Length} numbers.");
        }

        for (int i = 0; i < into.Length; i++)
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.Number)
            {
                throw new JsonException($"Expected {into.Length} numbers.");
            }

            into[i] = reader.GetSingle();
        }

        if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
        {
            throw new JsonException($"Expected ] after {into.Length} numbers.");
        }
    }
}
