using Microsoft.Xna.Framework;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>
/// Bullet marks on doors. Bug (Gavin, R4 play-test): "shooting doors shows no b holes, then open door and
/// floating b holes". The mark was put in the world at the doorway's middle plane, which is inside the
/// leaf, and it wasn't fixed to the door, so it hung in the air when the door moved.
/// </summary>
public sealed class DoorMarkTests
{
    private const float Step = 1f / 60f;
    private const float Width = 1.2f, Height = 2.1f;

    // A door leaf across a doorway that runs along +X from (2, 0, 5).
    private static readonly Matrix Placement = Matrix.CreateTranslation(2f, 0f, 5f);

    [Fact]
    public void ShootingAShutDoor_SaysWhichDoorWasHit()
    {
        GameSim sim = new(TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door_metal")), new N.Vector3(-3f, 0f, 3f), -MathF.PI / 2f);
        for (int i = 0; i < 40; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        sim.Step(new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);

        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.Equal(0, hit.Door);
        Assert.Equal(-1, hit.Subject);

        // A shot at a wall names no door.
        GameSim atWall = new(TestLevels.OneRoom(), new N.Vector3(5f, 0f, 8f), 0f);
        for (int i = 0; i < 40; i++)
        {
            atWall.Step(PlayerCommand.Idle, Step);
        }

        atWall.Step(new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);
        Assert.Equal(-1, Assert.Single(atWall.Events, e => e.Kind == SimEventKind.BulletHit).Door);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void AMark_SitsOnTheFaceOfTheLeaf_OnTheSideThatWasShot_NotInsideIt(float side)
    {
        Matrix leaf = DoorView.LeafMatrix(DoorKind.Slide, open: 0f, Width, Height, Placement);
        Vector3 hit = new(2.5f, 1.2f, 5f);

        bool onLeaf = DoorView.MarkOnLeaf(hit, new Vector3(0f, 0f, side), leaf, Width, Height, out Vector3 local, out bool front);

        Assert.True(onLeaf);
        Assert.Equal(side > 0f, front);
        Assert.Equal(new Vector2(0.5f, 1.2f), new Vector2(local.X, local.Y));

        // Proud of the face, which is half the leaf's thickness out from the middle plane.
        Assert.True(MathF.Abs(local.Z) > DoorView.Thickness / 2f);
        Assert.Equal(side, MathF.Sign(local.Z));
    }

    [Fact]
    public void AMarkAtTheLeafsEdge_IsAllOnTheLeaf()
    {
        Matrix leaf = DoorView.LeafMatrix(DoorKind.Swing, open: 0f, Width, Height, Placement);
        Assert.True(DoorView.MarkOnLeaf(new Vector3(2f + Width - 0.01f, 0.01f, 5f), Vector3.UnitZ, leaf, Width, Height, out Vector3 local, out _));
        Assert.Equal(Width - EffectsView.MarkHalfSize, local.X, 3);
        Assert.Equal(EffectsView.MarkHalfSize, local.Y, 3);
    }

    [Theory]
    [InlineData(DoorKind.Slide)]
    [InlineData(DoorKind.Lift)]
    [InlineData(DoorKind.Swing)]
    public void AMark_TravelsWithTheDoor_WhenItOpens(DoorKind kind)
    {
        Vector3 hit = new(2.9f, 1f, 5f);
        Matrix shut = DoorView.LeafMatrix(kind, 0f, Width, Height, Placement);
        Assert.True(DoorView.MarkOnLeaf(hit, Vector3.UnitZ, shut, Width, Height, out Vector3 local, out _));

        Vector3 whenShut = Vector3.Transform(local, shut);
        Vector3 whenOpen = Vector3.Transform(local, DoorView.LeafMatrix(kind, 1f, Width, Height, Placement));

        // Where the bullet struck while shut; somewhere else entirely once open.
        Assert.True(Vector3.Distance(whenShut, hit) < DoorView.Thickness);
        Assert.True(Vector3.Distance(whenOpen, hit) > 0.8f, $"{kind}: the mark stayed where it was");
    }

    [Fact]
    public void AShot_ThroughTheGapOfAHalfOpenDoor_LeavesNoMarkOnTheLeaf()
    {
        // Slid 15% open: the leaf has moved towards −X, so the far end of the doorway is bare.
        Matrix ajar = DoorView.LeafMatrix(DoorKind.Slide, 0.15f, Width, Height, Placement);

        Assert.False(DoorView.MarkOnLeaf(new Vector3(3.15f, 1f, 5f), Vector3.UnitZ, ajar, Width, Height, out _, out _));
        Assert.True(DoorView.MarkOnLeaf(new Vector3(2.5f, 1f, 5f), Vector3.UnitZ, ajar, Width, Height, out _, out _));
    }
}
