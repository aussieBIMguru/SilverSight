using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Missions;

/// <summary>What ESCAPE shows of the other half of the same night (R58): somebody upside down in the cell across, somebody on the gantry, and a rifle that has a line.</summary>
public sealed class EscapeOverlapTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static GameSim Start() => Bays.NewSim(Level.Build(Escape.Build()), Escape.Bay, Difficulty.Agent);

    private static void Run(GameSim sim, float seconds, PlayerCommand? command = null, Func<bool>? until = null, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            each?.Invoke();
        }
    }

    /// <summary>Gavin: "we need to see sparrow upside down rapelling through the window of the adjacent cell".</summary>
    [Fact]
    public void SomebodyIsSeenUpsideDown_ThroughBothWindows_AndIsGoneAgain()
    {
        GameSim sim = Start();
        sim.Player.Place(sim.Level, new Vector3(Escape.CellDoor.X, Escape.CellY, 8.6f), MathF.PI);
        Run(sim, 7f);
        Assert.Equal(-1, sim.HangingFigure);

        // The face is at the window for some seconds, and there is a clear look at it from inside the player's own door.
        int seen = 0;
        Run(sim, 9f, each: () =>
        {
            if (sim.HangingFigure >= 0)
            {
                Vector3 feet = sim.Figures.States[sim.HangingFigure].Position, face = feet + Vector3.UnitY * 0.3f;
                seen += sim.Level.HasLineOfSight(sim.State, sim.Player.Eye, face, sim.Player.Room) ? 1 : 0;
            }
        });
        output.WriteLine($"seen for {seen / 60f:0.0} s");
        Assert.True(seen > 3 * 60, $"seen for only {seen / 60f:0.0} s");

        // Down at the slot as the box goes under, and out of the cell not long after.
        Run(sim, 3f, until: () => sim.MoverStarted(0));
        Assert.True(sim.OnTheRope);
        Assert.InRange(sim.Figures.States[sim.HangingFigure].Position.Y, Escape.HeadAtSlot - 0.02f, Escape.HeadAtSlot + 0.05f);
        Run(sim, 4f);
        Assert.False(sim.OnTheRope);
    }

    /// <summary>Gavin: "and the gantry above when we escape": they are at the board as you come out, in plain sight, and then they are gone.</summary>
    [Fact]
    public void SomebodyIsAtTheBoard_AsYouComeOut_AndRuns()
    {
        GameSim sim = Start();
        sim.Player.Place(sim.Level, new Vector3(Escape.CellDoor.X, Escape.CellY, 7.6f), MathF.PI);
        Run(sim, 60f, PlayerCommand.Idle with { Buttons = CommandButtons.Use }, () => sim.CellsOpen);
        Assert.True(sim.CellsOpen);
        sim.Player.Place(sim.Level, new Vector3(Escape.CellDoor.X, Escape.CellY, 10.8f), -MathF.PI / 2f);
        Run(sim, 0.5f);
        Assert.True(sim.HangingFigure >= 0);
        Vector3 head = sim.Figures.States[sim.HangingFigure].Position + Vector3.UnitY * 1.65f;
        Assert.InRange(head.Y, Escape.GantryY + 1.5f, Escape.GantryHead);
        Vector3 way = head - sim.Player.Eye;
        bool blocked = sim.Level.RayCast(sim.State, sim.Player.Eye, Vector3.Normalize(way), way.Length() - 0.05f, sim.Player.Room, out RayHit hit, sight: true);
        Assert.False(blocked, $"from {sim.Player.Eye} to {head}: {hit}");
        Run(sim, 20f, until: () => sim.HangingFigure < 0);
        Assert.Equal(-1, sim.HangingFigure);
        Assert.InRange(sim.Seconds, 0, 70);
    }

    /// <summary>The box crosses behind the backs of both of them: what RESCUE asks of whoever pushes it.</summary>
    [Fact]
    public void TheBoxCrosses_WithNobodyLooking()
    {
        GameSim sim = Start();
        Run(sim, 25f, until: () => sim.MoverStarted(0));
        foreach (string id in Escape.Jailers)
        {
            FigureState body = sim.Figures.States[Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id)];
            Vector2 facing = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw)), lane = new Vector2(Escape.CellDoor.X, 12f) - new Vector2(body.Position.X, body.Position.Z);
            output.WriteLine($"{id} at {body.Position}, yaw {body.Yaw:0.00}");
            Assert.True(lane.Length() > 1.6f, $"{id} is standing in its way");
            Assert.True(Vector2.Dot(facing, lane) < 0f, $"{id} is looking down at it from {body.Position}");
        }
    }

    /// <summary>
    /// Gavin, 31 Dec 2026: "hes behind the first set of targets i think so that wont work in reality". Whoever is shot is shot down a clear line from
    /// the parapet, past everything drawn.
    /// </summary>
    [Fact]
    public void EveryMark_IsShot_DownAClearLine()
    {
        GameSim sim = Start();
        sim.Player.Place(sim.Level, new Vector3(Escape.CellDoor.X, Escape.CellY, 7.6f), MathF.PI);
        Run(sim, 60f, PlayerCommand.Idle with { Buttons = CommandButtons.Use }, () => sim.CellsOpen);
        Run(sim, 6f);
        foreach ((Vector3 at, float yaw, int by) in new[] { (new Vector3(54.5f, Escape.WallY, 7.2f), -MathF.PI / 2f, 2), (new Vector3(97.6f, Escape.WallY, 13f), MathF.PI, 5), (new Vector3(92f, Escape.WallY, 56f), MathF.PI / 2f, 7) })
        {
            sim.Player.Place(sim.Level, at, yaw);
            double since = sim.Seconds;
            Run(sim, 40f, PlayerCommand.Idle with { Move = new Vector2(0f, 0.5f) }, () => sim.MarksShot >= by, () =>
            {
                sim.Vitals.Heal(100f);
                if (sim.OverwatchSight is { Aim: 0f } first)
                {
                    int inTheWay = sim.InTheWay(first.Eye, first.Target);
                    Assert.InRange(first.Eye.Z, Escape.NestNorth, Escape.NestSouth);
                    Assert.True(inTheWay < 0, $"{(inTheWay < 0 ? "" : sim.Level.Props[inTheWay].Def.Id)} is in the way of {first.Target}");
                }
            });
            output.WriteLine($"{sim.MarksShot} after {sim.Seconds - since:0.0} s");
            Assert.Equal(by, sim.MarksShot);
        }
    }

    /// <summary>Boots are seen through the slot at the foot of a shut cell door, and nothing is through the leaf between it and the window.</summary>
    [Fact]
    public void ACellDoor_IsSeenThrough_AtTheWindowAndAtTheSlot_AndNowhereElse()
    {
        Level level = Level.Build(Escape.Build());
        LevelState state = new(level);
        bool Through(float height) => level.HasLineOfSight(state, new Vector3(Escape.CellDoor.X, height, 9f), new Vector3(Escape.CellDoor.X, height, 11f));
        Assert.True(Through(0.1f));
        Assert.True(Through(1.5f));
        Assert.False(Through(0.7f));
        Assert.False(level.HasLineOfSight(state, new Vector3(Escape.CellDoor.X + 0.45f, 0.1f, 9f), new Vector3(Escape.CellDoor.X + 0.45f, 0.1f, 11f)));
    }
}
