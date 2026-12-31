using System.Numerics;
using System.Text;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>ESCAPE in one life, from the cell to the road, with everything its clearance asks done on the way. It sends only the commands a person would.</summary>
internal sealed class EscapeWholeRun
{
    private const float Step = 1f / 60f;

    internal static readonly Level Built = Bays.BuildRig(Escape.Bay, RigTime.Day, -1, []);

    private readonly LairFighter _bot;
    private readonly bool _sleds, _gear;
    private readonly StringBuilder _log = new();
    private string _stage = "the cell";

    /// <param name="clearance">The clearance.</param>
    /// <param name="skill">How good a shot it is.</param>
    /// <param name="seed">Which run.</param>
    /// <param name="frozen">Whether everybody else stands still, once the doors have opened.</param>
    public EscapeWholeRun(string clearance, string skill, uint seed, bool frozen = false)
    {
        Sim = Bays.NewSim(Built, Escape.Bay, Difficulty.Find(clearance), seed: seed * 89u + 5u);
        _frozen = frozen;
        (_sleds, _gear) = (clearance != "agent", clearance == "covert");
        _bot = new LairFighter(Sim, BotSkill.All.Single(one => one.Name == skill) with { Strafes = false }, seed)
        {
            // On the walls it does as it is told: it keeps moving, and leaves them to Sparrow.
            PullsTheTrigger = true, AfterStep = After, EngageMetres = skill == "near-perfect" ? 45f : skill == "good" ? 26f : 18f, FightsWhen = () => !_running && Loaded(),
        };
    }

    private readonly bool _frozen;
    private bool _running = true;

    public GameSim Sim { get; }

    /// <summary>Everything put on the screen, in order; the radio's lines are among them.</summary>
    public List<string> Shown { get; } = [];

    /// <summary>The least health there was while Sparrow had the walls.</summary>
    public float LeastOnTheWalls { get; private set; } = float.MaxValue;

    /// <summary>Called after every step, for a test that wants to watch.</summary>
    public Action? Watch { get; set; }

    /// <summary>Plays it, and says how it went: "won" first if it was finished.</summary>
    public string Play()
    {
        string end = TheCell() && TheBlock() && TheWalls() && TheKeep() && TheHall() && TheChapel() && TheQuarters() && TheShed() ? "won"
            : Sim.PlayerDead ? $"died {(OnTheWalls ? "OUT ON THE WALLS" : "in")} {_stage} ({Sim.CauseOfDeath}; near by {StillUp()})" : Sim.Mission.Outcome == MissionOutcome.Failed ? $"failed in {_stage}: {Sim.Mission.EndedBy}" : $"stuck in {_stage}, {State()},";
        return $"{end} after {Sim.Seconds:0} s at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}{_log}";
    }

    /// <summary>Plays only as far as the keep's door and through it. Empty if they got there; otherwise what happened.</summary>
    public string PlayToTheKeep() => TheCell() && TheBlock() && TheWalls() && Go(Escape.WallY, (51.4f, 56f)) ? string.Empty
        : OnTheWalls || !Sim.PlayerDead ? $"{(Sim.PlayerDead ? "died" : "stuck")} in {_stage} at {Sim.Player.Position.X:0.0},{Sim.Player.Position.Z:0.0}; near by {StillUp()}" : string.Empty;

    /// <summary>Which guards are on their feet within 25 m, and the room each is in: who did it.</summary>
    private string StillUp() => string.Join(", ", Sim.Guards.All.Select(guard => (guard.Figure, Body: Sim.Figures.States[guard.Figure]))
        .Where(one => !one.Body.IsDown && !one.Body.Absent && one.Body.Room >= 0 && Vector3.Distance(one.Body.Position, Sim.Player.Position) < 25f)
        .Select(one => $"{Built.Figures[one.Figure].Def.Id} in {Built.Rooms[one.Body.Room].Def.Id}"));

    /// <summary>Whether they are out on the walls now, by the room they are in and not by what they were on their way to.</summary>
    private bool OnTheWalls => Sim.Player.Room >= 0 && Built.Rooms[Sim.Player.Room].Def.Id is string room && (room.StartsWith("wall", StringComparison.Ordinal) || room.StartsWith("turret", StringComparison.Ordinal));

    private string State() =>
        $"{string.Join("; ", Sim.Mission.Objectives.Select(objective => $"{objective.Id} {Sim.Mission.StateOf(objective.Id)}"))}, {string.Join("+", Sim.Weapons.Slots.Select(slot => $"{slot.Definition.Id}:{slot.Magazine}/{slot.Reserve}"))}";

    private void After()
    {
        Watch?.Invoke();
        Shown.AddRange(Sim.Messages);
        Sim.Events.Clear();
        Sim.Messages.Clear();
        Sim.Guards.Spoken.Clear();
    }

    private void Next(string stage)
    {
        _log.Append($" | {_stage} {Sim.Seconds:0}s {Sim.Vitals.Health:0}+{Sim.Vitals.Armour:0}");
        _stage = stage;
    }

    private bool Done(string objective) => Sim.Mission.StateOf(objective) == ObjectiveState.Done;

    private bool Go(float floor, params (float X, float Z)[] way) => way.All(to => _bot.GoTo(to.X, to.Z, 60f, floor));

    private bool Use(string device, Func<bool> until, float seconds = 20f)
    {
        Vector3 at = Built.Def.Devices.Single(one => one.Id == device).Position;
        return _bot.Use(at.X, at.Z, at.Y - Sim.Player.Position.Y, seconds, until);
    }

    private static bool HasRounds(WeaponSlot slot) => slot.Definition.Kind == WeaponKind.Gun && slot.Magazine + slot.Reserve > 0;

    /// <summary>Whether there is a round left in anything.</summary>
    private bool Loaded()
    {
        foreach (WeaponSlot slot in Sim.Weapons.Slots)
        {
            if (HasRounds(slot))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The gun with the most in it.</summary>
    private void Arm()
    {
        int slot = -1;
        for (int i = 0; i < Sim.Weapons.Slots.Count; i++)
        {
            WeaponSlot one = Sim.Weapons.Slots[i];
            if (HasRounds(one) && (slot < 0 || one.Magazine + one.Reserve > Sim.Weapons.Slots[slot].Magazine + Sim.Weapons.Slots[slot].Reserve))
            {
                slot = i;
            }
        }

        for (int i = 0; i < 180 && slot >= 0 && !(Sim.Weapons.CurrentIndex == slot && Sim.Weapons.Phase == WeaponPhase.Ready); i++)
        {
            Sim.Step(i == 0 ? PlayerCommand.Idle with { SelectWeapon = slot + 1 } : PlayerCommand.Idle, Step);
            After();
        }
    }

    /// <summary>Along the way, taking up whatever gun is best at each place, and any dropped near by when short.</summary>
    private bool Fight(float floor, params (float X, float Z)[] way)
    {
        foreach ((float x, float z) in way)
        {
            Arm();
            if (!Go(floor, (x, z)))
            {
                return false;
            }

            Scavenge(floor);
        }

        return true;
    }

    private void Scavenge(float floor)
    {
        for (int tries = 0; tries < 3 && !Sim.Guards.Frozen && Sim.Weapons.Slots.Sum(slot => slot.Definition.Kind == WeaponKind.Gun ? slot.Magazine + slot.Reserve : 0) < 60; tries++)
        {
            Vector3 me = Sim.Player.Position;
            Vector3[] guns = [.. Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There && MathF.Abs(gun.Position.Y - floor) < 1.2f && Vector3.Distance(gun.Position, me) < 16f).Select(gun => gun.Position).OrderBy(at => Vector3.Distance(at, me))];
            if (guns.Length == 0)
            {
                return;
            }

            _bot.GoTo(guns[0].X, guns[0].Z, 8f, floor);
            Arm();
        }
    }

    private bool TheCell()
    {
        if (!Go(Escape.CellY, (3.5f, 7.4f)) || !_bot.Hold(Escape.QuietSeconds + 5f, () => Sim.MoversArrived > 0) || !Use(Escape.Earpiece, () => Done("earpiece")))
        {
            return false;
        }

        bool open = _bot.Hold(Escape.DoorsSeconds + 2f, () => Sim.CellsOpen) && _bot.Hold(2f, () => false) is false;
        return open;
    }

    /// <summary>Out into them, over the jailer nearest for the gun on the floor, and up.</summary>
    private bool TheBlock()
    {
        Next("the block");
        if (!Go(Escape.CellY, (3.5f, 11.8f)))
        {
            return false;
        }

        Vector3 dropped = Sim.Guards.LooseGuns.ToArray().Where(gun => gun.There).Select(gun => gun.Position).OrderBy(at => Vector3.Distance(at, Sim.Player.Position)).FirstOrDefault(Sim.Player.Position);
        if (!Go(Escape.CellY, (dropped.X, dropped.Z)) || !Go(Escape.CellY, (28f, 12f), (35f, 11f), (43f, 9.5f)))
        {
            return false;
        }

        if (!Loaded())
        {
            _log.Append(" | came away with no gun");
        }

        Sim.Guards.Frozen = _frozen;
        return Go(Escape.WallY, (54.6f, 7.2f));
    }

    private bool TheWalls()
    {
        Next("the walls");
        Action? before = Watch;
        Watch = () =>
        {
            before?.Invoke();
            LeastOnTheWalls = MathF.Min(LeastOnTheWalls, Sim.Vitals.Health);
        };
        bool across = Go(Escape.WallY, (92f, 7.2f), (97.6f, 8f), (97.6f, 14f), (97.6f, 50.6f), (97.6f, 55.6f), (92f, 56f), (55f, 56f));
        Watch = before;
        _running = false;
        return across;
    }

    private bool TheKeep()
    {
        Next("the guard room");
        if (!Fight(Escape.WallY, (51.4f, 56f), (50.2f, 57.2f), (50.2f, 59.2f)))
        {
            return false;
        }

        // The gun on the bench, and the register on the desk.
        _bot.Hold(0.5f, () => false);
        if (!Fight(Escape.WallY, (45f, 57f)))
        {
            return false;
        }

        Next("the gallery");
        return Fight(Escape.WallY, (41f, 57f), (39.8f, 50f), (39.8f, 40f), (39.8f, 32f), (39.6f, 28f));
    }

    private bool TheHall()
    {
        Next("the great hall");
        if (!Fight(Escape.CellY, (28.8f, 29f), (22f, 30f), (16f, 30f), (16f, 38f), (14f, 44.6f)))
        {
            return false;
        }

        Next("the map room");
        return Fight(Escape.CellY, (14f, 48f), (14f, 51.4f)) && _bot.Hold(2f, () => Done("plans"));
    }

    private bool TheChapel()
    {
        Next("the chapel");
        return Fight(Escape.CellY, (9f, 50.5f)) && Fight(Escape.ChapelY, (0f, 50.5f), (-9.6f, 50.4f), (-18.2f, 50f)) && Use(Escape.Override, () => Done("override"));
    }

    private bool TheQuarters()
    {
        Next("the quarters");
        if (!Fight(Escape.ChapelY, (-12.2f, 57f), (-12.2f, 60f), (-12.2f, 65f), (-8.6f, 65f), (2f, 65f), (3f, 61.4f), (2f, 65f), (5.2f, 65f), (11f, 65f), (11.8f, 61.2f)) || !_bot.Hold(2f, () => Done("keys")))
        {
            return false;
        }

        if (!_gear)
        {
            return true;
        }

        Next("the store");
        return Fight(Escape.ChapelY, (12f, 64.2f), (15f, 64.2f), (21.6f, 64.2f), (25.6f, 66.6f)) && _bot.Hold(2f, () => Done("gear")) && Fight(Escape.ChapelY, (21.6f, 64.2f), (12f, 64.2f));
    }

    private bool TheShed()
    {
        Next("the shed");
        if (!Fight(Escape.ChapelY, (11f, 65f), (8f, 68.6f)) || !Fight(Escape.ShedY, (7.5f, 78f), (3f, 79.4f)))
        {
            return false;
        }

        if (_sleds && (!Wreck(0) || !Fight(Escape.ShedY, (-1.6f, 88.4f)) || !Wreck(2) || !Fight(Escape.ShedY, (2.4f, 93.6f)) || !Wreck(1)))
        {
            return false;
        }

        if (!Fight(Escape.ShedY, (-1.6f, 86f), (-6f, 84.4f), (-8f, 84.4f)))
        {
            return false;
        }

        // A fight may have drawn it away from the machine, so it goes back to it as often as it has to.
        Next("the ride");
        for (int tries = 0; tries < 6 && !Sim.Riding && !Sim.PlayerDead; tries++)
        {
            _ = Go(Escape.ShedY, (-8f, 84.4f)) && _bot.Use(-8f, 86f, 0.7f, 8f, () => Sim.Riding);
        }

        return Sim.Riding && !_bot.Hold(40f, () => false) && Sim.Mission.Outcome == MissionOutcome.Complete;
    }

    /// <summary>Shoots at a machine from where it stands until it goes up.</summary>
    private bool Wreck(int machine)
    {
        int prop = Built.Def.Props.ToList().FindIndex(one => one.Id == Escape.OtherSleds[machine]);
        PropDef box = Built.Def.Props[prop];
        Vector3 middle = (box.Min + box.Max) / 2f;
        for (int i = 0; i < 60 * 40 && !Sim.State.PropGone[prop] && !Sim.PlayerDead; i++)
        {
            if (i % 240 == 0)
            {
                Arm();
            }

            Vector3 to = middle - Sim.ViewEye;
            float yaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - Sim.Player.Yaw, MathF.Tau), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) - Sim.Player.Pitch;
            bool on = MathF.Abs(yaw) < 0.03f && MathF.Abs(pitch) < 0.03f && i % 12 < 6;
            Sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(yaw, -0.2f, 0.2f), Math.Clamp(pitch, -0.2f, 0.2f), on ? CommandButtons.Fire : CommandButtons.None), Step);
            After();
        }

        return Sim.State.PropGone[prop];
    }
}

/// <summary>The whole of ESCAPE, first with nobody shooting back and then with everybody.</summary>
public sealed class EscapeWholeTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("agent")]
    [InlineData("secret")]
    [InlineData("covert")]
    public void EverythingCanBeDone(string clearance)
    {
        EscapeWholeRun run = new(clearance, "near-perfect", 1u, frozen: true);
        string end = run.Play();
        output.WriteLine(end + "\n" + string.Join("\n", run.Shown));
        Assert.True(end.StartsWith("won", StringComparison.Ordinal), end);
        Assert.Contains(run.Shown, line => line.Contains("SOMEBODY AT HOME WILL WANT THE ADDRESS", StringComparison.Ordinal));
        Assert.Contains(run.Shown, line => line.Contains("A SECRET BETWEEN SPIES, UNTIL THE TIME IS RIGHT.", StringComparison.Ordinal));
    }

    /// <summary>The walls alone, on the hardest clearance and many times over: one death in thirty got past the whole runs (30 Dec 2026).</summary>
    [Fact]
    public void WhoeverKeepsMoving_GetsAcrossTheWalls()
    {
        const int Runs = 128;
        (string Fell, float Least)[] ends = new (string, float)[Runs];
        Parallel.For(0, Runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            EscapeWholeRun run = new("covert", "near-perfect", (uint)n + 1000u);
            ends[n] = (run.PlayToTheKeep(), run.LeastOnTheWalls);
        });
        string all = $"least health {ends.Min(end => end.Least):0}, average {ends.Average(end => end.Least):0}\n{string.Join("\n", ends.Where(end => end.Fell.Length > 0).Select(end => end.Fell))}";
        output.WriteLine(all);
        Assert.True(ends.All(end => end.Fell.Length == 0), all);
    }

    [Theory]
    [InlineData("agent", "average", 24, 12)]
    [InlineData("secret", "good", 24, 10)]
    [InlineData("covert", "near-perfect", 32, 14)]
    public void TheWholeWay_CanBeFoughtInOneLife(string clearance, string player, int runs, int atLeast)
    {
        string[] ends = new string[runs];
        float[] walls = new float[runs];
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            EscapeWholeRun run = new(clearance, player, (uint)n + 1u);
            ends[n] = run.Play();
            walls[n] = run.LeastOnTheWalls;
        });
        int won = ends.Count(end => end.StartsWith("won", StringComparison.Ordinal));
        string all = $"{clearance}/{player}: {won} of {runs}; least on the walls {walls.Min():0}\n  {string.Join("\n  ", ends)}";
        output.WriteLine(all);
        Assert.DoesNotContain(ends, end => end.StartsWith("stuck", StringComparison.Ordinal));

        // Whoever keeps moving gets across: that stretch is Sparrow's. The keep's door is still on the last of them.
        Assert.DoesNotContain(ends, end => end.StartsWith("died OUT ON THE WALLS", StringComparison.Ordinal));
        Assert.True(won >= atLeast, all);
    }
}
