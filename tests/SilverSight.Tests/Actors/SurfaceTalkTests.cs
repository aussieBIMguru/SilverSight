using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What SURFACE's second half brought (R56): lines that follow one another, a loudspeaker, changes by count, objectives that fall through, and snowmobiles that hunt.</summary>
public sealed class SurfaceTalkTests
{
    /// <summary>A yard with two relays on its wall, a box that moves, a crate in the middle, and whatever else is asked for.</summary>
    private static Level Yard(MissionDef mission, SledDef? sled = null)
    {
        LevelBuilder b = new("talk-yard");
        b.Box("yard", 0f, 0f, 100f, 80f, 0f, 4f, Look, r => r with { Ambient = Lit, OpenSky = true });
        b.Shifts("door", "yard", new Vector3(90f, 0f, 2f), new Vector3(92f, 1f, 4f), "steel", 1f, 180f, solid: false);
        b.Shifts("missile", "yard", new Vector3(94f, 0f, 2f), new Vector3(96f, 1f, 4f), "steel", 1f, 180f, solid: false);
        b.Prop("crate", "yard", new Vector3(47f, 0f, 38f), new Vector3(53f, 2f, 42f), "steel");
        for (int i = 0; i < 3; i++)
        {
            b.Device(new DeviceDef { Id = $"relay.{i + 1}", Room = "yard", Position = new Vector3(0.1f, 1.3f, 20f + i * 10f), Kind = DeviceKind.Recorder, UseSeconds = 1f, Armoured = true, Needed = true });
        }

        b.Guard("driver", "yard", new Vector3(95f, 0f, 75f), 90f, new GuardDef(GuardKind.Soldier, Wave: 5, Hidden: true));
        b.Guard("passenger", "yard", new Vector3(94f, 0f, 75f), 90f, new GuardDef(GuardKind.Soldier, Wave: 5, Hidden: true));
        b.Mission = mission;
        Assert.Empty(b.Problems);
        return Level.Build(b.Build() with { Sleds = sled is null ? [] : [sled] });
    }

    private static readonly ObjectiveDef Relays = new("relays", ObjectiveKind.Use, "Hack them") { Targets = ["relay.1", "relay.2", "relay.3"] };

    private static GameSim Start(Level level, string clearance = "agent", Vector3? at = null) => new(level, at ?? new Vector3(20f, 0f, 60f), 0f, guardTuning: Quiet, difficulty: Difficulty.Find(clearance));

    private static void Work(GameSim sim, int relay) => sim.Devices.Status[relay].Opened = true;

    private static List<string> Heard(GameSim sim, float seconds)
    {
        List<string> said = [];
        for (float t = 0f; t < seconds; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            said.AddRange(sim.Messages);
            sim.Messages.Clear();
            sim.Events.Clear();
        }

        return said;
    }

    /// <summary>The answer comes straight after what it answers, whatever was already waiting to be said; and the loudspeaker doesn't wait for the radio.</summary>
    [Fact]
    public void ALineThatFollows_IsSaidNext_AheadOfWhateverWaits()
    {
        GameSim sim = Start(Yard(new MissionDef("Test")
        {
            Objectives = [Relays], RadioTakesTurns = true,
            Cues =
            [
                new RadioCueDef("The notice.") { WhenDone = "relays", DoneCount = 1, Loudspeaker = true, Voice = "x" }, new RadioCueDef("What he says to it.") { Follows = true }, new RadioCueDef("And what she does.") { Follows = true },
                new RadioCueDef("The first thing, which takes a good while to say to anybody.") { Box = [0f, 0f, 100f, 80f] }, new RadioCueDef("Only on the hardest.") { Box = [0f, 0f, 100f, 80f], From = "covert" },
            ],
        }));
        List<string> said = Heard(sim, 0.5f);
        Work(sim, 0);
        said.AddRange(Heard(sim, 40f));
        string[] lines = [.. said.Where(line => line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) || line.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal))];
        Assert.Equal(4, lines.Length);
        Assert.StartsWith(Mission.RadioPrefix + "THE FIRST THING", lines[0], StringComparison.Ordinal);
        Assert.Equal(Mission.SpeakerPrefix + "THE NOTICE.", lines[1]);
        Assert.Contains("WHAT HE SAYS", lines[2], StringComparison.Ordinal);
        Assert.Contains("WHAT SHE DOES", lines[3], StringComparison.Ordinal);
    }

    /// <summary>A notice waits for somebody who is half way through what they have to say, all of it, and is then answered at once.</summary>
    [Fact]
    public void TheLoudspeakers_LetWhoeverIsSpeakingFinish()
    {
        GameSim sim = Start(Yard(new MissionDef("Test")
        {
            Objectives = [Relays], RadioTakesTurns = true,
            Cues =
            [
                new RadioCueDef("The first half of a thing that matters.") { Box = [0f, 0f, 100f, 80f] }, new RadioCueDef("The second half of it.") { Follows = true }, new RadioCueDef("And the last.") { Follows = true },
                new RadioCueDef("The notice.") { WhenDone = "relays", DoneCount = 1, Loudspeaker = true, Voice = "x" }, new RadioCueDef("What he says to it.") { Follows = true },
            ],
        }));
        List<string> said = Heard(sim, 1f);
        Work(sim, 0);
        double noticeAt = 0.0, lastAt = 0.0;
        for (float t = 0f; t < 40f; t += Step)
        {
            List<string> now = Heard(sim, Step / 2f);
            lastAt = now.Any(line => line.Contains("AND THE LAST", StringComparison.Ordinal)) ? sim.Seconds : lastAt;
            noticeAt = now.Any(line => line.Contains("THE NOTICE", StringComparison.Ordinal)) ? sim.Seconds : noticeAt;
            said.AddRange(now);
        }

        string[] order = ["THE FIRST HALF", "THE SECOND HALF", "AND THE LAST", "THE NOTICE", "WHAT HE SAYS"];
        Assert.Equal(order.Length, said.Count);
        Assert.All(order.Zip(said), pair => Assert.Contains(pair.First, pair.Second, StringComparison.Ordinal));
        Assert.True(noticeAt - lastAt >= GameSim.AirSeconds("And the last.".Length) - 0.1, $"The last at {lastAt}, the notice at {noticeAt}.");
    }

    /// <summary>Something that changes at the second of three does so at the second, whichever it is, and in its own time after that.</summary>
    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 1)]
    public void AChange_CanWaitForSoManyOfAnObjective(int first, int second)
    {
        GameSim sim = Start(Yard(new MissionDef("Test")
        {
            Objectives = [Relays],
            Changes = [new SceneChangeDef("relays") { AfterCount = 2, AfterSeconds = 1f, Moves = ["door"], Travel = new Vector3(-2f, 0f, 0f), TravelSeconds = 1f, Rumble = 0.5f }, new SceneChangeDef("relays") { AfterCount = 2, AfterSeconds = 2f, Shows = ["missile"] }],
        }));
        int door = sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == "door"), missile = sim.Level.Def.Props.ToList().FindIndex(prop => prop.Id == "missile");
        Work(sim, first);
        Run(sim, 4f);
        Assert.Equal(Vector3.Zero, sim.State.PropShift[door]);
        Assert.True(sim.State.PropGone[missile]);
        Work(sim, second);
        Run(sim, 0.8f);
        Assert.Equal(Vector3.Zero, sim.State.PropShift[door]);
        sim.Events.Clear();
        Run(sim, 0.7f);
        Assert.Single(sim.Events, one => one.Kind == SimEventKind.Rumble);
        Assert.InRange(sim.State.PropShift[door].X, -1.9f, -0.1f);
        Assert.True(sim.State.PropGone[missile]);
        Run(sim, 1f);
        Assert.Equal(-2f, sim.State.PropShift[door].X, 0.01f);
        Assert.False(sim.State.PropGone[missile]);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("relays"));
    }

    /// <summary>What comes after a task that isn't given on this clearance comes after whatever that one would have come after, and not at once.</summary>
    [Theory]
    [InlineData("agent", ObjectiveState.Open)]
    [InlineData("covert", ObjectiveState.Waiting)]
    public void AnObjectiveAfterOneNotGiven_WaitsForTheOneBeforeThat(string clearance, ObjectiveState then)
    {
        GameSim sim = Start(Yard(new MissionDef("Test")
        {
            Objectives = [Relays, new ObjectiveDef("stand", ObjectiveKind.Hold, "Hold out") { From = "secret", After = "relays" }, new ObjectiveDef("in", ObjectiveKind.Escape, "Get in") { Targets = ["yard"], After = "stand" }],
        }), clearance);
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("in"));
        for (int i = 0; i < 3; i++)
        {
            Work(sim, i);
        }

        ObjectiveState last = ObjectiveState.Waiting;
        for (float t = 0f; t < 0.5f && last == ObjectiveState.Waiting; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
            last = sim.Mission.StateOf("in");
        }

        // Stood in the very place, it is done as soon as it is given.
        Assert.Equal(then == ObjectiveState.Waiting, last == ObjectiveState.Waiting);
    }

    private static SledDef Hunter => new("sled", "driver", [new(30f, 20f), new(70f, 20f), new(75f, 40f), new(70f, 60f), new(30f, 60f), new(25f, 40f)])
    {
        Passenger = "passenger", Enters = [new(4f, 4f), new(15f, 12f)], After = "relays", AfterCount = 1, Hunts = [0f, 0f, 90f, 80f],
    };

    /// <summary>It keeps off what is solid, however it is led about, and its own way out is still open to it afterwards.</summary>
    [Fact]
    public void AMachineThatHunts_GoesRoundWhatIsInTheWay_AndStillGetsOut()
    {
        GameSim sim = Start(Yard(new MissionDef("Test") { Objectives = [Relays] }, Hunter), at: new Vector3(56f, 0f, 40f));
        Work(sim, 0);
        Run(sim, 0.1f);
        float nearest = float.MaxValue;
        for (float t = 0f; t < 60f; t += Step)
        {
            // From one side of the crate to the other every ten seconds.
            sim.Player.Place(sim.Level, new Vector3((int)(t / 10f) % 2 == 0 ? 56f : 44f, 0f, 40f), 0f);
            sim.Vitals.Heal(100f);
            Vector3 was = sim.SledAt(0).At;
            sim.Step(PlayerCommand.Idle, Step);
            SledSeen sled = sim.SledAt(0);
            Assert.Equal(SledStage.Running, sled.Stage);
            Vector2 at = new(sled.At.X, sled.At.Z);
            Assert.True(Vector2.Distance(at, Vector2.Clamp(at, new Vector2(47f, 38f), new Vector2(53f, 42f))) > 0.8f, $"It is in the crate at {sled.At}.");
            Assert.True(t < Step * 2f || Vector3.Distance(was, sled.At) < 0.5f, $"It jumped from {was} to {sled.At}.");
            nearest = MathF.Min(nearest, Vector3.Distance(sled.At, sim.Player.Position));
        }

        Assert.InRange(nearest, 0.5f, 6f);
        sim.Figures.Hurt(sim.Guards.All[1].Figure, 500f, sim.Seconds, sim.Events);
        for (float t = 0f; t < 60f && sim.SledAt(0).Stage != SledStage.Gone; t += Step)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(SledStage.Gone, sim.SledAt(0).Stage);
        Assert.InRange(sim.SledAt(0).At.X, 0f, 8f);
    }

    /// <summary>A prop may be drawn as something else, and only as something there is.</summary>
    [Fact]
    public void EveryModelNamedInALevel_IsOneTheGameHas()
    {
        PropDef[] modelled = [.. Surface.Build().Props.Where(prop => prop.Model is not null)];
        Assert.All(modelled, prop => Assert.Contains(prop.Model, PropModels.All));
        Assert.Equal(4, modelled.Count(prop => prop.Model == PropModels.Transport));
        Assert.Equal(6, modelled.Count(prop => prop.Model == PropModels.MissileTop));
        Assert.All(modelled.Where(prop => prop.Model == PropModels.MissileTop), prop => Assert.Equal(PropModels.MissileHigh, prop.Max.Y - prop.Min.Y + 3.7f, 0.01f));
    }
}
