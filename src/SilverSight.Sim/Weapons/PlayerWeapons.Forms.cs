using SilverSight.Sim.Input;

namespace SilverSight.Sim.Weapons;

// Two forms in one slot (R40): a silencer on or off, a suitcase shut or open. The Special button changes
// one into the other. The slot stays the same slot, with the same rounds in it.
public sealed partial class PlayerWeapons
{
    /// <summary>
    /// Seconds a change of form takes, start to ready. Nothing can be done with it meanwhile, and swapping
    /// weapons doesn't cut it short: the swap waits. A first guess.
    /// </summary>
    public const float ChangeSeconds = 0.9f;

    /// <summary>Seconds into a change at which the thing in hand becomes its other form. A first guess.</summary>
    public const float ChangeTurnsSeconds = 0.55f;

    private bool _changeAsked;
    private bool _changed;

    /// <summary>The form being changed to, while a change is under way and has not yet turned; else null.</summary>
    public WeaponDefinition? ChangingTo { get; private set; }

    /// <summary>
    /// True while a gun is being got out of something that hid it: from the moment the catches go until it
    /// is ready. Anyone watching sees it happen.
    /// </summary>
    public bool OpeningAGun { get; private set; }

    /// <summary>
    /// Remembers a press of Special until the hand is free: after the shot, the blow or the reload it came
    /// during. Bringing something else up forgets it.
    /// </summary>
    private void NoteChangeRequest(CommandButtons pressed)
    {
        if ((pressed & CommandButtons.Special) != 0 && Phase is not (WeaponPhase.Holstered or WeaponPhase.Lowering or WeaponPhase.Changing) && !BareHanded)
        {
            _changeAsked = true;
        }
    }

    private WeaponSignal BeginChange(WeaponSlot slot)
    {
        WeaponDefinition from = slot.Definition;
        if (from.OtherForm is null)
        {
            return WeaponSignal.None;
        }

        if (from.FormLocked || Arsenal.Find(from.OtherForm) is not WeaponDefinition to)
        {
            return WeaponSignal.ChangeRefused;
        }

        ChangingTo = to;
        OpeningAGun = from.Kind != WeaponKind.Gun && to.Kind == WeaponKind.Gun;
        _changed = false;
        Enter(WeaponPhase.Changing);
        return WeaponSignal.ChangeStarted;
    }

    private WeaponSignal ChangingStep(WeaponSlot slot)
    {
        if (!_changed && PhaseSeconds >= ChangeTurnsSeconds && ChangingTo is WeaponDefinition to)
        {
            // The same rounds in the same slot: only what it is has changed.
            _changed = true;
            slot.Definition = to;
            slot.Magazine = Math.Min(slot.Magazine, to.MagazineSize);
            ChangingTo = null;
            if (to.Kind == WeaponKind.Gun)
            {
                _lastGun = CurrentIndex;
            }

            return WeaponSignal.FormChanged;
        }

        if (PhaseSeconds >= ChangeSeconds)
        {
            OpeningAGun = false;
            Enter(WeaponPhase.Ready);
        }

        return WeaponSignal.None;
    }
}
