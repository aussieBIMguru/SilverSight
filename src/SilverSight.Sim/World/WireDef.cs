namespace SilverSight.Sim.World;

/// <summary>A wire strung across a passage along X, with tins on it: whoever walks through it is heard (SUBWAY, R46). It stops nobody and hurts nobody.</summary>
/// <param name="Room">The id of the room it is in.</param>
/// <param name="Z">Where it is strung.</param>
/// <param name="Y">Its height: feet above it touch nothing.</param>
public sealed record WireDef(string Room, float Z, float Y);
