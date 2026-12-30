namespace SilverSight.Sim.World;

/// <summary>
/// Pictures shown one after another in one place, over and over: FORTRESS's screen, with its three scenes. Each is a prop of its own, and
/// one of them is there at a time.
/// </summary>
/// <param name="Props">The pictures' prop ids, in the order they are shown.</param>
/// <param name="Seconds">How long each is up.</param>
public sealed record SlidesDef(string[] Props, float Seconds);
