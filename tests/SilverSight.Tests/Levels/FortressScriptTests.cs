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

    /// <summary>Quill says the shields are going up before they do, Stroud waits for them, and the bells, the men and the guns each follow the line about them.</summary>
    [Fact]
    public void OnceTheWormIsIn_ThingsHappenInTheOrderTheyAreSaid()
    {
        float shields = Cue("Blast shields").AfterSeconds, stroud = Cue("Clever little bird").AfterSeconds, leave = Cue("Get out of there").AfterSeconds, guns = Cue("I have their guns").AfterSeconds;
        float[] order = [shields, Fortress.ShieldSeconds, stroud, leave, Fortress.BellSeconds, Fortress.MenSeconds];
        Assert.Equal(order.Order(), order);
        Assert.True(guns < Fortress.GunsJoinSeconds, "the guns turn round before Quill has said so");
        Assert.Equal(Fortress.ShieldSeconds, Def.Changes.Single(change => change.Moves.Length > 0).AfterSeconds);
    }

    /// <summary>One with his hands up is not down, and could stop the way ever being clear: so none of the five gives himself up.</summary>
    [Fact]
    public void TheMenOnTheSteps_NeverYield() =>
        Assert.All(Fortress.FrontGuards, id => Assert.True(FortressWholeRun.Built.Def.Figures.Single(figure => figure.Id == id).Guard!.NeverYields));
}
