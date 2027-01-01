using System.Numerics;
using System.Reflection;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Swimming (R64, D-654): moving in deep water, breath, hands, and what the water hides.</summary>
public class SwimmingTests
{
    private const float Surface = -0.2f, PocketSurface = -2.8f, Bottom = -5f, East = -90f, West = 90f;
    private const CommandButtons Up = CommandButtons.Jump, Down = CommandButtons.Crouch;

    /// <summary>
    /// A dock (x 0 to 6), a pool five metres deep (to 16) with a shelf south of it to wade on, and a flooded corridor east of it (to 36)
    /// that ends in a pocket of air.
    /// </summary>
    private static Level Pool(Action<LevelBuilder>? extras = null)
    {
        LevelBuilder b = new("pool");
        RoomDef Wet(RoomDef room) => room with { Ambient = Lit, WaterY = Surface };
        b.Box("dock", 0f, 0f, 6f, 10f, 0f, 12f, Look, r => r with { Ambient = Lit });
        b.Box("pool", 6f, 0f, 16f, 10f, Bottom, 12f, Look, Wet);
        b.Box("shelf", 6f, 10f, 16f, 16f, -1f, 12f, Look, Wet);
        b.Box("flooded", 16.3f, 3f, 36.3f, 7f, Bottom, -2.5f, Look, Wet);
        b.Box("pocket", 36.6f, 3f, 42.6f, 7f, Bottom, -1f, Look, r => r with { Ambient = Lit, WaterY = PocketSurface });
        b.Link("dock", "pool");
        b.Link("pool", "shelf");
        b.Doorway("pool", "flooded", new Vector2(16.15f, 5f), 1.6f, 2f, Look);
        b.Doorway("flooded", "pocket", new Vector2(36.45f, 5f), 1.6f, 2f, Look);
        extras?.Invoke(b);
        return TestLevels.Built(b);
    }

    private static PlayerCommand Going(CommandButtons held = CommandButtons.None) => PlayerCommand.Idle with { Move = Vector2.UnitY, Buttons = held };

    private static PlayerCommand Holding(CommandButtons held) => PlayerCommand.Idle with { Buttons = held };

    /// <summary>Somebody already in the pool, in the middle of it and well under.</summary>
    private static GameSim Under(Action<LevelBuilder>? extras = null, float yaw = East)
    {
        GameSim sim = Start(Pool(extras), new Vector3(11f, Bottom, 5f), yaw, gunAway: false);
        Assert.True(sim.Player.Swimming && sim.Submerged);
        return sim;
    }

    [Fact]
    public void WalkingOffTheEdge_YouSwim_AndFloatWithYourEyesOut()
    {
        GameSim sim = Start(Pool(), new Vector3(4f, 0f, 5f), East);
        Assert.True(RunUntil(sim, () => sim.Player.Swimming, 3f, Going()) > 0f);
        Run(sim, 3f, Holding(Up));
        Assert.InRange(sim.Player.Eye.Y, Surface + 0.05f, Surface + 0.3f);

        // And across it, looking a little down as anybody does, without going under.
        sim.Step(PlayerCommand.Idle with { LookPitch = -0.2f }, Step);
        float from = sim.Player.Position.X;
        Run(sim, 1f, Going());
        Assert.False(sim.Submerged);
        Assert.InRange(sim.Player.Position.X - from, 1.5f, 3f);
    }

    [Fact]
    public void YouGoWhereYouLook_AndUpAndDown_AndStayWhereYouStop()
    {
        GameSim sim = Under();
        Run(sim, 1f, Holding(Up));
        float y = sim.Player.Position.Y;
        Assert.InRange(y, Bottom + 1.2f, Bottom + 3f);
        Run(sim, 1f);
        float rest = sim.Player.Position.Y;
        Run(sim, 2f);
        Assert.Equal(rest, sim.Player.Position.Y, 2);

        Run(sim, 0.5f, Holding(Down));
        Assert.True(sim.Player.Position.Y < rest - 0.5f);
        sim.Step(PlayerCommand.Idle with { LookPitch = 1.2f }, Step);
        float low = sim.Player.Position.Y, x = sim.Player.Position.X;
        Run(sim, 1f, Going());
        Assert.True(sim.Player.Position.Y > low + 1f);
        Assert.InRange(sim.Player.Position.X - x, 0.3f, 1.5f);
    }

    [Fact]
    public void ALeapAtTheSurface_GetsYouOut_AndStandsYouUp()
    {
        GameSim sim = Under(yaw: West);
        Run(sim, 4f, Going(Up));
        Assert.True(sim.Player.Swimming, "Held against the edge, Jump alone should not have lifted them out.");
        Run(sim, 0.1f, Going());
        Run(sim, 0.1f, Going(Up));
        Run(sim, 1.5f, Going());
        Assert.False(sim.Player.Swimming);
        Assert.True(sim.Player.Grounded);
        Assert.True(sim.Player.Position.X < 6f);
        Assert.Equal(0f, sim.Player.Position.Y, 2);
        Assert.False(sim.Player.Crouched);
    }

    [Fact]
    public void ALadder_IsClimbedOutOfTheWater()
    {
        GameSim sim = Under(b => b.Ladder("way.out", "pool", new Vector2(6f, 4.5f), new Vector2(6f, 5.5f), Bottom, 0f, "ladder"), West);
        Assert.True(RunUntil(sim, () => sim.Player.Position.X < 5.6f && sim.Player.Grounded, 12f, Going()) > 0f, $"Stopped at {sim.Player.Position}.");
        Assert.Equal(0f, sim.Player.Position.Y, 2);
    }

    [Fact]
    public void WhereItIsShallow_YouStand_AndWade()
    {
        GameSim sim = Under(yaw: 180f);
        Run(sim, 2.5f, Holding(Up));
        Run(sim, 4f, Going());
        Assert.False(sim.Player.Swimming);
        Assert.True(sim.Player.Grounded && !sim.Player.Crouched);
        Assert.Equal(GameSim.WadingScale, sim.WadeScale);
        Assert.Equal(0.8f, sim.WaterDepth, 2);
    }

    [Fact]
    public void ABreathLastsFortySeconds_ThenItHurts_AndComesBackInTwo()
    {
        GameSim sim = Under();
        float spent = GameSim.AirFullSeconds - sim.BreathSeconds;
        float low = RunUntil(sim, () => sim.Messages.Contains("RUNNING OUT OF AIR"), 60f);
        Assert.Equal(GameSim.AirFullSeconds - GameSim.AirLowSeconds, low + spent, 0);
        Run(sim, GameSim.AirLowSeconds - 1f);
        Assert.Equal(100f, sim.Vitals.Health);
        Run(sim, 3f);
        Assert.InRange(sim.Vitals.Health, 60f, 90f);
        Assert.Equal(0f, sim.BreathSeconds);

        RunUntil(sim, () => !sim.Submerged, 5f, Holding(Up));
        float health = sim.Vitals.Health;
        Run(sim, GameSim.AirFullSeconds / GameSim.AirBackPerSecond + 0.2f, Holding(Up));
        Assert.Equal(GameSim.AirFullSeconds, sim.BreathSeconds);
        Assert.Equal(health,sim.Vitals.Health);
        Assert.Single(sim.Messages, "RUNNING OUT OF AIR");
    }

    [Fact]
    public void StayingDown_IsDrowning()
    {
        GameSim sim = Under();
        Assert.InRange(RunUntil(sim, () => sim.PlayerDead, 70f), 40f, 55f);
    }

    [Fact]
    public void AFloodedCorridor_LeadsToAPocketOfAir()
    {
        GameSim sim = Under();
        Assert.True(RunUntil(sim, () => sim.Player.Position.X > 38f, 30f, Going()) > 0f, $"Stopped at {sim.Player.Position}.");
        Assert.True(sim.Submerged);
        Assert.True(RunUntil(sim, () => !sim.Submerged, 5f, Holding(Up)) > 0f);
        Run(sim, 3f, Holding(Up));
        Assert.Equal(GameSim.AirFullSeconds, sim.BreathSeconds);
        Assert.InRange(sim.Player.Eye.Y, PocketSurface, PocketSurface + 0.3f);
    }

    [Fact]
    public void TheHarpoonGunComesToHand_AndWhatWasHeldComesBack()
    {
        GameSim sim = Start(Pool(), new Vector3(4f, 0f, 5f), East, gunAway: false);
        string before = sim.Weapons.Current!.Definition.Id;
        sim.TakeWeapon(Arsenal.HarpoonGun);
        Run(sim, 3f, Going());
        Assert.True(sim.Player.Swimming);
        Assert.Equal(Arsenal.HarpoonGun.Id, sim.Weapons.Current!.Definition.Id);

        // It fires there, and nothing else can be asked for.
        Clear(sim);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 0.1f, Holding(CommandButtons.Fire));
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        Run(sim, 1f);
        Assert.Equal(Arsenal.HarpoonGun.Id, sim.Weapons.Current!.Definition.Id);

        sim.Player.Place(sim.Level, new Vector3(3f, 0f, 5f), 0f);
        Run(sim, 4f);
        Assert.Equal(before, sim.Weapons.Current!.Definition.Id);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
    }

    [Fact]
    public void WithoutOne_BothHandsSwim_AndNothingFires()
    {
        GameSim sim = Under();
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Run(sim, 1f, Holding(CommandButtons.Fire));
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 1f);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        sim.Player.Place(sim.Level, new Vector3(3f, 0f, 5f), 0f);
        Run(sim, 1.5f);
        Assert.Equal(WeaponPhase.Ready, sim.Weapons.Phase);
    }

    [Fact]
    public void NobodySeesYouUnderTheWater_AndNoRoundReachesYou()
    {
        // He stands on the edge, looking straight down at where they are, and would shoot anybody he saw.
        GameSim sim = Start(
            Pool(b => b.Guard("above", "dock", new Vector3(5.5f, 0f, 5f), East, Soldier())), new Vector3(11f, Bottom, 5f), East, tuning: GuardTuning.Default);
        Run(sim, 8f);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
        Assert.Equal(100f, sim.Vitals.Health);

        // With their head out, he does.
        Run(sim, 2.5f, Holding(Up));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Mind != GuardMind.Post, 6f, Holding(Up)) > 0f);
    }

    [Fact]
    public void WaterBreaksAFall_AndADiveIsHeard()
    {
        GameSim sim = Start(
            Pool(b =>
            {
                b.Prop("board", "pool", new Vector3(6f, 9f, 4f), new Vector3(9f, 9.2f, 6f), "concrete_wall");
                b.Guard("listener", "dock", new Vector3(5f, 0f, 5f), West, Soldier());
            }),
            new Vector3(3f, 0f, 1f), East);
        sim.Player.Fly(sim.Level, new Vector3(5f, 9.3f, 4f));
        Run(sim, 0.5f);
        Assert.True(sim.Player.Grounded, $"Not on the board but at {sim.Player.Position}.");
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
        Assert.True(RunUntil(sim, () => sim.Player.Swimming, 4f, Going()) > 0f);
        Run(sim, 2f);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.WentIn);
        SimEvent splash = sim.Events.First(e => e.Kind == SimEventKind.WentIn);
        Assert.True(sim.Guards.All[0].Mind != GuardMind.Post, $"Notice {sim.Guards.All[0].Notice:0.00} of a splash at {splash.Position}, {splash.Amount:0.0} m/s, by a guard at {Body(sim, 0).Position}.");
    }

    [Fact]
    public void DownALadder_NobodyHearsYouGoIn()
    {
        GameSim sim = Start(
            Pool(b =>
            {
                b.Ladder("way.in", "pool", new Vector2(6f, 4.5f), new Vector2(6f, 5.5f), Bottom, 0f, "ladder");
                b.Guard("listener", "dock", new Vector3(2f, 0f, 2f), West, Soldier());
            }),
            new Vector3(5.4f, 0f, 5f), West);

        // Backwards onto the rungs, and down them.
        Run(sim, 8f, PlayerCommand.Idle with { Move = -Vector2.UnitY, Buttons = CommandButtons.Walk });
        Assert.True(sim.Player.Position.Y < Surface - 0.3f, $"Still at {sim.Player.Position}.");
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.WentIn);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void ARoundIntoThePool_SplashesAtItsSurface()
    {
        GameSim sim = Start(Pool(), new Vector3(4.5f, 0f, 5f), East, gunAway: false);
        sim.Step(PlayerCommand.Idle with { LookPitch = -0.6f }, Step);
        Run(sim, 0.1f, Holding(CommandButtons.Fire));
        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.Equal((int)SurfaceKind.Water, hit.Detail);
        Assert.Equal(Surface, hit.Position.Y, 2);

        // Where the round went in, and not over where it would have struck the bottom.
        Assert.InRange(hit.Position.X, 6.5f, 8f);
    }

    [Fact]
    public void TheFirstTwoActs_HaveNoSuchWater()
    {
        int levels = 0;
        foreach (Type type in typeof(HalcyonRig).Assembly.GetTypes().Where(type => type.Namespace == typeof(HalcyonRig).Namespace && type != typeof(ProvingBay)))
        {
            if (type.GetMethod("Build", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes) is MethodInfo build && build.ReturnType == typeof(LevelDef))
            {
                levels++;
                Assert.DoesNotContain(((LevelDef)build.Invoke(null, null)!).Rooms, room => room.WaterY is not null);
            }
        }

        Assert.True(levels >= 34,$"Only {levels} levels were looked at.");
    }
}
