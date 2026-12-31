using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What FORTRESS (R55) does by itself: gates that hold everybody, a screen that goes round, and the order things happen in once the worm is in.</summary>
public sealed class FortressScriptTests
{
    private static MissionDef Def => FortressWholeRun.Built.Def.Mission!;

    private static RadioCueDef Cue(string says) => Assert.Single(Def.Cues, cue => cue.Line.Contains(says, StringComparison.Ordinal));

    /// <summary>
    /// Until the power goes, the gates on the steps are shut to the men above as well as to the player: if one of them could come down
    /// through a gate he would leave it open, and the generators need never be found.
    /// </summary>
    [Fact]
    public void NobodyComesThroughTheGates_UntilThePowerIsOff()
    {
        FortressWholeRun run = new("agent", "near-perfect", 1u, frozen: true);
        Level level = FortressWholeRun.Built;
        int[] gates = [.. new[] { Fortress.WestGate, Fortress.EastGate }.Select(at => Enumerable.Range(0, level.Doors.Count).MinBy(door =>
        {
            Portal portal = level.Portals[level.Doors[door]];
            return Vector2.Distance((portal.A + portal.B) / 2f, at) + MathF.Abs(portal.Sill - Fortress.MiddleY);
        }))];
        Vector3 above = new(20f, Fortress.VillaY, 30f), below = new(20f, Fortress.MiddleY, 52f);
        RoutePath path = new();
        bool Way() => run.Sim.Guards.Planner.Plan(above, level.RoomIndex(Fortress.Upper), below, level.RoomIndex(Fortress.Middle), path);
        int before = 0, after = 0;
        run.Watch = () =>
        {
            // Asked now and then: a way is dear to plan.
            if ((long)(run.Sim.Seconds * 60.0) % 60 != 0)
            {
                return;
            }

            if (run.Sim.Mission.StateOf("power") != ObjectiveState.Done)
            {
                Assert.False(Way(), $"a way down through the gates at {run.Sim.Seconds:0} s, with the power on");
                Assert.All(gates, gate => Assert.True(run.Sim.State.DoorBarred[gate]));
                before++;
            }
            else if (after++ > 2)
            {
                Assert.True(Way(), "no way through the gates with the power off");
            }
        };

        Assert.StartsWith("won", run.Play(), StringComparison.Ordinal);
        Assert.True(before > 10 && after > 10, $"asked {before} times before and {after} after");
    }

    /// <summary>
    /// The screen cuts between its three scenes, each filmed in a set that nobody can walk into: the trolleys go along, the prisoners go down
    /// as the gas comes up, and the second time round it all happens again from the start.
    /// </summary>
    [Fact]
    public void TheScreen_ShowsThreeScenesInTurn_FilmedInRoomsWithNoWayIn_AndEachStartsAfresh()
    {
        Level level = FortressWholeRun.Built;
        GameSim sim = Bays.NewSim(level, Fortress.Bay, Difficulty.Find("agent"), seed: 3u);
        sim.Guards.Frozen = true;
        LiveFeedDef film = Def.Feed!;
        Assert.Equal(3, film.Cuts.Length);
        Assert.All(film.Cuts, cut => Assert.DoesNotContain(level.Portals, portal => portal.RoomA == level.FindRoom(cut.Lens) || portal.RoomB == level.FindRoom(cut.Lens)));
        // Plain scenery is drawn into its room, and stays there whatever the sim says: the crew walked through a tank that never moved.
        Assert.All(level.Props.Where(prop => film.Cuts.Any(cut => cut.Moves is string moves && prop.Def.Id.StartsWith(moves, StringComparison.Ordinal))), prop => Assert.True(prop.Def.Breaks > 0, prop.Def.Id));
        int glass = Enumerable.Range(0, level.Props.Count).Single(i => level.Props[i].Def.Id == film.Cuts[0].Moves + "glass");
        int porter = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == film.Cuts[0].Moves + "1");
        int prisoner = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == film.Cuts[1].Falls[0].Figure), ward = level.FindRoom(film.Cuts[1].Lens);
        for (int round = 0; round < 2; round++)
        {
            for (int cut = 0; cut < film.Cuts.Length; cut++)
            {
                Run(sim, 0.2f);
                Assert.Equal(cut, sim.FilmCut);
                Assert.True(GamePresenter.FeedPose(sim, film, out CameraPose pose));
                Assert.Equal(film.Cuts[cut].Lens, pose.Eye);
                if (cut == 0)
                {
                    Assert.True(sim.State.PropShift[glass].Length() < 0.4f && Vector3.Distance(sim.Figures.States[porter].Position, level.Figures[porter].Def.Position) < 0.4f, "not back at the start");
                }
                else if (cut == 1)
                {
                    Assert.Equal("idle", sim.Figures.States[prisoner].ClipName);
                }

                Run(sim, film.CutSeconds - 0.4f);
                Assert.Equal(cut, sim.FilmCut);
                if (cut == 0)
                {
                    Assert.InRange(sim.State.PropShift[glass].X, 5f, 5.6f);
                    Assert.Equal(sim.State.PropShift[glass].X, sim.Figures.States[porter].Position.X - level.Figures[porter].Def.Position.X, 3);
                }
                else if (cut == 1)
                {
                    Assert.True(sim.Figures.States[prisoner].ClipFinished, "still on their feet");
                    Assert.Equal(film.Cuts[1].Gas, sim.State.Gas[ward], 3);
                }

                Run(sim, 0.2f);
            }
        }

        static void Run(GameSim sim, float seconds)
        {
            for (int i = 0; i < (int)MathF.Round(seconds * 60f); i++)
            {
                sim.Step(PlayerCommand.Idle, 1f / 60f);
                sim.Events.Clear();
            }
        }
    }

    /// <summary>
    /// Everything there is to hear is heard while the door is shut, each line over before the next: "there is a lot of talking in the labs once
    /// you install quillworm, you barely get to the lift and theyre still talking" (Gavin, 30 Dec 2026).
    /// </summary>
    [Fact]
    public void OnceTheWormIsIn_TheTalkingIsOver_BeforeTheDoorOpens()
    {
        RadioCueDef[] said = [.. Def.Cues.Where(cue => cue.WhenDone == "hack").OrderBy(cue => cue.AfterSeconds)];
        Assert.Equal([Cue("Blast shields"), Cue("Haven, in the Arctic"), Cue("Clever little bird"), Cue("Get out of there"), Cue("I have the door now")], said);
        for (int i = 0; i + 1 < said.Length; i++)
        {
            float over = said[i].AfterSeconds + GameSim.AirSeconds(said[i].Line.Length);
            Assert.True(over <= said[i + 1].AfterSeconds, $"\"{said[i].Line}\" is still being said at {over:0.0} s");
        }

        DoorHoldDef door = Assert.Single(Def.DoorHolds);
        Assert.Equal(said[^1].AfterSeconds, door.Seconds);
        Assert.All(Def.DroneGuns, gun => Assert.True(gun.JoinsAfter is null || gun.JoinsAfterSeconds >= door.Seconds));

        // And a line said to somebody on the way out is said in the car, not in the rooms they are fighting through.
        Assert.DoesNotContain(Def.Cues, cue => cue.OnlyAfter == "hack" && cue.Rooms.Any(room => Fortress.LabRooms.Contains(room)));
    }

    /// <summary>"stroud/strauss is named on radio, shouldnt be, ujust 'voice'" (Gavin, 30 Dec 2026).</summary>
    [Fact]
    public void WhoeverWasListening_IsNotNamed()
    {
        Assert.Equal("VOICE", Cue("Clever little bird").Caption);
        Assert.All(Def.Cues, cue => Assert.DoesNotContain("STROUD", cue.Caption + cue.Line, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The shields and the red lamps come up at once and the door shuts; it opens by itself; nobody has been told anything in the laboratory
    /// after that; and it ends standing on the gangplank.
    /// </summary>
    [Fact]
    public void TheWorm_ShutsThePlayerIn_AndLetsThemOut()
    {
        FortressWholeRun run = new("agent", "near-perfect", 1u, frozen: true);
        double hacked = 0.0, shielded = 0.0, red = 0.0, shut = 0.0, opened = 0.0, lift = 0.0;
        bool wasLit = false;
        run.Watch = () =>
        {
            GameSim sim = run.Sim;
            int lab = sim.Level.RoomIndex(Fortress.MainLab);
            bool lit = sim.State.AmbientShare[lab] == 1f;
            if (sim.Mission.StateOf("hack") != ObjectiveState.Done)
            {
                Assert.False(sim.ShutIn || sim.TanksShielded || !lit, "before the worm is in");
                return;
            }

            hacked = hacked == 0.0 ? sim.Seconds : hacked;
            shielded = shielded == 0.0 && sim.TanksShielded ? sim.Seconds : shielded;
            red = red == 0.0 && wasLit && sim.State.AmbientShare[lab] is > 0.2f and < 1f ? sim.Seconds : red;
            wasLit = true;
            shut = shut == 0.0 && sim.ShutIn ? sim.Seconds : shut;
            opened = opened == 0.0 && shut > 0.0 && !sim.ShutIn ? sim.Seconds : opened;
            lift = lift == 0.0 && sim.LiftReturning ? sim.Seconds : lift;
        };

        Assert.StartsWith("won", run.Play(), StringComparison.Ordinal);
        Assert.InRange(shielded - hacked, 0.0, 0.1);
        Assert.InRange(shut - hacked, 0.0, 0.1);
        Assert.InRange(red - hacked, 0.5, 1.2);
        Assert.InRange(opened - shut, Fortress.DoorSeconds - 0.1, Fortress.DoorSeconds + 0.1);
        string[] late = [.. run.Shown.Zip(run.ShownAt).Where(one => one.First.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) && one.Second > opened + 1.0 && one.Second < lift - 5.0).Select(one => one.First)];
        Assert.Empty(late);
        Assert.True(run.Sim.Player.Position.Z > 122f, $"it ended at {run.Sim.Player.Position}");
    }

    /// <summary>Written out and read back it is the same level, with everything R55 added to what a level can say.</summary>
    [Fact]
    public void WrittenAndReadBack_ItIsTheSame()
    {
        string written = LevelJson.Write(FortressWholeRun.Built.Def);
        List<string> problems = [];
        LevelDef? read = LevelJson.Read(written, problems);
        Assert.Empty(problems);
        Assert.Equal(written, LevelJson.Write(read!));
        Assert.Contains("DoorHolds", written, StringComparison.Ordinal);
    }

    /// <summary>A name spelled wrong in what R55 added would do nothing, and say nothing about it.</summary>
    [Fact]
    public void EverythingItsRecordsName_IsThere()
    {
        LevelDef level = FortressWholeRun.Built.Def;
        HashSet<string> rooms = [.. level.Rooms.Select(room => room.Id)], props = [.. level.Props.Select(prop => prop.Id)], lamps = [.. level.Lamps.Select(lamp => lamp.Id)],
            people = [.. level.Figures.Select(figure => figure.Id)], pads = [.. level.Pads.Select(pad => pad.Id)], jobs = [.. Def.Objectives.Select(objective => objective.Id)];
        HashSet<int> waves = [.. level.Figures.Where(figure => figure.Guard is not null).Select(figure => figure.Guard!.Wave)];
        void All(string what, IEnumerable<string> named, HashSet<string> there) => Assert.Empty(named.Where(name => !there.Contains(name)).Select(name => $"{what}: no {name}"));

        All("rooms", [.. Def.PowerCuts.SelectMany(cut => cut.Rooms), .. Def.PowerCuts.SelectMany(cut => cut.Emergency?.Rooms ?? []), .. Def.Goggles!.TooBrightIn, .. Def.DroneGuns.Select(gun => gun.Room),
            .. Def.Reinforcements.SelectMany(more => more.WhileIn.Concat(more.UntilRooms)), .. Def.Cues.SelectMany(cue => cue.Rooms)], rooms);
        All("props", [.. Def.DroneGuns.Select(gun => gun.Panel).OfType<string>(), .. Def.Tanks!.Props, .. Def.Changes.SelectMany(change => change.Moves.Concat(change.Hides)), .. level.Speedboats.Select(boat => boat.Hull)], props);
        All("lamps", Def.PowerCuts.SelectMany(cut => cut.Emergency?.Lamps ?? []), lamps);
        All("people", Def.Allies!.Who, people);
        All("pads", Def.Allies.Lines.SelectMany(line => line), pads);
        All("objectives", [.. Def.DoorHolds.Select(hold => hold.After), .. Def.Reinforcements.Select(more => more.After), .. Def.Bells.Select(bell => bell.After), .. Def.DroneGuns.Select(gun => gun.JoinsAfter).OfType<string>(), Def.Tanks.ShieldedAfter!], jobs);
        Assert.All(Def.Reinforcements.SelectMany(more => more.Waves).Append(Def.StormDoors!.Wave).Concat(Def.Parties.Select(party => party.Wave)), wave => Assert.Contains(wave, waves));
        Assert.All(Def.DoorHolds, hold => Assert.Contains(level.Portals, portal => portal.Door is not null && Vector2.Distance((portal.A + portal.B) / 2f, hold.Door) < 0.4f));

        // The thicknesses of wall between dark rooms are dark with them.
        PowerCutDef house = Def.PowerCuts.Single(cut => cut.Id == Fortress.CutHouse), lab = Def.PowerCuts.Single(cut => cut.Id == Fortress.CutLab);
        Assert.True(house.Rooms.Count(room => room.StartsWith("door.", StringComparison.Ordinal)) >= 8 && lab.Rooms.Count(room => room.StartsWith("door.", StringComparison.Ordinal)) >= 12, "doorways left lit");
    }

    /// <summary>A rail with a way cut in it is drawn and walked into as a wall for all the rest of its length: two metres of stone between the jetty and the boat.</summary>
    [Fact]
    public void EveryRail_IsStillARail() =>
        Assert.All(FortressWholeRun.Built.Rooms, room => Assert.DoesNotContain(room.Edges, edge => edge.Kind == EdgeKind.Rail && edge.Openings.Count > 0));

    /// <summary>It is how they leave: nothing thrown at it on the way in may take it away.</summary>
    [Fact]
    public void NothingBlowsTheBoatAway()
    {
        Level level = FortressWholeRun.Built;
        GameSim sim = Bays.NewSim(level, Fortress.Bay, Difficulty.Find("agent"), seed: 3u);
        int boat = Enumerable.Range(0, level.Props.Count).Single(i => level.Props[i].Def.Id == Fortress.Boat);
        PropDef hull = level.Props[boat].Def;
        sim.Explode(new Vector3((hull.Min.X + hull.Max.X) / 2f, Fortress.JettyY + 0.3f, hull.Min.Z - 0.6f), 6f, 500f);
        sim.Step(PlayerCommand.Idle, 1f / 60f);
        Assert.Equal(1, sim.Explosions);
        Assert.False(sim.State.PropGone[boat]);
    }

    /// <summary>One with his hands up is not down, and could stop the way ever being clear: so none of the five gives himself up.</summary>
    [Fact]
    public void TheMenOnTheSteps_NeverYield() =>
        Assert.All(Fortress.FrontGuards, id => Assert.True(FortressWholeRun.Built.Def.Figures.Single(figure => figure.Id == id).Guard!.NeverYields));
}
