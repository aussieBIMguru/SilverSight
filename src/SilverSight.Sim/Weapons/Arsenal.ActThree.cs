namespace SilverSight.Sim.Weapons;

// Act Three's armoury (R62; ai/ACT3.md §3). Like Act Two's, none of it is in Everything, Later or All, so
// nothing in the first two acts is issued any of it. Every number is a first guess until played.
public static partial class Arsenal
{
    /// <summary>
    /// The Lullaby: a dart pistol for everybody who is only doing their job. One dart at a time, and whoever
    /// it strikes is asleep a moment later, unhurt.
    /// </summary>
    public static WeaponDefinition DartPistol { get; } = new()
    {
        Id = "lullaby",
        Name = "LULLABY",
        Ammo = AmmoKind.Dart,
        MagazineSize = 1,
        StartingReserve = 17,
        ShotsPerSecond = 2f,
        SleepSeconds = 1.5f,
        Damage = 0f,
        ReloadSeconds = 1.3f,
        ReloadClickSeconds = 0.8f,
        BaseSpreadDegrees = 0.3f,
        MoveSpreadDegrees = 1f,
        SpreadPerShotDegrees = 0f,
        NoiseMetres = 3f,
        MaxNoiseMetres = 3f,
        KickDegrees = 0.5f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Narwhal: a harpoon gun. One heavy shot that kills, a slow reload, and a harpoon that can be pulled
    /// out of what it struck. Quiet, and out of its depth past the length of a room on land.
    /// </summary>
    public static WeaponDefinition HarpoonGun { get; } = new()
    {
        Id = "narwhal",
        Name = "NARWHAL",
        Ammo = AmmoKind.Harpoon,
        MagazineSize = 1,
        StartingReserve = 7,
        ShotsPerSecond = 1f,
        Retrievable = true,
        Damage = 400f,
        HeadAlwaysKills = true,
        PiercesHelmets = true,
        ReloadSeconds = 2.6f,
        ReloadClickSeconds = 1.9f,
        RaiseSeconds = 0.45f,
        BaseSpreadDegrees = 0.6f,
        MoveSpreadDegrees = 1.5f,
        SpreadPerShotDegrees = 0f,
        FullDamageRange = 18f,
        LongRange = 32f,
        LongRangeDamageScale = 0.1f,
        NoiseMetres = 7f,
        MaxNoiseMetres = 7f,
        KickDegrees = 2.6f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Thresher: a belt-fed machine gun for LAUNCH. A hundred rounds before a long reload, heard by
    /// everybody, and too heavy to run with.
    /// </summary>
    public static WeaponDefinition BeltGun { get; } = new()
    {
        Id = "thresher",
        Name = "THRESHER",
        Ammo = AmmoKind.Machine,
        Mode = FireMode.Automatic,
        MagazineSize = 100,
        StartingReserve = 200,
        ShotsPerSecond = 11f,
        Damage = 26f,
        CarryScale = 0.7f,
        ReloadSeconds = 4.6f,
        ReloadClickSeconds = 3.4f,
        RaiseSeconds = 0.7f,
        LowerSeconds = 0.5f,
        BaseSpreadDegrees = 1.4f,
        MoveSpreadDegrees = 2.6f,
        SpreadPerShotDegrees = 0.45f,
        MaxBloomDegrees = 4f,
        SpreadRecoveryPerSecond = 4f,
        AimSpreadScale = 0.5f,
        FullDamageRange = 30f,
        LongRange = 90f,
        NoiseMetres = 60f,
        MaxNoiseMetres = 80f,
        AimFieldOfViewDegrees = 50f,
        KickDegrees = 0.8f,
        FlashRadius = 10f,
    };

    /// <summary>
    /// The katana: a tap slashes, a hold cuts heavily, and Aim puts it up against another sword. Like the
    /// knife it kills without a sound whoever never saw it coming.
    /// </summary>
    public static WeaponDefinition Katana { get; } = new()
    {
        Id = "katana",
        Name = "KATANA",
        Kind = WeaponKind.Sword,
        MagazineSize = 1,
        ShotsPerSecond = 2f,
        Damage = 60f,
        HeavyDamage = 150f,
        ReachMetres = 1.9f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.4f,
        NoiseMetres = 2f,
        MaxNoiseMetres = 2f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// Throwing stars: fast, flat and silent, and picked up again. They go true across any room, drop whoever never saw them coming,
    /// and only sting whoever did. Was 30 m/s, falling as the knife does (Gavin, 1 Jan 2027: "more range and speed, and is a stealth weapon").
    /// </summary>
    public static WeaponDefinition ThrowingStar { get; } = new()
    {
        Id = "star",
        Name = "THROWING STARS",
        Kind = WeaponKind.Knife,
        ThrownFromHip = true,
        MagazineSize = 8,
        StartingMagazine = 6,
        ShotsPerSecond = 2.5f,
        Damage = 0f,
        ThrownDamage = 35f,
        ThrownUnawareDamage = 200f,
        ThrowSpeed = 48f,
        ThrownGravityShare = 0.12f,
        ThrownLandMetres = 2.5f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        NoiseMetres = 0f,
        MaxNoiseMetres = 0f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    private static WeaponDefinition? _pulseDisc;

    /// <summary>The pulse disc: thrown like the grenade. Everything electronic near it stops for a while, and nobody is hurt.</summary>
    public static WeaponDefinition PulseDisc => _pulseDisc ??= Grenade with
    {
        Id = "pulse_disc",
        Name = "PULSE DISC",
        Burst = BurstKind.Pulse,
        MagazineSize = 4,
        StartingMagazine = 2,
        FuseSeconds = 1.5f,
        Damage = 0f,
    };

    private static WeaponDefinition? _spoofer, _longEar;

    /// <summary>
    /// The Mockingbird: a handset that speaks in somebody's own sergeant's voice. The trigger sends whoever is looked at to some
    /// other part of the place. Each falls for it once (R63).
    /// </summary>
    public static WeaponDefinition Spoofer => _spoofer ??= Blinker with { Id = "mockingbird", Name = "MOCKINGBIRD", RechargeSeconds = 45f };

    /// <summary>The Long Ear: a distance microphone. Held on somebody with the trigger down, it hears what they say, through glass and all (R63).</summary>
    public static WeaponDefinition LongEar => _longEar ??= Camera with { Id = "long_ear", Name = "LONG EAR", Inert = true, MagazineSize = 1, StartingMagazine = 1, NoiseMetres = 0f, MaxNoiseMetres = 0f };

    private static WeaponDefinition? _wrenQuiet;

    /// <summary>The Wren with a silencer on (FACTORY, R67; Gavin: "We also have the sleeper darts and silenced wren for later"): the same small gun, heard no further than the next machine, and a little less in each round. First guesses.</summary>
    public static WeaponDefinition WrenQuiet => _wrenQuiet ??= Wren9 with { Id = "wren9_s", Name = "WREN 9, SILENCED", Damage = 22f, NoiseMetres = 4f, MaxNoiseMetres = 6f, FlashRadius = 0f };

    private static IReadOnlyList<WeaponDefinition>? _actThree;

    /// <summary>What Act Three adds, in the order the proving bay gives it.</summary>
    public static IReadOnlyList<WeaponDefinition> ActThree => _actThree ??= [DartPistol, HarpoonGun, BeltGun, Katana, ThrowingStar, PulseDisc, Spoofer, LongEar, WrenQuiet];

    private static WeaponDefinition? FindActThree(string id)
    {
        for (int i = 0; i < ActThree.Count; i++)
        {
            if (ActThree[i].Id == id)
            {
                return ActThree[i];
            }
        }

        return null;
    }
}
