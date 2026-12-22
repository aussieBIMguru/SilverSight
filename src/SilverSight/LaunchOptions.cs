using System.Globalization;
using System.Numerics;

namespace SilverSight;

/// <summary>A camera placement given on the command line.</summary>
/// <param name="Position">Eye position in metres.</param>
/// <param name="YawDegrees">Turn; positive is left, 0 faces −Z.</param>
/// <param name="PitchDegrees">Tilt; positive is up.</param>
public readonly record struct ViewPlacement(Vector3 Position, float YawDegrees, float PitchDegrees);

/// <summary>What the command line asked for.</summary>
/// <param name="SmokePath">
/// When set, run for a moment, save the low-res picture here (and the window beside it) and exit.
/// </param>
/// <param name="View">When set, the camera starts here instead of the scene's spawn point.</param>
/// <param name="FourByThree">Start at 320×240 instead of 426×240.</param>
/// <param name="Warnings">Arguments that couldn't be read; reported, never fatal.</param>
public sealed record LaunchOptions(string? SmokePath, ViewPlacement? View, bool FourByThree, IReadOnlyList<string> Warnings)
{
    private const string DefaultSmokePath = "smoke.png";

    /// <summary>
    /// Reads the arguments: <c>--smoke [file.png]</c>, <c>--view x,y,z,yaw,pitch</c> (degrees) and <c>--4x3</c>.
    /// Unknown arguments are ignored; malformed ones are skipped with a warning.
    /// </summary>
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        string? smokePath = null;
        ViewPlacement? view = null;
        bool fourByThree = false;
        List<string> warnings = [];

        for (int i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--smoke":
                    smokePath = HasValue(args, i) ? args[++i] : DefaultSmokePath;
                    break;

                case "--view":
                    if (HasValue(args, i) && TryParseView(args[i + 1], out ViewPlacement placement))
                    {
                        view = placement;
                        i++;
                    }
                    else
                    {
                        warnings.Add("--view needs x,y,z,yaw,pitch (metres and degrees), e.g. --view 0,1.6,-9,180,0");
                    }

                    break;

                case "--4x3":
                    fourByThree = true;
                    break;
            }
        }

        return new LaunchOptions(smokePath, view, fourByThree, warnings);
    }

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
