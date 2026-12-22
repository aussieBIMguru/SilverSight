using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Weapons;

/// <summary>Shots as rays: what they strike, zone damage, hats, marks, lamps and spread.</summary>
public sealed class ShotTests
{
    private const float Step = 1f / 60f;

    /// <summary>A pistol that shoots exactly where it points, so a test can pick its target.</summary>
    private static readonly WeaponDefinition TrueGun = Arsenal.Wren9 with
    {
        BaseSpreadDegrees = 0f, MoveSpreadDegrees = 0f, SpreadPerShotDegrees = 0f, MagazineSize = 50,
    };

    private static readonly Vector3 PlayerSpot = new(5f, 0f, 8f);
    private static readonly Vector3 FigureSpot = new(5f, 0f, 3f);

    /// <summary>A room with a guard 5 m in front of the player, facing him.</summary>
    private static GameSim WithGuard(string outfit = "guard", Action<LevelBuilder>? extras = null, WeaponDefinition? gun = null)
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Figure("guard", "room", FigureSpot, 180f, "idle", outfit);
            extras?.Invoke(b);
        });
        GameSim sim = new(level, PlayerSpot, 0f, loadout: [gun ?? TrueGun]);
        Settle(sim, 0.5f);
        return sim;
    }

    private static void Settle(GameSim sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds / Step); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    /// <summary>Tilts the view to a height on the figure's centre line, fires once, and returns the hit event (if any).</summary>
    private static SimEvent? ShootAtHeight(GameSim sim, float height)
    {
        float wanted = MathF.Atan2(height - sim.Player.Eye.Y, PlayerSpot.Z - FigureSpot.Z);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, wanted - sim.Player.Pitch, CommandButtons.None), Step);
        sim.Events.Clear();
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);
        SimEvent? hit = sim.Events.Where(e => e.Kind == SimEventKind.BulletHit).Cast<SimEvent?>().FirstOrDefault();
        Settle(sim, 0.4f);
        return hit;
    }

    [Fact]
    public void Shot_AtAWall_ReportsWhereAndWhatItHit()
    {
        GameSim sim = new(TestLevels.OneRoom(), PlayerSpot, 0f, loadout: [TrueGun]);
        Settle(sim, 0.5f);

        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);

        SimEvent fired = Assert.Single(sim.Events, e => e.Kind == SimEventKind.ShotFired);
        SimEvent hit = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.Equal(TrueGun.NoiseMetres, fired.Amount);
        Assert.Equal(0f, hit.Position.Z, 3);
        Assert.Equal(Vector3.UnitZ, hit.Direction);
        Assert.Equal(-1, hit.Subject);
        Assert.Equal((int)SurfaceKind.Metal, hit.Detail);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.Flash);
    }

    [Theory]
    [InlineData(1.66f, HitZone.Head, 100f)]
    [InlineData(1.3f, HitZone.Torso, 25f)]
    [InlineData(0.5f, HitZone.Limb, 0f)]
    public void Shot_DamagesByZone(float height, HitZone zone, float expectedDamage)
    {
        // Legs are either side of the centre line, so a shot down the middle at knee height passes between them.
        GameSim sim = WithGuard("guard_bare");

        SimEvent? hit = ShootAtHeight(sim, height);

        if (zone == HitZone.Limb)
        {
            Assert.True(hit is null || hit.Value.Subject == -1);
            Assert.Equal(Figures.FullHealth, sim.Figures.States[0].Health);
            return;
        }

        Assert.NotNull(hit);
        Assert.Equal(0, hit.Value.Subject);
        Assert.Equal((int)SurfaceKind.Flesh, hit.Value.Detail);
        Assert.Equal(Figures.FullHealth - expectedDamage, sim.Figures.States[0].Health, 2);
    }

    [Fact]
    public void LimbShot_DoesHalfDamage()
    {
        GameSim sim = WithGuard("guard_bare");

        // Turn a touch so the shot runs at one of his legs. He faces us, so his left leg is on our right.
        float legX = FigureSpot.X - Skeleton.Human[BodyPart.UpperLegLeft].Joint.X;
        float yaw = MathF.Atan2(-(legX - PlayerSpot.X), PlayerSpot.Z - FigureSpot.Z);
        sim.Step(new PlayerCommand(Vector2.Zero, yaw, 0f, CommandButtons.None), Step);
        ShootAtHeight(sim, 0.6f);

        Assert.Equal(Figures.FullHealth - 12.5f, sim.Figures.States[0].Health, 2);
    }

    [Fact]
    public void FourBodyShots_OrOneHeadShot_PutAGuardDown()
    {
        GameSim body = WithGuard("guard_bare");
        for (int i = 0; i < 3; i++)
        {
            ShootAtHeight(body, 1.3f);
            Assert.False(body.Figures.States[0].IsDown);
        }

        ShootAtHeight(body, 1.3f);
        Assert.True(body.Figures.States[0].IsDown);
        Assert.Contains(body.Events, e => e.Kind == SimEventKind.FigureDown);

        GameSim head = WithGuard("guard_bare");
        ShootAtHeight(head, 1.66f);
        Assert.True(head.Figures.States[0].IsDown);
    }

    [Fact]
    public void OneHeadShot_FromTheSilencedPistol_PutsAGuardDown()
    {
        // Play-test, R9: "headshots should be a 1h kill, silenced shots theyre 2 hits". Its round does 22,
        // so four times that fell short of his 100.
        WeaponDefinition silenced = Arsenal.HaldenS with { BaseSpreadDegrees = 0f, MoveSpreadDegrees = 0f, SpreadPerShotDegrees = 0f };
        GameSim sim = WithGuard("guard_bare", gun: silenced);

        ShootAtHeight(sim, 1.66f);

        Assert.True(sim.Figures.States[0].IsDown);
    }

    [Fact]
    public void OneShotgunPellet_InTheHead_AtLongRange_DoesNotKill()
    {
        GameSim sim = WithGuard("guard_bare");
        FigureState guard = sim.Figures.States[0];
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        sim.Figures.PlaceParts(0, sim.Seconds, parts);
        Vector3 from = new(FigureSpot.X, 1.66f, FigureSpot.Z + 3f);
        Assert.True(HitZones.RayCast(Skeleton.Human, parts, from, -Vector3.UnitZ, 10f, false, out BodyHit hit));
        Assert.Equal(BodyPart.Head, hit.Part);

        // A pellet that has lost most of its sting: four times 5 is 20, not a kill.
        FigureHit result = sim.Figures.ApplyHit(0, hit, 5f, -Vector3.UnitZ, from - Vector3.UnitZ * hit.Distance, sim.Seconds, sim.Events, headKills: false);

        Assert.False(result.WentDown);
        Assert.Equal(Figures.FullHealth - 20f, guard.Health, 2);

        // The same round as a single bullet kills.
        result = sim.Figures.ApplyHit(0, hit, 5f, -Vector3.UnitZ, from - Vector3.UnitZ * hit.Distance, sim.Seconds, sim.Events);
        Assert.True(result.WentDown);
    }

    [Fact]
    public void HatShot_KnocksTheHatOff_AndHurtsNobody()
    {
        GameSim sim = WithGuard();
        FigureState guard = sim.Figures.States[0];
        Assert.True(guard.HatOn);

        // The hat sits from about 1.73 to 1.83 m.
        ShootAtHeight(sim, 1.79f);

        Assert.False(guard.HatOn);
        Assert.True(guard.HatLoose);
        Assert.Equal(Figures.FullHealth, guard.Health);
        Assert.Empty(guard.Marks);

        // It flies off, falls and comes to rest on the floor, inside the room.
        Settle(sim, 3f);
        Assert.InRange(guard.HatPosition.Y, 0f, 0.1f);
        Assert.True(sim.Level.Rooms[0].ContainsPlan(new Vector2(guard.HatPosition.X, guard.HatPosition.Z)));

        // The same shot now passes over his head.
        SimEvent? second = ShootAtHeight(sim, 1.82f);
        Assert.True(second is null || second.Value.Subject == -1);
    }

    [Fact]
    public void Hits_LeaveMarksOnTheBodyPart_UpToALimit()
    {
        GameSim sim = WithGuard("guard_bare", gun: TrueGun with { Damage = 1f });

        for (int i = 0; i < FigureState.MaxMarks + 3; i++)
        {
            ShootAtHeight(sim, 1.2f + i * 0.02f);
        }

        FigureState guard = sim.Figures.States[0];
        Assert.Equal(FigureState.MaxMarks, guard.Marks.Count);
        Assert.All(guard.Marks, mark => Assert.Equal(BodyPart.Torso, mark.Part));

        // He faces us, so the marks are on his front (−Z in his own space).
        Assert.All(guard.Marks, mark => Assert.Equal(-1f, mark.LocalNormal.Z));
    }

    [Fact]
    public void NearestThingWins_ACrateInFrontShieldsTheGuard()
    {
        GameSim sim = WithGuard("guard_bare", b => b.Prop("crate", "room", new Vector3(4f, 0f, 5f), new Vector3(6f, 2f, 6f), "crate_wood"));

        SimEvent? hit = ShootAtHeight(sim, 1.3f);

        Assert.NotNull(hit);
        Assert.Equal(-1, hit.Value.Subject);
        Assert.Equal((int)SurfaceKind.Wood, hit.Value.Detail);
        Assert.Equal(6f, hit.Value.Position.Z, 3);
        Assert.Equal(Figures.FullHealth, sim.Figures.States[0].Health);
    }

    [Fact]
    public void DownedFigure_LiesLow_AndCanStillBeHitWhereItLies()
    {
        GameSim sim = WithGuard("guard_bare");
        ShootAtHeight(sim, 1.66f);
        Settle(sim, 1f);

        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        sim.Figures.PlaceParts(0, sim.Seconds, parts);

        Assert.True(parts[(int)BodyPart.Head].Translation.Y < 0.5f);

        // A chest-high shot now goes over him and hits the far wall.
        SimEvent? over = ShootAtHeight(sim, 1.3f);
        Assert.Equal(-1, over!.Value.Subject);
    }

    [Fact]
    public void ShootingALamp_PutsItOut()
    {
        Level level = TestLevels.OneRoom(b => b.Lamp("lamp", "room", new Vector3(5f, 2.85f, 3f), Vector3.One, 8f));
        GameSim sim = new(level, PlayerSpot, 0f, loadout: [TrueGun]);
        Settle(sim, 0.5f);

        // Aim at the ceiling just above the lamp.
        float pitch = MathF.Atan2(3f - sim.Player.Eye.Y, 5f);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, pitch, CommandButtons.None), Step);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);

        Assert.False(sim.State.LampLit[0]);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.LampBroken);
    }

    [Fact]
    public void Spread_KeepsShotsInsideItsCone_AndIsTheSameEveryRun()
    {
        static List<Vector3> Burst()
        {
            GameSim sim = new(TestLevels.OneRoom(change: r => r with { CeilingY = 9f }), new Vector3(5f, 0f, 9f), 0f, loadout: [Arsenal.KoltVarga74]);
            Settle(sim, 0.6f);
            for (int i = 0; i < 120; i++)
            {
                sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0f, CommandButtons.Fire), Step);
            }

            return [.. sim.Events.Where(e => e.Kind == SimEventKind.ShotFired).Select(e => e.Direction)];
        }

        List<Vector3> shots = Burst();
        float widest = Arsenal.KoltVarga74.BaseSpreadDegrees + Arsenal.KoltVarga74.MaxBloomDegrees;

        Assert.InRange(shots.Count, 18, 21);
        Assert.All(shots, d => Assert.True(MathF.Acos(Math.Clamp(Vector3.Dot(d, -Vector3.UnitZ), -1f, 1f)) * 180f / MathF.PI <= widest + 0.01f));
        Assert.True(shots.Select(d => d.X).Distinct().Count() > 10, "the shots should scatter");

        // First shot tight, later shots wider on average.
        float AngleOf(Vector3 d) => MathF.Acos(Math.Clamp(Vector3.Dot(d, -Vector3.UnitZ), -1f, 1f));
        Assert.True(shots.Skip(8).Average(AngleOf) > AngleOf(shots[0]));
        Assert.Equal(shots, Burst());
    }
}
