using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Act Three's guards (R62): helmets that stop the first round, and swords for whoever gets close.</summary>
public sealed class HelmetAndSwordTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Aim = PlayerCommand.Idle with { Buttons = CommandButtons.Aim };

    /// <summary>Guards who would shoot, were it not that no round of theirs does anything: so what hurts is the sword.</summary>
    private static readonly GuardTuning Harmless = GuardTuning.Default with { RifleDamage = 0f };

    private static Level Range(float metres, GuardDef guard, string outfit) =>
        Hall(b => b.Guard("g", "hall", new Vector3(20f - metres, 0f, 5f), -90f, guard, outfit: outfit));

    private static GameSim Shooter(WeaponDefinition gun, string outfit)
    {
        GameSim sim = new(Range(6f, Soldier(), outfit), new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: [gun], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1.5f);
        Clear(sim);
        return sim;
    }

    /// <summary>What a ray at a height up his head does to him.</summary>
    private static FigureHit Hit(GameSim sim, float up, bool pierces = false)
    {
        BodyHit hit = new(up > 0.27f ? BodyPart.Hat : BodyPart.Head, 1f, new Vector3(0f, up, -0.1f), -Vector3.UnitZ);
        Vector3 at = Body(sim, 0).Position + Vector3.UnitY * 1.7f;
        FigureHit result = sim.Figures.ApplyHit(0, hit, 25f, -Vector3.UnitX, at, sim.Seconds, sim.Events, pierces: pierces);
        sim.Guards.OnShot(0, result, hit.Part, hit.LocalPoint, -Vector3.UnitX, sim.Player.Eye, 25f, sim.Events);
        return result;
    }

    [Theory]
    [InlineData(0.2f)]
    [InlineData(0.3f)]
    public void TheFirstRoundOnAHelmet_KnocksItOffAndStaggers_AndTheNextKills(float up)
    {
        GameSim sim = Shooter(Arsenal.Wren9, "helmet_guard");
        Assert.True(Hit(sim, up).Staggered);
        Assert.False(Body(sim, 0).HatOn);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
        Assert.True(sim.Guards.All[0].Staggered);
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.HelmetRang);
        Assert.True(Hit(sim, 0.2f).WentDown);
    }

    [Fact]
    public void BelowTheRim_ItIsNoHelp_AndAHeavyRoundGoesThrough()
    {
        Assert.True(Hit(Shooter(Arsenal.Wren9, "helmet_guard"), 0.1f).WentDown);
        Assert.True(Hit(Shooter(Arsenal.Wren9, "helmet_guard"), 0.3f, pierces: true).WentDown);
        Assert.All(new[] { Arsenal.Longacre, Arsenal.LongacreQuiet, Arsenal.OpusMagnum, Arsenal.HarpoonGun }, gun => Assert.True(gun.PiercesHelmets));
        Assert.False(Arsenal.KoltVarga74.PiercesHelmets || Arsenal.BeltGun.PiercesHelmets);
    }

    [Fact]
    public void TheHelmetsOfActsOneAndTwo_AreStillOnlyHats()
    {
        Assert.Equal(["helmet_guard", "sword_guard"], Outfit.All.Where(one => one.Helmet).Select(one => one.Name));
        GameSim sim = Shooter(Arsenal.Wren9, "garrison");
        Assert.True(Hit(sim, 0.2f).WentDown);
    }

    [Fact]
    public void ADartOnAHelmet_IsWasted()
    {
        GameSim sim = Shooter(Arsenal.DartPistol, "helmet_guard");
        Vector3 head = Body(sim, 0).Position + Vector3.UnitY * 1.74f, eye = sim.Player.Eye;
        sim.Step(Fire with { LookPitch = MathF.Atan2(head.Y - eye.Y, 6f) }, Step);
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.BulletHit && one.Subject == 0);
        Assert.False(sim.IsDrowsy(0));
    }

    /// <summary>A guard with a sword, a few metres off, who knows the player is there.</summary>
    private static GameSim Swordsman(float metres, bool sword = true, WeaponDefinition? weapon = null)
    {
        GameSim sim = new(
            Range(metres, Soldier() with { Sword = sword }, "sword_guard"), new Vector3(20f, 0f, 5f), MathF.PI / 2f,
            loadout: [weapon ?? Arsenal.Katana], guardTuning: Harmless);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Clear(sim);
        sim.Guards.Frozen = false;
        return sim;
    }

    private static bool Stage(GameSim sim, SwordStage stage) => sim.Guards.All[0].SwordStage == stage;

    [Fact]
    public void WithinSixMetres_HeShouts_Runs_WindsUp_AndHitsHard()
    {
        GameSim sim = Swordsman(5f);
        Assert.True(RunUntil(sim, () => Stage(sim, SwordStage.Charging), 5f) > 0f, "he never came");
        Assert.NotEmpty(sim.Guards.Spoken);
        Assert.True(RunUntil(sim, () => Stage(sim, SwordStage.WindingUp), 4f) > 0f);
        float before = sim.Vitals.Health, took = RunUntil(sim, () => sim.Vitals.Health < before, 2f);
        Assert.InRange(took, Guards.SwordWindUpSeconds - 0.05f, Guards.SwordWindUpSeconds + 0.1f);
        Assert.True(before - sim.Vitals.Health >= 30f, $"only {before - sim.Vitals.Health}");
    }

    [Fact]
    public void FurtherOff_OrWithoutASword_HeUsesHisGun()
    {
        foreach (GameSim sim in new[] { Swordsman(16f), Swordsman(5f, sword: false) })
        {
            Assert.Equal(-1f, RunUntil(sim, () => !Stage(sim, SwordStage.None), 2.5f));
            Assert.Contains(sim.Events, one => one.Kind == SimEventKind.GuardFired);
        }
    }

    [Fact]
    public void SteppingBack_LeavesHimSwingingAtNothing()
    {
        GameSim sim = Swordsman(4f);
        RunUntil(sim, () => Stage(sim, SwordStage.WindingUp), 6f);
        float before = sim.Vitals.Health;
        Run(sim, Guards.SwordWindUpSeconds + 0.1f, PlayerCommand.Idle with { Move = -Vector2.UnitY });
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.SwordSwung);
        Assert.Equal(before, sim.Vitals.Health);
    }

    [Fact]
    public void ABlock_StopsIt_AndThrowsHimBack_ButOnlyFacingHim()
    {
        GameSim sim = Swordsman(4f);
        RunUntil(sim, () => Stage(sim, SwordStage.WindingUp), 6f, Aim);
        float before = sim.Vitals.Health;
        Assert.True(RunUntil(sim, () => sim.Events.Any(one => one.Kind == SimEventKind.SwordsClashed), 1f, Aim) > 0f);
        Assert.Equal(before, sim.Vitals.Health);
        Assert.True(sim.Guards.All[0].ReactionLeft > 0f);

        GameSim away = Swordsman(4f);
        RunUntil(away, () => Stage(away, SwordStage.WindingUp), 6f, Aim);
        away.Step(Aim with { LookYaw = MathF.PI }, Step);
        Assert.True(RunUntil(away, () => away.Vitals.Health < before, 1f, Aim) > 0f);
    }

    [Fact]
    public void AHitWhileItIsUp_StopsTheSwing()
    {
        GameSim sim = Swordsman(4f, weapon: Arsenal.Crimson8);
        RunUntil(sim, () => Stage(sim, SwordStage.WindingUp), 6f);
        // He has come at an angle: turn to him, and aim at his chest.
        Vector3 to = Body(sim, 0).Position + Vector3.UnitY * 1.25f - sim.Player.Eye;
        float turn = MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, rise = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length());
        sim.Step(Fire with { LookYaw = turn, LookPitch = rise - sim.Player.Pitch }, Step);
        Assert.InRange(Body(sim, 0).Health, 1f, Figures.FullHealth - 1f);
        Assert.True(Stage(sim, SwordStage.None));
        float before = sim.Vitals.Health;
        Run(sim, Guards.SwordWindUpSeconds);
        Assert.Equal(before, sim.Vitals.Health);
    }

    [Fact]
    public void NoMoreThanTwo_ComeAtOnce()
    {
        GameSim sim = new(Hall(b =>
        {
            for (int i = 0; i < 4; i++)
            {
                b.Guard("g" + i, "hall", new Vector3(15f, 0f, 2f + i * 2f), -90f, Soldier() with { Sword = true }, outfit: "sword_guard");
            }
        }), new Vector3(20f, 0f, 5f), MathF.PI / 2f, loadout: [Arsenal.Wren9], guardTuning: Harmless with { });
        int most = 0;
        for (int i = 0; i < 400; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            most = Math.Max(most, sim.Guards.All.Count(one => one.SwordStage != SwordStage.None));
        }

        Assert.Equal(Guards.MostSwords, most);
    }
}
