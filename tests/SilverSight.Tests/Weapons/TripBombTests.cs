using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>Trip bombs (R40): laid on a wall, a beam across, tripped, jumped, taken back.</summary>
public sealed class TripBombTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly PlayerCommand Forward = PlayerCommand.Idle with { Move = new Vector2(0f, 1f) };

    /// <summary>A corridor 40 m long (x 0..40) and 3 m wide (z 0..3); the player at x = 20 facing its north wall (z = 0).</summary>
    private static GameSim Corridor(Action<LevelBuilder>? extras = null, float x = 20f, float yaw = 0f, float width = 3f)
    {
        LevelBuilder b = new("trip-corridor");
        b.Box("hall", 0f, 0f, 40f, width, 0f, 3f, Look, r => r with { Ambient = Lit });
        extras?.Invoke(b);
        return Ready(TestLevels.Built(b), new Vector3(x, 0f, 1.2f), yaw);
    }

    private static GameSim Ready(Level level, Vector3 at, float yaw)
    {
        GameSim sim = new(level, at, yaw, loadout: [Arsenal.TripBomb], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Clear(sim);
        return sim;
    }

    /// <summary>Lays one on the wall ahead, and turns away west and walks clear if asked.</summary>
    private static void Lay(GameSim sim)
    {
        int before = sim.TripBombs.Count;
        sim.Step(Fire, Step);
        Run(sim, 0.1f);
        Assert.Equal(before + 1, sim.TripBombs.Count);
    }

    private static bool Blew(GameSim sim) => sim.Events.Any(e => e.Kind == SimEventKind.Explosion);

    [Fact]
    public void ItGoesOnTheWall_AtShinHeight_WithABeamAcross_AndIsLiveTwoSecondsLater()
    {
        GameSim sim = Corridor();
        Assert.True(sim.TripPreview(out TripBombState shown));
        Lay(sim);

        TripBombState bomb = sim.TripBombs[0];
        Assert.Equal(shown.Position, bomb.Position);
        Assert.Equal(GameSim.TripBeamHeight, bomb.Position.Y, 2);
        Assert.Equal(20f, bomb.Position.X, 1);
        Assert.Equal(3f, bomb.End.Z, 1);
        Assert.Equal(2, sim.Weapons.Current!.Magazine);
        Assert.False(bomb.Armed);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.TripBombLaid);

        // The player is standing across it: nothing happens until it is live, and then it does.
        Run(sim, GameSim.TripArmSeconds - 0.3f);
        Assert.False(Blew(sim));
        Run(sim, 0.4f);
        Assert.True(Blew(sim));
        Assert.Empty(sim.TripBombs);
        Assert.True(sim.Vitals.Health < 50f, $"{sim.Vitals.Health}");
    }

    [Fact]
    public void WithNoWallInReach_OrNothingForTheBeamToMeet_ItStaysInTheHand()
    {
        GameSim tooFar = Corridor(yaw: MathF.PI / 2f);
        tooFar.Step(Fire, Step);
        Run(tooFar, 0.1f);
        Assert.Empty(tooFar.TripBombs);
        Assert.Equal(3, tooFar.Weapons.Current!.Magazine);
        Assert.Contains(GameSim.TripRefusal, tooFar.Messages);

        GameSim tooWide = Corridor(width: 8f);
        Assert.False(tooWide.TripPreview(out _));
        tooWide.Step(Fire, Step);
        Assert.Empty(tooWide.TripBombs);
        Assert.Equal(3, tooWide.Weapons.Current!.Magazine);
    }

    [Fact]
    public void AGuardWhoWalksThroughIt_SetsItOff_AndIsKilled()
    {
        GameSim sim = Corridor(b => b.Guard("g", "hall", new Vector3(26f, 0f, 1.5f), 90f, Soldier()));
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(8f, 0f, 1.5f), 0f);
        Run(sim, GameSim.TripArmSeconds + 0.1f);
        Assert.False(Blew(sim));

        sim.Guards.Frozen = false;
        sim.Guards.OnNoise(new Vector3(8f, 0f, 1.5f), 0, 40f, gunshot: false);
        Assert.True(RunUntil(sim, () => Blew(sim), 20f) > 0f);
        Assert.True(Body(sim, 0).Health <= 0f);
        Assert.False(sim.PlayerDead);
    }

    /// <summary>Runs down the corridor at the beam; jumps this far short of it, or not at all.</summary>
    private static GameSim RunAtIt(float jumpAt)
    {
        GameSim sim = Corridor();
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(28f, 0f, 1.5f), MathF.PI / 2f);
        Run(sim, GameSim.TripArmSeconds + 0.1f);
        bool jumped = false;
        for (int i = 0; i < 300 && sim.Player.Position.X > 15f && !sim.PlayerDead; i++)
        {
            bool jump = !jumped && sim.Player.Position.X < 20f + jumpAt;
            jumped |= jump;
            sim.Step(Forward with { Buttons = jump ? CommandButtons.Jump : CommandButtons.None }, Step);
        }

        return sim;
    }

    [Fact]
    public void ThePlayerRunningThroughIt_SetsItOff_AndJumpingItAtARunDoesNot()
    {
        Assert.True(Blew(RunAtIt(-100f)));

        GameSim jumped = RunAtIt(1.2f);
        Assert.False(Blew(jumped));
        Assert.True(jumped.Player.Position.X < 15.1f, $"stopped at {jumped.Player.Position.X}");
        Assert.Single(jumped.TripBombs);
    }

    [Fact]
    public void PeopleTheMissionProtects_DoNotSetItOff()
    {
        GameSim sim = Corridor(b => b.Person("clerk", "hall", new Vector3(20f, 0f, 2f), 90f, "guard_cap", FigureRole.Civilian));
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(8f, 0f, 1.5f), 0f);
        Run(sim, GameSim.TripArmSeconds + 1f);
        Assert.False(Blew(sim));
    }

    [Fact]
    public void HoldingUse_TakesItBack_EvenWhenItIsLive()
    {
        GameSim sim = Corridor();
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(20.8f, 0f, 0.6f), MathF.PI / 3f);
        Run(sim, GameSim.TripArmSeconds + 0.2f);
        Assert.True(sim.TripBombs[0].Armed);
        Assert.Equal("TAKE BOMB BACK", sim.TripPrompt.Text);

        Run(sim, GameSim.TripTakeSeconds * 0.5f, Use);
        Assert.Single(sim.TripBombs);
        Run(sim, GameSim.TripTakeSeconds, Use);
        Assert.Empty(sim.TripBombs);
        Assert.Equal(3, sim.Weapons.Current!.Magazine);
        Assert.False(Blew(sim));
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.TripBombTaken);
    }

    [Fact]
    public void ItsBlast_SetsOffAnother()
    {
        GameSim sim = Corridor();
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(22f, 0f, 1.2f), 0f);
        Run(sim, 0.8f);
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(8f, 0f, 1.5f), 0f);
        Run(sim, GameSim.TripArmSeconds + 0.1f);
        sim.Player.Place(sim.Level,new Vector3(20f, 0f, 2.2f), 0f);
        Run(sim, 0.05f);
        Run(sim, 0.5f);
        Assert.Equal(2, sim.Events.Count(e => e.Kind == SimEventKind.Explosion));
        Assert.Empty(sim.TripBombs);
    }

    [Fact]
    public void ABeamAcrossADoor_RunsOnWhenItOpens()
    {
        // Laid on the west room's wall opposite the doorway: shut, the door ends the beam; open, the beam
        // goes on through until it meets something or runs out.
        LevelBuilder b = new("trip-door");
        b.Box("west", 0f, 0f, 2f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Box("east", 2.3f, 0f, 14f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Doorway("west", "east", new Vector2(2.15f, 5f), 1.4f, 2.1f, Look, new DoorDef(DoorKind.Slide, "door_steel"));
        GameSim sim = Ready(TestLevels.Built(b), new Vector3(1f, 0f, 5f), MathF.PI / 2f);
        Lay(sim);
        sim.Player.Place(sim.Level,new Vector3(1f, 0f, 9f), 0f);
        Run(sim, 0.2f);
        float shut = sim.TripBombs[0].End.X;
        Assert.InRange(shut, 1.9f, 2.4f);

        sim.Doors.Use(0, sim.Events);
        Run(sim, 1.5f);
        Assert.InRange(sim.TripBombs[0].End.X, GameSim.TripBeamMetres - 0.1f, GameSim.TripBeamMetres + 0.1f);
        Assert.False(Blew(sim));
    }
}
