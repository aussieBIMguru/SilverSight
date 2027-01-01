namespace SilverSight.Sim.Weapons;

/// <summary>What the gun in hand is doing (ENGINE §5).</summary>
public enum WeaponPhase
{
    /// <summary>Put away: nothing in hand.</summary>
    Holstered,
    /// <summary>Coming up into view.</summary>
    Raising,
    /// <summary>Ready to fire.</summary>
    Ready,
    /// <summary>Just fired; waiting out the time between shots.</summary>
    Firing,
    /// <summary>Out of view, changing the magazine.</summary>
    Reloading,
    /// <summary>Going down, to be put away or swapped.</summary>
    Lowering,
    /// <summary>Swinging the gun as a club, or slashing with the knife.</summary>
    Striking,
    /// <summary>Holding a grenade with the pin out.</summary>
    Cooking,
    /// <summary>Changing it to its other form: a silencer going on, a suitcase being opened (R40).</summary>
    Changing,
    /// <summary>A sword drawn back with the trigger held: a slash if it is let go, a heavy cut if it is not (R62).</summary>
    WindingUp,
}

/// <summary>Something a step of the weapon machine did that the rest of the sim or the view must hear about.</summary>
public enum WeaponSignal
{
    /// <summary>Nothing.</summary>
    None,
    /// <summary>A round was fired this step.</summary>
    Fired,
    /// <summary>The trigger was pulled on an empty gun with nothing to reload.</summary>
    DryFire,
    /// <summary>A reload began.</summary>
    ReloadStarted,
    /// <summary>The magazine clicked in: ammo moved.</summary>
    ReloadClicked,
    /// <summary>The gun in hand changed, or came out, or was put away.</summary>
    Switched,
    /// <summary>A strike with the gun began.</summary>
    StrikeStarted,
    /// <summary>The strike reached the moment it connects, if anything is there.</summary>
    StrikeLanded,
    /// <summary>The knife left the hand.</summary>
    KnifeThrown,
    /// <summary>A grenade's pin came out: its fuse is running in the hand.</summary>
    GrenadePinPulled,
    /// <summary>The grenade left the hand, or went off in it. <see cref="PlayerWeapons.Cooked"/> says how long it was held.</summary>
    GrenadeThrown,
    /// <summary>A tool in the hand was worked: the kettle let off.</summary>
    ToolUsed,
    /// <summary>A change to the other form began. <see cref="PlayerWeapons.ChangingTo"/> says to what.</summary>
    ChangeStarted,
    /// <summary>What is in hand is now its other form.</summary>
    FormChanged,
    /// <summary>It has another form, but not here: the mission has not issued the means.</summary>
    ChangeRefused,
}

/// <summary>One gun being carried.</summary>
public sealed class WeaponSlot
{
    // The store of rounds every gun of a kind draws on, by AmmoKind; shared with the other slots.
    private readonly int[] _store;
    private int _own;

    internal WeaponSlot(WeaponDefinition definition, int[] store)
    {
        Definition = definition;
        _store = store;
        Magazine = definition.StartingMagazine >= 0 ? definition.StartingMagazine : definition.MagazineSize;

        // What comes with a gun goes into the store with what was there already.
        Reserve += definition.StartingReserve;
    }

    /// <summary>Whether it can be brought out: a gun always can; a knife or grenades only while there is one left.</summary>
    public bool Usable => Definition.Kind is WeaponKind.Gun or WeaponKind.Tool || Magazine > 0;

    /// <summary>The gun, in the form it is in now (<see cref="WeaponDefinition.OtherForm"/>).</summary>
    public WeaponDefinition Definition { get; internal set; }

    /// <summary>Rounds in the magazine.</summary>
    public int Magazine { get; internal set; }

    /// <summary>
    /// Rounds carried besides: for a gun, all there are of its kind of ammunition, which every gun of
    /// that kind shares.
    /// </summary>
    public int Reserve
    {
        get => Definition.Ammo == AmmoKind.None ? _own : _store[(int)Definition.Ammo];
        internal set
        {
            if (Definition.Ammo == AmmoKind.None)
            {
                _own = value;
            }
            else
            {
                _store[(int)Definition.Ammo] = value;
            }
        }
    }

    /// <summary>For a tool that winds itself up again: seconds until it has its next use. 0 when it is ready.</summary>
    public float RechargeLeft { get; internal set; }
}
