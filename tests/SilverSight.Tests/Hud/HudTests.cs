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
        // The reserve shown is every pistol round carried: the Wren's 42 and the Halden's 64 are one store (R35).
        Assert.Equal((7, 106), (state.Magazine, state.Reserve));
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
    public void ALineOfTheStory_IsASubtitle_StaysLongEnoughToRead_AndNoGuardsTalkPushesItOff()
    {
        // Gavin, 25 Dec 2026, on SUMMIT's end: "We need subtitles during the story based lines".
        const string radio = SilverSight.Sim.Missions.Mission.RadioPrefix + "One road, and you are at the bottom of it. The gate wants a card: their sergeant will have it.";
        GameSim sim = Sim();
        HudDirector hud = new();

        // The handler's line is speech, not the message line it used to run off the edge of.
        sim.Messages.Add(radio);
        hud.ApplyEvents(sim);
        sim.Messages.Clear();
        HudState state = hud.Build(sim, default, false);
        Assert.Equal(radio.ToUpperInvariant(), state.Subtitle);
        Assert.Null(state.Message);

        // A guard beside the player says something: the story's line stays.
        sim.Guards.Spoken.Add(new SilverSight.Sim.Actors.SpokenLine(0, "Who's there?", sim.Player.Eye, Shout: true));
        hud.ApplyEvents(sim);
        sim.Guards.Spoken.Clear();
        Assert.Equal(radio.ToUpperInvariant(), hud.Build(sim, default, false).Subtitle);

        // It outlasts an ordinary line by as long as it takes to read, and then goes.
        float stays = HudDirector.StorySeconds(radio.Length);
        Assert.True(stays > HudDirector.SubtitleSeconds * 2f, $"stays {stays} s");
        Run(sim, hud, PlayerCommand.Idle, stays - 0.5f);
        Assert.NotNull(hud.Build(sim, default, false).Subtitle);
        Run(sim, hud, PlayerCommand.Idle, 0.6f);
        Assert.Null(hud.Build(sim, default, false).Subtitle);

        // What someone hands over with (Ellery, Hask) is a line of the story too, wherever it is said from.
        sim.Guards.Spoken.Add(new SilverSight.Sim.Actors.SpokenLine(0, "One favour.", new N.Vector3(500f, 0f, 500f), Shout: false, Story: true));
        hud.ApplyEvents(sim);
        sim.Guards.Spoken.Clear();
        Assert.Equal("ONE FAVOUR.", hud.Build(sim, default, false).Subtitle);
    }

    [Fact]
    public void ALongSubtitle_IsBrokenAtSpacesIntoRowsThatFit()
    {
        System.Text.StringBuilder text = new("'VARRICK LEFT ME TO THE CLOCK. CALDER AND VOSS MINERAL SURVEY. THEIR BOOKS SAY WHERE THE MONEY GOES.'");
        const int most = 40;
        List<string> rows = [];
        for (int at = 0; at < text.Length;)
        {
            int end = HudRenderer.WrapEnd(text, at, most);
            rows.Add(text.ToString(at, end - at));
            at = HudRenderer.WrapNext(text, end);
        }

        Assert.Equal(3, rows.Count);
        Assert.All(rows, row => Assert.True(row.Length <= most && !row.StartsWith(' ') && !row.EndsWith(' '), row));
        Assert.Equal(text.ToString(), string.Join(" ", rows));

        // No word is left on a row by itself: the last line of Act Two had "SOON." under it.
        System.Text.StringBuilder last = new("SO MUCH FOR THE ICE. NEVER MIND. THE SUN WILL BE UP SOON.");
        int even = HudRenderer.EvenRows(last, last.Length - 3), first = HudRenderer.WrapEnd(last, 0, even);
        Assert.Equal(2, HudRenderer.RowsOf(last, even));
        Assert.True(last.Length - first > last.Length / 3, $"{first} letters, and then {last.Length - first}.");

        // A word longer than a row is cut, not lost; a short line is one row.
        System.Text.StringBuilder word = new("ABCDEFGHIJ");
        Assert.Equal(4, HudRenderer.WrapEnd(word, 0, 4));
        Assert.Equal(4, HudRenderer.WrapNext(word, 4));
        Assert.Equal(10, HudRenderer.WrapEnd(word, 0, 10));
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
