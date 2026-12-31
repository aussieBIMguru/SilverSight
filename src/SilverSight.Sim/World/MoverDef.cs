using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Things that move once (WORKSHOP, R34: a car that drives up, a load that falls). Every prop whose id
/// starts with <see cref="Props"/> is drawn <see cref="From"/> away from where the level put it until the
/// move starts, slides to <see cref="To"/> away over <see cref="Seconds"/>, and stays. It starts when the
/// objective <see cref="After"/> is done, or the trap <see cref="Trap"/> is sprung. Only the picture
/// moves: what stops a body or a round stays where the level put the prop, so put it where it ends up, or
/// where nobody can reach. Every number is a first guess until seen.
/// </summary>
/// <param name="Props">The start of the ids of the props that move together.</param>
/// <param name="Seconds">How long the move takes.</param>
public sealed record MoverDef(string Props, float Seconds)
{
    /// <summary>How far from its place each prop is drawn before the move, in metres.</summary>
    public Vector3 From { get; init; }

    /// <summary>How far from its place each prop is drawn after it.</summary>
    public Vector3 To { get; init; }

    /// <summary>The id of the objective that starts it when done, or null.</summary>
    public string? After { get; init; }

    /// <summary>Seconds after that, or after its trap is sprung, before it starts: whoever is warned of it hears the warning first (RETREAT).</summary>
    public float AfterSeconds { get; init; }

    /// <summary>Seconds into the mission at which it starts by itself, whatever has been done; 0 for never (ESCAPE: a box under a door, once you have had time to wonder).</summary>
    public float AtSeconds { get; init; }

    /// <summary>The ids of devices that are no use, and not to be seen, until the move ends: what is in the box.</summary>
    public string[] BringsDevices { get; init; } = [];

    /// <summary>True for something that keeps the one speed from end to end: a boat going past, which isn't stopping.</summary>
    public bool Steady { get; init; }

    /// <summary>The id of the trap that starts it when sprung, or null.</summary>
    public string? Trap { get; init; }

    /// <summary>True for something that falls: it gathers speed all the way. False for something driven: it slows to a stop.</summary>
    public bool Falls { get; init; }

    /// <summary>True if the props are not there at all until the move starts.</summary>
    public bool HiddenBefore { get; init; }

    /// <summary>True if the props are gone when the move ends: a crate that bursts where it lands.</summary>
    public bool GoneAfter { get; init; }

    /// <summary>With <see cref="GoneAfter"/>, true for something that is only out of sight, and doesn't burst: a boat gone round a point.</summary>
    public bool Quietly { get; init; }

    /// <summary>The ids of figures who are not in the level until the move ends: whoever came in the car.</summary>
    public string[] Brings { get; init; } = [];

    /// <summary>What the screen says as the move ends; empty for nothing.</summary>
    public string Arrived { get; init; } = string.Empty;

    /// <summary>Whether a prop is one of these.</summary>
    public bool Moves(string propId) => propId.StartsWith(Props, StringComparison.Ordinal);

    /// <summary>Whether any of a level's movers moves a prop: such a prop is drawn each frame, not built into its room.</summary>
    public static bool Any(LevelDef level, string propId)
    {
        foreach (MoverDef mover in level.Movers)
        {
            if (mover.Moves(propId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How far along the move is, 0 to 1, a share <paramref name="t"/> of its time in.</summary>
    public float Along(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Steady ? t : Falls ? t * t : 1f - (1f - t) * (1f - t);
    }
}
