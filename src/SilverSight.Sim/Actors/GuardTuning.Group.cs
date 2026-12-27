namespace SilverSight.Sim.Actors;

// How guards behave as a group once they are shot at (R39). Every number is a first guess until played.
public sealed partial record GuardTuning
{
    /// <summary>
    /// Seconds a guard counts as under fire after a shot that concerned him: one he heard, one that hit him or
    /// a man near him, or one that went by close. Those who don't go to look hold their ground this long.
    /// </summary>
    public float UnderFireSeconds { get; init; } = 20f;

    /// <summary>
    /// How near a man must be to a colleague who is hit to know of it whichever way he is looking, with
    /// nothing solid between them, in metres.
    /// </summary>
    public float FriendHitMetres { get; init; } = 5f;

    /// <summary>How near a guard a round must pass, or land, for him to know he is being shot at, in metres.</summary>
    public float NearMissMetres { get; init; } = 1.5f;

    /// <summary>
    /// Seconds after the first shot in which others may still join those going to look. After that the rest
    /// hold until all who went are down: no feeding in one at a time.
    /// </summary>
    public float TeamFormSeconds { get; init; } = 4f;

    /// <summary>
    /// Seconds after the last of those who went goes down before the next few come forward, together. At 3 a
    /// near-perfect bot got through LAIR on Covert Agent 12 times in 28, at 6 it was 16 and at 9 it was 18.
    /// </summary>
    public float NextTeamSeconds { get; init; } = 8f;

    /// <summary>
    /// How much further one of a team may have to go than another before the one in front waits for him, in
    /// metres; and how much of a lead is left when he goes on.
    /// </summary>
    public float AbreastMetres { get; init; } = 3f;

    /// <inheritdoc cref="AbreastMetres"/>
    public float AbreastAgainMetres { get; init; } = 1.2f;

    /// <summary>Most seconds a man spends waiting for the others on one approach.</summary>
    public float TeamWaitSeconds { get; init; } = 8f;

    /// <summary>
    /// How far short of where the shot came from the first man of a team stops, once he can see the place, and
    /// how much further back each of the others does, in metres.
    /// </summary>
    public float CloseInStopMetres { get; init; } = 6f;

    /// <inheritdoc cref="CloseInStopMetres"/>
    public float CloseInStaggerMetres { get; init; } = 1.6f;

    /// <summary>How far to the side the second and third step as they stop, so they don't stand in a line, in metres.</summary>
    public float CloseInSpreadMetres { get; init; } = 1.3f;

    /// <summary>Seconds they aim at the place before they search.</summary>
    public float CloseInAimSeconds { get; init; } = 2.5f;

    /// <summary>
    /// Seconds after a body is found in which nobody kneels over another: whoever comes on one takes it as a
    /// reason to search.
    /// </summary>
    public float BodyTenseSeconds { get; init; } = 60f;

    /// <summary>Places a man on a round checks once he stops holding his ground.</summary>
    public int AfterCoverPlaces { get; init; } = 2;

    /// <summary>
    /// The chance that a bullet in the head of a man who knows he is under attack staggers him instead of
    /// killing him: the difficulty's. Only once for each man, and never with a big gun.
    /// </summary>
    public float HeadStaggerChance { get; init; } = 0.5f;

    /// <summary>
    /// Seconds a man must have been under fire to count as knowing it: the shot that starts it still kills,
    /// however loud it was.
    /// </summary>
    public float KnowsAfterSeconds { get; init; } = 0.3f;
}
