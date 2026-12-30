using System.Numerics;
using SilverSight.Game;
using SilverSight.Game.Debug;
using SilverSight.Game.Hud;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>What three launches do to HAVEN, whoever they went for: the light, the windows, the heaps and the fires; and what a count that was lost looks like.</summary>
public sealed class HavenWreckTests
{
    private const float Step = 1f / 60f;

    private static GameSim New(Vector3 where)
    {
        GameSim sim = Bays.NewSim(HavenWholeRun.Built, Haven.Bay, Difficulty.Find("covert"), seed: 5u);
        sim.Player.Place(sim.Level, where, 0f);
        return sim;
    }

    private static void Run(GameSim sim, float seconds, Action? each = null)
    {
        for (int i = 0; i < seconds * 60f; i++)
        {
            sim.Events.Clear();
            sim.Messages.Clear();
            sim.Guards.Spoken.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            sim.Vitals.Heal(100f);
            each?.Invoke();
        }
    }

    private static int Room(GameSim sim, string id) => sim.Level.Rooms.ToList().FindIndex(room => room.Def.Id == id);

    private static int Lit(GameSim sim, string start) => Enumerable.Range(0, sim.Level.Lamps.Count).Count(lamp => sim.State.LampLit[lamp] && sim.Level.Lamps[lamp].Def.Id.StartsWith(start, StringComparison.Ordinal));

    private static int There(GameSim sim, string start) => Enumerable.Range(0, sim.Level.Props.Count).Count(prop => !sim.State.PropGone[prop] && sim.Level.Props[prop].Def.Id.StartsWith(start, StringComparison.Ordinal));

    [Fact]
    public void TheDayGoesOut_TheRedLampsComeOn_AndThenTheFires()
    {
        GameSim sim = New(new Vector3(27f, 0f, -12f));
        Run(sim, 0.2f);
        Assert.Equal((0, 0, 0, 0), (Lit(sim, "red."), Lit(sim, "blaze."), There(sim, "wreck."), There(sim, "late.")));
        int day = Lit(sim, "well.");
        foreach (string dose in (string[])[Haven.DoseOne, Haven.DoseTwo, Haven.DoseThree])
        {
            Assert.True(sim.WorkForPicture(dose));
            Run(sim, 0.1f);
        }

        Run(sim, Haven.FiresAfter + 4f);
        Assert.InRange(sim.State.AmbientShare[Room(sim, Haven.Well)], 0.3f, 0.8f);
        Assert.Equal(1f, sim.State.AmbientShare[Room(sim, Haven.Lock)]);
        Assert.True(Lit(sim, "red.") > 15 && Lit(sim, "well.") < day);
        Assert.True(There(sim, "wreck.") > 100);
        Assert.Equal((0, 0, 0), (Lit(sim, "blaze."), There(sim, "blaze."), There(sim, "late.")));

        // The way the player has still to come in by is not shut until the way out is up.
        foreach (string id in (string[])[Haven.Freed, Haven.DoorOne, Haven.DoorTwo, Haven.DoorThree, Haven.Finished])
        {
            Assert.True(sim.WorkForPicture(id));
            Run(sim, 0.1f);
        }

        Run(sim, Haven.EvacuateAfter + 1f);
        Assert.True(Lit(sim, "blaze.") > 10 && There(sim, "blaze.") > 10 && There(sim, "late.") > 0);
    }

    /// <summary>The first count lost used to be a line of text and nothing else, and the screen named the last target before anybody had spoken.</summary>
    [Fact]
    public void ACountThatIsLost_IsSeenToBe_AndTheScreenWaitsForTheLastWords()
    {
        GameSim sim = New(new Vector3(27f, 0f, -12f));
        Run(sim, Haven.LaunchSeconds[2] - 0.5f);
        Assert.Equal(0, There(sim, "flame."));
        HudDirector hud = new();
        float most = 0f, risen = 0f;
        bool blocked = false;
        Run(sim, Haven.FiresAfter + 5f, () =>
        {
            most = MathF.Max(most, There(sim, "flame."));
            risen = MathF.Max(risen, sim.State.PropShift.Max(shift => shift.Y));
            blocked |= hud.Build(sim, Vector2.Zero, false).MissionFailed;
        });
        Assert.True(sim.LastWordsBeingSaid && !sim.Mission.CanBeCompleted);
        Assert.True(most > 0 && risen > 2f, $"{most} flames, risen {risen:0.0} m");
        Assert.False(blocked);
        Assert.True(sim.State.AmbientShare[Room(sim, Haven.Well)] < 0.8f);
    }

    /// <summary>Soot is on a wall, and there is no wall where a terrace is open to the well.</summary>
    [Fact]
    public void NoSootHangsInTheAir()
    {
        PropDef[] soot = [.. HavenWholeRun.Built.Props.Select(prop => prop.Def).Where(prop => prop.Id.StartsWith("wreck.soot", StringComparison.Ordinal))];
        Assert.NotEmpty(soot);
        (bool North, float Y, float From, float To)[] open = [(true, Haven.Third, -Haven.In, -3f), (false, Haven.First, -1.5f, 5f)];
        Assert.All(soot, patch =>
        {
            Assert.InRange(Haven.In - MathF.Abs((patch.Min.Z + patch.Max.Z) / 2f), 0f, 0.1f);
            Assert.DoesNotContain(open, gap => gap.North == patch.Min.Z < 0f && patch.Max.Y > gap.Y && patch.Min.Y < gap.Y + Haven.High && patch.Max.X > gap.From && patch.Min.X < gap.To);
        });
    }

    [Fact]
    public void WhatIsMeasuredForDrawing_IsInTheLevel()
    {
        Assert.Same(BenchRun.HavenViews, BenchRun.ViewsOf(Haven.Bay));
        Assert.All(BenchRun.HavenViews, view => Assert.True(HavenWholeRun.Built.FindRoom(new Vector3(view.Eye.X, view.Eye.Y, view.Eye.Z), -1) >= 0, view.Name));
    }

    /// <summary>Whoever waits by the last door leaves the way in clear.</summary>
    [Fact]
    public void SparrowDoesNotStandInTheLastDoorway()
    {
        PadDef pad = HavenWholeRun.Built.Def.Pads.Single(one => one.Id == "sparrow.end");
        Assert.True(MathF.Abs(pad.Position.Z - Haven.BlastDoors[2].Y) > 3.4f / 2f + 0.4f, $"{pad.Position}");
    }
}
