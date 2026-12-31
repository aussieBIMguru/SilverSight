using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A wireless that plays to the player (RETREAT): from the objective that switches it on until the one that breaks in on it. The
/// score is silent while it plays: it is the music.
/// </summary>
/// <param name="From">The id of the objective whose doing switches it on.</param>
/// <param name="Until">The id of the objective whose doing cuts it off.</param>
/// <param name="At">Where the set stands.</param>
public sealed record WirelessDef(string From, string Until, Vector3 At);
