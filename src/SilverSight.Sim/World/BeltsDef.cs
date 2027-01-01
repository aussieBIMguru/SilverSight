using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// The conveyors of a level (FACTORY, R67; Gavin, 1 Jan 2027: "go on conveyor systems and avoid various machinery objects that would
/// trigger an alarm if a body met them whilst conveying"). They all run as one line: whoever stands on a belt is carried along it, and
/// whatever stops the line stops every belt and machine at once. Every number is a first guess until played.
/// </summary>
/// <param name="Belts">The belts.</param>
/// <param name="Machines">What works over them.</param>
public sealed record BeltsDef(BeltDef[] Belts, BeltMachineDef[] Machines)
{
    /// <summary>Which touch raises the alarm, by clearance from the easiest: those before it only jam the line.</summary>
    public int[] AlarmAtTouch { get; init; } = [2, 2, 1];

    /// <summary>How long a jam stops the line, in seconds.</summary>
    public float JamSeconds { get; init; } = 14f;

    /// <summary>Ids of the pads whoever comes about a jam looks from, the nearest to it: for a line through a tunnel nobody can walk in. Empty for as near as they can get.</summary>
    public string[] LookFrom { get; init; } = [];

    /// <summary>The id of the objective that ends all this once it is done: from then on the line stands still, and nothing on it minds who touches it. Null for never.</summary>
    public string? Until { get; init; }

    /// <summary>Whether a prop is a load or a part of a machine, which the sim moves: such a prop is drawn each frame, not built into its room.</summary>
    public static bool Any(LevelDef level, string propId)
    {
        if (level.Belts is not BeltsDef def)
        {
            return false;
        }

        foreach (BeltDef belt in def.Belts)
        {
            if (belt.Carries(propId))
            {
                return true;
            }
        }

        foreach (BeltMachineDef machine in def.Machines)
        {
            if (machine.Moves(propId))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>One belt: the top of a box, moving along X or Z.</summary>
/// <param name="Prop">The id of the prop it is the top of.</param>
/// <param name="Speed">Which way in plan, and how fast, in metres a second. Along one axis only.</param>
public sealed record BeltDef(string Prop, Vector2 Speed)
{
    /// <summary>What the ids of the things that ride on it begin with. They go round for ever, off one end and on at the other, and are only looked at.</summary>
    public string Loads => Prop + ".load";

    /// <summary>Whether a prop rides on it.</summary>
    public bool Carries(string propId) => propId.StartsWith(Loads, StringComparison.Ordinal);
}

/// <summary>
/// Something that works over a belt, and knows when a body has met it: a press that comes down, an arm that swings across, or a bar that
/// never moves and has to be ducked. Its box is where it is when it is in the way; the rest of its round it is <see cref="Travel"/> away.
/// </summary>
/// <param name="Props">What the ids of its props begin with. They move with it, and stop neither bodies nor rounds.</param>
/// <param name="Min">Lowest corner of what must not be met, when it is in the way.</param>
/// <param name="Max">Highest corner of it.</param>
public sealed record BeltMachineDef(string Props, Vector3 Min, Vector3 Max)
{
    /// <summary>How far off it is when it is out of the way.</summary>
    public Vector3 Travel { get; init; }

    /// <summary>Seconds for one round: in the way, out of it and back. 0 for one that never moves.</summary>
    public float PeriodSeconds { get; init; }

    /// <summary>The share of its round it is wholly out of the way.</summary>
    public float ClearShare { get; init; } = 0.5f;

    /// <summary>The share of its round it takes to go, and again to come back.</summary>
    public float MoveShare { get; init; } = 0.12f;

    /// <summary>How far into its round it starts, as a share of it.</summary>
    public float Phase { get; init; }

    /// <summary>Whether a prop is a part of it.</summary>
    public bool Moves(string propId) => propId.StartsWith(Props, StringComparison.Ordinal);

    /// <summary>Where it is, from its box, when the line has run for so many seconds.</summary>
    public Vector3 ShiftAt(double seconds)
    {
        if (PeriodSeconds <= 0f)
        {
            return Vector3.Zero;
        }

        // A round begins with it going: then clear, then back, then in the way for what is left.
        float at = (float)((seconds / PeriodSeconds + Phase) % 1.0);
        float away = at < MoveShare ? at / MoveShare
            : at < MoveShare + ClearShare ? 1f
            : at < MoveShare * 2f + ClearShare ? 1f - (at - MoveShare - ClearShare) / MoveShare
            : 0f;
        return Travel * away;
    }
}
