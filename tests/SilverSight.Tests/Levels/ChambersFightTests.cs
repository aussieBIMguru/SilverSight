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
/// The two parts of CHAMBERS that are meant to be fought (R44), with everyone live and a bot that shoots whoever
/// it sees (<see cref="LairFighter"/>): down to the crisis room and back up to the lounge, and everything after the
/// shot. It uses no cover and throws nothing, so what it wins a person wins. What lies between, the galleries and
/// the rows, is for somebody who creeps, and is walked by hand in <see cref="ChambersTests"/>.
/// </summary>
public sealed class ChambersFightTests(ITestOutputHelper output)
{
    private sealed record Run(bool Won, string Where, string Log, float Seconds);

    private static Run FightThrough(Level level, Difficulty difficulty, BotSkill skill, uint seed, bool fromTheShot)
    {
        GameSim sim = fromTheShot ? ChambersRun.InTheHall(difficulty.Name, z: 14f) : Bays.NewSim(level, Chambers.Bay, difficulty, seed: seed * 31u + 5u);
        LairFighter With(uint form, int weapon) => new(sim, skill, form, weapon) { PullsTheTrigger = true, MindsBystanders = true, EngageMetres = fromTheShot ? 25f : skill.AimErrorDegrees > 3f ? 11f : skill.AimErrorDegrees > 1f ? 18f : 45f, LeavesAlone = guard => guard.Def.Performs && sim.Standoff != StandoffStage.Broken };
        LairFighter bot = With(seed, 1);
        float before = 0f;
        List<string> log = [];
        string where = "the start";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} [{(done ? string.Empty : Spotters())}] at {sim.Seconds:0} s: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Guards.All.Count(g => g.Mind == GuardMind.Down)} lying, alarm {sim.Guards.AlarmOn}, hall {sim.Standoff} {sim.StandoffLostBy}, {sim.Weapons.Current?.Definition.Id} {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve}, at {sim.Player.Position:0.0}");
            return done;
        }

        const float below = Chambers.BaseY, ground = Chambers.GroundY, above = Chambers.UpperY;
        bool To(float y, params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z, floorY: y));
        bool Opened(string id) => sim.Devices.Status[TowerTests.Device(level, id)].Opened;
        bool Down(string[] ids) => ids.All(id => sim.Figures.States[ChambersRun.Figure(sim, id)] is { IsDown: true } or { Absent: true });
        bool Works(string device, (float X, float Z) from, (float X, float Z) at, float seconds)
        {
            for (int i = 0; i < 6 && !Opened(device); i++)
            {
                _ = To(below, from) && bot.Use(at.X, at.Z, 1.4f, seconds, () => Opened(device));
            }

            return Opened(device);
        }

        // Whatever has been picked up by now, if it is better.
        LairFighter Take(string gun)
        {
            before += bot.FightSeconds;
            return sim.Weapons.SlotOf(gun) >= 0 ? With(seed + 1000u, sim.Weapons.SlotOf(gun) + 1) : bot;
        }

        string Spotters() => string.Join(' ', sim.Guards.All.Where(g => g.HasSpotted && g.Mind != GuardMind.Down).Select(g => $"{level.Figures[g.Figure].Def.Id}{sim.Figures.States[g.Figure].Position:0.0}"));

        bool TheShot()
        {
            ChambersRun.ShootAt(sim, ChambersRun.ScreenMiddle(sim, Chambers.LeftScreen), () => sim.UntilTheWord <= 0f, () => sim.PlayerDead || sim.Standoff is StandoffStage.Broken or StandoffStage.Lost);
            return sim.Standoff == StandoffStage.Broken;
        }

        bool won;
        if (fromTheShot)
        {
            // With a gun off one of the men below, as anybody has by then.
            int krieg = sim.Weapons.Give(SilverSight.Sim.Weapons.Arsenal.Find("krieg")!, out _);
            sim.Weapons.AddAmmo(krieg, 90);
            won = Stage("the shot", TheShot)
                && Stage("the hostages", () => (bot = Take("krieg")).Hold(60f, () => sim.Mission.StateOf("hostages") == ObjectiveState.Done))
                && Stage("the leader", () => (bot.Hold(20f, () => Down([Chambers.Leader])) || To(ground, (0f, 9f))) && bot.Hold(20f, () => Down([Chambers.Leader])))
                && Stage("the great doors", () => To(ground, (0f, 30f)));
        }
        else
        {
            won = Stage("the kitchens", () => To(ground, (-52f, 38f), (-43f, 30f), (-36f, 29.1f), (-23f, 29.1f), (-23f, 18f), (-30.6f, 18f)) && bot.GoTo(-30.6f, 29f, floorY: below))
            && Stage("the passages below", () =>
            {
                bot = Take("krieg");
                return To(below, (-18f, 28.4f), (-4f, 28.4f));
            })
            && Stage("the panel", () => Works(Chambers.Panel, (1.6f, 27.3f), (1.6f, 26.4f), 12f))
            && Stage("the crisis room", () => To(below, (0f, 24.6f), (-7f, 24f), (-8.6f, 14f)))
            && Stage("the stores", () => To(below, (-16f, 12.4f), (-16f, 14f), (-16f, 15.6f)) && sim.HasGoggles)
            && Stage("the breaker", () => To(below, (-16f, 16.4f), (-16f, 14f), (-8.6f, 14f), (-7f, 24f), (7f, 24f), (8.6f, 14f)) && Works(Chambers.Breaker, (17f, 14f), (17.94f, 14f), 8f))
            && Stage("back out", () => To(below, (8.6f, 14f), (7f, 24f), (0f, 24.6f), (0f, 28.4f), (22f, 28.4f), (28.6f, 27f)))
            && Stage("the east stair", () => bot.GoTo(30.6f, 26f, floorY: above))
            && Stage("the lounge", () => To(above, (30.6f, 30f), (30f, 39.4f)));
        }

        if (fromTheShot)
        {
            log.Add($"  hostages {sim.Mission.StateOf("hostages")}: {string.Join(' ', Chambers.Hostages.Select(id => sim.People.PersonOf(ChambersRun.Figure(sim, id))).Select(p => $"{p!.State}{sim.Figures.States[p.Figure].Position:0.0}{(sim.Figures.States[p.Figure].IsDown ? " DOWN" : string.Empty)}"))}");
        }

        log.Add($"  SEIZED {(sim.People.PersonOf(ChambersRun.Figure(sim, Chambers.Hostages[1]))!.State)}");
        log.Add($"  {sim.Mission.Outcome}; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; {before + bot.FightSeconds:0} s with somebody in view");
        return new Run(won, where, string.Join(Environment.NewLine, log), (float)sim.Seconds);
    }

    [Theory]
    // The long way is a near thing, and sixteen goes at it said 4 or 8 for the same level: twice as many are steadier.
    [InlineData("agent", "average", false, 32, 12)]
    [InlineData("secret", "good", false, 32, 9)]
    [InlineData("covert", "near-perfect", false, 12, 4)]
    [InlineData("agent", "average", true, 16, 11)]
    [InlineData("secret", "good", true, 16, 10)]
    [InlineData("covert", "near-perfect", true, 12, 9)]
    public void TheLoudParts_CanBeFoughtThrough(string clearance, string player, bool fromTheShot, int runs, int atLeast)
    {
        Level level = ChambersRun.Build();
        Difficulty difficulty = Difficulty.Find(clearance);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        int asked = runs;
        runs = int.TryParse(Environment.GetEnvironmentVariable("SILVERSIGHT_FIGHT_RUNS"), out int more) ? more : runs;
        Run[] done = new Run[runs];

        // Side by side, but not so many that the rest of the suite starves.
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = FightThrough(level, difficulty, skill, (uint)i + 1u, fromTheShot));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "OUT" : "stopped in " + done[i].Where)} at {done[i].Seconds:0} s");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}: through {won} times in {runs}.");
        Assert.True(won * asked >= atLeast * runs, $"On {clearance} a player who is {player} got through {won} times in {runs}; {atLeast} were asked.");
    }
}