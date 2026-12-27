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
/// SIEGE fought (R41): everyone live, and a bot that goes the whole way, frees whom it can and shoots
/// whoever it sees (<see cref="LairFighter"/>). It lays no trip bombs, throws no grenade and uses no
/// cover, so a row it wins a person wins.
/// </summary>
public sealed class SiegeFightTests(ITestOutputHelper output)
{
    /// <summary>One run.</summary>
    private sealed record Run(bool Won, string Where, string Log, float Seconds, int Lost);

    private static Run FightThrough(Level level, Difficulty difficulty, BotSkill skill, uint seed, bool watch)
    {
        GameSim sim = Bays.NewSim(level, Siege.Bay, difficulty, seed: seed * 31u + 5u);
        LairFighter bot = new(sim, skill, seed);
        List<string> log = [];
        string where = "the start";
        bool Stage(string name, Func<bool> work)
        {
            where = name;
            bool done = work();
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} at {sim.Seconds:0} s: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, {sim.Guards.All.Count(g => g.Mind == GuardMind.Down && !g.Posed)} down, {sim.Weapons.Current?.Magazine}+{sim.Weapons.Current?.Reserve} rounds, at {sim.Player.Position:0.0}");
            if (!done)
            {
                // Who was there: a run that stops without dying is somebody in the way, more often than not.
                log.AddRange(sim.Guards.All.Where(g => !sim.Figures.States[g.Figure].Absent && Vector3.Distance(sim.Figures.States[g.Figure].Position, sim.Player.Position) < 3f).Select(g => $"    by {g.Id}, {g.Mind}, at {sim.Figures.States[g.Figure].Position:0.0}"));
                log.AddRange(sim.People.All.Where(p => !sim.Figures.States[p.Figure].Absent && Vector3.Distance(sim.Figures.States[p.Figure].Position, sim.Player.Position) < 3f).Select(p => $"    by {p.Def.Id}, {p.State}, at {sim.Figures.States[p.Figure].Position:0.0}"));
            }

            return done;
        }

        bool To(float y, params (float X, float Z)[] places) => places.All(place => bot.GoTo(place.X, place.Z, floorY: y));

        // It sidesteps in a fight, and can end one out of reach of what it was at: then it goes back.
        bool Steadily(float y, float x, float z, Func<bool> work)
        {
            bool done = false;
            for (int i = 0; i < 4 && !done; i++)
            {
                done = To(y, (x, z)) && work();
            }

            return done;
        }

        // Somebody who has been shot is walked past: the bot plays on, and the count says so.
        bool Free(string id, float x, float z)
        {
            Person person = sim.People.All.Single(who => who.Def.Id == id);
            Vector3 at = sim.Figures.States[person.Figure].Position;
            return Steadily(at.Y, x, z, () => bot.Use(at.X, at.Z, 0.9f, 5f, () => person.State != PersonState.Held));
        }

        bool Work(string device, float x, float z) => Steadily(sim.Player.Position.Y, sim.Player.Position.X, sim.Player.Position.Z, () => bot.Use(x, z, 1f, 9f, () => sim.Devices.Status[TowerTests.Device(level, device)].Opened));
        bool vests = difficulty.ArmourToFind;
        const float second = Archive.SecondY, first = Archive.FirstY, below = Archive.BelowY, top = Archive.TopTierY, floor = Archive.StacksY;
        bool won =
            Stage("the roof", () => To(Archive.RoofY, (10.5f, 1.5f), (10.5f, 14.9f)) && To(second, (1f, 14.9f), (1f, 12.5f)))
            && Stage("the reading room", () => To(second, (5f, 12.5f), (6.6f, 9.2f)) && Free(Siege.Others[0], 6.6f, 2.4f) && Free(Siege.Others[1], 5.6f, 2.2f))
            && Stage("the card index", () => To(second, (8.8f, 5.5f), (10.8f, 5.5f), (10.8f, 0.9f), (13.4f, 1f), (13.4f, 9f), (15f, 12.5f)))
            && Stage("the Chief's office", () => To(second, (25f, 12.5f), (25f, 9.5f)) && (!vests || To(second, (25f, 8f))) && Free(Siege.Hask, 27.6f, 5.4f))
            && Stage("down to the first floor", () => To(second, (15f, 10f), (10.8f, 1f), (5f, 12.5f), (1f, 12.5f)) && To(first, (8.55f, 12.5f), (5f, 12.5f)))
            && Stage("the typing pool", () => To(first, (5f, 10f)) && bot.Hold(3f, () => false) | true && To(first, (9f, 6.9f), (11.4f, 5.5f)))
            && Stage("Marsh's room", () => Free(Siege.Marsh, 16.4f, 2.8f) && To(first, (17.4f, 8.1f)) && Work(Siege.Files, 18.66f, 8.1f))
            && Stage("Hask's old office", () => To(first, (21f, 5.5f)) && Free(Siege.Others[2], 27.2f, 6.6f) && Free(Siege.Others[3], 27.2f, 8.2f))
            && Stage("the back stair", () => To(first, (25f, 12.5f), (20.85f, 12.5f)) && To(0f, (28.5f, 17.1f)) && To(below, (21f, 12.5f)))
            && Stage("the duty room", () => To(below, (25f, 12.5f), (25f, 10f)) && Free(Siege.Others[4], 27.4f, 3.8f) && Free(Siege.Quill, 28.4f, 3.7f))
            && (!watch || Stage("the surveillance", () => To(below, (7.6f, 12.5f), (7.6f, 16.2f)) && Work(Siege.Surveillance, 7.6f, 17.28f)))
            && Stage("the lobby", () => To(below, (11.5f, 12.5f), (11.5f, 19.2f)) && (!vests || To(below, (19.6f, 19.3f))) && To(top, (26.8f, 19.2f)))
            && Stage("the stacks", () => To(top, (26.2f, 16f), (26.2f, -0.6f), (3.8f, -0.6f), (3.8f, 16.8f), (1.5f, 19.2f)) && To(floor, (14.5f, 19.2f), (14.5f, 16.5f)))
            && Stage("the cage", () => To(floor, (18.9f, 9f), (15f, 5.4f), (15f, 7.8f), (13.4f, 8.3f)) && Work(Siege.Brake, 13.25f, 7.32f) && To(floor, (16.8f, 10.1f)))
            && Stage("back up the stacks", () => To(floor, (15f, 7.8f), (15f, 5.4f), (14.5f, 16.5f)) && To(top, (1.5f, 19.2f), (3.8f, -0.6f), (26.2f, -0.6f), (26.2f, 2f)))
            && Stage("the lift", () =>
            {
                WalkerBot climber = new(sim);
                return climber.WalkTo(28.9f, 2f) && climber.WalkTo(30.9f, 2f, SilverSight.Sim.Input.CommandButtons.Crouch) && climber.WalkTo(30.9f, 3.2f, seconds: 15f)
                    && climber.WalkTo(30.9f, 4.4f, seconds: 15f) && climber.WalkTo(28.6f, 4.4f, SilverSight.Sim.Input.CommandButtons.Crouch);
            })
            && Stage("the ground floor", () => To(0f, (27.6f, 7.4f), (22f, 7.4f), (18.4f, 5.5f), (11f, 5.5f), (8.6f, 5.5f), (8.6f, 2.8f), (5f, 2.4f), (5f, -2f)));
        // With everything done the mission ends on the doorstep, a pace before the bot does.
        won |= sim.Mission.Outcome == MissionOutcome.Complete;
        for (int i = 0; i < sim.Mission.Objectives.Count; i++)
        {
            log.Add($"  {sim.Mission.Objectives[i].Id}: {sim.Mission.StateOf(i)}");
        }

        log.Add($"  {sim.Mission.Outcome}{(sim.Mission.FailedBecause is string why ? ", " + why : string.Empty)}; {sim.People.HostagesSafe} safe, {sim.People.HostagesDead} dead; shots {sim.Mission.Stats.Shots}, hits {sim.Mission.Stats.Hits}; {bot.FightSeconds:0} s with somebody in view");
        return new Run(won, where, string.Join(Environment.NewLine, log), (float)sim.Seconds, sim.People.HostagesDead);
    }

    [Theory]
    [InlineData("agent", "average", 8, 4, true)]
    [InlineData("secret", "good", 8, 1, true)]
    [InlineData("covert", "near-perfect", 18, 6, true)]
    [InlineData("covert", "near-perfect", 18, 3, false)]
    public void TheWholeHouse_CanBeFoughtThrough(string clearance, string player, int runs, int atLeast, bool watch)
    {
        Level level = SiegeRun.Build();
        Difficulty difficulty = Difficulty.Find(clearance);
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        if (Environment.GetEnvironmentVariable("SILVERSIGHT_FIGHT_RUNS") is { Length: > 0 } more)
        {
            // Asked for more, to measure with: the share that is asked for stays the same.
            (atLeast, runs) = (atLeast * int.Parse(more) / runs, int.Parse(more));
        }

        Run[] done = new Run[runs];

        // Side by side, but not so many that the rest of the suite starves.
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = FightThrough(level, difficulty, skill, (uint)i + 1u, watch));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {clearance}/{player}: {(done[i].Won ? "OUT" : "stopped in " + done[i].Where)} at {done[i].Seconds:0} s, {done[i].Lost} hostages lost");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{clearance}/{player}{(watch ? string.Empty : ", surveillance left off")}: out {won} times in {runs}.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} got out {won} times in {runs}; {atLeast} were asked.");
    }
}
