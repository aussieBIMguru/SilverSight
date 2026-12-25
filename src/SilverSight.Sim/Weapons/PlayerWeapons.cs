using SilverSight.Sim.Input;

namespace SilverSight.Sim.Weapons;

/// <summary>
/// The player's guns and the one state machine they all share: raise, ready, fire, reload, lower, switch.
/// The sim owns this; the weapon view only animates what it says.
/// </summary>
public sealed class PlayerWeapons
{
    /// <summary>A trigger press this long before the gun is ready again is remembered, in seconds.</summary>
    public const float TriggerMemorySeconds = 0.15f;

    /// <summary>Sustained fire stops counting as one burst after this long without a shot, in seconds.</summary>
    public const float BurstGapSeconds = 0.45f;

    /// <summary>Seconds a strike with the gun takes, swing and recovery. Any gun can strike (D-81). A first guess.</summary>
    public const float StrikeSeconds = 0.5f;

    /// <summary>Seconds into a strike when it connects.</summary>
    public const float StrikeLandsSeconds = 0.16f;

    private const int NoTarget = -1;
    private const int HolsterTarget = -2;

    private readonly List<WeaponSlot> _slots = [];
    private readonly int[] _store = new int[Enum.GetValues<AmmoKind>().Length];
    private CommandButtons _previousButtons;
    private int _target = NoTarget;
    private int _lastDrawn;
    private int _lastGun;
    private bool _triggerRemembered;
    private bool _clicked;
    private bool _struck;
    private float _sinceShot = float.MaxValue;
    private float _bloomAtShot;

    /// <summary>Starts with these guns, the first in hand and coming up.</summary>
    public PlayerWeapons(IReadOnlyList<WeaponDefinition> loadout)
    {
        foreach (WeaponDefinition definition in loadout)
        {
            _slots.Add(new WeaponSlot(definition, _store));
        }

        Phase = _slots.Count > 0 ? WeaponPhase.Raising : WeaponPhase.Holstered;
    }

    /// <summary>Rounds of a kind carried besides what is in the guns: every gun of that kind loads from it.</summary>
    public int Rounds(AmmoKind kind) => _store[(int)kind];

    /// <summary>Adds rounds of a kind, whether or not a gun that takes them is carried yet.</summary>
    public void AddRounds(AmmoKind kind, int rounds)
    {
        if (kind != AmmoKind.None)
        {
            _store[(int)kind] += Math.Max(0, rounds);
        }
    }

    /// <summary>True if a gun that takes a kind of ammunition is carried.</summary>
    public bool Takes(AmmoKind kind)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Definition.Ammo == kind && kind != AmmoKind.None)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Puts the first weapon away before the first step: for a mission that starts among people.</summary>
    public void StartHolstered()
    {
        Phase = WeaponPhase.Holstered;
        PhaseSeconds = 0f;
    }

    /// <summary>The guns carried, in number-key order.</summary>
    public IReadOnlyList<WeaponSlot> Slots => _slots;

    /// <summary>Index of the gun in hand (or last in hand, while holstered).</summary>
    public int CurrentIndex { get; private set; }

    /// <summary>The gun in hand, or null if none is carried.</summary>
    public WeaponSlot? Current => _slots.Count > 0 ? _slots[CurrentIndex] : null;

    /// <summary>What the gun is doing.</summary>
    public WeaponPhase Phase { get; private set; }

    /// <summary>Seconds spent in <see cref="Phase"/>.</summary>
    public float PhaseSeconds { get; private set; }

    /// <summary>Spread built up by recent shots, in degrees. Settles when the trigger rests.</summary>
    public float Bloom { get; private set; }

    /// <summary>Shots in the present burst, which makes sustained fire louder.</summary>
    public int BurstCount { get; private set; }

    /// <summary>How far the shot just fired is heard, in metres.</summary>
    public float LastShotNoiseMetres { get; private set; }

    /// <summary>How far through the present phase the gun is, 0 to 1, for the view.</summary>
    public float PhaseProgress
    {
        get
        {
            float length = PhaseLength;
            return length <= 0f ? 1f : Math.Clamp(PhaseSeconds / length, 0f, 1f);
        }
    }

    /// <summary>
    /// The spread of a shot fired now, as the half-angle of a cone in degrees: the gun's own, plus what
    /// recent shots and movement add, narrowed by precision aim.
    /// </summary>
    public float SpreadDegrees(bool moving, bool aiming)
    {
        if (Current is not WeaponSlot slot)
        {
            return 0f;
        }

        WeaponDefinition gun = slot.Definition;
        float spread = gun.BaseSpreadDegrees + Bloom + (moving ? gun.MoveSpreadDegrees : 0f);
        return aiming ? spread * gun.AimSpreadScale : spread;
    }

    /// <summary>
    /// The spread the shot just fired flew with: as <see cref="SpreadDegrees"/>, but with the bloom there was
    /// before it, not after. (Taking the shot's own bloom back off afterwards is wrong at the cap, where
    /// less than a whole shot's worth was added.)
    /// </summary>
    public float ShotSpreadDegrees(bool moving, bool aiming)
    {
        if (Current is not WeaponSlot slot)
        {
            return 0f;
        }

        WeaponDefinition gun = slot.Definition;
        float spread = gun.BaseSpreadDegrees + _bloomAtShot + (moving ? gun.MoveSpreadDegrees : 0f);
        return aiming ? spread * gun.AimSpreadScale : spread;
    }

    /// <summary>How far the next shot will be heard, in metres: louder as a burst goes on, up to the gun's limit.</summary>
    public float NoiseMetres()
    {
        if (Current is not WeaponSlot slot)
        {
            return 0f;
        }

        WeaponDefinition gun = slot.Definition;
        float loudest = MathF.Max(gun.MaxNoiseMetres, gun.NoiseMetres);
        return MathF.Min(loudest, gun.NoiseMetres * (1f + gun.NoiseGrowthPerShot * BurstCount));
    }

    /// <summary>
    /// Adds rounds to a carried gun's reserve; a second copy of a gun gives ammo this way (BRIEF §6). Knives
    /// and grenades have no reserve: they go straight to hand, up to what can be carried.
    /// </summary>
    public void AddAmmo(int slot, int rounds)
    {
        if (slot < 0 || slot >= _slots.Count)
        {
            return;
        }

        WeaponSlot carried = _slots[slot];
        if (carried.Definition.Kind == WeaponKind.Gun)
        {
            carried.Reserve += Math.Max(0, rounds);
        }
        else
        {
            carried.Magazine = Math.Min(carried.Definition.MagazineSize, carried.Magazine + Math.Max(0, rounds));
        }
    }

    /// <summary>The slot holding a weapon, or −1 if it isn't carried.</summary>
    public int SlotOf(string id)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Definition.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Takes up a weapon found in the world. One already carried gives its magazine as ammunition; a new one
    /// goes on the end of the number keys. Returns its slot, and whether it was new.
    /// </summary>
    public int Give(WeaponDefinition weapon, out bool isNew)
    {
        int slot = SlotOf(weapon.Id);
        isNew = slot < 0;
        if (isNew)
        {
            _slots.Add(new WeaponSlot(weapon, _store));
            if (_slots.Count == 1)
            {
                // The first thing ever taken up, by someone who had nothing: it comes straight to hand.
                CurrentIndex = 0;
                BareHanded = false;
                Enter(WeaponPhase.Raising);
            }

            return _slots.Count - 1;
        }

        AddAmmo(slot, weapon.Kind == WeaponKind.Gun ? weapon.MagazineSize : 1);
        return slot;
    }

    /// <summary>For a grenade just thrown: how long it was held with the pin out, in seconds.</summary>
    public float Cooked { get; private set; }

    /// <summary>True when the strike under way is a slash with the knife: it cuts, where a gun only clubs.</summary>
    public bool StrikeIsSlash => Phase == WeaponPhase.Striking && !BareHanded && Current?.Definition.Kind == WeaponKind.Knife;

    /// <summary>True while a blow is being struck with the weapons put away: with the hand, and nothing drawn.</summary>
    public bool BareHanded { get; private set; }

    /// <summary>Advances one fixed step and says what happened.</summary>
    /// <param name="command">What the player asks for.</param>
    /// <param name="stepSeconds">Length of the step.</param>
    public WeaponSignal Step(in PlayerCommand command, float stepSeconds)
    {
        CommandButtons pressed = command.Buttons & ~_previousButtons;
        _previousButtons = command.Buttons;
        bool firePressed = (pressed & CommandButtons.Fire) != 0;
        bool fireHeld = command.IsHeld(CommandButtons.Fire);

        PhaseSeconds += stepSeconds;
        _sinceShot += stepSeconds;
        if (_sinceShot > BurstGapSeconds)
        {
            BurstCount = 0;
        }

        // Tools that wind themselves up do so whether or not they are in the hand.
        for (int i = 0; i < _slots.Count; i++)
        {
            WeaponSlot winding = _slots[i];
            if (winding.RechargeLeft > 0f)
            {
                winding.RechargeLeft -= stepSeconds;
                if (winding.RechargeLeft <= 0f)
                {
                    winding.RechargeLeft = 0f;
                    winding.Magazine = winding.Definition.MagazineSize;
                }
            }
        }

        if (Current is not WeaponSlot slot)
        {
            // Nothing carried at all (PRISON's cell): the hands still strike.
            if (Phase == WeaponPhase.Striking)
            {
                if (!_struck && PhaseSeconds >= StrikeLandsSeconds)
                {
                    _struck = true;
                    return WeaponSignal.StrikeLanded;
                }

                if (PhaseSeconds >= StrikeSeconds)
                {
                    BareHanded = false;
                    Enter(WeaponPhase.Holstered);
                }
            }
            else if ((pressed & (CommandButtons.Melee | CommandButtons.Fire)) != 0)
            {
                _struck = false;
                BareHanded = true;
                Enter(WeaponPhase.Striking);
                return WeaponSignal.StrikeStarted;
            }

            return WeaponSignal.None;
        }

        WeaponDefinition gun = slot.Definition;
        Bloom = MathF.Max(0f, Bloom - gun.SpreadRecoveryPerSecond * stepSeconds);
        NoteSwitchRequests(command, pressed);

        switch (Phase)
        {
            case WeaponPhase.Holstered:
                if (_target >= 0)
                {
                    CurrentIndex = _target;
                    _target = NoTarget;
                    Enter(WeaponPhase.Raising);
                    return WeaponSignal.Switched;
                }

                if ((pressed & CommandButtons.Melee) != 0)
                {
                    // Nothing in the hand: a blow with the hand itself. It is what a man in a borrowed
                    // uniform has, since a gun out is what gives him away (BARRACKS, Gavin, 23 Dec 2026).
                    _struck = false;
                    BareHanded = true;
                    Enter(WeaponPhase.Striking);
                    return WeaponSignal.StrikeStarted;
                }

                return WeaponSignal.None;

            case WeaponPhase.Raising:
                if (PhaseSeconds >= gun.RaiseSeconds)
                {
                    Enter(WeaponPhase.Ready);
                }

                return WeaponSignal.None;

            case WeaponPhase.Lowering:
                if (PhaseSeconds < gun.LowerSeconds)
                {
                    return WeaponSignal.None;
                }

                if (_target >= 0)
                {
                    CurrentIndex = _target;
                    Enter(WeaponPhase.Raising);
                }
                else
                {
                    Enter(WeaponPhase.Holstered);
                }

                _target = NoTarget;
                return WeaponSignal.Switched;

            case WeaponPhase.Reloading:
                if (_target != NoTarget)
                {
                    // Switching away: before the click nothing has moved, after it everything has.
                    Enter(WeaponPhase.Lowering);
                    return WeaponSignal.None;
                }

                if (!_clicked && PhaseSeconds >= gun.ReloadClickSeconds)
                {
                    _clicked = true;
                    int moved = Math.Min(gun.MagazineSize - slot.Magazine, slot.Reserve);
                    slot.Magazine += moved;
                    slot.Reserve -= moved;
                    return WeaponSignal.ReloadClicked;
                }

                if (PhaseSeconds >= gun.ReloadSeconds)
                {
                    Enter(WeaponPhase.Ready);
                }

                return WeaponSignal.None;

            case WeaponPhase.Striking:
                if (!_struck && PhaseSeconds >= StrikeLandsSeconds)
                {
                    _struck = true;
                    return WeaponSignal.StrikeLanded;
                }

                if (PhaseSeconds >= StrikeSeconds)
                {
                    Enter(BareHanded ? WeaponPhase.Holstered : WeaponPhase.Ready);
                    BareHanded = false;
                }

                return WeaponSignal.None;

            case WeaponPhase.Cooking:
                // The pin is out. Let go and it is thrown; hold on too long and it goes off in the hand.
                if (fireHeld && PhaseSeconds < gun.FuseSeconds)
                {
                    return WeaponSignal.None;
                }

                Cooked = MathF.Min(PhaseSeconds, gun.FuseSeconds);
                slot.Magazine--;
                _sinceShot = 0f;
                Enter(WeaponPhase.Firing);
                return WeaponSignal.GrenadeThrown;

            case WeaponPhase.Firing:
                // A press in the last moment before the gun is ready again is remembered.
                if (firePressed && gun.ShotInterval - PhaseSeconds <= TriggerMemorySeconds)
                {
                    _triggerRemembered = true;
                }

                if (PhaseSeconds < gun.ShotInterval)
                {
                    return WeaponSignal.None;
                }

                Enter(WeaponPhase.Ready);
                return ReadyStep(slot, command, firePressed: _triggerRemembered, fireHeld, pressed);

            default:
                return ReadyStep(slot, command, firePressed, fireHeld, pressed);
        }
    }

    private WeaponSignal ReadyStep(WeaponSlot slot, in PlayerCommand command, bool firePressed, bool fireHeld, CommandButtons pressed)
    {
        WeaponDefinition gun = slot.Definition;
        _triggerRemembered = false;

        if (_target != NoTarget)
        {
            Enter(WeaponPhase.Lowering);
            return WeaponSignal.None;
        }

        // The last knife thrown, the last grenade gone: back to the gun that was out before.
        if (!slot.Usable)
        {
            _target = _lastGun != CurrentIndex && _slots[_lastGun].Usable ? _lastGun : HolsterTarget;
            Enter(WeaponPhase.Lowering);
            return WeaponSignal.None;
        }

        if ((pressed & CommandButtons.Melee) != 0)
        {
            // Any gun can be swung as a club. It costs no ammunition and makes almost no noise.
            _struck = false;
            Enter(WeaponPhase.Striking);
            return WeaponSignal.StrikeStarted;
        }

        if (gun.Kind == WeaponKind.Knife)
        {
            if (!firePressed)
            {
                return WeaponSignal.None;
            }

            // Aiming, the trigger throws it; from the hip it slashes.
            if (command.IsHeld(CommandButtons.Aim))
            {
                slot.Magazine--;
                Enter(WeaponPhase.Firing);
                return WeaponSignal.KnifeThrown;
            }

            _struck = false;
            Enter(WeaponPhase.Striking);
            return WeaponSignal.StrikeStarted;
        }

        if (gun.Kind == WeaponKind.Grenade)
        {
            if (!firePressed)
            {
                return WeaponSignal.None;
            }

            Enter(WeaponPhase.Cooking);
            return WeaponSignal.GrenadePinPulled;
        }

        if (gun.Kind == WeaponKind.Tool)
        {
            if (!firePressed)
            {
                return WeaponSignal.None;
            }

            if (slot.Magazine == 0)
            {
                return WeaponSignal.DryFire;
            }

            slot.Magazine--;
            slot.RechargeLeft = gun.RechargeSeconds;
            _sinceShot = 0f;
            Enter(WeaponPhase.Firing);
            return WeaponSignal.ToolUsed;
        }

        bool wantsFire = gun.Mode == FireMode.Automatic ? fireHeld : firePressed;
        if (wantsFire && slot.Magazine > 0)
        {
            // Loudness is taken before this shot is counted: the first of a burst is the gun's plain noise.
            LastShotNoiseMetres = NoiseMetres();
            slot.Magazine--;

            // This shot flies with the bloom built up before it; what it adds belongs to the next one.
            _bloomAtShot = Bloom;
            Bloom = MathF.Min(gun.MaxBloomDegrees, Bloom + gun.SpreadPerShotDegrees);
            BurstCount++;
            _sinceShot = 0f;
            Enter(WeaponPhase.Firing);
            return WeaponSignal.Fired;
        }

        bool empty = slot.Magazine == 0;
        bool reloadAsked = (pressed & CommandButtons.Reload) != 0 && slot.Magazine < gun.MagazineSize;
        if ((reloadAsked || empty) && slot.Reserve > 0)
        {
            // Runs by itself when the magazine is empty and there is ammo to load.
            _clicked = false;
            Enter(WeaponPhase.Reloading);
            return WeaponSignal.ReloadStarted;
        }

        return empty && firePressed ? WeaponSignal.DryFire : WeaponSignal.None;
    }

    /// <summary>
    /// Sets how many uses a carried tool has in it: the kettle, filled at a tap or emptied; a use that
    /// found nothing to work on, given back. Does nothing if it isn't carried.
    /// </summary>
    public void SetUses(string toolId, int uses)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Definition.Id == toolId)
            {
                _slots[i].Magazine = Math.Clamp(uses, 0, _slots[i].Definition.MagazineSize);
                _slots[i].RechargeLeft = _slots[i].Magazine > 0 ? 0f : _slots[i].RechargeLeft;
            }
        }
    }

    /// <summary>Remembers a request to change gun or holster; it is acted on when the gun can be lowered.</summary>
    private void NoteSwitchRequests(in PlayerCommand command, CommandButtons pressed)
    {
        if ((pressed & CommandButtons.Holster) != 0)
        {
            // Holster puts the gun away, or brings the last one back out.
            _target = Phase == WeaponPhase.Holstered ? _lastDrawn : HolsterTarget;
            return;
        }

        // A grenade with its pin out stays in the hand until it is thrown.
        if (Phase == WeaponPhase.Cooking)
        {
            return;
        }

        int wanted = NoTarget;
        int from = _target >= 0 ? _target : CurrentIndex;
        if (command.SelectWeapon >= 1 && command.SelectWeapon <= _slots.Count)
        {
            wanted = command.SelectWeapon - 1;
        }
        else if ((pressed & (CommandButtons.NextWeapon | CommandButtons.PreviousWeapon)) != 0)
        {
            // Round the slots, passing over a knife that has been thrown and grenades that have run out.
            int step = (pressed & CommandButtons.NextWeapon) != 0 ? 1 : _slots.Count - 1;
            wanted = (from + step) % _slots.Count;
            for (int tries = 0; tries < _slots.Count && !_slots[wanted].Usable; tries++)
            {
                wanted = (wanted + step) % _slots.Count;
            }
        }

        if (wanted == NoTarget || !_slots[wanted].Usable)
        {
            return;
        }

        if (wanted == CurrentIndex && Phase != WeaponPhase.Holstered && Phase != WeaponPhase.Lowering)
        {
            // Already in hand: forget any pending switch.
            _target = NoTarget;
            return;
        }

        _target = wanted;
    }

    private void Enter(WeaponPhase phase)
    {
        Phase = phase;
        PhaseSeconds = 0f;
        if (phase == WeaponPhase.Raising)
        {
            _lastDrawn = CurrentIndex;
            Bloom = 0f;
            if (_slots[CurrentIndex].Definition.Kind == WeaponKind.Gun)
            {
                _lastGun = CurrentIndex;
            }
        }
    }

    private float PhaseLength => Current is not WeaponSlot slot ? 0f : Phase switch
    {
        WeaponPhase.Raising => slot.Definition.RaiseSeconds,
        WeaponPhase.Lowering => slot.Definition.LowerSeconds,
        WeaponPhase.Reloading => slot.Definition.ReloadSeconds,
        WeaponPhase.Firing => slot.Definition.ShotInterval,
        WeaponPhase.Striking => StrikeSeconds,
        WeaponPhase.Cooking => slot.Definition.FuseSeconds,
        _ => 0f,
    };
}
