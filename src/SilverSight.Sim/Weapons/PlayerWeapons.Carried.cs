namespace SilverSight.Sim.Weapons;

// What is carried and what it is loaded with: slots, the shared stores of rounds, taking things up.
public sealed partial class PlayerWeapons
{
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

        // By its ammunition, not its kind: a gun shut up in a suitcase still takes rounds.
        WeaponSlot carried = _slots[slot];
        if (carried.Definition.Kind == WeaponKind.Gun || carried.Definition.Ammo != AmmoKind.None)
        {
            carried.Reserve += Math.Max(0, rounds);
        }
        else
        {
            carried.Magazine = Math.Min(carried.Definition.MagazineSize, carried.Magazine + Math.Max(0, rounds));
        }
    }

    /// <summary>The slot holding a weapon, in either of its forms, or −1 if it isn't carried.</summary>
    public int SlotOf(string id)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Definition.Id == id || _slots[i].Definition.OtherForm == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Takes up a weapon found in the world. One already carried, in either form, gives its magazine as
    /// ammunition; a new one goes on the end of the number keys. Returns its slot, and whether it was new.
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

        AddAmmo(slot, weapon.Kind == WeaponKind.Gun || weapon.Ammo != AmmoKind.None ? weapon.MagazineSize : 1);
        return slot;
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
}
