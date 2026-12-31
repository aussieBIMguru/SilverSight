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
/// TRIAL's rescue from the last door to Quill's chair with everybody live (R47), by a bot that shoots whoever it sees
/// (<see cref="LairFighter"/>), presses both buttons, and hides from nobody. What it wins inside the time a person wins.
/// </summary>
public sealed class TrialFightTests(ITestOutputHelper output)
{
    private sealed record Run(bool Won, string Where, string Log, float Took);

    private static Run Rescue(string clearance, BotSkill skill, uint seed)
    {
        GameSim sim = TrialRun.AtTheRescue(clearance, 36f, 6f, _ => true);
        double from = sim.Seconds;
        LairFighter With(uint form, int weapon) => new(sim, skill, form, weapon) { PullsTheTrigger = true, MindsBystanders = true };
        LairFighter bot = With(seed, 1);
        List<string> log = [];
        string where = "the last door";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            double began = sim.Seconds;
            float health = sim.Vitals.Health + sim.Vitals.Armour;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} took {sim.Seconds - began:0} s and {health - sim.Vitals.Health - sim.Vitals.Armour:0}: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, beamed {sim.BeamedMen}, down {sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown)}, {sim.Weapons.Current?.Definition.Id}, at {sim.Player.Position:0.0}");
            return done;
        }

        bool To(params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z));
        bool Office()
        {
            if (!bot.Use(14.94f, 5.86f, 1.25f, 2f, () => sim.GunsOn))
            {
                return false;
            }

            foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Id.StartsWith("office", StringComparison.Ordinal)))
            {
                FigureState body = sim.Figures.States[guard.Figure];
                for (int i = 0; i < 40 && !body.IsDown && !body.Absent; i++)
                {
                    ChambersRun.ShootAt(sim, body.Position + Vector3.UnitY * 1.1f, () => false, () => body.IsDown, 0.3f);
                }
            }

            ChambersRun.Run(sim, 1f);
            return sim.GunsClear;
        }

        bool won = Stage("the last door", () => To((35.4f, 7.6f), (37f, 7.9f)))
            && Stage("the passage", () =>
            {
                bot = sim.Weapons.SlotOf("krieg") is >= 0 and int slot ? With(seed + 1000u, slot + 1) : bot;
                return To((36f, -8f));
            })
            && Stage("the parlour", () => To((36f, -11.4f), (41.4f, -27f)))
            && Stage("the red button", () => To((41.4f, -30.4f), (39.4f, -32.8f)) && bot.Use(38.46f, -33f, 1.25f, 2f, () => sim.BeamsLeft > 0f))
            && Stage("the beams", () => bot.Hold(6f, () => sim.BeamedMen >= 3) | true && To((37f, -31.4f), (26f, -32f), (15.6f, -31.4f)))
            && Stage("the range", () => To((9f, -30f), (9f, -26f), (14.4f, -7f)))
            && Stage("the counter", () => To((14.4f, -3f), (5f, -2f)))
            && Stage("the hall", () => To((5f, 2f), (8.6f, 5f)))
            && Stage("the glass", () => To((12.6f, 5.6f), (13.8f, 5.8f)) && Office())
            && Stage("the office", () => To((12.8f, 6.8f), (16.8f, 6.8f), (16.8f, 3.2f), (19.6f, 3.1f)) && bot.Use(20.8f, 2.4f, 1.2f, 3f, () => sim.People.IsOut(ChambersRun.Figure(sim, Trial.QuillHeld)))
                && bot.Use(20.8f, 3.8f, 1.2f, 3f, () => sim.Mission.StateOf("save") == ObjectiveState.Done));
        log.Add($"  {sim.Mission.Outcome} {sim.Mission.FailedBecause}");
        return new Run(won && sim.Mission.Outcome != MissionOutcome.Failed, where, string.Join(Environment.NewLine, log), (float)(sim.Seconds - from));
    }

    [Theory]
    [InlineData("agent", "average", 12, 5)]
    [InlineData("secret", "good", 12, 5)]
    [InlineData("covert", "near-perfect", 12, 3)]
    public void TheRescue_CanBeFoughtThrough_InTheTimeThereIs(string clearance, string player, int runs, int atLeast)
    {
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        Run[] done = new Run[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = Rescue(clearance, skill, (uint)i + 1u));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "SAVED" : "stopped in " + done[i].Where)} after {done[i].Took:0} s");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}: saved {won} times in {runs}, in {string.Join(' ', done.Where(run => run.Won).Select(run => run.Took.ToString("0")))} s.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} saved them {won} times in {runs}; {atLeast} were asked.");
    }
}
