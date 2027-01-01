using System.Numerics;
using System.Reflection;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Carrying bodies and hiding them (R63, D-653): in every act, with nothing asked of the level.</summary>
public class CarryBodyTests(ITestOutputHelper output)
{
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly PlayerCommand Back = PlayerCommand.Idle with { Move = new Vector2(0f, -1f) };

    /// <summary>A man down at x = 20, the player a step west of him facing east, a gun in hand, and whatever else a test adds.</summary>
    private static GameSim BesideABody(Action<LevelBuilder>? extras = null, Vector3? ambient = null)
    {
        Level level = Hall(b =>
        {
            b.Guard("man", "hall", new Vector3(20f, 0f, 5f), -90f, Soldier());
            extras?.Invoke(b);
        }, ambient);
        GameSim sim = Start(level, new Vector3(18.9f, 0f, 5f), yawDegrees: -90f, gunAway: false);
        sim.Figures.KnockOut(0, sim.Seconds, null);
        Assert.True(RunUntil(sim, () => sim.Figures.States[0].Settled, 6f) > 0f);
        Clear(sim);
        return sim;
    }

    private static void TakeUp(GameSim sim)
    {
        Run(sim, GameSim.CarryTakeSeconds + 0.1f, Use);
        Run(sim, 0.1f);
        Assert.Equal(0, sim.Carrying);
    }

    [Fact]
    public void HoldingUseTakesUp_ATapDoesNot()
    {
        GameSim sim = BesideABody();
        Run(sim, 0.1f, Use);
        Run(sim, 0.5f);
        Assert.Equal(-1, sim.Carrying);
        Assert.Equal("CARRY BODY", sim.CarryPrompt.Text);
        TakeUp(sim);
    }

    [Fact]
    public void ACarriedBody_IsOutOfSight_AndThePlayerSlower_WithTheGunAway()
    {
        GameSim sim = BesideABody();
        TakeUp(sim);
        Assert.True(sim.Figures.States[0].Stowed);
        Vector3 from = sim.Player.Position;
        Run(sim, 3f, Back);
        Assert.InRange(PlanDistance(from, sim.Player.Position), 1f, sim.Player.Tuning.RunSpeed * 3f * 0.6f);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
    }

    [Fact]
    public void UsePutsItDownInFront_AndTheGunAndTheSpeedComeBack()
    {
        GameSim sim = BesideABody();
        TakeUp(sim);
        Run(sim, 3f, Back);
        Run(sim, 0.1f, Use);
        FigureState body = sim.Figures.States[0];
        Assert.Equal(-1, sim.Carrying);
        Assert.False(body.Stowed);
        Assert.InRange(PlanDistance(sim.Player.Position, body.Position), 0.5f, 1f);
        Assert.True(body.Position.X > sim.Player.Position.X);
        Assert.Equal(0f, body.Position.Y, 2);

        Run(sim, 1.5f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
        Vector3 from = sim.Player.Position;
        Run(sim, 1f, Back);
        Assert.True(PlanDistance(from, sim.Player.Position) > sim.Player.Tuning.RunSpeed * 0.7f);
    }

    [Fact]
    public void AgainstAWall_ItIsPutDownOnThisSideOfIt()
    {
        GameSim sim = BesideABody();
        TakeUp(sim);

        // Round to the north wall, and up against it.
        Run(sim, 0.5f, PlayerCommand.Idle with { LookYaw = MathF.PI / 2f / 30f });
        Run(sim, 5f, PlayerCommand.Idle with { Move = Vector2.UnitY });
        Assert.True(sim.Player.Position.Z < 0.6f, $"Stopped at {sim.Player.Position}.");
        Run(sim, 0.1f, Use);
        FigureState body = sim.Figures.States[0];
        Assert.False(body.Stowed);
        Assert.True(body.Position.Z > 0f && sim.Level.Rooms[body.Room].ContainsPlan(new Vector2(body.Position.X, body.Position.Z)), $"Put down at {body.Position}.");
    }

    [Fact]
    public void FirePutsItDown_AndDoesNotGoOff()
    {
        GameSim sim = BesideABody();
        TakeUp(sim);
        Run(sim, 1f);
        Clear(sim);
        Run(sim, Step, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
        Assert.Equal(-1, sim.Carrying);
        Assert.False(sim.Figures.States[0].Stowed);
        Run(sim, 1.5f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.ShotFired);
    }

    [Fact]
    public void ALockerTakesOne_WhoIsThenNeitherFoundNorHit()
    {
        GameSim sim = BesideABody(b => b.Prop("hall.locker", "hall", new Vector3(18.5f, 0f, 3.6f), new Vector3(19.3f, 1.9f, 4.1f), "lockers"));
        TakeUp(sim);
        Run(sim, 0.5f, PlayerCommand.Idle with { LookYaw = MathF.PI / 2f / 30f });
        Assert.Equal("HIDE BODY", sim.CarryPrompt.Text);
        Run(sim, 0.1f, Use);
        FigureState body = sim.Figures.States[0];
        Assert.True(body.Stowed);
        Assert.True(body.IsDown);
        Assert.Equal(-1, sim.Carrying);
        Assert.Contains("BODY HIDDEN", sim.Messages);
        Assert.False(sim.Figures.RayCast(body.Position + new Vector3(0f, 2f, 0f), -Vector3.UnitY, 5f, sim.Seconds, out _, out _));
    }

    /// <summary>A friend comes on a body 8 m in front of him. Where it fell he sees it in any light; moved, only if it is lit.</summary>
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void TheDarkHidesABodyThatWasMoved(bool moved, bool dark, bool found)
    {
        Level level = Hall(b =>
        {
            b.Guard("man", "hall", new Vector3(20f, 0f, 5f), -90f, Soldier());
            b.Guard("friend", "hall", new Vector3(12f, 0f, 5f), -90f, Soldier());
        }, dark ? Dark : Lit);
        GameSim sim = Start(level, new Vector3(1.5f, 0f, 9f));
        sim.Figures.KnockOut(0, sim.Seconds, null);
        sim.Figures.States[0].Moved = moved;
        StepGuards(sim, Gone, 3f);
        Assert.Equal(found, sim.Guards.All[1].BodiesSeen[0]);
    }

    [Fact]
    public void TheDoorAheadIsOpened_NotTheBodyTaken()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Swing, "door_wood"), b => b.Guard("man", "west", new Vector3(11f, 0f, 5f), -90f, Soldier()));
        GameSim sim = Start(level, new Vector3(10.6f, 0f, 5f), yawDegrees: -90f);
        sim.Figures.KnockOut(0, sim.Seconds, null);
        RunUntil(sim, () => sim.Figures.States[0].Settled, 6f);
        Run(sim, 1f, Use);
        Assert.Equal(-1, sim.Carrying);
        Assert.NotEqual(DoorPhase.Closed, sim.Doors.Phase(0));
    }

    /// <summary>Hiding has to be of use in the acts that are made already: some of their lockers must serve.</summary>
    [Fact]
    public void TheOlderLevelsHaveLockersThatServe()
    {
        List<string> with = [];
        foreach (Type type in typeof(SilverSight.Sim.Levels.Barracks).Assembly.GetTypes().Where(type => type.Namespace == typeof(SilverSight.Sim.Levels.Barracks).Namespace))
        {
            if (type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is MethodInfo build && build.ReturnType == typeof(LevelDef)
                && ((LevelDef)build.Invoke(null, null)!).Props.Any(GameSim.IsLocker))
            {
                with.Add(type.Name);
            }
        }

        output.WriteLine($"{with.Count}: {string.Join(", ", with.Order(StringComparer.Ordinal))}");
        Assert.Contains("Barracks", with);
        Assert.Contains("Chambers", with);
    }
}
