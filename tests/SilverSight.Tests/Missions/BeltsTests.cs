using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Missions;

/// <summary>Conveyors that carry the player, what works over them, and alarms that are dead when they are pressed (R67).</summary>
public class BeltsTests
{
    private const float Step = 1f / 60f;
    private static readonly PlayerCommand Call = PlayerCommand.Idle with { Buttons = CommandButtons.Favour }, Crouched = PlayerCommand.Idle with { Buttons = CommandButtons.Crouch };

    private static GameSim At(float x, float z, string clearance = "agent", float y = BeltsBay.TopY)
    {
        Level level = Bays.BuildRig(BeltsBay.Bay, RigTime.Day, -1, []);
        GameSim sim = Bays.NewSimAt(level, BeltsBay.Bay, Difficulty.Find(clearance), new Vector3(x, y, z), 0f);

        // Dropped on to the belt, as from a step beside it.
        sim.Player.Place(level, new Vector3(x, y, z), 0f);
        sim.Player.Land(y);
        return sim;
    }

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null)
    {
        for (float t = 0f; t < seconds; t += Step)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
        }
    }

    private static PropDef Prop(GameSim sim, string id, out Vector3 shift)
    {
        int index = Enumerable.Range(0, sim.Level.Props.Count).First(prop => sim.Level.Props[prop].Def.Id == id);
        shift = sim.State.PropShift[index];
        return sim.Level.Props[index].Def;
    }

    [Fact]
    public void TheBayIsSound()
    {
        List<string> problems = [];
        Bays.BuildRig(BeltsBay.Bay, RigTime.Day, -1, problems);
        Assert.Empty(problems);
    }

    [Fact]
    public void ABelt_CarriesWhoeverStandsOnIt_AtItsOwnSpeed_AndNobodyBesideIt()
    {
        GameSim sim = At(3f, 2.65f);
        sim.Guards.Frozen = true;
        Run(sim, 2f);
        Assert.InRange(sim.Player.Position.X, 3f + BeltsBay.Speed * 1.9f, 3f + BeltsBay.Speed * 2.1f);
        Assert.Equal(0, sim.BeltUnderfoot);

        GameSim back = At(20f, 7.65f);
        back.Guards.Frozen = true;
        Run(back, 2f);
        Assert.InRange(back.Player.Position.X, 20f - BeltsBay.Speed * 2.1f, 20f - BeltsBay.Speed * 1.9f);

        GameSim beside = At(3f, 5f, y: 0f);
        beside.Guards.Frozen = true;
        Run(beside, 2f);
        Assert.InRange(beside.Player.Position.X, 2.99f, 3.01f);
    }

    [Fact]
    public void ABeltCanBeSteppedOnTo_FromTheFloor()
    {
        GameSim sim = At(4f, 4.2f, y: 0f);
        sim.Guards.Frozen = true;
        Run(sim, 0.28f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f) });
        Assert.InRange(sim.Player.Position.Y, BeltsBay.TopY - 0.01f, BeltsBay.TopY + 0.01f);
    }

    [Fact]
    public void Loads_GoRound_AndNeverLeaveTheirBelt()
    {
        GameSim sim = At(1f, 5f, y: 0f);
        sim.Guards.Frozen = true;
        for (int i = 0; i < 40; i++)
        {
            Run(sim, 0.7f);
            PropDef load = Prop(sim, BeltsBay.Out + ".load.5", out Vector3 shift);
            Assert.InRange((load.Min.X + load.Max.X) / 2f + shift.X, 2f, 26f);
        }
    }

    [Fact]
    public void ABar_IsDucked_AndMetStandingUp()
    {
        GameSim ducked = At(6f, 2.65f);
        ducked.Guards.Frozen = true;
        Run(ducked, 2.5f, Crouched);
        Assert.True(ducked.Player.Position.X > 8.6f);
        Assert.Equal(0, ducked.MachinesMet);

        GameSim stood = At(6f, 2.65f);
        stood.Guards.Frozen = true;
        Run(stood, 2.5f);
        Assert.Equal(1, stood.MachinesMet);
    }

    [Theory]
    [InlineData("agent", 2)]
    [InlineData("secret", 2)]
    [InlineData("covert", 1)]
    public void TheFirstTouchJamsTheLine_AndTheSecondIsTheAlarm_ButOnCovertTheFirstIs(string clearance, int alarmAt)
    {
        GameSim sim = At(6.8f, 2.65f, clearance);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Assert.Equal(1, sim.MachinesMet);
        Assert.False(sim.LineRuns);
        Assert.Equal(alarmAt == 1, sim.Guards.AlarmOn);
        if (alarmAt == 1)
        {
            return;
        }

        // Stopped, it carries nobody; and it doesn't count them again for being where they were when it starts.
        float stopped = sim.Player.Position.X;
        Run(sim, 5f);
        Assert.InRange(sim.Player.Position.X, stopped - 0.01f, stopped + 0.01f);
        Run(sim, 10f);
        Assert.True(sim.LineRuns);
        Assert.Equal(1, sim.MachinesMet);

        sim.Player.Place(sim.Level, new Vector3(7f, BeltsBay.TopY, 2.65f), 0f);
        sim.Player.Land(BeltsBay.TopY);
        Run(sim, 1f);
        Assert.Equal(2, sim.MachinesMet);
        Assert.True(sim.Guards.AlarmOn);
    }

    [Fact]
    public void AJam_BringsSomebodyToLook()
    {
        GameSim sim = At(6.8f, 2.65f);
        sim.Guards.Frozen = false;
        Run(sim, 0.8f);
        Assert.Equal(1, sim.MachinesMet);
        Run(sim, 1.5f, Crouched);
        Assert.NotEqual(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    /// <summary>On Covert the first touch is the alarm; with the alarms dead it cost nothing at all.</summary>
    [Fact]
    public void WithTheAlarmsDead_AMachineMetStillBringsSomebodyToLook()
    {
        GameSim sim = At(6.8f, 2.65f, "covert");
        sim.Guards.QuietAlarms(60f, sim.Events);
        Run(sim, 0.8f);
        Assert.Equal(1, sim.MachinesMet);
        Assert.False(sim.Guards.AlarmOn);
        Assert.Contains(sim.Messages, message => message.Contains("SOMEBODY IS COMING", StringComparison.Ordinal));
    }

    [Fact]
    public void APress_LetsSomebodyUnderItWhileItIsUp_AndMeetsThemWhenItIsDown()
    {
        // Down at the end of its round, up in the middle of it.
        BeltMachineDef press = new("p", Vector3.Zero, Vector3.One) { Travel = new Vector3(0f, 2f, 0f), PeriodSeconds = 4f, ClearShare = 0.55f };
        Assert.Equal(2f, press.ShiftAt(1.5).Y);
        Assert.Equal(0f, press.ShiftAt(3.9).Y);

        int met = 0, through = 0;
        for (int i = 0; i < 8; i++)
        {
            // Past the bar, and at every part of the press's round.
            float from = 8.8f + i * 0.5f;
            GameSim sim = At(from, 2.65f);
            sim.Guards.Frozen = true;
            Run(sim, (14.6f - from) / BeltsBay.Speed);
            met += sim.MachinesMet > 0 ? 1 : 0;
            through += sim.MachinesMet == 0 && sim.Player.Position.X > 14.3f ? 1 : 0;
        }

        Assert.True(met > 0 && through > 0, $"met {met}, through {through}");
    }

    /// <summary>The worker, out cold and lying at a place on a belt or beside one, with the player out of the way.</summary>
    private static GameSim WithABodyAt(float x, float y, float z, string clearance = "agent")
    {
        GameSim sim = At(1f, 5f, clearance, y: 0f);
        sim.Guards.Frozen = true;
        int figure = sim.Guards.All[0].Figure;
        sim.Figures.KnockOut(figure, sim.Seconds, null);
        for (float t = 0f; t < 6f && !sim.Figures.States[figure].Settled; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Figures.Place(figure, new Vector3(x, y, z), MathF.PI / 2f, sim.Figures.States[figure].Room);
        return sim;
    }

    private static FigureState Body(GameSim sim) => sim.Figures.States[sim.Guards.All[0].Figure];

    [Fact]
    public void ABody_GoesWhereTheBeltGoes_AndStopsWithTheLine()
    {
        GameSim sim = WithABodyAt(20f, BeltsBay.TopY, 7.65f);
        Run(sim, 2f);
        Assert.InRange(Body(sim).Position.X, 20f - BeltsBay.Speed * 2.1f, 20f - BeltsBay.Speed * 1.9f);

        // Drawn on its way between steps, and not in jumps.
        Assert.InRange(Body(sim).PreviousPosition.X - Body(sim).Position.X, BeltsBay.Speed * Step * 0.9f, BeltsBay.Speed * Step * 1.1f);
        sim.StopLine(5f);
        float stopped = Body(sim).Position.X;
        Run(sim, 2f);
        Assert.Equal(stopped, Body(sim).Position.X, 3);

        GameSim beside = WithABodyAt(20f, 0f, 5f);
        Run(beside, 2f);
        Assert.Equal(20f, Body(beside).Position.X, 3);
    }

    [Fact]
    public void ABody_ComesOffTheEndOfABelt_OnToTheFloor()
    {
        GameSim sim = WithABodyAt(4f, BeltsBay.TopY, 7.65f);
        Run(sim, 4f);
        Assert.InRange(Body(sim).Position.X, 0.3f, 1.75f);
        Assert.Equal(0f, Body(sim).Position.Y, 3);
        Assert.True(Body(sim).Room >= 0);
        Assert.Equal(0, sim.MachinesMet);
    }

    [Theory]
    [InlineData("agent", false)]
    [InlineData("covert", true)]
    public void ABody_SetsOffAMachine_AsThePlayerWould_AndTheSameOneOnlyOnce(string clearance, bool alarm)
    {
        // Under the bar, which passes over somebody lying down, and into whatever comes low enough.
        GameSim sim = WithABodyAt(6f, BeltsBay.TopY, 2.65f, clearance);
        for (float t = 0f; t < 14f && sim.MachinesMet == 0; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(1, sim.MachinesMet);
        Assert.InRange(Body(sim).Position.X, 11f, 21f);
        Assert.False(sim.LineRuns);
        Assert.Equal(alarm, sim.Guards.AlarmOn);

        // The line starts again with them where they were: each machine has them once at most, and they come off the end.
        Run(sim, 60f);
        Assert.InRange(sim.MachinesMet, 1, 2);
        Assert.Equal(0f, Body(sim).Position.Y, 3);
    }

    [Fact]
    public void ABody_CanBePutOnABelt_FromTheFloorBesideIt()
    {
        GameSim sim = WithABodyAt(10f, 0f, 5.4f);
        sim.Player.Place(sim.Level, new Vector3(10f, 0f, 6.3f), 0f);
        PlayerCommand use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        Run(sim, GameSim.CarryTakeSeconds + 0.1f, use);
        Assert.True(sim.Carrying >= 0);

        // Round to face the belt to the south, and put them down on it.
        sim.Player.Place(sim.Level, new Vector3(10f, 0f, 6.65f), MathF.PI);
        Run(sim, 0.1f);
        Assert.Equal("PUT BODY ON BELT", sim.CarryPrompt.Text);
        Run(sim, 0.05f, use);
        Assert.Equal(-1, sim.Carrying);
        Assert.Equal(BeltsBay.TopY, Body(sim).Position.Y, 3);
        float from = Body(sim).Position.X;
        Run(sim, 1f);
        Assert.InRange(Body(sim).Position.X, from - BeltsBay.Speed * 1.1f, from - BeltsBay.Speed * 0.9f);
    }

    [Fact]
    public void EverybodyElse_WalksRoundABelt_AndNotOverIt()
    {
        // Somewhere on the far side of the long belt needs looking at: no way there but round the end.
        GameSim sim = At(1f, 5f, y: 0f);
        sim.Guards.Frozen = false;
        sim.Player.Place(sim.Level, new Vector3(1f, 0f, 9.5f), 0f);
        Assert.True(sim.Guards.SendNearestToLook(new Vector3(14f, 0f, 1f), sim.Player.Room));
        bool moved = false;
        for (float t = 0f; t < 20f; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
            Vector3 at = Body(sim).Position;
            moved |= at.X < 24f || at.Z < 4f;
            Assert.False(at.X is > 2.05f and < 25.95f && at.Z is > 2.05f and < 3.25f, $"On the belt at {at}, after {t:0.0} s.");
        }

        Assert.True(moved);
    }

    private static void Ask(GameSim sim, Vector2 pointer)
    {
        sim.Step(Call, Step);
        sim.Step(Call with { LookYaw = -pointer.X, LookPitch = pointer.Y }, Step);
        Run(sim, GameSim.FavourTapSeconds + 0.05f, Call);
        Run(sim, 1.3f);
    }

    [Fact]
    public void TheLineCanBeStoppedByAFavour_AndThenNothingOnItMindsWhoTouchesIt()
    {
        GameSim sim = At(6f, 2.65f);
        sim.Guards.Frozen = true;
        sim.Player.Place(sim.Level, new Vector3(1f, 0f, 5f), 0f);
        Ask(sim, new Vector2(0f, 0.06f));
        Assert.Equal(Favour.Line, sim.FavourRunning!.Value.Kind);
        Assert.False(sim.LineRuns);

        sim.Player.Place(sim.Level, new Vector3(8f, BeltsBay.TopY, 2.65f), 0f);
        sim.Player.Land(BeltsBay.TopY);
        Run(sim, 2f);
        Assert.Equal(0, sim.MachinesMet);
        Run(sim, GameSim.LineStoppedSeconds);
        Assert.True(sim.LineRuns);
    }

    /// <summary>The worker sees the player at once, and two seconds later runs for the button behind him.</summary>
    private static GameSim SeenByTheWorker()
    {
        GameSim sim = At(21f, 5f, y: 0f);
        sim.Guards.Frozen = false;
        return sim;
    }

    [Fact]
    public void AnAlarmThatIsJammed_IsPressedAgain_AndThenGivenUp()
    {
        GameSim sim = SeenByTheWorker();
        sim.Guards.JamAlarms(60f, sim.Events);
        sim.Guards.All[0].Notice = 1f;
        int pressed = 0;
        bool said = false;
        for (float t = 0f; t < 20f; t += Step)
        {
            sim.Step(PlayerCommand.Idle, Step);
            pressed += sim.Events.Count(one => one.Kind == SimEventKind.AlarmPressedDead);
            said |= sim.Guards.Spoken.Any(line => GuardLines.AlarmDead.Contains(line.Text));
            sim.Events.Clear();
        }

        Assert.InRange(pressed, Guards.PressesAtLeast, Guards.PressesAtLeast + 1);
        Assert.True(said);
        Assert.False(sim.Guards.AlarmOn);
        Assert.NotEqual(GuardMind.RunForAlarm, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void AnAlarmThatComesBackWhileHeIsStillPressing_Rings()
    {
        GameSim sim = SeenByTheWorker();
        sim.Guards.JamAlarms(60f, sim.Events);
        sim.Guards.All[0].Notice = 1f;
        for (float t = 0f; t < 20f && !sim.Events.Any(one => one.Kind == SimEventKind.AlarmPressedDead); t += Step)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Guards.EndJam();
        Run(sim, Guards.PressAgainSeconds + 0.3f);
        Assert.True(sim.Guards.AlarmOn);
    }
}
