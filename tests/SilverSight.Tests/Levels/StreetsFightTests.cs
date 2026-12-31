using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// STREETS fought (R42): everyone live, and a bot that goes the whole way, does what the clearance asks and
/// shoots whoever it sees (<see cref="LairFighter"/>), but holds its fire while a bystander is in the way.
/// It uses no cover and throws nothing, so a row it wins a person wins.
/// </summary>
public sealed class StreetsFightTests(ITestOutputHelper output)
{
    /// <summary>One run.</summary>
    private sealed record Run(bool Won, string Where, string Log, float Seconds, int Harmed, string Why);

    private static Run FightThrough(Level level, Difficulty difficulty, BotSkill skill, uint seed, bool vans)
    {
        GameSim sim = Bays.NewSim(level, Streets.Bay, difficulty, seed: seed * 31u + 5u);
        LairFighter bot = new(sim, skill, seed, weapon: 2) { MindsBystanders = true };
        List<string> log = [];
        string where = "the start";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} at {sim.Seconds:0} s: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.PursuersSent} sent, {sim.Guards.All.Count(g => g.Mind == GuardMind.Down)} lying, {sim.Mission.Stats.CiviliansHarmed} harmed, {sim.Weapons.Current?.Definition.Id} {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}, at {sim.Player.Position:0.0}");
            return done;
        }

        bool To(float y, params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z, floorY: y));

        // It sidesteps in a fight, and can end one out of reach of what it was at: then it goes back.
        bool Work(string device, float x, float z, float atX, float atZ, Func<DeviceStatusView, bool> done)
        {
            int index = TowerTests.Device(level, device);
            bool Done() => done(new DeviceStatusView(sim.Devices.Status[index].Opened, sim.Devices.Status[index].Planted));
            for (int i = 0; i < 4 && !Done(); i++)
            {
                _ = To(0f, (x, z)) && bot.Use(atX, atZ, 1.1f, 9f, Done);
            }

            return Done();
        }

        bool Van(int index, float x, float z, (float X, float Z) back)
        {
            Vector3 at = level.Def.Devices[TowerTests.Device(level, Streets.VanCharges[index])].Position;
            return !vans || Stage($"van {index + 1}", () => Work(Streets.VanCharges[index], x, z, at.X, at.Z, status => status.Planted) && To(0f, back) && bot.Detonate());
        }

        const float first = 3.4f, office = 6.8f;
        bool won =
            Stage("the street", () => To(0f, StreetsRun.Street))
            && Stage("the arcade and the market", () => To(0f, (49.4f, 21f), (49.4f, 42f), (52.4f, 50.6f), (52.4f, 55.6f), (64f, 56.2f), (68f, 58f)))
            && Van(0, 80.8f, 55.7f, (86f, 62.4f))
            && Stage("the yard's gate", () => To(0f, (86f, 60f), (86f, 66.6f), (86f, 71f)))
            && Stage("the crossroads", () => To(0f, (98f, 76f), (98f, 97f), (102f, 104f)))
            && Van(1, 102.6f, 108.3f, (100f, 99.6f))
            && Stage("the exit street", () => To(0f, (98.7f, 107f), (98.7f, 114f), (100.6f, 122f)))
            && Stage("the park", () => To(0f, (100.6f, 127f), (102f, 134f), (91f, 141f), (86f, 146f)) && To(0f, (80f, 152f), (72f, 160f)))
            && Stage("the keeper's gate", () => Work(Streets.GateLock, 57f, 157.9f, 56.06f, 157.7f, status => status.Opened) && To(0f, (58f, 159f), (54f, 159.4f)))
            && Stage("the lanes", () => To(0f, (36f, 159.4f), (36f, 139.8f), (13.4f, 139.8f)))
            && Van(2, 13.5f, 126.2f, (13.4f, 136f))
            && Stage("the last lane", () => To(0f, (13.4f, 128f), (12.2f, 113f), (12.2f, 110f)))
            && Stage("the first stair", () => To(0f, (6.2f, 102f)) && To(first, (6.2f, 98.3f)))
            && Stage("the office", () => To(office, (6.2f, 102f)) && (bot.Hold(4f, () => false) | true) && To(office, (20.2f, 102f), (20.2f, 98.4f)))
            && Stage("the second stair", () => To(office * 1.5f, (20.2f, 98.4f)) && To(office * 2f, (20.2f, 103f)))
            && Stage("the roof", () => To(office * 2f, (9.6f, 106f)));

        // The mission ends as the pad is reached, a pace before the bot does.
        won = sim.Mission.Outcome == MissionOutcome.Complete;
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            log.Add($"  {sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        log.Add($"  {sim.Mission.Outcome}{(sim.Mission.FailedBecause is string why ? ", " + why : string.Empty)}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; {bot.FightSeconds:0} s with somebody in view, {bot.HeldFireSeconds:0} of them holding fire");
        return new Run(won, where, string.Join(Environment.NewLine, log), (float)sim.Seconds, sim.Mission.Stats.CiviliansHarmed,
            sim.PlayerDead ? "died in " + where : sim.Mission.FailedBecause is string failed ? "failed, " + failed : "stopped in " + where);
    }

    /// <summary>How something worked on stands.</summary>
    private readonly record struct DeviceStatusView(bool Opened, bool Planted);

    [Theory]
    [InlineData("agent", "average", 8, 4)]
    [InlineData("secret", "good", 8, 1)]
    [InlineData("covert", "near-perfect", 18, 6)]
    public void TheWholeWay_CanBeFoughtThrough(string clearance, string player, int runs, int atLeast)
    {
        Level level = StreetsRun.Build();
        Difficulty difficulty = Difficulty.Find(clearance);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        if (Environment.GetEnvironmentVariable("SILVERSIGHT_FIGHT_RUNS") is { Length: > 0 } more)
        {
            // Asked for more, to measure with: the share that is asked for stays the same.
            (atLeast, runs) = (atLeast * int.Parse(more) / runs, int.Parse(more));
        }

        Run[] done = new Run[runs];

        // Side by side, but not so many that the rest of the suite starves.
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = FightThrough(level, difficulty, skill, (uint)i + 1u, clearance != "agent"));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "OUT" : "stopped in " + done[i].Where)} at {done[i].Seconds:0} s, {done[i].Harmed} bystanders harmed");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}: out {won} times in {runs}.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} got out {won} times in {runs}; {atLeast} were asked. {string.Join("; ", done.Where(run => !run.Won).GroupBy(run => run.Why).Select(why => $"{why.Count()} {why.Key}"))}");
        Assert.True(clearance != "covert" || done.Any(run => run.Won && run.Harmed == 0), "Nobody finished on Covert with every bystander unharmed.");
    }
}