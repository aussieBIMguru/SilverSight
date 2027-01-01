namespace SilverSight.Sim.Weapons;

/// <summary>How a gun's trigger works.</summary>
public enum FireMode
{
    /// <summary>One shot a press.</summary>
    Single,
    /// <summary>Fires for as long as the trigger is held.</summary>
    Automatic,
    /// <summary>One shot a press, with the bolt worked by hand between shots.</summary>
    Bolt,
}

/// <summary>What sort of thing a weapon is: it decides what the trigger does.</summary>
public enum WeaponKind
{
    /// <summary>Fires rounds from a magazine.</summary>
    Gun,
    /// <summary>Slashes; thrown while aiming. Its "magazine" is how many are in hand.</summary>
    Knife,
    /// <summary>Thrown: hold the trigger to cook it, let go to throw. Its "magazine" is how many are carried.</summary>
    Grenade,
    /// <summary>
    /// A gadget held in the hand and worked with the trigger: the Travelling Kettle. Its "magazine" is how
    /// many uses it has in it; it stays in the hand when empty, to be filled again.
    /// </summary>
    Tool,
    /// <summary>Not a weapon in the hand but what a launcher sends (<see cref="WeaponDefinition.Rocket"/>), on its way.</summary>
    Rocket,
    /// <summary>Slashes on a tap, cuts heavily on a hold, and blocks another sword while aiming (R62). Never thrown.</summary>
    Sword,
}

/// <summary>What a thrown thing with a fuse does when it goes off.</summary>
public enum BurstKind
{
    /// <summary>Explodes, and hurts.</summary>
    Blast,
    /// <summary>Blinds whoever has a clear line to it, the player included.</summary>
    Flash,
    /// <summary>Knocks out whoever has a clear line to it, unhurt.</summary>
    Stun,
    /// <summary>Fills the room it is in with smoke.</summary>
    Smoke,
    /// <summary>Stops everything electronic near it for a while, and hurts nobody (R62).</summary>
    Pulse,
}

/// <summary>
/// Everything about a gun, as data (ENGINE §5). All names and shapes are our own; every number is a first
/// guess until played.
/// </summary>
public sealed record WeaponDefinition
{
    /// <summary>What sort of weapon it is.</summary>
    public WeaponKind Kind { get; init; } = WeaponKind.Gun;

    /// <summary>What it is loaded with. Guns of one kind share one store of rounds; None keeps its own.</summary>
    public AmmoKind Ammo { get; init; }

    /// <summary>True for a launcher: its round is a rocket that flies at <see cref="ThrowSpeed"/> and bursts on what it meets (R48).</summary>
    public bool Rocket { get; init; }

    /// <summary>Projectiles in each shot: one for a rifle, several for a shotgun. Each does <see cref="Damage"/>.</summary>
    public int Pellets { get; init; } = 1;

    /// <summary>Rounds in the magazine when first given; −1 for a full one. For knives and grenades, how many you start with.</summary>
    public int StartingMagazine { get; init; } = -1;

    /// <summary>For a grenade: seconds from pulling the pin to the bang.</summary>
    public float FuseSeconds { get; init; }

    /// <summary>For anything thrown: how fast it leaves the hand, in metres a second.</summary>
    public float ThrowSpeed { get; init; }

    /// <summary>
    /// For a tool that winds itself up again: seconds after a use before it has another. 0 for one that
    /// does not. Such a tool never runs out and cannot be worked twice running.
    /// </summary>
    public float RechargeSeconds { get; init; }

    /// <summary>Stable id, also used to find its sound and its model.</summary>
    public required string Id { get; init; }

    /// <summary>Name shown to the player.</summary>
    public required string Name { get; init; }

    /// <summary>How the trigger works.</summary>
    public FireMode Mode { get; init; } = FireMode.Single;

    /// <summary>Rounds in a full magazine.</summary>
    public required int MagazineSize { get; init; }

    /// <summary>Rounds carried besides the magazine when the gun is first given.</summary>
    public int StartingReserve { get; init; }

    /// <summary>Most shots a second.</summary>
    public required float ShotsPerSecond { get; init; }

    /// <summary>Damage to a torso at close range. A normal guard has 100 health.</summary>
    public required float Damage { get; init; }

    /// <summary>Seconds a reload takes, start to ready.</summary>
    public required float ReloadSeconds { get; init; }

    /// <summary>Seconds into a reload when the magazine clicks in. Ammo moves at this moment.</summary>
    public required float ReloadClickSeconds { get; init; }

    /// <summary>Seconds to bring the gun up.</summary>
    public float RaiseSeconds { get; init; } = 0.3f;

    /// <summary>Seconds to put the gun away.</summary>
    public float LowerSeconds { get; init; } = 0.22f;

    /// <summary>Spread of a calm first shot from the hip, as the half-angle of a cone in degrees.</summary>
    public float BaseSpreadDegrees { get; init; } = 0.6f;

    /// <summary>Spread added while moving.</summary>
    public float MoveSpreadDegrees { get; init; } = 1.2f;

    /// <summary>Spread each shot adds.</summary>
    public float SpreadPerShotDegrees { get; init; } = 0.8f;

    /// <summary>The most spread sustained fire can build up.</summary>
    public float MaxBloomDegrees { get; init; } = 4f;

    /// <summary>Degrees of built-up spread lost each second.</summary>
    public float SpreadRecoveryPerSecond { get; init; } = 6f;

    /// <summary>Spread while precision aiming, as a share of the hip spread.</summary>
    public float AimSpreadScale { get; init; } = 0.3f;

    /// <summary>
    /// A big gun: one round to the head always kills, whatever the difficulty and whether or not he knows
    /// you are there (Gavin, 27 Dec 2026). With any other a man who knows may only stagger the first time.
    /// </summary>
    public bool HeadAlwaysKills { get; init; }

    /// <summary>True for a round that goes through a helmet as if it were not there (R62).</summary>
    public bool PiercesHelmets { get; init; }

    /// <summary>Metres within which a shot does full damage.</summary>
    public float FullDamageRange { get; init; } = 15f;

    /// <summary>Metres beyond which damage has fallen as far as it will.</summary>
    public float LongRange { get; init; } = 50f;

    /// <summary>Damage at long range, as a share of full damage.</summary>
    public float LongRangeDamageScale { get; init; } = 0.5f;

    /// <summary>How far the shot is heard in the open, in metres.</summary>
    public required float NoiseMetres { get; init; }

    /// <summary>How much louder each shot of a burst is than the first, as a share (BRIEF §8).</summary>
    public float NoiseGrowthPerShot { get; init; } = 0.1f;

    /// <summary>The loudest sustained fire gets, in metres.</summary>
    public float MaxNoiseMetres { get; init; }

    /// <summary>Field of view while precision aiming, in degrees.</summary>
    public float AimFieldOfViewDegrees { get; init; } = 48f;

    /// <summary>A second, closer zoom for scoped guns; 0 if there is none.</summary>
    public float SecondAimFieldOfViewDegrees { get; init; }

    /// <summary>Degrees the view kicks up with each shot.</summary>
    public float KickDegrees { get; init; } = 1.2f;

    /// <summary>How far the muzzle flash lights the room, in metres; 0 for none (a silenced gun).</summary>
    public float FlashRadius { get; init; } = 7f;

    /// <summary>
    /// The id of what this becomes with the Special button, in the same slot and with the same rounds in
    /// it; null for something with only one form (R40). The two name each other.
    /// </summary>
    public string? OtherForm { get; init; }

    /// <summary>True where a mission issues it without the means to change it: a pistol whose silencer comes later.</summary>
    public bool FormLocked { get; init; }

    /// <summary>For a tool the trigger does nothing with: a shut suitcase, which is only carried.</summary>
    public bool Inert { get; init; }

    /// <summary>For something thrown with a fuse: what it does when it goes off (R40).</summary>
    public BurstKind Burst { get; init; }

    /// <summary>For a dart: seconds from when it strikes until whoever it struck is asleep. 0 for anything that wounds (R62).</summary>
    public float SleepSeconds { get; init; }

    /// <summary>True for a round that lies where it stopped and can be picked up and fired again: a harpoon (R62).</summary>
    public bool Retrievable { get; init; }

    /// <summary>How fast its carrier moves with it in hand, as a share of their usual speed: under 1 for something heavy (R62).</summary>
    public float CarryScale { get; init; } = 1f;

    /// <summary>For a sword: what its heavy cut does to someone who saw it coming (R62).</summary>
    public float HeavyDamage { get; init; }

    /// <summary>For a blade: how far it reaches, in metres across the floor; 0 for the knife's reach (R62).</summary>
    public float ReachMetres { get; init; }

    /// <summary>For something of the knife's kind that is only ever thrown: the trigger throws it, aiming or not (R62).</summary>
    public bool ThrownFromHip { get; init; }

    /// <summary>For a thrown blade: what it does to someone who saw it coming, and to someone who didn't; 0 for the knife's (R62).</summary>
    public float ThrownDamage { get; init; }

    /// <inheritdoc cref="ThrownDamage"/>
    public float ThrownUnawareDamage { get; init; }

    /// <summary>For a thrown blade: how much of a thrown thing's weight it feels, or null for as much as the knife.</summary>
    public float? ThrownGravityShare { get; init; }

    /// <summary>For a thrown blade: how far guards hear it land, in metres, or null for as far as the knife.</summary>
    public float? ThrownLandMetres { get; init; }

    /// <summary>Seconds between shots.</summary>
    public float ShotInterval => 1f / MathF.Max(ShotsPerSecond, 0.01f);

    /// <summary>Damage at a distance: full to <see cref="FullDamageRange"/>, falling to the long-range share.</summary>
    public float DamageAt(float metres)
    {
        if (metres <= FullDamageRange)
        {
            return Damage;
        }

        float fall = Math.Clamp((metres - FullDamageRange) / MathF.Max(LongRange - FullDamageRange, 0.01f), 0f, 1f);
        return Damage * (1f + (LongRangeDamageScale - 1f) * fall);
    }
}

/// <summary>The guns. The core four come first (BRIEF §6); the type in brackets is what each should feel like.</summary>
public static partial class Arsenal
{
    /// <summary>Standard sidearm (compact pocket-pistol type): small, accurate, 7 rounds.</summary>
    public static WeaponDefinition Wren9 { get; } = new()
    {
        Id = "wren9",
        Name = "WREN 9",
        Ammo = AmmoKind.Pistol,
        MagazineSize = 7,
        StartingReserve = 42,
        ShotsPerSecond = 5f,
        Damage = 25f,
        ReloadSeconds = 1.4f,
        ReloadClickSeconds = 0.8f,
        BaseSpreadDegrees = 0.5f,
        SpreadPerShotDegrees = 0.9f,
        NoiseMetres = 22f,
        MaxNoiseMetres = 30f,
        KickDegrees = 1.4f,
    };

    /// <summary>Silenced pistol (modern service-pistol type): bigger magazine, a little less damage, very quiet.</summary>
    public static WeaponDefinition HaldenS { get; } = new()
    {
        Id = "halden_s",
        Name = "HALDEN S",
        Ammo = AmmoKind.Pistol,
        MagazineSize = 16,
        StartingReserve = 64,
        ShotsPerSecond = 5f,
        Damage = 22f,
        ReloadSeconds = 1.6f,
        ReloadClickSeconds = 0.9f,
        BaseSpreadDegrees = 0.55f,
        SpreadPerShotDegrees = 0.7f,
        NoiseMetres = 4f,
        MaxNoiseMetres = 6f,
        KickDegrees = 1f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// Guard rifle (common assault-rifle type): sprays when held, heard across the level. It was the Kolt-Varga until 2.0.0 (D-619), and
    /// keeps that id: levels players made in 1.0.0 name it.
    /// </summary>
    public static WeaponDefinition KoltVarga74 { get; } = new()
    {
        Id = "kolt_varga_74",
        Name = "KLT-VARGA 74",
        Ammo = AmmoKind.Machine,
        Mode = FireMode.Automatic,
        MagazineSize = 30,
        StartingReserve = 120,
        ShotsPerSecond = 10f,
        Damage = 20f,
        HeadAlwaysKills = true,
        ReloadSeconds = 2f,
        ReloadClickSeconds = 1.2f,
        RaiseSeconds = 0.4f,
        BaseSpreadDegrees = 0.8f,
        MoveSpreadDegrees = 2f,
        // Ten shots a second add 9 degrees a second and 4 settle, so a held trigger opens up in half a second.
        SpreadPerShotDegrees = 0.9f,
        MaxBloomDegrees = 5f,
        SpreadRecoveryPerSecond = 4f,
        FullDamageRange = 25f,
        LongRange = 80f,
        NoiseMetres = 45f,
        MaxNoiseMetres = 70f,
        AimFieldOfViewDegrees = 44f,
        KickDegrees = 0.9f,
        FlashRadius = 9f,
    };

    /// <summary>Tactical sniper rifle: slow bolt, two zooms, one torso shot kills.</summary>
    public static WeaponDefinition Longacre { get; } = new()
    {
        Id = "longacre",
        Name = "LONGACRE",
        Ammo = AmmoKind.Rifle,
        Mode = FireMode.Bolt,
        MagazineSize = 5,
        StartingReserve = 20,
        ShotsPerSecond = 0.8f,
        Damage = 100f,
        HeadAlwaysKills = true,
        PiercesHelmets = true,
        ReloadSeconds = 2.6f,
        ReloadClickSeconds = 1.7f,
        RaiseSeconds = 0.5f,
        BaseSpreadDegrees = 2.2f,
        MoveSpreadDegrees = 3f,
        SpreadPerShotDegrees = 0f,
        AimSpreadScale = 0.02f,
        FullDamageRange = 200f,
        LongRange = 400f,
        LongRangeDamageScale = 0.9f,
        NoiseMetres = 55f,
        MaxNoiseMetres = 55f,
        AimFieldOfViewDegrees = 20f,
        SecondAimFieldOfViewDegrees = 9f,
        KickDegrees = 3f,
        FlashRadius = 9f,
    };

    /// <summary>
    /// Pump shotgun: nine pellets in a wide cone, worked by hand between shots. Murderous across a room,
    /// little use across a yard, and heard everywhere.
    /// </summary>
    public static WeaponDefinition Harrow12 { get; } = new()
    {
        Id = "harrow12",
        Name = "HARROW 12",
        Ammo = AmmoKind.Shell,
        Mode = FireMode.Bolt,
        Pellets = 9,
        MagazineSize = 5,
        StartingReserve = 20,
        ShotsPerSecond = 1.15f,
        Damage = 16f,
        ReloadSeconds = 2.8f,
        ReloadClickSeconds = 2f,
        RaiseSeconds = 0.45f,
        BaseSpreadDegrees = 3.4f,
        MoveSpreadDegrees = 0.8f,
        SpreadPerShotDegrees = 0f,
        AimSpreadScale = 0.75f,
        FullDamageRange = 7f,
        LongRange = 26f,
        LongRangeDamageScale = 0.2f,
        NoiseMetres = 55f,
        MaxNoiseMetres = 55f,
        AimFieldOfViewDegrees = 50f,
        KickDegrees = 4f,
        FlashRadius = 10f,
    };

    /// <summary>
    /// The knife: a slash that kills a man who hasn't seen you and wounds one who has; thrown while aiming,
    /// and picked up again where it lands. It kills, where a strike with a gun only knocks out: quiet, but
    /// never clean.
    /// </summary>
    public static WeaponDefinition Knife { get; } = new()
    {
        Id = "knife",
        Name = "KNIFE",
        Kind = WeaponKind.Knife,
        MagazineSize = 3,
        StartingMagazine = 1,
        ShotsPerSecond = 1.6f,
        Damage = 55f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.35f,
        NoiseMetres = 2f,
        MaxNoiseMetres = 2f,
        ThrowSpeed = 24f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>The grenade: hold to cook, let go to throw. Three and a half seconds from the pin.</summary>
    public static WeaponDefinition Grenade { get; } = new()
    {
        Id = "grenade",
        Name = "GRENADE",
        Kind = WeaponKind.Grenade,
        MagazineSize = 6,
        StartingMagazine = 3,
        ShotsPerSecond = 1.2f,
        Damage = 200f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.35f,
        NoiseMetres = 3f,
        MaxNoiseMetres = 3f,
        FuseSeconds = 3.5f,
        ThrowSpeed = 13f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Travelling Kettle (STORY, mission 2), held and worked like a weapon: the trigger empties it
    /// into the carriage as steam. One fill; any tap fills it again. Not one of
    /// <see cref="Everything"/>: a mission issues it.
    /// </summary>
    public static WeaponDefinition Kettle { get; } = new()
    {
        Id = "kettle",
        Name = "KETTLE",
        Kind = WeaponKind.Tool,
        MagazineSize = 1,
        StartingMagazine = 1,
        ShotsPerSecond = 0.8f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.35f,
        NoiseMetres = 6f,
        MaxNoiseMetres = 6f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// A miniature camera, held and worked like the kettle: the trigger is its shutter. It photographs a
    /// ledger or a chart that is in front of it and does nothing to anybody. Not one of
    /// <see cref="Everything"/>: a mission issues it. Its count is the film left.
    /// </summary>
    public static WeaponDefinition Camera { get; } = new()
    {
        Id = "camera",
        Name = "CAMERA",
        Kind = WeaponKind.Tool,
        MagazineSize = 24,
        StartingMagazine = 24,
        ShotsPerSecond = 1.5f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.3f,
        NoiseMetres = 1.5f,
        MaxNoiseMetres = 1.5f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Clockwork Cricket (ARCHIVE): a wind-up tin thing thrown with the trigger. Where it lands it
    /// whistles, then chirps, and whoever is nearest comes to see what it is. One; it can be picked up
    /// where it lies and thrown again. Not one of <see cref="Everything"/>: a mission issues it.
    /// </summary>
    public static WeaponDefinition Cricket { get; } = new()
    {
        Id = "cricket",
        Name = "CLOCKWORK CRICKET",
        Kind = WeaponKind.Tool,
        MagazineSize = 1,
        StartingMagazine = 1,
        ShotsPerSecond = 1f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.3f,
        NoiseMetres = 0f,
        MaxNoiseMetres = 0f,
        ThrowSpeed = 9f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Nightcap (ARCHIVE; Gavin: "a tranq gun or something like that... could be a taser I guess to
    /// justify it being a recharge time"): a stun device that looks like a pocket telephone. The trigger
    /// puts whoever is in front of it, within a few metres, to sleep where he stands. It never runs out,
    /// and takes half a minute to wind itself up again. Not one of <see cref="Everything"/>.
    /// </summary>
    public static WeaponDefinition Nightcap { get; } = new()
    {
        Id = "nightcap",
        Name = "NIGHTCAP",
        Kind = WeaponKind.Tool,
        MagazineSize = 1,
        StartingMagazine = 1,
        RechargeSeconds = 30f,
        ShotsPerSecond = 1f,
        Damage = 0f,
        ReloadSeconds = 0f,
        ReloadClickSeconds = 0f,
        RaiseSeconds = 0.3f,
        NoiseMetres = 2f,
        MaxNoiseMetres = 2f,
        KickDegrees = 0f,
        FlashRadius = 0f,
    };

    /// <summary>
    /// The Blinker (ARCHIVE; Gavin: "a temporary jamming device that disables a camera you aim it at for
    /// like 15 seconds"): looks like a pager. The trigger blinds the camera it is pointed at for a
    /// quarter of a minute. It never runs out, and takes half a minute to wind itself up again. Not one
    /// of <see cref="Everything"/>.
    /// </summary>
    public static WeaponDefinition Blinker { get; } = new()
    {
        Id = "blinker",
        Name = "BLINKER",
        Kind = WeaponKind.Tool,
        MagazineSize = 1,
        StartingMagazine = 1,
        RechargeSeconds = 30f,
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

    /// <summary>
    /// The detonator (JUNGLE; Gavin, 24 Dec 2026: "maybe detonator is an item? having a macro key seems
    /// silly"): a small box with a guarded switch, held like the camera. The trigger sets off every
    /// charge that is waiting for it. It never runs out. Not one of <see cref="Everything"/>.
    /// </summary>
    public static WeaponDefinition Detonator { get; } = new()
    {
        Id = "detonator",
        Name = "DETONATOR",
        Kind = WeaponKind.Tool,
        MagazineSize = 1,
        StartingMagazine = 1,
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

    /// <summary>
    /// Quill's dog biscuits (MANSION): thrown with the trigger. A dog that smells one forgets whatever it was following.
    /// Not one of <see cref="Everything"/>.
    /// </summary>
    public static WeaponDefinition Biscuit { get; } = Cricket with { Id = "biscuit", Name = "DOG BISCUITS", MagazineSize = 3, StartingMagazine = 3 };

    /// <summary>The core four, in the order the number keys pick them.</summary>
    public static IReadOnlyList<WeaponDefinition> CoreFour { get; } = [Wren9, HaldenS, KoltVarga74, Longacre];

    /// <summary>Everything, in number-key order: the core four, then the shotgun, the knife and grenades (R9).</summary>
    public static IReadOnlyList<WeaponDefinition> Everything { get; } = [Wren9, HaldenS, KoltVarga74, Longacre, Harrow12, Knife, Grenade];

    /// <summary>The weapon with an id, or null.</summary>
    public static WeaponDefinition? Find(string id)
    {
        // By index: a foreach over the interface would allocate, and this is asked in the middle of a fight.
        for (int i = 0; i < Everything.Count; i++)
        {
            if (Everything[i].Id == id)
            {
                return Everything[i];
            }
        }

        return id == Kettle.Id ? Kettle : id == Camera.Id ? Camera : id == Cricket.Id ? Cricket : id == Nightcap.Id ? Nightcap : id == Blinker.Id ? Blinker
            : id == LongacreQuiet.Id ? LongacreQuiet : id == Detonator.Id ? Detonator : id == Biscuit.Id ? Biscuit
            : id == Krieg.Id ? Krieg : id == KriegQuiet.Id ? KriegQuiet : id == OpusMagnum.Id ? OpusMagnum : FindActTwo(id) ?? FindActThree(id);
    }

    /// <summary>
    /// The Longacre with its silencer on (SHIPYARD's dead drop): the same rifle, heard no further than a
    /// cough, with no flash. Fewer rounds come with it. Its numbers are first guesses.
    /// </summary>
    public static WeaponDefinition LongacreQuiet { get; } = Longacre with
    {
        Id = "longacre_s",
        Name = "LONGACRE, SILENCED",
        StartingReserve = 10,
        NoiseMetres = 6f,
        MaxNoiseMetres = 6f,
        FlashRadius = 0f,
    };
}
