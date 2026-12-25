using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// COUNTDOWN walked end to end by a scripted player sending plain commands: out of the lift, down the
/// silo by its three terminals, the four boxes in the pit, the wait for Varrick's end, and out by the trench
/// to the boat; at each clearance, with and without each gift. The garrison are not there: this is the
/// place and the mission's working, not the fight, which nobody has played.
/// </summary>
public sealed class CountdownPlayTests(ITestOutputHelper output)
{
    // Out of the lift and across the back of the control room.
    internal static readonly (float X, float Z)[] OutOfTheLift = [(0f, -16.2f), (0f, -14.5f)];

    // To the computer hall's terminal, and back.
    internal static readonly (float X, float Z)[] ToTheHall = [(8.3f, -14.5f), (8.3f, -11f), (11f, -11f), (24.6f, -11f)];
    internal static readonly (float X, float Z)[] BackFromTheHall = [(11f, -11f), (8.3f, -11f), (8.3f, -14.5f), (0f, -14.5f)];

    // Down the west stair onto gantry three, and round to its terminal.
    internal static readonly (float X, float Z)[] ToGuidance = [(-8.5f, -14.5f), (-11.75f, -14.5f), (-11.75f, -12.5f), (-11.75f, -2.5f), (-8.5f, -2.5f), (-7.3f, -7.3f), (4f, -7.7f)];

    // Through the gate, down the east stair onto gantry two, and round to its terminal.
    internal static readonly (float X, float Z)[] ToFuel = [(7.3f, -7.3f), (7.3f, 3f), (11.75f, 3f), (11.75f, 0.5f), (11.75f, -9f), (9f, -8.5f), (8.7f, -7.2f), (7.3f, -6f), (7.3f, 8.2f), (6f, 8.3f)];

    // Through the gate and down the west stair to its foot.
    internal static readonly (float X, float Z)[] DownTheWestStair = [(-7.3f, 7.3f), (-7.3f, 3f), (-11.75f, 3f), (-11.75f, 0.5f), (-11.75f, -9f)];

    // Onto gantry one: through Corvane's door if it stands open, or round by the pump room.
    internal static readonly (float X, float Z)[] ByCorvanesDoor = [(-10.6f, -8.5f), (-8.4f, -8.5f)];
    internal static readonly (float X, float Z)[] RoundByThePumps = [(-15f, -9f), (-15f, -12.3f), (-12f, -12.3f), (-6f, -12.3f), (-6f, -8.8f), (-8f, -8.8f)];

    // Round gantry one to its terminal, then through the gate, down the pit's stair and into the pit.
    internal static readonly (float X, float Z)[] ToTheClamps = [(-7.6f, -7.3f), (-7.6f, 0.9f), (-8.2f, 2f)];
    internal static readonly (float X, float Z)[] DownToThePit = [(-7.3f, 7.3f), (7.5f, 7.3f), (7.5f, 11.75f), (4f, 11.75f), (-7.5f, 11.75f), (-7.5f, 8f)];

    // Out by the trench (R36: twice as long): from the pit to the slab that lies across it, which is jumped.
    internal static readonly (float X, float Z)[] ToTheSlab = [(3f, 7.6f), (7.7f, 7.3f), (8.5f, 6f), (8.5f, 1.6f), (8.3f, 0f), (12f, 0f), (17.4f, 0.5f)];

    // Just past the slab: this one is walked to with a jump.
    internal static readonly (float X, float Z) OverTheSlab = (20.4f, 0.5f);

    // Round the fall by the duct, past the burning floor by the right-hand wall, and down the ramp to the
    // boat, round each piece of roof as it comes down and each block.
    internal static readonly (float X, float Z)[] OutToTheBoat =
    [
        (24f, -1f), (27f, -2.2f), (27f, -4.35f), (36f, -4.35f), (36f, -2.2f), (37f, 1.9f), (48.2f, 1.9f), (51.8f, 0.4f), (52.4f, -1f), (57f, -1f), (59f, 1.8f), (66f, 1.8f), (68.6f, -1.8f),
        (86.6f, -1.8f), (88f, 0.2f), (90.6f, 0.2f), (91.4f, -1.4f), (93.5f, -0.9f), (94.5f, 1.8f), (98.6f, 1.8f), (100.6f, 0.5f), (103.4f, 0.3f), (107f, 0f), (112f, 0f), (Silo.JettyX1 + 2f, 0f),
    ];

    /// <summary>Goes the whole way out, from the pit to the boat, by plain commands.</summary>
    internal static void RunTheTrench(CavesRun run, GameSim sim)
    {
        run.Walk(ToTheSlab);
        Assert.False(run.Try(OverTheSlab.X, OverTheSlab.Z, 2f), "The slab across the trench was walked over: it is no obstacle.");
        OverSlab(sim);
        run.Walk(OutToTheBoat);
    }

    /// <summary>Jumps the slab from in front of it.</summary>
    internal static void OverSlab(GameSim sim) =>
        Assert.True(new Support.WalkerBot(sim).WalkTo(OverTheSlab.X, OverTheSlab.Z, hop: true), $"The slab could not be jumped: {sim.Player.Position}.");

    /// <summary>Works a launch terminal from where the player stands.</summary>
    internal static void Work(CavesRun run, GameSim sim, int gantry, string objective)
    {
        Vector2 at = Silo.TerminalAt(gantry);
        run.UseAt(at.X, at.Y, Silo.TerminalSeconds + 3f, () => sim.Devices.Status[CavesRun.Device(sim.Level, Silo.Terminal(gantry))].Opened, height: 1.3f);
        run.Wait(0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(objective));
    }

    /// <summary>Walks to each junction box in the pit and cuts it, from the foot of the pit's stair.</summary>
    // Round the pit to each junction box in turn, into its alcove from in front: west, the apron, east, south.
    internal static readonly ((float X, float Z)[] Way, int Box)[] RoundTheBoxes =
    [
        ([(-7.7f, 6f), (-7.7f, 0f), (-8.5f, 0f)], 0),
        ([(-7.7f, 0f), (-7.7f, -7.3f), (-7.7f, -15f), (-8.5f, -15f)], 3),
        ([(-7.7f, -15f), (-7.7f, -11f), (7.7f, -11f), (7.7f, -3.5f), (8.5f, -3.5f)], 1),
        ([(7.7f, -3.5f), (7.9f, -1.9f), (8.5f, 1f), (8.5f, 6f), (7.7f, 7.3f), (3f, 7.6f), (3f, 8.5f)], 2),
    ];

    internal static void CutTheBoxes(CavesRun run, GameSim sim)
    {
        foreach (((float X, float Z)[] way, int box) in RoundTheBoxes)
        {
            run.Walk(way);
            Vector2 at = Silo.BoxesAt[box].At;
            int device = CavesRun.Device(sim.Level, Silo.Boxes[box]);
            run.UseAt(at.X, at.Y, 4f, () => sim.Devices.Status[device].State != DeviceState.Working, height: 1.3f);
        }
    }

    [Theory]
    [InlineData("agent", Silo.Bay)]
    [InlineData("secret", Silo.Bay)]
    [InlineData("covert", Silo.Bay)]
    [InlineData("agent", Silo.ElleryBay)]
    [InlineData("covert", Silo.ElleryBay)]
    [InlineData("agent", Silo.CorvaneBay)]
    [InlineData("covert", Silo.CorvaneBay)]
    [InlineData("secret", Silo.BothBay)]
    public void TheWholeMission_IsDone_FromTheLiftToTheBoat_ByAScriptedPlayer(string clearance, string bay)
    {
        Level level = CountdownTests.Build(bay);
        GameSim sim = Bays.NewSim(level, bay, Difficulty.Find(clearance));
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        (bool ellery, bool corvane) = Silo.GiftsOf(bay);
        bool secret = clearance != "agent", covert = clearance == "covert";
        int rank = Mission.RankOf(clearance);

        run.Walk(OutOfTheLift);
        Assert.Equal(GameSim.ClockPhase.Running, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal("LAUNCH", sim.Waiting?.Label);
        if (secret)
        {
            run.Walk(ToTheHall);
            run.UseAt(Silo.WipeAt.X, Silo.WipeAt.Y, Silo.WipeSeconds + 3f, () => sim.Mission.StateOf("wipe") == ObjectiveState.Done, height: 1.3f);
            run.Walk(BackFromTheHall);
        }

        // Ellery's code has come by now if she is alive, and only then.
        run.Wait(Silo.ElleryAtSeconds, () => sim.Seconds > Silo.ElleryAtSeconds + 0.5);
        Assert.Equal(ellery ? 1 : 0, sim.ClockAdds);

        run.Walk(ToGuidance);
        Assert.Equal(Silo.GantryThreeY, sim.Player.Position.Y, 0.05f);
        Work(run, sim, 3, "guidance");
        run.Walk(ToFuel);
        Assert.Equal(Silo.GantryTwoY, sim.Player.Position.Y, 0.05f);
        Work(run, sim, 2, "fuel");
        run.Walk(DownTheWestStair);
        Assert.Equal(Silo.GantryOneY, sim.Player.Position.Y, 0.05f);
        run.Walk(corvane ? ByCorvanesDoor : RoundByThePumps);
        run.Walk(ToTheClamps);
        float left = sim.ClockLeft(Silo.LaunchClock);
        Work(run, sim, 1, "stop");
        Assert.Equal(GameSim.ClockPhase.Stopped, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal(GameSim.ShutterLabel, sim.Waiting?.Label);
        Assert.Equal((ellery ? 3 : 2), sim.ClockAdds);

        run.Walk(DownToThePit);
        Assert.Equal(Silo.PitY, sim.Player.Position.Y, 0.05f);
        CutTheBoxes(run, sim);
        run.Wait(0.3f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("shutters"));
        Assert.True(sim.ReckoningBegun);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("varrick"));
        Assert.False(run.Try(12f, 0f, 2f), "Walked into the trench before Varrick was beaten.");

        // The telephone, and then the guns; and then the base is going, at every clearance (R36: it was
        // Covert Agent's alone, and called THE LAIR).
        run.Wait(Silo.VarrickDeadBySeconds + 1f, () => sim.Mission.StateOf("varrick") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("varrick"));
        run.Wait(Silo.DestructAfterSeconds + 0.3f);
        Assert.Equal(GameSim.ClockPhase.Running, sim.ClockPhaseOf(Silo.LairClock));
        Assert.Equal("DESTRUCT", sim.Waiting?.Label);
        Assert.Equal(covert ? ObjectiveState.Open : ObjectiveState.Waiting, sim.Mission.StateOf("blow"));

        RunTheTrench(run, sim);
        run.Wait(0.5f);
        output.WriteLine($"{clearance}, {bay}: done in {sim.Mission.Stats.Seconds:0} s at a run, the garrison absent; {left:0} s were left on the count of {Silo.StartSeconds[rank]:0} "
            + $"(+{Silo.TerminalAdds[rank]:0} a terminal{(ellery ? ", +120 from Ellery" : string.Empty)}); the destruct count stood at {sim.ClockLeft(Silo.LairClock):0} of {Silo.EscapeSeconds[rank]:0}, health {sim.Vitals.Health:0}. "
            + string.Join("; ", sim.Mission.Objectives.Select((o, i) => $"{o.Id}={sim.Mission.StateOf(i)}")));
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Null(sim.Mission.FailedBecause);
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void EachGate_StopsAPlayerWhoHasNotWorkedItsTerminal()
    {
        // Walked, not reasoned about: at each gantry the scripted player goes straight for the gate.
        Level level = CountdownTests.Build();
        GameSim sim = Bays.NewSim(level, Silo.Bay, Difficulty.Agent);
        CavesRun run = new(sim);
        run.SendSoldiersAway();
        run.Walk(OutOfTheLift);
        run.Walk(ToGuidance[..^1]);
        run.Walk((7.3f, -7.3f), (7.3f, 3f));
        Assert.False(run.Try(11.75f, 3f, 4f), "Walked through gantry three's gate with guidance still up.");
        run.Walk((7.3f, -7.3f), (4f, -7.7f));
        Work(run, sim, 3, "guidance");

        run.Walk(ToFuel[..7]);
        run.Walk((7.3f, 7.3f), (-7.3f, 7.3f), (-7.3f, 3f));
        Assert.False(run.Try(-11.75f, 3f, 4f), "Walked through gantry two's gate with the fuel still on.");
        run.Walk((-7.3f, 7.3f), (6f, 7.8f));
        Work(run, sim, 2, "fuel");

        run.Walk(DownTheWestStair);

        // Corvane's door is a wall when he was not spared.
        Assert.False(run.Try(-8.4f, -8.5f, 3f), "Walked through Corvane's door, which is shut.");
        run.Walk((-11.75f, -9f));
        run.Walk(RoundByThePumps);
        run.Walk((-7.3f, -7.3f), (7.3f, -7.3f), (7.3f, 7.3f), (7.5f, 7.3f));
        Assert.False(run.Try(7.5f, 11.75f, 4f), "Walked through gantry one's gate with the count still running.");
        Assert.Equal(GameSim.ClockPhase.Running, sim.ClockPhaseOf(Silo.LaunchClock));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }
}
