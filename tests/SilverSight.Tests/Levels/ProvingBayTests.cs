using SilverSight.Game;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.TextureGen;

namespace SilverSight.Tests.Levels;

/// <summary>Act Three's test bay (R62), and that everything in it can be drawn and heard.</summary>
public sealed class ProvingBayTests
{
    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(ProvingBay.Bay, RigTime.Day, -1, problems);
    }

    [Fact]
    public void TheBay_HasNoTrouble_AndGivesEverythingActThreeAdds()
    {
        Level level = Build(out List<string> problems);
        Assert.Empty(problems);
        GameSim sim = Bays.NewSim(level, ProvingBay.Bay, Difficulty.SecretAgent);
        Assert.Equal([.. Arsenal.ActThree.Select(weapon => weapon.Id), "wren9", "longacre"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(7, sim.Guards.All.Count);
        Assert.Equal(3, level.Figures.Count(one => one.Def.Guard?.Sword == true));
        Assert.Single(sim.DroneGuns);
    }

    [Fact]
    public void EverybodyNew_StandsInTheGallery_InTheirOwnClothes()
    {
        Level level = Build(out _);
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];
        foreach (string look in ProvingBay.Gallery)
        {
            Assert.Contains(level.Figures, figure => figure.Def.Outfit == look);
            Outfit outfit = Outfit.Find(look);
            Assert.Equal(look, outfit.Name);
            Assert.All(new[] { outfit.Legs, outfit.Arms, outfit.Nose, outfit.Hair }.OfType<string>(), name => Assert.Contains(name, painted));
        }

        Assert.Equal(Outfit.Yin.Face, Outfit.Yang.Face);
    }

    [Fact]
    public void EveryNewWeapon_HasAModelOfItsOwn_PaintedTextures_AndASound()
    {
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];
        int first = GunModels.Build(Arsenal.Wren9.Id).Parts.Sum(part => part.Builder.TriangleCount);
        foreach (WeaponDefinition weapon in Arsenal.ActThree)
        {
            GunModel model = GunModels.Build(weapon.Id);
            int triangles = model.Parts.Sum(part => part.Builder.TriangleCount);
            Assert.NotEqual(first, triangles);
            Assert.InRange(triangles, 60, 320);
            Assert.All(model.Parts, part => Assert.Contains(part.Texture, painted));
            Assert.Contains(weapon.Id, PickupView.ModelIds);
            Assert.Contains(weapon, WeaponView.Drawn);
            if (weapon.Kind == WeaponKind.Gun)
            {
                Assert.Contains(Sounds.All, preset => preset.Name == Sounds.GunShot(weapon.Id));
            }
        }

        Assert.Contains("katana", FigureView.HeldGunIds);
        foreach (string sound in new[] { Sounds.PulseBurst, Sounds.HelmetRing, Sounds.SwordDrawn, Sounds.SwordSwing, Sounds.SwordsClash })
        {
            Assert.Contains(Sounds.All, preset => preset.Name == sound);
        }
    }
}
