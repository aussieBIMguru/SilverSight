using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>A lamp beside a line that says when a train is due (<see cref="TrainDef.Signals"/>).</summary>
/// <param name="X">Where it stands along the line.</param>
/// <param name="Red">The id of the prop that is its red light: there only while a train is due or passing.</param>
/// <param name="Green">The id of the prop that is its green light: there only while none is.</param>
public sealed record TrainSignalDef(float X, string Red, string Green);

/// <summary>
/// Trains that run through a level on a clock and never stop (SUBWAY, R46; Gavin: "tunnels with trains on a
/// clock: a rumble and a light, then get into a nook or be hit"). The line lies along X and all its trains
/// go one way. Where a train is at any moment is a pure function of the sim's clock (<see cref="NoseAt"/>),
/// so the sim, the picture, the guards and a test all agree. It kills whoever it reaches, and while it
/// passes nobody sees or shoots through it. Every number is a first guess.
/// </summary>
/// <param name="Id">The line's name.</param>
/// <param name="Rooms">Ids of the rooms that are the line's bed: only somebody in one of them can be struck.</param>
public sealed record TrainDef(string Id, string[] Rooms)
{
    /// <summary>The X its nose comes on at, well outside the level, and the X at which its nose has carried its tail clear.</summary>
    public required float FromX { get; init; }

    /// <inheritdoc cref="FromX"/>
    public required float ToX { get; init; }

    /// <summary>Its two sides, as Z, and the height of the rails it runs on.</summary>
    public required float Z0 { get; init; }

    /// <inheritdoc cref="Z0"/>
    public required float Z1 { get; init; }

    /// <inheritdoc cref="Z0"/>
    public float FloorY { get; init; }

    /// <summary>How many cars it has, how long each is, the gap between two, and how high it stands, in metres.</summary>
    public int Cars { get; init; } = 3;

    /// <inheritdoc cref="Cars"/>
    public float CarMetres { get; init; } = 14f;

    /// <inheritdoc cref="Cars"/>
    public float GapMetres { get; init; } = 0.5f;

    /// <inheritdoc cref="Cars"/>
    public float Height { get; init; } = 2.9f;

    /// <summary>How fast it runs, in metres a second.</summary>
    public float Speed { get; init; } = 20f;

    /// <summary>Seconds from one train to the next, and into the level at which the first comes on.</summary>
    public float EverySeconds { get; init; } = 30f;

    /// <inheritdoc cref="EverySeconds"/>
    public float FirstSeconds { get; init; } = 10f;

    /// <summary>
    /// How long before its nose reaches a place it counts as due there: the lamps go red, guards on the line
    /// make for a refuge, and the count at the top of the screen starts.
    /// </summary>
    public float DueSeconds { get; init; } = 6f;

    /// <summary>What the screen says to somebody on the line as it comes, and when it strikes the player.</summary>
    public string WarnMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="WarnMessage"/>
    public string StruckMessage { get; init; } = string.Empty;

    /// <summary>What the top of the screen calls it while it counts it in; empty counts nothing.</summary>
    public string DueLabel { get; init; } = string.Empty;

    /// <summary>Ids of the pads people step aside to when a train is due.</summary>
    public string[] Refuges { get; init; } = [];

    /// <summary>The lamps along the line.</summary>
    public TrainSignalDef[] Signals { get; init; } = [];

    /// <summary>
    /// The id of a device that must have been worked before the lamps and the count at the top of the screen
    /// say anything; null for ones that always do. Until then both lights of every lamp are dark.
    /// </summary>
    public string? SignalsFrom { get; init; }

    /// <summary>How long a whole train is, in metres.</summary>
    public float Length => Cars * CarMetres + (Cars - 1) * GapMetres;

    /// <summary>Which way it goes along X: 1 or −1.</summary>
    public int Way => ToX >= FromX ? 1 : -1;

    /// <summary>Where a train's nose is at a time, and whether there is one on the line at all.</summary>
    /// <param name="seconds">The sim's clock.</param>
    /// <param name="noseX">The X of its nose.</param>
    public bool NoseAt(double seconds, out float noseX)
    {
        noseX = FromX;
        double since = seconds - FirstSeconds;
        if (since < 0.0 || EverySeconds <= 0f || Speed <= 0f)
        {
            return false;
        }

        float into = (float)(since - Math.Floor(since / EverySeconds) * EverySeconds);
        noseX = FromX + Way * into * Speed;
        return into * Speed <= MathF.Abs(ToX - FromX);
    }

    /// <summary>
    /// Seconds until a train reaches a place on the line: 0 while one is passing it, and never more than the
    /// time between two.
    /// </summary>
    /// <param name="x">The place, along the line.</param>
    /// <param name="seconds">The sim's clock.</param>
    /// <param name="margin">How far either side of the place counts as reaching it, in metres.</param>
    public float SecondsUntil(float x, double seconds, float margin = 0f)
    {
        // From coming on to its nose, and then its tail, being level with the place.
        float reach = ((x - FromX) * Way - margin) / Speed;
        float clear = ((x - FromX) * Way + margin + Length) / Speed;
        double since = seconds - FirstSeconds;
        if (since < 0.0)
        {
            return (float)(reach - since);
        }

        float into = (float)(since - Math.Floor(since / EverySeconds) * EverySeconds);
        return into < reach ? reach - into : into <= clear ? 0f : reach + EverySeconds - into;
    }

    /// <summary>The box a train fills with its nose at a place.</summary>
    public (Vector3 Min, Vector3 Max) BoxAt(float noseX)
    {
        float tail = noseX - Way * Length;
        return (new Vector3(MathF.Min(noseX, tail), FloorY, Z0), new Vector3(MathF.Max(noseX, tail), FloorY + Height, Z1));
    }
}

/// <summary>
/// A live rail (SUBWAY, R46; Gavin: on one line only; it "hurts" and does not kill). A strip along X that
/// gives a shock to a player whose feet come down on it. It can be jumped, and a gap in it walked through.
/// People who work there know where it is, and never touch it.
/// </summary>
/// <param name="Rooms">Ids of the rooms it runs through.</param>
/// <param name="X0">Its west end.</param>
/// <param name="X1">Its east end.</param>
/// <param name="Z0">Its north side.</param>
/// <param name="Z1">Its south side.</param>
/// <param name="TopY">The height of its top: feet above it touch nothing.</param>
public sealed record LiveRailDef(string[] Rooms, float X0, float X1, float Z0, float Z1, float TopY)
{
    /// <summary>What one shock does. It never takes the last of anybody's health.</summary>
    public float Damage { get; init; } = 35f;

    /// <summary>The health it always leaves, and the seconds between one shock and the next.</summary>
    public const float LeavesHealth = 5f, EverySeconds = 1f;

    /// <summary>What the screen says.</summary>
    public string Message { get; init; } = "LIVE RAIL";
}
