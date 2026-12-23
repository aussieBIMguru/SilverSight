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
/// The rig as a mission (R12 P4): its data is sound, it grows with the difficulty, and a bot can play it
/// from the dock to the helipad with the crew behind it.
/// </summary>
public sealed class RigMissionTests(ITestOutputHelper output)
{
    /// <summary>Set to 1 to print the whole table of skills against difficulties. It takes some minutes.</summary>
    private const string MeasureSwitch = "SILVERSIGHT_MEASURE";

    private static GameSim Sim(string difficulty, uint seed = 1)
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("all", RigTime.Day, -1, problems);
        Assert.Empty(problems);
        return Bays.NewSim(level, "all", Difficulty.Find(difficulty), seed);
    }

    private static RigRun Play(RigStyle style, BotSkill skill, string difficulty, uint seed) =>
        new RigBot(Sim(difficulty, seed), style, skill, seed) { PlaysTheMission = true, MostSeconds = 1100f }.Infiltrate();

    [Theory]
    [InlineData("agent", 4)]
    [InlineData("secret", 6)]
    [InlineData("covert", 7)]
    public void TheRigsMission_IsSound_AndGrowsWithTheDifficulty(string difficulty, int objectives)
    {
        GameSim sim = Sim(difficulty);

        Assert.Equal("Halcyon Platform", sim.Mission.Def!.Title);
        Assert.Empty(sim.Mission.Problems);
        Assert.Equal(objectives, sim.Mission.Objectives.Count);
        Assert.Equal(3, sim.Mission.ExitRooms.Count);
        Assert.Equal(2, sim.People.Hostages);
        Assert.Equal(3, sim.People.All.Count);
        Assert.Contains(sim.People.All, person => person.Captor >= 0 && sim.Guards.All[person.Captor].Id == "guard.mess");
        Assert.All(sim.People.All, person => Assert.True(sim.Level.Figures[person.Figure].Room >= 0));

        // Nothing is done, failed or given away by standing on the dock for ten seconds.
        for (int i = 0; i < 600; i++)
        {
            sim.Step(SilverSight.Sim.Input.PlayerCommand.Idle, 1f / 60f);
        }

        Assert.True(sim.Mission.CanBeCompleted);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.All(sim.People.All.Where(person => person.Def.Role == FigureRole.Hostage), person => Assert.Equal(PersonState.Held, person.State));
    }

    [Fact]
    public void OnlyTheWholeRig_IsAMission_TheOtherBaysAreJustPlaces()
    {
        Assert.Null(HalcyonRig.Build(out _, RigGuards.Garrison).Mission);
        Assert.Null(HalcyonRig.Build(out _, RigGuards.None).Mission);
        Assert.NotNull(HalcyonRig.Build(out _, RigGuards.All).Mission);
        Assert.DoesNotContain(HalcyonRig.Build(out _, RigGuards.Garrison).Figures, figure => figure.Role != FigureRole.None);
    }

    [Fact]
    public void OnAgent_TheBestPlayer_CompletesTheMission_WithTheCrewOnTheHelipad()
    {
        const int seeds = 4;
        int complete = 0;
        List<string> report = [];
        for (uint seed = 1; seed <= seeds; seed++)
        {
            GameSim sim = Sim("agent", seed);
            RigRun run = new RigBot(sim, RigStyle.Loud, BotSkill.NearPerfect, seed) { PlaysTheMission = true, MostSeconds = 1100f }.Infiltrate();
            complete += run.MissionComplete ? 1 : 0;
            string crew = string.Join("; ", sim.People.All.Where(person => person.Def.Role == FigureRole.Hostage).Select(person =>
                $"{person.Def.Id} {person.State} in {sim.Level.Rooms[sim.Figures.States[person.Figure].Room].Def.Id} at {sim.Figures.States[person.Figure].Position:0.0}"));
            report.Add($"seed {seed}: complete {run.MissionComplete}, crew {run.CrewSaved}/2, failed [{run.Failed}], last job '{run.LastJob}', {run.Seconds:0} s, died {run.Died}. {crew}");
        }

        output.WriteLine(string.Join(Environment.NewLine, report));

        // Asked for well under what was measured, so this fails on a broken mission and not on a shift in balance.
        Assert.True(complete >= 1, "Nobody completed the rig's mission:" + Environment.NewLine + string.Join(Environment.NewLine, report));
    }

    [Fact]
    public void OnCovertAgent_TheBestPlayerGoingQuietly_CanFinish()
    {
        // CAMPAIGN's rule for the hardest difficulty. When this was measured (quiet and near-perfect: 10
        // of 12; loud: 0 of 12) a found body sent a guard to the alarm, so going loud broke the alarm rule
        // every time. Since 23 Dec 2026 a body starts a search instead and only a guard who has seen you
        // rings it, so a loud run may now keep the rule: that half is no longer asserted, and the rig's
        // table wants measuring again.
        const int seeds = 3;
        int quiet = 0, loud = 0;
        for (uint seed = 1; seed <= seeds; seed++)
        {
            quiet += Play(RigStyle.Quiet, BotSkill.NearPerfect, "covert", seed).MissionComplete ? 1 : 0;
            RigRun noisy = Play(RigStyle.Loud, BotSkill.NearPerfect, "covert", seed);
            loud += noisy.MissionComplete ? 1 : 0;
        }

        Assert.True(quiet >= 1, "No quiet run completed the mission on Covert Agent.");
        Assert.True(loud <= seeds);
    }

    [Fact]
    public void TheSameSeed_PlaysTheSameMission()
    {
        Assert.Equal(Play(RigStyle.Loud, BotSkill.Good, "agent", 2), Play(RigStyle.Loud, BotSkill.Good, "agent", 2));
    }

    /// <summary>
    /// The table CAMPAIGN asks for: each skill on each difficulty, over a dozen seeds. Asserts nothing. Run
    /// with the environment variable SILVERSIGHT_MEASURE=1; R12's progress log holds the last one.
    /// </summary>
    [Fact]
    public void MeasureTheMission_WhenAskedTo()
    {
        if (Environment.GetEnvironmentVariable(MeasureSwitch) != "1")
        {
            return;
        }

        const int seeds = 12;
        foreach ((RigStyle style, BotSkill skill, string difficulty) in new[]
        {
            (RigStyle.Loud, BotSkill.Average, "agent"), (RigStyle.Loud, BotSkill.Good, "agent"), (RigStyle.Loud, BotSkill.NearPerfect, "agent"),
            (RigStyle.Loud, BotSkill.Average, "secret"), (RigStyle.Loud, BotSkill.Good, "secret"), (RigStyle.Loud, BotSkill.NearPerfect, "secret"),
            (RigStyle.Loud, BotSkill.Good, "covert"), (RigStyle.Loud, BotSkill.NearPerfect, "covert"),
            (RigStyle.Quiet, BotSkill.NearPerfect, "secret"), (RigStyle.Quiet, BotSkill.NearPerfect, "covert"),
        })
        {
            int complete = 0, route = 0, died = 0, crew = 0;
            float seconds = 0f;
            Dictionary<string, int> failed = [];
            for (uint seed = 1; seed <= seeds; seed++)
            {
                RigRun run = Play(style, skill, difficulty, seed);
                complete += run.MissionComplete ? 1 : 0;
                route += run.Finished ? 1 : 0;
                died += run.Died ? 1 : 0;
                crew += run.CrewSaved;
                seconds += run.Seconds / seeds;
                foreach (string id in run.Failed.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    failed[id] = failed.GetValueOrDefault(id) + 1;
                }
            }

            string line = $"{style,-5} {skill.Name,-12} {difficulty,-6}: mission {complete,2}/{seeds}, route {route,2}/{seeds}, died {died,2}, crew {crew,2}/{seeds * 2}, "
                + $"{seconds,4:0} s, failed: {string.Join(" ", failed.OrderByDescending(pair => pair.Value).Select(pair => $"{pair.Key} x{pair.Value}"))}";
            output.WriteLine(line);
            Console.WriteLine(line);
        }
    }
}
