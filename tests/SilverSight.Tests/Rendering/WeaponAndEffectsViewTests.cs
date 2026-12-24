using Microsoft.Xna.Framework;
using SilverSight.Game.Art;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.TextureGen;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>The parts of the gun view, bullet marks and hit marks that can be checked without a graphics device.</summary>
public sealed class WeaponAndEffectsViewTests
{
    private static readonly HashSet<string> Painted = [.. TextureCatalog.All.Select(spec => spec.Name)];

    public static TheoryData<string> GunIds => [.. Arsenal.CoreFour.Select(gun => gun.Id)];

    [Theory]
    [MemberData(nameof(GunIds))]
    public void EveryGun_HasAModel_WithItsBarrelAhead_InBudget_AndPaintedTextures(string id)
    {
        GunModel model = GunModels.Build(id);

        Assert.NotEmpty(model.Parts);
        Assert.True(model.Muzzle.Z < -0.15f, "the muzzle should be out in front");
        Assert.True(model.Rest.X > 0f && model.Rest.Y < 0f && model.Rest.Z < 0f, "the gun rests low and to the right, ahead of the eye");
        Assert.InRange(model.Parts.Sum(part => part.Builder.TriangleCount), 60, 320);
        Assert.All(model.Parts, part => Assert.Contains(part.Texture, Painted));

        // Nothing sticks out past the muzzle.
        float furthest = model.Parts.SelectMany(part => part.Builder.Vertices).Min(vertex => vertex.Position.Z);
        Assert.True(furthest >= model.Muzzle.Z - 0.02f);
    }

    [Fact]
    public void Guns_LookDifferent_AndRiflesAreLongerThanPistols()
    {
        float Length(string id) => -GunModels.Build(id).Muzzle.Z;

        Assert.True(Length("halden_s") > Length("wren9") + 0.1f, "the suppressor makes it longer");
        Assert.True(Length("kolt_varga_74") > Length("halden_s") + 0.2f);
        Assert.True(Length("longacre") > Length("kolt_varga_74") + 0.1f);
        Assert.True(GunModels.Build("kolt_varga_74").TwoHanded);
        Assert.False(GunModels.Build("wren9").TwoHanded);
    }

    [Fact]
    public void Reload_DropsTheGunOutOfView_HoldsItThere_AndBringsItBack()
    {
        const float dip = 0.22f;

        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Ready, 0f, dip));
        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Reloading, 0f, dip));
        Assert.InRange(WeaponView.RaisedAmount(WeaponPhase.Reloading, 0.11f, dip), 0.3f, 0.7f);
        Assert.Equal(0f, WeaponView.RaisedAmount(WeaponPhase.Reloading, 0.5f, dip));
        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Reloading, 1f, dip), 4);

        Assert.Equal(0f, WeaponView.RaisedAmount(WeaponPhase.Raising, 0f, dip));
        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Raising, 1f, dip));
        Assert.Equal(0f, WeaponView.RaisedAmount(WeaponPhase.Lowering, 1f, dip));
        Assert.Equal(0f, WeaponView.RaisedAmount(WeaponPhase.Holstered, 1f, dip));
    }

    [Theory]
    [InlineData(0f, 0f, 1f)]
    [InlineData(1f, 0f, 0f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, -1f, 0f)]
    [InlineData(-0.6f, 0f, 0.8f)]
    public void BulletMark_LiesFlatOnItsSurface_FacingOut_AndJustProudOfIt(float nx, float ny, float nz)
    {
        Vector3 normal = Vector3.Normalize(new Vector3(nx, ny, nz));
        Vector3 position = new(3.3f, 1.2f, -7.1f);

        (Vector3 a, Vector3 b, Vector3 c, Vector3 d) = EffectsView.MarkCorners(position, normal);

        Vector3 facing = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        Assert.Equal(1f, Vector3.Dot(facing, normal), 3);
        Assert.All(new[] { a, b, c, d }, corner => Assert.Equal(EffectsView.MarkLift, Vector3.Dot(corner - position, normal), 4));
        Assert.Equal(EffectsView.MarkHalfSize * 2f, Vector3.Distance(a, b), 3);
        Assert.Equal(EffectsView.MarkHalfSize * 2f, Vector3.Distance(b, c), 3);
        Assert.True(Vector3.Distance((a + c) / 2f, position + normal * EffectsView.MarkLift) < 1e-4f);
    }

    [Fact]
    public void EverySurface_HasAMarkTexture_ThatIsPainted()
    {
        Assert.All(Enum.GetValues<SurfaceKind>(), kind => Assert.Contains(EffectsView.TextureFor(kind), Painted));
        Assert.NotEqual(EffectsView.TextureFor(SurfaceKind.Metal), EffectsView.TextureFor(SurfaceKind.Concrete));
        Assert.NotEqual(EffectsView.TextureFor(SurfaceKind.Wood), EffectsView.TextureFor(SurfaceKind.Glass));
    }

    [Theory]
    [InlineData(0f, 0f, -1f)]
    [InlineData(0f, 0f, 1f)]
    [InlineData(1f, 0f, 0f)]
    [InlineData(-1f, 0f, 0f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, -1f, 0f)]
    public void HitMark_IsTurnedToFaceOutOfThePartItIsOn(float nx, float ny, float nz)
    {
        N.Vector3 normal = new(nx, ny, nz);
        BodyMark mark = new(BodyPart.Torso, new N.Vector3(0.05f, 0.2f, -0.13f), normal);

        Matrix placement = FigureView.MarkPlacement(mark);

        // The mark's mesh faces +Z and is centred on the origin.
        Vector3 facing = Vector3.TransformNormal(Vector3.UnitZ, placement);
        Vector3 centre = Vector3.Transform(Vector3.Zero, placement);
        Assert.Equal(1f, Vector3.Dot(facing, new Vector3(nx, ny, nz)), 3);
        Assert.Equal(FigureView.MarkLift, Vector3.Dot(centre - mark.LocalPoint.ToXna(), new Vector3(nx, ny, nz)), 4);
    }

    [Fact]
    public void TheRange_HasTargetsAtThree_Eight_FifteenAndThirtyMetres_AndTheHudButtons()
    {
        LevelDef rig = HalcyonRig.Build();
        Level level = Level.Build(rig);
        PadDef pad = level.FindPad("bay.range")!;

        float[] guards = [.. rig.Figures.Where(f => f.Id.StartsWith("range.guard", StringComparison.Ordinal)).Select(f => 20f - f.Position.X).Order()];
        float[] boards = [.. rig.Props.Where(p => p.Id.StartsWith("range.board", StringComparison.Ordinal)).Select(p => 20f - (p.Min.X + p.Max.X) / 2f).Order()];

        Assert.Equal([3f, 8f, 15f, 30f], guards);
        Assert.Equal([3f, 8f, 15f, 30f], boards.Select(b => MathF.Round(b)));
        Assert.NotNull(level.FindPad("bay.hud"));
        Assert.Equal(level.RoomIndex("range"), level.FindRoom(pad.Position + N.Vector3.UnitY));
        Assert.Equal(
            [ButtonAction.Hurt, ButtonAction.Heal, ButtonAction.Armour, ButtonAction.Ammo],
            rig.Buttons.Where(b => b.Room == "range").Select(b => b.Action));
        Assert.All(rig.Buttons, button => Assert.Contains(button.Texture, Painted));

        // A panel of every kind of surface hangs by the line.
        SurfaceKind[] panels = [.. rig.Props.Where(p => p.Id.StartsWith("range.panel", StringComparison.Ordinal)).Select(p => Surfaces.FromTexture(p.Texture)).Order()];
        Assert.Equal([SurfaceKind.Concrete, SurfaceKind.Metal, SurfaceKind.Wood, SurfaceKind.Glass], panels);
    }
}
