using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>AIRPORT's ground (R51): that it is one place, that there is a way through it, and that nobody stands in the furniture.</summary>
public sealed class AirportTests
{
    private static readonly LevelDef Def = Airport.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, string room, Vector3 to, string toRoom)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, World.RoomIndex(room), to, World.RoomIndex(toRoom), new RoutePath());
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Airport.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
        Assert.NotNull(World.FindPad(Airport.StartPad));
        GameSim sim = Bays.NewSim(World, Airport.Bay, Difficulty.Find("covert"));
        Assert.True(sim.Mission.Problems.Count == 0, string.Join("\n", sim.Mission.Problems));
        Assert.All(Airport.PublicRooms, room => Assert.True(World.RoomIndex(room) >= 0, room));
    }

    /// <summary>Nobody stands, waits or is sent inside a thing; those who sit are on their seats and are let off.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        List<string> stuck = [];
        IEnumerable<(string Id, Vector3 At)> places = [.. Def.Figures.Where(figure => figure.Clip != "sit").Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position))];
        foreach ((string id, Vector3 at) in places)
        {
            foreach (PropDef prop in Def.Props.Where(prop => !prop.Scenery && at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y))
            {
                if (at.X > prop.Min.X - 0.25f && at.X < prop.Max.X + 0.25f && at.Z > prop.Min.Z - 0.25f && at.Z < prop.Max.Z + 0.25f)
                {
                    stuck.Add($"{id} at {at} is in {prop.Id}, {prop.Min} to {prop.Max}");
                }
            }
        }

        Assert.True(stuck.Count == 0, string.Join("\n", stuck));
    }

    /// <summary>Everybody who has somewhere to be sent can get there: the officers to their courier, the couriers to the back room, and the runner from each place to the next.</summary>
    [Fact]
    public void EverybodyCanGetWhereTheyAreSent()
    {
        FigureDef Of(string id) => Def.Figures.Single(figure => figure.Id == id);
        List<string> cut = [];
        void Check(string what, Vector3 from, string room, Vector3 to, string toRoom)
        {
            if (!CanWalk(from, room, to, toRoom))
            {
                cut.Add(what);
            }
        }

        HuntDef hunt = Def.Mission!.Hunt!;
        foreach (WantedDef wanted in hunt.Wanted)
        {
            foreach (FigureDef who in wanted.Candidates.Select(Of))
            {
                foreach (string officer in wanted.Officers)
                {
                    Check($"{officer} to {who.Id}", Of(officer).Position, Of(officer).Room, who.Position, who.Room);
                }

                if (World.FindPad(wanted.LeaveBy) is PadDef away)
                {
                    Check($"{who.Id} away", who.Position, who.Room, away.Position, away.Room);
                }
            }
        }

        // And everybody upstairs has a way out to the road.
        PadDef road = World.FindPad("out.road")!;
        foreach (FigureDef one in Def.Figures.Where(figure => figure is { Role: FigureRole.Civilian, Steady: false } && figure.Position.Y > -1f))
        {
            Check($"{one.Id} to the road", one.Position, one.Room, road.Position, road.Room);
        }

        PadDef first = World.FindPad(hunt.Runner!.Stops[0].Pad)!;
        foreach (FigureDef runner in hunt.Wanted[^1].Candidates.Select(Of))
        {
            Check($"{runner.Id} to {first.Id}", runner.Position, runner.Room, first.Position, first.Room);
        }

        (Vector3 at, string room) = (first.Position, first.Room);
        foreach (RunnerStopDef stop in hunt.Runner!.Stops)
        {
            PadDef pad = World.FindPad(stop.Pad)!;
            Check($"the runner to {stop.Pad}", at, room, pad.Position, pad.Room);
            (at, room) = (pad.Position, pad.Room);
        }

        Assert.True(cut.Count == 0, "no way for: " + string.Join("; ", cut));
    }

    /// <summary>The way behind is the way it is meant to be: the passage is shut half way, and there is no other way down.</summary>
    [Fact]
    public void ThePassageIsShut_AndTheRoomsBesideItAreTheWay()
    {
        GameSim sim = new(World, new Vector3(100f, 0f, 48f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        WalkerBot bot = new(sim);
        Assert.False(bot.WalkTo(113f, 48f, seconds: 8f));
        Assert.Equal(Airport.BackWest, bot.Room);
        foreach ((float x, float z) in ((float, float)[])[(102f, 48.4f), (102f, 52f), (103f, 54.8f), (108f, 57f), (114f, 57f), (117.6f, 54f), (117.6f, 53f), (123f, 52.6f), (123f, 48f), (129f, 48f), (137f, 48f)])
        {
            Assert.True(bot.WalkTo(x, z), $"stuck in {bot.Room} at {sim.Player.Position} on the way to ({x}, {z})");
        }

        Assert.Equal(Airport.BagsWest, bot.Room);
    }
}
