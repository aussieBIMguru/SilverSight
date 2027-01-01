using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Screens;

/// <summary>
/// The achievements' pictures (R68): sixteen dots by sixteen, drawn as letters in the other parts of this class, one letter a dot. Each is
/// kept as runs of one colour, so a picture is a few dozen rectangles and needs no texture.
/// </summary>
public static partial class AchievementIcons
{
    /// <summary>How many dots a picture is across, and down.</summary>
    public const int Size = 16;

    /// <summary>What each letter is; a full stop is nothing at all.</summary>
    private static readonly Dictionary<char, Color> Colours = new()
    {
        ['k'] = new(28, 26, 24), ['d'] = new(74, 72, 68), ['g'] = new(133, 130, 124), ['s'] = new(191, 189, 182), ['w'] = new(247, 244, 234),
        ['r'] = new(200, 52, 44), ['R'] = new(124, 31, 28), ['o'] = new(224, 129, 42), ['y'] = new(242, 201, 60), ['Y'] = new(168, 122, 30),
        ['n'] = new(93, 165, 72), ['N'] = new(44, 94, 49), ['c'] = new(124, 200, 220), ['b'] = new(59, 118, 192), ['B'] = new(30, 60, 112),
        ['p'] = new(237, 185, 142), ['t'] = new(198, 154, 98), ['T'] = new(110, 71, 38), ['v'] = new(122, 79, 160), ['m'] = new(216, 115, 166),
    };

    private readonly record struct Run(int X, int Y, int Length, Color Colour, Color Faint);

    /// <summary>Whatever is wrong with the pictures: one the wrong size, or with a letter that is no colour. For the tests.</summary>
    public static IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>The darkest and the lightest of a picture that isn't earned.</summary>
    private static readonly Color FaintDark = new(128, 120, 100), FaintLight = new(200, 190, 162);

    // Below everything it uses: these are set in the order they are written.
    private static readonly Dictionary<string, Run[]> Drawn = Read();

    /// <summary>Whether an achievement has a picture.</summary>
    public static bool Has(string id) => Drawn.ContainsKey(id);

    /// <summary>Draws one. Nothing at all is drawn for an id with no picture.</summary>
    /// <param name="canvas">The HUD's picture.</param>
    /// <param name="id">The achievement's id.</param>
    /// <param name="x">Its left edge.</param>
    /// <param name="y">Its top edge.</param>
    /// <param name="earned">False for one that isn't: the same picture as a faint pencil sketch, with no colours.</param>
    public static void Draw(HudCanvas canvas, string id, int x, int y, bool earned = true)
    {
        if (!Drawn.TryGetValue(id, out Run[]? runs))
        {
            return;
        }

        foreach (Run run in runs)
        {
            canvas.Rect(x + run.X, y + run.Y, run.Length, 1, earned ? run.Colour : run.Faint);
        }
    }

    /// <summary>A colour as a pencil would have it: how dark it is, and nothing else.</summary>
    private static Color Pencilled(Color colour) =>
        Color.Lerp(FaintDark, FaintLight, (0.3f * colour.R + 0.59f * colour.G + 0.11f * colour.B) / 255f);

    private static Dictionary<string, Run[]> Read()
    {
        Dictionary<string, Run[]> drawn = [];
        List<string> problems = [];
        foreach ((string id, string picture) in Any.Concat(ActOne).Concat(ActTwo).Concat(ActThree))
        {
            string[] rows = picture.ReplaceLineEndings("\n").Split('\n');
            if (rows.Length != Size || rows.Any(row => row.Length != Size))
            {
                problems.Add($"{id} is not {Size} by {Size}");
                continue;
            }

            List<Run> runs = [];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size;)
                {
                    char letter = rows[y][x];
                    int from = x;
                    while (x < Size && rows[y][x] == letter)
                    {
                        x++;
                    }

                    if (letter != '.' && Colours.TryGetValue(letter, out Color colour))
                    {
                        runs.Add(new Run(from, y, x - from, colour, Pencilled(colour)));
                    }
                    else if (letter != '.')
                    {
                        problems.Add($"{id} has a '{letter}', which is no colour");
                    }
                }
            }

            drawn[id] = [.. runs];
        }

        Problems = problems;
        return drawn;
    }
}
