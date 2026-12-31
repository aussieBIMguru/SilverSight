using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Helicopters that bring men, and the launcher that brings one down (R48).</summary>
public sealed class HelicopterTests
{
    private const int Wave = 5;
    private const float HoverY = 12f;

    /// <summary>Open ground, 80 m by 40, a helicopter that hovers over its middle, and one objective: to bring it down.</summary>
    private static Level Field(int men = 2, int gunners = 0)
    {
        LevelBuilder b = new("heli-field");
        b.Box("start", 0f, 0f, 10f, 40f, 0f, 4f, Look, r => r with { Ambient = Lit, OpenSky = true });
        b.Box("field", 10f, 0f, 80f, 40f, 0f, 4f, Look, r => r with { Ambient = Lit, OpenSky = true });
        b.Link("start", "field");
        b.Scenery("heli.body", "field", new Vector3(38.5f, HoverY, 17f), new Vector3(41.5f, HoverY + 2f, 23f), "steel");
        b.Scenery("heli.boom", "field", new Vector3(39.8f, HoverY + 1f, 23f), new Vector3(40.2f, HoverY + 1.4f, 28f), "steel");
        b.Scenery("wreck.body", "field", new Vector3(58f, 0f, 33f), new Vector3(62f, 1.6f, 39f), "steel");
        b.Pad("land", "field", new Vector3(40f, 0f, 20f), 90f);
        for (int i = 0; i < men; i++)
        {
            b.Guard($"rope.{i}", "field", new Vector3(76f, 0f, 30f + i), 90f, new GuardDef(GuardKind.Soldier, Wave: Wave, Hidden: true));
        }

        b.Mission = new MissionDef("Test")
        {
            Objectives =
            [
                new ObjectiveDef("go", ObjectiveKind.Reach, "Go") { Targets = ["field"] },
                new ObjectiveDef("down", ObjectiveKind.Destroy, "Bring it down") { Targets = ["one"] },
            ],
            Drops = [new DropDef(Wave, [new DropLine("land", HoverY) { From = "heli.body" }]) { Helicopter = "one" }],
        };
        LevelDef def = b.Build() with
        {
            Helicopters =
            [
                new HelicopterDef("one", "heli.", "heli.body")
                {
                    After = "go", AfterSeconds = 1f, From = new Vector3(0f, 25f, -90f), Away = new Vector3(0f, 25f, 90f),
                    FlySeconds = 4f, HoverSeconds = 3f, CrashAt = new Vector3(60f, 0f, 36f), Wreck = "wreck.", Gunners = gunners, Round = new Vector3(40f, 0f, 20f),
                },
            ],
        };
        Assert.Empty(b.Problems);
        return Level.Build(def);
    }

    private static GameSim Begun(int men = 2, int gunners = 0)
    {
        GameSim sim = new(Field(men, gunners), new Vector3(16f, 0f, 20f), -90f * MathF.PI / 180f, loadout: [Arsenal.Launcher, Arsenal.Krieg], guardTuning: Quiet);
        Run(sim, 1f);
        return sim;
    }

    private static bool Gone(GameSim sim, string prop) =>
        sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == prop)];

    /// <summary>Points the player at a place and presses the trigger once.</summary>
    private static void FireAt(GameSim sim, Vector3 at)
    {
        Vector3 to = Vector3.Normalize(at - sim.Player.Eye);
        float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
        sim.Step(new PlayerCommand(Vector2.Zero, yaw, MathF.Asin(to.Y) - sim.Player.Pitch, CommandButtons.None), Step);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    [Fact]
    public void ItComes_ItsMenGoDown_AndOnlyThenDoesItLeave()
    {
        GameSim sim = Begun();
        Assert.True(Gone(sim, "heli.body"));
        Assert.InRange(RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Coming, 3f), 0f, 1.5f);
        Assert.False(Gone(sim, "heli.body"));
        Assert.True(Vector3.Distance(sim.HelicopterAt(0), new Vector3(40f, HoverY + 1f, 20f)) > 60f);
        Assert.Equal(0, sim.DropsBegun);
        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Hovering, 6f);
        Assert.True(Vector3.Distance(sim.HelicopterAt(0), new Vector3(40f, HoverY + 1f, 20f)) < 1f);

        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Leaving, 20f);
        Assert.Equal(1, sim.DropsBegun);
        Assert.All(sim.Guards.All, guard => Assert.False(guard.Drop is DropStage.Above or DropStage.Sliding));
        Assert.All(new[] { 0, 1 }, g => Assert.True(Body(sim, g).IsAlive && !Body(sim, g).Absent));
        Run(sim, 0.1f);
        Assert.Empty(sim.DropRopes);

        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Left, 6f);
        Assert.True(Gone(sim, "heli.body"));
        Assert.True(Gone(sim, "wreck.body"));
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("down"));
    }

    [Fact]
    public void ARocketBringsItDown_WithWhoeverIsOnTheRope()
    {
        GameSim sim = Begun();
        RunUntil(sim, () => sim.Guards.All[0].Drop == DropStage.Sliding, 12f);
        FireAt(sim, sim.HelicopterAt(0));
        Assert.Equal(1, sim.RocketsFired);
        Assert.InRange(RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Falling, 3f), 0.3f, 1.5f);
        Run(sim, 0.1f);
        Assert.Equal(1, sim.HelicoptersDowned);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("down"));
        Assert.All(new[] { 0, 1 }, g => Assert.False(Body(sim, g).IsAlive));

        int blasts = sim.Explosions;
        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Down, 5f);
        Assert.Equal(blasts + 1, sim.Explosions);
        Assert.True(Gone(sim, "heli.body"));
        Assert.False(Gone(sim, "wreck.body"));
    }

    /// <summary>A field with nobody on the ropes and one that has come round to fight.</summary>
    private static GameSim Fighting(int gunners = 2)
    {
        GameSim sim = Begun(men: 0, gunners: gunners);
        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Attacking, 20f);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        for (float t = 0f; t < 8f; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        return sim;
    }

    private static PlayerCommand Towards(GameSim sim, Vector3 at, CommandButtons hold)
    {
        Vector3 to = Vector3.Normalize(at - sim.ViewEye), aim = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
        return new PlayerCommand(Vector2.Zero, Math.Clamp(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - MathF.Atan2(-aim.X, -aim.Z), MathF.Tau), -0.3f, 0.3f), Math.Clamp(MathF.Asin(to.Y) - MathF.Asin(aim.Y), -0.3f, 0.3f), hold);
    }

    /// <summary>Fires the rifle at a part of it until something is so.</summary>
    private static void ShootAt(GameSim sim, Vector3 part, Func<bool> until)
    {
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        for (float t = 0f; t < 15f && !until(); t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(Towards(sim, sim.HelicopterPoint(0, part), (int)(t * 60f) % 12 < 2 ? CommandButtons.Fire : CommandButtons.None), Step);
        }
    }

    [Fact]
    public void WithGunners_ItStaysSideOn_NearThePlayer_AndHurtsThem()
    {
        GameSim sim = Fighting();
        Vector3 to = Vector3.Normalize((sim.Player.Position - sim.HelicopterAt(0)) with { Y = 0f });
        Vector3 door = Vector3.Normalize((sim.HelicopterPoint(0, -Vector3.UnitX) - sim.HelicopterAt(0)) with { Y = 0f });
        Assert.True(Vector3.Dot(to, door) > 0.85f, $"Its door faces {door}, and the player is towards {to}.");
        Assert.InRange(Vector2.Distance(new(sim.HelicopterAt(0).X, sim.HelicopterAt(0).Z), new(sim.Player.Position.X, sim.Player.Position.Z)), 12f, 30f);
        Assert.True(sim.CrewOf(0)!.Shots >= GameSim.DoorGunBurst);
        float before = sim.Vitals.Health;
        RunUntil(sim, () => sim.Vitals.Health < before - 1f, 25f);
        Assert.True(sim.Vitals.Health < before - 1f);
    }

    [Fact]
    public void ThePilotShot_BringsItDown()
    {
        GameSim sim = Fighting();
        ShootAt(sim, GameSim.PilotSeat, () => sim.HelicopterDoing(0) == HelicopterStage.Falling);
        Assert.False(sim.CrewOf(0)!.PilotUp);
        Assert.Equal(1, sim.HelicoptersDowned);
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("down"));
    }

    [Fact]
    public void TheGunnerShot_StopsItsGun_UntilAnotherTakesIt_AndTheLastOneWantedNeverGoes()
    {
        GameSim sim = Fighting(gunners: 2);
        ShootAt(sim, GameSim.GunnerPlace, () => !sim.CrewOf(0)!.GunnerUp);
        Assert.False(sim.CrewOf(0)!.GunnerUp);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        int shots = sim.CrewOf(0)!.Shots;
        Run(sim, GameSim.GunnerReliefSeconds - 1f);
        Assert.Equal(shots, sim.CrewOf(0)!.Shots);
        RunUntil(sim, () => sim.CrewOf(0)!.GunnerUp, 3f);
        Assert.True(sim.CrewOf(0)!.GunnerUp);
        ShootAt(sim, GameSim.GunnerPlace, () => !sim.CrewOf(0)!.GunnerUp);

        // Its last man: but the mission wants one brought down, and this is the only one there is.
        Run(sim, 2f);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        RunUntil(sim, () => sim.CrewOf(0)!.GunnerUp, GameSim.GunnerReliefSeconds + 1f);
        Assert.True(sim.CrewOf(0)!.GunnerUp);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("down"));
    }

    [Theory]
    [InlineData(1f, 0f, 0f, false)]
    [InlineData(-1f, 0f, 0f, true)]
    [InlineData(0f, -1f, 0f, false)]
    [InlineData(0f, 0f, 1f, false)]
    public void ThePilotIsShotThroughHisWindow_NotThroughTheHull(float x, float y, float z, bool hurt)
    {
        // From eight metres off on that side of it, straight at him.
        GameSim sim = Fighting();
        Vector3 seat = sim.HelicopterPoint(0, GameSim.PilotSeat), from = sim.HelicopterPoint(0, GameSim.PilotSeat + new Vector3(x, y, z) * 8f);
        float reach = 20f;
        for (int i = 0; i < 2; i++)
        {
            Assert.True(sim.StrikeHelicopter(from, Vector3.Normalize(seat - from), 60f, ref reach));
            reach = 20f;
        }

        Assert.Equal(hurt, sim.HelicopterDoing(0) == HelicopterStage.Falling);
    }

    [Fact]
    public void ABulletInTheHull_DoesNothing()
    {
        GameSim sim = Fighting();
        ShootAt(sim, new Vector3(0f, 0.5f, 2f), static () => false);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        Assert.True(sim.CrewOf(0)!.PilotUp && sim.CrewOf(0)!.GunnerUp);
    }

    [Theory]
    [InlineData(3.5f, true)]
    [InlineData(7f, false)]
    public void CloseTo_ItsNoseInTheSightWillDo_ButNotTheSkyAheadOfIt(float ahead, bool locks)
    {
        GameSim sim = Fighting();
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 1.2f);
        for (float t = 0f; t < GameSim.LockSeconds + 1.2f; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(Towards(sim, sim.HelicopterPoint(0, new Vector3(0f, 0f, -ahead)), CommandButtons.Aim), Step);
        }

        Assert.Equal(locks, sim.Locked);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldInTheSightLongEnough_TheRocketFollowsIt_AndNotOtherwise(bool holds)
    {
        GameSim sim = Fighting();
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 1.2f);
        float wanted = holds ? GameSim.LockSeconds + 1.2f : 0.5f;
        for (float t = 0f; t < wanted; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(Towards(sim, sim.HelicopterAt(0), CommandButtons.Aim), Step);
        }

        Assert.Equal(holds, sim.Locked);

        // Then loosed well off to one side of it: only a rocket that follows gets there.
        for (int i = 0; i < 6; i++)
        {
            sim.Step(new PlayerCommand(Vector2.Zero, 0.12f, 0f, CommandButtons.Aim), Step);
        }

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.Fire }, Step);
        Assert.Equal(1, sim.RocketsFired);
        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Falling, 6f);
        Assert.Equal(holds ? 1 : 0, sim.HelicoptersDowned);
    }
    [Fact]
    public void ARocketThatMisses_FliesOutOfTheLevel_AndOneAtAWallGoesOffThere()
    {
        GameSim sim = Begun();
        FireAt(sim, sim.Player.Eye + new Vector3(0f, 10f, 0.5f));
        Assert.Single(sim.Thrown);
        Run(sim, GameSim.RocketSeconds + 0.5f);
        Assert.Empty(sim.Thrown);
        Assert.Equal(0, sim.Explosions);

        GameSim wall = Begun();
        FireAt(wall, new Vector3(16f, 1f, 0f));
        Run(wall, 1.5f);
        Assert.Empty(wall.Thrown);
        Assert.Equal(1, wall.Explosions);
    }
}
