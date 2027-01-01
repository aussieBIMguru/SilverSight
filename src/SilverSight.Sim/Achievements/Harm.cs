namespace SilverSight.Sim.Achievements;

/// <summary>The ways the player, or something working for them, puts somebody on the floor.</summary>
public enum HarmKind
{
    /// <summary>Not the player's doing: a guard's round, a partner's, the place itself.</summary>
    Other,

    /// <summary>A round from a gun.</summary>
    Gun,

    /// <summary>A blade in the hand.</summary>
    Slash,

    /// <summary>A blade that was thrown.</summary>
    ThrownBlade,

    /// <summary>A blow with a gun or a bare hand, or a gadget that puts one person to sleep.</summary>
    Blow,

    /// <summary>A stun grenade, or anything else that stuns everybody near it.</summary>
    Stun,

    /// <summary>An explosion.</summary>
    Blast,

    /// <summary>A trap the player set that is not itself an explosion.</summary>
    Trap,

    /// <summary>A drone gun that has been taken over.</summary>
    DroneGun,
}

/// <summary>What put somebody down: read only by the achievements, and noted as it happens because nothing else says.</summary>
/// <param name="Kind">How.</param>
/// <param name="With">With what: a weapon's id, or one of the names here; empty where there is nothing to say.</param>
/// <param name="Blast">For an explosion, which one it was, counting from the start: two people with the same number went to the same blast.</param>
public readonly record struct Harm(HarmKind Kind, string With = "", int Blast = 0)
{
    /// <summary>What an explosion was, where it was not a weapon's: a planted charge, a fuel drum, and a snowmobile going up.</summary>
    public const string Charge = "charge", Drum = "drum", Sled = "sled";

    /// <summary>Whether it was the player's own doing.</summary>
    public bool ByPlayer => Kind is not (HarmKind.Other or HarmKind.DroneGun);

    /// <summary>Whether it was a blade, in the hand or thrown.</summary>
    public bool ByBlade => Kind is HarmKind.Slash or HarmKind.ThrownBlade;

    /// <summary>Whether it was an explosion of one sort.</summary>
    public bool BlownUpBy(string what) => Kind == HarmKind.Blast && With == what;
}

/// <summary>What the player's last shot did, for the achievements.</summary>
/// <param name="Weapon">The gun's id.</param>
/// <param name="Noise">How far off it could be heard, in metres.</param>
/// <param name="Struck">Whether it found somebody, or something that counts as a target.</param>
/// <param name="TookHat">Whether it took a hat off.</param>
/// <param name="Head">The figure it struck in the head, or −1.</param>
public readonly record struct PlayerShot(string Weapon, float Noise, bool Struck, bool TookHat, int Head);

/// <summary>How a helicopter was brought down.</summary>
public enum HelicopterEnd
{
    /// <summary>It is still up, or something else did it.</summary>
    Other,

    /// <summary>A rocket.</summary>
    Rocket,

    /// <summary>The player shot its pilot.</summary>
    Pilot,

    /// <summary>The player shot its fuel tanks.</summary>
    Tanks,

    /// <summary>As <see cref="Tanks"/>, and nothing but the Crimson 8 ever touched them.</summary>
    TanksByCrimson,
}
