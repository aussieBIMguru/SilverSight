using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Someone the attackers come for who is not the player (WORKSHOP, R34: nobody went for Quill, so "keep
/// Quill alive" was never at risk). The men of <see cref="Waves"/> make for <see cref="Who"/> and not for
/// the player; one who sees the player on the way fights the player as anyone would, and goes on when he
/// has lost them. While any of them stands within <see cref="Metres"/> of that person, in plain sight of
/// them, a clock runs, shown at the top of the screen; at <see cref="Seconds"/> the person is dead. Driven
/// off or put down before then, the clock runs back. Every number is a first guess until played.
/// </summary>
/// <param name="Who">The id of the figure they come for.</param>
public sealed record SnatchDef(string Who)
{
    /// <summary>The <see cref="GuardDef.Wave"/> numbers of the men who come for them.</summary>
    public int[] Waves { get; init; } = [];

    /// <summary>For some of those waves, a place each man goes by first: so a wave said to come by one door comes by it.</summary>
    public SnatchVia[] Via { get; init; } = [];

    /// <summary>How near one of them must stand, in metres.</summary>
    public float Metres { get; init; } = 3f;

    /// <summary>Seconds one of them must be left standing there.</summary>
    public float Seconds { get; init; } = 8f;

    /// <summary>
    /// What the person can take from anything else, where a guard's is 100; 0 for the usual. High, so
    /// that it is the men who came for them who kill them, by a clock the player can see, and not a
    /// stray round from a fight the player brought near them.
    /// </summary>
    public float Health { get; init; }

    /// <summary>
    /// True if a round fired by any of the attackers does nothing to the person: a shot meant for the
    /// player that goes wide and finds them, through an open door and the length of a room, is not how
    /// they die (in WORKSHOP it was, in one bot run in six, with nothing on screen to say why).
    /// </summary>
    public bool SparedByTheirFire { get; init; }

    /// <summary>What the clock at the top of the screen is called: "QUILL".</summary>
    public string Label { get; init; } = "TAKEN IN";

    /// <summary>What the screen says as the first of them gets there.</summary>
    public string Reached { get; init; } = string.Empty;

    /// <summary>What the screen says when the clock runs out.</summary>
    public string Lost { get; init; } = string.Empty;
}

/// <summary>A place the men of one wave go by on their way to the person they have come for.</summary>
/// <param name="Wave">The <see cref="GuardDef.Wave"/> number.</param>
/// <param name="At">The place, at floor level.</param>
/// <param name="Room">The id of the room it is in.</param>
public sealed record SnatchVia(int Wave, Vector3 At, string Room);
