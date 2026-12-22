using System.Numerics;

namespace SilverSight.Sim.Core;

/// <summary>Things that happen once in the sim. The view turns each into sound, effects or rebuilt meshes.</summary>
public enum SimEventKind
{
    /// <summary>The player left the ground by jumping.</summary>
    Jumped,
    /// <summary>The player landed. Amount is the downward speed in metres per second.</summary>
    Landed,
    /// <summary>A door started to open. Subject is the door index.</summary>
    DoorOpening,
    /// <summary>A door reached fully open.</summary>
    DoorOpened,
    /// <summary>A door started to close.</summary>
    DoorClosing,
    /// <summary>A door reached fully shut.</summary>
    DoorClosed,
    /// <summary>A lamp was broken. Subject is the lamp index.</summary>
    LampBroken,
    /// <summary>A short flash of light, such as a muzzle flash. Amount is its radius in metres.</summary>
    Flash,
}

/// <summary>One event.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Subject">Index of the thing it happened to, or −1.</param>
/// <param name="Position">Where, for sound and effects.</param>
/// <param name="Amount">A size that depends on the kind.</param>
public readonly record struct SimEvent(SimEventKind Kind, int Subject, Vector3 Position, float Amount = 0f);
