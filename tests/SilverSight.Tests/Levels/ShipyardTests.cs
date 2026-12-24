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
/// SHIPYARD (R23): the level is sound and is what was settled with Gavin: one long quay, start on the
/// warehouse roof, nests of both kinds with patrols on the ground, three ways east, the freighter at
/// the far end and a boat under the quay at each.
/// </summary>
public sealed class ShipyardTests(ITestOutputHelper output)
{
    internal const float Step = 1f / 60f;

    internal static Level Build() => Bays.BuildRig(Shipyard.Bay, RigTime.Night, -1, []);

    /// <summary>
    /// The level with the men in the nests and nobody on the ground: for trying the nests alone. (A guard
    /// who is only marked as away still hears, and comes.)
    /// </summary>
    internal static Level BuildNestsOnly()
    {
        LevelDef def = Shipyard.Build();
        return Level.Build(def with { Figures = [.. def.Figures.Where(figure => figure.Guard is null || figure.Guard.Nest is not null)] });
    }

    /// <summary>A sim in which nobody senses or walks, and nothing watches: for trying the place itself.</summary>
    internal static GameSim Quiet(Level level, string difficulty = "agent", Vector3? at = null, float yaw = 0f)
    {
        GameSim sim = at is Vector3 where
            ? Bays.NewSimAt(level, Shipyard.Bay, Difficulty.Find(difficulty), where, yaw)
            : Bays.NewSim(level, Shipyard.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    internal static void SendGuardsAway(GameSim sim)
    {
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }
    }

    internal static void Idle(GameSim sim, float seconds, Func<bool>? until = null)
    {
        for (int i = 0; i < seconds * 60f && until?.Invoke() != true; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    internal static int FigureOf(Level level, string id)
    {
        for (int i = 0; i < level.Figures.Count; i++)
        {
            if (level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"No figure '{id}'.");
    }

    /// <summary>
    /// The rooms that can be walked to on the level's own ground from a room, with only some of its locked
    /// gates opened. Roofs and cabs are left out: they are joined to the ground for the eye, and are got
    /// to by ladders, which the walking tests cover.
    /// </summary>
    private static HashSet<string> Reached(Level level, string from, params Vector2[] opened)
    {
        HashSet<int> seen = [level.RoomIndex(from)];
        Queue<int> queue = new([level.RoomIndex(from)]);
        while (queue.Count > 0)
        {
            int here = queue.Dequeue();
            foreach (int index in level.Rooms[here].Portals)
            {
                Portal portal = level.Portals[index];
                Vector2 middle = (portal.A + portal.B) / 2f;
                bool locked = portal.Def.Door is { Locked: true } && !opened.Any(at => Vector2.Distance(at, middle) < 0.6f);
                int next = portal.RoomA == here ? portal.RoomB : portal.RoomA;
                bool upper = level.Rooms[next].FloorMin > 2.7f && !level.Rooms[next].Def.Id.StartsWith("ship", StringComparison.Ordinal);
                if (!locked && !upper && !portal.Def.Fence && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return [.. seen.Select(index => level.Rooms[index].Def.Id)];
    }

    [Fact]
    public void TheQuayIsThreeYardsInALine_EachShutByAGate_WhosePassIsOnTheManInTheNestOverIt()
    {
        // R29, on Gavin's "the levels tend to feel a bit too broad/open so you can bypass a lot of them".
        LevelDef def = Shipyard.Build();
        Level level = Level.Build(def);
        string Ground(float x, float z) => level.Rooms[level.FindRoom(new Vector3(x, 0.5f, z), -1)].Def.Id;
        Vector2[] gates = [.. Shipyard.Gates];
        string start = Ground(40f, 50f);

        // With no pass: the first yard, by apron, lanes and road, and nothing east of its fence.
        HashSet<string> first = Reached(level, start);
        Assert.Contains(Ground(80f, 12f), first);
        Assert.Contains(Ground(59.5f, 24f), first);
        Assert.Contains(Shipyard.DropBox, first);
        Assert.DoesNotContain(Ground(100f, 50f), first);
        Assert.DoesNotContain(Ground(100f, 12f), first);
        Assert.DoesNotContain(Shipyard.GangwayHead, first);

        // With the first gate open: the rail yard and the harbour office, and no further.
        HashSet<string> second = Reached(level, start, gates[0]);
        Assert.Contains(Ground(100f, 50f), second);
        Assert.Contains(Shipyard.OfficeBack, second);
        Assert.DoesNotContain(Ground(160f, 50f), second);
        Assert.DoesNotContain(Shipyard.CargoBox, second);

        // With the second: the east rows and the east boat, and not her gangway.
        HashSet<string> third = Reached(level, start, gates[0], gates[1]);
        Assert.Contains(Ground(160f, 12f), third);
        Assert.Contains(Shipyard.CargoBox, third);
        Assert.Contains(Shipyard.PontoonEast, third);
        Assert.DoesNotContain(Shipyard.GangwayHead, third);
        Assert.DoesNotContain(Shipyard.ShipDeck, third);

        // With all three: aboard. And with any one of them shut, not.
        Assert.Contains(Shipyard.ShipDeck, Reached(level, start, gates));
        foreach (Vector2 gate in gates)
        {
            Assert.DoesNotContain(Shipyard.ShipDeck, Reached(level, start, [.. gates.Where(other => other != gate)]));
        }

        // Each gate has a reader for its own pass, and the pass is on a man in a nest in the yard before it.
        (string Reader, CardLevel Card, string Carrier)[] passes =
        [
            (Shipyard.GateReaders[0], CardLevel.Blue, Shipyard.Snipers[0]), (Shipyard.GateReaders[1], CardLevel.Amber, Shipyard.Spotters[0]),
            (Shipyard.GateReaders[2], CardLevel.Red, Shipyard.Snipers[1]),
        ];
        for (int i = 0; i < passes.Length; i++)
        {
            (string reader, CardLevel card, string carrier) = passes[i];
            DeviceDef device = def.Devices.Single(found => found.Id == reader);
            Assert.Equal(DeviceKind.CardReader, device.Kind);
            Assert.Equal(card, device.Card);
            Assert.Equal(gates[i], device.Door);
            FigureDef figure = def.Figures.Single(found => found.Id == carrier);
            Assert.Equal(card, figure.Guard!.Carries);
            Assert.NotNull(figure.Guard.Nest);
            Assert.True(figure.Position.X < Shipyard.FenceX[i], $"{carrier} has gate {i + 1}'s pass and is beyond it.");
            Assert.True(i == 0 || figure.Position.X > Shipyard.FenceX[i - 1], $"{carrier} has gate {i + 1}'s pass and is two yards back.");
            Assert.Equal(1, def.Figures.Count(found => found.Guard is { } guard && guard.Carries == card));
        }

        // The yard is drawn brighter than it was and its dark is still dark: under no lamp you are hidden, under one you are not.
        GameSim dark = Quiet(level, at: new Vector3(59.5f, 0f, 26f));
        Idle(dark, 0.5f);
        Assert.True(dark.Guards.PlayerDarkness > 0.9f, $"A lane between the stacks is lit: darkness {dark.Guards.PlayerDarkness:0.00}.");
        GameSim lit = Quiet(level, at: new Vector3(46f, 0f, 52.6f));
        Idle(lit, 0.5f);
        Assert.True(lit.Guards.PlayerDarkness < 0.5f, $"Under an apron lamp it is dark: darkness {lit.Guards.PlayerDarkness:0.00}.");
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Shipyard.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures, {def.Props.Count} props, {def.Lamps.Count} lamps, {def.Devices.Count} devices.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        // A kerb stands across a roof's edge on purpose: that is what stops a walk off it.
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal) && !problem.Text.Contains(".kerb.", StringComparison.Ordinal));
        // The far jetty is across the water on purpose: a man is glimpsed on it, and nothing reaches it.
        Assert.DoesNotContain(SilverSight.Sim.Gear.LockCheck.Problems(level, Shipyard.StartPad), problem => !problem.Contains(Shipyard.FarJetty, StringComparison.Ordinal));
        foreach (Difficulty difficulty in Difficulty.All)
        {
            Assert.Empty(new Mission(level, difficulty).Problems);
        }
    }
}
