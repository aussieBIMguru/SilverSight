using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// The rules BARRACKS brought (R13): a uniform that fools guards until you act like no soldier, darkness
/// under the open sky that hides you beyond about fifteen metres, men asleep, weapons left in a dead drop,
/// and the yard that lays open ground round buildings.
/// </summary>
public sealed class DisguiseTests
{
    private static readonly Vector3 GuardAt = new(5f, 0f, 5f);

    /// <summary>A lit hall with one man near its west end facing east, and the player's uniform on or off.</summary>
    private static GameSim World(bool uniform, GuardKind kind = GuardKind.Soldier, string[]? restricted = null)
    {
        Level level = Hall(b =>
        {
            b.Guard("watcher", "hall", GuardAt, -90f, new GuardDef(kind));
            b.Mission = new MissionDef("Test") { Restricted = restricted ?? [] };
        });
        GameSim sim = Start(level, new Vector3(35f, 0f, 5f));
        sim.Guards.WearsUniform = uniform;
        return sim;
    }

    private static PlayerSeen Standing(GameSim sim, float x, bool gunUp = false, bool crouched = false, float speed = 0f) =>
        PlayerAt(sim, new Vector3(x, 0f, 5f), gunUp: gunUp) with { Crouched = crouched, Speed = speed };

    [Fact]
    public void InAUniform_AManWalkingByIsNobody_AndWithoutOneHeIsSpotted()
    {
        GameSim plain = World(uniform: false);
        Assert.True(StepGuardsUntil(plain, Standing(plain, 15f), () => plain.Guards.All[0].HasSpotted, 6f) > 0f);

        GameSim dressed = World(uniform: true);
        Assert.True(dressed.Guards.Disguised);
        // At the player's ordinary pace, which is a run: the first build counted that against the coat,
        // and every guard Gavin came near saw through it.
        StepGuards(dressed, Standing(dressed, 15f, speed: SilverSight.Sim.Player.PlayerTuning.Default.RunSpeed), 12f);
        Assert.False(dressed.Guards.All[0].HasSpotted);
        Assert.InRange(dressed.Guards.All[0].Notice, 0f, 0.05f);
        Assert.Equal(0f, dressed.Guards.Doubt, 2);
    }

    [Theory]
    [InlineData("gun")]
    [InlineData("crouch")]
    [InlineData("restricted")]
    public void ActingLikeNoSoldier_HeLooksTwice_ThenSeesThroughIt_AndBehavingAgainCalmsHim(string how)
    {
        GameSim sim = World(uniform: true, restricted: how == "restricted" ? ["hall"] : null);
        PlayerSeen odd = Standing(sim, 15f, gunUp: how == "gun", crouched: how == "crouch");

        // He starts to wonder: the HUD's bar moves, but he isn't sure yet.
        StepGuards(sim, odd, 0.4f);
        float doubt = sim.Guards.Doubt;
        Assert.InRange(doubt, 0.05f, 0.95f);

        // Stop it, and it drains.
        if (how != "restricted")
        {
            StepGuards(sim, Standing(sim, 15f), 3f);
            Assert.True(sim.Guards.Doubt < doubt * 0.5f, $"{sim.Guards.Doubt} from {doubt}");
        }

        Assert.True(StepGuardsUntil(sim, odd, () => sim.Guards.All[0].HasSpotted, 12f) > 0f);
    }

    [Fact]
    public void StandingTooClose_TakesSeconds_AndAnOfficerSeesThroughItInHalfTheTime()
    {
        GameSim soldier = World(uniform: true), officer = World(uniform: true, GuardKind.Officer);
        float soldierTook = StepGuardsUntil(soldier, Standing(soldier, 7f), () => soldier.Guards.All[0].HasSpotted, 20f);
        float officerTook = StepGuardsUntil(officer, Standing(officer, 7f), () => officer.Guards.All[0].HasSpotted, 20f);

        Assert.InRange(soldierTook, GuardTuning.Default.DisguiseCloseSeconds * 0.8f, GuardTuning.Default.DisguiseCloseSeconds * 1.4f);
        Assert.InRange(officerTook, soldierTook * 0.35f, soldierTook * 0.7f);
    }

    [Fact]
    public void WithWeaponsAway_ABlowOfTheHand_DropsAManWhoTrustsTheCoat_AndNothingIsDrawn()
    {
        // Gavin, 23 Dec 2026: "how can you deal with him quietly if you're unarmed". In uniform the gun is
        // away, and drawing it is what gives you away; so the blow is struck with nothing in the hand.
        Level level = Hall(b => b.Guard("watcher", "hall", GuardAt, -90f, new GuardDef()));
        GameSim sim = Start(level, new Vector3(GuardAt.X + 1.2f, 0f, GuardAt.Z));
        sim.Devices.Give(ItemKind.Uniform, key: "coat");
        Run(sim, 0.2f);
        Assert.True(sim.Guards.Disguised);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);

        bool everUp = false;
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Melee }, Step);
        Assert.True(sim.Weapons.BareHanded);
        for (int i = 0; i < 45; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            everUp |= sim.Weapons.Phase is WeaponPhase.Ready or WeaponPhase.Raising or WeaponPhase.Firing;
        }

        Assert.True(Body(sim, 0).KnockedOut);
        Assert.True(Body(sim, 0).IsAlive);
        Assert.False(everUp);
        Assert.False(sim.Weapons.BareHanded);
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.False(sim.Guards.AlarmOn);
        Assert.True(sim.Guards.Disguised);
    }

    [Fact]
    public void TheHud_IsToldWhatIsGivingTheUniformAway()
    {
        GameSim sim = World(uniform: true, restricted: null);
        StepGuards(sim, Standing(sim, 15f), 0.1f);
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);

        StepGuards(sim, Standing(sim, 15f, gunUp: true), 0.1f);
        Assert.Equal(DisguiseFault.WeaponOut, sim.Guards.Fault);
        StepGuards(sim, Standing(sim, 15f, speed: 5.8f), 0.1f);
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);
        StepGuards(sim, Standing(sim, 15f, crouched: true), 0.1f);
        Assert.Equal(DisguiseFault.Crouching, sim.Guards.Fault);
        StepGuards(sim, Standing(sim, GuardAt.X + 1.5f), 0.1f);
        Assert.Equal(DisguiseFault.TooClose, sim.Guards.Fault);

        // Out of uniform there is nothing to give away.
        sim.Guards.WearsUniform = false;
        StepGuards(sim, Standing(sim, 15f, gunUp: true), 0.1f);
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);

        GameSim offLimits = World(uniform: true, restricted: ["hall"]);
        StepGuards(offLimits, Standing(offLimits, 15f), 0.1f);
        Assert.Equal(DisguiseFault.OffLimits, offLimits.Guards.Fault);
    }

    [Fact]
    public void TheAlarm_EndsTheDisguiseForGood()
    {
        GameSim sim = World(uniform: true);
        sim.Guards.RaiseAlarmAt(new Vector3(30f, 0f, 5f), 0, sim.Events);
        Assert.False(sim.Guards.Disguised);

        sim.Guards.StopAlarm(sim.Events);
        Assert.False(sim.Guards.Disguised);
        Assert.True(StepGuardsUntil(sim, Standing(sim, 15f), () => sim.Guards.All[0].HasSpotted, 6f) > 0f);
    }

    [Fact]
    public void PickingUpAUniform_PutsItOn_AndItCountsAsCarriedForAnObjective()
    {
        Level level = Hall(b =>
        {
            b.Item("camp.uniform", "hall", new Vector3(21f, 0f, 5f), ItemKind.Uniform);
            b.Weapon("drop", "hall", new Vector3(22.5f, 0f, 5f), "kolt_varga_74");
            b.Mission = new MissionDef("Test") { Objectives = [new ObjectiveDef("dress", ObjectiveKind.Collect, "Get a uniform") { Targets = ["camp.uniform"] }] };
        });
        GameSim sim = new(level, new Vector3(20f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Find("halden_s")!]);
        Assert.False(sim.Guards.Disguised);

        Assert.True(RunUntil(sim, () => sim.Devices.HasUniform, 3f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }) > 0f);
        Run(sim, 2 * Step);
        Assert.True(sim.Guards.Disguised);
        Assert.Contains("UNIFORM: YOU ARE DISGUISED", sim.Messages);
        Assert.Contains("PUT YOUR WEAPON AWAY", sim.Messages);
        Assert.Equal(SilverSight.Sim.Missions.ObjectiveState.Done, sim.Mission.StateOf("dress"));

        // A step further on, the dead drop: the rifle comes to hand.
        Assert.True(RunUntil(sim, () => sim.Weapons.Slots.Any(slot => slot.Definition.Id == "kolt_varga_74"), 3f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f) }) > 0f);
    }

    [Theory]
    [InlineData(true, 12f, true)]
    [InlineData(true, 20f, false)]
    [InlineData(false, 12f, false)]
    public void InTheDark_UnderTheSkyHeMakesYouOutAtFifteenMetres_AndIndoorsAtHalfThat(bool outdoors, float metres, bool seen)
    {
        LevelBuilder b = new("night");
        b.Box("hall", 0f, 0f, 40f, 10f, 0f, 4f, Look, room => room with { Ambient = Dark, OpenSky = outdoors });
        b.Guard("watcher", "hall", GuardAt, -90f, new GuardDef());
        GameSim sim = Start(TestLevels.Built(b), new Vector3(38f, 0f, 9f));

        StepGuards(sim, Standing(sim, GuardAt.X + metres), 20f);

        Assert.Equal(1f, sim.Guards.PlayerDarkness, 1);
        Assert.Equal(seen, sim.Guards.All[0].HasSpotted);
    }

    [Fact]
    public void AManAsleep_SeesNothing_AndAShotNearby_ABlow_OrTheAlarm_WakesHim()
    {
        GameSim World()
        {
            Level level = Hall(b => b.Guard("sleeper", "hall", GuardAt, -90f, new GuardDef(Asleep: true)));
            return Start(level, new Vector3(35f, 0f, 5f));
        }

        GameSim quiet = World();
        StepGuards(quiet, Standing(quiet, 8f, gunUp: true), 6f);
        Assert.True(quiet.Guards.All[0].Asleep);
        Assert.False(quiet.Guards.All[0].HasSpotted);
        Assert.Equal("down", Body(quiet, 0).ClipName);

        // A shot far down the hall doesn't reach him; one near does.
        quiet.Guards.OnNoise(new Vector3(39f, 0f, 5f), 0, 40f, gunshot: true);
        Assert.True(quiet.Guards.All[0].Asleep);
        quiet.Guards.OnNoise(new Vector3(15f, 0f, 5f), 0, 40f, gunshot: true);
        Assert.False(quiet.Guards.All[0].Asleep);
        Assert.True(quiet.Guards.All[0].Alert);

        GameSim rung = World();
        rung.Guards.RaiseAlarmAt(new Vector3(30f, 0f, 5f), 0, rung.Events);
        Assert.False(rung.Guards.All[0].Asleep);

        // Awake, he can see again.
        Assert.True(StepGuardsUntil(rung, Standing(rung, 12f), () => rung.Guards.All[0].HasSpotted, 6f) > 0f);
    }

    [Fact]
    public void TheYard_FillsTheGroundRoundABuilding_JoinsItUp_AndDrawsFencesAsRails()
    {
        LevelBuilder b = new("yard");
        Yard yard = new(b, "ground", 0f, 0f, 40f, 30f, 0f, 3f, Look, room => room with { Ambient = Lit }) { FenceTexture = "fence_wire", EdgeTexture = "treeline" };
        yard.Solid("hut", 10f, 10f, 18f, 16f, "timber_wall");
        yard.Fence("wire", 26f, 0f, 26f, 22f);
        yard.Build();
        b.Pad("start", yard.At(2f, 2f), new Vector3(2f, 0f, 2f), 0f);
        Level level = TestLevels.Built(b);

        Assert.Empty(b.Problems);
        Assert.Empty(level.Problems);
        Assert.InRange(yard.Count, 4, 12);
        Assert.Equal(string.Empty, yard.At(14f, 13f));
        Assert.NotEqual(string.Empty, yard.At(30f, 5f));
        Assert.Equal(string.Empty, yard.Holding(8f, 8f, 12f, 12f));

        // Every piece of ground can be walked to from the first: round the hut, and round the end of the wire.
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, "start"));

        // Through the wire you can see and be seen; through the hut you can't.
        int west = level.FindRoom(new Vector3(24f, 1f, 5f));
        Assert.True(level.HasLineOfSight(null, new Vector3(24f, 1.6f, 5f), new Vector3(30f, 1.6f, 5f), west));
        Assert.False(level.HasLineOfSight(null, new Vector3(6f, 1.6f, 13f), new Vector3(22f, 1.6f, 13f), level.FindRoom(new Vector3(6f, 1f, 13f))));

        // The ground beside the hut wears the hut's boards; the land's edge is trees.
        RoomDef beside = level.Def.Rooms.Single(room => room.Id == yard.At(14f, 8f));
        Assert.Contains("timber_wall", beside.EdgeTextures);
        Assert.Contains(level.Def.Rooms, room => room.EdgeTextures.Contains("treeline"));
        Assert.Contains(level.Def.Portals, portal => portal.Fence);
        Assert.All(level.Def.Rooms, room => Assert.Equal("fence_wire", room.RailTexture));

        // Nobody walks through the wire: the way from one side to the other is round its end.
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        Assert.True(planner.Plan(new Vector3(24f, 0f, 5f), west, new Vector3(30f, 0f, 5f), level.FindRoom(new Vector3(30f, 1f, 5f)), path));
        float walked = Vector3.Distance(new Vector3(24f, 0f, 5f), path.Point(0));
        for (int i = 1; i < path.Count; i++)
        {
            walked += Vector3.Distance(path.Point(i - 1), path.Point(i));
        }

        Assert.True(walked > 30f, $"The way through was {walked} m: straight through the wire.");
    }
}