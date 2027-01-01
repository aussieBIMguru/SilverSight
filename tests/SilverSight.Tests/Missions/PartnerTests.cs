using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Somebody who fights beside the player and works at panels (R57), each rule in a hall of its own.</summary>
public sealed class PartnerTests
{
    private static readonly PlayerCommand Ahead = PlayerCommand.Idle with { Move = new Vector2(0f, 1f) };
    private static readonly ObjectiveDef Begun = new("begun", ObjectiveKind.Reach, "Begin") { Targets = ["hall"] };
    private static readonly ObjectiveDef Door = new("door", ObjectiveKind.Hold, "Cover the work") { After = "begun" };
    private static readonly PartnerJobDef Job = new("door", "panel") { After = "begun", Seconds = [6f], Call = "Cover me.", Stopped = ["They are on me."] };

    private static GameSim At(PartnerDef partner, Vector3 player, Action<LevelBuilder>? extras = null, Difficulty? difficulty = null, GuardTuning? tuning = null) =>
        new(Hall(b =>
        {
            b.Ally("friend", "hall", new Vector3(4f, 0f, 5f), -90f, "guard");
            b.Pad("panel", "hall", new Vector3(20f, 0f, 9.2f), 180f);
            b.Mission = new MissionDef("Partner") { Objectives = [Begun, Door], Partner = partner };
            extras?.Invoke(b);
        }), player, -MathF.PI / 2f, guardTuning: tuning ?? Quiet, difficulty: difficulty);

    private static int Who(GameSim sim, string id) => sim.Level.Figures.ToList().FindIndex(one => one.Def.Id == id);

    private static FigureState Friend(GameSim sim) => sim.Figures.States[Who(sim, "friend")];

    [Fact]
    public void TheyComeAlongBehind_AndAreNeverFarOff()
    {
        GameSim sim = At(new PartnerDef("friend", "begun"), new Vector3(8f, 0f, 5f));
        Run(sim, 1f);
        Assert.True(sim.PartnerIn);
        Run(sim, 5f, Ahead);
        Assert.True(sim.Player.Position.X > 25f, $"walked to {sim.Player.Position}");
        Run(sim, 3f);
        Assert.InRange(Vector3.Distance(Friend(sim).Position, sim.Player.Position), 1f, 6f);
    }

    /// <summary>Before the player has walked anywhere there is no way behind to follow: they used to come and stand in the player (R67, seen in a picture).</summary>
    [Fact]
    public void ToAPlayerWhoStandsStill_TheyComeNear_AndNotOnTop()
    {
        GameSim sim = At(new PartnerDef("friend", "begun"), new Vector3(14f, 0f, 5f));
        Run(sim, 8f);
        Assert.True(sim.PartnerIn);
        Assert.InRange(Vector3.Distance(Friend(sim).Position, sim.Player.Position), 1.5f, 5f);
    }

    [Fact]
    public void LeftFarBehind_TheyAreBroughtUpOutOfSight()
    {
        GameSim sim = At(new PartnerDef("friend", "begun") { CatchUpMetres = 10f }, new Vector3(8f, 0f, 5f));
        Run(sim, 0.5f);
        for (int i = 0; i < 20; i++)
        {
            sim.Player.Place(sim.Level, new Vector3(9f + i * 1.4f, 0f, 5f), -MathF.PI / 2f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Run(sim, 0.5f);
        Assert.True(sim.PartnerBroughtUp > 0);
        Assert.InRange(Vector3.Distance(Friend(sim).Position, sim.Player.Position), 3f, 10f);
    }

    /// <summary>Looked at, they come on their own feet however far it is.</summary>
    [Fact]
    public void LeftFarBehind_ButWatched_TheyAreNotMoved()
    {
        GameSim sim = At(new PartnerDef("friend", "begun") { CatchUpMetres = 10f }, new Vector3(8f, 0f, 5f));
        Run(sim, 0.5f);
        for (int i = 0; i < 20; i++)
        {
            sim.Player.Place(sim.Level, new Vector3(9f + i * 1.4f, 0f, 5f), MathF.PI / 2f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Run(sim, 0.5f);
        Assert.Equal(0, sim.PartnerBroughtUp);
    }

    [Fact]
    public void AtThePanel_TheWorkTakesItsSeconds_AndTheObjectiveIsDone()
    {
        GameSim sim = At(new PartnerDef("friend", "begun") { Jobs = [Job] }, new Vector3(8f, 0f, 5f));
        float begun = RunUntil(sim, () => sim.PartnerWorking, 10f);
        Assert.True(begun > 0f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Cover me.");
        float done = RunUntil(sim, () => sim.Mission.StateOf("door") == ObjectiveState.Done, 10f);
        Assert.InRange(done, 5.8f, 6.3f);
    }

    /// <summary>A man beside them stops the work and is shot for it; what was done is not lost.</summary>
    [Fact]
    public void AManOnTopOfThem_StopsTheWork_ButLosesNoneOfIt()
    {
        GameSim sim = At(new PartnerDef("friend", "begun") { Jobs = [Job], HitChance = 0f }, new Vector3(8f, 0f, 5f),
            b => b.Guard("man", "hall", new Vector3(36f, 0f, 9f), 90f, new GuardDef()));
        RunUntil(sim, () => sim.PartnerProgress > 0.3f, 12f);
        int man = Who(sim, "man");
        sim.Figures.Place(man, new Vector3(22f, 0f, 8f), MathF.PI / 2f, 0);
        Run(sim, 0.1f);
        float kept = sim.PartnerProgress;
        Assert.Equal((1, false), (sim.PartnerStops, sim.PartnerWorking));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "They are on me.");
        sim.Figures.Hurt(man, 10000f, sim.Seconds, sim.Events);
        Run(sim, 1f);
        Assert.Equal(kept, sim.PartnerProgress);
        RunUntil(sim, () => sim.Mission.StateOf("door") == ObjectiveState.Done, 10f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("door"));
    }

    [Fact]
    public void TheyDoNotGoNearIt_UntilItsDroneGunIsBroken()
    {
        DroneGunDef gun = new("gun", "hall", new Vector3(30f, 2f, 9.5f)) { RestYawDegrees = 90f, Damage = 0f, RangeMetres = 40f, ArcDegrees = 180f };
        GameSim sim = At(new PartnerDef("friend", "begun") { Jobs = [Job with { DroneGuns = ["gun"] }] }, new Vector3(8f, 0f, 5f),
            b => b.Mission = b.Mission! with { DroneGuns = [gun] });
        Run(sim, 8f);
        Assert.Equal((false, 0f, 0), (sim.PartnerWorking, sim.PartnerProgress, sim.PartnerJob));
        Assert.True(Vector3.Distance(Friend(sim).Position, sim.Player.Position) < 8f);
        Assert.Equal(PartnerDoing.WaitsForGuns, sim.PartnerDoes);

        // And with it broken, they do.
        sim.Explode(sim.DroneGunAt(0), 2f, 10000f);
        Assert.True(RunUntil(sim, () => sim.PartnerWorking, 10f) > 0f);
    }

    [Fact]
    public void MenComeAsTheWorkGoesOn()
    {
        GameSim sim = At(new PartnerDef("friend", "begun") { HitChance = 0f, Jobs = [Job with { Waves = [new PartnerWaveDef(0.5f, 3)] }] }, new Vector3(8f, 0f, 5f),
            b => b.Guard("late", "hall", new Vector3(38f, 0f, 1f), 90f, new GuardDef(Wave: 3, Hidden: true)));
        int late = Who(sim, "late");
        RunUntil(sim, () => sim.PartnerProgress > 0.45f, 12f);
        Assert.True(sim.Figures.States[late].Absent);
        RunUntil(sim, () => sim.PartnerProgress > 0.55f, 3f);
        Assert.False(sim.Figures.States[late].Absent);
    }

    [Fact]
    public void TheyShootWhoeverIsNearest()
    {
        GameSim sim = At(new PartnerDef("friend", "begun"), new Vector3(8f, 0f, 5f), b => b.Guard("man", "hall", new Vector3(20f, 0f, 5f), 90f, new GuardDef()));
        Assert.True(RunUntil(sim, () => sim.Figures.States[Who(sim, "man")].IsDown, 12f) > 0f);
    }

    /// <summary>Gavin: hurt only on Covert Agent.</summary>
    [Fact]
    public void OnlyTheHardestClearance_CanLoseThem_AndLosingThemLosesIt()
    {
        PartnerDef partner = new("friend", "begun") { HurtFrom = "covert", Health = 60f, HitChance = 0f, GuardHitChance = 1f, LostWhy = "LOST", Jobs = [Job with { Seconds = [60f] }] };
        void Man(LevelBuilder b)
        {
            b.Guard("man", "hall", new Vector3(18f, 0f, 5f), 90f, new GuardDef());
            b.Prop("block", "hall", new Vector3(2f, 0f, 0f), new Vector3(2.5f, 3f, 3f), "concrete_wall");
        }

        GameSim secret = At(partner, new Vector3(1f, 0f, 1f), Man, Difficulty.SecretAgent), covert = At(partner, new Vector3(1f, 0f, 1f), Man, Difficulty.CovertAgent);
        Run(secret, 12f);
        Run(covert, 12f);
        Assert.True(Friend(secret).IsAlive);
        Assert.Contains(secret.Events, one => one.Kind == SimEventKind.GuardFired && one.Subject == Who(secret, "man"));
        Assert.False(Friend(covert).IsAlive, $"health {Friend(covert).Health}, unhurt {Friend(covert).Unhurt}, at {Friend(covert).Position}, fired {covert.Events.Count(one => one.Kind == SimEventKind.GuardFired)}, struck {covert.Events.Count(one => one.Kind == SimEventKind.BulletHit && one.Subject == Who(covert, "friend"))}, player {covert.Vitals.Health}");
        Assert.Equal((MissionOutcome.Failed, "LOST"), (covert.Mission.Outcome, covert.Mission.EndedBy));
    }

    [Fact]
    public void ThePlayersRoundsGoByThem()
    {
        GameSim sim = new(Hall(b =>
        {
            b.Ally("friend", "hall", new Vector3(12f, 0f, 5f), -90f, "guard");
            b.Guard("man", "hall", new Vector3(16f, 0f, 5f), -90f, new GuardDef(Dummy: true));
            b.Pad("panel", "hall", new Vector3(12f, 0f, 5f), -90f);
            b.Mission = new MissionDef("Partner") { Objectives = [Begun, Door], Partner = new PartnerDef("friend", "begun") { HurtFrom = "agent", HitChance = 0f, Jobs = [Job with { Seconds = [60f] }] } };
        }), new Vector3(8f, 0f, 5f), -MathF.PI / 2f, loadout: [SilverSight.Sim.Weapons.Arsenal.Crimson8], guardTuning: Quiet);
        Run(sim, 1.5f);
        float before = Friend(sim).Health;
        for (int i = 0; i < 300; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i % 30 < 3 ? CommandButtons.Fire : CommandButtons.None }, Step);
        }

        Assert.Equal(before, Friend(sim).Health);
        Assert.True(sim.Figures.States[Who(sim, "man")].Health < 100f);
    }

    [Fact]
    public void WhoeverThePlayerWillNotShoot_TheyDo_AndSaySo()
    {
        PartnerDef partner = new("friend", "begun") { End = new PartnerEndDef("him", "begun") { Seconds = 5f, Pad = "panel", Line = "Done." } };
        GameSim sim = At(partner, new Vector3(8f, 0f, 5f), b => b.Figure("him", "hall", new Vector3(20f, 0f, 3f), 0f, "idle", "guard"));
        Run(sim, 4.5f);
        FigureState him = sim.Figures.States[Who(sim, "him")];
        Assert.False(him.IsDown);

        // Turned to them with the gun up before it is fired, and not in one step (Gavin: "he doesnt really aim at him").
        float most = 0f, yaw = Friend(sim).Yaw, off = 0f;
        RunUntil(sim, () =>
        {
            most = MathF.Max(most, MathF.Abs(MathF.IEEERemainder(Friend(sim).Yaw - yaw, MathF.Tau)));
            yaw = Friend(sim).Yaw;
            Vector3 to = him.Position - Friend(sim).Position;
            off = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - yaw, MathF.Tau));
            return him.IsDown;
        }, 6f);
        Assert.True(him.IsDown);
        Assert.True(most < 0.3f, $"turned {most:0.00} radians in a step");
        Assert.True(off < 0.1f, $"fired {off:0.00} radians off");
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Done.");
    }

    [Fact]
    public void SomebodyAlreadyDealtWith_IsLeftAlone()
    {
        PartnerDef partner = new("friend", "begun") { End = new PartnerEndDef("him", "begun") { Seconds = 3f, Pad = "panel", Line = "Done." } };
        GameSim sim = At(partner, new Vector3(8f, 0f, 5f), b => b.Figure("him", "hall", new Vector3(20f, 0f, 3f), 0f, "idle", "guard"));
        Run(sim, 1f);
        sim.Figures.Hurt(Who(sim, "him"), 10000f, sim.Seconds, sim.Events);
        Run(sim, 8f);
        Assert.DoesNotContain(sim.Guards.Spoken, line => line.Text == "Done.");
    }
}
