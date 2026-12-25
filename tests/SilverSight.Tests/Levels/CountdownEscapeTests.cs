using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;
using Silo = SilverSight.Sim.Levels.Countdown;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What R36 brought to COUNTDOWN from Gavin's play: boards that show the real count, nobody stood behind
/// a rising door, Varrick's end by the base's own guns (or by gas), and the way out as the base destroys
/// itself: a clock that kills, explosions behind you, floor that burns and a trench twice as long.
/// </summary>
public sealed class CountdownEscapeTests(ITestOutputHelper output)
{
    private const float Step = CountdownTests.Step;

    /// <summary>Works the three terminals and cuts the four boxes from wherever the player is, and waits for Varrick's end; and, unless told not to, for the base to begin to go.</summary>
    internal static void EndVarrick(GameSim sim, bool going = true)
    {
        CountdownRuleTests.Work(sim, 3);
        CountdownRuleTests.Work(sim, 2);
        CountdownRuleTests.Work(sim, 1);
        CountdownRuleTests.CutBoxes(sim);
        CountdownTests.Run(sim, Silo.VarrickDeadBySeconds + 1f, () => sim.Mission.StateOf("varrick") == ObjectiveState.Done);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("varrick"));
        Assert.False(sim.DestructRunning);
        if (going)
        {
            CountdownTests.Run(sim, Silo.DestructAfterSeconds + 1f, () => sim.DestructRunning);
            Assert.True(sim.DestructRunning, "Varrick's end did not set the base going.");
        }

        // And a step more, for what waits on that to see it.
        CountdownTests.Run(sim, 2.5f * Step);
    }

    /// <summary>A sim with the garrison sent away and the player stood somewhere, facing along the trench.</summary>
    private static GameSim At(Level level, float x, float y, float z, string clearance = "agent")
    {
        GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Find(clearance), new Vector3(x, y, z), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        new CavesRun(sim).SendSoldiersAway();
        return sim;
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EveryBoard_ShowsTheClockItself_BeforeWhileAndAfterItRuns_AndThenTheBasesOwn(string clearance)
    {
        // Until R36 every board was a picture that read 03:59. (CountdownBot holds the same through a
        // whole fought run; this is each stage of a clock's life.)
        Level level = CountdownTests.Build();
        ClockBoardDef[] boards = level.Def.Mission!.Boards;
        Assert.True(boards.Length >= 8);
        Assert.DoesNotContain(level.Def.Props, prop => prop.Texture == "launch_clock");
        Assert.All(boards, board => Assert.Equal(board.Room, level.Rooms[level.FindRoom(board.Centre)].Def.Id));
        foreach (string stage in (string[])[Silo.Control, "g3.", "g2.", "g1.", "p.", Silo.Trench[0], Silo.Trench[1], Silo.Trench[2], Silo.Trench[3]])
        {
            Assert.Contains(boards, board => board.Room.StartsWith(stage, StringComparison.Ordinal) || (stage == "p." && board.Room == Silo.Apron));
        }

        GameSim sim = CountdownTests.Quiet(level, clearance);
        int rank = Mission.RankOf(clearance);
        void All(int whole, bool running)
        {
            for (int i = 0; i < boards.Length; i++)
            {
                BoardReading reading = sim.BoardShows(i);
                Assert.Equal(whole, reading.Whole);
                Assert.Equal(running, reading.Running);
            }
        }

        All((int)Silo.StartSeconds[rank], running: false);
        for (int second = 0; second < 30; second++)
        {
            CountdownTests.Run(sim, 0.97f);
            All(sim.Waiting!.Value.Whole, running: true);
            Assert.Equal(sim.Waiting.Value.Whole, SilverSight.Sim.Countdown.WholeOf(new SilverSight.Game.Hud.HudDirector().Build(sim, Vector2.Zero, scoped: false).WaitingSeconds));
        }

        // Stopped: each stays at what it was stopped at. Then the base's own, on the same boards.
        CountdownRuleTests.Work(sim, 3);
        CountdownRuleTests.Work(sim, 2);
        CountdownRuleTests.Work(sim, 1);
        int stopped = SilverSight.Sim.Countdown.WholeOf(sim.ClockLeft(Silo.LaunchClock));
        CountdownTests.Run(sim, 5f);
        All(stopped, running: false);
        CountdownRuleTests.CutBoxes(sim);
        CountdownTests.Run(sim, Silo.VarrickDeadBySeconds + Silo.DestructAfterSeconds + 1f, () => sim.DestructRunning);
        CountdownTests.Run(sim, 3f);
        Assert.InRange(sim.Waiting!.Value.Whole, (int)Silo.EscapeSeconds[rank] - 4, (int)Silo.EscapeSeconds[rank] - 1);
        All(sim.Waiting.Value.Whole, running: true);
        Assert.Equal("02:05", new BoardReading(125, 0, true).ToString());
    }

    [Fact]
    public void WhileAGateRises_NobodyOfTheNextStageIsBehindIt_AndNobodyAppearsInSight()
    {
        // Gavin: "the guards that are behind the slow blast doors just hang out there and can get shot,
        // maybe they spawn at stair base once you head in or after the doors are almost up properly".
        // Live. The player is stood at each gate in turn, looking through it as it comes up.
        Level level = CountdownTests.Build();
        (string Objective, int Gantry, Vector2 Gate, float Y, Vector2 Through, int Wave, int Party)[] gates =
        [
            ("guidance", 3, Silo.GateThree, Silo.GantryThreeY, new Vector2(1f, 0f), Silo.WaveTwo, Silo.PartyEast),
            ("fuel", 2, Silo.GateTwo, Silo.GantryTwoY, new Vector2(-1f, 0f), Silo.WaveOne, Silo.PartyWest),
            ("stop", 1, Silo.GateOne, Silo.GantryOneY, new Vector2(0f, 1f), Silo.WavePit, Silo.PartyPit),
        ];
        foreach ((string objective, int gantry, Vector2 gate, float y, Vector2 through, int wave, int party) in gates)
        {
            Vector2 stand = gate - through * 2.2f;
            GameSim sim = Bays.NewSimAt(level, Silo.Bay, Difficulty.Agent, new Vector3(stand.X, y, stand.Y), MathF.Atan2(-through.X, -through.Y));
            foreach (GuardState guard in sim.Guards.All)
            {
                // Everyone but the men this gate brings is out of it.
                if (guard.Wave != wave && guard.Wave != party)
                {
                    sim.Mission.NoteGuardHit(guard.Figure, sim.Tick + 1);
                    sim.Figures.States[guard.Figure].Health = 0f;
                    sim.Figures.States[guard.Figure].Absent = true;
                }
            }

            for (int above = 3; above >= gantry; above--)
            {
                sim.Devices.Status[CavesRun.Device(level, Silo.Terminal(above))].Opened = true;
                if (above > gantry)
                {
                    sim.Step(PlayerCommand.Idle, Step);
                    sim.Step(PlayerCommand.Idle, Step);
                }
            }

            int door = Devices.DoorNear(level, gate, y + 1f), rising = 0, came = 0;
            bool[] here = new bool[sim.Guards.All.Count];
            Vector3[] eyes = [.. from back in (float[])[0.6f, 2.2f, 4f] from side in (float[])[-1f, 0f, 1f]
                select new Vector3(gate.X - through.X * back + through.Y * side, y + 1.6f, gate.Y - through.Y * back + through.X * side)];
            for (int i = 0; i < (Silo.GateSeconds + GameSim.PartyHoldSeconds + 2f) * 60f; i++)
            {
                sim.Vitals.AddArmour(100f);
                sim.Step(PlayerCommand.Idle, Step);
                float open = sim.State.DoorOpen[door];
                rising += open is > 0f and < DoorRules.BlocksBodiesBelow ? 1 : 0;
                for (int g = 0; g < here.Length; g++)
                {
                    GuardState guard = sim.Guards.All[g];
                    if (guard.Wave != wave && guard.Wave != party)
                    {
                        continue;
                    }

                    FigureState body = sim.Figures.States[guard.Figure];
                    Assert.False(open < DoorRules.BlocksBodiesBelow && !body.Absent, $"'{guard.Id}' is there with {objective}'s gate {open:0.00} up.");
                    if (!body.Absent && !here[g])
                    {
                        // The step he comes in on: nowhere on the player's side of the gate can he be seen.
                        here[g] = true;
                        came++;
                        foreach (Vector3 eye in eyes)
                        {
                            foreach (float high in (float[])[0.4f, 1.2f, 1.7f])
                            {
                                Assert.False(level.FindRoom(eye) >= 0 && level.HasLineOfSight(sim.State, eye, body.Position + Vector3.UnitY * high), $"'{guard.Id}' came out of thin air in sight of {eye}.");
                            }
                        }
                    }
                }
            }

            output.WriteLine($"{objective}: {rising / 60f:0.0} s rising with nobody behind it; {came} came once it was up.");
            Assert.True(rising > 600, "The gate was never watched rising.");
            Assert.Equal(sim.Guards.All.Count(guard => guard.Wave == wave || guard.Wave == party), came);
        }
    }

    [Fact]
    public void TheGunsInHisBooth_WatchYouFromTheStart_AndNeverFireAtYou()
    {
        Level level = CountdownTests.Build();
        GameSim sim = At(level, 6f, Silo.PitY, -12f);
        CountdownTests.Run(sim, 3f);
        float before = sim.Turrets[0].Yaw;
        CavesRun run = new(sim);
        run.Walk((-6f, -12f));
        CountdownTests.Run(sim, 1f);
        Assert.True(MathF.Abs(before - sim.Turrets[0].Yaw) > 0.4f, "The gun did not follow the player across the pit.");
        Assert.All(sim.Turrets, gun => Assert.Equal(0, gun.Shots));
        Assert.Equal(100f, sim.Vitals.Health);

        // They are seen from the pit, through the glass, and are drawn where they are.
        Assert.All(level.Def.Mission!.Turrets, gun => Assert.Equal(Silo.Booth, level.Rooms[level.FindRoom(gun.Pivot)].Def.Id));
    }

    [Fact]
    public void HeIsSeenToGoDown_FromInFrontOfTheGlass_WhichStarsAndHolds_AndNothingReachesYou()
    {
        // Watched from a metre and a half off the glass, where anyone would stand: he is hit again and
        // again for a second or more, the pane stars in front of him, and the player is not touched.
        Level level = CountdownTests.Build();
        GameSim sim = At(level, 0f, Silo.PitY, -17f);
        CountdownRuleTests.Work(sim, 3);
        CountdownRuleTests.Work(sim, 2);
        CountdownRuleTests.Work(sim, 1);
        CountdownRuleTests.CutBoxes(sim);
        CountdownTests.Run(sim, Silo.GunsFireSeconds + 2f, () => sim.Turrets.Any(gun => gun.Shots > 0));
        double from = sim.Seconds;
        CountdownTests.Run(sim, 5f, () => sim.ReckoningDone);
        Assert.InRange(sim.Seconds - from, 1.0, 3.0);
        SimEvent[] stars = [.. sim.Events.Where(e => e.Kind == SimEventKind.PaneStarred)];
        Assert.True(stars.Length >= 6, $"Only {stars.Length} stars on the glass.");
        PropDef pane = level.Props[CavesRun.Prop(level, Silo.BoothGlassId)].Def;
        Assert.All(stars, star => Assert.True(star.Position.Z >= pane.Max.Z - 0.01f && star.Position.X > pane.Min.X && star.Position.X < pane.Max.X && star.Direction == Vector3.UnitZ));
        Assert.True(stars.Select(star => MathF.Round(star.Position.Y, 1)).Distinct().Count() >= 4, "The stars are in rows.");
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.PlayerHurt);

        // Nor in the first seconds after, by the explosions overhead: they are to be seen, not to kill
        // whoever has stood and watched.
        CountdownTests.Run(sim, Silo.DestructAfterSeconds + 8f);
        Assert.True(sim.BurstsGone >= 3);
        SimEvent[] hurt = [.. sim.Events.Where(e => e.Kind == SimEventKind.PlayerHurt)];
        Assert.True(hurt.Length == 0, string.Join("; ", hurt.Select(e => $"{e.Amount:0} from {e.Direction}")));
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void ByGasInstead_HeChokesBehindTheGlass_AndTheGunsNeverTurn()
    {
        // The other end Gavin offered. In the game it is one constant (Countdown.VarrickEnd); here the
        // same mission is given the other means, so that the way not taken still works.
        LevelDef def = Silo.Build(out _, Silo.Bay);
        def = def with { Mission = def.Mission! with { Reckoning = def.Mission.Reckoning! with { Means = ReckoningMeans.Gas } } };
        Level level = Level.Build(def);
        GameSim sim = CountdownTests.Quiet(level);
        EndVarrick(sim);
        FigureState he = sim.Figures.States[CavesRun.Figure(level, Silo.Varrick)];
        Assert.False(he.IsAlive);
        Assert.False(he.Absent);
        Assert.True(sim.Events.Count(e => e.Kind == SimEventKind.GasVented) > 5);
        Assert.All(sim.Turrets, gun => Assert.True(gun.Shots == 0 && gun.Target == -1));
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void TheBaseGoesAtEveryClearance_ItsVoiceSaysHowLong_AndWhoeverIsStillInItDies(string clearance)
    {
        // R31 gave Covert Agent alone a second count, and it killed nobody. Gavin asked for "timers to
        // suit for that sequence": every clearance has it now, and it kills.
        Level level = CountdownTests.Build();
        float start = Silo.EscapeSeconds[Mission.RankOf(clearance)];

        // Stood on gantry three, out of reach of every explosion.
        GameSim sim = At(level, 0f, Silo.GantryThreeY, -7.3f, clearance);
        Assert.Equal(GameSim.ClockPhase.Waiting, sim.ClockPhaseOf(Silo.LairClock));
        Assert.False(sim.DestructRunning);
        EndVarrick(sim);
        CountdownTests.Run(sim, 0.5f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DestructBegan);
        Assert.Equal("DESTRUCT", sim.Waiting?.Label);
        Assert.InRange(sim.Waiting!.Value.Seconds, start - 1f, start);
        Assert.Single(sim.Messages, Mission.SpeakerPrefix + string.Format(Silo.DestructStartSay, ClockWords.Of(start)).ToUpperInvariant());

        // It shudders all the while, unevenly; the explosions by the clock take their turn; and the
        // voice counts it down, but not the number it has just started with.
        CountdownTests.Run(sim, start - 2f);
        Assert.False(sim.PlayerDead);
        Assert.Equal(100f, sim.Vitals.Health);
        Assert.True(sim.Events.Count(e => e.Kind == SimEventKind.Rumble) > start / 4f);
        Assert.Equal(level.Def.Mission!.Destruct!.Bursts.Count(burst => burst.AtSeconds < sim.DestructSeconds), sim.BurstsGone);
        foreach (float at in (float[])[60f, 30f, 10f])
        {
            Assert.Equal(at < start ? 1 : 0, sim.Messages.Count(message => message == Mission.SpeakerPrefix + string.Format(Silo.DestructWarnSay, ClockWords.Of(at)).ToUpperInvariant()));
        }

        CountdownTests.Run(sim, 3f);
        Assert.Equal(GameSim.ClockPhase.RanOut, sim.ClockPhaseOf(Silo.LairClock));
        Assert.True(sim.PlayerDead);
        Assert.Equal(1, sim.ClockDeaths);
        Assert.Contains(Silo.LairBlew, sim.Messages);
        Assert.NotEqual(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Equal(clearance == "covert" ? ObjectiveState.Failed : ObjectiveState.Waiting, sim.Mission.StateOf("blow"));
    }

    [Fact]
    public void TheWayOutIsTwiceAsLong_WithASlabToJump_ADuct_AndFloorThatBurns()
    {
        Level level = CountdownTests.Build();
        float was = 48f, now = Silo.TrenchX1 - Silo.TrenchX0;
        Assert.True(now >= 2f * was, $"The trench is {now:0} m long; it was {was:0}.");

        // The slab: walked into, it stops you; past its end you can walk, and are burnt; jumped, neither.
        GameSim sim = At(level, 17f, Silo.PitY, 0.5f);
        EndVarrick(sim);
        CavesRun run = new(sim);
        Assert.False(run.Try(CountdownPlayTests.OverTheSlab.X, 0.5f, 1f), "The slab can be walked over.");
        Assert.Equal(0, sim.FireBites);
        GameSim jumped = At(level, 17f, Silo.PitY, 0.5f);
        EndVarrick(jumped);
        CountdownPlayTests.OverSlab(jumped);
        Assert.Equal(0, jumped.FireBites);
        Assert.Equal(100f, jumped.Vitals.Health);
        GameSim round = At(level, 17f, Silo.PitY, 2.5f);
        EndVarrick(round);
        Assert.True(new CavesRun(round).Try(20.4f, 2.5f, 3f), "The gap past the slab's end cannot be walked.");
        Assert.True(round.FireBites > 0 && round.Vitals.Health < 95f, "Going round the slab's end through the fire costs nothing.");
        Assert.False(round.PlayerDead);

        // The burning stretch beyond the duct: straight through it hurts; by the right-hand wall it does not.
        foreach ((float z, bool burns) in ((float, bool)[])[(-1f, true), (1.9f, false)])
        {
            GameSim there = At(level, Silo.BurnX0 - 2f, Silo.PitY, z);
            EndVarrick(there);
            Assert.True(new CavesRun(there).Try(Silo.BurnX1 + 0.7f, z, 4f));
            Assert.Equal(burns, there.FireBites > 0);
            Assert.False(there.PlayerDead);
        }

        // Nothing burns, bursts or shudders before he is dead.
        GameSim early = At(level, 19.1f, Silo.PitY, 2.5f);
        CountdownTests.Run(early, 5f);
        Assert.Equal(0, early.FireBites + early.BurstsGone);
        Assert.DoesNotContain(early.Events, e => e.Kind == SimEventKind.Rumble);
    }

    [Fact]
    public void TheExplosionsChaseARunner_AndCatchWhoeverStops()
    {
        // At a run, each goes off once the runner is past it and out of its reach: seen, felt and not hurt.
        Level level = CountdownTests.Build();
        GameSim sim = At(level, 12f, Silo.PitY, 0f);
        EndVarrick(sim);
        CavesRun run = new(sim);
        run.Walk(CountdownPlayTests.ToTheSlab[^1]);
        CountdownPlayTests.OverSlab(sim);
        run.Walk(CountdownPlayTests.OutToTheBoat);
        Assert.Equal(100f, sim.Vitals.Health);
        int trench = level.Def.Mission!.Destruct!.Bursts.Count(burst => burst.Box.Length == 4);
        Assert.True(sim.BurstsGone >= trench - 1, $"Only {sim.BurstsGone} went off behind a runner, of {trench} in the trench.");
        Assert.All(sim.Events.Where(e => e.Kind == SimEventKind.Explosion), blast => Assert.True(blast.Amount > 0f));
        output.WriteLine($"Out from the trench's door in {sim.DestructSeconds:0.0} s of the base going; {sim.BurstsGone} explosions; {sim.ClockLeft(Silo.LairClock):0} s left.");

        // Stood still beside one, it comes by the clock.
        BurstDef near = level.Def.Mission.Destruct.Bursts.First(burst => burst.At.X is > 50f and < 54f);
        GameSim stopped = At(level, near.At.X + 1.5f, Silo.PitY, near.At.Z - 1f);
        EndVarrick(stopped);
        CountdownTests.Run(stopped, near.AtSeconds + 1f);
        Assert.InRange(stopped.Vitals.Health, 40f, 95f);
    }
}
