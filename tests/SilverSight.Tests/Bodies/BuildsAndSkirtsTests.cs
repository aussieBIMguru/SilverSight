using System.Numerics;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Bodies;

/// <summary>
/// The second body and the skirt (R12 P0, LOOKS.md): every build takes every pose, a skirt is drawn only
/// where a build has one, and it is hit where it is drawn.
/// </summary>
public sealed class BuildsAndSkirtsTests
{
    private static Vector3 At(Matrix4x4 part, Vector3 local) => Vector3.Transform(local, part);

    [Fact]
    public void EveryBuild_HasItsJointsAtTheSameHeights_SoOneSetOfPosesFitsAll()
    {
        Skeleton man = Skeleton.Human;
        foreach (BodyBuild build in Enum.GetValues<BodyBuild>())
        {
            foreach (SkirtLength skirt in Enum.GetValues<SkirtLength>())
            {
                Skeleton other = Skeleton.For(build, skirt);
                Assert.Equal(man.HipHeight, other.HipHeight);
                Assert.Equal(Skeleton.PartCount, other.Bones.Count);
                Assert.Equal(skirt != SkirtLength.None, other.HasSkirt);
                for (int i = 0; i < Skeleton.PartCount; i++)
                {
                    if (i == (int)BodyPart.Skirt)
                    {
                        continue;
                    }

                    Assert.Equal(man.Bones[i].Joint.Y, other.Bones[i].Joint.Y);
                    Assert.Equal(man.Bones[i].BoxMin.Y, other.Bones[i].BoxMin.Y);
                    Assert.Equal(man.Bones[i].BoxMax.Y, other.Bones[i].BoxMax.Y);
                    Assert.Equal(man.Bones[i].Parent, other.Bones[i].Parent);
                }
            }
        }

        Assert.Same(man, Skeleton.For(BodyBuild.Man, SkirtLength.None));
    }

    [Fact]
    public void AWoman_IsNarrowerThanAMan_EverywhereButNoTaller()
    {
        Skeleton man = Skeleton.Human, woman = Skeleton.For(BodyBuild.Woman, SkirtLength.None);
        foreach (BodyPart part in new[] { BodyPart.Torso, BodyPart.UpperArmLeft, BodyPart.LowerLegRight, BodyPart.FootLeft, BodyPart.Head })
        {
            Assert.True(woman[part].BoxMax.X < man[part].BoxMax.X, $"{part} is no narrower.");
        }

        Assert.True(MathF.Abs(woman[BodyPart.UpperArmRight].Joint.X) < MathF.Abs(man[BodyPart.UpperArmRight].Joint.X));
    }

    [Fact]
    public void ASkirt_IsDrawnOnlyOnABuildThatHasOne_AndWearsTheOutfitsCloth()
    {
        Assert.DoesNotContain(FigureView.BuildParts(Skeleton.Human, Outfit.Guard), part => part.Part == BodyPart.Skirt);
        Assert.DoesNotContain(FigureView.BuildParts(Outfit.CrewWoman.Skeleton, Outfit.CrewWoman), part => part.Part == BodyPart.Skirt);

        (BodyPart _, string texture, _) = Assert.Single(FigureView.BuildParts(Outfit.EveningDress.Skeleton, Outfit.EveningDress), part => part.Part == BodyPart.Skirt);
        Assert.Equal("cloth_green", texture);
        Assert.Contains(FigureView.BuildParts(Outfit.CoatMan.Skeleton, Outfit.CoatMan), part => part.Part == BodyPart.Skirt && part.Texture == "cloth_white");
    }

    [Fact]
    public void AnOutfit_CanBareItsArms_ColourItsLegs_AndShapeItsHair()
    {
        List<(BodyPart Part, string Texture, Engine.Rendering.MeshBuilder Builder)> dress = FigureView.BuildParts(Outfit.EveningDress.Skeleton, Outfit.EveningDress);
        Assert.All(dress.Where(part => part.Part is BodyPart.UpperArmLeft or BodyPart.LowerArmRight), part => Assert.Equal("skin", part.Texture));
        Assert.All(dress.Where(part => part.Part is BodyPart.UpperLegLeft or BodyPart.LowerLegRight), part => Assert.Equal("skin", part.Texture));
        Assert.Contains(dress, part => part.Part == BodyPart.Head && part.Texture == "hair_all_dark");

        // A guard's arms and legs are still his cloth, and he has no shaped hair.
        List<(BodyPart Part, string Texture, Engine.Rendering.MeshBuilder Builder)> guard = FigureView.BuildParts(Skeleton.Human, Outfit.Guard);
        Assert.All(guard.Where(part => part.Part is BodyPart.UpperArmLeft or BodyPart.LowerLegRight), part => Assert.Equal("cloth_olive", part.Texture));
        Assert.Equal(3, guard.Count(part => part.Part == BodyPart.Head));

        // A hard hat's shell is its own colour, not the overalls'.
        Assert.Contains(FigureView.BuildParts(Skeleton.Human, Outfit.Crew), part => part.Part == BodyPart.Hat && part.Texture == "cloth_yellow");
    }

    [Fact]
    public void ALongSkirt_IsHitWhereItHangs_AsALimb_AndAManHasNothingThere()
    {
        // Standing at the origin facing −Z. A ray from the front, at shin height, aimed between the legs:
        // it passes between a man's shins, and strikes a gown.
        Vector3 muzzle = new(0f, 0.3f, -3f);
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        Pose standing = new();

        Skeleton gown = Skeleton.For(BodyBuild.Woman, SkirtLength.Long);
        standing.PlaceParts(gown, Matrix4x4.Identity, parts);
        Assert.True(HitZones.RayCast(gown, parts, muzzle, Vector3.UnitZ, 10f, false, out BodyHit hit));
        Assert.Equal(BodyPart.Skirt, hit.Part);
        Assert.Equal(HitZone.Limb, HitZones.ZoneOf(hit.Part));
        Assert.Equal(3f - 0.27f, hit.Distance, 2);

        standing.PlaceParts(Skeleton.Human, Matrix4x4.Identity, parts);
        Assert.False(HitZones.RayCast(Skeleton.Human, parts, muzzle, Vector3.UnitZ, 10f, false, out _));

        // A knee-length one is not there at shin height, and is at thigh height.
        Skeleton knee = Skeleton.For(BodyBuild.Woman, SkirtLength.Knee);
        standing.PlaceParts(knee, Matrix4x4.Identity, parts);
        Assert.False(HitZones.RayCast(knee, parts, muzzle, Vector3.UnitZ, 10f, false, out _));
        Assert.True(HitZones.RayCast(knee, parts, muzzle with { Y = 0.7f }, Vector3.UnitZ, 10f, false, out hit));
        Assert.Equal(BodyPart.Skirt, hit.Part);
    }

    [Fact]
    public void ASkirt_SwingsPartOfTheWayWithTheLegs_AndStaysStillWhenTheyScissor()
    {
        Skeleton gown = Skeleton.For(BodyBuild.Woman, SkirtLength.Long);
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        Vector3 hem = new(0f, gown[BodyPart.Skirt].BoxMin.Y, 0f);

        new Pose().PlaceParts(gown, Matrix4x4.Identity, parts);
        Vector3 hangs = At(parts[(int)BodyPart.Skirt], hem);
        Assert.Equal(0f, hangs.Z, 3);

        // Both thighs lifted forward, as in a kneel or a sit: the hem comes forward, but less far than the knees.
        new Pose().Turn(BodyPart.UpperLegLeft, pitch: 60f).Turn(BodyPart.UpperLegRight, pitch: 60f).PlaceParts(gown, Matrix4x4.Identity, parts);
        Vector3 lifted = At(parts[(int)BodyPart.Skirt], hem);
        Vector3 knee = At(parts[(int)BodyPart.LowerLegLeft], Vector3.Zero);
        Assert.True(MathF.Abs(lifted.Z) > 0.25f, $"The hem only moved to {lifted} (it hangs at {hangs}; the knee is at {knee}).");
        Assert.True(MathF.Sign(lifted.Z) == MathF.Sign(knee.Z), "The hem swung away from the knees.");

        // One leg forward and one back by the same amount, as in mid stride: it hangs straight.
        new Pose().Turn(BodyPart.UpperLegLeft, pitch: 30f).Turn(BodyPart.UpperLegRight, pitch: -30f).PlaceParts(gown, Matrix4x4.Identity, parts);
        Assert.Equal(0f, At(parts[(int)BodyPart.Skirt], hem).Z, 2);
    }

    [Fact]
    public void OnTheRig_AShotAtTheDressStrikesTheDress_AndEachFigureIsHitOnItsOwnBuild()
    {
        Level level = Level.Build(HalcyonRig.Build());
        GameSim sim = GameSim.AtPad(level, HalcyonRig.StartPad);
        int dress = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == "deck.dress");
        int guard = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == "deck.officer");

        Assert.True(sim.Figures.SkeletonOf(dress).HasSkirt);
        Assert.False(sim.Figures.SkeletonOf(guard).HasSkirt);

        // Straight down onto the hem's edge, a hand's width out from her feet: only a skirt is there.
        Vector3 feet = sim.Figures.States[dress].Position;
        Vector3 above = feet + new Vector3(0.2f, 2.5f, 0f);
        Assert.True(sim.Figures.RayCast(above, -Vector3.UnitY, 4f, 0.0, out int struck, out BodyHit hit));
        Assert.Equal(dress, struck);
        Assert.Equal(BodyPart.Skirt, hit.Part);
    }
}
