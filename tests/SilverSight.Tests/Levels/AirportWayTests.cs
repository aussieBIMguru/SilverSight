using System.Numerics;
using SilverSight.Game.Audio;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>AIRPORT's one way through: no part of it can be walked past, and none of it waits for ever for something that won't come.</summary>
public sealed class AirportWayTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim NewSim(string clearance = "agent")
    {
        GameSim sim = SilverSight.Game.Bays.NewSim(AirportWholeRun.Built, Airport.Bay, Difficulty.Find(clearance), seed: 11u);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static string RoomOf(GameSim sim) => sim.Level.Rooms[sim.Player.Room].Def.Id;

    /// <summary>With the case still in the player's hands neither the arch nor the hall door lets them by, whichever they lean on and use.</summary>
    [Fact]
    public void NobodyGetsPastCustoms_WithTheirCaseInTheirHand()
    {
        GameSim sim = NewSim();
        WalkerBot legs = new(sim);
        foreach ((float x, float z) in ((float, float)[])[(15f, 41f), (15f, 37f), (15f, 26f), (25f, 24.6f), (33f, 25.4f)])
        {
            Assert.True(legs.WalkTo(x, z, seconds: 30f), $"never got to {x}, {z}");
        }

        for (int i = 0; i < 60 * 25; i++)
        {
            // East, at the arch, with Use pressed twice a second.
            float turn = MathF.IEEERemainder(-MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
            sim.Step(new PlayerCommand(new Vector2(0f, 1f), Math.Clamp(turn, -0.2f, 0.2f), 0f, i % 30 == 0 ? CommandButtons.Use : CommandButtons.None), Step);
        }

        output.WriteLine($"{RoomOf(sim)} at {sim.Player.Position:0.0}");
        Assert.True(sim.Player.Position.X < Airport.ArchDoor.X, $"through the arch, in {RoomOf(sim)}");
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("case"));
    }

    /// <summary>The staff door is locked to a passenger until the one who runs has gone through it.</summary>
    [Fact]
    public void TheStaffDoorIsLocked_UntilHeRuns()
    {
        GameSim sim = NewSim();
        int door = Devices.DoorNear(sim.Level, Airport.StaffDoor, 0f), bay = Devices.DoorNear(sim.Level, Airport.BayDoor, Airport.FieldY);
        Assert.True(sim.State.DoorLocked[door]);
        Assert.True(sim.State.DoorLocked[bay] || sim.State.DoorBarred[bay]);

        AirportWholeRun run = new("agent", "near-perfect", 2u, frozen: true);
        Assert.True(run.Arrests());
        for (int i = 0; i < 60 * 12; i++)
        {
            run.Sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(run.Sim.State.DoorLocked[door]);
        Assert.True(SoundDirector.WideOpen(run.Sim));

        // And nobody is a passenger any more: the cover is over with the quiet (Gavin: "Your no guns/detection wears off at this point").
        Assert.False(new HudDirector().Build(run.Sim, Vector2.Zero, false).Disguised);
    }

    /// <summary>Somebody who stands still loses nothing by it: customs waits, and so does the one who runs.</summary>
    [Fact]
    public void StandingAbout_FailsNothing()
    {
        GameSim sim = NewSim("covert");
        for (int i = 0; i < 60 * 240; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.True(sim.Mission.CanBeCompleted, sim.Mission.FailedBecause);

        AirportWholeRun run = new("agent", "near-perfect", 5u, frozen: true);
        Assert.True(run.Arrests());
        for (int i = 0; i < 60 * 180; i++)
        {
            run.Sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Playing, run.Sim.Mission.Outcome);
        Assert.True(run.Sim.Mission.CanBeCompleted, run.Sim.Mission.FailedBecause);
        Assert.False(run.Sim.PlaneRolling);
    }

    /// <summary>What the scanner beeps is on the screen as well, and only while it is in the hand.</summary>
    [Fact]
    public void TheBeepsAreDrawnToo_AndFacingHasItsOwnNote()
    {
        Assert.NotEqual(SoundDirector.RadarSound(0), SoundDirector.RadarSound(1));
        GameSim sim = NewSim();
        HudDirector hud = new();
        Assert.False(hud.Build(sim, Vector2.Zero, false).Scanner);
        int slot = sim.Weapons.SlotOf("scanner");
        for (int i = 0; i < 180; i++)
        {
            sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
        }

        HudState shown = hud.Build(sim, Vector2.Zero, false);
        Assert.True(shown.Scanner);
        Assert.Equal(sim.RadarNear, shown.Radar);
    }
}
