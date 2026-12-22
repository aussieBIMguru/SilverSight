using System.Globalization;
using System.Numerics;

namespace SilverSight;

/// <summary>A camera placement given on the command line.</summary>
/// <param name="Position">Eye position in metres.</param>
/// <param name="YawDegrees">Turn; positive is left, 0 faces −Z.</param>
/// <param name="PitchDegrees">Tilt; positive is up.</param>
public readonly record struct ViewPlacement(Vector3 Position, float YawDegrees, float PitchDegrees);

/// <summary>What the command line asked for.</summary>
public sealed record LaunchOptions
{
    private const string DefaultSmokePath = "smoke.png";

    /// <summary>When set, run for a moment, save the low-res picture here (and the window beside it) and exit.</summary>
    public string? SmokePath { get; init; }

    /// <summary>When set, the free camera starts here instead of the player walking.</summary>
    public ViewPlacement? View { get; init; }

    /// <summary>Start at 320×240 instead of 426×240.</summary>
    public bool FourByThree { get; init; }

    /// <summary>The test bay to start in, such as <c>move</c>; null starts at the rig's usual start.</summary>
    public string? Bay { get; init; }

    /// <summary>Start with the room and portal lines showing.</summary>
    public bool MapLines { get; init; }

    /// <summary>Start with every door open, to see through them in a picture.</summary>
    public bool DoorsOpen { get; init; }

    /// <summary>Arguments that couldn't be read; reported, never fatal.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>
    /// Reads the arguments: <c>--smoke [file.png]</c>, <c>--bay name</c>, <c>--view x,y,z,yaw,pitch</c>
    /// (degrees), <c>--4x3</c>, <c>--map</c> and <c>--doors-open</c>. Unknown arguments are ignored;
    /// malformed ones are skipped with a warning.
    /// </summary>
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        LaunchOptions options = new();
        List<string> warnings = [];

        for (int i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--smoke":
                    options = options with { SmokePath = HasValue(args, i) ? args[++i] : DefaultSmokePath };
                    break;

                case "--bay":
                    if (HasValue(args, i))
                    {
                        options = options with { Bay = args[++i] };
                    }
                    else
                    {
                        warnings.Add("--bay needs a name, e.g. --bay move");
                    }

                    break;

                case "--view":
                    if (HasValue(args, i) && TryParseView(args[i + 1], out ViewPlacement placement))
                    {
                        options = options with { View = placement };
                        i++;
                    }
                    else
                    {
                        warnings.Add("--view needs x,y,z,yaw,pitch (metres and degrees), e.g. --view 0,1.6,-9,180,0");
                    }

                    break;

                case "--4x3":
                    options = options with { FourByThree = true };
                    break;

                case "--map":
                    options = options with { MapLines = true };
                    break;

                case "--doors-open":
                    options = options with { DoorsOpen = true };
                    break;
            }
        }

        return options with { Warnings = warnings };
    }

    // A value may start with a minus sign (a negative x in --view), but not with two.
    private static bool HasValue(IReadOnlyList<string> args, int i) =>
        i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);

    private static bool TryParseView(string text, out ViewPlacement placement)
    {
        placement = default;
        string[] parts = text.Split(',');
        if (parts.Length != 5)
        {
            return false;
        }

        float[] values = new float[5];
        for (int i = 0; i < 5; i++)
        {
            if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
            {
                return false;
            }
        }

        placement = new ViewPlacement(new Vector3(values[0], values[1], values[2]), values[3], values[4]);
        return true;
    }
}
