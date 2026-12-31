using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>Two forms in one slot (R40): the Crimson 8's silencer, and the suitcase that is a gun.</summary>
public sealed class TwoFormsTests
{
    private const float ToReady = 0.8f;
    private static readonly PlayerCommand Special = PlayerCommand.Idle with { Buttons = CommandButtons.Special };
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Reload = PlayerCommand.Idle with { Buttons = CommandButtons.Reload };

    private static PlayerWeapons Ready(params WeaponDefinition[] loadout)
    {
        PlayerWeapons weapons = new(loadout);
        Wait(weapons, ToReady);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        return weapons;
    }

    private static List<WeaponSignal> Wait(PlayerWeapons weapons, float seconds, PlayerCommand? command = null)
    {
        List<WeaponSignal> signals = [];
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            signals.Add(weapons.Step(command ?? PlayerCommand.Idle, Step));
        }

        return signals;
    }

    [Fact]
    public void ActTwosArmoury_MatchesTheDesignTable_AndIsNoneOfActOnes()
    {
        Assert.Equal((10, 28f, 4.2f, AmmoKind.Pistol), (Arsenal.Crimson8.MagazineSize, Arsenal.Crimson8.Damage, Arsenal.Crimson8.ShotsPerSecond, Arsenal.Crimson8.Ammo));
        Assert.Equal((24f, 32f), (Arsenal.Crimson8.NoiseMetres, Arsenal.Crimson8.MaxNoiseMetres));
        Assert.Equal((22f, 5f, 7f, 0f), (Arsenal.Crimson8Quiet.Damage, Arsenal.Crimson8Quiet.NoiseMetres, Arsenal.Crimson8Quiet.MaxNoiseMetres, Arsenal.Crimson8Quiet.FlashRadius));
        Assert.Equal((WeaponKind.Tool, AmmoKind.Machine), (Arsenal.Suitcase.Kind, Arsenal.Suitcase.Ammo));
        Assert.Equal((20, 18f, 8f, AmmoKind.Machine), (Arsenal.SuitcaseGun.MagazineSize, Arsenal.SuitcaseGun.Damage, Arsenal.SuitcaseGun.ShotsPerSecond, Arsenal.SuitcaseGun.Ammo));
        Assert.Equal((30f, 45f), (Arsenal.SuitcaseGun.NoiseMetres, Arsenal.SuitcaseGun.MaxNoiseMetres));
        Assert.Equal((2, 1.8f), (Arsenal.Flashbang.StartingMagazine, Arsenal.Flashbang.FuseSeconds));
        Assert.Equal((4, 2f), (Arsenal.StunGrenade.StartingMagazine, Arsenal.StunGrenade.FuseSeconds));
        Assert.Equal((1, 3), (Arsenal.SmokeBomb.StartingMagazine, Arsenal.TripBomb.StartingMagazine));

        foreach (WeaponDefinition weapon in Arsenal.ActTwo)
        {
            Assert.Same(weapon, Arsenal.Find(weapon.Id));
            Assert.DoesNotContain(Arsenal.All, w => w.Id == weapon.Id);
        }

        foreach (WeaponDefinition weapon in new[] { Arsenal.Crimson8, Arsenal.Crimson8Quiet, Arsenal.Suitcase, Arsenal.SuitcaseGun })
        {
            Assert.Equal(weapon.Id, Arsenal.Find(weapon.OtherForm!)!.OtherForm);
        }
    }

    [Fact]
    public void Special_FitsTheSilencer_AndTheRoundsStayInTheGun()
    {
        PlayerWeapons weapons = Ready(Arsenal.Crimson8);
        weapons.Step(Fire, Step);
        Wait(weapons, 0.5f);
        int reserve = weapons.Current!.Reserve;

        Assert.Equal(WeaponSignal.ChangeStarted, weapons.Step(Special, Step));
        List<WeaponSignal> signals = Wait(weapons, PlayerWeapons.ChangeSeconds + 0.1f);

        Assert.Single(signals, s => s == WeaponSignal.FormChanged);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        Assert.Equal("crimson8_s", weapons.Current.Definition.Id);
        Assert.Equal((9, reserve), (weapons.Current.Magazine, weapons.Current.Reserve));
        Assert.Single(weapons.Slots);

        // And off again.
        weapons.Step(Special, Step);
        Wait(weapons, PlayerWeapons.ChangeSeconds + 0.1f);
        Assert.Equal("crimson8", weapons.Current.Definition.Id);
        Assert.Equal(9, weapons.Current.Magazine);
    }

    [Fact]
    public void ItCannotFire_WhileItIsBeingChanged()
    {
        PlayerWeapons weapons = Ready(Arsenal.Crimson8);
        weapons.Step(Special, Step);

        List<WeaponSignal> signals = Wait(weapons, PlayerWeapons.ChangeSeconds - 0.1f, Fire);

        Assert.DoesNotContain(WeaponSignal.Fired, signals);
        Assert.Equal(10, weapons.Current!.Magazine);
    }

    [Fact]
    public void PressedMidReload_TheReloadFinishesFirst_ThenItChanges()
    {
        PlayerWeapons weapons = Ready(Arsenal.Crimson8);
        weapons.Step(Fire, Step);
        Wait(weapons, 0.4f);
        weapons.Step(Reload, Step);
        Assert.Equal(WeaponPhase.Reloading, weapons.Phase);
        Wait(weapons, 0.3f);
        weapons.Step(Special, Step);
        Assert.Equal(WeaponPhase.Reloading, weapons.Phase);

        Wait(weapons, Arsenal.Crimson8.ReloadSeconds + PlayerWeapons.ChangeSeconds + 0.2f);

        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        Assert.Equal("crimson8_s", weapons.Current!.Definition.Id);
        Assert.Equal(10, weapons.Current.Magazine);
    }

    [Fact]
    public void WithAnEmptyMagazine_ItChanges_AndIsStillEmpty()
    {
        PlayerWeapons weapons = Ready(Arsenal.Crimson8 with { StartingReserve = 0 });
        for (int i = 0; i < 10; i++)
        {
            weapons.Step(Fire, Step);
            Wait(weapons, 0.3f);
        }

        Assert.Equal(0, weapons.Current!.Magazine);
        weapons.Step(Special, Step);
        Wait(weapons, PlayerWeapons.ChangeSeconds + 0.1f);
        Assert.Equal("crimson8_s", weapons.Current.Definition.Id);
        Assert.Equal(0, weapons.Current.Magazine);
        Assert.DoesNotContain(WeaponSignal.Fired, Wait(weapons, 0.2f, Fire));
    }

    [Fact]
    public void AGunWithNoSilencer_DoesNothing_AndOneIssuedLockedSaysSo()
    {
        PlayerWeapons plain = Ready(Arsenal.Wren9);
        Assert.All(Wait(plain, 0.2f, Special), s => Assert.Equal(WeaponSignal.None, s));
        Assert.Equal(WeaponPhase.Ready, plain.Phase);

        PlayerWeapons locked = Ready(Arsenal.Crimson8 with { FormLocked = true });
        Assert.Equal(WeaponSignal.ChangeRefused, locked.Step(Special, Step));
        Wait(locked, 1f);
        Assert.Equal("crimson8", locked.Current!.Definition.Id);
    }

    [Fact]
    public void TheShutSuitcase_DoesNotShootOrReload_AndOpenItIsAnAutomatic()
    {
        PlayerWeapons weapons = Ready(Arsenal.Suitcase);
        Assert.All(Wait(weapons, 0.5f, Fire), s => Assert.Equal(WeaponSignal.None, s));
        Wait(weapons, 0.1f);
        weapons.Step(Reload, Step);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        Assert.Equal(20, weapons.Current!.Magazine);

        weapons.Step(Special, Step);
        Assert.True(weapons.OpeningAGun);
        Wait(weapons, PlayerWeapons.ChangeSeconds + 0.05f);
        Assert.False(weapons.OpeningAGun);
        Assert.Equal("suitcase_gun", weapons.Current.Definition.Id);
        Assert.InRange(Wait(weapons, 1f, Fire).Count(s => s == WeaponSignal.Fired), 7, 9);

        // Shutting it is no secret given away.
        weapons.Step(PlayerCommand.Idle, Step);
        Wait(weapons, 0.3f);
        weapons.Step(Special, Step);
        Assert.False(weapons.OpeningAGun);
    }

    /// <summary>A man in uniform with luggage, a soldier 15 m off facing them, and a stroller if asked.</summary>
    private static GameSim Traveller(bool guard = true, bool bystander = false, float guardYaw = -90f)
    {
        Level level = Hall(b =>
        {
            if (guard)
            {
                b.Guard("watcher", "hall", new Vector3(5f, 0f, 5f), guardYaw, new GuardDef());
            }

            if (bystander)
            {
                b.Person("clerk", "hall", new Vector3(12f, 0f, 5f), -90f, "guard_cap", FigureRole.Civilian);
            }

            b.Mission = new MissionDef("Test");
        });
        GameSim sim = new(level, new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: [Arsenal.Suitcase], guardTuning: Quiet);
        sim.Devices.Give(ItemKind.Uniform, key: "coat");
        Run(sim, 1f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
        return sim;
    }

    [Fact]
    public void AGuardIgnoresTheCaseShut_AndOpeningItInFrontOfHimEndsTheCover_ForGood()
    {
        GameSim sim = Traveller();
        Run(sim, 8f);
        Assert.True(sim.Guards.Disguised);
        Assert.False(sim.Guards.All[0].HasSpotted);
        Assert.InRange(sim.Guards.All[0].Notice, 0f, 0.05f);

        sim.Step(Special, Step);
        Run(sim, PlayerWeapons.ChangeSeconds + 0.1f);
        Assert.False(sim.Guards.Disguised);
        Assert.True(sim.Guards.All[0].HasSpotted);

        // Shutting it again doesn't mend it.
        sim.Step(Special, Step);
        Run(sim, PlayerWeapons.ChangeSeconds + 0.2f);
        Assert.Equal("suitcase", sim.Weapons.Current!.Definition.Id);
        Assert.False(sim.Guards.Disguised);
    }

    [Fact]
    public void OpenedBehindHisBack_NobodyIsTheWiser_UntilHeSeesTheGun()
    {
        GameSim sim = Traveller(guardYaw: 90f);
        sim.Step(Special, Step);
        Run(sim, PlayerWeapons.ChangeSeconds + 0.2f);
        Assert.True(sim.Guards.Disguised);

        // Shut again before he turns round, it is luggage once more.
        sim.Step(Special, Step);
        Run(sim, PlayerWeapons.ChangeSeconds + 0.2f);
        Assert.True(sim.Guards.Disguised);
        Assert.Equal(0f, sim.Guards.All[0].Notice, 2);
    }

    [Fact]
    public void ABystanderWhoSeesItOpened_BreaksTheCoverToo()
    {
        GameSim sim = Traveller(guard: false, bystander: true);
        Assert.True(sim.Guards.Disguised);
        sim.Step(Special, Step);
        Run(sim, PlayerWeapons.ChangeSeconds);
        Assert.False(sim.Guards.Disguised);
        Assert.Equal(PersonState.Cowering, sim.People.All[0].State);
    }

    [Fact]
    public void TheSuitcaseCanBeSwung()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(19f, 0f, 5f), 90f, Soldier()));
        GameSim sim = new(level, new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: [Arsenal.Suitcase], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Melee }, Step);
        Run(sim, PlayerWeapons.StrikeSeconds);
        Assert.True(Body(sim, 0).KnockedOut);
    }
}
