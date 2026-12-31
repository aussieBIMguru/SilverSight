using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>The hall's rules (R44, P3): the one way to win it, and every way to lose it, each with its reason on the screen.</summary>
public sealed class ChambersHallTests(ITestOutputHelper output)
{
    private static GameSim AtTheLine(string clearance)
    {
        GameSim sim = ChambersRun.InTheHall(clearance, z: 14f);
        ChambersRun.Run(sim, 0.3f);
        Assert.Equal(StandoffStage.Stopped, sim.Standoff);
        return sim;
    }

    private void LostFor(GameSim sim, string why)
    {
        Assert.Equal(StandoffStage.Lost, sim.Standoff);
        Assert.Equal(why, sim.StandoffLostBy);
        Assert.Contains(why, sim.Messages);
        for (int i = 0; i < 900 && sim.Mission.Outcome == MissionOutcome.Playing; i++)
        {
            sim.Vitals.Heal(100f);
            ChambersRun.Run(sim, ChambersRun.Step);
        }

        output.WriteLine(string.Join(Environment.NewLine, sim.Messages));
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
        Assert.All(Chambers.Hostages, id => Assert.False(sim.Figures.States[ChambersRun.Figure(sim, id)].IsAlive));

        // It was their doing, and not the player's.
        Assert.Equal(0, sim.Mission.Stats.CiviliansKilled);
    }

    [Theory]
    [InlineData("agent", 2.6f, true)]
    [InlineData("secret", 1.6f, true)]
    [InlineData("covert", 0.8f, true)]
    [InlineData("agent", 3.4f, false)]
    [InlineData("secret", 2.4f, false)]
    [InlineData("covert", 1.45f, true)]
    [InlineData("covert", 2f, false)]
    [InlineData("covert", -0.6f, false)]
    [InlineData("agent", -1.5f, false)]
    public void TheShot_CountsFromTheWord_AndForSoLong(string clearance, float after, bool inTime)
    {
        GameSim sim = AtTheLine(clearance);
        ChambersRun.ShootAt(sim, ChambersRun.ScreenMiddle(sim, Chambers.LeftScreen), () => sim.UntilTheWord <= -after + 0.05f, () => sim.Standoff is StandoffStage.Broken or StandoffStage.Lost);
        if (!inTime)
        {
            Assert.Equal(StandoffStage.Lost, sim.Standoff);
            Assert.Equal(after < 0f ? "A SCREEN WENT OUT TOO SOON" : "THE SHOT CAME TOO LATE", sim.StandoffLostBy is "THEY HEARD THAT" ? "A SCREEN WENT OUT TOO SOON" : sim.StandoffLostBy);
            return;
        }

        Assert.Equal(StandoffStage.Broken, sim.Standoff);
        Assert.True(ChambersRun.ScreenOut(sim, Chambers.LeftScreen) && ChambersRun.ScreenOut(sim, Chambers.RightScreen));
        Assert.DoesNotContain(sim.Level.Lamps.Select((lamp, i) => (lamp.Def.Id, Lit: sim.State.LampLit[i])), lamp => lamp.Lit && lamp.Id is Chambers.LeftGlow or Chambers.RightGlow && lamp.Lit);
        string[] count = [.. sim.Messages.Where(message => message is "RADIO: THREE." or "RADIO: TWO." or "RADIO: ONE." or "RADIO: NOW!")];
        Assert.Equal(["RADIO: THREE.", "RADIO: TWO.", "RADIO: ONE.", "RADIO: NOW!"], count);
    }

    [Theory]
    [InlineData("agent", 14.6f)]
    [InlineData("secret", 14.6f)]
    [InlineData("covert", 14.6f)]
    [InlineData("covert", 32f)]
    public void WithTheGalleriesAndTheRowsClear_NobodyElseInTheBuildingSpoilsIt(string clearance, float z)
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Find(clearance), new Vector3(0f, 0f, z), 0f);
        ChambersRun.Clear(sim, id => !Chambers.Snipers.Contains(id) && !Chambers.RowMen.Contains(id));

        // By the breaker, so that the torch party really sets out: cut any other way they never came, and this proved nothing.
        sim.WorkForPicture(Chambers.Breaker);
        for (int i = 0; i < 16 * 60 && sim.Standoff != StandoffStage.Lost; i++)
        {
            ChambersRun.Run(sim, ChambersRun.Step);
        }

        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.HasSpotted || guard.Alert))
        {
            output.WriteLine($"{guard.Id} {guard.Mind} spotted {guard.HasSpotted} at {sim.Figures.States[guard.Figure].Position}");
        }

        output.WriteLine($"{sim.Seconds:0.0} s, health {sim.Vitals.Health}");
        Assert.True(sim.Standoff != StandoffStage.Lost, sim.StandoffLostBy);
    }

    [Fact]
    public void InTheHallWithAMarksmanStillUp_IsASecondAndAHalf_AndItIsOver()
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Agent, new Vector3(-17.2f, 0f, 32.2f), 0f);
        ChambersRun.Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || id == Chambers.Snipers[1]);
        ChambersRun.Run(sim, 1.2f);
        Assert.Equal(StandoffStage.Quiet, sim.Standoff);
        ChambersRun.Run(sim, 0.6f);
        LostFor(sim, "SEEN FROM THE GALLERY");
    }

    [Theory]
    [InlineData(-25.4f, -90f)]
    [InlineData(25.4f, 90f)]
    public void AtTheGreatDoors_TheScreenSaysNotYet(float x, float yaw)
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Agent, new Vector3(x, 0f, 32.2f), yaw * MathF.PI / 180f);
        ChambersRun.Clear(sim, id => ChambersRun.OfTheHall(id));
        ChambersRun.Run(sim, 0.2f);
        Assert.DoesNotContain("NOT YET: SNIPERS ON THE HALL", sim.Messages);
        ChambersRun.Run(sim, 2f, () => sim.Messages.Contains("NOT YET: SNIPERS ON THE HALL"), SilverSight.Sim.Input.CommandButtons.None);
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(x > 0f ? 21f : -21f, 32.2f, seconds: 4f);
        Assert.Contains("NOT YET: SNIPERS ON THE HALL", sim.Messages);
        Assert.Equal(StandoffStage.Quiet, sim.Standoff);
    }

    [Theory]
    [InlineData("agent", 7f)]
    [InlineData("secret", 4f)]
    [InlineData("covert", 2f)]
    public void SeenInTheRows_ThereIsThisLong_ToStopHim(string clearance, float seconds)
    {
        GameSim Seen()
        {
            GameSim sim = ChambersRun.InTheHall(clearance, rowsDown: false, z: 24f);
            ChambersRun.Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || id == Chambers.RowMen[0]);
            sim.SetPower("building", on: false);

            // With his back to him: a man with a gun pointed at him puts his hands up instead.
            for (int i = 0; i < 40; i++)
            {
                sim.Step(new PlayerCommand(Vector2.Zero, MathF.PI / 40f, 0f, CommandButtons.None), ChambersRun.Step);
            }

            for (int i = 0; i < 1800 && sim.SeenClock < 0f && sim.Standoff == StandoffStage.Quiet; i++)
            {
                // In front of him wherever he has got to.
                sim.Vitals.Heal(100f);
                ChambersRun.Run(sim, ChambersRun.Step);
            }

            return sim;
        }

        GameSim left = Seen();
        double began = left.Seconds;
        for (int i = 0; i < 600 && left.Standoff == StandoffStage.Quiet; i++)
        {
            left.Vitals.Heal(100f);
            ChambersRun.Run(left, ChambersRun.Step);
        }

        Assert.InRange(left.Seconds - began, seconds - 0.2, seconds + 0.2);
        LostFor(left, "SEEN");
        if (seconds > 0f)
        {
            GameSim stopped = Seen();
            ChambersRun.Run(stopped, 1f);
            ChambersRun.Drop(stopped, Chambers.RowMen[0]);
            ChambersRun.Run(stopped, 8f);
            Assert.Equal(StandoffStage.Quiet, stopped.Standoff);
            Assert.True(stopped.SeenClock < 0f);
        }
    }

    [Fact]
    public void AShotTheStageHears_LosesIt_AndASilencedOneDoesNot()
    {
        GameSim quiet = ChambersRun.InTheHall("agent"), loud = ChambersRun.InTheHall("agent");
        quiet.TakeWeapon(SilverSight.Sim.Weapons.Arsenal.Find("longacre_s")!);
        quiet.Step(PlayerCommand.Idle with { SelectWeapon = quiet.Weapons.SlotOf("longacre_s") + 1 }, ChambersRun.Step);
        ChambersRun.Run(quiet, 1.5f);
        Vector3 ceiling = new(2f, 14f, 18f);
        int shots = 0;
        ChambersRun.ShootAt(quiet, ceiling, () => true, () => quiet.Events.Count(e => e.Kind == SimEventKind.ShotFired) > 0, 5f);
        ChambersRun.Run(quiet, 0.5f);
        shots = quiet.Events.Count(e => e.Kind == SimEventKind.ShotFired);
        Assert.True(shots > 0);
        Assert.Equal(StandoffStage.Quiet, quiet.Standoff);
        ChambersRun.ShootAt(loud, ceiling, () => true, () => loud.Standoff == StandoffStage.Lost, 5f);
        LostFor(loud, "THEY HEARD THAT");
    }

    [Fact]
    public void AManOnTheStageHurtBeforeTheCount_LosesIt()
    {
        GameSim sim = AtTheLine("agent");
        ChambersRun.Drop(sim, Chambers.StageMen[0]);
        ChambersRun.Run(sim, 0.1f);
        LostFor(sim, "THE MEN ON THE STAGE WERE ATTACKED");
    }

    [Fact]
    public void WalkingOnPastTheLine_LosesIt()
    {
        GameSim sim = AtTheLine("secret");
        new SilverSight.Tests.Support.WalkerBot(sim).WalkTo(0f, 10f, seconds: 4f);
        ChambersRun.Run(sim, 1.6f);
        LostFor(sim, "TOO NEAR THE STAGE");
    }

    [Fact]
    public void WithMenStillInTheRows_HeDoesNotStopYou_AndTheRadioSaysWhy()
    {
        GameSim sim = ChambersRun.InTheHall("agent", rowsDown: false, z: 14f);
        ChambersRun.Clear(sim, id => id == Chambers.Leader || Chambers.StageMen.Contains(id) || id == Chambers.RowMen[2]);
        ChambersRun.Run(sim, 0.5f);
        Assert.Equal(StandoffStage.Quiet, sim.Standoff);
        Assert.Contains(sim.Messages, message => message.Contains("STILL MEN IN THE ROWS"));
    }

    [Theory]
    [InlineData("agent", 14f)]
    [InlineData("covert", 9f)]
    public void OneOfThemIsSeized_AndDiesUnlessHeIsStopped(string clearance, float seconds)
    {
        GameSim Broken()
        {
            GameSim sim = AtTheLine(clearance);
            ChambersRun.ShootAt(sim, ChambersRun.ScreenMiddle(sim, Chambers.LeftScreen), () => sim.UntilTheWord <= 0f, () => sim.Standoff is StandoffStage.Broken or StandoffStage.Lost);
            Assert.Equal(StandoffStage.Broken, sim.Standoff);
            return sim;
        }

        GameSim left = Broken();
        int seized = ChambersRun.Figure(left, Chambers.Hostages[1]);
        Assert.InRange(left.SeizedLeft, seconds - 0.1f, seconds);
        for (int i = 0; i < (int)(seconds * 60f) + 30; i++)
        {
            left.Vitals.Heal(100f);
            ChambersRun.Run(left, ChambersRun.Step);
        }

        Assert.False(left.Figures.States[seized].IsAlive);
        Assert.Equal(0, left.Mission.Stats.CiviliansKilled);

        GameSim stopped = Broken();
        ChambersRun.Run(stopped, 1f);
        GuardState holder = stopped.Guards.All.Single(guard => guard.TurnedOnHostage);
        ChambersRun.Drop(stopped, holder.Id);
        for (int i = 0; i < 25 * 60; i++)
        {
            stopped.Vitals.Heal(100f);
            ChambersRun.Run(stopped, ChambersRun.Step);
        }

        output.WriteLine(string.Join(Environment.NewLine, stopped.Messages));
        Assert.True(stopped.People.IsOut(seized));
    }

    [Fact]
    public void AfterTheShot_TheySeeInTheDark_AndComeForYou()
    {
        GameSim sim = AtTheLine("agent");
        ChambersRun.ShootAt(sim, ChambersRun.ScreenMiddle(sim, Chambers.LeftScreen), () => sim.UntilTheWord <= 0f, () => sim.Standoff is StandoffStage.Broken or StandoffStage.Lost);
        GuardState[] stage = [.. sim.Guards.All.Where(guard => (guard.Id == Chambers.Leader || Chambers.StageMen.Contains(guard.Id)) && !sim.Figures.States[guard.Figure].Absent)];
        Assert.All(stage, guard => Assert.True(guard.Performing));
        float health = sim.Vitals.Health;
        ChambersRun.Run(sim, 3.4f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Night vision, everyone! Don't let them escape!");
        Assert.All(stage, guard => Assert.True(guard.NightEyes && !guard.Performing));
        ChambersRun.Run(sim, 9f, () => sim.Vitals.Health < health);
        Assert.True(sim.Vitals.Health < health, "Nobody found the player in the dark.");
    }
}