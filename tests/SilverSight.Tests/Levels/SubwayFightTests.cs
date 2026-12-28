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
/// SUBWAY fought from the street to Quill's door with everybody live (R46), by a bot that shoots whoever it sees
/// (<see cref="LairFighter"/>) and looks at the clock before it steps on a line. It uses no cover, throws nothing
/// and never creeps, so what it wins a person wins.
/// </summary>
public sealed class SubwayFightTests(ITestOutputHelper output)
{
    private sealed record Run(bool Won, string Where, string Log, float Seconds, int Struck);

    private static Run FightThrough(Level level, Difficulty difficulty, BotSkill skill, uint seed)
    {
        GameSim sim = Bays.NewSim(level, Subway.Bay, difficulty, seed: seed * 31u + 5u);
        LairFighter With(uint form, int weapon) => new(sim, skill, form, weapon) { PullsTheTrigger = true, MindsBystanders = true, FightsWhen = () => !TrainNear(sim, 5f) };
        LairFighter bot = With(seed, 1);
        float before = 0f;
        List<string> log = [];
        string where = "the start";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            float began = (float)sim.Seconds, health = sim.Vitals.Health + sim.Vitals.Armour;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} took {sim.Seconds - began:0} s and {health - sim.Vitals.Health - sim.Vitals.Armour:0}: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Guards.All.Count(g => g.Mind == GuardMind.Down)} lying, alarm {sim.Guards.AlarmOn}, struck {sim.TrainStruck}, shocks {sim.Shocks}, {sim.Weapons.Current?.Definition.Id} {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}, at {sim.Player.Position:0.0}");
            return done;
        }

        bool To(params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z));
        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(level, id)].Opened;
        // From nook to nook, as anybody would who is being shot at with a train due: never a leg there isn't time for.
        bool Along(int line, params (float X, float Z)[] stops)
        {
            TrainDef train = level.Def.Trains[line];
            foreach ((float x, float z) in stops)
            {
                float leg = MathF.Abs(x - sim.Player.Position.X) / 4.5f + 2.5f;
                if (!bot.Hold(40f, () => MathF.Min(train.SecondsUntil(x, sim.Seconds, 1f), train.SecondsUntil(sim.Player.Position.X, sim.Seconds, 1f)) > leg) || !To((x, (train.Z0 + train.Z1) / 2f), (x, z)))
                {
                    return false;
                }
            }

            return true;
        }

        bool Gap(int line, float x0, float x1, float needed)
        {
            TrainDef train = level.Def.Trains[line];
            return bot.Hold(80f, () => MathF.Min(train.SecondsUntil(x0, sim.Seconds, 1f), train.SecondsUntil(x1, sim.Seconds, 1f)) > needed);
        }

        bool Works(string device, (float X, float Z) from, (float X, float Z) at, float seconds)
        {
            for (int i = 0; i < 6 && !Opened(device); i++)
            {
                _ = To(from) && bot.Use(at.X, at.Z, 1.4f, seconds, () => Opened(device));
            }

            return Opened(device);
        }

        // Whatever has been picked up by now, if it is better.
        void Take(string gun)
        {
            if (sim.Weapons.SlotOf(gun) >= 0)
            {
                before += bot.FightSeconds;
                bot = With(seed + 1000u, sim.Weapons.SlotOf(gun) + 1);
            }
        }

        bool Taken()
        {
            Take("krieg");
            return true;
        }

        // Up the ladder, the lamps on, and down again by the way it came.
        bool Cabin()
        {
            _ = To((105.4f, 10.4f), (106.6f, 9.2f), (109.4f, 9.2f), (109.6f, 10.8f));
            bool up = new WalkerBot(sim).WalkTo(106.8f, 10.8f, seconds: 12f) && Works(Subway.Signals, (99.2f, 10f), (98.06f, 10f), 4f);
            return up && bot.GoTo(107f, 10.8f) && new WalkerBot(sim).WalkTo(109.6f, 10.8f, seconds: 8f) && bot.GoTo(109.4f, 9.2f, floorY: Subway.PlatformY) && To((106.6f, 9.2f), (105f, 10.8f), (103f, 10.75f));
        }

        bool won = Stage("the ticket hall", () => bot.GoTo(4.4f, 25.6f, floorY: Subway.HallY) && bot.GoTo(18f, 25f, floorY: Subway.HallY))
            && Stage("the escalators", () => bot.GoTo(18f, 9.6f, floorY: Subway.PlatformY) && To((16.4f, 9.6f)))
            && Stage("the platform", () =>
            {
                Take("krieg");
                return bot.GoTo(19.4f, 6.4f, floorY: Subway.PlatformY) && To((30f, 5f), (36.6f, 4.4f));
            })
            && Stage("the north line", () => Taken() && Gap(0, 36f, 50f, 6f) && To((36.4f, 1f)) && Along(0, (48f, -4.3f), (54f, 0.7f), (60f, -4.3f), (66f, 0.7f), (72f, -4.3f), (86f, 1.2f)))
            && Stage("the junction", () => To((92f, 4.6f), (92f, 7.8f), (96.4f, 10f), (103f, 10.75f)) && sim.Mission.StateOf("map") == ObjectiveState.Done)
            && (level.Def.Mission!.Objectives.Single(o => o.Id == "signals").From is not string from || Mission.RankOf(difficulty.Name) < Mission.RankOf(from) || Stage("the cabin", Cabin))
            && Stage("the south platform", () => Taken() && To((98.9f, 11.8f), (99.4f, 15.6f), (120.8f, 17f)))
            && Stage("the south line", () => Gap(1, 121f, 133f, 5f) && To((120.8f, 19.2f)) && Along(1, (131f, 19.3f), (141f, 19.3f), (151f, 19.3f), (163f, 24.4f)))
            && Stage("the lost station", () => To((182f, 27.6f), (195.6f, 29.4f), (205.9f, 31.6f)))
            && Stage("the tiles", () => Works(Subway.Tiles, (205.9f, 32.1f), (206.2f, 32.95f), 4f))
            && Stage("the shelter", () => To((205f, 34.6f), (205f, 44.4f), (208.4f, 54.8f), (200.4f, 50f), (190f, 50.2f)))
            && Stage("the bell", () => Works(Subway.Bell, (181.1f, 49.2f), (180.06f, 48.4f), 1f))
            && Stage("the locks", () => To((183.2f, 55.8f)) && bot.Hold(Subway.LocksSeconds + 10f, () => sim.DoorsLetGo >= 2))
            && Stage("in to Quill", () => To((181f, 50f), (177f, 50f)) && bot.Hold(20f, () => sim.DoorsLetGo >= 3) && To((171f, 50f), (165.2f, 50f)));
        // Finished, and not only alive at the end; on Covert, all but staying unseen, which nobody who shoots like this does.
        won = difficulty.Name == Difficulty.CovertAgent.Name ? won && level.Def.Mission!.Objectives.All(o => o.Id == "unseen" || sim.Mission.StateOf(o.Id) != ObjectiveState.Failed) && sim.Mission.StateOf("signals") == ObjectiveState.Done : sim.Mission.Outcome == MissionOutcome.Complete;
        log.Add($"  {sim.Mission.Outcome}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; {before + bot.FightSeconds:0} s with somebody in view; workers {sim.Mission.StateOf("workers")}");
        return new Run(won, where, string.Join(Environment.NewLine, log), (float)sim.Seconds, sim.TrainStruck);
    }

    private static bool TrainNear(GameSim sim, float seconds)
    {
        for (int line = 0; line < sim.Level.Def.Trains.Count; line++)
        {
            if (sim.OnLine(line, sim.Player.Room) && sim.Level.Def.Trains[line].SecondsUntil(sim.Player.Position.X, sim.Seconds, 1f) < seconds)
            {
                return true;
            }
        }

        return false;
    }

    [Theory]
    [InlineData("agent", "average", 16, 5)]
    [InlineData("secret", "good", 16, 5)]
    [InlineData("covert", "near-perfect", 12, 2)]
    public void TheWholeWay_CanBeFoughtThrough(string clearance, string player, int runs, int atLeast)
    {
        Level level = SubwayRun.Build();
        Difficulty difficulty = Difficulty.Find(clearance);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        int asked = runs;
        runs = int.TryParse(Environment.GetEnvironmentVariable("SILVERSIGHT_FIGHT_RUNS"), out int more) ? more : runs;
        Run[] done = new Run[runs];

        // Side by side, but not so many that the rest of the suite starves.
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = FightThrough(level, difficulty, skill, (uint)i + 1u));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "OUT" : "stopped in " + done[i].Where)} at {done[i].Seconds:0} s, {done[i].Struck} struck");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}: through {won} times in {runs}.");
        Assert.True(won * asked >= atLeast * runs, $"On {clearance} a player who is {player} got through {won} times in {runs}; {atLeast} were asked.");
    }
}