using Microsoft.Xna.Framework;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Hud;

/// <summary>What the HUD shows and when: worked out from plain state, with no window.</summary>
public sealed class HudTests
{
    private const float Step = 1f / 60f;

    private static GameSim Sim(Action<LevelBuilder>? extras = null)
    {
        GameSim sim = new(TestLevels.OneRoom(extras), new N.Vector3(5f, 0f, 1.2f), 0f);
        Run(sim, null, PlayerCommand.Idle, 0.6f);
        return sim;
    }

    /// <summary>Steps the sim and the HUD together, the way the game loop does.</summary>
    private static void Run(GameSim sim, HudDirector? hud, PlayerCommand command, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command, Step);
            hud?.ApplyEvents(sim);
            sim.Events.Clear();
            sim.Messages.Clear();
            hud?.Update(sim, Step);
        }
    }

    [Fact]
    public void Crosshair_IsInTheMiddleFromTheHip_AndMovesWithItsOffset()
    {
        HudState centred = new() { FieldOfViewDegrees = 60f };
        Assert.Equal(new Vector2(213f, 120f), HudRenderer.CrosshairPixel(centred, 426, 240));

        // An offset equal to the half-height of the view puts it on the top edge; to the right moves it right.
        float halfHeight = MathF.Tan(30f * MathF.PI / 180f);
        HudState top = centred with { CrosshairTangents = new N.Vector2(0f, halfHeight) };
        HudState right = centred with { CrosshairTangents = new N.Vector2(halfHeight * 426f / 240f, 0f) };
        Assert.Equal(0f, HudRenderer.CrosshairPixel(top, 426, 240).Y, 3);
        Assert.Equal(426f, HudRenderer.CrosshairPixel(right, 426, 240).X, 2);
    }

    [Theory]
    [InlineData(0f, 0)]
    [InlineData(0.01f, 1)]
    [InlineData(0.3f, 3)]
    [InlineData(0.31f, 4)]
    [InlineData(1f, 10)]
    [InlineData(2f, 10)]
    public void Dial_LightsSegmentsForItsValue_AndNeverNoneWhileAnyIsLeft(float value, int expected)
    {
        Assert.Equal(expected, HudRenderer.SegmentsLit(value));
    }

    [Theory]
    [InlineData(426, 240)]
    [InlineData(320, 240)]
    public void Dial_IsOneCurvedBand_CutIntoTenBySlices_WithTheFirstSegmentAtTheBottom(int width, int height)
    {
        List<(short X, short Y, sbyte Segment, bool OnRim)> pixels = HudRenderer.DialPixels(width, height);

        // Every segment is there, on the right of the view and inside the picture.
        Assert.Equal(Enumerable.Range(0, HudRenderer.DialSegments), pixels.Select(p => (int)p.Segment).Distinct().Order());
        Assert.All(pixels, p => Assert.InRange(p.X, width / 2, width - 1));
        Assert.All(pixels, p => Assert.InRange(p.Y, 0, height - 1));

        // Segment 0 is lowest on screen and each one after is higher: it drains from the top.
        double[] heights = [.. Enumerable.Range(0, HudRenderer.DialSegments).Select(s => pixels.Where(p => p.Segment == s).Average(p => p.Y))];
        Assert.Equal(heights.OrderDescending(), heights);

        // A band, not blocks: it is several pixels thick, and it bulges outwards in the middle.
        int middleRow = height / 2;
        int[] acrossMiddle = [.. pixels.Where(p => p.Y == middleRow || p.Y == middleRow + 3).Select(p => (int)p.X)];
        Assert.InRange(acrossMiddle.Max() - acrossMiddle.Min() + 1, 5, 12);
        Assert.True(acrossMiddle.Max() > pixels.Where(p => p.Segment == 0).Max(p => p.X));

        // Slices: neighbouring segments never touch.
        HashSet<(int, int, int)> taken = [.. pixels.Select(p => ((int)p.X, (int)p.Y, (int)p.Segment))];
        Assert.DoesNotContain(pixels, p => taken.Contains((p.X, p.Y - 1, p.Segment + 1)) || taken.Contains((p.X + 1, p.Y, p.Segment + 1)) || taken.Contains((p.X - 1, p.Y, p.Segment + 1)));
        Assert.Contains(pixels, p => p.OnRim);
        Assert.Contains(pixels, p => !p.OnRim);
    }

    [Fact]
    public void HitFlash_LightsTheEdgeTheHitCameFrom()
    {
        (float top, float bottom, float left, float right) ahead = HudRenderer.HitEdges(0f);
        (float top, float bottom, float left, float right) behind = HudRenderer.HitEdges(MathF.PI);
        (float top, float bottom, float left, float right) fromLeft = HudRenderer.HitEdges(MathF.PI / 2f);
        (float top, float bottom, float left, float right) fromRight = HudRenderer.HitEdges(-MathF.PI / 2f);

        Assert.Equal((1f, 0f), (ahead.top, ahead.bottom));
        Assert.Equal(1f, behind.bottom, 4);
        Assert.Equal(1f, fromLeft.left, 4);
        Assert.Equal(0f, fromLeft.right, 4);
        Assert.Equal(1f, fromRight.right, 4);
    }

    [Fact]
    public void NormalPlay_ShowsOnlyTheAmmoCount()
    {
        GameSim sim = Sim();
        HudDirector hud = new();
        Run(sim, hud, PlayerCommand.Idle, 4f);

        HudState state = hud.Build(sim, default, scoped: false);

        Assert.True(state.ShowAmmo);
        Assert.Equal((7, 42), (state.Magazine, state.Reserve));
        Assert.False(state.Crosshair);
        Assert.Equal(0f, state.Dials);
        Assert.Null(state.Message);
        Assert.Equal(0f, state.HitFlash);
    }

    [Fact]
    public void WhenHit_TheDialsSweepIn_StayTwoSeconds_ThenFade_AndTheEdgeFlashes()
    {
        GameSim sim = Sim(b => b.Button("hurt", "room", new N.Vector3(5f, 1.3f, 0.02f), ButtonAction.Hurt, "button_hurt"));
        HudDirector hud = new();
        Run(sim, hud, PlayerCommand.Idle, 0.1f);

        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Use), Step);
        Run(sim, hud, PlayerCommand.Idle, 0.5f);
        HudState shown = hud.Build(sim, default, false);
        Assert.Equal(1f, shown.Dials);
        Assert.Equal(0.8f, shown.Health, 3);
        Assert.True(shown.HitFlash > 0f);

        // The button is straight ahead, so the top edge flashes.
        Assert.Equal(0f, shown.HitAngle, 2);

        Run(sim, hud, PlayerCommand.Idle, 1.4f);
        Assert.Equal(1f, hud.Build(sim, default, false).Dials);

        Run(sim, hud, PlayerCommand.Idle, 0.3f);
        Assert.InRange(hud.Build(sim, default, false).Dials, 0.05f, 0.95f);

        Run(sim, hud, PlayerCommand.Idle, 0.5f);
        Assert.Equal(0f, hud.Build(sim, default, false).Dials);
        Assert.Equal(0f, hud.Build(sim, default, false).HitFlash);
    }

    [Fact]
    public void HitFromTheLeft_IsReportedAsFromTheLeft()
    {
        // Facing north with a hurt button on the west wall, reached by turning to it, then turning back.
        GameSim sim = new(
            TestLevels.OneRoom(b => b.Button("hurt", "room", new N.Vector3(0.02f, 1.3f, 5f), ButtonAction.Hurt, "button_hurt")),
            new N.Vector3(1.2f, 0f, 5f), MathF.PI / 2f);
        HudDirector hud = new();
        Run(sim, hud, PlayerCommand.Idle, 0.6f);

        // Use it while facing it, but ask where the hit came from as if we had been facing north.
        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Use), Step);
        Assert.Equal(0f, hud.Build(sim, default, false).HitAngle, 2);

        sim.Vitals.Hurt(1f, -N.Vector3.UnitZ, sim.Player.Position, sim.Events);
        hud.ApplyEvents(sim);

        // Facing west, a hit from the north is from the right.
        Assert.Equal(-MathF.PI / 2f, hud.Build(sim, default, false).HitAngle, 2);
    }

    [Fact]
    public void Message_ShowsForAWhile_ThenGoes_AndANewOneReplacesIt()
    {
        GameSim sim = Sim();
        HudDirector hud = new();

        hud.Say("Needs amber card");
        hud.Say("Body armour");
        Run(sim, hud, PlayerCommand.Idle, 1f);
        Assert.Equal("BODY ARMOUR", hud.Build(sim, default, false).Message);

        Run(sim, hud, PlayerCommand.Idle, HudDirector.MessageSeconds);
        Assert.Null(hud.Build(sim, default, false).Message);
    }

    [Fact]
    public void SwitchingWeapon_NamesTheNewOne()
    {
        GameSim sim = Sim();
        HudDirector hud = new();

        Run(sim, hud, PlayerCommand.Idle with { SelectWeapon = 3 }, Step);
        Run(sim, hud, PlayerCommand.Idle, 1f);

        HudState state = hud.Build(sim, default, false);
        Assert.Equal(Arsenal.KoltVarga74.Name, state.Message);
        Assert.True(state.RifleRound);
        Assert.Equal(30, state.Magazine);
    }

    [Fact]
    public void MagazineNumber_DropsAtOnceWhenFiring_AndCountsBackUpAfterTheReloadClick()
    {
        GameSim sim = new(TestLevels.OneRoom(), new N.Vector3(5f, 0f, 8f), 0f, loadout: [Arsenal.KoltVarga74]);
        HudDirector hud = new();
        Run(sim, hud, PlayerCommand.Idle, 0.6f);

        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Fire), 1f);
        int afterBurst = hud.Build(sim, default, false).Magazine;
        Assert.Equal(sim.Weapons.Current!.Magazine, afterBurst);
        Assert.InRange(afterBurst, 19, 21);

        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Reload), Step);
        Run(sim, hud, PlayerCommand.Idle, Arsenal.KoltVarga74.ReloadClickSeconds - 0.1f);
        Assert.Equal(afterBurst, hud.Build(sim, default, false).Magazine);

        // Just after the click the sim has 30, and the number is on its way up.
        Run(sim, hud, PlayerCommand.Idle, 0.25f);
        Assert.Equal(30, sim.Weapons.Current.Magazine);
        Assert.InRange(hud.Build(sim, default, false).Magazine, afterBurst + 1, 29);

        Run(sim, hud, PlayerCommand.Idle, 0.6f);
        Assert.Equal(30, hud.Build(sim, default, false).Magazine);
    }

    [Fact]
    public void Aiming_ShowsTheCrosshair_AndHolsteringHidesTheAmmo()
    {
        GameSim sim = Sim();
        HudDirector hud = new();

        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Aim), 0.3f);
        HudState aiming = hud.Build(sim, new N.Vector2(0.1f, 0f), false);
        Assert.True(aiming.Crosshair);
        Assert.Equal(0.1f, aiming.CrosshairTangents.X);
        Assert.Equal(sim.Aim.FieldOfViewDegrees, aiming.FieldOfViewDegrees);

        Run(sim, hud, new PlayerCommand(N.Vector2.Zero, 0f, 0f, CommandButtons.Holster), Step);
        Run(sim, hud, PlayerCommand.Idle, 0.6f);
        HudState holstered = hud.Build(sim, default, false);
        Assert.False(holstered.ShowAmmo);
        Assert.False(holstered.Crosshair);
    }

    [Fact]
    public void DemoState_ShowsEverythingAtOnce()
    {
        HudState demo = HudState.Demo;

        Assert.True(demo.ShowAmmo && demo.Crosshair && demo.Dials == 1f && demo.Message is not null && demo.HitFlash > 0f);
        Assert.Equal(6, HudRenderer.SegmentsLit(demo.Health));
        Assert.Equal(3, HudRenderer.SegmentsLit(demo.Armour));
    }
}
