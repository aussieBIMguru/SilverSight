using System.Numerics;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Design;

/// <summary>The designer's geometry, history and snapping (R11 P1): cutting outlines, undo that never lies, and where a point lands.</summary>
public sealed class DocumentAndSnapTests
{
    private static readonly Vector2[] Square = [new(0f, 0f), new(4f, 0f), new(4f, 4f), new(0f, 4f)];

    // A U: 9 wide, 6 deep, with a 3-wide slot cut 4 deep into its top.
    private static readonly Vector2[] Channel = [new(0f, 0f), new(9f, 0f), new(9f, 6f), new(6f, 6f), new(6f, 2f), new(3f, 2f), new(3f, 6f), new(0f, 6f)];

    [Fact]
    public void AConvexOutline_IsOnePiece_EitherWayRound()
    {
        Assert.Single(Polygons.SplitConvex(Square));
        Assert.Single(Polygons.SplitConvex([.. Square.Reverse()]));
        Assert.True(Polygons.IsConvex(Square));
        Assert.Equal(16f, MathF.Abs(Polygons.SignedArea(Square)));
    }

    [Fact]
    public void AnOutlineThatBendsInwardsTwice_IsCutIntoConvexPieces_ThatCoverItExactly()
    {
        Assert.False(Polygons.IsConvex(Channel));

        List<List<Vector2>> pieces = Polygons.SplitConvex(Channel);

        Assert.InRange(pieces.Count, 3, 4);
        Assert.All(pieces, piece => Assert.True(Polygons.IsConvex(piece)));
        Assert.Equal(42f, pieces.Sum(piece => MathF.Abs(Polygons.SignedArea(piece))), 3);

        // Every piece is inside the outline: its middle is, and so is every corner.
        Assert.All(pieces, piece => Assert.True(Polygons.Contains(Channel, new Vector2(piece.Average(p => p.X), piece.Average(p => p.Y)))));
        Assert.False(Polygons.Contains(Channel, new Vector2(4.5f, 4f)));
    }

    [Fact]
    public void AnOutlineThatCrossesItself_OrHasNoArea_GivesNothing()
    {
        Vector2[] bowTie = [new(0f, 0f), new(4f, 4f), new(4f, 0f), new(0f, 4f)];

        Assert.False(Polygons.IsSimple(bowTie));
        Assert.Empty(Polygons.SplitConvex(bowTie));
        Assert.Empty(Polygons.SplitConvex([new(0f, 0f), new(4f, 0f), new(8f, 0f)]));
        Assert.Empty(Polygons.SplitConvex([new(0f, 0f), new(4f, 0f)]));
    }

    [Fact]
    public void Tidying_DropsDoubledPointsAndPointsAlongAStraightRun_AndTurnsTheOutlineLeft()
    {
        Vector2[] untidy = [new(0f, 4f), new(4f, 4f), new(4f, 2f), new(4f, 0f), new(4f, 0.001f), new(0f, 0f), new(0f, 4f)];

        List<Vector2> tidy = Polygons.Tidy(untidy);

        Assert.Equal(4, tidy.Count);
        Assert.True(Polygons.SignedArea(tidy) > 0f);
        Assert.DoesNotContain(new Vector2(4f, 2f), tidy);
    }

    [Fact]
    public void Undo_PutsBackExactlyTheLevelThatWas_AndRedoTheOneThatFollowed()
    {
        LevelDef empty = LevelEdit.Empty("test");
        LevelDocument document = new(empty, "test");
        Assert.False(document.Dirty);
        Assert.False(document.CanUndo);

        Assert.True(document.Apply("Add room", LevelEdit.AddBox(document.Level, Vector2.Zero, new Vector2(4f, 4f))));
        LevelDef one = document.Level;
        Assert.True(document.Apply("Add room", LevelEdit.AddBox(document.Level, new Vector2(4f, 0f), new Vector2(8f, 4f))));
        LevelDef two = document.Level;
        Assert.True(document.Dirty);
        Assert.Equal("Add room", document.UndoWhat);
        Assert.Equal(2, document.Revision);

        Assert.True(document.Undo());
        Assert.Same(one, document.Level);
        Assert.True(document.Undo());
        Assert.Same(empty, document.Level);
        Assert.False(document.Dirty);
        Assert.False(document.Undo());

        Assert.True(document.Redo());
        Assert.True(document.Redo());
        Assert.Same(two, document.Level);
        Assert.False(document.Redo());

        // A new change after stepping back throws away what could have been redone.
        document.Undo();
        document.Apply("Add room", LevelEdit.AddBox(document.Level, new Vector2(20f, 0f), new Vector2(24f, 4f)));
        Assert.False(document.CanRedo);
    }

    [Fact]
    public void ARefusedEdit_ChangesNothing_AndIsSaid()
    {
        LevelDocument document = new(LevelEdit.Empty("test"), "test");
        LevelDef before = document.Level;

        bool done = document.Apply("Add room", LevelEdit.AddBox(document.Level, Vector2.Zero, Vector2.Zero));

        Assert.False(done);
        Assert.Same(before, document.Level);
        Assert.False(document.CanUndo);
        Assert.True(document.LastRefused);
        Assert.Contains("no area", document.LastMessage, StringComparison.Ordinal);
        Assert.Equal(0, document.Revision);
    }

    [Fact]
    public void ADrag_IsOneStepOfHistory_HoweverManyPlacesItPassedThrough_AndCanBeCalledOff()
    {
        LevelDocument document = new(LevelEdit.Empty("test"), "test");
        document.Apply("Add room", LevelEdit.AddBox(document.Level, Vector2.Zero, new Vector2(4f, 4f), id: "a"));
        LevelDef start = document.Level;

        // A room dragged across the floor: a new level every frame of the drag.
        for (int frame = 1; frame <= 30; frame++)
        {
            document.Preview(LevelEdit.MoveRoom(start, "a", new Vector3(frame * 0.1f, 0f, 0f)).Level);
        }

        Assert.True(document.Previewing);
        document.CommitPreview("Move room");
        Assert.False(document.Previewing);
        Assert.Equal(3f, document.Level.Rooms[0].Outline.Min(point => point.X), 3);
        Assert.True(document.Undo());
        Assert.Same(start, document.Level);

        // Called off (Escape mid-drag), everything is as it was and there is nothing new to undo.
        document.Preview(LevelEdit.MoveRoom(start, "a", new Vector3(9f, 0f, 0f)).Level);
        document.CancelPreview();
        Assert.Same(start, document.Level);
        Assert.Equal("Add room", document.UndoWhat);
    }

    [Fact]
    public void Saving_ClearsTheDirtyMark_AndUndoingPastItSetsItAgain()
    {
        LevelDocument document = new(LevelEdit.Empty("test"), null);
        document.Apply("Add room", LevelEdit.AddBox(document.Level, Vector2.Zero, new Vector2(4f, 4f)));
        Assert.True(document.Dirty);
        Assert.Null(document.Name);

        document.MarkSaved("cellar");
        Assert.False(document.Dirty);
        Assert.Equal("cellar", document.Name);

        document.Undo();
        Assert.True(document.Dirty);
        document.Redo();
        Assert.False(document.Dirty);
    }

    [Fact]
    public void APoint_SnapsToACornerFirst_ThenAWallsThicknessOff_ThenAWall_ThenTheGrid()
    {
        LevelDef level = LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f), id: "a").Level;
        SnapSettings settings = new(Grid: 0.5f, Reach: 0.25f, ToRooms: true, WallThickness: 0.3f);

        Assert.Equal(new Snapped(new Vector2(4f, 4f), SnapKind.Corner), Snap.Point(level, new Vector2(4.1f, 3.9f), settings));

        // Just outside the east wall, about a wall's thickness: exactly a wall's thickness, and on the grid along it.
        Assert.Equal(new Snapped(new Vector2(4.3f, 2f), SnapKind.WallGap), Snap.Point(level, new Vector2(4.33f, 2.1f), settings));

        // Hard against the wall: on it.
        Assert.Equal(new Snapped(new Vector2(4f, 2f), SnapKind.Wall), Snap.Point(level, new Vector2(4.04f, 1.9f), settings));

        // Out in the open: the grid.
        Assert.Equal(new Snapped(new Vector2(10.5f, 7f), SnapKind.Grid), Snap.Point(level, new Vector2(10.4f, 7.1f), settings));
    }

    [Fact]
    public void ARoomBeingDragged_DoesNotSnapToItself_AndSnappingCanBeSwitchedOff()
    {
        LevelDef level = LevelEdit.AddBox(LevelEdit.Empty("test"), Vector2.Zero, new Vector2(4f, 4f), id: "a").Level;
        Vector2 near = new(4.1f, 3.9f);

        Assert.Equal(SnapKind.Grid, Snap.Point(level, near, new SnapSettings(Grid: 0.1f), skipRoom: "a").Kind);
        Assert.Equal(SnapKind.Grid, Snap.Point(level, near, new SnapSettings(Grid: 0.1f, ToRooms: false)).Kind);
        Assert.Equal(new Snapped(near, SnapKind.None), Snap.Point(level, near, new SnapSettings(Grid: 0f, ToRooms: false)));
    }

    [Theory]
    [InlineData(0.34f, 0.1f, 0.3f)]
    [InlineData(0.36f, 0.1f, 0.4f)]
    [InlineData(14.31f, 0.1f, 14.3f)]
    [InlineData(-2.26f, 0.5f, -2.5f)]
    [InlineData(7.123f, 0f, 7.123f)]
    public void TheGrid_RoundsToTidyNumbers(float value, float step, float expected) =>
        Assert.Equal(expected, Snap.ToGrid(value, step));
}
