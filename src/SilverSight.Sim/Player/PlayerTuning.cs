namespace SilverSight.Sim.Player;

/// <summary>Every feel number for the player's body. All first guesses until played.</summary>
public sealed record PlayerTuning
{
    /// <summary>The defaults.</summary>
    public static PlayerTuning Default { get; } = new();

    /// <summary>Body radius in metres. Keeps the eye well clear of walls.</summary>
    public float Radius { get; init; } = 0.3f;

    /// <summary>Height standing, feet to top of head.</summary>
    public float StandHeight { get; init; } = 1.75f;

    /// <summary>Height crouched.</summary>
    public float CrouchHeight { get; init; } = 1.0f;

    /// <summary>How far the eye sits below the top of the head.</summary>
    public float EyeBelowTop { get; init; } = 0.13f;

    /// <summary>Metres per second the body's height changes when crouching or standing.</summary>
    public float CrouchRate { get; init; } = 5f;

    /// <summary>Running speed in metres per second: the default pace.</summary>
    public float RunSpeed { get; init; } = 5.8f;

    /// <summary>
    /// Metres per second a bullet or a blast pushes you, away from where it came. The ground takes it away
    /// again at once, so 2 is a knock of about 4 centimetres: a jolt, and your aim is nudged, but it never
    /// moves you far. At 4 (16 centimetres) guards standing still in the open hit a fifth less often than
    /// the fairness table says, because you were no longer where they aimed; so the view's jolt does the
    /// rest. A first guess, not yet felt.
    /// </summary>
    public float HitShoveSpeed { get; init; } = 2f;

    /// <summary>Speed with Walk held.</summary>
    public float WalkSpeed { get; init; } = 2.2f;

    /// <summary>Speed while crouched.</summary>
    public float CrouchSpeed { get; init; } = 1.8f;

    /// <summary>How fast speed changes on the ground, in metres per second squared. High: starts and stops are crisp.</summary>
    public float GroundAcceleration { get; init; } = 50f;

    /// <summary>How fast speed changes in the air. Low: a jump mostly keeps its heading.</summary>
    public float AirAcceleration { get; init; } = 8f;

    /// <summary>Height of the small jump in metres (BRIEF §5).</summary>
    public float JumpHeight { get; init; } = 0.62f;

    /// <summary>Gravity in metres per second squared. Heavier than real, so the jump is quick.</summary>
    public float Gravity { get; init; } = 18f;

    /// <summary>Fastest fall, in metres per second.</summary>
    public float TerminalSpeed { get; init; } = 30f;

    /// <summary>
    /// The longest drop that does no harm, in metres, and the harm done for each metre beyond it. A step
    /// off a train's roof or a deck onto a gantry is free; three storeys off a town roof is not. First
    /// guesses: 4.5 m and 14 a metre make an 11 m roof cost 95 of 100.
    /// </summary>
    public float SafeDropMetres { get; init; } = 4.5f;

    /// <inheritdoc cref="SafeDropMetres"/>
    public float FallDamagePerMetre { get; init; } = 14f;

    /// <summary>Highest step taken in stride on the ground.</summary>
    public float StepHeight { get; init; } = 0.4f;

    /// <summary>Highest edge the feet scrape over in the air, so a jump clears a little more than its height.</summary>
    public float AirStepHeight { get; init; } = 0.1f;

    /// <summary>Climbing speed on a ladder, in metres per second.</summary>
    public float LadderSpeed { get; init; } = 2.2f;

    /// <summary>How far beyond touching a ladder still counts as on it.</summary>
    public float LadderReach { get; init; } = 0.2f;

    /// <summary>Speed away from the wall when jumping off a ladder.</summary>
    public float LadderJumpOffSpeed { get; init; } = 2.5f;

    /// <summary>Seconds after jumping off before a ladder can be caught again.</summary>
    public float LadderRegrabSeconds { get; init; } = 0.4f;

    /// <summary>Swimming speed in metres per second, any way at all, and how fast it changes (R64). Walk held halves it.</summary>
    public float SwimSpeed { get; init; } = 2.6f;

    /// <inheritdoc cref="SwimSpeed"/>
    public float SwimAcceleration { get; init; } = 9f;

    /// <summary>Water deeper than this over the ground is swum in, in metres; somebody swimming stands up again once it is no deeper than <see cref="StandDepth"/>.</summary>
    public float SwimDepth { get; init; } = 1.3f;

    /// <inheritdoc cref="SwimDepth"/>
    public float StandDepth { get; init; } = 0.9f;

    /// <summary>How far under the surface the feet are, drawn up, when the eyes are just out of it, in metres.</summary>
    public float FloatDepth { get; init; } = 0.7f;

    /// <summary>How far down somebody afloat must look for going forward to be a dive, in radians.</summary>
    public float DivePitch { get; init; } = 0.45f;

    /// <summary>How high a leap out of the water lifts the feet, in metres: enough for an edge a little above it.</summary>
    public float LeapHeight { get; init; } = 1.3f;

    /// <summary>How quickly the eye catches up after a step, per second. Higher is snappier.</summary>
    public float StepSmoothing { get; init; } = 16f;

    /// <summary>How far up or down the view can tilt, in radians.</summary>
    public float MaxPitch { get; init; } = 1.5f;

    /// <summary>How far a door can be and still be opened with Use, in metres.</summary>
    public float UseReach { get; init; } = 1.8f;

    /// <summary>How far off the view's centre line a door can be and still be used, as a cosine.</summary>
    public float UseConeCosine { get; init; } = 0.5f;

    /// <summary>Upward speed that reaches <see cref="JumpHeight"/> under <see cref="Gravity"/>.</summary>
    public float JumpSpeed => MathF.Sqrt(2f * Gravity * JumpHeight);
}
