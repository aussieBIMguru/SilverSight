namespace SilverSight.Sim.World;

/// <summary>
/// A call that must not get out (RAID; Gavin, 28 Dec 2026: "guards otherwise radio ahead so upper floors
/// expect you"). Anyone in these rooms who has seen the player for what they are gets on his radio, one man
/// at a time. It takes a few seconds and can be heard. Put him down first and it never went: the next man
/// who knows has to begin again.
/// </summary>
/// <param name="Rooms">Ids of the rooms it is made from.</param>
public sealed record CallDef(string[] Rooms)
{
    /// <summary>Seconds it takes to make. Gavin agreed about three; a first guess all the same.</summary>
    public float Seconds { get; init; } = 3f;

    /// <summary>
    /// Seconds without a sight of the player after which he gives the call up and goes to look for them instead (HOTEL: "a few seconds to
    /// dart him or be gone"); 0 for a man who makes it whatever he sees. Seeing them again, he begins again.
    /// </summary>
    public float LostSeconds { get; init; }

    /// <summary>What he says as he begins, taken in turn.</summary>
    public string[] Lines { get; init; } = [];

    /// <summary>What the screen says as he begins, as he is stopped, and once it is out.</summary>
    public string BegunMessage { get; init; } = "HE IS CALLING IT IN";

    /// <inheritdoc cref="BegunMessage"/>
    public string StoppedMessage { get; init; } = "THE CALL DID NOT GET OUT";

    /// <inheritdoc cref="BegunMessage"/>
    public string OutMessage { get; init; } = "THE CALL IS OUT: THEY KNOW YOU ARE COMING";
}
