using SilverSight.Game;
using SilverSight.Game.Art;
using SilverSight.Game.Audio;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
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
        Assert.Equal(10, sim.Guards.All.Count);
        Assert.Equal(3, level.Figures.Count(one => one.Def.Guard?.Sword == true));
        Assert.Equal(2, sim.DroneGuns.Count);
        Assert.Equal(Enum.GetValues<Favour>().Order(), level.Def.Mission!.Favours!.Kinds.Order());
        Assert.Equal(2, level.Props.Count(prop => GameSim.IsLocker(prop.Def)));
    }

    [Fact]
    public void TheTank_GoesAllTheWayRound_ThroughNothing()
    {
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, Difficulty.SecretAgent);
        const float step = 1f / 60f;
        DroneGunDef tank = sim.Level.Def.Mission!.DroneGuns[1];
        int reached = 0;
        for (int i = 0; i < 60 * 70 && reached < tank.Round.Length; i++)
        {
            sim.Step(PlayerCommand.Idle, step);
            System.Numerics.Vector3 at = sim.DroneGunAt(1);
            Assert.DoesNotContain(sim.Level.Props, prop => at.X > prop.Def.Min.X - 0.5f && at.X < prop.Def.Max.X + 0.5f && at.Z > prop.Def.Min.Z - 0.5f && at.Z < prop.Def.Max.Z + 0.5f);
            reached += System.Numerics.Vector3.Distance(at, tank.Round[reached]) < 0.1f ? 1 : 0;
        }

        Assert.Equal(tank.Round.Length, reached);
        Assert.Equal(0, sim.DroneGuns[1].Shots);
    }

    [Fact]
    public void EveryGrapple_LandsOnAFloor_AndNobodyIsLeftWhereItLandsThem()
    {
        // Up by one line, and down by the other: each fired from where the player would really be standing.
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, Difficulty.SecretAgent);
        sim.Guards.Frozen = true;
        sim.DroneGuns[1].PulsedLeft = 1000f;
        const float step = 1f / 60f;
        sim.Player.Place(sim.Level, new System.Numerics.Vector3(-13.4f, 0f, -17f), 0f);
        foreach (GrappleDef line in sim.Level.Def.Mission!.Grapples)
        {
            sim.Step(PlayerCommand.Idle, step);
            System.Numerics.Vector3 to = System.Numerics.Vector3.Normalize(line.Hook - sim.Player.Eye);
            sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch }, step);
            sim.Step(PlayerCommand.Idle, step);
            Assert.Equal("GRAPPLE", sim.GrapplePrompt.Text);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, step);
            for (int i = 0; i < 300; i++)
            {
                sim.Step(PlayerCommand.Idle, step);
            }

            Assert.True(System.Numerics.Vector3.Distance(sim.Player.Position, line.Land) < 0.15f, $"{line.Id} left the player at {sim.Player.Position}.");
            Assert.True(sim.Player.Grounded);
        }
    }

    /// <summary>In from the dock, through both flooded passages by way of the air between them, out on the landing, and all the way back.</summary>
    [Fact]
    public void TheWater_IsSwumThereAndBack_OnABreathAStretch()
    {
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, Difficulty.SecretAgent);
        sim.Guards.Frozen = true;
        const float step = 1f / 60f;
        sim.Player.Place(sim.Level, new System.Numerics.Vector3(5f, 0f, 11f), MathF.PI);
        float least = GameSim.AirFullSeconds;

        void Swim(float x, float z, float eyeY, float metres = 0.5f)
        {
            System.Numerics.Vector3 to = new(x, eyeY, z);
            for (int i = 0; i < 60 * 25; i++)
            {
                System.Numerics.Vector3 way = to - sim.Player.Eye;
                if (new System.Numerics.Vector2(way.X, way.Z).Length() < metres)
                {
                    return;
                }

                way = System.Numerics.Vector3.Normalize(way);
                sim.Step(PlayerCommand.Idle with
                {
                    Move = System.Numerics.Vector2.UnitY,
                    LookYaw = MathF.IEEERemainder(MathF.Atan2(-way.X, -way.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = MathF.Asin(way.Y) - sim.Player.Pitch,
                }, step);
                least = MathF.Min(least, sim.BreathSeconds);
            }

            Assert.Fail($"Never came to ({x}, {z}): stopped at {sim.Player.Position} in {sim.Level.Rooms[sim.Player.Room].Def.Id}.");
        }

        void Breathe()
        {
            for (int i = 0; i < 60 * 5; i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Jump }, step);
            }

            Assert.Equal(GameSim.AirFullSeconds, sim.BreathSeconds);
        }

        void LeapOut(float x, float z)
        {
            sim.Step(PlayerCommand.Idle, step);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Jump, Move = System.Numerics.Vector2.UnitY }, step);
            Swim(x, z, 1.6f);
            Assert.True(sim.Player.Grounded && !sim.Player.Swimming, $"Still in the water at {sim.Player.Position}.");
        }

        const float deep = ProvingBay.PoolY + 1.2f;
        Swim(5f, 17.2f, deep);
        Swim(-20.9f, 17.2f, deep);
        Breathe();
        Swim(-48.8f, 17.2f, deep);
        Breathe();
        Swim(-51.3f, 17.2f, ProvingBay.WaterY, 0.4f);
        LeapOut(-54f, 17.2f);

        Swim(-48.8f, 17.2f, deep);
        Swim(-20.9f, 17.2f, deep);
        Breathe();
        Swim(5f, 17.2f, deep);
        Breathe();
        Swim(5f, 24f, ProvingBay.WaterY);
        Assert.True(sim.Player.Grounded);
        Assert.InRange(least, 20f, 32f);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void WhatActThreeDoes_IsHeard()
    {
        Assert.Contains(Sounds.FortressLoops, loop => loop.Name == Sounds.UnderWater);
        foreach (string sound in new[] { Sounds.BigSplash, Sounds.GoesUnder, Sounds.Gasp, Sounds.AirLow, Sounds.BodyDragged, Sounds.LockerShut, Sounds.SparrowComing, Sounds.EagleComing, Sounds.FavourRefused, Sounds.RadioVoice, Sounds.GrappleShot, Sounds.GrappleEnds })
        {
            Assert.Contains(Sounds.All, preset => preset.Name == sound);
        }

        Assert.Equal(Sounds.SparrowComing, SoundDirector.FavourTune(Favour.Lights));
        Assert.Equal(Sounds.EagleComing, SoundDirector.FavourTune(Favour.Smoke));
        Assert.Contains(Sounds.FortressLoops, loop => loop.Name == Sounds.TankHum);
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
