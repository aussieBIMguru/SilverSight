using System.Numerics;
using SilverSight.Game.Audio;
using SilverSight.Game.Input;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Weapons;

/// <summary>
/// The strike: any gun swung as a club. Up close it knocks a figure out, alive (Gavin, 22 Dec 2026: a melee
/// attack for every weapon, and the default way to put down a guard you have held up).
/// </summary>
public sealed class MeleeTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Strike = new(Vector2.Zero, 0f, 0f, CommandButtons.Melee);
    private static readonly PlayerCommand Fire = new(Vector2.Zero, 0f, 0f, CommandButtons.Fire);

    /// <summary>A guard facing away, a given distance in front of the player, who faces north.</summary>
    private static GameSim WithGuardAhead(float metres, float playerYaw = 0f, Action<LevelBuilder>? extras = null)
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Figure("guard", "room", new Vector3(5f, 0f, 8f - metres), 0f, "idle", "guard");
            extras?.Invoke(b);
        });
        GameSim sim = new(level, new Vector3(5f, 0f, 8f), playerYaw);
        Run(sim, PlayerCommand.Idle, 0.6f);
        sim.Events.Clear();
        return sim;
    }

    private static void Run(GameSim sim, PlayerCommand command, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command, Step);
        }
    }

    private static void StrikeOnce(GameSim sim)
    {
        sim.Step(Strike, Step);
        Run(sim, PlayerCommand.Idle, PlayerWeapons.StrikeSeconds + 0.1f);
    }

    [Fact]
    public void Strike_TakesItsTime_LandsPartWayThrough_AndTheGunCannotFireMeanwhile()
    {
        PlayerWeapons weapons = new([Arsenal.Wren9]);
        for (int i = 0; i < 40; i++)
        {
            weapons.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(WeaponSignal.StrikeStarted, weapons.Step(Strike, Step));
        Assert.Equal(WeaponPhase.Striking, weapons.Phase);

        // Pull the trigger over and over for as long as the strike lasts.
        List<(float Time, WeaponSignal Signal)> signals = [];
        int strikeSteps = (int)(PlayerWeapons.StrikeSeconds / Step) - 1;
        for (int i = 1; i <= strikeSteps; i++)
        {
            WeaponSignal signal = weapons.Step(i % 2 == 0 ? Fire : PlayerCommand.Idle, Step);
            if (signal != WeaponSignal.None)
            {
                signals.Add((i * Step, signal));
            }
        }

        // One landing, at the right moment, and none of those trigger pulls fired a round.
        (float time, WeaponSignal landed) = Assert.Single(signals);
        Assert.Equal(WeaponSignal.StrikeLanded, landed);
        Assert.InRange(time, PlayerWeapons.StrikeLandsSeconds - 0.02f, PlayerWeapons.StrikeLandsSeconds + 0.04f);
        Assert.Equal(7, weapons.Current!.Magazine);

        // Then the gun is ready again and fires as usual.
        weapons.Step(PlayerCommand.Idle, Step);
        weapons.Step(PlayerCommand.Idle, Step);
        Assert.Equal(WeaponPhase.Ready, weapons.Phase);
        Assert.Equal(WeaponSignal.Fired, weapons.Step(Fire, Step));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryGun_CanStrike(int slot)
    {
        GameSim sim = WithGuardAhead(1f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        Run(sim, PlayerCommand.Idle, 1.2f);
        Assert.Equal(slot, sim.Weapons.CurrentIndex);

        StrikeOnce(sim);

        Assert.True(sim.Figures.States[0].KnockedOut);
    }

    [Fact]
    public void StrikeUpClose_KnocksTheFigureOut_Alive_Quietly_AndUsesNoAmmunition()
    {
        GameSim sim = WithGuardAhead(1f);

        StrikeOnce(sim);

        FigureState guard = sim.Figures.States[0];
        Assert.True(guard.KnockedOut);
        Assert.True(guard.IsDown);
        Assert.True(guard.IsAlive);
        Assert.Equal(Figures.FullHealth, guard.Health);
        Assert.Empty(guard.Marks);
        Assert.Equal(7, sim.Weapons.Current!.Magazine);

        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.MeleeSwing);
        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.MeleeHit);
        Assert.Equal((0, (int)SurfaceKind.Flesh), (hit.Subject, hit.Detail));
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.FigureKnockedOut);

        // No shot, so no gunshot noise and no flash for anyone to notice.
        Assert.DoesNotContain(sim.Events, e => e.Kind is SimEventKind.ShotFired or SimEventKind.Flash or SimEventKind.FigureDown);
    }

    [Fact]
    public void Strike_MissesBeyondReach_AndBehindYou()
    {
        GameSim far = WithGuardAhead(GameSim.MeleeReach + 0.4f);
        StrikeOnce(far);
        Assert.False(far.Figures.States[0].IsDown);
        Assert.DoesNotContain(far.Events, e => e.Kind == SimEventKind.MeleeHit);

        // Within reach, but the player has his back to him.
        GameSim behind = WithGuardAhead(1f, playerYaw: MathF.PI);
        StrikeOnce(behind);
        Assert.False(behind.Figures.States[0].IsDown);
    }

    [Fact]
    public void Strike_IsStoppedByACrateBetween_AndThumpsTheCrateInstead()
    {
        GameSim sim = WithGuardAhead(1.3f, extras: b => b.Prop("crate", "room", new Vector3(4f, 0f, 7f), new Vector3(6f, 2f, 7.3f), "crate_wood"));

        StrikeOnce(sim);

        Assert.False(sim.Figures.States[0].IsDown);
        SimEvent thump = Assert.Single(sim.Events, e => e.Kind == SimEventKind.MeleeHit);
        Assert.Equal((-1, (int)SurfaceKind.Wood), (thump.Subject, thump.Detail));
    }

    [Fact]
    public void AKnockedOutFigure_StaysDown_CannotBeStruckAgain_ButCanStillBeShot()
    {
        GameSim sim = WithGuardAhead(1f);
        StrikeOnce(sim);
        sim.Events.Clear();

        StrikeOnce(sim);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.FigureKnockedOut);

        // He fell backwards towards us, so his hips are half a metre ahead on the floor: look down at them and
        // shoot. He is hurt, but doesn't "go down" a second time.
        Run(sim, PlayerCommand.Idle, 1f);
        float downAtHips = -MathF.Atan2(sim.Player.Eye.Y - 0.15f, 0.5f);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, downAtHips, CommandButtons.None), Step);
        bool hitHim = false;
        for (int i = 0; i < 7 && !hitHim; i++)
        {
            sim.Step(Fire, Step);
            hitHim = sim.Events.Any(e => e.Kind == SimEventKind.BulletHit && e.Subject == 0);
            Run(sim, PlayerCommand.Idle, 0.3f);
        }

        Assert.True(hitHim, "a shot at the floor where he lies should find him");
        Assert.True(sim.Figures.States[0].Health < Figures.FullHealth);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.FigureDown);
    }

    [Fact]
    public void StrikeIsBound_ToAKey_AMouseButton_AndThePad()
    {
        InputBindings bindings = InputBindings.CreateDefault();

        Assert.Contains(Microsoft.Xna.Framework.Input.Keys.F, bindings.Keys[CommandButtons.Melee]);
        Assert.NotEmpty(bindings.MouseButtons[CommandButtons.Melee]);
        Assert.NotEmpty(bindings.PadButtons[CommandButtons.Melee]);
    }

    [Fact]
    public void TheSwing_SnapsOutToLand_ThenComesBack()
    {
        const float landsAt = 0.32f;

        Assert.Equal(0f, WeaponView.StrikeAmount(0f, landsAt));
        Assert.Equal(1f, WeaponView.StrikeAmount(landsAt, landsAt), 4);
        Assert.InRange(WeaponView.StrikeAmount(0.66f, landsAt), 0.3f, 0.7f);
        Assert.Equal(0f, WeaponView.StrikeAmount(1f, landsAt), 4);
    }

    [Fact]
    public void TheStrike_HasItsOwnSounds()
    {
        HashSet<string> names = [.. Sounds.All.Select(preset => preset.Name)];

        Assert.Contains(Sounds.MeleeSwing, names);
        Assert.Contains(Sounds.MeleeThud, names);
    }
}
