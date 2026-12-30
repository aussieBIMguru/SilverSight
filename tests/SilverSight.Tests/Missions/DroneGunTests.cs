using System.Numerics;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Guns that work themselves (R55), each rule in a hall of its own: they come out, spin up, fire, reload, break and change sides.</summary>
public sealed class DroneGunTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };

    /// <summary>In the hall's west wall, behind a panel, looking east along it.</summary>
    private static readonly DroneGunDef Gun = new("gun", "hall", new Vector3(0.6f, 1.5f, 5f)) { RestYawDegrees = -90f, Panel = "panel", PanelTravel = new Vector3(0f, 0f, 1.2f), HiddenBy = new Vector3(-0.8f, 0f, 0f) };

    private static Level Range(DroneGunDef gun, Action<LevelBuilder>? extras = null, params ObjectiveDef[] objectives) => Hall(b =>
    {
        b.Staged("panel", "hall", new Vector3(0f, 1f, 4.5f), new Vector3(0.05f, 2f, 5.5f), "metal_panel");
        b.Mission = new MissionDef("Range") { DroneGuns = [gun], Objectives = objectives };
        extras?.Invoke(b);
    });

    private static GameSim At(Level level, float x, float z = 5f, Difficulty? difficulty = null) =>
        new(level, new Vector3(x, 0f, z), MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: Quiet, difficulty: difficulty);

    private static int Count(GameSim sim, SimEventKind kind) => sim.Events.Count(one => one.Kind == kind);

    [Fact]
    public void ItIsHeardComingOut_AndSpinsUp_BeforeItFires()
    {
        GameSim sim = At(Range(Gun), 12f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal((DroneGunStage.Emerging, 1), (sim.DroneGuns[0].Stage, Count(sim, SimEventKind.DroneGunComesOut)));
        Assert.Equal(0f, sim.DroneGunOut(0));
        float spins = RunUntil(sim, () => sim.DroneGuns[0].Stage == DroneGunStage.Spinning, 4f), fires = RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 4f);
        Assert.InRange(spins, Gun.EmergeSeconds - 0.05f, Gun.EmergeSeconds + 0.1f);
        Assert.InRange(fires, Gun.SpinSeconds - 0.05f, Gun.SpinSeconds + 0.05f);
        Assert.Equal(1, Count(sim, SimEventKind.DroneGunSpins));
        Assert.True(sim.State.PropGone[0]);
    }

    /// <summary>Gavin: "They sustain for maybe 3 seconds or so"; "reload which takes a second or so".</summary>
    [Fact]
    public void ItFiresForThreeSeconds_AndThenCannotForOneAndAHalf()
    {
        // Far enough off, and tough enough a player, to see two bursts.
        GameSim sim = At(Range(Gun with { Damage = 0.01f }), 20f);
        RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 4f);
        float burst = RunUntil(sim, () => sim.DroneGuns[0].Stage == DroneGunStage.Reloading, 6f);
        int fired = sim.DroneGuns[0].Shots;
        float quiet = RunUntil(sim, () => sim.DroneGuns[0].Shots > fired, 6f);
        Assert.InRange(burst, 2.8f, 3.1f);
        Assert.InRange(fired, 23, 25);
        Assert.InRange(quiet, Gun.ReloadSeconds + Gun.SpinSeconds - 0.05f, Gun.ReloadSeconds + Gun.SpinSeconds + 0.15f);
    }

    [Fact]
    public void OutOfItsSight_ItGivesUp_AndHasToReload()
    {
        GameSim sim = At(Range(Gun, b => b.Prop("block", "hall", new Vector3(11f, 0f, 0f), new Vector3(12f, 3f, 3f), "concrete_wall")), 14f);
        RunUntil(sim, () => sim.DroneGuns[0].Shots > 3, 5f);
        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 1f), 0f);
        float gaveUp = RunUntil(sim, () => sim.DroneGuns[0].Stage == DroneGunStage.Reloading, 2f);
        Assert.InRange(gaveUp, 0.1f, Gun.LosesSeconds + 0.05f);
        int fired = sim.DroneGuns[0].Shots;
        float health = sim.Vitals.Health;
        Run(sim, 6f);
        Assert.Equal((fired, health, DroneGunStage.Watching), (sim.DroneGuns[0].Shots, sim.Vitals.Health, sim.DroneGuns[0].Stage));
    }

    /// <summary>Gavin: "generally take about 5 shots to destroy".</summary>
    [Fact]
    public void FiveShotsBreakIt_AndItIsQuietForGood()
    {
        GameSim sim = At(Range(Gun with { Damage = 0f }), 12f);
        RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 5f);
        sim.Events.Clear();
        for (int i = 0; i < 600 && sim.DroneGunsBroken == 0; i++)
        {
            Vector3 to = Gun.Pivot - sim.ViewEye;
            sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), 10f);
            sim.Step(i % 30 < 3 ? Fire : PlayerCommand.Idle, Step);
        }

        Assert.Equal((1, 1), (sim.DroneGunsBroken, Count(sim, SimEventKind.DroneGunBroken)));
        Assert.Equal(5, Count(sim, SimEventKind.ShotFired));
        int fired = sim.DroneGuns[0].Shots;
        Run(sim, 5f);
        Assert.Equal((fired, DroneGunStage.Broken), (sim.DroneGuns[0].Shots, sim.DroneGuns[0].Stage));
    }

    /// <summary>A player who stands and takes it is in trouble at once, and is told what did it.</summary>
    [Fact]
    public void StoodInTheOpen_ItKills_AndIsNamed()
    {
        GameSim sim = At(Range(Gun), 9f, difficulty: Difficulty.SecretAgent);
        float dead = RunUntil(sim, () => sim.PlayerDead, 20f);
        Assert.InRange(dead, 2f, 12f);
        Assert.Equal(DeathCauses.DroneGun, sim.CauseOfDeath);
    }

    [Fact]
    public void TheDarkIsNothingToIt()
    {
        GameSim sim = new(Hall(b => b.Mission = new MissionDef("Dark") { DroneGuns = [Gun with { Panel = null }] }, Dark), new Vector3(16f, 0f, 5f), 0f, guardTuning: Quiet);
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 4f) > 0f);
    }

    [Fact]
    public void Hidden_ItIsNotThereToBeShot()
    {
        GameSim sim = At(Range(Gun with { RangeMetres = 5f }), 12f);
        sim.Player.TurnTowards(MathF.PI / 2f, 0f, 10f);
        Run(sim, 4f, Fire);
        Assert.Equal((DroneGunStage.Hidden, Gun.Health), (sim.DroneGuns[0].Stage, sim.DroneGuns[0].Health));
    }

    /// <summary>Gavin: "Quill bgins to acviate hidden drone guns as we go to help with the large volume of guards".</summary>
    [Fact]
    public void AsAFriend_ItShootsThem_AndNeverYou_AndItIsNobodysKill()
    {
        Level level = Range(Gun with { JoinsAfter = "in", OnlyAsFriend = true },
            b => b.Guard("man", "hall", new Vector3(14f, 0f, 3f), -90f, new GuardDef()),
            new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, new ObjectiveDef("on", ObjectiveKind.Collect, "More") { Targets = ["nothing"] });
        GameSim sim = At(level, 18f, 7f);
        float health = sim.Vitals.Health;
        Assert.True(RunUntil(sim, () => sim.Figures.States[0].IsDown, 12f) > 0f);
        Run(sim, 4f);
        Assert.True(sim.DroneGuns[0].Friend);
        Assert.Equal((health, 0), (sim.Vitals.Health, sim.Mission.Stats.Kills));
        Assert.False(sim.PlayerDead);

        // Nobody mistakes it for one of their own with a poor aim (Gavin, 30 Dec 2026: "when hakced guns hit eneies they say wtach your shots etc.").
        Assert.DoesNotContain(sim.Guards.Spoken, line => GuardLines.WatchIt.Contains(line.Text));

        // Nor does the player harm it.
        sim.Explode(Gun.Pivot + Vector3.UnitX * 0.8f, 3f, 500f);
        Assert.NotEqual(DroneGunStage.Broken, sim.DroneGuns[0].Stage);
    }

    /// <summary>It has to be met by ear first: everything it does has a sound, and its whine carries further than it fires.</summary>
    [Fact]
    public void EverythingItDoes_IsHeard_FromFurtherThanItFires()
    {
        string?[] sounds = [.. new[] { SimEventKind.DroneGunComesOut, SimEventKind.DroneGunSpins, SimEventKind.DroneGunReloads, SimEventKind.DroneGunBroken }.Select(SoundDirector.DroneGunSound)];
        Assert.Equal(4, sounds.Distinct().Count());
        Assert.All(sounds, sound => Assert.Contains(Sounds.FortressSounds, preset => preset.Name == sound));
        Assert.Null(SoundDirector.DroneGunSound(SimEventKind.ShotFired));
        Assert.True(SoundDirector.DroneGunHeardMetres > Gun.RangeMetres);

        GameSim sim = At(Range(Gun), 20f);
        Assert.Equal(0f, SoundDirector.DroneWhineNear(sim));
        RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 5f);
        float far = SoundDirector.DroneWhineNear(sim);
        sim.Player.Place(sim.Level, new Vector3(8f, 0f, 5f), 0f);
        Assert.InRange(far, 0.01f, SoundDirector.DroneWhineNear(sim) - 0.01f);
    }

    [Fact]
    public void AFriendWithThePlayerInItsWay_HoldsItsFire()
    {
        Level level = Range(Gun with { JoinsAfter = "in", ArcDegrees = 20f },
            b => b.Guard("man", "hall", new Vector3(16f, 0f, 5f), 90f, new GuardDef(Dummy: false)),
            new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, new ObjectiveDef("on", ObjectiveKind.Collect, "More") { Targets = ["nothing"] });
        GameSim sim = At(level, 4f);
        float health = sim.Vitals.Health;
        sim.Guards.Frozen = false;
        Run(sim, 5f);
        Assert.Equal((health, 0, true), (sim.Vitals.Health, sim.DroneGuns[0].Shots, sim.DroneGuns[0].Target >= 0));

        // It was only waiting for a clear line.
        sim.Player.Place(sim.Level, new Vector3(4f, 0f, 9f), 0f);
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 6f) > 0f, "it never fired at all");
        Assert.Equal(health, sim.Vitals.Health);
    }

    /// <summary>Broken before its panel had finished going, it left the panel hanging there for good; and scrap could be walked through.</summary>
    [Fact]
    public void BrokenOnItsWayOut_ItsPanelGoes_AndWhatIsLeftIsSolid()
    {
        GameSim sim = At(Range(Gun), 12f);
        Assert.True(RunUntil(sim, () => sim.DroneGunOut(0) > 0.6f, 3f) > 0f);
        sim.Explode(Gun.Pivot + Vector3.UnitX * 0.5f, 3f, 900f);
        Assert.Equal((DroneGunStage.Broken, true), (sim.DroneGuns[0].Stage, sim.State.PropGone[0]));
        sim.Player.Place(sim.Level, Gun.Pivot with { X = 0.7f, Y = 0f }, 0f);
        Run(sim, 0.5f);
        Assert.True(sim.Player.Position.X > 0.85f || MathF.Abs(sim.Player.Position.Z - 5f) > 0.3f, $"stood inside it, at {sim.Player.Position}");
    }

    /// <summary>What a round does to it is by how far the round has come, as with a man, and not by how far off the wall behind it is.</summary>
    [Fact]
    public void ARoundFromFarOff_DoesItLess()
    {
        GameSim sim = At(Range(Gun with { Damage = 0f, RangeMetres = 40f }), 35f);
        RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 5f);
        for (int i = 0; i < 1200 && sim.DroneGuns[0].Health == Gun.Health; i++)
        {
            Vector3 to = Gun.Pivot - sim.ViewEye;
            sim.Player.TurnTowards(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), 10f);
            sim.Step(i % 45 < 3 ? Fire : PlayerCommand.Idle, Step);
        }

        float did = Gun.Health - sim.DroneGuns[0].Health;
        Assert.True(Arsenal.Crimson8.DamageAt(34f) < Arsenal.Crimson8.DamageAt(0f), "this gun does as much at any range, so this proves nothing");
        Assert.InRange(did, Arsenal.Crimson8.DamageAt(35f) - 0.1f, Arsenal.Crimson8.DamageAt(33.5f) + 0.1f);
    }
}
