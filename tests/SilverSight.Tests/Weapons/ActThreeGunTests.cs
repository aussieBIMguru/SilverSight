using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>Act Three's guns (R62): the dart that sends people to sleep, the harpoon that is taken back, and the gun too heavy to run with.</summary>
public sealed class ActThreeGunTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Forward = PlayerCommand.Idle with { Move = Vector2.UnitY };

    /// <summary>A player in the hall looking west down the middle of it, with one weapon up and ready.</summary>
    private static GameSim With(WeaponDefinition weapon, Level level, float x = 14f)
    {
        GameSim sim = new(level, new Vector3(x, 0f, 5f), MathF.PI / 2f, loadout: [weapon], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Clear(sim);
        return sim;
    }

    private static Level WithGuard() => Hall(b => b.Guard("g", "hall", new Vector3(8f, 0f, 5f), 90f, Soldier()));

    [Fact]
    public void ADart_SendsAGuardToSleepAfterItsSeconds_Unhurt()
    {
        GameSim sim = With(Arsenal.DartPistol, WithGuard());
        sim.Step(Fire, Step);
        Assert.True(sim.IsDrowsy(sim.Guards.All[0].Figure));

        float took = RunUntil(sim, () => Body(sim, 0).IsDown, 3f);
        Assert.InRange(took, Arsenal.DartPistol.SleepSeconds - 0.1f, Arsenal.DartPistol.SleepSeconds + 0.1f);
        Assert.True(Body(sim, 0).KnockedOut);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    /// <summary>Gavin, 1 Jan 2027: "ideally they do a pose of going groggy when hit by a stun dart before collapsing".</summary>
    [Fact]
    public void WithADartInHim_HeSways_AndDoesNothingElse_UntilHeDrops()
    {
        GameSim sim = With(Arsenal.DartPistol, Hall(b => b.Guard("g", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier())));
        sim.Guards.Frozen = false;
        sim.Step(Fire, Step);
        while (!Body(sim, 0).IsDown)
        {
            Assert.StartsWith("react_groggy", Body(sim, 0).Clip!.Name);
            Assert.DoesNotContain(sim.Events, e => e.Kind is SimEventKind.GuardFired or SimEventKind.FigureFlinched);
            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(sim.Seconds < 10.0);
        }

        Assert.StartsWith("ko_", Body(sim, 0).Clip!.Name);
    }

    [Fact]
    public void ABystanderPutToSleepByADart_IsNotHarmed()
    {
        GameSim sim = With(Arsenal.DartPistol, Hall(b =>
        {
            b.Person("clerk", "hall", new Vector3(8f, 0f, 5f), 90f, "guard_cap", FigureRole.Civilian);
            b.Mission = new MissionDef("Test");
        }));

        // He has ducked at the sight of a gun: aim lower than at a man standing.
        sim.Step(Fire with { LookPitch = -0.14f }, Step);
        Assert.True(sim.IsDrowsy(0));
        Run(sim, 2.5f);
        Assert.True(sim.Figures.States[0].KnockedOut);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
    }

    [Fact]
    public void AHarpoon_Kills_AndIsPickedUpWhereHeFell()
    {
        GameSim sim = With(Arsenal.HarpoonGun, WithGuard());
        sim.Step(Fire, Step);
        Assert.True(Body(sim, 0).IsDown);
        Assert.False(Body(sim, 0).KnockedOut);
        ThrownThing left = Assert.Single(sim.Thrown);
        Assert.Equal(Arsenal.HarpoonGun.Id, left.WeaponId);

        // Load the next one, then walk to the first.
        Run(sim, 4f);
        Assert.Equal(1, sim.Weapons.Current!.Magazine);
        int had = sim.Weapons.Rounds(AmmoKind.Harpoon);
        Assert.True(RunUntil(sim, () => sim.Thrown.Count == 0, 8f, Forward) > 0f, "never picked up");
        Assert.Equal(had + 1, sim.Weapons.Rounds(AmmoKind.Harpoon));
        Assert.Equal(-1, sim.Weapons.SlotOf(Arsenal.Knife.Id));
    }

    [Fact]
    public void AHarpoonThatMisses_StaysInTheWall_InTheRoom()
    {
        Level level = Hall(_ => { });
        GameSim sim = With(Arsenal.HarpoonGun, level);
        sim.Step(Fire, Step);
        ThrownThing left = Assert.Single(sim.Thrown);
        Assert.True(left.Resting);
        Assert.True(level.FindRoom(left.Position) >= 0);
    }

    [Fact]
    public void OtherGuns_LeaveNothingBehind()
    {
        GameSim sim = With(Arsenal.Wren9, WithGuard());
        sim.Step(Fire, Step);
        Assert.Empty(sim.Thrown);
    }

    [Fact]
    public void TheBeltGun_SlowsYou_OnlyWhileItIsOut()
    {
        static float Walked(WeaponDefinition weapon, bool away)
        {
            GameSim sim = With(weapon, Hall(_ => { }), x: 35f);
            if (away)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
                Run(sim, 1f);
            }

            Vector3 from = sim.Player.Position;
            Run(sim, 2f, Forward);
            return PlanDistance(from, sim.Player.Position);
        }

        float light = Walked(Arsenal.Wren9, away: false), heavy = Walked(Arsenal.BeltGun, away: false);
        Assert.InRange(heavy / light, Arsenal.BeltGun.CarryScale - 0.05f, Arsenal.BeltGun.CarryScale + 0.05f);
        Assert.InRange(Walked(Arsenal.BeltGun, away: true) / light, 0.98f, 1.02f);
    }

    [Fact]
    public void EachIsFoundById_AndIssuedNowhereInTheFirstTwoActs()
    {
        Assert.All(Arsenal.ActThree, weapon => Assert.Same(weapon, Arsenal.Find(weapon.Id)));
        Assert.Empty(Arsenal.ActThree.Intersect(Arsenal.All.Concat(Arsenal.ActTwo)));
    }
}
