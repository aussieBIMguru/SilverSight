using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// PRISON (R25): the level is sound, and is what was settled with Gavin: three floors climbed in one
/// line, each shut off from the next by a gate that answers to a card found on the floor before it.
/// </summary>
public sealed class PrisonTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Prison.Bay, RigTime.Night, -1, []);

    internal static void Run(GameSim sim, float seconds, Func<bool>? until = null, CommandButtons buttons = CommandButtons.None)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = buttons }, Step);
        }
    }

    internal static int Figure(Level level, string id) => Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == id);

    internal static int Device(Level level, string id) => Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == id);

    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Prison.Build(out IReadOnlyList<string> problems);
        foreach (string problem in problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Level level = Level.Build(def);
        foreach (string problem in level.Problems)
        {
            output.WriteLine(problem);
        }

        Assert.Empty(level.Problems);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (CheckProblem problem in found)
        {
            output.WriteLine($"{problem.Severity}: {problem.Text}");
        }

        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Prison.StartPad));
        GameSim sim = Bays.NewSim(level, Prison.Bay, Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Figures.Count} figures, {def.Figures.Count(figure => figure.Guard is not null)} of them contractors.");
    }

    [Fact]
    public void NothingFloats_NoWayIsPlugged_AndTheThemeIsItsOwn()
    {
        Level level = Build();
        List<string> floating = Floating.Things(level);
        foreach (string thing in floating)
        {
            output.WriteLine(thing);
        }

        Assert.Empty(floating);
        List<string> plugs = WalkFlood.Plugs(level);
        foreach (string plug in plugs)
        {
            output.WriteLine(plug);
        }

        Assert.Empty(plugs);
        Assert.Equal((SilverSight.Game.Audio.Music.PrisonCalm, SilverSight.Game.Audio.Music.PrisonTense), SilverSight.Game.Audio.Music.ThemeOf(Prison.Bay));
    }

    /// <summary>The rooms that can be walked to from a room with only some of the level's locked doors opened.</summary>
    private static HashSet<string> Reached(Level level, string from, params Vector2[] opened)
    {
        HashSet<int> seen = [level.RoomIndex(from)];
        Queue<int> queue = new([level.RoomIndex(from)]);
        while (queue.Count > 0)
        {
            int here = queue.Dequeue();
            Room room = level.Rooms[here];
            foreach (int index in room.Portals)
            {
                Portal portal = level.Portals[index];
                Vector2 middle = (portal.A + portal.B) / 2f;
                bool locked = portal.Def.Door is { Locked: true } && !opened.Any(at => Vector2.Distance(at, middle) < 0.4f);
                int next = portal.RoomA == here ? portal.RoomB : portal.RoomA;
                if (!locked && !portal.Def.Fence && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return [.. seen.Select(index => level.Rooms[index].Def.Id)];
    }

    [Fact]
    public void TheWayThroughIsOneLine_EachFloorShutOffByItsGate_AndNoStageCanBeSkipped()
    {
        Level level = Build();

        // With no card: the cells' floor and nothing above it.
        HashSet<string> cells = Reached(level, Prison.Cell);
        Assert.Contains(Prison.OtherCell, cells);
        Assert.Contains(Prison.GuardRoom, cells);
        Assert.DoesNotContain(Prison.CellLobby, cells);
        Assert.DoesNotContain(Prison.Corridor, cells);

        // With the blue card's gate open: the middle floor, your gear and your file, and no further.
        HashSet<string> middle = Reached(level, Prison.Cell, Prison.CellGate);
        Assert.Contains(Prison.Property, middle);
        Assert.Contains(Prison.Records, middle);
        Assert.Contains(Prison.Office, middle);
        Assert.DoesNotContain(Prison.MiddleLobby, middle);
        Assert.DoesNotContain(Prison.TopCorridor, middle);

        // With the amber card's as well: the top floor and its bay, and not the yard.
        HashSet<string> top = Reached(level, Prison.Cell, Prison.CellGate, Prison.MiddleGate);
        Assert.Contains(Prison.Duty, top);
        Assert.Contains(Prison.LoadingBay, top);
        Assert.DoesNotContain(Prison.Yard, top);
        Assert.DoesNotContain(Prison.Road, top);

        // And the shutter is the only way to the road: with the gates below shut it leads nowhere back.
        Assert.Contains(Prison.Road, Reached(level, Prison.Cell, Prison.CellGate, Prison.MiddleGate, Prison.ShutterAt));

        // Each floor is joined to the next by one opening only: take the gate's doorway away and the
        // level falls in two. (A second stair or a vent would show here.)
        foreach (Vector2 gate in (Vector2[])[Prison.CellGate, Prison.MiddleGate, Prison.ShutterAt])
        {
            Vector2[] others = [.. ((Vector2[])[Prison.CellGate, Prison.MiddleGate, Prison.ShutterAt]).Where(other => other != gate)];
            Assert.DoesNotContain(Prison.Road, Reached(level, Prison.Cell, others));
        }

        // The cards are where the line needs them: blue on the floor of the cells, amber on the middle, red on the top.
        (string Who, CardLevel Card, float Y)[] carriers = [(Prison.MealGuard, CardLevel.Blue, Prison.CellsY), (Prison.MiddleChief, CardLevel.Amber, Prison.MiddleY), (Prison.Foreman, CardLevel.Red, Prison.TopY)];
        foreach ((string who, CardLevel card, float y) in carriers)
        {
            FigureDef figure = level.Figures[Figure(level, who)].Def;
            Assert.Equal(card, figure.Guard!.Carries);
            Assert.Equal(y, figure.Position.Y);
        }

        Assert.Equal(1, level.Def.Figures.Count(figure => figure.Guard is { Carries: CardLevel.Blue }));
        Assert.Equal(1, level.Def.Figures.Count(figure => figure.Guard is { Carries: CardLevel.Amber }));
        Assert.Equal(1, level.Def.Figures.Count(figure => figure.Guard is { Carries: CardLevel.Red }));
    }

    [Fact]
    public void EveryContractorIsInBlack_MenAndWomen_AndThereAreEnoughToFight()
    {
        LevelDef def = Prison.Build();
        FigureDef[] contractors = [.. def.Figures.Where(figure => figure.Guard is not null)];
        Assert.All(contractors, figure => Assert.StartsWith("contractor", figure.Outfit));
        Assert.Contains(contractors, figure => figure.Outfit == "contractor_woman");
        Assert.Contains(contractors, figure => figure.Outfit == "contractor");
        Assert.True(contractors.Count(figure => figure.Guard!.Wave == 0) >= 30, "Too few on duty for a fight all the way up.");
        Assert.True(contractors.Count(figure => figure.Guard!.Wave >= SiegeDef.FirstWave) >= 18, "Too few in the parties who come for you.");
        Assert.Equal(6, def.Mission!.Parties.Length);
    }
}
