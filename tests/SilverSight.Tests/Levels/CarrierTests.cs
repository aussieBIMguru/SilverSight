using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>CARRIER (R66): that the ship is whole, that there are two ways through each part of her, and that nobody and nothing is where it can't be.</summary>
public sealed class CarrierTests
{
    internal static readonly LevelDef Def = Carrier.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static bool CanWalk(Vector3 from, Vector3 to, params string[] without)
    {
        // A way that must do without some rooms is looked for in a ship where nothing opens into them.
        Level world = without.Length == 0 ? World : Level.Build(Def with { Portals = [.. Def.Portals.Where(portal => !without.Contains(portal.RoomA) && !without.Contains(portal.RoomB))] });
        RoutePlanner planner = new(world, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(from, world.FindRoom(from + Vector3.UnitY * 0.3f), to, world.FindRoom(to + Vector3.UnitY * 0.3f), new RoutePath());
    }

    private static Vector3 Pad(string id) => Def.Pads.Single(pad => pad.Id == id).Position;

    private static Vector3 Low(float x, float z) => new(x, Carrier.LowY, z);

    [Fact]
    public void NothingWentWrongLayingHerOut()
    {
        Carrier.Build(out IReadOnlyList<string> problems);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(World.Problems.Count == 0, string.Join("\n", World.Problems));


        // Where the bay begins is a pad of its own name, and a jet is its own target: the level editor knows neither.
        string[] found = [.. LevelCheck.Problems(Def).Where(problem => problem.Severity == CheckSeverity.Error).Select(problem => problem.Text).Where(text => !text.Contains("'start'", StringComparison.Ordinal) && !text.Contains("'jet'", StringComparison.Ordinal))];
        Assert.True(found.Length == 0, string.Join("\n", found));
    }

    [Fact]
    public void EverythingBelowCanBeWalkedTo_FromTheHawseToTheTrunk()
    {
        Vector3 start = Low(0f, -248.5f);
        (string Name, Vector3 At)[] places =
        [
            ("the chain room", Low(0f, -236f)), ("the catwalk", Low(-11f, -222f)), ("the engine room's floor", new(0f, Carrier.EngineY, -226f)), ("the list", new(18f, Carrier.EngineY, -224.6f)), ("the aft landing", Low(0f, -206f)),
            ("the mess", Low(5f, -190f)), ("the galley", Low(3.4f, -174f)), ("the contract", Low(7f, -164.2f)), ("the berths", Low(-13f, -193f)), ("the receipt", Low(-6.2f, -162f)), ("the cross passage", Low(0f, -158f)),
            ("operations", Low(4f, -146f)), ("the jet's papers", Low(6.6f, -132f)), ("the computers", Low(-16f, -142f)), ("the ready room", Low(-4f, -126f)), ("the trunk's door", Low(0f, -121f)),
        ];
        string[] wrong = [.. places.Where(place => !CanWalk(start, place.At) || !CanWalk(place.At, start)).Select(place => place.Name)];
        Assert.True(wrong.Length == 0, "no way to or from " + string.Join(", ", wrong));
    }

    [Fact]
    public void ThereAreTwoWaysThroughEachPart()
    {
        Vector3 fore = Pad("bay.carrier.engines"), aft = Low(0f, -206f), cross = Low(0f, -158f);
        Assert.True(CanWalk(fore, aft, Carrier.Catwalk), "across the engine room's floor");
        Assert.True(CanWalk(fore, aft, Carrier.Engines), "along the catwalk");
        Assert.True(CanWalk(aft, cross, Carrier.Berths), "down the alley");
        Assert.True(CanWalk(aft, cross, Carrier.Alley), "through the berths");
        Assert.True(CanWalk(cross, Low(-16f, -142f), Carrier.Duct), "down the passage");

        // The duct is for the player, on their knees: nobody can follow, and it is high enough to be crouched in.
        RoomDef duct = Def.Rooms.Single(room => room.Id == Carrier.Duct);
        Assert.InRange(duct.CeilingY - duct.FloorY, 1.1f, 1.5f);
        Assert.False(CanWalk(cross, Low(-16f, -142f), Carrier.Passage));
    }

    [Fact]
    public void TheDeckIsOneRun_FromTheTowerToTheHangar_WithCoverAllTheWay()
    {
        Vector3 tower = new(10f, 0f, -113f), doors = Pad("eagle.panel");
        Assert.True(CanWalk(tower, doors));
        Assert.True(CanWalk(doors, tower));
        foreach (DropDef drop in Def.Mission!.Drops)
        {
            Assert.All(drop.Lines, line => Assert.True(CanWalk(Pad(line.Landing), tower), line.Landing));
        }

        // Nothing stands where the jet goes, and there is always something to get behind within a short run.
        PropDef[] solid = [.. Def.Props.Where(prop => Carrier.Decks.Contains(prop.Room) && !prop.Scenery && prop.Id != Carrier.HangarBar && prop.Min.Y < 1f && prop.Max.Y > 1f)];
        for (float z = -108f; z < -4f; z += 2f)
        {
            // As far either way as it can be steered, and half the width of its body: it went through the pallets by the doors.
            Assert.DoesNotContain(solid, prop => prop.Min.Z < z && prop.Max.Z > z && prop.Max.X > -Swept && prop.Min.X < Swept);
            Assert.Contains(solid, prop => MathF.Abs((prop.Min.Z + prop.Max.Z) / 2f - z) < 9f && MathF.Abs((prop.Min.X + prop.Max.X) / 2f) < 12f);
        }
    }

    /// <summary>Half the width of what the jet may pass through on its run.</summary>
    private static float Swept => Def.Mission!.Jet!.SteersMetres + 1.5f;

    /// <summary>An unarmed sailor two steps from a button could be stopped by nothing: a dart takes a second and a half, and Quill's favour more than one.</summary>
    [Fact]
    public void NoSailorStandsBesideAnAlarm()
    {
        foreach (FigureDef one in Def.Figures.Where(figure => figure.Guard is { Unarmed: true, Asleep: false }))
        {
            ButtonDef[] near = [.. Def.Buttons.Where(button => button.Action == ButtonAction.Alarm && button.Room == one.Room)];
            float least = one.Room == Carrier.Lookout ? 0f : 8f;
            Assert.All(near, button => Assert.True(Vector3.Distance(button.Position, one.Position) >= least, $"{one.Id} is {Vector3.Distance(button.Position, one.Position):0.0} m from {button.Id}"));
        }

        // The lookout's gallery is too small for that, so he has longer to make up his mind.
        Assert.True(Def.Figures.Single(figure => figure.Id == "crew.lookout").Guard!.RunsForAlarmAfter >= 4f);
    }

    /// <summary>Men who come on foot come out from behind the deck houses, and are not there to be seen appearing by whoever is aft of them.</summary>
    [Fact]
    public void TheLaterLots_AppearWhereNobodyAtTheHangarCanSee()
    {
        FigureDef[] later = [.. Def.Figures.Where(figure => figure.Guard is { Wave: Carrier.ThirdLot or Carrier.FirstRush or Carrier.SecondRush })];
        Assert.NotEmpty(later);
        LevelState state = new(World);
        foreach (Vector3 eye in (Vector3[])[new(6.7f, 1.7f, -11.4f), new(-6.6f, 1.7f, -12f), new(0f, 1.7f, -18f), new(14f, 1.7f, -9f), new(-13f, 1.7f, -9f)])
        {
            int room = World.FindRoom(eye);
            Assert.All(later, one => Assert.False(World.HasLineOfSight(state, eye, one.Position + Vector3.UnitY * 1.2f, room), $"{one.Id} from {eye}"));
        }
    }

    /// <summary>What is found is spoken of on every clearance, since it lies there on every one, and what was walked past is told.</summary>
    [Fact]
    public void WhatThePapersSay_IsHeardWhetherOrNotTheyWereAskedFor()
    {
        RadioCueDef[] cues = Def.Mission!.Cues;
        foreach (string item in (string[])[Carrier.Contract, Carrier.ShippingList])
        {
            Assert.Contains(cues, cue => cue.WhenTaken == item);
            Assert.Contains(cues, cue => cue.UnlessTaken == item && cue.WhenDone == "hack");
        }
    }

    /// <summary>To have reached the hangar is to be near it: Eagle set to work with the player forty metres off.</summary>
    [Fact]
    public void TheLastStretchOfDeck_IsShort_AndAnAlarmBringsSomebodyOnEveryClearance()
    {
        RoomDef last = Def.Rooms.Single(room => room.Id == Carrier.Decks[^1]);
        Assert.InRange(last.Outline.Max(corner => corner.Y) - last.Outline.Min(corner => corner.Y), 10f, 20f);
        Assert.Equal(Carrier.Computers, Def.Mission!.Plug!.Room);
        Assert.True(Def.Mission.AlarmSeconds > 0f);
        Assert.True(Def.Figures.Count(figure => figure.Guard is { Wave: Carrier.TurnoutWave, From: "agent" }) >= 2);
    }

    /// <summary>An edge with a doorway in it is drawn as a wall as high as its room: on a deck 40 m high that was a blank slab in front of the tower, and another over the hangar.</summary>
    [Fact]
    public void NoDeckIsAWallHigherThanWhatStandsBehindIt()
    {
        RoomDef[] decks = [.. Carrier.Decks.Select(id => Def.Rooms.Single(room => room.Id == id))];
        float foot = Def.Rooms.Single(room => room.Id == Carrier.Island).CeilingY, roof = Def.Props.Single(prop => prop.Id == "hangar.roof").Max.Y;
        Assert.All(decks[2..5], deck => Assert.True(deck.CeilingY <= foot + 0.5f, $"{deck.Id} is {deck.CeilingY} m high"));
        Assert.All(decks, deck => Assert.True(deck.CeilingY <= roof, $"{deck.Id} is {deck.CeilingY} m high"));
    }

    /// <summary>Sitting is measured from the floor: those at dinner were put at the height of the bench as well, and hung in the air over it.</summary>
    [Fact]
    public void WhoeverIsSeated_StartsFromTheFloor()
    {
        FigureDef[] seated = [.. Def.Figures.Where(figure => figure.Guard is { Seated: true })];
        Assert.NotEmpty(seated);
        Assert.All(seated, one => Assert.Equal(Def.Rooms.Single(room => room.Id == one.Room).FloorY, one.Position.Y, 2));
    }

    [Fact]
    public void TheShipsCompany_IsArmedOrUnarmed_AndTheMeridianAreNeither()
    {
        FigureDef[] crew = [.. Def.Figures.Where(figure => figure.Id.StartsWith("crew.", StringComparison.Ordinal))], meridian = [.. Def.Figures.Where(figure => figure.Id.StartsWith("meridian.", StringComparison.Ordinal))];
        Assert.All(crew, one => Assert.True(one.Guard!.Unarmed || one.Guard.Gun is "wren9", one.Id));
        Assert.All(crew, one => Assert.NotNull(one.Guard!.RunsForAlarmAfter));
        Assert.Equal(Carrier.Meridian.Order(), meridian.Select(one => one.Id).Order());
        Assert.All(meridian, one => Assert.True(one.Guard is { Hidden: true, Wave: >= 3 }, one.Id));
        ObjectiveDef spare = Def.Mission!.Objectives.Single(objective => objective.Rule == AvoidRule.GuardDeaths);
        Assert.Equal(Carrier.Meridian, spare.Except);
        Assert.Equal(Carrier.Meridian, Def.Mission.Truce!.Enemies);

        // Harder is more of them, in every lot, and nobody has to get through the ship without a button being somewhere near.
        foreach (int wave in meridian.Select(one => one.Guard!.Wave).Distinct())
        {
            int At(string clearance) => meridian.Count(one => one.Guard!.Wave == wave && Mission.RankOf(one.Guard.From) <= Mission.RankOf(clearance));
            Assert.True(At("agent") < At("secret") && At("secret") < At("covert"), $"wave {wave}");
        }
    }
}
