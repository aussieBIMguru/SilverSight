using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>FACTORY's own rules (R67): carried in inside a crate, talks between two people, people who leave, people who are hunted, and a strip with things standing on it.</summary>
public sealed class WorksRulesTests
{
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Push = PlayerCommand.Idle with { Move = Vector2.UnitY };
    private static readonly PlayerCommand Pull = PlayerCommand.Idle with { Move = -Vector2.UnitY };

    private static readonly GuardDef Worker = new() { Unarmed = true };

    /// <summary>A crate that comes 8 m along a belt's height to the east end of the first hall, with somebody armed looking straight at where it goes by.</summary>
    private static GameSim InTheCrate(float atX = 2f)
    {
        Level level = TwoHalls(null, b =>
        {
            b.Ghost("crate.side", "west", new Vector3(9.3f, 0.4f, 4.3f), new Vector3(10.7f, 1.9f, 5.7f), "crate_wood");
            b.Prop("open", "west", new Vector3(9.3f, 0.4f, 4.3f), new Vector3(10.7f, 1f, 5.7f), "crate_wood");
            b.Pad("out", "west", new Vector3(10f, 0f, 7.5f), 0f);
            b.Guard("man", "west", new Vector3(6f, 0f, 8f), 0f, Soldier());
            b.Mission = new MissionDef("TEST") { Stowed = new StowDef("crate.", new Vector3(-8f, 0f, 0f), "out") { Seconds = 4f, Leaves = ["open"] } };
        });
        return Fresh(level, new Vector3(atX, 0f, 5f));
    }

    /// <summary>A sim that hasn't been stepped: <see cref="Start"/> lets a second go by, and these are about the first one.</summary>
    private static GameSim Fresh(Level level, Vector3 player) => new(level, player, MathF.PI / 2f, seed: 1, guardTuning: Quiet);

    private static bool Gone(GameSim sim, string prop) => sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).First(i => sim.Level.Props[i].Def.Id == prop)];

    [Fact]
    public void InTheCrate_ThePlayerIsCarried_AndNobodySeesThem()
    {
        GameSim sim = InTheCrate();
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(StowStage.Carried, sim.Stow);
        Assert.InRange(sim.Player.Position.X, 1.9f, 2.2f);
        Assert.True(Gone(sim, "open"));

        // Nor can they walk out of it, or do anything in it but look.
        Run(sim, 2f, Push with { Buttons = CommandButtons.Fire, LookYaw = 0.01f });
        Assert.InRange(sim.Player.Position.X, 5.5f, 6.5f);
        Assert.NotEqual(0f, sim.Player.Yaw);
        Run(sim, 2.2f);
        Assert.Equal(StowStage.Arrived, sim.Stow);
        Assert.Equal("CLIMB OUT", sim.StowPrompt.Text);
        Run(sim, 5f);
        Assert.False(sim.Guards.All[0].HasSpotted);
        Assert.Equal(0f, sim.Guards.All[0].Notice);
    }

    [Fact]
    public void OutOfTheCrate_ThePlayerStandsOnTheFloor_AndCanBeSeen()
    {
        GameSim sim = InTheCrate();
        Run(sim, 4.2f);
        Run(sim, 0.1f, Use);
        Run(sim, 1.2f);
        Assert.Equal(StowStage.None, sim.Stow);
        Assert.InRange(PlanDistance(sim.Player.Position, new Vector3(10f, 0f, 7.5f)), 0f, 0.3f);
        Assert.InRange(sim.Player.Position.Y, -0.01f, 0.01f);
        Assert.True(Gone(sim, "crate.side"));
        Assert.False(Gone(sim, "open"));
        sim.Guards.OnNoise(sim.Player.Position, sim.Player.Room, 30f, gunshot: true);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 8f) > 0f);
    }

    [Fact]
    public void PlacedFurtherOn_ThereIsNoCrateRide()
    {
        GameSim sim = InTheCrate(atX: 6f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(sim.Stowed);
        Assert.False(Gone(sim, "open"));
    }

    private static readonly HeardLine Asks = new("MANAGER", "mg", "Is it finished?"), Answers = new("VOSS", "vs", "Close the factory. All of it, please.");

    private static GameSim TwoTalking(string? after = null, RadioCueDef[]? cues = null)
    {
        Level level = Hall(b =>
        {
            b.Guard("talker", "hall", new Vector3(20f, 0f, 5f), -90f, Worker);
            b.Mission = new MissionDef("TEST")
            {
                RadioTakesTurns = true,
                Cues = cues ?? [],
                Listening = [new ListenDef("talker", 4f) { Said = [Asks, Answers], After = after }],
                Objectives = [new ObjectiveDef("hear", ObjectiveKind.Listen, "Hear them out") { Targets = ["talker"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
            };
        });
        GameSim sim = Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f);
        sim.Guards.Frozen = true;
        TakeInHand(sim, "long_ear");
        Vector3 to = Vector3.Normalize(Body(sim, 0).Position + Vector3.UnitY * 1.2f - sim.Player.Eye);
        sim.Step(PlayerCommand.Idle with { LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch }, Step);
        return sim;
    }

    [Fact]
    public void ATalk_IsHeardLineByLine_EachInItsOwnName()
    {
        GameSim sim = TwoTalking();

        // Heard only when the last of it has been said, however short a time somebody has written down for it.
        float needs = GameSim.AirSeconds(Asks.Text.Length) + GameSim.AirSeconds(Answers.Text.Length);
        Run(sim, needs - 0.3f, Fire);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("hear"));
        Run(sim, 0.6f, Fire);
        string[] said = [.. sim.Messages.Where(m => m.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))];
        Assert.Equal([Mission.RadioPrefix + "IS IT FINISHED?", Mission.RadioPrefix + "CLOSE THE FACTORY. ALL OF IT, PLEASE."], said);
        Assert.Equal("VOSS: CLOSE THE FACTORY. ALL OF IT, PLEASE.", HudDirector.Captioned(sim.Level.Def.Mission, said[1]));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hear"));
    }

    [Fact]
    public void ATalkThatComesAfterSomething_IsNotHeardBeforeIt()
    {
        GameSim sim = TwoTalking(after: "wait");
        Run(sim, 5f, Fire);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("hear"));
        Assert.DoesNotContain(sim.Messages, m => m.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
    }

    /// <summary>The radio finishes before a talk begins, and has nothing to say until it is over: FACTORY's first run had Quill in the middle of it.</summary>
    [Fact]
    public void NobodyOnTheRadio_BreaksIntoATalk()
    {
        // The first is already being said by the time the microphone is in the hand, and takes ten seconds.
        const string before = "You want to point that at whoever is doing the talking, and hold the trigger until they have finished.", during = "Are you hearing it?";
        GameSim sim = TwoTalking(cues: [new RadioCueDef(before) { Rooms = ["hall"] }, new RadioCueDef(during) { Rooms = ["hall"], NotBefore = 4f }]);
        Run(sim, 4f, Fire);
        Assert.True(sim.Listening);
        Assert.DoesNotContain(Mission.RadioPrefix + Asks.Text.ToUpperInvariant(), sim.Messages);
        Run(sim, 20f, Fire);
        string[] said = [.. sim.Messages.Where(m => m.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)).Select(m => m[Mission.RadioPrefix.Length..])];
        Assert.Equal([Asks.Text.ToUpperInvariant(), Answers.Text.ToUpperInvariant(), during.ToUpperInvariant()], said[^3..]);
    }

    [Fact]
    public void ATalk_StopsWhileAnAlarmRings()
    {
        GameSim sim = TwoTalking();
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        Assert.True(sim.Guards.AlarmOn);
        Run(sim, 3f, Fire);
        Assert.Equal("NOBODY TALKS OVER AN ALARM", sim.ListenPrompt.Text);
        Assert.DoesNotContain(sim.Messages, m => m.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal));
    }

    /// <summary>Put to sleep on the way, they lay on the one floor and stood on the other at once.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyIsInTwoPlacesAtOnce(bool killed)
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("him", "west", new Vector3(6f, 0f, 3f), 0f, Worker);
            b.Guard("him.again", "east", new Vector3(20f, 0f, 3f), 0f, Worker with { Hidden = true, Wave = 7 });
            b.Pad("off", "west", new Vector3(10f, 0f, 3f), 0f);
            b.Mission = new MissionDef("TEST")
            {
                Listening = [new ListenDef("him.again", 2f)],
                Objectives = [new ObjectiveDef("there", ObjectiveKind.Reach, "Get there") { Targets = ["west"] }, new ObjectiveDef("hear", ObjectiveKind.Listen, "Hear him") { Targets = ["him.again"] }],
                WalkOffs = [new WalkOffDef("him", "there", "off") { AfterSeconds = 0.5f, Becomes = "him.again", BecomesSeconds = 1f, Found = "FOUND" }],
            };
        });

        // Looked at, lying there: he stays, and is nowhere else.
        GameSim sim = new(level, new Vector3(2f, 0f, 3f), -MathF.PI / 2f, seed: 1, guardTuning: Quiet);
        Run(sim, 0.1f);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, killed ? 10000f : 0f, sim.Seconds, sim.Events);
        Body(sim, 0).KnockedOut = !killed;
        Run(sim, 4f);
        if (killed)
        {
            Assert.True(Body(sim, 1).IsDown);
            Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("hear"));
            return;
        }

        Assert.Equal((false, true), (Body(sim, 0).Absent, Body(sim, 1).Absent));
        sim.Player.Place(sim.Level, new Vector3(2f, 0f, 3f), MathF.PI / 2f);
        Run(sim, 0.5f);
        Assert.Equal((true, false), (Body(sim, 0).Absent, Body(sim, 1).Absent));
        Assert.Contains("FOUND", sim.Messages);
    }

    [Fact]
    public void OnceHeIsDone_HeWalksOff_AndIsSomewhereElse()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("him", "west", new Vector3(6f, 0f, 3f), 0f, Worker);
            b.Guard("him.again", "east", new Vector3(20f, 0f, 3f), 0f, Worker with { Hidden = true, Wave = 7 });
            b.Pad("off", "west", new Vector3(10f, 0f, 3f), 0f);
            b.Mission = new MissionDef("TEST")
            {
                Objectives = [new ObjectiveDef("there", ObjectiveKind.Reach, "Get there") { Targets = ["west"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
                WalkOffs = [new WalkOffDef("him", "there", "off") { AfterSeconds = 0.5f, Becomes = "him.again", BecomesSeconds = 1f }],
            };
        });
        GameSim sim = Fresh(level, new Vector3(2f, 0f, 9f));
        Assert.True(Body(sim, 1).Absent);
        Assert.True(RunUntil(sim, () => Body(sim, 0).Absent, 10f) > 0f);
        Assert.False(Body(sim, 1).Absent);
        Assert.Equal(GuardMind.Post, sim.Guards.All[1].Mind);
        Assert.Equal(0, sim.Guards.GotAway);
    }

    private static GameSim Hunted(bool door)
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("worker", "west", new Vector3(8f, 0f, 3f), 90f, Worker);
            b.Guard("enemy", "east", new Vector3(22f, 0f, 5f), 90f, Soldier());
            if (door)
            {
                b.Pad("away", "west", new Vector3(3f, 0f, 3f), 0f);
            }

            b.Mission = new MissionDef("TEST")
            {
                FleeTo = door ? ["away"] : [],
                Truce = new TruceDef("there", ["enemy"]) { Hunted = true, AfterSeconds = 0.5f, HuntChance = 1f },
                Objectives = [new ObjectiveDef("there", ObjectiveKind.Reach, "Get there") { Targets = ["west"] }, new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")],
            };
        });
        return Fresh(level, new Vector3(1f, 0f, 9f));
    }

    [Fact]
    public void Hunted_AWorkerRunsForTheWayOut_AndIsCounted()
    {
        GameSim sim = Hunted(door: true);
        Run(sim, 0.3f);
        Assert.False(sim.Truce);
        Assert.True(RunUntil(sim, () => sim.Guards.GotAway == 1, 6f) > 0f);
        Assert.True(Body(sim, 0).Absent);
        Assert.Equal(1, sim.TruceRan);
    }

    [Fact]
    public void Hunted_WithNowhereToRun_TheyAreFiredAt_ByWhoeverCannotSeeThePlayer()
    {
        GameSim sim = Hunted(door: false);
        Run(sim, 1f);
        Assert.True(sim.Truce);
        sim.Figures.Place(sim.Guards.All[1].Figure, new Vector3(4f, 0f, 3f), -MathF.PI / 2f, sim.Level.RoomIndex("west"));
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown, 12f) > 0f);

        // It is not the player's doing.
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>The jet's own test bay, with its deck taken for a strip and two lorries on it, the second of two boxes.</summary>
    private static GameSim OnTheStrip(int clearance, params float[] lorries)
    {
        LevelDef built = JetBay.Build(out _);
        PropDef pattern = built.Props.First(prop => prop.Id == JetBay.Hull);
        List<PropDef> props = [.. built.Props];
        for (int i = 0; i < lorries.Length; i++)
        {
            float z = JetBay.StandsAt - lorries[i];
            props.Add(pattern with { Id = $"strip.{i}.cab", Min = new Vector3(-1.2f, 0f, z - 2f), Max = new Vector3(1.2f, 2.4f, z) });
            props.Add(pattern with { Id = $"strip.{i}.load", Min = new Vector3(-1.2f, 0f, z), Max = new Vector3(1.2f, 2.8f, z + 4f) });
        }

        MissionDef mission = built.Mission! with { Jet = built.Mission!.Jet! with { OpenGround = true, InTheWay = "strip.", SteersMetres = 10f, AsideSpeed = 8f } };
        GameSim sim = Bays.NewSimAt(Level.Build(built with { Props = [.. props], Mission = mission }), JetBay.Bay, Difficulty.All[clearance],
            new Vector3(-2.6f, 0f, JetBay.StandsAt + GameSim.JetEye.Z), -MathF.PI / 2f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(Use, Step);
        Assert.True(RunUntil(sim, () => sim.JetStage == JetStage.Seated, 3f) > 0f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(Use, Step);
        Assert.True(RunUntil(sim, () => sim.JetStage == JetStage.Rolling, 4f) > 0f);
        return sim;
    }

    private static void PushUntil(GameSim sim, PlayerCommand command, Func<bool> done)
    {
        for (int i = 0; i < 60 * 40 && !done(); i++)
        {
            sim.Step(command, Step);
        }

        Assert.True(done(), $"{sim.JetStage}, {sim.JetSpeed:0.0} m/s at {sim.JetAlong:0} m, {sim.JetKnocks} knocks.");
    }

    [Fact]
    public void ALorryInTheWay_CostsSpeed_Once_AndCanBeSteeredRound()
    {
        GameSim into = OnTheStrip(1, 80f);
        float before = 0f;
        PushUntil(into, Push, () =>
        {
            bool met = into.JetKnocks > 0;
            before = met ? before : into.JetSpeed;
            return met;
        });
        Assert.InRange(into.JetSpeed, before * 0.5f, before * 0.7f);
        PushUntil(into, Push, () => into.JetAlong > 110f);
        Assert.Equal(1, into.JetKnocks);

        GameSim round = OnTheStrip(1, 80f);
        PushUntil(round, Push with { Move = new Vector2(1f, 1f) }, () => round.JetAlong > 110f);
        Assert.Equal(0, round.JetKnocks);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void EveryLorryThereIs_WrecksIt_ButNeverOnAgent(int clearance, bool wrecked)
    {
        GameSim sim = OnTheStrip(clearance, 50f, 75f, 100f, 125f, 150f);
        PushUntil(sim, Push, () => sim.PlayerDead || sim.JetAlong > 180f);
        Assert.Equal(wrecked, sim.PlayerDead);
        if (wrecked)
        {
            Assert.Equal(DeathCauses.JetWrecked, sim.CauseOfDeath);
        }
    }

    [Fact]
    public void PastTheEndOfTheStrip_ThereIsOnlyRoughGround_AndItStillFlies()
    {
        GameSim sim = OnTheStrip(2);
        PushUntil(sim, Push with { Move = new Vector2(0f, 0.3f) }, () => sim.JetAlong > sim.Level.Def.Mission!.Jet!.RunMetres + 5f);
        Assert.Equal(JetStage.Rolling, sim.JetStage);
        Assert.InRange(sim.JetFoot.Y, -0.01f, 0.01f);
        PushUntil(sim, Push, () => sim.JetWillFly);
        sim.Step(Pull, Step);
        Assert.Equal(JetStage.Airborne, sim.JetStage);
    }
}
