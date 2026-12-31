using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// SIEGE's house (R41): it is ARCHIVE's, ARCHIVE is not touched by it, and there is one way through it,
/// from the roof to the stacks and by the book lift to the front door.
/// </summary>
public sealed class SiegeTests(ITestOutputHelper output)
{
    [Fact]
    public void TheLevel_Builds_WithNoTrouble_AndPassesTheChecker()
    {
        LevelDef def = Siege.Build(out IReadOnlyList<string> problems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        IReadOnlyList<string> locks = SilverSight.Sim.Gear.LockCheck.Problems(level, Siege.StartPad);
        foreach (string problem in (string[])[.. problems, .. level.Problems, .. found.Select(problem => $"{problem.Severity}: {problem.Text}"), .. locks])
        {
            output.WriteLine(problem);
        }

        Assert.Empty(problems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.Empty(locks);
        GameSim sim = SiegeRun.NewSim(Difficulty.CovertAgent);
        Assert.Empty(sim.Mission.Problems);
        Assert.Equal(Archive.RoofY, sim.Player.Position.Y, 0.1f);
        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Props.Count} props, {def.Lamps.Count} lamps, {def.Figures.Count} figures.");
    }

    [Fact]
    public void BuildingSiege_LeavesArchiveAsItWas()
    {
        // SIEGE is cut from ARCHIVE's finished level: nothing it does may reach back into it.
        string before = LevelJson.Write(Archive.Build());
        Siege.Build();
        Assert.Equal(before, LevelJson.Write(Archive.Build()));

        // And ARCHIVE still has all that SIEGE took out.
        LevelDef archive = Archive.Build();
        Assert.Contains(archive.Rooms, room => room.Id == Archive.Roof);
        Assert.Contains(archive.Rooms, room => room.Id == "lift.5");
        Assert.Contains(archive.Rooms, room => room.Id == "g.stairfoot");
        Assert.NotNull(archive.Mission);
    }

    /// <summary>Every room that can be got to from a room on foot or by a ladder, with some rooms taken away.</summary>
    internal static HashSet<string> WalkedFrom(Level level, string start, Func<string, bool> gone)
    {
        int first = Enumerable.Range(0, level.Rooms.Count).First(i => level.Rooms[i].Def.Id == start);
        HashSet<int> seen = [first];
        Queue<int> queue = new([first]);
        while (queue.Count > 0)
        {
            int room = queue.Dequeue();
            foreach (int index in level.Rooms[room].Portals)
            {
                Portal portal = level.Portals[index];
                int other = portal.RoomA == room ? portal.RoomB : portal.RoomA;
                if (!portal.Def.Fence && other >= 0 && !gone(level.Rooms[other].Def.Id) && seen.Add(other))
                {
                    queue.Enqueue(other);
                }
            }
        }

        return [.. seen.Select(i => level.Rooms[i].Def.Id)];
    }

    /// <summary>A stage's last way on, by the start of its rooms' ids, and what cannot be got to without it.</summary>
    public static TheoryData<string, string, string[]> Gates => new()
    {
        { "the roof stair", "main.3.", [Archive.SecondCorridor + ".w", Archive.Chief, Archive.Typing, Archive.Watch, Archive.Cage, Archive.Street] },
        { "the reading room", Archive.Reading, [Archive.Index, Archive.Chief, Siege.SecondEast] },
        { "the card index", Archive.Index, [Archive.Chief, Siege.SecondEast] },
        { "the main stair's second flight", "main.2.", [Archive.Typing, Archive.MarshRoom, Archive.HaskRoom, Archive.Watch, Archive.Cage, Archive.Street] },
        { "the typing pool", Archive.Typing, [Archive.MarshRoom, Archive.HaskRoom, Archive.Watch, Archive.Cage, Archive.Street] },
        { "the back stair", "back.1.", [Archive.Watch, Archive.Lobby, Archive.Cage, Archive.Street] },
        { "the lobby", Archive.Lobby, [Archive.TopEast, Archive.Cage, Siege.LiftFoot, Archive.Post, Archive.Street] },
        { "the book lift", "lift.1", [Archive.Post, Archive.Hall, Archive.Counter, Archive.GroundCorridor, Archive.Street] },
    };

    [Theory]
    [MemberData(nameof(Gates))]
    public void ThereIsOneWayThrough_AndNothingGetsRoundAStage(string name, string gate, string[] beyond)
    {
        Level level = SiegeRun.Build();
        HashSet<string> all = WalkedFrom(level, Siege.RoofNorth, _ => false);
        HashSet<string> without = WalkedFrom(level, Siege.RoofNorth, id => id.StartsWith(gate, StringComparison.Ordinal));
        foreach (string room in beyond)
        {
            Assert.Contains(room, all);
            Assert.False(without.Contains(room), $"'{room}' can be got to without {name}.");
        }
    }

    [Fact]
    public void TheLiftsHatch_StaysShut_UntilItsBrakeIsLetOffInTheCage_AndTheWholeWayCanBeWalked()
    {
        GameSim sim = SiegeRun.NewSim();
        TowerTests.SendGuardsAway(sim);
        TowerTests.Player player = new(sim);
        player.Walk(SiegeRun.RoofToSecond);
        player.Walk(SiegeRun.SecondToChief);
        Assert.Equal(Archive.Chief, player.Room);
        player.Walk([.. SiegeRun.SecondToChief.Reverse().Skip(1), (1f, 12.5f)]);
        player.Walk(SiegeRun.SecondToFirst);
        player.Walk(SiegeRun.FirstToBack);
        player.Walk(SiegeRun.BackToBelow);
        player.Walk(SiegeRun.BelowToCage[..6]);

        // Past the hatch on the way down: it is shut, and Use does nothing to it.
        int hatch = Enumerable.Range(0, sim.Level.Doors.Count).First(
            door => sim.Level.Portals[sim.Level.Doors[door]] is Portal portal && Vector2.Distance((portal.A + portal.B) / 2f, Siege.LiftHatch) < 0.5f);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        bot.WalkTo(26.2f, 2f);
        Assert.False(bot.WalkTo(30.9f, 2f, SilverSight.Sim.Input.CommandButtons.Crouch, seconds: 4f), "The lift could be got into before its brake was off.");
        Assert.Equal(DoorPhase.Closed, sim.Doors.Phase(hatch));

        player.Walk((26.2f, 2f), (26.2f, -0.6f));
        player.Walk(SiegeRun.BelowToCage[6..]);
        Assert.Equal(Archive.Cage, player.Room);
        player.UseAt(13.25f, 7.32f, 6f, () => sim.Mission.StateOf("brake") == ObjectiveState.Done);
        player.Walk(SiegeRun.CageToHatch);
        SiegeRun.UpTheLift(sim);
        Assert.Equal(Archive.Post, player.Room);
        player.Walk(SiegeRun.PostToStreet);
        Assert.Equal(Archive.Street, player.Room);
    }

    [Fact]
    public void EveryLandingPad_IsClearFloor_StraightInFromItsWindow()
    {
        LevelDef def = Siege.Build();
        PadDef[] pads = [.. def.Pads.Where(pad => pad.Id.StartsWith("land.", StringComparison.Ordinal))];
        Assert.Equal(7, pads.Length);
        foreach (PadDef pad in pads)
        {
            PropDef pane = def.Props.Single(prop => prop.Id == pad.Id.Replace("land.", "pane.", StringComparison.Ordinal));
            Assert.True(pane.Glass);

            // A body's width either side of him, the whole way from the glass.
            foreach (PropDef prop in def.Props.Where(prop => prop.Room == pad.Room && !prop.Scenery))
            {
                bool inTheWay = prop.Max.X > pad.Position.X - 0.35f && prop.Min.X < pad.Position.X + 0.35f && prop.Min.Z < pad.Position.Z + 0.35f;
                Assert.False(inTheWay, $"'{prop.Id}' is where the man from '{pane.Id}' comes in.");
            }
        }
    }
}
