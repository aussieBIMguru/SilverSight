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
        Assert.True(sim.DestructRunning && There(sim, "late.") > 0);
        Assert.Equal((0, 0, 0), (Lit(sim, "blaze."), There(sim, "blaze."), There(sim, "crumble.")));
    }

    /// <summary>Gavin: "fire and rubble appears immediately, maybe its a more gradual breakdown as we ascend".</summary>
    [Fact]
    public void ThePlaceGoesAPieceAtATime_AsThePlayerComesToIt_AndNeverOnTopOfThem()
    {
        GameSim sim = New(new Vector3(9f, Haven.Bottom, -8f));
        foreach (string id in (string[])[Haven.DoseOne, Haven.DoseTwo, Haven.DoseThree, Haven.Freed, Haven.DoorOne, Haven.DoorTwo, Haven.DoorThree, Haven.Finished])
        {
            Assert.True(sim.WorkForPicture(id), id);
            Run(sim, 0.1f);
        }

        SpreadDef[] pieces = sim.Level.Def.Mission!.Destruct!.Spreads;
        for (int i = 0; i < 40 * 60 && !sim.DestructRunning; i++)
        {
            Run(sim, Step);
        }

        Assert.True(sim.DestructRunning);
        Assert.InRange(sim.SpreadsDone, 0, 1);
        Assert.Equal(0, Lit(sim, "blaze."));

        // The middle of a storey that has not begun to go: nothing has caught that the player is not near.
        SpreadDef far = pieces.Where(piece => MathF.Abs(piece.At.Y - Haven.Second) < 0.5f && piece.Fire >= 0).First();
        int fire = far.Fire;
        Assert.False(sim.FireIsLit(fire));
        Assert.True(sim.DestructSeconds < far.AtSeconds - 5f);

        // Standing in the very place it waits, whatever the clock says; and catches as they step away.
        sim.Player.Place(sim.Level, far.At, 0f);
        Run(sim, 1f);
        Assert.False(sim.FireIsLit(fire));
        List<(SimEventKind Kind, int Subject)> seen = [];
        foreach (Vector3 step in (Vector3[])[new(3.2f, 0f, 0f), new(-3.2f, 0f, 0f), new(0f, 0f, 3.2f), new(0f, 0f, -3.2f)])
        {
            if (!sim.FireIsLit(fire) && sim.Level.FindRoom(far.At + step + Vector3.UnitY * 0.5f, -1) >= 0)
            {
                sim.Player.Place(sim.Level, far.At + step, 0f);
                Run(sim, 0.3f, () => seen.AddRange(sim.Events.Select(one => (one.Kind, one.Subject))));
            }
        }

        Assert.True(sim.FireIsLit(fire));
        Assert.Contains(seen, one => one.Kind == SimEventKind.FireCaught && one.Subject >= 0 && sim.State.LampLit[one.Subject]);
        Assert.True(Lit(sim, "blaze.") < pieces.Count(piece => piece.Lamp is not null) / 2, "It all went at once.");
    }

    /// <summary>For whoever is slow, all of it goes in the end, from the bottom up; and what comes down is on the floor afterwards.</summary>
    [Fact]
    public void LeftToItself_ItGoesFromTheBottomUp_AndIsAllGoneInTheEnd()
    {
        SpreadDef[] pieces = HavenWholeRun.Built.Def.Mission!.Destruct!.Spreads;
        Assert.True(pieces.Count(piece => piece.Fire >= 0) > 10 && pieces.Count(piece => piece.DropMetres > 0f) == 7);
        Assert.All(pieces, piece => Assert.NotEmpty(piece.Shows));
        Assert.Equal(HavenWholeRun.Built.Def.Mission!.Destruct!.Fires.Length, pieces.Count(piece => piece.Fire >= 0));
        float[] floors = [.. pieces.Select(piece => piece.At.Y).Distinct().Order()];
        for (int i = 1; i < floors.Length; i++)
        {
            Assert.True(pieces.Where(piece => piece.At.Y == floors[i]).Min(piece => piece.AtSeconds) >= pieces.Where(piece => piece.At.Y == floors[i - 1]).Min(piece => piece.AtSeconds));
        }

        Assert.True(pieces.Max(piece => piece.AtSeconds) < 150f);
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
