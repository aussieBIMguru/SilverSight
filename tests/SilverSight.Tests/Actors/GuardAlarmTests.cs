using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>The officer, prisoners who take their chance, alarm waves, breaking a button, and leaning (R6 P3 and P4).</summary>
public sealed class GuardAlarmTests
{
    private static readonly Vector3 ButtonAt = new(0.03f, 1.3f, 8f);

    /// <summary>A hall with an alarm button on its west wall and six guards in reserve at its east end.</summary>
    private static Level WithReserves(Action<LevelBuilder>? extras = null) => Hall(b =>
    {
        b.Button("alarm", "hall", ButtonAt, ButtonAction.Alarm, "button_hurt");
        for (int i = 0; i < 6; i++)
        {
            b.Guard($"reserve.{i}", "hall", new Vector3(34f + i % 3 * 1.5f, 0f, 2f + i / 3 * 3f), 90f, new GuardDef(Wave: 1 + i / 3));
        }

        extras?.Invoke(b);
    });

    private static int Out(GameSim sim) => sim.Guards.All.Count(guard => guard.Wave > 0 && guard.Mind != GuardMind.Reserve);

    [Fact]
    public void GuardsInReserve_DoNothing_UntilTheAlarm()
    {
        GameSim sim = Start(WithReserves(), new Vector3(30f, 0f, 5f), gunAway: false, tuning: GuardTuning.Default);

        // Standing in front of them, running about and firing.
        Run(sim, 4f, new PlayerCommand(new Vector2(1f, 0f), 0f, 0f, CommandButtons.Fire));

        Assert.Equal(0, Out(sim));
        Assert.All(sim.Guards.All, guard => Assert.Equal(0f, guard.Notice));
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void TheAlarm_BringsTwoWavesOfThree_FifteenSecondsApart_AndThenNoMore()
    {
        GameSim sim = Start(WithReserves(), new Vector3(39f, 0f, 9f));
        sim.Guards.RaiseAlarm(0, sim.Events);

        StepGuards(sim, Gone, 2.8f);
        Assert.Equal(0, Out(sim));
        StepGuards(sim, Gone, 0.4f);
        Assert.Equal(3, Out(sim));
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.WaveSetOut && e.Detail == 1 && e.Amount == 3f);

        // They run to where the alarm was raised, since nobody has seen anyone.
        GuardState first = sim.Guards.All.First(guard => guard.Wave == 1);
        Assert.Equal(GuardMind.Investigate, first.Mind);
        Assert.True(PlanDistance(first.Interest, ButtonAt) < 0.5f);
        Assert.True(first.WishSpeed > 3f);

        StepGuards(sim, Gone, 14.5f);
        Assert.Equal(3, Out(sim));
        StepGuards(sim, Gone, 0.8f);
        Assert.Equal(6, Out(sim));
        Assert.Equal(3, sim.Guards.NextWave);

        StepGuards(sim, Gone, 40f);
        Assert.Equal(2, sim.Events.Count(e => e.Kind == SimEventKind.WaveSetOut));
    }

    [Fact]
    public void ShuttingTheAlarmOff_CancelsAWaveThatHasNotSetOut()
    {
        GameSim sim = Start(WithReserves(), new Vector3(39f, 0f, 9f));
        sim.Guards.RaiseAlarm(0, sim.Events);
        StepGuards(sim, Gone, 6f);
        Assert.Equal(3, Out(sim));

        sim.Guards.StopAlarm(sim.Events);
        StepGuards(sim, Gone, 40f);
        Assert.Equal(3, Out(sim));

        // Raised again, the second wave comes after all.
        sim.Guards.RaiseAlarm(0, sim.Events);
        StepGuards(sim, Gone, 4f);
        Assert.Equal(6, Out(sim));
    }

    [Fact]
    public void OnTheEasySetting_AWaveIsTwo()
    {
        Level level = WithReserves();
        GameSim sim = new(level, new Vector3(39f, 0f, 9f), 0f, guardTuning: Quiet, difficulty: Difficulty.Agent);
        sim.Guards.RaiseAlarm(0, sim.Events);

        StepGuards(sim, Gone, 5f);

        Assert.Equal(2, Out(sim));
    }

    [Fact]
    public void AButtonThatHasBeenShotOut_IsNoUseToAnyone()
    {
        Level level = Hall(b =>
        {
            b.Pad("post", "hall", new Vector3(5f, 0f, 5f), -90f);
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier("post"));
            b.Guard("victim", "hall", new Vector3(11f, 0f, 6f), 0f, Soldier());
            b.Button("alarm", "hall", ButtonAt, ButtonAction.Alarm, "button_hurt");
        });
        GameSim sim = Start(level, new Vector3(0.9f, 0f, 8f), yawDegrees: 90f);

        // A bullet a metre away doesn't touch it. Two a hand's width from it leave it working; the third
        // finishes it (Gavin, 23 Dec 2026: "3 shots and they blow up").
        Vector3 near = ButtonAt + new Vector3(0f, 0.1f, 0.1f);
        Assert.False(sim.Guards.HitAlarmButtonNear(ButtonAt + new Vector3(0f, 0f, 1f), sim.Events, out _, out _));
        for (int shot = 1; shot < Guards.ButtonShots; shot++)
        {
            Assert.True(sim.Guards.HitAlarmButtonNear(near, sim.Events, out _, out bool gone));
            Assert.False(gone);
            Assert.False(sim.Guards.IsAlarmButtonBroken(0));
            Assert.Equal(shot, sim.Guards.AlarmButtonHits(0));
        }

        Assert.Equal(Guards.ButtonShots - 1, sim.Events.Count(e => e.Kind == SimEventKind.AlarmButtonHit));
        Assert.True(sim.Guards.HitAlarmButtonNear(near, sim.Events, out Vector3 at, out bool destroyed));
        Assert.True(destroyed);
        Assert.Equal(ButtonAt, at);
        Assert.True(sim.Guards.IsAlarmButtonBroken(0));
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.AlarmButtonBroken);

        // What is left takes no more hits.
        Assert.False(sim.Guards.HitAlarmButtonNear(near, sim.Events, out _, out _));

        // A guard who finds a body has nowhere to run to: he searches instead.
        sim.Guards.OnStruck(1, new Vector3(11f, 0f, 7f), sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 20f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
        Assert.NotEqual(GuardMind.RunForAlarm, sim.Guards.All[0].Mind);

        // And pressing it does nothing.
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        Assert.Contains("BROKEN", sim.Messages);
    }

    [Fact]
    public void ShootingTheButtonThreeTimes_BlowsItUp_AndHurtsWhoeverStandsAtIt()
    {
        Level level = Hall(b =>
        {
            b.Button("alarm", "hall", new Vector3(0.03f, 1.62f, 5f), ButtonAction.Alarm, "button_hurt");
            b.Guard("at.it", "hall", new Vector3(0.6f, 0f, 5.9f), 180f, Soldier());
            b.Guard("far", "hall", new Vector3(6f, 0f, 9f), 180f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(4f, 0f, 5f), yawDegrees: 90f, gunAway: false);

        // Facing the west wall, the button dead ahead at eye height. Two shots: sparks, and it still works.
        for (int i = 0; i < 2; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.4f);
        }

        Assert.Equal(2, sim.Guards.AlarmButtonHits(0));
        Assert.False(sim.Guards.IsAlarmButtonBroken(0));
        Assert.Equal(0, sim.Explosions);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);

        Assert.True(sim.Guards.IsAlarmButtonBroken(0));
        Assert.Equal(1, sim.Explosions);
        SimEvent bang = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Explosion);
        Assert.Equal(GameSim.AlarmBlastRadius, bang.Amount);

        // The man beside it is hurt; the one across the hall, and you four metres off, are not.
        Assert.True(Body(sim, 0).Health < Figures.FullHealth);
        Assert.Equal(Figures.FullHealth, Body(sim, 1).Health);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Theory]
    [InlineData(4f, true)]
    [InlineData(30f, false)]
    public void AnOfficerGoesForTheAlarmFirst_IfItIsNearerThanYouAre(float officerX, bool expectAlarm)
    {
        // The button is on the west wall; the player far to the east.
        Level level = Hall(b =>
        {
            b.Guard("officer", "hall", new Vector3(officerX, 0f, 6f), -90f, new GuardDef(GuardKind.Officer));
            b.Button("alarm", "hall", ButtonAt, ButtonAction.Alarm, "button_hurt");
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: GuardTuning.Default);
        GuardState officer = sim.Guards.All[0];
        PlayerSeen inView = PlayerAt(sim, new Vector3(officerX + 9f, 0f, 6f), 90f);

        Assert.True(StepGuardsUntil(sim, inView, () => officer.HasSpotted, 5f) > 0f);

        Assert.Equal(expectAlarm ? GuardMind.RunForAlarm : GuardMind.Spotted, officer.Mind);
        if (expectAlarm)
        {
            Assert.True(StepGuardsUntil(sim, inView, () => sim.Guards.AlarmOn, 8f) > 0f);
        }
    }

    [Fact]
    public void WithTheirOfficerDown_TheRestAreShakenForTenSeconds()
    {
        Level level = Hall(b =>
        {
            b.Guard("officer", "hall", new Vector3(5f, 0f, 3f), -90f, new GuardDef(GuardKind.Officer));
            b.Guard("soldier", "hall", new Vector3(5f, 0f, 7f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        Assert.False(sim.Guards.Shaken);

        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 0.1f);
        Assert.True(sim.Guards.Shaken);

        StepGuards(sim, Gone, 9.5f);
        Assert.True(sim.Guards.Shaken);
        StepGuards(sim, Gone, 1f);
        Assert.False(sim.Guards.Shaken);

        // A soldier going down shakes nobody.
        sim.Figures.Hurt(sim.Guards.All[1].Figure, 500f, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 0.1f);
        Assert.False(sim.Guards.Shaken);
    }

    [Theory]
    [InlineData(1f, false, GuardMind.FetchGun)]
    [InlineData(0f, false, GuardMind.RunForAlarm)]
    [InlineData(1f, true, GuardMind.RunForAlarm)]
    public void LookAwayFromAPrisoner_AndSomeGoForTheGun_ButNeverTheSameManTwice(float chance, bool triedBefore, GuardMind expected)
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.Button("alarm", "hall", ButtonAt, ButtonAction.Alarm, "button_hurt");
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: GuardTuning.Default with { GrabGunChance = chance });
        GuardState guard = sim.Guards.All[0];
        guard.TriedGun = triedBefore;
        Vector3 behindHim = new(2f, 0f, 5f);
        StepGuards(sim, PlayerAt(sim, behindHim, -90f, gunUp: true, aimAt: new Vector3(5f, 1.2f, 5f)), 0.6f);
        Assert.Equal(GuardMind.HandsUp, guard.Mind);

        PlayerSeen backTurned = PlayerAt(sim, behindHim, 90f, gunUp: true);
        StepGuards(sim, backTurned, sim.Guards.Tuning.UnwatchedSeconds + 0.2f);

        Assert.Equal(expected, guard.Mind);
        if (expected != GuardMind.FetchGun)
        {
            return;
        }

        // He gets it, and now it is a fight: he has the gun and he knows where you are.
        Assert.True(StepGuardsUntil(sim, backTurned, () => guard.Armed, 6f) > 0f);
        Assert.True(guard.TriedGun);
        Clear(sim);
        StepGuards(sim, backTurned, 3f);
        Assert.Equal(GuardMind.Spotted, guard.Mind);
        Assert.NotEmpty(sim.Guards.Shots.Count > 0 ? [1] : sim.Events.Where(e => e.Kind == SimEventKind.GuardFired).Select(_ => 1));
    }

    [Fact]
    public void Leaning_MovesTheEyeOut_OnlyWhileAiming_AndOnlyAsFarAsThereIsRoom()
    {
        GameSim open = Start(Hall(_ => { }), new Vector3(20f, 0f, 5f), yawDegrees: -90f, gunAway: false);
        PlayerCommand leanRight = PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.LeanRight };

        Run(open, 0.5f, PlayerCommand.Idle with { Buttons = CommandButtons.LeanRight });
        Assert.Equal(0f, open.Lean);
        Assert.Equal(Vector3.Zero, open.LeanOffset);

        // Facing east, right is south (+Z).
        Run(open, 0.5f, leanRight);
        Assert.Equal(1f, open.Lean);
        Assert.Equal(GameSim.LeanMetres, open.LeanOffset.Z, 3);
        Assert.Equal(open.Player.Eye + open.LeanOffset, open.ViewEye);

        Run(open, 0.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.LeanLeft });
        Assert.Equal(-GameSim.LeanMetres, open.LeanOffset.Z, 3);
        Run(open, 0.5f);
        Assert.Equal(0f, open.Lean);

        // Half a metre from the south wall: the lean stops short of it.
        GameSim cramped = Start(Hall(_ => { }), new Vector3(20f, 0f, 9.5f), yawDegrees: -90f, gunAway: false);
        Run(cramped, 0.5f, leanRight);
        Assert.InRange(cramped.LeanOffset.Z, 0.2f, 0.35f);
        Assert.True(cramped.ViewEye.Z < 10f - 0.15f);
    }

    [Fact]
    public void LeaningOutOfADoorway_OnlyYourHeadCanBeSeen_AndYouShootFromWhereYourHeadIs()
    {
        Level level = TwoHalls(null, b => b.Guard("g", "east", new Vector3(18f, 0f, 5f), 90f, Soldier()));

        // Beside the doorway in the west room, facing east, the wall between the player and the guard.
        GameSim sim = Start(level, new Vector3(11.4f, 0f, 3.95f), yawDegrees: -90f, gunAway: false);
        Run(sim, 2f, PlayerCommand.Idle with { Buttons = CommandButtons.Aim });
        Assert.Equal(0f, sim.Guards.All[0].Exposure);
        Assert.Equal(0f, sim.Guards.All[0].Notice);

        Run(sim, 0.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.LeanRight });
        Assert.Equal(1f / 3f, sim.Guards.All[0].Exposure, 2);
        Assert.True(sim.Guards.All[0].Notice > 0f);

        Clear(sim);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.LeanRight | CommandButtons.Fire }, Step);
        SimEvent shot = Assert.Single(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        Assert.Equal(sim.ViewEye.Z, shot.Position.Z, 2);
        Assert.True(shot.Position.Z > sim.Player.Eye.Z + 0.4f);
    }
}
