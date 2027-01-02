using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using SilverSight.Tests.Levels;
using Xunit.Abstractions;

namespace SilverSight.Tests.Achievements;

/// <summary>HOT START (R68): four of FREIGHTER's guards in the first eight seconds (Gavin: "given you get dropped in front of that many"; it was four seconds, "too short to achieve"). That it can be done, and that it is counted.</summary>
public sealed class HotStartTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    /// <summary>The fastest this one turns, in radians a step: about 340 degrees a second, which a quick hand does easily.</summary>
    private const float Turn = 0.1f;

    /// <summary>Seconds on a head before it fires.</summary>
    private const float Settles = 0.1f;

    /// <summary>It fires in short bursts, as anybody does who wants to hit: seconds on the trigger, and off it.</summary>
    private const float Burst = 0.18f, Rest = 0.2f;

    /// <summary>Shoots whoever is up and in sight, the nearest to its aim first, from where it was put. Returns how many it has killed by the achievement's time.</summary>
    private int Shoot(GameSim sim, float waits)
    {
        int target = -1, killed = 0;
        float on = 0f;
        while (sim.Mission.Stats.Seconds < AchievementWatch.HotStartSeconds + 4f &&!sim.PlayerDead)
        {
            PlayerCommand command = PlayerCommand.Idle;
            if (sim.Seconds >= waits)
            {
                if (target < 0 || sim.Figures.States[target].IsDown)
                {
                    target = Nearest(sim);
                    on = 0f;
                }

                if (target >= 0)
                {
                    Vector3 to = sim.Figures.States[target].Position + Vector3.UnitY * 1.62f - sim.ViewEye;
                    float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - sim.Player.Pitch;
                    on = MathF.Abs(yaw) < 0.01f && MathF.Abs(pitch) < 0.01f ? on + Step : 0f;
                    command = command with { LookYaw = Math.Clamp(yaw, -Turn, Turn), LookPitch = Math.Clamp(pitch, -Turn, Turn), Buttons = on > Settles && (on - Settles) % (Burst + Rest) < Burst ? CommandButtons.Fire : CommandButtons.None };
                }
            }

            sim.Step(command, Step);
            if (sim.Events.Any(e => e.Kind == SimEventKind.ShotFired))
            {
                output.WriteLine($"{sim.Mission.Stats.Seconds:0.00} s: fired at {(target >= 0 ? sim.Level.Def.Figures[target].Id : "nobody")}, head {sim.LastShot.Head}, struck {sim.LastShot.Struck}");
            }

            foreach (SimEvent happened in sim.Events.Where(e => e.Kind == SimEventKind.FigureDown))
            {
                killed += sim.Mission.Stats.Seconds <= AchievementWatch.HotStartSeconds ? 1 : 0;
                output.WriteLine($"{sim.Mission.Stats.Seconds:0.00} s: {sim.Level.Def.Figures[happened.Subject].Id}");
            }

            sim.Events.Clear();
            sim.Messages.Clear();
        }

        return killed;
    }

    private static int Nearest(GameSim sim)
    {
        Vector3 aim = Spectator.Forward(sim.Player.Yaw, sim.Player.Pitch);
        int best = -1;
        float most = 0f;
        foreach (SilverSight.Sim.Actors.GuardState guard in sim.Guards.All)
        {
            FigureStateOf(guard.Figure, out Vector3 head, out bool there);
            float along = Vector3.Dot(Vector3.Normalize(head - sim.ViewEye), aim);
            if (there && along > most && Vector3.Distance(head, sim.ViewEye) < 40f && sim.Level.HasLineOfSight(sim.State, sim.ViewEye, head, sim.Player.Room))
            {
                (best, most) = (guard.Figure, along);
            }
        }

        return best;

        void FigureStateOf(int figure, out Vector3 head, out bool there)
        {
            head = sim.Figures.States[figure].Position + Vector3.UnitY * 1.62f;
            there = !sim.Figures.States[figure].IsDown && !sim.Figures.States[figure].Absent;
        }
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void ItCanBeDone_FromWhereTheMissionStarts_WithWhatItIssues(string clearance)
    {
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Find(clearance));

        // Nobody fires before there is anything to see: the picture comes up out of black.
        int killed = Shoot(sim, waits: 1f);
        Assert.True(killed >= AchievementWatch.HotStartGuards, $"{killed} by {AchievementWatch.HotStartSeconds} s");
        Assert.Contains("freighter.hot", sim.Feats.Earned);
    }

    [Fact]
    public void AMomentLateIsTooLate()
    {
        Level level = FreighterTests.Build();
        GameSim sim = Bays.NewSim(level, Freighter.Bay, Difficulty.Agent);
        Assert.InRange(Shoot(sim, waits: AchievementWatch.HotStartSeconds - 0.4f), 0, AchievementWatch.HotStartGuards - 1);
        Assert.DoesNotContain("freighter.hot", sim.Feats.Earned);
    }
}
