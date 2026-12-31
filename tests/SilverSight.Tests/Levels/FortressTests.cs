using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>FORTRESS (R55): that it is one place, and that you can get up through it, down under it and back.</summary>
public sealed class FortressTests
{
    private static readonly LevelDef Def = Fortress.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    /// <summary>As near the middle of a room as there is room to stand.</summary>
    private static Vector3 MiddleOf(string room)
    {
        Room place = World.Rooms[World.RoomIndex(room)];
        Vector3 middle = new(place.Centre.X, place.FloorAt(place.Centre), place.Centre.Y);
        for (int i = 0; i < 400; i++)
        {
            float turn = i * 0.7f, far = i * 0.02f;
            Vector3 at = middle + new Vector3(MathF.Cos(turn) * far, 0f, MathF.Sin(turn) * far);
            if (Def.Props.All(prop => prop.Scenery || at.Y + 1.7f < prop.Min.Y || at.Y + 0.3f > prop.Max.Y || at.X < prop.Min.X - 0.45f || at.X > prop.Max.X + 0.45f || at.Z < prop.Min.Z - 0.45f || at.Z > prop.Max.Z + 0.45f))
            {
                return at;
            }
        }

        return middle;
    }

    private static bool CanWalk(string from, string to)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(MiddleOf(from), World.RoomIndex(from), MiddleOf(to), World.RoomIndex(to), new RoutePath());
    }

    private static Portal DoorAt(Vector2 at)
    {
        Portal door = World.Portals.Where(portal => portal.Def.Door is not null).MinBy(portal => Vector2.Distance((portal.Def.A + portal.Def.B) / 2f, at))!;
        Assert.True(Vector2.Distance((door.Def.A + door.Def.B) / 2f, at) < 0.4f, $"no door at {at}");
        return door;
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Fortress.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Assert.Empty(World.Problems);
        Assert.NotNull(World.FindPad(Fortress.StartPad));
    }

    /// <summary>Nobody stands, waits or lands inside a thing.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        IEnumerable<(string Id, Vector3 At)> places = [.. Def.Figures.Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position))];
        foreach ((string id, Vector3 at) in places)
        {
            foreach (PropDef prop in Def.Props.Where(prop => !prop.Scenery && at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y))
            {
                bool inside = at.X > prop.Min.X - 0.2f && at.X < prop.Max.X + 0.2f && at.Z > prop.Min.Z - 0.2f && at.Z < prop.Max.Z + 0.2f;
                Assert.False(inside, $"{id} at {at} is in {prop.Id}, {prop.Min} to {prop.Max}");
            }
        }
    }

    /// <summary>The whole way, in the order it is played.</summary>
    [Theory]
    [InlineData(Fortress.Landing, Fortress.Garden)]
    [InlineData(Fortress.Garden, Fortress.GateCourt)]
    [InlineData(Fortress.GateCourt, Fortress.GunCourt)]
    [InlineData(Fortress.GunCourt, Fortress.Middle)]
    [InlineData(Fortress.Middle, Fortress.Generators)]
    [InlineData(Fortress.Middle, Fortress.Upper)]
    [InlineData(Fortress.Hall, Fortress.Gallery)]
    [InlineData(Fortress.Gallery, Fortress.Dining)]
    [InlineData(Fortress.Dining, Fortress.Pantry)]
    [InlineData(Fortress.Dining, Fortress.Music)]
    [InlineData(Fortress.Music, Fortress.Study)]
    [InlineData(Fortress.Music, Fortress.CarTop)]
    [InlineData(Fortress.CarLow, Fortress.GuardRoom)]
    [InlineData(Fortress.CarLow, Fortress.LabOne)]
    [InlineData(Fortress.LabOne, Fortress.ColdStore)]
    [InlineData(Fortress.LabOne, Fortress.LabStores)]
    [InlineData(Fortress.LabOne, Fortress.LabTwo)]
    [InlineData(Fortress.LabTwo, Fortress.CellBlock)]
    [InlineData(Fortress.LabTwo, Fortress.MainLab)]
    [InlineData(Fortress.MainLab, Fortress.CarLow)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    /// <summary>The house and the laboratory are joined only by the lift, so neither can be walked to from the other.</summary>
    [Fact]
    public void TheLiftIsTheOnlyWayDown() => Assert.False(CanWalk(Fortress.Music, Fortress.Reception));

    /// <summary>The gates want the power off, the panel wants the drawing, and the lift wants the panel. The cells are bolted on the outside, for anybody to open.</summary>
    [Fact]
    public void WhatIsShut_IsShut()
    {
        foreach (Vector2 at in (Vector2[])[Fortress.WestGate, Fortress.EastGate, Fortress.PanelDoor, Fortress.LiftDoor])
        {
            Assert.True(DoorAt(at).Def.Door!.Locked, $"the door at {at} is not locked");
        }

        Assert.All(Fortress.CellDoors, at => Assert.False(DoorAt(at).Def.Door!.Locked));
    }

    /// <summary>The player is moved from one car to the other with the doors shut, and must not be able to tell.</summary>
    [Fact]
    public void TheTwoCars_AreTheSame()
    {
        RoomDef top = World.Rooms[World.RoomIndex(Fortress.CarTop)].Def, low = World.Rooms[World.RoomIndex(Fortress.CarLow)].Def;
        Assert.Equal(top.Outline, low.Outline);
        Assert.Equal(top.CeilingY - top.FloorY, low.CeilingY - low.FloorY, 3);
        Assert.Equal((top.Look, top.Ambient), (low.Look, low.Ambient));
    }

    /// <summary>To lose for a tank, a shot must have been careless: from the door the player comes in by, nobody posted has one right behind him.</summary>
    [Theory]
    [InlineData(Fortress.LabOne, 28.85f, -6f)]
    [InlineData(Fortress.LabTwo, 9.85f, -2f)]
    [InlineData(Fortress.MainLab, -8.15f, -6f)]
    public void NobodyIsPostedInFrontOfATank(string room, float doorX, float doorZ)
    {
        Vector2 door = new(doorX, doorZ);
        foreach (FigureDef man in Def.Figures.Where(man => man.Room == room && man.Guard is { Hidden: false }))
        {
            Vector2 along = Vector2.Normalize(new Vector2(man.Position.X, man.Position.Z) - door);
            foreach ((string id, _, float x, float z) in Fortress.Tanks.Where(tank => tank.Room == room))
            {
                Vector2 to = new Vector2(x, z) - door;
                float far = Vector2.Dot(to, along);
                Assert.True(far < 0f || (to - along * far).Length() > 1f, $"{id} is behind {man.Id} from the door");
            }
        }
    }

    /// <summary>No tank stands where a shot through a doorway towards the player's way in would find it.</summary>
    [Fact]
    public void EveryTankIsInItsRoom_AndClearOfTheDoors()
    {
        foreach ((string id, string room, float x, float z) in Fortress.Tanks)
        {
            Assert.Equal(World.RoomIndex(room), World.Props[Def.Props.ToList().FindIndex(prop => prop.Id == id)].Room);
            foreach (Portal door in World.Portals.Where(portal => portal.Def.Door is not null && MathF.Abs(World.Rooms[World.RoomIndex(room)].Def.FloorY - Fortress.LabY) < 0.1f))
            {
                Vector2 middle = (door.Def.A + door.Def.B) / 2f;
                bool ofThisRoom = door.Def.RoomA == room || door.Def.RoomB == room;
                Assert.False(ofThisRoom && Vector2.Distance(middle, new Vector2(x, z)) < 2f, $"{id} is in the way of the door at {middle}");
            }
        }
    }
}
