namespace SilverSight.Sim.World;

/// <summary>Something said on screen as the water passes a height.</summary>
/// <param name="Y">The height.</param>
/// <param name="Message">What is said.</param>
public sealed record TideMark(float Y, string Message);

/// <summary>
/// A tide that comes in over part of a level (CAVES; Gavin, 24 Dec 2026: "rising tide ... get through
/// before the water closes the low passages behind you"). Once it has turned, the water rises from
/// <see cref="LowY"/> to <see cref="HighY"/> on the clock and never falls. Whoever stands in it is slowed;
/// where it is over their head they drown. So a low passage, once the water is past its roof, is shut,
/// and since the ground climbs the way the level goes, what it shuts is the way back. The height is a
/// pure function of the seconds since it turned. Every number is a first guess until played.
/// </summary>
public sealed record TideDef
{
    /// <summary>The part of the level the water is in: a rectangle in plan, as west, north, east, south.</summary>
    public required float[] Box { get; init; }

    /// <summary>
    /// A rectangle in plan, as west, north, east, south: the tide turns when the player first stands in
    /// it. Empty for a tide that has turned when the level starts.
    /// </summary>
    public float[] StartBox { get; init; } = [];

    /// <summary>The height of the water before it turns, and the highest it comes.</summary>
    public float LowY { get; init; }

    /// <inheritdoc cref="LowY"/>
    public float HighY { get; init; } = 2f;

    /// <summary>Seconds after it turns before the water starts to rise.</summary>
    public float StartSeconds { get; init; } = 15f;

    /// <summary>Seconds it takes to rise from <see cref="LowY"/> to <see cref="HighY"/>.</summary>
    public float RiseSeconds { get; init; } = 360f;

    /// <summary>
    /// A height the water waits at on the easier clearances until the player has got past the last low
    /// place (<see cref="HoldUntilBox"/>); null for a tide that waits for nobody. It is what keeps the
    /// tide from ever shutting the way forward on someone still learning the level.
    /// </summary>
    public float? HoldY { get; init; }

    /// <summary>A rectangle in plan: once the player has stood in it the water is let go, and rises as the clock says.</summary>
    public float[] HoldUntilBox { get; init; } = [];

    /// <summary>The hardest clearance the water waits on, by name; harder ones get the clock alone.</summary>
    public string HoldUpto { get; init; } = "agent";

    /// <summary>Water deeper than this, in metres over the feet, slows whoever is in it, to <see cref="WadeScale"/> of their pace.</summary>
    public float WadeDepth { get; init; } = 0.45f;

    /// <inheritdoc cref="WadeDepth"/>
    public float WadeScale { get; init; } = 0.7f;

    /// <summary>What a second with the water over the eyes does.</summary>
    public float DrownPerSecond { get; init; } = 14f;

    /// <summary>What the screen says as the tide turns; empty says nothing.</summary>
    public string TurnMessage { get; init; } = string.Empty;

    /// <summary>What the screen says as the water passes each of these heights, lowest first.</summary>
    public TideMark[] Marks { get; init; } = [];

    /// <summary>The height of the water a time after the tide turned.</summary>
    /// <param name="sinceTurn">Seconds since it turned; negative for a tide that has not.</param>
    /// <param name="held">True while the water waits at <see cref="HoldY"/>.</param>
    public float LevelAt(double sinceTurn, bool held)
    {
        if (sinceTurn <= StartSeconds)
        {
            return LowY;
        }

        float share = RiseSeconds <= 0f ? 1f : Math.Clamp((float)((sinceTurn - StartSeconds) / RiseSeconds), 0f, 1f);
        float y = LowY + (HighY - LowY) * share;
        return held && HoldY is float hold ? MathF.Min(y, hold) : y;
    }

    /// <summary>Whether a point in plan is in the part of the level the water is in.</summary>
    public bool Covers(float x, float z) => In(Box, x, z);

    /// <summary>Whether a point in plan is in a rectangle given as west, north, east, south. An empty one holds nothing.</summary>
    public static bool In(float[] box, float x, float z) => box.Length == 4 && x >= box[0] && z >= box[1] && x <= box[2] && z <= box[3];
}

/// <summary>
/// A torch the player carries (CAVES; Gavin: "your own torch"): switched on and off with the Gadget
/// button, whatever is in the hand. On, it throws a cone of light the way the player looks, and the
/// player is seen as a lit man is, from further off still. Off, there is only what light the place has.
/// </summary>
public sealed record TorchDef
{
    /// <summary>How far its light reaches, in metres.</summary>
    public float RangeMetres { get; init; } = 26f;

    /// <summary>Degrees either side of the way it points that it lights.</summary>
    public float ConeDegrees { get; init; } = 24f;

    /// <summary>Its colour at its brightest.</summary>
    public System.Numerics.Vector3 Colour { get; init; } = new(2.5f, 2.35f, 2f);

    /// <summary>True for one that is on when the level starts.</summary>
    public bool StartsOn { get; init; }

    /// <summary>
    /// True for a torch with no switch of its own (R29; Gavin had called a key for the detonator silly, and
    /// the first screen of CAVES was black): it is on while the player stands and out while they crouch,
    /// so hiding is one act. The Gadget button then does nothing to it.
    /// </summary>
    public bool DousedCrouching { get; init; }

    /// <summary>True for a torch that is out under the open sky, where there is a moon to see by, and on under a roof.</summary>
    public bool OutUnderSky { get; init; }

    /// <summary>
    /// How much of its colour is also thrown all round the holder, a few metres, so that what is beside
    /// them is not black; and how far. 0 for none.
    /// </summary>
    public float SpillShare { get; init; } = 0.3f;

    /// <inheritdoc cref="SpillShare"/>
    public float SpillMetres { get; init; } = 10f;

    /// <summary>How much further than usual a guard sees someone whose torch is on. A first guess.</summary>
    public float SeenScale { get; init; } = 1.6f;
}
