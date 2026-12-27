namespace SilverSight.Sim.World;

/// <summary>
/// Men who are waiting for the player further on, and how depends on something the player did or did not
/// do before then (SIEGE, R41; Gavin: "restarted, you surprise the men on the ground floor; if not, they
/// are waiting for you"). Nobody is there until the player reaches <see cref="Rooms"/>, which should be
/// out of sight and hearing of them; then one of two waves takes its posts.
/// </summary>
/// <param name="Rooms">Ids of the rooms where it is settled: the first time the player stands in any of them.</param>
/// <param name="Device">The id of the device that makes the difference once it has been worked.</param>
/// <param name="Unwarned">The <see cref="GuardDef.Wave"/> that is there if it has been worked: posted as if nothing were coming.</param>
/// <param name="Ready">The wave that is there if it has not: warned, and set where the player will come out.</param>
public sealed record ReceptionDef(string[] Rooms, string Device, int Unwarned, int Ready)
{
    /// <summary>What is said over the radio as it is settled, if they are unwarned; empty for nothing.</summary>
    public string UnwarnedRadio { get; init; } = string.Empty;

    /// <summary>What is said over the radio as it is settled, if they are ready; empty for nothing.</summary>
    public string ReadyRadio { get; init; } = string.Empty;
}
