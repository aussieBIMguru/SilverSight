using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>A drone gun on tracks (R63): it goes its round, turns to whoever it sees, and shrugs off anything light.</summary>
public class DroneTankTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };

    /// <summary>A tank that goes up and down the middle of a hall, setting off east.</summary>
    private static DroneGunDef Tank => new("tank", "hall", new Vector3(20f, 0.75f, 5f))
    {
        RestYawDegrees = -90f, Round = [new Vector3(34f, 0.75f, 5f), new Vector3(20f, 0.75f, 5f)], ArcDegrees = 60f, RangeMetres = 25f,
        Health = 320f, PlateDamage = 90f, RadiusMetres = 0.55f, SpinSeconds = 0.8f,
    };

    private static GameSim With(DroneGunDef tank, Vector3 player, float yaw = -90f, string? weapon = null)
    {
        GameSim sim = Start(GuardWorld.Hall(b => b.Mission = new MissionDef("TEST") { DroneGuns = [tank] }), player, yaw);
        if (weapon is not null)
        {
            TakeInHand(sim, weapon);
        }

        return sim;
    }

    [Fact]
    public void ItGoesItsRound_AndComesBack()
    {
        // Too short-sighted to see the player on its way back.
        GameSim sim = With(Tank with { RangeMetres = 10f }, new Vector3(2f, 0f, 1f));
        Assert.True(RunUntil(sim, () => sim.DroneGunAt(0).X > 33.5f, 20f) > 5f);
        Assert.True(RunUntil(sim, () => sim.DroneGunAt(0).X < 20.5f, 30f) > 0f);
    }

    [Fact]
    public void WhoeverIsBehindIt_IsNotSeen_AndWhoeverIsInFront_IsFiredOn()
    {
        GameSim behind = With(Tank, new Vector3(14f, 0f, 5f));
        Run(behind, 6f);
        Assert.Equal(0, behind.DroneGuns[0].Shots);

        GameSim ahead = With(Tank, new Vector3(36f, 0f, 5f));
        Run(ahead, 3f);
        Assert.True(ahead.DroneGuns[0].Shots > 0);
        Vector3 stopped = ahead.DroneGunAt(0);
        Run(ahead, 1f);
        Assert.True(Vector3.Distance(stopped, ahead.DroneGunAt(0)) < 0.01f, "It should stand still while it has somebody.");
    }

    [Fact]
    public void ItCallsTheGuards_WhenItOpensFire()
    {
        Level level = GuardWorld.Hall(b =>
        {
            b.Guard("man", "hall", new Vector3(12f, 0f, 1f), 90f, Soldier());
            b.Mission = new MissionDef("TEST") { DroneGuns = [Tank] };
        });
        GameSim sim = Start(level, new Vector3(36f, 0f, 9f));
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 5f) > 0f);
        Run(sim, 0.5f);
        Assert.NotEqual(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void LightRoundsDoNothing_AndAHarpoonFinishesIt()
    {
        GameSim light = With(Tank, new Vector3(14f, 0f, 5f), -90f, "wren9");
        light.Guards.Frozen = true;
        LookAt(light, light.DroneGunAt(0));
        for (int shot = 0; shot < 8; shot++)
        {
            Run(light, 0.1f, Fire);
            Run(light, 0.3f);
        }

        Assert.Equal(Tank.Health, light.DroneGuns[0].Health);
        Assert.Contains("ITS PLATE STOPS THAT", light.Messages);

        GameSim heavy = With(Tank, new Vector3(14f, 0f, 5f), -90f, "narwhal");
        Run(heavy, 1f);
        LookAt(heavy, heavy.DroneGunAt(0));
        Run(heavy, 0.3f, Fire);
        Assert.Equal(DroneGunStage.Broken, heavy.DroneGuns[0].Stage);
        Vector3 at = heavy.DroneGunAt(0);
        Run(heavy, 2f);
        Assert.Equal(at, heavy.DroneGunAt(0));
    }

    [Fact]
    public void ABlastBreaksIt_IfItIsNearEnough()
    {
        GameSim sim = With(Tank, new Vector3(2f, 0f, 1f));
        Run(sim, 0.1f);
        sim.Explode(sim.DroneGunAt(0) + new Vector3(0f, 0f, 1f), 6f, 500f);
        Assert.Equal(DroneGunStage.Broken, sim.DroneGuns[0].Stage);
    }

    [Fact]
    public void APulseStopsIt_ForTenSeconds()
    {
        GameSim sim = With(Tank, new Vector3(2f, 0f, 1f));
        Run(sim, 2f);
        sim.DroneGuns[0].PulsedLeft = GameSim.PulseSeconds;
        Vector3 at = sim.DroneGunAt(0);
        Run(sim, GameSim.PulseSeconds - 0.5f);
        Assert.Equal(at, sim.DroneGunAt(0));
        Run(sim, 2f);
        Assert.NotEqual(at, sim.DroneGunAt(0));
    }

    private static void LookAt(GameSim sim, Vector3 point)
    {
        Vector3 to = Vector3.Normalize(point - sim.Player.Eye);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch }, Step);
    }
}
