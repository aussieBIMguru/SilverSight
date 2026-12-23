using System.Numerics;
using SilverSight.Sim.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>
/// The level designer's editing layer (R11 P1): what each click does, as one call. Rooms are the spaces and
/// walls are the gaps between them, so the joins are never drawn by hand; these tests hold that rule.
/// </summary>
public sealed class LevelEditTests
{
    private static readonly DoorDef Sliding = new(DoorKind.Slide, "door_metal");

    private static LevelDef Done(Edit edit)
    {
        Assert.True(edit.Ok, edit.Problem);
        return edit.Level;
    }

    private static Level Built(LevelDef def)
    {
        Level level = Level.Build(def);
        Assert.Empty(level.Problems);
        return level;
    }

    /// <summary>Two 4 × 4 m rooms, <c>a</c> at x 0..4 and <c>b</c> starting at <paramref name="bStartsAt"/>, both z 0..4.</summary>
    private static LevelDef TwoRooms(float bStartsAt = 4f, float bFloor = 0f, float bCeiling = 3f)
    {
        LevelDef level = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), new Vector2(0f, 0f), new Vector2(4f, 4f), id: "a"));
        return Done(LevelEdit.AddBox(level, new Vector2(bStartsAt, 0f), new Vector2(bStartsAt + 4f, 4f), bFloor, bCeiling, id: "b"));
    }

    [Fact]
    public void ARoom_IsAddedWithAName_AndBuildsCleanly()
    {
        Edit edit = LevelEdit.AddBox(LevelEdit.Empty("test"), new Vector2(4f, 3f), new Vector2(0f, 0f));

        Assert.True(edit.Ok);
        Assert.Equal("room.1", edit.First);
        RoomDef room = Assert.Single(edit.Level.Rooms);
        Assert.Equal(4, room.Outline.Length);
        Assert.Equal(3f, room.CeilingY);
        Assert.Empty(edit.Level.Portals);
        Built(edit.Level);

        // The next gets the next name; asking for a taken one is refused, and nothing changes.
        Assert.Equal("room.2", LevelEdit.AddBox(edit.Level, new Vector2(10f, 0f), new Vector2(12f, 2f)).First);
        Edit clash = LevelEdit.AddBox(edit.Level, new Vector2(10f, 0f), new Vector2(12f, 2f), id: "room.1");
        Assert.False(clash.Ok);
        Assert.Same(edit.Level, clash.Level);
    }

    [Theory]
    [InlineData(0f, 0f, "no area")]
    [InlineData(4f, 4f, "above the floor")]
    public void ARoomThatCantBeOne_IsRefused_AndSaysWhy(float width, float ceiling, string says)
    {
        LevelDef empty = LevelEdit.Empty("test");

        Edit edit = LevelEdit.AddBox(empty, Vector2.Zero, new Vector2(width, 4f), floorY: 4f, ceilingY: ceiling == 4f ? 4f : 7f);

        Assert.False(edit.Ok);
        Assert.Contains(says, edit.Problem, StringComparison.OrdinalIgnoreCase);
        Assert.Same(empty, edit.Level);
    }

    [Fact]
    public void RoomsThatTouch_AreJoined_AndRoomsWithAGapAreNot()
    {
        LevelDef touching = TwoRooms();
        PortalDef join = Assert.Single(touching.Portals);
        Assert.Equal((0f, 3f), (join.SillY, join.HeadY));
        Assert.Equal(4f, Vector2.Distance(join.A, join.B), 3);
        Assert.Null(join.Door);
        Assert.Single(Built(touching).Portals);

        // A wall's thickness apart, there is a wall.
        Assert.Empty(TwoRooms(bStartsAt: 4.3f).Portals);
    }

    [Fact]
    public void AJoin_RunsFromTheHigherFloorToTheLowerCeiling_AndRoomsOnDifferentStoreysDontJoin()
    {
        // A step up of 0.3 m into a lower-ceilinged room.
        PortalDef step = Assert.Single(TwoRooms(bFloor: 0.3f, bCeiling: 2.5f).Portals);
        Assert.Equal((0.3f, 2.5f), (step.SillY, step.HeadY));

        // The next storey up shares the wall in plan and nothing else.
        Assert.Empty(TwoRooms(bFloor: 3.2f, bCeiling: 6f).Portals);

        // One room directly above another, same outline: every edge coincides in plan, and still no join.
        LevelDef stacked = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f), 0f, 3f, id: "below"));
        stacked = Done(LevelEdit.AddBox(stacked, Vector2.Zero, new Vector2(4f, 4f), 3.3f, 6f, id: "above"));
        Assert.Empty(stacked.Portals);
        Built(stacked);
    }

    [Fact]
    public void AnOutlineThatBendsInwards_IsCutIntoConvexRooms_ThatJoinEachOther()
    {
        // An L: 6 × 6 with a 3 × 3 bite out of one corner.
        Vector2[] ell = [new(0f, 0f), new(6f, 0f), new(6f, 3f), new(3f, 3f), new(3f, 6f), new(0f, 6f)];

        Edit edit = LevelEdit.AddRoom(LevelEdit.Empty("test"), ell);

        Assert.True(edit.Ok, edit.Problem);
        Assert.Equal(2, edit.Made!.Count);
        Assert.All(edit.Level.Rooms, room => Assert.True(Polygons.IsConvex(room.Outline)));
        Assert.Equal(27f, edit.Level.Rooms.Sum(room => MathF.Abs(Polygons.SignedArea(room.Outline))), 3);
        Assert.Single(edit.Level.Portals);
        Built(edit.Level);
    }

    [Fact]
    public void ADoorway_IsASmallRoomAcrossTheWall_WithItsDoorInTheMiddle()
    {
        LevelDef walled = TwoRooms(bStartsAt: 4.3f);

        Edit edit = LevelEdit.AddDoorway(walled, "a", "b", new Vector2(4.15f, 2f), width: 1.2f, height: 2.1f, Sliding);

        Assert.True(edit.Ok, edit.Problem);
        Assert.Equal(["door.a.b.a", "door.a.b.b"], edit.Made);
        Assert.Equal(4, edit.Level.Rooms.Count);
        Assert.Equal(3, edit.Level.Portals.Count);
        PortalDef withDoor = Assert.Single(edit.Level.Portals, portal => portal.Door is not null);
        Assert.Equal(Sliding, withDoor.Door);
        Assert.Equal(4.15f, withDoor.A.X, 3);
        Assert.Equal(1.2f, Vector2.Distance(withDoor.A, withDoor.B), 3);
        Assert.Equal(2.1f, withDoor.HeadY, 3);
        Level level = Built(edit.Level);
        Assert.Single(level.Doors);

        // With no door it is one small room, open both ends.
        Edit open = LevelEdit.AddDoorway(walled, "a", "b", new Vector2(4.15f, 2f));
        Assert.Single(open.Made!);
        Assert.Equal(2, open.Level.Portals.Count);
        Assert.All(open.Level.Portals, portal => Assert.Null(portal.Door));

        // A window: the same, with its sill off the floor.
        Edit window = LevelEdit.AddDoorway(walled, "a", "b", new Vector2(4.15f, 2f), width: 1f, height: 1f, sill: 1f);
        Assert.All(window.Level.Portals, portal => Assert.Equal((1f, 2f), (portal.SillY, portal.HeadY)));
    }

    [Theory]
    [InlineData(4f, 2f)]
    [InlineData(8f, 2f)]
    [InlineData(4.3f, 3.8f)]
    public void ADoorway_NeedsTwoRoomsFacingAcrossAWall_WithRoomForIt(float bStartsAt, float atZ)
    {
        // Touching rooms have no wall to cut; rooms too far apart have too much; and a doorway can't hang off the end of one.
        LevelDef level = TwoRooms(bStartsAt);

        Edit edit = LevelEdit.AddDoorway(level, "a", "b", new Vector2(4.15f, atZ), 1.2f, 2.1f, Sliding);

        Assert.False(edit.Ok);
        Assert.Same(level, edit.Level);
    }

    [Fact]
    public void MovingASharedCorner_MovesItForBothRooms_SoTheyStayJoined()
    {
        LevelDef level = TwoRooms();
        int corner = Array.FindIndex(level.Rooms[0].Outline, point => point == new Vector2(4f, 4f));

        Edit edit = LevelEdit.MoveCorner(level, "a", corner, new Vector2(4f, 5f));

        Assert.True(edit.Ok, edit.Problem);
        Assert.Contains(new Vector2(4f, 5f), edit.Level.Rooms[0].Outline);
        Assert.Contains(new Vector2(4f, 5f), edit.Level.Rooms[1].Outline);
        PortalDef join = Assert.Single(edit.Level.Portals);
        Assert.Equal(5f, Vector2.Distance(join.A, join.B), 3);
        Built(edit.Level);

        // Alone, only this room's corner goes, and the join is what is still shared.
        Edit alone = LevelEdit.MoveCorner(level, "a", corner, new Vector2(4f, 3f), together: false);
        Assert.DoesNotContain(new Vector2(4f, 3f), alone.Level.Rooms[1].Outline);
        Assert.Equal(3f, Vector2.Distance(alone.Level.Portals[0].A, alone.Level.Portals[0].B), 3);
    }

    [Fact]
    public void ACornerDraggedSoTheRoomBendsInwards_IsRefused()
    {
        LevelDef level = TwoRooms(bStartsAt: 10f);
        int corner = Array.FindIndex(level.Rooms[0].Outline, point => point == new Vector2(4f, 4f));

        Edit edit = LevelEdit.MoveCorner(level, "a", corner, new Vector2(1f, 1f));

        Assert.False(edit.Ok);
        Assert.Contains("bent inwards", edit.Problem, StringComparison.Ordinal);
        Assert.Same(level, edit.Level);
    }

    [Fact]
    public void MovingAWall_TakesItsDoorwayWithIt_AndTheDoorStaysInIt()
    {
        LevelDef level = Done(LevelEdit.AddDoorway(TwoRooms(bStartsAt: 4.3f), "a", "b", new Vector2(4.15f, 2f), 1.2f, 2.1f, Sliding));
        int eastWall = Array.FindIndex(new Room[] { }, _ => false);
        RoomDef a = level.Rooms[0];
        for (int i = 0; i < a.Outline.Length; i++)
        {
            if (a.Outline[i].X == 4f && a.Outline[(i + 1) % a.Outline.Length].X == 4f)
            {
                eastWall = i;
            }
        }

        // Room a's east wall comes in by half a metre: the wall between the rooms is now 0.8 m thick.
        Edit edit = LevelEdit.MoveWall(level, "a", eastWall, -0.5f);

        Assert.True(edit.Ok, edit.Problem);
        Assert.Equal(3.5f, edit.Level.Rooms[0].Outline.Max(point => point.X), 3);
        RoomDef nearHalf = edit.Level.Rooms.Single(room => room.Id == "door.a.b.a");
        Assert.Equal(3.5f, nearHalf.Outline.Min(point => point.X), 3);
        Assert.Equal(3, edit.Level.Portals.Count);
        Assert.Equal(Sliding, Assert.Single(edit.Level.Portals, portal => portal.Door is not null).Door);
        Built(edit.Level);
    }

    [Fact]
    public void MovingARoom_TakesEverythingInItAlong_AndRemakesItsJoins()
    {
        LevelDef level = TwoRooms();
        level = Done(LevelEdit.AddPad(level, new PadDef("start", string.Empty, new Vector3(1f, 0f, 1f), 0f)));
        level = Done(LevelEdit.AddProp(level, new PropDef("crate", string.Empty, new Vector3(2f, 0f, 2f), new Vector3(3f, 1f, 3f), "crate_wood")));
        Assert.Equal("a", level.Pads[0].Room);

        Edit edit = LevelEdit.MoveRoom(level, "a", new Vector3(-5f, 0.5f, 0f));

        Assert.True(edit.Ok);
        Assert.Equal(new Vector3(-4f, 0.5f, 1f), edit.Level.Pads[0].Position);
        Assert.Equal(new Vector3(-3f, 0.5f, 2f), edit.Level.Props[0].Min);
        Assert.Equal(0.5f, edit.Level.Rooms[0].FloorY);
        Assert.Empty(edit.Level.Portals);
        Built(edit.Level);
    }

    [Fact]
    public void DeletingARoom_TakesWhatIsInIt_AndItsNameOutOfPatrolsAndLinks()
    {
        LevelDef level = TwoRooms();
        level = Done(LevelEdit.AddPad(level, new PadDef("post.a", string.Empty, new Vector3(1f, 0f, 1f), 0f)));
        level = Done(LevelEdit.AddPad(level, new PadDef("post.b", string.Empty, new Vector3(6f, 0f, 1f), 0f)));
        level = Done(LevelEdit.AddGuard(level, new Vector3(6f, 0f, 2f), 90f, new GuardDef(Route: ["post.b", "post.a"]), "guard"));
        level = Done(LevelEdit.AddDevice(level, new DeviceDef { Id = "camera", Room = string.Empty, Position = new Vector3(2f, 2.5f, 0.1f), Kind = DeviceKind.Camera }));
        level = Done(LevelEdit.AddDevice(level, new DeviceDef { Id = "breaker", Room = string.Empty, Position = new Vector3(6f, 1.3f, 0.1f), Kind = DeviceKind.BreakerBox, Links = ["camera"] }));

        Edit edit = LevelEdit.DeleteRoom(level, "a");

        Assert.True(edit.Ok);
        Assert.Equal(["b"], edit.Level.Rooms.Select(room => room.Id));
        Assert.Equal(["post.b"], edit.Level.Pads.Select(pad => pad.Id));
        Assert.Equal(["post.b"], edit.Level.Figures[0].Guard!.Route!);
        Assert.Equal(["breaker"], edit.Level.Devices.Select(device => device.Id));
        Assert.Empty(edit.Level.Devices[0].Links);
        Assert.Empty(edit.Level.Portals);
        Built(edit.Level);
    }

    [Fact]
    public void Steps_AreARunOfThinRooms_EachJoinedToTheNext_AndToTheFloorsAtEachEnd()
    {
        // A lower room, six steps of 0.25 m going east from its wall, and an upper room at the top.
        LevelDef level = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), new Vector2(0f, 0f), new Vector2(4f, 2f), 0f, 5f, id: "lower"));
        level = Done(LevelEdit.AddBox(level, new Vector2(5.8f, 0f), new Vector2(9f, 2f), 1.5f, 5f, id: "upper"));

        // Travelling east from the corner at (4, 0); the flight's width is to its right, which is south.
        Edit edit = LevelEdit.AddSteps(level, new Vector2(4f, 0f), Vector2.UnitX, width: 2f, count: 6, tread: 0.3f, baseY: 0f, rise: 0.25f, ceilingY: 5f, id: "steps");

        Assert.True(edit.Ok, edit.Problem);
        Assert.Equal(6, edit.Made!.Count);
        Assert.Equal(1.5f, edit.Level.Rooms.Single(room => room.Id == "steps.6").FloorY, 3);

        // lower|1, five between steps, 6|upper.
        Assert.Equal(7, edit.Level.Portals.Count);
        Built(edit.Level);
    }

    [Fact]
    public void AThing_BelongsToTheRoomItIsPutIn_AndToTheRoomItIsMovedTo()
    {
        LevelDef level = TwoRooms();
        Edit added = LevelEdit.AddLamp(level, new LampDef(string.Empty, string.Empty, new Vector3(2f, 2.8f, 2f), Vector3.One, 6f));
        Assert.Equal("lamp.1", added.First);
        Assert.Equal("a", added.Level.Lamps[0].Room);

        Edit moved = LevelEdit.Move(added.Level, new ThingRef(ThingKind.Lamp, "lamp.1"), new Vector3(4f, 0f, 0f));
        Assert.Equal("b", moved.Level.Lamps[0].Room);
        Assert.Equal(new Vector3(6f, 2.8f, 2f), moved.Level.Lamps[0].Position);
        Assert.Equal("b", LevelEdit.RoomOf(moved.Level, new ThingRef(ThingKind.Lamp, "lamp.1")));

        // Put down where there is no room, it is refused; a name already taken is refused.
        Assert.False(LevelEdit.AddLamp(level, new LampDef(string.Empty, string.Empty, new Vector3(50f, 2f, 50f), Vector3.One, 6f)).Ok);
        Assert.False(LevelEdit.AddLamp(added.Level, new LampDef("lamp.1", string.Empty, new Vector3(1f, 2f, 1f), Vector3.One, 6f)).Ok);
    }

    [Fact]
    public void WhereStoreysOverlap_AThingStandsOnTheFloorNearestUnderIt()
    {
        LevelDef level = Done(LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f), 0f, 3f, id: "below"));
        level = Done(LevelEdit.AddBox(level, Vector2.Zero, new Vector2(4f, 4f), 3.3f, 6f, id: "above"));

        Assert.Equal("below", LevelEdit.RoomAt(level, new Vector3(2f, 1f, 2f)));
        Assert.Equal("above", LevelEdit.RoomAt(level, new Vector3(2f, 3.4f, 2f)));
        Assert.Null(LevelEdit.RoomAt(level, new Vector3(2f, 3.15f, 2f)));
        Assert.Null(LevelEdit.RoomAt(level, new Vector3(9f, 1f, 2f)));
    }

    [Fact]
    public void DeletingAPad_TakesItOutOfEveryPatrol_AndRenamingARoom_RenamesEveryMentionOfIt()
    {
        LevelDef level = TwoRooms();
        level = Done(LevelEdit.AddPad(level, new PadDef("one", string.Empty, new Vector3(1f, 0f, 1f), 0f)));
        level = Done(LevelEdit.AddPad(level, new PadDef("two", string.Empty, new Vector3(3f, 0f, 1f), 0f)));
        level = Done(LevelEdit.AddGuard(level, new Vector3(2f, 0f, 2f), 0f, id: "guard"));
        level = Done(LevelEdit.SetPatrol(level, "guard", ["one", "two"]));
        Assert.False(LevelEdit.SetPatrol(level, "guard", ["one", "nowhere"]).Ok);

        LevelDef without = Done(LevelEdit.Delete(level, new ThingRef(ThingKind.Pad, "one")));
        Assert.Equal(["two"], without.Figures[0].Guard!.Route!);

        LevelDef renamed = Done(LevelEdit.RenameRoom(level, "a", "hall"));
        Assert.Equal("hall", renamed.Rooms[0].Id);
        Assert.All(renamed.Pads, pad => Assert.Equal("hall", pad.Room));
        Assert.Equal("hall", renamed.Figures[0].Room);
        Assert.Contains(renamed.Portals, portal => portal.RoomA == "hall" || portal.RoomB == "hall");
        Built(renamed);
        Assert.False(LevelEdit.RenameRoom(level, "a", "b").Ok);
    }

    [Fact]
    public void ADevice_IsLinkedAndUnlinkedByName()
    {
        LevelDef level = TwoRooms();
        level = Done(LevelEdit.AddDevice(level, new DeviceDef { Id = "camera", Room = string.Empty, Position = new Vector3(2f, 2.5f, 0.1f), Kind = DeviceKind.Camera }));
        level = Done(LevelEdit.AddDevice(level, new DeviceDef { Id = "breaker", Room = string.Empty, Position = new Vector3(6f, 1.3f, 0.1f), Kind = DeviceKind.BreakerBox }));

        LevelDef linked = Done(LevelEdit.ToggleLink(level, "breaker", "camera"));
        Assert.Equal(["camera"], linked.Devices.Single(device => device.Id == "breaker").Links);
        Assert.Empty(Done(LevelEdit.ToggleLink(linked, "breaker", "camera")).Devices.Single(device => device.Id == "breaker").Links);
        Assert.False(LevelEdit.ToggleLink(level, "breaker", "nothing").Ok);
    }

    [Fact]
    public void ADoor_IsPutInAPortal_Changed_AndTakenOut_AndSurvivesItsRoomsBeingMoved()
    {
        LevelDef level = TwoRooms();
        string portal = level.Portals[0].Id;

        LevelDef withDoor = Done(LevelEdit.SetDoor(level, portal, Sliding with { Locked = true }));
        Assert.True(withDoor.Portals[0].Door!.Locked);

        // Both rooms grow south by a metre: the join is remade, longer, with its door still in it.
        int corner = Array.FindIndex(withDoor.Rooms[0].Outline, point => point == new Vector2(4f, 4f));
        LevelDef stretched = Done(LevelEdit.MoveCorner(withDoor, "a", corner, new Vector2(4f, 5f)));
        Assert.True(Assert.Single(stretched.Portals).Door!.Locked);
        Assert.Equal(portal, stretched.Portals[0].Id);

        Assert.Null(Done(LevelEdit.SetDoor(withDoor, portal, null)).Portals[0].Door);
        Assert.False(LevelEdit.SetDoor(level, "no.such", Sliding).Ok);
    }

    [Fact]
    public void RemakingTheJoinsOfTheRig_GivesExactlyThePortalsItsBuilderMadeByHand()
    {
        // The rule the designer works by (rooms that touch are joined) against a level built without it:
        // 100 rooms and every doorway, stair, ramp and ledge on the rig. If the rule were wrong anywhere,
        // this is where it would show.
        LevelDef rig = HalcyonRig.Build(out _, RigGuards.All);

        LevelDef remade = LevelEdit.Relink(rig);

        static string Key(PortalDef portal)
        {
            string[] pair = [portal.RoomA, portal.RoomB];
            Array.Sort(pair, StringComparer.Ordinal);
            Vector2 low = portal.A.X < portal.B.X || (portal.A.X == portal.B.X && portal.A.Y <= portal.B.Y) ? portal.A : portal.B;
            Vector2 high = low == portal.A ? portal.B : portal.A;
            return $"{pair[0]}|{pair[1]} ({low.X:0.00},{low.Y:0.00})-({high.X:0.00},{high.Y:0.00}) {portal.SillY:0.00}..{portal.HeadY:0.00} {portal.Door}";
        }

        string[] byHand = [.. rig.Portals.Select(Key).Order(StringComparer.Ordinal)];
        string[] byRule = [.. remade.Portals.Select(Key).Order(StringComparer.Ordinal)];
        Assert.Equal(byHand, byRule);
        Built(remade);
    }
}
