using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// VIENNA as it plays, after its second hostile review (24 Dec 2026). Each test here fails on the level
/// as that review found it: a sprint finished it in thirty seconds meeting nobody, police appeared out of
/// the air in plain view, half the hiding places did not hide, an eleven-metre drop cost nothing, and
/// the dead man's key opened a plate beside a door that still said LOCKED.
/// </summary>
public sealed class ViennaPlayTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    // These are about what comes after the shot: the level is taken without the errands before it
    // (the drop, the church, the word), which ViennaTests walks.
    private static Level Build() => Level.Build(ViennaErrands.Without(Vienna.Build()));

    private static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    /// <summary>A game standing beside the contact a moment after the shot, on the quay.</summary>
    private static GameSim AfterTheShot(Level level, Difficulty difficulty, Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, difficulty, at ?? new Vector3(23.5f, 0f, 16f), yaw);
        int contact = Figure(level, Vienna.Contact);
        sim.Mission.NoteGuardHit(contact, sim.Tick + 1);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    private static float YawTowards(Vector2 direction) => MathF.Atan2(-direction.X, -direction.Y);

    public static TheoryData<string, float[]> StreetRoutes => new()
    {
        { "the lit streets", [41f, 18f, 40.5f, 51f, 39.5f, 84f, 100f, 85f, 133f, 85.6f, 135f, 87f, 135f, 91f] },
        { "the towpath and the east road", [60f, 16.5f, 147f, 16.5f, 152f, 22f, 152f, 84f, 137f, 86f, 135f, 87f, 135f, 91f] },
        { "the lanes and the wedge", [41f, 18f, 40.5f, 51f, 96.5f, 51.5f, 106f, 52f, 143f, 52f, 152f, 60f, 152f, 84f, 137f, 86f, 135f, 87f, 135f, 91f] },
    };

    [Theory]
    [MemberData(nameof(StreetRoutes))]
    public void ASprintToNumberFourteen_MeetsThePolice_OnEveryStreetRoute(string name, float[] route)
    {
        Level level = Build();
        GameSim sim = AfterTheShot(level, Difficulty.Agent);
        WalkerBot bot = new(sim);
        float health = sim.Vitals.Health;
        for (int i = 0; i + 1 < route.Length && !sim.PlayerDead && sim.Mission.Outcome == MissionOutcome.Playing; i += 2)
        {
            bot.WalkTo(route[i], route[i + 1], seconds: 40f);
        }

        // The same sprint on the harder clearances, for the record: nothing is claimed of them here.
        foreach ((string clearance, Difficulty harder) in ((string, Difficulty)[])[("Secret", Difficulty.SecretAgent), ("Covert", Difficulty.CovertAgent)])
        {
            GameSim again = AfterTheShot(level, harder);
            WalkerBot runner = new(again);
            for (int i = 0; i + 1 < route.Length && !again.PlayerDead && again.Mission.Outcome == MissionOutcome.Playing; i += 2)
            {
                runner.WalkTo(route[i], route[i + 1], seconds: 40f);
            }

            output.WriteLine($"  on {clearance}: {again.Mission.Stats.Seconds:0} s, dead {again.PlayerDead}, health {again.Vitals.Health:0}, inside {runner.Room == Vienna.SafeHouse}, outcome {again.Mission.Outcome}.");
        }

        bool met = sim.Mission.Stats.Seen || sim.Vitals.Health < health || sim.PlayerDead;
        output.WriteLine($"Sprinting {name}: {sim.Mission.Stats.Seconds:0} s, outcome {sim.Mission.Outcome}, health {sim.Vitals.Health:0}, seen {sim.Mission.Stats.Seen}.");
        Assert.True(met, $"A runner by {name} reached number 14 in {sim.Mission.Stats.Seconds:0} s having met nobody.");
    }

    [Theory]
    [MemberData(nameof(StreetRoutes))]
    public void AtAWalk_TheSameRoutesTakeMinutes_AndAreMeasured(string name, float[] route)
    {
        // Not a claim that a careless walk gets through: a record of what one costs, for the round file.
        Level level = Build();
        GameSim sim = AfterTheShot(level, Difficulty.Agent);
        WalkerBot bot = new(sim);
        for (int i = 0; i + 1 < route.Length && !sim.PlayerDead && sim.Mission.Outcome == MissionOutcome.Playing; i += 2)
        {
            bot.WalkTo(route[i], route[i + 1], CommandButtons.Walk, seconds: 120f);
        }

        output.WriteLine($"Walking {name}: {sim.Mission.Stats.Seconds:0} s, outcome {sim.Mission.Outcome}, health {sim.Vitals.Health:0}, seen {sim.Mission.Stats.Seen}.");
        Assert.True(sim.Mission.Stats.Seconds > 45f, $"Walking {name} took only {sim.Mission.Stats.Seconds:0} s.");
    }

    [Fact]
    public void ThePoliceComeOutOfPosts_BehindShutDoors_AndNoWayToNumberFourteenIsLeftUnwatched()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        GuardState[] police = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("police.", StringComparison.Ordinal) && guard.Id != "police.roof")];
        Assert.Equal(10, police.Length);

        // Each waits in a post, and from nowhere a player might stand is there a line to where he waits.
        Vector3[] likely =
        [
            new(26f, 1.6f, 15f), new(42f, 1.6f, 30f), new(42f, 1.6f, 50f), new(20f, 1.6f, 51f), new(3f, 1.6f, 40f), new(60f, 1.6f, 70f),
            new(62f, 1.6f, 100f), new(62f, 1.6f, 117f), new(100f, 1.6f, 85f), new(152f, 1.6f, 86f), new(152f, 1.6f, 50f), new(152f, 1.6f, 22f),
            new(120f, 1.6f, 16f), new(96.5f, 1.6f, 40f), new(135f, 1.6f, 86f), new(156f, 1.6f, 32f), new(156f, 1.6f, 86f), new(3f, 1.6f, 51f),
        ];
        foreach (GuardState guard in police)
        {
            FigureState body = sim.Figures.States[guard.Figure];
            Assert.Contains(level.Rooms[body.Room].Def.Id, Vienna.PolicePosts);
            foreach (Vector3 from in likely)
            {
                Assert.False(level.HasLineOfSight(sim.State, from, body.Position + Vector3.UnitY * 1.5f), $"'{guard.Id}' can be seen waiting from {from}.");
            }
        }

        // The foot of every fire ladder is on somebody's beat; one man walks the roof over number 14;
        // and the east end of the towpath is somebody's too.
        PadDef[] beats = [.. level.Def.Pads.Where(pad => pad.Id.StartsWith("post.police.", StringComparison.Ordinal))];
        Assert.Equal(4, Vienna.LadderFeet.Count);
        foreach (Vector2 foot in Vienna.LadderFeet)
        {
            float nearest = beats.Min(pad => Vector2.Distance(new Vector2(pad.Position.X, pad.Position.Z), foot));
            Assert.True(nearest < 14f, $"The ladder at ({foot.X:0}, {foot.Y:0}) is {nearest:0} m from any beat.");
        }

        Assert.Contains(beats, pad => Vector2.Distance(new Vector2(pad.Position.X, pad.Position.Z), new Vector2(150f, 16f)) < 3f);
        GuardState roof = sim.Guards.All.First(guard => guard.Id == "police.roof");
        Assert.Equal(Vienna.Roofs[1], level.Rooms[sim.Figures.States[roof.Figure].Room].Def.Id);
        Assert.Equal(Vienna.SecondCall, roof.Wave);
    }

    /// <summary>Walks one policeman past the player in a straight line, and says whether he ever came to doubt them.</summary>
    private static bool PassedUnnoticed(GameSim sim, GuardState walker, Vector2 from, Vector2 to, CommandButtons held)
    {
        Vector2 heading = Vector2.Normalize(to - from);
        float length = Vector2.Distance(from, to), speed = sim.Guards.Tuning.WalkSpeed;
        bool noticed = false;
        for (float along = 0f; along < length; along += speed * Step)
        {
            Vector2 at = from + heading * along;
            int room = sim.Level.FindRoom(new Vector3(at.X, 1f, at.Y), -1);
            if (room >= 0)
            {
                sim.Figures.Place(walker.Figure, new Vector3(at.X, 0f, at.Y), YawTowards(heading), room);
            }

            sim.Step(PlayerCommand.Idle with { Buttons = held }, Step);
            noticed |= sim.Guards.Challenged;
        }

        return !noticed;
    }

    private static GuardState OnePoliceman(GameSim sim, string id)
    {
        foreach (int call in (int[])[Vienna.FirstCall, Vienna.SecondCall, Vienna.ThirdCall])
        {
            sim.Guards.CallOut(call);
        }

        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Id != id))
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        return sim.Guards.All.First(guard => guard.Id == id);
    }

    [Fact]
    public void EveryNookAndHedge_HidesACrouchingMan_FromAPolicemanWalkingByEitherWay()
    {
        Level level = Build();
        Assert.True(Vienna.Hides.Count >= 18, $"Only {Vienna.Hides.Count} hides stood.");
        Assert.Contains(Vienna.Hides, hide => hide.Id.StartsWith("nook.", StringComparison.Ordinal));
        Assert.Contains(Vienna.Hides, hide => hide.Id.StartsWith("hedge.", StringComparison.Ordinal));
        foreach ((string id, Vector2 spot, Vector2 outwards) in Vienna.Hides)
        {
            Vector2 along = new(-outwards.Y, outwards.X);
            foreach (float off in (float[])[2f, 3f, 4.5f])
            {
                foreach (float way in (float[])[1f, -1f])
                {
                    GameSim sim = AfterTheShot(level, Difficulty.Agent, new Vector3(spot.X, 0f, spot.Y), YawTowards(outwards));
                    GuardState walker = OnePoliceman(sim, "police.1");
                    for (int i = 0; i < 40; i++)
                    {
                        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
                    }

                    Vector2 line = spot + outwards * off;
                    bool unseen = PassedUnnoticed(sim, walker, line - along * way * 9f, line + along * way * 9f, CommandButtons.Crouch);
                    Assert.True(unseen, $"Crouched in '{id}', a policeman passing {off} m out (heading {way:+0;-0}) noticed.");
                }
            }
        }
    }

    [Fact]
    public void AfterTheShot_AManWalkingIsOneOfTheCrowd_UntilHeRuns_OrAPolicemanComesClose()
    {
        Level level = Build();
        Vector3 stand = new(60f, 0f, 68f);

        // Standing in the lit square with empty hands, a policeman passes eight metres off: nothing.
        GameSim sim = AfterTheShot(level, Difficulty.Agent, stand);
        Assert.True(sim.Guards.Disguised);
        GuardState walker = OnePoliceman(sim, "police.1");
        Assert.True(PassedUnnoticed(sim, walker, new Vector2(46f, 60f), new Vector2(70f, 60f), CommandButtons.None));
        Assert.Equal(DisguiseFault.None, sim.Guards.Fault);

        // The same man running across in front of the same policeman is the man they want.
        sim = AfterTheShot(level, Difficulty.Agent, stand);
        walker = OnePoliceman(sim, "police.1");
        sim.Figures.Place(walker.Figure, new Vector3(60f, 0f, 60f), MathF.PI, level.FindRoom(new Vector3(60f, 1f, 60f), -1));
        sim.Guards.Frozen = true;
        bool challenged = false;
        for (int i = 0; i < 60 * 4 && !challenged; i++)
        {
            sim.Figures.Place(walker.Figure, new Vector3(60f, 0f, 60f), MathF.PI, level.FindRoom(new Vector3(60f, 1f, 60f), -1));
            sim.Guards.Frozen = false;
            float swing = i / 40 % 2 == 0 ? 1f : -1f;
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(swing, 0f) }, Step);
            challenged = sim.Guards.Challenged;
        }

        Assert.True(challenged, "A man running back and forth eight metres in front of a policeman was let be.");

        // And standing within a few paces of one for a few seconds is being looked at.
        sim = AfterTheShot(level, Difficulty.Agent, stand);
        walker = OnePoliceman(sim, "police.1");
        challenged = false;
        for (int i = 0; i < 60 * 12 && !challenged; i++)
        {
            sim.Figures.Place(walker.Figure, new Vector3(60f, 0f, 64f), MathF.PI, level.FindRoom(new Vector3(60f, 1f, 64f), -1));
            sim.Step(PlayerCommand.Idle, Step);
            challenged = sim.Guards.Challenged;
        }

        Assert.True(challenged, "A man stood four metres in front of a policeman for twelve seconds and was not looked at twice.");
        Assert.Contains(Vienna.Roofs[0], level.Def.Mission!.Restricted);
        Assert.Contains(Vienna.Courtyards[1], level.Def.Mission.Restricted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SteppingOffARoof_IsAFallThatAllButKills_UnlessTheLevelSaysFallsDoNoHarm(bool harmless)
    {
        LevelDef def = Vienna.Build();
        Level level = Level.Build(def with { NoFallDamage = harmless });
        Vector2 foot = Vienna.LadderFeet[0];
        RoomDef roof = level.Rooms[level.RoomIndex(Vienna.Roofs[0])].Def;
        Vector2 centre = new(roof.Outline.Average(point => point.X), roof.Outline.Average(point => point.Y));
        Vector2 inward = Vector2.Normalize(centre - foot), edge = new(-inward.Y, inward.X);

        // On the roof, three metres along the open edge from the ladder, and a step back from it.
        Vector2 start = foot + inward * 2.4f + edge * 3f, off = foot - inward * 1.6f + edge * 3f;
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(start.X, Vienna.RoofWalkY, start.Y), 0f);
        sim.Guards.Frozen = true;
        Assert.Equal(Vienna.Roofs[0], level.Rooms[sim.Player.Room].Def.Id);
        float health = sim.Vitals.Health;
        new WalkerBot(sim).WalkTo(off.X, off.Y, seconds: 6f);
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.Player.Position.Y < 1f, $"The player did not come down: {sim.Player.Position}.");
        if (harmless)
        {
            Assert.Equal(health, sim.Vitals.Health);
            return;
        }

        Assert.True(sim.LastHardDropMetres > 10f, $"The drop was measured as {sim.LastHardDropMetres:0.0} m.");
        Assert.True(sim.PlayerDead || sim.Vitals.Health < health - 80f, $"Eleven metres cost {health - sim.Vitals.Health:0}.");
        Assert.Contains("A HARD FALL", sim.Messages);
    }

    [Fact]
    public void TheDeadMansKey_OpensTheGateItself_AndTheYardsLetYouOutSouthIntoTheLane()
    {
        Level level = Build();
        GameSim sim = AfterTheShot(level, Difficulty.Agent);
        sim.Guards.Frozen = true;
        WalkerBot bot = new(sim);
        // His key is on the ground beside him once he is down.
        for (int i = 0; i < 60 * 4; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(bot.WalkTo(Vienna.Meeting.X, Vienna.Meeting.Z + 0.8f, CommandButtons.Walk, seconds: 10f));
        bot.WalkTo(Vienna.Meeting.X + 0.6f, Vienna.Meeting.Z + 0.3f, CommandButtons.Walk, seconds: 4f);
        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Contains("vienna.key", sim.Devices.Keys);
        int gate = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(77.45f, 38f)), south = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(85f, 44.15f));
        Assert.True(gate >= 0 && south >= 0 && gate != south);
        Assert.True(sim.State.DoorLocked[gate] && sim.State.DoorLocked[south]);

        // No key, no way on from the middle yard: the answer a man without it gets.
        GameSim without = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(76.4f, 0f, 38f), 0f);
        Assert.False(without.Devices.MayOpen(gate, without.Player.Room, new Vector2(76.4f, 38f), out string why));
        Assert.Equal("LOCKED", why);

        // With it: in at the street gate, which is open to anyone, and trying the inner door itself turns the key.
        RoutePlanner walker = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        Assert.True(ViennaErrands.WalkBy(sim, bot, walker, 45.4f, 34f), $"Stopped at {sim.Player.Position}.");
        Assert.True(ViennaErrands.WalkBy(sim, bot, walker, 76.5f, 38f), $"Stopped at {sim.Player.Position} in {bot.Room}.");
        Assert.True(sim.Devices.MayOpen(gate, sim.Player.Room, new Vector2(sim.Player.Position.X, sim.Player.Position.Z), out _));
        Assert.False(sim.State.DoorLocked[gate]);

        // The lane door is locked from the lane, and from inside the third yard it opens by hand.
        Assert.False(without.Devices.MayOpen(south, level.FindRoom(new Vector3(85f, 1f, 45f), -1), new Vector2(85f, 45f), out _));
        Assert.True(without.Devices.MayOpen(south, level.RoomIndex(Vienna.Courtyards[2]), new Vector2(85f, 43.4f), out _));
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        Assert.True(planner.Plan(new Vector3(50f, 0f, 34f), level.RoomIndex(Vienna.Courtyards[0]), new Vector3(85f, 0f, 47f), level.FindRoom(new Vector3(85f, 1f, 47f), -1), new RoutePath()));
    }
}
