using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using Xunit;

namespace SilverSight.Tests.Weapons;

/// <summary>
/// R35 (Gavin, 25 Dec 2026): two new guns that guards carry too, pickups that look like what they are,
/// and a reach long enough for something on a crate.
/// </summary>
public sealed class ArmouryTests
{
    private static GameSim SimOf(string bay)
    {
        Level level = Bays.BuildRig(bay, RigTime.Night, -1, []);
        return Bays.NewSim(level, bay, Difficulty.Agent);
    }

    [Theory]
    [InlineData("train")]
    [InlineData("vienna")]
    [InlineData("safehouse")]
    [InlineData("embassy")]
    [InlineData("archive")]
    [InlineData("prison")]
    [InlineData("tower")]
    [InlineData("workshop")]
    [InlineData("freighter")]
    public void InTownAndIndoors_TheMenCarryTheKrieg_AndTheirOfficersTheSmallPistol(string bay)
    {
        GameSim sim = SimOf(bay);
        Assert.NotEmpty(sim.Guards.All);
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            string wanted = guard.Def.Gun ?? (guard.Def.Kind == GuardKind.Officer ? Arsenal.Wren9.Id : Arsenal.Krieg.Id);
            Assert.Equal(wanted, sim.Guards.GunOf(i));
            Assert.Equal(wanted, sim.Figures.States[guard.Figure].Gun);
        }
    }

    [Theory]
    [InlineData("summit")]
    [InlineData("lair")]
    [InlineData("countdown")]
    public void TheLastGarrisons_KeepTheRifle_AndTheirOfficersCarryTheMagnum(string bay)
    {
        GameSim sim = SimOf(bay);
        int officers = 0;
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            GuardState guard = sim.Guards.All[i];
            bool officer = guard.Def.Kind == GuardKind.Officer;
            officers += officer ? 1 : 0;
            Assert.Equal(guard.Def.Gun ?? (officer ? Arsenal.OpusMagnum.Id : Arsenal.KoltVarga74.Id), sim.Guards.GunOf(i));
            Assert.Equal(officer && guard.Def.Gun is null, guard.HeavyGun);
            Assert.Equal(officer && guard.Def.Gun is null ? Arsenal.OpusMagnum.MagazineSize : guard.FullMagazine, guard.FullMagazine);
        }

        Assert.True(officers > 0, "Nobody here carries the magnum.");

        // The player is issued the Krieg, not the rifle.
        Assert.Equal(0, sim.Weapons.SlotOf(Arsenal.Krieg.Id));
        Assert.True(sim.Weapons.SlotOf(Arsenal.KoltVarga74.Id) < 0);
    }

    [Fact]
    public void ElsewhereNothingChanged_SoldiersHaveTheRifleAndOfficersThePistol_AndAMagnumIsWorthMoreAndSlower()
    {
        GameSim sim = SimOf("platform");
        for (int i = 0; i < sim.Guards.All.Count; i++)
        {
            Assert.Equal(Guards.GunOf(sim.Guards.All[i].Def.Kind), sim.Guards.GunOf(i));
            Assert.False(sim.Guards.All[i].HeavyGun);
        }

        Assert.True(GuardTuning.Default.MagnumDamageScale > 1f);
        Assert.True(GuardTuning.Default.MagnumPauseScale > 1f);

        // No more dangerous over a minute: what each round gains, the wait between them gives back.
        Assert.True(GuardTuning.Default.MagnumDamageScale <= GuardTuning.Default.MagnumPauseScale);
    }

    [Fact]
    public void SomethingOnACrate_CanBeReached_AndTheFloorReachIsLongerThanItWas()
    {
        // On the floor: a step and a bit.
        Assert.True(Devices.InPickUpReach(new Vector3(1f, 0f, 0f)));
        Assert.False(Devices.InPickUpReach(new Vector3(1.3f, 0f, 0f)));

        // On a crate a metre high, whose side keeps your feet 1.5 m from the thing: an arm's reach.
        Assert.True(Devices.InPickUpReach(new Vector3(1.5f, 1f, 0f)));
        Assert.False(Devices.InPickUpReach(new Vector3(1.9f, 1f, 0f)));

        // Not through the ceiling to the floor above.
        Assert.False(Devices.InPickUpReach(new Vector3(0.2f, 3f, 0f)));
        Assert.True(Devices.PickUpMetres > Devices.SureReachMetres);
        Assert.True(Devices.RaisedPickUpMetres > Devices.PickUpMetres);
    }

    [Fact]
    public void AGunLeftInALevel_IsDrawnAsThatGun_AndAsItsKindOfAmmunitionOnceYouCarryOne()
    {
        PlayerWeapons unarmed = new([]);
        PlayerWeapons armed = new([Arsenal.KoltVarga74, Arsenal.Wren9]);
        Assert.Equal(AmmoKind.None, PickupView.ShownAsAmmo(Arsenal.KoltVarga74.Id, unarmed));
        Assert.Equal(AmmoKind.Machine, PickupView.ShownAsAmmo(Arsenal.KoltVarga74.Id, armed));
        Assert.Equal(AmmoKind.Pistol, PickupView.ShownAsAmmo(Arsenal.Wren9.Id, armed));

        // A gun of the same kind of round that you do not carry is still a gun worth having.
        Assert.Equal(AmmoKind.None, PickupView.ShownAsAmmo(Arsenal.Krieg.Id, armed));

        // Knives, grenades and gadgets are always themselves.
        Assert.Equal(AmmoKind.None, PickupView.ShownAsAmmo(Arsenal.Grenade.Id, new PlayerWeapons([Arsenal.Grenade])));
        Assert.Equal(AmmoKind.None, PickupView.ShownAsAmmo(null, armed));
    }

    [Fact]
    public void EveryWeapon_HasAModelToLieInALevel_WithNoHandOnIt_ASound_AndTheMagnumIsSilverAndTan()
    {
        foreach (string id in PickupView.ModelIds)
        {
            IReadOnlyList<(string Texture, SilverSight.Engine.Rendering.MeshBuilder Builder)> parts = GunModels.BuildLoose(id);
            Assert.NotEmpty(parts);
            Assert.DoesNotContain(parts, part => part.Texture is "skin" or "cloth_grey");
        }

        // Each gun is its own shape: none of the new ones falls back to the first pistol's.
        int Triangles(string id) => GunModels.Build(id).Parts.Sum(part => part.Builder.VertexCount);
        Assert.NotEqual(Triangles(Arsenal.Wren9.Id), Triangles(Arsenal.Krieg.Id));
        Assert.NotEqual(Triangles(Arsenal.Krieg.Id), Triangles(Arsenal.KriegQuiet.Id));
        Assert.NotEqual(Triangles(Arsenal.Wren9.Id), Triangles(Arsenal.OpusMagnum.Id));
        Assert.NotEqual(Triangles(Arsenal.Longacre.Id), Triangles(Arsenal.LongacreQuiet.Id));

        // Gavin: "silver gun with barrel and light brown stock". Nothing on the Krieg is wood.
        string[] magnum = [.. GunModels.BuildLoose(Arsenal.OpusMagnum.Id).Select(part => part.Texture)];
        Assert.Contains("gun_silver", magnum);
        Assert.Contains("gun_tan", magnum);
        Assert.DoesNotContain("gun_wood", GunModels.BuildLoose(Arsenal.Krieg.Id).Select(part => part.Texture));

        // In a guard's hand and on the floor too.
        Assert.Contains("gun_silver", FigureView.BuildHeldGun(Arsenal.OpusMagnum.Id).Select(part => part.Texture));
        Assert.DoesNotContain("gun_wood", FigureView.BuildHeldGun(Arsenal.Krieg.Id).Select(part => part.Texture));
        foreach (WeaponDefinition gun in Arsenal.Later)
        {
            Assert.Contains(gun.Id, FigureView.HeldGunIds);
            Assert.Contains(Sounds.All, preset => preset.Name == Sounds.GunShot(gun.Id));
        }

        Assert.Contains(Sounds.All, preset => preset.Name == Sounds.GunShot(Arsenal.LongacreQuiet.Id));
    }
}
