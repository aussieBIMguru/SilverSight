using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// COUNTDOWN fought against its live garrison by a bot, and what R34's review changed about the fight:
/// the count's numbers, the men who keep their posts, the pairs who come, the junction boxes that cannot
/// be shot from the door, and the roof that comes in. R31 never played the fight: its whole-mission
/// runs have nobody in them.
/// </summary>
public sealed class CountdownFightTests(ITestOutputHelper output)
{
    internal static SiloRun Play(string clearance, BotSkill skill, uint seed, string bay = Silo.Bay)
    {
        Level level = CountdownTests.Build(bay);
        GameSim sim = Bays.NewSim(level, bay, Difficulty.Find(clearance));
        return new CountdownBot(sim, skill, seed, bay).Play();
    }

    private void Say(string clearance, BotSkill skill, uint seed, SiloRun run) =>
        output.WriteLine($"{clearance}, {skill.Name} #{seed}: {(run.Done ? "DONE" : run.Died ? "died" : "stopped")} at {run.Seconds:0} s in '{run.Job}'; count stopped at {run.StoppedAt:0} s with {run.LeftAtStop:0} left, "
            + $"least shown {run.LeastLeft:0}; health {run.Health:0}, kills {run.Kills}. {run.Why} [{run.Marks}]");

    [Fact]
    public void OnAgent_ARegularPlayersBot_FinishesEveryTime_AndTheCountPressesAPersonAllTheWay_WithoutBeatingOneWhoKeepsMoving()
    {
        // R34 set the count so that somebody four times as slow as this bot still stopped it, and Gavin
        // finished with "like 6 minutes on the clock": "on agent the timer wasn't even close to being a
        // threat". By his six minutes he was about 1.8 times as slow as the bot. R36 sets it from that:
        // such a player is under a minute at the tightest point of every run and is never comfortable;
        // one two and a half times as slow as its usual run still stops it. (Slower to fight and find the way: a gate's
        // fourteen seconds are the same for everybody.)
        const float GoodPlayer = 1.8f, AveragePlayer = 2.5f;
        float slowest = 0f;
        List<float> averages = [], inHand = [];
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("agent", BotSkill.Good, seed);
            Say("agent", BotSkill.Good, seed, run);
            Assert.True(run.Done, $"The good bot did not finish on Agent (#{seed}): {run.Job}. {run.Why}");
            Assert.True(run.Seconds > 180f, $"Over in {run.Seconds:0} s: the game's last level should take minutes.");
            Assert.True(run.Kills >= 34, $"Only {run.Kills} of them were fought: the rest were walked past.");
            slowest = MathF.Max(slowest, run.StoppedAt);

            float good = Tightest(run, 0, GoodPlayer), average = Tightest(run, 0, AveragePlayer);
            output.WriteLine($"  a player {GoodPlayer} times as slow: {good:0} s at the tightest; {AveragePlayer} times: {average:0} s. Out with {run.LeftAtBoat:0} of {Silo.EscapeSeconds[0]:0} s.");
            Assert.InRange(good, 15f, 50f);
            Assert.True(Tightest(run, 0, 2f) > 5f, $"A player twice as slow as this run runs out of time on Agent ({Tightest(run, 0, 2f):0} s).");
            averages.Add(average);

            // And the way out: with seconds in hand; a good player with fewer; a careless one is not out at all.
            // Timed from his end, when the running starts: the clock itself starts a few seconds after that.
            float there = Silo.EscapeSeconds[0] + Silo.DestructAfterSeconds, ran = there - run.LeftAtBoat;
            output.WriteLine($"  the way out took {ran:0} s; {GoodPlayer} times as slow, {there - ran * GoodPlayer:0} s in hand; {AveragePlayer} times, {there - ran * AveragePlayer:0} s.");
            Assert.InRange(run.LeftAtBoat, 10f, 60f);
            inHand.Add(there - ran * GoodPlayer);
            Assert.True(ran * 3f > there, "Somebody three times as slow still gets out: it is no threat.");

            // Every board, the screen and the base's own voice agreed with the clock all the way.
            Assert.Equal(string.Empty, run.WrongCount);
            Assert.True(run.CountsSaid >= 2, "The base never said a count aloud.");
        }

        // Two and a half times as slow as its usual run (the middle one of three) still stops the count;
        // as slow as that against its worst day does not, and that is where Agent's line is drawn.
        averages.Sort();
        Assert.True(averages[1] > 10f, $"A player {AveragePlayer} times as slow as the bot's usual run has {averages[1]:0} s at the tightest on Agent.");

        // The way out, by the usual run too. How long a bot is held up on the ramp varies a great deal: over
        // twenty seeds this was from 37 s short to 30 s over before R39, and from 29 short to 31 over after.
        inHand.Sort();
        Assert.InRange(inHand[1], 0f, 35f);
        output.WriteLine($"Agent: the count was stopped by {slowest:0} s at the latest; it starts at {Silo.StartSeconds[0]:0} and each terminal adds {Silo.TerminalAdds[0]:0}, to {Silo.MostSeconds[0]:0} at most.");
    }

    /// <summary>
    /// The least the count would show to somebody so many times as slow as a bot's run in everything but
    /// waiting for the two gates on the way: at guidance, at the fuel or at the clamps. Below nothing, it ran out.
    /// </summary>
    private static float Tightest(SiloRun run, int rank, float slower)
    {
        float Leg(float seconds, bool gate) => gate ? (seconds - Silo.GateSeconds) * slower + Silo.GateSeconds : seconds * slower;
        float left = Silo.StartSeconds[rank] - Leg(run.GuidanceAt, gate: false), least = left;
        foreach (float leg in (float[])[run.FuelAt - run.GuidanceAt, run.StoppedAt - run.FuelAt])
        {
            left = MathF.Min(left + Silo.TerminalAdds[rank], Silo.MostSeconds[rank]) - Leg(leg, gate: true);
            least = MathF.Min(least, left);
        }

        return least;
    }

    [Fact]
    public void OnSecretAgent_TheSameBot_CanFinish_AndAnAverageOneOnAgentGetsOffTheFirstGantry()
    {
        // Secret Agent is meant to be hard: one go in three is enough to say it can be done. (As R31
        // left it, none in three: once a pair was out, all thirty-two came up the stairs at once.)
        int done = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("secret", BotSkill.Good, seed);
            Say("secret", BotSkill.Good, seed, run);
            done += run.Done ? 1 : 0;
            Assert.True(run.StoppedAt > 0f, $"The good bot never stopped the count on Secret Agent (#{seed}): {run.Job}.");
            float tightest = Tightest(run, 1, 1.5f);
            output.WriteLine($"  a player 1.5 times as slow: {tightest:0} s at the tightest; 1.8 times: {Tightest(run, 1, 1.8f):0} s. {run.LeftAtBoat:0} s left of the way out.");
            Assert.InRange(tightest, 5f, 50f);
        }

        Assert.True(done >= 1, "The good bot never finished on Secret Agent.");

        // The average bot stands still in the open and sprays: a poor player. It is not asked to win,
        // only not to be stopped at the first door: two goes in three shut guidance down.
        int past = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            SiloRun run = Play("agent", BotSkill.Average, seed);
            Say("agent", BotSkill.Average, seed, run);
            past += run.GuidanceAt > 0f ? 1 : 0;
        }

        Assert.True(past >= 2, $"The average bot shut guidance down only {past} times in 3 on Agent.");
    }

    [Fact]
    public void TheMenOfAStage_KeepTheirPosts_ItIsThePairsWhoCome()
    {
        // Live, the player stood in the lift. Guidance goes down: the lift's pair sets out, and once the
        // gate is up (R36) gantry two's four are called out and the stair's pair sets out. Some seconds
        // on, the pairs have moved towards the player and the four are where the level put them. (R31: all of them ran for the player together, and by the
        // time anyone reached the pit it was empty.)
        Level level = CountdownTests.Build();
        GameSim sim = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        Assert.Equal(Silo.PartyEast, level.Def.Mission!.PartiesPressFrom);
        Assert.All(level.Def.Mission.Parties, party => Assert.True(party.Wave >= Silo.PartyEast));
        Assert.All((int[])[Silo.WaveTwo, Silo.WaveOne, Silo.WavePit, Silo.WaveTrench], wave => Assert.True(wave < Silo.PartyEast));
        sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(3))].Opened = true;
        CountdownTests.Run(sim, Silo.GateSeconds + 8f, () =>
        {
            // Kept alive: the lift's pair are on the player for longer than they were, and nobody comes for the dead.
            sim.Vitals.AddArmour(100f);
            return false;
        });
        Assert.Equal(2, sim.PartiesOut);
        foreach (FigureDef man in level.Def.Figures.Where(figure => figure.Guard?.Wave == Silo.WaveTwo))
        {
            FigureState body = sim.Figures.States[CavesRun.Figure(level, man.Id)];
            Assert.False(body.Absent);
            Assert.True(Vector3.Distance(body.Position, man.Position) < 1.5f, $"'{man.Id}' has left his post: {Vector3.Distance(body.Position, man.Position):0.0} m from it.");
        }

        // The pair on the east stair has come up it to the gate: off the landing they appeared on.
        FigureDef stair = level.Def.Figures.First(figure => figure.Guard?.Wave == Silo.PartyEast);
        Assert.True(Vector3.Distance(sim.Figures.States[CavesRun.Figure(level, stair.Id)].Position, stair.Position) > 3f, "The east stair's pair never set out.");
        Assert.All(level.Def.Figures.Where(figure => figure.Guard?.Wave == Silo.PartyLift), man => Assert.False(sim.Figures.States[CavesRun.Figure(level, man.Id)].Absent));
    }

    [Fact]
    public void NoJunctionBox_CanBeShotFromThePitsDoorway_EachIsShotFromInFrontOfIt_AndEachBringsTwoMore()
    {
        // R31: all four were in plain sight from the door you come into the pit by, so the fight was
        // four shots, a wait on the stair and a dash. Each is in an alcove now.
        Level level = CountdownTests.Build();
        GameSim sim = CountdownTests.Quiet(level);
        int south = level.RoomIndex(Silo.PitSide("s"));
        Vector3 At(int box) => new(Silo.BoxesAt[box].At.X * 0.985f, Silo.PitY + 1.3f, Silo.BoxesAt[box].At.Y * 0.985f);
        foreach (float x in (float[])[-8.1f, -7.5f, -6.9f])
        {
            foreach (float z in (float[])[9.3f, 8.6f, 7.9f, 7.2f])
            {
                for (int box = 0; box < Silo.Boxes.Count; box++)
                {
                    Assert.False(level.HasLineOfSight(sim.State, new Vector3(x, Silo.PitY + 1.6f, z), At(box), south), $"Box {box + 1} can be shot from ({x}, {z}), by the pit's door.");
                }
            }
        }

        // From three metres in front of it, each can.
        for (int box = 0; box < Silo.Boxes.Count; box++)
        {
            (Vector2 at, string room) = Silo.BoxesAt[box];
            bool sideWall = MathF.Abs(at.X) > MathF.Abs(at.Y) || room == Silo.Apron;
            Vector3 front = sideWall ? new Vector3(at.X - MathF.Sign(at.X) * 3f, Silo.PitY + 1.6f, at.Y) : new Vector3(at.X, Silo.PitY + 1.6f, at.Y - MathF.Sign(at.Y) * 3f);
            Assert.True(level.HasLineOfSight(sim.State, front, At(box), level.FindRoom(front, south)), $"Box {box + 1} cannot be seen from in front of it.");
        }

        // And there is nowhere in the pit to stand and shoot all four: it has to be gone round.
        int most = 0;
        for (float x = -9f; x <= 9f; x += 0.5f)
        {
            for (float z = -19f; z <= 9f; z += 0.5f)
            {
                Vector3 eye = new(x, Silo.PitY + 1.6f, z);
                int from = level.FindRoom(eye, south);
                int seen = from < 0 ? 0 : Enumerable.Range(0, Silo.Boxes.Count).Count(box => level.HasLineOfSight(sim.State, eye, At(box), from));
                most = Math.Max(most, seen);
            }
        }

        output.WriteLine($"The most junction boxes in sight from any one place in the pit: {most}.");
        Assert.InRange(most, 1, 3);

        // "Break them under fire": live, each of the first three that goes brings a pair out of a ready
        // room, and the fourth is what lets the shutter go.
        // (The player is stood in the lift and is kept alive: nobody comes for the dead.)
        GameSim live = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        void Live(float seconds, Func<bool> until)
        {
            for (int i = 0; i < seconds * 60f && !until(); i++)
            {
                live.Vitals.AddArmour(100f);
                live.Step(SilverSight.Sim.Input.PlayerCommand.Idle, CountdownTests.Step);
            }
        }

        foreach (int gantry in (int[])[3, 2, 1])
        {
            live.Devices.Status[CavesRun.Device(level, Silo.Terminal(gantry))].Opened = true;
            Live(0.2f, () => false);
        }

        Live(Silo.GateSeconds + GameSim.PartyHoldSeconds + 1f, () => live.PartiesOut >= 4);
        Assert.Equal(4, live.PartiesOut);
        (int Wave, string Call)[] ready =
        [
            (Silo.PartyReadyOne, "ONE BOX DOWN: TWO MORE, FROM THE WEST READY ROOM"), (Silo.PartyReadyTwo, "TWO BOXES DOWN: TWO MORE, FROM BESIDE THE BOOTH"),
            (Silo.PartyReadyThree, "THREE BOXES DOWN: THE LAST OF THEM, FROM THE WEST"),
        ];
        for (int box = 0; box < 3; box++)
        {
            Assert.Equal(box, live.Mission.DevicesDealtWith(live, "shutters"));
            Assert.DoesNotContain(ready[box].Call, live.Messages);
            live.Devices.Status[CavesRun.Device(level, Silo.Boxes[box])].State = DeviceState.Broken;
            Live(Silo.ReadyPartySeconds + 1f, () => live.PartiesOut >= 5 + box);
            Assert.Equal(5 + box, live.PartiesOut);
            Assert.Contains(ready[box].Call, live.Messages);
            FigureDef one = level.Def.Figures.First(figure => figure.Guard?.Wave == ready[box].Wave);
            Assert.StartsWith("ready.", one.Room);
            Assert.False(live.Figures.States[CavesRun.Figure(level, one.Id)].Absent);
            Assert.Equal(ObjectiveState.Open, live.Mission.StateOf("shutters"));
        }

        live.Devices.Status[CavesRun.Device(level, Silo.Boxes[3])].State = DeviceState.Broken;
        Live(0.5f, () => false);
        Assert.Equal(ObjectiveState.Done, live.Mission.StateOf("shutters"));
        Assert.Equal(4, live.Mission.DevicesDealtWith(live, "shutters"));
        Assert.Equal(7, live.PartiesOut);
    }

    [Fact]
    public void TheRoofComesInAsYouRunTheTrench_APieceAtATime_BehindYouAndAhead_AndWhoeverIsUnderOneIsHurt()
    {
        // R36: twelve pieces, where there were six, in a trench twice as long; and some land behind.
        Level level = CountdownTests.Build();
        FallDef[] falls = level.Def.Mission!.Falls;
        Assert.Equal(12, falls.Length);
        int[] pieces = [.. falls.Select(fall => CavesRun.Prop(level, fall.Prop))];
        Assert.All(pieces, piece => Assert.True(PropShape.Turned(level.Props[piece].Def), "A piece of the roof that is built into its room cannot be seen to fall."));

        // Until Varrick is gone none of it is there, wherever the player stands.
        GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(17f, Silo.PitY, 1f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        run.Wait(2f);
        Assert.Equal(0, sim.FallsBegun);
        Assert.All(pieces, piece => Assert.True(sim.State.PropGone[piece]));

        // He goes. The player is stood where the first lets go: it is on its way down behind them, above
        // head height and not yet in anybody's way; then it lands, with a noise, and is solid.
        CountdownEscapeTests.EndVarrick(sim, going: false);
        Assert.Equal(1, sim.FallsBegun);
        Assert.Contains("THE ROOF IS COMING IN", sim.Messages);
        run.Wait(0.1f);
        Assert.False(sim.State.PropGone[pieces[0]]);
        Assert.True(sim.State.PropLift[pieces[0]] > 2f && sim.State.PropAway(pieces[0]));
        Assert.True(sim.State.PropGone[pieces[1]]);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.RockFell);
        run.Wait(1.2f);
        Assert.Equal(0f, sim.State.PropLift[pieces[0]]);
        Assert.False(sim.State.PropAway(pieces[0]));
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.RockFell);
        Assert.Equal(100f, sim.Vitals.Health);

        // Each is let go from a stretch of the trench that is clear of where it lands, some behind and
        // some ahead; and the run is run all the way to the boat without being touched.
        int behind = falls.Where((fall, i) => fall.Box[0] > level.Props[pieces[i]].Def.Max.X).Count(), ahead = falls.Where((fall, i) => fall.Box[2] < level.Props[pieces[i]].Def.Min.X).Count();
        Assert.Equal(12, behind + ahead);
        Assert.True(behind >= 5 && ahead >= 5, $"{behind} land behind and {ahead} ahead.");
        CountdownPlayTests.OverSlab(sim);
        run.Walk(CountdownPlayTests.OutToTheBoat);
        run.Wait(0.5f);
        Assert.Equal(12, sim.FallsBegun);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(100f, sim.Vitals.Health);

        // Run in under one as it lets go, and you are hurt by it, a third of a life, and not killed.
        PropDef sixth = level.Props[pieces[5]].Def;
        GameSim under = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(sixth.Min.X - 0.6f, Silo.TrenchFloorAt(sixth.Min.X - 0.6f), (sixth.Min.Z + sixth.Max.Z) / 2f), -MathF.PI / 2f);
        under.Guards.Frozen = true;
        CavesRun slow = new(under);
        slow.SendSoldiersAway();
        CountdownEscapeTests.EndVarrick(under, going: false);
        Assert.Equal(1, under.FallsBegun);
        slow.Push(new Vector2(1f, 0f), 0.8f, () => under.Player.Position.X > sixth.Min.X + 0.4f);
        slow.Wait(1.5f);
        Assert.Contains(under.Events, e => e.Kind == SimEventKind.RockFell);
        Assert.InRange(under.Vitals.Health, 100f - Silo.RoofDamage - 0.5f, 100f - Silo.RoofDamage * Difficulty.Agent.DamageToYou * 0.5f);
        Assert.False(under.PlayerDead);
    }
}
