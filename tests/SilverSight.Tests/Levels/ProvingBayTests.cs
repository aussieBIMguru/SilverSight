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
        Assert.Equal(11, sim.Guards.All.Count);
        Assert.Equal(3, level.Figures.Count(one => one.Def.Guard?.Sword == true));
        Assert.Equal(2, sim.DroneGuns.Count);

        // All but the two that want a line to stop and somebody at a button, and the one that wants a switchboard: each is tried in the bay that has it.
        Assert.Equal(Enum.GetValues<Favour>().Order(), level.Def.Mission!.Favours!.Kinds.Concat([Favour.Line, Favour.DeadAlarms, Favour.Switchboard]).Order());
        Assert.Contains(Favour.Switchboard, WiringBay.Build(out _).Mission!.Favours!.Kinds);
        Assert.Superset(new HashSet<Favour> { Favour.Line, Favour.DeadAlarms }, BeltsBay.Build(out _).Mission!.Favours!.Kinds.ToHashSet());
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

    /// <summary>Walks somewhere in a straight line, and fails if any guard so much as turns his head on the way.</summary>
    private static void WalkUnnoticed(GameSim sim, float x, float z, CommandButtons buttons)
    {
        for (int i = 0; i < 60 * 30; i++)
        {
            System.Numerics.Vector2 way = new(x - sim.Player.Position.X, z - sim.Player.Position.Z);
            if (way.Length() < 0.3f)
            {
                return;
            }

            sim.Step(PlayerCommand.Idle with { Move = System.Numerics.Vector2.UnitY, LookYaw = MathF.IEEERemainder(MathF.Atan2(-way.X, -way.Y) - sim.Player.Yaw, MathF.Tau), Buttons = buttons }, 1f / 60f);
            NobodyHasNoticed(sim);
        }

        Assert.Fail($"Never came to ({x}, {z}): stopped at {sim.Player.Position}.");
    }

    private static void NobodyHasNoticed(GameSim sim)
    {
        foreach (SilverSight.Sim.Actors.GuardState guard in sim.Guards.All)
        {
            Assert.True(
                guard.Mind is SilverSight.Sim.Actors.GuardMind.Post or SilverSight.Sim.Actors.GuardMind.Patrol,
                $"{sim.Level.Figures[guard.Figure].Def.Id} is at {guard.Mind}, notice {guard.Notice:0.00}, with the player at {sim.Player.Position}, darkness {sim.Guards.PlayerDarkness:0.00}.");
        }
    }

    /// <summary>Gavin, 1 Jan 2027: could not listen to anybody for being seen across the room, and by two more on the way there.</summary>
    [Theory]
    [InlineData("Agent", false)]
    [InlineData("SecretAgent", false)]
    [InlineData("CovertAgent", false)]
    [InlineData("CovertAgent", true)]
    public void TheManWorthHearing_IsHeardOut_WithNobodyTheWiser(string difficulty, bool crouched)
    {
        Difficulty played = difficulty switch { "Agent" => Difficulty.Agent, "SecretAgent" => Difficulty.SecretAgent, _ => Difficulty.CovertAgent };
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, played);
        CommandButtons quietly = crouched ? CommandButtons.Crouch : CommandButtons.Walk;
        WalkUnnoticed(sim, 2f, 4f, CommandButtons.None);
        WalkUnnoticed(sim, -10f, 4f, CommandButtons.None);
        WalkUnnoticed(sim, -16.2f, 4f, quietly);

        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf("long_ear") + 1 }, 1f / 60f);
        int talker = Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == "talk.talker");
        for (int i = 0; i < 60 * 30 && !sim.HasHeard("talk.talker"); i++)
        {
            System.Numerics.Vector3 to = System.Numerics.Vector3.Normalize(sim.Figures.States[talker].Position + System.Numerics.Vector3.UnitY * 1.25f - sim.Player.Eye);
            sim.Step(PlayerCommand.Idle with
            {
                LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch,
                Buttons = CommandButtons.Fire | quietly,
            }, 1f / 60f);
            NobodyHasNoticed(sim);
        }

        Assert.True(sim.HasHeard("talk.talker"));
    }

    [Fact]
    public void TheWayToTheYardAndTheElectronics_IsOutOfSightOfTheFarDeck()
    {
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, Difficulty.CovertAgent);
        foreach (SilverSight.Sim.Actors.GuardState guard in sim.Guards.All.Where(guard => sim.Level.Figures[guard.Figure].Def.Id is "helmet.2" or "helmet.3"))
        {
            SilverSight.Sim.Actors.FigureState man = sim.Figures.States[guard.Figure];
            System.Numerics.Vector3 eye = man.Position + System.Numerics.Vector3.UnitY * 1.62f;
            for (float x = 0.5f; x <= 7f; x += 0.5f)
            {
                for (float z = -4.6f; z <= -0.8f; z += 0.4f)
                {
                    Assert.False(sim.Level.HasClearSight(sim.State, eye, new System.Numerics.Vector3(x, 1.65f, z), man.Room), $"Seen at ({x}, {z}).");
                }
            }
        }
    }

    /// <summary>The bay was so bright of itself that a guard saw as well with every lamp out.</summary>
    [Theory]
    [InlineData("swords", 14f, 6f)]
    [InlineData("deck.near", 5f, -3f)]
    [InlineData("electronics", 15f, -13f)]
    [InlineData("yard", -5f, -5f)]
    [InlineData("talk", -28f, 4f)]
    public void WithItsLampsOut_ARoomWithGuardsInIt_IsDark(string room, float x, float z)
    {
        GameSim sim = Bays.NewSim(Build(out _), ProvingBay.Bay, Difficulty.SecretAgent);
        sim.Guards.Frozen = true;
        sim.Player.Place(sim.Level, new System.Numerics.Vector3(x, 0f, z), 0f);
        Assert.Equal(room, sim.Level.Rooms[sim.Player.Room].Def.Id);
        System.Numerics.Vector3 chest = new(x, 1.1f, z);
        float Light() => System.Numerics.Vector3.Dot(LightSampler.ForCharacter(sim.Level, sim.State, chest, sim.Player.Room, out _), System.Numerics.Vector3.One) / 3f;
        SilverSight.Sim.Actors.GuardTuning tuning = SilverSight.Sim.Actors.GuardTuning.Default;
        float lit = Light();
        Assert.True(lit >= tuning.LitAbove - 0.05f, $"Only {lit:0.00} with the lamps on.");
        for (int i = 0; i < sim.Level.Lamps.Count; i++)
        {
            sim.BreakLamp(i);
        }

        Assert.True(Light() <= tuning.DarkBelow, $"Still {Light():0.00} with the lamps out.");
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
        foreach (string sound in new[] { Sounds.BigSplash, Sounds.GoesUnder, Sounds.Gasp, Sounds.AirLow, Sounds.BodyDragged, Sounds.LockerShut, Sounds.SparrowComing, Sounds.EagleComing, Sounds.FavourRefused, Sounds.RadioVoice, Sounds.GrappleShot, Sounds.GrappleEnds, Sounds.LineStops, Sounds.LineStarts, Sounds.MachineJams, Sounds.DeadButton })
        {
            Assert.Contains(Sounds.All, preset => preset.Name == sound);
        }

        Assert.Contains(Sounds.FortressLoops, loop => loop.Name == Sounds.BeltRuns);
        Assert.Equal((1f, 0f, 0f), (SoundDirector.BeltShare(0f), SoundDirector.BeltShare(SoundDirector.BeltHeardMetres), SoundDirector.BeltShare(float.PositiveInfinity)));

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
