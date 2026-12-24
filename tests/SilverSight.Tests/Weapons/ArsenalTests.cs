using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>The rest of the arsenal (R9): shotgun, knife, grenades, pickups, rounds through glass and thin doors, auto-aim.</summary>
public sealed class ArsenalTests
{
    private const int Shotgun = 5, Knife = 6, Grenade = 7;
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand AimAndFire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire | CommandButtons.Aim };
    private static readonly PlayerCommand Aiming = PlayerCommand.Idle with { Buttons = CommandButtons.Aim };

    /// <summary>
    /// The hall, the player at x = 20 facing west with everything, a weapon in hand and ready, and guards who
    /// never shoot unless the test says so.
    /// </summary>
    private static GameSim With(int weapon, Action<LevelBuilder> extras, GuardTuning? tuning = null, Vector3? at = null)
    {
        GameSim sim = new(Hall(extras), at ?? new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: Arsenal.Everything, guardTuning: tuning ?? Quiet);
        sim.Guards.Frozen = true;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = weapon }, Step);
        Run(sim, 1.2f);
        Clear(sim);
        sim.Guards.Frozen = false;
        return sim;
    }

    /// <summary>A guard standing a way west of the player with his back to them.</summary>
    private static Action<LevelBuilder> GuardAhead(float metres, float yawDegrees = 90f) =>
        b => b.Guard("g", "hall", new Vector3(20f - metres, 0f, 5f), yawDegrees, Soldier());

    [Fact]
    public void TheArsenal_HasSevenWeapons_EachWithItsOwnIdAndKey()
    {
        Assert.Equal(7, Arsenal.Everything.Count);
        Assert.Equal(7, Arsenal.Everything.Select(w => w.Id).Distinct().Count());
        Assert.Equal(Arsenal.CoreFour, Arsenal.Everything.Take(4));
        Assert.Same(Arsenal.Harrow12, Arsenal.Find("harrow12"));
        Assert.Null(Arsenal.Find("nothing"));
    }

    [Fact]
    public void TheShotgun_FiresNinePelletsAtOnce_AndMustBePumpedBetweenShots()
    {
        GameSim sim = With(Shotgun, _ => { });

        sim.Step(Fire, Step);

        Assert.Single(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        Assert.Equal(9, sim.Events.Count(e => e.Kind == SimEventKind.BulletHit));
        Assert.Equal(4, sim.Weapons.Current!.Magazine);

        // Pulling again at once does nothing: the pump takes most of a second.
        sim.Step(PlayerCommand.Idle, Step);
        Run(sim, 0.5f, Fire);
        Assert.Equal(4, sim.Weapons.Current!.Magazine);
        Run(sim, 0.5f);
        sim.Step(Fire, Step);
        Assert.Equal(3, sim.Weapons.Current!.Magazine);
    }

    [Fact]
    public void TheShotgun_KillsAcrossARoom_ThrowsHimBack_AndBarelyHurtsAcrossAYard()
    {
        GameSim close = With(Shotgun, GuardAhead(4f, yawDegrees: -90f));
        close.Step(Fire, Step);
        Assert.True(Body(close, 0).Health <= 0f);
        Run(close, 0.1f);
        Assert.Contains(Body(close, 0).ClipName, new[] { "death_thrown", "death_back", "death_spin" });

        GameSim far = With(Shotgun, GuardAhead(19f, yawDegrees: -90f));
        far.Step(Fire, Step);
        Assert.InRange(Figures.FullHealth - Body(far, 0).Health, 0f, 40f);
        Assert.False(Body(far, 0).IsDown);
    }

    [Fact]
    public void TheKnife_KillsAManWhoHasNotSeenYou_Silently_WhereAGunButtOnlyKnocksHimOut()
    {
        // Two guards: one in reach with his back turned, one twelve metres on, also looking away.
        void Two(LevelBuilder b)
        {
            b.Guard("near", "hall", new Vector3(19f, 0f, 5f), 90f, Soldier());
            b.Guard("far", "hall", new Vector3(8f, 0f, 5f), 90f, Soldier());
        }

        GameSim knife = With(Knife, Two);
        knife.Step(Fire, Step);
        Run(knife, PlayerWeapons.StrikeSeconds);

        Assert.True(Body(knife, 0).Health <= 0f);
        Assert.False(Body(knife, 0).KnockedOut);
        Assert.Contains(knife.Events, e => e.Kind == SimEventKind.MeleeHit && e.Amount == 1f);
        Run(knife, 2f);
        Assert.Equal(0f, knife.Guards.All[1].Notice);

        GameSim butt = With(1, Two);
        butt.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Melee }, Step);
        Run(butt, PlayerWeapons.StrikeSeconds);
        Assert.True(Body(butt, 0).KnockedOut);
        Assert.True(Body(butt, 0).Health > 0f);
    }

    [Fact]
    public void TheKnife_OnlyWoundsAManWhoHasSeenYou_AndReachesLessFarThanAGun()
    {
        GameSim seen = With(Knife, GuardAhead(1f, yawDegrees: -90f));
        RunUntil(seen, () => seen.Guards.All[0].HasSpotted, 3f);
        Assert.True(seen.Guards.All[0].HasSpotted);
        seen.Step(Fire, Step);
        Run(seen, PlayerWeapons.StrikeSeconds);

        Assert.Equal(Figures.FullHealth - Arsenal.Knife.Damage, Body(seen, 0).Health, 1);
        Assert.False(Body(seen, 0).IsDown);

        // At 1.4 m a gun butt connects and the knife doesn't.
        GameSim tooFar = With(Knife, GuardAhead(1.4f));
        tooFar.Step(Fire, Step);
        Run(tooFar, PlayerWeapons.StrikeSeconds);
        Assert.False(Body(tooFar, 0).IsDown);
        Assert.True(GameSim.KnifeReach < 1.4f && GameSim.MeleeReach > 1.4f);
    }

    [Fact]
    public void AThrownKnife_KillsAManWhoHasNotSeenIt_LiesWhereItFell_AndCanBeTakenBack()
    {
        GameSim sim = With(Knife, GuardAhead(7f));

        // Aim (the crosshair settles at the centre), then throw.
        Run(sim, 0.4f, Aiming);
        sim.Step(AimAndFire, Step);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.Thrown && e.Detail == (int)WeaponKind.Knife);
        Assert.Equal(0, sim.Weapons.Slots[Knife - 1].Magazine);
        Run(sim, 0.8f, Aiming);

        Assert.True(Body(sim, 0).Health <= 0f, "the knife should have found him");
        ThrownThing lying = Assert.Single(sim.Thrown);
        Assert.True(lying.Resting);
        Assert.InRange(lying.Position.X, 12.5f, 13.5f);

        // With no knife left, the gun that was out before comes back by itself.
        Run(sim, 1.5f);
        Assert.Equal(WeaponKind.Gun, sim.Weapons.Current!.Definition.Kind);

        // Walk over it.
        Run(sim, 4f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.Empty(sim.Thrown);
        Assert.Equal(1, sim.Weapons.Slots[Knife - 1].Magazine);
    }

    [Fact]
    public void AKnifeThatMisses_StaysWhereItLands_AndTheNumberKeysPassOverAnEmptyHand()
    {
        GameSim sim = With(Knife, _ => { });
        Run(sim, 0.4f, Aiming);
        sim.Step(AimAndFire, Step);
        Run(sim, 2.5f);

        // Thrown level from the shoulder it comes down some fifteen metres off.
        ThrownThing stuck = Assert.Single(sim.Thrown);
        Assert.True(stuck.Resting);
        Assert.InRange(stuck.Position.X, 2f, 8f);
        Assert.InRange(stuck.Position.Y, 0f, 0.1f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ThrownLanded);

        // Asking for the knife now does nothing, and the wheel skips it.
        int inHand = sim.Weapons.CurrentIndex;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = Knife }, Step);
        Run(sim, 1f);
        Assert.Equal(inHand, sim.Weapons.CurrentIndex);
        for (int i = 0; i < 12; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.NextWeapon }, Step);
            Run(sim, 1f);
            Assert.NotEqual(Knife - 1, sim.Weapons.CurrentIndex);
        }
    }

    [Fact]
    public void AGrenade_IsThrownOnLettingGo_Bounces_AndGoesOffThreeAndAHalfSecondsFromThePin()
    {
        GameSim sim = With(Grenade, _ => { });

        sim.Step(Fire, Step);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GrenadePin);
        Assert.Equal(WeaponPhase.Cooking, sim.Weapons.Phase);
        Run(sim, 0.5f, Fire);
        Assert.Empty(sim.Thrown);
        sim.Step(PlayerCommand.Idle, Step);

        ThrownThing inFlight = Assert.Single(sim.Thrown);
        Assert.Equal(2, sim.Weapons.Slots[Grenade - 1].Magazine);
        Assert.InRange(inFlight.Fuse, 2.9f, 3.05f);
        float waited = RunUntil(sim, () => sim.Explosions > 0, 5f);

        Assert.InRange(waited, 2.9f, 3.05f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ThrownLanded);
        SimEvent bang = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Explosion);

        // It went a fair way west and stayed in the hall.
        Assert.InRange(bang.Position.X, 4f, 13f);
        Assert.InRange(bang.Position.Y, 0f, 0.5f);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Empty(sim.Thrown);
    }

    [Fact]
    public void AGrenadeHeldTooLong_GoesOffInTheHand()
    {
        GameSim sim = With(Grenade, _ => { });

        Run(sim, Arsenal.Grenade.FuseSeconds + 0.2f, Fire);

        Assert.Equal(1, sim.Explosions);
        Assert.True(sim.PlayerDead);
    }

    [Fact]
    public void AGrenadeHeldTooLong_KillsEvenOnTheEasiestSetting_InAFullVest()
    {
        GameSim sim = new(Hall(_ => { }), new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: Arsenal.Everything, difficulty: Difficulty.Agent);
        sim.Vitals.AddArmour(100f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = Grenade }, Step);
        Run(sim, 1.2f);

        Run(sim, Arsenal.Grenade.FuseSeconds + 0.2f, Fire);

        Assert.Equal(1, sim.Explosions);
        Assert.True(sim.PlayerDead);
    }

    [Theory]
    [InlineData("agent", 45f, 55f)]
    [InlineData("secret", 20f, 30f)]
    [InlineData("covert", 0f, 0f)]
    public void AGrenadeAtYourFeet_CostsHalfYourHealth_ThreeQuarters_OrAllOfIt_ByDifficulty(string difficulty, float least, float most)
    {
        // Play-test, R9: "the grenades were brutal 1hko ... half health on agent, 3/4 secret, 1hko covert".
        Vector3 feet = new(20f, 0f, 5f);
        GameSim sim = new(Hall(_ => { }), feet, 0f, difficulty: Difficulty.Find(difficulty));

        sim.AddGrenade(feet + Vector3.UnitY * 0.05f, Vector3.Zero, 0.05f, byGuard: true);
        Run(sim, 0.3f);

        Assert.Equal(1, sim.Explosions);
        Assert.InRange(sim.Vitals.Health, least, most);
        Assert.Equal(most <= 0f, sim.PlayerDead);
    }

    [Fact]
    public void AGrenadeFourMetresOff_OnlyStings()
    {
        Vector3 feet = new(20f, 0f, 5f);
        GameSim sim = new(Hall(_ => { }), feet, 0f, difficulty: Difficulty.CovertAgent);

        sim.AddGrenade(feet + new Vector3(4f, 0.05f, 0f), Vector3.Zero, 0.05f, byGuard: true);
        Run(sim, 0.3f);

        Assert.InRange(sim.Vitals.Health, 55f, 75f);
    }

    [Fact]
    public void GuardsWhoSeeAGrenadeLand_ShoutAndRunFromIt()
    {
        GameSim sim = With(Grenade, b =>
        {
            b.Guard("a", "hall", new Vector3(9f, 0f, 4f), 180f, Soldier());
            b.Guard("b", "hall", new Vector3(10f, 0f, 6.5f), 0f, Soldier());
        }, at: new Vector3(38f, 0f, 5f));

        // Dropped between them with two seconds on it.
        Vector3 lands = new(9.5f, 0.3f, 5f);
        sim.AddGrenade(lands, Vector3.Zero, 2f, byGuard: false);
        Run(sim, 1.9f);

        Assert.Contains(sim.Guards.Spoken, line => line.Shout && GuardLines.GrenadeSeen.Contains(line.Text));
        Assert.True(PlanDistance(Body(sim, 0).Position, lands) > 4f, $"a got {PlanDistance(Body(sim, 0).Position, lands):0.0} m away");
        Assert.True(PlanDistance(Body(sim, 1).Position, lands) > 4f, $"b got {PlanDistance(Body(sim, 1).Position, lands):0.0} m away");
        Run(sim, 0.3f);

        // They got far enough to live, and they know someone is about.
        Assert.False(Body(sim, 0).IsDown);
        Assert.False(Body(sim, 1).IsDown);
        Assert.True(sim.Guards.All[0].Alert);
    }

    [Fact]
    public void AGuardsLob_LandsWhereHeMeantIt()
    {
        GameSim sim = With(1, _ => { }, at: new Vector3(38f, 0f, 5f));
        Vector3 hand = new(8f, 1.5f, 5f), target = new(20f, 0f, 6f);

        sim.AddGrenade(hand, Guards.ThrowVelocity(hand, target), 10f, byGuard: true);
        RunUntil(sim, () => sim.Thrown[0].Resting, 6f);

        Assert.True(sim.Thrown[0].Resting);
        Assert.InRange(PlanDistance(sim.Thrown[0].Position, target), 0f, 4f);
    }

    [Fact]
    public void InAFight_WithYouOutOfSight_ASoldierShouts_ThenThrowsAGrenadeAtWhereYouWere()
    {
        GameSim sim = With(1, GuardAhead(12f, yawDegrees: -90f), GuardTuning.Default with { GrenadeChance = 1f }, at: new Vector3(38f, 0f, 9f));
        Vector3 seenAt = new(20f, 0f, 5f);

        StepGuardsUntil(sim, PlayerAt(sim, seenAt), () => sim.Guards.All[0].HasSpotted, 5f);
        Assert.True(sim.Guards.All[0].HasSpotted);
        float waited = StepGuardsUntil(sim, Gone, () => sim.Guards.Throws.Count > 0, 4f);

        Assert.InRange(waited, Guards.ThrowAfterUnseen, Guards.ThrowAfterUnseen + Guards.ThrowWarningSeconds + 0.3f);
        Assert.Contains(sim.Guards.Spoken, line => line.Shout && GuardLines.GrenadeOut.Contains(line.Text));
        Assert.Equal(0, sim.Guards.All[0].Grenades);

        // The sim puts it in the air; it comes down near where he last saw you.
        sim.Step(PlayerCommand.Idle, Step);
        ThrownThing lobbed = Assert.Single(sim.Thrown);
        Assert.True(lobbed.ByGuard);
        RunUntil(sim, () => sim.Explosions > 0, 4f);
        SimEvent bang = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Explosion);
        Assert.InRange(PlanDistance(bang.Position, seenAt), 0f, 5f);
    }

    [Fact]
    public void GuardsNeverThrow_OnTheEasiestSetting_AndOfficersCarryNone()
    {
        Assert.Equal(0f, GuardTuning.Default.For(Difficulty.Agent).GrenadeChance);
        Assert.True(GuardTuning.Default.For(Difficulty.SecretAgent).GrenadeChance > 0f);

        GameSim sim = With(1, b =>
        {
            b.Guard("officer", "hall", new Vector3(5f, 0f, 5f), 90f, new GuardDef(GuardKind.Officer, []));
            b.Guard("soldier", "hall", new Vector3(5f, 0f, 8f), 90f, Soldier());
        });
        Assert.Equal(0, sim.Guards.All[0].Grenades);
        Assert.Equal(1, sim.Guards.All[1].Grenades);
    }

    [Fact]
    public void AWeaponYouDoNotCarry_IsTakenUp_AndOneYouDo_GivesItsMagazine()
    {
        GameSim sim = new(Hall(_ => { }), new Vector3(20f, 0f, 5f), 0f, loadout: [Arsenal.Wren9]);

        sim.TakeWeapon(Arsenal.Harrow12);
        Assert.Equal(2, sim.Weapons.Slots.Count);
        Assert.Contains("PICKED UP HARROW 12", sim.Messages);

        int reserve = sim.Weapons.Slots[1].Reserve;
        sim.TakeWeapon(Arsenal.Harrow12);
        Assert.Equal(2, sim.Weapons.Slots.Count);
        Assert.Equal(reserve + Arsenal.Harrow12.MagazineSize, sim.Weapons.Slots[1].Reserve);

        // Grenades and knives have no reserve: one more in hand, up to what can be carried.
        sim.TakeWeapon(Arsenal.Grenade);
        Assert.Equal(3, sim.Weapons.Slots[2].Magazine);
        sim.TakeWeapon(Arsenal.Grenade);
        Assert.Equal(4, sim.Weapons.Slots[2].Magazine);
        for (int i = 0; i < 5; i++)
        {
            sim.TakeWeapon(Arsenal.Grenade);
        }

        Assert.Equal(Arsenal.Grenade.MagazineSize, sim.Weapons.Slots[2].Magazine);
    }

    [Fact]
    public void AFallenGuardsRifle_BecomesYours_IfYouHadNone()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(17f, 0f, 5f), 90f, Soldier()));
        GameSim sim = new(level, new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: [Arsenal.Wren9], guardTuning: Quiet);
        Run(sim, 0.6f);

        // Three in the back of the head would do; the first is enough.
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0.02f, CommandButtons.Fire), Step);
        Run(sim, 1.5f);
        Assert.True(Body(sim, 0).IsDown);
        Run(sim, 4f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));

        Assert.Equal(1, sim.Weapons.SlotOf("kolt_varga_74"));
        Assert.Contains("PICKED UP KOLT-VARGA 74", sim.Messages);
    }

    [Theory]
    [InlineData("door_wood", true)]
    [InlineData("door_metal", false)]
    public void ARound_GoesThroughAWoodenDoorAtHalfStrength_AndNotThroughASteelOne(string texture, bool through)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, texture), b => b.Guard("g", "east", new Vector3(14.5f, 0f, 5f), -90f, Soldier()));
        GameSim sim = new(level, new Vector3(8f, 0f, 5f), -MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.6f);
        Clear(sim);

        // Chest height, straight through the middle of the shut door.
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, -0.06f, CommandButtons.Fire), Step);

        float lost = Figures.FullHealth - Body(sim, 0).Health;
        if (through)
        {
            Assert.Equal(Arsenal.Wren9.Damage * GameSim.ThinDoorKeeps, lost, 1);
            Assert.Contains(sim.Events, e => e.Kind == SimEventKind.BulletHit && e.Door >= 0);
        }
        else
        {
            Assert.Equal(0f, lost);
        }
    }

    [Fact]
    public void AtTheLimitOfItsSpread_AShotIsAsWideAsTheLimit_NotOneShotShort()
    {
        WeaponDefinition gun = Arsenal.KoltVarga74;
        PlayerWeapons weapons = new([gun]);
        PlayerCommand hold = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };

        // Hold the trigger through a magazine and note the widest any shot flew.
        float widest = 0f;
        for (int i = 0; i < 60 * 4; i++)
        {
            if (weapons.Step(hold, Step) == WeaponSignal.Fired)
            {
                widest = MathF.Max(widest, weapons.ShotSpreadDegrees(moving: false, aiming: false));
            }
        }

        // The bloom is at its limit when a shot is fired, less only what settled since the shot before.
        float settles = gun.SpreadRecoveryPerSecond * (gun.ShotInterval + Step);
        Assert.True(gun.SpreadPerShotDegrees > settles * 1.5f, "the test needs a gun whose bloom builds faster than it settles");
        Assert.InRange(widest, gun.BaseSpreadDegrees + gun.MaxBloomDegrees - settles - 0.01f, gun.BaseSpreadDegrees + gun.MaxBloomDegrees);
    }

    [Fact]
    public void ARound_GoesThroughGlassAtThreeQuarterStrength_AndBreaksIt()
    {
        // An open doorway between the halls, a pane across the west one, and the guard beyond both. Aimed at
        // the chest: a round in the head kills whatever is left of it, and would prove nothing here.
        Level level = TwoHalls(null, b =>
        {
            b.Glass("pane", "west", new Vector3(9.98f, 0f, 0f), new Vector3(10.02f, 2.6f, 10f));
            b.Guard("g", "east", new Vector3(14.5f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = new(level, new Vector3(8f, 0f, 5f), -MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.6f);
        Clear(sim);

        sim.Step(new PlayerCommand(Vector2.Zero, 0f, -0.06f, CommandButtons.Fire), Step);

        Assert.Single(sim.Events, e => e.Kind == SimEventKind.GlassBroken);
        Assert.False(Body(sim, 0).IsDown);
        Assert.Equal(Arsenal.Wren9.Damage * GameSim.GlassKeeps, Figures.FullHealth - Body(sim, 0).Health, 1);
    }

    [Fact]
    public void AutoAim_PullsAShotFromTheHipOntoSomeoneNearTheCentre_ButNeverThePrecisionAim()
    {
        // The guard is four degrees right of where the player looks: a miss by hand at twelve metres.
        const float off = 4f * MathF.PI / 180f;
        GameSim Facing(float autoAim)
        {
            GameSim sim = new(Hall(GuardAhead(12f)), new Vector3(20f, 0f, 5f), MathF.PI / 2f + off, guardTuning: Quiet);
            sim.AutoAim = autoAim;
            Run(sim, 0.6f);
            Clear(sim);
            return sim;
        }

        GameSim byHand = Facing(0f);
        byHand.Step(Fire, Step);
        Assert.Equal(Figures.FullHealth, Body(byHand, 0).Health);

        GameSim helped = Facing(1f);
        helped.Step(Fire, Step);
        Assert.True(Body(helped, 0).Health < Figures.FullHealth);

        // Half strength reaches three and a half degrees: not this far.
        GameSim half = Facing(0.5f);
        half.Step(Fire, Step);
        Assert.Equal(Figures.FullHealth, Body(half, 0).Health);

        GameSim aiming = Facing(1f);
        Run(aiming, 0.5f, Aiming);
        aiming.Step(AimAndFire, Step);
        Assert.Equal(Figures.FullHealth, Body(aiming, 0).Health);
    }
}
