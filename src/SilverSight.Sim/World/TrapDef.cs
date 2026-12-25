using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>What a trap does when it is sprung.</summary>
public enum TrapKind
{
    /// <summary>Lets off steam: whoever is in its box is scalded, and the rooms round it are filled, so nobody sees in or out of them for a while.</summary>
    Steam,
    /// <summary>Goes off: a blast, as a charge's.</summary>
    Blast,
    /// <summary>A flash and a shriek: everyone set against you within its reach, with nothing between them and it, goes down senseless.</summary>
    Dazzle,
    /// <summary>Drops a load: whoever is in its box is under it.</summary>
    Drop,
}

/// <summary>
/// A trap the player sets (WORKSHOP, R32): one of the gadgets from a bench, carried to a marked place
/// (a <see cref="DeviceKind.TrapSpot"/>) and set there by holding Use. Once set it arms, waits, and is
/// sprung by the first of those set against you to step into its box. It works once. Every number is a
/// first guess until played.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Kind">What it does.</param>
/// <param name="Spot">The id of the device it is set at: its <see cref="DeviceDef.Key"/> names what must be carried there.</param>
public sealed record TrapDef(string Id, TrapKind Kind, string Spot)
{
    /// <summary>The ground that springs it, as west, north, east, south in plan.</summary>
    public required float[] Box { get; init; }

    /// <summary>The lowest and highest feet that count as standing in the box; empty for any height.</summary>
    public float[] Heights { get; init; } = [];

    /// <summary>Seconds from being set to being armed: so it does not go off in the hands that set it.</summary>
    public float ArmSeconds { get; init; } = 2f;

    /// <summary>What it does to whoever is in the box (steam, a load) or at its middle (a blast).</summary>
    public float Damage { get; init; } = 220f;

    /// <summary>How far it reaches from where it is sprung, in metres: a blast's radius, a dazzle's reach.</summary>
    public float Metres { get; init; } = 6f;

    /// <summary>Where it goes off, when that is not at its spot: the middle of a doorway, the ground under a hoist.</summary>
    public Vector3? At { get; init; }

    /// <summary>The id of a prop that is gone once it is sprung (the load that hung there), or null.</summary>
    public string? Prop { get; init; }

    /// <summary>What the screen says as it is sprung.</summary>
    public string Sprung { get; init; } = string.Empty;
}
