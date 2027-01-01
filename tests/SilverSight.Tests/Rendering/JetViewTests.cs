using Microsoft.Xna.Framework;
using SilverSight.Game;
using SilverSight.Game.Audio;
using SilverSight.Game.Hud;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.TextureGen;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>What is seen, heard and felt of the jet (R66).</summary>
public sealed class JetViewTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Push = PlayerCommand.Idle with { Move = N.Vector2.UnitY };

    /// <summary>A sim with the player stood beside the cockpit, then climbed in and the engines started, with the throttle still shut.</summary>
    private static GameSim InTheSeat()
    {
        Level level = Bays.BuildRig(JetBay.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSimAt(level, JetBay.Bay, Difficulty.SecretAgent, new N.Vector3(-2.7f, 0f, JetBay.StandsAt + GameSim.JetEye.Z), -MathF.PI / 2f);
        for (int i = 0; i < 60 * 8 && sim.JetStage != JetStage.Rolling; i++)
        {
            // Use, over and over: whatever there is to do next is done.
            sim.Step(PlayerCommand.Idle with { Buttons = i % 10 == 5 ? CommandButtons.Use : CommandButtons.None }, Step);
        }

        Assert.Equal(JetStage.Rolling, sim.JetStage);
        return sim;
    }

    private static void PushTo(GameSim sim, Func<bool> done)
    {
        for (int i = 0; i < 60 * 20 && !done(); i++)
        {
            sim.Step(Push, Step);
        }

        Assert.True(done());
    }

    [Fact]
    public void EveryPieceOfIt_IsPaintedInSomethingThereIs_AndItIsLightEnoughToDraw()
    {
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];
        VehicleModel[] models = [JetView.Hull(), JetView.Canopy(), JetView.Lining(), JetView.Cockpit(), JetView.Stick(), JetView.StickHand(), JetView.Throttles(), JetView.ThrottleHand()];
        Assert.All(models.SelectMany(model => model.Builders.Keys), name => Assert.Contains(name, painted));
        Assert.InRange(models.Sum(model => model.Builders.Values.Sum(mesh => mesh.TriangleCount)), 400, 1300);
    }

    [Fact]
    public void TheStick_GoesWhereTheHandTakesIt()
    {
        GameSim sim = InTheSeat();
        for (int i = 0; i < 30; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new N.Vector2(1f, -1f) }, Step);
        }

        Assert.True(sim.JetStick.X > 0.5f && sim.JetStick.Y > 0.9f);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.InRange(sim.JetStick.Length(), 0f, 0.05f);
    }

    [Fact]
    public void ThePilotsEyes_AreUnderTheGlass_OverTheDials_WithNothingSolidInFrontOfThem()
    {
        Vector3 eye = new(GameSim.JetEye.X, GameSim.JetEye.Y, GameSim.JetEye.Z);
        Vector3[] glass = [.. JetView.Canopy().Builders.Values.SelectMany(mesh => mesh.Vertices).Select(vertex => vertex.Position)];
        Assert.InRange(eye.Y, glass.Min(at => at.Y), glass.Max(at => at.Y) - 0.2f);
        Assert.InRange(eye.Z, glass.Min(at => at.Z) + 0.5f, glass.Max(at => at.Z) - 0.3f);

        // Everything ahead of them in the cockpit stops well under their line of sight.
        Assert.All(JetView.Cockpit().Builders.Values.SelectMany(mesh => mesh.Vertices).Where(vertex => vertex.Position.Z < eye.Z - 0.3f), vertex => Assert.True(vertex.Position.Y < eye.Y - 0.25f));
    }

    [Fact]
    public void TheCanopy_StandsOpenUntilSomebodyIsIn_ThenShuts()
    {
        Assert.Equal(1f, JetView.CanopyOf(JetStage.Parked, 30f));
        Assert.Equal(1f, JetView.CanopyOf(JetStage.Mounting, 1f));
        Assert.InRange(JetView.CanopyOf(JetStage.Seated, 0.6f), 0.1f, 0.9f);
        Assert.Equal(0f, JetView.CanopyOf(JetStage.Seated, 9f));
        Assert.Equal(0f, JetView.CanopyOf(JetStage.Rolling, 0f));
    }

    [Fact]
    public void TheGauge_TurnsGreenWhenItWillFly_AndGoesOnceItHas()
    {
        Level level = Bays.BuildRig(JetBay.Bay, RigTime.Night, -1, []);
        Assert.Null(JetGauge.Of(Bays.NewSim(level, JetBay.Bay, Difficulty.Agent)));

        GameSim sim = InTheSeat();
        JetGauge still = JetGauge.Of(sim)!.Value;
        Assert.Equal((0, false), (still.Knots, still.WillFly));
        Assert.Equal(1f, still.DeckLeft);
        Assert.InRange(still.FliesAt, 0.55f, 0.85f);

        PushTo(sim, () => sim.JetWillFly);
        JetGauge ready = JetGauge.Of(sim)!.Value;
        Assert.True(ready.WillFly && ready.Speed >= ready.FliesAt && ready.DeckLeft is > 0f and < 1f);
        Assert.InRange(ready.Knots, 100, 150);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Jump }, Step);
        Assert.NotNull(JetGauge.Of(sim));
        for (int i = 0; i < 60 * 2; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Null(JetGauge.Of(sim));
    }

    [Fact]
    public void ItIsHeardAndFelt_MoreTheFasterItGoes_AndNotOnceItIsInTheSea()
    {
        GameSim sim = InTheSeat();
        float shook = GamePresenter.JetShake(sim), air = SoundDirector.JetNoise(sim).Air;
        PushTo(sim, () => sim.JetWillFly);
        Assert.True(GamePresenter.JetShake(sim) > shook && GamePresenter.JetShake(sim) <= GamePresenter.JetDeckShake);
        Assert.True(SoundDirector.JetNoise(sim).Air > air);
        Assert.True(SoundDirector.JetNoise(sim).Burn > 0.5f);

        PushTo(sim, () => sim.PlayerDead);
        Assert.Equal((0f, 0f, 0f), SoundDirector.JetNoise(sim));
        Assert.Equal(0f, GamePresenter.JetShake(sim));
        Assert.All(new[] { Sounds.JetWhine, Sounds.JetBurn, Sounds.JetAir }, name => Assert.Contains(Sounds.JetLoops, loop => loop.Name == name));
        Assert.All(new[] { Sounds.JetCanopy, Sounds.JetWindsUp, Sounds.JetKicks, Sounds.JetTone, Sounds.JetDropsBack, Sounds.JetLeaves }, name => Assert.Contains(Sounds.All, preset => preset.Name == name));
    }
}
