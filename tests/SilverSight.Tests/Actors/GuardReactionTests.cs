using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Actors;

/// <summary>What a hit does to a guard (R5 P2): which reaction or fall follows which hit, and the dropped gun.</summary>
public sealed class GuardReactionTests
{
    private const float Step = 1f / 60f;
    private const float Rifle = 26f, Sniper = 90f;
    private static readonly GuardDef Dummy = new(GuardKind.Soldier, Dummy: true);

    /// <summary>The way a shot travels when fired at the guard's front: he faces south (+Z), so it goes north.</summary>
    private static readonly Vector3 FromFront = -Vector3.UnitZ;
    private static readonly Vector3 FromBehind = Vector3.UnitZ;
    private static readonly Vector3 FromSide = Vector3.UnitX;

    /// <summary>One dummy guard in the middle of a 10 m room, facing south, with the player out of the way.</summary>
    private static GameSim WithGuard(GuardTuning? tuning = null, Vector3? at = null, Action<LevelBuilder>? extras = null)
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Guard("g", "room", at ?? new Vector3(5f, 0f, 5f), 180f, Dummy);
            extras?.Invoke(b);
        });
        GameSim sim = new(level, new Vector3(9.3f, 0f, 9.3f), 0f, guardTuning: tuning);
        Run(sim, 0.2f);
        return sim;
    }

    private static void Run(GameSim sim, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Events.Clear();
        }
    }

    /// <summary>
    /// Lands a round on a chosen part, as the sim does after tracing a shot. <paramref name="kills"/> leaves
    /// him a sliver of health first, so an ordinary round is the one that finishes him.
    /// </summary>
    private static void Shoot(
        GameSim sim, BodyPart part, Vector3 direction, float damage = Rifle, float localY = 0.3f, int guard = 0, bool kills = false)
    {
        HitZone zone = HitZones.ZoneOf(part);
        FigureState body = sim.Figures.States[sim.Guards.All[guard].Figure];
        if (kills)
        {
            body.Health = 1f;
        }

        Vector3 from = body.Position - direction * 6f + Vector3.UnitY * 1.5f;
        BodyHit hit = new(part, 6f, new Vector3(0f, localY, 0f), -Vector3.UnitZ);
        FigureHit result = sim.Figures.ApplyHit(sim.Guards.All[guard].Figure, hit, damage, direction, body.Position + Vector3.UnitY, sim.Seconds, sim.Events);
        sim.Guards.OnShot(sim.Guards.All[guard].Figure, result with { Zone = zone }, part, hit.LocalPoint, direction, from, damage, sim.Events);
    }

    private static string Clip(GameSim sim, int guard = 0) => sim.Figures.States[sim.Guards.All[guard].Figure].ClipName;

    [Theory]
    [InlineData(BodyPart.Torso, 0.35f, "react_chest")]
    [InlineData(BodyPart.Torso, 0.08f, "react_stomach")]
    [InlineData(BodyPart.Pelvis, 0f, "react_stomach")]
    [InlineData(BodyPart.UpperArmLeft, -0.1f, "react_offarm")]
    [InlineData(BodyPart.HandLeft, -0.05f, "react_offarm")]
    [InlineData(BodyPart.LowerArmRight, -0.1f, "react_gunarm")]
    [InlineData(BodyPart.HandRight, -0.05f, "react_gunarm")]
    [InlineData(BodyPart.UpperLegRight, -0.2f, "react_leg_right")]
    [InlineData(BodyPart.FootLeft, -0.02f, "react_leg_left")]
    [InlineData(BodyPart.Hat, 0.05f, "react_hat")]
    public void AHitFromTheFront_BringsTheReactionForThatPart(BodyPart part, float localY, string expected)
    {
        GameSim sim = WithGuard(GuardTuning.Default with { DropGunChance = 0f });

        Shoot(sim, part, FromFront, localY: localY);

        Assert.StartsWith(expected, Clip(sim));
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.FigureFlinched && e.Subject == 0);
    }

    [Fact]
    public void AHitInTheBack_ArchesHim_AndAHeavyRound_SpinsOrThrowsHim()
    {
        GameSim behind = WithGuard();
        Shoot(behind, BodyPart.Torso, FromBehind);
        Assert.StartsWith("react_behind", Clip(behind));

        // 90 to a leg is 45 after the limb's half: he lives, but it is a big hit whatever it struck.
        GameSim heavy = WithGuard();
        Shoot(heavy, BodyPart.UpperLegLeft, FromFront, Sniper);
        Assert.False(heavy.Figures.States[0].IsDown);
        Assert.StartsWith("react_big", Clip(heavy));
    }

    [Fact]
    public void AReaction_LastsItsTime_ThenHeStandsAgain()
    {
        GameSim sim = WithGuard();
        Shoot(sim, BodyPart.Torso, FromFront, localY: 0.08f);
        Assert.InRange(sim.Guards.All[0].ReactionLeft, 0.85f, 0.95f);

        Run(sim, 0.8f);
        Assert.StartsWith("react_stomach", Clip(sim));
        Run(sim, 0.3f);
        Assert.Equal("idle", Clip(sim));
        Assert.Equal(0f, MathF.Max(0f, sim.Guards.All[0].ReactionLeft));
    }

    [Fact]
    public void AutomaticFire_CannotFreezeHim_ButABiggerHitAlwaysInterrupts()
    {
        GameSim sim = WithGuard(GuardTuning.Default with { DropGunChance = 0f });
        Shoot(sim, BodyPart.Torso, FromFront, 5f);
        string first = Clip(sim);
        Run(sim, 0.2f);
        double played = sim.Figures.States[0].ClipTime;

        // A second small hit a fifth of a second later doesn't restart it.
        sim.Events.Clear();
        Shoot(sim, BodyPart.UpperArmLeft, FromFront, 5f);
        Assert.Equal(first, Clip(sim));
        Assert.True(sim.Figures.States[0].ClipTime >= played);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.FigureFlinched);

        // A stomach hit is heavier: it takes over at once.
        Shoot(sim, BodyPart.Torso, FromFront, 5f, localY: 0.05f);
        Assert.StartsWith("react_stomach", Clip(sim));

        // Once the lock has run out a small one can start again, and it isn't the same version twice running.
        Run(sim, 1.2f);
        Shoot(sim, BodyPart.Torso, FromFront, 5f);
        string again = Clip(sim);
        Assert.StartsWith("react_chest", again);
        Run(sim, 1.2f);
        Shoot(sim, BodyPart.Torso, FromFront, 5f);
        Assert.StartsWith("react_chest", Clip(sim));
        Assert.NotEqual(again, Clip(sim));
    }

    [Fact]
    public void AHit_KnocksHimAwayFromTheShot()
    {
        GameSim sim = WithGuard();
        Vector3 before = sim.Figures.States[0].Position;

        Shoot(sim, BodyPart.Torso, FromSide);
        Run(sim, 0.5f);

        Vector3 moved = sim.Figures.States[0].Position - before;
        Assert.InRange(moved.X, sim.Guards.Tuning.KnockMetres * 0.8f, sim.Guards.Tuning.KnockMetres * 1.2f);
        Assert.Equal(0f, moved.Z, 2);
    }

    [Fact]
    public void ALegHit_PutsHimOnOneKnee_ThenHeGetsUpAndLimps()
    {
        GameSim sim = WithGuard();
        Shoot(sim, BodyPart.LowerLegLeft, FromFront);
        Run(sim, 1f);

        Assert.Equal("knee_left", Clip(sim));
        Assert.True(sim.Guards.All[0].KneeLeft > 2.5f);

        // Sent somewhere while on his knee, he stays put until he is up.
        sim.Guards.GoTo(0, new Vector3(5f, 0f, 1f), sim.Guards.Tuning.WalkSpeed);
        Run(sim, 1f);
        Assert.Equal(0f, sim.Guards.All[0].Speed);

        Run(sim, 3f);
        Assert.Equal("guard_limp", Clip(sim));
        Assert.True(sim.Guards.All[0].Limping);
    }

    [Fact]
    public void AShotGunHand_CanMakeHimDropTheGun_WhichLandsAMetreOrTwoOff_AndStaysThere()
    {
        GameSim sim = WithGuard(GuardTuning.Default with { DropGunChance = 1f });
        Assert.Equal("kolt_varga_74", sim.Figures.States[0].Gun);

        Shoot(sim, BodyPart.HandRight, FromFront);

        Assert.Null(sim.Figures.States[0].Gun);
        Assert.False(sim.Guards.All[0].Armed);
        LooseGun gun = Assert.Single(sim.Guards.LooseGuns.ToArray());
        Assert.True(gun.There);
        Assert.Equal("kolt_varga_74", gun.GunId);
        float away = Vector2.Distance(new Vector2(gun.Position.X, gun.Position.Z), new Vector2(5f, 5f));
        Assert.InRange(away, 0.95f, 2.05f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GunDropped);

        Run(sim, 5f);
        Assert.Equal(gun, sim.Guards.LooseGuns[0]);

        // Never with the chance at nothing.
        GameSim keeps = WithGuard(GuardTuning.Default with { DropGunChance = 0f });
        Shoot(keeps, BodyPart.HandRight, FromFront);
        Assert.True(keeps.Guards.All[0].Armed);
    }

    [Fact]
    public void ThePlayer_WalkingOverADroppedGun_TakesItsRounds()
    {
        GameSim sim = WithGuard(GuardTuning.Default with { DropGunChance = 1f }, at: new Vector3(8f, 0f, 8f));
        Shoot(sim, BodyPart.HandRight, new Vector3(1f, 0f, 1f) / MathF.Sqrt(2f));
        LooseGun gun = sim.Guards.LooseGuns[0];
        int rifle = 2;
        int before = sim.Weapons.Slots[rifle].Reserve;

        // The gun was knocked towards the corner the player stands in; walk onto it.
        GameSim onIt = sim;
        Vector3 to = gun.Position - onIt.Player.Position;
        float yaw = MathF.Atan2(-to.X, -to.Z);
        onIt.Step(new PlayerCommand(Vector2.Zero, yaw - onIt.Player.Yaw, 0f, CommandButtons.None), Step);
        bool taken = false;
        for (int i = 0; i < 240 && !taken; i++)
        {
            onIt.Step(new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None), Step);
            taken = onIt.Events.Any(e => e.Kind == SimEventKind.GunPickedUp);
        }

        Assert.True(taken, "walking onto the gun should pick it up");
        Assert.False(sim.Guards.LooseGuns[0].There);
        Assert.Equal(before + 30, sim.Weapons.Slots[rifle].Reserve);
        Assert.Contains(sim.Messages, m => m.Contains("ROUNDS", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(BodyPart.Head, 0f, 0f, -1f, "death_head,death_back,death_spin")]
    [InlineData(BodyPart.Torso, 0.35f, 0f, -1f, "death_back,death_crumple,death_radio,death_spin")]
    [InlineData(BodyPart.Torso, 0.05f, 0f, -1f, "death_fold,death_crumple,death_radio,death_knees")]
    [InlineData(BodyPart.Torso, 0.35f, 0f, 1f, "death_front,death_knees,death_crumple")]
    [InlineData(BodyPart.Torso, 0.35f, 1f, 0f, "death_spin,death_crumple,death_fold")]
    public void TheFall_IsPickedByWhereAndFromWhichSideHeWasHit(BodyPart part, float localY, float x, float z, string allowed)
    {
        // Several seeds, so each list is sampled more than once.
        for (uint seed = 1; seed <= 6; seed++)
        {
            Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(5f, 0f, 5f), 180f, Dummy));
            GameSim sim = new(level, new Vector3(9.3f, 0f, 9.3f), 0f, seed: seed);
            Run(sim, 0.2f);

            Shoot(sim, part, new Vector3(x, 0f, z), localY: localY, kills: true);

            Assert.True(sim.Figures.States[0].IsDown);
            Assert.Contains(Clip(sim), allowed.Split(','));
        }
    }

    [Fact]
    public void AHeavyRound_ThrowsHimOffHisFeet_WhereThereIsRoom_AndNotThroughAWall()
    {
        int thrown = 0;
        for (uint seed = 1; seed <= 8; seed++)
        {
            Level level = TestLevels.OneRoom(b => b.Guard("g", "room", new Vector3(5f, 0f, 5f), 180f, Dummy));
            GameSim open = new(level, new Vector3(9.3f, 0f, 9.3f), 0f, seed: seed);
            Run(open, 0.2f);
            Shoot(open, BodyPart.Torso, FromFront, Sniper, kills: true);
            Assert.Contains(Clip(open), new[] { "death_thrown", "death_spin", "death_back" });
            thrown += Clip(open) == "death_thrown" ? 1 : 0;
        }

        Assert.InRange(thrown, 3, 7);

        // A metre and a half from the wall behind him: nothing that needs more room than that.
        GameSim cramped = WithGuard(at: new Vector3(5f, 0f, 1.4f));
        Shoot(cramped, BodyPart.Torso, FromFront, Sniper, kills: true);
        Assert.Equal(0f, ReactionClips.RoomBehind(Poses.Find(Clip(cramped))));
    }

    [Fact]
    public void WithAWallRightBehindHim_HeSlidesDownIt()
    {
        GameSim sim = WithGuard(at: new Vector3(5f, 0f, 0.45f));

        Shoot(sim, BodyPart.Torso, FromFront, kills: true);

        Assert.Equal("death_wall", Clip(sim));
    }

    [Fact]
    public void TwoGuardsKilledAlike_DoNotFallAlike()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            for (int i = 0; i < 6; i++)
            {
                b.Guard($"g{i}", "room", new Vector3(1.5f + i * 1.4f, 0f, 5f), 180f, Dummy);
            }
        });
        GameSim sim = new(level, new Vector3(9.3f, 0f, 9.3f), 0f);
        Run(sim, 0.2f);

        string last = string.Empty;
        for (int i = 0; i < 6; i++)
        {
            Shoot(sim, BodyPart.Torso, FromFront, guard: i, kills: true);
            Assert.NotEqual(last, Clip(sim, i));
            last = Clip(sim, i);
        }
    }

    [Fact]
    public void AGuardWhoFalls_LetsGoOfHisGun_AtHisFeet()
    {
        GameSim sim = WithGuard();

        Shoot(sim, BodyPart.Torso, FromFront, kills: true);

        LooseGun gun = Assert.Single(sim.Guards.LooseGuns.ToArray());
        Assert.True(Vector3.Distance(gun.Position, new Vector3(5f, 0f, 5f)) < 0.8f);
        Assert.Null(sim.Figures.States[0].Gun);
    }

    [Fact]
    public void EveryFall_EndsOnTheFloor_AndNotUnderIt()
    {
        Pose pose = new();
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        foreach (PoseClip fall in ReactionClips.Deaths.Concat(ReactionClips.KnockOuts))
        {
            fall.Sample(fall.Length, pose);
            pose.PlaceParts(Skeleton.Human, Matrix4x4.Identity, parts);

            // Sat against a wall his head is still up; in every other fall nothing is above the knee.
            float ceiling = ReferenceEquals(fall, ReactionClips.DeathWall) ? 1.1f : 0.62f;
            foreach (BodyPart part in Enum.GetValues<BodyPart>())
            {
                float y = parts[(int)part].Translation.Y;
                Assert.True(y < ceiling, $"{fall.Name}: {part}'s joint ends {y:0.00} m up");
                Assert.True(y > -0.14f, $"{fall.Name}: {part}'s joint ends {-y:0.00} m under the floor");
            }
        }
    }

    [Fact]
    public void EveryReaction_HasTwoVersions_AndKeepsHisFeetNearTheFloor()
    {
        Pose pose = new();
        Matrix4x4[] parts = new Matrix4x4[Skeleton.PartCount];
        foreach (ReactionKind kind in Enum.GetValues<ReactionKind>())
        {
            IReadOnlyList<PoseClip> versions = ReactionClips.Versions(kind);
            Assert.True(versions.Count >= 2, $"{kind} has only {versions.Count}");
            Assert.NotSame(versions[0], versions[1]);
            foreach (PoseClip clip in versions)
            {
                clip.Sample(clip.Length * 0.3f, pose);
                pose.PlaceParts(Skeleton.Human, Matrix4x4.Identity, parts);
                float lowest = MathF.Min(parts[(int)BodyPart.FootLeft].Translation.Y, parts[(int)BodyPart.FootRight].Translation.Y);
                Assert.InRange(lowest, -0.06f, 0.3f);
            }
        }
    }

    [Fact]
    public void ABlow_KnocksOutAGuardWhoHasNotSeenYou_ButOnlyHurtsOneWhoHas()
    {
        GameSim unaware = WithGuard();
        Assert.True(unaware.Guards.OnStruck(0, new Vector3(5f, 0f, 4f), unaware.Seconds, unaware.Events));
        Assert.True(unaware.Figures.States[0].KnockedOut);
        Assert.Equal(Figures.FullHealth, unaware.Figures.States[0].Health);

        // Struck from behind (the striker is to his north; he faces south): he pitches forward.
        Assert.Equal("ko_front", Clip(unaware));
        Assert.Single(unaware.Guards.LooseGuns.ToArray());

        GameSim ready = WithGuard();
        ready.Guards.All[0].HasSpotted = true;
        Assert.False(ready.Guards.OnStruck(0, new Vector3(5f, 0f, 6f), ready.Seconds, ready.Events));
        Assert.False(ready.Figures.States[0].IsDown);
        Assert.Equal(Figures.FullHealth - ready.Guards.Tuning.StrikeDamage, ready.Figures.States[0].Health);
        Assert.StartsWith("react_struck", Clip(ready));

        // With his hands up he can be knocked out even though he has seen you.
        GameSim held = WithGuard();
        held.Guards.All[0].HasSpotted = true;
        held.Guards.All[0].Mind = GuardMind.HandsUp;
        Assert.True(held.Guards.OnStruck(0, new Vector3(5f, 0f, 6f), held.Seconds, held.Events));
        Assert.Equal("ko_side", Clip(held));
    }

    [Fact]
    public void AGuardHeldForAPicture_StaysInThatMomentOfTheClip()
    {
        GameSim sim = WithGuard();

        sim.Guards.HoldForPicture(0, ReactionClips.DeathKnees, 0.5f);
        Run(sim, 2f);

        Assert.Equal("death_knees", Clip(sim));
        Assert.Equal(ReactionClips.DeathKnees.Length * 0.5, sim.Figures.States[0].ClipTime, 3);
    }
}
