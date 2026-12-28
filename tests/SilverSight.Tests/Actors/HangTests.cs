using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Men who stop part of the way down a rope over a drop and fight from it (R50).</summary>
public sealed class HangTests
{
    private const int Wave = 5;
    private const float Bottom = -40f, HangsAt = 0.8f, RopeX = 26f;
    private const string Remark = "That was rather dramatic.";

    /// <summary>A lit ledge, x 0 to 20, with a chasm forty metres deep beyond it and a rope over that.</summary>
    private static Level Chasm(int men = 1)
    {
        LevelBuilder b = new("hang-hall");
        b.Box("ledge", 0f, 0f, 20f, 12f, 0f, 9f, Look, r => r with { Ambient = Lit });
        b.Box("chasm", 20f, 0f, 34f, 12f, Bottom, 9f, Look, r => r with { Ambient = Lit });
        b.Link("ledge", "chasm");
        b.Pad("rope", "chasm", new Vector3(RopeX, Bottom, 6f), 90f);
        for (int i = 0; i < men; i++)
        {
            b.Guard($"hang.{i}", "ledge", new Vector3(1f + i, 0f, 11f), -90f, new GuardDef(GuardKind.Soldier, Wave: Wave, Hidden: true));
        }

        b.Mission = new MissionDef("Test")
        {
            Drops = [new DropDef(Wave, [new DropLine("rope", 8.6f) { HangsAtY = HangsAt }]) { Box = [0f, 0f, 20f, 12f] }],
            Cues = [new RadioCueDef(Remark) { WhenFallen = true, AfterSeconds = 2f }],
        };
        return TestLevels.Built(b);
    }

    private static GameSim Sprung(int men = 1, GuardTuning? tuning = null) =>
        new(Chasm(men), new Vector3(8f, 0f, 6f), -90f * MathF.PI / 180f, loadout: [Arsenal.Longacre], guardTuning: tuning ?? Quiet);

    private static bool Hanging(GameSim sim, int guard) => sim.Guards.All[guard].Drop == DropStage.Hanging;

    [Fact]
    public void HeStopsPartOfTheWay_FacesYou_AndNeverComesDown_WhileYouMoveAbout()
    {
        GameSim sim = Sprung();
        Assert.True(RunUntil(sim, () => Hanging(sim, 0), 8f) > 0f);
        for (int i = 0; i < 60 * 12; i++)
        {
            // From one end of the ledge to the other, and out of his sight and back.
            sim.Player.Place(sim.Level, new Vector3(8f, 0f, i / 60 % 4 < 2 ? 1.5f : 10.5f), -MathF.PI / 2f);
            sim.Step(PlayerCommand.Idle, Step);
            Assert.True(Hanging(sim, 0));
            Assert.Equal(HangsAt, Body(sim, 0).Position.Y, 2);
            Assert.Equal(RopeX, Body(sim, 0).Position.X, 2);
        }

        Run(sim, 1f);
        Vector3 to = sim.Player.Position - Body(sim, 0).Position;
        float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Body(sim, 0).Yaw, MathF.Tau);
        Assert.InRange(MathF.Abs(off), 0f, 0.05f);

        // The rope ends a little below his boots, not at the bottom of the chasm.
        Assert.InRange(sim.DropRopes[0].BottomY, HangsAt - 4f, HangsAt - 0.5f);
    }

    [Fact]
    public void HeFiresFromTheRope_InBursts_AndHitsNowAndThen()
    {
        GameSim sim = Sprung(tuning: GuardTuning.Default with { RifleDamage = 0.01f });
        int fired = 0, gaps = 0, struck = 0;
        double last = 0;
        RunUntil(sim, () =>
        {
            foreach (SimEvent e in sim.Events.Where(e => e.Kind == SimEventKind.GuardFired))
            {
                Assert.True(Hanging(sim, 0));
                Assert.InRange(e.Position.Y, HangsAt + 1f, HangsAt + 2f);
                gaps += fired > 0 && sim.Seconds - last > 0.4 ? 1 : 0;
                (fired, last) = (fired + 1, sim.Seconds);
            }

            struck += sim.Events.Count(e => e.Kind == SimEventKind.BulletHit && e.Subject == -1 && e.Detail == (int)SurfaceKind.Flesh);
            sim.Events.Clear();
            return false;
        }, 20f);
        Assert.InRange(struck, 1, fired - 1);
        Assert.True(fired > 15, $"He fired {fired} times in twenty seconds.");
        Assert.True(gaps > 3, $"{gaps} pauses among {fired} rounds.");
    }

    [Fact]
    public void Killed_HeFallsScreamingTheWholeWay_AndIsGone_AndSomebodyRemarksOnTheFirst()
    {
        GameSim sim = Sprung(2);
        Assert.True(RunUntil(sim, () => Hanging(sim, 0), 8f) > 0f);
        Clear(sim);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        SimEvent scream = Assert.Single(sim.Events, e => e.Kind == SimEventKind.FallScream);
        Assert.Equal(sim.Guards.All[0].Figure, scream.Subject);

        // In the air his arms and legs go on moving: he is not posed once and dropped.
        Run(sim, 0.7f);
        float arm = Body(sim, 0).Pose[BodyPart.UpperArmLeft].X;
        Run(sim, 0.2f);
        Assert.NotEqual(arm, Body(sim, 0).Pose[BodyPart.UpperArmLeft].X, 2);

        // The scream is as long as the fall.
        float more = RunUntil(sim, () => Body(sim, 0).Absent, 8f);
        Assert.InRange(more + 0.9f, scream.Amount - 0.1f, scream.Amount + 0.1f);
        Assert.InRange(scream.Amount, 2f, 5f);
        Assert.Contains(sim.Messages, line => line.Contains(Remark.ToUpperInvariant(), StringComparison.Ordinal));

        // The rope is free, so the next man comes down it, and nobody remarks on him.
        Clear(sim);
        Assert.True(RunUntil(sim, () => Hanging(sim, 1), 6f) > 0f);
        sim.Figures.Hurt(sim.Guards.All[1].Figure, 500f, sim.Seconds, sim.Events);
        Run(sim, 5f);
        Assert.True(Body(sim, 1).Absent);
        Assert.DoesNotContain(sim.Messages, line => line.Contains(Remark.ToUpperInvariant(), StringComparison.Ordinal));
    }

    [Fact]
    public void TwoMenAreNeverOnOneRopeOverADrop()
    {
        GameSim sim = Sprung(3);
        Assert.True(RunUntil(sim, () => Hanging(sim, 0), 8f) > 0f);
        Run(sim, 8f);
        Assert.True(Body(sim, 1).Absent && Body(sim, 2).Absent);
    }

    [Fact]
    public void HitInTheGunArmOrTheLeg_HeKeepsHisGunAndHisPlace_AndOnlyHoldsHisFire()
    {
        GameSim sim = Sprung();
        Assert.True(RunUntil(sim, () => Hanging(sim, 0), 8f) > 0f);
        GuardState guard = sim.Guards.All[0];
        foreach (BodyPart part in new[] { BodyPart.LowerArmRight, BodyPart.LowerLegLeft, BodyPart.LowerArmRight, BodyPart.Torso, BodyPart.LowerArmRight, BodyPart.LowerArmRight })
        {
            Run(sim, 1.5f);
            sim.Guards.OnShot(guard.Figure, new FigureHit(guard.Figure, HitZone.Limb, 5f, false), part, Vector3.Zero, Vector3.UnitX, sim.Player.Eye, 20f, sim.Events);
            Assert.True(guard.ReactionLeft > 0f);
            Run(sim, 0.1f);
            Assert.True(guard.Armed);
            Assert.True(Hanging(sim, 0));
            Assert.Equal(RopeX, Body(sim, 0).Position.X, 2);
        }

        Run(sim, 1f);
        Assert.Equal(BreachClips.RopeWait.Name, Body(sim, 0).ClipName);
    }

    [Fact]
    public void KnockedOutOnTheRope_HeFallsWithoutASound()
    {
        GameSim sim = Sprung();
        Assert.True(RunUntil(sim, () => Hanging(sim, 0), 8f) > 0f);
        Clear(sim);
        Assert.True(sim.Guards.OnStruck(sim.Guards.All[0].Figure, sim.Player.Position, sim.Seconds, sim.Events, certain: true));
        Assert.True(RunUntil(sim, () => Body(sim, 0).Absent, 8f) > 1f);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.FallScream);
    }
}
