using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>What the hostile review of CHAMBERS found (R44): each of these failed before its fix.</summary>
public sealed class ChambersReviewTests(ITestOutputHelper output)
{
    private static GameSim At(string clearance, Vector3 feet, Func<string, bool> stays, float yawDegrees = 0f)
    {
        GameSim sim = Bays.NewSimAt(ChambersRun.Build(), Chambers.Bay, Difficulty.Find(clearance), feet, yawDegrees * MathF.PI / 180f);
        ChambersRun.Clear(sim, stays);
        return sim;
    }

    private static bool OnStage(string id) => id == Chambers.Leader || Chambers.StageMen.Contains(id);

    [Theory]
    [InlineData("agent", -9f)]
    [InlineData("secret", 0f)]
    [InlineData("covert", 9f)]
    [InlineData("covert", 0f)]
    public void TheTorchParty_FiringAtThePlayerInTheHall_CannotLoseItForThem(string clearance, float x)
    {
        // The men with torches are behind the player, who stands between them and the stage, and never fires.
        GameSim sim = At(clearance, new Vector3(x, 0f, 21.6f), id => !Chambers.Snipers.Contains(id) && !Chambers.RowMen.Contains(id));
        sim.WorkForPicture(Chambers.Breaker);
        int fired = 0;
        for (int i = 0; i < 40 * 60 && sim.Standoff != StandoffStage.Lost; i++)
        {
            sim.Vitals.Heal(100f);
            if (i == 8 * 60)
            {
                Assert.Equal(1, sim.PartiesOut);
                sim.Guards.PressOn(Chambers.TorchParty, sim.Player.Position, sim.Player.Room);
            }

            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
            fired += sim.Events.Count(e => e.Kind == SimEventKind.GuardFired);
            sim.Events.Clear();
        }

        output.WriteLine($"{fired} rounds fired; {sim.Standoff} {sim.StandoffLostBy}");
        Assert.NotEqual("THE MEN ON THE STAGE WERE ATTACKED", sim.StandoffLostBy);
        Assert.All(Chambers.Hostages, id => Assert.True(sim.Figures.States[ChambersRun.Figure(sim, id)].IsAlive));
    }

    [Fact]
    public void AGrenadeOfTheirs_IsNotThePlayersNoise_AndOneOfThePlayersIsHeardWhereverTheyAre()
    {
        GameSim theirs = At("agent", new Vector3(-9f, 0f, 30f), OnStage);
        ChambersRun.Run(theirs, 0.2f);
        theirs.AddGrenade(new Vector3(9f, 1f, 30f), Vector3.Zero, 0.5f, byGuard: true);
        ChambersRun.Run(theirs, 1.5f);
        Assert.Equal(StandoffStage.Quiet, theirs.Standoff);

        GameSim mine = At("agent", new Vector3(-24f, 0f, 20f), OnStage);
        ChambersRun.Run(mine, 0.2f);
        mine.AddGrenade(new Vector3(9f, 1f, 30f), Vector3.Zero, 0.5f, byGuard: false);
        ChambersRun.Run(mine, 1.5f);
        Assert.Equal("THEY HEARD THAT", mine.StandoffLostBy);
    }

    [Theory]
    [InlineData(-19.2f, 0f, 32.2f)]
    [InlineData(-23f, 4.5f, 31.2f)]
    public void ALoudShotInADoorwayOfTheHall_OrOneRoomBackFromAWing_IsHeard(float x, float y, float z)
    {
        GameSim sim = At("agent", new Vector3(x, y, z), OnStage, 180f);
        ChambersRun.Run(sim, 0.8f);
        Assert.Equal(StandoffStage.Quiet, sim.Standoff);
        ChambersRun.Run(sim, 0.5f, held: CommandButtons.Fire);
        Assert.Equal("THEY HEARD THAT", sim.StandoffLostBy);
    }

    [Fact]
    public void ABlow_OnSomebodyThePlayerCameFor_NeverPutsThemBeyondBringingAway()
    {
        // Out cold they were neither safe nor dead, and the mission could be neither won nor lost.
        GameSim sim = At("secret", new Vector3(-23.6f, Chambers.BaseY, 20f), _ => false, 90f);
        int clerk = ChambersRun.Figure(sim, Chambers.Staff[0]);
        ChambersRun.Run(sim, 0.5f);
        for (int i = 0; i < 180; i++)
        {
            ChambersRun.Run(sim, ChambersRun.Step, held: i % 60 < 5 ? CommandButtons.Melee : CommandButtons.None);
        }

        Assert.False(sim.Figures.States[clerk].KnockedOut);
        Assert.True(sim.Figures.States[clerk].IsAlive);
    }

    [Fact]
    public void TheLeaderKnockedOut_IsTheLeaderStopped()
    {
        Assert.True(Chambers.Build().Mission!.Objectives.Single(objective => objective.Id == "leader").DownWillDo);
    }

    [Fact]
    public void TheBreaker_WaitsForTheGoggles_WhichAreAskedForAgainWhenTheLightsGo()
    {
        GameSim sim = At("agent", new Vector3(17f, Chambers.BaseY, 14f), _ => false, -90f);
        ChambersRun.Run(sim, 4f, held: CommandButtons.Use);
        Assert.False(sim.PowerIsOff("building"));

        sim.WorkForPicture(Chambers.Goggles);
        ChambersRun.Run(sim, 0.3f);
        sim.Messages.Clear();
        List<string> said = [];
        for (int i = 0; i < 5 * 60 && !sim.PowerIsOff("building"); i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, ChambersRun.Step);
            said.AddRange(sim.Messages);
            sim.Messages.Clear();
        }

        Assert.True(sim.PowerIsOff("building"));
        Assert.Contains("NIGHT VISION: PRESS G", said);
    }

    [Fact]
    public void HisWarning_WaitsForTheRadioToFinish_ButNobodyGetsPastHim()
    {
        // The last man in the rows goes down with the player already at the front.
        GameSim sim = At("agent", new Vector3(0f, 0f, 14f), id => OnStage(id) || id == Chambers.RowMen[0]);
        ChambersRun.Run(sim, 0.3f);
        Assert.Equal(StandoffStage.Quiet, sim.Standoff);
        sim.WorkForPicture(Chambers.Goggles);
        sim.WorkForPicture(Chambers.Breaker);
        foreach (string id in Chambers.Snipers.Concat(Chambers.RowMen))
        {
            sim.Figures.States[ChambersRun.Figure(sim, id)].Absent = false;
        }

        ChambersRun.Drop(sim, [.. Chambers.Snipers, .. Chambers.RowMen]);
        // The radio is already telling them there are men left in the rows.
        double clear = GameSim.AirSeconds(Chambers.Build().Mission!.Standoff!.RowsLine.Length), his = -1.0;
        for (int i = 0; i < 40 * 60 && his < 0.0; i++)
        {
            sim.Messages.Clear();
            sim.Step(PlayerCommand.Idle, ChambersRun.Step);
            his = sim.Standoff == StandoffStage.Stopped ? sim.Seconds : his;
            foreach (string line in sim.Messages.Where(line => his < 0.0 && line.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal)))
            {
                clear = Math.Max(clear, sim.Seconds + GameSim.AirSeconds(line.Length - Mission.RadioPrefix.Length));
            }
        }

        output.WriteLine($"radio until {clear:0.0}, he from {his:0.0}");
        Assert.True(clear > 0.0 && his >= clear - 0.1);

        GameSim runs = ChambersRun.InTheHall("agent", z: 10.4f);
        ChambersRun.Run(runs, 0.3f);
        Assert.Equal(StandoffStage.Stopped, runs.Standoff);
        ChambersRun.Run(runs, 1.6f);
        Assert.Equal("TOO NEAR THE STAGE", runs.StandoffLostBy);
    }

    [Fact]
    public void TheWayOut_IsTheFoyer_AndIsNotAskedForBeforeTheShot()
    {
        GameSim sim = At("covert", new Vector3(-23f, 0f, 24f), _ => false);
        ChambersRun.Run(sim, 2f);
        Assert.DoesNotContain(sim.Messages, line => line.StartsWith("NOT YET", StringComparison.Ordinal));
        Assert.Equal([Chambers.Foyer], Chambers.Build().Mission!.Objectives.Single(objective => objective.Id == "out").Targets);
    }

    [Fact]
    public void NoOrders_AreGivenForWhatHasBeenDone()
    {
        RadioCueDef[] cues = Chambers.Build().Mission!.Cues;
        Assert.Equal("rows", cues.Single(cue => cue.Rooms.Contains(Chambers.Hall)).UnlessDone);

        // And the word about being heard comes a room before it can cost anything.
        RadioCueDef quiet = cues.Single(cue => cue.Line.Contains("can hear you", StringComparison.Ordinal));
        Assert.Contains(Chambers.BackGallery, quiet.Rooms);
    }
}