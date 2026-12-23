using System.Diagnostics;
using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// The whole rig's cost and staying power (R10 P2): a steady step allocates nothing, a step is quick, and
/// half an hour of everything at once leaves nobody stuck and nothing growing.
/// </summary>
public sealed class WholeRigSpeedTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim WholeRig(string difficulty = "secret", uint seed = 1)
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("all", RigTime.Day, -1, problems);
        Assert.Empty(problems);
        return Bays.NewSim(level, "all", Difficulty.Find(difficulty), seed);
    }

    private static void StepAndClear(GameSim sim, in PlayerCommand command)
    {
        sim.Step(command, Step);
        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
    }

    [Fact]
    public void SteadyPlayOnTheWholeRig_AllocatesNothing()
    {
        // Everyone on the rig going about his round, senses and all, and the player walking a circuit of the
        // landing: nothing here should ask the heap for anything.
        GameSim sim = WholeRig();
        PlayerCommand walk = new(new Vector2(0f, 1f), 0.02f, 0f, CommandButtons.Walk);
        for (int i = 0; i < 60 * 40; i++)
        {
            StepAndClear(sim, walk);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        const int steps = 60 * 60;
        for (int i = 0; i < steps; i++)
        {
            StepAndClear(sim, walk);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"{steps} steps of the whole rig allocated {allocated} bytes");
        Assert.True(allocated < 4096, $"{steps} steps of the whole rig allocated {allocated} bytes ({allocated / (float)steps:0.0} a step)");
    }

    [Fact]
    public void AStepOfTheWholeRig_IsWellInsideItsSixtiethOfASecond()
    {
        GameSim sim = WholeRig();
        for (int i = 0; i < 600; i++)
        {
            StepAndClear(sim, PlayerCommand.Idle);
        }

        const int steps = 6000;
        Stopwatch clock = Stopwatch.StartNew();
        for (int i = 0; i < steps; i++)
        {
            StepAndClear(sim, PlayerCommand.Idle);
        }

        double milliseconds = clock.Elapsed.TotalMilliseconds / steps;
        output.WriteLine($"a step of the whole rig takes {milliseconds:0.000} ms");

        // A sixtieth of a second is 16.7 ms and the picture needs most of it. A debug build on a busy
        // machine is allowed two; the figure in R10's log is what it really takes.
        Assert.True(milliseconds < 2.0, $"a step of the whole rig took {milliseconds:0.000} ms");
    }

    [Fact]
    public void HalfAnHourOfTheWholeRig_LeavesNobodyStuck_AndNothingGrowing()
    {
        GameSim sim = WholeRig("agent");
        int count = sim.Guards.All.Count;
        float[] nowhere = new float[count], worst = new float[count];
        long steps = 0;

        void Watch()
        {
            steps++;
            for (int i = 0; i < count; i++)
            {
                GuardState guard = sim.Guards.All[i];
                FigureState body = sim.Figures.States[guard.Figure];
                // (The message is only built when it is needed: this runs a hundred thousand times, and the
                // test is measuring what the sim allocates, not what its own checks do.)
                if (float.IsNaN(body.Position.X) || float.IsNaN(body.Position.Y) || float.IsNaN(body.Position.Z))
                {
                    Assert.Fail($"{guard.Id} is nowhere");
                }

                // Wanting to go somewhere and not moving. Waiting for a door is a second or so of that.
                bool held = guard.Mind is not (GuardMind.Down or GuardMind.Reserve) && guard.WishSpeed > 0f && !guard.Path.Done && guard.Speed < 0.05f;
                nowhere[i] = held ? nowhere[i] + Step : 0f;
                worst[i] = MathF.Max(worst[i], nowhere[i]);
            }
        }

        // Ten minutes of nothing: the garrison and the wing's two on their rounds, the player on the landing.
        for (int i = 0; i < 60 * 600; i++)
        {
            StepAndClear(sim, PlayerCommand.Idle);
            Watch();
        }

        Assert.False(sim.Guards.AlarmOn, "nobody should have raised the alarm with the player out of sight on the landing");
        Assert.All(sim.Guards.All, guard => Assert.NotEqual(GuardMind.Down, guard.Mind));

        // Then the loud way through all of it: a fight in every room, the alarm, both waves, the charge.
        RigRun run = new RigBot(sim, RigStyle.Loud, BotSkill.Good, 1) { AfterStep = Watch }.Infiltrate();
        output.WriteLine($"the bot's run in the middle: {run}");

        // And the rest of the half hour with whoever is left: searching, giving up, going back to their posts.
        long before = GC.GetAllocatedBytesForCurrentThread();
        long quietSteps = 0;
        while (steps < 60 * 1800)
        {
            StepAndClear(sim, PlayerCommand.Idle);
            Watch();
            quietSteps++;
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"the last {quietSteps / 60} s allocated {allocated} bytes; the longest anyone stood wanting to move was {worst.Max():0.0} s");
        for (int i = 0; i < count; i++)
        {
            Assert.True(worst[i] < 4f, $"{sim.Guards.All[i].Id} stood wanting to move for {worst[i]:0.0} s");
        }

        // Whoever is still up has come to rest: nobody is still hunting twenty minutes later.
        Assert.All(
            sim.Guards.All.Where(guard => guard.Mind is not (GuardMind.Down or GuardMind.Reserve) && !guard.Def.Dummy),
            guard => Assert.Contains(guard.Mind, new[] { GuardMind.Post, GuardMind.Patrol, GuardMind.Chat, GuardMind.Spotted, GuardMind.Search }));
        Assert.True(allocated < 64 * 1024, $"the last {quietSteps} steps allocated {allocated} bytes");
    }
}
