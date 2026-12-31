using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using Xunit.Abstractions;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.World;

/// <summary>Trains on a clock, the live rail, and people who live beside them (R46), in the tracks bay.</summary>
public sealed class TrainTests(ITestOutputHelper output)
{
    private const float Bed = -0.5f;
    private static readonly Level Bay = Build();

    private static Level Build()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(TracksBay.Bay, RigTime.Night, -1, problems);
        Assert.Empty(problems);
        return level;
    }

    private static TrainDef Line(string id) => Bay.Def.Trains.Single(line => line.Id == id);

    private static GameSim Start(Vector3 at, float yaw = 0f)
    {
        GameSim sim = new(Bay, at, yaw * MathF.PI / 180f, loadout: [Arsenal.Longacre], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        return sim;
    }

    [Fact]
    public void WhereATrainIs_IsAFunctionOfTheClock_AndTheTimeToAPlaceAgreesWithIt()
    {
        foreach (TrainDef line in Bay.Def.Trains)
        {
            Assert.False(line.NoseAt(line.FirstSeconds - 0.01, out _));
            Assert.True(line.NoseAt(line.FirstSeconds + 0.01, out float nose));
            Assert.Equal(line.FromX, nose, 0);
            for (float x = 0f; x <= TracksBay.Length; x += 9f)
            {
                for (double t = 0.0; t < 100.0; t += 0.37)
                {
                    float left = line.SecondsUntil(x, t);
                    Assert.InRange(left, 0f, line.FirstSeconds + line.EverySeconds);
                    bool here = line.NoseAt(t, out float at) && line.BoxAt(at) is var (min, max) && x >= min.X && x <= max.X;
                    Assert.Equal(here, left <= 0f);
                    if (left > 0.05f)
                    {
                        Assert.Equal(left - 0.05f, line.SecondsUntil(x, t + 0.05), 2);
                    }
                }
            }

            // Its tail is out of the level before the next is due, and before the clock takes it away.
            Assert.True(line.NoseAt(line.FirstSeconds + MathF.Abs(line.ToX - line.FromX) / line.Speed - 0.01, out float last));
            (Vector3 a, Vector3 b) = line.BoxAt(last);
            Assert.True(a.X >= TracksBay.Length - 0.5f || b.X <= 0.5f);
            Assert.True(MathF.Abs(line.ToX - line.FromX) / line.Speed < line.EverySeconds);
        }
    }

    [Fact]
    public void ItStrikesThePlayerOnTheLine_ButNotOnThePlatformOrInANook()
    {
        TrainDef north = Line(TracksBay.North);
        double passed = north.FirstSeconds + (36f - north.FromX) / north.Speed + north.Length / north.Speed + 1.0;
        GameSim onLine = Start(new Vector3(36f, Bed, -1.7f));
        Run(onLine, (float)passed);
        Assert.True(onLine.PlayerDead);

        foreach (Vector3 safe in (Vector3[])[new(36f, 0f, 0.5f), new(42f, Bed, -4f)])
        {
            GameSim sim = Start(safe);
            Run(sim, (float)passed);
            Assert.False(sim.PlayerDead, $"struck at {safe}");
        }
    }

    [Fact]
    public void WhoeverMovesAtTheWarning_ReachesANook_FromAnywhereOnTheLine()
    {
        // At a walk to begin with, and never more than a run: the nearest nook by the straight way there.
        float slowest = SilverSight.Sim.Player.PlayerTuning.Default.RunSpeed;
        foreach (TrainDef line in Bay.Def.Trains)
        {
            Vector3[] refuges = [.. line.Refuges.Select(id => Bay.FindPad(id)!.Position)];
            for (float x = 0.5f; x < TracksBay.Length; x += 0.5f)
            {
                float metres = refuges.Min(to => MathF.Abs(to.X - x)) + (line.Z1 - line.Z0) + 1f;
                float needs = metres / slowest + 0.8f;
                Assert.True(needs < line.DueSeconds, $"{line.Id} at {x}: {needs:0.0} s of {line.DueSeconds}");
            }
        }
    }

    [Fact]
    public void APassingTrain_StopsSightAndBullets_AndNothingDoesOnceItHasGone()
    {
        TrainDef north = Line(TracksBay.North);
        GameSim sim = Start(new Vector3(42f, 0f, 1f));
        Vector3 eye = new(42f, 1.6f, 1f), nook = new(42f, 1.1f, -4f);
        Assert.True(Bay.HasLineOfSight(sim.State, eye, nook));
        float until = north.SecondsUntil(42f, sim.Seconds) + 0.5f;
        Run(sim, until);
        Assert.False(Bay.HasLineOfSight(sim.State, eye, nook));
        Assert.True(Bay.RayCast(sim.State, eye, -Vector3.UnitZ, 20f, -1, out RayHit hit));
        Assert.Equal(RayHitKind.Train, hit.Kind);
        Assert.Equal(north.Z1, hit.Point.Z, 2);
        Assert.Equal("train_side", Bay.TextureAt(hit));

        // Baked light and rays asked with no state know nothing of it.
        Assert.True(Bay.HasLineOfSight(null, eye, nook));
        Run(sim, north.Length / north.Speed + 0.5f);
        Assert.True(Bay.HasLineOfSight(sim.State, eye, nook));
    }

    [Fact]
    public void ASignalLamp_IsDarkUntilTheSignalsWork_ThenRedOnlyWhileOneIsDue()
    {
        GameSim sim = Start(new Vector3(36f, 0f, 4f));
        int red = Prop("north.red.2"), green = Prop("north.green.2"), southRed = Prop("south.red.2"), southGreen = Prop("south.green.2");
        Run(sim, 0.1f);
        Assert.True(sim.State.PropGone[red] && sim.State.PropGone[green]);
        Assert.True(sim.State.PropGone[southRed] && !sim.State.PropGone[southGreen]);

        Assert.True(sim.WorkForPicture(TracksBay.Switch));
        TrainDef north = Line(TracksBay.North);
        float x = north.Signals[2].X;
        for (int i = 0; i < 60 * 45; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            bool due = north.SecondsUntil(x, sim.Seconds - Step) <= north.DueSeconds || north.SecondsUntil(x, sim.Seconds) <= north.DueSeconds;
            Assert.NotEqual(sim.State.PropGone[red], sim.State.PropGone[green]);
            Assert.True(due || sim.State.PropGone[red], $"red at {sim.Seconds:0.00} with nothing due");
        }

        int Prop(string id) => Enumerable.Range(0, Bay.Props.Count).Single(i => Bay.Props[i].Def.Id == id);
    }

    [Fact]
    public void OnTheLineWithOneDue_TheScreenSaysSo_AndCountsItIn()
    {
        GameSim sim = Start(new Vector3(36f, Bed, 10f));
        TrainDef south = Line(TracksBay.South);
        Assert.True(RunUntil(sim, () => sim.TrainDue is not null, 60f) > 0f);
        Assert.InRange(sim.TrainDue!.Value.Seconds, south.DueSeconds - 0.1f, south.DueSeconds);
        Assert.Contains(south.WarnMessage, sim.Messages);
        Assert.Equal("TRAIN", sim.Waiting?.Label);
    }

    [Fact]
    public void AManWhoseRoundIsTheLine_IsNeverStruck_InFiveMinutes()
    {
        // The player in the far line's last nook, where he can't see them.
        GameSim sim = Start(new Vector3(66f, Bed, 12.05f));
        sim.Guards.Frozen = false;
        int walker = Enumerable.Range(0, sim.Guards.All.Count).Single(i => sim.Guards.All[i].Id == "guard.walk");
        int aside = 0;
        bool was = false;
        float west = 99f, east = 0f;
        for (int i = 0; i < 60 * 300; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            sim.Events.Clear();
            bool now = sim.Guards.All[walker].SteppingAside;
            aside += now && !was ? 1 : 0;
            was = now;
            (west, east) = (MathF.Min(west, Body(sim, walker).Position.X), MathF.Max(east, Body(sim, walker).Position.X));
        }

        output.WriteLine($"stepped aside {aside} times, walked {west:0} to {east:0}");
        Assert.False(Body(sim, walker).IsDown);
        Assert.Equal(0, sim.TrainStruck);
        Assert.True(aside >= 5, $"{aside}");
        Assert.True(west < 6f && east > 66f, "he still gets round his beat");
    }

    [Fact]
    public void InAChase_ThoseWhoKnowTheLine_AreNotStruckEither()
    {
        // The player on the south platform edge, plainly seen: he has to cross to them, trains or no trains.
        int struck = 0;
        for (uint seed = 1; seed <= 6; seed++)
        {
            GameSim sim = new(Bay, new Vector3(36f, Bed, 10f), 0f, loadout: [Arsenal.Longacre], guardTuning: Quiet, seed: seed);
            for (int i = 0; i < 60 * 90; i++)
            {
                if (i % 240 == 0)
                {
                    // Kept alive and moved about, and he is told where each time.
                    Vector3 at = new(10f + (i / 240 * 17 + seed * 5) % 52, i / 240 % 2 == 0 ? Bed : 0f, i / 240 % 2 == 0 ? 10f : 4f);
                    at = at.X is < 20.5f or > 51.5f ? at with { Y = Bed, Z = 10f } : at;
                    sim.Player.Place(Bay, at, 0f);
                    sim.Guards.Hunt(0, at, Bay.FindRoom(at + Vector3.UnitY));
                }

                Vector3 was = Body(sim, 0).Position;
                bool up = !Body(sim, 0).IsDown;
                sim.Step(PlayerCommand.Idle, Step);
                sim.Events.Clear();
                if (up && Body(sim, 0).IsDown)
                {
                    output.WriteLine($"seed {seed} at {sim.Seconds:0.0} s: {was} room {Bay.Rooms[Body(sim, 0).Room].Def.Id}, {sim.Guards.All[0].Mind}, aside {sim.Guards.All[0].SteppingAside}, wish {sim.Guards.All[0].WishSpeed}, trains {string.Join(' ', sim.Trains)}");
                }

                if (sim.PlayerDead)
                {
                    break;
                }
            }

            struck += Body(sim, 0).IsDown ? 1 : 0;
        }

        Assert.Equal(0, struck);
    }

    [Fact]
    public void TheLiveRail_HurtsWhoeverStepsOnIt_AndNeverKills_AndAGapOrAJumpIsSafe()
    {
        LiveRailDef rail = Bay.Def.LiveRails[0];
        float z = (rail.Z0 + rail.Z1) / 2f;
        GameSim sim = Start(new Vector3(20f, Bed, z));
        Run(sim, 0.1f);
        Assert.Equal(1, sim.Shocks);
        Assert.Equal(100f - rail.Damage, sim.Vitals.Health, 1);
        Assert.Contains(rail.Message, sim.Messages);

        for (int i = 0; i < 8; i++)
        {
            sim.Player.Place(Bay, new Vector3(20f, Bed, z), 0f);
            Run(sim, LiveRailDef.EverySeconds + 0.1f);
        }

        Assert.False(sim.PlayerDead);
        Assert.True(sim.Shocks >= 5);
        Assert.Equal(LiveRailDef.LeavesHealth, sim.Vitals.Health, 1);

        GameSim gap = Start(new Vector3(36f, Bed, z));
        Run(gap, 2f);
        Assert.Equal(0, gap.Shocks);

        // Run at it from the line's middle and jump: over, with not a hair out of place.
        GameSim jump = Start(new Vector3(20f, Bed, PlatformEdge + 0.9f), 180f);
        for (int i = 0; i < 60; i++)
        {
            jump.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = i is >= 10 and < 14 ? CommandButtons.Jump : CommandButtons.None }, Step);
        }

        Assert.True(jump.Player.Position.Z > rail.Z1, $"{jump.Player.Position}");
        Assert.Equal(0, jump.Shocks);
    }

    private const float PlatformEdge = 8f;

    [Fact]
    public void ItsHeadlamp_ShowsYouUpOnTheLine_AndNotRoundTheCorner()
    {
        GameSim sim = Start(new Vector3(60f, Bed, -1.7f));
        Run(sim, 1f);
        float before = sim.Guards.PlayerDarkness;
        TrainDef north = Line(TracksBay.North);
        Run(sim, north.SecondsUntil(60f, sim.Seconds) - 1f);
        Assert.True(before > 0.5f, $"dark to begin with: {before}");
        Assert.True(sim.Guards.PlayerDarkness < 0.2f, $"{sim.Guards.PlayerDarkness}");

        GameSim hidden = Start(new Vector3(54f, Bed, -4.1f));
        Run(hidden, north.SecondsUntil(54f, 0.0) - 1f);
        Assert.True(hidden.Guards.PlayerDarkness > 0.5f, $"{hidden.Guards.PlayerDarkness}");
    }
}
