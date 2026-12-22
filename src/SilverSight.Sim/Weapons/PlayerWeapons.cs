using SilverSight.Sim.Input;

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
    /// <summary>Swinging the gun as a club.</summary>
    Striking,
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
}

/// <summary>One gun being carried.</summary>
public sealed class WeaponSlot
{
    internal WeaponSlot(WeaponDefinition definition)
    {
        Definition = definition;
        Magazine = definition.MagazineSize;
        Reserve = definition.StartingReserve;
    }

    /// <summary>The gun.</summary>
    public WeaponDefinition Definition { get; }

    /// <summary>Rounds in the magazine.</summary>
    public int Magazine { get; internal set; }

    /// <summary>Rounds carried besides.</summary>
    public int Reserve { get; internal set; }
}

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
    private CommandButtons _previousButtons;
    private int _target = NoTarget;
    private int _lastDrawn;
    private bool _triggerRemembered;
    private bool _clicked;
    private bool _struck;
    private float _sinceShot = float.MaxValue;

    /// <summary>Starts with these guns, the first in hand and coming up.</summary>
    public PlayerWeapons(IReadOnlyList<WeaponDefinition> loadout)
    {
        foreach (WeaponDefinition definition in loadout)
        {
            _slots.Add(new WeaponSlot(definition));
        }

        Phase = _slots.Count > 0 ? WeaponPhase.Raising : WeaponPhase.Holstered;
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

    /// <summary>Adds rounds to a carried gun's reserve; a second copy of a gun gives ammo this way (BRIEF §6).</summary>
    public void AddAmmo(int slot, int rounds)
    {
        if (slot >= 0 && slot < _slots.Count)
        {
            _slots[slot].Reserve += Math.Max(0, rounds);
        }
    }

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

        if (Current is not WeaponSlot slot)
        {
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
                    Enter(WeaponPhase.Ready);
                }

                return WeaponSignal.None;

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

        if ((pressed & CommandButtons.Melee) != 0)
        {
            // Any gun can be swung as a club. It costs no ammunition and makes almost no noise.
            _struck = false;
            Enter(WeaponPhase.Striking);
            return WeaponSignal.StrikeStarted;
        }

        bool wantsFire = gun.Mode == FireMode.Automatic ? fireHeld : firePressed;
        if (wantsFire && slot.Magazine > 0)
        {
            // Loudness is taken before this shot is counted: the first of a burst is the gun's plain noise.
            LastShotNoiseMetres = NoiseMetres();
            slot.Magazine--;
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

    /// <summary>Remembers a request to change gun or holster; it is acted on when the gun can be lowered.</summary>
    private void NoteSwitchRequests(in PlayerCommand command, CommandButtons pressed)
    {
        if ((pressed & CommandButtons.Holster) != 0)
        {
            // Holster puts the gun away, or brings the last one back out.
            _target = Phase == WeaponPhase.Holstered ? _lastDrawn : HolsterTarget;
            return;
        }

        int wanted = NoTarget;
        int from = _target >= 0 ? _target : CurrentIndex;
        if (command.SelectWeapon >= 1 && command.SelectWeapon <= _slots.Count)
        {
            wanted = command.SelectWeapon - 1;
        }
        else if ((pressed & CommandButtons.NextWeapon) != 0)
        {
            wanted = (from + 1) % _slots.Count;
        }
        else if ((pressed & CommandButtons.PreviousWeapon) != 0)
        {
            wanted = (from + _slots.Count - 1) % _slots.Count;
        }

        if (wanted == NoTarget)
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
        }
    }

    private float PhaseLength => Current is not WeaponSlot slot ? 0f : Phase switch
    {
        WeaponPhase.Raising => slot.Definition.RaiseSeconds,
        WeaponPhase.Lowering => slot.Definition.LowerSeconds,
        WeaponPhase.Reloading => slot.Definition.ReloadSeconds,
        WeaponPhase.Firing => slot.Definition.ShotInterval,
        WeaponPhase.Striking => StrikeSeconds,
        _ => 0f,
    };
}
