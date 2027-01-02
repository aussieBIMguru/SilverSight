using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A door that is shut to everyone until an objective is done, and then lets go (SUMMIT's dome: "the
/// dome's door stays shut until the dish is blown"). The door is one made <see cref="DoorDef.Locked"/>
/// with no reader or lock of its own, so nothing else opens it. Whoever stands behind it can be held in
/// reserve until then (<see cref="Wave"/>), so that nobody opens it from inside to come out and look.
/// </summary>
/// <param name="After">The id of the objective that lets it go.</param>
/// <param name="Door">A point in plan on its doorway. The door nearest it is the one.</param>
/// <param name="Y">The height of its floor, to tell it from a door above or below it.</param>
public sealed record UnlockDef(string After, Vector2 Door, float Y)
{
    /// <summary>What the screen says as it lets go; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// The <see cref="GuardDef.Wave"/> of the men behind it, or 0 for none: they stand where the level put
    /// them, sensing nothing, until the door lets go, and are then at their posts and wary. Use 1 or 2
    /// on a level with no alarm to ring; 3 and up are parties, who are sent after the player.
    /// </summary>
    public int Wave { get; init; }

    /// <summary>
    /// True for a door that is shut to guards as well until then (FORTRESS's gates, held by the power): a lock is nothing to them, and the
    /// men above came down through the gates and left them standing open for a player who had not cut the power.
    /// </summary>
    public bool HoldsGuards { get; init; }

    /// <summary>True for a door that opens by itself as it lets go (COUNTDOWN's shutters): nobody has to try it to find out.</summary>
    public bool Opens { get; init; }

    /// <summary>Seconds after the objective is done before the door lets go: for something that has first to arrive (FREIGHTER's boat, going down its falls).</summary>
    public float AfterSeconds { get; init; }

    /// <summary>The id of a room the player must have come into before the wait of <see cref="AfterSeconds"/> begins, or null: an inner door that waits for the outer one (SUBWAY).</summary>
    public string? WhenIn { get; init; }

    /// <summary>
    /// The id of the room behind the door, if it is to be shut and locked again once the player is well inside, or null.
    /// It stays open while anything is still to do on this side of it, so that nobody is shut in with the job half done.
    /// </summary>
    public string? ShutsBehind { get; init; }

    /// <summary>The panel of a favour (<see cref="AskDef.Panel"/>) that must also be done, missed or not asked at all before the door lets go, or null: there is no way back to it from the far side (COMMAND).</summary>
    public string? AfterAsk { get; init; }

    /// <summary>What the screen's count calls the wait of <see cref="AfterSeconds"/>, in capitals; empty shows no count.</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// The clearances this one is for, by id: the easiest and the hardest. Two for one door, with different waits, let a harder clearance
    /// hold out for it (SURFACE, where the bunker opens at once on Agent).
    /// </summary>
    public string From { get; init; } = "agent";

    /// <inheritdoc cref="From"/>
    public string Upto { get; init; } = "covert";

    /// <summary>The id of an <see cref="ObjectiveKind.Hold"/> objective that is done as this lets go, or null: hold out until the doors open.</summary>
    public string? Ends { get; init; }

    /// <summary>
    /// True for a door that also waits until nothing is left to do but leave (RAID's stage off the roof):
    /// there is no way back from the far side of it. Come up to it sooner and the screen says what is left.
    /// </summary>
    public bool WhenOnlyLeavingIsLeft { get; init; }

    /// <summary>
    /// True if the men of <see cref="Wave"/> are brought out only when the door has come up far enough
    /// to get under, and not as it lets go (R36): for a slow door (COUNTDOWN's gates take a quarter of a
    /// minute), so that nobody on the far side has that long to walk up to it and be shot under it.
    /// </summary>
    public bool WaveWhenUp { get; init; }
}
