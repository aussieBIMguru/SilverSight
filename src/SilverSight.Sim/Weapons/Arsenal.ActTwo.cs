namespace SilverSight.Sim.Weapons;

// Act Two's armoury (R40; ai/ACT2.md). None of it is in Everything, Later or All, so nothing in Act One
// is issued any of it. Every number is a first guess until played.
public static partial class Arsenal
{
    /// <summary>
    /// The Crimson 8: a broom-handled military pistol from the early years of the century, its magazine
    /// ahead of the trigger. It hits harder than the small pistol and fires a little slower. The Special
    /// button fits its silencer.
    /// </summary>
    public static WeaponDefinition Crimson8 { get; } = new()
    {
        Id = "crimson8",
        Name = "CRIMSON 8",
        OtherForm = "crimson8_s",
        Ammo = AmmoKind.Pistol,
        MagazineSize = 10,
        StartingReserve = 50,
        ShotsPerSecond = 4.2f,
        Damage = 28f,
        ReloadSeconds = 1.8f,
        ReloadClickSeconds = 1.1f,
        BaseSpreadDegrees = 0.45f,
        SpreadPerShotDegrees = 1f,

        // A long thin barrel: it keeps its strength further than the other pistols.
        FullDamageRange = 20f,
        LongRange = 60f,
        NoiseMetres = 24f,
        MaxNoiseMetres = 32f,
        KickDegrees = 1.7f,
    };

    /// <summary>The Crimson 8 with its silencer on: quieter, with no flash, and a little less in each round.</summary>
    public static WeaponDefinition Crimson8Quiet { get; } = Crimson8 with
    {
        Id = "crimson8_s",
        Name = "CRIMSON 8, SILENCED",
        OtherForm = "crimson8",
        Damage = 22f,
        FullDamageRange = 15f,
        LongRange = 50f,
        NoiseMetres = 5f,
        MaxNoiseMetres = 7f,
        KickDegrees = 1.2f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The suitcase, shut: a man with luggage, whose hands count as empty wherever cover is judged. The
    /// trigger does nothing with it; it can be swung. The Special button opens it into
    /// <see cref="SuitcaseGun"/>, whose rounds are in it all along.
    /// </summary>
    public static WeaponDefinition Suitcase { get; } = new()
    {
        Id = "suitcase",
        Name = "SUITCASE",
        OtherForm = "suitcase_gun",
        Kind = WeaponKind.Tool,
        Inert = true,
        Ammo = AmmoKind.Machine,
        MagazineSize = 20,
        StartingReserve = 60,
        ShotsPerSecond = 1f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.4f,
        NoiseMetres = 0f,
        MaxNoiseMetres = 0f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>The suitcase, open: a sub-machine gun fired through the end of the case. Slower than the Krieg and quicker than a pistol.</summary>
    public static WeaponDefinition SuitcaseGun { get; } = new()
    {
        Id = "suitcase_gun",
        Name = "SUITCASE GUN",
        OtherForm = "suitcase",
        Ammo = AmmoKind.Machine,
        Mode = FireMode.Automatic,
        MagazineSize = 20,
        StartingReserve = 60,
        ShotsPerSecond = 8f,
        Damage = 18f,
        ReloadSeconds = 2.2f,
        ReloadClickSeconds = 1.4f,
        RaiseSeconds = 0.4f,

        // Fired from the hip with a case round it: wide, and no better for aiming than it looks.
        BaseSpreadDegrees = 1.3f,
        MoveSpreadDegrees = 1.6f,
        SpreadPerShotDegrees = 0.7f,
        MaxBloomDegrees = 4.5f,
        SpreadRecoveryPerSecond = 5f,
        AimSpreadScale = 0.5f,
        FullDamageRange = 15f,
        LongRange = 45f,
        LongRangeDamageScale = 0.4f,
        NoiseMetres = 30f,
        MaxNoiseMetres = 45f,
        KickDegrees = 0.8f,
        FlashRadius = 7f,
    };

    // Made when first asked for: this file's fields are set before the grenade's, which is in another.
    private static WeaponDefinition? _flashbang, _stunGrenade, _smokeBomb, _coconut;

    /// <summary>The flashbang: thrown like the grenade on a short fuse. It hurts nobody and blinds everybody, whoever threw it included.</summary>
    public static WeaponDefinition Flashbang => _flashbang ??= Grenade with
    {
        Id = "flashbang",
        Name = "FLASHBANG",
        Burst = BurstKind.Flash,
        MagazineSize = 4,
        StartingMagazine = 2,
        FuseSeconds = 1.8f,
        Damage = 0f,
    };

    /// <summary>The stun grenade: whoever it catches is out cold, and unhurt.</summary>
    public static WeaponDefinition StunGrenade => _stunGrenade ??= Grenade with
    {
        Id = "stun_grenade",
        Name = "STUN GRENADE",
        Burst = BurstKind.Stun,
        MagazineSize = 6,
        StartingMagazine = 4,
        FuseSeconds = 2f,
        Damage = 0f,
    };

    /// <summary>Quill's coconut (RETREAT): a stun grenade in a shell. Two come in the parcel, one to a hand.</summary>
    public static WeaponDefinition Coconut => _coconut ??= StunGrenade with
    {
        Id = "coconut",
        Name = "COCONUT",
        MagazineSize = 4,
        StartingMagazine = 1,
    };

    /// <summary>The smoke bomb: it breaks where it lands and fills that room, and only that room.</summary>
    public static WeaponDefinition SmokeBomb => _smokeBomb ??= Grenade with
    {
        Id = "smoke_bomb",
        Name = "SMOKE BOMB",
        Burst = BurstKind.Smoke,
        MagazineSize = 2,
        StartingMagazine = 1,
        FuseSeconds = 4f,
        Damage = 0f,
    };

    /// <summary>
    /// The trip bomb: fixed to a wall with the trigger, with a beam across to whatever faces it
    /// (GameSim.TripBombs.cs). Its count is how many are left to lay.
    /// </summary>
    public static WeaponDefinition TripBomb { get; } = new()
    {
        Id = "trip_bomb",
        Name = "TRIP BOMB",
        Kind = WeaponKind.Tool,
        MagazineSize = 6,
        StartingMagazine = 3,
        ShotsPerSecond = 1.5f,
        Damage = 200f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.35f,
        NoiseMetres = 0f,
        MaxNoiseMetres = 0f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Anvil: a shoulder launcher left in QUARRY's blasting store (R48; Gavin: helicopters fall "only
    /// with something heavy you find in the quarry"). One rocket in the tube and four to follow (five for three helicopters: Gavin), slow enough
    /// to be watched. It is found, never issued. Every number is a first guess.
    /// </summary>
    public static WeaponDefinition Launcher { get; } = new()
    {
        Id = "anvil",
        Name = "ANVIL LAUNCHER",
        Rocket = true,
        Ammo = AmmoKind.Rocket,
        MagazineSize = 1,
        StartingReserve = 4,
        ShotsPerSecond = 1f,
        ThrowSpeed = 36f,
        Damage = 260f,
        ReloadSeconds = 2.6f,
        ReloadClickSeconds = 1.8f,
        RaiseSeconds = 0.6f,
        LowerSeconds = 0.4f,
        NoiseMetres = 60f,
        MaxNoiseMetres = 60f,
        AimFieldOfViewDegrees = 34f,
        SecondAimFieldOfViewDegrees = 18f,
        KickDegrees = 5f,
        FlashRadius = 9f,
    };

    /// <summary>
    /// The scanner: a grey thing the size of a pocket telephone that feels metal and knows faces (AIRPORT;
    /// <c>GameSim.Hunt.cs</c>). It is no weapon and nobody looks twice at it. The trigger is held on a face, which the
    /// hunt reads for itself.
    /// </summary>
    public static WeaponDefinition Scanner { get; } = new()
    {
        Id = "scanner",
        Name = "SCANNER",
        Kind = WeaponKind.Tool,
        Inert = true,
        MagazineSize = 1,
        ShotsPerSecond = 1f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.3f,
        NoiseMetres = 0f,
        MaxNoiseMetres = 0f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    private static IReadOnlyList<WeaponDefinition>? _actTwo;

    /// <summary>What Act Two adds, in the order the armoury bay gives it. A weapon with two forms is here once, as it is issued.</summary>
    public static IReadOnlyList<WeaponDefinition> ActTwo => _actTwo ??= [Crimson8, Suitcase, TripBomb, Flashbang, StunGrenade, SmokeBomb, Coconut];

    /// <summary>
    /// A weapon in the number a mission issues. Act One's thrown things hold no more than they were issued
    /// with; Act Two's keep room for those found on the way (RAID leaves a second smoke bomb to find).
    /// </summary>
    public static WeaponDefinition Issued(WeaponDefinition weapon, int count) =>
        count <= 0 || weapon.Kind == WeaponKind.Gun || weapon.Ammo != AmmoKind.None ? weapon
        : (FindActTwo(weapon.Id) ?? FindActThree(weapon.Id)) is null ? weapon with { MagazineSize = count, StartingMagazine = count }
        : weapon with { StartingMagazine = count, MagazineSize = Math.Max(count, weapon.MagazineSize) };

    private static WeaponDefinition? FindActTwo(string id) => id switch
    {
        "crimson8" => Crimson8,
        "crimson8_s" => Crimson8Quiet,
        "suitcase" => Suitcase,
        "suitcase_gun" => SuitcaseGun,
        "flashbang" => Flashbang,
        "stun_grenade" => StunGrenade,
        "coconut" => Coconut,
        "smoke_bomb" => SmokeBomb,
        "trip_bomb" => TripBomb,
        "anvil" => Launcher,
        "scanner" => Scanner,
        _ => null,
    };
}
