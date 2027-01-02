namespace SilverSight.Sim.World;

/// <summary>A line one of the twins says.</summary>
/// <param name="Yang">True when it is Yang who says it, false for Yin.</param>
/// <param name="Text">The words. Ending in "..." it is the other who finishes them, at once.</param>
/// <param name="Seconds">How long its clip is (a test holds it to that), so that the next can follow it as people do. 0 goes by the letters.</param>
public sealed record TwinLine(bool Yang, string Text, float Seconds = 0f);

/// <summary>
/// Two fights, one after the other, with Haoran's twins (HOTEL, R70): Yin, who gets out of the way of a round by turning over in the air, and
/// Yang, who turns it with her blade, in the dark. Each takes three phases, and each phase ends in a charge the player has to get clear of
/// before the shot that counts. Neither can be killed: beaten, they go back up to the balcony they came from, say what they think, and leave.
/// <para>Every number here is a first guess until played.</para>
/// </summary>
/// <param name="Yin">The id of the guard who is Yin. She stands where the level puts her until she comes down.</param>
/// <param name="Yang">The id of the guard who is Yang.</param>
public sealed record TwinsDef(string Yin, string Yang)
{
    /// <summary>The ids of the rooms the fight is in: it all begins when the player first stands in one.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>True for a bay to try Yang in: Yin comes down and gives it up at once.</summary>
    public bool YinYields { get; init; }

    /// <summary>The ids of the pads they fight from, all on the floor.</summary>
    public string[] Spots { get; init; } = [];

    /// <summary>The ids of the pads each comes down on.</summary>
    public string YinLands { get; init; } = string.Empty;

    /// <inheritdoc cref="YinLands"/>
    public string YangLands { get; init; } = string.Empty;

    /// <summary>The id of the pad Yin goes on to by handsprings once she is down, to finish on one knee. Empty for none.</summary>
    public string YinPerforms { get; init; } = string.Empty;

    /// <summary>The id of the pad Yin kneels on, out of the way, while her sister fights.</summary>
    public string YinRests { get; init; } = string.Empty;

    /// <summary>The ids of the pads each goes back up by, in order: the first is on the floor and crossed to, the rest are jumped to, and the last is where she stands to say goodbye.</summary>
    public string[] YinClimbs { get; init; } = [];

    /// <inheritdoc cref="YinClimbs"/>
    public string[] YangClimbs { get; init; } = [];

    /// <summary>The id of the pad they leave by: gone once there.</summary>
    public string LeavesBy { get; init; } = string.Empty;

    /// <summary>The id of the power cut (<see cref="PowerCutDef"/>) Yang fights in. Empty for none.</summary>
    public string Cut { get; init; } = string.Empty;

    /// <summary>What is said from the balcony before the first fight, as Yin is beaten, as Yang is, and before they go.</summary>
    public TwinLine[] Greeting { get; init; } = [];

    /// <inheritdoc cref="Greeting"/>
    public TwinLine[] Between { get; init; } = [];

    /// <inheritdoc cref="Greeting"/>
    public TwinLine[] Beaten { get; init; } = [];

    /// <inheritdoc cref="Greeting"/>
    public TwinLine[] Farewell { get; init; } = [];

    /// <summary>What each says now and then as she fights, and as she begins each charge.</summary>
    public string[] YinQuips { get; init; } = [];

    /// <inheritdoc cref="YinQuips"/>
    public string[] YangQuips { get; init; } = [];

    /// <inheritdoc cref="YinQuips"/>
    public string[] YinCharges { get; init; } = [];

    /// <inheritdoc cref="YinQuips"/>
    public string[] YangCharges { get; init; } = [];

    /// <summary>What whoever has the lights says over the radio as it goes dark, and the first time they come back on for a charge. Empty says nothing.</summary>
    public string DarkRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="DarkRadio"/>
    public string LightsRadio { get; init; } = string.Empty;

    /// <summary>What the screen says at the first charge of each fight: how to live through it. Empty says nothing.</summary>
    public string YinHint { get; init; } = string.Empty;

    /// <inheritdoc cref="YinHint"/>
    public string YangHint { get; init; } = string.Empty;

    /// <summary>Phases to each fight, and the share of an ordinary guard's health that each costs.</summary>
    public int Phases { get; init; } = 3;

    /// <inheritdoc cref="Phases"/>
    public float PhaseHealth { get; init; } = 1.1f;

    /// <summary>The most one round can do, whatever it is and wherever it lands, as a share of a phase.</summary>
    public float MostShareARound { get; init; } = 0.4f;

    /// <summary>How fast each goes from place to place, in metres a second.</summary>
    public float YinSpeed { get; init; } = 5.4f;

    /// <inheritdoc cref="YinSpeed"/>
    public float YangSpeed { get; init; } = 4.6f;

    /// <summary>Seconds after getting out of the way of a round, or turning one, before she can again; and how much longer for every second a guard at this clearance takes to react.</summary>
    public float EvadeAgainSeconds { get; init; } = 1f;

    /// <inheritdoc cref="EvadeAgainSeconds"/>
    public float EvadePerReaction { get; init; } = 1.1f;

    /// <summary>Rounds she fires from one place, the gap between them in seconds, and how much longer that is for every second a guard at this clearance takes to react.</summary>
    public int ShotsAPlace { get; init; } = 3;

    /// <inheritdoc cref="ShotsAPlace"/>
    public float ShotGapSeconds { get; init; } = 0.28f;

    /// <inheritdoc cref="ShotsAPlace"/>
    public float ShotGapPerReaction { get; init; } = 0.35f;

    /// <summary>Seconds she takes aim before the first of them, and how much longer for every second a guard at this clearance takes to react.</summary>
    public float AimSeconds { get; init; } = 0.25f;

    /// <inheritdoc cref="AimSeconds"/>
    public float AimPerReaction { get; init; } = 0.5f;

    /// <summary>The chance a round of hers is aimed true at somebody standing still in the open, before difficulty, and what it does.</summary>
    public float HitChance { get; init; } = 0.34f;

    /// <inheritdoc cref="HitChance"/>
    public float ShotDamage { get; init; } = 8f;

    /// <summary>Seconds of warning before each comes: the blade is out and she has called.</summary>
    public float YinWarnSeconds { get; init; } = 0.9f;

    /// <inheritdoc cref="YinWarnSeconds"/>
    public float YangWarnSeconds { get; init; } = 1.3f;

    /// <summary>How fast each comes, in metres a second.</summary>
    public float YinChargeSpeed { get; init; } = 8.5f;

    /// <inheritdoc cref="YinChargeSpeed"/>
    public float YangChargeSpeed { get; init; } = 11f;

    /// <summary>What one of Yin's strikes does, and Yang's one, before difficulty.</summary>
    public float YinStrikeDamage { get; init; } = 24f;

    /// <inheritdoc cref="YinStrikeDamage"/>
    public float YangStrikeDamage { get; init; } = 48f;

    /// <summary>How many strikes Yin makes, the seconds between them, and the most ground each covers, in metres.</summary>
    public int Strikes { get; init; } = 3;

    /// <inheritdoc cref="Strikes"/>
    public float StrikeSeconds { get; init; } = 0.62f;

    /// <inheritdoc cref="Strikes"/>
    public float StrikeStepMetres { get; init; } = 1.3f;

    /// <summary>The last seconds of Yang's warning in which she can no longer turn to follow.</summary>
    public float YangCommitSeconds { get; init; } = 0.15f;

    /// <summary>How near the line she takes somebody has to be for Yang to strike them, in metres; and how far past them she goes.</summary>
    public float YangLaneMetres { get; init; } = 0.95f;

    /// <inheritdoc cref="YangLaneMetres"/>
    public float YangPastMetres { get; init; } = 4.5f;

    /// <summary>Seconds each is open after her charge, and how much longer for every second a guard at this clearance takes to react.</summary>
    public float OpenSeconds { get; init; } = 1.1f;

    /// <inheritdoc cref="OpenSeconds"/>
    public float OpenPerReaction { get; init; } = 0.9f;

    /// <summary>Seconds she fights on after a charge nobody made her pay for, before she comes again.</summary>
    public float AgainSeconds { get; init; } = 6f;

    /// <summary>Seconds between Yang landing and her first move: time for the eyes to get used to the dark. And how much longer for every second a guard at this clearance takes to react.</summary>
    public float BreatherSeconds { get; init; } = 3f;

    /// <inheritdoc cref="BreatherSeconds"/>
    public float BreatherPerReaction { get; init; } = 1.5f;

    /// <summary>Seconds the lights stay on once Yang has come to the end of a charge.</summary>
    public float LightsAfterSeconds { get; init; } = 0.5f;

    /// <summary>The least seconds between one quip and the next.</summary>
    public float QuipEverySeconds { get; init; } = 9f;
}
