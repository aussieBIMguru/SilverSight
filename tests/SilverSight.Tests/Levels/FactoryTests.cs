using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>FACTORY (R67): that the works is whole, that there are two ways through each part of it, and that nobody and nothing is where it can't be.</summary>
public sealed class FactoryTests
{
    internal static readonly LevelDef Def = Factory.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, Vector3 to, params string[] without)
    {
        Level world = without.Length == 0 ? World : Level.Build(Def with { Portals = [.. Def.Portals.Where(portal => !without.Contains(portal.RoomA) && !without.Contains(portal.RoomB))] });
        RoutePlanner planner = new(world, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, world.FindRoom(from + Vector3.UnitY * 0.3f), to, world.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    private static Vector3 Pad(string id) => Def.Pads.Single(pad => pad.Id == id).Position;

    private static Vector3 At(float x, float z) => new(x, 0f, z);

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Factory.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));
        string[] found = [.. LevelCheck.Problems(Def).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text).Where(text => !text.Contains("'start'", StringComparison.Ordinal) && !text.Contains("'jet'", StringComparison.Ordinal))];
        Assert.True(found.Length == 0, string.Join("\n", found));
    }

    [Fact]
    public void EverythingIndoorsCanBeWalkedTo()
    {
        Vector3 start = Pad("crate.out");
        (string Name, Vector3 At)[] places =
        [
            ("dispatch", At(6f, -2f)), ("the machining hall", At(-3f, -45f)), ("the lockers", At(-28f, -25f)), ("the canteen", At(-29f, -36f)), ("the tools", At(-29f, -52f)), ("inspection", At(30.7f, -37f)), ("the plant", At(29.5f, -52f)),
            ("the passage", At(-3f, -68f)), ("the stores", At(-30f, -74f + 2f)), ("the assembly hall", At(0f, -108f)), ("the drawings", At(-27f, -97f)), ("the laboratory", At(27f, -104f)),
        ];
        string[] wrong = [.. places.Where(place => !CanWalk(start, place.At) || !CanWalk(place.At, start)).Select(place => place.Name)];
        Assert.True(wrong.Length == 0, "no way to or from " + string.Join(", ", wrong));
    }

    [Fact]
    public void ThereAreTwoWaysThroughEachPart()
    {
        Vector3 goods = Pad("crate.out"), hall = At(-10.4f, -25f), far = At(-3f, -58f), assembly = At(-3f, -79f);
        Assert.True(CanWalk(goods, hall, Factory.Lockers), "by the hall's own door");
        Assert.True(CanWalk(goods, At(-22f, -30f), Factory.Machining), "through the lockers");
        Assert.True(CanWalk(At(-22f, -30f), At(-22f, -51f), Factory.Machining), "by the canteen and the tools");
        Assert.True(CanWalk(far, assembly, Factory.Tunnel, Factory.Stores, Factory.Clean), "along the passage");
        Assert.True(CanWalk(far, assembly, Factory.Spine, Factory.Tunnel), "through the stores");

        // The line is the third, and runs the whole way without a gap in it.
        PropDef[] line = [.. ((string[])[Factory.LineIn, Factory.LineThrough, Factory.LineOut]).Select(id => Def.Props.Single(prop => prop.Id == id))];
        Assert.Equal(line[0].Min.Z, line[1].Max.Z, 3);
        Assert.Equal(line[1].Min.Z, line[2].Max.Z, 3);
    }

    /// <summary>Each talk can be heard from behind something, and the glass office from the floor: nobody has to stand in the open for it.</summary>
    [Fact]
    public void BothTalksCanBeHeard_FromBehindCover()
    {
        LevelState state = new(World);
        foreach ((string who, Vector3 from) in ((string, Vector3)[])[(Factory.ManagerOnTheFloor, At(8.2f, -56.9f)), (Factory.ManagerOnTheFloor, At(-4.2f, -50f)), (Factory.ManagerAtTheWindow, At(0f, -88.2f)), (Factory.ManagerAtTheWindow, At(11.9f, -83.3f))])
        {
            FigureDef one = Def.Figures.Single(figure => figure.Id == who);
            ListenDef talk = Def.Mission!.Listening.Single(listen => listen.Who == who);
            Vector3 eye = from + Vector3.UnitY * 1.6f, mouth = one.Position + Vector3.UnitY * 1.6f;
            Assert.InRange(Vector3.Distance(eye, mouth), 0f, talk.Metres);
            Assert.True(World.HasClearSight(state, eye, mouth, World.FindRoom(eye)) || World.HasLineOfSight(state, eye, mouth, World.FindRoom(eye)), $"{who} from {from}");
        }
    }

    [Fact]
    public void WhoeverComesByRope_LandsWhereTheyCanWalkFrom()
    {
        foreach (DropDef drop in Def.Mission!.Drops)
        {
            bool outside = drop.Helicopter is not null;
            Assert.All(drop.Lines, line => Assert.True(CanWalk(Pad(line.Landing), outside ? At(4f, 2f) : Pad("crate.out")), line.Landing));
        }
    }

    [Fact]
    public void EveryoneGetsOutByARoomToTheSide_ThatCanBeWalkedTo()
    {
        Assert.All(Def.Mission!.FleeTo, pad => Assert.True(CanWalk(Pad("crate.out"), Pad(pad)), pad));
    }

    /// <summary>Somebody at work two steps from a button could be stopped by nothing.</summary>
    [Fact]
    public void NobodyAtWorkStandsBesideAnAlarm()
    {
        foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Unarmed: true }))
        {
            Assert.All(Def.Buttons.Where(button => button.Action == ButtonAction.Alarm && button.Room == one.Room), button =>
                Assert.True(Vector3.Distance(button.Position, one.Position) >= 8f, $"{one.Id} is {Vector3.Distance(button.Position, one.Position):0.0} m from {button.Id}"));
        }
    }

    /// <summary>There is always a way by on the strip, whichever lorry is next, and time to take it.</summary>
    [Fact]
    public void TheStripCanBeSteered()
    {
        JetDef jet = Def.Mission!.Jet!;
        PropDef[] way = [.. Def.Props.Where(prop => prop.Id.StartsWith(Factory.OnTheStrip, StringComparison.Ordinal) && !prop.Scenery).OrderBy(prop => prop.Min.Z)];
        Assert.NotEmpty(way);
        foreach (PropDef lorry in way)
        {
            Assert.True(lorry.Min.X - jet.HalfWide > -jet.SteersMetres || lorry.Max.X + jet.HalfWide < jet.SteersMetres, lorry.Id);
            Assert.InRange(lorry.Min.Z, Factory.JetZ + 60f, Factory.JetZ + Factory.RunMetres);
        }
    }

    /// <summary>What stands for the works being in the Meridian's pay is on no sign, and no line of the quiet half says it aloud but Eagle's briefing.</summary>
    [Fact]
    public void QuillNeverSaysWhatHeThinksItIs()
    {
        string all = string.Join(" ", Def.Mission!.Cues.Select(cue => cue.Line).Concat(Def.Mission.Listening.SelectMany(talk => talk.Said).Select(line => line.Text))).ToLowerInvariant();
        foreach (string word in (string[])["space", "satellite", "orbit", "rocket", "sunlight", "undersea"])
        {
            Assert.DoesNotContain(word, all, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void MoreOfThemComeAtEachClearance_AndAHelmetIsMetOnEveryOne()
    {
        FigureDef[] meridian = [.. Def.Figures.Where(figure => Factory.Meridian.Contains(figure.Id))];
        int On(params string[] from) => meridian.Count(one => from.Contains(one.Guard!.From));
        int agent = On("agent"), secret = On("agent", "secret"), covert = On("agent", "secret", "covert");
        Assert.True(agent < secret && secret < covert, $"{agent}, {secret}, {covert}");
        Assert.Contains(meridian, one => one.Outfit == "helmet_guard" && one.Guard!.From == "agent");
    }
}
