using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// The <c>all</c> bay (R10 P1): the whole rig at once, with a bot that plays it from the boat landing to the
/// helipad and does every job on the way: the kit, the camera, three locked doors, the terminal, the safe,
/// the charge on the generator.
/// </summary>
/// <remarks>
/// The numbers asked for here are well inside what was measured over twelve seeds each (R10's progress log),
/// so a change that shifts the balance a little doesn't fail the build, and one that breaks the route does.
/// </remarks>
public sealed class WholeRigTests(ITestOutputHelper output)
{
    private const int Seeds = 8;

    private static RigRun Run(RigStyle style, BotSkill skill, string difficulty, RigTime time, uint seed)
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("all", time, -1, problems);
        Assert.Empty(problems);
        GameSim sim = Bays.NewSim(level, "all", Difficulty.Find(difficulty), seed);
        return new RigBot(sim, style, skill, seed).Infiltrate();
    }

    private (int Finished, int Silent, string Report) RunAll(RigStyle style, BotSkill skill, string difficulty, RigTime time, int seeds)
    {
        int finished = 0, silent = 0, died = 0;
        float health = 0f, armour = 0f, seconds = 0f;
        List<string> stuck = [];
        for (uint seed = 1; seed <= seeds; seed++)
        {
            RigRun run = Run(style, skill, difficulty, time, seed);
            finished += run.Finished ? 1 : 0;
            died += run.Died ? 1 : 0;
            silent += run.Finished && !run.AlarmRaised ? 1 : 0;
            health += run.Health / seeds;
            armour += run.Armour / seeds;
            seconds += run.Seconds / seeds;
            if (!run.Finished)
            {
                stuck.Add($"{seed}: {(run.Died ? "died at " : string.Empty)}{run.LastJob}");
            }
        }

        string report = $"{style} {skill.Name} {difficulty} {time}: finished {finished}/{seeds}, died {died}, no alarm {silent}, "
            + $"health {health:0} armour {armour:0}, {seconds:0} s | {string.Join("; ", stuck)}";
        output.WriteLine(report);
        return (finished, silent, report);
    }

    [Fact]
    public void TheWholeRig_HasNothingThatCanLockYouOut_FromTheLanding()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("all", RigTime.Day, -1, problems);

        Assert.Empty(problems);
        Assert.NotNull(level.FindPad(HalcyonRig.AllPad));
        Assert.True(level.RoomIndex(HalcyonRig.HelipadRoom) >= 0);
        Assert.Empty(LockCheck.Problems(level, HalcyonRig.AllPad));

        // Everyone is on it: the garrison's eleven, the barracks' six, the wing's two, and the dummies in their room.
        GameSim sim = Bays.NewSim(level, "all", Difficulty.SecretAgent);
        Assert.Equal(19, sim.Guards.All.Count(guard => !guard.Def.Dummy));
        Assert.Contains(sim.Guards.All, guard => guard.Id == "wing.guard.vault");
        Assert.Contains(sim.Guards.All, guard => guard.Id == "guard.officer");
    }

    [Fact]
    public void LoudOnAgent_AnOrdinaryPlayer_ClearsTheRig()
    {
        (int finished, _, string report) = RunAll(RigStyle.Loud, BotSkill.Average, "agent", RigTime.Day, Seeds);

        Assert.True(finished >= Seeds - 2, report);
    }

    [Fact]
    public void LoudOnAgent_ARegularPlayer_ClearsTheRig()
    {
        (int finished, _, string report) = RunAll(RigStyle.Loud, BotSkill.Good, "agent", RigTime.Day, Seeds);

        Assert.True(finished >= Seeds - 2, report);
    }

    [Fact]
    public void LoudOnCovertAgent_OnlyTheBest_ClearTheRig()
    {
        (int best, _, string bestReport) = RunAll(RigStyle.Loud, BotSkill.NearPerfect, "covert", RigTime.Day, Seeds);
        (int regular, _, string regularReport) = RunAll(RigStyle.Loud, BotSkill.Good, "covert", RigTime.Day, Seeds);

        Assert.True(best >= Seeds / 2, bestReport);

        // Over 48 seeds this bot finished 13 times before R39 and 6 after it, so two in these eight is what
        // it does and not a change. (The line was one, which the old guards met only by the luck of the seeds.)
        Assert.True(regular <= 2, regularReport);
    }

    [Theory]
    [InlineData(RigTime.Day)]
    [InlineData(RigTime.Night)]
    public void Quiet_TheRigCanBeClearedWithoutTheAlarmEverRinging(RigTime time)
    {
        (int finished, int silent, string report) = RunAll(RigStyle.Quiet, BotSkill.NearPerfect, "secret", time, Seeds);

        Assert.True(finished >= Seeds - 1, report);
        Assert.True(silent >= 2, report);
    }

    [Fact]
    public void TheSameSeed_PlaysTheSameRun()
    {
        RigRun once = Run(RigStyle.Loud, BotSkill.Good, "agent", RigTime.Day, 3);
        RigRun again = Run(RigStyle.Loud, BotSkill.Good, "agent", RigTime.Day, 3);

        Assert.Equal(once, again);
    }

    /// <summary>
    /// The whole table: every style, skill and difficulty over twelve seeds. Not a test: it takes most of a
    /// minute and asserts nothing. Take the Skip off to print it; R10's progress log holds the last one.
    /// </summary>
    [Fact(Skip = "A measurement, run by hand: prints how each kind of player fares on the whole rig.")]
    public void MeasureTheWholeTable()
    {
        foreach ((RigStyle style, BotSkill skill, string difficulty, RigTime time) in new[]
        {
            (RigStyle.Loud, BotSkill.Average, "agent", RigTime.Day),
            (RigStyle.Loud, BotSkill.Average, "secret", RigTime.Day),
            (RigStyle.Loud, BotSkill.Good, "agent", RigTime.Day),
            (RigStyle.Loud, BotSkill.Good, "secret", RigTime.Day),
            (RigStyle.Loud, BotSkill.Good, "covert", RigTime.Day),
            (RigStyle.Loud, BotSkill.NearPerfect, "secret", RigTime.Day),
            (RigStyle.Loud, BotSkill.NearPerfect, "covert", RigTime.Day),
            (RigStyle.Quiet, BotSkill.NearPerfect, "secret", RigTime.Day),
            (RigStyle.Quiet, BotSkill.NearPerfect, "secret", RigTime.Night),
            (RigStyle.Quiet, BotSkill.NearPerfect, "covert", RigTime.Night),
            (RigStyle.Quiet, BotSkill.Good, "secret", RigTime.Night),
        })
        {
            RunAll(style, skill, difficulty, time, 12);
        }
    }
}
