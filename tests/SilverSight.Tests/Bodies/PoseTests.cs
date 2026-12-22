using System.Numerics;
using SilverSight.Sim.Bodies;

namespace SilverSight.Tests.Bodies;

/// <summary>Skeleton, poses, blending and clips: where the parts end up.</summary>
public sealed class PoseTests
{
    private static readonly Skeleton Human = Skeleton.Human;

    /// <summary>The lowest and highest points of every part's block in the world, for a pose.</summary>
    private static (float Lowest, float Highest) Extent(Pose pose, Matrix4x4? root = null)
    {
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        pose.PlaceParts(Human, root ?? Matrix4x4.Identity, parts);
        float lowest = float.MaxValue, highest = float.MinValue;
        foreach (Bone bone in Human.Bones)
        {
            foreach (Vector3 corner in Corners(bone))
            {
                float y = Vector3.Transform(corner, parts[(int)bone.Part]).Y;
                lowest = MathF.Min(lowest, y);
                highest = MathF.Max(highest, y);
            }
        }

        return (lowest, highest);
    }

    private static IEnumerable<Vector3> Corners(Bone bone)
    {
        for (int i = 0; i < 8; i++)
        {
            yield return new Vector3(
                (i & 1) == 0 ? bone.BoxMin.X : bone.BoxMax.X,
                (i & 2) == 0 ? bone.BoxMin.Y : bone.BoxMax.Y,
                (i & 4) == 0 ? bone.BoxMin.Z : bone.BoxMax.Z);
        }
    }

    private static Vector3 PartOrigin(Pose pose, BodyPart part, Matrix4x4? root = null)
    {
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        pose.PlaceParts(Human, root ?? Matrix4x4.Identity, parts);
        return parts[(int)part].Translation;
    }

    [Fact]
    public void Skeleton_HasEveryPart_AndParentsComeBeforeChildren()
    {
        Assert.Equal(Skeleton.PartCount, Enum.GetValues<BodyPart>().Length);
        Assert.Equal(Skeleton.PartCount, Human.Bones.Count);
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            Assert.Equal((BodyPart)i, Human.Bones[i].Part);
            Assert.True((int)Human.Bones[i].Parent <= i);
        }
    }

    [Fact]
    public void StandingStraight_FeetAreOnTheGround_AndTheHeadIsManHigh()
    {
        (float lowest, float highest) = Extent(new Pose());

        Assert.Equal(0f, lowest, 3);
        Assert.InRange(highest, 1.75f, 1.85f);
    }

    [Fact]
    public void Skeleton_IsTheSameOnBothSides()
    {
        Assert.Equal(-Human[BodyPart.UpperArmLeft].Joint.X, Human[BodyPart.UpperArmRight].Joint.X);
        Assert.Equal(-Human[BodyPart.UpperLegLeft].Joint.X, Human[BodyPart.UpperLegRight].Joint.X);
        Assert.Equal(Human[BodyPart.LowerLegLeft].BoxMin, Human[BodyPart.LowerLegRight].BoxMin);
    }

    [Fact]
    public void PositivePitch_SwingsALimbForward_AndPositiveRollToTheRight()
    {
        // Forward is −Z; the hand's joint is at the end of the arm.
        Vector3 rest = PartOrigin(new Pose(), BodyPart.HandRight);
        Vector3 forward = PartOrigin(new Pose().Turn(BodyPart.UpperArmRight, pitch: 90f), BodyPart.HandRight);
        Vector3 outward = PartOrigin(new Pose().Turn(BodyPart.UpperArmRight, roll: 90f), BodyPart.HandRight);

        Assert.True(forward.Z < rest.Z - 0.5f);
        Assert.Equal(PartOrigin(new Pose(), BodyPart.UpperArmRight).Y, forward.Y, 3);
        Assert.True(outward.X > rest.X + 0.5f);
    }

    [Fact]
    public void Turning_AParent_CarriesItsChildren()
    {
        Vector3 before = PartOrigin(new Pose(), BodyPart.FootLeft);
        Vector3 after = PartOrigin(new Pose().Turn(BodyPart.UpperLegLeft, pitch: 90f), BodyPart.FootLeft);

        Assert.True(after.Y > before.Y + 0.7f);
        Assert.True(after.Z < before.Z - 0.7f);
    }

    [Fact]
    public void Root_PlacesAndTurnsTheWholeFigure()
    {
        Matrix4x4 root = Matrix4x4.CreateRotationY(MathF.PI / 2f) * Matrix4x4.CreateTranslation(10f, 2f, -4f);

        Vector3 head = PartOrigin(new Pose(), BodyPart.Head, root);
        Vector3 rightArm = PartOrigin(new Pose(), BodyPart.UpperArmRight, root);

        Assert.Equal(10f, head.X, 3);
        Assert.Equal(-4f, head.Z, 3);
        Assert.True(head.Y > 3.4f);

        // Turned a quarter left, the figure faces −X, so its right side is towards −Z.
        Assert.True(rightArm.Z < -4.2f);
    }

    [Fact]
    public void Mirrored_SwapsLeftAndRight()
    {
        Pose pose = new Pose().Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: -30f).Hips(x: 0.1f);

        Pose mirrored = pose.Mirrored();

        Vector3 left = PartOrigin(pose, BodyPart.HandLeft), right = PartOrigin(mirrored, BodyPart.HandRight);
        Assert.Equal(-left.X, right.X, 3);
        Assert.Equal(left.Y, right.Y, 3);
        Assert.Equal(left.Z, right.Z, 3);
        Assert.Equal(Quaternion.Identity, mirrored[BodyPart.UpperArmLeft]);
    }

    [Fact]
    public void Blend_GoesFromOnePoseToTheOther()
    {
        Pose from = new(), to = new Pose().Turn(BodyPart.UpperArmRight, pitch: 90f).Hips(y: -0.4f), into = new();

        Pose.Blend(from, to, 0.5f, into);
        Vector3 half = PartOrigin(into, BodyPart.HandRight);
        Assert.Equal(-0.2f, into.HipOffset.Y, 4);
        Assert.True(half.Z < PartOrigin(from, BodyPart.HandRight).Z - 0.2f);

        Pose.Blend(from, to, 1f, into);
        Assert.Equal(PartOrigin(to, BodyPart.HandRight).Z, PartOrigin(into, BodyPart.HandRight).Z, 4);

        Pose.Blend(from, to, -3f, into);
        Assert.Equal(0f, into.HipOffset.Y);
    }

    [Theory]
    [InlineData("idle")]
    [InlineData("aim")]
    [InlineData("kneel")]
    [InlineData("surrender")]
    [InlineData("walk")]
    public void EveryClip_KeepsTheFigureOnTheGround_NotInItOrFloating(string name)
    {
        PoseClip clip = Poses.Find(name);
        Pose pose = new();
        for (float t = 0f; t < clip.Length; t += clip.Length / 12f)
        {
            clip.Sample(t, pose);
            (float lowest, float highest) = Extent(pose);

            Assert.InRange(lowest, -0.09f, 0.09f);
            Assert.InRange(highest, 1.1f, 2.4f);
        }
    }

    [Fact]
    public void Kneel_IsLowerThanStanding_AndSurrenderReachesHigher()
    {
        float standing = Extent(Poses.Stand).Highest;

        Assert.True(Extent(Poses.Kneel).Highest < standing - 0.35f);
        Assert.True(Extent(Poses.Surrender).Highest > standing + 0.15f);
    }

    [Fact]
    public void LoopingClip_ComesBackToItsStart_AndTheWalkAlternatesLegs()
    {
        PoseClip walk = Poses.Find("walk");
        Pose a = new(), b = new(), halfway = new();

        walk.Sample(0.0, a);
        walk.Sample(walk.Length * 7, b);
        walk.Sample(walk.Length * 0.5, halfway);

        Assert.Equal(PartOrigin(a, BodyPart.FootLeft).Z, PartOrigin(b, BodyPart.FootLeft).Z, 3);
        Assert.True(PartOrigin(a, BodyPart.FootLeft).Z < PartOrigin(a, BodyPart.FootRight).Z);
        Assert.True(PartOrigin(halfway, BodyPart.FootLeft).Z > PartOrigin(halfway, BodyPart.FootRight).Z);
    }

    [Fact]
    public void ClipThatDoesNotLoop_HoldsItsLastPose()
    {
        Pose raised = new Pose().Turn(BodyPart.UpperArmRight, pitch: 90f);
        PoseClip once = new("once", 1f, loops: false, (0f, new Pose()), (1f, raised));
        Pose early = new(), late = new();

        once.Sample(1.0, early);
        once.Sample(50.0, late);

        Assert.Equal(PartOrigin(raised, BodyPart.HandRight).Z, PartOrigin(late, BodyPart.HandRight).Z, 4);
        Assert.Equal(PartOrigin(early, BodyPart.HandRight).Z, PartOrigin(late, BodyPart.HandRight).Z, 4);
    }

    [Fact]
    public void UnknownClipOrOutfit_FallsBackInsteadOfFailing()
    {
        Assert.Equal("idle", Poses.Find("no-such-clip").Name);
        Assert.Equal("guard", Outfit.Find("no-such-outfit").Name);
        Assert.Equal("officer", Outfit.Find("OFFICER").Name);
    }
}
