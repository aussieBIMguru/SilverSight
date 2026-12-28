using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// QUARRY fought with everybody live (R48), by a bot that keeps to the road, shoots whoever it sees and hides from
/// nobody (<see cref="LairFighter"/>): down it from the start, and up it once the bearings are copied.
/// </summary>
public sealed class QuarryFightTests(ITestOutputHelper output)
{
    /// <summary>The road from the relay to the truck, by the stretch.</summary>
    private static readonly (string Name, (float X, float Z)[] Places)[] Up =
    [
        ("the floor", [(90f, 65f), (100f, 54f), (92f, 49f)]),
        ("the first ramp", [(80f, 49f), (50f, 49f)]),
        ("the low bench", [(37f, 50f), (37f, 82f), (46f, 87f), (57f, 90.6f)]),
        ("the second ramp", [(57f, 91f), (62f, 93f), (97f, 93f)]),
        ("the middle bench", [(97f, 98f), (124f, 98f), (132f, 90f), (132f, 40f), (127f, 29f), (110f, 28f), (103f, 25f)]),
        ("the third ramp", [(98f, 25f), (63f, 25f)]),
        ("the high bench", [(63f, 16f), (36f, 14f), (13f, 20f), (13f, 104f), (24f, 110f), (56f, 111f), (57f, 117f)]),
        ("the last ramp", [(62f, 117f), (97f, 117f)]),
        ("the rim", [(97f, 125f), (74f, 126f), (44f, 126f), (12f, 125f), (8f, 116f), (8f, 67f)]),
    ];

    private sealed record Run(bool Won, string Where, string Log, float Took);

    private static Run Climb(string clearance, BotSkill skill, uint seed)
    {
        Level level = Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, []);
        GameSim sim = Bays.NewSimAt(level, Quarry.Bay, Difficulty.Find(clearance), new Vector3(94.6f, 0f, 68.8f), MathF.PI);

        // The bearings are his before anybody knows he is there.
        sim.Guards.Frozen = true;
        sim.Devices.Give(ItemKind.Quest, key: Quarry.Unlocked);
        for (int i = 0; i < 600 && sim.Mission.StateOf("bearings") != ObjectiveState.Done; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i > 5 ? CommandButtons.Use : CommandButtons.None }, 1f / 60f);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bearings"));
        sim.Guards.Frozen = false;
        return Go(sim, skill, seed, Up);
    }

    /// <summary>The height of the ground at a point: no two pieces of it lie one over another.</summary>
    internal static float Ground(Level level, float x, float z) =>
        level.Rooms.First(room => x >= room.Def.Outline.Min(corner => corner.X) && x <= room.Def.Outline.Max(corner => corner.X)
            && z >= room.Def.Outline.Min(corner => corner.Y) && z <= room.Def.Outline.Max(corner => corner.Y)).FloorAt(new Vector2(x, z));

    private static Run Go(GameSim sim, BotSkill skill, uint seed, (string Name, (float X, float Z)[] Places)[] way)
    {
        double from = sim.Seconds;
        int krieg = Math.Max(0, sim.Weapons.SlotOf("krieg"));
        LairFighter bot = new(sim, skill, seed, krieg + 1) { PullsTheTrigger = true };
        List<string> log = [];
        foreach ((string name, (float X, float Z)[] places) in way)
        {
            double began = sim.Seconds;
            float health = sim.Vitals.Health + sim.Vitals.Armour;
            bool done = places.All(place => bot.GoTo(place.X, place.Z, floorY: Ground(sim.Level, place.X, place.Z)));
            log.Add($"  {name}{(done ? string.Empty : " (STOPPED)")} took {sim.Seconds - began:0} s and {health - sim.Vitals.Health - sim.Vitals.Armour:0}: {sim.Vitals.Health:0}+{sim.Vitals.Armour:0}, down {sim.Guards.All.Count(guard => sim.Figures.States[guard.Figure].IsDown)}, heli {sim.HelicopterDoing(0)} {sim.HelicopterDoing(1)}, at {sim.Player.Position:0.0}");
            if (sim.Mission.Outcome == MissionOutcome.Complete)
            {
                break;
            }

            if (!done || sim.PlayerDead)
            {
                return new Run(false, name, string.Join(Environment.NewLine, log), (float)(sim.Seconds - from));
            }
        }

        return new Run(true, string.Empty, string.Join(Environment.NewLine, log), (float)(sim.Seconds - from));
    }

    [Theory]
    [InlineData("agent", "average", 12, 5)]
    [InlineData("secret", "good", 12, 5)]
    [InlineData("covert", "near-perfect", 12, 3)]
    public void TheWayUp_CanBeFought_WithEverySentryStillThere(string clearance, string player, int runs, int atLeast) =>
        Report("up", clearance, player, runs, atLeast, Climb);

    private void Report(string way, string clearance, string player, int runs, int atLeast, Func<string, BotSkill, uint, Run> play)
    {
        BotSkill skill = BotSkill.All.Single(candidate => candidate.Name == player);
        Run[] done = new Run[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => done[i] = play(clearance, skill, (uint)i + 1u));
        for (int i = 0; i < runs; i++)
        {
            output.WriteLine($"#{i + 1} {way} {clearance}/{player}: {(done[i].Won ? "THROUGH" : "stopped on " + done[i].Where)} after {done[i].Took:0} s");
            output.WriteLine(done[i].Log);
        }

        int won = done.Count(run => run.Won);
        output.WriteLine($"{way} {clearance}/{player}: through {won} times in {runs}, in {string.Join(' ', done.Where(run => run.Won).Select(run => run.Took.ToString("0")))} s.");
        Assert.True(won >= atLeast, $"On {clearance} a player who is {player} got {way} {won} times in {runs}; {atLeast} were asked.");
    }

    [Theory]
    [InlineData("agent", "average", 12, 5)]
    [InlineData("secret", "good", 12, 5)]
    [InlineData("covert", "near-perfect", 12, 3)]
    public void TheWayDown_CanBeFought(string clearance, string player, int runs, int atLeast) =>
        Report("down", clearance, player, runs, atLeast, static (difficulty, skill, seed) =>
        {
            GameSim sim = Bays.NewSim(Bays.BuildRig(Quarry.Bay, RigTime.Day, -1, []), Quarry.Bay, Difficulty.Find(difficulty));
            (string Name, (float X, float Z)[] Places)[] down = [.. Up.Reverse().Select(stretch => (stretch.Name, stretch.Places.Reverse().ToArray()))];
            down[0].Places = [(44f, 126f), (74f, 126f), (97f, 125f)];
            return Go(sim, skill, seed, down);
        });
}
