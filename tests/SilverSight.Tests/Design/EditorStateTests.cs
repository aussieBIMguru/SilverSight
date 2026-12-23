using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Tests.Design;

/// <summary>
/// The designer driven by its pointer (R11 P3): every test here does only what a hand on a mouse could do in
/// the plan view, by the same calls the window makes. If these pass, the only thing left to go wrong in the
/// window is where it draws things.
/// </summary>
public sealed class EditorStateTests
{
    /// <summary>How near counts as on something: eight pixels at the plan's usual zoom.</summary>
    private const float Reach = 0.3f;

    private static EditorState NewEditor() => new(new LevelDocument(LevelEdit.Empty("test"), "test"));

    private static void Click(EditorState editor, float x, float z)
    {
        editor.PointerDown(new N.Vector2(x, z), Reach);
        editor.PointerUp(new N.Vector2(x, z), Reach);
    }

    private static void Drag(EditorState editor, float fromX, float fromZ, float toX, float toZ)
    {
        N.Vector2 from = new(fromX, fromZ), to = new(toX, toZ);
        editor.PointerDown(from, Reach);
        for (int step = 1; step <= 10; step++)
        {
            editor.PointerMove(N.Vector2.Lerp(from, to, step / 10f), Reach);
        }

        editor.PointerUp(to, Reach);
    }

    /// <summary>Two 4 × 4 m rooms a wall apart, drawn with the room tool, the second snapped off the first.</summary>
    private static EditorState TwoRoomsDrawn()
    {
        EditorState editor = NewEditor();
        editor.Use(EditorTool.Room);
        Drag(editor, 0.02f, -0.03f, 3.98f, 4.04f);

        // Started a little outside the first room's east wall: it lands exactly a wall's thickness off.
        Drag(editor, 4.33f, 0.04f, 8.28f, 4.02f);
        return editor;
    }

    [Fact]
    public void ARoomIsDraggedOut_AndTheNextOneSnapsAWallsThicknessFromIt()
    {
        EditorState editor = TwoRoomsDrawn();
        LevelDef level = editor.Document.Level;

        Assert.Equal(["room.1", "room.2"], level.Rooms.Select(room => room.Id));
        Assert.Equal((0f, 4f), (level.Rooms[0].Outline.Min(p => p.X), level.Rooms[0].Outline.Max(p => p.X)));
        Assert.Equal(4.3f, level.Rooms[1].Outline.Min(p => p.X), 3);
        Assert.Equal(8.3f, level.Rooms[1].Outline.Max(p => p.X), 3);
        Assert.Equal(0f, level.Rooms[1].Outline.Min(p => p.Y), 3);
        Assert.Empty(level.Portals);
        Assert.Equal(new ThingRef(ThingKind.Room, "room.2"), editor.Selected);
        Assert.Equal("Add room", editor.Document.UndoWhat);

        // A stray click with the room tool makes nothing, and says what to do.
        Click(editor, 20f, 20f);
        Assert.Equal(2, editor.Document.Level.Rooms.Count);
        Assert.Contains("opposite", editor.Document.LastMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void AThreeRoomLevelWithALockedDoorAndAGuard_IsBuiltByPointerAlone_AndIsSound()
    {
        EditorState editor = TwoRoomsDrawn();

        // A third room south of the first, touching it: they join without being asked.
        Drag(editor, 0f, 4f, 4f, 7f);
        Assert.Single(editor.Document.Level.Portals);

        // A locked door through the wall between the first two.
        editor.Use(EditorTool.Doorway);
        editor.NewDoor = new DoorDef(DoorKind.Slide, "door_metal", Locked: true);
        Click(editor, 4.15f, 2f);
        Assert.True(Assert.Single(editor.Document.Level.Portals, portal => portal.Door is not null).Door!.Locked);

        // Somewhere to start, a card, and a reader by the door, which finds the door for itself.
        editor.Use(EditorTool.Pad);
        Click(editor, 1f, 1f);
        Assert.Equal("start", editor.Document.Level.Pads[0].Id);
        editor.Use(EditorTool.Item);
        Click(editor, 2f, 6f);
        editor.Use(EditorTool.Device);
        Click(editor, 3.9f, 1f);
        DeviceDef reader = Assert.Single(editor.Document.Level.Devices);
        Assert.Equal(DeviceKind.CardReader, reader.Kind);
        Assert.Equal(CardLevel.Blue, reader.Card);
        Assert.Equal(4.15f, reader.Door!.Value.X, 2);
        Assert.Equal(1.3f, reader.Position.Y, 3);

        // A guard beyond the door, and two pads for him to walk between.
        editor.Use(EditorTool.Guard);
        Click(editor, 6f, 2f);
        editor.Use(EditorTool.Pad);
        Click(editor, 5f, 1f);
        Click(editor, 7.5f, 3.5f);
        editor.Use(EditorTool.Select);
        Click(editor, 6f, 2f);
        Assert.Equal(ThingKind.Figure, editor.Selected!.Value.Kind);
        editor.Use(EditorTool.Patrol);
        Click(editor, 5f, 1f);
        Click(editor, 7.5f, 3.5f);
        Assert.Equal(["pad.1", "pad.2"], editor.Document.Level.Figures[0].Guard!.Route!);

        // A lamp in each of the three rooms.
        editor.Use(EditorTool.Lamp);
        Click(editor, 2f, 2f);
        Click(editor, 6.3f, 2f);
        Click(editor, 2f, 5.5f);
        Assert.Equal(2.85f, editor.Document.Level.Lamps[0].Position.Y, 3);

        LevelDef level = editor.Document.Level;
        Assert.Empty(LevelCheck.Problems(level));
        Assert.Empty(Level.Build(level).Problems);
        Assert.Equal(5, level.Rooms.Count);
    }

    [Fact]
    public void ACornerIsDragged_AsOneStepOfHistory_AndEscapeMidDragPutsItBack()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Select);
        LevelDef before = editor.Document.Level;

        Drag(editor, 0.05f, 0.05f, -1.02f, -0.97f);

        Assert.Contains(new N.Vector2(-1f, -1f), editor.Document.Level.Rooms[0].Outline);
        Assert.Equal("Move corner", editor.Document.UndoWhat);
        Assert.Equal(0, editor.SelectedCorner >= 0 ? 0 : 1);
        editor.Undo();
        Assert.Same(before, editor.Document.Level);

        // Picked up, carried off, and let go of with Escape: nothing has changed and nothing is added to undo.
        editor.PointerDown(new N.Vector2(0.05f, 0.05f), Reach);
        editor.PointerMove(new N.Vector2(-2f, -2f), Reach);
        Assert.True(editor.Dragging);
        Assert.NotSame(before, editor.Document.Level);
        editor.Cancel();
        Assert.False(editor.Dragging);
        Assert.Same(before, editor.Document.Level);
        Assert.Equal("Add room", editor.Document.UndoWhat);
    }

    [Fact]
    public void ACornerDraggedSomewhereImpossible_StaysAtTheLastPlaceThatWasPossible()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Select);

        // The north-west corner dragged right across the room and out the far side.
        Drag(editor, 0.05f, 0.05f, 6f, 6f);

        RoomDef room = editor.Document.Level.Rooms[0];
        Assert.True(Polygons.IsConvex(room.Outline));
        Assert.True(MathF.Abs(Polygons.SignedArea(room.Outline)) > 1f);
        Assert.True(editor.Document.LastRefused || editor.Document.LastMessage == "Move corner");
    }

    [Fact]
    public void AWallIsDragged_SquareToItself_ByWholeGridSteps()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Select);

        // The first room's west wall, picked at its middle, pulled out to the west.
        Drag(editor, 0.02f, 2f, -0.74f, 2.6f);

        RoomDef room = editor.Document.Level.Rooms[0];
        Assert.Equal(-0.8f, room.Outline.Min(p => p.X), 3);
        Assert.Equal(4f, room.Outline.Max(p => p.X), 3);
        Assert.Equal((0f, 4f), (room.Outline.Min(p => p.Y), room.Outline.Max(p => p.Y)));
        Assert.Equal("Move wall", editor.Document.UndoWhat);
    }

    [Fact]
    public void ARoomIsDraggedByItsFloor_WithEverythingInIt_AndAThingIsDraggedFromRoomToRoom()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Guard);
        Click(editor, 2f, 2f);
        editor.Use(EditorTool.Select);
        Assert.Equal("room.1", editor.Document.Level.Figures[0].Room);

        // The guard, by himself, into the other room.
        Drag(editor, 2f, 2f, 6.04f, 1.96f);
        Assert.Equal("room.2", editor.Document.Level.Figures[0].Room);
        Assert.Equal(new N.Vector3(6f, 0f, 2f), editor.Document.Level.Figures[0].Position);
        Assert.Equal("Move figure", editor.Document.UndoWhat);

        // Then that room, by its floor: he goes with it.
        Drag(editor, 7f, 3f, 7f, 13f);
        Assert.Equal(10f, editor.Document.Level.Rooms[1].Outline.Min(p => p.Y), 3);
        Assert.Equal(new N.Vector3(6f, 0f, 12f), editor.Document.Level.Figures[0].Position);
        Assert.Equal("Move room", editor.Document.UndoWhat);

        // A click that doesn't move only picks.
        LevelDef still = editor.Document.Level;
        Click(editor, 1f, 1f);
        Assert.Same(still, editor.Document.Level);
        Assert.Equal(new ThingRef(ThingKind.Room, "room.1"), editor.Selected);
    }

    [Fact]
    public void AnOutlineIsClickedRound_AndClosedOnItsFirstCorner_OrWithEnter()
    {
        EditorState editor = NewEditor();
        editor.Use(EditorTool.Outline);
        foreach ((float x, float z) in new[] { (0f, 0f), (6f, 0f), (6f, 3f), (3f, 3f), (3f, 6f), (0f, 6f) })
        {
            Click(editor, x, z);
        }

        Assert.Equal(6, editor.Pending.Count);
        Assert.Empty(editor.Document.Level.Rooms);

        Click(editor, 0.05f, 0.05f);

        Assert.Empty(editor.Pending);
        Assert.Equal(2, editor.Document.Level.Rooms.Count);
        Assert.Single(editor.Document.Level.Portals);

        // Enter closes one too; Escape forgets one half drawn.
        Click(editor, 10f, 0f);
        Click(editor, 14f, 0f);
        Click(editor, 12f, 3f);
        editor.Confirm();
        Assert.Equal(3, editor.Document.Level.Rooms.Count);
        Click(editor, 20f, 0f);
        Click(editor, 24f, 0f);
        editor.Cancel();
        Assert.Empty(editor.Pending);
        Assert.Equal(3, editor.Document.Level.Rooms.Count);
    }

    [Fact]
    public void StepsAreDraggedFromFootToTop_AndCountThemselves()
    {
        EditorState editor = NewEditor();
        editor.Use(EditorTool.Steps);
        editor.StepTread = 0.3f;
        editor.StepRise = 0.25f;

        Drag(editor, 4f, 0f, 5.8f, 0f);

        Assert.Equal(6, editor.Document.Level.Rooms.Count);
        Assert.Equal(1.5f, editor.Document.Level.Rooms[^1].FloorY, 3);
        Assert.Equal(5, editor.Document.Level.Portals.Count);
        Assert.Equal("Add steps", editor.Document.UndoWhat);
    }

    [Fact]
    public void WhatIsPicked_IsDeleted_AndUndoBringsItBack_StillPicked()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Select);
        Click(editor, 6f, 2f);
        Assert.Equal(new ThingRef(ThingKind.Room, "room.2"), editor.Selected);

        editor.DeleteSelected();
        Assert.Single(editor.Document.Level.Rooms);
        Assert.Null(editor.Selected);
        Assert.Equal("Delete room", editor.Document.UndoWhat);

        editor.Undo();
        Assert.Equal(2, editor.Document.Level.Rooms.Count);
        editor.Redo();
        Assert.Single(editor.Document.Level.Rooms);
    }

    [Fact]
    public void AThingPutDownWhereThereIsNoRoom_IsRefused_AndADoorwayWhereThereIsNoWall()
    {
        EditorState editor = TwoRoomsDrawn();
        LevelDef before = editor.Document.Level;

        editor.Use(EditorTool.Prop);
        Click(editor, 30f, 30f);
        Assert.Same(before, editor.Document.Level);
        Assert.True(editor.Document.LastRefused);

        editor.Use(EditorTool.Doorway);
        Click(editor, 2f, 2f);
        Assert.Same(before, editor.Document.Level);
        Assert.True(editor.Document.LastRefused);
    }

    [Fact]
    public void TheDoorwayTool_PicksAJoinThatIsAlreadyThere_AndALinkIsMadeByClicking()
    {
        EditorState editor = NewEditor();
        editor.Use(EditorTool.Room);
        Drag(editor, 0f, 0f, 4f, 4f);
        Drag(editor, 4f, 0f, 8f, 4f);
        string join = Assert.Single(editor.Document.Level.Portals).Id;

        editor.Use(EditorTool.Doorway);
        Click(editor, 4f, 2f);
        Assert.Equal(new ThingRef(ThingKind.Portal, join), editor.Selected);
        Assert.Equal(2, editor.Document.Level.Rooms.Count);

        // A breaker box and a camera; with the breaker picked, a click on the camera links them, and another unlinks.
        editor.Use(EditorTool.Device);
        editor.NewDevice = DeviceKind.BreakerBox;
        Click(editor, 1f, 0.1f);
        editor.NewDevice = DeviceKind.Camera;
        Click(editor, 6f, 0.1f);
        Assert.Equal(2.7f, editor.Document.Level.Devices[1].Position.Y, 3);
        editor.Use(EditorTool.Select);
        Click(editor, 1f, 0.1f);
        editor.Use(EditorTool.Link);
        Click(editor, 6f, 0.1f);
        Assert.Equal(["device.2"], editor.Document.Level.Devices[0].Links);
        Click(editor, 6f, 0.1f);
        Assert.Empty(editor.Document.Level.Devices[0].Links);
    }

    [Fact]
    public void ABeam_ASearchlight_AndALadder_ArePutIn_AndCanBePickedAgain()
    {
        EditorState editor = TwoRoomsDrawn();

        // A beam across the first room, at shin height.
        editor.Use(EditorTool.Beam);
        Drag(editor, 0f, 2f, 4f, 2f);
        LaserDef beam = Assert.Single(editor.Document.Level.Lasers);
        Assert.Equal("room.1", beam.Room);
        Assert.Equal(new N.Vector3(0f, EditorState.BeamHeight, 2f), beam.From);
        Assert.Equal(new N.Vector3(4f, EditorState.BeamHeight, 2f), beam.To);

        // A searchlight under the second room's ceiling.
        editor.Use(EditorTool.Spotlight);
        Click(editor, 6.3f, 2f);
        MovingLightDef light = Assert.Single(editor.Document.Level.MovingLights);
        Assert.Equal("room.2", light.Room);
        Assert.Equal(2.7f, light.Position.Y, 3);

        // A ladder a metre wide on the second room's far wall, climbing four metres.
        editor.Use(EditorTool.Ladder);
        editor.NewHeight = 4f;
        Drag(editor, 8.3f, 1.5f, 8.3f, 2.5f);
        LadderDef ladder = Assert.Single(editor.Document.Level.Ladders);
        Assert.Equal("room.2", ladder.Room);
        Assert.Equal((0f, 4f), (ladder.BottomY, ladder.TopY));

        // Each can be picked again with the select tool, and deleted.
        editor.Use(EditorTool.Select);
        Click(editor, 2.6f, 2.02f);
        Assert.Equal(new ThingRef(ThingKind.Laser, beam.Id), editor.Selected);
        Click(editor, 6.3f, 2f);
        Assert.Equal(new ThingRef(ThingKind.MovingLight, light.Id), editor.Selected);
        Click(editor, 8.28f, 2f);
        Assert.Equal(new ThingRef(ThingKind.Ladder, ladder.Id), editor.Selected);
        editor.DeleteSelected();
        Assert.Empty(editor.Document.Level.Ladders);

        // A beam dragged where there is no room is refused.
        editor.Use(EditorTool.Beam);
        Drag(editor, 20f, 20f, 23f, 20f);
        Assert.Single(editor.Document.Level.Lasers);
        Assert.True(editor.Document.LastRefused);
    }

    [Fact]
    public void SmallThingsArePickedBeforeBigOnes_AndNothingOnAnotherStorey()
    {
        EditorState editor = TwoRoomsDrawn();
        editor.Use(EditorTool.Pad);
        Click(editor, 0.1f, 0.1f);
        LevelDef level = editor.Document.Level;

        // On the pad (which is by a corner, on a wall, in a room): the pad.
        Assert.Equal(new PlanHit(PlanHitKind.Thing, new ThingRef(ThingKind.Pad, "start")), PlanPick.At(level, new N.Vector2(0.1f, 0.12f), Reach, Storey.All));

        // By a corner with nothing on it: the corner. Along a wall: the wall. Out on the floor: the room.
        Assert.Equal(PlanHitKind.Corner, PlanPick.At(level, new N.Vector2(3.95f, 3.95f), Reach, Storey.All).Kind);
        Assert.Equal(PlanHitKind.Wall, PlanPick.At(level, new N.Vector2(2f, 3.9f), Reach, Storey.All).Kind);
        Assert.Equal(PlanHitKind.Room, PlanPick.At(level, new N.Vector2(2f, 2f), Reach, Storey.All).Kind);
        Assert.Equal(PlanHitKind.None, PlanPick.At(level, new N.Vector2(20f, 2f), Reach, Storey.All).Kind);

        // With only the floor above showing, none of it is there to pick, or to stand a thing on.
        Storey upstairs = new(3f, 6f);
        Assert.Equal(PlanHitKind.None, PlanPick.At(level, new N.Vector2(0.1f, 0.12f), Reach, upstairs).Kind);
        Assert.Null(PlanPick.FloorAt(level, new N.Vector2(2f, 2f), upstairs));
        Assert.Equal("room.1", PlanPick.FloorAt(level, new N.Vector2(2f, 2f), Storey.All)!.Value.Room);
    }

    [Fact]
    public void ThePlan_PutsAPointUnderThePointerBackUnderIt_WhenItZooms_AndFitsAWholeLevel()
    {
        PlanCamera camera = new() { Centre = new N.Vector2(3f, -2f) };
        N.Vector2 origin = new(200f, 40f), size = new(800f, 600f);
        N.Vector2 world = new(7.25f, 1.5f);

        N.Vector2 screen = camera.ToScreen(world, origin, size);
        Assert.Equal(world.X, camera.ToWorld(screen, origin, size).X, 4);
        Assert.Equal(world.Y, camera.ToWorld(screen, origin, size).Y, 4);

        // North is up and east is right.
        Assert.True(camera.ToScreen(world + N.Vector2.UnitX, origin, size).X > screen.X);
        Assert.True(camera.ToScreen(world + N.Vector2.UnitY, origin, size).Y > screen.Y);

        N.Vector2 pointer = new(650f, 410f);
        N.Vector2 under = camera.ToWorld(pointer, origin, size);
        camera.ZoomAt(pointer, origin, size, 1.5f);
        Assert.Equal(36f, camera.Zoom, 3);
        Assert.Equal(under.X, camera.ToWorld(pointer, origin, size).X, 3);
        Assert.Equal(under.Y, camera.ToWorld(pointer, origin, size).Y, 3);

        camera.Pan(new N.Vector2(36f, 0f));
        Assert.Equal(under.X - 1f, camera.ToWorld(pointer, origin, size).X, 3);

        // Fitted, every corner of every room is inside the panel.
        LevelDef level = TwoRoomsDrawn().Document.Level;
        camera.Fit(level, size);
        Assert.All(level.Rooms.SelectMany(room => room.Outline), corner =>
        {
            N.Vector2 at = camera.ToScreen(corner, origin, size);
            Assert.InRange(at.X, origin.X, origin.X + size.X);
            Assert.InRange(at.Y, origin.Y, origin.Y + size.Y);
        });
    }
}
