namespace SilverSight.Sim.Weapons;

/// <summary>
/// What a gun is loaded with (Gavin, 25 Dec 2026: "pistols and machine guns used two distinct ammo types
/// between all types of them, magnums their own and rifles their own"). Every gun of a kind draws on the
/// one store of it, so rounds taken from a guard's rifle feed the Krieg.
/// </summary>
public enum AmmoKind
{
    /// <summary>Nothing shared: a knife, grenades, a tool.</summary>
    None,
    /// <summary>Pistol rounds: the Wren and the Halden.</summary>
    Pistol,
    /// <summary>Machine-gun rounds: the Krieg, silenced or not, and the Klt-Varga.</summary>
    Machine,
    /// <summary>Magnum rounds: the Opus Magnum.</summary>
    Magnum,
    /// <summary>Rifle rounds: the Longacre, silenced or not.</summary>
    Rifle,
    /// <summary>Shotgun shells: the Harrow.</summary>
    Shell,
    /// <summary>Rockets: the Anvil.</summary>
    Rocket,
    /// <summary>Sleeping darts: the Lullaby.</summary>
    Dart,
    /// <summary>Harpoons: the Narwhal.</summary>
    Harpoon,
}

// The guns added after the first seven (R35). They are defined apart from the first file's lists, which
// are built when that file's statics are, and are found by id at run time.
public static partial class Arsenal
{
    /// <summary>
    /// The Krieg SMG, by Deutsche DMK (our own maker and name; Gavin, 25 Dec 2026): what you are usually
    /// issued in place of the rifle. Faster and handier than the Klt-Varga and easier to hold on a man,
    /// and as good across a room; down a long corridor the rifle is the better gun. Its numbers are
    /// first guesses, set so that the bots which fought the last levels with the rifle still can.
    /// </summary>
    public static WeaponDefinition Krieg { get; } = new()
    {
        Id = "krieg",
        Name = "KRIEG SMG",
        Ammo = AmmoKind.Machine,
        Mode = FireMode.Automatic,
        MagazineSize = 30,
        StartingReserve = 120,
        ShotsPerSecond = 12f,
        Damage = 20f,
        ReloadSeconds = 1.7f,
        ReloadClickSeconds = 1f,
        RaiseSeconds = 0.32f,
        BaseSpreadDegrees = 0.9f,
        MoveSpreadDegrees = 1.4f,
        SpreadPerShotDegrees = 0.6f,
        MaxBloomDegrees = 4f,
        SpreadRecoveryPerSecond = 5f,

        // As much in each round as the rifle's close to, so a man goes down to the same five; what it
        // gives up is reach: past twenty metres it falls away fast, to four tenths at fifty-five.
        FullDamageRange = 20f,
        LongRange = 55f,
        LongRangeDamageScale = 0.4f,
        NoiseMetres = 36f,
        MaxNoiseMetres = 55f,
        AimFieldOfViewDegrees = 46f,
        KickDegrees = 0.7f,
        FlashRadius = 7f,
    };

    /// <summary>
    /// The Krieg with its silencer on: the same gun, heard no further than the next room, with no flash
    /// and a little less in each round. First guesses.
    /// </summary>
    public static WeaponDefinition KriegQuiet { get; } = Krieg with
    {
        Id = "krieg_s",
        Name = "KRIEG SMG, SILENCED",
        Damage = 15f,
        NoiseMetres = 7f,
        MaxNoiseMetres = 11f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Opus Magnum (Gavin, 25 Dec 2026: "a magnum that does a bit more damage ... slow rate of fire
    /// with recoil ... silver gun with barrel and light brown stock"): a revolver. Six rounds, each worth
    /// two and a half of the Wren's, a kick that throws the view up, and a wait between shots. Loud.
    /// First guesses.
    /// </summary>
    public static WeaponDefinition OpusMagnum { get; } = new()
    {
        Id = "opus_magnum",
        Name = "OPUS MAGNUM",
        Ammo = AmmoKind.Magnum,
        MagazineSize = 6,
        StartingReserve = 24,
        ShotsPerSecond = 1.8f,
        Damage = 62f,
        HeadAlwaysKills = true,
        PiercesHelmets = true,
        ReloadSeconds = 2.4f,
        ReloadClickSeconds = 1.6f,
        RaiseSeconds = 0.34f,
        BaseSpreadDegrees = 0.4f,
        MoveSpreadDegrees = 1.4f,
        SpreadPerShotDegrees = 2.2f,
        MaxBloomDegrees = 4.5f,
        SpreadRecoveryPerSecond = 4f,
        FullDamageRange = 25f,
        LongRange = 70f,
        LongRangeDamageScale = 0.6f,
        NoiseMetres = 50f,
        MaxNoiseMetres = 50f,
        KickDegrees = 4.5f,
        FlashRadius = 9f,
    };

    /// <summary>The guns added after the first seven, in the order the number keys pick them (8, 9, and the wheel for the last).</summary>
    public static IReadOnlyList<WeaponDefinition> Later { get; } = [Krieg, OpusMagnum, KriegQuiet];

    private static IReadOnlyList<WeaponDefinition>? _all;

    /// <summary>Every weapon a test bay starts you with: the first seven, then the later guns.</summary>
    public static IReadOnlyList<WeaponDefinition> All => _all ??= [.. Everything, .. Later];

    /// <summary>How many rounds of a kind one box of it holds: what a second copy of a gun is worth, near enough.</summary>
    public static int BoxOf(AmmoKind kind) => kind switch
    {
        AmmoKind.Pistol => 16,
        AmmoKind.Machine => 30,
        AmmoKind.Magnum => 6,
        AmmoKind.Rifle => 5,
        AmmoKind.Shell => 5,
        AmmoKind.Rocket => 1,
        AmmoKind.Dart => 6,
        AmmoKind.Harpoon => 2,
        _ => 0,
    };

    /// <summary>What a kind of ammunition is called on screen.</summary>
    public static string NameOf(AmmoKind kind) => kind switch
    {
        AmmoKind.Pistol => "PISTOL ROUNDS",
        AmmoKind.Machine => "MACHINE-GUN ROUNDS",
        AmmoKind.Magnum => "MAGNUM ROUNDS",
        AmmoKind.Rifle => "RIFLE ROUNDS",
        AmmoKind.Shell => "SHELLS",
        AmmoKind.Rocket => "ROCKETS",
        AmmoKind.Dart => "DARTS",
        AmmoKind.Harpoon => "HARPOONS",
        _ => string.Empty,
    };
}
