using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.TextureGen;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Levels;

/// <summary>The armoury's test bay (R40), and that everything in it can be drawn and heard.</summary>
public sealed class ArmouryBayTests
{
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(ArmouryBay.Bay, RigTime.Day, -1, problems);
    }

    [Fact]
    public void TheBay_HasNoTrouble_AndGivesEverythingActTwoAdds()
    {
        Level level = Build(out List<string> problems);
        Assert.Empty(problems);
        GameSim sim = Bays.NewSim(level, ArmouryBay.Bay, Difficulty.SecretAgent);
        Assert.Equal(Arsenal.ActTwo.Select(weapon => weapon.Id), sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.Equal(6, sim.Guards.All.Count(guard => guard.Mind != GuardMind.Reserve));
        Assert.Equal(2, sim.People.All.Count);
    }

    [Fact]
    public void TheButton_SpringsTheWindowsAgainAndAgain_UntilThereIsNobodyLeft()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSimAt(level, ArmouryBay.Bay, Difficulty.Agent, new Vector3(17.2f, 0f, 7.2f), MathF.PI);
        for (int time = 1; time <= ArmouryBay.Times; time++)
        {
            sim.Step(Use, Step);
            Assert.Equal(time, sim.BreachesSprung);
            Run(sim, 2.6f);
            Assert.Equal(time * ArmouryBay.MenATime, sim.Guards.All.Count(guard => guard.Wave > 0 && !sim.Figures.States[guard.Figure].Absent));

            // Out of the way for the next, and the player kept alive to press again.
            foreach (GuardState guard in sim.Guards.All)
            {
                sim.Figures.Hurt(guard.Figure, guard.Mind == GuardMind.Reserve ? 0f : 1000f, sim.Seconds, sim.Events);
            }

            sim.Vitals.Heal(100f);
            Run(sim, 0.5f);
        }

        sim.Messages.Clear();
        sim.Step(Use, Step);
        Assert.Contains("NOBODY LEFT TO COME", sim.Messages);
        Assert.Equal(ArmouryBay.Times, sim.BreachesSprung);
    }

    [Fact]
    public void EverythingNew_HasAModelOfItsOwn_AndPaintedTextures()
    {
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];
        int first = GunModels.Build(Arsenal.Wren9.Id).Parts.Sum(part => part.Builder.TriangleCount);
        foreach (WeaponDefinition weapon in Arsenal.ActTwo.Append(Arsenal.Crimson8Quiet).Append(Arsenal.SuitcaseGun).Append(Arsenal.Launcher))
        {
            GunModel model = GunModels.Build(weapon.Id);
            int triangles = model.Parts.Sum(part => part.Builder.TriangleCount);
            Assert.NotEqual(first, triangles);
            Assert.InRange(triangles, 60, weapon.Rocket ? 600 : 320);
            Assert.All(model.Parts, part => Assert.Contains(part.Texture, painted));
            Assert.Contains(weapon.Id, PickupView.ModelIds);
            if (weapon is { Kind: WeaponKind.Gun, Rocket: false })
            {
                Assert.Contains(Sounds.All, preset => preset.Name == Sounds.GunShot(weapon.Id));
            }
        }

        Assert.True(GunModels.Build("crimson8_s").Muzzle.Z < GunModels.Build("crimson8").Muzzle.Z - 0.1f, "the silencer shows");
    }

    /// <summary>QUARRY's launcher lay in its store as a pistol, and was carried without being seen (Gavin, 28 Dec 2026).</summary>
    [Fact]
    public void EveryWeaponToBeFoundInALevel_IsDrawnAsItself_LyingThereAndInTheHand()
    {
        HashSet<string> inHand = [.. WeaponView.Drawn.Select(weapon => weapon.Id)];
        string[] bays = [Barracks.Bay, Caves.Bay, Siege.Bay, Streets.Bay, Raid.Bay, Chambers.Bay, Subway.Bay, Trial.Bay, Quarry.Bay, Mansion.Bay, Underworks.Bay, Airport.Bay, SilverSight.Sim.Levels.Plane.Bay, Retreat.Bay, Escape.Bay, Fortress.Bay, Surface.Bay, Haven.Bay, Rescue.Bay, Carrier.Bay, Factory.Bay, Command.Bay];
        foreach (string bay in bays)
        {
            foreach (string id in Bays.BuildRig(bay, RigTime.Day, -1, []).Def.Items.Select(item => item.Weapon).OfType<string>().Distinct())
            {
                Assert.True(PickupView.ModelIds.Contains(id), $"{bay}: {id} lies there as something else.");
                Assert.True(inHand.Contains(id), $"{bay}: {id} is not seen in the hand.");
            }
        }
    }

    [Fact]
    public void AChangeOfForm_IsOutOfSightAsItTurns_AndBackAtTheEnd()
    {
        float turns = PlayerWeapons.ChangeTurnsSeconds / PlayerWeapons.ChangeSeconds;
        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Changing, 0f, 0.2f));
        Assert.Equal(0f, WeaponView.RaisedAmount(WeaponPhase.Changing, turns, 0.2f), 3);
        Assert.Equal(1f, WeaponView.RaisedAmount(WeaponPhase.Changing, 1f, 0.2f), 3);
    }
}
