using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What SURFACE brought (R56): fuel tanks, ice, men on snowmobiles, a start on a rope, relays in any order and a door that is held out for.</summary>
public sealed class SurfaceRulesTests
{
    private const float HoverY = 12f;

    /// <summary>Open snow, 100 m by 80, with two relays on its west side, a hut behind a door to the north, a helicopter over it and a way for a snowmobile.</summary>
    private static Level Field(HelicopterDef? helicopter = null, SledDef? sled = null, MissionDef? mission = null, bool wall = false, Action<LevelBuilder>? more = null)
    {
        LevelBuilder b = new("snow-field");
        b.Box("field", 0f, 0f, 100f, 80f, 0f, 4f, Look, r => r with { Ambient = Lit, OpenSky = true });
        b.Box("hut", 45f, -10f, 55f, -0.3f, 0f, 4f, Look, r => r with { Ambient = Lit });
        b.Doorway("field", "hut", new Vector2(50f, -0.15f), 1.6f, 2.2f, Look, new DoorDef(DoorKind.Slide, "door_wood", Locked: true));
        b.Scenery("heli.body", "field", new Vector3(48.5f, HoverY, 37f), new Vector3(51.5f, HoverY + 2f, 43f), "steel");
        b.Shifts("ice.1.slab", "field", new Vector3(68f, 0f, 38f), new Vector3(72f, 0.1f, 42f), "steel", 2f, 0f, solid: false);
        b.Scenery("ice.2.slab", "field", new Vector3(18f, 0f, 38f), new Vector3(22f, 0.1f, 42f), "steel");
        more?.Invoke(b);
        if (wall)
        {
            b.Prop("wall", "field", new Vector3(60f, 0f, 10f), new Vector3(62f, 2f, 70f), "steel");
        }

        for (int i = 0; i < 2; i++)
        {
            b.Device(new DeviceDef
            {
                Id = $"relay.{i + 1}", Room = "field", Position = new Vector3(0.1f, 1.3f, 20f + i * 10f), Kind = DeviceKind.Recorder, UseSeconds = 1f, Armoured = true, Needed = true,
                Says = new DeviceWords("HACK THE RELAY", "HACKED", "RELAY HACKED"), Set = "relays", LastSays = new DeviceWords("INSTALL THE QUILLWORM", "INSTALLED", "THE WORM IS IN"), LastUseSeconds = 2f,
            });
        }

        b.Guard("driver", "field", new Vector3(95f, 0f, 75f), 90f, new GuardDef(GuardKind.Soldier, Wave: 5, Hidden: true));
        b.Guard("passenger", "field", new Vector3(94f, 0f, 75f), 90f, new GuardDef(GuardKind.Soldier, Wave: 5, Hidden: true));
        b.Mission = mission ?? new MissionDef("Test")
        {
            Objectives = [new ObjectiveDef("relays", ObjectiveKind.Use, "Hack them") { Targets = ["relay.1", "relay.2"] }, new ObjectiveDef("down", ObjectiveKind.Destroy, "Bring it down") { Targets = ["one"], After = "relays", AfterCount = 1 }],
        };
        LevelDef def = b.Build() with { Helicopters = helicopter is null ? [] : [helicopter], Sleds = sled is null ? [] : [sled] };
        Assert.Empty(b.Problems);
        return Level.Build(def);
    }

    private static HelicopterDef Boss(string from = "agent", float pilotMark = 0f) => new("one", "heli.", "heli.body")
    {
        After = "relays", AfterCount = 1, From = new Vector3(0f, 25f, -90f), Away = new Vector3(0f, 25f, 90f), FlySeconds = 3f, HoverSeconds = 1f, CrashAt = new Vector3(60f, 0f, 36f),
        Gunners = 2, FightsFrom = from, TankHealth = 200f, PilotMark = pilotMark, Round = new Vector3(50f, 0f, 40f),
        Ice = [new IceSiteDef("ice.1.", new Vector3(70f, 0f, 40f)), new IceSiteDef("ice.2.", new Vector3(20f, 0f, 40f))],
    };

    private static SledDef Sled(float health = 300f, bool passenger = true) => new("sled", "driver", [new(30f, 20f), new(70f, 20f), new(75f, 40f), new(70f, 60f), new(30f, 60f), new(25f, 40f)])
    {
        Passenger = passenger ? "passenger" : null, Enters = [new(2f, 4f), new(15f, 12f)], After = "relays", AfterCount = 1, Health = health,
    };

    private static GameSim At(Level level, Vector3 at, float yaw = 0f, string clearance = "agent", GuardTuning? tuning = null) =>
        new(level, at, yaw * MathF.PI / 180f, loadout: [Arsenal.Krieg], guardTuning: tuning ?? Quiet, difficulty: Difficulty.All.Single(one => string.Equals(one.Name, clearance, StringComparison.OrdinalIgnoreCase)));

    private static void Work(GameSim sim, string device) => sim.Devices.Status[Enumerable.Range(0, sim.Level.Def.Devices.Count).Single(i => sim.Level.Def.Devices[i].Id == device)].Opened = true;

    private static void RunHealed(GameSim sim, Func<bool> until, float atMost)
    {
        for (float t = 0f; t < atMost && !until(); t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    private static GameSim Fighting(float pilotMark = 0f)
    {
        GameSim sim = At(Field(Boss(pilotMark: pilotMark)), new Vector3(30f, 0f, 40f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Attacking, 10f);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        return sim;
    }

    private static bool Hit(GameSim sim, Vector3 part, Vector3 from, float damage)
    {
        Vector3 to = sim.HelicopterPoint(0, part), at = sim.HelicopterPoint(0, part + from);
        float reach = 30f;
        return sim.StrikeHelicopter(at, Vector3.Normalize(to - at), damage, ref reach);
    }

    [Fact]
    public void ItsObjective_IsGivenAfterOneOfTwo_AndSoIsTheHelicopterCalled()
    {
        GameSim sim = At(Field(Boss()), new Vector3(30f, 0f, 40f));
        Run(sim, 2f);
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("down"));
        Assert.Equal(HelicopterStage.Waiting, sim.HelicopterDoing(0));
        Work(sim, "relay.2");
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("down"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("relays"));
        Assert.Equal(HelicopterStage.Coming, sim.HelicopterDoing(0));
    }

    /// <summary>Men sent for after the first of two are sent for after the first, whichever it is, and not before (ReinforcementsDef.AfterCount).</summary>
    [Theory]
    [InlineData(1, "relay.2", true)]
    [InlineData(0, "relay.2", false)]
    public void MenAreSentFor_AfterSoManyOfThem(int count, string first, bool come)
    {
        // Behind a wall: nobody is sent from where the player would see them appear.
        Level level = Field(wall: true, mission: new MissionDef("Test")
        {
            Objectives = [new ObjectiveDef("relays", ObjectiveKind.Use, "Hack them") { Targets = ["relay.1", "relay.2"] }],
            Reinforcements = [new ReinforcementsDef("relays", [5]) { AfterCount = count, FirstSeconds = 0.5f, EverySeconds = 1f, NearestMetres = 5f, FurthestMetres = 150f, MostUp = 4 }],
        });
        GameSim sim = At(level, new Vector3(30f, 0f, 40f), yaw: 90f);
        Run(sim, 2f);
        Assert.Equal(0, sim.ReinforcementsSent);
        Work(sim, first);
        Run(sim, 2f);
        Assert.Equal(come, sim.ReinforcementsSent > 0);
        Work(sim, "relay.1");
        Run(sim, 2f);
        Assert.True(sim.ReinforcementsSent > 0);
    }

    [Theory]
    [InlineData("agent", HelicopterStage.Leaving)]
    [InlineData("covert", HelicopterStage.Attacking)]
    public void BelowTheClearanceItFightsAt_ItOnlyBringsItsMen(string clearance, HelicopterStage then)
    {
        GameSim sim = At(Field(Boss(from: "covert")), new Vector3(30f, 0f, 40f), clearance: clearance);
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.HelicopterDoing(0) is HelicopterStage.Leaving or HelicopterStage.Attacking, 10f);
        Assert.Equal(then, sim.HelicopterDoing(0));
        Assert.Equal(then == HelicopterStage.Attacking, sim.HasTanks(0));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void EitherTank_BringsItDown_AndBothShareWhatTheyCanTake(float side)
    {
        GameSim sim = Fighting();
        Vector3 tank = GameSim.TankPlace with { X = GameSim.TankPlace.X * side };
        Assert.True(Hit(sim, tank, new Vector3(side * 8f, 0f, 0f), 60f));
        Assert.False(sim.TankBurns(0));
        Assert.True(Hit(sim, tank with { X = -tank.X }, new Vector3(-side * 8f, 0f, 0f), 60f));
        Assert.True(sim.TankBurns(0));
        Assert.Equal(-side, sim.CrewOf(0)!.TankHit);
        Assert.Equal(HelicopterStage.Attacking, sim.HelicopterDoing(0));
        Assert.True(Hit(sim, tank, new Vector3(side * 8f, 0f, 0f), 90f));
        Assert.Equal(HelicopterStage.Falling, sim.HelicopterDoing(0));
    }

    [Theory]
    [InlineData(0.22f, false)]
    [InlineData(0f, true)]
    public void ItsPilot_CanBeATighterShotThanUsual(float mark, bool found)
    {
        // A third of a metre over his head and shoulders.
        GameSim sim = Fighting(mark);
        Hit(sim, GameSim.PilotSeat + new Vector3(0f, 0.32f, 0f), new Vector3(-8f, 0f, 0f), 200f);
        Assert.Equal(!found, sim.CrewOf(0)!.PilotUp);
    }

    [Fact]
    public void BroughtDown_ItGoesThroughTheIceAwayFromThePlayer_SinksAndBlowsUpUnderIt()
    {
        GameSim sim = Fighting();
        int First(string id) => Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == id);
        Assert.True(sim.State.PropGone[First("ice.1.slab")]);
        sim.Events.Clear();
        Hit(sim, GameSim.TankPlace, new Vector3(8f, 0f, 0f), 500f);

        // The nearer hole is ten metres from the player: it goes for the other.
        RunHealed(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Sinking, 8f);
        Assert.Equal(HelicopterStage.Sinking, sim.HelicopterDoing(0));
        Assert.Equal(new Vector3(70f, 0f, 40f), sim.HelicopterCrash(0));
        Assert.False(sim.State.PropGone[First("ice.1.slab")]);
        Assert.True(sim.State.PropGone[First("ice.2.slab")]);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("down"));
        Assert.Single(sim.Events, one => one.Kind == SimEventKind.IceBroken);

        float before = sim.HelicopterAt(0).Y;
        RunHealed(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Down, GameSim.SinkSeconds + GameSim.GeyserAfterSeconds + 1f);
        Assert.Equal(HelicopterStage.Down, sim.HelicopterDoing(0));
        Assert.True(sim.HelicopterAt(0).Y < before - 5f);
        Assert.True(sim.State.PropGone[First("heli.body")]);
        Assert.Single(sim.Events, one => one.Kind == SimEventKind.Geyser);

        // And a grenade beside the hole doesn't take the hole away.
        sim.Explode(new Vector3(70f, 0.5f, 43f), 5.5f, 150f);
        Assert.False(sim.State.PropGone[First("ice.1.slab")]);
    }

    /// <summary>What is left of a snowmobile goes down with the ice it lies on, and isn't left standing on the water.</summary>
    [Fact]
    public void AWreckOnTheIce_GoesDownWithIt()
    {
        SledDef sled = Sled() with { Way = [new(30f, 20f), new(70f, 20f), new(70f, 40f), new(70f, 60f), new(30f, 60f), new(25f, 40f)] };
        GameSim sim = At(Field(Boss(), sled), new Vector3(30f, 0f, 40f));
        Work(sim, "relay.1");
        RunHealed(sim, () => Vector3.Distance(sim.SledAt(0).At, new Vector3(70f, 0f, 40f)) < 2f, 30f);
        sim.Explode(sim.SledAt(0).At + Vector3.UnitY * 0.5f, 3f, 900f);
        Assert.Equal(SledStage.Wrecked, sim.SledAt(0).Stage);
        RunHealed(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Attacking, 10f);
        Hit(sim, GameSim.TankPlace, new Vector3(8f, 0f, 0f), 500f);
        RunHealed(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Sinking, 8f);
        Assert.Equal(new Vector3(70f, 0f, 40f), sim.HelicopterCrash(0));
        Assert.Equal(SledStage.Gone, sim.SledAt(0).Stage);
    }

    [Fact]
    public void WhoeverIsWhereItLands_IsHurt_AndPutClearOfTheHole()
    {
        GameSim sim = Fighting();
        Hit(sim, GameSim.TankPlace, new Vector3(8f, 0f, 0f), 500f);
        sim.Player.Place(sim.Level, new Vector3(68.5f, 0f, 40f), 0f);
        float health = 0f;
        RunHealed(sim, () => { health = sim.Vitals.Health; return sim.HelicopterDoing(0) == HelicopterStage.Sinking; }, 8f);
        Assert.True(sim.Vitals.Health < 90f);
        Assert.True(Vector3.Distance(sim.Player.Position, sim.HelicopterCrash(0)) >= 5f, $"{sim.Player.Position}");
    }

    [Fact]
    public void ASnowmobile_ComesInAndGoesRound_WithItsMenInTheirSeats()
    {
        GameSim sim = At(Field(sled: Sled()), new Vector3(50f, 0f, 40f), tuning: GuardTuning.Default);
        Run(sim, 1f);
        Assert.Equal(SledStage.Waiting, sim.SledAt(0).Stage);
        Assert.True(Body(sim, 0).Absent && Body(sim, 1).Absent);
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).Stage == SledStage.Running, 1f);
        Vector3 least = new(1000f), most = new(-1000f);
        int fired = 0;
        for (float t = 0f; t < 40f; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            SledSeen sled = sim.SledAt(0);
            Assert.Equal(SledStage.Running, sled.Stage);
            Assert.True(Vector3.Distance(Body(sim, 0).Position, sled.At) < 1f);
            Assert.True(Vector3.Distance(Body(sim, 1).Position, sled.At) < 1.3f);
            least = Vector3.Min(least, sled.At);
            most = Vector3.Max(most, sled.At);
            fired += sim.Events.Count(one => one.Kind == SimEventKind.GuardFired);
        }

        Assert.True(most.X > 70f && least.X < 5f && most.Z > 58f, $"{least} to {most}");
        GuardState back = sim.Guards.All[1];
        Assert.True(fired > 10, $"The man on the back fired {fired} rounds: {back.Mind}, sees {back.SeesPlayer}, delay {back.ReactionDelay}, reload {back.ReloadLeft}, pause {back.PauseLeft}, armed {back.Armed}, turn {Body(sim, 1).Yaw - sim.SledAt(0).Yaw}.");
    }

    [Fact]
    public void WithItsDriverShot_ItGoesStraightOn_IntoWhateverIsThere()
    {
        GameSim sim = At(Field(sled: Sled(), wall: true), new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 40f, 12f);
        SledSeen then = sim.SledAt(0);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        RunHealed(sim, () => sim.SledAt(0).Stage == SledStage.Riderless, 1f);
        Assert.Equal(SledStage.Riderless, sim.SledAt(0).Stage);
        RunHealed(sim, () => sim.SledAt(0).Stage == SledStage.Wrecked, 8f);
        Assert.Equal(SledStage.Wrecked, sim.SledAt(0).Stage);
        Assert.InRange(sim.SledAt(0).At.X, 55f, 60f);
        Assert.InRange(MathF.Abs(sim.SledAt(0).Yaw - then.Yaw), 0f, 0.15f);

        // The man on the back goes with it, and the driver is left where he fell off.
        Assert.True(Body(sim, 1).IsDown);
        Run(sim, 2f);
        Assert.InRange(Body(sim, 0).Position.X, then.At.X - 1f, then.At.X + 8f);
        Assert.InRange(Body(sim, 0).Position.Y, -0.01f, 0.01f);
    }

    [Fact]
    public void WithNothingInTheWay_ItCrashesAtTheEdge()
    {
        GameSim sim = At(Field(sled: Sled()), new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 45f, 12f);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        RunHealed(sim, () => sim.SledAt(0).Stage == SledStage.Wrecked, 13f);
        Assert.Equal(SledStage.Wrecked, sim.SledAt(0).Stage);
        Vector3 at = sim.SledAt(0).At;
        Assert.True(at.X > 96f || at.Z is < 4f or > 76f, $"It stopped at {at}.");
    }

    [Fact]
    public void WithTheManOnTheBackShot_TheDriverMakesOff()
    {
        GameSim sim = At(Field(sled: Sled()), new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 40f, 12f);
        sim.Figures.Hurt(sim.Guards.All[1].Figure, 500f, sim.Seconds, sim.Events);
        RunHealed(sim, () => sim.SledAt(0).Stage == SledStage.Gone, 30f);
        Assert.Equal(SledStage.Gone, sim.SledAt(0).Stage);
        Assert.True(Body(sim, 0).Absent);
        Assert.True(sim.SledAt(0).At.X < 5f);
    }

    /// <summary>Shot before the machine had reached its round, the man on the back sent it to the start of the round in one step.</summary>
    [Fact]
    public void WithTheManOnTheBackShotOnTheWayIn_ItNeverJumps_AndStillMakesOff()
    {
        GameSim sim = At(Field(sled: Sled()), new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 6f, 12f);
        Assert.True(sim.SledAt(0).At.X < 12f);
        sim.Figures.Hurt(sim.Guards.All[1].Figure, 500f, sim.Seconds, sim.Events);
        for (float t = 0f; t < 45f && sim.SledAt(0).Stage != SledStage.Gone; t += Step)
        {
            Vector3 was = sim.SledAt(0).At;
            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(Vector3.Distance(was, sim.SledAt(0).At) < 1f, $"From {was} to {sim.SledAt(0).At} in a step.");
        }

        Assert.Equal(SledStage.Gone, sim.SledAt(0).Stage);
    }

    /// <summary>Nothing a level file can say about one stops the game: a round of no places is a machine that never comes, and the level check says so.</summary>
    [Fact]
    public void ASnowmobileWithNowhereToGo_NeverComes_AndIsReported()
    {
        Level level = Field(sled: Sled() with { Way = [], Enters = [] });
        GameSim sim = At(level, new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        Run(sim, 1f);
        Assert.Equal(SledStage.Gone, sim.SledAt(0).Stage);
        string[] said = [.. LevelCheck.Problems(level.Def).Select(problem => problem.Text)];
        Assert.Contains(said, text => text.Contains("three places", StringComparison.Ordinal));
        Assert.Contains(said, text => text.Contains("no way in", StringComparison.Ordinal));
    }

    [Fact]
    public void EnoughRoundsInTheMachine_StopIt_WithWhoeverIsOnIt()
    {
        GameSim sim = At(Field(sled: Sled(health: 60f)), new Vector3(50f, 0f, 40f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 30f, 12f);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        for (float t = 0f; t < 20f && sim.SledAt(0).Stage == SledStage.Running; t += Step)
        {
            sim.Vitals.Heal(100f);
            SledSeen sled = sim.SledAt(0);
            Vector3 aim = sled.At + new Vector3(-MathF.Sin(sled.Yaw), 0f, -MathF.Cos(sled.Yaw)) * 0.9f + Vector3.UnitY * 0.45f, to = Vector3.Normalize(aim - sim.ViewEye);
            Vector3 now = sim.Aim.Direction(sim.Player.Yaw, sim.Player.Pitch);
            sim.Step(new PlayerCommand(Vector2.Zero, MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - MathF.Atan2(-now.X, -now.Z), MathF.Tau), MathF.Asin(to.Y) - MathF.Asin(now.Y), (int)(t * 60f) % 12 < 2 ? CommandButtons.Fire : CommandButtons.None), Step);
        }

        Assert.Equal(SledStage.Wrecked, sim.SledAt(0).Stage);
        Assert.True(Body(sim, 0).IsDown && Body(sim, 1).IsDown);
    }

    /// <summary>
    /// A wreck is gone round, except where that would shut the player in: one with them pinned against a bank lets them by, and one in a
    /// doorway stops nobody. A bot was held for good between a wreck and a snowdrift.
    /// </summary>
    [Theory]
    [InlineData(20f, 20.9f, false, 22.6f, false)]
    [InlineData(20f, 20.85f, true, 18f, true)]
    [InlineData(1f, 3.2f, false, 0.7f, true)]
    public void AWreck_IsInTheWay_ButNeverShutsAnybodyIn(float line, float from, bool bank, float to, bool through)
    {
        SledDef sled = Sled() with { Way = [new(20f, line), new(35f, line), new(50f, line), new(65f, line), new(80f, line + 4f), new(80f, line + 30f), new(20f, line + 30f), new(5f, line)], Enters = [new(4f, line), new(12f, line)] };
        GameSim sim = At(Field(sled: sled, more: b =>
        {
            if (bank)
            {
                b.Prop("bank", "field", new Vector3(30f, 0f, line + 1.2f), new Vector3(70f, 2f, line + 3f), "steel");
            }
        }), new Vector3(50f, 0f, 78f));
        Work(sim, "relay.1");
        RunHealed(sim, () => sim.SledAt(0).At.X > 50f, 14f);
        sim.Explode(sim.SledAt(0).At + Vector3.UnitY * 0.5f, 3f, 900f);
        Assert.Equal(SledStage.Wrecked, sim.SledAt(0).Stage);
        Vector3 wreck = sim.SledAt(0).At;
        Assert.InRange(wreck.X, 49.5f, 50.5f);
        Assert.InRange(wreck.Z, line - 0.1f, line + 0.1f);

        // Straight at it, southward or northward, and never to one side.
        float start = through ? from : from + 2f;
        sim.Player.Place(sim.Level, new Vector3(wreck.X, 0f, start), 0f);
        Run(sim, 3f, PlayerCommand.Idle with { Move = Vector2.UnitY });
        Assert.True(through ? sim.Player.Position.Z < to : sim.Player.Position.Z is > 21f and < 22.9f, $"From {start} it came to {sim.Player.Position}, the wreck at {wreck}.");
    }

    [Fact]
    public void StoodInItsWay_ThePlayerIsRunInto_OnceAndNotEveryStep()
    {
        GameSim sim = At(Field(sled: Sled()), new Vector3(50f, 0f, 18.5f));
        Work(sim, "relay.1");
        float least = 100f;
        for (float t = 0f; t < 12f; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
            least = MathF.Min(least, sim.Vitals.Health);
        }

        Assert.InRange(least, 100f - GameSim.SledRamDamage * 1.6f, 100f - GameSim.SledRamDamage * 0.4f);
    }

    [Theory]
    [InlineData("relay.1", "relay.2")]
    [InlineData("relay.2", "relay.1")]
    public void TheLastRelayLeft_TakesTheWorm_WhicheverItIs(string first, string last)
    {
        GameSim sim = At(Field(), new Vector3(0.8f, 0f, last == "relay.1" ? 20f : 30f), 90f);
        Run(sim, 0.2f);
        Assert.Equal("HACK THE RELAY", sim.Devices.Prompt.Text);
        Work(sim, first);
        Run(sim, 0.2f);
        Assert.Equal("INSTALL THE QUILLWORM", sim.Devices.Prompt.Text);
        Run(sim, 1.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("relays"));
        Run(sim, 0.8f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });
        Assert.Contains("THE WORM IS IN", sim.Messages);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("relays"));
    }

    [Theory]
    [InlineData("agent", 2f)]
    [InlineData("covert", 6f)]
    public void OneDoor_LetsGoAtItsOwnTimeForEachClearance_AndEndsTheStand(string clearance, float after)
    {
        MissionDef mission = new("Test")
        {
            Objectives = [new ObjectiveDef("relays", ObjectiveKind.Use, "Hack them") { Targets = ["relay.1", "relay.2"] }, new ObjectiveDef("stand", ObjectiveKind.Hold, "Hold out") { After = "relays", From = "secret" }],
            Unlocks =
            [
                new UnlockDef("relays", new Vector2(50f, -0.15f), 0f) { AfterSeconds = 2f, Opens = true, Upto = "agent" },
                new UnlockDef("relays", new Vector2(50f, -0.15f), 0f) { AfterSeconds = 6f, Opens = true, From = "secret", Ends = "stand", Label = "DOORS" },
            ],
        };
        GameSim sim = At(Field(mission: mission), new Vector3(50f, 0f, 40f), clearance: clearance);
        Work(sim, "relay.1");
        Work(sim, "relay.2");
        Assert.InRange(RunUntil(sim, () => sim.DoorsLetGo > 0, 10f), after - 0.1f, after + 0.3f);
        Run(sim, 0.1f);
        Assert.Equal(1, sim.DoorsLetGo);
        if (clearance == "covert")
        {
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("stand"));
        }
    }

    private static Level WithRope()
    {
        HelicopterDef ours = new("ours", "heli.", "heli.body") { After = "relays", From = new Vector3(-40f, 14f, 30f), Away = new Vector3(0f, 30f, 90f), FlySeconds = 4f, HoverSeconds = 1f };
        return Field(ours, mission: new MissionDef("Test")
        {
            Objectives = [new ObjectiveDef("relays", ObjectiveKind.Use, "Hack them") { Targets = ["relay.1", "relay.2"] }], RopeIn = new RopeInDef("ours"),
        });
    }

    [Fact]
    public void ThePlayerRidesIn_SlidesDown_AndOnlyThenCanDoOrSufferAnything()
    {
        GameSim sim = At(WithRope(), new Vector3(50f, 0f, 40f));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(RopeInStage.Aboard, sim.RopeIn);
        Assert.True(Vector3.Distance(sim.Player.Position, new Vector3(50f, 0f, 40f)) > 40f);
        float yaw = sim.Player.Yaw;
        int rounds = sim.Weapons.Current!.Magazine;
        for (int i = 0; i < 60; i++)
        {
            sim.Step(new PlayerCommand(Vector2.UnitY, 0.01f, 0f, CommandButtons.None), Step);
            Assert.True(Vector3.Distance(sim.Player.Position, sim.HelicopterAt(0)) < 2f);
        }

        Assert.InRange(sim.Player.Yaw - yaw, 0.55f, 0.65f);
        sim.Explode(sim.Player.Position, 5f, 500f);
        Assert.Equal(100f, sim.Vitals.Health);
        RunUntil(sim, () => sim.RopeIn == RopeInStage.Sliding, 6f);
        Assert.Equal(HelicopterStage.Hovering, sim.HelicopterDoing(0));
        Run(sim, 0.5f);
        Assert.NotEmpty(sim.DropRopes);
        RunUntil(sim, () => !sim.RopingIn, 6f);
        Assert.InRange(sim.Player.Position.Y, -0.01f, 0.01f);
        Assert.InRange(Vector3.Distance(sim.Player.Position, new Vector3(50f, 0f, 40f)), 0f, 0.1f);
        Assert.Equal(rounds, sim.Weapons.Current!.Magazine);
        Run(sim, 0.5f, new PlayerCommand(Vector2.UnitY, 0f, 0f, CommandButtons.None));
        Assert.True(Vector3.Distance(sim.Player.Position, new Vector3(50f, 0f, 40f)) > 1f);
        Assert.Empty(sim.DropRopes);
        RunUntil(sim, () => sim.HelicopterDoing(0) == HelicopterStage.Left, 8f);
        Assert.Equal(HelicopterStage.Left, sim.HelicopterDoing(0));
    }

    [Fact]
    public void APress_TakesThePlayerStraightDown()
    {
        GameSim slow = At(WithRope(), new Vector3(50f, 0f, 40f)), quick = At(WithRope(), new Vector3(50f, 0f, 40f));
        Run(quick, 0.3f);
        quick.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        float sooner = RunUntil(quick, () => !quick.RopingIn, 12f), later = RunUntil(slow, () => !slow.RopingIn, 12f);
        Assert.True(sooner > 0f && later > sooner + 2f, $"{sooner} against {later}");
    }

    [Fact]
    public void TheValidator_FindsAMissingManAWayOffTheGroundAndIceNobodyLaid()
    {
        LevelDef right = Field(Boss(), Sled()).Def;
        Assert.DoesNotContain(LevelCheck.Problems(right), problem => problem.Text.Contains("snowmobile", StringComparison.Ordinal) || problem.Text.Contains("helicopter", StringComparison.Ordinal));
        LevelDef wrong = right with
        {
            Sleds = [Sled() with { Passenger = "nobody", Enters = [new(-30f, 4f)] }],
            Helicopters = [Boss() with { Ice = [new IceSiteDef("ice.9.", Vector3.Zero)] }],
            Mission = right.Mission! with { RopeIn = new RopeInDef("missing") },
        };
        string[] said = [.. LevelCheck.Problems(wrong).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text)];
        foreach (string word in (string[])["'nobody'", "no ground", "'ice.9.'", "'missing'"])
        {
            Assert.Contains(said, text => text.Contains(word, StringComparison.Ordinal));
        }
    }

    /// <summary>Nobody can be carried where there is no room: from off the edge, the player was left standing on the ground.</summary>
    [Fact]
    public void TheValidator_RefusesARideInFromOffTheEdgeOfTheLevel()
    {
        LevelDef right = WithRope().Def, wrong = right with { Helicopters = [right.Helicopters[0] with { From = new Vector3(0f, 14f, 4000f) }] };
        static bool Told(LevelDef level) => LevelCheck.Problems(level).Any(problem => problem.Severity == CheckSeverity.Error && problem.Text.Contains("can't be carried", StringComparison.Ordinal));
        Assert.False(Told(right));
        Assert.True(Told(wrong));
    }

    [Fact]
    public void WithEverybodyHeldStill_ThePlayerStartsOnTheGround()
    {
        GameSim sim = At(WithRope(), new Vector3(50f, 0f, 40f));
        sim.Guards.Frozen = true;
        Run(sim, 0.5f);
        Assert.False(sim.RopingIn);
        Assert.InRange(Vector3.Distance(sim.Player.Position, new Vector3(50f, 0f, 40f)), 0f, 0.1f);
    }
}
