using System.Numerics;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;

namespace SilverSight.Tests.Weapons;

/// <summary>The weapon state machine: every arrow in ENGINE §5.</summary>
public sealed class PlayerWeaponsTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Idle = PlayerCommand.Idle;
    private static readonly PlayerCommand Fire = new(Vector2.Zero, 0f, 0f, CommandButtons.Fire);
    private static readonly PlayerCommand Reload = new(Vector2.Zero, 0f, 0f, CommandButtons.Reload);

    private static PlayerWeapons Ready(params WeaponDefinition[] loadout)
    {
        PlayerWeapons weapons = new(loadout.Length > 0 ? loadout : [.. Arsenal.CoreFour]);
        Run(weapons, Idle, 1f);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        return weapons;
    }

    /// <summary>Steps for a time and returns every signal raised, in order.</summary>
    private static List<WeaponSignal> Run(PlayerWeapons weapons, PlayerCommand command, float seconds)
    {
        List<WeaponSignal> signals = [];
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            WeaponSignal signal = weapons.Step(command, Step);
            if (signal != WeaponSignal.None)
            {
                signals.Add(signal);
            }
        }

        return signals;
    }

    private static WeaponSignal Tap(PlayerWeapons weapons, PlayerCommand command)
    {
        WeaponSignal signal = weapons.Step(command, Step);
        weapons.Step(Idle, Step);
        return signal;
    }

    [Fact]
    public void CoreFour_MatchTheDesignTable()
    {
        Assert.Equal([7, 16, 30, 5], Arsenal.CoreFour.Select(g => g.MagazineSize));
        Assert.Equal([5f, 5f, 10f, 0.8f], Arsenal.CoreFour.Select(g => g.ShotsPerSecond));
        Assert.Equal([25f, 22f, 20f, 100f], Arsenal.CoreFour.Select(g => g.Damage));
        Assert.Equal([1.4f, 1.6f, 2f, 2.6f], Arsenal.CoreFour.Select(g => g.ReloadSeconds));
        Assert.All(Arsenal.CoreFour, g => Assert.InRange(g.ReloadClickSeconds, 0.1f, g.ReloadSeconds - 0.1f));
    }

    [Fact]
    public void Starts_Raising_ThenReady_AndCannotFireUntilUp()
    {
        PlayerWeapons weapons = new([Arsenal.Wren9]);

        Assert.Equal(WeaponPhase.Raising, weapons.Phase);
        Assert.Equal(WeaponSignal.None, weapons.Step(Fire, Step));
        Run(weapons, Idle, Arsenal.Wren9.RaiseSeconds + 0.05f);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        Assert.Equal(7, weapons.Current!.Magazine);
    }

    [Fact]
    public void SingleShot_FiresOncePerPress_HoweverLongItIsHeld()
    {
        PlayerWeapons weapons = Ready(Arsenal.Wren9);

        List<WeaponSignal> signals = Run(weapons, Fire, 1f);

        Assert.Equal([WeaponSignal.Fired], signals);
        Assert.Equal(6, weapons.Current!.Magazine);
    }

    [Fact]
    public void Automatic_FiresAtItsRate_WhileHeld()
    {
        PlayerWeapons weapons = Ready(Arsenal.KoltVarga74);

        List<WeaponSignal> signals = Run(weapons, Fire, 1f);

        Assert.InRange(signals.Count(s => s == WeaponSignal.Fired), 9, 11);
    }

    [Fact]
    public void Press_JustBeforeTheGunIsReady_IsRemembered_ButAnEarlyOneIsNot()
    {
        // The Wren takes 0.2 s between shots.
        PlayerWeapons late = Ready(Arsenal.Wren9);
        Tap(late, Fire);
        Run(late, Idle, 0.1f);
        Tap(late, Fire);
        Assert.Contains(WeaponSignal.Fired, Run(late, Idle, 0.2f));

        PlayerWeapons early = Ready(Arsenal.Longacre);
        Tap(early, Fire);
        Run(early, Idle, 0.2f);
        Tap(early, Fire);
        Assert.DoesNotContain(WeaponSignal.Fired, Run(early, Idle, 2f));
        Assert.Equal(5, late.Current!.Magazine);
        Assert.Equal(4, early.Current!.Magazine);
    }

    [Fact]
    public void Reload_MovesAmmoAtTheClick_NotBefore_AndIsReadyAtTheEnd()
    {
        PlayerWeapons weapons = Ready(Arsenal.Wren9);
        for (int i = 0; i < 3; i++)
        {
            Tap(weapons, Fire);
            Run(weapons, Idle, 0.3f);
        }

        Assert.Equal(WeaponSignal.ReloadStarted, Tap(weapons, Reload));
        Run(weapons, Idle, Arsenal.Wren9.ReloadClickSeconds - 0.1f);
        Assert.Equal((4, 42), (weapons.Current!.Magazine, weapons.Current.Reserve));

        Assert.Contains(WeaponSignal.ReloadClicked, Run(weapons, Idle, 0.15f));
        Assert.Equal((7, 39), (weapons.Current.Magazine, weapons.Current.Reserve));
        Assert.Equal(WeaponPhase.Reloading, weapons.Phase);

        Run(weapons, Idle, Arsenal.Wren9.ReloadSeconds);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
    }

    [Fact]
    public void Reload_DoesNothing_WithAFullMagazine_OrNoSpareRounds()
    {
        PlayerWeapons full = Ready(Arsenal.Wren9);
        Assert.Equal(WeaponSignal.None, Tap(full, Reload));

        PlayerWeapons none = Ready(Arsenal.Wren9 with { StartingReserve = 0 });
        Tap(none, Fire);
        Run(none, Idle, 0.3f);
        Assert.Equal(WeaponSignal.None, Tap(none, Reload));
        Assert.Equal(WeaponPhase.Ready, none.Phase);
    }

    [Fact]
    public void EmptyMagazine_ReloadsByItself_IfThereIsAmmo_AndClicksDryIfNot()
    {
        PlayerWeapons weapons = Ready(Arsenal.Wren9 with { MagazineSize = 2, StartingReserve = 2 });

        Tap(weapons, Fire);
        Run(weapons, Idle, 0.3f);
        Tap(weapons, Fire);
        List<WeaponSignal> afterEmpty = Run(weapons, Idle, 3f);
        Assert.Equal([WeaponSignal.ReloadStarted, WeaponSignal.ReloadClicked], afterEmpty);
        Assert.Equal((2, 0), (weapons.Current!.Magazine, weapons.Current.Reserve));

        Tap(weapons, Fire);
        Run(weapons, Idle, 0.3f);
        Tap(weapons, Fire);
        Run(weapons, Idle, 0.3f);
        Assert.Equal(WeaponSignal.DryFire, Tap(weapons, Fire));
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
    }

    [Fact]
    public void SwitchingAway_BeforeTheClick_LosesAndGainsNothing_AndAfterItKeepsTheRounds()
    {
        PlayerWeapons before = Ready(Arsenal.Wren9, Arsenal.HaldenS);
        Tap(before, Fire);
        Run(before, Idle, 0.3f);
        Tap(before, Reload);
        Run(before, Idle, 0.2f);
        Tap(before, new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.None, SelectWeapon: 2));
        Run(before, Idle, 1f);
        Assert.Equal(1, before.CurrentIndex);
        // Both pistols load from one store of pistol rounds (R35): what came with each is in it.
        int pistolRounds = Arsenal.Wren9.StartingReserve + Arsenal.HaldenS.StartingReserve;
        Assert.Equal((6, pistolRounds), (before.Slots[0].Magazine, before.Slots[0].Reserve));

        PlayerWeapons after = Ready(Arsenal.Wren9, Arsenal.HaldenS);
        Tap(after, Fire);
        Run(after, Idle, 0.3f);
        Tap(after, Reload);
        Run(after, Idle, Arsenal.Wren9.ReloadClickSeconds + 0.1f);
        Tap(after, new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.None, SelectWeapon: 2));
        Run(after, Idle, 1f);
        Assert.Equal((7, pistolRounds - 1), (after.Slots[0].Magazine, after.Slots[0].Reserve));
    }

    [Fact]
    public void GunsOfOneKind_ShareOneStoreOfRounds_AndOtherKindsKeepTheirOwn()
    {
        // Gavin, 25 Dec 2026: "pistols and machine guns used two distinct ammo types between all types
        // of them, magnums their own and rifles their own".
        Assert.Equal(AmmoKind.Pistol, Arsenal.Wren9.Ammo);
        Assert.Equal(AmmoKind.Pistol, Arsenal.HaldenS.Ammo);
        Assert.Equal(AmmoKind.Machine, Arsenal.KoltVarga74.Ammo);
        Assert.Equal(AmmoKind.Machine, Arsenal.Krieg.Ammo);
        Assert.Equal(AmmoKind.Machine, Arsenal.KriegQuiet.Ammo);
        Assert.Equal(AmmoKind.Magnum, Arsenal.OpusMagnum.Ammo);
        Assert.Equal(AmmoKind.Rifle, Arsenal.Longacre.Ammo);
        Assert.Equal(AmmoKind.Rifle, Arsenal.LongacreQuiet.Ammo);
        Assert.Equal(AmmoKind.Shell, Arsenal.Harrow12.Ammo);
        Assert.Equal(AmmoKind.None, Arsenal.Knife.Ammo);

        PlayerWeapons weapons = Ready(Arsenal.Krieg, Arsenal.OpusMagnum);
        Assert.Equal(Arsenal.Krieg.StartingReserve, weapons.Rounds(AmmoKind.Machine));
        Assert.Equal(Arsenal.OpusMagnum.StartingReserve, weapons.Rounds(AmmoKind.Magnum));

        // A guard's rifle, taken up: a new gun on the keys, and its rounds are the Krieg's too.
        int rifle = weapons.Give(Arsenal.KoltVarga74, out bool isNew);
        Assert.True(isNew);
        Assert.Equal(weapons.Slots[0].Reserve, weapons.Slots[rifle].Reserve);
        Assert.Equal(Arsenal.Krieg.StartingReserve + Arsenal.KoltVarga74.StartingReserve, weapons.Slots[0].Reserve);
        Assert.Equal(Arsenal.OpusMagnum.StartingReserve, weapons.Slots[1].Reserve);

        // Rounds for a gun not carried yet are kept, and are there when the gun is.
        Assert.False(weapons.Takes(AmmoKind.Rifle));
        weapons.AddRounds(AmmoKind.Rifle, 5);
        int longacre = weapons.Give(Arsenal.Longacre, out _);
        Assert.Equal(Arsenal.Longacre.StartingReserve + 5, weapons.Slots[longacre].Reserve);
        Assert.True(weapons.Takes(AmmoKind.Rifle));
    }

    [Fact]
    public void TheNewGuns_AreWhatWasAskedFor()
    {
        // The Krieg: quicker and lighter than the rifle, with less reach. Silenced: the same gun, quiet and dark.
        Assert.Equal("KRIEG SMG", Arsenal.Krieg.Name);
        Assert.Equal(FireMode.Automatic, Arsenal.Krieg.Mode);
        Assert.True(Arsenal.Krieg.ShotsPerSecond > Arsenal.KoltVarga74.ShotsPerSecond);
        Assert.True(Arsenal.Krieg.Damage <= Arsenal.KoltVarga74.Damage);
        Assert.True(Arsenal.Krieg.LongRange < Arsenal.KoltVarga74.LongRange);
        Assert.True(Arsenal.Krieg.DamageAt(50f) < 0.7f * Arsenal.KoltVarga74.DamageAt(50f), "Down a long corridor the rifle should be much the better gun.");
        Assert.True(Arsenal.KriegQuiet.Damage < Arsenal.Krieg.Damage);
        Assert.True(Arsenal.KriegQuiet.NoiseMetres < Arsenal.Krieg.NoiseMetres / 4f);
        Assert.Equal(0f, Arsenal.KriegQuiet.FlashRadius);
        Assert.Equal(Arsenal.Krieg.MagazineSize, Arsenal.KriegQuiet.MagazineSize);

        // The Opus Magnum: "a bit more damage ... slow rate of fire with recoil".
        Assert.Equal("OPUS MAGNUM", Arsenal.OpusMagnum.Name);
        Assert.True(Arsenal.OpusMagnum.Damage > 2f * Arsenal.Wren9.Damage);
        Assert.True(Arsenal.OpusMagnum.ShotsPerSecond < Arsenal.Wren9.ShotsPerSecond / 2f);
        Assert.True(Arsenal.OpusMagnum.KickDegrees > 2f * Arsenal.Wren9.KickDegrees);
        Assert.Equal(6, Arsenal.OpusMagnum.MagazineSize);

        foreach (WeaponDefinition gun in Arsenal.Later)
        {
            Assert.Same(gun, Arsenal.Find(gun.Id));
        }
    }

    [Fact]
    public void Switch_LowersThenRaises_AndTheWheelWrapsRound()
    {
        PlayerWeapons weapons = Ready();
        PlayerCommand next = new(Vector2.Zero, 0f, 0f, CommandButtons.NextWeapon);
        PlayerCommand previous = new(Vector2.Zero, 0f, 0f, CommandButtons.PreviousWeapon);

        Tap(weapons, next);
        Assert.Equal(WeaponPhase.Lowering, weapons.Phase);
        Assert.Equal(0, weapons.CurrentIndex);
        List<WeaponSignal> signals = Run(weapons, Idle, 1f);
        Assert.Equal([WeaponSignal.Switched], signals);
        Assert.Equal((1, WeaponPhase.Ready), (weapons.CurrentIndex, weapons.Phase));

        Tap(weapons, previous);
        Run(weapons, Idle, 1f);
        Tap(weapons, previous);
        Run(weapons, Idle, 1.5f);
        Assert.Equal(3, weapons.CurrentIndex);

        // Each gun keeps its own magazine.
        Tap(weapons, Fire);
        Assert.Equal(4, weapons.Slots[3].Magazine);
        Assert.Equal(7, weapons.Slots[0].Magazine);
    }

    [Fact]
    public void Holster_PutsTheGunAway_AndBringsTheSameOneBack()
    {
        PlayerWeapons weapons = Ready();
        PlayerCommand holster = new(Vector2.Zero, 0f, 0f, CommandButtons.Holster);
        Tap(weapons, new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.None, SelectWeapon: 3));
        Run(weapons, Idle, 1.5f);

        Tap(weapons, holster);
        Run(weapons, Idle, 1f);
        Assert.Equal(WeaponPhase.Holstered, weapons.Phase);
        Assert.Equal(WeaponSignal.None, Tap(weapons, Fire));

        Tap(weapons, holster);
        Run(weapons, Idle, 1f);
        Assert.Equal((2, WeaponPhase.Ready), (weapons.CurrentIndex, weapons.Phase));
    }

    [Fact]
    public void Spread_GrowsWithShotsAndMovement_SettlesAtRest_AndNarrowsWhenAiming()
    {
        PlayerWeapons weapons = Ready(Arsenal.KoltVarga74);
        float calm = weapons.SpreadDegrees(moving: false, aiming: false);

        Assert.True(weapons.SpreadDegrees(moving: true, aiming: false) > calm);
        Assert.True(weapons.SpreadDegrees(moving: false, aiming: true) < calm);

        Run(weapons, Fire, 1f);
        float hot = weapons.SpreadDegrees(moving: false, aiming: false);
        Assert.True(hot > calm + 2f);
        Assert.True(weapons.Bloom <= Arsenal.KoltVarga74.MaxBloomDegrees);

        Run(weapons, Idle, 2f);
        Assert.Equal(calm, weapons.SpreadDegrees(moving: false, aiming: false), 3);
    }

    [Fact]
    public void Noise_GrowsThroughABurst_UpToTheGunsLimit_AndResetsAfterAPause()
    {
        PlayerWeapons weapons = Ready(Arsenal.KoltVarga74);
        float first = weapons.NoiseMetres();

        Run(weapons, Fire, 0.5f);
        float midBurst = weapons.NoiseMetres();
        Run(weapons, Fire, 2f);
        float longBurst = weapons.NoiseMetres();

        Assert.Equal(Arsenal.KoltVarga74.NoiseMetres, first);
        Assert.True(midBurst > first);
        Assert.Equal(Arsenal.KoltVarga74.MaxNoiseMetres, longBurst);

        Run(weapons, Idle, 1f);
        Assert.Equal(first, weapons.NoiseMetres());
        Assert.True(Arsenal.HaldenS.NoiseMetres < Arsenal.Wren9.NoiseMetres / 4f);
    }

    [Fact]
    public void Damage_FallsOffWithRange()
    {
        WeaponDefinition gun = Arsenal.Wren9;

        Assert.Equal(25f, gun.DamageAt(5f));
        Assert.Equal(25f, gun.DamageAt(gun.FullDamageRange));
        Assert.InRange(gun.DamageAt((gun.FullDamageRange + gun.LongRange) / 2f), 18f, 19.5f);
        Assert.Equal(12.5f, gun.DamageAt(500f));
    }

    [Fact]
    public void AddAmmo_FillsTheReserve()
    {
        PlayerWeapons weapons = Ready(Arsenal.Wren9);

        weapons.AddAmmo(0, 14);
        weapons.AddAmmo(5, 14);

        Assert.Equal(56, weapons.Current!.Reserve);
    }
}
